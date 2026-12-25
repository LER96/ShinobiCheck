using System;
using System.Collections.Generic;
using static Constants;

/// <summary>
/// One brother's live level, XP, tools and skills. It starts as a copy of his PlayerSO,
/// so nothing earned while playing is written back into the asset or shared with his brother.
/// </summary>
[Serializable]
public class PlayerProgress
{
    public int level;
    public int xp;
    public int skillPoints;
    public int smokeBombs;
    public int stealth;
    public int radarRadius;
    public List<SkillNodeSO> skills;

    private readonly List<PlayerXpPerLevel> _xpPerLevel;

    public PlayerProgress(PlayerSO start)
    {
        level       = start.StartLevel;
        xp          = start.StartXP;
        skillPoints = start.StartSkillPoints;
        smokeBombs  = start.StartSmokeBombs;
        stealth     = start.StartStealth;
        radarRadius = start.RadarRadius;
        skills      = new List<SkillNodeSO>(start.StartSkills);
        _xpPerLevel = start.XpPerLevels;
    }

    /// <summary>XP this level needs, or 0 at the highest level.</summary>
    public int XpForNextLevel => level - 1 < _xpPerLevel.Count ? _xpPerLevel[level - 1].xp : 0;

    /// <returns>True when he went up at least one level.</returns>
    public bool AddXp(int amount)
    {
        int before = level;
        xp += amount;
        while (XpForNextLevel > 0 && xp >= XpForNextLevel)
        {
            xp -= XpForNextLevel;
            level++;
            skillPoints++;
        }
        return level > before;
    }
}
