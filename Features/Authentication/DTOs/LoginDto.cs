namespace IPMS.Features.Authentication.DTOs;

public record LoginDto(string Email, string Password)
{
    public bool IsValid => !string.IsNullOrWhiteSpace(Email) && !string.IsNullOrWhiteSpace(Password);
}