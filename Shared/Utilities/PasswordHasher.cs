using System.Security.Cryptography;

namespace IPMS.Core.Utilities;

/// <summary>
/// SHA-256 hashing with a per-user salt.
/// </summary>
public static class PasswordHasher
{
    public static string GenerateSalt()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        return Convert.ToBase64String(bytes);
    }

    public static string Hash(string password, string salt)
    {
        var bytes = Encoding.UTF8.GetBytes(password + salt);
        var hash = SHA256.HashData(bytes);

        return Convert.ToBase64String(hash);
    }

    public static bool Verify(string enteredPassword, string storedHash, string salt)
    {
        return Hash(enteredPassword, salt) == storedHash;
    }
}

// Backward-compatible alias.
public static class PasswordHelper
{
    public static string GenerateSalt()
    {
        return PasswordHasher.GenerateSalt();
    }

    public static string Hash(string password, string salt)
    {
        return PasswordHasher.Hash(password, salt);
    }

    public static bool Verify(string enteredPassword, string storedHash, string salt)
    {
        return PasswordHasher.Verify(enteredPassword, storedHash, salt);
    }
}
