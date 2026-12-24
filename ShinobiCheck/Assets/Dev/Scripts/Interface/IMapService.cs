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

    /// <summary>
    /// Reveal the union of every living brother's radar. With two brothers on the
    /// board a single centre is wrong — whoever is not active would blank the map.
    /// </summary>
    void RefreshVisibility();
    void UpdateEnemyVisuals();
}