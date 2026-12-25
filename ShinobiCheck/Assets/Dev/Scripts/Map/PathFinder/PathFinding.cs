using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Constants;

public class PathFinding
{
    private List<Position> _movementDirections = new();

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