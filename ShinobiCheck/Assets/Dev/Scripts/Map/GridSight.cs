using System;
using UnityEngine;

/// <summary>
/// The rules for who can see which tile, in tile units. Pure logic with no scene
/// access, so it can be tested without running the game.
/// </summary>
public static class GridSight
{
    /// <summary>Is the target cell inside a cone of this range and total angle?</summary>
    public static bool InCone(Vector2Int from, Vector2 facing, Vector2Int target, int range, float viewAngle)
    {
        Vector2 offset = target - from;
        if (offset == Vector2.zero || facing == Vector2.zero) return false;
        if (offset.magnitude > range) return false;
        return Vector2.Angle(facing, offset) <= viewAngle / 2f + 0.01f;   // tolerance for tiles exactly on the edge
    }

    /// <summary>
    /// Walks the straight line between two cells and reports whether a wall is in the way.
    /// The end cells are never tested. A diagonal step is blocked only when both corners
    /// beside it are walls, so you can peek around one corner but not through a closed one.
    /// </summary>
    public static bool HasLineOfSight(Vector2Int from, Vector2Int to, Func<Vector2Int, bool> isWall)
    {
        // Always walk the line in the same direction, so if A sees B then B sees A.
        if (from.x > to.x || (from.x == to.x && from.y > to.y)) (from, to) = (to, from);

        int dx = Mathf.Abs(to.x - from.x), dy = Mathf.Abs(to.y - from.y);
        int stepX = Math.Sign(to.x - from.x), stepY = Math.Sign(to.y - from.y);
        int error = dx - dy;
        Vector2Int cell = from;

        while (cell != to)
        {
            int doubled = error * 2;
            bool moveX = doubled > -dy, moveY = doubled < dx;

            if (moveX && moveY &&
                isWall(cell + new Vector2Int(stepX, 0)) && isWall(cell + new Vector2Int(0, stepY)))
                return false;

            if (moveX) { error -= dy; cell.x += stepX; }
            if (moveY) { error += dx; cell.y += stepY; }

            if (cell != to && isWall(cell)) return false;
        }
        return true;
    }
}
