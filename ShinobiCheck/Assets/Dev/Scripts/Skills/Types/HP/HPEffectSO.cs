using UnityEngine;

[CreateAssetMenu(fileName = "HP Increase", menuName = "ScriptableObject/Effects/IncreaseHP")]
public class HPEffectSO : SkillEffectSO
{
    public int maxAmount;
    public override void Apply(Player player)
    {
        player.MaxHP = Mathf.Max(player.MaxHP, maxAmount);   // an upgrade never takes hearts away
    }
}