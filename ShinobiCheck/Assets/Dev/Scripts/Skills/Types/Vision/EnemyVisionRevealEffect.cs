using UnityEngine;

/// <summary>Expert Vision: also how far he sees, and what a step there leads to.</summary>
[CreateAssetMenu(fileName = "EnemyVisionEffect", menuName = "ScriptableObject/Effects/Vision/RevealCone")]
public class EnemyVisionRevealEffect : VisionEffectSO
{
    public override SightLevel Level => SightLevel.Range;
}
