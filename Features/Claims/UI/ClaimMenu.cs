using IPMS.Core.Exceptions;
using IPMS.Features.Claims.Services;

namespace IPMS.Features.Claims.Menus;

public class ClaimMenu
{
    private readonly ClaimService _s;
    private readonly ClaimSettleService _settle;

    public ClaimMenu(ClaimService s, ClaimSettleService settle) { _s = s; _settle = settle; }

    // ── Admin ──────────────────────────────────────────────────────────────
    public void ShowAdminMenu()
    {
        while (true)
        {
            if (SessionManager.IsSessionExpired()) { ConsoleHelper.Warning("Session expired."); SessionManager.Clear(); return; }
            SessionManager.Refresh();
            ConsoleHelper.Banner("Claims & Refund Management");
            ConsoleHelper.MenuOption(1, "View All Claims");
            ConsoleHelper.MenuOption(2, "Search Claim");
            ConsoleHelper.MenuOption(3, "Approve / Reject Claim");
            ConsoleHelper.MenuOption(4, "Settle Approved Claim");
            ConsoleHelper.MenuOption(5, "Close Settled Claim");
            ConsoleHelper.MenuOption(6, "View Settled / Closed Claims");
            ConsoleHelper.MenuOption(0, "Back");
            try
            {
                switch (ConsoleHelper.PromptInt("Select", 0, 6))
                {
                    case 1: ViewAll(); break;
                    case 2: Search(); break;
                    case 3: ApproveReject(); break;
                    case 4: Settle(); break;
                    case 5: Close(); break;
                    case 6: ViewSettled(); break;
                    case 0: return;
                }
            }
            catch (BackNavigationException) { }
        }
    }

    // ── Officer ────────────────────────────────────────────────────────────
    public void ShowOfficerMenu()
    {
        while (true)
        {
            if (SessionManager.IsSessionExpired()) { ConsoleHelper.Warning("Session expired."); SessionManager.Clear(); return; }
            SessionManager.Refresh();
            ConsoleHelper.Banner("Claims & Refund Management");
            ConsoleHelper.MenuOption(1, "Process Claims (Approve/Reject)");
            ConsoleHelper.MenuOption(2, "Settle Approved Claims");
            ConsoleHelper.MenuOption(3, "Claim History");
            ConsoleHelper.MenuOption(0, "Back");
            try
            {
                switch (ConsoleHelper.PromptInt("Select", 0, 3))
                {
                    case 1: ApproveReject(); break;
                    case 2: Settle(); break;
                    case 3: ViewAll(); break;
                    case 0: return;
                }
            }
            catch (BackNavigationException) { }
        }
    }

    // ── Policyholder ───────────────────────────────────────────────────────
    public void ShowPolicyholderMenu()
    {
        while (true)
        {
            if (SessionManager.IsSessionExpired()) { ConsoleHelper.Warning("Session expired."); SessionManager.Clear(); return; }
            SessionManager.Refresh();
            ConsoleHelper.Banner("Claims & Refunds");
            ConsoleHelper.MenuOption(1, "File a Claim (FNOL)");
            ConsoleHelper.MenuOption(2, "Track My Claim Status");
            ConsoleHelper.MenuOption(3, "View Settled Claims");
            ConsoleHelper.MenuOption(0, "Back");
            try
            {
                switch (ConsoleHelper.PromptInt("Select", 0, 3))
                {
                    case 1: FileClaim(); break;
                    case 2: TrackClaim(); break;
                    case 3: ViewMySettled(); break;
                    case 0: return;
                }
            }
            catch (BackNavigationException) { }
        }
    }

    // ── Shared methods ─────────────────────────────────────────────────────
    void ViewAll()
    {
        var rows = _s.All()
            .Select(c => new[] { c.ClaimNo, c.PolicyId.ToString(), c.ClaimType,
                c.Status, $"₹{c.EstimatedValue:N2}", c.LossDate.ToString("dd-MM-yyyy") })
            .ToList();
        ConsoleHelper.PaginatedTable(
            new[] { "Claim No", "PID", "Type", "Status", "Est Value", "Loss Date" },
            rows, new[] { 18, 8, 16, 14, 14, 12 });
        ConsoleHelper.PressAnyKey();
    }

