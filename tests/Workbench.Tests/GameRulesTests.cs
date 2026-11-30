using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Time.Testing;
using Workbench.Api.Data;
using Workbench.Api.Game;
using Workbench.Shared;

namespace Workbench.Tests;

public class LevelingTests
{
    [Theory]
    [InlineData(0, 1)]
    [InlineData(99, 1)]
    [InlineData(100, 2)]
    [InlineData(299, 2)]
    [InlineData(300, 3)]
    [InlineData(1000, 5)]
    public void LevelFor_uses_increasing_thresholds(int xp, int expectedLevel) =>
        Assert.Equal(expectedLevel, Leveling.LevelFor(xp));

    [Fact]
    public void Progress_reports_xp_within_current_level()
    {
        var progress = Leveling.Progress("Chores", 150);

        Assert.Equal(2, progress.Level);
        Assert.Equal(50, progress.XpIntoLevel);       // 150 - 100
        Assert.Equal(200, progress.XpForNextLevel);   // 300 - 100
    }
}

public class StreakTests
{
    private static readonly DateOnly Today = new(2026, 12, 2);

    private static HashSet<DateOnly> Days(params int[] daysAgo) => daysAgo.Select(d => Today.AddDays(-d)).ToHashSet();

    [Fact]
    public void Current_counts_back_from_today() =>
        Assert.Equal(3, Streaks.Current(Days(0, 1, 2), Today));

    [Fact]
    public void Current_is_not_broken_before_today_has_activity() =>
        Assert.Equal(2, Streaks.Current(Days(1, 2), Today));

    [Fact]
    public void Current_is_zero_after_a_missed_day() =>
        Assert.Equal(0, Streaks.Current(Days(2, 3), Today));

    [Fact]
    public void Longest_finds_the_best_run() =>
        Assert.Equal(3, Streaks.Longest(Days(0, 5, 6, 7, 10)));
}

public class ScheduleTests
{
    [Fact]
    public void Recurring_task_is_due_only_on_its_days()
    {
        var task = new TaskItem { Repeats = Weekdays.Monday | Weekdays.Thursday };

        Assert.True(Schedule.IsDueOn(task, new DateOnly(2026, 11, 30)));   // Monday
        Assert.False(Schedule.IsDueOn(task, new DateOnly(2026, 12, 1)));   // Tuesday
        Assert.True(Schedule.IsDueOn(task, new DateOnly(2026, 12, 3)));    // Thursday
    }
}

public class LedgerTests
{
    private static DateOnly Utc(DateTimeOffset t) => DateOnly.FromDateTime(t.UtcDateTime);

    [Fact]
    public void Reversal_cancels_the_original_event()
    {
        var at = new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
        var events = new[]
        {
            new ActivityEvent { Id = 1, OccurredAt = at, Skill = "Chores", Xp = 10, Kind = EventKinds.TaskCompleted },
            new ActivityEvent { Id = 2, OccurredAt = at, Skill = "Chores", Xp = 15, Kind = EventKinds.TaskCompleted },
            new ActivityEvent { Id = 3, OccurredAt = at, Skill = "Chores", Xp = -10, Kind = EventKinds.Reversal, ReversesEventId = 1 },
        };

        var ledger = new ActivityLedger(events, Utc);

        Assert.Equal(15, ledger.XpFor("Chores"));
        Assert.Equal([2L], ledger.Effective.Select(e => e.Event.Id));
    }

    [Fact]
    public void Undone_day_no_longer_counts_toward_streak()
    {
        var at = new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
        var events = new[]
        {
            new ActivityEvent { Id = 1, OccurredAt = at, Skill = "Chores", Xp = 10, Kind = EventKinds.TaskCompleted },
            new ActivityEvent { Id = 2, OccurredAt = at, Skill = "Chores", Xp = -10, Kind = EventKinds.Reversal, ReversesEventId = 1 },
        };

        Assert.Empty(new ActivityLedger(events, Utc).ActiveDays);
    }
}

public class AppClockTests
{
    [Fact]
    public void Evening_in_Chicago_is_still_today_even_though_UTC_is_tomorrow()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["App:TimeZone"] = "America/Chicago" })
            .Build();
        // 2026-12-02 02:00 UTC is 2026-12-01 20:00 in Chicago (UTC-6)
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 2, 2, 0, 0, TimeSpan.Zero));

        var clock = new AppClock(config, time);

        Assert.Equal(new DateOnly(2026, 12, 1), clock.Today);
    }
}
