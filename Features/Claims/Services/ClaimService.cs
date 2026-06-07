using IPMS.Core.Exceptions;
using IPMS.Features.Claims.Entities;
using IPMS.Features.Claims.Repositories;

namespace IPMS.Features.Claims.Services;

public class ClaimService
{
    private readonly ClaimRepository _claimRepository;

    public ClaimService(ClaimRepository claimRepository)
    {
        _claimRepository = claimRepository;
    }

    public List<Claim> All()
    {
        return _claimRepository.GetAll();
    }

    public List<Claim> Search(string keyword)
    {
        return _claimRepository.Search(keyword);
    }

    public List<Claim> GetByPolicy(int policyId)
    {
        return _claimRepository.GetByPolicy(policyId);
    }

    public Claim Get(int claimId)
    {
        return _claimRepository.GetById(claimId)
               ?? throw new RecordNotFoundException($"Claim #{claimId} not found.");
    }

    public int Submit(
        int policyId,
        string claimType,
        DateTime lossDate,
        string lossDescription,
        decimal estimatedValue)
    {
        ValidationHelper.NotEmpty(lossDescription, "Loss Description");
        ValidationHelper.Positive(estimatedValue, "Estimated Value");

        return _claimRepository.Submit(
            policyId,
            claimType,
            lossDate,
            lossDescription,
            estimatedValue);
    }

    public void Approve(int claimId)
    {
        int officerId = SessionManager.LinkedEntityId ?? 0;

        _claimRepository.Approve(claimId, officerId);

        ConsoleHelper.Success("Claim approved.");
    }

    public void Reject(int claimId, string rejectionReason)
    {
        ValidationHelper.NotEmpty(
            rejectionReason,
            "Rejection Reason");

        int officerId = SessionManager.LinkedEntityId ?? 0;

        _claimRepository.Reject(
            claimId,
            officerId,
            rejectionReason);

        ConsoleHelper.Success("Claim rejected.");
    }
}