    void Search()
    {
        try
        {
            var q = ConsoleHelper.PromptRequired("Search (claim no / status)");
            var list = _s.Search(q);
            var rows = list.Select(c => new[] { c.ClaimNo, c.Status, $"₹{c.EstimatedValue:N2}" }).ToList();
            ConsoleHelper.Table(new[] { "Claim No", "Status", "Est Value" }, rows, new[] { 18, 14, 14 });
        }
        catch (IPMSException ex) { ConsoleHelper.Error(ex.Message); }
        ConsoleHelper.PressAnyKey();
    }

    void ApproveReject()
    {
        try
        {
            var id = ConsoleHelper.PromptInt("Claim ID", 1, int.MaxValue);
            var c = _s.Get(id);
            ConsoleHelper.Info($"Claim: {c.ClaimNo} | Status: {c.Status} | Est: ₹{c.EstimatedValue:N2}");
            if (c.Status != "Submitted" && c.Status != "UnderReview")
            {
                ConsoleHelper.Warning($"Claim is already '{c.Status}'. Only Submitted/UnderReview claims can be processed.");
                ConsoleHelper.PressAnyKey(); return;
            }
            ConsoleHelper.MenuOption(1, "Approve");
            ConsoleHelper.MenuOption(2, "Reject");
            ConsoleHelper.MenuOption(0, "Back");
            switch (ConsoleHelper.PromptInt("Select", 0, 2))
            {
                case 1:
                    _s.Approve(id);
                    ConsoleHelper.Success("Claim approved.");
                    break;
                case 2:
                    var reason = ConsoleHelper.PromptRequired("Rejection Reason");
                    _s.Reject(id, reason);
                    ConsoleHelper.Success("Claim rejected.");
                    break;
                case 0:
                    return;
            }
        }
        catch (IPMSException ex) { ConsoleHelper.Error(ex.Message); }
        ConsoleHelper.PressAnyKey();
    }

    void Settle()
    {
        ConsoleHelper.Banner("Settle Approved Claim");
        try
        {
            var id = ConsoleHelper.PromptInt("Claim ID", 1, int.MaxValue);
            var c = _s.Get(id);
            ConsoleHelper.Info($"Claim: {c.ClaimNo} | Status: {c.Status} | Estimated: ₹{c.EstimatedValue:N2}");
            var net = ConsoleHelper.PromptPositiveDecimal($"Net Payable Amount (max ₹{c.EstimatedValue:N2})");
            if (ConsoleHelper.Confirm($"Settle claim {c.ClaimNo} for ₹{net:N2}?"))
            {
                _settle.Settle(id, net);
                ConsoleHelper.Success("Claim settled successfully.");
            }
        }
        catch (IPMSException ex) { ConsoleHelper.Error(ex.Message); }
        ConsoleHelper.PressAnyKey();
    }

    void Close()
    {
        ConsoleHelper.Banner("Close Settled Claim");
        try
        {
            var id = ConsoleHelper.PromptInt("Claim ID", 1, int.MaxValue);
            var c = _s.Get(id);
            ConsoleHelper.Info($"Claim: {c.ClaimNo} | Status: {c.Status}");
            if (ConsoleHelper.Confirm($"Close claim {c.ClaimNo}?"))
            {
                _settle.Close(id);
                ConsoleHelper.Success("Claim closed.");
            }
        }
        catch (IPMSException ex) { ConsoleHelper.Error(ex.Message); }
        ConsoleHelper.PressAnyKey();
    }

