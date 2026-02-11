using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static EnumHandler;

public class BaseEnemy : Character
{
    [Header("Movement Settings")]
    protected int _steps;
    protected Vector2Int _targetPos;
    protected GridTile _target, _end;
    protected PathFinding _pathFinding;
    protected List<GridTile> _path = new List<GridTile>();
    protected GridTile _nextStep;

    [Header("Enemy Data")]
    [SerializeField] private EnemyBT _bt;
    protected BaseEnemySO _enemyData;
    protected string _id;
    protected int _gainXP;
    protected float _movementSpeed;
    protected int _visionRange;
    protected int _attackRange;

    protected List<Vector2Int> _patrolPath = new List<Vector2Int>();
    protected int _currentPathIndex = 0;
    protected bool _returningToStart = false;

    [Header("FOV Settings")]
    [SerializeField] private float _viewAngle = 90f;
    private Vector2 _facingDirection = Vector2.up;

    public float ViewAngle => _viewAngle;
    public Vector2 FacingDirection => _facingDirection;

    public int VisionRange => _visionRange;
    public int AttackRange => _attackRange;
    public string EnemyID { get => _id; set => _id = value; }
    public Vector2Int TargetPosition { get => _targetPos; set => _targetPos = value; }
    public List<GridTile> Path => _path;

    protected override void Start()
    {
        base.Start();
        _bt = GetComponent<EnemyBT>();
        _pathFinding = new PathFinding();
        GameManager.NPCTurn += StartEnemyAI;
    }

    protected override void SetData()
    {
        _enemyData = (BaseEnemySO)_characterData;
        if (_enemyData == null) return;

        _steps = _enemyData.Steps;
        _gainXP = _enemyData.XP;
        _movementSpeed = _enemyData.MoveSpeed;
        _visionRange = _enemyData.VisionRange;
        _attackRange = _enemyData.AttackRange;
        _viewAngle = _enemyData.VisionAngle;

        if (string.IsNullOrEmpty(_id))
            _id = _enemyData.ID;

        base.SetData();
    }

    public void UpdateFacing(Vector2 moveDir)
    {
        if (moveDir != Vector2Int.zero)
            _facingDirection = moveDir;
    }

    private void StartEnemyAI()
    {
        if (_bt != null)
        {
            _bt.ExecuteTurn();
        }
    }

    protected override void OnDisable()
    {
        GameManager.NPCTurn -= StartEnemyAI;
    }

    public void MoveTowards(Vector2Int targetPos)
    {
        _path.Clear();
        GridTile target = GameManager.Instance.Map.GetTile(targetPos);
        _path = _pathFinding.FindPath(_moveableSteps, _currentTile, target);

        if (_path != null && _path.Count>1)
        {
            if (_path.Count == 0) GameManager.PlayerTurn?.Invoke();
            _path.RemoveAt(0);
            _nextStep = _path[0];
            RotateTowards();
            StartCoroutine(Delay(_nextStep));
        }
        else
        {
            // If no path is found or we are already there, end turn
            GameManager.PlayerTurn?.Invoke();
        }
    }

    protected override void RotateTowards()
    {
        Vector3 dir = _nextStep.transform.position - transform.position;
        float _angle = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        Quaternion desireRotation = Quaternion.Euler(0, _angle, 0);
        _characterBody.transform.DORotateQuaternion(desireRotation, .3f).OnUpdate(() => { Vector2 d = new Vector2(_characterBody.transform.forward.x, _characterBody.transform.forward.z); UpdateFacing(d); });
    }

    public void PerformAttack()
    {
        Debug.Log($"{gameObject.name} attacks the player!");
        ApplyDamage(PlayerManager.Instance.PlayerCharacter);
        // Play animation, deal damage to PlayerManager.Instance.PlayerCharacter
    }

    public override void ApplyDamage(Character character)
    {
        base.ApplyDamage(character);
        GameManager.PlayerTurn?.Invoke();
    }

    public GridTile GetNextPatrolPoint()
    {
        if (_patrolPath.Count == 0) return null;
        GridTile nextTarget = GameManager.Instance.Map.GetTile(_patrolPath[_currentPathIndex]);
        return nextTarget;
    }

    public void AdvancePatrol()
    {
        _currentPathIndex = (_currentPathIndex + 1) % _patrolPath.Count;
    }

    protected IEnumerator Delay(GridTile target)
    {
        yield return new WaitForSeconds(_turnDelay);
        MoveTo(target);
    }

    public override void MoveTo(GridTile tile)
    {
        _currentTile = tile;
        _characterPos = new Vector2Int(tile.TilePosition.X, tile.TilePosition.Y);

        transform.DOMove(_currentTile.transform.position, _movementSpeed).OnComplete(() => OnComplete(tile));
    }

    protected void OnComplete(GridTile tile)
    {
        _path.Remove(tile);
        GameManager.PlayerTurn?.Invoke();
    }

    public void SetPatrolPath(List<Vector2Int> path)
    {
        _patrolPath = path;
        _patrolPath.Add(_startPos);
        if (_patrolPath != null && _patrolPath.Count > 0)
        {
            _targetPos = _patrolPath[0];
            _currentPathIndex = 0;
            _returningToStart = false;
        }
    }

    public override void TakeDamage(float takeDamage)
    {
        base.TakeDamage(takeDamage);
    }

