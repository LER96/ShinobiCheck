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
    protected int    _alertRadius;
    protected int    _steps;

    protected List<Vector2Int> _patrolPath = new();
    protected int _currentPathIndex = 0;

    [SerializeField] private Player _target;
    private Vector2    _facingDirection    = Vector2.up;
    private Vector2    _postFacing         = Vector2.up;    // where he looks when he has nowhere to go
    private Vector2Int _lastKnownPlayerPos;
    private EnemyAwareness _awareness;
    private int  _roundsSearched;
    private bool _lostSight;                                // until his next turn
    private EnemyBT _bt;
    private System.Action<EmptyEventArgs> _enemyTurnAction;
    private System.Action<EmptyEventArgs> _playerTurnAction;

    public float ViewAngle => _viewAngle;
    public Vector2 FacingDirection => _facingDirection;
    public Transform Eyes => _eyePosition;
    public int VisionRange  => _visionRange;
    public int AttackRange  => _attackRange;
    public string EnemyID  { get => _id; set => _id = value; }
    public int AlertRadius  => _alertRadius;
    public bool IsStrong    => _enemyData && _enemyData.IsStrong;
    public EnemyAwareness Awareness => _awareness;
    public bool IsSearching => _roundsSearched > 0;
    /// <summary>A brother just slipped away from him. He sees nothing, but he can't be surprised either.</summary>
    public bool LostSight   => _lostSight;
    public Vector2Int LastKnownPlayerPos => _lastKnownPlayerPos;
    private static DetectionRulesSO Rules => ServiceLocator.Get<IDetectionService>().Rules;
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
        FaceAlongPatrol();
        RefreshVision();                   // the board is already there, and the first round starts right away
    }

    private void FaceAlongPatrol()
    {
        var map  = ServiceLocator.Get<IMapService>();
        var path = _pathFinding.FindPath(_moveableSteps, map.GetTile(_characterPos), GetNextPatrolPoint());
        if (path == null || path.Count < 2) return;
        _postFacing = path[1].TilePositionInt - _characterPos;
        UpdateFacing(_postFacing);
        transform.rotation = Quaternion.Euler(0, Mathf.Atan2(_postFacing.x, _postFacing.y) * Mathf.Rad2Deg, 0);
    }

    // Scene-independent wiring, shared by the hand-placed and spawned paths.
    private void Wire()
    {
        _bt = GetComponent<EnemyBT>();
        _pathFinding = new PathFinding();
        _awareness   = new EnemyAwareness(Rules);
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
        _alertRadius   = _enemyData.AlertRadius;
        _viewAngle     = _enemyData.VisionAngle;

        if (string.IsNullOrEmpty(_id)) _id = _enemyData.ID;
        base.SetData();
        Dress();
    }

    // Bosses are pawns in another size and colour until they have models of their own.
    private void Dress()
    {
        transform.localScale *= _enemyData.Size;
        if (_enemyData.Colour == Color.white) return;
        var block = new MaterialPropertyBlock();
        block.SetColor("_BaseColor", _enemyData.Colour);
        foreach (MeshRenderer part in GetComponentsInChildren<MeshRenderer>()) part.SetPropertyBlock(block);
    }

    // ─── Detection ────────────────────────────────────────────────────────────

    /// <summary>
    /// Does he currently have eyes on that tile? Asked by position: who stands on which tile is
    /// only brought up to date between moves.
    /// </summary>
    public bool Sees(Vector2Int cell)
    {
        foreach (GridTile tile in _visibleTiles)
            if (tile && tile.TilePositionInt == cell) return true;
        return false;
    }

    public bool Sees(Player brother) => brother && Sees(brother.CharacterPosition);

    /// <summary>His meter for this brother is now this full. DetectionService decides by how much.</summary>
    public void Notice(Player brother, int meter, bool seen)
    {
        bool wasChasing = _awareness.State == EnemyState.Combat;
        _awareness.Set(brother.Brother, meter, seen);
        if (!wasChasing && _awareness.State == EnemyState.Combat) EventBus.Trigger(BROTHER_CAUGHT, brother);

        // The brother he is surest about is the one he goes after.
        if (_awareness.Of(brother.Brother) >= _awareness.Highest)
        {
            _lastKnownPlayerPos = brother.CharacterPosition;
            _roundsSearched     = 0;
        }
        _bt.SetState(_awareness.State);
    }

    /// <summary>End of his turn: whatever he did not see fades.</summary>
    public void EndRound()
    {
        _awareness.EndRound();
        if (_awareness.State == EnemyState.Patrol) _roundsSearched = 0;
        _bt.SetState(_awareness.State);
    }

    /// <summary>The brother got away from a fight. He searches from here, and sees nothing until his next turn.</summary>
    public void LoseSightOf(Player brother)
    {
        Notice(brother, DetectionRulesSO.Caught - Rules.LossPerRound, false);
        FaceCell(brother.CharacterPosition);
        _lostSight = true;
        _visibleTiles.Clear();
    }

    /// <summary>The brother he is about to attack: caught, in his sight and within reach.</summary>
    public bool FindTarget()
    {
        _target = null;
        var map = ServiceLocator.Get<IMapService>();
        foreach (Player brother in ServiceLocator.Get<IPartyService>().Brothers)
        {
            if (_awareness.Of(brother.Brother) < DetectionRulesSO.Caught || !Sees(brother)) continue;
            if (map.GetDistance(_characterPos, brother.CharacterPosition) > _attackRange) continue;
            _target = brother;
            return true;
        }
        return false;
    }

    /// <summary>One round of looking around the place where he last saw something.</summary>
    public void Search()
    {
        // If something is in the way he looks at the spot first. After that, to either side.
        if (_roundsSearched == 0 && _characterPos != _lastKnownPlayerPos) FaceCell(_lastKnownPlayerPos);
        else Face(OpenSide());
        _roundsSearched++;
    }

    // Right, left or behind: the first that isn't a wall. Turning right each time covers both sides.
    private Vector2 OpenSide()
    {
        var map = ServiceLocator.Get<IMapService>();
        Vector2 right = new(_facingDirection.y, -_facingDirection.x);
        foreach (Vector2 side in new[] { right, -_facingDirection, -right })
        {
            GridTile tile = map.GetTile(_characterPos + Vector2Int.RoundToInt(side));
            if (tile && tile.TileType != TileType.Block) return side;
        }
        return -_facingDirection;
    }

    public void UpdateFacing(Vector2 dir)
    {
        if (dir != Vector2.zero) _facingDirection = dir;
    }

    private void FaceCell(Vector2Int cell) => Face(cell - _characterPos);
    public  void FacePost()                => Face(_postFacing);

    // The direction he looks in changes at once; the body turns to follow it.
    private void Face(Vector2 dir)
    {
        if (dir == Vector2.zero) return;
        UpdateFacing(dir);
        float angle = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
        transform.DORotateQuaternion(Quaternion.Euler(0, angle, 0), 0.3f);
        if (_characterBody) _characterBody.transform.DOLocalRotateQuaternion(Quaternion.identity, 0.3f);   // a fight turns only the body
    }

    /// <summary>
    /// Recompute the tiles this enemy can see. Owned by the enemy, not by a
    /// player skill: perception has to work whether or not you ever unlock the
    /// skill that draws the cone on screen.
    ///
    /// Once per phase is enough for a turn-based board: the cone is fixed for
    /// the turn, and every step a brother takes is checked against it.
    /// </summary>
    public void RefreshVision()
    {
        _visibleTiles.Clear();
        if (!ServiceLocator.TryGet<IMapService>(out var map)) return;
        if (_visionRange <= 0 || _lostSight) return;

        // Everything here is in tiles, not world units, and measured from the grid
        // cell: the transform can still be mid-tween when this runs.
        bool IsWall(Vector2Int cell)
        {
            GridTile t = map.GetTile(cell);
            return !t || t.TileType == TileType.Block;
        }

        for (int x = -_visionRange; x <= _visionRange; x++)
        for (int y = -_visionRange; y <= _visionRange; y++)
        {
            Vector2Int cell = _characterPos + new Vector2Int(x, y);
            if (IsWall(cell)) continue;
            if (!GridSight.InCone(_characterPos, _facingDirection, cell, _visionRange, _viewAngle)) continue;
            if (!GridSight.HasLineOfSight(_characterPos, cell, IsWall)) continue;

            _visibleTiles.Add(map.GetTile(cell));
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

        _lostSight = false;
        if (_bt.CurrentState == EnemyState.Combat) FaceCell(_lastKnownPlayerPos);     // you ran behind him: he turns
        RefreshVision();               // decide what it can see before it decides what to do
        _bt.ExecuteTurn();

        // Plenty of BT branches end a turn without moving or attacking — waiting
        // at a last-known position, a patrol with nowhere to go, a selector whose
        // children all failed. Those would otherwise never report and the enemy
        // phase would never close.
        if (!_awaitingAsyncAction) FinishTurn();
    }

    // He looks once more from where he ended up, and the phase hears he is done.
    private void FinishTurn()
    {
        if (_turnReported) return;
        RefreshVision();
        ServiceLocator.Get<IDetectionService>().LookAround(this);
        ReportTurnDone();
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
        ServiceLocator.Get<IMissionService>().AddKill(ServiceLocator.Get<IPartyService>().Active, _gainXP);

        // base.Death() raises CHARACTER_DIE and deactivates the GameObject.
        // The deactivation used to be a side effect of GameManager's roster
        // removal; when that moved to CharacterRegistry it was dropped, and a
        // corpse that stays active keeps its slot in combat and keeps swinging.
        base.Death();
        _visibleTiles.Clear();
    }

    // ─── Movement (exploration turns) ───────────────────────────────────────────
    // Used by the patrol/suspicion/combat behaviour tree during GAME_ENEMY_TURN.
    // Reports completion to TurnService when finished, because it IS an exploration turn.

    /// <returns>False when he is already there or can't get closer.</returns>
    public bool MoveTowards(Vector2Int targetPos)
    {
        TileReservations.ReleaseFor(this);            // drop any stale claim from an interrupted move

        var map = ServiceLocator.Get<IMapService>();
        GridTile target = map.GetTile(targetPos);
        _path = _pathFinding.FindPathNear(_moveableSteps, _currentTile, target, _attackRange) ?? new List<GridTile>();   // null = no way there

        if (_path.Count <= 1) return false;

        _path.RemoveAt(0);                            // remove the current tile

        GridTile step = ChooseStep(_path[0], target, map);
        if (step == null) return false;               // preferred + alternatives all taken → wait this turn

        _nextStep = step;
        TileReservations.TryReserve(step, this);      // claim it so other enemies this turn avoid it
        RotateTowards();
        _awaitingAsyncAction = true;                  // the tween will report when it lands
        StartCoroutine(Delay(step));
        return true;
    }

    /// <summary>
    /// Where he goes from here if nothing changes, starting with his next step. Empty when he stays put.
    /// Another enemy taking the same tile can still change it.
    /// </summary>
    public List<GridTile> PlanRoute()
    {
        var route = new List<GridTile>();
        if (_bt.CurrentState == EnemyState.Suspicion && IsSearching) return route;

        var map = ServiceLocator.Get<IMapService>();
        GridTile goal = map.GetTile(_lastKnownPlayerPos);
        if (_bt.CurrentState == EnemyState.Patrol)
        {
            goal = GetNextPatrolPoint();
            if (goal == _currentTile) goal = map.GetTile(_patrolPath[(_currentPathIndex + 1) % _patrolPath.Count]);
        }

        route = _pathFinding.FindPathNear(_moveableSteps, _currentTile, goal, _attackRange) ?? route;
        if (route.Count > 0) route.RemoveAt(0);                    // the tile he is on
        if (route.Count == 0) return route;

        GridTile step = ChooseStep(route[0], goal, map);
        if (step == route[0]) return route;
        route.Clear();                                             // someone is in the way: he steps round, or waits
        if (step) route.Add(step);
        return route;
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

    // ─── Movement (combat reinforcement) ────────────────────────────────────────
    // Steps ONE tile toward a target and reports back via onComplete.
    // Does NOT report to TurnService — combat owns its own turn loop.

    public void ApproachInCombat(Vector2Int targetPos, System.Action onComplete)
    {
        TileReservations.ReleaseFor(this);

        var map = ServiceLocator.Get<IMapService>();
        GridTile target = map.GetTile(targetPos);
        _path = _pathFinding.FindPathNear(_moveableSteps, _currentTile, target, _attackRange, true)     // round those already fighting
             ?? _pathFinding.FindPathNear(_moveableSteps, _currentTile, target, _attackRange)         // no gap yet: wait close by
             ?? new List<GridTile>();

        if (_path.Count <= 1)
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

    /// <returns>Tiles he still has to walk before he can attack that cell, or -1 when there is no free way.</returns>
    public int StepsUntilInReach(Vector2Int cell)
    {
        var map  = ServiceLocator.Get<IMapService>();
        var path = _pathFinding.FindPathNear(_moveableSteps, map.GetTile(_characterPos), map.GetTile(cell), _attackRange, true);
        return path?.FindIndex(t => map.GetDistance(t.TilePositionInt, cell) <= _attackRange) ?? -1;
    }

    private IEnumerator CombatStepRoutine(GridTile target, System.Action onComplete)
    {
        yield return new WaitForSeconds(_turnDelay);

        // The board is not redrawn during a fight, so he keeps the tiles right himself.
        _currentTile.CharacterTile = null;
        _currentTile.SetMat(TileType.Inactive);
        target.CharacterTile = this;
        target.SetMat(TileType.Occupied);

        _currentTile  = target;
        _characterPos = new Vector2Int(target.TilePosition.X, target.TilePosition.Y);

        bool moved = false;
        MoveBody(target)
            .OnComplete(() =>
            {
                TileReservations.Release(target);
                _path.Remove(target);
                moved = true;
            });

        yield return new WaitUntil(() => moved);
        RefreshVision();
        onComplete?.Invoke();              // hand control back to CombatManager — NO turn event
    }

    protected override void RotateTowards() => FaceCell(_nextStep.TilePositionInt);

    public override void MoveTo(GridTile tile)
    {
        _currentTile  = tile;
        _characterPos = tile.TilePositionInt;
        MoveBody(tile).OnComplete(() => OnMoveComplete(tile));
    }

    // Slides one tile, and leaps a longer step such as a knight's, over whatever is between.
    private Tween MoveBody(GridTile tile)
    {
        Vector3 to = tile.transform.position;
        bool leaps = Vector3.Distance(transform.position, to) > tile.transform.localScale.x * 1.6f;
        return leaps ? transform.DOJump(to, 2f, 1, _movementSpeed * 1.5f) : transform.DOMove(to, _movementSpeed);
    }

    private void OnMoveComplete(GridTile tile)
    {
        TileReservations.Release(tile);   // claim fulfilled — let it go
        _path.Remove(tile);

        // A chase ends in a fight as soon as he gets within reach.
        RefreshVision();
        if (_bt.CurrentState == EnemyState.Combat && FindTarget()) PerformAttack();
        FinishTurn();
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
        _currentPathIndex = 0;
    }
    #endregion

    private void OnDrawGizmosSelected()
    {
        Vector3 pos     = transform.position;
        Vector3 forward = new Vector3(_facingDirection.x, 0, _facingDirection.y);
        float   length  = _visionRange * (_currentTile ? _currentTile.transform.localScale.x : 1f);   // tiles to world
        Gizmos.color = Color.red;
        Gizmos.DrawRay(pos, forward * length);
        Gizmos.color = Color.yellow;
        Gizmos.DrawRay(pos, Quaternion.AngleAxis(-_viewAngle / 2, Vector3.up) * forward * length);
        Gizmos.DrawRay(pos, Quaternion.AngleAxis( _viewAngle / 2, Vector3.up) * forward * length);
        if (_target) Gizmos.DrawLine(_eyePosition.position, _target.Center.position);
    }
}