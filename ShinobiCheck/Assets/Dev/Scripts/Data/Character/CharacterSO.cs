using System.Collections.Generic;
using UnityEngine;


public class CharacterSO : ScriptableObject
{
    [Header("Character Variable")]
    [SerializeField] int _hp;

    [Header("Move Dirrection")]
    [SerializeField] Vector2Int _startPos;
    [SerializeField] List<Vector2Int> _moveablePositions = new List<Vector2Int>();

    public int HP => _hp; 
    public Vector2Int StartPosition => _startPos;
    public List<Vector2Int> MoveablePositions => _moveablePositions;

}
