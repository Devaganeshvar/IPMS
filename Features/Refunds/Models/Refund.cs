using IPMS.Core;

namespace IPMS.Features.Refunds.Entities;

/// Represents a refund associated with a policy.
public class Refund : BaseModel
{
    public int RefundId { get; set; }

    public int PolicyId { get; set; }

    public decimal Amount { get; set; }

    public decimal TotalAmount { get; set; }

    public string Status { get; set; } = "Initiated";

    public string Method { get; set; } = "";

    public DateTime? PaidAt { get; set; }

    public override string ToString()
    {
        return $"[Refund {RefundId}] {Status} | {TotalAmount:N2}";
    }
}