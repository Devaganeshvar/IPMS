using IPMS.Core;

namespace IPMS.Core.Records;

/// Immutable session snapshot record.
/// Demonstrates records with init-only properties.
/// The SessionManager static class manages the current session record.
public record UserSessionRecord(
    int UserId,
    UserRole Role,
    string Username,
    int? LinkedEntityId,
    DateTime LoginTime)
{
    public bool IsExpired(int timeoutMinutes)
    {
        return (DateTime.Now - LoginTime).TotalMinutes >= timeoutMinutes;
    }

    /// Returns a new session record with an updated login time.
    /// Demonstrates the use of the 'with' expression.
    public UserSessionRecord Refresh()
    {
        return this with { LoginTime = DateTime.Now };
    }

    public override string ToString()
    {
        return $"[Session: {Username} | {Role} | Since {LoginTime:HH:mm}]";
    }
}

/// Static manager responsible for maintaining the current user session.
public static class SessionManager
{
    private static UserSessionRecord? _current;

    public static int? CurrentUserId => _current?.UserId;

    public static UserRole? CurrentRole => _current?.Role;

    public static string CurrentUsername => _current?.Username ?? "";

    public static int? LinkedEntityId => _current?.LinkedEntityId;

    public static DateTime? LoginTime => _current?.LoginTime;

    public static bool IsLoggedIn => _current != null;

    public static void Start(
        int userId,
        UserRole role,
        string username,
        int? linkedId = null)
    {
        _current = new UserSessionRecord(
            userId,
            role,
            username,
            linkedId,
            DateTime.Now);
    }

    public static void Clear()
    {
        _current = null;
    }

    public static void Refresh()
    {
        if (_current != null)
        {
            _current = _current.Refresh();
        }
    }

    public static bool IsSessionExpired()
    {
        if (_current == null)
        {
            return true;
        }

        var timeout =
            _current.Role == UserRole.Policyholder
                ? AppSettings.SessionTimeoutPolicyholder
                : AppSettings.SessionTimeoutStaff;

        return _current.IsExpired(timeout);
    }

    /// Returns a snapshot of the current session record.
    public static UserSessionRecord? GetSnapshot()
    {
        return _current;
    }
}