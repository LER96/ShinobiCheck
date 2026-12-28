using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using static Constants;

/// <summary>
/// The unlock order, and a check of every level on the world map: add one to the Campaign file and it
/// is tested too. Run from Window > General > Test Runner, Edit Mode.
/// </summary>
public class CampaignTests
{
    private static CampaignSO Real => AssetDatabase.LoadAssetAtPath<CampaignSO>("Assets/Dev/ScriptableObject/Level/Campaign.asset");
    private static IEnumerable<LevelSO> Levels => Real.regions.SelectMany(r => r.levels.Concat(r.bosses));

    private static LevelSO[] Make(int count) => Enumerable.Range(0, count).Select(_ => ScriptableObject.CreateInstance<LevelSO>()).ToArray();

    private static CampaignSO TwoRegions(LevelSO[] l)
    {
        var campaign = ScriptableObject.CreateInstance<CampaignSO>();
        campaign.regions.Add(new CampaignSO.Region { levels = { l[0], l[1] }, bosses = { l[2] } });
        campaign.regions.Add(new CampaignSO.Region { levels = { l[3] }, bosses = { l[4], l[5] } });
        return campaign;
    }

    private static string Open(CampaignSO campaign, LevelSO[] l, params int[] done)
    {
        var finished = new HashSet<LevelSO>(done.Select(i => l[i]));
        return string.Concat(Enumerable.Range(0, l.Length).Where(i => campaign.IsOpen(l[i], finished.Contains)));
    }

    [Test] public void Regions_AndBosses_OpenInOrder()
    {
        LevelSO[] l = Make(6);
        CampaignSO c = TwoRegions(l);
        Assert.AreEqual("01",     Open(c, l),                "only the first region's levels at the start");
        Assert.AreEqual("01",     Open(c, l, 1),             "the boss waits for every level");
        Assert.AreEqual("012",    Open(c, l, 0, 1));
        Assert.AreEqual("0123",   Open(c, l, 0, 1, 2),       "the boss opens the next region");
        Assert.AreEqual("01234",  Open(c, l, 0, 1, 2, 3),    "the second boss waits for the first");
        Assert.AreEqual("012345", Open(c, l, 0, 1, 2, 3, 4));
    }

    [Test] public void TheMap_GoesBishopKnightRookQueenKing()
    {
        CollectionAssert.AreEqual(new[] { "The Bishop", "The Knight", "The Rook", "The Queen", "The King" },
                                  Real.regions.SelectMany(r => r.bosses).Select(b => b.displayName));
        Assert.IsTrue(Real.regions.All(r => r.levels.Count > 0 && r.bosses.All(b => b.bossEmblem)));
        Assert.AreEqual(Levels.Count(), Levels.Distinct().Count(), "a level is on the map twice");
    }

    [TestCaseSource(nameof(Levels))]
    public void Level_CanBePlayed(LevelSO level)
    {
        var problems = new List<string>();
        Assert.IsTrue(level.Validate(problems), string.Join("\n", problems));
        Assert.IsNotEmpty(level.briefing);
        Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>($"Assets/Scenes/{level.scene}.unity"));

        bool Floor(Vector2Int c) => level.InBounds(c.x, c.y) && level.GetTile(c.x, c.y) != TileType.Block;
        HashSet<Vector2Int> Reach(Vector2Int from, List<Vector2Int> steps)
        {
            var seen = new HashSet<Vector2Int> { from };
            var next = new Queue<Vector2Int>(seen);
            while (next.Count > 0)
            {
                Vector2Int at = next.Dequeue();
                foreach (Vector2Int step in steps)
                    if (Floor(at + step) && seen.Add(at + step)) next.Enqueue(at + step);
            }
            return seen;
        }

        var starts = level.playerSpawns.Select(p => p.cell).Concat(level.enemySpawns.Select(e => e.cell)).ToList();
        Assert.IsTrue(starts.All(Floor), "someone starts on a wall");
        Assert.AreEqual(starts.Count, starts.Distinct().Count(), "two start on one tile");

        HashSet<Vector2Int> brothers = Reach(level.playerSpawns[0].cell, Real.brothers[0].MoveablePositions);
        foreach (EnemySpawn enemy in level.enemySpawns)
        {
            Assert.IsTrue(brothers.Contains(enemy.cell), $"the brothers can't reach {enemy.id}");
            HashSet<Vector2Int> his = Reach(enemy.cell, enemy.archetype.MoveablePositions);
            foreach (Vector2Int point in enemy.patrolPath)
                Assert.IsTrue(his.Contains(point), $"{enemy.id} ({enemy.archetype.DisplayName}) can't walk to {point}");
        }
    }

    private static SkillNodeSO[] Weapons(int count) => Enumerable.Range(0, count).Select(i =>
    {
        var weapon = ScriptableObject.CreateInstance<SkillNodeSO>();
        (weapon.id, weapon.isWeapon, weapon.tree) = (i, true, SkillType.Attack);
        return weapon;
    }).ToArray();

    private static PlayerProgress Brother(WeaponInventory inventory) => new(ScriptableObject.CreateInstance<PlayerSO>(), inventory) { skillPoints = 9 };

    [Test] public void Inventory_IsShared_AndTheSlotsAreNot()
    {
        var inventory = new WeaponInventory();
        PlayerProgress hikaru = Brother(inventory), kage = Brother(inventory);
        SkillNodeSO[] w = Weapons(4);
        Assert.IsTrue(hikaru.Learn(w[1]) && hikaru.Learn(w[0]));

        CollectionAssert.AreEqual(new[] { w[0], w[1] }, inventory.Weapons);
        CollectionAssert.AreEqual(new[] { w[1], w[0], null }, hikaru.carried);
        Assert.IsTrue(kage.carried.All(c => !c), "learning is no reason to change what his brother carries");
        Assert.AreEqual(SkillNodeState.Owned, kage.Evaluate(w[0]), "nobody pays twice for one weapon");

        kage.Carry(0, w[1]);
        Assert.AreEqual(w[1], kage.carried[0]);
        Assert.AreEqual(w[1], hikaru.carried[0], "both may carry the same one");
        kage.Carry(1, w[3]);
        Assert.IsNull(kage.carried[1], "not in the inventory");
    }

    [Test] public void Slots_SwapAndEmpty_ButNeverAll()
    {
        var p = Brother(new WeaponInventory());
        SkillNodeSO[] w = Weapons(4);
        foreach (SkillNodeSO weapon in w) p.Learn(weapon);
        CollectionAssert.AreEqual(w.Take(3), p.carried, "new weapons fill the empty slots");

        p.Carry(0, w[3]);
        CollectionAssert.AreEqual(new[] { w[3], w[1], w[2] }, p.carried);
        p.Carry(0, w[2]);
        CollectionAssert.AreEqual(new[] { w[2], w[1], w[3] }, p.carried, "one he already carries trades places");

        var technique = ScriptableObject.CreateInstance<SkillNodeSO>();
        technique.tree = SkillType.Attack;
        p.skills.Add(technique);
        CollectionAssert.AreEqual(new[] { w[2], w[1], w[3], technique }, p.Attacks);

        Assert.IsTrue(p.PutBack(0) && p.PutBack(1));
        Assert.IsFalse(p.PutBack(2), "the last weapon stays");
        p.CarryAtMost(1);
        CollectionAssert.AreEqual(new[] { w[3], null, null }, p.carried);
    }
}
