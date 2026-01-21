using UnityEngine;

[CreateAssetMenu(menuName = "ScriptableObject/Effects/IncreaseEnergy")]
public class EnergyEffectSO : SkillEffectSO
{
    public Sprite _energySlot;
    public int maxAmount;
    public override void Apply(Player player) 
    {
        GameManager.Instance.UI.EnergyBar.SetBackGround(_energySlot);
        player.MaxEnergy = maxAmount; 
    }
}
