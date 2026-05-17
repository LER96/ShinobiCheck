using System.Collections.Generic;
using UnityEngine;
using static Constants;

[CreateAssetMenu(fileName = "Base Movement", menuName = "ScriptableObject/Effects/Mobility/Base")]
public class BaseMobilityEffect : MobilityEffectSO
{
    public override void Apply(Player player)
    {
        moveableTiles.Clear();
        var map       = ServiceLocator.Get<IMapService>();
        var playerPos = player.CharacterPosition;

        foreach (var offset in player.MoveableSteps)
        {
            var targetTile = map.GetTile(playerPos + offset);
            if (!targetTile) continue;

            if (targetTile.TileType == TileType.Occupied || !targetTile.Walkable)
            {
                if (targetTile.CharacterTile is BaseEnemy)
                {
                    var jumpTile = map.GetTile(playerPos + offset + offset);
                    if (jumpTile && jumpTile.TileType != TileType.Block)
                    {
                        jumpTile.CharacterTile = targetTile.CharacterTile;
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