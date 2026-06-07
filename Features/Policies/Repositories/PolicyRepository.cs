using System.Data;
using Microsoft.Data.SqlClient;
using IPMS.Core.Database;
using IPMS.Features.Policies.Entities;

namespace IPMS.Features.Policies.Repositories;

public class PolicyRepository : BaseRepository<Policy>
{
    public PolicyRepository()
        : base("IMPS.POLICY", "policyID")
    {
    }

    protected override Policy Map(SqlDataReader reader)
    {
        return new Policy
        {
            PolicyId = Int(reader, "policyID"),
            Id = Int(reader, "policyID"),
            PolicyNo = Str(reader, "policyNo"),
            CustomerId = Int(reader, "customerID"),
            OfficerId = Int(reader, "officerID"),
            ProductId = Int(reader, "productID"),
            Status = Str(reader, "status"),
            SumInsured = Dec(reader, "sumInsured"),
            TotalPremium = Dec(reader, "totalPremium"),
            StartDate = Dt(reader, "startDate") ?? DateTime.Today,
            EndDate = Dt(reader, "endDate") ?? DateTime.Today.AddYears(1)
        };
    }

    public List<Policy> GetByCustomer(int customerId)
    {
        return Query(
            "SELECT * FROM IMPS.POLICY WHERE customerID = @customerId ORDER BY policyID DESC",
            parameters => parameters.AddWithValue("@customerId", customerId));
    }

    public List<Policy> Search(string searchText)
    {
        return Query(
            "SELECT * FROM IMPS.POLICY WHERE policyNo LIKE @search OR status LIKE @search",
            parameters => parameters.AddWithValue("@search", $"%{searchText}%"));
    }

    public void Cancel(int policyId, string reason)
    {
        Exec(
            "UPDATE IMPS.POLICY SET status = 'Cancelled' WHERE policyID = @policyId",
            parameters => parameters.AddWithValue("@policyId", policyId));
    }
}

public class ProductRepository : BaseRepository<Product>
{
    public ProductRepository()
        : base("IMPS.PRODUCT", "productID")
    {
    }

    protected override Product Map(SqlDataReader reader)
    {
        return new Product
        {
            ProductId = Int(reader, "productID"),
            Id = Int(reader, "productID"),
            ProductName = Str(reader, "productName"),
            ProductLine = Str(reader, "productLine"),
            Description = Str(reader, "description"),
            MinEntryAge = Int(reader, "minEntryAge"),
            MaxEntryAge = Int(reader, "maxEntryAge"),
            MinSumInsured = Dec(reader, "minSumInsured"),
            MaxSumInsured = Dec(reader, "maxSumInsured"),
            BasePremiumRate = Dec(reader, "basePremiumRate"),
            GstRate = Dec(reader, "gstRate"),
            FreeLookDays = Int(reader, "freeLookDays"),
            IsActive = Bit(reader, "isActive")
        };
    }

    public int Add(Product product)
    {
        using var connection = DbConnection.GetConnection();

        string query = @"
            INSERT INTO IMPS.PRODUCT
            (
                productName,
                productLine,
                description,
                minEntryAge,
                maxEntryAge,
                minSumInsured,
                maxSumInsured,
                basePremiumRate,
                gstRate,
                freeLookDays,
                isActive
            )
            OUTPUT INSERTED.productID
            VALUES
            (
                @productName,
                @productLine,
                @description,
                @minEntryAge,
                @maxEntryAge,
                @minSumInsured,
                @maxSumInsured,
                @basePremiumRate,
                @gstRate,
                @freeLookDays,
                1
            )";

        using var command = new SqlCommand(query, connection);

        command.Parameters.AddWithValue("@productName", product.ProductName);
        command.Parameters.AddWithValue("@productLine", product.ProductLine);
        command.Parameters.AddWithValue("@description", product.Description);
        command.Parameters.AddWithValue("@minEntryAge", product.MinEntryAge);
        command.Parameters.AddWithValue("@maxEntryAge", product.MaxEntryAge);
        command.Parameters.AddWithValue("@minSumInsured", product.MinSumInsured);
        command.Parameters.AddWithValue("@maxSumInsured", product.MaxSumInsured);
        command.Parameters.AddWithValue("@basePremiumRate", product.BasePremiumRate);
        command.Parameters.AddWithValue("@gstRate", product.GstRate);
        command.Parameters.AddWithValue("@freeLookDays", product.FreeLookDays);

        return (int)(command.ExecuteScalar() ?? -1);
    }

