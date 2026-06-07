using System.Data;
using Microsoft.Data.SqlClient;
using IPMS.Core.Database;
using IPMS.Features.Policies.Entities;

namespace IPMS.Features.Policies.Repositories;

public class PolicyIssueRepository
{
    public int IssueFromQuotation(
        int quotationId,
        int officerId,
        DateTime startDate)
    {
        using var connection = DbConnection.GetConnection();

        int tenure = GetQuotationTenure(connection, quotationId);

        DateTime endDate = startDate.AddYears(tenure);

        using var command = new SqlCommand(
            "IMPS.usp_CreatePolicy",
            connection);

        command.CommandType = CommandType.StoredProcedure;

        command.Parameters.AddWithValue("@quotationID", quotationId);
        command.Parameters.AddWithValue("@officerID", officerId);
        command.Parameters.AddWithValue("@startDate", startDate);
        command.Parameters.AddWithValue("@endDate", endDate);

        using var reader = command.ExecuteReader();

        if (!reader.Read())
        {
            throw new Exception("Policy issuance failed.");
        }

        return reader.GetInt32(0);
    }

    public List<Quotation> GetPendingQuotations()
    {
        var quotations = new List<Quotation>();

        using var connection = DbConnection.GetConnection();

        string query = @"
            SELECT q.*,
                   cu.firstName + ' ' + cu.lastName AS customerName
            FROM IMPS.QUOTATION q
            JOIN IMPS.POLICYHOLDER cu
                ON cu.customerID = q.customerID
            WHERE q.status = 'Pending'
              AND q.expiresAt > GETDATE()
            ORDER BY q.quoteDate DESC";

        using var command = new SqlCommand(query, connection);

        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            quotations.Add(new Quotation
            {
                QuotationId = reader.GetInt32(reader.GetOrdinal("quotationID")),
                QuoteNo = reader.IsDBNull(reader.GetOrdinal("quoteNo"))
                    ? string.Empty
                    : reader.GetString(reader.GetOrdinal("quoteNo")),

                CustomerId = reader.GetInt32(reader.GetOrdinal("customerID")),
                ProductId = reader.GetInt32(reader.GetOrdinal("productID")),
                SumInsured = reader.GetDecimal(reader.GetOrdinal("sumInsured")),
                TotalPremium = reader.GetDecimal(reader.GetOrdinal("totalPremium")),
                Tenure = reader.GetInt32(reader.GetOrdinal("tenure")),

                ExpiresAt = reader.IsDBNull(reader.GetOrdinal("expiresAt"))
                    ? null
                    : reader.GetDateTime(reader.GetOrdinal("expiresAt")),

                Status = "Pending"
            });
        }

