namespace IPMS.Features.Authentication.Records;

using IPMS.Core;

public record LoginRecord(
    int UserId,
    string Username,
    UserRole Role,
    bool NeedsPasswordChange,
    int? LinkedEntityId,
    DateTime LoginTime)
{
    public string RoleDisplay =>
        Role switch
        {
            UserRole.Administrator => "Administrator",
            UserRole.InsuranceOfficer => "Insurance Officer",
            _ => "Policyholder"
        };

    public override string ToString()
    {
        return $"{Username} ({RoleDisplay}) logged in at {LoginTime:HH:mm}";
    }
}