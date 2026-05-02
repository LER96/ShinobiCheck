using UnityEngine;

[CreateAssetMenu(menuName = "ScriptableObject/Effects/IncreaseEnergy")]
public class EnergyEffectSO : SkillEffectSO
{
    public int maxAmount;
    public override void Apply(Player player) 
    {
        GameManager.Instance.UI.EnergyBar.SetSlots(maxAmount);
        player.MaxEnergy = maxAmount; 
    }
}
