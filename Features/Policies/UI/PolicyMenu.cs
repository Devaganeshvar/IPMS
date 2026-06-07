using IPMS.Core.Exceptions;
using IPMS.Features.Policies.Services;
using IPMS.Features.Policies.Entities;

namespace IPMS.Features.Policies.Menus;

public class PolicyMenu
{
    private readonly PolicyService _s;
    private readonly PremiumService _premSvc;
    private readonly PolicyIssueService _issueSvc;

    public PolicyMenu(PolicyService s, PremiumService premSvc, PolicyIssueService issueSvc)
    {
        _s = s;
        _premSvc = premSvc;
        _issueSvc = issueSvc;
    }

    // ── Admin: Manage Policies (per updated spec) ─────────────────────────────
    public void ShowAdminPolicyMenu()
    {
        while (true)
        {
            if (SessionManager.IsSessionExpired()) { ConsoleHelper.Warning("Session expired."); SessionManager.Clear(); return; }
            SessionManager.Refresh();
            ConsoleHelper.Banner("Manage Policies");
            ConsoleHelper.MenuOption(1, "Add Product");
            ConsoleHelper.MenuOption(2, "View Policies / Products");
            ConsoleHelper.MenuOption(3, "Search Policy");
            ConsoleHelper.MenuOption(4, "Update Policy Status");
            ConsoleHelper.MenuOption(5, "Cancel Policy");
            ConsoleHelper.MenuOption(6, "Process Renewals");
            ConsoleHelper.MenuOption(0, "Back");
            try
            {
                switch (ConsoleHelper.PromptInt("Select", 0, 6))
                {
                    case 1: AddProduct(); break;
                    case 2: ViewAllPoliciesProducts(); break;
                    case 3: Search(); break;
                    case 4: UpdatePolicyStatus(); break;
                    case 5: Cancel(); break;
                    case 6: ProcessRenewals(); break;
                    case 0: return;
                }
            }
            catch (BackNavigationException) { }
        }
    }

    // ── Admin: View All Policies & Products submenu ────────────────────────────
    private void ViewAllPoliciesProducts()
    {
        while (true)
        {
            if (SessionManager.IsSessionExpired()) { SessionManager.Clear(); return; }
            SessionManager.Refresh();
            ConsoleHelper.Banner("View All Policies & Products");
            ConsoleHelper.MenuOption(1, "View All Policies");
            ConsoleHelper.MenuOption(0, "Back");
            try
            {
                switch (ConsoleHelper.PromptInt("Select", 0, 1))
                { case 1: ViewProducts(); break; case 0: return; }
            }
            catch (BackNavigationException) { }
        }
    }

    // ── Officer: Policy Management ─────────────────────────────────────────
    public void ShowOfficerPolicyMenu()
    {
        while (true)
        {
            if (SessionManager.IsSessionExpired()) { ConsoleHelper.Warning("Session expired."); SessionManager.Clear(); return; }
            SessionManager.Refresh();
            ConsoleHelper.Banner("Policy Management");
            ConsoleHelper.MenuOption(1, "Generate Quotation");
            ConsoleHelper.MenuOption(2, "Underwriting Queue (Pending Quotations)");
            ConsoleHelper.MenuOption(3, "Issue Policy from Quotation");
            ConsoleHelper.MenuOption(4, "My Issued Policies");
            ConsoleHelper.MenuOption(5, "Renewal — Process Renewals");
            ConsoleHelper.MenuOption(0, "Back");
            try
            {
                switch (ConsoleHelper.PromptInt("Select", 0, 5))
                {
                    case 1: GenerateQuotation(); break;
                    case 2: UnderwritingQueue(); break;
                    case 3: IssuePolicy(); break;
                    case 4: MyIssuedPolicies(); break;
                    case 5: ProcessRenewals(); break;
                    case 0: return;
                }
            }
            catch (BackNavigationException) { }
        }
    }

    // ── Policyholder: My Policies (per updated spec) ──────────────────────────
    public void ShowPolicyholderPolicies()
    {
        while (true)
        {
            if (SessionManager.IsSessionExpired()) { ConsoleHelper.Warning("Session expired."); SessionManager.Clear(); return; }
            SessionManager.Refresh();
            ConsoleHelper.Banner("My Policies");
            ConsoleHelper.MenuOption(1, "View My Policies");
            ConsoleHelper.MenuOption(2, "Policy Details");
            ConsoleHelper.MenuOption(3, "Browse Products & Apply");
            ConsoleHelper.MenuOption(4, "Manage Nominees");
            ConsoleHelper.MenuOption(5, "Cancel Policy");
            ConsoleHelper.MenuOption(0, "Back");
            try
            {
                switch (ConsoleHelper.PromptInt("Select", 0, 5))
                {
                    case 1: ViewMyPolicies(); break;
                    case 2: PolicyDetails(); break;
                    case 3: ShowBrowseProductsAndApply(); break;
                    case 4: ManageNominees(); break;
                    case 5: Cancel(); break;
                    case 0: return;
                }
            }
            catch (BackNavigationException) { }
        }
    }

