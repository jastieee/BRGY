using BarangaySystem.Data;
using BarangaySystem.Models;
using Microsoft.EntityFrameworkCore;

namespace BarangaySystem.Services;

/// <summary>One page of results plus the total row count, for grid paging.</summary>
public record PagedResult<T>(List<T> Items, int TotalCount, int Page, int PageSize)
{
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}

public class ResidentService
{
    private readonly AuditService _audit = new();

    public PagedResult<Resident> Search(
        string? searchTerm = null,
        int? householdId = null,
        ResidencyStatus? status = null,
        int page = 1,
        int pageSize = 50)
    {
        UserSession.Demand(Permission.ViewResidents);

        using var db = new AppDbContext();

        var query = db.Residents
            .AsNoTracking()
            .Include(r => r.Household)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim();
            query = query.Where(r =>
                r.FirstName.Contains(term) ||
                r.LastName.Contains(term) ||
                (r.MiddleName != null && r.MiddleName.Contains(term)) ||
                r.ResidentNumber.Contains(term));
        }

        if (householdId.HasValue)
            query = query.Where(r => r.HouseholdId == householdId.Value);

        if (status.HasValue)
            query = query.Where(r => r.ResidencyStatus == status.Value);

        var total = query.Count();

        var items = query
            .OrderBy(r => r.LastName).ThenBy(r => r.FirstName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return new PagedResult<Resident>(items, total, page, pageSize);
    }

    public Resident? GetById(int id)
    {
        UserSession.Demand(Permission.ViewResidents);

        using var db = new AppDbContext();
        return db.Residents
            .AsNoTracking()
            .Include(r => r.Household)
            .FirstOrDefault(r => r.Id == id);
    }

    /// <summary>Residents not yet assigned to any household, for the "add member" picker.</summary>
    public List<Resident> GetUnassigned()
    {
        UserSession.Demand(Permission.ViewResidents);

        using var db = new AppDbContext();
        return db.Residents
            .AsNoTracking()
            .Where(r => r.HouseholdId == null && r.ResidencyStatus == ResidencyStatus.Active)
            .OrderBy(r => r.LastName).ThenBy(r => r.FirstName)
            .ToList();
    }

    public Resident Create(Resident resident)
    {
        UserSession.Demand(Permission.CreateResident);
        ValidateOrThrow(resident);

        using var db = new AppDbContext();

        resident.ResidentNumber = GenerateResidentNumber(db);
        resident.CreatedAt = DateTime.UtcNow;
        resident.UpdatedAt = null;
        resident.IsDeleted = false;

        db.Residents.Add(resident);
        db.SaveChanges();

        _audit.Log(AuditAction.Create, "Resident", resident.Id,
            $"Created resident {resident.ResidentNumber} — {resident.FullName}.");

        return resident;
    }

    public void Update(Resident resident)
    {
        UserSession.Demand(Permission.EditResident);
        ValidateOrThrow(resident);

        using var db = new AppDbContext();

        var existing = db.Residents.Find(resident.Id)
            ?? throw new InvalidOperationException("This resident no longer exists.");

        existing.FirstName = resident.FirstName;
        existing.MiddleName = resident.MiddleName;
        existing.LastName = resident.LastName;
        existing.Suffix = resident.Suffix;
        existing.BirthDate = resident.BirthDate;
        existing.BirthPlace = resident.BirthPlace;
        existing.Sex = resident.Sex;
        existing.CivilStatus = resident.CivilStatus;
        existing.Nationality = resident.Nationality;
        existing.Religion = resident.Religion;
        existing.Occupation = resident.Occupation;
        existing.ContactNumber = resident.ContactNumber;
        existing.Email = resident.Email;
        existing.HouseholdId = resident.HouseholdId;
        existing.RelationshipToHead = resident.RelationshipToHead;
        existing.ResidencyStatus = resident.ResidencyStatus;
        existing.ResidencySince = resident.ResidencySince;
        existing.IsRegisteredVoter = resident.IsRegisteredVoter;
        existing.IsPwd = resident.IsPwd;
        existing.IsSoloParent = resident.IsSoloParent;
        existing.Is4PsBeneficiary = resident.Is4PsBeneficiary;
        existing.UpdatedAt = DateTime.UtcNow;

        db.SaveChanges();

        _audit.Log(AuditAction.Update, "Resident", existing.Id,
            $"Updated resident {existing.ResidentNumber} — {existing.FullName}.");
    }

    /// <summary>
    /// Soft-deletes a resident. Civil records are never physically removed: a person
    /// who leaves the barangay may return, and historical documents must stay
    /// explainable. Heads of household must be replaced before removal.
    /// </summary>
    public void Delete(int id)
    {
        UserSession.Demand(Permission.DeleteResident);

        using var db = new AppDbContext();

        var resident = db.Residents.Find(id)
            ?? throw new InvalidOperationException("This resident no longer exists.");

        var headsHousehold = db.Households.FirstOrDefault(h => h.HeadResidentId == id);
        if (headsHousehold is not null)
            throw new InvalidOperationException(
                $"{resident.FullName} is the head of household {headsHousehold.HouseholdNumber}. " +
                "Assign a new head before removing this resident.");

        resident.IsDeleted = true;
        resident.HouseholdId = null;
        resident.UpdatedAt = DateTime.UtcNow;
        db.SaveChanges();

        _audit.Log(AuditAction.Delete, "Resident", resident.Id,
            $"Removed resident {resident.ResidentNumber} — {resident.FullName}.");
    }

    /// <summary>
    /// Produces the next "RES-{year}-{sequence}" identifier. The uniqueness index on
    /// ResidentNumber is the real guarantee; this only picks a sensible candidate.
    /// </summary>
    private static string GenerateResidentNumber(AppDbContext db)
    {
        var year = DateTime.Now.Year;
        var prefix = $"RES-{year}-";

        // IgnoreQueryFilters: soft-deleted residents still own their number.
        var lastNumber = db.Residents
            .IgnoreQueryFilters()
            .Where(r => r.ResidentNumber.StartsWith(prefix))
            .Select(r => r.ResidentNumber)
            .OrderByDescending(n => n)
            .FirstOrDefault();

        var next = 1;
        if (lastNumber is not null &&
            int.TryParse(lastNumber[prefix.Length..], out var lastSequence))
        {
            next = lastSequence + 1;
        }

        return $"{prefix}{next:D6}";
    }

    private static void ValidateOrThrow(Resident r)
    {
        if (string.IsNullOrWhiteSpace(r.FirstName))
            throw new ArgumentException("First name is required.");

        if (string.IsNullOrWhiteSpace(r.LastName))
            throw new ArgumentException("Last name is required.");

        if (r.BirthDate == default)
            throw new ArgumentException("Date of birth is required.");

        if (r.BirthDate.Date > DateTime.Today)
            throw new ArgumentException("Date of birth cannot be in the future.");

        if (r.BirthDate.Year < DateTime.Today.Year - 130)
            throw new ArgumentException("Please check the date of birth — the age looks implausible.");
    }
}
