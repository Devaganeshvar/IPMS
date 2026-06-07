using IPMS.Core.Exceptions;
using IPMS.Features.InsuranceOfficers.Entities;
using IPMS.Features.InsuranceOfficers.Repositories;

namespace IPMS.Features.InsuranceOfficers.Services;

public class InsuranceOfficerService
{
    private readonly InsuranceOfficerRepository _officerRepository;

    public InsuranceOfficerService(
        InsuranceOfficerRepository officerRepository)
    {
        _officerRepository = officerRepository;
    }

    public (int UserId, int OfficerId) Onboard(
        string fullName,
        string email,
        string irdaRegNo,
        string territory,
        DateTime? licenceExpiry,
        DateTime? joiningDate,
        string password)
    {
        ValidationHelper.Name(fullName, "Full Name");
        ValidationHelper.Email(email);
        ValidationHelper.NotEmpty(irdaRegNo, "IRDA Reg No");

        if (licenceExpiry.HasValue &&
            licenceExpiry.Value <= DateTime.Today)
        {
            throw new ValidationException(
                "Licence already expired. Cannot onboard.");
        }

        string salt = PasswordHasher.GenerateSalt();

        string passwordHash =
            PasswordHasher.Hash(password, salt);

        return _officerRepository.Register(
            fullName,
            email,
            passwordHash,
            salt,
            territory,
            irdaRegNo,
            licenceExpiry,
            joiningDate);
    }

    public InsuranceOfficer Get(int officerId)
    {
        return _officerRepository.GetById(officerId)
               ?? throw new RecordNotFoundException(
                   $"Officer #{officerId} not found.");
    }

    public InsuranceOfficer? GetByUser(int userId)
    {
        return _officerRepository.GetByUserId(userId);
    }

    public List<InsuranceOfficer> All()
    {
        return _officerRepository.GetAll();
    }

    public void Suspend(int officerId)
    {
        Get(officerId);

        _officerRepository.Suspend(officerId);
    }

    public void Reinstate(int officerId)
    {
        Get(officerId);

        _officerRepository.Reinstate(officerId);
    }

    public List<InsuranceOfficer> GetExpiring(int days = 90)
    {
        return _officerRepository.GetExpiring(days);
    }
}

// Backward compatibility alias
public class OfficerService : InsuranceOfficerService
{
    public OfficerService(
        InsuranceOfficerRepository officerRepository)
        : base(officerRepository)
    {
    }
}