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

    private bool _canPress;
    private Camera _cam;
    private GridTile _selected, _previous;
    private GridTile _tile;
    private GridTile[,]_matrrix;

    private void Start()
    {
        GameManager.Instance.Map = this;
    }

    public void StartMap()
    {
        SetVariables();
        SetBoard();
    }

    private void Update()
    {
        if (_canPress)
            MouseOverMap();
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

    public List<GridTile> GetNeighbors(GridTile tile)
    {
        List<GridTile> _neighbors = new List<GridTile>();
        Position pos = tile.TilePosition;
        for (int x = -1; x <= 1; x++)
        {
            for (int y = -1; y <= 1; y++)
            {
                Position dir= new Position(x,y);
                Position neighborPos = pos + dir;
                GridTile _neighborTile= GetTile(neighborPos);
                if(_neighborTile != null)
                    _neighbors.Add(_neighborTile);
            }
        }
        return _neighbors;
    }

    public GridTile GetTile(Vector2Int position)
    {
        for (int i = 0; i < _matrrix.GetLength(1); i++)
        {
            for (int j = 0; j < _matrrix.GetLength(0); j++)
            {
                GridTile tile = _matrrix[i, j];
                if(tile.TilePosition.X== position.x && tile.TilePosition.Y == position.y)
                    return tile;
            }
        }
        return null;
    }

    #region Enable/ Disable
    void EnablePress()
    {
        _canPress = true;
        SetBoard();
    }

    void DisablePress()
    {
        _canPress = false;
        SetBoard();
    }
    #endregion

    #region On Start
    void SetVariables()
    {
        _cam = Camera.main;
        _canPress = true;
        _matrrix = new GridTile[(int)_gridSize.y, (int)_gridSize.x];

        GameManager.PlayerTurn += EnablePress;
        GameManager.NPCTurn += DisablePress;

        CreateGrid();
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
                _tileClone.SetTile(TileMatType.Inactive, pos);
                _matrrix[i, j] = _tileClone;
            }
        }
    }
    #endregion

    void MouseOverMap()
    {
        //Shoot ray from from camera to mouse location on screen
        Ray ray = _cam.ScreenPointToRay(Mouse.current.position.ReadValue());
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, Mathf.Infinity))
        {
            _tile = hit.collider.GetComponent<GridTile>();
            if (_tile == null) return;
            if (_tile.TileType == TileMatType.Inactive) return;

            if (_tile != _previous)
            {
                if (_selected != _tile && _tile.Walkable)
                    _tile.SetMat(TileMatType.Hover);
                if (_previous != null && _selected != _previous && _previous.TileType!= TileMatType.Occupied)
                {
                    _previous.SetMat(TileMatType.Active);
                }
                _previous = _tile;
            }

            //On Cliked Mouse
            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                if (_tile.Walkable == false || _tile.TileType == TileMatType.Occupied) return;

                _tile.SetMat(TileMatType.Selected);
                if (_selected != null && _selected != _previous)
                {
                    _selected.SetMat(TileMatType.Active); 
                }
                _selected = _tile;
                _previous = _tile;
                PlayerManager.Instance.Handler.MoveTo(_selected);
            }
        }
    }

    public void SetBoard()
    {
        ResetBoard();
        SetPlayersPos();
        if (_canPress)
            GetMoveableTiles();
    }

    void ResetBoard()
    {
        for (int i = 0; i < _gridSize.y; i++)
        {
            for (int j = 0; j < _gridSize.x; j++)
            {
                GridTile tile = _matrrix[j, i];
                tile.CharacterTile = null;
                tile.SetMat(TileMatType.Inactive);
            }
        }
    }

    void SetPlayersPos()
    {
        for (int i = 0; i < GameManager.Instance.Characters.Count; i++)
        {
            Character character= GameManager.Instance.Characters[i];
            Vector2Int p = character.CharacterPosition;
            Position pos = new Position(p.x, p.y);
            GridTile tile = GetTile(pos);
            if (tile != null)
            {
                character.CharacterTile = tile;
                tile.CharacterTile= character;
            }
        }
    }

    void GetMoveableTiles()
    {
        List<GridTile> _nextTiles= new List<GridTile>();
        int steps = PlayerManager.Instance.Handler.MoveableSteps.Count;
        Position playerPos = PlayerManager.Instance.Handler.PlayerPos;

        for (int i = 0; i < steps; i++)
        {
            Vector2Int pos = PlayerManager.Instance.Handler.MoveableSteps[i];
            Position p = new Position(pos.x, pos.y);
            GridTile tile = GetTile(p+playerPos);

            if (tile != null)
            {

                if (tile.TileType == TileMatType.Occupied || tile.Walkable == false)
                {
                    if (tile.CharacterTile is BaseEnemy)
                    {
                        Position player = PlayerManager.Instance.Handler.CharacterTile.TilePosition;
                        Position dir = tile.TilePosition - player;
                        Position next = tile.TilePosition + dir;
                        GridTile t = GetTile(next);
                        if (t != null)
                        {
                            t.CharacterTile = tile.CharacterTile;
                            _nextTiles.Add(t);
                        }
                    }
                    continue;
                }
                _nextTiles.Add(tile);
            }
        }

        PlayerManager.Instance.Handler.MoveTiles= _nextTiles;
    }

}