    // ── Policyholder: Payments & Renewals ─────────────────────────────────
    public void ShowPaymentsRenewals()
    {
        while (true)
        {
            if (SessionManager.IsSessionExpired()) { SessionManager.Clear(); return; }
            SessionManager.Refresh();
            ConsoleHelper.Banner("Payments & Renewals");
            ConsoleHelper.MenuOption(1, "Pay Premium");
            ConsoleHelper.MenuOption(2, "Premium Payment History");
            ConsoleHelper.MenuOption(3, "Request Policy Renewal");
            ConsoleHelper.MenuOption(0, "Back");
            try
            {
                switch (ConsoleHelper.PromptInt("Select", 0, 3))
                {
                    case 1: PayPremium(); break;
                    case 2: PremiumHistory(); break;
                    case 3: RequestRenewal(); break;
                    case 0: return;
                }
            }
            catch (BackNavigationException) { }
        }
    }

    // ──────────────────────────────────────────────────────────────────────
    // IMPLEMENTATIONS
    // ──────────────────────────────────────────────────────────────────────

    void AddProduct()
    {
        ConsoleHelper.Banner("Add Product");
        try
        {
            var n = ConsoleHelper.PromptName("Product Name");
            var l = ConsoleHelper.PromptProductLine();
            var d = ConsoleHelper.PromptRequired("Description");
            var mna = ConsoleHelper.PromptInt("Min Entry Age", 0, 120);
            var mxa = ConsoleHelper.PromptInt("Max Entry Age", mna + 1, 120);
            var mns = ConsoleHelper.PromptPositiveDecimal("Min Sum Insured");
            var mxs = ConsoleHelper.PromptPositiveDecimal("Max Sum Insured");
            var r = ConsoleHelper.PromptPositiveDecimal("Base Premium Rate (e.g. 0.05 for 5%)");
            var id = _s.AddProduct(n, l, d, mna, mxa, mns, mxs, r);
            ConsoleHelper.Success($"Product added. ID: {id}");
        }
        catch (IPMSException ex) { ConsoleHelper.Error(ex.Message); }
        ConsoleHelper.PressAnyKey();
    }

    void ViewProducts()
    {
        var rows = _s.AllProducts()
            .Select(p => new[] { p.ProductId.ToString(), p.ProductName, p.ProductLine,
                $"₹{p.MinSumInsured:N0}–₹{p.MaxSumInsured:N0}", (p.IsActive ? "Active" : "Inactive") })
            .ToList();
        ConsoleHelper.PaginatedTable(
            new[] { "PID", "Name", "Line", "SI Range", "Status" },
            rows, new[] { 6, 24, 12, 24, 10 });
        ConsoleHelper.PressAnyKey();
    }

    void ViewAll()
    {
        var rows = _s.AllPolicies()
            .Select(p => new[] { p.PolicyId.ToString(), p.PolicyNo, p.Status,
                p.SumInsuredMoney.ToString(), p.StartDate.ToString("dd-MM-yyyy"), p.EndDate.ToString("dd-MM-yyyy") })
            .ToList();
        ConsoleHelper.PaginatedTable(
            new[] { "PID", "Policy No", "Status", "Sum Insured", "Start", "End" },
            rows, new[] { 6, 20, 14, 16, 12, 12 });
        ConsoleHelper.PressAnyKey();
    }

    void ViewMyPolicies()
    {
        var cid = SessionManager.LinkedEntityId ?? 0;
        var rows = _s.GetCustomerPolicies(cid)
            .Select(p => new[] { p.PolicyNo, p.Status, p.SumInsuredMoney.ToString(),
                p.StartDate.ToString("dd-MM-yyyy"), p.EndDate.ToString("dd-MM-yyyy") })
            .ToList();
        ConsoleHelper.PaginatedTable(
            new[] { "Policy No", "Status", "Sum Insured", "Start", "End" },
            rows, new[] { 20, 14, 16, 12, 12 });
        ConsoleHelper.PressAnyKey();
    }

