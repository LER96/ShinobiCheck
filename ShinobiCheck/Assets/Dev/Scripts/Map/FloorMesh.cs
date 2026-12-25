using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Collects flat coloured shapes into one mesh lying on the floor. Points are in tiles, with
/// (0,0) at the middle of the tile the mesh stands on.
/// </summary>
public class FloorMesh
{
    private readonly List<Vector3> _points  = new();
    private readonly List<Color>   _colours = new();
    private readonly List<int>     _indices = new();
    private readonly float _tileSize;

    public FloorMesh(float tileSize) => _tileSize = tileSize;

    public void Triangle(Vector2 a, Vector2 b, Vector2 c, Color colour)
    {
        foreach (Vector2 p in new[] { a, b, c })
        {
            _indices.Add(_points.Count);
            _points.Add(new Vector3(p.x, 0f, p.y) * _tileSize);
            _colours.Add(colour.linear);           // meshes don't convert colours themselves
        }
    }

    public void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color colour)
    {
        Triangle(a, b, c, colour);
        Triangle(a, c, d, colour);
    }

    public void Line(Vector2 from, Vector2 to, float width, Color colour)
    {
        if (from == to) return;
        Vector2 side = Vector2.Perpendicular(to - from).normalized * (width / 2f);
        Quad(from - side, to - side, to + side, from + side, colour);
    }

    public void DashedLine(Vector2 from, Vector2 to, float width, float dash, Color colour)
    {
        float length = Vector2.Distance(from, to);
        Vector2 along = (to - from).normalized;
        for (float at = 0f; at < length; at += dash * 2f)
            Line(from + along * at, from + along * Mathf.Min(at + dash, length), width, colour);
    }

    /// <param name="dashes">0 = a closed ring.</param>
    public void Ring(Vector2 centre, float radius, float width, int dashes, Color colour)
    {
        const int Segments = 48;
        for (int i = 0; i < Segments; i++)
        {
            if (dashes > 0 && i * dashes * 2 / Segments % 2 == 1) continue;
            Vector2 a = At(i), b = At(i + 1);
            Quad(centre + a * (radius - width / 2f), centre + a * (radius + width / 2f),
                 centre + b * (radius + width / 2f), centre + b * (radius - width / 2f), colour);
        }

        static Vector2 At(int i)
        {
            float angle = i * 2f * Mathf.PI / Segments;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }
    }

    public void ApplyTo(Mesh mesh)
    {
        mesh.Clear();
        mesh.SetVertices(_points);
        mesh.SetColors(_colours);
        mesh.SetTriangles(_indices, 0);
    }
}
