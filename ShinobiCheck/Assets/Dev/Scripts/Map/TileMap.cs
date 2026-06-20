using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.InputSystem;
using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using static EnumHandler;

public class TileMap : MonoBehaviour
{

    private Vector2Int _gridSize;
    private GridTile[,] _matrix;
    private bool _canPress, _ismoving;
    private Camera _cam;
    private GridTile _selected, _previous, _tile;

    public GridTile[,] Mattrix { get => _matrix; set => SetGrid(value); }

    #region Unity Lifecycle
    private void Start()
    {
        InitializeGameplaySubscriptions();
    }

    private void Update()
    {
        // Only run raycasts if the grid exists and it is the player's turn
        if (_canPress && _matrix != null)
            MouseOverMap();
    }
    #endregion

    public void LoadGrid()
    {
        _canPress = true;
        SetBoard();
    }

    private void SetGrid(GridTile[,] matrix)
    { 
        _matrix = matrix;
        _gridSize= new Vector2Int(_matrix.GetLength(0), _matrix.GetLength(1));

    }

    #region Tile Accessors
    public GridTile GetTile(Position position) => GetTile(new Vector2Int(position.X, position.Y));

    public GridTile GetTile(Vector2Int position)
    {
        if (_matrix == null) return null;

        if (position.y >= 0 && position.y < _matrix.GetLength(0) && position.x >= 0 && position.x < _matrix.GetLength(1))
        {
            return _matrix[position.y, position.x];
        }
        return null;
    }

    public List<GridTile> GetNeighbors(GridTile tile)
    {
        List<GridTile> neighbors = new List<GridTile>();
        Position pos = tile.TilePosition;
        for (int x = -1; x <= 1; x++)
        {
            for (int y = -1; y <= 1; y++)
            {
                if (x == 0 && y == 0) continue;
                GridTile n = GetTile(new Vector2Int(pos.X + x, pos.Y + y));
                if (n != null) neighbors.Add(n);
            }
        }
        return neighbors;
    }
    #endregion

    #region Gameplay Interaction
    private void InitializeGameplaySubscriptions()
    {
        GameManager.Instance.Map = this;
        _cam = Camera.main;
        GameManager.PlayerTurn += EnablePress;
        GameManager.NPCTurn += DisablePress;
    }

