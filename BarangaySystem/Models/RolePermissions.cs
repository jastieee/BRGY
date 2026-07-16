namespace BarangaySystem.Models;

/// <summary>
/// The authoritative role-to-permission map. Kept in code rather than in the
/// database so that a compromised database cannot grant itself new capabilities,
/// and so that permission changes are visible in source control.
/// </summary>
public static class RolePermissions
{
    private static readonly IReadOnlyDictionary<UserRole, HashSet<Permission>> Map =
        new Dictionary<UserRole, HashSet<Permission>>
        {
            // Full control, including user administration and settings.
            [UserRole.Admin] = Enum.GetValues<Permission>().ToHashSet(),

            // The Punong Barangay oversees everything and may correct records,
            // but does not administer system accounts.
            [UserRole.Captain] = new()
            {
                Permission.ViewResidents, Permission.CreateResident, Permission.EditResident,
                Permission.ViewHouseholds, Permission.CreateHousehold, Permission.EditHousehold,
                Permission.ViewUsers,
                Permission.ViewDashboard, Permission.ViewAuditLogs,
                Permission.ViewSettings, Permission.EditSettings
            },

            // The Secretary is the primary custodian of resident and household records.
            [UserRole.Secretary] = new()
            {
                Permission.ViewResidents, Permission.CreateResident, Permission.EditResident,
                Permission.DeleteResident,
                Permission.ViewHouseholds, Permission.CreateHousehold, Permission.EditHousehold,
                Permission.DeleteHousehold,
                Permission.ViewDashboard,
                Permission.ViewSettings
            },

            // The Treasurer needs to look residents up when collecting fees,
            // but has no business editing civil records.
            [UserRole.Treasurer] = new()
            {
                Permission.ViewResidents,
                Permission.ViewHouseholds,
                Permission.ViewDashboard,
                Permission.ViewSettings
            },

            // Kagawads sit on committees and need visibility, not write access.
            [UserRole.Kagawad] = new()
            {
                Permission.ViewResidents,
                Permission.ViewHouseholds,
                Permission.ViewDashboard
            },

            // Health workers maintain resident health data (Phase 6) and therefore
            // need to keep basic demographic details accurate.
            [UserRole.HealthWorker] = new()
            {
                Permission.ViewResidents, Permission.EditResident,
                Permission.ViewHouseholds,
                Permission.ViewDashboard
            }
        };

    public static bool HasPermission(UserRole role, Permission permission) =>
        Map.TryGetValue(role, out var permissions) && permissions.Contains(permission);

    public static IReadOnlySet<Permission> PermissionsFor(UserRole role) =>
        Map.TryGetValue(role, out var permissions)
            ? permissions
            : new HashSet<Permission>();

    /// <summary>Human-readable role name for display in the UI.</summary>
    public static string DisplayName(UserRole role) => role switch
    {
        UserRole.Admin => "Administrator",
        UserRole.Captain => "Punong Barangay",
        UserRole.Secretary => "Barangay Secretary",
        UserRole.Treasurer => "Barangay Treasurer",
        UserRole.Kagawad => "Barangay Kagawad",
        UserRole.HealthWorker => "Barangay Health Worker",
        _ => role.ToString()
    };
}
