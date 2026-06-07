using IPMS.Core.Exceptions;
using IPMS.Features.Policies.Repositories;

namespace IPMS.Features.Policies.Services;

public class PremiumService
{
    private readonly PremiumRepository _premiumRepository;
    private readonly PolicyRepository _policyRepository;

    public PremiumService(
        PremiumRepository premiumRepository,
        PolicyRepository policyRepository)
    {
        _premiumRepository = premiumRepository;
        _policyRepository = policyRepository;
    }

    public int PayPremium(
        int policyId,
        decimal amount,
        string paymentMode,
        string transactionReference)
    {
        var policy = GetValidPolicy(policyId);

        ValidatePaymentDetails(amount, paymentMode);

        transactionReference = GenerateTransactionReferenceIfMissing(
            transactionReference,
            policyId);

        return _premiumRepository.RecordPayment(
            policyId,
            amount,
            paymentMode,
            transactionReference);
    }

    public List<(int PayId, int PolicyId, decimal Amount,
                 string Mode, string TxnRef, DateTime PaidAt)>
        GetHistory(int policyId)
    {
        if (policyId <= 0)
            throw new ValidationException("Invalid Policy ID.");

        return _premiumRepository.GetByPolicy(policyId);
    }

    public List<(int PolicyId, string PolicyNo,
                 decimal RenewPremium, string Status,
                 DateTime DueDate)> GetPendingRenewals()
    {
        return _premiumRepository.GetPendingRenewals();
    }

    public void RenewPolicy(
        int policyId,
        string paymentMode,
        string transactionReference)
    {
        GetValidPolicy(policyId);

        if (!ValidationHelper.IsValidPaymentMode(paymentMode))
            throw new ValidationException(
                "Invalid payment mode. Use: NetBanking, UPI, Card, NEFT.");

        _premiumRepository.ProcessRenewal(
            policyId,
            paymentMode,
            transactionReference);
    }

    public decimal GetDuePremium(int policyId)
    {
        return _premiumRepository.GetDuePremium(policyId);
    }

    #region Private Helpers

    private dynamic GetValidPolicy(int policyId)
    {
        var policy = _policyRepository.GetById(policyId);

        if (policy == null)
            throw new RecordNotFoundException(
                $"Policy #{policyId} not found.");

        if (policy.Status == "Cancelled")
            throw new PolicyStateException(
                "This policy has been cancelled and cannot accept payments.");

        return policy;
    }

    private static void ValidatePaymentDetails(
        decimal amount,
        string paymentMode)
    {
        ValidationHelper.Positive(amount, "Payment Amount");
        ValidationHelper.NotEmpty(paymentMode, "Payment Mode");

        if (!ValidationHelper.IsValidPaymentMode(paymentMode))
        {
            throw new ValidationException(
                "Invalid payment mode. Use: NetBanking, UPI, Card, NEFT.");
        }
    }

    private static string GenerateTransactionReferenceIfMissing(
        string transactionReference,
        int policyId)
    {
        if (!string.IsNullOrWhiteSpace(transactionReference))
            return transactionReference;

        return $"TXN-{DateTime.Now:yyyyMMddHHmmss}-{policyId}";
    }

    #endregion
}