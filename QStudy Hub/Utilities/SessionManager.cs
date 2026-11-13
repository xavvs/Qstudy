using QStudy_Hub.Models;

namespace QStudy_Hub.Utilities;

public static class SessionManager
{
    private static readonly object SyncRoot = new();
    private static UserProfile? currentUser;

    public static UserProfile? CurrentUser
    {
        get { lock (SyncRoot) return currentUser; }
    }

    public static int RequireUserId() => CurrentUser?.UserId ?? throw new InvalidOperationException("No authenticated user session exists.");

    public static void Start(UserProfile user)
    {
        ArgumentNullException.ThrowIfNull(user);
        lock (SyncRoot) currentUser = user;
    }

    public static void Update(UserProfile user) => Start(user);

    public static void End()
    {
        lock (SyncRoot) currentUser = null;
    }
}