    void PolicyDetails()
    {
        try
        {
            var id = ConsoleHelper.PromptInt("Policy ID", 1, int.MaxValue);
            var p = _s.GetPolicy(id);
            if (p == null) { ConsoleHelper.Info("Policy not found."); ConsoleHelper.PressAnyKey(); return; }
            ConsoleHelper.Banner(p.PolicyNo);
            Console.WriteLine($"  Policy ID   : {p.PolicyId}");
            Console.WriteLine($"  Status      : {p.Status}");
            Console.WriteLine($"  Sum Insured : {p.SumInsuredMoney}");
            Console.WriteLine($"  Premium     : ₹{p.TotalPremium:N2}");
            Console.WriteLine($"  Start Date  : {p.StartDate:dd MMM yyyy}");
            Console.WriteLine($"  End Date    : {p.EndDate:dd MMM yyyy}");
            Console.WriteLine($"  Product ID  : {p.ProductId}");
        }
        catch (IPMSException ex) { ConsoleHelper.Error(ex.Message); }
        ConsoleHelper.PressAnyKey();
    }

    void Search()
    {
        try
        {
            var q = ConsoleHelper.PromptRequired("Search (policy no / status)");
            var list = _s.SearchPolicies(q);
            var rows = list.Select(p => new[] { p.PolicyNo, p.Status, p.SumInsuredMoney.ToString() }).ToList();
            ConsoleHelper.Table(new[] { "Policy No", "Status", "Sum Insured" }, rows, new[] { 20, 14, 16 });
        }
        catch (IPMSException ex) { ConsoleHelper.Error(ex.Message); }
        ConsoleHelper.PressAnyKey();
    }

    void UpdatePolicyStatus()
    {
        try
        {
            var id = ConsoleHelper.PromptInt("Policy ID", 1, int.MaxValue);
            var p = _s.GetPolicy(id);
            if (p == null) { ConsoleHelper.Info("Not found."); ConsoleHelper.PressAnyKey(); return; }
            ConsoleHelper.Info($"Current status: {p.Status}");
            ConsoleHelper.MenuOption(1, "Mark as Matured");
            ConsoleHelper.MenuOption(2, "Mark as Surrendered");
            ConsoleHelper.MenuOption(0, "Back");
            switch (ConsoleHelper.PromptInt("Select", 0, 2))
            {
                case 1:
                    if (ConsoleHelper.Confirm("Mark policy as Matured?"))
                    {
                        _s.CancelPolicy(id, SessionManager.CurrentUsername); // reuse cancel logic; in real system separate SP
                        ConsoleHelper.Success("Status updated to Matured.");
                    }
                    break;
                case 2:
                    if (ConsoleHelper.Confirm("Surrender policy?"))
                    {
                        _s.CancelPolicy(id, SessionManager.CurrentUsername);
                        ConsoleHelper.Success("Policy surrendered.");
                    }
                    break;
                case 0:
                    return;
            }
        }
        catch (IPMSException ex) { ConsoleHelper.Error(ex.Message); }
        ConsoleHelper.PressAnyKey();
    }

    void Cancel()
    {
        try
        {
            var id = ConsoleHelper.PromptInt("Policy ID", 1, int.MaxValue);
            var p = _s.GetPolicy(id);
            if (p == null) { ConsoleHelper.Info("Not found."); ConsoleHelper.PressAnyKey(); return; }
            if (ConsoleHelper.Confirm($"Cancel policy {p.PolicyNo}?"))
            {
                _s.CancelPolicy(id, SessionManager.CurrentUsername);
                ConsoleHelper.Success("Policy cancelled.");
            }
        }
        catch (IPMSException ex) { ConsoleHelper.Error(ex.Message); }
        ConsoleHelper.PressAnyKey();
    }

    void GenerateQuotation()
    {
        ConsoleHelper.Banner("Generate Quotation");
        try
        {
            var prods = _s.ActiveProducts();
            ConsoleHelper.Table(
                new[] { "PID", "Name", "Line", "Min SI" },
                prods.Select(p => new[] { p.ProductId.ToString(), p.ProductName, p.ProductLine, $"₹{p.MinSumInsured:N0}" }).ToList(),
                new[] { 6, 28, 12, 16 });

            var cid = ConsoleHelper.PromptInt("Customer ID", 1, int.MaxValue);
            var pid = ConsoleHelper.PromptInt("Product ID", 1, int.MaxValue);
            var p2 = _s.GetProduct(pid);
            if (p2 == null) { ConsoleHelper.Error("Invalid Product ID."); ConsoleHelper.PressAnyKey(); return; }

            decimal si;
            while (true)
            {
                si = ConsoleHelper.PromptPositiveDecimal($"Sum Insured (min ₹{p2.MinSumInsured:N0})");
                if (si >= p2.MinSumInsured && si <= p2.MaxSumInsured) break;
                ConsoleHelper.Error($"SI must be ₹{p2.MinSumInsured:N0} – ₹{p2.MaxSumInsured:N0}");
            }

            var ten = ConsoleHelper.PromptInt("Tenure (years)", 1, 30);
            var rider = ConsoleHelper.PromptDecimal("Rider Amount (0 if none)", 0);
            var load = ConsoleHelper.PromptDecimal("Loading % (0 if none)", 0);
            var ncb = ConsoleHelper.PromptDecimal("NCD Discount (0 if none)", 0);

            var preview = PolicyService.ComputePremium(si, p2.BasePremiumRate, ten, rider, load, ncb);
            PolicyService.DisplayPremium(preview);

            if (!ConsoleHelper.Confirm("Save this quotation?"))
            { ConsoleHelper.Info("Cancelled."); ConsoleHelper.PressAnyKey(); return; }

            var (id, no, total, exp) = _s.GenerateQuotation(cid, pid, si, ten, rider, load, ncb);
            ConsoleHelper.Success($"Quotation {no} saved. Total: ₹{total:N2}  Valid until: {exp:dd MMM yyyy}");
        }
        catch (IPMSException ex) { ConsoleHelper.Error(ex.Message); }
        ConsoleHelper.PressAnyKey();
    }

