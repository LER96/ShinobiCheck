using UnityEngine;

[CreateAssetMenu(fileName = "BaseEnemy", menuName = "ScriptableObject/Enemy/Base")]
public class BaseEnemySO : CharacterSO
{
    [SerializeField] int _steps;
    [SerializeField] Vector2Int _targetPos;

    public int Steps=> _steps;
    public Vector2Int Target=> _targetPos;
}
