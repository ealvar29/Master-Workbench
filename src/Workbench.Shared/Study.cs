using System.Text.Json.Serialization;

namespace Workbench.Shared;

[JsonConverter(typeof(JsonStringEnumConverter<TopicStatus>))]
public enum TopicStatus { NotStarted, Learning, Confident }

public record StudyTopicDto(int Id, string Name, TopicStatus Status, int MinutesStudied);

public record StudyOverviewDto(DateOnly ExamDate, int DaysLeft, int TotalMinutes, IReadOnlyList<StudyTopicDto> Topics);

public class StudyTopicInput
{
    public string Name { get; set; } = "";
    public TopicStatus Status { get; set; }
}

public class StudySessionInput
{
    public int? TopicId { get; set; }
    public int Minutes { get; set; } = 30;
    public string? Note { get; set; }
}
