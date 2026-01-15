using UnityEngine;

[CreateAssetMenu(fileName ="Character Stats",menuName ="ScriptableObject/Character/Stats")]
public class CharacterStatsSO : ScriptableObject
{
    [SerializeField] float _hp; 
    [SerializeField] float _base_Damage;
    [SerializeField] float _energy;

    public float HP => _hp;
    public float BaseDamage=> _base_Damage;
    public float Energy=> _energy;
}
