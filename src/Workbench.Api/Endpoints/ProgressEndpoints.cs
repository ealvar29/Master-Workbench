using Workbench.Api.Data;
using Workbench.Api.Game;
using Workbench.Shared;

namespace Workbench.Api.Endpoints;

public static class ProgressEndpoints
{
    private const int HeatmapWeeks = 12;

    public static void MapProgressEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/progress", GetProgress);
    }

    private static async Task<ProgressDto> GetProgress(WorkbenchDbContext db, AppClock clock)
    {
        var today = clock.Today;
        var ledger = await ActivityLedger.LoadAsync(db, clock);

        var skills = ledger.Effective
            .GroupBy(e => e.Event.Skill)
            .Select(g => Leveling.Progress(g.Key, g.Sum(e => e.Event.Xp)))
            .OrderByDescending(s => s.TotalXp)
            .ToList();

        // Start on a Sunday so the grid lines up as one column per week, like GitHub's contribution graph.
        var start = today.AddDays(-(int)today.DayOfWeek - 7 * (HeatmapWeeks - 1));
        var xpByDay = ledger.Effective
            .Where(e => e.Date >= start)
            .GroupBy(e => e.Date)
            .ToDictionary(g => g.Key, g => g.Sum(e => e.Event.Xp));
        var heatmap = Enumerable.Range(0, today.DayNumber - start.DayNumber + 1)
            .Select(offset => start.AddDays(offset))
            .Select(day => new HeatmapDayDto(day, xpByDay.GetValueOrDefault(day)))
            .ToList();

        return new ProgressDto(skills, Streaks.Current(ledger.ActiveDays, today), Streaks.Longest(ledger.ActiveDays), heatmap);
    }
}
