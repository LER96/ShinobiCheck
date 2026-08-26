using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static Constants;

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
    private System.Action<EmptyEventArgs> _playerTurnAction;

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
        if (_initialized) return;          // spawned by LevelLoader; Wire() already ran
        Wire();
        base.Start();
    }

    /// <summary>
    /// Spawn-time entry point. The level's sheet id and patrol path arrive here
    /// instead of being back-filled by the grid reader, so an enemy is never
    /// half-configured and its archetype is decided by the level, not by
    /// whatever order the scene hierarchy happened to be in.
    /// </summary>
    public void Initialize(BaseEnemySO archetype, Vector2Int startCell,
                           string sheetId, List<Vector2Int> patrolPath)
    {
        Wire();
        _id = sheetId;                     // set before SetData so it is not overwritten by the archetype id
        base.Initialize(archetype, startCell);

        // SetPatrolPath appends _startPos, so it must run after SetStart and
        // take a copy — the level asset's list must not be mutated.
        SetPatrolPath(patrolPath != null ? new List<Vector2Int>(patrolPath) : new List<Vector2Int>());
    }

    // Scene-independent wiring, shared by the hand-placed and spawned paths.
    private void Wire()
    {
        _bt = GetComponent<EnemyBT>();
        _pathFinding = new PathFinding();
        _enemyTurnAction = _ => StartEnemyAI();
        EventBus.Register(GAME_ENEMY_TURN, _enemyTurnAction);

        // Refresh once the enemies have finished moving, so the cone the player
        // is judged against is where this enemy actually ended up.
        _playerTurnAction = _ => RefreshVision();
        EventBus.Register(GAME_PLAYER_TURN, _playerTurnAction);
    }

    protected override void OnDisable()
    {
        if (_enemyTurnAction != null)
            EventBus.Unregister(GAME_ENEMY_TURN, _enemyTurnAction);
        if (_playerTurnAction != null)
            EventBus.Unregister(GAME_PLAYER_TURN, _playerTurnAction);
    }

    private void Update() => CheckSight();

    protected override void SetData()
    {
        _enemyData = _characterData as BaseEnemySO;
        if (!_enemyData)
        {
            // Bailing here skips base.SetData(), so HP, energy and damage keep
            // whatever is serialized on the prefab instead of coming from the SO.
            Debug.LogError($"[Init] {name} has no BaseEnemySO assigned " +
                           $"(_characterData='{(_characterData ? _characterData.name : "null")}'). " +
                           "Stats will fall back to the inspector values.");
            return;
        }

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
        if (!ServiceLocator.TryGet<IPartyService>(out var party)) return;

        // Both brothers are on the board, so both can be spotted. Checking only
        // the controlled one would let you park the other in a guard's face.
        Player seen = null;
        foreach (Player brother in party.Brothers)
        {
            if (!brother || !brother.gameObject.activeInHierarchy) continue;
            if (!IsPlayerVisible(brother)) continue;
            seen = brother;
            break;
        }

        if (seen)
        {
            _target             = seen;    // was never assigned before — only nulled
            _lastKnownPlayerPos = seen.CharacterPosition;
            _targetPos          = seen.CharacterPosition;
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

    /// <summary>
    /// Does this enemy currently have eyes on that brother?
    ///
    /// Deliberately does not delegate to IsPlayerVisible: that one assigns
    /// _target as a side effect, and this is asked during the PLAYER's turn,
    /// where it would clobber the enemy's own targeting.
    /// </summary>
    public bool Sees(Player brother)
    {
        if (!brother || _visibleTiles.Count == 0) return false;
        foreach (GridTile tile in _visibleTiles)
            if (tile && tile.CharacterTile == brother) return true;
        return false;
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
        foreach (var c in ServiceLocator.Get<ICharacterService>().All)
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

    /// <summary>
    /// Recompute the tiles this enemy can see. Owned by the enemy, not by a
    /// player skill: perception has to work whether or not you ever unlock the
    /// skill that draws the cone on screen.
    ///
    /// Once per phase is enough for a turn-based board — the cone is fixed for
    /// the turn, so walking into it is still caught the instant you step in,
    /// because the check reads which character is standing on each tile.
    /// </summary>
    public void RefreshVision()
    {
        _visibleTiles.Clear();
        if (!ServiceLocator.TryGet<IMapService>(out var map)) return;
        if (_visionRange <= 0) return;

        Vector3 forward   = new Vector3(_facingDirection.x, 0f, _facingDirection.y);
        if (forward.sqrMagnitude < 0.0001f) return;
        forward.Normalize();
        float   halfAngle = _viewAngle / 2f;

        // Measure from the tile, not the transform: SetBoard() and this both hang
        // off GAME_PLAYER_TURN and handler order across GameObjects is undefined,
        // so on the opening turn the transform may not be on its tile yet.
        Vector3 eye = _currentTile ? _currentTile.transform.position : transform.position;

        for (int x = -_visionRange; x <= _visionRange; x++)
        for (int y = -_visionRange; y <= _visionRange; y++)
        {
            if (x == 0 && y == 0) continue;

            GridTile tile = map.GetTile(_characterPos + new Vector2Int(x, y));
            if (!tile || tile.TileType == TileType.Block) continue;

            Vector3 toTile = tile.transform.position - eye;
            float   dist   = toTile.magnitude;
            if (dist <= 0f || dist > _visionRange) continue;
            if (Vector3.Angle(forward, toTile.normalized) > halfAngle) continue;

            _visibleTiles.Add(tile);
        }
    }


    // True once something asynchronous (a move tween) has taken responsibility
    // for ending this enemy's turn. False means the BT tick finished everything
    // synchronously and the turn is already over.
    private bool _awaitingAsyncAction;
    private bool _turnReported;

    private void StartEnemyAI()
    {
        // Reset before anything can return early — a stale _turnReported from the
        // previous round would silently swallow this round's hand-off.
        _turnReported        = false;
        _awaitingAsyncAction = false;

        if (!gameObject.activeInHierarchy)
        {
            ReportTurnDone();          // not on the board, but still owed the phase an answer
            return;
        }

        RefreshVision();               // decide what it can see before it decides what to do
        _bt?.ExecuteTurn();

        // Plenty of BT branches end a turn without moving or attacking — waiting
        // at a last-known position, a patrol with nowhere to go, a selector whose
        // children all failed. Those would otherwise never report and the enemy
        // phase would never close.
        if (!_awaitingAsyncAction) ReportTurnDone();
    }

    // Idempotent: the phase only needs to hear from each enemy once.
    private void ReportTurnDone()
    {
        if (_turnReported) return;
        _turnReported        = true;
        _awaitingAsyncAction = false;
        ServiceLocator.Get<ITurnService>()?.ReportEnemyDone(this);
    }

    public void PerformAttack()
    {
        var combat = ServiceLocator.Get<ICombatService>();
        if (combat.InCombat)
        {
            // Combat already running — join the roster instead of trying to restart it.
            combat.JoinCombat(this);
            return;
        }
        // The fight belongs to the brother this enemy actually caught, and
        // control snaps to him — not to whoever you happened to be driving.
        var party  = ServiceLocator.Get<IPartyService>();
        Player caught = _target ? _target : party?.Nearest(_characterPos);
        if (!caught) return;

        Debug.Log($"[Combat Trigger] {gameObject.name} ambushed {caught.name}!");
        party?.ForceActive(caught);
        combat.StartCombat(this, caught);
    }

    public override void ApplyDamage(Character character)
    {
        character.TakeDamage(_damage);
        ReportTurnDone();
    }

    public override void TakeDamage(float damage) => base.TakeDamage(damage);

    public override void Death()
    {
        TileReservations.ReleaseFor(this);   // free any tile this enemy had claimed
        // TODO(step 3): XP is shared party progression — this belongs on PartySO,
        // not on whichever brother happened to be active.
        ServiceLocator.Get<IPartyService>()?.Active?.AddXP(_gainXP);

        // base.Death() raises CHARACTER_DIE and deactivates the GameObject.
        // The deactivation used to be a side effect of GameManager's roster
        // removal; when that moved to CharacterRegistry it was dropped, and a
        // corpse that stays active keeps its slot in combat and keeps swinging.
        base.Death();
    }

    // ─── Movement (exploration turns) ───────────────────────────────────────────
    // Used by the patrol/suspicion/combat behaviour tree during GAME_ENEMY_TURN.
    // Reports completion to TurnService when finished, because it IS an exploration turn.

    public void MoveTowards(Vector2Int targetPos)
    {
        TileReservations.ReleaseFor(this);            // drop any stale claim from an interrupted move

        _path.Clear();
        var map = ServiceLocator.Get<IMapService>();
        GridTile target = map.GetTile(targetPos);
        _path = _pathFinding.FindPath(_moveableSteps, _currentTile, target);

        if (_path == null || _path.Count <= 1)
        {
            EndTurnWithoutMoving();
            return;
        }

        _path.RemoveAt(0);                            // remove the current tile

        GridTile step = ChooseStep(_path[0], target, map);
        if (step == null)                             // preferred + alternatives all taken → wait this turn
        {
            EndTurnWithoutMoving();
            return;
        }

        _nextStep = step;
        TileReservations.TryReserve(step, this);      // claim it so other enemies this turn avoid it
        RotateTowards();
        _awaitingAsyncAction = true;                  // the tween will report when it lands
        StartCoroutine(Delay(step));
    }

    // Decides which tile to step onto, resolving same-tile conflicts between enemies.
    private GridTile ChooseStep(GridTile preferred, GridTile target, IMapService map)
    {
        if (IsStepFree(preferred)) return preferred;

        // Preferred tile is taken — pick the best free neighbour that still gets us closer.
        GridTile best = null;
        int bestDist = int.MaxValue;
        foreach (var offset in _moveableSteps)
        {
            GridTile candidate = map.GetTile(_currentTile.TilePositionInt + offset);
            if (!IsStepFree(candidate)) continue;

            int d = map.GetDistance(candidate.TilePositionInt, target.TilePositionInt);
            if (d < bestDist) { bestDist = d; best = candidate; }
        }

        int stayDist = map.GetDistance(_currentTile.TilePositionInt, target.TilePositionInt);
        // Only detour if it gets STRICTLY closer; otherwise wait (no shuffling between equal-distance tiles).
        return (best != null && bestDist < stayDist) ? best : null;   // null → stay put
    }

    private bool IsStepFree(GridTile tile)
    {
        if (tile == null || !tile.Walkable || tile.TileType == TileType.Block) return false;
        if (tile.CharacterTile != null && tile.CharacterTile != this) return false; // someone standing there
        if (TileReservations.IsReserved(tile, this)) return false;                  // claimed by another enemy this turn
        return true;
    }

    // Same hand-off the original code used when no path was available.
    private void EndTurnWithoutMoving() => ReportTurnDone();

    // ─── Movement (combat reinforcement) ────────────────────────────────────────
    // Steps ONE tile toward a target and reports back via onComplete.
    // Does NOT report to TurnService — combat owns its own turn loop.

    public void ApproachInCombat(Vector2Int targetPos, System.Action onComplete)
    {
        TileReservations.ReleaseFor(this);

        _path.Clear();
        var map = ServiceLocator.Get<IMapService>();
        GridTile target = map.GetTile(targetPos);
        _path = _pathFinding.FindPath(_moveableSteps, _currentTile, target);

        if (_path == null || _path.Count <= 1)
        {
            onComplete?.Invoke();          // nowhere to go — report done
            return;
        }

        _path.RemoveAt(0);

        GridTile step = ChooseStep(_path[0], target, map);
        if (step == null)
        {
            onComplete?.Invoke();          // blocked this round — report done
            return;
        }

        _nextStep = step;
        TileReservations.TryReserve(step, this);
        RotateTowards();
        StartCoroutine(CombatStepRoutine(step, onComplete));
    }

    private IEnumerator CombatStepRoutine(GridTile target, System.Action onComplete)
    {
        yield return new WaitForSeconds(_turnDelay);

        _currentTile  = target;
        _characterPos = new Vector2Int(target.TilePosition.X, target.TilePosition.Y);

        bool moved = false;
        transform.DOMove(target.transform.position, _movementSpeed)
            .OnComplete(() =>
            {
                TileReservations.Release(target);
                _path.Remove(target);
                moved = true;
            });

        yield return new WaitUntil(() => moved);
        onComplete?.Invoke();              // hand control back to CombatManager — NO turn event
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
        // Set facing from the step itself. The rotation tween takes 0.3s and can
        // still be running when the phase flips, so the visual is not a reliable
        // source for where this enemy is looking.
        Vector2Int destination = new Vector2Int(tile.TilePosition.X, tile.TilePosition.Y);
        Vector2Int delta       = destination - _characterPos;
        if (delta != Vector2Int.zero) UpdateFacing(new Vector2(delta.x, delta.y));

        _currentTile  = tile;
        _characterPos = destination;
        transform.DOMove(_currentTile.transform.position, _movementSpeed)
            .OnComplete(() => OnMoveComplete(tile));
    }

    private void OnMoveComplete(GridTile tile)
    {
        TileReservations.Release(tile);   // claim fulfilled — let it go
        _path.Remove(tile);
        ReportTurnDone();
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