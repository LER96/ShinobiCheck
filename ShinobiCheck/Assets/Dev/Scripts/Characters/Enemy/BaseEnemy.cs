using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BaseEnemy : Character
{
    [Header("Movement Settings")]
    protected int _steps;
    protected Vector2Int _targetPos;
    protected GridTile _target, _end;
    protected PathFinding _pathFinding;
    protected List<GridTile> _path = new List<GridTile>();

    [Header("Enemy Data")]
    protected BaseEnemySO _enemyData;
    protected string _id;

    protected List<Vector2Int> _patrolPath = new List<Vector2Int>();
    protected int _currentPathIndex = 0;
    protected bool _returningToStart = false;

    public string EnemyID { get => _id; set => _id = value; }
    public Vector2Int TargetPosition { get => _targetPos; set => _targetPos = value; }



    protected override void Start()
    {
        GameManager.NPCTurn += OnEnemyTurn;
        base.Start();
        _pathFinding = new PathFinding();
    }

    protected override void OnDisable()
    {
        GameManager.NPCTurn -= OnEnemyTurn;
    }

    public override void TakeDamage(float takeDamage)
    {
        Death();
    }

    public override void Death()
    {
        GameManager.OnCharacterDie?.Invoke(this);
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

    protected override void SetData()
    {
        _enemyData = (BaseEnemySO)_characterData;
        _steps = _enemyData.Steps;

        if (string.IsNullOrEmpty(_id))
            _id = _enemyData.ID;

        base.SetData();
    }

    protected void OnEnemyTurn()
    {
        StartCoroutine(TurnDelay());
    }

    protected override IEnumerator TurnDelay()
    {
        yield return new WaitForSeconds(_turnDelay);
        DecideMovement();
    }

    protected void DecideMovement()
    {
        // 1. If we don't have a path, we need to calculate one to the current targetPos
        if (_path == null || _path.Count == 0)
        {

            if (_currentTile.ComapreTile(_targetPos))
            {
                UpdateNextPatrolTarget();
            }

            _end = GameManager.Instance.Map.GetTile(_targetPos);
            _path = _pathFinding.FindPath(_moveableSteps, _currentTile, _end);

            if (_path == null || _path.Count <= 1)
            {
                GameManager.PlayerTurn?.Invoke();
                return;
            }

            _path.RemoveAt(0); 
        }

        // 2. Identify the next tile in the path
        _target = _path[0];

        // 3. Attack Check: Is the Player on the next tile?
        if (_target.CharacterTile is Player)
        {
            Debug.Log($"{_target.CharacterTile} attacked by {_id}");
            _target.CharacterTile.TakeDamage(0); // Using 0 as per your previous code
            _path.Clear(); // End movement after attack
            return;
        }

        // 4. Obstacle Check: Is the tile occupied by another enemy or selected?
        if (_target.TileType == TileType.Occupied || _target.TileType == TileType.Selected)
        {
            _path.Clear();
            DecideMovement(); // Re-evaluate path
            return;
        }

        // 5. Move Execution
        _target.SetMat(TileType.Selected);
        MoveTo(_target);
    }

    private void UpdateNextPatrolTarget()
    {
        if (_patrolPath == null || _patrolPath.Count == 0)
        {
            _targetPos = _startPos;
            return;
        }

        if (!_returningToStart)
        {
            _currentPathIndex++;

            // If we've finished all yellow points, head back to the original Red tile
            if (_currentPathIndex >= _patrolPath.Count)
            {
                _targetPos = _startPos;
                _returningToStart = true;
                Debug.Log($"{_id} finished patrol points, returning to Start Position.");
            }
            else
            {
                _targetPos = _patrolPath[_currentPathIndex];
                Debug.Log($"{_id} moving to next waypoint: {_targetPos}");
            }
        }
        else
        {
            // We reached the Red tile, now restart the yellow waypoint loop
            _returningToStart = false;
            _currentPathIndex = 0;
            _targetPos = _patrolPath[0];
            Debug.Log($"{_id} back at Start, restarting patrol loop atWaypoint 1.");
        }
    }

    public override void MoveTo(GridTile tile)
    {
        _currentTile = tile;
        _characterPos = new Vector2Int(tile.TilePosition.X, tile.TilePosition.Y);

        // Move visually using DOTween
        transform.DOMove(_currentTile.transform.position, 1).OnComplete(() => OnComplete(tile));
    }

    protected void OnComplete(GridTile tile)
    {
        _path.Remove(tile);

        // Current logic: One move per turn. 
        // If you want them to move multiple tiles per turn, 
        // you would call DecideMovement() here if _steps > 0.
        GameManager.PlayerTurn?.Invoke();
    }
}