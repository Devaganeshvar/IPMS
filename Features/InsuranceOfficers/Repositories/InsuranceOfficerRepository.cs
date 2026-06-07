using System.Data;
using Microsoft.Data.SqlClient;
using IPMS.Core.Database;
using IPMS.Features.InsuranceOfficers.Entities;

namespace IPMS.Features.InsuranceOfficers.Repositories;

public class InsuranceOfficerRepository : BaseRepository<InsuranceOfficer>
{
    public InsuranceOfficerRepository()
        : base("IMPS.INSURANCE_OFFICER", "officerID")
    {
    }

    protected override InsuranceOfficer Map(SqlDataReader reader)
    {
        return new InsuranceOfficer
        {
            OfficerId = Int(reader, "officerID"),
            Id = Int(reader, "officerID"),
            UserId = Int(reader, "userID"),
            FullName = Str(reader, "fullName"),
            Territory = Str(reader, "territory"),
            IrdaRegNo = Str(reader, "irdaRegNo"),
            LicenceExpiry = Dt(reader, "licenceExpiry"),
            JoiningDate = Dt(reader, "joiningDate"),
            IsSuspended = Bit(reader, "isOperationalRightsSuspended")
        };
    }

    public (int UserId, int OfficerId) Register(
        string fullName,
        string email,
        string passwordHash,
        string salt,
        string territory,
        string irdaRegNo,
        DateTime? licenceExpiry,
        DateTime? joiningDate)
    {
        using var connection = DbConnection.GetConnection();

        using var command = new SqlCommand(
            "IMPS.usp_RegisterInsuranceOfficer",
            connection);

        command.CommandType = CommandType.StoredProcedure;

        command.Parameters.AddWithValue("@fullName", fullName);
        command.Parameters.AddWithValue("@email", email.ToLower());
        command.Parameters.AddWithValue("@passwordHash", passwordHash);
        command.Parameters.AddWithValue("@salt", salt);
        command.Parameters.AddWithValue("@territory", territory);
        command.Parameters.AddWithValue("@irdaRegNo", irdaRegNo);
        command.Parameters.AddWithValue(
            "@licenceExpiry",
            (object?)licenceExpiry ?? DBNull.Value);

        command.Parameters.AddWithValue(
            "@joiningDate",
            (object?)joiningDate ?? DBNull.Value);

        using var reader = command.ExecuteReader();

        if (!reader.Read())
        {
            throw new Exception(
                "Insurance officer registration failed.");
        }

        return (
            reader.GetInt32(0),
            reader.GetInt32(1)
        );
    }

    public InsuranceOfficer? GetByUserId(int userId)
    {
        return Query(
            "SELECT * FROM IMPS.INSURANCE_OFFICER WHERE userID = @userId",
            parameters => parameters.AddWithValue("@userId", userId))
            .FirstOrDefault();
    }

    public void Suspend(int officerId)
    {
        Exec(
            "UPDATE IMPS.INSURANCE_OFFICER SET isOperationalRightsSuspended = 1 WHERE officerID = @officerId",
            parameters => parameters.AddWithValue("@officerId", officerId));
    }

    public void Reinstate(int officerId)
    {
        Exec(
            "UPDATE IMPS.INSURANCE_OFFICER SET isOperationalRightsSuspended = 0 WHERE officerID = @officerId",
            parameters => parameters.AddWithValue("@officerId", officerId));
    }

    public List<InsuranceOfficer> GetExpiring(int days)
    {
        return Query(
            @"SELECT *
              FROM IMPS.INSURANCE_OFFICER
              WHERE licenceExpiry BETWEEN GETDATE()
              AND DATEADD(DAY, @days, GETDATE())",
            parameters => parameters.AddWithValue("@days", days));
    }
}

// Backward compatibility alias
public class OfficerRepository : InsuranceOfficerRepository
{
}