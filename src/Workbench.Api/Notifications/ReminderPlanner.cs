using Workbench.Api.Data;
using Workbench.Api.Game;

namespace Workbench.Api.Notifications;

public record PlannedNotification(string Key, string Title, string Body, string Url = "/");

public record ReminderContext(
    DateTime LocalNow,
    NotificationSettings Settings,
    IReadOnlyList<PlannedTask> Plan,
    int Streak,
    bool ActiveToday,
    int ExamDaysLeft)
{
    public DateOnly Today => DateOnly.FromDateTime(LocalNow);
}

// Decides which notifications are due right now. Pure: no database, no clock, no network.
// The key makes each one fire at most once per day (see NotificationLog).
public static class ReminderPlanner
{
    // If the app was down (e.g. mid-deploy) at the exact minute, still send within this window.
    // Past it, skip: a 7:30 AM digest arriving at 3 PM is noise.
    public static readonly TimeSpan Grace = TimeSpan.FromHours(2);

    public static IEnumerable<PlannedNotification> Due(ReminderContext c)
    {
        var now = TimeOnly.FromDateTime(c.LocalNow);
        var date = c.Today.ToString("yyyy-MM-dd");
        var open = c.Plan.Where(p => !p.IsDone).ToList();

        if (c.Settings.MorningDigestEnabled && InWindow(now, c.Settings.MorningDigestAt))
            yield return new PlannedNotification($"digest:{date}", "☀️ Today", DigestBody(open, c));

        foreach (var p in open.Where(p => p.Task.RemindAt is { } at && InWindow(now, at)))
            yield return new PlannedNotification($"task:{p.Task.Id}:{date}", p.Task.Title, $"+{p.Task.Xp} XP · {p.Task.Skill}");

        if (c.Settings.StreakSaverEnabled && !c.ActiveToday && c.Streak > 0 && InWindow(now, c.Settings.StreakSaverAt))
            yield return new PlannedNotification(
                $"streak:{date}",
                $"🔥 {c.Streak}-day streak on the line",
                "Do one thing today to keep it alive.");
    }

    // Times are compared within the same day, so a reminder at 23:30 only gets 30 minutes of grace.
    private static bool InWindow(TimeOnly now, TimeOnly at)
    {
        var elapsed = now.ToTimeSpan() - at.ToTimeSpan();
        return elapsed >= TimeSpan.Zero && elapsed < Grace;
    }

    private static string DigestBody(IReadOnlyList<PlannedTask> open, ReminderContext c)
    {
        var tasks = open.Count switch
        {
            0 => "Nothing scheduled. Free day!",
            _ => $"{open.Count} to do: {string.Join(", ", open.Take(3).Select(p => p.Task.Title))}{(open.Count > 3 ? "…" : "")}",
        };
        var streak = c.Streak > 0 ? $" · 🔥 {c.Streak}" : "";
        var exam = c.ExamDaysLeft >= 0 ? $" · 📚 {c.ExamDaysLeft}d to exam" : "";
        return tasks + streak + exam;
    }
}
