using IPMS.Core.Exceptions;
using IPMS.Features.Authentication.Services;
using IPMS.Features.Profile.Records;

namespace IPMS.Features.Profile.Services;

/// Handles profile-related operations for the currently logged-in user.
public class ProfileService
{
    private readonly AuthService _auth;

    public ProfileService(AuthService auth)
    {
        _auth = auth;
    }

    public ProfileRecord GetCurrentProfile()
    {
        return new ProfileRecord(
            SessionManager.CurrentUserId ?? 0,
            SessionManager.CurrentUsername,
            "", // Email would require a DB lookup
            SessionManager.CurrentRole?.ToString() ?? "Unknown",
            SessionManager.LinkedEntityId,
            null,
            SessionManager.LoginTime
        );
    }

    public void ChangePassword(
        string current,
        string newPwd,
        string confirm)
    {
        if (SessionManager.CurrentUserId == null)
        {
            throw new AuthenticationException(
                "No active session.");
        }

        _auth.ChangePassword(
            SessionManager.CurrentUserId.Value,
            current,
            newPwd,
            confirm
        );
    }
}