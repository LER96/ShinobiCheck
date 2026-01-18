using UnityEngine;
using static EnumHandler;

[CreateAssetMenu(menuName = "ScriptableObject/Effects/Vision/NextStep")]
public class NextStepEffect : VisionEffectSO
{
    public override void Apply(Player player) { /* Player doesn't need this */ }

    public override void ApplyVisionLogic(BaseEnemy enemy)
    {
        if (enemy.Path != null && enemy.Path.Count > 0)
        {
            enemy.Path[0].SetMat(TileType.Path);
        }
    }
}
