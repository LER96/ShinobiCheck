using System.Collections.Generic;
using UnityEngine;
using static EnumHandler;

[CreateAssetMenu(fileName = "EnemyVisionEffect", menuName = "ScriptableObject/Effects/Vision/RevealCone")]
public class EnemyVisionRevealEffect : VisionEffectSO
{
    public override void Apply(Player player) {  }

    public override void ApplyVisionLogic(BaseEnemy enemy)
    {
        TileMap map = GameManager.Instance.Map;

        int range = enemy.VisionRange;
        float halfAngle = enemy.ViewAngle / 2f;
        Vector2 forward = enemy.FacingDirection;

        for (int x = -range; x <= range; x++)
        {
            for (int y = -range; y <= range; y++)
            {
                Vector2Int offset = new Vector2Int(x, y);
                float dist = offset.magnitude;  

                if (dist > 0 && dist <= range)
                {
                    float angle = Vector2.Angle(forward, (Vector2)offset);
                    if (angle <= halfAngle)
                    {
                        GridTile tile = map.GetTile(enemy.CharacterPosition + offset);
                        if (tile != null  && tile.TileType!= TileType.Block && tile.TileType!=TileType.Occupied)
                        {
                            tile.SetMat(TileType.Path);
                        }
                    }
                }
            }
        }
    }
}
