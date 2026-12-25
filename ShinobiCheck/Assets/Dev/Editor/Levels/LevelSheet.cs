using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Constants;

/// <summary>
/// Turns the cells of a level sheet into grid and spawns. The rules are in Docs/LevelSheet.md.
/// Problems stop the import; notes are only worth reading.
/// </summary>
public class LevelSheet
{
    public Vector2Int size;
    public TileType[] tiles;
    public readonly List<PlayerSpawn> brothers = new();
    public readonly List<EnemySpawn>  enemies  = new();
    public readonly List<string> problems = new();
    public readonly List<string> notes    = new();

    /// <param name="previous">The enemies already in the level file. One whose cell names no type keeps the type it had.</param>
    public static LevelSheet Parse(SheetCell[,] cells, EnemyCatalogSO catalog, IReadOnlyList<EnemySpawn> previous)
    {
        var sheet = new LevelSheet();
        int rows = cells.GetLength(0), columns = cells.GetLength(1);
        if (rows == 0 || columns == 0) { sheet.problems.Add("The tab is empty."); return sheet; }

        sheet.size  = new Vector2Int(columns, rows);
        sheet.tiles = new TileType[rows * columns];

        var starts    = new List<(BrotherId? brother, Vector2Int cell)>();
        var waypoints = new Dictionary<string, SortedDictionary<int, Vector2Int>>(StringComparer.OrdinalIgnoreCase);

        for (int row = 0; row < rows; row++)
        for (int column = 0; column < columns; column++)
        {
            string text = cells[row, column].text?.Trim() ?? "";
            string name = $"{ColumnName(column)}{row + 1}";
            var    at   = new Vector2Int(column, rows - 1 - row);      // the sheet's last row is the grid's row 0
            ref TileType tile = ref sheet.tiles[at.y * columns + at.x];
            tile = TileType.Walkable;

            switch (KindOf(cells[row, column].fill))
            {
                case Kind.Floor:
                    if (text != "") sheet.notes.Add($"{name} says \"{text}\" but has no colour, so it is plain floor.");
                    break;
                case Kind.Wall:
                    tile = TileType.Block;
                    break;
                case Kind.Brother:
                    BrotherId? brother = BrotherFrom(text);
                    if (text != "" && brother == null)
                        sheet.notes.Add($"{name}: \"{text}\" is not a brother's name. Write Hikaru or Kage.");
                    starts.Add((brother, at));
                    break;
                case Kind.Enemy:
                    sheet.AddEnemy(text, name, at, catalog, previous);
                    break;
                case Kind.Waypoint:
                    sheet.ReadWaypoint(text, name, at, waypoints);
                    break;
                default:
                    sheet.notes.Add($"{name} has a colour the import doesn't know, so it is plain floor.");
                    break;
            }
        }

        sheet.PlaceBrothers(starts);
        sheet.GivePatrols(waypoints);
        return sheet;
    }

    // ─── Enemies ──────────────────────────────────────────────────────────────

    private void AddEnemy(string text, string cellName, Vector2Int at, EnemyCatalogSO catalog, IReadOnlyList<EnemySpawn> previous)
    {
        string[] parts = text.Split(':');
        string id   = parts[0].Trim();
        string type = parts.Length > 1 ? parts[1].Trim() : "";

        if (id == "") { problems.Add($"The red cell {cellName} needs an enemy id, such as E1."); return; }

        BaseEnemySO archetype = null;
        if (type == "") archetype = previous?.FirstOrDefault(e => Same(e.id, id)).archetype;
        if (!archetype && !catalog.TryResolve(type, out archetype))
        {
            problems.Add($"{cellName}: there is no enemy type \"{type}\". The types are: {catalog.KnownIds()}.");
            return;
        }
        enemies.Add(new EnemySpawn { id = id, archetype = archetype, cell = at, patrolPath = new List<Vector2Int>() });
    }

    private void ReadWaypoint(string text, string cellName, Vector2Int at,
                              Dictionary<string, SortedDictionary<int, Vector2Int>> waypoints)
    {
        int split = text.LastIndexOf('_');
        if (split <= 0 || !int.TryParse(text.Substring(split + 1), out int order))
        {
            problems.Add($"The yellow cell {cellName} needs an enemy id and a number, such as E1_1.");
            return;
        }

        string id = text.Substring(0, split).Trim();
        if (!waypoints.TryGetValue(id, out var path)) waypoints[id] = path = new SortedDictionary<int, Vector2Int>();
        if (!path.TryAdd(order, at)) problems.Add($"{cellName}: \"{text}\" is on the sheet twice.");
    }

