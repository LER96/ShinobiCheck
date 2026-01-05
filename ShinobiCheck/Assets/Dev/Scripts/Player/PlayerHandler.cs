using NUnit.Framework;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class PlayerHandler : MonoBehaviour
{
    [SerializeField] PlayerSO _data;
    [SerializeField] Vector2 _startPos;
    [SerializeField] GridTile _currentTile;

    private Position _pos;
    [SerializeField] private List<GridTile> _moveableTile = new List<GridTile>();

    public Vector2 StartPos => _startPos;
    public List<Vector2> MoveableSteps => _data.MoveablePositions;
    public List<GridTile> MoveTiles { get => _moveableTile; set => SetMoveable(value); }
    public GridTile PlayerTile {get=> _currentTile; set=> _currentTile = value; }
    public Position PlayerPos=> _currentTile.TilePosition;

    private void Start()
    {
        
    }

    void SetMoveable(List<GridTile> tiles)
    {
        for (int i = 0; i < tiles.Count; i++)
        {
            _moveableTile.Add(tiles[i]);
            tiles[i].SetMat(TileMatType.Active);
        }
    }

}

