using BarangaySystem.Data;
using BarangaySystem.Models;
using Microsoft.EntityFrameworkCore;

namespace BarangaySystem.Services;

public class AuditService
{
    /// <summary>
    /// Writes an audit entry using its own short-lived context, so a log write
    /// never rides along in the caller's transaction and cannot be rolled back
    /// with it. Failures are swallowed: losing a log line must not abort the
    /// business operation the user asked for.
    /// </summary>
    public void Log(
        AuditAction action,
        string entityType = "",
        int? entityId = null,
        string details = "",
        int? userId = null,
        string? username = null)
    {
        try
        {
            using var db = new AppDbContext();

            db.AuditLogs.Add(new AuditLog
            {
                Timestamp = DateTime.UtcNow,
                UserId = userId ?? UserSession.CurrentUserId,
                Username = username ?? UserSession.CurrentUsername,
                Action = action,
                EntityType = entityType,
                EntityId = entityId,
                Details = Truncate(details, 500),
                MachineName = Truncate(Environment.MachineName, 100)
            });

            db.SaveChanges();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Audit write failed: {ex.Message}");
        }
    }

    /// <summary>
    /// Returns audit entries newest-first, filtered by the supplied criteria.
    /// </summary>
    public List<AuditLog> Search(
        DateTime? from = null,
        DateTime? to = null,
        AuditAction? action = null,
        string? username = null,
        int limit = 500)
    {
        using var db = new AppDbContext();

        var query = db.AuditLogs.AsNoTracking().AsQueryable();

        if (from.HasValue)
            query = query.Where(a => a.Timestamp >= from.Value);

        // `to` arrives as a date; include the whole of that day.
        if (to.HasValue)
        {
            var exclusiveUpperBound = to.Value.Date.AddDays(1);
            query = query.Where(a => a.Timestamp < exclusiveUpperBound);
        }

        if (action.HasValue)
            query = query.Where(a => a.Action == action.Value);

        if (!string.IsNullOrWhiteSpace(username))
            query = query.Where(a => a.Username.Contains(username));

        return query
            .OrderByDescending(a => a.Timestamp)
            .Take(limit)
            .ToList();
    }

    private static string Truncate(string value, int maxLength) =>
        string.IsNullOrEmpty(value) || value.Length <= maxLength
            ? value
            : value[..maxLength];
}
