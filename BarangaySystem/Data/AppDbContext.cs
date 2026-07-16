using BarangaySystem.Models;
using Microsoft.EntityFrameworkCore;

namespace BarangaySystem.Data;

public class AppDbContext : DbContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Resident> Residents => Set<Resident>();
    public DbSet<Household> Households => Set<Household>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<BarangaySettings> BarangaySettings => Set<BarangaySettings>();

    public AppDbContext() { }

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        if (!options.IsConfigured)
            options.UseSqlite(DatabaseConfig.ConnectionString);
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>(e =>
        {
            e.HasIndex(u => u.Username).IsUnique();
            e.Property(u => u.Username).IsRequired();
            e.Property(u => u.PasswordHash).IsRequired();
            e.Property(u => u.FullName).IsRequired();
        });

        b.Entity<Resident>(e =>
        {
            e.HasIndex(r => r.ResidentNumber).IsUnique();
            e.HasIndex(r => new { r.LastName, r.FirstName });
            e.Property(r => r.FirstName).IsRequired();
            e.Property(r => r.LastName).IsRequired();

            // A resident belongs to at most one household. Clearing the household
            // (SetNull) rather than cascading keeps the person's record intact when
            // a household is dissolved.
            e.HasOne(r => r.Household)
             .WithMany(h => h.Members)
             .HasForeignKey(r => r.HouseholdId)
             .OnDelete(DeleteBehavior.SetNull);

            e.HasQueryFilter(r => !r.IsDeleted);
        });

        b.Entity<Household>(e =>
        {
            e.HasIndex(h => h.HouseholdNumber).IsUnique();
            e.Property(h => h.HouseholdNumber).IsRequired();

            // Second, independent relationship to Resident. Restrict, so a resident
            // who heads a household cannot be hard-deleted out from under it.
            e.HasOne(h => h.HeadResident)
             .WithMany()
             .HasForeignKey(h => h.HeadResidentId)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasQueryFilter(h => !h.IsDeleted);
        });

        b.Entity<AuditLog>(e =>
        {
            e.HasIndex(a => a.Timestamp);
            e.HasIndex(a => a.UserId);

            // Audit rows survive the deletion of the user who caused them.
            e.HasOne(a => a.User)
             .WithMany()
             .HasForeignKey(a => a.UserId)
             .OnDelete(DeleteBehavior.SetNull);
        });

        b.Entity<BarangaySettings>(e =>
        {
            // Guard against a second settings row ever being inserted.
            e.ToTable(t => t.HasCheckConstraint("CK_BarangaySettings_SingleRow", "Id = 1"));
        });
    }

    /// <summary>
    /// Enforces the append-only contract on <see cref="AuditLog"/>. An audit trail
    /// that the application can rewrite provides no assurance, so any attempt to
    /// modify or delete a log entry is a bug and fails loudly.
    /// </summary>
    private void GuardAuditLogImmutability()
    {
        var tampered = ChangeTracker.Entries<AuditLog>()
            .Any(entry => entry.State is EntityState.Modified or EntityState.Deleted);

        if (tampered)
            throw new InvalidOperationException(
                "Audit log entries are append-only and cannot be modified or deleted.");
    }

    public override int SaveChanges()
    {
        GuardAuditLogImmutability();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken ct = default)
    {
        GuardAuditLogImmutability();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, ct);
    }
}
