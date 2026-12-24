using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using System.Linq;
using static Constants;

public class GoogleSheetsGridReader : MonoBehaviour
{
    [Header("Google Sheet Config")]
    [SerializeField] private string sheetId;
    [SerializeField] private string apiKey;

    [Header("Grid References")]
    [SerializeField] private GridTile _tilePrefab;
    [SerializeField] private Transform _tilesHolder;

    private Vector2Int _gridSize;
    private GridTile[,] _matrix;
    private Vector3 _tileScaleCache;
    private List<Character> _characters = new List<Character>();

    private Dictionary<string, Vector2Int> _rawPatrolPoints = new Dictionary<string, Vector2Int>();

    private Dictionary<string, List<Vector2Int>> _finalPatrolPaths = new Dictionary<string, List<Vector2Int>>();

    public Vector2Int GridSize => _gridSize;
    public GridTile[,] Matrix => _matrix;

    void Start()
    {
        if (_tilePrefab) _tileScaleCache = _tilePrefab.transform.localScale;
        StartCoroutine(LoadSheetRoutine());
    }

    private IEnumerator LoadSheetRoutine()
    {
        string url = $"https://sheets.googleapis.com/v4/spreadsheets/{sheetId}?includeGridData=true&key={apiKey}";

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"Sheet Load Error: {request.error}");
                yield break;
            }

            ParseSheetToGrid(request.downloadHandler.text);
        }
    }

    private void ParseSheetToGrid(string json)
    {
        JObject root = JObject.Parse(json);
        JArray rows = root["sheets"]?[0]?["data"]?[0]?["rowData"] as JArray;
        var manager = ServiceLocator.Get<ICharacterService>();

        if (manager == null) return;
        if (rows == null) return;

        int rowsCount = rows.Count;
        int colsCount = 0;
        foreach (var row in rows)
        {
            var values = row["values"] as JArray;
            if (values != null && values.Count > colsCount) colsCount = values.Count;
        }

        _gridSize = new Vector2Int(colsCount, rowsCount);
        _matrix = new GridTile[rowsCount, colsCount];

        _rawPatrolPoints.Clear();
        _finalPatrolPaths.Clear();
        _characters.Clear();
        foreach (Character character in manager.All) _characters.Add(character);

        for (int row = 0; row < rowsCount; row++)
        {
            JArray cells = rows[row]["values"] as JArray;
            if (cells == null) continue;

            for (int col = 0; col < cells.Count; col++)
            {
                JToken cellData = cells[col];
                Color bgColor = ReadColor(cellData);
                string cellText = cellData["formattedValue"]?.ToString();

                TileType type = ResolveTileType(bgColor);

                int gridX = col;
                int gridY = rowsCount - 1 - row;

                float worldX = gridX * _tileScaleCache.x;
                float worldZ = gridY * _tileScaleCache.z;

                Vector3 worldPos = new Vector3(worldX, 0, worldZ);
                GridTile tileClone = Instantiate(_tilePrefab, worldPos, Quaternion.identity, _tilesHolder);

                Position pos = new Position(gridX, gridY);
                tileClone.SetTile(type, pos);
                _matrix[gridY, gridX] = tileClone;

                if (IsYellow(bgColor) && !string.IsNullOrEmpty(cellText))
                {
                    _rawPatrolPoints[cellText] = new Vector2Int(gridX, gridY);
                }

                if (type == TileType.PlayerStart || type == TileType.EnemyStart)
                {
                    SetCharactersStartPos(tileClone, cellText);
                }
            }
        }

        PlaceBrothersWithoutStart();
        SortAndProcessPaths();
        AssignPatrolPathsToEnemies();

        // Publish the grid, then announce the map is ready so the game flow can start the first turn.
        if (ServiceLocator.TryGet<IMapService>(out var mapService))
        {
            mapService.Matrix = _matrix;
            EventBus.Trigger(MAP_READY);
        }
        else
        {
            Debug.LogError("[GridReader] No IMapService registered — grid could not be published. " +
                           "Is a TileMap present in the scene?");
        }
    }

    private void SortAndProcessPaths()
    {
        foreach (var kvp in _rawPatrolPoints)
        {
            string fullId = kvp.Key;
            string baseId = fullId.Split('_')[0];

            if (!_finalPatrolPaths.ContainsKey(baseId))
            {
                _finalPatrolPaths[baseId] = new List<Vector2Int>();
            }
        }

        foreach (string baseId in _finalPatrolPaths.Keys.ToList())
        {
            _finalPatrolPaths[baseId] = _rawPatrolPoints.Where(x => x.Key.StartsWith(baseId + "_"))
                .OrderBy(x =>
                {
                    string[] parts = x.Key.Split('_');
                    return parts.Length > 1 && int.TryParse(parts[1], out int val) ? val : 0;
                })
                .Select(x => x.Value)
                .ToList();
        }
    }

    private void AssignPatrolPathsToEnemies()
    {
        foreach (Character character in ServiceLocator.Get<ICharacterService>().All)
        {
            if (character is BaseEnemy enemy)
            {
                if (!string.IsNullOrEmpty(enemy.EnemyID) && _finalPatrolPaths.ContainsKey(enemy.EnemyID))
                {
                    // Copy so SetPatrolPath's "_patrolPath.Add(startPos)" can't mutate the stored dictionary list.
                    enemy.SetPatrolPath(new List<Vector2Int>(_finalPatrolPaths[enemy.EnemyID]));
                }
            }
        }
    }

    private void SetCharactersStartPos(GridTile tile, string characterId)
    {
        for (int e = 0; e < _characters.Count; e++)
        {
            Character character = _characters[e];
            if (character is BaseEnemy enemy && tile.TileType == TileType.EnemyStart)
            {
                enemy.StartPosition = new Vector2Int(tile.TilePosition.X, tile.TilePosition.Y);
                enemy.EnemyID = characterId;
                _characters.RemoveAt(e);
                return;
            }
            else if (character is Player && tile.TileType == TileType.PlayerStart)
            {
                character.StartPosition = new Vector2Int(tile.TilePosition.X, tile.TilePosition.Y);
                _characters.RemoveAt(e);
                return;
            }
        }

        Debug.LogWarning($"[GridReader] {tile.TileType} tile at {tile.TilePosition} (id '{characterId}') " +
                         "had no unassigned character to place. Check character count vs. start tiles.");
    }

    // A sheet made for one player has a single green cell. Put the other brother on the
    // closest free tile beside the first instead of leaving him at the corner of the map.
    private void PlaceBrothersWithoutStart()
    {
        var characters = ServiceLocator.Get<ICharacterService>();

        foreach (Player brother in characters.Brothers)
        {
            if (!_characters.Contains(brother)) continue;      // already placed from the sheet

            Player placed = characters.Brothers.FirstOrDefault(b => !_characters.Contains(b));
            if (!placed) return;                                // the sheet has no start tile at all

            GridTile spot = _matrix.Cast<GridTile>()
                .Where(t => t && t.TileType != TileType.Block
                              && characters.All.All(c => _characters.Contains(c) || c.StartPosition != t.TilePositionInt))
                .OrderBy(t => (t.TilePositionInt - placed.StartPosition).sqrMagnitude)
                .FirstOrDefault();
            if (!spot) return;

            brother.StartPosition = spot.TilePositionInt;
            _characters.Remove(brother);
            Debug.Log($"[GridReader] {brother.name} has no start tile in the sheet; placed at {spot.TilePositionInt}.");
        }
    }

    private Color ReadColor(JToken cell)
    {
        var format = cell?["effectiveFormat"]?["backgroundColor"];
        if (format == null) return Color.white;
        return new Color((float)(format["red"] ?? 0f), (float)(format["green"] ?? 0f), (float)(format["blue"] ?? 0f), (float)(format["alpha"] ?? 1f));
    }

    private TileType ResolveTileType(Color c)
    {
        if (IsColorMatch(c, Color.green)) return TileType.PlayerStart;
        if (IsColorMatch(c, Color.red)) return TileType.EnemyStart;
        if (IsColorMatch(c, Color.black)) return TileType.Block;
        return TileType.Walkable;
    }

    private bool IsYellow(Color c) => c.r > 0.8f && c.g > 0.8f && c.b < 0.5f;

    private bool IsColorMatch(Color a, Color b) =>
        Mathf.Abs(a.r - b.r) < 0.1f && Mathf.Abs(a.g - b.g) < 0.1f && Mathf.Abs(a.b - b.b) < 0.1f;
}