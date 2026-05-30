using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static Constants;
using Unity.VisualScripting;

public class BaseEnemy : Character
{
    [SerializeField] private Transform _eyePosition;
    [SerializeField] private float _viewAngle = 90f;

    protected BaseEnemySO _enemyData;
    protected PathFinding _pathFinding;
    protected List<GridTile> _path        = new();
    [SerializeField] protected List<GridTile> _visibleTiles = new();
    protected GridTile _nextStep;

    protected string _id;
    protected int    _gainXP;
    protected float  _movementSpeed;
    protected int    _visionRange;
    protected int    _attackRange;
    protected int    _steps;

    protected List<Vector2Int> _patrolPath = new();
    protected int _currentPathIndex = 0;

    [SerializeField] private Player _target;
    private Vector2    _facingDirection    = Vector2.up;
    private Vector2Int _targetPos;
    private Vector2Int _lastKnownPlayerPos;
    private EnemyBT _bt;
    private System.Action<EmptyEventArgs> _enemyTurnAction;

    public float ViewAngle => _viewAngle;
    public Vector2 FacingDirection => _facingDirection;
    public Transform Eyes => _eyePosition;
    public int VisionRange  => _visionRange;
    public int AttackRange  => _attackRange;
    public string EnemyID  { get => _id; set => _id = value; }
    public Vector2Int TargetPosition { get => _targetPos; set => _targetPos = value; }
    public Vector2Int LastKnownPlayerPos => _lastKnownPlayerPos;
    public List<GridTile> Path=> _path;
    public List<GridTile> VisibleTiles   { get => _visibleTiles; set => _visibleTiles = value; }
    public GridTile NextTile => _nextStep;
    public EnemyBT BT=> _bt;
    public Player Target=> _target;

    protected override void Start()
    {
        base.Start();
        _bt= GetComponent<EnemyBT>();
        _pathFinding = new PathFinding();
        _enemyTurnAction = _ => StartEnemyAI();
        EventBus.Register(GAME_ENEMY_TURN, _enemyTurnAction);
    }
    
    protected override void OnDisable()
    {
        if (_enemyTurnAction != null)
        {
            EventBus.Unregister(GAME_ENEMY_TURN, _enemyTurnAction);
        }
    }

    private void Update() => CheckSight();

    protected override void SetData()
    {
        _enemyData = (BaseEnemySO)_characterData;
        if (!_enemyData) return;

        _steps         = _enemyData.Steps;
        _gainXP        = _enemyData.XP;
        _movementSpeed = _enemyData.MoveSpeed;
        _visionRange   = _enemyData.VisionRange;
        _attackRange   = _enemyData.AttackRange;
        _viewAngle     = _enemyData.VisionAngle;

        if (string.IsNullOrEmpty(_id)) _id = _enemyData.ID;
        base.SetData();
    }

    // ─── Sight ────────────────────────────────────────────────────────────────

    public void CheckSight()
    {
        if (!_bt) return;
        var player = ServiceLocator.Get<IPlayerService>().PlayerCharacter;
        if (!player) return;

        if (IsPlayerVisible(player))
        {
            _lastKnownPlayerPos = player.CharacterPosition;
            _targetPos          = player.CharacterPosition;
            if (_bt.CurrentState != EnemyState.Combat)
            {
                _bt.SetState(EnemyState.Combat);
                AlertNearbyEnemies();
            }
        }
        else
        {
            _target = null;
            if (_bt.CurrentState == EnemyState.Combat)
                _bt.SetState(EnemyState.Suspicion);
        }
    }

    private bool IsPlayerVisible(Player player)
    {
        if (_visibleTiles.Count == 0) return false;
        foreach (var tile in _visibleTiles)
        {
            if (tile.CharacterTile == player)
            {
                _target = player;
                return true;
            }
        }
        _target = null;
        return false;
    }

    private bool HasLineOfSight(Vector3 start, Vector3 end, Player target)
    {
        Vector3 dir = end - start;
        if (Physics.Raycast(start, dir.normalized, out RaycastHit hit, _visionRange))
            if (hit.collider.gameObject == target.gameObject) { _target = target; return true; }
        _target = null;
        return false;
    }

    private void AlertNearbyEnemies()
    {
        foreach (var c in ServiceLocator.Get<IGameStateService>().Characters)
            if (c is BaseEnemy other && other != this)
                other.ReceiveAlert(_lastKnownPlayerPos);
    }

