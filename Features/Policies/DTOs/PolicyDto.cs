using IPMS.Core.Records;

namespace IPMS.Features.Policies.DTOs;

public record PolicyDto(
    int CustomerId,
    int OfficerId,
    int ProductId,
    decimal SumInsured,
    int Tenure,
    decimal RiderAmount,
    decimal LoadingPercent,
    decimal NcbDiscount,
    DateTime StartDate
);