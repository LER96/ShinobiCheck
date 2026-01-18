using UnityEngine;
using static EnumHandler;

[CreateAssetMenu(menuName = "ScriptableObject/Effects/Vision/FullPath")]
public class FullPathEffect : VisionEffectSO
{
    public override void Apply(Player player) { }

    public override void ApplyVisionLogic(BaseEnemy enemy)
    {
        if (enemy.Path != null)
        {
            foreach (var tile in enemy.Path)
            {
                tile.SetMat(TileType.Path);
            }
        }
    }
}
