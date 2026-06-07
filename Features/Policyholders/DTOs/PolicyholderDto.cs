namespace IPMS.Features.Policyholders.DTOs;

public record PolicyholderDto(
    string FirstName,
    string LastName,
    string Email,
    string Mobile,
    string Address,
    DateTime DOB,
    string Password
);

public record KycDto(
    int CustomerId,
    string Aadhaar,
    string Pan,
    string BankAccount,
    string Street,
    string City,
    string State,
    string PinCode
);