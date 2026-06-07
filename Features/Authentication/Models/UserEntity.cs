using IPMS.Core;

namespace IPMS.Features.Authentication.Entities;

public class UserEntity : BaseModel
{
    public int UserId { get; set; }

    public string Username { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public string Salt { get; set; } = string.Empty;

    public UserRole Role { get; set; }

    public bool IsActive { get; set; } = true;

    public bool IsLocked { get; set; }

    public int FailedLoginAttempts { get; set; }

    public bool HasChangedPassword { get; set; }

    public DateTime? LastLogin { get; set; }

    public override string ToString()
    {
        return $"User ID: {UserId}, Username: {Username}, Role: {Role}";
    }
}

public class User : UserEntity
{
}

public abstract class BaseUser
{
    protected BaseUser(UserEntity user)
    {
        Record = user;
    }

    public UserEntity Record { get; }

    public int UserId => Record.UserId;

    public string Username => Record.Username;

    public string Email => Record.Email;

    public UserRole Role => Record.Role;

    public bool IsActive => Record.IsActive;

    public abstract string GetProfileSummary();

    public abstract bool CanPerformOperations();

    public override string ToString()
    {
        return $"{GetType().Name} - {Username}";
    }
}

public class AdminUser : BaseUser
{
    public AdminUser(UserEntity user) : base(user)
    {
    }

    public override string GetProfileSummary()
    {
        return $"Administrator - {Username} ({Email})";
    }

    public override bool CanPerformOperations()
    {
        return IsActive;
    }
}

public class PolicyholderUser : BaseUser
{
    public int CustomerId { get; }

    public PolicyholderUser(UserEntity user, int customerId) : base(user)
    {
        CustomerId = customerId;
    }

    public override string GetProfileSummary()
    {
        return $"Policyholder - {Username} | Customer ID: {CustomerId}";
    }

    public override bool CanPerformOperations()
    {
        return IsActive;
    }
}

public class OfficerUser : BaseUser
{
    public int OfficerId { get; }

    public bool IsOperational { get; }

    public OfficerUser(UserEntity user, int officerId, bool isOperational)
        : base(user)
    {
        OfficerId = officerId;
        IsOperational = isOperational;
    }

    public override string GetProfileSummary()
    {
        return $"Insurance Officer - {Username} | Officer ID: {OfficerId}";
    }

    public override bool CanPerformOperations()
    {
        return IsActive && IsOperational;
    }
}