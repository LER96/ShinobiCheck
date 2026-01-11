using DG.Tweening;
using NUnit.Framework;
using NUnit.Framework.Constraints;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class BaseEnemy : Character
{
    protected int _steps;
    protected Vector2Int _targetPos;
    protected GridTile _target;
    protected PathFinding _pathFinding;
    [SerializeField] protected List<GridTile> _path = new List<GridTile>();

    protected int _currentIndex;

    protected override void Start()
    {
        base.Start();
        _pathFinding = new PathFinding();
        GameManager.NPCTurn += DecideMovement;
    }

    protected override void SetData()
    {
        BaseEnemySO data= (BaseEnemySO) _characterData;
        _steps = data.Steps;
        _targetPos = data.Target;
        base.SetData();
    }

    private void DecideMovement()
    {
        if (_path.Count == 0)
        {
            GridTile end = GameManager.Instance.Map.GetTile(_targetPos);
            if (_currentTile.TilePosition.Equals(end.TilePosition))
            {
                end = GameManager.Instance.Map.GetTile(_characterData.StartPosition);
            }
            _path = _pathFinding.FindPath(_currentTile, end);
            _path.RemoveAt(0);
        }
        MoveTo(_path[0]);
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
        StartCoroutine(TurnDelay());
    }

    protected override IEnumerator TurnDelay()
    {
        yield return new WaitForSeconds(_turnDelay);
        GameManager.PlayerTurn?.Invoke();
    }

}
