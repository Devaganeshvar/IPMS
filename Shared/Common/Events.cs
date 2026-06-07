namespace IPMS.Core;

public class PolicyStatusChangedEventArgs : EventArgs
{
    public int PolicyId { get; init; }

    public string OldStatus { get; init; } = string.Empty;

    public string NewStatus { get; init; } = string.Empty;

    public string Actor { get; init; } = string.Empty;

    public DateTime Timestamp { get; init; } = DateTime.Now;
}

public class ClaimStatusChangedEventArgs : EventArgs
{
    public int ClaimId { get; init; }

    public string OldStatus { get; init; } = string.Empty;

    public string NewStatus { get; init; } = string.Empty;

    public string Actor { get; init; } = string.Empty;

    public DateTime Timestamp { get; init; } = DateTime.Now;
}

public class PremiumPaidEventArgs : EventArgs
{
    public int PolicyId { get; init; }

    public decimal Amount { get; init; }

    public string TransactionId { get; init; } = string.Empty;

    public DateTime Timestamp { get; init; } = DateTime.Now;
}
