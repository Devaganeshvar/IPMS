using IPMS.Core.Database;
using IPMS.Features.Refunds.Entities;

namespace IPMS.Features.Refunds.Repositories;

/// Repository for managing refund records.
public class RefundRepository : BaseRepository<Refund>
{
    public RefundRepository()
        : base("IMPS.REFUND", "refundID")
    {
    }

    protected override Refund Map(SqlDataReader reader) => new()
    {
        RefundId = Int(reader, "refundID"),
        Id = Int(reader, "refundID"),
        PolicyId = Int(reader, "policyID"),
        Amount = Dec(reader, "amount"),
        TotalAmount = Dec(reader, "totalAmount"),
        Status = Str(reader, "status"),
        Method = Str(reader, "method"),
        PaidAt = Dt(reader, "paidAt")
    };

    public List<Refund> GetByPolicy(int policyId)
    {
        return Query(
            "SELECT * FROM IMPS.REFUND WHERE policyID = @p",
            p => p.AddWithValue("@p", policyId));
    }

    public int Initiate(
        int policyId,
        decimal amount,
        string method,
        string? transactionId)
    {
        using var connection = DbConnection.GetConnection();

        using var command = new SqlCommand(
            "IMPS.usp_ProcessRefund",
            connection)
        {
            CommandType = CommandType.StoredProcedure
        };

        command.Parameters.AddWithValue("@policyID", policyId);
        command.Parameters.AddWithValue("@amount", amount);
        command.Parameters.AddWithValue("@nonRefundableComponents", 0);
        command.Parameters.AddWithValue("@method", method);
        command.Parameters.AddWithValue(
            "@transactionID",
            (object?)transactionId ?? DBNull.Value);

        using var reader = command.ExecuteReader();

        if (!reader.Read())
        {
            throw new Exception(
                "Refund initiation failed.");
        }

        return reader.GetInt32(0);
    }
}