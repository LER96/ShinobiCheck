using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using static Constants;

public class TileMap : MonoBehaviour, IMapService
{
    private Vector2Int _gridSize;
    private GridTile[,] _matrix;
    private bool _canPress;
    private Camera _cam;
    private GridTile _hovered;

    public GridTile[,] Matrix  { get => _matrix; set => SetGrid(value); }
    public GridTile[,] Mattrix { get => _matrix; set => SetGrid(value); } // keep for MapReader

    private void Awake()
    {
        ServiceLocator.Register<IMapService>(this);
    }

    private void Start()
    {
        _cam = Camera.main;
        EventBus.Register(GAME_PLAYER_TURN, EnablePress);
        EventBus.Register(GAME_ENEMY_TURN,  DisablePress);
        EventBus.Register<Player>(PARTY_ACTIVE_CHANGED, OnActiveBrotherChanged);
    }

    private void OnDestroy()
    {
        ServiceLocator.Unregister<IMapService>();
        EventBus.Unregister(GAME_PLAYER_TURN, EnablePress);
        EventBus.Unregister(GAME_ENEMY_TURN,  DisablePress);
        EventBus.Unregister<Player>(PARTY_ACTIVE_CHANGED, OnActiveBrotherChanged);
    }

    private void Update()
    {
        var gameState = ServiceLocator.Get<IGameStateService>().CurrentGameState;
        if (gameState != GameState.Play) return;   // no map input while fighting, or once the run is over

        if (_canPress && _matrix != null)
            MouseOverMap();
    }

    // ─── IMapService ──────────────────────────────────────────────────────────

    public void LoadGrid()
    {
        _canPress = true;
        SetBoard();
    }

    public GridTile GetTile(Position position) =>
        GetTile(new Vector2Int(position.X, position.Y));

    public GridTile GetTile(Vector2Int position)
    {
        if (_matrix == null) return null;
        if (position.y >= 0 && position.y < _matrix.GetLength(0) &&
            position.x >= 0 && position.x < _matrix.GetLength(1))
            return _matrix[position.y, position.x];
        return null;
    }

    public List<GridTile> GetNeighbors(GridTile tile)
    {
        var neighbors = new List<GridTile>();
        Position pos = tile.TilePosition;
        for (int x = -1; x <= 1; x++)
            for (int y = -1; y <= 1; y++)
            {
                if (x == 0 && y == 0) continue;
                var n = GetTile(new Vector2Int(pos.X + x, pos.Y + y));
                if (n != null) neighbors.Add(n);
            }
        return neighbors;
    }

    public int GetDistance(GridTile a, GridTile b) =>
        Mathf.Max(Mathf.Abs(a.TilePosition.X - b.TilePosition.X),
                  Mathf.Abs(a.TilePosition.Y - b.TilePosition.Y));

