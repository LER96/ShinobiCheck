using NUnit.Framework;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class PathFinding 
{

    public List<GridTile> FindPath(GridTile start, GridTile target)
    {
        List<PathNode> openList = new List<PathNode>();
        List<GridTile> closeList= new List<GridTile>();

        PathNode _startNode = new PathNode(start);

        openList.Add(_startNode);

        while (openList.Count > 0)
        {
            PathNode currentNode = openList.OrderBy(n => n.FinalCost).First();
            if (currentNode.Tile == target)
            {
                return BuildPath(currentNode);
            }

            openList.Remove(currentNode);
            closeList.Add(currentNode.Tile);

            foreach (GridTile neighbor in GameManager.Instance.Map.GetNeighbors(currentNode.Tile))
            {
                if (closeList.Contains(neighbor))
                    continue;

                PathNode newNode = new PathNode(neighbor);
                newNode.parent = currentNode;
                newNode.costFromStart = currentNode.costFromStart + 1;
                Position pos= neighbor.TilePosition- target.TilePosition;
                newNode.estimatedCostToTarget = pos.X+ pos.Y;

                openList.Add(newNode);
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
