using Workbench.Api.Data;
using Workbench.Api.Game;
using Workbench.Api.Notifications;
using Workbench.Shared;

namespace Workbench.Tests;

public class ReminderPlannerTests
{
    private static readonly DateOnly Today = new(2026, 12, 1);

    private static ReminderContext At(int hour, int minute, IReadOnlyList<PlannedTask>? plan = null,
        int streak = 0, bool activeToday = false, NotificationSettings? settings = null) =>
        new(Today.ToDateTime(new TimeOnly(hour, minute)), settings ?? new NotificationSettings(),
            plan ?? [], streak, activeToday, ExamDaysLeft: 34);

    private static PlannedTask Open(int id, string title, TimeOnly? remindAt = null) =>
        new(new TaskItem { Id = id, Title = title, Xp = 10, Skill = Skills.Chores, Repeats = Weekdays.Every, RemindAt = remindAt },
            Completion: null, IsOverdue: false);

    [Fact]
    public void Digest_fires_at_its_time_and_lists_open_tasks()
    {
        var due = ReminderPlanner.Due(At(7, 30, [Open(1, "Dishes"), Open(2, "Laundry")], streak: 4)).Single();

        Assert.Equal("digest:2026-12-01", due.Key);
        Assert.Equal("2 to do: Dishes, Laundry · 🔥 4 · 📚 34d to exam", due.Body);
    }

    [Fact]
    public void Nothing_fires_before_the_time_or_after_the_grace_window()
    {
        Assert.Empty(ReminderPlanner.Due(At(7, 29)));
        Assert.Empty(ReminderPlanner.Due(At(9, 30)));   // 7:30 + 2h grace
    }

    [Fact]
    public void Task_reminder_fires_only_for_open_tasks_with_a_time()
    {
        var plan = new[] { Open(1, "Dishes", new TimeOnly(18, 0)), Open(2, "Laundry") };

        var due = ReminderPlanner.Due(At(18, 5, plan)).Single();

        Assert.Equal("task:1:2026-12-01", due.Key);
        Assert.Equal("Dishes", due.Title);
    }

    [Fact]
    public void Streak_saver_fires_only_when_today_has_no_activity()
    {
        Assert.Equal("streak:2026-12-01", ReminderPlanner.Due(At(20, 0, streak: 5)).Single().Key);
        Assert.Empty(ReminderPlanner.Due(At(20, 0, streak: 5, activeToday: true)));
        Assert.Empty(ReminderPlanner.Due(At(20, 0, streak: 0)));   // no streak to save
    }

    [Fact]
    public void Disabled_reminders_never_fire()
    {
        var off = new NotificationSettings { MorningDigestEnabled = false, StreakSaverEnabled = false };

        Assert.Empty(ReminderPlanner.Due(At(7, 30, settings: off)));
        Assert.Empty(ReminderPlanner.Due(At(20, 0, streak: 5, settings: off)));
    }
}
