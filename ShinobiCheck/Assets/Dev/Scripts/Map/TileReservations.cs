using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tracks which tiles enemies have claimed for the current movement step, so two
/// enemies planning in the same turn can't both walk onto the same tile.
///
/// A claim is made when an enemy commits to a step and released when that move
/// completes (or the enemy dies). Occupancy via GridTile.CharacterTile is only
/// rebuilt at SetBoard, which is too late to stop a same-turn collision — this
/// bridges that gap.
///
/// No scene object or registration needed; it's cleared automatically on Play.
/// </summary>
public static class TileReservations
{
    private static readonly Dictionary<GridTile, BaseEnemy> _claims = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => _claims.Clear();

    /// <summary>True if the tile is claimed by someone other than <paramref name="asker"/>.</summary>
    public static bool IsReserved(GridTile tile, BaseEnemy asker)
        => tile != null && _claims.TryGetValue(tile, out var owner) && owner != asker;

    /// <summary>Claim a tile. Fails only if another enemy already holds it.</summary>
    public static bool TryReserve(GridTile tile, BaseEnemy by)
    {
        if (tile == null) return false;
        if (_claims.TryGetValue(tile, out var owner) && owner != by) return false;
        _claims[tile] = by;
        return true;
    }

    /// <summary>Release a single tile's claim (call when the move into it completes).</summary>
    public static void Release(GridTile tile)
    {
        if (tile != null) _claims.Remove(tile);
    }

    /// <summary>Release every claim held by an enemy (defensive: interrupted moves, death).</summary>
    public static void ReleaseFor(BaseEnemy enemy)
    {
        if (enemy == null) return;
        var stale = new List<GridTile>();
        foreach (var kvp in _claims)
            if (kvp.Value == enemy) stale.Add(kvp.Key);
        foreach (var t in stale) _claims.Remove(t);
    }

    public static void Clear() => _claims.Clear();
}