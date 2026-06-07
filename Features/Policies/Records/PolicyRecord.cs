using IPMS.Core.Records;

namespace IPMS.Features.Policies.Records;

public record PolicyRecord(
    int PolicyId,
    string PolicyNo,
    string CustomerName,
    string ProductName,
    string Status,
    Money SumInsured,
    Money TotalPremium,
    DateTime StartDate,
    DateTime EndDate)
{
    public override string ToString()
    {
        return $"[{PolicyNo}] {CustomerName} | {Status} | {SumInsured}";
    }
}

public record QuotationDto(
    int QuotationId,
    string QuoteNo,
    string ProductName,
    decimal SumInsured,
    decimal TotalPremium,
    DateTime? ExpiresAt,
    string Status
);