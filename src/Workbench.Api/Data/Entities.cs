using Workbench.Shared;

namespace Workbench.Api.Data;

public class TaskItem
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public TaskKind Kind { get; set; }
    public string Skill { get; set; } = "";
    public int Xp { get; set; }
    public Weekdays Repeats { get; set; }   // None = one-off task
    public DateOnly? DueDate { get; set; }  // one-off tasks only
    public bool IsArchived { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public TaskItemDto ToDto() => new(Id, Title, Kind, Skill, Xp, Repeats, DueDate);
}

// Append-only: rows are never updated or deleted. Undo appends a reversal that points at the original.
public class ActivityEvent
{
    public long Id { get; set; }
    public DateTimeOffset OccurredAt { get; set; }
    public string Kind { get; set; } = "";
    public string Skill { get; set; } = "";
    public int Xp { get; set; }
    public int? TaskItemId { get; set; }
    public int? StudyTopicId { get; set; }
    public int? Minutes { get; set; }
    public string? Note { get; set; }
    public long? ReversesEventId { get; set; }
}

public static class EventKinds
{
    public const string TaskCompleted = "task.completed";
    public const string StudySession = "study.session";
    public const string Reversal = "reversal";
}

public class StudyTopic
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public TopicStatus Status { get; set; }
    public int SortOrder { get; set; }
}
