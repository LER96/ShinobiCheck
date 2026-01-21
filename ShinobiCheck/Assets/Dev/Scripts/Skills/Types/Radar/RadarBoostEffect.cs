using UnityEngine;

[CreateAssetMenu(menuName = "ScriptableObject/Effects/RadarBoost")]
public class RadarBoostEffect : SkillEffectSO
{
    public int extraRadius;
    public override void Apply(Player player) => player.RadarRadius += extraRadius;
}
