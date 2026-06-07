using IPMS.Core.Exceptions;
using IPMS.Features.Profile.Services;

namespace IPMS.Features.Profile.Menus;

/// Menu for profile-related operations.
public class ProfileMenu
{
    private readonly ProfileService _s;

    public ProfileMenu(ProfileService s)
    {
        _s = s;
    }

    // ── Admin: View Profile + Change Password only 

    public void ShowAdmin()
    {
        while (true)
        {
            if (SessionManager.IsSessionExpired())
            {
                ConsoleHelper.Warning("Session expired.");
                SessionManager.Clear();
                return;
            }

            SessionManager.Refresh();

            ConsoleHelper.Banner("My Profile");

            ConsoleHelper.MenuOption(1, "View Profile");
            ConsoleHelper.MenuOption(2, "Change Password");
            ConsoleHelper.MenuOption(0, "Back");

            try
            {
                switch (ConsoleHelper.PromptInt("Select", 0, 2))
                {
                    case 1:
                        ViewProfile();
                        break;

                    case 2:
                        ChangePassword();
                        break;

                    case 0:
                        return;
                }
            }
            catch (BackNavigationException)
            {
            }
        }
    }

    // ── Officer: View Profile + Change Password only

    public void ShowOfficer()
    {
        while (true)
        {
            if (SessionManager.IsSessionExpired())
            {
                ConsoleHelper.Warning("Session expired.");
                SessionManager.Clear();
                return;
            }

            SessionManager.Refresh();

            ConsoleHelper.Banner("Profile Management");

            ConsoleHelper.MenuOption(1, "View Profile");
            ConsoleHelper.MenuOption(2, "Change Password");
            ConsoleHelper.MenuOption(0, "Back");

            try
            {
                switch (ConsoleHelper.PromptInt("Select", 0, 2))
                {
                    case 1:
                        ViewProfile();
                        break;

                    case 2:
                        ChangePassword();
                        break;

                    case 0:
                        return;
                }
            }
            catch (BackNavigationException)
            {
            }
        }
    }

    // ── Policyholder: View + Update (placeholder) + Change Password 

    public void ShowPolicyholder()
    {
        while (true)
        {
            if (SessionManager.IsSessionExpired())
            {
                ConsoleHelper.Warning("Session expired.");
                SessionManager.Clear();
                return;
            }

            SessionManager.Refresh();

            ConsoleHelper.Banner("Account Management");

            ConsoleHelper.MenuOption(1, "View Profile");
            ConsoleHelper.MenuOption(2, "Update Profile");
            ConsoleHelper.MenuOption(3, "Change Password");
            ConsoleHelper.MenuOption(0, "Back");

            try
            {
                switch (ConsoleHelper.PromptInt("Select", 0, 3))
                {
                    case 1:
                        ViewProfile();
                        break;

                    case 2:
                        UpdateProfile();
                        break;

                    case 3:
                        ChangePassword();
                        break;

                    case 0:
                        return;
                }
            }
            catch (BackNavigationException)
            {
            }
        }
    }

    // Backward compatibility — used by older code

    public void Show()
    {
        ShowPolicyholder();
    }

    // ── Implementations 

    private void ViewProfile()
    {
        ConsoleHelper.Banner("My Profile");

        var profile = _s.GetCurrentProfile();

        Console.WriteLine($"  Username   :  {profile.Username}");
        Console.WriteLine($"  Role       :  {profile.Role}");
        Console.WriteLine($"  Entity ID  :  {profile.LinkedEntityId?.ToString() ?? "N/A"}");
        Console.WriteLine($"  Session    :  {profile.SessionInfo}");

        ConsoleHelper.PressAnyKey();
    }

    private void UpdateProfile()
    {
        ConsoleHelper.Banner("Update Profile");

        ConsoleHelper.Info(
            "Full profile editing is available in Phase 2.");

        ConsoleHelper.PressAnyKey();
    }

    private void ChangePassword()
    {
        ConsoleHelper.Banner("Change Password");

        try
        {
            var currentPassword =
                ConsoleHelper.PromptPassword("Current Password");

            if (ConsoleHelper.IsBack(currentPassword))
            {
                ConsoleHelper.Info("Cancelled.");
                ConsoleHelper.PressAnyKey();
                return;
            }

            var newPassword =
                ConsoleHelper.PromptValidatedPassword("New Password");

            if (newPassword == null)
            {
                ConsoleHelper.Info("Cancelled.");
                ConsoleHelper.PressAnyKey();
                return;
            }

            var confirmPassword =
                ConsoleHelper.PromptPassword("Confirm New Password");

            if (ConsoleHelper.IsBack(confirmPassword))
            {
                ConsoleHelper.Info("Cancelled.");
                ConsoleHelper.PressAnyKey();
                return;
            }

            _s.ChangePassword(
                currentPassword,
                newPassword,
                confirmPassword);

            ConsoleHelper.Success(
                "Password changed successfully.");
        }
        catch (IPMSException ex)
        {
            ConsoleHelper.Error(ex.Message);
        }

        ConsoleHelper.PressAnyKey();
    }
}

/// Backward compatibility alias.
public class UserMenu : ProfileMenu
{
    public UserMenu(ProfileService s)
        : base(s)
    {
    }
}