using System.Collections.Generic;

public abstract class MobilityEffectSO : SkillEffectSO
{
    protected List<GridTile> moveableTiles = new List<GridTile>();

    /// <summary>
    /// The checkers jump over an enemy beside him. It is always an assassination, so it needs a
    /// free tile to land on and an enemy who hasn't noticed. One who has can only be fought.
    /// </summary>
    protected void AddEnemy(Player player, GridTile enemyTile, GridTile behind)
    {
        var enemy = (BaseEnemy)enemyTile.CharacterTile;
        if (!player.CanAssassinate(enemy))
        {
            moveableTiles.Add(enemyTile);
        }
        else if (behind && behind.Walkable && !behind.CharacterTile)
        {
            behind.JumpTarget = enemy;
            if (!moveableTiles.Contains(behind)) moveableTiles.Add(behind);
        }
    }
}
