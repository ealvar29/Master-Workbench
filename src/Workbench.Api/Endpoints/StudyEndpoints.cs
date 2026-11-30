using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Workbench.Api.Data;
using Workbench.Api.Game;
using Workbench.Shared;

namespace Workbench.Api.Endpoints;

public static class StudyEndpoints
{
    public static void MapStudyEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/study", GetOverview);
        api.MapPost("/study/topics", CreateTopic);
        api.MapPut("/study/topics/{id:int}", UpdateTopic);
        api.MapPost("/study/sessions", LogSession);
    }

    internal static DateOnly ExamDate(IConfiguration config) => DateOnly.Parse(config["Study:ExamDate"] ?? "2027-01-04");

    private static async Task<StudyOverviewDto> GetOverview(WorkbenchDbContext db, AppClock clock, IConfiguration config)
    {
        var examDate = ExamDate(config);
        var ledger = await ActivityLedger.LoadAsync(db, clock);
        var sessions = ledger.Effective.Where(e => e.Event.Kind == EventKinds.StudySession).ToList();
        var minutesByTopic = sessions
            .Where(e => e.Event.StudyTopicId is not null)
            .GroupBy(e => e.Event.StudyTopicId!.Value)
            .ToDictionary(g => g.Key, g => g.Sum(e => e.Event.Minutes ?? 0));

        var topics = (await db.StudyTopics.OrderBy(t => t.SortOrder).ToListAsync())
            .Select(t => new StudyTopicDto(t.Id, t.Name, t.Status, minutesByTopic.GetValueOrDefault(t.Id)))
            .ToList();

        return new StudyOverviewDto(
            examDate,
            examDate.DayNumber - clock.Today.DayNumber,
            sessions.Sum(e => e.Event.Minutes ?? 0),
            topics);
    }

    private static async Task<Results<Created<StudyTopicDto>, ValidationProblem>> CreateTopic(StudyTopicInput input, WorkbenchDbContext db)
    {
        if (ValidateName(input) is { } errors)
            return TypedResults.ValidationProblem(errors);

        var topic = new StudyTopic
        {
            Name = input.Name.Trim(),
            Status = input.Status,
            SortOrder = (await db.StudyTopics.MaxAsync(t => (int?)t.SortOrder) ?? 0) + 1,
        };
        db.StudyTopics.Add(topic);
        await db.SaveChangesAsync();
        return TypedResults.Created($"/api/study/topics/{topic.Id}", new StudyTopicDto(topic.Id, topic.Name, topic.Status, 0));
    }

    private static async Task<Results<NoContent, NotFound, ValidationProblem>> UpdateTopic(int id, StudyTopicInput input, WorkbenchDbContext db)
    {
        if (ValidateName(input) is { } errors)
            return TypedResults.ValidationProblem(errors);

        var topic = await db.StudyTopics.FindAsync(id);
        if (topic is null)
            return TypedResults.NotFound();

        topic.Name = input.Name.Trim();
        topic.Status = input.Status;
        await db.SaveChangesAsync();
        return TypedResults.NoContent();
    }

    // 1 minute studied = 1 XP in the Exam skill.
    private static async Task<Results<Ok<CompletionResult>, ValidationProblem>> LogSession(
        StudySessionInput input, WorkbenchDbContext db, AppClock clock)
    {
        if (input.Minutes is < 1 or > 600)
            return TypedResults.ValidationProblem(new Dictionary<string, string[]> { [nameof(input.Minutes)] = ["Minutes must be between 1 and 600."] });
        if (input.TopicId is { } topicId && await db.StudyTopics.FindAsync(topicId) is null)
            return TypedResults.ValidationProblem(new Dictionary<string, string[]> { [nameof(input.TopicId)] = ["Unknown topic."] });

        var ledger = await ActivityLedger.LoadAsync(db, clock);
        var xpBefore = ledger.XpFor(Skills.Exam);
        var session = new ActivityEvent
        {
            OccurredAt = clock.Now,
            Kind = EventKinds.StudySession,
            Skill = Skills.Exam,
            Xp = input.Minutes,
            Minutes = input.Minutes,
            StudyTopicId = input.TopicId,
            Note = input.Note?.Trim() is { Length: > 0 } note ? note[..Math.Min(note.Length, 500)] : null,
        };
        db.ActivityEvents.Add(session);
        await db.SaveChangesAsync();

        return TypedResults.Ok(TaskEndpoints.ToCompletionResult(session, xpBefore));
    }

    private static Dictionary<string, string[]>? ValidateName(StudyTopicInput input) =>
        string.IsNullOrWhiteSpace(input.Name) || input.Name.Length > 200
            ? new() { [nameof(input.Name)] = ["Name is required (max 200 characters)."] }
            : null;
}
