using BarangaySystem.Data;
using BarangaySystem.Models;
using Microsoft.EntityFrameworkCore;

namespace BarangaySystem.Services;

public enum LoginOutcome
{
    Success,
    InvalidCredentials,
    AccountDeactivated,
    AccountLockedOut
}

public record LoginResult(LoginOutcome Outcome, User? User = null, string Message = "")
{
    public bool Succeeded => Outcome == LoginOutcome.Success;
}

public class AuthService
{
    /// <summary>Failed attempts tolerated before the account is temporarily locked.</summary>
    public const int MaxFailedAttempts = 5;

    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    /// <summary>
    /// A valid BCrypt hash of a throwaway value. When the supplied username does not
    /// exist we still run a verification against this hash, so that a login attempt
    /// against a real account takes the same time as one against a fake account.
    /// Without it, response timing would let an attacker enumerate valid usernames.
    /// </summary>
    private static readonly string DummyHash =
        BCrypt.Net.BCrypt.HashPassword("timing-attack-placeholder");

    private readonly AuditService _audit = new();

    public LoginResult Login(string username, string password)
    {
        username = (username ?? string.Empty).Trim();
        password ??= string.Empty;

        if (username.Length == 0 || password.Length == 0)
            return new LoginResult(LoginOutcome.InvalidCredentials,
                Message: "Please enter both your username and password.");

        using var db = new AppDbContext();
        var user = db.Users.FirstOrDefault(u => u.Username == username);

        if (user is null)
        {
            BCrypt.Net.BCrypt.Verify(password, DummyHash);

            _audit.Log(AuditAction.LoginFailed, details: $"Unknown username '{username}'.",
                userId: null, username: username);

            return new LoginResult(LoginOutcome.InvalidCredentials,
                Message: "Incorrect username or password.");
        }

        if (user.IsLockedOut)
        {
            var minutesLeft = Math.Max(1,
                (int)Math.Ceiling((user.LockedOutUntil!.Value - DateTime.UtcNow).TotalMinutes));

            _audit.Log(AuditAction.LoginFailed, "User", user.Id,
                "Login attempted while account was locked out.", user.Id, user.Username);

            return new LoginResult(LoginOutcome.AccountLockedOut, Message:
                $"This account is locked. Try again in {minutesLeft} minute(s), " +
                "or ask an administrator to reset it.");
        }

        if (!user.IsActive)
        {
            _audit.Log(AuditAction.LoginFailed, "User", user.Id,
                "Login attempted on a deactivated account.", user.Id, user.Username);

            return new LoginResult(LoginOutcome.AccountDeactivated,
                Message: "This account has been deactivated. Please contact an administrator.");
        }

        if (!BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
        {
            user.FailedLoginAttempts++;

            var nowLocked = user.FailedLoginAttempts >= MaxFailedAttempts;
            if (nowLocked)
            {
                user.LockedOutUntil = DateTime.UtcNow.Add(LockoutDuration);
                user.FailedLoginAttempts = 0;
            }

            db.SaveChanges();

            if (nowLocked)
            {
                _audit.Log(AuditAction.AccountLocked, "User", user.Id,
                    $"Account locked after {MaxFailedAttempts} failed attempts.",
                    user.Id, user.Username);

                return new LoginResult(LoginOutcome.AccountLockedOut, Message:
                    $"Too many failed attempts. This account is locked for " +
                    $"{LockoutDuration.TotalMinutes:0} minutes.");
            }

            _audit.Log(AuditAction.LoginFailed, "User", user.Id,
                $"Incorrect password (attempt {user.FailedLoginAttempts} of {MaxFailedAttempts}).",
                user.Id, user.Username);

            var remaining = MaxFailedAttempts - user.FailedLoginAttempts;
            return new LoginResult(LoginOutcome.InvalidCredentials, Message:
                $"Incorrect username or password. {remaining} attempt(s) remaining " +
                "before the account is locked.");
        }

        // Successful authentication: clear the failure counters.
        user.FailedLoginAttempts = 0;
        user.LockedOutUntil = null;
        user.LastLoginAt = DateTime.UtcNow;
        db.SaveChanges();

        _audit.Log(AuditAction.Login, "User", user.Id, "Signed in.", user.Id, user.Username);

        return new LoginResult(LoginOutcome.Success, user);
    }

    public void Logout()
    {
        if (UserSession.IsAuthenticated)
            _audit.Log(AuditAction.Logout, "User", UserSession.CurrentUserId, "Signed out.");

        UserSession.SignOut();
    }

    /// <summary>
    /// Changes the signed-in user's own password after re-verifying the current one.
    /// </summary>
    public (bool Success, string Message) ChangeOwnPassword(
        int userId, string currentPassword, string newPassword)
    {
        using var db = new AppDbContext();
        var user = db.Users.Find(userId);

        if (user is null)
            return (false, "User not found.");

        if (!BCrypt.Net.BCrypt.Verify(currentPassword, user.PasswordHash))
            return (false, "Your current password is incorrect.");

        if (BCrypt.Net.BCrypt.Verify(newPassword, user.PasswordHash))
            return (false, "The new password must be different from your current password.");

        var (valid, reason) = ValidatePasswordStrength(newPassword);
        if (!valid)
            return (false, reason);

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
        user.MustChangePassword = false;
        user.UpdatedAt = DateTime.UtcNow;
        db.SaveChanges();

        _audit.Log(AuditAction.PasswordChange, "User", user.Id,
            "Changed own password.", user.Id, user.Username);

        // Keep the in-memory session consistent with what was just persisted.
        if (UserSession.CurrentUser?.Id == user.Id)
        {
            UserSession.CurrentUser.PasswordHash = user.PasswordHash;
            UserSession.CurrentUser.MustChangePassword = false;
        }

        return (true, "Your password has been changed.");
    }

    /// <summary>
    /// Minimum password requirements. Deliberately modest: rules so strict that staff
    /// write passwords on a sticky note are worse than rules they will actually follow.
    /// </summary>
    public static (bool Valid, string Reason) ValidatePasswordStrength(string password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
            return (false, "Password must be at least 8 characters long.");

        if (!password.Any(char.IsUpper))
            return (false, "Password must contain at least one uppercase letter.");

        if (!password.Any(char.IsLower))
            return (false, "Password must contain at least one lowercase letter.");

        if (!password.Any(char.IsDigit))
            return (false, "Password must contain at least one number.");

        return (true, string.Empty);
    }
}