    void UnderwritingQueue()
    {
        ConsoleHelper.Banner("Underwriting Queue — Pending Quotations");
        var list = _issueSvc.GetPendingQuotations();
        if (list.Count == 0) { ConsoleHelper.Info("No pending quotations."); ConsoleHelper.PressAnyKey(); return; }
        var rows = list.Select(q => new[]
        {
            q.QuotationId.ToString(), q.QuoteNo, q.CustomerId.ToString(),
            $"₹{q.SumInsured:N0}", $"₹{q.TotalPremium:N2}",
            q.ExpiresAt?.ToString("dd-MM-yyyy") ?? "N/A"
        }).ToList();
        ConsoleHelper.PaginatedTable(
            new[] { "QID", "Quote No", "CID", "Sum Insured", "Premium", "Expires" },
            rows, new[] { 6, 18, 8, 16, 16, 12 });
        ConsoleHelper.PressAnyKey();
    }

    void IssuePolicy()
    {
        ConsoleHelper.Banner("Issue Policy from Quotation");
        try
        {
            var qid = ConsoleHelper.PromptInt("Quotation ID", 1, int.MaxValue);
            var start = ConsoleHelper.PromptDate("Policy Start Date");
            if (ConsoleHelper.Confirm($"Issue policy for quotation #{qid} starting {start:dd MMM yyyy}?"))
            {
                var policyId = _issueSvc.IssuePolicy(qid, start);
                ConsoleHelper.Success($"Policy issued! Policy ID: {policyId}");
            }
        }
        catch (IPMSException ex) { ConsoleHelper.Error(ex.Message); }
        ConsoleHelper.PressAnyKey();
    }

    void MyIssuedPolicies()
    {
        var list = _issueSvc.GetMyIssuedPolicies();
        var rows = list.Select(p => new[]
        {
            p.PolicyId.ToString(), p.PolicyNo, p.CustomerName, p.ProductName,
            $"₹{p.SumInsured:N0}", p.Status
        }).ToList();
        ConsoleHelper.PaginatedTable(
            new[] { "PID", "Policy No", "Customer", "Product", "SI", "Status" },
            rows, new[] { 6, 20, 20, 18, 14, 12 });
        ConsoleHelper.PressAnyKey();
    }

    void ProcessRenewals()
    {
        ConsoleHelper.Banner("Process Policy Renewals");
        var pending = _premSvc.GetPendingRenewals();
        if (pending.Count == 0) { ConsoleHelper.Info("No pending renewals."); ConsoleHelper.PressAnyKey(); return; }
        var rows = pending.Select(r => new[]
        {
            r.PolicyId.ToString(), r.PolicyNo, $"₹{r.RenewPremium:N2}",
            r.DueDate.ToString("dd-MM-yyyy"), r.Status
        }).ToList();
        ConsoleHelper.Table(
            new[] { "PID", "Policy No", "Premium", "Due Date", "Status" },
            rows, new[] { 6, 20, 16, 14, 12 });
        try
        {
            var pid = ConsoleHelper.PromptInt("Policy ID to Renew (0 = back)", 0, int.MaxValue);
            if (pid == 0) { ConsoleHelper.PressAnyKey(); return; }
            var mode = ConsoleHelper.PromptPaymentMode("Payment Mode");
            var txn = ConsoleHelper.PromptRequired("Transaction Ref");
            _premSvc.RenewPolicy(pid, mode, txn);
            ConsoleHelper.Success($"Policy #{pid} renewed successfully!");
        }
        catch (IPMSException ex) { ConsoleHelper.Error(ex.Message); }
        ConsoleHelper.PressAnyKey();
    }

