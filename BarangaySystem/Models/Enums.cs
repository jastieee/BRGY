namespace BarangaySystem.Models;

/// <summary>
/// Roles recognised by the system. Stored as an integer in the database, so the
/// numeric values must never be reordered or reused once data exists.
/// </summary>
public enum UserRole
{
    Admin = 1,
    Captain = 2,
    Secretary = 3,
    Treasurer = 4,
    Kagawad = 5,
    HealthWorker = 6
}

/// <summary>
/// Fine-grained capabilities. Roles are mapped to sets of these in
/// <see cref="RolePermissions"/>; screens and services check permissions rather
/// than roles directly, so adding a role later does not require touching call sites.
/// </summary>
public enum Permission
{
    // Residents
    ViewResidents,
    CreateResident,
    EditResident,
    DeleteResident,

    // Households
    ViewHouseholds,
    CreateHousehold,
    EditHousehold,
    DeleteHousehold,

    // Users
    ViewUsers,
    CreateUser,
    EditUser,
    DeactivateUser,
    ResetUserPassword,

    // Oversight
    ViewDashboard,
    ViewAuditLogs,

    // Configuration
    ViewSettings,
    EditSettings
}

public enum Sex
{
    Male = 1,
    Female = 2
}

public enum CivilStatus
{
    Single = 1,
    Married = 2,
    Widowed = 3,
    Separated = 4,
    Annulled = 5
}

/// <summary>
/// Where a resident stands relative to the barangay. Deceased and MovedOut
/// residents are retained for historical records but excluded from population counts.
/// </summary>
public enum ResidencyStatus
{
    Active = 1,
    MovedOut = 2,
    Deceased = 3
}

/// <summary>
/// Relationship of a resident to the head of their household.
/// </summary>
public enum HouseholdRelationship
{
    Head = 1,
    Spouse = 2,
    Child = 3,
    Parent = 4,
    Sibling = 5,
    Grandchild = 6,
    Relative = 7,
    Boarder = 8,
    Other = 9
}

public enum AuditAction
{
    Login = 1,
    LoginFailed = 2,
    Logout = 3,
    Create = 4,
    Update = 5,
    Delete = 6,
    PasswordChange = 7,
    PasswordReset = 8,
    AccountLocked = 9,
    PermissionDenied = 10
}
