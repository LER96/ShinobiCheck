using MoreMountains.Feedbacks;
using System.Collections.Generic;
using UnityEngine;
using static EnumHandler;

[CreateAssetMenu(fileName ="Staff Jump" ,menuName = "ScriptableObject/Effects/Mobility/JumpStaff")]
public class JumpStaffEffect : MobilityEffectSO
{

    private List<Vector2Int> directions= new List<Vector2Int>();
    public override void Apply(Player player)
    {
        moveableTiles.Clear();
        TileMap map = GameManager.Instance.Map;

        directions = player.MoveableSteps;

        foreach (var dir in directions)
        {
            GridTile obstacleTile = map.GetTile(dir);

            // If the adjacent tile is an enemy or a block...
            if (obstacleTile != null && (!obstacleTile.Walkable || obstacleTile.TileType == TileType.Occupied))
            {
                // Look one tile further
                GridTile landingTile = map.GetTile(dir * 2);

                if (landingTile != null && landingTile.Walkable && landingTile.TileType != TileType.Block)
                {
                    if (!moveableTiles.Contains(landingTile))
                    {
                        moveableTiles.Add(landingTile);
                    }
                }
            }
        }
        player.MoveTiles = moveableTiles;
    }
}
