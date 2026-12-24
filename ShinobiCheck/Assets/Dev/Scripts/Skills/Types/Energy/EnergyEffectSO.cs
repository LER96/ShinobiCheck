using UnityEngine;

[CreateAssetMenu(menuName = "ScriptableObject/Effects/IncreaseEnergy")]
public class EnergyEffectSO : SkillEffectSO
{
    public int maxAmount;
    public override void Apply(Player player)
    {
        player.MaxEnergy = maxAmount;
    }
}