using NUnit.Framework;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static EnumHandler;

public class PathFinding 
{
    List<Position> _movementDirections;
    List<GridTile> _path;

    public PathFinding()
    {
        _movementDirections = new List<Position>();
        _path = new List<GridTile>();
    }

    public List<GridTile> FindPath(List<Vector2Int> moveable, GridTile start, GridTile target)
    {
        List<PathNode> openList = new();
        HashSet<GridTile> closedList = new();

        PathNode startNode = new PathNode(start);
        openList.Add(startNode);

        _movementDirections.Clear();
        _path.Clear();

        for (int i = 0; i < moveable.Count; i++)
        {
            Position pos = new Position(moveable[i].x, moveable[i].y);
            _movementDirections.Add(pos);
        }

        while (openList.Count > 0)
        {
            PathNode currentNode = openList.OrderBy(n => n.FinalCost).First();

            if (currentNode.Tile == target)
            {
                _path= BuildPath(currentNode);
                return _path;
            }

            openList.Remove(currentNode);
            closedList.Add(currentNode.Tile);

            foreach (Position dir in _movementDirections)
            {
                Position neighborPos = currentNode.Tile.TilePosition + dir;
                GridTile neighbor = GameManager.Instance.Map.GetTile(neighborPos);

                if (neighbor == null)
                    continue;

                if (neighbor.TileType== TileType.Block)
                    continue;

                if (closedList.Contains(neighbor))
                    continue;

                int newCost = currentNode.costFromStart + 1;

                PathNode existingNode = openList.FirstOrDefault(n => n.Tile == neighbor);

                if (existingNode == null)
                {
                    PathNode newNode = new PathNode(neighbor);
                    newNode.parent = currentNode;
                    newNode.costFromStart = newCost;

                    Position diff = neighbor.TilePosition - target.TilePosition;
                    newNode.estimatedCostToTarget =Mathf.Abs(diff.X) + Mathf.Abs(diff.Y);

                    openList.Add(newNode);
                }
                else if (newCost < existingNode.costFromStart)
                {
                    existingNode.costFromStart = newCost;
                    existingNode.parent = currentNode;
                }
            }
        }
        
        return null;
    }


    static List<GridTile> BuildPath(PathNode node)
    {
        List<GridTile> path = new List<GridTile>();

        while (node != null)
        {
            path.Add(node.Tile);
            node = node.parent;
        }

        path.Reverse();
        return path;
    }


}
