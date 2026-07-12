using UnityEngine;

[CreateAssetMenu(fileName = "HP Increase", menuName = "ScriptableObject/Effects/IncreaseHP")]
public class HPEffectSO : SkillEffectSO
{
    public int maxAmount;
    public override void Apply(Player player)
    {
        if (ServiceLocator.TryGet<IUIService>(out var ui))
            ui.HPBar.SetSlots(maxAmount);
        player.MaxHP = maxAmount;
    }
}