using IPMS.Core.Database;
using IPMS.Core.Interfaces;
using IPMS.Core.Utilities;
using IPMS.Features.Reports.Exporters;

namespace IPMS.Features.Reports.Services;

public class ReportService
{
    private readonly Dictionary<string, IExporter> _exporters;

    public ReportService()
    {
        _exporters = new Dictionary<string, IExporter>(StringComparer.OrdinalIgnoreCase)
        {
            ["txt"] = new TxtExporter { OnProgress = ConsoleHelper.Info },
            ["csv"] = new ExcelExporter { OnProgress = ConsoleHelper.Info },
            ["rtf"] = new WordExporter { OnProgress = ConsoleHelper.Info }
        };
    }

    public Action<string>? OnProgress { get; set; }

    public async Task<string> GeneratePolicyReportAsync(int policyId, string format = "txt")
    {
        var displayId = policyId == 0 ? "All" : policyId.ToString();
        OnProgress?.Invoke($"Building policy report (ID: {displayId})...");

        var content = BuildPolicyReportContent(policyId);
        var exporter = GetExporter(format);

        exporter.OnProgress = message => OnProgress?.Invoke(message);

        return await exporter.ExportAsync(
            content,
            $"PolicyReport_{policyId}_{DateTime.Now:yyyyMMdd_HHmmss}");
    }

    public async Task<string> GenerateClaimReportAsync(int? claimId = null, string format = "txt")
    {
        OnProgress?.Invoke("Building claim report...");

        var content = BuildClaimReportContent(claimId);
        var exporter = GetExporter(format);

        return await exporter.ExportAsync(
            content,
            $"ClaimReport_{DateTime.Now:yyyyMMdd_HHmmss}");
    }

    public async Task<string> GenerateAuditLogReportAsync(string format = "txt")
    {
        OnProgress?.Invoke("Building audit log report...");

        var content = BuildAuditLogContent();
        var exporter = GetExporter(format);

        return await exporter.ExportAsync(
            content,
            $"AuditLog_{DateTime.Now:yyyyMMdd_HHmmss}");
    }

    public (int TotalPolicies,
            int ActivePolicies,
            int TotalClaims,
            int PendingClaims,
            int TotalOfficers,
            int TotalPolicyholders,
            decimal TotalPremiumCollected) GetDashboardSummary()
    {
        try
        {
            using var connection = DbConnection.GetConnection();
            using var command = new SqlCommand(
                @"
                SELECT
                    (SELECT COUNT(*) FROM IMPS.POLICY) AS totalPolicies,
                    (SELECT COUNT(*) FROM IMPS.POLICY WHERE status='Active') AS activePolicies,
                    (SELECT COUNT(*) FROM IMPS.CLAIM) AS totalClaims,
                    (SELECT COUNT(*) FROM IMPS.CLAIM WHERE status IN ('Submitted','UnderReview')) AS pendingClaims,
                    (SELECT COUNT(*) FROM IMPS.INSURANCE_OFFICER) AS totalOfficers,
                    (SELECT COUNT(*) FROM IMPS.POLICYHOLDER) AS totalPolicyholders,
                    (SELECT ISNULL(SUM(totalAmount),0) FROM IMPS.PAYMENT WHERE status='Completed') AS totalPremium",
                connection);

            using var reader = command.ExecuteReader();

            if (!reader.Read())
            {
                return default;
            }

            return (
                reader.GetInt32(0),
                reader.GetInt32(1),
                reader.GetInt32(2),
                reader.GetInt32(3),
                reader.GetInt32(4),
                reader.GetInt32(5),
                reader.GetDecimal(6));
        }
        catch
        {
            return (0, 0, 0, 0, 0, 0, 0m);
        }
    }

    private IExporter GetExporter(string format)
    {
        return _exporters.TryGetValue(format, out var exporter)
            ? exporter
            : _exporters["txt"];
    }

    private string BuildPolicyReportContent(int policyId)
    {
        var report = CreateReportHeader("POLICY REPORT");

        try
        {
            using var connection = DbConnection.GetConnection();
            using var command = new SqlCommand(GetPolicyReportSql(policyId), connection);

            if (policyId != 0)
            {
                command.Parameters.AddWithValue("@id", policyId);
            }

            using var reader = command.ExecuteReader();

            report.AppendLine(
                $"  {"Policy No",-22} {"Customer",-22} {"Product",-18} {"Status",-12} {"Sum Insured",14} {"Premium",14}");
            report.AppendLine("  " + "-".PadRight(106, '-'));

            var count = 0;

            while (reader.Read())
            {
                count++;
                report.AppendLine(
                    $"  {reader.GetString(0),-22} {reader.GetString(2),-22} {reader.GetString(3),-18} {reader.GetString(1),-12} {reader.GetDecimal(4),14:N2} {reader.GetDecimal(5),14:N2}");
            }

            report.AppendLine();
            report.AppendLine($"  Total records: {count}");
        }
        catch (Exception ex)
        {
            report.AppendLine($"  [Note] Could not fetch live data: {ex.Message}");
            report.AppendLine("  Execute: EXEC IMPS.usp_GeneratePolicyReport @customerID=NULL");
        }

        AppendReportFooter(report);
        return report.ToString();
    }

