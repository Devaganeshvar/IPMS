using IPMS.Features.Authentication.Entities;
using IPMS.Features.Authentication.Services;

namespace IPMS.Features.Authentication.Menus;

public class LoginMenu
{
    private readonly AuthService _authService;
    private static readonly Random _random = new();

    public LoginMenu(AuthService authService)
    {
        _authService = authService;
    }

    public void RegisterPolicyholder()
    {
        ConsoleHelper.Banner("Register Policyholder");
        ConsoleHelper.Info("Create a policyholder login using your email and password.");

        try
        {
            var email = ConsoleHelper.PromptEmail("Email");

            if (email == null)
                return;

            var password = ConsoleHelper.PromptValidatedPassword("Password");

            if (password == null)
                return;

            string confirmPassword;

            while (true)
            {
                confirmPassword = ConsoleHelper.PromptPassword("Confirm Password");

                if (confirmPassword == password)
                    break;

                ConsoleHelper.Error("Passwords do not match.");
            }

            string otp = _random.Next(100000, 999999).ToString();

            ConsoleHelper.Info($"OTP for registration: {otp}");

            string enteredOtp = ConsoleHelper.PromptRequired("Enter OTP");

            if (enteredOtp != otp)
            {
                ConsoleHelper.Error("Invalid OTP. Registration cancelled.");
                ConsoleHelper.PressAnyKey();
                return;
            }

            var result = _authService.RegisterPolicyholder(
                email.Trim(),
                password);

            ConsoleHelper.Success(
                $"Policyholder registered successfully. User ID: {result.UserId}, Customer ID: {result.CustomerId}");

            ConsoleHelper.Info(
                "You can now login using your email and password.");
        }
        catch (BackNavigationException)
        {
            return;
        }
        catch (IPMSException ex)
        {
            ConsoleHelper.Error(ex.Message);
        }
        catch (Exception ex)
        {
            ConsoleHelper.Error($"Registration failed: {ex.Message}");
        }

        ConsoleHelper.PressAnyKey();
    }

    public BaseUser? Show()
    {
        ConsoleHelper.Banner("IPMS - Insurance Policy Management System");
        Console.WriteLine();

        ConsoleHelper.Info("Enter your credentials to continue.");

        while (true)
        {
            try
            {
                var email = ConsoleHelper.PromptEmail();

                if (email == null)
                    return null;

                var password = ConsoleHelper.PromptPassword("Password");

                if (ConsoleHelper.IsBack(password))
                    return null;

                var user = _authService.Login(
                    email.Trim(),
                    password);

                if (!user.Record.HasChangedPassword)
                {
                    ConsoleHelper.Warning(
                        "Mandatory password change required.");

                    MandatoryPasswordChange(user.UserId);
                    continue;
                }

                ConsoleHelper.Success(
                    $"Welcome, {user.Username}! Role: {user.Role}");

                return user;
            }
            catch (IPMSException ex)
            {
                ConsoleHelper.Error(ex.Message);
            }
            catch (BackNavigationException)
            {
                return null;
            }
            catch (Exception ex)
            {
                ConsoleHelper.Error($"Unexpected error: {ex.Message}");
            }
        }
    }

    private void MandatoryPasswordChange(int userId)
    {
        ConsoleHelper.Banner("Mandatory Password Change");

        ConsoleHelper.Info(
            "You must set a new password before accessing the dashboard.");

        while (true)
        {
            try
            {
                var currentPassword =
                    ConsoleHelper.PromptPassword("Current (temporary) Password");

                if (ConsoleHelper.IsBack(currentPassword))
                    return;

                var newPassword =
                    ConsoleHelper.PromptValidatedPassword("New Password");

                if (newPassword == null)
                    return;

                string confirmPassword;

                while (true)
                {
                    confirmPassword =
                        ConsoleHelper.PromptPassword("Confirm New Password");

                    if (ConsoleHelper.IsBack(confirmPassword))
                        return;

                    if (confirmPassword == newPassword)
                        break;

                    ConsoleHelper.Error("Passwords do not match.");
                }

                _authService.ChangePassword(
                    userId,
                    currentPassword,
                    newPassword,
                    confirmPassword);

                ConsoleHelper.Success(
                    "Password changed successfully. Please log in again.");

                SessionManager.Clear();

                return;
            }
            catch (IPMSException ex)
            {
                ConsoleHelper.Error(ex.Message);
            }
            catch (BackNavigationException)
            {
                return;
            }
        }
    }
}