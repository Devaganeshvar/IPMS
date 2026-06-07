using IPMS.Core.Exceptions;
using IPMS.Features.Policies.Entities;
using IPMS.Features.Policies.Repositories;

namespace IPMS.Features.Policies.Services;

public class PolicyIssueService
{
    private readonly PolicyIssueRepository _policyIssueRepository;
    private readonly QuotationRepository _quotationRepository;

    public PolicyIssueService(
        PolicyIssueRepository policyIssueRepository,
        QuotationRepository quotationRepository)
    {
        _policyIssueRepository = policyIssueRepository;
        _quotationRepository = quotationRepository;
    }

    public List<Quotation> GetPendingQuotations()
    {
        return _policyIssueRepository.GetPendingQuotations();
    }

    public int IssuePolicy(int quotationId, DateTime startDate)
    {
        var quotation = _quotationRepository.GetById(quotationId);

        if (quotation == null)
        {
            throw new RecordNotFoundException(
                $"Quotation with ID {quotationId} was not found.");
        }

        if (!quotation.IsIssuable)
        {
            if (quotation.IsExpired)
            {
                throw new PolicyStateException(
                    "Quotation has expired. Please generate a new quotation.");
            }

            throw new PolicyStateException(
                $"Quotation is currently in '{quotation.Status}' status and cannot be issued.");
        }

        if (startDate < DateTime.Today)
        {
            throw new ValidationException(
                "Policy start date cannot be earlier than today.");
        }

        int officerId = SessionManager.LinkedEntityId ?? 0;

        return _policyIssueRepository.IssueFromQuotation(
            quotationId,
            officerId,
            startDate);
    }

    public List<(int PolicyId, string PolicyNo, string ProductName,
                 decimal SumInsured, string Status, string CustomerName)>
        GetMyIssuedPolicies()
    {
        int officerId = SessionManager.LinkedEntityId ?? 0;

        return _policyIssueRepository.GetIssuedByOfficer(officerId);
    }

    // =========================
    // Nominee Management
    // =========================

    public int AddNominee(
        int policyId,
        string nomineeName,
        string relationship,
        decimal sharePercentage,
        DateTime dateOfBirth)
    {
        ValidationHelper.Name(nomineeName, "Nominee Name");
        ValidationHelper.NotEmpty(relationship, "Relationship");

        if (sharePercentage <= 0 || sharePercentage > 100)
        {
            throw new ValidationException(
                "Nominee share percentage must be between 1 and 100.");
        }

        ValidationHelper.DateOfBirth(dateOfBirth, 0);

        var existingNominees = _policyIssueRepository.GetNominees(policyId);

        decimal currentShare = existingNominees.Sum(n => n.Share);
        decimal totalShare = currentShare + sharePercentage;

        if (totalShare > 100)
        {
            throw new ValidationException(
                $"Total nominee share cannot exceed 100%. Current allocated share: {currentShare}%");
        }

        return _policyIssueRepository.AddNominee(
            policyId,
            nomineeName,
            relationship,
            sharePercentage,
            dateOfBirth);
    }

    public List<(int NomId, string Name, string Relation,
                 decimal Share, DateTime DOB)> GetNominees(int policyId)
    {
        return _policyIssueRepository.GetNominees(policyId);
    }

    public void DeleteNominee(int nomineeId)
    {
        if (nomineeId <= 0)
        {
            throw new ValidationException("Invalid nominee ID.");
        }

        _policyIssueRepository.DeleteNominee(nomineeId);
    }

    // =========================
    // Application Management
    // =========================

    public void RejectApplication(int quotationId, string rejectionReason)
    {
        var quotation = _quotationRepository.GetById(quotationId);

        if (quotation == null)
        {
            throw new RecordNotFoundException(
                $"Application with ID {quotationId} was not found.");
        }

        if (quotation.Status != "Pending")
        {
            throw new PolicyStateException(
                $"Application is already in '{quotation.Status}' status and cannot be rejected.");
        }

        ValidationHelper.NotEmpty(rejectionReason, "Rejection Reason");

        _policyIssueRepository.RejectApplication(
            quotationId,
            rejectionReason);
    }

    public List<(int Id, string RefNo, string CustomerName,
                 decimal SumInsured, decimal Premium,
                 string ProductName, DateTime? ExpiresAt,
                 string Status)> GetApplicationsByStatus(string status)
    {
        var applications =
            _policyIssueRepository.GetApplicationsByStatus(status);

        return applications
            .Select(application => (
                application.QuotationId,
                application.QuoteNo,
                application.CustomerName,
                application.SumInsured,
                application.TotalPremium,
                application.ProductName,
                application.ExpiresAt,
                application.Status))
            .ToList();
    }
}