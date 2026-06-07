namespace IPMS.Features.Refunds.DTOs;
/// <summary>Input DTO for refund initiation — demonstrates RECORD TYPE.</summary>
public record RefundDto(int PolicyId, decimal Amount, string Method, string? TransactionId = null);