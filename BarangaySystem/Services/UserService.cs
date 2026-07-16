using BarangaySystem.Data;
using BarangaySystem.Models;
using Microsoft.EntityFrameworkCore;

namespace BarangaySystem.Services;

public class UserService
{
    private readonly AuditService _audit = new();

    public List<User> GetAll(bool includeInactive = true)
    {
        UserSession.Demand(Permission.ViewUsers);

        using var db = new AppDbContext();

        var query = db.Users.AsNoTracking().AsQueryable();
        if (!includeInactive)
            query = query.Where(u => u.IsActive);

        return query.OrderBy(u => u.FullName).ToList();
    }

    public User? GetById(int id)
    {
        UserSession.Demand(Permission.ViewUsers);

        using var db = new AppDbContext();
        return db.Users.AsNoTracking().FirstOrDefault(u => u.Id == id);
    }

    public User Create(User user, string password)
    {
        UserSession.Demand(Permission.CreateUser);

        user.Username = (user.Username ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(user.Username))
            throw new ArgumentException("Username is required.");

        if (string.IsNullOrWhiteSpace(user.FullName))
            throw new ArgumentException("Full name is required.");

        var (valid, reason) = AuthService.ValidatePasswordStrength(password);
        if (!valid)
            throw new ArgumentException(reason);

        using var db = new AppDbContext();

        if (db.Users.Any(u => u.Username == user.Username))
            throw new InvalidOperationException($"The username '{user.Username}' is already taken.");

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(password);
        user.CreatedAt = DateTime.UtcNow;
        user.UpdatedAt = null;
        user.FailedLoginAttempts = 0;
        user.LockedOutUntil = null;

        // The creating administrator knows this password, so the new user must
        // replace it before the account is truly theirs.
        user.MustChangePassword = true;

        db.Users.Add(user);
        db.SaveChanges();

        _audit.Log(AuditAction.Create, "User", user.Id,
            $"Created user '{user.Username}' with role {user.Role}.");

        return user;
    }

    /// <summary>Updates profile fields and role. Password is changed separately.</summary>
    public void Update(User user)
    {
        UserSession.Demand(Permission.EditUser);

        using var db = new AppDbContext();

        var existing = db.Users.Find(user.Id)
            ?? throw new InvalidOperationException("This user no longer exists.");

        // Demoting the last administrator would leave the system unadministrable.
        if (existing.Role == UserRole.Admin && user.Role != UserRole.Admin)
            GuardLastAdmin(db, existing.Id);

        var roleChanged = existing.Role != user.Role;

        existing.FullName = user.FullName;
        existing.Email = user.Email;
        existing.ContactNumber = user.ContactNumber;
        existing.Role = user.Role;
        existing.UpdatedAt = DateTime.UtcNow;

        db.SaveChanges();

        var detail = roleChanged
            ? $"Updated user '{existing.Username}'; role changed to {existing.Role}."
            : $"Updated user '{existing.Username}'.";

        _audit.Log(AuditAction.Update, "User", existing.Id, detail);
    }

    public void SetActive(int userId, bool isActive)
    {
        UserSession.Demand(Permission.DeactivateUser);

        // Locking yourself out mid-session is never the intent.
        if (!isActive && userId == UserSession.CurrentUserId)
            throw new InvalidOperationException("You cannot deactivate your own account.");

        using var db = new AppDbContext();

        var user = db.Users.Find(userId)
            ?? throw new InvalidOperationException("This user no longer exists.");

        if (!isActive && user.Role == UserRole.Admin)
            GuardLastAdmin(db, userId);

        user.IsActive = isActive;
        user.UpdatedAt = DateTime.UtcNow;

        // Reactivating clears a stale lockout so the user is not locked out twice.
        if (isActive)
        {
            user.FailedLoginAttempts = 0;
            user.LockedOutUntil = null;
        }

        db.SaveChanges();

        _audit.Log(AuditAction.Update, "User", user.Id,
            $"{(isActive ? "Activated" : "Deactivated")} user '{user.Username}'.");
    }

    /// <summary>
    /// Administrative password reset. The new password is temporary: the user is
    /// forced to change it at next login, since the administrator now knows it.
    /// </summary>
    public void ResetPassword(int userId, string newPassword)
    {
        UserSession.Demand(Permission.ResetUserPassword);

        var (valid, reason) = AuthService.ValidatePasswordStrength(newPassword);
        if (!valid)
            throw new ArgumentException(reason);

        using var db = new AppDbContext();

        var user = db.Users.Find(userId)
            ?? throw new InvalidOperationException("This user no longer exists.");

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
        user.MustChangePassword = true;
        user.FailedLoginAttempts = 0;
        user.LockedOutUntil = null;
        user.UpdatedAt = DateTime.UtcNow;

        db.SaveChanges();

        _audit.Log(AuditAction.PasswordReset, "User", user.Id,
            $"Reset the password for user '{user.Username}'.");
    }

    /// <summary>Clears a lockout without changing the password.</summary>
    public void Unlock(int userId)
    {
        UserSession.Demand(Permission.EditUser);

        using var db = new AppDbContext();

        var user = db.Users.Find(userId)
            ?? throw new InvalidOperationException("This user no longer exists.");

        user.FailedLoginAttempts = 0;
        user.LockedOutUntil = null;
        user.UpdatedAt = DateTime.UtcNow;
        db.SaveChanges();

        _audit.Log(AuditAction.Update, "User", user.Id, $"Unlocked user '{user.Username}'.");
    }

    /// <summary>
    /// Throws when <paramref name="userId"/> is the only remaining active administrator.
    /// </summary>
    private static void GuardLastAdmin(AppDbContext db, int userId)
    {
        var otherActiveAdmins = db.Users
            .Count(u => u.Role == UserRole.Admin && u.IsActive && u.Id != userId);

        if (otherActiveAdmins == 0)
            throw new InvalidOperationException(
                "This is the last active administrator. Promote another user to " +
                "Administrator before changing this account.");
    }
}
