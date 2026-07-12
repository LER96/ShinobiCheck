using System.Collections.Generic;
using UnityEngine;
using static Constants;

[CreateAssetMenu(fileName = "EnemyVisionEffect", menuName = "ScriptableObject/Effects/Vision/RevealCone")]
public class EnemyVisionRevealEffect : VisionEffectSO
{
    public override void Apply(Player player) { }

    public override void ApplyVisionLogic(BaseEnemy enemy)
    {
        var map = ServiceLocator.Get<IMapService>();
        if (map == null) return;

        var visibleTiles = new List<GridTile>();
        int   range     = enemy.VisionRange;
        float halfAngle = enemy.ViewAngle / 2f;

        for (int x = -range; x <= range; x++)
        for (int y = -range; y <= range; y++)
        {
            if (x == 0 && y == 0) continue;
            var tile = map.GetTile(enemy.CharacterPosition + new Vector2Int(x, y));
            if (!tile || tile.TileType == TileType.Block) continue;

            float dist  = Vector3.Distance(enemy.transform.position, tile.transform.position);
            if (dist <= 0 || dist > range) continue;

            float angle = Vector3.Angle(enemy.transform.forward,
                (tile.transform.position - enemy.transform.position).normalized);
            if (angle > halfAngle) continue;

            visibleTiles.Add(tile);
            if (tile.TileType != TileType.Occupied)
                tile.SetMat(TileType.Path);
        }

        enemy.VisibleTiles = visibleTiles;
    }
}