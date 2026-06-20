using System.Collections.Generic;
using UnityEngine;


public class CharacterSO : ScriptableObject
{
    [Header("Character Variable")]
    [SerializeField] CharacterStatsSO _stats;

    [Header("Identity (for combat HUD)")]
    [SerializeField] string _displayName;
    [SerializeField] Sprite _portrait;

    [Header("Move Dirrection")]
    [SerializeField] List<Vector2Int> _moveablePositions = new List<Vector2Int>();

    public float HP => _stats.HP;
    public float Damage => _stats.BaseDamage;
    public float Energy{get=> _stats.Energy; set=> _stats.Energy = value; }
    public float Speed => _stats.Speed;
    public float Stealth => _stats.Stealth;

    public string DisplayName => _displayName;
    public Sprite Portrait => _portrait;

    public CharacterStatsSO Stats{get=> _stats; set=> _stats=value; }
    public List<Vector2Int> MoveablePositions => _moveablePositions;

}
