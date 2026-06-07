using System.Data;
using Microsoft.Data.SqlClient;
using IPMS.Core.Database;
using IPMS.Features.Authentication.Entities;

namespace IPMS.Features.Authentication.Repositories;

public class AuthRepository : BaseRepository<UserEntity>
{
    public AuthRepository()
        : base("IMPS.[USER]", "userID")
    {
    }

    protected override UserEntity Map(SqlDataReader reader)
    {
        return new UserEntity
        {
            UserId = Int(reader, "userID"),
            Id = Int(reader, "userID"),
            Username = Str(reader, "username"),
            Email = Str(reader, "email"),
            PasswordHash = Str(reader, "passwordHash"),
            Salt = Str(reader, "salt"),
            Role = Enum.Parse<UserRole>(Str(reader, "role"), true),
            IsActive = Bit(reader, "isActive"),
            IsLocked = Bit(reader, "isLocked"),
            FailedLoginAttempts = Int(reader, "failedLoginAttempts"),
            HasChangedPassword = Bit(reader, "hasChangedPassword"),
            LastLogin = Dt(reader, "lastLogin"),
            CreatedAt = Dt(reader, "registeredAt") ?? DateTime.Now
        };
    }

    public UserEntity? GetByEmail(string email)
    {
        return Query(
            "SELECT * FROM IMPS.[USER] WHERE email = @email",
            p => p.AddWithValue("@email", email.ToLower())
        ).FirstOrDefault();
    }

    public void IncrFailed(int userId)
    {
        Exec(
            "UPDATE IMPS.[USER] SET failedLoginAttempts = failedLoginAttempts + 1 WHERE userID = @id",
            p => p.AddWithValue("@id", userId)
        );
    }

    public void Lock(int userId)
    {
        Exec(
            "UPDATE IMPS.[USER] SET isLocked = 1 WHERE userID = @id",
            p => p.AddWithValue("@id", userId)
        );
    }

    public void Unlock(int userId)
    {
        Exec(
            "UPDATE IMPS.[USER] SET isLocked = 0, failedLoginAttempts = 0 WHERE userID = @id",
            p => p.AddWithValue("@id", userId)
        );
    }

    public void RecordLogin(int userId)
    {
        Exec(
            "UPDATE IMPS.[USER] SET lastLogin = GETDATE(), failedLoginAttempts = 0 WHERE userID = @id",
            p => p.AddWithValue("@id", userId)
        );
    }

    public void Deactivate(int userId)
    {
        Exec(
            "UPDATE IMPS.[USER] SET isActive = 0 WHERE userID = @id",
            p => p.AddWithValue("@id", userId)
        );
    }

    public void ChangePassword(int userId, string passwordHash, string salt)
    {
        using var connection = DbConnection.GetConnection();

        using var command = new SqlCommand("IMPS.usp_ChangePassword", connection)
        {
            CommandType = CommandType.StoredProcedure
        };

        command.Parameters.AddWithValue("@userID", userId);
        command.Parameters.AddWithValue("@newPasswordHash", passwordHash);
        command.Parameters.AddWithValue("@newSalt", salt);

        command.ExecuteNonQuery();
    }
}

public class UserRepository : AuthRepository
{
}