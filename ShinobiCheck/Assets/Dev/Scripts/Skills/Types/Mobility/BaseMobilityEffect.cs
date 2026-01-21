using System.Collections.Generic;
using UnityEngine;
using static EnumHandler;

[CreateAssetMenu (fileName ="Base Movement",menuName ="ScriptableObject/Effects/Mobility/Base")]
public class BaseMobilityEffect : MobilityEffectSO
{
    public override void Apply(Player player)
    {
        {
            moveableTiles.Clear();
            TileMap map = GameManager.Instance.Map;
            Vector2Int playerPos = player.CharacterPosition;

            // Iterate through the player's base move directions (Up, Down, Left, Right)
            foreach (Vector2Int offset in player.MoveableSteps)
            {
                Vector2Int targetPos = playerPos + offset;
                GridTile targetTile = map.GetTile(targetPos);
                if (targetTile == null) continue;

                if (targetTile.TileType == TileType.Occupied || !targetTile.Walkable)
                {
                    if (targetTile.CharacterTile is BaseEnemy)
                    {
                        // Calculate the tile directly behind the enemy
                        Vector2Int jumpPos = targetPos + offset;
                        GridTile jumpTile = map.GetTile(jumpPos);

                        // If the jump-to tile is valid (not a wall/block)
                        if (jumpTile != null && jumpTile.TileType != EnumHandler.TileType.Block)
                        {
                            // Important: Store the enemy on the jump tile temporarily 
                            // so the Player knows who they are attacking when they land there
                            jumpTile.CharacterTile = targetTile.CharacterTile;

                            if (!moveableTiles.Contains(jumpTile))
                                moveableTiles.Add(jumpTile);
                        }
                    }
                    continue;
                }
                if (!moveableTiles.Contains(targetTile))
                    moveableTiles.Add(targetTile);
            }

            player.MoveTiles = moveableTiles;
        }
    }
}
