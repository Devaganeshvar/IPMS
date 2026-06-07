using IPMS.Core;

namespace IPMS.Features.InsuranceOfficers.Entities;

public class InsuranceOfficer : BaseModel
{
    public int OfficerId { get; set; }

    public int UserId { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string Territory { get; set; } = string.Empty;

    public string IrdaRegNo { get; set; } = string.Empty;

    public DateTime? LicenceExpiry { get; set; }

    public DateTime? JoiningDate { get; set; }

    public bool IsSuspended { get; set; }

    public bool IsExpired
    {
        get
        {
            return LicenceExpiry.HasValue &&
                   LicenceExpiry.Value < DateTime.Today;
        }
    }

    public int DaysLeft
    {
        get
        {
            if (!LicenceExpiry.HasValue)
            {
                return int.MaxValue;
            }

            return (LicenceExpiry.Value - DateTime.Today).Days;
        }
    }

    public string Status
    {
        get
        {
            return IsSuspended || IsExpired
                ? "Suspended"
                : "Active";
        }
    }

    public override string ToString()
    {
        return $"OFF-{OfficerId} | {FullName} | {Territory}";
    }
}