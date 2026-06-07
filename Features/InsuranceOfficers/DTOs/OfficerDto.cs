namespace IPMS.Features.InsuranceOfficers.DTOs;

public record OfficerDto(
    string FullName,
    string Email,
    string IrdaRegNo,
    string Territory,
    DateTime? LicenceExpiry,
    DateTime? JoiningDate,
    string InitialPassword
);