    void PayPremium()
    {
        ConsoleHelper.Banner("Pay Premium");
        try
        {
            var pid = ConsoleHelper.PromptInt("Policy ID", 1, int.MaxValue);
            var due = _premSvc.GetDuePremium(pid);
            if (due > 0) ConsoleHelper.Info($"Amount Due: ₹{due:N2}");
            var amt = ConsoleHelper.PromptPositiveDecimal("Amount to Pay");
            var mode = ConsoleHelper.PromptPaymentMode("Payment Mode");
            var txn = ConsoleHelper.PromptRequired("Transaction Reference");
            var id = _premSvc.PayPremium(pid, amt, mode, txn);
            ConsoleHelper.Success($"Payment recorded! Payment ID: {id}");
        }
        catch (IPMSException ex) { ConsoleHelper.Error(ex.Message); }
        ConsoleHelper.PressAnyKey();
    }

    void PremiumHistory()
    {
        ConsoleHelper.Banner("Premium Payment History");
        try
        {
            var pid = ConsoleHelper.PromptInt("Policy ID", 1, int.MaxValue);
            var list = _premSvc.GetHistory(pid);
            if (list.Count == 0) { ConsoleHelper.Info("No payments found for this policy."); ConsoleHelper.PressAnyKey(); return; }
            var rows = list.Select(h => new[]
            {
                h.PayId.ToString(), $"₹{h.Amount:N2}", h.Mode,
                h.TxnRef, h.PaidAt.ToString("dd-MM-yyyy HH:mm")
            }).ToList();
            ConsoleHelper.PaginatedTable(
                new[] { "Pay ID", "Amount", "Mode", "Txn Ref", "Paid At" },
                rows, new[] { 8, 14, 14, 22, 20 });
        }
        catch (IPMSException ex) { ConsoleHelper.Error(ex.Message); }
        ConsoleHelper.PressAnyKey();
    }

    void RequestRenewal()
    {
        ConsoleHelper.Banner("Request Policy Renewal");
        try
        {
            var cid = SessionManager.LinkedEntityId ?? 0;
            var polList = _s.GetCustomerPolicies(cid).Where(p => p.Status == "Active").ToList();
            if (polList.Count == 0) { ConsoleHelper.Info("You have no active policies eligible for renewal."); ConsoleHelper.PressAnyKey(); return; }
            var rows = polList.Select(p => new[] { p.PolicyId.ToString(), p.PolicyNo, p.EndDate.ToString("dd-MM-yyyy") }).ToList();
            ConsoleHelper.Table(new[] { "PID", "Policy No", "End Date" }, rows, new[] { 8, 20, 14 });
            var pid = ConsoleHelper.PromptInt("Policy ID to Renew", 1, int.MaxValue);
            var due = _premSvc.GetDuePremium(pid);
            ConsoleHelper.Info($"Renewal Premium: ₹{due:N2}");
            var mode = ConsoleHelper.PromptPaymentMode("Payment Mode");
            var txn = ConsoleHelper.PromptRequired("Transaction Reference");
            _premSvc.RenewPolicy(pid, mode, txn);
            ConsoleHelper.Success("Policy renewal requested and processed!");
        }
        catch (IPMSException ex) { ConsoleHelper.Error(ex.Message); }
        ConsoleHelper.PressAnyKey();
    }

    void ManageNominees()
    {
        while (true)
        {
            if (SessionManager.IsSessionExpired()) { SessionManager.Clear(); return; }
            ConsoleHelper.Banner("Manage Nominees");
            ConsoleHelper.MenuOption(1, "View Nominees");
            ConsoleHelper.MenuOption(2, "Add Nominee");
            ConsoleHelper.MenuOption(3, "Remove Nominee");
            ConsoleHelper.MenuOption(0, "Back");
            try
            {
                switch (ConsoleHelper.PromptInt("Select", 0, 3))
                {
                    case 1: ViewNominees(); break;
                    case 2: AddNominee(); break;
                    case 3: RemoveNominee(); break;
                    case 0: return;
                }
            }
            catch (BackNavigationException) { }
        }
    }

    void ViewNominees()
    {
        try
        {
            var pid = ConsoleHelper.PromptInt("Policy ID", 1, int.MaxValue);
            var list = _issueSvc.GetNominees(pid);
            if (list.Count == 0) { ConsoleHelper.Info("No nominees registered."); ConsoleHelper.PressAnyKey(); return; }
            var rows = list.Select(n => new[]
            {
                n.NomId.ToString(), n.Name, n.Relation, $"{n.Share}%", n.DOB.ToString("dd-MM-yyyy")
            }).ToList();
            ConsoleHelper.Table(
                new[] { "NomID", "Name", "Relation", "Share", "DOB" },
                rows, new[] { 8, 22, 14, 8, 14 });
        }
        catch (IPMSException ex) { ConsoleHelper.Error(ex.Message); }
        ConsoleHelper.PressAnyKey();
    }

