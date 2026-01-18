using System.Collections.Generic;
using UnityEngine;
using static EnumHandler;

[CreateAssetMenu(menuName = "Shinobi/Mobility/JumpStaff")]
public class JumpStaffEffect : MobilityEffectSO
{
    public override void Apply(Player player) { /* Static stat changes if needed */ }

    public override void ModifyPossibleMoves(Player player, List<GridTile> possibleTiles)
    {
        //TileMap map = GameManager.Instance.Map;

        //Vector2Int[] directions = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        //foreach (var dir in directions)
        //{
        //    GridTile obstacleTile = player.GetTileAtOffset(dir);

        //    // If the adjacent tile is an enemy or a block...
        //    if (obstacleTile != null && (!obstacleTile.Walkable || obstacleTile.TileType == TileType.Occupied))
        //    {
        //        // Look one tile further
        //        GridTile landingTile = player.GetTileAtOffset(dir * 2);

        //        if (landingTile != null && landingTile.Walkable && landingTile.TileType != TileType.Block)
        //        {
        //            if (!possibleTiles.Contains(landingTile))
        //            {
        //                possibleTiles.Add(landingTile);
        //            }
        //        }
        //    }
        //}
    }
}
