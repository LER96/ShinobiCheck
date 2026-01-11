using UnityEngine;

public class PathNode 
{
    private GridTile _tile;
    public PathNode parent;
    public int costFromStart;
    public int estimatedCostToTarget;

    public GridTile Tile => _tile;
    public int FinalCost => costFromStart + estimatedCostToTarget;

    public PathNode(GridTile tile)
    {
        _tile=tile;
    }
}
