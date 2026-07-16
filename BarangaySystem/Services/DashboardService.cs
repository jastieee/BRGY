using BarangaySystem.Data;
using BarangaySystem.Models;
using Microsoft.EntityFrameworkCore;

namespace BarangaySystem.Services;

public record DashboardStats(
    int TotalResidents,
    int TotalHouseholds,
    int MaleCount,
    int FemaleCount,
    int SeniorCitizens,
    int Minors,
    int RegisteredVoters,
    int PwdCount,
    int SoloParents,
    int NewResidentsThisMonth,
    double AverageHouseholdSize);

public class DashboardService
{
    /// <summary>
    /// Counts are computed over Active residents only. Deceased and moved-out records
    /// are retained for history but are not part of the barangay's population.
    /// </summary>
    public DashboardStats GetStats()
    {
        UserSession.Demand(Permission.ViewDashboard);

        using var db = new AppDbContext();

        var today = DateTime.Today;

        // Age filters are expressed as birth-date cut-offs so SQLite can evaluate
        // them; the Age property is C#-only and cannot be translated to SQL.
        var seniorCutoff = today.AddYears(-60);   // born on or before => 60+
        var minorCutoff = today.AddYears(-18);    // born after        => under 18

        var startOfMonth = new DateTime(today.Year, today.Month, 1);

        var active = db.Residents.Where(r => r.ResidencyStatus == ResidencyStatus.Active);

        var totalResidents = active.Count();
        var totalHouseholds = db.Households.Count();

        var stats = new DashboardStats(
            TotalResidents: totalResidents,
            TotalHouseholds: totalHouseholds,
            MaleCount: active.Count(r => r.Sex == Sex.Male),
            FemaleCount: active.Count(r => r.Sex == Sex.Female),
            SeniorCitizens: active.Count(r => r.BirthDate <= seniorCutoff),
            Minors: active.Count(r => r.BirthDate > minorCutoff),
            RegisteredVoters: active.Count(r => r.IsRegisteredVoter),
            PwdCount: active.Count(r => r.IsPwd),
            SoloParents: active.Count(r => r.IsSoloParent),
            NewResidentsThisMonth: active.Count(r => r.CreatedAt >= startOfMonth),
            AverageHouseholdSize: totalHouseholds == 0
                ? 0
                : Math.Round(active.Count(r => r.HouseholdId != null) / (double)totalHouseholds, 1));

        return stats;
    }

    /// <summary>Population by purok, largest first. Feeds the dashboard breakdown list.</summary>
    public List<(string Purok, int Residents, int Households)> GetPurokBreakdown()
    {
        UserSession.Demand(Permission.ViewDashboard);

        using var db = new AppDbContext();

        return db.Households
            .AsNoTracking()
            .Select(h => new
            {
                h.Purok,
                MemberCount = h.Members.Count(m => m.ResidencyStatus == ResidencyStatus.Active)
            })
            .ToList()
            .GroupBy(x => string.IsNullOrWhiteSpace(x.Purok) ? "(Unassigned)" : x.Purok)
            .Select(g => (Purok: g.Key, Residents: g.Sum(x => x.MemberCount), Households: g.Count()))
            .OrderByDescending(x => x.Residents)
            .ToList();
    }

    /// <summary>The most recent audit entries, for the dashboard activity panel.</summary>
    public List<AuditLog> GetRecentActivity(int count = 8)
    {
        using var db = new AppDbContext();

        return db.AuditLogs
            .AsNoTracking()
            .OrderByDescending(a => a.Timestamp)
            .Take(count)
            .ToList();
    }
}
