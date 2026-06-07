using IPMS.Features.Claims.Menus;
using IPMS.Features.Policies.Menus;
using IPMS.Features.Profile.Menus;

namespace IPMS.Features.Dashboards;

public class PolicyholderDashboard : BaseMenu
{
    private readonly PolicyMenu _policyMenu;
    private readonly ClaimMenu _claimMenu;
    private readonly ProfileMenu _profileMenu;

    public PolicyholderDashboard(
        PolicyMenu policyMenu,
        ClaimMenu claimMenu,
        ProfileMenu profileMenu)
    {
        _policyMenu = policyMenu;
        _claimMenu = claimMenu;
        _profileMenu = profileMenu;
    }

    protected override string GetTitle()
    {
        return $"Policyholder Dashboard - {SessionManager.CurrentUsername}";
    }

    protected override void RegisterCommands()
    {
        Commands[1] = new ActionCommand(
            "My Policies",
            () => _policyMenu.ShowPolicyholderPolicies());

        Commands[2] = new ActionCommand(
            "Payments & Renewals",
            () => _policyMenu.ShowPaymentsRenewals());

        Commands[3] = new ActionCommand(
            "Claims & Refunds",
            () => _claimMenu.ShowPolicyholderMenu());

        Commands[4] = new ActionCommand(
            "Account Management",
            () => _profileMenu.ShowPolicyholder());
    }
}