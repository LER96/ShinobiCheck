using System.Collections.Generic;

/// <summary>What a finished mission paid, for the dojo to show.</summary>
public class MissionReport
{
    public struct Line
    {
        public string text;
        public int  xp;
        public bool earned;
    }

    public struct BrotherResult
    {
        public PlayerSO brother;
        public int killXp, totalXp;
        public int levelBefore, levelAfter;
    }

    public LevelSO level;
    public readonly List<Line> lines = new();                // the same for both brothers
    public readonly List<BrotherResult> brothers = new();
}