    public void ReceiveAlert(Vector2Int knownPos)
    {
        if (_bt.CurrentState == EnemyState.Combat) return;
        _lastKnownPlayerPos = knownPos;
        _targetPos          = knownPos;
        _bt.SetState(EnemyState.Suspicion);
    }

    public void UpdateFacing(Vector2 dir)
    {
        if (dir != Vector2.zero) _facingDirection = dir;
    }
    

    private void StartEnemyAI()
    {
        if (!gameObject.activeInHierarchy) return;
        _bt?.ExecuteTurn();
    }

    public void PerformAttack()
    {
        Debug.Log($"[Combat Trigger] {gameObject.name} ambushed the player!");
        ServiceLocator.Get<ICombatService>().StartCombat(this, ServiceLocator.Get<IPlayerService>().PlayerCharacter);
    }

    public override void ApplyDamage(Character character)
    {
        character.TakeDamage(_damage);
        EventBus.Trigger(GAME_PLAYER_TURN);
    }

    public override void TakeDamage(float damage) => base.TakeDamage(damage);

    public override void Death()
    {
        ServiceLocator.Get<IPlayerService>().PlayerCharacter.AddXP(_gainXP);
        EventBus.Trigger(CHARACTER_DIE, (Character)this);
        EventBus.Trigger(GAME_PLAYER_TURN);
    }
    
    public void MoveTowards(Vector2Int targetPos)
    {

        _path.Clear();
        GridTile target = ServiceLocator.Get<IMapService>().GetTile(targetPos);
        _path = _pathFinding.FindPath(_moveableSteps, _currentTile, target);

        if (_path != null && _path.Count > 1)
        {
            _path.RemoveAt(0);
            _nextStep = _path[0];
            RotateTowards();
            if (!_nextStep.CharacterTile)
                StartCoroutine(Delay(_nextStep));
        }
        else
        {
            EventBus.Trigger(GAME_PLAYER_TURN);
        }
    }

    protected override void RotateTowards()
    {
        Vector3 dir   = _nextStep.transform.position - transform.position;
        float   angle = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        transform.DORotateQuaternion(Quaternion.Euler(0, angle, 0), 0.3f)
            .OnUpdate(() => UpdateFacing(new Vector2(transform.forward.x, transform.forward.z)));
    }

    public override void MoveTo(GridTile tile)
    {
        _currentTile  = tile;
        _characterPos = new Vector2Int(tile.TilePosition.X, tile.TilePosition.Y);
        transform.DOMove(_currentTile.transform.position, _movementSpeed)
            .OnComplete(() => OnMoveComplete(tile));
    }

    private void OnMoveComplete(GridTile tile)
    {
        _path.Remove(tile);
        EventBus.Trigger(GAME_PLAYER_TURN);
    }

    private IEnumerator Delay(GridTile target)
    {
        yield return new WaitForSeconds(_turnDelay);
        MoveTo(target);
    }

    #region Patrol
    
    public GridTile GetNextPatrolPoint()
    {
        if (_patrolPath.Count == 0) return null;
        return ServiceLocator.Get<IMapService>().GetTile(_patrolPath[_currentPathIndex]);
    }

    public void AdvancePatrol()
    {
        _currentPathIndex = (_currentPathIndex + 1) % _patrolPath.Count;
    }

    public void SetPatrolPath(List<Vector2Int> path)
    {
        _patrolPath = path;
        _patrolPath.Add(_startPos);
        if (_patrolPath.Count > 0)
        {
            _targetPos        = _patrolPath[0];
            _currentPathIndex = 0;
        }
    }
    #endregion

    private void OnDrawGizmosSelected()
    {
        Vector3 pos     = transform.position;
        Vector3 forward = new Vector3(_facingDirection.x, 0, _facingDirection.y);
        Gizmos.color = Color.red;
        Gizmos.DrawRay(pos, forward * _visionRange);
        Gizmos.color = Color.yellow;
        Gizmos.DrawRay(pos, Quaternion.AngleAxis(-_viewAngle / 2, Vector3.up) * forward * _visionRange);
        Gizmos.DrawRay(pos, Quaternion.AngleAxis( _viewAngle / 2, Vector3.up) * forward * _visionRange);
        if (_target) Gizmos.DrawLine(_eyePosition.position, _target.Center.position);
    }
}