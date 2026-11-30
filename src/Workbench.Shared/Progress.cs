namespace Workbench.Shared;

public record SkillProgressDto(string Skill, int TotalXp, int Level, int XpIntoLevel, int XpForNextLevel);

public record HeatmapDayDto(DateOnly Date, int Xp);

public record ProgressDto(IReadOnlyList<SkillProgressDto> Skills, int CurrentStreak, int LongestStreak, IReadOnlyList<HeatmapDayDto> Heatmap);