    private string BuildClaimReportContent(int? claimId)
    {
        var report = CreateReportHeader("CLAIM REPORT");

        try
        {
            using var connection = DbConnection.GetConnection();
            using var command = new SqlCommand(GetClaimReportSql(claimId), connection);

            if (claimId != null)
            {
                command.Parameters.AddWithValue("@id", claimId);
            }

            using var reader = command.ExecuteReader();

            report.AppendLine(
                $"  {"Claim No",-20} {"PID",-8} {"Type",-16} {"Status",-14} {"Est Value",14} {"Loss Date",12}");
            report.AppendLine("  " + "-".PadRight(86, '-'));

            var count = 0;

            while (reader.Read())
            {
                count++;
                var lossDate = reader.IsDBNull(5) ? DateTime.Today : reader.GetDateTime(5);

                report.AppendLine(
                    $"  {reader.GetString(0),-20} {reader.GetInt32(1),-8} {reader.GetString(2),-16} {reader.GetString(3),-14} {reader.GetDecimal(4),14:N2} {lossDate,12:dd-MM-yyyy}");
            }

            report.AppendLine();
            report.AppendLine($"  Total records: {count}");
        }
        catch (Exception ex)
        {
            report.AppendLine($"  [Note] Could not fetch live data: {ex.Message}");
        }

        AppendReportFooter(report);
        return report.ToString();
    }

    private string BuildAuditLogContent()
    {
        var report = CreateReportHeader("AUDIT LOG REPORT");

        try
        {
            using var connection = DbConnection.GetConnection();
            using var command = new SqlCommand(
                @"
                SELECT TOP 200 auditID, entityType, action, actor, timestamp
                FROM IMPS.AUDIT_LOG
                ORDER BY timestamp DESC",
                connection);

            using var reader = command.ExecuteReader();

            report.AppendLine($"  {"Log ID",-10} {"Table",-20} {"Action",-12} {"Changed By",-22} {"Date",20}");
            report.AppendLine("  " + "-".PadRight(86, '-'));

            var count = 0;

            while (reader.Read())
            {
                count++;
                var timestamp = reader.IsDBNull(4) ? DateTime.Now : reader.GetDateTime(4);

                report.AppendLine(
                    $"  {reader.GetInt32(0),-10} {reader.GetString(1),-20} {reader.GetString(2),-12} {reader.GetString(3),-22} {timestamp,20:dd-MM-yyyy HH:mm}");
            }

            report.AppendLine(
                count == 0
                    ? "  No audit entries found."
                    : $"\n  Total records: {count}");
        }
        catch (Exception ex)
        {
            report.AppendLine($"  [Note] Audit log table may not exist: {ex.Message}");
            report.AppendLine("  Ensure IMPS.AUDIT_LOG table is created in your DB schema.");
        }

        AppendReportFooter(report);
        return report.ToString();
    }

    private static StringBuilder CreateReportHeader(string title)
    {
        var report = new StringBuilder();

        report.AppendLine("=".PadRight(70, '='));
        report.AppendLine($"              IPMS - {title}");
        report.AppendLine($"              Generated : {DateTime.Now:dd MMM yyyy HH:mm}");
        report.AppendLine($"              By        : {SessionManager.CurrentUsername}");
        report.AppendLine("=".PadRight(70, '='));
        report.AppendLine();

        return report;
    }

    private static void AppendReportFooter(StringBuilder report)
    {
        report.AppendLine();
        report.AppendLine($"  Report end - {DateTime.Now:dd MMM yyyy HH:mm:ss}");
    }

    private static string GetPolicyReportSql(int policyId)
    {
        if (policyId == 0)
        {
            return @"
                SELECT
                    p.policyNo,
                    p.status,
                    ph.firstName + ' ' + ph.lastName AS customer,
                    pr.productName,
                    p.sumInsured,
                    p.totalPremium,
                    p.startDate,
                    p.endDate
                FROM IMPS.POLICY p
                JOIN IMPS.POLICYHOLDER ph ON ph.customerID = p.customerID
                JOIN IMPS.PRODUCT pr ON pr.productID = p.productID
                ORDER BY p.policyID DESC";
        }

        return @"
            SELECT
                p.policyNo,
                p.status,
                ph.firstName + ' ' + ph.lastName AS customer,
                pr.productName,
                p.sumInsured,
                p.totalPremium,
                p.startDate,
                p.endDate
            FROM IMPS.POLICY p
            JOIN IMPS.POLICYHOLDER ph ON ph.customerID = p.customerID
            JOIN IMPS.PRODUCT pr ON pr.productID = p.productID
            WHERE p.policyID = @id";
    }

    private static string GetClaimReportSql(int? claimId)
    {
        if (claimId == null)
        {
            return @"
                SELECT claimNo, policyID, claimType, status, estimatedValue, lossDate
                FROM IMPS.CLAIM
                ORDER BY claimID DESC";
        }

        return @"
            SELECT claimNo, policyID, claimType, status, estimatedValue, lossDate
            FROM IMPS.CLAIM
            WHERE claimID = @id";
    }
}
