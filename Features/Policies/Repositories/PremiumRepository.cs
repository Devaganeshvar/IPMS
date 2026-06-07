using System.Data;
using Microsoft.Data.SqlClient;
using IPMS.Core.Database;

namespace IPMS.Features.Policies.Repositories;

public class PremiumRepository
{
    public int RecordPayment(
        int policyId,
        decimal amount,
        string paymentMode,
        string transactionReference)
    {
        using var connection = DbConnection.GetConnection();

        int premiumId = GetDuePremiumId(policyId);

        if (premiumId <= 0)
        {
            throw new Exception(
                "No due or overdue premium record found for this policy.");
        }

        using (var command = new SqlCommand("IMPS.usp_PayPremium", connection))
        {
            command.CommandType = CommandType.StoredProcedure;

            command.Parameters.AddWithValue("@policyID", policyId);
            command.Parameters.AddWithValue("@premiumID", premiumId);
            command.Parameters.AddWithValue("@amount", amount);
            command.Parameters.AddWithValue("@mode", paymentMode);
            command.Parameters.AddWithValue("@transactionID", transactionReference);
            command.Parameters.AddWithValue("@receiptPath", DBNull.Value);

            command.ExecuteNonQuery();
        }

        using (var paymentCommand = new SqlCommand(
            @"SELECT TOP 1 paymentID
              FROM IMPS.PAYMENT
              WHERE policyID = @policyId
                AND transactionID = @transactionId
              ORDER BY paymentID DESC",
            connection))
        {
            paymentCommand.Parameters.AddWithValue("@policyId", policyId);
            paymentCommand.Parameters.AddWithValue("@transactionId", transactionReference);

            object? result = paymentCommand.ExecuteScalar();

            return result == null
                ? -1
                : Convert.ToInt32(result);
        }
    }

    public List<(int PayId, int PolicyId, decimal Amount, string Mode,
                 string TxnRef, DateTime PaidAt)> GetByPolicy(int policyId)
    {
        var payments = new List<(int, int, decimal, string, string, DateTime)>();

        using var connection = DbConnection.GetConnection();

        string query = @"
            SELECT paymentID,
                   policyID,
                   totalAmount,
                   mode,
                   transactionID,
                   paidAt
            FROM IMPS.PAYMENT
            WHERE policyID = @policyId
            ORDER BY paidAt DESC";

        using var command = new SqlCommand(query, connection);

        command.Parameters.AddWithValue("@policyId", policyId);

        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            payments.Add((
                reader.GetInt32(0),
                reader.GetInt32(1),
                reader.GetDecimal(2),
                reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                reader.IsDBNull(4) ? string.Empty : reader.GetString(4),
                reader.IsDBNull(5) ? DateTime.Now : reader.GetDateTime(5)
            ));
        }

        return payments;
    }

    public List<(int PolicyId, string PolicyNo, decimal RenewPremium,
                 string Status, DateTime DueDate)> GetPendingRenewals()
    {
        var renewals = new List<(int, string, decimal, string, DateTime)>();

        using var connection = DbConnection.GetConnection();

        string query = @"
            SELECT r.policyID,
                   p.policyNo,
                   r.renewPremium,
                   r.status,
                   r.renewalDate
            FROM IMPS.RENEWAL r
            INNER JOIN IMPS.POLICY p
                ON p.policyID = r.policyID
            WHERE r.status = 'Pending'
            ORDER BY r.renewalDate";

        using var command = new SqlCommand(query, connection);

        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            renewals.Add((
                reader.GetInt32(0),
                reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                reader.IsDBNull(2) ? 0m : reader.GetDecimal(2),
                reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                reader.IsDBNull(4) ? DateTime.Today : reader.GetDateTime(4)
            ));
        }

        return renewals;
    }

    public void ProcessRenewal(
        int policyId,
        string paymentMode,
        string transactionReference)
    {
        using var connection = DbConnection.GetConnection();

        decimal renewalAmount = GetDuePremium(policyId);

        using var command = new SqlCommand(
            "IMPS.usp_RenewPolicy",
            connection);

        command.CommandType = CommandType.StoredProcedure;

        command.Parameters.AddWithValue("@policyID", policyId);
        command.Parameters.AddWithValue("@renewPremium", renewalAmount);
        command.Parameters.AddWithValue("@ncdEligible", false);
        command.Parameters.AddWithValue("@ncdDiscount", 0m);

        command.ExecuteNonQuery();
    }

    public decimal GetDuePremium(int policyId)
    {
        using var connection = DbConnection.GetConnection();

        string query = @"
            SELECT ISNULL(r.renewPremium, p.totalPremium)
            FROM IMPS.POLICY p
            LEFT JOIN IMPS.RENEWAL r
                ON r.policyID = p.policyID
               AND r.status = 'Pending'
            WHERE p.policyID = @policyId";

        using var command = new SqlCommand(query, connection);

        command.Parameters.AddWithValue("@policyId", policyId);

        object? result = command.ExecuteScalar();

        if (result == null || result == DBNull.Value)
        {
            return 0m;
        }

        return Convert.ToDecimal(result);
    }

    private static int GetDuePremiumId(int policyId)
    {
        using var connection = DbConnection.GetConnection();

        string query = @"
            SELECT TOP 1 premiumID
            FROM IMPS.PREMIUM
            WHERE policyID = @policyId
              AND status IN ('Due', 'Overdue')
            ORDER BY dueDate";

        using var command = new SqlCommand(query, connection);

        command.Parameters.AddWithValue("@policyId", policyId);

        object? result = command.ExecuteScalar();

        if (result == null || result == DBNull.Value)
        {
            return -1;
        }

        return Convert.ToInt32(result);
    }
}