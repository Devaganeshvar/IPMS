namespace IPMS.Features.Claims.DTOs;

public record ClaimDto(
    int PolicyId,
    string ClaimType,
    DateTime LossDate,
    string LossDescription,
    decimal EstimatedValue
);