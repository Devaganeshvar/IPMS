using IPMS.Core.Exceptions;
using IPMS.Features.InsuranceOfficers.Services;

namespace IPMS.Features.InsuranceOfficers.Menus;

public class InsuranceOfficerMenu
{
    private readonly InsuranceOfficerService _officerService;

    public InsuranceOfficerMenu(InsuranceOfficerService officerService)
    {
        _officerService = officerService;
    }

    public void Show()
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

            ConsoleHelper.Banner("Manage Insurance Officers");

            ConsoleHelper.MenuOption(1, "View Officers");
            ConsoleHelper.MenuOption(2, "Search Officer");
            ConsoleHelper.MenuOption(3, "Onboard Officer");
            ConsoleHelper.MenuOption(4, "Deactivate/Delete Officer");
            ConsoleHelper.MenuOption(5, "Expiring Licences");
            ConsoleHelper.MenuOption(0, "Back");

            try
            {
                int selectedOption =
                    ConsoleHelper.PromptInt("Select", 0, 5);

                switch (selectedOption)
                {
                    case 1:
                        ViewAll();
                        break;

                    case 2:
                        Search();
                        break;

                    case 3:
                        Onboard();
                        break;

                    case 4:
                        Deactivate();
                        break;

                    case 5:
                        ShowExpiringLicences();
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

    private void ViewAll()
    {
        var rows = _officerService.All()
            .Select(officer => new[]
            {
                officer.OfficerId.ToString(),
                officer.FullName,
                officer.Territory,
                officer.IrdaRegNo,
                officer.LicenceExpiry?.ToString("dd-MM-yyyy") ?? "N/A",
                officer.Status
            })
            .ToList();

        ConsoleHelper.PaginatedTable(
            new[] { "OID", "Name", "Territory", "IRDA", "Expiry", "Status" },
            rows,
            new[] { 8, 22, 14, 14, 14, 12 });

        ConsoleHelper.PressAnyKey();
    }

    private void Search()
    {
        try
        {
            string searchText =
                ConsoleHelper.PromptRequired("Search (Name / IRDA)");

            if (ConsoleHelper.IsBack(searchText))
            {
                return;
            }

            var officers = _officerService.All()
                .Where(officer =>
                    officer.FullName.Contains(
                        searchText,
                        StringComparison.OrdinalIgnoreCase)
                    ||
                    officer.IrdaRegNo.Contains(
                        searchText,
                        StringComparison.OrdinalIgnoreCase))
                .ToList();

            var rows = officers
                .Select(officer => new[]
                {
                    officer.OfficerId.ToString(),
                    officer.FullName,
                    officer.Territory,
                    officer.Status
                })
                .ToList();

            ConsoleHelper.Table(
                new[] { "OID", "Name", "Territory", "Status" },
                rows,
                new[] { 8, 24, 16, 12 });
        }
        catch (IPMSException ex)
        {
            ConsoleHelper.Error(ex.Message);
        }

        ConsoleHelper.PressAnyKey();
    }

    private void Onboard()
    {
        ConsoleHelper.Banner("Onboard Insurance Officer");

        try
        {
            string fullName =
                ConsoleHelper.PromptName("Full Name");

            if (string.IsNullOrWhiteSpace(fullName))
            {
                return;
            }

            string? email =
                ConsoleHelper.PromptEmail();

            if (email == null)
            {
                return;
            }

            string irdaRegNo =
                ConsoleHelper.PromptRequired("IRDA Registration Number");

            if (string.IsNullOrWhiteSpace(irdaRegNo))
            {
                return;
            }

            string territory =
                ConsoleHelper.PromptRequired("Territory");

            if (string.IsNullOrWhiteSpace(territory))
            {
                return;
            }

            DateTime licenceExpiry =
                ConsoleHelper.PromptDate("Licence Expiry Date");

            if (licenceExpiry == DateTime.MinValue)
            {
                return;
            }

            DateTime joiningDate =
                ConsoleHelper.PromptDate("Joining Date");

            if (joiningDate == DateTime.MinValue)
            {
                return;
            }

            string? initialPassword =
                ConsoleHelper.PromptValidatedPassword("Initial Password");

            if (initialPassword == null)
            {
                return;
            }

            var result = _officerService.Onboard(
                fullName,
                email,
                irdaRegNo,
                territory,
                licenceExpiry,
                joiningDate,
                initialPassword);

            ConsoleHelper.Success(
                $"Officer onboarded successfully. Officer ID: {result.OfficerId}, User ID: {result.UserId}");
        }
        catch (IPMSException ex)
        {
            ConsoleHelper.Error(ex.Message);
        }

        ConsoleHelper.PressAnyKey();
    }

    private void Deactivate()
    {
        try
        {
            int officerId =
                ConsoleHelper.PromptInt("Officer ID");

            var officer =
                _officerService.Get(officerId);

            bool confirmSuspend =
                ConsoleHelper.Confirm(
                    $"Suspend {officer.FullName}?");

            if (confirmSuspend)
            {
                _officerService.Suspend(officerId);

                ConsoleHelper.Success(
                    "Officer suspended successfully.");
            }
        }
        catch (IPMSException ex)
        {
            ConsoleHelper.Error(ex.Message);
        }

        ConsoleHelper.PressAnyKey();
    }

    private void ShowExpiringLicences()
    {
        var rows = _officerService.GetExpiring(90)
            .Select(officer => new[]
            {
                officer.OfficerId.ToString(),
                officer.FullName,
                officer.LicenceExpiry?.ToString("dd-MM-yyyy") ?? "N/A",
                officer.DaysLeft.ToString()
            })
            .ToList();

        ConsoleHelper.Table(
            new[] { "OID", "Name", "Expiry Date", "Days Left" },
            rows,
            new[] { 8, 24, 16, 12 });

        ConsoleHelper.PressAnyKey();
    }
}

// Backward compatibility alias
public class OfficerMenu : InsuranceOfficerMenu
{
    public OfficerMenu(
        InsuranceOfficerService officerService)
        : base(officerService)
    {
    }
}