    public int GetDistance(Vector2Int a, Vector2Int b) =>
        Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y));

    public void SetBoard()
    {
        if (_matrix == null) return;
        Hover(null);                       // it belonged to the old board; un-hovering it would mark it walkable
        ResetBoard();
        SetPlayersPos();
        if (_canPress && ServiceLocator.Get<IGameStateService>().CurrentGameState == GameState.Play)
            ServiceLocator.Get<IPartyService>().Active?.ActivateMoveableSkils();
        EventBus.Trigger(MAP_BOARD_SET);
    }

    public void UpdateVisibility(Vector2Int playerPos, int radius)
    {
        if (_matrix == null) return;
        for (int x = 0; x < _matrix.GetLength(1); x++)
            for (int y = 0; y < _matrix.GetLength(0); y++)
            {
                GridTile tile = _matrix[y, x];
                tile.SetRevealed(Vector2Int.Distance(playerPos, tile.TilePositionInt) <= radius);
            }
    }

    public void RefreshVisibility()
    {
        if (_matrix == null) return;
        if (!ServiceLocator.TryGet<IPartyService>(out var party)) return;

        for (int x = 0; x < _matrix.GetLength(1); x++)
            for (int y = 0; y < _matrix.GetLength(0); y++)
            {
                GridTile tile = _matrix[y, x];
                if (!tile) continue;

                bool revealed = false;
                foreach (Player brother in party.Brothers)
                {
                    if (!brother || !brother.gameObject.activeInHierarchy) continue;
                    if (Vector2Int.Distance(brother.CharacterPosition, tile.TilePositionInt) > brother.Stats.SenseTiles)
                        continue;
                    revealed = true;
                    break;
                }
                tile.SetRevealed(revealed);
            }
    }

    public void UpdateEnemyVisuals()
    {
        var characters = ServiceLocator.Get<ICharacterService>().All;
        var player     = ServiceLocator.Get<IPartyService>().Active;
        if (!player || player.Sight < SightLevel.Range) return;

        foreach (var character in characters)
        {
            if (character is not BaseEnemy enemy || enemy.IsDead) continue;
            if (!enemy.CharacterTile || !enemy.CharacterTile.IsRevealed) continue;

            foreach (GridTile tile in enemy.VisibleTiles) tile.Watched = true;
        }
    }

    // ─── Private ──────────────────────────────────────────────────────────────

    private void SetGrid(GridTile[,] matrix)
    {
        _matrix   = matrix;
        _gridSize = new Vector2Int(_matrix.GetLength(0), _matrix.GetLength(1));
    }

    private void ResetBoard()
    {
        for (int i = 0; i < _matrix.GetLength(0); i++)
            for (int j = 0; j < _matrix.GetLength(1); j++)
            {
                GridTile tile = _matrix[i, j];
                if (!tile) continue;
                if (tile.TileType == TileType.Block) { tile.SetMat(TileType.Block); continue; }
                tile.CharacterTile = null;
                tile.JumpingOver   = false;
                tile.JumpTarget    = null;
                tile.Watched       = false;
                tile.SetMat(TileType.Inactive);
            }
    }

    private void SetPlayersPos()
    {
        var characters = ServiceLocator.Get<ICharacterService>().All;
        foreach (var character in characters)
        {
            if (character.IsDead) continue;      // the fight he died in can end before he is off the list
            GridTile tile = GetTile(character.CharacterPosition);
            if (tile) character.CharacterTile = tile;
        }
        UpdateCharactersVisual();
    }

    private void UpdateCharactersVisual()
    {
        ServiceLocator.Get<IPartyService>().Active?.UpdateVisible();
        UpdateEnemyVisuals();
    }

    private void MouseOverMap()
    {
        Player active = ServiceLocator.Get<IPartyService>().Active;
        if (!active || active.IsMoving) return;

        GridTile tile = MoveUnderMouse();
        if (tile != _hovered)
        {
            if (_hovered) _hovered.SetMat(TileType.Active);
            Hover(tile);
        }

        if (tile && Mouse.current.leftButton.wasPressedThisFrame)
        {
            _hovered = null;                      // stays green until he lands; the board is redrawn then
            tile.SetMat(TileType.Selected);
            EventBus.Trigger<GridTile>(MAP_MOVE_HOVERED, null);
            active.MoveTo(tile);
        }
    }

    // The tile he would move to, or null when the mouse is on anything else.
    private GridTile MoveUnderMouse()
    {
        // The command window covers part of the map; a click on it is not a click on the tile behind.
        if (EventSystem.current && EventSystem.current.IsPointerOverGameObject()) return null;

        Ray ray = _cam.ScreenPointToRay(Mouse.current.position.ReadValue());
        if (!Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity)) return null;

        GridTile tile = hit.collider.GetComponent<GridTile>();
        if (!tile) return null;

        // Pointing at an enemy you can assassinate means the tile behind him.
        foreach (GridTile move in ServiceLocator.Get<IPartyService>().Active.MoveTiles)
            if (move.JumpTarget && move.JumpTarget == tile.CharacterTile) tile = move;

        return tile.TileType is TileType.Active or TileType.Hover ? tile : null;
    }

    private void Hover(GridTile tile)
    {
        _hovered = tile;
        if (tile) tile.SetMat(TileType.Hover);
        EventBus.Trigger(MAP_MOVE_HOVERED, tile);
    }

    // Show the moves of the brother now in control.
    private void OnActiveBrotherChanged(Player active)
    {
        if (_canPress && ServiceLocator.Get<IGameStateService>().CurrentGameState == GameState.Play) SetBoard();
    }

    private void EnablePress()  { _canPress = true;  SetBoard(); }
    private void DisablePress() { _canPress = false; SetBoard(); }
}