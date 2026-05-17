using UnityEngine;

[CreateAssetMenu(menuName = "ScriptableObject/Effects/IncreaseEnergy")]
public class EnergyEffectSO : SkillEffectSO
{
    public int maxAmount;
    public override void Apply(Player player)
    {
        if (ServiceLocator.TryGet<IUIService>(out var ui))
            ui.EnergyBar.SetSlots(maxAmount);
        player.MaxEnergy = maxAmount;
    }
}