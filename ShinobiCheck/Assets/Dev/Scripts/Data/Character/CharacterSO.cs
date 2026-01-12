using System.Collections.Generic;
using UnityEngine;


public class CharacterSO : ScriptableObject
{
    [Header("Character Variable")]
    [SerializeField] CharacterStatsSO _stats;

    [Header("Move Dirrection")]
    [SerializeField] Vector2Int _startPos;
    [SerializeField] List<Vector2Int> _moveablePositions = new List<Vector2Int>();

    public float HP => _stats.HP;
    public float Damage => _stats.BaseDamage;
    public float Energy=> _stats.Energy;

    public CharacterStatsSO Stats{get=> _stats; set=> _stats=value; }
    public Vector2Int StartPosition => _startPos;
    public List<Vector2Int> MoveablePositions => _moveablePositions;

}