        return quotations;
    }

    public List<(
        int PolicyId,
        string PolicyNo,
        string ProductName,
        decimal SumInsured,
        string Status,
        string CustomerName)>
        GetIssuedByOfficer(int officerId)
    {
        var policies = new List<(
            int,
            string,
            string,
            decimal,
            string,
            string)>();

        using var connection = DbConnection.GetConnection();

        string query = @"
            SELECT
                p.policyID,
                p.policyNo,
                pr.productName,
                p.sumInsured,
                p.status,
                ph.firstName + ' ' + ph.lastName AS customerName
            FROM IMPS.POLICY p
            JOIN IMPS.PRODUCT pr
                ON pr.productID = p.productID
            JOIN IMPS.POLICYHOLDER ph
                ON ph.customerID = p.customerID
            WHERE p.officerID = @officerId
            ORDER BY p.policyID DESC";

        using var command = new SqlCommand(query, connection);

        command.Parameters.AddWithValue("@officerId", officerId);

        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            policies.Add((
                reader.GetInt32(0),
                reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                reader.IsDBNull(3) ? 0m : reader.GetDecimal(3),
                reader.IsDBNull(4) ? string.Empty : reader.GetString(4),
                reader.IsDBNull(5) ? string.Empty : reader.GetString(5)
            ));
        }

        return policies;
    }

    public int AddNominee(
        int policyId,
        string nomineeName,
        string relationship,
        decimal sharePercentage,
        DateTime dateOfBirth)
    {
        using var connection = DbConnection.GetConnection();

        string query = @"
            INSERT INTO IMPS.NOMINEE
            (
                policyID,
                fullName,
                relationship,
                sharePercent,
                dateOfBirth
            )
            OUTPUT INSERTED.nomineeID
            VALUES
            (
                @policyId,
                @name,
                @relationship,
                @share,
                @dob
            )";

        using var command = new SqlCommand(query, connection);

        command.Parameters.AddWithValue("@policyId", policyId);
        command.Parameters.AddWithValue("@name", nomineeName);
        command.Parameters.AddWithValue("@relationship", relationship);
        command.Parameters.AddWithValue("@share", sharePercentage);
        command.Parameters.AddWithValue("@dob", dateOfBirth);

        return (int)(command.ExecuteScalar() ?? -1);
    }

    public List<(int NomineeId, string Name, string Relationship, decimal Share, DateTime DateOfBirth)>
        GetNominees(int policyId)
    {
        var nominees = new List<(
            int,
            string,
            string,
            decimal,
            DateTime)>();

        using var connection = DbConnection.GetConnection();

        using var command = new SqlCommand(
            @"SELECT nomineeID,
                     fullName,
                     relationship,
                     sharePercent,
                     dateOfBirth
              FROM IMPS.NOMINEE
              WHERE policyID = @policyId",
            connection);

        command.Parameters.AddWithValue("@policyId", policyId);

        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            nominees.Add((
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetDecimal(3),
                reader.IsDBNull(4)
                    ? DateTime.Today
                    : reader.GetDateTime(4)
            ));
        }

        return nominees;
    }

    public void DeleteNominee(int nomineeId)
    {
        using var connection = DbConnection.GetConnection();

        using var command = new SqlCommand(
            "DELETE FROM IMPS.NOMINEE WHERE nomineeID = @nomineeId",
            connection);

        command.Parameters.AddWithValue("@nomineeId", nomineeId);

        command.ExecuteNonQuery();
    }

    public void RejectApplication(
        int quotationId,
        string reason)
    {
        using var connection = DbConnection.GetConnection();

        using var command = new SqlCommand(
            @"UPDATE IMPS.QUOTATION
              SET status = 'Rejected'
              WHERE quotationID = @quotationId",
            connection);

        command.Parameters.AddWithValue("@quotationId", quotationId);

        command.ExecuteNonQuery();
    }

    public List<(
        int QuotationId,
        string QuoteNo,
        string CustomerName,
        decimal SumInsured,
        decimal TotalPremium,
        string ProductName,
        DateTime? ExpiresAt,
        string Status)>
        GetApplicationsByStatus(string status)
    {
        var applications = new List<(
            int,
            string,
            string,
            decimal,
            decimal,
            string,
            DateTime?,
            string)>();

        using var connection = DbConnection.GetConnection();

        string query;

        if (status.Equals("approved", StringComparison.OrdinalIgnoreCase))
        {
            query = @"
                SELECT
                    p.policyID,
                    p.policyNo,
                    ph.firstName + ' ' + ph.lastName,
                    p.sumInsured,
                    p.totalPremium,
                    pr.productName,
                    NULL,
                    p.status
                FROM IMPS.POLICY p
                JOIN IMPS.POLICYHOLDER ph
                    ON ph.customerID = p.customerID
                JOIN IMPS.PRODUCT pr
                    ON pr.productID = p.productID
                WHERE p.status = 'Active'
                ORDER BY p.policyID DESC";
        }
        else
        {
            query = @"
                SELECT
                    q.quotationID,
                    q.quoteNo,
                    ph.firstName + ' ' + ph.lastName,
                    q.sumInsured,
                    q.totalPremium,
                    pr.productName,
                    q.expiresAt,
                    q.status
                FROM IMPS.QUOTATION q
                JOIN IMPS.POLICYHOLDER ph
                    ON ph.customerID = q.customerID
                JOIN IMPS.PRODUCT pr
                    ON pr.productID = q.productID
                WHERE q.status = @status
                ORDER BY q.quotationID DESC";
        }

        using var command = new SqlCommand(query, connection);

        if (!status.Equals("approved", StringComparison.OrdinalIgnoreCase))
        {
            command.Parameters.AddWithValue("@status", status);
        }

        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            applications.Add((
                reader.GetInt32(0),
                reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                reader.IsDBNull(3) ? 0m : reader.GetDecimal(3),
                reader.IsDBNull(4) ? 0m : reader.GetDecimal(4),
                reader.IsDBNull(5) ? string.Empty : reader.GetString(5),
                reader.IsDBNull(6) ? null : reader.GetDateTime(6),
                reader.IsDBNull(7) ? string.Empty : reader.GetString(7)
            ));
        }

        return applications;
    }

    private static int GetQuotationTenure(
        SqlConnection connection,
        int quotationId)
    {
        using var command = new SqlCommand(
            "SELECT tenure FROM IMPS.QUOTATION WHERE quotationID = @quotationId",
            connection);

        command.Parameters.AddWithValue("@quotationId", quotationId);

        object? result = command.ExecuteScalar();

        if (result == null || result == DBNull.Value)
        {
            return 1;
        }

        return Convert.ToInt32(result);
    }
}