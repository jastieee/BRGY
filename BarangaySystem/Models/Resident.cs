using System.ComponentModel.DataAnnotations;

namespace BarangaySystem.Models;

public class Resident
{
    public int Id { get; set; }

    /// <summary>
    /// Human-facing identifier, e.g. "RES-2026-000123". Unique across the barangay.
    /// </summary>
    [MaxLength(20)]
    public string ResidentNumber { get; set; } = string.Empty;

    // --- Name -------------------------------------------------------------
    [MaxLength(50)] public string FirstName { get; set; } = string.Empty;
    [MaxLength(50)] public string? MiddleName { get; set; }
    [MaxLength(50)] public string LastName { get; set; } = string.Empty;
    [MaxLength(10)] public string? Suffix { get; set; }

    // --- Demographics -----------------------------------------------------
    public DateTime BirthDate { get; set; }
    [MaxLength(100)] public string? BirthPlace { get; set; }
    public Sex Sex { get; set; }
    public CivilStatus CivilStatus { get; set; }
    [MaxLength(50)] public string? Nationality { get; set; } = "Filipino";
    [MaxLength(50)] public string? Religion { get; set; }
    [MaxLength(100)] public string? Occupation { get; set; }

    // --- Contact ----------------------------------------------------------
    [MaxLength(20)] public string? ContactNumber { get; set; }
    [MaxLength(100)] public string? Email { get; set; }

    // --- Residency --------------------------------------------------------
    public int? HouseholdId { get; set; }
    public Household? Household { get; set; }

    public HouseholdRelationship? RelationshipToHead { get; set; }

    public ResidencyStatus ResidencyStatus { get; set; } = ResidencyStatus.Active;

    /// <summary>Date the resident began living in the barangay. Used for Certificate of Residency.</summary>
    public DateTime? ResidencySince { get; set; }

    public bool IsRegisteredVoter { get; set; }

    // --- Sectoral flags (consumed by Phase 6, captured from the start) -----
    public bool IsPwd { get; set; }
    public bool IsSoloParent { get; set; }
    public bool Is4PsBeneficiary { get; set; }

    // --- Soft delete + auditing -------------------------------------------
    public bool IsDeleted { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // --- Derived ----------------------------------------------------------

    public string FullName
    {
        get
        {
            var middle = string.IsNullOrWhiteSpace(MiddleName) ? "" : $" {MiddleName}";
            var suffix = string.IsNullOrWhiteSpace(Suffix) ? "" : $" {Suffix}";
            return $"{FirstName}{middle} {LastName}{suffix}".Trim();
        }
    }

    /// <summary>"Dela Cruz, Juan P." style, for alphabetical listings.</summary>
    public string ListingName
    {
        get
        {
            var suffix = string.IsNullOrWhiteSpace(Suffix) ? "" : $" {Suffix}";
            var middleInitial = string.IsNullOrWhiteSpace(MiddleName)
                ? ""
                : $" {MiddleName.Trim()[0]}.";
            return $"{LastName}{suffix}, {FirstName}{middleInitial}";
        }
    }

    /// <summary>Age in completed years as of today, accounting for whether the birthday has passed.</summary>
    public int Age => AgeAsOf(DateTime.Today);

    public int AgeAsOf(DateTime asOf)
    {
        var age = asOf.Year - BirthDate.Year;
        if (BirthDate.Date > asOf.AddYears(-age)) age--;
        return age < 0 ? 0 : age;
    }

    public bool IsSeniorCitizen => Age >= 60;
    public bool IsMinor => Age < 18;
}
