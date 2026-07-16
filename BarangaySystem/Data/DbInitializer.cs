using BarangaySystem.Models;
using Microsoft.EntityFrameworkCore;

namespace BarangaySystem.Data;

public static class DbInitializer
{
    /// <summary>
    /// Username of the account created on a fresh database. It is seeded with
    /// <see cref="DefaultAdminPassword"/> and <c>MustChangePassword</c> set, so the
    /// first person to log in is forced to replace the well-known password.
    /// </summary>
    public const string DefaultAdminUsername = "admin";
    public const string DefaultAdminPassword = "Admin@123";

    /// <summary>
    /// Applies any pending migrations and seeds the rows the application cannot
    /// start without. Safe to call on every launch.
    /// </summary>
    public static void Initialize()
    {
        DatabaseConfig.EnsureDirectoryExists();

        using var db = new AppDbContext();
        db.Database.Migrate();

        SeedAdminUser(db);
        SeedSettings(db);

        db.SaveChanges();
    }

    private static void SeedAdminUser(AppDbContext db)
    {
        // Seed only when there are no users at all. Checking for the "admin"
        // username specifically would recreate the account after a deliberate
        // rename, handing an attacker a fresh default password.
        if (db.Users.Any()) return;

        db.Users.Add(new User
        {
            Username = DefaultAdminUsername,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(DefaultAdminPassword),
            FullName = "System Administrator",
            Role = UserRole.Admin,
            IsActive = true,
            MustChangePassword = true,
            CreatedAt = DateTime.UtcNow
        });
    }

    private static void SeedSettings(AppDbContext db)
    {
        if (db.BarangaySettings.Any()) return;

        db.BarangaySettings.Add(new BarangaySettings
        {
            Id = 1,
            BarangayName = "",
            Municipality = "",
            Province = "",
            Region = ""
        });
    }
}
