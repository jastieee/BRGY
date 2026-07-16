using BarangaySystem.Data;
using BarangaySystem.Models;
using Microsoft.EntityFrameworkCore;

namespace BarangaySystem.Services;

public class HouseholdService
{
    private readonly AuditService _audit = new();

    public PagedResult<Household> Search(string? searchTerm = null, int page = 1, int pageSize = 50)
    {
        UserSession.Demand(Permission.ViewHouseholds);

        using var db = new AppDbContext();

        var query = db.Households
            .AsNoTracking()
            .Include(h => h.HeadResident)
            .Include(h => h.Members)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim();
            query = query.Where(h =>
                h.HouseholdNumber.Contains(term) ||
                h.AddressLine.Contains(term) ||
                h.Purok.Contains(term));
        }

        var total = query.Count();

        var items = query
            .OrderBy(h => h.HouseholdNumber)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return new PagedResult<Household>(items, total, page, pageSize);
    }

    public Household? GetById(int id)
    {
        UserSession.Demand(Permission.ViewHouseholds);

        using var db = new AppDbContext();
        return db.Households
            .AsNoTracking()
            .Include(h => h.HeadResident)
            .Include(h => h.Members)
            .FirstOrDefault(h => h.Id == id);
    }

    /// <summary>All households as lightweight (Id, Label) pairs, for combo boxes.</summary>
    public List<(int Id, string Label)> GetPickList()
    {
        UserSession.Demand(Permission.ViewHouseholds);

        using var db = new AppDbContext();
        return db.Households
            .AsNoTracking()
            .OrderBy(h => h.HouseholdNumber)
            .Select(h => new { h.Id, h.HouseholdNumber, h.AddressLine })
            .ToList()
            .Select(h => (h.Id, $"{h.HouseholdNumber} — {h.AddressLine}"))
            .ToList();
    }

    public Household Create(Household household)
    {
        UserSession.Demand(Permission.CreateHousehold);
        ValidateOrThrow(household);

        using var db = new AppDbContext();

        household.HouseholdNumber = GenerateHouseholdNumber(db);
        household.CreatedAt = DateTime.UtcNow;
        household.UpdatedAt = null;
        household.IsDeleted = false;
        household.Members = new List<Resident>();

        db.Households.Add(household);
        db.SaveChanges();

        // A head named at creation time must also be a member of the household.
        if (household.HeadResidentId.HasValue)
            AssignMember(db, household.Id, household.HeadResidentId.Value, HouseholdRelationship.Head);

        _audit.Log(AuditAction.Create, "Household", household.Id,
            $"Created household {household.HouseholdNumber} at {household.AddressLine}.");

        return household;
    }

    public void Update(Household household)
    {
        UserSession.Demand(Permission.EditHousehold);
        ValidateOrThrow(household);

        using var db = new AppDbContext();

        var existing = db.Households.Find(household.Id)
            ?? throw new InvalidOperationException("This household no longer exists.");

        // A head who does not live in the household would silently corrupt member
        // counts and certificate addresses, so reject it rather than repair it.
        if (household.HeadResidentId.HasValue)
        {
            var head = db.Residents.Find(household.HeadResidentId.Value)
                ?? throw new InvalidOperationException("The selected head no longer exists.");

            if (head.HouseholdId != household.Id)
                throw new InvalidOperationException(
                    $"{head.FullName} is not a member of this household. " +
                    "Add them as a member before making them the head.");
        }

        existing.AddressLine = household.AddressLine;
        existing.Purok = household.Purok;
        existing.HeadResidentId = household.HeadResidentId;
        existing.UpdatedAt = DateTime.UtcNow;

        db.SaveChanges();

        _audit.Log(AuditAction.Update, "Household", existing.Id,
            $"Updated household {existing.HouseholdNumber}.");
    }

    /// <summary>
    /// Soft-deletes a household and detaches its members, who remain residents of the
    /// barangay. The head reference is cleared first so no dangling FK survives.
    /// </summary>
    public void Delete(int id)
    {
        UserSession.Demand(Permission.DeleteHousehold);

        using var db = new AppDbContext();

        var household = db.Households
            .Include(h => h.Members)
            .FirstOrDefault(h => h.Id == id)
            ?? throw new InvalidOperationException("This household no longer exists.");

        foreach (var member in household.Members)
        {
            member.HouseholdId = null;
            member.RelationshipToHead = null;
            member.UpdatedAt = DateTime.UtcNow;
        }

        household.HeadResidentId = null;
        household.IsDeleted = true;
        household.UpdatedAt = DateTime.UtcNow;

        db.SaveChanges();

        _audit.Log(AuditAction.Delete, "Household", household.Id,
            $"Removed household {household.HouseholdNumber} and detached " +
            $"{household.Members.Count} member(s).");
    }

    public void AddMember(int householdId, int residentId, HouseholdRelationship relationship)
    {
        UserSession.Demand(Permission.EditHousehold);

        using var db = new AppDbContext();
        AssignMember(db, householdId, residentId, relationship);

        _audit.Log(AuditAction.Update, "Household", householdId,
            $"Added resident #{residentId} as {relationship}.");
    }

    public void RemoveMember(int householdId, int residentId)
    {
        UserSession.Demand(Permission.EditHousehold);

        using var db = new AppDbContext();

        var household = db.Households.Find(householdId)
            ?? throw new InvalidOperationException("This household no longer exists.");

        if (household.HeadResidentId == residentId)
            throw new InvalidOperationException(
                "This resident is the head of the household. Assign a new head first.");

        var resident = db.Residents.Find(residentId)
            ?? throw new InvalidOperationException("This resident no longer exists.");

        if (resident.HouseholdId != householdId)
            throw new InvalidOperationException("This resident is not a member of this household.");

        resident.HouseholdId = null;
        resident.RelationshipToHead = null;
        resident.UpdatedAt = DateTime.UtcNow;
        db.SaveChanges();

        _audit.Log(AuditAction.Update, "Household", householdId,
            $"Removed resident #{residentId} from the household.");
    }

    private static void AssignMember(
        AppDbContext db, int householdId, int residentId, HouseholdRelationship relationship)
    {
        var household = db.Households.Find(householdId)
            ?? throw new InvalidOperationException("This household no longer exists.");

        var resident = db.Residents.Find(residentId)
            ?? throw new InvalidOperationException("This resident no longer exists.");

        if (resident.HouseholdId.HasValue && resident.HouseholdId != householdId)
            throw new InvalidOperationException(
                $"{resident.FullName} already belongs to another household. " +
                "Remove them from it first.");

        // Only one head per household.
        if (relationship == HouseholdRelationship.Head &&
            household.HeadResidentId.HasValue &&
            household.HeadResidentId != residentId)
        {
            throw new InvalidOperationException(
                "This household already has a head. Change the head from the household form.");
        }

        resident.HouseholdId = householdId;
        resident.RelationshipToHead = relationship;
        resident.UpdatedAt = DateTime.UtcNow;

        if (relationship == HouseholdRelationship.Head)
            household.HeadResidentId = residentId;

        db.SaveChanges();
    }

    private static string GenerateHouseholdNumber(AppDbContext db)
    {
        var year = DateTime.Now.Year;
        var prefix = $"HH-{year}-";

        var lastNumber = db.Households
            .IgnoreQueryFilters()
            .Where(h => h.HouseholdNumber.StartsWith(prefix))
            .Select(h => h.HouseholdNumber)
            .OrderByDescending(n => n)
            .FirstOrDefault();

        var next = 1;
        if (lastNumber is not null &&
            int.TryParse(lastNumber[prefix.Length..], out var lastSequence))
        {
            next = lastSequence + 1;
        }

        return $"{prefix}{next:D4}";
    }

    private static void ValidateOrThrow(Household h)
    {
        if (string.IsNullOrWhiteSpace(h.AddressLine))
            throw new ArgumentException("House number and street are required.");

        if (string.IsNullOrWhiteSpace(h.Purok))
            throw new ArgumentException("Purok / Sitio is required.");
    }
}
