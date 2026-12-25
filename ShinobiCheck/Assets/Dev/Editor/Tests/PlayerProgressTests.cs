using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>Run from Window > General > Test Runner, Edit Mode.</summary>
public class PlayerProgressTests
{
    private static PlayerSO Start(int level, int xp)
    {
        var start = ScriptableObject.CreateInstance<PlayerSO>();
        start.XpPerLevels.Add(new Constants.PlayerXpPerLevel { level = 1, xp = 100 });
        start.XpPerLevels.Add(new Constants.PlayerXpPerLevel { level = 2, xp = 300 });

        var data = new SerializedObject(start);
        data.FindProperty("_startLevel").intValue = level;
        data.FindProperty("_startXP").intValue    = xp;
        data.ApplyModifiedPropertiesWithoutUndo();
        return start;
    }

    [Test] public void Brothers_DoNotShareProgress_NorChangeTheAsset()
    {
        PlayerSO start = Start(1, 0);
        var a = new PlayerProgress(start);
        var b = new PlayerProgress(start);

        a.AddXp(150);
        a.skills.Add(ScriptableObject.CreateInstance<SkillNodeSO>());

        Assert.AreEqual((2, 50, 1), (a.level, a.xp, a.skillPoints));
        Assert.AreEqual((1, 0, 0),  (b.level, b.xp, b.skillPoints));
        Assert.AreEqual(0, b.skills.Count);
        Assert.AreEqual((1, 0, 0), (start.StartLevel, start.StartXP, start.StartSkills.Count));
    }

    [Test] public void BigReward_CanGiveTwoLevels()
    {
        var p = new PlayerProgress(Start(1, 80));
        Assert.IsTrue(p.AddXp(330));
        Assert.AreEqual((3, 10, 2), (p.level, p.xp, p.skillPoints));
    }

    [Test] public void HighestLevel_KeepsXpWithoutError()
    {
        var p = new PlayerProgress(Start(3, 0));
        Assert.IsFalse(p.AddXp(5000));
        Assert.AreEqual((3, 0), (p.level, p.XpForNextLevel));
    }
}