    public void Deactivate(int productId)
    {
        Exec(
            "UPDATE IMPS.PRODUCT SET isActive = 0 WHERE productID = @productId",
            parameters => parameters.AddWithValue("@productId", productId));
    }

    public List<Product> GetActive()
    {
        return Query(
            "SELECT * FROM IMPS.PRODUCT WHERE isActive = 1 ORDER BY productLine");
    }
}

public class QuotationRepository : BaseRepository<Quotation>
{
    public QuotationRepository()
        : base("IMPS.QUOTATION", "quotationID")
    {
    }

    protected override Quotation Map(SqlDataReader reader)
    {
        return new Quotation
        {
            QuotationId = Int(reader, "quotationID"),
            Id = Int(reader, "quotationID"),
            QuoteNo = Str(reader, "quoteNo"),
            CustomerId = Int(reader, "customerID"),
            ProductId = Int(reader, "productID"),
            QuoteDate = Dt(reader, "quoteDate") ?? DateTime.Today,
            BasePremium = Dec(reader, "basePremium"),
            GstAmount = Dec(reader, "gstAmount"),
            TotalPremium = Dec(reader, "totalPremium"),
            SumInsured = Dec(reader, "sumInsured"),
            Tenure = Int(reader, "tenure"),
            RiderAmount = Dec(reader, "riderAmount"),
            LoadingAmount = Dec(reader, "loadingAmount"),
            NcbDiscount = Dec(reader, "ncbDiscount"),
            ExpiresAt = Dt(reader, "expiresAt"),
            Status = Str(reader, "status")
        };
    }

    public (int QuotationId, string QuoteNo, decimal TotalPremium, DateTime ExpiryDate)
        Generate(
            int customerId,
            int productId,
            decimal sumInsured,
            int tenure,
            decimal riderAmount,
            decimal loadingAmount,
            decimal ncbDiscount)
    {
        using var connection = DbConnection.GetConnection();

        using var command = new SqlCommand(
            "IMPS.usp_GenerateQuotation",
            connection);

        command.CommandType = CommandType.StoredProcedure;

        command.Parameters.AddWithValue("@customerID", customerId);
        command.Parameters.AddWithValue("@productID", productId);
        command.Parameters.AddWithValue("@sumInsured", sumInsured);
        command.Parameters.AddWithValue("@tenure", tenure);
        command.Parameters.AddWithValue("@riderAmount", riderAmount);
        command.Parameters.AddWithValue("@loadingAmount", loadingAmount);
        command.Parameters.AddWithValue("@ncbDiscount", ncbDiscount);

        using var reader = command.ExecuteReader();

        if (!reader.Read())
        {
            throw new Exception("Quotation generation failed.");
        }

        return (
            reader.GetInt32(0),
            reader.GetString(1),
            reader.GetDecimal(2),
            reader.GetDateTime(3)
        );
    }

    public List<Quotation> GetByCustomer(int customerId)
    {
        return Query(
            "SELECT * FROM IMPS.QUOTATION WHERE customerID = @customerId ORDER BY quoteDate DESC",
            parameters => parameters.AddWithValue("@customerId", customerId));
    }

    public List<Quotation> GetByCust(int customerId)
    {
        return GetByCustomer(customerId);
    }
}
