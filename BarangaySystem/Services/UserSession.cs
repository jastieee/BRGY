using BarangaySystem.Models;

namespace BarangaySystem.Services;

/// <summary>
/// Holds the currently authenticated user for the lifetime of the process.
/// A desktop application has exactly one signed-in operator, so a static session
/// is appropriate here; it would not be in a web application.
/// </summary>
public static class UserSession
{
    public static User? CurrentUser { get; private set; }

    public static bool IsAuthenticated => CurrentUser is not null;

    public static void SignIn(User user) => CurrentUser = user;

    public static void SignOut() => CurrentUser = null;

    /// <summary>
    /// True when a user is signed in and their role grants <paramref name="permission"/>.
    /// Returns false rather than throwing when nobody is signed in, so callers can
    /// use it directly to decide whether to render a control.
    /// </summary>
    public static bool Can(Permission permission) =>
        CurrentUser?.HasPermission(permission) == true;

    /// <summary>
    /// Throws when the current user lacks <paramref name="permission"/>. Services call
    /// this so that a UI bug which exposes a hidden button cannot become a privilege
    /// escalation: authorisation is enforced at the boundary that touches data.
    /// </summary>
    public static void Demand(Permission permission)
    {
        if (Can(permission)) return;

        var who = CurrentUser?.Username ?? "(not signed in)";
        throw new UnauthorizedAccessException(
            $"User '{who}' does not have permission to {permission}.");
    }

    /// <summary>Id of the current user, or null when unauthenticated. For audit rows.</summary>
    public static int? CurrentUserId => CurrentUser?.Id;

    public static string CurrentUsername => CurrentUser?.Username ?? "system";
}
