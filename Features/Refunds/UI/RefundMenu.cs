using IPMS.Core.Exceptions;
using IPMS.Features.Refunds.Services;

namespace IPMS.Features.Refunds.Menus;

/// Menu for refund-related operations.
public class RefundMenu
{
    private readonly RefundService _s;

    public RefundMenu(RefundService s)
    {
        _s = s;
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

            ConsoleHelper.Banner("Process Refund");

            ConsoleHelper.MenuOption(1, "Initiate Refund");
            ConsoleHelper.MenuOption(2, "Track Refund by Policy");
            ConsoleHelper.MenuOption(0, "Back");

            try
            {
                switch (ConsoleHelper.PromptInt("Select", 0, 2))
                {
                    case 1:
                        Initiate();
                        break;

                    case 2:
                        Track();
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

    private void Initiate()
    {
        try
        {
            var policyId =
                ConsoleHelper.PromptInt(
                    "Policy ID",
                    1,
                    int.MaxValue);

            var amount =
                ConsoleHelper.PromptPositiveDecimal(
                    "Refund Amount");

            var method =
                ConsoleHelper.PromptPaymentMode(
                    "Method");

            var refundId =
                _s.Initiate(
                    policyId,
                    amount,
                    method);

            ConsoleHelper.Success(
                $"Refund initiated. ID:{refundId}");
        }
        catch (IPMSException ex)
        {
            ConsoleHelper.Error(ex.Message);
        }

        ConsoleHelper.PressAnyKey();
    }

    private void Track()
    {
        try
        {
            var policyId =
                ConsoleHelper.PromptInt(
                    "Policy ID",
                    1,
                    int.MaxValue);

            var refunds =
                _s.GetByPolicy(policyId);

            var rows = refunds.Select(refund => new[]
            {
                refund.RefundId.ToString(),
                refund.TotalAmount.ToString("N2"),
                refund.Status,
                refund.Method,
                refund.PaidAt?.ToString("dd-MM-yyyy") ?? "Pending"
            }).ToList();

            ConsoleHelper.Table(
                new[]
                {
                    "RefundID",
                    "Amount",
                    "Status",
                    "Method",
                    "Paid Date"
                },
                rows,
                new[]
                {
                    10,
                    14,
                    12,
                    10,
                    14
                });
        }
        catch (IPMSException ex)
        {
            ConsoleHelper.Error(ex.Message);
        }

        ConsoleHelper.PressAnyKey();
    }
}