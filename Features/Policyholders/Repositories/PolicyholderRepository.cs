using IPMS.Core.Database;
using IPMS.Features.Policyholders.Entities;

namespace IPMS.Features.Policyholders.Repositories;

/// Repository for managing policyholder data.
public class PolicyholderRepository : BaseRepository<Policyholder>
{
    public PolicyholderRepository()
        : base("IMPS.POLICYHOLDER", "customerID")
    {
    }

    protected override Policyholder Map(SqlDataReader reader) => new()
    {
        CustomerId = Int(reader, "customerID"),
        Id = Int(reader, "customerID"),
        UserId = Int(reader, "userID"),
        FirstName = Str(reader, "firstName"),
        LastName = Str(reader, "lastName"),
        DOB = Dt(reader, "DOB") ?? DateTime.Now.AddYears(-25),
        Mobile = Str(reader, "mobile"),
        Address = Str(reader, "address"),
        Email = Str(reader, "email"),
        IsActive = Bit(reader, "isActive"),
        CreatedAt = Dt(reader, "createdAt") ?? DateTime.Now
    };

    public (int uid, int cid) Register(
        string firstName,
        string lastName,
        string email,
        string passwordHash,
        string salt,
        string mobile,
        string address,
        DateTime dob)
    {
        using var connection = DbConnection.GetConnection();

        using var command = new SqlCommand(
            "IMPS.usp_RegisterPolicyholder",
            connection)
        {
            CommandType = CommandType.StoredProcedure
        };

        command.Parameters.AddWithValue("@firstName", firstName);
        command.Parameters.AddWithValue("@lastName", lastName);
        command.Parameters.AddWithValue("@email", email.ToLower());
        command.Parameters.AddWithValue("@passwordHash", passwordHash);
        command.Parameters.AddWithValue("@salt", salt);
        command.Parameters.AddWithValue("@mobile", mobile);
        command.Parameters.AddWithValue("@address", address);
        command.Parameters.AddWithValue("@DOB", dob);

        using var reader = command.ExecuteReader();

        if (!reader.Read())
            throw new Exception("Registration failed.");

        return (reader.GetInt32(0), reader.GetInt32(1));
    }

    public Policyholder? GetByUserId(int userId)
    {
        return Query(
            "SELECT * FROM IMPS.POLICYHOLDER WHERE userID = @u",
            p => p.AddWithValue("@u", userId))
            .FirstOrDefault();
    }

    public List<Policyholder> Search(string keyword)
    {
        return Query(
            @"SELECT * FROM IMPS.POLICYHOLDER
              WHERE firstName LIKE @q
                 OR lastName LIKE @q
                 OR email LIKE @q
                 OR mobile LIKE @q",
            p => p.AddWithValue("@q", $"%{keyword}%"));
    }

    public void Update(int customerId, string mobile, string address)
    {
        Exec(
            "UPDATE IMPS.POLICYHOLDER SET mobile=@m, address=@a WHERE customerID=@id",
            p =>
            {
                p.AddWithValue("@m", mobile);
                p.AddWithValue("@a", address);
                p.AddWithValue("@id", customerId);
            });
    }

    public void Deactivate(int customerId)
    {
        Exec(
            "UPDATE IMPS.POLICYHOLDER SET isActive = 0 WHERE customerID = @id",
            p => p.AddWithValue("@id", customerId));

        Exec(
            @"UPDATE IMPS.[USER]
              SET isActive = 0
              WHERE userID = (
                  SELECT userID
                  FROM IMPS.POLICYHOLDER
                  WHERE customerID = @id
              )",
            p => p.AddWithValue("@id", customerId));
    }

    public bool HasActivePolicies(int customerId)
    {
        using var connection = DbConnection.GetConnection();

        using var command = new SqlCommand(
            @"SELECT COUNT(*)
              FROM IMPS.POLICY
              WHERE customerID = @id
                AND status = 'Active'",
            connection);

        command.Parameters.AddWithValue("@id", customerId);

        return (int)(command.ExecuteScalar() ?? 0) > 0;
    }

    public void Delete(int customerId)
    {
        Exec(
            "DELETE FROM IMPS.POLICYHOLDER WHERE customerID = @id",
            p => p.AddWithValue("@id", customerId));
    }
}

/// Repository for managing KYC records.
public class KycRepository : BaseRepository<KycRecord>
{
    public KycRepository()
        : base("IMPS.KYC_RECORD", "kycID")
    {
    }

    protected override KycRecord Map(SqlDataReader reader) => new()
    {
        KycId = Int(reader, "kycID"),
        Id = Int(reader, "kycID"),
        CustomerId = Int(reader, "customerID"),
        Aadhaar = Str(reader, "aadhaar"),
        Pan = Str(reader, "pan"),
        BankAccount = Str(reader, "bankAccount"),
        Street = Str(reader, "street"),
        City = Str(reader, "city"),
        State = Str(reader, "state"),
        PinCode = Str(reader, "pinCode"),
        VerifiedAt = Dt(reader, "verifiedAt")
    };

    public int Submit(
        int customerId,
        string aadhaar,
        string pan,
        string bankAccount,
        string street,
        string city,
        string state,
        string pinCode)
    {
        using var connection = DbConnection.GetConnection();

        using var command = new SqlCommand(
            "IMPS.usp_SubmitKYC",
            connection)
        {
            CommandType = CommandType.StoredProcedure
        };

        command.Parameters.AddWithValue("@customerID", customerId);
        command.Parameters.AddWithValue("@aadhaar", aadhaar);
        command.Parameters.AddWithValue("@pan", pan.ToUpper());
        command.Parameters.AddWithValue("@bankAccount", bankAccount);
        command.Parameters.AddWithValue("@street", street);
        command.Parameters.AddWithValue("@city", city);
        command.Parameters.AddWithValue("@state", state);
        command.Parameters.AddWithValue("@pinCode", pinCode);

        using var reader = command.ExecuteReader();

        return reader.Read()
            ? reader.GetInt32(0)
            : -1;
    }

    public void Verify(int kycId, int officerId)
    {
        using var connection = DbConnection.GetConnection();

        using var command = new SqlCommand(
            "IMPS.usp_VerifyKYC",
            connection)
        {
            CommandType = CommandType.StoredProcedure
        };

        command.Parameters.AddWithValue("@kycID", kycId);
        command.Parameters.AddWithValue("@officerID", officerId);

        command.ExecuteNonQuery();
    }

    public KycRecord? GetByCust(int customerId)
    {
        return Query(
            "SELECT * FROM IMPS.KYC_RECORD WHERE customerID = @c",
            p => p.AddWithValue("@c", customerId))
            .FirstOrDefault();
    }

    public List<KycRecord> Pending()
    {
        return Query(
            "SELECT * FROM IMPS.KYC_RECORD WHERE verifiedAt IS NULL");
    }
}

/// Backward compatibility alias.
public class CustomerRepository : PolicyholderRepository
{
}