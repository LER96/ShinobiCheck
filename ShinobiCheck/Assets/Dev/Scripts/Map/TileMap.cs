using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using static Constants;

public class TileMap : MonoBehaviour, IMapService
{
    private Vector2Int _gridSize;
    private GridTile[,] _matrix;
    private bool _canPress, _isMoving;
    private Camera _cam;
    private GridTile _selected, _previous, _tile;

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
        ServiceLocator.Get<IGameStateService>().TileMap = this;
    }

    private void OnDestroy()
    {
        ServiceLocator.Unregister<IMapService>();
        EventBus.Unregister(GAME_PLAYER_TURN, EnablePress);
        EventBus.Unregister(GAME_ENEMY_TURN,  DisablePress);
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
        ResetBoard();
        SetPlayersPos();
        if (_canPress)
            ServiceLocator.Get<IPlayerService>().PlayerCharacter?.ActivateMoveableSkils();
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

    public void UpdateEnemyVisuals()
    {
        var characters = ServiceLocator.Get<IGameStateService>().Characters;
        var player     = ServiceLocator.Get<IPlayerService>().PlayerCharacter;
        if (!player) return;

        foreach (var character in characters)
        {
            if (character is not BaseEnemy enemy) continue;
            if (!enemy.CharacterTile || !enemy.CharacterTile.IsRevealed) continue;

            foreach (var skillNode in player.PlayerData.SkillsCollected)
                if (skillNode.effect is VisionEffectSO vision)
                    vision.ApplyVisionLogic(enemy);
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
                tile.SetMat(TileType.Inactive);
            }
    }

    private void SetPlayersPos()
    {
        var characters = ServiceLocator.Get<IGameStateService>().Characters;
        foreach (var character in characters)
        {
            GridTile tile = GetTile(character.CharacterPosition);
            if (tile) character.CharacterTile = tile;
        }
        UpdateCharactersVisual();
    }

    private void UpdateCharactersVisual()
    {
        ServiceLocator.Get<IPlayerService>().PlayerCharacter?.UpdateVisible();
        UpdateEnemyVisuals();
    }

    private void MouseOverMap()
    {
        Ray ray = _cam.ScreenPointToRay(Mouse.current.position.ReadValue());
        if (!Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity)) return;

        _tile = hit.collider.GetComponent<GridTile>();
        if (!_tile) return;
        if (_tile.TileType == TileType.Inactive ||
            _tile.TileType == TileType.Block ||
            _tile.TileType == TileType.Path) return;

        if (_tile != _previous)
        {
            if (_selected != _tile && _tile.Walkable)
                _tile.SetMat(TileType.Hover);
            if (_previous && _selected != _previous &&
                _previous.TileType != TileType.Occupied)
                _previous.SetMat(TileType.Active);
            _previous = _tile;
        }

        var playerChar = ServiceLocator.Get<IPlayerService>().PlayerCharacter;
        _isMoving = playerChar.IsMoving;

        if (Mouse.current.leftButton.wasPressedThisFrame && !_isMoving)
        {
            if (!_tile.Walkable ||
                _tile.TileType == TileType.Occupied ||
                _tile.TileType == TileType.Block) return;

            _tile.SetMat(TileType.Selected);
            if (_selected && _selected != _previous)
                _selected.SetMat(TileType.Active);

            _selected = _previous = _tile;
            playerChar.MoveTo(_selected);
        }
    }

    private void EnablePress()  { _canPress = true;  SetBoard(); }
    private void DisablePress() { _canPress = false; SetBoard(); }
}