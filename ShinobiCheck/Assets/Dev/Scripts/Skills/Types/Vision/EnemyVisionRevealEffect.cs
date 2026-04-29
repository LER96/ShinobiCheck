using System.Collections.Generic;
using UnityEngine;
using static Constants;

[CreateAssetMenu(fileName = "EnemyVisionEffect", menuName = "ScriptableObject/Effects/Vision/RevealCone")]
public class EnemyVisionRevealEffect : VisionEffectSO
{
    List<GridTile> _visibleTiles = new List<GridTile>();
    public override void Apply(Player player) {  }

    public override void ApplyVisionLogic(BaseEnemy enemy)
    {
        _visibleTiles.Clear();
        TileMap map = GameManager.Instance.Map;
        
        if(!map) return;

        int range = enemy.VisionRange;
        float halfAngle = enemy.ViewAngle / 2f;
        Vector2 forward = enemy.FacingDirection;

        for (int x = -range; x <= range; x++)
        {
            for (int y = -range; y <= range; y++)
            {
                if(y==0 && x==0) continue;
                Vector2Int offset = new Vector2Int(x, y);
                GridTile tile = map.GetTile(enemy.CharacterPosition + offset);
                if(!tile) continue;
                float dist = Vector3.Distance(enemy.transform.position, tile.transform.position);  

                if (dist > 0 && dist <= range)
                {
                    Vector3 dir= (tile.transform.position- enemy.transform.position).normalized;
                    float angle = Vector3.Angle(enemy.transform.forward, dir);
                    if (angle <= halfAngle)
                    {
                        //GridTile tile = map.GetTile(enemy.CharacterPosition + offset);
                        if (tile.TileType!= TileType.Block && tile.TileType!=TileType.Occupied)
                        {
                            _visibleTiles.Add(tile);
                            tile.SetMat(TileType.Path);
                        }
                        else if(tile.TileType==TileType.Occupied)
                        {
                            _visibleTiles.Add(tile);
                        }
                    }
                }
            }
        }
        
        enemy.VisibleTiles = _visibleTiles;
    }
}
