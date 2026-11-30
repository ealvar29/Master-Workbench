namespace Workbench.Api.Game;

public static class Streaks
{
    // Consecutive days with activity. Today doesn't count against you until it's over,
    // so a 5-day streak still shows 5 in the morning before you've done anything.
    public static int Current(IReadOnlySet<DateOnly> activeDays, DateOnly today)
    {
        var day = activeDays.Contains(today) ? today : today.AddDays(-1);
        var count = 0;
        while (activeDays.Contains(day))
        {
            count++;
            day = day.AddDays(-1);
        }
        return count;
    }

    public static int Longest(IEnumerable<DateOnly> activeDays)
    {
        int longest = 0, run = 0;
        DateOnly? previous = null;
        foreach (var day in activeDays.Order())
        {
            run = previous?.AddDays(1) == day ? run + 1 : 1;
            longest = Math.Max(longest, run);
            previous = day;
        }
        return longest;
    }
}
