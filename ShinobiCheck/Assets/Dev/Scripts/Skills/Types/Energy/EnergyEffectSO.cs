using UnityEngine;

[CreateAssetMenu(menuName = "ScriptableObject/Effects/IncreaseEnergy")]
public class EnergyEffectSO : SkillEffectSO
{
    public Sprite _energySlot;
    public int boostAmount;
    public override void Apply(Player player) 
    { 
        player.MaxEnergy += boostAmount; 
    }
}
