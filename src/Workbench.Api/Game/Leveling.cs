using Workbench.Shared;

namespace Workbench.Api.Game;

public static class Leveling
{
    // Total XP needed to reach a level. Each level costs 100 more than the last:
    // Lv2 = 100, Lv3 = 300, Lv4 = 600, Lv5 = 1000.
    public static int XpToReach(int level) => 50 * level * (level - 1);

    public static int LevelFor(int xp)
    {
        var level = 1;
        while (XpToReach(level + 1) <= xp)
            level++;
        return level;
    }

    public static SkillProgressDto Progress(string skill, int totalXp)
    {
        var xp = Math.Max(totalXp, 0);
        var level = LevelFor(xp);
        var start = XpToReach(level);
        return new SkillProgressDto(skill, xp, level, xp - start, XpToReach(level + 1) - start);
    }
}
