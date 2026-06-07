namespace IPMS.Features.Profile.Records;

/// Immutable profile display record.
/// Demonstrates the use of a record type.
public record ProfileRecord(
    int UserId,
    string Username,
    string Email,
    string Role,
    int? LinkedEntityId,
    DateTime? LastLogin,
    DateTime? SessionStart)
{
    public string SessionInfo =>
        SessionStart.HasValue
            ? $"Active since {SessionStart.Value:dd MMM yyyy HH:mm}"
            : "No active session";

    public override string ToString()
    {
        return $"[{Role}] {Username} | {Email}";
    }
}