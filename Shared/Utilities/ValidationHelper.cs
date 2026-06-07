using System.Security.Cryptography;
using IPMS.Core.Exceptions;

namespace IPMS.Core.Utilities;

/// <summary>
/// Centralized validation helper used by menus and services.
/// </summary>
public static class ValidationHelper
{
    private static readonly Regex _email =
        new(@"^[^@\s]+@[^@\s]+\.[a-zA-Z]{2,6}$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex _mobile =
        new(@"^[6-9]\d{9}$", RegexOptions.Compiled);

    private static readonly Regex _pan =
        new(@"^[A-Z]{5}[0-9]{4}[A-Z]$", RegexOptions.Compiled);

    private static readonly Regex _name =
        new(@"^[a-zA-Z\s]{2,100}$", RegexOptions.Compiled);

    private static readonly Regex _pwd =
        new(@"^(?=.*[A-Z])(?=.*\d)(?=.*[!@#$%^&*()_+\-=\[\]{}|;:',.<>?]).{8,}$", RegexOptions.Compiled);

    private static readonly HashSet<string> ValidProductLines =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "Life",
            "Health",
            "Motor",
            "Property",
            "Travel"
        };

    private static readonly HashSet<string> ValidPaymentModes =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "NetBanking",
            "UPI",
            "Card",
            "NEFT"
        };

    private static readonly int[,] _dv =
    {
        { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 },
        { 1, 2, 3, 4, 0, 6, 7, 8, 9, 5 },
        { 2, 3, 4, 0, 1, 7, 8, 9, 5, 6 },
        { 3, 4, 0, 1, 2, 8, 9, 5, 6, 7 },
        { 4, 0, 1, 2, 3, 9, 5, 6, 7, 8 },
        { 5, 9, 8, 7, 6, 0, 4, 3, 2, 1 },
        { 6, 5, 9, 8, 7, 1, 0, 4, 3, 2 },
        { 7, 6, 5, 9, 8, 2, 1, 0, 4, 3 },
        { 8, 7, 6, 5, 9, 3, 2, 1, 0, 4 },
        { 9, 8, 7, 6, 5, 4, 3, 2, 1, 0 }
    };

    private static readonly int[,] _pv =
    {
        { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 },
        { 1, 5, 7, 6, 2, 8, 3, 0, 9, 4 },
        { 5, 8, 0, 3, 7, 9, 6, 1, 4, 2 },
        { 8, 9, 1, 6, 0, 4, 3, 5, 2, 7 },
        { 9, 4, 5, 3, 1, 2, 6, 8, 7, 0 },
        { 4, 2, 8, 6, 5, 7, 3, 9, 0, 1 },
        { 2, 7, 9, 3, 8, 0, 6, 4, 1, 5 },
        { 7, 0, 4, 6, 9, 1, 3, 2, 5, 8 }
    };

    public delegate bool ValidationRule<T>(T value);

    public static void RunRule<T>(T value, ValidationRule<T> rule, string errorMessage)
    {
        if (!rule(value))
        {
            throw new ValidationException(errorMessage);
        }
    }

    public static void Validate(string? value, Func<string, bool> rule, string errorMessage)
    {
        if (string.IsNullOrWhiteSpace(value) || !rule(value))
        {
            throw new ValidationException(errorMessage);
        }
    }

    public static void NotEmpty(string? value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ValidationException($"{fieldName} cannot be empty.");
        }
    }

    public static void Name(string? value, string fieldName = "Name")
    {
        NotEmpty(value, fieldName);

        if (!_name.IsMatch(value!.Trim()))
        {
            throw new ValidationException($"{fieldName} must be 2-100 letters and spaces only.");
        }
    }

    public static void Email(string? value)
    {
        NotEmpty(value, "Email");

        if (!_email.IsMatch(value!.Trim()))
        {
            throw new ValidationException("Invalid email format (e.g. name@example.com).");
        }
    }

    public static void Mobile(string? value)
    {
        NotEmpty(value, "Mobile");

        if (!_mobile.IsMatch(value!.Trim()))
        {
            throw new ValidationException("Mobile must be 10 digits starting with 6, 7, 8, or 9.");
        }
    }

    public static void PAN(string? value)
    {
        NotEmpty(value, "PAN");

        if (!_pan.IsMatch(value!.Trim().ToUpper()))
        {
            throw new ValidationException("Invalid PAN format (e.g. ABCDE1234F).");
        }
    }

    public static void Password(string? value)
    {
        NotEmpty(value, "Password");

        if (!_pwd.IsMatch(value!))
        {
            throw new ValidationException("Password needs 8+ chars, 1 uppercase, 1 digit, 1 special char.");
        }
    }

    public static void Positive(decimal value, string fieldName)
    {
        if (value <= 0)
        {
            throw new ValidationException($"{fieldName} must be greater than zero.");
        }
    }

    public static bool IsValidProductLine(string line)
    {
        return ValidProductLines.Contains(line);
    }

    public static bool IsValidPaymentMode(string mode)
    {
        return ValidPaymentModes.Contains(mode);
    }

    public static void DateOfBirth(DateTime? dateOfBirth, int minAge = 18)
    {
        if (dateOfBirth == null)
        {
            throw new ValidationException("Date of birth is required.");
        }

        if (dateOfBirth.Value > DateTime.Today)
        {
            throw new ValidationException("Date of birth cannot be in the future.");
        }

        var age = DateTime.Today.Year - dateOfBirth.Value.Year;

        if (dateOfBirth.Value > DateTime.Today.AddYears(-age))
        {
            age--;
        }

        if (age < minAge)
        {
            throw new ValidationException($"Minimum age is {minAge} years.");
        }
    }

    public static void Aadhaar(string? value)
    {
        NotEmpty(value, "Aadhaar");

        var digits = value!.Trim().Replace(" ", "").Replace("-", "");

        if (digits.Length != 12 || !digits.All(char.IsDigit))
        {
            throw new ValidationException("Aadhaar must be exactly 12 digits.");
        }

        if (!VerhoeffCheck(digits))
        {
            throw new ValidationException("Invalid Aadhaar checksum.");
        }
    }

    private static bool VerhoeffCheck(string number)
    {
        var digits = number
            .Reverse()
            .Select(character => character - '0')
            .ToArray();

        var checksum = 0;

        for (var index = 0; index < digits.Length; index++)
        {
            checksum = _dv[checksum, _pv[index % 8, digits[index]]];
        }

        return checksum == 0;
    }
}

// Backward-compatible alias so any code using the old name still works.
public static class Validator
{
    public static void NotEmpty(string? value, string fieldName)
    {
        ValidationHelper.NotEmpty(value, fieldName);
    }

    public static void Name(string? value, string fieldName = "Name")
    {
        ValidationHelper.Name(value, fieldName);
    }

    public static void Email(string? value)
    {
        ValidationHelper.Email(value);
    }

    public static void Mobile(string? value)
    {
        ValidationHelper.Mobile(value);
    }

    public static void PAN(string? value)
    {
        ValidationHelper.PAN(value);
    }

    public static void Password(string? value)
    {
        ValidationHelper.Password(value);
    }

    public static void Positive(decimal value, string fieldName)
    {
        ValidationHelper.Positive(value, fieldName);
    }

    public static void DateOfBirth(DateTime? dateOfBirth, int minAge = 18)
    {
        ValidationHelper.DateOfBirth(dateOfBirth, minAge);
    }

    public static void Aadhaar(string? value)
    {
        ValidationHelper.Aadhaar(value);
    }
}