    private void MouseOverMap()
    {
        //Shoot ray from from camera to mouse location on screen
        Ray ray = _cam.ScreenPointToRay(Mouse.current.position.ReadValue());
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, Mathf.Infinity))
        {
            _tile = hit.collider.GetComponent<GridTile>();

            if (_tile == null) return;

            if (_tile.TileType == TileType.Inactive || _tile.TileType == TileType.Block || _tile.TileType== TileType.Path) return;

            if (_tile != _previous)
            {
                if (_selected != _tile && _tile.Walkable)
                    _tile.SetMat(TileType.Hover);
                if (_previous != null && _selected != _previous && _previous.TileType != TileType.Occupied)
                {
                    _previous.SetMat(TileType.Active);
                }
                _previous = _tile;
            }

            _ismoving = PlayerManager.Instance.PlayerCharacter.IsMoving;

            //On Cliked Mouse
            if (Mouse.current.leftButton.wasPressedThisFrame && !_ismoving)
            {
                // Combat targeting: if a non-default weapon/skill is selected, use it on this tile
                // (instead of moving). The default weapon (Wakizashi) keeps the normal move/attack path.
                PlayerLoadout loadout = PlayerManager.Instance.PlayerCharacter.Loadout;
                if (loadout != null && loadout.RequiresTargeting(loadout.Selected))
                {
                    if (loadout.UseSelectedOn(_tile))
                        SetBoard();
                    return;
                }

                if (_tile.Walkable == false || _tile.TileType == TileType.Occupied || _tile.TileType == TileType.Block) return;
                _tile.SetMat(TileType.Selected);
                if (_selected != null && _selected != _previous)
                {
                    _selected.SetMat(TileType.Active);
                }
                _selected = _tile;
                _previous = _tile;
                PlayerManager.Instance.PlayerCharacter.MoveTo(_selected);
            }
        }
    }

    public void SetBoard()
    {
        ResetBoard();
        SetPlayersPos();
        if (_canPress) PlayerManager.Instance.PlayerCharacter.ActivateMoveableSkils(); //GetMoveableTiles();
    }

    public void UpdateVisibility(Vector2Int playerPos, int radius)
    {
        int ylenght= _matrix.GetLength(0);
        int xlenght= _matrix.GetLength(1);
        for (int x = 0; x < xlenght; x++)
        {
            for (int y = 0; y < ylenght; y++)
            {
                GridTile tile = _matrix[y, x];
                float distance = Vector2Int.Distance(playerPos, tile.TilePositionInt);

                // Use the 'radius' passed from the Player (which includes skill boosts!)
                if (distance <= radius)
                {
                    tile.SetRevealed(true);
                }
                else
                    tile.SetRevealed(false);
            }
        }

    }

    private void ResetBoard()
    {
        for (int i = 0; i < _matrix.GetLength(0); i++)
        {
            for (int j = 0; j < _matrix.GetLength(1); j++)
            {
                GridTile tile = _matrix[i, j];
                if (tile == null) continue;

                if (tile.TileType == TileType.Block)
                {
                    tile.SetMat(TileType.Block);
                    continue;
                }
                tile.CharacterTile = null;
                tile.JumpingOver = false;
                tile.SetMat(TileType.Inactive);
            }
        }
    }

    private void SetPlayersPos()
    {
        foreach (var character in GameManager.Instance.Characters)
        {
            GridTile tile = GetTile(character.CharacterPosition);
            if (tile != null)
            {
                character.CharacterTile = tile;
            }
        }

        UpdateCharactersVisual();

    }

    private void UpdateCharactersVisual()
    {
        PlayerManager.Instance.PlayerCharacter.UpdateVisible();
        UpdateEnemyVisuals();
    }

    #region Just for safe keeping
    //private void GetMoveableTiles()
    //{
    //    List<GridTile> nextTiles = new List<GridTile>();
    //    var handler = PlayerManager.Instance.PlayerCharacter;
    //    Position playerPos = handler.PlayerPos;

    //    foreach (Vector2Int offset in handler.MoveableSteps)
    //    {
    //        GridTile tile = GetTile(new Vector2Int(playerPos.X + offset.x, playerPos.Y + offset.y));
    //        if (tile == null) continue;

    //        if (tile.TileType == TileType.Occupied || !tile.Walkable)
    //        {
    //            // Logic for jumping over or interacting with enemies
    //            if (tile.CharacterTile is BaseEnemy)
    //            {
    //                Position dir = tile.TilePosition - playerPos;
    //                GridTile jumpTile = GetTile(tile.TilePosition + dir);
    //                if (jumpTile != null)
    //                {
    //                    if (jumpTile.TileType == TileType.Block) continue;
    //                    jumpTile.CharacterTile = tile.CharacterTile;
    //                    nextTiles.Add(jumpTile);
    //                }
    //            }
    //            continue;
    //        }
    //        nextTiles.Add(tile);
    //    }
    //    handler.MoveTiles = nextTiles;
    //}
    #endregion

    private void EnablePress() { _canPress = true; SetBoard(); }
    private void DisablePress() { _canPress = false; SetBoard(); }

    public void UpdateEnemyVisuals()
    {
        BaseEnemy enemy=null;
        foreach (var character in GameManager.Instance.Characters)
        {
            if (character is BaseEnemy)
            {
                enemy = (BaseEnemy)character;
            }
            else
                return;

            if (enemy == null) return;

            if (enemy.CharacterTile.IsRevealed)
            {
                foreach (SkillNodeSO skillNode in PlayerManager.Instance.PlayerCharacter.PlayerData.SkillsCollected)
                {
                    if (skillNode.effect is VisionEffectSO visionSkill)
                    {
                        visionSkill.ApplyVisionLogic(enemy);
                    }
                }
            }
        }
    }
    #endregion
}