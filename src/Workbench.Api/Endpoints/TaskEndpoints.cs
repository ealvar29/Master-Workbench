using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Workbench.Api.Data;
using Workbench.Api.Game;
using Workbench.Shared;

namespace Workbench.Api.Endpoints;

public static class TaskEndpoints
{
    public static void MapTaskEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/today", GetToday);
        api.MapGet("/tasks", async (WorkbenchDbContext db) =>
            (await db.TaskItems.Where(t => !t.IsArchived).OrderBy(t => t.Title).ToListAsync()).Select(t => t.ToDto()));
        api.MapPost("/tasks", CreateTask);
        api.MapPut("/tasks/{id:int}", UpdateTask);
        api.MapDelete("/tasks/{id:int}", ArchiveTask);
        api.MapPost("/tasks/{id:int}/complete", CompleteTask);
        api.MapPost("/events/{id:long}/undo", UndoEvent);
    }

    private static async Task<TodayDto> GetToday(WorkbenchDbContext db, AppClock clock)
    {
        var today = clock.Today;
        var tasks = await db.TaskItems.Where(t => !t.IsArchived).ToListAsync();
        var ledger = await ActivityLedger.LoadAsync(db, clock);
        var items = new List<TodayItemDto>();

        foreach (var task in tasks)
        {
            var completions = ledger.Effective
                .Where(e => e.Event.TaskItemId == task.Id && e.Event.Kind == EventKinds.TaskCompleted)
                .ToList();

            if (Schedule.IsRecurring(task))
            {
                if (!Schedule.IsDueOn(task, today))
                    continue;
                var doneToday = completions.FirstOrDefault(c => c.Date == today);
                items.Add(ToTodayItem(task, doneToday, isOverdue: false));
            }
            else
            {
                var done = completions.FirstOrDefault();
                if (done is not null && done.Date != today)
                    continue;   // finished on an earlier day
                if (done is null && task.DueDate > today)
                    continue;   // not due yet (no due date = always shown)
                items.Add(ToTodayItem(task, done, isOverdue: done is null && task.DueDate < today));
            }
        }

        var ordered = items
            .OrderBy(i => i.IsDone)
            .ThenByDescending(i => i.IsOverdue)
            .ThenBy(i => i.Title)
            .ToList();

        return new TodayDto(today, ordered, Streaks.Current(ledger.ActiveDays, today));
    }

    private static TodayItemDto ToTodayItem(TaskItem task, LedgerEntry? completion, bool isOverdue) =>
        new(task.Id, task.Title, task.Kind, task.Skill, task.Xp, completion is not null, completion?.Event.Id, isOverdue);

    private static async Task<Results<Created<TaskItemDto>, ValidationProblem>> CreateTask(
        TaskItemInput input, WorkbenchDbContext db, AppClock clock)
    {
        if (Validate(input) is { } errors)
            return TypedResults.ValidationProblem(errors);

        var task = new TaskItem { CreatedAt = clock.Now };
        Apply(input, task);
        db.TaskItems.Add(task);
        await db.SaveChangesAsync();
        return TypedResults.Created($"/api/tasks/{task.Id}", task.ToDto());
    }

    private static async Task<Results<Ok<TaskItemDto>, NotFound, ValidationProblem>> UpdateTask(
        int id, TaskItemInput input, WorkbenchDbContext db)
    {
        if (Validate(input) is { } errors)
            return TypedResults.ValidationProblem(errors);

        var task = await db.TaskItems.FindAsync(id);
        if (task is null || task.IsArchived)
            return TypedResults.NotFound();

        Apply(input, task);
        await db.SaveChangesAsync();
        return TypedResults.Ok(task.ToDto());
    }

    // Archive instead of delete, so past completion events still point at a real task.
    private static async Task<Results<NoContent, NotFound>> ArchiveTask(int id, WorkbenchDbContext db)
    {
        var task = await db.TaskItems.FindAsync(id);
        if (task is null)
            return TypedResults.NotFound();

        task.IsArchived = true;
        await db.SaveChangesAsync();
        return TypedResults.NoContent();
    }

    private static async Task<Results<Ok<CompletionResult>, NotFound, Conflict>> CompleteTask(
        int id, WorkbenchDbContext db, AppClock clock)
    {
        var task = await db.TaskItems.FindAsync(id);
        if (task is null || task.IsArchived)
            return TypedResults.NotFound();

        var ledger = await ActivityLedger.LoadAsync(db, clock);
        var alreadyDone = ledger.Effective.Any(e =>
            e.Event.TaskItemId == id
            && e.Event.Kind == EventKinds.TaskCompleted
            && (!Schedule.IsRecurring(task) || e.Date == clock.Today));
        if (alreadyDone)
            return TypedResults.Conflict();

        var xpBefore = ledger.XpFor(task.Skill);
        var completion = new ActivityEvent
        {
            OccurredAt = clock.Now,
            Kind = EventKinds.TaskCompleted,
            Skill = task.Skill,
            Xp = task.Xp,
            TaskItemId = task.Id,
        };
        db.ActivityEvents.Add(completion);
        await db.SaveChangesAsync();

        return TypedResults.Ok(ToCompletionResult(completion, xpBefore));
    }

    private static async Task<Results<NoContent, NotFound, Conflict>> UndoEvent(long id, WorkbenchDbContext db, AppClock clock)
    {
        var original = await db.ActivityEvents.FindAsync(id);
        if (original is null || original.ReversesEventId is not null)
            return TypedResults.NotFound();
        if (await db.ActivityEvents.AnyAsync(e => e.ReversesEventId == id))
            return TypedResults.Conflict();

        db.ActivityEvents.Add(new ActivityEvent
        {
            OccurredAt = clock.Now,
            Kind = EventKinds.Reversal,
            Skill = original.Skill,
            Xp = -original.Xp,
            TaskItemId = original.TaskItemId,
            StudyTopicId = original.StudyTopicId,
            ReversesEventId = original.Id,
        });
        await db.SaveChangesAsync();
        return TypedResults.NoContent();
    }

    internal static CompletionResult ToCompletionResult(ActivityEvent completion, int xpBefore)
    {
        var levelBefore = Leveling.LevelFor(xpBefore);
        var levelAfter = Leveling.LevelFor(xpBefore + completion.Xp);
        return new CompletionResult(completion.Id, completion.Skill, completion.Xp, levelAfter, levelAfter > levelBefore);
    }

    private static void Apply(TaskItemInput input, TaskItem task)
    {
        task.Title = input.Title.Trim();
        task.Kind = input.Kind;
        task.Skill = input.Skill.Trim();
        task.Xp = input.Xp;
        task.Repeats = input.Repeats & Weekdays.Every;
        task.DueDate = task.Repeats == Weekdays.None ? input.DueDate : null;
    }

    private static Dictionary<string, string[]>? Validate(TaskItemInput input)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(input.Title) || input.Title.Length > 200)
            errors[nameof(input.Title)] = ["Title is required (max 200 characters)."];
        if (string.IsNullOrWhiteSpace(input.Skill) || input.Skill.Length > 50)
            errors[nameof(input.Skill)] = ["Skill is required (max 50 characters)."];
        if (input.Xp is < 1 or > 500)
            errors[nameof(input.Xp)] = ["XP must be between 1 and 500."];
        return errors.Count > 0 ? errors : null;
    }
}
