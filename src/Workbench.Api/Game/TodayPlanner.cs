using Workbench.Api.Data;
using Workbench.Shared;

namespace Workbench.Api.Game;

public record PlannedTask(TaskItem Task, LedgerEntry? Completion, bool IsOverdue)
{
    public bool IsDone => Completion is not null;
}

// Single definition of "what's on today's list", shared by the Today page and the reminder service.
public static class TodayPlanner
{
    public static IReadOnlyList<PlannedTask> Plan(IEnumerable<TaskItem> tasks, ActivityLedger ledger, DateOnly today)
    {
        var planned = new List<PlannedTask>();

        foreach (var task in tasks.Where(t => !t.IsArchived))
        {
            var completions = ledger.Effective
                .Where(e => e.Event.TaskItemId == task.Id && e.Event.Kind == EventKinds.TaskCompleted)
                .ToList();

            if (Schedule.IsRecurring(task))
            {
                if (!Schedule.IsDueOn(task, today))
                    continue;
                planned.Add(new PlannedTask(task, completions.FirstOrDefault(c => c.Date == today), IsOverdue: false));
            }
            else
            {
                var done = completions.FirstOrDefault();
                if (done is not null && done.Date != today)
                    continue;   // finished on an earlier day
                if (done is null && task.DueDate > today)
                    continue;   // not due yet (no due date = always shown)
                planned.Add(new PlannedTask(task, done, IsOverdue: done is null && task.DueDate < today));
            }
        }

        return planned
            .OrderBy(p => p.IsDone)
            .ThenByDescending(p => p.IsOverdue)
            .ThenBy(p => p.Task.Title)
            .ToList();
    }

    public static TodayItemDto ToDto(this PlannedTask p) =>
        new(p.Task.Id, p.Task.Title, p.Task.Kind, p.Task.Skill, p.Task.Xp, p.IsDone, p.Completion?.Event.Id, p.IsOverdue);
}
