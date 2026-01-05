using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;
using UnityEngine.UIElements;

public class TileMap : MonoBehaviour
{
    [SerializeField] Vector2 _gridSize;
    [SerializeField] GridTile _tilePrefab;
    [SerializeField] Transform _tilesHolder;

    private Camera _cam;
    private GridTile _selected, _previous;
    private GridTile _tile;
    private GridTile[,]_matrrix;

    private void Start()
    {
        _cam = Camera.main;
        _matrrix = new GridTile[(int)_gridSize.y, (int)_gridSize.x];
        CreateGrid();
        SetPlayerPos();
        GetMoveableTiles();
       
    }

    void SetPlayerPos()
    {
        Vector2 p = PlayerManager.Instance.Handler.StartPos;
        Position pos = new Position((int)p.x,(int)p.y);

        PlayerManager.Instance.Handler.PlayerTile= GetTile(pos);
    }

    private void Update()
    {
        //MouseOverMap();
    }

    void CreateGrid()
    {
        for (int i = 0; i < _gridSize.y; i++)
        {
            for (int j = 0; j < _gridSize.x; j++)
            {
                GridTile _tileClone= Instantiate(_tilePrefab, _tilesHolder);
                Position pos= new Position(j,i);
                float x = i * _tileClone.transform.localScale.x;
                float y= j * _tileClone.transform.localScale.z;
                _tileClone.transform.position = new Vector3(x, 0, y);
                _tileClone.SetPositon(pos);
                _tileClone.SetMat(TileMatType.Inactive);
                _matrrix[i, j] = _tileClone;
            }
        }
    }

    void MouseOverMap()
    {
        //Shoot ray from from camera to mouse location on screen
        Ray ray = _cam.ScreenPointToRay(Mouse.current.position.ReadValue());
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, Mathf.Infinity))
        {
            _tile = hit.collider.GetComponent<GridTile>();
            if (_tile == null) return;

            if (_tile != _previous)
            {
                if (_selected != _tile)
                    _tile.SetMat(TileMatType.Hover);
                if (_previous != null && _selected != _previous)
                {
                    _previous.SetMat(TileMatType.Active);
                }
                _previous = _tile;
            }

            //On Cliked Mouse
            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                _tile.SetMat(TileMatType.Selected);
                if (_selected != null && _selected != _previous)
                {
                    _selected.SetMat(TileMatType.Active); 
                }
                _selected = _tile;
                _previous = _tile;
                return;
            }
        }
    }

    public GridTile GetTile(Position position)
    {
        for (int i = 0; i < _matrrix.GetLength(1); i++)
        {
            for (int j = 0; j < _matrrix.GetLength(0); j++)
            {
                GridTile tile= _matrrix[i,j];
                if(tile.TilePosition.Equals(position))
                    return tile;
            }
        }
        return null;
    }

    void GetMoveableTiles()
    {
        List<GridTile> _nextTiles= new List<GridTile>();
        int steps = PlayerManager.Instance.Handler.MoveableSteps.Count;
        Position playerPos = PlayerManager.Instance.Handler.PlayerPos;

        for (int i = 0; i < steps; i++)
        {
            Vector2 pos = PlayerManager.Instance.Handler.MoveableSteps[i];
            Position p = new Position((int)pos.x, (int)pos.y);
            GridTile tile = GetTile(p+playerPos);

            if (tile != null)
                _nextTiles.Add(tile);
        }

        PlayerManager.Instance.Handler.MoveTiles= _nextTiles;
    }


}
