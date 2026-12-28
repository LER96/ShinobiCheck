using System;
using System.Collections.Generic;
using UnityEngine;
using static Constants;

/// <summary>
/// A baked, git-committed level definition. Pure data: no scene references,
/// no network access, no MonoBehaviour. Authored in the Google Sheet and
/// imported by Tools > Shinobi > Import Level From Sheet, or hand-authored
/// in the inspector for tests.
///
/// The runtime never talks to Google — <see cref="LevelLoader"/> reads this.
/// </summary>
[CreateAssetMenu(fileName = "Level", menuName = "ScriptableObject/Level/Definition")]
public class LevelSO : ScriptableObject
{
    [Header("Identity")]
    public string levelId;
    public string displayName;
    [TextArea] public string briefing;

    [Header("Mission")]
    [Tooltip("XP each brother gets for finishing it.")]
    public int missionXp = 100;
    public List<MissionObjective> objectives = new();
    [Tooltip("A boss level: his chess piece, shown on the map. Empty for the others.")]
    public Sprite bossEmblem;
    [Tooltip("The scene this level is played in, in Assets/Scenes.")]
    public string scene = "Tutorial";

    [Header("Google Sheet")]
    [Tooltip("The sheet's link. Share it as 'Anyone with the link can view'.")]
    public string sheetLink;
    [Tooltip("The tab holding this level. Empty = the first tab.")]
    public string sheetTab;

    [Header("Presentation")]
    [Tooltip("The level's art, instantiated by LevelLoader. Swap this to re-dress a level; "
           + "the grid and spawns are unaffected.")]
    public GameObject environmentPrefab;

    [Header("Loadout Rules")]
    [Tooltip("How many weapons each brother may carry into this level.")]
    public int maxWeaponsCarried = 3;

    [Header("Grid")]
    public Vector2Int gridSize;

    [Tooltip("Flattened row-major grid, length = gridSize.x * gridSize.y. " +
             "Only static types are baked here (Walkable / Block); spawns live in the lists below.")]
    [SerializeField] private TileType[] _tiles;

    [Header("Spawns")]
    public List<PlayerSpawn> playerSpawns = new();
    public List<EnemySpawn>  enemySpawns  = new();

    public TileType[] Tiles => _tiles;

    public TileType GetTile(int x, int y) => _tiles[(y * gridSize.x) + x];

    public bool InBounds(int x, int y) =>
        x >= 0 && x < gridSize.x && y >= 0 && y < gridSize.y;

    /// <summary>
    /// Size the grid to gridSize and mark every cell walkable, so a level can be
    /// hand-authored in the inspector without the sheet. Block out walls after.
    /// </summary>
    [ContextMenu("Grid/Fill Walkable")]
    public void FillWalkable()
    {
        if (gridSize.x <= 0 || gridSize.y <= 0)
        {
            Debug.LogError($"[LevelSO] Set a positive gridSize first (currently {gridSize}).");
            return;
        }

        _tiles = new TileType[gridSize.x * gridSize.y];
        for (int i = 0; i < _tiles.Length; i++) _tiles[i] = TileType.Walkable;
        Debug.Log($"[LevelSO] {name}: filled {gridSize.x}x{gridSize.y} = {_tiles.Length} walkable tiles.");
    }

    /// <summary>Used by the importer to replace the whole grid in one call.</summary>
    public void SetGrid(Vector2Int size, TileType[] tiles)
    {
        if (tiles == null || tiles.Length != size.x * size.y)
            throw new ArgumentException(
                $"[LevelSO] Grid size {size} needs {size.x * size.y} tiles, got {tiles?.Length ?? 0}.");

        gridSize = size;
        _tiles   = tiles;
    }

    /// <summary>
    /// Import-time and load-time sanity checks. Returns true when the level is
    /// playable; every problem found is appended to <paramref name="problems"/>.
    /// </summary>
    public bool Validate(List<string> problems)
    {
        problems ??= new List<string>();
        int before = problems.Count;

        if (_tiles == null || _tiles.Length != gridSize.x * gridSize.y)
            problems.Add($"Grid is {gridSize} but holds {_tiles?.Length ?? 0} tiles.");

        if (playerSpawns.Count == 0)
            problems.Add("No player spawn — mark a green cell in the sheet.");

        var seenIds = new HashSet<string>();
        foreach (EnemySpawn spawn in enemySpawns)
        {
            if (string.IsNullOrWhiteSpace(spawn.id))
                problems.Add($"Enemy at {spawn.cell} has no id.");
            else if (!seenIds.Add(spawn.id))
                problems.Add($"Duplicate enemy id '{spawn.id}'. Ids must be unique — patrol paths key off them.");

            if (spawn.archetype == null)
                problems.Add($"Enemy '{spawn.id}' at {spawn.cell} has no archetype. " +
                             "Check the sheet cell reads 'id:archetype' and the id exists in the EnemyCatalog.");

            if (!InBounds(spawn.cell.x, spawn.cell.y))
                problems.Add($"Enemy '{spawn.id}' spawns outside the grid at {spawn.cell}.");
        }

        foreach (PlayerSpawn spawn in playerSpawns)
            if (!InBounds(spawn.cell.x, spawn.cell.y))
                problems.Add($"Player spawns outside the grid at {spawn.cell}.");

        return problems.Count == before;
    }
}

[Serializable]
public struct PlayerSpawn
{
    public Vector2Int cell;
    [Tooltip("Which brother starts here. Light = Hikaru, Shadow = Kage.")]
    public BrotherId brother;
}

[Serializable]
public struct EnemySpawn
{
    [Tooltip("Sheet id, e.g. 'E1'. Patrol waypoints are the yellow cells named E1_0, E1_1, ...")]
    public string id;

    [Tooltip("Which enemy this is. Resolved from the EnemyCatalog at import time.")]
    public BaseEnemySO archetype;

    public Vector2Int cell;
    public List<Vector2Int> patrolPath;
}
