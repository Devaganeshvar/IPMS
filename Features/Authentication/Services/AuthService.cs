using IPMS.Core.Exceptions;
using IPMS.Features.Authentication.Entities;
using IPMS.Features.Authentication.Repositories;
using IPMS.Features.InsuranceOfficers.Repositories;
using IPMS.Features.Policyholders.Repositories;

namespace IPMS.Features.Authentication.Services;

public class AuthService
{
    private readonly AuthRepository _authRepository;
    private readonly PolicyholderRepository _policyholderRepository;
    private readonly InsuranceOfficerRepository _officerRepository;

    public AuthService(
        AuthRepository authRepository,
        PolicyholderRepository policyholderRepository,
        InsuranceOfficerRepository officerRepository)
    {
        _authRepository = authRepository;
        _policyholderRepository = policyholderRepository;
        _officerRepository = officerRepository;
    }

    public BaseUser Login(string email, string password)
    {
        ValidationHelper.Email(email);

        var user = _authRepository.GetByEmail(email);

        if (user == null)
            throw new AuthenticationException("Invalid email or password.");

        if (!user.IsActive)
            throw new AuthenticationException("Account is deactivated. Contact administrator.");

        if (user.IsLocked)
            throw new AuthenticationException(
                $"Account locked after {AppSettings.MaxLoginAttempts} failed attempts.");

        if (!PasswordHasher.Verify(password, user.PasswordHash, user.Salt))
        {
            _authRepository.IncrFailed(user.UserId);

            var updatedUser = _authRepository.GetById(user.UserId);

            if (updatedUser?.FailedLoginAttempts >= AppSettings.MaxLoginAttempts)
            {
                _authRepository.Lock(user.UserId);
                throw new AuthenticationException("Account now locked.");
            }

            int remainingAttempts =
                AppSettings.MaxLoginAttempts -
                (updatedUser?.FailedLoginAttempts ?? 0);

            throw new AuthenticationException(
                $"Invalid email or password. {remainingAttempts} attempt(s) remaining.");
        }

        _authRepository.RecordLogin(user.UserId);

        switch (user.Role)
        {
            case UserRole.Administrator:

                SessionManager.Start(
                    user.UserId,
                    UserRole.Administrator,
                    user.Username);

                return new AdminUser(user);

            case UserRole.InsuranceOfficer:

                var officer = _officerRepository.GetByUserId(user.UserId);

                SessionManager.Start(
                    user.UserId,
                    UserRole.InsuranceOfficer,
                    user.Username,
                    officer?.OfficerId);

                return new OfficerUser(
                    user,
                    officer?.OfficerId ?? 0,
                    !(officer?.IsSuspended ?? false));

            default:

                var customer = _policyholderRepository.GetByUserId(user.UserId);

                SessionManager.Start(
                    user.UserId,
                    UserRole.Policyholder,
                    user.Username,
                    customer?.CustomerId);

                return new PolicyholderUser(
                    user,
                    customer?.CustomerId ?? 0);
        }
    }

    public (int UserId, int CustomerId) RegisterPolicyholder(
        string email,
        string password)
    {
        ValidationHelper.Email(email);
        ValidationHelper.Password(password);

        if (_authRepository.GetByEmail(email) != null)
        {
            throw new DuplicateRecordException(
                "An account with this email already exists.");
        }

        string localPart = email.Split('@')[0];

        string firstName = new string(
            localPart.Where(char.IsLetter)
                     .Take(30)
                     .ToArray());

        if (string.IsNullOrWhiteSpace(firstName))
        {
            firstName = "Policyholder";
        }

        string salt = PasswordHasher.GenerateSalt();
        string passwordHash = PasswordHasher.Hash(password, salt);

        var result = _policyholderRepository.Register(
            firstName,
            "User",
            email,
            passwordHash,
            salt,
            string.Empty,
            string.Empty,
            new DateTime(2000, 1, 1));

        _authRepository.ChangePassword(
            result.uid,
            passwordHash,
            salt);

        return (result.uid, result.cid);
    }

    public void ChangePassword(
        int userId,
        string currentPassword,
        string newPassword,
        string confirmPassword)
    {
        var user = _authRepository.GetById(userId)
                   ?? throw new RecordNotFoundException("User not found.");

        if (!PasswordHasher.Verify(
                currentPassword,
                user.PasswordHash,
                user.Salt))
        {
            throw new AuthenticationException(
                "Current password is incorrect.");
        }

        if (newPassword != confirmPassword)
        {
            throw new ValidationException(
                "New passwords do not match.");
        }

        ValidationHelper.Password(newPassword);

        if (PasswordHasher.Verify(
                newPassword,
                user.PasswordHash,
                user.Salt))
        {
            throw new ValidationException(
                "New password must differ from the current one.");
        }

        string newSalt = PasswordHasher.GenerateSalt();
        string newHash = PasswordHasher.Hash(newPassword, newSalt);

        _authRepository.ChangePassword(
            userId,
            newHash,
            newSalt);
    }
}