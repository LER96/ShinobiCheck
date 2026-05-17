using System.Collections.Generic;
using UnityEngine;

public interface IMapService
{
    GridTile[,] Matrix { get; set; }
    GridTile GetTile(Vector2Int position);
    GridTile GetTile(Position position);
    List<GridTile> GetNeighbors(GridTile tile);
    int GetDistance(GridTile a, GridTile b);
    int GetDistance(Vector2Int a, Vector2Int b);
    void SetBoard();
    void LoadGrid();
    void UpdateVisibility(Vector2Int center, int radius);
    void UpdateEnemyVisuals();
}