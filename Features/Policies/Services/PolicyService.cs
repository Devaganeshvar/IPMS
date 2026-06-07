using IPMS.Core;
using IPMS.Core.Exceptions;
using IPMS.Core.Records;
using IPMS.Features.Policies.Entities;
using IPMS.Features.Policies.Repositories;

namespace IPMS.Features.Policies.Services;

public class PolicyService
{
    private readonly PolicyRepository _polRepo;
    private readonly ProductRepository _proRepo;
    private readonly QuotationRepository _qRepo;

    // EVENT HANDLER
    public event EventHandler<PolicyStatusChangedEventArgs>? PolicyStatusChanged;

    public PolicyService(
        PolicyRepository polRepo,
        ProductRepository proRepo,
        QuotationRepository qRepo)
    {
        _polRepo = polRepo;
        _proRepo = proRepo;
        _qRepo = qRepo;
    }

    #region Product Operations

    public int AddProduct(
        string name,
        string line,
        string desc,
        int minAge,
        int maxAge,
        decimal minSumInsured,
        decimal maxSumInsured,
        decimal premiumRate)
    {
        ValidationHelper.NotEmpty(name, "Product Name");

        if (minAge >= maxAge)
            throw new ValidationException(
                "Minimum age must be less than maximum age.");

        if (minSumInsured >= maxSumInsured)
            throw new ValidationException(
                "Minimum Sum Insured must be less than Maximum Sum Insured.");

        ValidationHelper.Positive(
            premiumRate,
            "Premium Rate");

        return _proRepo.Add(new Product
        {
            ProductName = name,
            ProductLine = line,
            Description = desc,
            MinEntryAge = minAge,
            MaxEntryAge = maxAge,
            MinSumInsured = minSumInsured,
            MaxSumInsured = maxSumInsured,
            BasePremiumRate = premiumRate
        });
    }

    public Product GetProduct(int productId)
    {
        return _proRepo.GetById(productId)
            ?? throw new RecordNotFoundException(
                $"Product #{productId} not found.");
    }

    public List<Product> AllProducts()
        => _proRepo.GetAll();

    public List<Product> ActiveProducts()
        => _proRepo.GetActive();

    public void DeactivateProduct(int productId)
    {
        GetProduct(productId);
        _proRepo.Deactivate(productId);
    }

    #endregion

    #region Quotation Operations

    public (int Id, string QuoteNo, decimal Total, DateTime ExpiryDate)
        GenerateQuotation(
            int customerId,
            int productId,
            decimal sumInsured,
            int tenureYears,
            decimal riderAmount = 0,
            decimal loadingPercent = 0,
            decimal ncbDiscount = 0)
    {
        var product = GetProduct(productId);

        if (!product.IsActive)
            throw new ValidationException(
                "Selected product is not available.");

        if (sumInsured < product.MinSumInsured ||
            sumInsured > product.MaxSumInsured)
        {
            throw new ValidationException(
                $"Sum Insured must be between " +
                $"{product.MinSumInsured:N2} and {product.MaxSumInsured:N2}");
        }

        if (tenureYears < 1 || tenureYears > 30)
            throw new ValidationException(
                "Tenure must be between 1 and 30 years.");

        var premium = ComputePremium(
            sumInsured,
            product.BasePremiumRate,
            tenureYears,
            riderAmount,
            loadingPercent,
            ncbDiscount);

        return _qRepo.Generate(
            customerId,
            productId,
            sumInsured,
            tenureYears,
            riderAmount,
            premium.LoadingAmount.Amount,
            ncbDiscount);
    }

    public Quotation GetQuotation(int quotationId)
    {
        return _qRepo.GetById(quotationId)
            ?? throw new RecordNotFoundException(
                $"Quotation #{quotationId} not found.");
    }

    public List<Quotation> GetCustomerQuotations(int customerId)
        => _qRepo.GetByCust(customerId);

    #endregion

    #region Policy Operations

    public Policy? GetPolicy(int policyId)
        => _polRepo.GetById(policyId);

    public List<Policy> GetCustomerPolicies(int customerId)
        => _polRepo.GetByCustomer(customerId);

    public List<Policy> AllPolicies()
        => _polRepo.GetAll();

    public List<Policy> SearchPolicies(string keyword)
        => _polRepo.Search(keyword);

    public void CancelPolicy(int policyId, string actor)
    {
        var policy = _polRepo.GetById(policyId)
            ?? throw new RecordNotFoundException(
                $"Policy #{policyId} not found.");

        if (policy.Status == "Cancelled")
            throw new PolicyStateException(
                "Policy is already cancelled.");

        _polRepo.Cancel(policyId, "User Cancelled");

        PolicyStatusChanged?.Invoke(
            this,
            new PolicyStatusChangedEventArgs
            {
                PolicyId = policyId,
                OldStatus = policy.Status,
                NewStatus = "Cancelled",
                Actor = actor
            });
    }

    #endregion

    #region Premium Engine

    public static PremiumSummaryDto ComputePremium(
        decimal sumInsured,
        decimal rate,
        int years,
        decimal riderAmount = 0,
        decimal loadingPercent = 0,
        decimal ncbDiscount = 0)
    {
        if (loadingPercent > 100)
            throw new ValidationException(
                "Loading percentage cannot exceed 100%.");

        Money basePremium =
            new(Math.Round(sumInsured * rate * years, 2));

        Money loading =
            new(Math.Round(
                basePremium.Amount * loadingPercent / 100m, 2));

        Money rider =
            new(riderAmount);

        Money ncd =
            new(ncbDiscount);

        Money taxableAmount =
            basePremium + rider + loading - ncd;

        Money cgst =
            new(Math.Round(
                taxableAmount.Amount * 0.09m, 2));

        Money sgst =
            new(Math.Round(
                taxableAmount.Amount * 0.09m, 2));

        Money total =
            taxableAmount + cgst + sgst;

        return new PremiumSummaryDto(
            basePremium,
            rider,
            loading,
            ncd,
            cgst,
            sgst,
            total);
    }

    public static void DisplayPremium(PremiumSummaryDto premium)
    {
        Console.WriteLine();

        ConsoleHelper.SubHeader("Premium Breakup");

        Console.WriteLine(
            $"{"Base Premium",-20}: {premium.BasePremium}");

        Console.WriteLine(
            $"{"Rider Amount",-20}: {premium.RiderAmount}");

        Console.WriteLine(
            $"{"Loading",-20}: {premium.LoadingAmount}");

        Console.WriteLine(
            $"{"NCD Discount",-20}: -{premium.NcdDiscount}");

        Console.WriteLine(
            $"{"CGST (9%)",-20}: {premium.Cgst}");

        Console.WriteLine(
            $"{"SGST (9%)",-20}: {premium.Sgst}");

        Console.ForegroundColor = ConsoleColor.Green;

        Console.WriteLine(
            $"{"TOTAL PAYABLE",-20}: {premium.TotalPayable}");

        Console.ResetColor();

        Console.WriteLine();
    }

    #endregion
}