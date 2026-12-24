using UnityEngine;
using static Constants;

/// <summary>
/// Master Vision: paints an enemy's sight cone on the board.
///
/// Draw only. The cone itself is computed by BaseEnemy.RefreshVision, because
/// enemy perception must work whether or not the player ever buys this skill.
/// This used to compute it, which meant an unskilled player faced blind enemies.
/// </summary>
[CreateAssetMenu(fileName = "EnemyVisionEffect", menuName = "ScriptableObject/Effects/Vision/RevealCone")]
public class EnemyVisionRevealEffect : VisionEffectSO
{
    public override void Apply(Player player) { }

    public override void ApplyVisionLogic(BaseEnemy enemy)
    {
        if (!enemy) return;

        foreach (GridTile tile in enemy.VisibleTiles)
        {
            if (!tile) continue;
            if (tile.TileType == TileType.Occupied) continue;
            tile.SetMat(TileType.Path);
        }
    }
}
