using UnityEngine;

/// <summary>Master Vision: also the whole way to his next patrol point.</summary>
[CreateAssetMenu(menuName = "ScriptableObject/Effects/Vision/FullPath")]
public class FullPathEffect : VisionEffectSO
{
    public override SightLevel Level => SightLevel.Route;
}
