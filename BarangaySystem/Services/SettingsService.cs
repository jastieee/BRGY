using BarangaySystem.Data;
using BarangaySystem.Models;

namespace BarangaySystem.Services;

public class SettingsService
{
    private readonly AuditService _audit = new();

    /// <summary>
    /// Returns the single settings row, creating it if a migration or manual edit
    /// ever removed it. The application depends on this row existing.
    /// </summary>
    public BarangaySettings Get()
    {
        using var db = new AppDbContext();

        var settings = db.BarangaySettings.Find(1);
        if (settings is null)
        {
            settings = new BarangaySettings { Id = 1 };
            db.BarangaySettings.Add(settings);
            db.SaveChanges();
        }

        return settings;
    }

    public void Update(BarangaySettings settings)
    {
        UserSession.Demand(Permission.EditSettings);

        if (string.IsNullOrWhiteSpace(settings.BarangayName))
            throw new ArgumentException("Barangay name is required.");

        if (string.IsNullOrWhiteSpace(settings.Municipality))
            throw new ArgumentException("Municipality / City is required.");

        if (string.IsNullOrWhiteSpace(settings.Province))
            throw new ArgumentException("Province is required.");

        using var db = new AppDbContext();

        var existing = db.BarangaySettings.Find(1)
            ?? throw new InvalidOperationException("Settings row is missing.");

        existing.BarangayName = settings.BarangayName;
        existing.Municipality = settings.Municipality;
        existing.Province = settings.Province;
        existing.Region = settings.Region;
        existing.ZipCode = settings.ZipCode;
        existing.CaptainName = settings.CaptainName;
        existing.SecretaryName = settings.SecretaryName;
        existing.TreasurerName = settings.TreasurerName;
        existing.ContactNumber = settings.ContactNumber;
        existing.Email = settings.Email;
        existing.UpdatedAt = DateTime.UtcNow;

        // The logo is uploaded through its own action. A null here means "not supplied
        // by this form", not "clear the logo", so leave the stored image alone.
        if (settings.LogoImage is not null)
            existing.LogoImage = settings.LogoImage;

        db.SaveChanges();

        _audit.Log(AuditAction.Update, "BarangaySettings", 1, "Updated barangay information.");
    }
}
