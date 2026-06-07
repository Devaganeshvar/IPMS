using IPMS.Core;

namespace IPMS.Features.Policyholders.Entities;

public class Policyholder : BaseModel
{
    public int CustomerId { get; set; }

    public int UserId { get; set; }

    public string FirstName { get; set; } = "";

    public string LastName { get; set; } = "";

    public DateTime DOB { get; set; }

    public string Mobile { get; set; } = "";

    public string Address { get; set; } = "";

    public string Email { get; set; } = "";

    public bool IsActive { get; set; } = true;

    public string FullName => $"{FirstName} {LastName}".Trim();

    public int Age =>
        DateTime.Today.Year - DOB.Year -
        (DOB > DateTime.Today.AddYears(-(DateTime.Today.Year - DOB.Year)) ? 1 : 0);

    public string MaskedMob => ConsoleHelper.MaskPII(Mobile);

    public string MaskedEmail => ConsoleHelper.MaskPII(Email);

    public override string ToString()
    {
        return $"[CUS-{CustomerId}] {FullName}";
    }
}

public class KycRecord : BaseModel
{
    public int KycId { get; set; }

    public int CustomerId { get; set; }

    public string Aadhaar { get; set; } = "";

    public string Pan { get; set; } = "";

    public string BankAccount { get; set; } = "";

    public string Street { get; set; } = "";

    public string City { get; set; } = "";

    public string State { get; set; } = "";

    public string PinCode { get; set; } = "";

    public DateTime? VerifiedAt { get; set; }

    public bool IsVerified => VerifiedAt.HasValue;
}