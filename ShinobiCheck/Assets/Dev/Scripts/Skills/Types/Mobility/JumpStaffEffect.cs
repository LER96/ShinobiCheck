using MoreMountains.Feedbacks;
using System.Collections.Generic;
using UnityEngine;
using static EnumHandler;

[CreateAssetMenu(fileName ="Staff Jump" ,menuName = "ScriptableObject/Effects/Mobility/JumpStaff")]
public class JumpStaffEffect : MobilityEffectSO
{
    private List<Vector2Int> dirrections= new List<Vector2Int> {Vector2Int.down, Vector2Int.up, Vector2Int.right, Vector2Int.left};
    public override void Apply(Player player)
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
                    Vector2Int jumpPos = targetPos + offset;
                    GridTile jumpTile = map.GetTile(jumpPos);
                    if (jumpTile == null) continue;

                    // If the jump-to tile is valid (not a wall/block)
                    if (jumpTile.TileType != EnumHandler.TileType.Block)
                    {
                        jumpTile.CharacterTile = targetTile.CharacterTile;

                        if (!moveableTiles.Contains(jumpTile))
                            moveableTiles.Add(jumpTile);
                    }
                }
                else if(targetTile.TileType== TileType.Block)
                {
                    if (!dirrections.Contains(offset)) continue;

                    Vector2Int jumpPos = targetPos + offset;
                    GridTile jumpTile = map.GetTile(jumpPos);
                    if (jumpTile == null) continue;

                    if (jumpTile.Walkable && jumpTile.TileType != TileType.Block)
                    {
                        if (!moveableTiles.Contains(jumpTile))
                        {
                            jumpTile.JumpingOver = true;
                            moveableTiles.Add(jumpTile);
                        }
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
