using System.Data;
using Microsoft.Data.SqlClient;
using IPMS.Core.Database;

namespace IPMS.Features.Claims.Repositories;

public class ClaimSettleRepository
{
    public void Settle(int claimId, decimal netPayable, int officerId)
    {
        using var connection = DbConnection.GetConnection();

        using (var updateCommand = new SqlCommand(
            "UPDATE IMPS.CLAIM SET netPayable = @netPayable WHERE claimID = @claimId",
            connection))
        {
            updateCommand.Parameters.AddWithValue("@netPayable", netPayable);
            updateCommand.Parameters.AddWithValue("@claimId", claimId);

            updateCommand.ExecuteNonQuery();
        }

        using var settleCommand = new SqlCommand(
            "IMPS.usp_SettleClaim",
            connection)
        {
            CommandType = CommandType.StoredProcedure
        };

        settleCommand.Parameters.AddWithValue("@claimID", claimId);
        settleCommand.Parameters.AddWithValue("@officerID", officerId);

        settleCommand.ExecuteNonQuery();
    }

    public void Close(int claimId)
    {
        using var connection = DbConnection.GetConnection();

        using var command = new SqlCommand(
            "UPDATE IMPS.CLAIM SET status = 'Closed' WHERE claimID = @claimId AND status = 'Settled'",
            connection);

        command.Parameters.AddWithValue("@claimId", claimId);

        int rowsAffected = command.ExecuteNonQuery();

        if (rowsAffected == 0)
        {
            throw new Exception("Claim must be in 'Settled' state to close.");
        }
    }

    public List<(int ClaimId, string ClaimNo, string Status, decimal NetPayable, DateTime? SettledAt)>
        GetSettledClaims()
    {
        var claims = new List<(int, string, string, decimal, DateTime?)>();

        using var connection = DbConnection.GetConnection();

        using var command = new SqlCommand(
            @"SELECT claimID,
                     claimNo,
                     status,
                     ISNULL(netPayable, 0),
                     settledAt
              FROM IMPS.CLAIM
              WHERE status IN ('Approved', 'Settled', 'Closed')
              ORDER BY claimID DESC",
            connection);

        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            claims.Add((
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetDecimal(3),
                reader.IsDBNull(4) ? null : reader.GetDateTime(4)
            ));
        }

        return claims;
    }
}