using System.ComponentModel.DataAnnotations;

namespace BarangaySystem.Models;

public class User
{
    public int Id { get; set; }

    [MaxLength(50)]
    public string Username { get; set; } = string.Empty;

    /// <summary>BCrypt hash. Never store or log the plaintext password.</summary>
    [MaxLength(100)]
    public string PasswordHash { get; set; } = string.Empty;

    [MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? Email { get; set; }

    [MaxLength(20)]
    public string? ContactNumber { get; set; }

    public UserRole Role { get; set; }

    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Forces the user through a password change on next login. Set for the seeded
    /// admin account and whenever an administrator resets someone's password.
    /// </summary>
    public bool MustChangePassword { get; set; }

    // --- Lockout tracking -------------------------------------------------
    public int FailedLoginAttempts { get; set; }

    /// <summary>When set and in the future, authentication is refused.</summary>
    public DateTime? LockedOutUntil { get; set; }

    public DateTime? LastLoginAt { get; set; }

    // --- Auditing ---------------------------------------------------------
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public bool HasPermission(Permission permission) =>
        IsActive && RolePermissions.HasPermission(Role, permission);

    public bool IsLockedOut => LockedOutUntil.HasValue && LockedOutUntil.Value > DateTime.UtcNow;

    public string RoleDisplayName => RolePermissions.DisplayName(Role);
}
