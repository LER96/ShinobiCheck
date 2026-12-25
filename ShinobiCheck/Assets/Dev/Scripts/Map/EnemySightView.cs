using System.Collections.Generic;
using TMPro;
using UnityEngine;
using static Constants;

/// <summary>
/// One enemy's sight on the floor: which way he looks, where he steps next and, with a better
/// Vision skill, how far he sees and his whole route. A tile is watched when its middle is in the fan.
/// </summary>
public class EnemySightView : MonoBehaviour
{
    private static readonly int FadeId = Shader.PropertyToID("_Fade");

    [SerializeField] private MeshFilter _mesh;
    [SerializeField] private MeshRenderer _renderer;
    [Tooltip("Copied for every tile where a step makes him come to look (?) or catches the brother (!).")]
    [SerializeField] private TextMeshPro _mark;

    [Header("Look")]
    [SerializeField] private Color _sight = new(0.91f, 0.26f, 0.18f);
    [SerializeField] private Color _edge  = new(1f, 0.48f, 0.39f);
    [SerializeField] private Color _step  = new(0.95f, 0.93f, 0.89f);
    [SerializeField] private Color _comesToLook = new(1f, 0.78f, 0.2f);
    [SerializeField] private Color _catches     = new(1f, 0.95f, 0.9f);
    [Tooltip("How solid the fan is 1 tile away, 2 tiles away, and so on.")]
    [SerializeField] private float[] _strength = { 0.5f, 0.36f, 0.25f, 0.17f };

    private const int   Rays      = 60;
    private const float LineWidth = 0.025f;               // in tiles

    private readonly List<TextMeshPro> _marks = new();
    private MaterialPropertyBlock _block;
    private Mesh _shape;

    private void OnDestroy() => Destroy(_shape);

    public void Draw(BaseEnemy enemy, Player active)
    {
        if (!_shape) _mesh.sharedMesh = _shape = new Mesh { name = "Enemy Sight" };
        GridTile at = enemy.CharacterTile;
        float size  = at.transform.localScale.x;
        transform.position = at.transform.position + Vector3.up * 0.15f;

        var floor = new FloorMesh(size);
        Vector2 facing = enemy.FacingDirection.normalized;
        SightLevel level = active.Sight;
        bool sees = level >= SightLevel.Range && enemy.VisibleTiles.Count > 0;

        if (sees)
        {
            DrawFan(floor, enemy, facing);
            FillMissed(floor, enemy);
        }
        DrawSteps(floor, enemy, level);

        Vector2 side = Vector2.Perpendicular(facing) * 0.13f;
        floor.Triangle(facing * 0.48f, facing * 0.3f + side, facing * 0.3f - side, _edge);

        floor.ApplyTo(_shape);
        ShowMarks(enemy, active, sees, size);
    }

    public void SetFade(float fade)
    {
        _block ??= new MaterialPropertyBlock();
        _block.SetFloat(FadeId, fade);
        _renderer.SetPropertyBlock(_block);
        foreach (TextMeshPro mark in _marks) mark.alpha = fade;
    }

    private void DrawFan(FloorMesh floor, BaseEnemy enemy, Vector2 facing)
    {
        // Barely more than his real reach, so a tile just out of range never has its middle inside.
        float half  = enemy.ViewAngle / 2f + 1f;
        float reach = enemy.VisionRange + 0.1f;

        Vector2 before = default, end = default;
        for (int i = 0; i <= Rays; i++)
        {
            Vector2 ray = Quaternion.Euler(0, 0, Mathf.Lerp(-half, half, (float)i / Rays)) * facing;
            float length = OpenDistance(enemy.CharacterPosition, ray, reach);
            if (i > 0)
            {
                // Bands follow the tile count, which is square, so each tile has the shade of its own cost.
                for (int band = 0; band <= enemy.VisionRange; band++)
                {
                    Vector2 a0 = Clip(before, end.magnitude, band - 0.5f), a1 = Clip(before, end.magnitude, band + 0.5f);
                    Vector2 b0 = Clip(ray, length, band - 0.5f),           b1 = Clip(ray, length, band + 0.5f);
                    if (a0 == a1 && b0 == b1) continue;
                    Color colour = _sight;
                    colour.a = _strength[Mathf.Clamp(band, 1, _strength.Length) - 1];
                    floor.Quad(a0, a1, b1, b0, colour);
                }
                floor.Line(end, ray * length, LineWidth, _edge);
            }
            before = ray;
            end    = ray * length;
            if (i == 0 || i == Rays) floor.Line(ray * 0.2f, end, LineWidth, _edge);
        }
    }

