using UnityEngine;

[CreateAssetMenu(fileName = "BaseEnemy", menuName = "ScriptableObject/Enemy/Base")]
public class BaseEnemySO : CharacterSO
{
    [SerializeField] int _xpGain;
    [SerializeField] int _steps;
    [SerializeField] string _enemyID;
    [SerializeField] float _moveSpeed;
    public int XP => _xpGain;
    public int Steps=> _steps;
    public string ID => _enemyID;

    public float MoveSpeed => 1/_moveSpeed;

}