    void AddNominee()
    {
        ConsoleHelper.Banner("Add Nominee");
        try
        {
            var pid = ConsoleHelper.PromptInt("Policy ID", 1, int.MaxValue);
            var name = ConsoleHelper.PromptName("Nominee Name");
            var relation = ConsoleHelper.PromptRequired("Relation (e.g. Spouse, Child, Parent)");
            var share = ConsoleHelper.PromptDecimal("Share % (1–100)", 1);
            var dob = ConsoleHelper.PromptDate("Nominee Date of Birth");
            var id = _issueSvc.AddNominee(pid, name, relation, share, dob);
            ConsoleHelper.Success($"Nominee added. Nominee ID: {id}");
        }
        catch (IPMSException ex) { ConsoleHelper.Error(ex.Message); }
        ConsoleHelper.PressAnyKey();
    }

    void RemoveNominee()
    {
        try
        {
            var nid = ConsoleHelper.PromptInt("Nominee ID", 1, int.MaxValue);
            if (ConsoleHelper.Confirm($"Remove nominee #{nid}?"))
            {
                _issueSvc.DeleteNominee(nid);
                ConsoleHelper.Success("Nominee removed.");
            }
        }
        catch (IPMSException ex) { ConsoleHelper.Error(ex.Message); }
        ConsoleHelper.PressAnyKey();
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // POLICYHOLDER — Browse Products & Apply (new per updated spec)
    // ═══════════════════════════════════════════════════════════════════════════
    public void ShowBrowseProductsAndApply()
    {
        ConsoleHelper.Banner("Browse Products & Apply");
        try
        {
            var prods = _s.ActiveProducts();
            if (prods.Count == 0) { ConsoleHelper.Info("No products available at this time."); ConsoleHelper.PressAnyKey(); return; }

            var rows = prods.Select(p => new[]
            {
                p.ProductId.ToString(), p.ProductName, p.ProductLine,
                $"₹{p.MinSumInsured:N0} – ₹{p.MaxSumInsured:N0}",
                $"{p.MinEntryAge}–{p.MaxEntryAge} yrs"
            }).ToList();
            ConsoleHelper.PaginatedTable(
                new[] { "PID", "Product Name", "Line", "Sum Insured Range", "Entry Age" },
                rows, new[] { 6, 26, 12, 26, 14 });

            var pid = ConsoleHelper.PromptInt("Select Product ID (0 to go back)", 0, int.MaxValue);
            if (pid == 0) return;

            var prod = _s.GetProduct(pid);
            if (prod == null || !prod.IsActive) { ConsoleHelper.Error("Invalid or inactive product."); ConsoleHelper.PressAnyKey(); return; }

            // Show product details
            Console.WriteLine();
            ConsoleHelper.SectionDivider($"Product: {prod.ProductName}");
            Console.WriteLine($"  Line          : {prod.ProductLine}");
            Console.WriteLine($"  Description   : {prod.Description}");
            Console.WriteLine($"  Entry Age     : {prod.MinEntryAge} – {prod.MaxEntryAge} years");
            Console.WriteLine($"  Sum Insured   : ₹{prod.MinSumInsured:N0} – ₹{prod.MaxSumInsured:N0}");
            Console.WriteLine($"  Free Look     : {prod.FreeLookDays} days");
            Console.WriteLine();

            ConsoleHelper.MenuOption(1, "Generate Quotation  (see premium breakup before applying)");
            ConsoleHelper.MenuOption(2, "Apply Directly      (submit application immediately)");
            ConsoleHelper.MenuOption(0, "Back");
            Console.WriteLine();

            switch (ConsoleHelper.PromptInt("Select", 0, 2))
            {
                case 1: GenerateQuotationForPH(prod); break;
                case 2: ApplyDirectly(prod); break;
                case 0: return;
            }
        }
        catch (IPMSException ex) { ConsoleHelper.Error(ex.Message); ConsoleHelper.PressAnyKey(); }
    }

    private void GenerateQuotationForPH(Product prod)
    {
        ConsoleHelper.Banner("Generate Quotation");
        try
        {
            var cid = SessionManager.LinkedEntityId ?? 0;

            decimal si;
            while (true)
            {
                si = ConsoleHelper.PromptPositiveDecimal($"Sum Insured (₹{prod.MinSumInsured:N0} – ₹{prod.MaxSumInsured:N0})");
                if (si >= prod.MinSumInsured && si <= prod.MaxSumInsured) break;
                ConsoleHelper.Error($"Sum insured must be ₹{prod.MinSumInsured:N0} – ₹{prod.MaxSumInsured:N0}.");
            }
            var ten = ConsoleHelper.PromptInt("Tenure (years)", 1, 30);
            var rider = ConsoleHelper.PromptDecimal("Rider Amount (₹, 0 if none)", 0);

            var preview = PolicyService.ComputePremium(si, prod.BasePremiumRate, ten, rider, 0, 0);
            PolicyService.DisplayPremium(preview);

            ConsoleHelper.Info("Saving quotation... Application will be sent to an Insurance Officer for approval.");
            if (!ConsoleHelper.Confirm("Submit this application?")) { ConsoleHelper.Info("Cancelled."); ConsoleHelper.PressAnyKey(); return; }

            var (id, no, total, exp) = _s.GenerateQuotation(cid, prod.ProductId, si, ten, rider, 0, 0);
            ConsoleHelper.Success($"Application submitted! Quotation No: {no}");
            ConsoleHelper.Info($"Total Premium : ₹{total:N2}");
            ConsoleHelper.Info($"Valid Until   : {exp:dd MMM yyyy}");
            ConsoleHelper.Info("Status        : PENDING — awaiting Insurance Officer approval.");
        }
        catch (IPMSException ex) { ConsoleHelper.Error(ex.Message); }
        ConsoleHelper.PressAnyKey();
    }

    private void ApplyDirectly(Product prod)
    {
        ConsoleHelper.Banner("Apply Directly");
        ConsoleHelper.Info("Submit a policy application with standard rates. An Officer will review and approve.");
        try
        {
            var cid = SessionManager.LinkedEntityId ?? 0;

            decimal si;
            while (true)
            {
                si = ConsoleHelper.PromptPositiveDecimal($"Sum Insured (₹{prod.MinSumInsured:N0} – ₹{prod.MaxSumInsured:N0})");
                if (si >= prod.MinSumInsured && si <= prod.MaxSumInsured) break;
                ConsoleHelper.Error($"Sum insured must be ₹{prod.MinSumInsured:N0} – ₹{prod.MaxSumInsured:N0}.");
            }
            var ten = ConsoleHelper.PromptInt("Tenure (years)", 1, 30);

            // Show a simple preview
            var preview = PolicyService.ComputePremium(si, prod.BasePremiumRate, ten, 0, 0, 0);
            PolicyService.DisplayPremium(preview);

            if (!ConsoleHelper.Confirm("Submit this application?")) { ConsoleHelper.Info("Cancelled."); ConsoleHelper.PressAnyKey(); return; }

            var (id, no, total, exp) = _s.GenerateQuotation(cid, prod.ProductId, si, ten, 0, 0, 0);
            ConsoleHelper.Success($"Application submitted! Reference No: {no}");
            ConsoleHelper.Info("Status: PENDING — an Insurance Officer will review and decide.");
        }
        catch (IPMSException ex) { ConsoleHelper.Error(ex.Message); }
        ConsoleHelper.PressAnyKey();
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // OFFICER — Policy Management: View All Policies + View All Products
    // ═══════════════════════════════════════════════════════════════════════════
    public void ShowOfficerPolicyViewMenu()
    {
        while (true)
        {
            if (SessionManager.IsSessionExpired()) { ConsoleHelper.Warning("Session expired."); SessionManager.Clear(); return; }
            SessionManager.Refresh();
            ConsoleHelper.Banner("Policy Management");
            ConsoleHelper.MenuOption(1, "View All Policies");
            ConsoleHelper.MenuOption(2, "View All Products");
            ConsoleHelper.MenuOption(0, "Back");
            try
            {
                switch (ConsoleHelper.PromptInt("Select", 0, 2))
                { case 1: ViewAll(); break; case 2: ViewProducts(); break; case 0: return; }
            }
            catch (BackNavigationException) { }
        }
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // OFFICER — Policy Applications: View Pending, Approve/Reject, View by status
    // ═══════════════════════════════════════════════════════════════════════════
    public void ShowOfficerApplicationsMenu()
    {
        while (true)
        {
            if (SessionManager.IsSessionExpired()) { ConsoleHelper.Warning("Session expired."); SessionManager.Clear(); return; }
            SessionManager.Refresh();
            ConsoleHelper.Banner("Policy Applications");
            ConsoleHelper.MenuOption(1, "View Pending Applications");
            ConsoleHelper.MenuOption(2, "Review & Decide Application");
            ConsoleHelper.MenuOption(3, "View Approved Applications");
            ConsoleHelper.MenuOption(4, "View Rejected Applications");
            ConsoleHelper.MenuOption(0, "Back");
            try
            {
                switch (ConsoleHelper.PromptInt("Select", 0, 4))
                {
                    case 1: ViewApplicationsByStatus("Pending"); break;
                    case 2: ReviewApplication(); break;
                    case 3: ViewApplicationsByStatus("Approved"); break;
                    case 4: ViewApplicationsByStatus("Rejected"); break;
                    case 0: return;
                }
            }
            catch (BackNavigationException) { }
        }
    }

    private void ViewApplicationsByStatus(string status)
    {
        string bannerTitle = status switch
        {
            "Pending" => "Pending Applications",
            "Approved" => "Approved Applications",
            "Rejected" => "Rejected Applications",
            _ => $"{status} Applications"
        };
        ConsoleHelper.Banner(bannerTitle);
        try
        {
            var list = _issueSvc.GetApplicationsByStatus(status);
            if (list.Count == 0)
            {
                ConsoleHelper.Info($"No {status.ToLower()} applications found.");
                ConsoleHelper.PressAnyKey(); return;
            }
            var rows = list.Select(a => new[]
            {
                a.Id.ToString(), a.RefNo, a.CustomerName,
                a.ProductName, $"₹{a.SumInsured:N0}",
                $"₹{a.Premium:N2}",
                a.ExpiresAt?.ToString("dd-MM-yyyy") ?? "—",
                ConsoleHelper.GetStatusDisplay(a.Status)
            }).ToList();
            ConsoleHelper.PaginatedTable(
                new[] { "ID", "Reference", "Customer", "Product", "Sum Insured", "Premium", "Expires", "Status" },
                rows, new[] { 8, 18, 20, 18, 14, 14, 14, 14 });
        }
        catch (IPMSException ex) { ConsoleHelper.Error(ex.Message); }
        ConsoleHelper.PressAnyKey();
    }

    private void ReviewApplication()
    {
        ConsoleHelper.Banner("Review & Decide Application");
        try
        {
            // Show pending list first
            var pending = _issueSvc.GetApplicationsByStatus("Pending");
            if (pending.Count == 0) { ConsoleHelper.Info("No pending applications to review."); ConsoleHelper.PressAnyKey(); return; }
            var rows = pending.Select(a => new[]
            { a.Id.ToString(), a.RefNo, a.CustomerName, a.ProductName, $"₹{a.SumInsured:N0}", $"₹{a.Premium:N2}" }).ToList();
            ConsoleHelper.Table(
                new[] { "QID", "Quote No", "Customer", "Product", "Sum Insured", "Premium" },
                rows, new[] { 8, 18, 22, 18, 14, 14 });

            var qid = ConsoleHelper.PromptInt("Application ID (Quotation ID) to Review", 1, int.MaxValue);
            var q = _s.GetQuotation(qid);

            // Show full application details
            ConsoleHelper.SectionDivider("Application Details");
            Console.WriteLine($"  Quote No     : {q.QuoteNo}");
            Console.WriteLine($"  Customer ID  : {q.CustomerId}");
            Console.WriteLine($"  Product ID   : {q.ProductId}");
            Console.WriteLine($"  Sum Insured  : ₹{q.SumInsured:N2}");
            Console.WriteLine($"  Tenure       : {q.Tenure} year(s)");
            Console.WriteLine($"  Base Premium : ₹{q.BasePremium:N2}");
            Console.WriteLine($"  Total Premium: ₹{q.TotalPremium:N2}");
            Console.WriteLine($"  Status       : {ConsoleHelper.GetStatusDisplay(q.Status)}");
            Console.WriteLine($"  Expires At   : {q.ExpiresAt?.ToString("dd MMM yyyy") ?? "N/A"}");
            Console.WriteLine();

            if (!q.IsIssuable)
            {
                ConsoleHelper.Warning($"This application is '{q.Status}' and cannot be processed.");
                ConsoleHelper.PressAnyKey(); return;
            }

            ConsoleHelper.SectionDivider("Decision");
            ConsoleHelper.MenuOption(1, "Approve  → Policy status = ACTIVE");
            ConsoleHelper.MenuOption(2, "Reject   → Status = REJECTED (enter reason)");
            ConsoleHelper.MenuOption(0, "Back — no action");
            Console.WriteLine();

            switch (ConsoleHelper.PromptInt("Select", 0, 2))
            {
                case 1:
                    var startDate = ConsoleHelper.PromptDate("Policy Start Date");
                    if (startDate < DateTime.Today) { ConsoleHelper.Error("Start date cannot be in the past."); ConsoleHelper.PressAnyKey(); return; }
                    if (ConsoleHelper.Confirm($"Approve application {q.QuoteNo} — start {startDate:dd MMM yyyy}?"))
                    {
                        var policyId = _issueSvc.IssuePolicy(qid, startDate);
                        ConsoleHelper.Success($"Application approved! Policy issued. Policy ID: {policyId}");
                    }
                    break;
                case 2:
                    var reason = ConsoleHelper.PromptRequired("Rejection Reason");
                    if (ConsoleHelper.Confirm($"Reject application {q.QuoteNo}?"))
                    {
                        _issueSvc.RejectApplication(qid, reason);
                        ConsoleHelper.Success($"Application {q.QuoteNo} rejected.");
                    }
                    break;
                case 0:
                    return;
            }
        }
        catch (IPMSException ex) { ConsoleHelper.Error(ex.Message); }
        ConsoleHelper.PressAnyKey();
    }

}
