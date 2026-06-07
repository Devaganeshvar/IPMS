using Microsoft.Extensions.Configuration;
using IPMS.Core;
using IPMS.Core.Database;
using IPMS.Core.Utilities;
using IPMS.Features.Authentication.Menus;
using IPMS.Features.Authentication.Repositories;
using IPMS.Features.Authentication.Services;
using IPMS.Features.Claims.Menus;
using IPMS.Features.Claims.Repositories;
using IPMS.Features.Claims.Services;
using IPMS.Features.Dashboards;
using IPMS.Features.InsuranceOfficers.Menus;
using IPMS.Features.InsuranceOfficers.Repositories;
using IPMS.Features.InsuranceOfficers.Services;
using IPMS.Features.Policies.Menus;
using IPMS.Features.Policies.Repositories;
using IPMS.Features.Policies.Services;
using IPMS.Features.Policyholders.Menus;
using IPMS.Features.Policyholders.Repositories;
using IPMS.Features.Policyholders.Services;
using IPMS.Features.Profile.Menus;
using IPMS.Features.Profile.Services;
using IPMS.Features.Refunds.Menus;
using IPMS.Features.Refunds.Repositories;
using IPMS.Features.Refunds.Services;
using IPMS.Features.Reports.Menus;
using IPMS.Features.Reports.Services;

// Load configuration.
var configuration = new ConfigurationBuilder()
    .AddJsonFile("appsettings.json")
    .Build();

AppSettings.Load(configuration);
DbConnection.Initialize(AppSettings.ConnectionString);

// Verify database connection before starting the application.
Console.Clear();
ConsoleHelper.Banner("IPMS - Insurance Policy Management System");
ConsoleHelper.Info("Connecting to database...");

if (!DbConnection.TestConnection())
{
    ConsoleHelper.Error("Cannot connect to database. Please check appsettings.json.");
    Console.ReadLine();
    return;
}

ConsoleHelper.Success("Database connected.");

// Run startup maintenance jobs.
await FileExporter.RunStartupJobsAsync(AppSettings.ConnectionString);

// Repositories.
var authRepository = new AuthRepository();
var policyholderRepository = new PolicyholderRepository();
var kycRepository = new KycRepository();
var officerRepository = new InsuranceOfficerRepository();
var policyRepository = new PolicyRepository();
var productRepository = new ProductRepository();
var quotationRepository = new QuotationRepository();
var claimRepository = new ClaimRepository();
var refundRepository = new RefundRepository();
var premiumRepository = new PremiumRepository();
var policyIssueRepository = new PolicyIssueRepository();
var claimSettleRepository = new ClaimSettleRepository();

// Services.
var authService = new AuthService(authRepository, policyholderRepository, officerRepository);
var policyholderService = new PolicyholderService(policyholderRepository, kycRepository);
var officerService = new InsuranceOfficerService(officerRepository);
var policyService = new PolicyService(policyRepository, productRepository, quotationRepository);
var premiumService = new PremiumService(premiumRepository, policyRepository);
var policyIssueService = new PolicyIssueService(policyIssueRepository, quotationRepository);
var claimService = new ClaimService(claimRepository);
var claimSettleService = new ClaimSettleService(claimSettleRepository, claimRepository);
var refundService = new RefundService(refundRepository);
var reportService = new ReportService();
var profileService = new ProfileService(authService);

// Events.
policyService.PolicyStatusChanged += (_, eventArgs) =>
{
    ConsoleHelper.Info(
        $"[EVENT] Policy {eventArgs.PolicyId}: {eventArgs.OldStatus} -> {eventArgs.NewStatus} by {eventArgs.Actor}");
};

// Menus.
var loginMenu = new LoginMenu(authService);
var policyMenu = new PolicyMenu(policyService, premiumService, policyIssueService);
var officerMenu = new InsuranceOfficerMenu(officerService);
var policyholderMenu = new PolicyholderMenu(policyholderService);
var claimMenu = new ClaimMenu(claimService, claimSettleService);
var refundMenu = new RefundMenu(refundService);
var reportMenu = new ReportMenu(reportService);
var profileMenu = new ProfileMenu(profileService);

// Dashboards.
var adminDashboard = new AdminDashboard(
    policyMenu,
    officerMenu,
    policyholderMenu,
    claimMenu,
    reportMenu,
    profileMenu);

var officerDashboard = new OfficerDashboard(
    policyholderMenu,
    policyMenu,
    claimMenu,
    profileMenu);

var policyholderDashboard = new PolicyholderDashboard(
    policyMenu,
    claimMenu,
    profileMenu);

// Main application loop.
while (true)
{
    Console.Clear();
    ConsoleHelper.Banner("IPMS - Insurance Policy Management System");
    Console.WriteLine();

    ConsoleHelper.MenuOption(1, "Login");
    ConsoleHelper.MenuOption(2, "Register Policyholder");
    ConsoleHelper.MenuOption(3, "Exit Application");
    Console.WriteLine();

    var startupChoice = ConsoleHelper.PromptInt("Select", 1, 3);

    if (startupChoice == 3)
    {
        ConsoleHelper.Info("Thank you for using IPMS. Goodbye!");
        break;
    }

    if (startupChoice == 2)
    {
        loginMenu.RegisterPolicyholder();
        continue;
    }

    var user = loginMenu.Show();

    if (user == null)
    {
        continue;
    }

    switch (user.Role)
    {
        case UserRole.Administrator:
            adminDashboard.Run();
            break;

        case UserRole.InsuranceOfficer:
            if (!user.CanPerformOperations())
            {
                ConsoleHelper.Warning("Operational rights suspended. Contact Administrator.");
            }

            officerDashboard.Run();
            break;

        default:
            policyholderDashboard.Run();
            break;
    }
}
