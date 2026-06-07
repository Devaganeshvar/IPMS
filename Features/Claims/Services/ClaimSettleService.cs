using IPMS.Core.Exceptions;
using IPMS.Features.Claims.Repositories;

namespace IPMS.Features.Claims.Services;

public class ClaimSettleService
{
    private readonly ClaimSettleRepository _settleRepository;
    private readonly ClaimRepository _claimRepository;

    public ClaimSettleService(
        ClaimSettleRepository settleRepository,
        ClaimRepository claimRepository)
    {
        _settleRepository = settleRepository;
        _claimRepository = claimRepository;
    }

    public void Settle(int claimId, decimal netPayable)
    {
        var claim = _claimRepository.GetById(claimId);

        if (claim == null)
        {
            throw new RecordNotFoundException(
                $"Claim #{claimId} not found.");
        }

        if (claim.Status != "Approved")
        {
            throw new ClaimStateException(
                "Only 'Approved' claims can be settled.");
        }

        if (netPayable <= 0)
        {
            throw new ValidationException(
                "Net payable amount must be greater than zero.");
        }

        if (netPayable > claim.EstimatedValue)
        {
            throw new ValidationException(
                "Settlement amount cannot exceed estimated claim value.");
        }

        int officerId = SessionManager.LinkedEntityId ?? 0;

        _settleRepository.Settle(
            claimId,
            netPayable,
            officerId);
    }

    public void Close(int claimId)
    {
        var claim = _claimRepository.GetById(claimId);

        if (claim == null)
        {
            throw new RecordNotFoundException(
                $"Claim #{claimId} not found.");
        }

        if (claim.Status != "Settled")
        {
            throw new ClaimStateException(
                "Only 'Settled' claims can be closed.");
        }

        _settleRepository.Close(claimId);
    }

    public List<(int ClaimId, string ClaimNo, string Status, decimal NetPayable, DateTime? SettledAt)>
        GetSettledClaims()
    {
        return _settleRepository.GetSettledClaims();
    }
}