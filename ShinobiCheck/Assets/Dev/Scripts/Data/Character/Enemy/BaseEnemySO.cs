using UnityEngine;

[CreateAssetMenu(fileName = "BaseEnemy", menuName = "ScriptableObject/Enemy/Base")]
public class BaseEnemySO : CharacterSO
{
    [SerializeField] int _steps;
    [SerializeField] Vector2Int _targetPos;

    [SerializeField] string _enemyID;

    public int Steps=> _steps;
    public string ID => _enemyID;
}
