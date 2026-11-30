using Microsoft.EntityFrameworkCore;
using Workbench.Api.Data;

namespace Workbench.Api.Game;

public record LedgerEntry(ActivityEvent Event, DateOnly Date);

// The event log with reversals applied: an event and the reversal that cancels it both drop out.
// Everything else (XP, levels, streaks, heatmap, "done today") is computed from Effective.
public class ActivityLedger
{
    public IReadOnlyList<LedgerEntry> Effective { get; }
    public IReadOnlySet<DateOnly> ActiveDays { get; }

    public ActivityLedger(IEnumerable<ActivityEvent> events, Func<DateTimeOffset, DateOnly> toLocalDate)
    {
        var all = events.ToList();
        var reversed = all.Where(e => e.ReversesEventId is not null).Select(e => e.ReversesEventId!.Value).ToHashSet();

        Effective = all
            .Where(e => e.ReversesEventId is null && !reversed.Contains(e.Id))
            .Select(e => new LedgerEntry(e, toLocalDate(e.OccurredAt)))
            .ToList();
        ActiveDays = Effective.Select(e => e.Date).ToHashSet();
    }

    // A single user's log stays small (a few thousand rows a year), so it's loaded whole and computed in memory.
    public static async Task<ActivityLedger> LoadAsync(WorkbenchDbContext db, AppClock clock) =>
        new(await db.ActivityEvents.AsNoTracking().ToListAsync(), clock.LocalDate);

    public int XpFor(string skill) => Effective.Where(e => e.Event.Skill == skill).Sum(e => e.Event.Xp);
}
