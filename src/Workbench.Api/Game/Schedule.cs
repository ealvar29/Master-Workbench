using Workbench.Api.Data;
using Workbench.Shared;

namespace Workbench.Api.Game;

public static class Schedule
{
    public static bool IsRecurring(TaskItem task) => task.Repeats != Weekdays.None;

    public static bool IsDueOn(TaskItem task, DateOnly date) => task.Repeats.HasFlag(date.DayOfWeek.ToFlag());
}
