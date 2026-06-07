using IPMS.Core;
using IPMS.Core.Records;

namespace IPMS.Features.Policies.Entities;

public class Policy : BaseModel
{
    public int PolicyId { get; set; }

    public string PolicyNo { get; set; } = string.Empty;

    public int CustomerId { get; set; }

    public int OfficerId { get; set; }

    public int ProductId { get; set; }

    public string Status { get; set; } = "Active";

    public decimal SumInsured { get; set; }

    public decimal TotalPremium { get; set; }

    public DateTime StartDate { get; set; }

    public DateTime EndDate { get; set; }

    public event EventHandler<PolicyStatusChangedEventArgs>? StatusChanged;

    public void ChangeStatus(string newStatus, string actor)
    {
        string previousStatus = Status;

        Status = newStatus;

        StatusChanged?.Invoke(
            this,
            new PolicyStatusChangedEventArgs
            {
                PolicyId = PolicyId,
                OldStatus = previousStatus,
                NewStatus = newStatus,
                Actor = actor
            });
    }

    public Money SumInsuredAmount
    {
        get { return SumInsured; }
    }

    public Money SumInsuredMoney
    {
        get { return SumInsuredAmount; }
    }

    public override string ToString()
    {
        return $"[{PolicyNo}] {Status} | SI: {SumInsuredAmount}";
    }
}

public class Product : BaseModel
{
    public int ProductId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public string ProductLine { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public int MinEntryAge { get; set; }

    public int MaxEntryAge { get; set; }

    public decimal MinSumInsured { get; set; }

    public decimal MaxSumInsured { get; set; }

    public decimal BasePremiumRate { get; set; }

    public decimal GstRate { get; set; } = 18m;

    public int FreeLookDays { get; set; } = 15;

    public bool IsActive { get; set; } = true;

    public Money MinimumSumInsured
    {
        get { return MinSumInsured; }
    }

    public Money MaximumSumInsured
    {
        get { return MaxSumInsured; }
    }

    public override string ToString()
    {
        return $"[{ProductId}] {ProductName} ({ProductLine})";
    }
}

public class Quotation : BaseModel
{
    public int QuotationId { get; set; }

    public string QuoteNo { get; set; } = string.Empty;

    public int CustomerId { get; set; }

    public int ProductId { get; set; }

    public DateTime QuoteDate { get; set; }

    public decimal BasePremium { get; set; }

    public decimal GstAmount { get; set; }

    public decimal TotalPremium { get; set; }

    public decimal SumInsured { get; set; }

    public int Tenure { get; set; }

    public decimal RiderAmount { get; set; }

    public decimal LoadingAmount { get; set; }

    public decimal NcbDiscount { get; set; }

    public DateTime? ExpiresAt { get; set; }

    public string Status { get; set; } = "Pending";

    public bool IsExpired
    {
        get
        {
            return ExpiresAt.HasValue &&
                   ExpiresAt.Value < DateTime.Today;
        }
    }

    public bool IsIssuable
    {
        get
        {
            return Status == "Pending" && !IsExpired;
        }
    }

    public override string ToString()
    {
        return $"[{QuoteNo}] SI: ₹{SumInsured:N2} | Total: ₹{TotalPremium:N2} | {Status}";
    }
}

public record PremiumSummaryDto(
    Money BasePremium,
    Money RiderAmount,
    Money LoadingAmount,
    Money NcdDiscount,
    Money Cgst,
    Money Sgst,
    Money TotalPayable)
{
    public PremiumSummaryDto WithRider(decimal additionalRiderAmount)
    {
        return this with
        {
            RiderAmount = RiderAmount + (Money)additionalRiderAmount
        };
    }
}
