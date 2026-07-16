using System.ComponentModel.DataAnnotations;

namespace BarangaySystem.Models;

public class Household
{
    public int Id { get; set; }

    /// <summary>
    /// Human-facing identifier, e.g. "HH-2026-0001". Unique across the barangay.
    /// </summary>
    [MaxLength(20)]
    public string HouseholdNumber { get; set; } = string.Empty;

    [MaxLength(150)]
    public string AddressLine { get; set; } = string.Empty;

    [MaxLength(100)]
    public string Purok { get; set; } = string.Empty;

    /// <summary>
    /// The resident designated as head. Nullable because a household may be created
    /// before its members are encoded. Deliberately not a required FK so that
    /// deleting a head does not cascade away the whole household.
    /// </summary>
    public int? HeadResidentId { get; set; }
    public Resident? HeadResident { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public ICollection<Resident> Members { get; set; } = new List<Resident>();

    /// <summary>Number of living, currently-resident members.</summary>
    public int ActiveMemberCount =>
        Members.Count(m => !m.IsDeleted && m.ResidencyStatus == ResidencyStatus.Active);
}
