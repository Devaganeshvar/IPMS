using IPMS.Core.Exceptions;
using IPMS.Features.Reports.Services;

namespace IPMS.Features.Reports.Menus;

/// <summary>
/// Menu for report generation and dashboard summaries.
/// </summary>
public class ReportMenu
{
    private readonly ReportService _s;

    public ReportMenu(ReportService s)
    {
        _s = s;
        _s.OnProgress = message => ConsoleHelper.Info(message);
    }

    public void ShowAdminMenu()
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

            ConsoleHelper.Banner("Reports");

            ConsoleHelper.MenuOption(1, "Policy Report");
            ConsoleHelper.MenuOption(2, "Claim Report");
            ConsoleHelper.MenuOption(3, "Audit Log Report");
            ConsoleHelper.MenuOption(4, "Dashboard Summary");
            ConsoleHelper.MenuOption(0, "Back");

            try
            {
                switch (ConsoleHelper.PromptInt("Select", 0, 4))
                {
                    case 1:
                        PolicyReport();
                        break;

                    case 2:
                        ClaimReport();
                        break;

                    case 3:
                        AuditLog();
                        break;

                    case 4:
                        DashboardSummary();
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

    public void ShowOfficerMenu()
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

            ConsoleHelper.Banner("Renewal & Reports");

            ConsoleHelper.MenuOption(1, "Generate Policy Report");
            ConsoleHelper.MenuOption(2, "Generate Claim Report");
            ConsoleHelper.MenuOption(3, "Dashboard Summary");
            ConsoleHelper.MenuOption(0, "Back");

            try
            {
                switch (ConsoleHelper.PromptInt("Select", 0, 3))
                {
                    case 1:
                        PolicyReport();
                        break;

                    case 2:
                        ClaimReport();
                        break;

                    case 3:
                        DashboardSummary();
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

    private void PolicyReport()
    {
        ConsoleHelper.Banner("Policy Report");

        try
        {
            var policyId = ConsoleHelper.PromptInt(
                "Policy ID (0 = all policies)",
                0,
                int.MaxValue);

            var format = PromptExportFormat();

            var path = _s.GeneratePolicyReportAsync(
                policyId,
                format)
                .GetAwaiter()
                .GetResult();

            ShowReportLocation(path);
        }
        catch (BackNavigationException)
        {
            return;
        }
        catch (Exception ex)
        {
            ConsoleHelper.Error(
                $"Report failed: {ex.Message}");
        }

        ConsoleHelper.PressAnyKey();
    }

    private void ClaimReport()
    {
        ConsoleHelper.Banner("Claim Report");

        try
        {
            var format = PromptExportFormat();

            var path = _s.GenerateClaimReportAsync(
                null,
                format)
                .GetAwaiter()
                .GetResult();

            ShowReportLocation(path);
        }
        catch (BackNavigationException)
        {
            return;
        }
        catch (Exception ex)
        {
            ConsoleHelper.Error(
                $"Report failed: {ex.Message}");
        }

        ConsoleHelper.PressAnyKey();
    }

    private void AuditLog()
    {
        ConsoleHelper.Banner("Audit Log Report");

        try
        {
            var format = PromptExportFormat();

            var path = _s.GenerateAuditLogReportAsync(format)
                .GetAwaiter()
                .GetResult();

            ShowReportLocation(path);
        }
        catch (BackNavigationException)
        {
            return;
        }
        catch (Exception ex)
        {
            ConsoleHelper.Error(
                $"Export failed: {ex.Message}");
        }

        ConsoleHelper.PressAnyKey();
    }

    private void DashboardSummary()
    {
        ConsoleHelper.Banner("Dashboard Summary");

        try
        {
            var summary = _s.GetDashboardSummary();

            ConsoleHelper.MetricDashboard(new[]
            {
                ("Total Policies",
                    summary.TotalPolicies.ToString("N0"),
                    "Active"),

                ("Active Policies",
                    summary.ActivePolicies.ToString("N0"),
                    "Verified"),

                ("Total Claims",
                    summary.TotalClaims.ToString("N0"),
                    "Submitted"),

                ("Pending Claims",
                    summary.PendingClaims.ToString("N0"),
                    "Pending"),

                ("Insurance Officers",
                    summary.TotalOfficers.ToString("N0"),
                    "Approved"),

                ("Policyholders",
                    summary.TotalPolicyholders.ToString("N0"),
                    "Active"),

                ("Premium Collected",
                    $"INR {summary.TotalPremiumCollected:N2}",
                    "Processed")
            });
        }
        catch (BackNavigationException)
        {
            return;
        }
        catch (Exception ex)
        {
            ConsoleHelper.Error(
                $"Could not load summary: {ex.Message}");
        }

        ConsoleHelper.PressAnyKey();
    }

    private string PromptExportFormat()
    {
        ConsoleHelper.SubHeader("Export Format");

        ConsoleHelper.MenuOption(1, "TXT (.txt)");
        ConsoleHelper.MenuOption(2, "CSV (.csv)");
        ConsoleHelper.MenuOption(3, "RTF (.rtf)");

        return ConsoleHelper.PromptInt("Select", 1, 3) switch
        {
            2 => "csv",
            3 => "rtf",
            _ => "txt"
        };
    }

    private static void ShowReportLocation(string path)
    {
        var fullPath = Path.GetFullPath(path);

        ConsoleHelper.Success(
            $"Report saved successfully.\n" +
            $"File location: {fullPath}\n" +
            $"Folder: {Path.GetDirectoryName(fullPath)}");
    }
}