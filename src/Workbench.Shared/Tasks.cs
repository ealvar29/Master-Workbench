using System.Text.Json.Serialization;

namespace Workbench.Shared;

[JsonConverter(typeof(JsonStringEnumConverter<TaskKind>))]
public enum TaskKind { Task, Chore, Habit }

// Stored as a bit mask so one column can hold any combination of days.
[Flags]
public enum Weekdays
{
    None = 0,
    Sunday = 1,
    Monday = 2,
    Tuesday = 4,
    Wednesday = 8,
    Thursday = 16,
    Friday = 32,
    Saturday = 64,
    Every = 127,
}

public static class WeekdaysExtensions
{
    public static Weekdays ToFlag(this DayOfWeek day) => (Weekdays)(1 << (int)day);
}

public record TaskItemDto(int Id, string Title, TaskKind Kind, string Skill, int Xp, Weekdays Repeats, DateOnly? DueDate, TimeOnly? RemindAt);

public class TaskItemInput
{
    public string Title { get; set; } = "";
    public TaskKind Kind { get; set; } = TaskKind.Chore;
    public string Skill { get; set; } = Skills.Chores;
    public int Xp { get; set; } = 10;
    public Weekdays Repeats { get; set; }
    public DateOnly? DueDate { get; set; }
    public TimeOnly? RemindAt { get; set; }
}

public record TodayItemDto(int TaskId, string Title, TaskKind Kind, string Skill, int Xp, bool IsDone, long? CompletionEventId, bool IsOverdue);

public record TodayDto(DateOnly Date, IReadOnlyList<TodayItemDto> Items, int CurrentStreak);

public record CompletionResult(long EventId, string Skill, int Xp, int SkillLevel, bool LeveledUp);

public static class Skills
{
    public const string Chores = "Chores";
    public const string Exam = "Exam";

    public static readonly string[] Suggested = [Chores, "Fitness", "Running", Exam, "Cooking", "Spanish", "Hobbies"];
}
