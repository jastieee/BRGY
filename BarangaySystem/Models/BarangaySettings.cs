using System.ComponentModel.DataAnnotations;

namespace BarangaySystem.Models;

/// <summary>
/// Single-row table holding the barangay's identity. Certificates in Phase 2 will
/// draw their letterhead from here, so the fields mirror what appears on an
/// official document.
/// </summary>
public class BarangaySettings
{
    /// <summary>Always 1. The context constrains this table to a single row.</summary>
    public int Id { get; set; } = 1;

    [MaxLength(100)] public string BarangayName { get; set; } = string.Empty;
    [MaxLength(100)] public string Municipality { get; set; } = string.Empty;
    [MaxLength(100)] public string Province { get; set; } = string.Empty;
    [MaxLength(100)] public string Region { get; set; } = string.Empty;
    [MaxLength(10)] public string? ZipCode { get; set; }

    [MaxLength(100)] public string? CaptainName { get; set; }
    [MaxLength(100)] public string? SecretaryName { get; set; }
    [MaxLength(100)] public string? TreasurerName { get; set; }

    [MaxLength(20)] public string? ContactNumber { get; set; }
    [MaxLength(100)] public string? Email { get; set; }

    /// <summary>Barangay seal / logo, stored inline. Small images only.</summary>
    public byte[]? LogoImage { get; set; }

    public DateTime? UpdatedAt { get; set; }

    /// <summary>"Barangay Poblacion, Sta. Cruz, Laguna" — used on certificate headers.</summary>
    public string FullAddress =>
        string.Join(", ", new[] { BarangayName, Municipality, Province }
            .Where(s => !string.IsNullOrWhiteSpace(s)));
}
