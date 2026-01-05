using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName ="PlayerData", menuName ="ScriptableObject/Player/Data")]
public class PlayerSO : ScriptableObject
{
    [SerializeField] List<Vector2> _moveablePositions = new List<Vector2>();

    public List<Vector2> MoveablePositions => _moveablePositions;
}
