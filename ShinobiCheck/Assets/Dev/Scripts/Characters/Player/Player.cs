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

    protected override void SetMoveable(List<GridTile> tiles)
    {
        _moveableTile.Clear();
        for (int i = 0; i < tiles.Count; i++)
        {
            _moveableTile.Add(tiles[i]);
            tiles[i].SetMat(TileMatType.Active);
        }
    }

    public override void MoveTo(GridTile tile)
    {
        _currentTile = tile;
        _characterPos= new Vector2Int(tile.TilePosition.X, tile.TilePosition.Y);
        transform.DOJump(tile.transform.position,3,1,.5f).OnComplete(() => EndTurn());
    }

    private void EndTurn()
    {
        if (_currentTile.CharacterTile is BaseEnemy)
        {
            BaseEnemy enemy = (BaseEnemy)_currentTile.CharacterTile;
            enemy.TakeDamage(0);
        }
        StartCoroutine(TurnDelay());
    }

    protected override IEnumerator TurnDelay()
    {
        yield return new WaitForSeconds(_turnDelay);
        GameManager.NPCTurn?.Invoke();
    }

}

