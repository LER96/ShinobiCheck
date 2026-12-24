using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

/// <summary>Run from Window > General > Test Runner, Edit Mode.</summary>
public class GridSightTests
{
    private static bool Sees(Vector2Int from, Vector2Int to, params Vector2Int[] walls)
    {
        var set = new HashSet<Vector2Int>(walls);
        return GridSight.HasLineOfSight(from, to, set.Contains);
    }

    private static Vector2Int V(int x, int y) => new(x, y);

    [Test] public void OpenGround_IsVisible() => Assert.IsTrue(Sees(V(0, 0), V(3, 2)));

    [Test] public void WallBetween_BlocksStraightLine() => Assert.IsFalse(Sees(V(0, 0), V(0, 3), V(0, 1)));

    [Test] public void WallBehindTarget_DoesNotBlock() => Assert.IsTrue(Sees(V(0, 0), V(0, 2), V(0, 3)));

    [Test] public void WallBesideLine_DoesNotBlock() => Assert.IsTrue(Sees(V(0, 0), V(0, 3), V(1, 1)));

    [Test] public void Diagonal_BlockedOnlyWhenBothCornersAreWalls()
    {
        Assert.IsTrue(Sees(V(0, 0), V(1, 1), V(1, 0)));
        Assert.IsFalse(Sees(V(0, 0), V(1, 1), V(1, 0), V(0, 1)));
    }

    [Test] public void Sight_IsTheSameBothWays()
    {
        var walls = new[] { V(1, 1), V(-1, 2), V(2, 0), V(0, -2), V(-2, -1), V(3, 2) };
        for (int x = -4; x <= 4; x++)
        for (int y = -4; y <= 4; y++)
            Assert.AreEqual(Sees(V(0, 0), V(x, y), walls), Sees(V(x, y), V(0, 0), walls), $"({x},{y})");
    }

    [Test] public void Cone_UsesTilesForRange()
    {
        Assert.IsTrue(GridSight.InCone(V(5, 5), Vector2.up, V(5, 8), 3, 60f));
        Assert.IsFalse(GridSight.InCone(V(5, 5), Vector2.up, V(5, 9), 3, 60f));
    }

    [Test] public void Cone_ExcludesBesideAndBehind()
    {
        Assert.IsFalse(GridSight.InCone(V(0, 0), Vector2.up, V(1, 0), 3, 60f));
        Assert.IsFalse(GridSight.InCone(V(0, 0), Vector2.up, V(0, -1), 3, 60f));
        Assert.IsFalse(GridSight.InCone(V(0, 0), Vector2.up, V(1, 1), 3, 60f));
        Assert.IsTrue(GridSight.InCone(V(0, 0), Vector2.up, V(1, 1), 3, 90f));
    }
}
