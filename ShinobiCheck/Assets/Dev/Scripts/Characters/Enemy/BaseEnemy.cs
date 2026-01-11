using DG.Tweening;
using NUnit.Framework;
using NUnit.Framework.Constraints;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UIElements;

public class BaseEnemy : Character
{
    protected int _steps;
    protected Vector2Int _targetPos;
    protected GridTile _target, _end;
    protected PathFinding _pathFinding;
    [SerializeField] protected List<GridTile> _path = new List<GridTile>();

    protected int _currentIndex;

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

    protected override void SetData()
    {
        BaseEnemySO data= (BaseEnemySO) _characterData;
        _steps = data.Steps;
        _targetPos = data.Target;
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
        if (_path == null || _path.Count == 0)
        {
            _end = GameManager.Instance.Map.GetTile(_targetPos);

            // If reached target → go back to start
            if (_currentTile.ComapreTile(_end.TilePosition))
            {
                _end = GameManager.Instance.Map.GetTile(_characterData.StartPosition);
            }

            _path = _pathFinding.FindPath(_moveableSteps, _currentTile, _end);

            // No path OR already at destination → end turn
            if (_path == null || _path.Count <= 1)
            {
                GameManager.PlayerTurn?.Invoke();
                return;
            }

            _path.RemoveAt(0);
        }

        _target = _path[0];

        if (_target.CharacterTile is Player)
        {
            Debug.Log($"{_target.CharacterTile} taken Damage");
            _target.CharacterTile.TakeDamage(0);
            _path.Clear();
            return;
        }

        // 3️⃣ Blocked tile → recalculate path
        if (_target.TileType == TileMatType.Occupied ||_target.TileType == TileMatType.Selected)
        {
            _path.Clear();
            DecideMovement();
            return;
        }

        // 4️⃣ Valid move
        _target.SetMat(TileMatType.Selected);
        MoveTo(_target);
    }


    public override void MoveTo(GridTile tile)
    {
        _currentTile = tile;
        _characterPos = new Vector2Int(tile.TilePosition.X, tile.TilePosition.Y);
        transform.DOMove(_currentTile.transform.position, 1).OnComplete(() => OnComplete(tile));
    }

    protected void OnComplete(GridTile tile)
    {
        _path.Remove(tile);
        GameManager.PlayerTurn?.Invoke();
    }


}
