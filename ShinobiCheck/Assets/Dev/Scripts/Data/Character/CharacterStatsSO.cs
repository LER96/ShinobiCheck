using UnityEngine;

[CreateAssetMenu(fileName ="Character Stats",menuName ="ScriptableObject/Character/Stats")]
public class CharacterStatsSO : ScriptableObject
{
    public float HP;
    public float BaseDamage;
    public float Energy;

    [Header("Combat")]
    [Tooltip("Initiative: higher acts earlier in the combat turn order.")]
    public float Speed;
    [Tooltip("Stealth: raises the chance to evade when escaping (mostly for the player).")]
    public float Stealth;
}
