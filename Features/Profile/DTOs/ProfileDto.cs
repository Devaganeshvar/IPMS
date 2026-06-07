namespace IPMS.Features.Profile.DTOs;
/// <summary>Input DTO for profile update — demonstrates RECORD TYPE.</summary>
public record ProfileDto(string Mobile, string Address);
/// <summary>Input DTO for password change — demonstrates RECORD TYPE.</summary>
public record ChangePasswordDto(string CurrentPassword, string NewPassword, string ConfirmPassword);