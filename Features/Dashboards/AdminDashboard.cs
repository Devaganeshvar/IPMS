using IPMS.Features.Claims.Menus;
using IPMS.Features.InsuranceOfficers.Menus;
using IPMS.Features.Policies.Menus;
using IPMS.Features.Policyholders.Menus;
using IPMS.Features.Profile.Menus;
using IPMS.Features.Reports.Menus;

namespace IPMS.Features.Dashboards;

public class AdminDashboard : BaseMenu
{
    private readonly PolicyMenu _policyMenu;
    private readonly InsuranceOfficerMenu _officerMenu;
    private readonly PolicyholderMenu _policyholderMenu;
    private readonly ClaimMenu _claimMenu;
    private readonly ReportMenu _reportMenu;
    private readonly ProfileMenu _profileMenu;

    public AdminDashboard(
        PolicyMenu policyMenu,
        InsuranceOfficerMenu officerMenu,
        PolicyholderMenu policyholderMenu,
        ClaimMenu claimMenu,
        ReportMenu reportMenu,
        ProfileMenu profileMenu)
    {
        _policyMenu = policyMenu;
        _officerMenu = officerMenu;
        _policyholderMenu = policyholderMenu;
        _claimMenu = claimMenu;
        _reportMenu = reportMenu;
        _profileMenu = profileMenu;
    }

    protected override string GetTitle()
    {
        return $"Administrator Dashboard - {SessionManager.CurrentUsername}";
    }

    protected override void RegisterCommands()
    {
        Commands[1] = new ActionCommand(
            "Manage Policies",
            () => _policyMenu.ShowAdminPolicyMenu());

        Commands[2] = new ActionCommand(
            "Manage Insurance Officers",
            () => _officerMenu.Show());

        Commands[3] = new ActionCommand(
            "Manage Policyholders",
            () => _policyholderMenu.ShowAdminMenu());

        Commands[4] = new ActionCommand(
            "Claims & Refund Management",
            () => _claimMenu.ShowAdminMenu());

        Commands[5] = new ActionCommand(
            "Reports",
            () => _reportMenu.ShowAdminMenu());

        Commands[6] = new ActionCommand(
            "My Profile",
            () => _profileMenu.ShowAdmin());
    }
}