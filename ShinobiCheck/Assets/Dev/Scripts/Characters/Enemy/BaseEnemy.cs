using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static EnumHandler;

public class BaseEnemy : Character
{
    [SerializeField] private Transform _eyePosition;
    [SerializeField] private float _viewAngle = 90f;

    protected BaseEnemySO _enemyData;
    protected PathFinding _pathFinding;
    protected List<GridTile> _path = new List<GridTile>();
    [SerializeField] protected List<GridTile> _visibleTiles = new List<GridTile>();
    protected GridTile _nextStep;

    protected string _id;
    protected int _gainXP;
    protected float _movementSpeed;
    protected int _visionRange;
    protected int _attackRange;
    protected int _steps;

    protected List<Vector2Int> _patrolPath = new List<Vector2Int>();
    protected int _currentPathIndex = 0;
    
    [SerializeField] private Player _target;
    private Vector2 _facingDirection = Vector2.up;
    private Vector2Int _targetPos;
    private Vector2Int _lastKnownPlayerPos;
    private EnemyBT _bt;

    public float ViewAngle => _viewAngle;
    public Vector2 FacingDirection => _facingDirection;
    public Transform Eyes => _eyePosition;
    public int VisionRange => _visionRange;
    public int AttackRange => _attackRange;
    public string EnemyID { get => _id; set => _id = value; }
    public Vector2Int TargetPosition { get => _targetPos; set => _targetPos = value; }
    public Vector2Int LastKnownPlayerPos => _lastKnownPlayerPos;
    public List<GridTile> Path => _path;
    public List<GridTile> VisibleTiles { get =>_visibleTiles; set => _visibleTiles = value; }

    public GridTile NextTile => _nextStep;
    public EnemyBT BT => _bt;
    public Player Target => _target;

    protected override void Start()
    {
        base.Start();
        _bt = GetComponent<EnemyBT>();
        _pathFinding = new PathFinding();
        GameManager.NPCTurn += StartEnemyAI;
    }

    private void Update()
    {
        CheckSight();
    }

    protected override void OnDisable()
    {
        GameManager.NPCTurn -= StartEnemyAI;
    }

    protected override void SetData()
    {
        _enemyData = (BaseEnemySO)_characterData;
        if (!_enemyData) return;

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
    
    public void CheckSight()
    {
        if (!_bt) return;

        Player player = PlayerManager.Instance.PlayerCharacter;
        if (!player) return;

        if (IsPlayerVisible(player))
        {
            _lastKnownPlayerPos = player.CharacterPosition;
            _targetPos = player.CharacterPosition;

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
        if(_visibleTiles.Count == 0) return false;
        for (int i = 0; i < _visibleTiles.Count; i++)
        {
            GridTile tile = _visibleTiles[i];
            if (tile.CharacterTile)
            {
                if (tile.CharacterTile == player)
                {
                    _target = player;
                    return true;
                }
            }
        }

        if (_target)
            _target = null;
        return false;
        /*float distance = Vector3.Distance(player.Center.position , transform.position);
        if (distance > _visionRange) return false;
        
        Vector3 dir= (player.Center.position - _eyePosition.position).normalized;
        float angle = Vector3.Angle(_eyePosition.forward, dir);
        if (angle > _viewAngle / 2f) return false; 

        return HasLineOfSight(_eyePosition.position, player.Center.position, player);*/
    }

    private bool HasLineOfSight(Vector3 start, Vector3 end, Player target)
    {
        Vector3 dir = end - start;
        if (Physics.Raycast(start, dir.normalized, out RaycastHit hit, _visionRange))
        {
            if (hit.collider.gameObject == target.gameObject)
            {
                _target = target;
                return true;
            }
        }

        if (target)
            _target = null;
        return false;
    }

    private void AlertNearbyEnemies()
    {
        foreach (Character c in GameManager.Instance.Characters)
        {
            if (c is BaseEnemy other && other)
                other.ReceiveAlert(_lastKnownPlayerPos);
        }
    }
    
    public void ReceiveAlert(Vector2Int knownPos)
    {
        if (_bt.CurrentState == EnemyState.Combat) return;
        _lastKnownPlayerPos = knownPos;
        _targetPos = knownPos;
        _bt.SetState(EnemyState.Suspicion);
    }

    public void UpdateFacing(Vector2 dir)
    {
        if (dir != Vector2.zero)
            _facingDirection = dir;
    }

    private void StartEnemyAI()
    {
        _bt?.ExecuteTurn();
    }

    public void PerformAttack()
    {
        ApplyDamage(PlayerManager.Instance.PlayerCharacter);
        GameManager.PlayerTurn?.Invoke();
    }

    public override void ApplyDamage(Character character)
    {
        character.TakeDamage(_damage);
    }

    public override void TakeDamage(float damage)
    {
        base.TakeDamage(damage);
    }

    public override void Death()
    {
        PlayerManager.Instance.PlayerCharacter.AddXP(_gainXP);
        GameManager.OnCharacterDie?.Invoke(this);
        GameManager.PlayerTurn?.Invoke();
    }

    public void MoveTowards(Vector2Int targetPos)
    {
        _path.Clear();
        GridTile target = GameManager.Instance.Map.GetTile(targetPos);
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
            GameManager.PlayerTurn?.Invoke();
        }
    }
    

    protected override void RotateTowards()
    {
        Vector3 dir = _nextStep.transform.position - transform.position;
        float angle = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        Quaternion desired = Quaternion.Euler(0, angle, 0);
        transform.DORotateQuaternion(desired, 0.3f)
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
        GameManager.PlayerTurn?.Invoke();
    }

    private IEnumerator Delay(GridTile target)
    {
        yield return new WaitForSeconds(_turnDelay);
        MoveTo(target);
    }

    public GridTile GetNextPatrolPoint()
    {
        if (_patrolPath.Count == 0) return null;
        return GameManager.Instance.Map.GetTile(_patrolPath[_currentPathIndex]);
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
            _targetPos = _patrolPath[0];
            _currentPathIndex = 0;
        }
    }
    
    private void OnDrawGizmosSelected()
    {
        Vector3 pos = transform.position;
        Vector3 forward = new Vector3(_facingDirection.x, 0, _facingDirection.y);
        
        Gizmos.color= Color.red;
        Gizmos.DrawRay(pos, forward * _visionRange);
        Gizmos.color = Color.yellow;
        Gizmos.DrawRay(pos, Quaternion.AngleAxis(-_viewAngle / 2, Vector3.up) * forward * _visionRange);
        Gizmos.DrawRay(pos, Quaternion.AngleAxis(_viewAngle / 2, Vector3.up) * forward * _visionRange);

        if (_target)
        {
            Gizmos.DrawLine(_eyePosition.position, _target.Center.position);
        }
    }
}