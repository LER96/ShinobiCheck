using UnityEngine;

/// <summary>Novice Vision: the direction an enemy looks in and his next step.</summary>
[CreateAssetMenu(menuName = "ScriptableObject/Effects/Vision/NextStep")]
public class NextStepEffect : VisionEffectSO
{
    public override SightLevel Level => SightLevel.Direction;
}