    public override void Death()
    {
        PlayerManager.Instance.PlayerCharacter.AddXP(_gainXP);
        GameManager.OnCharacterDie?.Invoke(this);
        GameManager.PlayerTurn?.Invoke();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 pos = transform.position;

        // Draw the direction vector
        Vector3 forward = new Vector3(_facingDirection.x, 0, _facingDirection.y);
        Gizmos.DrawRay(pos, forward * _visionRange);

        // Draw the boundaries of the cone
        Quaternion leftRayRotation = Quaternion.AngleAxis(-_viewAngle / 2, Vector3.up);
        Quaternion rightRayRotation = Quaternion.AngleAxis(_viewAngle / 2, Vector3.up);

        Vector3 leftRayDirection = leftRayRotation * forward;
        Vector3 rightRayDirection = rightRayRotation * forward;

        Gizmos.DrawRay(pos, leftRayDirection * _visionRange);
        Gizmos.DrawRay(pos, rightRayDirection * _visionRange);
    }
}

//protected override void Start()
//{
//    GameManager.NPCTurn += OnEnemyTurn;
//    base.Start();
//    _pathFinding = new PathFinding();
//}

//protected override void OnDisable()
//{
//    GameManager.NPCTurn -= OnEnemyTurn;
//}

//public override void TakeDamage(float takeDamage)
//{
//    base.TakeDamage(takeDamage);
//}

//public override void Death()
//{
//    PlayerManager.Instance.PlayerCharacter.AddXP(_gainXP);
//    GameManager.OnCharacterDie?.Invoke(this);
//}

//public void SetPatrolPath(List<Vector2Int> path)
//{
//    _patrolPath = path;
//    if (_patrolPath != null && _patrolPath.Count > 0)
//    {
//        _targetPos = _patrolPath[0];
//        _currentPathIndex = 0;
//        _returningToStart = false;
//    }
//}

//protected override void SetData()
//{
//    _enemyData = (BaseEnemySO)_characterData;
//    if (_enemyData == null) return;

//    _steps = _enemyData.Steps;
//    _gainXP = _enemyData.XP;
//    _movementSpeed = _enemyData.MoveSpeed;
//    _visionRange = _enemyData.VisionRange;
//    _attackRange = _enemyData.AttackRange;

//    if (string.IsNullOrEmpty(_id))
//        _id = _enemyData.ID;

//    base.SetData();
//}

//protected void OnEnemyTurn()
//{
//    StartCoroutine(TurnDelay());
//}

//protected override IEnumerator TurnDelay()
//{
//    yield return new WaitForSeconds(_turnDelay);
//    DecideMovement();
//}

//protected virtual void DecideMovement()
//{
//    //if (_root != null)
//    //    _root.Evalute();

//    // 1. If we don't have a path, we need to calculate one to the current targetPos
//    if (_path == null || _path.Count == 0)
//    {

//        if (_currentTile.ComapreTile(_targetPos))
//        {
//            UpdateNextPatrolTarget();
//        }

//        _end = GameManager.Instance.Map.GetTile(_targetPos);
//        _path = _pathFinding.FindPath(_moveableSteps, _currentTile, _end);

//        if (_path == null || _path.Count <= 1)
//        {
//            GameManager.PlayerTurn?.Invoke();
//            return;
//        }

//        _path.RemoveAt(0);
//    }

//    // 2. Identify the next tile in the path
//    _target = _path[0];

//    // 3. Attack Check: Is the Player on the next tile?
//    if (_target.CharacterTile is Player)
//    {
//        Debug.Log($"{_target.CharacterTile} attacked by {_id}");
//        _target.CharacterTile.TakeDamage(0); // Using 0 as per your previous code
//        _path.Clear(); // End movement after attack
//        return;
//    }

//    // 4. Obstacle Check: Is the tile occupied by another enemy or selected?
//    if (_target.TileType == TileType.Occupied || _target.TileType == TileType.Selected)
//    {
//        _path.Clear();
//        DecideMovement(); // Re-evaluate path
//        return;
//    }

//    // 5. Move Execution
//    _target.SetMat(TileType.Selected);
//    MoveTo(_target);
//}

//private void UpdateNextPatrolTarget()
//{
//    if (_patrolPath == null || _patrolPath.Count == 0)
//    {
//        _targetPos = _startPos;
//        return;
//    }

//    if (!_returningToStart)
//    {
//        _currentPathIndex++;

//        // If we've finished all yellow points, head back to the original Red tile
//        if (_currentPathIndex >= _patrolPath.Count)
//        {
//            _targetPos = _startPos;
//            _returningToStart = true;
//        }
//        else
//        {
//            _targetPos = _patrolPath[_currentPathIndex];
//        }
//    }
//    else
//    {
//        // We reached the Red tile, now restart the yellow waypoint loop
//        _returningToStart = false;
//        _currentPathIndex = 0;
//        _targetPos = _patrolPath[0];
//    }
//}

//public override void MoveTo(GridTile tile)
//{
//    _currentTile = tile;
//    _characterPos = new Vector2Int(tile.TilePosition.X, tile.TilePosition.Y);

//    transform.DOMove(_currentTile.transform.position, _movementSpeed).OnComplete(() => OnComplete(tile));
//}

//protected void OnComplete(GridTile tile)
//{
//    _path.Remove(tile);
//    GameManager.PlayerTurn?.Invoke();
//}

//}