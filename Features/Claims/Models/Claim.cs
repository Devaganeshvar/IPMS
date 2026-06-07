using IPMS.Core;

namespace IPMS.Features.Claims.Entities;

public class Claim : BaseModel
{
    public int ClaimId { get; set; }

    public string ClaimNo { get; set; } = string.Empty;

    public int PolicyId { get; set; }

    public string ClaimType { get; set; } = string.Empty;

    public DateTime LossDate { get; set; }

    public string LossDescription { get; set; } = string.Empty;

    public decimal EstimatedValue { get; set; }

    public string Status { get; set; } = "Submitted";

    public decimal? NetPayable { get; set; }

    public string? RejectionReason { get; set; }

    public event EventHandler<ClaimStatusChangedEventArgs>? StatusChanged;

    public void ChangeStatus(string newStatus, string updatedBy)
    {
        var previousStatus = Status;

        Status = newStatus;

        StatusChanged?.Invoke(
            this,
            new ClaimStatusChangedEventArgs
            {
                ClaimId = ClaimId,
                OldStatus = previousStatus,
                NewStatus = newStatus,
                Actor = updatedBy
            });
    }

    public override string ToString()
    {
        return $"{ClaimNo} - {Status}";
    }
}