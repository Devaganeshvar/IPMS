using IPMS.Core.Interfaces;
namespace IPMS.Core.Utilities;

/// <summary>
/// Base exporter — demonstrates ABSTRACT CLASS, DELEGATES (Action callback),
/// ASYNC PROGRAMMING, and IExporter interface.
/// </summary>
public abstract class FileExporter : IExporter
{
    public abstract string Format { get; }
    public abstract string Extension { get; }

    // ── DELEGATE: progress callback (Action<string>) ─────────────────────────
    public Action<string>? OnProgress { get; set; }

    // ── DELEGATE: error handler (Action<Exception>) ──────────────────────────
    public Action<Exception>? OnError { get; set; }

    /// <summary>Template method — calls WriteContentAsync implemented by subclasses.</summary>
    public async Task<string> ExportAsync(string content, string fileName)
    {
        var folder = AppSettings.ReportsFolder;
        Directory.CreateDirectory(folder);
        var fullPath = Path.GetFullPath(Path.Combine(folder, $"{fileName}.{Extension}"));
        try
        {
            OnProgress?.Invoke($"Exporting {Format}...");
            await WriteContentAsync(fullPath, content);
            OnProgress?.Invoke($"Saved: {fullPath}");
            return fullPath;
        }
        catch (Exception ex)
        {
            OnError?.Invoke(ex);
            throw;
        }
    }

    /// <summary>Subclasses write the actual content — Abstract Method Pattern.</summary>
    protected abstract Task WriteContentAsync(string fullPath, string content);

    // ── StartupJobRunner (here to demonstrate ASYNC + Task.WhenAll) ───────────
    public static async Task RunStartupJobsAsync(string conn)
    {
        Console.ForegroundColor = ConsoleColor.DarkGray; Console.WriteLine("  Running startup jobs..."); Console.ResetColor();
        await Task.WhenAll(
            Task.Run(() => ExecSql(conn, "UPDATE IMPS.POLICY SET status='Lapsed' WHERE status='Active' AND endDate<GETDATE() AND EXISTS(SELECT 1 FROM IMPS.RENEWAL r WHERE r.policyID=POLICY.policyID AND r.gracePeriodEnd<GETDATE() AND r.status='Pending')")),
            Task.Run(() => ExecSql(conn, "UPDATE IMPS.QUOTATION SET status='Expired' WHERE status='Pending' AND expiresAt<GETDATE()")),
            Task.Run(() => ExecSql(conn, "INSERT INTO IMPS.RENEWAL(policyID,renewalDate,renewPremium,status) SELECT p.policyID,p.endDate,p.totalPremium,'Pending' FROM IMPS.POLICY p WHERE p.status='Active' AND p.endDate BETWEEN GETDATE() AND DATEADD(DAY,90,GETDATE()) AND NOT EXISTS(SELECT 1 FROM IMPS.RENEWAL r WHERE r.policyID=p.policyID AND r.status='Pending')")),
            Task.Run(() => ExecSql(conn, "UPDATE IMPS.INSURANCE_OFFICER SET isOperationalRightsSuspended=1 WHERE licenceExpiry<GETDATE() AND isOperationalRightsSuspended=0"))
        );
        Console.ForegroundColor = ConsoleColor.DarkGray; Console.WriteLine("  Startup jobs done."); Console.ResetColor();
    }
    private static void ExecSql(string conn, string sql)
    { try { using var c = new SqlConnection(conn); c.Open(); new SqlCommand(sql, c).ExecuteNonQuery(); } catch { } }
}

// Singleton ID generators (same logic, just consolidated here)
public sealed class PolicyNumberGenerator
{
    private static PolicyNumberGenerator? _i; private static readonly object _lk = new();
    private int _c = 0; private readonly int _yr = DateTime.Now.Year; private PolicyNumberGenerator() { }
    public static PolicyNumberGenerator GetInstance() { if (_i != null) return _i; lock (_lk) { _i ??= new(); } return _i; }
    public string GenerateId(string? line = null) { lock (_lk) { if (_c >= 999999) throw new Exception("Policy ID exhausted."); return line != null ? $"POL-{line.ToUpper()}-{_yr}-{(++_c):D6}" : $"POL-{_yr}-{(++_c):D6}"; } }
    public void Seed(int last) { lock (_lk) { _c = last; } }
}
public sealed class ClaimNumberGenerator
{
    private static ClaimNumberGenerator? _i; private static readonly object _lk = new();
    private int _c = 0; private readonly int _yr = DateTime.Now.Year; private ClaimNumberGenerator() { }
    public static ClaimNumberGenerator GetInstance() { if (_i != null) return _i; lock (_lk) { _i ??= new(); } return _i; }
    public string GenerateId(string? line = null) { lock (_lk) { return line != null ? $"CLM-{line.ToUpper()}-{_yr}-{(++_c):D6}" : $"CLM-{_yr}-{(++_c):D6}"; } }
}
public sealed class CustomerIdGenerator
{
    private static CustomerIdGenerator? _i; private static readonly object _lk = new();
    private int _c = 0; private readonly int _yr = DateTime.Now.Year; private CustomerIdGenerator() { }
    public static CustomerIdGenerator GetInstance() { if (_i != null) return _i; lock (_lk) { _i ??= new(); } return _i; }
    public string GenerateId() { lock (_lk) { return $"CUS-{_yr}-{(++_c):D6}"; } }
}

// AppSettings (kept here to be accessible via global using)
public static class AppSettings
{
    private static Microsoft.Extensions.Configuration.IConfiguration? _cfg;

    public static void Load(Microsoft.Extensions.Configuration.IConfiguration c)
    {
        _cfg = c;
    }

    public static string ConnectionString =>
        _cfg?["ConnectionStrings:InsuranceDB"]
        ?? "Server=DEVAGANESHVAR;Database=InsuranceDB;Integrated Security=True;TrustServerCertificate=True;";

    public static int SessionTimeoutPolicyholder =>
        int.Parse(_cfg?["AppSettings:SessionTimeoutPolicyholder"] ?? "30");

    public static int SessionTimeoutStaff =>
        int.Parse(_cfg?["AppSettings:SessionTimeoutStaff"] ?? "60");

    public static int MaxLoginAttempts =>
        int.Parse(_cfg?["AppSettings:MaxLoginAttempts"] ?? "5");

    public static int QuotationValidityDays =>
        int.Parse(_cfg?["AppSettings:QuotationValidityDays"] ?? "30");

    public static int GracePeriodDays =>
        int.Parse(_cfg?["AppSettings:GracePeriodDays"] ?? "30");

    public static string ReportsFolder =>
        _cfg?["AppSettings:ReportsFolder"] ?? "Reports";
}
