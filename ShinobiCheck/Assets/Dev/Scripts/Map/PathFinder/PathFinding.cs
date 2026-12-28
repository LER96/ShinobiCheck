using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Constants;

public class PathFinding
{
    private List<Position> _movementDirections = new();

    /// <summary>
    /// The way to a tile, or as close to it as he can get: a piece that only moves diagonally can never
    /// stand on half of the board. When someone stands on it, the way to a free tile within reach of
    /// him instead, because a knight may only be able to land exactly on his head.
    /// </summary>
    public List<GridTile> FindPathNear(List<Vector2Int> moveable, GridTile start, GridTile target, int reach, bool goAroundOthers = false)
    {
        if (!start || !target) return null;
        bool taken = target.CharacterTile && target.CharacterTile != start.CharacterTile;
        if (!taken)
        {
            var path = FindPath(moveable, start, target, goAroundOthers);
            if (path != null) return path;
        }

        var map   = ServiceLocator.Get<IMapService>();
        var from  = new Dictionary<GridTile, GridTile> { [start] = null };
        var queue = new Queue<GridTile>();
        GridTile best = start;
        queue.Enqueue(start);
        while (queue.Count > 0)                    // nearest first, so ties go to the shortest way
        {
            GridTile at = queue.Dequeue();
            if ((at == start || !at.CharacterTile) && map.GetDistance(at, target) < map.GetDistance(best, target)) best = at;
            if (map.GetDistance(best, target) <= (taken ? reach : 0)) break;

            foreach (Vector2Int step in moveable)
            {
                GridTile next = map.GetTile(at.TilePositionInt + step);
                if (!next || next.TileType == TileType.Block || from.ContainsKey(next) || (taken && next == target)) continue;
                if (goAroundOthers && next.CharacterTile) continue;
                from[next] = at;
                queue.Enqueue(next);
            }
        }

        var route = new List<GridTile>();
        for (GridTile at = best; at; at = from[at]) route.Add(at);
        route.Reverse();
        return route;
    }

    /// <param name="goAroundOthers">Treat tiles someone stands on as walls, apart from the target itself.</param>
    public List<GridTile> FindPath(List<Vector2Int> moveable, GridTile start, GridTile target, bool goAroundOthers = false)
    {
        if (!start || !target ) return null;

        var openList   = new List<PathNode>();
        var closedList = new HashSet<GridTile>();
        var map        = ServiceLocator.Get<IMapService>();

        _movementDirections.Clear();
        foreach (var m in moveable)
            _movementDirections.Add(new Position(m.x, m.y));

        openList.Add(new PathNode(start));

        while (openList.Count > 0)
        {
            PathNode current = openList[0];
            for (int i = 1; i < openList.Count; i++)
            {
                if (openList[i].FinalCost < current.FinalCost || 
                    (openList[i].FinalCost == current.FinalCost && openList[i].estimatedCostToTarget < current.estimatedCostToTarget))
                {
                    current = openList[i];
                }
            }
            
            if (current.Tile == target) return BuildPath(current);

            openList.Remove(current);
            closedList.Add(current.Tile);

            foreach (var dir in _movementDirections)
            {
                var neighbor = map.GetTile(current.Tile.TilePosition + dir);
                if (!neighbor || neighbor.TileType == TileType.Block ||
                    closedList.Contains(neighbor)) continue;
                if (goAroundOthers && neighbor != target && neighbor.CharacterTile) continue;

                int newCost  = current.costFromStart + 1;
                var existing = openList.FirstOrDefault(n => n.Tile == neighbor);

                if (existing == null)
                {
                    var diff = neighbor.TilePosition - target.TilePosition;
                    openList.Add(new PathNode(neighbor)
                    {
                        parent                = current,
                        costFromStart         = newCost,
                        estimatedCostToTarget = Mathf.Abs(diff.X) + Mathf.Abs(diff.Y)
                    });
                }
                else if (newCost < existing.costFromStart)
                {
                    existing.costFromStart = newCost;
                    existing.parent        = current;
                }
            }
        }
        return null;
    }

    private static List<GridTile> BuildPath(PathNode node)
    {
        var path = new List<GridTile>();
        while (node != null) { path.Add(node.Tile); node = node.parent; }
        path.Reverse();
        return path;
    }
}