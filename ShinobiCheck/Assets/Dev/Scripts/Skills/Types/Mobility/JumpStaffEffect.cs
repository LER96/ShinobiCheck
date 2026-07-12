using System.Collections.Generic;
using UnityEngine;
using static Constants;

[CreateAssetMenu(fileName = "Staff Jump", menuName = "ScriptableObject/Effects/Mobility/JumpStaff")]
public class JumpStaffEffect : MobilityEffectSO
{
    private static readonly List<Vector2Int> CardinalDirs = new()
        { Vector2Int.down, Vector2Int.up, Vector2Int.right, Vector2Int.left };

    public override void Apply(Player player)
    {
        moveableTiles.Clear();
        var map       = ServiceLocator.Get<IMapService>();
        var playerPos = player.CharacterPosition;

        foreach (var offset in player.MoveableSteps)
        {
            var targetPos  = playerPos + offset;
            var targetTile = map.GetTile(targetPos);
            if (!targetTile) continue;

            if (targetTile.TileType == TileType.Occupied || !targetTile.Walkable)
            {
                if (targetTile.CharacterTile is BaseEnemy)
                {
                    var jumpTile = map.GetTile(targetPos + offset);
                    if (jumpTile && jumpTile.TileType != TileType.Block)
                    {
                        jumpTile.CharacterTile = targetTile.CharacterTile;
                        if (!moveableTiles.Contains(jumpTile)) moveableTiles.Add(jumpTile);
                    }
                }
                else if (targetTile.TileType == TileType.Block && CardinalDirs.Contains(offset))
                {
                    var jumpTile = map.GetTile(targetPos + offset);
                    if (jumpTile && jumpTile.Walkable && jumpTile.TileType != TileType.Block)
                    {
                        jumpTile.JumpingOver = true;
                        if (!moveableTiles.Contains(jumpTile)) moveableTiles.Add(jumpTile);
                    }
                }
                continue;
            }
            if (!moveableTiles.Contains(targetTile)) moveableTiles.Add(targetTile);
        }
        player.MoveTiles = moveableTiles;
    }
}