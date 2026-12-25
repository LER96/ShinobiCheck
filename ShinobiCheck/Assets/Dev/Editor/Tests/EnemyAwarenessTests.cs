using NUnit.Framework;
using UnityEngine;
using static Constants;

/// <summary>Run from Window > General > Test Runner, Edit Mode.</summary>
public class EnemyAwarenessTests
{
    private const BrotherId Hikaru = BrotherId.Light, Kage = BrotherId.Shadow;

    private static readonly DetectionRulesSO Rules = ScriptableObject.CreateInstance<DetectionRulesSO>();
    private static EnemyAwareness New() => new(Rules);

    private static void Step(EnemyAwareness enemy, BrotherId brother, int distance, bool moved = true) =>
        enemy.Set(brother, enemy.Of(brother) + Rules.Gain(distance, moved), true);

    [TestCase(1, true, 100)] [TestCase(2, true, 50)] [TestCase(3, true, 35)] [TestCase(4, true, 20)] [TestCase(7, true, 20)]
    [TestCase(1, false, 50)] [TestCase(3, false, 18)]
    public void Gain_FollowsTheTable(int distance, bool moved, int expected) => Assert.AreEqual(expected, Rules.Gain(distance, moved));

    [Test] public void ThreeStepsAtThreeTiles_AreNoticedLookedAtThenCaught()
    {
        EnemyAwareness guard = New();
        Step(guard, Hikaru, 3); Assert.AreEqual((35, EnemyState.Patrol),    (guard.Highest, guard.State));
        Step(guard, Hikaru, 3); Assert.AreEqual((70, EnemyState.Suspicion), (guard.Highest, guard.State));
        Step(guard, Hikaru, 3); Assert.AreEqual((100, EnemyState.Combat),   (guard.Highest, guard.State));
    }

    [Test] public void Brothers_HaveSeparateMeters()
    {
        EnemyAwareness guard = New();
        Step(guard, Hikaru, 1);
        Assert.AreEqual((100, 0), (guard.Of(Hikaru), guard.Of(Kage)));
    }

    [Test] public void Meter_DropsOnlyForWhoeverWasNotSeen()
    {
        EnemyAwareness guard = New();
        guard.Set(Kage, 35, false);
        Step(guard, Hikaru, 3);
        guard.EndRound();
        Assert.AreEqual((35, 15), (guard.Of(Hikaru), guard.Of(Kage)));
        guard.EndRound();
        Assert.AreEqual((15, 0), (guard.Of(Hikaru), guard.Of(Kage)));
    }

    [Test] public void LosingSight_TurnsAChaseIntoASearch_ThatLastsUntilTheMeterIsEmpty()
    {
        EnemyAwareness guard = New();
        guard.Set(Hikaru, 100, false);
        foreach (int left in new[] { 80, 60, 40, 20 })
        {
            guard.EndRound();
            Assert.AreEqual((left, EnemyState.Suspicion), (guard.Highest, guard.State));
        }
        guard.EndRound();
        Assert.AreEqual((0, EnemyState.Patrol), (guard.Highest, guard.State));

        guard.Set(Hikaru, 35, true);                       // calm again: a glimpse is only a glimpse
        Assert.AreEqual(EnemyState.Patrol, guard.State);
    }
}
