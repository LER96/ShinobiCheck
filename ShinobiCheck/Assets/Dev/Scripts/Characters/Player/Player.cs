using DG.Tweening;
using NUnit.Framework;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class Player : Character
{

    protected override void SetMoveable(List<GridTile> tiles)
    {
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
        transform.DOJump(tile.transform.position,3,1,.5f).OnComplete(() => StartCoroutine(TurnDelay()));
    }

    protected override IEnumerator TurnDelay()
    {
        yield return new WaitForSeconds(_turnDelay);
        GameManager.NPCTurn?.Invoke();
    }

}