    private void GivePatrols(Dictionary<string, SortedDictionary<int, Vector2Int>> waypoints)
    {
        foreach (var (id, path) in waypoints)
        {
            EnemySpawn owner = enemies.Find(e => Same(e.id, id));
            if (owner.id == null) problems.Add($"The patrol points {id}_… belong to no enemy. Add a red cell that says {id}.");
            else                  owner.patrolPath.AddRange(path.Values);
        }
    }

    // ─── Brothers ─────────────────────────────────────────────────────────────

    // A green cell that names nobody goes to whoever is still missing. With only one green
    // cell, the other brother starts on the closest free tile.
    private void PlaceBrothers(List<(BrotherId? brother, Vector2Int cell)> starts)
    {
        if (starts.Count == 0) { problems.Add("There is no green cell for a brother to start on."); return; }
        if (starts.Count > 2)  { problems.Add($"There are {starts.Count} green cells, but only two brothers."); return; }

        foreach (BrotherId brother in new[] { BrotherId.Light, BrotherId.Shadow })
        {
            if (starts.Count(s => s.brother == brother) > 1)
            {
                problems.Add($"Both green cells say {NameOf(brother)}.");
                return;
            }
        }

        foreach (BrotherId brother in new[] { BrotherId.Light, BrotherId.Shadow })
        {
            int index = starts.FindIndex(s => s.brother == brother);
            if (index < 0) index = starts.FindIndex(s => s.brother == null);

            Vector2Int cell;
            if (index >= 0)
            {
                cell = starts[index].cell;
                starts.RemoveAt(index);
            }
            else
            {
                Vector2Int beside = brothers.Count > 0 ? brothers[0].cell : starts[0].cell;
                if (!TryFindFreeTile(beside, starts.Select(s => s.cell), out cell))
                {
                    problems.Add($"There is no free tile for {NameOf(brother)}.");
                    return;
                }
                notes.Add($"{NameOf(brother)} has no green cell, so he starts on {CellName(cell)}, beside his brother.");
            }
            brothers.Add(new PlayerSpawn { brother = brother, cell = cell });
        }
    }

    private bool TryFindFreeTile(Vector2Int near, IEnumerable<Vector2Int> alsoTaken, out Vector2Int cell)
    {
        var taken = new HashSet<Vector2Int>(enemies.Select(e => e.cell).Concat(brothers.Select(b => b.cell)).Concat(alsoTaken));
        var free  = new List<Vector2Int>();
        for (int y = 0; y < size.y; y++)
        for (int x = 0; x < size.x; x++)
            if (tiles[y * size.x + x] != TileType.Block && !taken.Contains(new Vector2Int(x, y))) free.Add(new Vector2Int(x, y));

        cell = free.OrderBy(c => (c - near).sqrMagnitude).FirstOrDefault();
        return free.Count > 0;
    }

    // ─── Reading cells ────────────────────────────────────────────────────────

    private enum Kind { Floor, Wall, Brother, Enemy, Waypoint, Unknown }

    private static Kind KindOf(Color? fill)
    {
        if (fill is not Color c || Near(c, Color.white)) return Kind.Floor;
        if (Near(c, Color.black)) return Kind.Wall;
        if (Near(c, Color.green)) return Kind.Brother;
        if (Near(c, Color.red))   return Kind.Enemy;
        if (c.r > 0.8f && c.g > 0.8f && c.b < 0.5f) return Kind.Waypoint;
        return Kind.Unknown;
    }

    private static bool Near(Color a, Color b) =>
        Mathf.Abs(a.r - b.r) < 0.1f && Mathf.Abs(a.g - b.g) < 0.1f && Mathf.Abs(a.b - b.b) < 0.1f;

    private static BrotherId? BrotherFrom(string text)
    {
        if (Same(text, "Hikaru") || Same(text, "Light")) return BrotherId.Light;
        if (Same(text, "Kage")   || Same(text, "Shadow")) return BrotherId.Shadow;
        return null;
    }

    private static string NameOf(BrotherId brother) => brother == BrotherId.Light ? "Hikaru" : "Kage";

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    private string CellName(Vector2Int cell) => $"{ColumnName(cell.x)}{size.y - cell.y}";

    private static string ColumnName(int column)
    {
        string name = "";
        for (int n = column + 1; n > 0; n = (n - 1) / 26) name = (char)('A' + (n - 1) % 26) + name;
        return name;
    }
}
