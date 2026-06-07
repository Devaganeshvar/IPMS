using IPMS.Features.Claims.Menus;
using IPMS.Features.Policies.Menus;
using IPMS.Features.Policyholders.Menus;
using IPMS.Features.Profile.Menus;

namespace IPMS.Features.Dashboards;

public class OfficerDashboard : BaseMenu
{
    private readonly PolicyholderMenu _policyholderMenu;
    private readonly PolicyMenu _policyMenu;
    private readonly ClaimMenu _claimMenu;
    private readonly ProfileMenu _profileMenu;

    public OfficerDashboard(
        PolicyholderMenu policyholderMenu,
        PolicyMenu policyMenu,
        ClaimMenu claimMenu,
        ProfileMenu profileMenu)
    {
        _policyholderMenu = policyholderMenu;
        _policyMenu = policyMenu;
        _claimMenu = claimMenu;
        _profileMenu = profileMenu;
    }

    protected override string GetTitle()
    {
        return $"Insurance Officer Dashboard - {SessionManager.CurrentUsername}";
    }

    protected override void RegisterCommands()
    {
        Commands[1] = new ActionCommand(
            "Customer Management",
            () => _policyholderMenu.ShowOfficerMenu());

        Commands[2] = new ActionCommand(
            "Policy Management",
            () => _policyMenu.ShowOfficerPolicyViewMenu());

        Commands[3] = new ActionCommand(
            "Policy Applications",
            () => _policyMenu.ShowOfficerApplicationsMenu());

        Commands[4] = new ActionCommand(
            "Claims",
            () => _claimMenu.ShowOfficerClaimHistory());

        Commands[5] = new ActionCommand(
            "Profile Management",
            () => _profileMenu.ShowOfficer());
    }
}