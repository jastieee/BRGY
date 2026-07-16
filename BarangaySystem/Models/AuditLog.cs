using System.ComponentModel.DataAnnotations;

namespace BarangaySystem.Models;

/// <summary>
/// Append-only record of security-relevant events. Rows are never updated or
/// deleted by the application; <see cref="Data.AppDbContext"/> enforces this.
/// </summary>
public class AuditLog
{
    public int Id { get; set; }

    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Null for events with no authenticated actor, such as a failed login
    /// against a username that does not exist.
    /// </summary>
    public int? UserId { get; set; }
    public User? User { get; set; }

    /// <summary>
    /// Denormalised so the log stays readable even if the user row is later
    /// renamed. Audit trails must not depend on mutable joins.
    /// </summary>
    [MaxLength(50)] public string Username { get; set; } = string.Empty;

    public AuditAction Action { get; set; }

    /// <summary>The entity type affected, e.g. "Resident". Empty for auth events.</summary>
    [MaxLength(50)] public string EntityType { get; set; } = string.Empty;

    /// <summary>Primary key of the affected entity, when applicable.</summary>
    public int? EntityId { get; set; }

    [MaxLength(500)] public string Details { get; set; } = string.Empty;

    /// <summary>Workstation the action originated from. Useful when several PCs share the DB.</summary>
    [MaxLength(100)] public string MachineName { get; set; } = string.Empty;
}
