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
        // Turns are now driven per-enemy by CombatManager (see TakeTurn), not the shared NPCTurn event.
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

        if (string.IsNullOrEmpty(_id))
            _id = _enemyData.ID;

        base.SetData();
    }

    /// <summary>Called by CombatManager when this enemy's initiative slot comes up.</summary>
    public void TakeTurn()
    {
        // A blinded enemy can't find its target this turn - it just fumbles and passes.
        if (HasStatus(EnumHandler.StatusType.Blind))
        {
            CombatManager.Instance.EndTurn();
            return;
        }

        if (_bt != null)
        {
            // If no branch acted (Failure), the enemy did nothing - end its turn so combat doesn't stall.
            EnumHandler.BehaviourState result = _bt.ExecuteTurn();
            if (result == EnumHandler.BehaviourState.Failure)
                CombatManager.Instance.EndTurn();
        }
        else
        {
            CombatManager.Instance.EndTurn();
        }
    }

    protected override void OnDisable()
    {
        base.OnDisable();
    }

    // --- Actions called by the Behavior Tree Nodes ---

    public void MoveTowards(Vector2Int targetPos)
    {
        _path.Clear();
        GridTile target = GameManager.Instance.Map.GetTile(targetPos);
        _path = _pathFinding.FindPath(_moveableSteps, _currentTile, target);

        if (_path != null && _path.Count > 0)
        {
            // Path[0] is current tile, Path[1] is the next step
            _path.RemoveAt(0);
            GridTile nextStep = _path[0];

            StartCoroutine(Delay(nextStep));
            // 2. Perform the actual movement (using your existing MoveTo logic)
            //MoveTo(nextStep);
        }
        else
        {
            // If no path is found or we are already there, end turn
            CombatManager.Instance.EndTurn();
        }
    }

    public void PerformAttack()
    {
        Debug.Log($"{gameObject.name} attacks the player!");
        // Play animation, deal damage to PlayerManager.Instance.PlayerCharacter
        Player target = PlayerManager.Instance.PlayerCharacter;
        if (target != null)
            target.TakeDamage(_damage);

        CombatManager.Instance.EndTurn();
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
        CombatManager.Instance.EndTurn();
    }

    public void SetPatrolPath(List<Vector2Int> path)
    {
        _patrolPath = path;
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
        // CombatManager removes this enemy from the turn order via OnCharacterDie.
        // No turn change here: an enemy usually dies during the player's turn.
        GameManager.OnCharacterDie?.Invoke(this);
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