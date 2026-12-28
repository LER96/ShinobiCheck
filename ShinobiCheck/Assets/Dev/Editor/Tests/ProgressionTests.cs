using System;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using static Constants;

/// <summary>Run from Window > General > Test Runner, Edit Mode.</summary>
public class ProgressionTests
{
    private static BrotherStats Stats(StatType stat, int points)
    {
        var stats = new BrotherStats(ScriptableObject.CreateInstance<StatRulesSO>());
        stats.Add(stat, points);
        return stats;
    }

    private static PlayerSO Brother(int level = 1)
    {
        var start = ScriptableObject.CreateInstance<PlayerSO>();
        for (int i = 1; i <= 5; i++) start.XpPerLevels.Add(new PlayerXpPerLevel { level = i, xp = 100 });
        var data = new SerializedObject(start);
        data.FindProperty("_startLevel").intValue = level;
        data.ApplyModifiedPropertiesWithoutUndo();
        return start;
    }

    private static SkillNodeSO Skill(int cost, SkillNodeSO parent = null)
    {
        var skill = ScriptableObject.CreateInstance<SkillNodeSO>();
        skill.pointCost = cost;
        skill.parent    = parent;
        return skill;
    }

    [Test] public void NoPoints_ChangeNothing()
    {
        BrotherStats s = Stats(StatType.Vigor, 0);
        Assert.AreEqual((0f, 0, 0, 1f, 0f), (s.ExtraHealth, s.ExtraEnergy, s.ExtraRecovery, s.DamageFactor, s.ExtraSeconds));
        Assert.AreEqual((0.5f, 1f, 0f, 0, 1f, 0, 0f), (s.ThroughBlock, s.NoticedFactor, s.ExtraEscape, s.ExtraLight, s.SpeedFactor, s.FreeSteps, s.SecondStrike));
    }

    [Test] public void Stat_StopsAtItsLimit()
    {
        BrotherStats s = Stats(StatType.Guard, 99);
        Assert.AreEqual(s.Rules.maxPoints, s[StatType.Guard]);
        Assert.Greater(s.ThroughBlock, 0f, "a block should never stop everything");
    }

    [Test] public void EveryStat_SaysWhatEachPointGives([Values] StatType stat)
    {
        for (int i = 1; i <= 5; i++)
            Assert.AreNotEqual(Stats(stat, 0).Describe(stat, i - 1), Stats(stat, 0).Describe(stat, i), $"point {i} changes nothing");
    }

    [Test] public void EachLevel_GivesOneStatAndOneSkillPoint()
    {
        var p = new PlayerProgress(Brother());
        p.AddXp(250);
        Assert.AreEqual((3, 2, 2), (p.level, p.statPoints, p.skillPoints));
    }

    [Test] public void RaisingAndTakingBack_KeepsTheCount()
    {
        var p = new PlayerProgress(Brother());
        Assert.IsFalse(p.Raise(StatType.Veil));
        p.AddXp(100);
        Assert.IsTrue(p.Raise(StatType.Veil));
        Assert.AreEqual((0, 1), (p.statPoints, p.stats[StatType.Veil]));
        p.TakeBack(StatType.Veil);
        p.TakeBack(StatType.Veil);
        Assert.AreEqual((1, 0), (p.statPoints, p.stats[StatType.Veil]));
    }

    [Test] public void Skill_CostsItsOwnPoints_AndNeedsTheOneBefore()
    {
        var p = new PlayerProgress(Brother());
        SkillNodeSO first = Skill(1), second = Skill(2, first);
        p.AddXp(200);
        Assert.AreEqual(SkillNodeState.NeedsParent, p.Evaluate(second));
        Assert.IsTrue(p.Learn(first));
        Assert.AreEqual(SkillNodeState.NeedsPoints, p.Evaluate(second));
        p.AddXp(100);
        Assert.IsTrue(p.Learn(second));
        Assert.AreEqual(0, p.skillPoints);
    }

    [Test] public void KnowingAHigherSkill_CoversTheOnesBelow()
    {
        var p = new PlayerProgress(Brother());
        SkillNodeSO first = Skill(1), second = Skill(1, first);
        p.skills.Add(second);
        Assert.AreEqual(SkillNodeState.Owned, p.Evaluate(first));
    }

    [TestCase(ObjectiveType.NotDetected)] [TestCase(ObjectiveType.WithinTurns)] [TestCase(ObjectiveType.WithinMinutes)] [TestCase(ObjectiveType.NobodyFalls)]
    public void Objective_IsOpenThenDone_OrFailsForGood(ObjectiveType type)
    {
        var goal   = new MissionObjective { type = type, amount = 2 };
        var record = new MissionRecord { turns = 2, seconds = 120f };
        Assert.AreEqual(ObjectiveState.Open, record.StateOf(goal));
        record.finished = true;
        Assert.AreEqual(ObjectiveState.Done, record.StateOf(goal));

        var bad = new MissionRecord { turns = 3, seconds = 121f, detected = true, someoneFell = true };
        Assert.AreEqual(ObjectiveState.Failed, bad.StateOf(goal));
        bad.finished = true;
        Assert.AreEqual(ObjectiveState.Failed, bad.StateOf(goal));
    }
}