    // Round a wall's corner he sees some tiles the straight rays miss. Those are filled on their own,
    // so no watched tile ever looks safe.
    private void FillMissed(FloorMesh floor, BaseEnemy enemy)
    {
        const float Half = 0.42f;
        foreach (GridTile tile in enemy.VisibleTiles)
        {
            Vector2 at = tile.TilePositionInt - enemy.CharacterPosition;
            if (OpenDistance(enemy.CharacterPosition, at.normalized, at.magnitude) >= at.magnitude) continue;

            Color colour = _sight;
            colour.a = _strength[Mathf.Clamp(Mathf.RoundToInt(Mathf.Max(Mathf.Abs(at.x), Mathf.Abs(at.y))), 1, _strength.Length) - 1];
            floor.Quad(at + new Vector2(-Half, -Half), at + new Vector2(-Half, Half),
                       at + new Vector2(Half, Half),   at + new Vector2(Half, -Half), colour);
        }
    }

    private static Vector2 Clip(Vector2 ray, float length, float tiles) =>
        ray * Mathf.Clamp(tiles / Mathf.Max(Mathf.Abs(ray.x), Mathf.Abs(ray.y)), 0f, length);

    // How far along this ray before a wall or the end of the board.
    private static float OpenDistance(Vector2Int from, Vector2 ray, float reach)
    {
        var map = ServiceLocator.Get<IMapService>();
        const float Step = 0.05f;
        for (float at = 0.5f; at < reach; at += Step)
        {
            Vector2 point   = from + ray * at;
            Vector2Int cell = Vector2Int.RoundToInt(point);
            GridTile tile   = map.GetTile(cell);
            if (!tile) return at;
            if (tile.TileType != TileType.Block) continue;

            // He can look past a single corner, so a ray that only grazes one goes on.
            Vector2 inside = point - cell;
            if (Mathf.Max(Mathf.Abs(inside.x), Mathf.Abs(inside.y)) < 0.42f) return at;
        }
        return reach;
    }

    private void DrawSteps(FloorMesh floor, BaseEnemy enemy, SightLevel level)
    {
        const float Radius = 0.27f;
        List<GridTile> route = enemy.PlanRoute();
        int shown = level >= SightLevel.Route ? route.Count : Mathf.Min(1, route.Count);

        Vector2 from = Vector2.zero;
        for (int i = 0; i < shown; i++)
        {
            Vector2 to    = route[i].TilePositionInt - enemy.CharacterPosition;
            Vector2 along = (to - from).normalized;
            Color colour  = _step;
            colour.a      = i == 0 ? 1f : 0.45f;
            floor.Ring(to, Radius, LineWidth * 1.4f, 8, colour);
            floor.DashedLine(from + along * Radius, to - along * Radius, LineWidth * 1.4f, 0.07f, colour);
            from = to;
        }
    }

    // The same signs as over his head, for what one step there leads to. No sign: he only notices a little.
    private void ShowMarks(BaseEnemy enemy, Player active, bool sees, float size)
    {
        int used = 0;
        if (sees)
        {
            DetectionRulesSO rules = ServiceLocator.Get<IDetectionService>().Rules;
            var map = ServiceLocator.Get<IMapService>();
            foreach (GridTile tile in enemy.VisibleTiles)
            {
                if (tile.CharacterTile) continue;
                int gain = rules.Gain(map.GetDistance(enemy.CharacterPosition, tile.TilePositionInt), true);
                EnemyState then = enemy.Awareness.StateAt(enemy.Awareness.Of(active.Brother) + gain);
                if (then == EnemyState.Patrol) continue;

                if (used == _marks.Count) _marks.Add(Instantiate(_mark, transform));
                TextMeshPro mark = _marks[used++];
                mark.gameObject.SetActive(true);
                mark.text  = then == EnemyState.Combat ? "!" : "?";
                mark.color = then == EnemyState.Combat ? _catches : _comesToLook;
                Vector2Int offset = tile.TilePositionInt - enemy.CharacterPosition;
                mark.transform.localPosition = new Vector3(offset.x, 0f, offset.y) * size;
            }
        }
        for (int i = used; i < _marks.Count; i++) _marks[i].gameObject.SetActive(false);
    }
}
