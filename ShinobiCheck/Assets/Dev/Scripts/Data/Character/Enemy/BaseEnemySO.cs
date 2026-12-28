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
    [Tooltip("In tiles.")]
    [SerializeField] int _visionRange;
    [SerializeField] int _attackRange;
    [Tooltip("How many tiles away other enemies hear this one raise the alarm.")]
    [SerializeField] int _alertRadius = 4;

    [Tooltip("An assassination hurts him instead of killing him at once.")]
    [SerializeField] bool _strong;

    [Header("Look")]
    [Tooltip("1 = the size of a pawn.")]
    [SerializeField] float _size = 1f;
    [SerializeField] Color _colour = Color.white;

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
    public int AlertRadius => _alertRadius;
    public bool IsStrong => _strong;
    public float Size => _size;
    public Color Colour => _colour;

}
