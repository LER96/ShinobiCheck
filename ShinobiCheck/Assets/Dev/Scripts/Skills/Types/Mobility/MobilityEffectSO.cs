using System.Collections.Generic;

public abstract class MobilityEffectSO : SkillEffectSO
{
    protected List<GridTile> moveableTiles = new List<GridTile>();

    /// <summary>
    /// The checkers jump over an enemy beside him. It is always an assassination, so it needs a
    /// free tile to land on and an enemy who isn't looking. If there is no leap,
    /// an enemy who sees him or has caught him can be fought instead.
    /// </summary>
    protected void AddEnemy(Player player, GridTile enemyTile, GridTile behind)
    {
        if (!player.CanAfford(1)) return;                 // a free step is only a step
        var enemy = (BaseEnemy)enemyTile.CharacterTile;
        bool canKill = player.CanAssassinate(enemy);
        if (canKill && behind && behind.Walkable && !behind.CharacterTile)
        {
            behind.JumpTarget = enemy;
            if (!moveableTiles.Contains(behind)) moveableTiles.Add(behind);
        }
        else if (!canKill || player.IsCaughtBy(enemy))
        {
            moveableTiles.Add(enemyTile);
        }
    }
}
