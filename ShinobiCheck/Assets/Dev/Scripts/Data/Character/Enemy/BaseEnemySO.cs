using UnityEngine;

[CreateAssetMenu(fileName = "BaseEnemy", menuName = "ScriptableObject/Enemy/Base")]
public class BaseEnemySO : CharacterSO
{
    [SerializeField] string _enemyID;
    [Header("Enemy Variabel")]
    [SerializeField] int _steps;
    [SerializeField] int _xpGain;
    [SerializeField] float _moveSpeed;
    [SerializeField] float _visionAngle;
    [SerializeField] int _visionRange;
    [SerializeField] int _attackRange;

    [Header("Spawning")]
    [Tooltip("Optional. Prefab to spawn for this archetype. Leave empty to use LevelLoader's default enemy prefab.")]
    [SerializeField] BaseEnemy _prefab;

    public BaseEnemy Prefab => _prefab;
    public int XP => _xpGain;
    public int Steps=> _steps;
    public string ID => _enemyID;
    public float MoveSpeed => 1/_moveSpeed;
    public float VisionAngle => _visionAngle;
    public int VisionRange => _visionRange;
    public int AttackRange => _attackRange;

}
