using System;
using System.Collections.Generic;
using UnityEngine;
using static Constants;

/// <summary>
/// Builds a level from a LevelSO: the art, the grid, both brothers and every
/// enemy. Replaces GoogleSheetsGridReader at runtime — no network call, and the
/// level decides what spawns instead of adopting whatever the scene contained.
///
/// Order matters and is deliberate. The grid is published before anyone is
/// instantiated, so characters land on real tiles instead of being positioned
/// afterwards.
/// </summary>
public class LevelLoader : MonoBehaviour, ILevelService
{
    [Header("Level")]
    [SerializeField] private LevelSO _level;
    [SerializeField] private bool _loadOnStart = true;

    [Header("Grid")]
    [SerializeField] private GridTile _tilePrefab;
    [SerializeField] private Transform _tilesHolder;
    [Tooltip("Stands on every wall tile, so the player can see what blocks his way and his sight.")]
    [SerializeField] private GameObject _wallPrefab;

    [Header("Spawning")]
    [SerializeField] private Transform _charactersHolder;
    [Tooltip("Used for any archetype that does not name its own prefab.")]
    [SerializeField] private BaseEnemy _defaultEnemyPrefab;
    [SerializeField] private List<BrotherLoadout> _brothers = new();

    private readonly List<BaseEnemy> _spawnedEnemies = new();
    private readonly List<GameObject> _spawned = new();
    private GridTile[,] _matrix;
    private Player _lastSpawnedBrother;

    public LevelSO CurrentLevel => _level;
    public IReadOnlyList<BaseEnemy> SpawnedEnemies => _spawnedEnemies;
    public Player SpawnedPlayer => _lastSpawnedBrother;

    private void Awake() => ServiceLocator.Register<ILevelService>(this);
    private void OnDestroy() => ServiceLocator.Unregister<ILevelService>();

    private void Start()
    {
        LevelSO chosen = ServiceLocator.Get<ICampaignService>().SelectedLevel;      // picked in the dojo
        if (chosen) _level = chosen;
        TileReservations.Clear();
        if (_loadOnStart && _level) StartCoroutine(LoadAfterSceneSettles());
    }

    // Wait one frame before loading. Start() order across GameObjects is
    // undefined, and MAP_READY starts the first turn — if TileMap has not
    // registered for GAME_PLAYER_TURN yet it misses the opening turn and the
    // board never becomes clickable. A frame guarantees every Awake and Start
    // has run.
    private System.Collections.IEnumerator LoadAfterSceneSettles()
    {
        yield return null;
        LoadLevel(_level);
    }

    public void LoadLevel(LevelSO level)
    {
        if (!level) { Debug.LogError("[LevelLoader] No level to load."); return; }

        var problems = new List<string>();
        if (!level.Validate(problems))
        {
            // Refusing to load is kinder than a half-built board that fails later
            // somewhere unrelated.
            Debug.LogError($"[LevelLoader] '{level.name}' is not playable:\n  " + string.Join("\n  ", problems));
            return;
        }

        UnloadLevel();
        _level = level;

        if (level.environmentPrefab) Track(Instantiate(level.environmentPrefab));

        BuildGrid(level);
        if (!ServiceLocator.TryGet<IMapService>(out var map))
        {
            Debug.LogError("[LevelLoader] No IMapService registered — is a TileMap in the scene?");
            return;
        }
        map.Matrix = _matrix;                    // grid exists before anyone stands on it

        SpawnBrothers(level);
        SpawnEnemies(level);

        Debug.Log($"[LevelLoader] '{level.displayName}' ready: {level.gridSize.x}x{level.gridSize.y}, " +
                  $"{level.playerSpawns.Count} brothers, {_spawnedEnemies.Count} enemies.");

        EventBus.Trigger(LEVEL_LOADED, level);
        EventBus.Trigger(MAP_READY);             // GameManager takes it from here
    }

    public void UnloadLevel()
    {
        foreach (GameObject go in _spawned) if (go) Destroy(go);
        _spawned.Clear();
        _spawnedEnemies.Clear();
        _lastSpawnedBrother = null;
        _matrix = null;
        EventBus.Trigger(LEVEL_UNLOADED);
    }

    // ─── Build ────────────────────────────────────────────────────────────────

    private void BuildGrid(LevelSO level)
    {
        Vector3 step = _tilePrefab.transform.localScale;
        _matrix = new GridTile[level.gridSize.y, level.gridSize.x];

        for (int y = 0; y < level.gridSize.y; y++)
        for (int x = 0; x < level.gridSize.x; x++)
        {
            var world = new Vector3(x * step.x, 0f, y * step.z);
            GridTile tile = Instantiate(_tilePrefab, world, Quaternion.identity, _tilesHolder);
            tile.SetTile(level.GetTile(x, y), new Position(x, y));
            _matrix[y, x] = tile;
            Track(tile.gameObject);
            if (_wallPrefab && tile.TileType == TileType.Block) PlaceWall(tile);
        }
    }

    private void PlaceWall(GridTile tile)
    {
        // Not a child of the tile, which is stretched. The floor under it would shine through where the light fades.
        Track(Instantiate(_wallPrefab, tile.transform.position, Quaternion.identity));
        foreach (Renderer floor in tile.GetComponentsInChildren<Renderer>()) floor.enabled = false;
    }

    private void SpawnBrothers(LevelSO level)
    {
        foreach (PlayerSpawn spawn in level.playerSpawns)
        {
            BrotherLoadout loadout = FindLoadout(spawn.brother);
            if (!loadout.prefab || !loadout.data)
            {
                Debug.LogError($"[LevelLoader] No prefab/data configured for {spawn.brother}. " +
                               "Fill the Brothers list on this component.");
                continue;
            }

            Player brother = Instantiate(loadout.prefab, _charactersHolder);
            brother.name = $"{spawn.brother} ({loadout.data.name})";
            Track(brother.gameObject);
            brother.Brother = spawn.brother;

            // Initialize before Start() runs, so the character joins the game
            // already configured rather than self-configuring from the prefab.
            brother.Initialize(loadout.data, spawn.cell);
            _lastSpawnedBrother = brother;
        }
    }

    private void SpawnEnemies(LevelSO level)
    {
        foreach (EnemySpawn spawn in level.enemySpawns)
        {
            BaseEnemy prefab = spawn.archetype.Prefab ? spawn.archetype.Prefab : _defaultEnemyPrefab;
            if (!prefab)
            {
                Debug.LogError($"[LevelLoader] Enemy '{spawn.id}' has no prefab and no default is set.");
                continue;
            }

            BaseEnemy enemy = Instantiate(prefab, _charactersHolder);
            enemy.name = $"{spawn.id} ({spawn.archetype.name})";
            Track(enemy.gameObject);

            enemy.Initialize(spawn.archetype, spawn.cell, spawn.id, spawn.patrolPath);
            _spawnedEnemies.Add(enemy);
        }
    }

    private BrotherLoadout FindLoadout(BrotherId brother)
    {
        foreach (BrotherLoadout loadout in _brothers)
            if (loadout.brother == brother) return loadout;
        return default;
    }

    private void Track(GameObject go) => _spawned.Add(go);
}

[Serializable]
public struct BrotherLoadout
{
    public BrotherId brother;
    public Player    prefab;
    [Tooltip("Identity and base stats for this brother.")]
    public PlayerSO  data;
}
