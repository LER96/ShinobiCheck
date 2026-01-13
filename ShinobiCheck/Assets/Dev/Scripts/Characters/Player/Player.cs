using DG.Tweening;
using NUnit.Framework;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class Player : Character
{
    protected override void Start()
    {
        PlayerManager.Instance.Handler = this;
        base.Start();
    }

    protected override void SetData()
    {
        base.SetData();
    }

    public void PassTurn()
    {
        UseEnergy(1);
        StartCoroutine(TurnDelay());
    }

    protected override void SetMoveable(List<GridTile> tiles)
    {
        _moveableTile.Clear();
        for (int i = 0; i < tiles.Count; i++)
        {
            _moveableTile.Add(tiles[i]);
            tiles[i].SetMat(TileType.Active);
        }
    }

    public override void MoveTo(GridTile tile)
    {
        if (UseEnergy(-1))
        {
            _currentTile = tile;
            _characterPos = new Vector2Int(tile.TilePosition.X, tile.TilePosition.Y);
            transform.DOJump(tile.transform.position, 3, 1, .5f).OnComplete(() => ReachedDestination());
        }
        else
            PassTurn();
    }

    private void ReachedDestination()
    {
        if (_currentTile.CharacterTile is BaseEnemy)
        {
            BaseEnemy enemy = (BaseEnemy)_currentTile.CharacterTile;
            enemy.TakeDamage(0);
        }

        if (_currentEnergy == 0)
            PassTurn();
        else
            GameManager.Instance.Map.SetBoard();

    }

    protected override IEnumerator TurnDelay()
    {
        yield return new WaitForSeconds(_turnDelay);
        GameManager.NPCTurn?.Invoke();
    }

}

