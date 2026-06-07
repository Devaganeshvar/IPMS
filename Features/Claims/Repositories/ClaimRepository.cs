using System.Data;
using Microsoft.Data.SqlClient;
using IPMS.Core.Database;
using IPMS.Features.Claims.Entities;

namespace IPMS.Features.Claims.Repositories;

public class ClaimRepository : BaseRepository<Claim>
{
    public ClaimRepository()
        : base("IMPS.CLAIM", "claimID")
    {
    }

    protected override Claim Map(SqlDataReader reader)
    {
        return new Claim
        {
            Id = Int(reader, "claimID"),
            ClaimId = Int(reader, "claimID"),
            ClaimNo = Str(reader, "claimNo"),
            PolicyId = Int(reader, "policyID"),
            ClaimType = Str(reader, "claimType"),
            LossDate = Dt(reader, "lossDate") ?? DateTime.Today,
            LossDescription = Str(reader, "lossDescription"),
            EstimatedValue = Dec(reader, "estimatedValue"),
            Status = Str(reader, "status"),
            NetPayable = Dt(reader, "settledAt") == null
                ? null
                : Dec(reader, "netPayable"),
            CreatedAt = Dt(reader, "registeredAt") ?? DateTime.Now
        };
    }

    public List<Claim> GetByPolicy(int policyId)
    {
        return Query(
            "SELECT * FROM IMPS.CLAIM WHERE policyID = @policyId ORDER BY claimID DESC",
            parameters => parameters.AddWithValue("@policyId", policyId));
    }

    public List<Claim> Search(string keyword)
    {
        return Query(
            "SELECT * FROM IMPS.CLAIM WHERE claimNo LIKE @search OR status LIKE @search",
            parameters => parameters.AddWithValue("@search", $"%{keyword}%"));
    }

    public int Submit(
        int policyId,
        string claimType,
        DateTime lossDate,
        string lossDescription,
        decimal estimatedValue)
    {
        using var connection = DbConnection.GetConnection();

        using var command = new SqlCommand(
            "IMPS.usp_SubmitClaim",
            connection)
        {
            CommandType = CommandType.StoredProcedure
        };

        command.Parameters.AddWithValue("@policyID", policyId);
        command.Parameters.AddWithValue("@claimType", claimType);
        command.Parameters.AddWithValue("@lossDate", lossDate);
        command.Parameters.AddWithValue("@lossDescription", lossDescription);
        command.Parameters.AddWithValue("@estimatedValue", estimatedValue);

        using var reader = command.ExecuteReader();

        if (!reader.Read())
        {
            throw new Exception("Claim submission failed.");
        }

        return reader.GetInt32(0);
    }

    public void Approve(int claimId, int officerId)
    {
        using var connection = DbConnection.GetConnection();

        using var command = new SqlCommand(
            "IMPS.usp_ApproveClaim",
            connection)
        {
            CommandType = CommandType.StoredProcedure
        };

        command.Parameters.AddWithValue("@claimID", claimId);
        command.Parameters.AddWithValue("@officerID", officerId);

        command.ExecuteNonQuery();
    }

    public void Reject(int claimId, int officerId, string rejectionReason)
    {
        using var connection = DbConnection.GetConnection();

        using var command = new SqlCommand(
            "IMPS.usp_RejectClaim",
            connection)
        {
            CommandType = CommandType.StoredProcedure
        };

        command.Parameters.AddWithValue("@claimID", claimId);
        command.Parameters.AddWithValue("@officerID", officerId);
        command.Parameters.AddWithValue("@rejectionReason", rejectionReason);

        command.ExecuteNonQuery();
    }
}