    void ViewSettled()
    {
        var list = _settle.GetSettledClaims();
        var rows = list.Select(c => new[]
        {
            c.ClaimId.ToString(), c.ClaimNo, c.Status,
            $"₹{c.NetPayable:N2}", c.SettledAt?.ToString("dd-MM-yyyy") ?? "–"
        }).ToList();
        ConsoleHelper.PaginatedTable(
            new[] { "ID", "Claim No", "Status", "Net Payable", "Settled Date" },
            rows, new[] { 6, 18, 12, 14, 14 });
        ConsoleHelper.PressAnyKey();
    }

    void FileClaim()
    {
        ConsoleHelper.Banner("File a Claim (FNOL)");
        try
        {
            var pid = ConsoleHelper.PromptInt("Policy ID", 1, int.MaxValue);
            var type = ConsoleHelper.PromptRequired("Claim Type (e.g. Accident, Health, Fire)");
            DateTime ld;
            while (true)
            {
                ld = ConsoleHelper.PromptDate("Loss Date");
                if (ld <= DateTime.Today) break;
                ConsoleHelper.Error("Loss Date cannot be in the future.");
            }
            var desc = ConsoleHelper.PromptRequired("Loss Description");
            var est = ConsoleHelper.PromptPositiveDecimal("Estimated Value");
            var id = _s.Submit(pid, type, ld, desc, est);
            ConsoleHelper.Success($"Claim submitted! Claim ID: {id}");
        }
        catch (IPMSException ex) { ConsoleHelper.Error(ex.Message); }
        ConsoleHelper.PressAnyKey();
    }

    void TrackClaim()
    {
        try
        {
            var pid = ConsoleHelper.PromptInt("Policy ID", 1, int.MaxValue);
            var list = _s.GetByPolicy(pid);
            if (list.Count == 0) { ConsoleHelper.Info("No claims found for this policy."); ConsoleHelper.PressAnyKey(); return; }
            var rows = list.Select(c => new[]
            {
                c.ClaimNo, c.ClaimType, c.Status,
                $"₹{c.EstimatedValue:N2}", c.LossDate.ToString("dd-MM-yyyy")
            }).ToList();
            ConsoleHelper.Table(
                new[] { "Claim No", "Type", "Status", "Est Value", "Loss Date" },
                rows, new[] { 18, 16, 14, 14, 12 });
        }
        catch (IPMSException ex) { ConsoleHelper.Error(ex.Message); }
        ConsoleHelper.PressAnyKey();
    }

    void ViewMySettled()
    {
        try
        {
            var pid = ConsoleHelper.PromptInt("Policy ID", 1, int.MaxValue);
            var list = _s.GetByPolicy(pid).Where(c => c.Status == "Settled" || c.Status == "Closed").ToList();
            if (list.Count == 0) { ConsoleHelper.Info("No settled claims."); ConsoleHelper.PressAnyKey(); return; }
            var rows = list.Select(c => new[]
            {
                c.ClaimNo, c.Status, $"₹{c.EstimatedValue:N2}",
                c.NetPayable.HasValue ? $"₹{c.NetPayable:N2}" : "–"
            }).ToList();
            ConsoleHelper.Table(
                new[] { "Claim No", "Status", "Estimated", "Settled" },
                rows, new[] { 18, 12, 14, 14 });
        }
        catch (IPMSException ex) { ConsoleHelper.Error(ex.Message); }
        ConsoleHelper.PressAnyKey();
    }

    // ── Officer: Claims — read-only view per spec ─────────────────────────────
    public void ShowOfficerClaimHistory()
    {
        while (true)
        {
            if (SessionManager.IsSessionExpired()) { ConsoleHelper.Warning("Session expired."); SessionManager.Clear(); return; }
            SessionManager.Refresh();
            ConsoleHelper.Banner("Claims — History");
            ConsoleHelper.MenuOption(1, "View Claim History");
            ConsoleHelper.MenuOption(0, "Back");
            try
            {
                switch (ConsoleHelper.PromptInt("Select", 0, 1))
                { case 1: ViewAll(); break; case 0: return; }
            }
            catch (BackNavigationException) { }
        }
    }

}
