using System.Collections.Generic;
using UnityEngine;
using static EnumHandler;

/// <summary>
/// Data-driven weapon or skill. One asset per item.
/// Covers single-target melee (Wakizashi, Katana), thrown/ranged (Kunai, Kyoketsu-shoge),
/// and area effects with optional status (Fire Bomb, Sand Blind, Flash Bang, Smoke).
/// Create via: Assets > Create > ScriptableObject > Combat > Action.
/// </summary>
[CreateAssetMenu(fileName = "CombatAction", menuName = "ScriptableObject/Combat/Action")]
public class CombatActionSO : ScriptableObject
{
    [Header("Identity")]
    public string actionName;
    public Sprite icon;
    [TextArea] public string description;
    public CombatActionType actionType = CombatActionType.Weapon;

    [Header("Cost & Targeting")]
    [Tooltip("Energy spent to use this action.")]
    public int energyCost = 0;
    [Tooltip("Reach in tiles (Manhattan). 1 = adjacent melee.")]
    public int range = 1;
    [Tooltip("Turns before it can be used again. 0 = no cooldown.")]
    public int cooldown = 0;
    public TargetType targeting = TargetType.SingleEnemy;

    [Header("Damage")]
    public float damage = 0f;
    [Tooltip("0 = single target. >0 = hits every tile within this radius of the target.")]
    public int areaRadius = 0;
    [Tooltip("Add the user's base AttackPower on top of 'damage'.")]
    public bool addUserAttackPower = true;

    [Header("Status On Hit")]
    public StatusType applyStatus = StatusType.None;
    [Tooltip("How many turns the inflicted status lasts.")]
    public int statusDuration = 0;

    /// <summary>Is the target tile within reach of the user?</summary>
    public virtual bool IsInRange(Character user, GridTile targetTile)
    {
        if (user == null || targetTile == null) return false;
        Vector2Int a = user.CharacterPosition;
        Vector2Int b = new Vector2Int(targetTile.TilePosition.X, targetTile.TilePosition.Y);
        int dist = Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
        return dist <= Mathf.Max(1, range);
    }

    /// <summary>
    /// Resolve the action. Returns true if it actually fired (so the caller can
    /// charge energy and start the cooldown). Energy is charged by the caller.
    /// </summary>
    public virtual bool Execute(Character user, GridTile targetTile)
    {
        GridTile center = targeting == TargetType.AreaAroundSelf || targeting == TargetType.Self
            ? user.CharacterTile
            : targetTile;

        if (center == null) return false;
        if (targeting != TargetType.AreaAroundSelf && targeting != TargetType.Self && !IsInRange(user, center))
            return false;

        bool hitSomething = false;
        foreach (GridTile tile in AffectedTiles(center))
        {
            Character victim = tile.CharacterTile;
            if (victim == null || victim == user) continue;

            if (damage > 0f)
            {
                float total = damage + (addUserAttackPower ? user.AttackPower : 0f);
                victim.TakeDamage(total);
            }
            if (applyStatus != StatusType.None)
                victim.ApplyStatus(applyStatus, statusDuration);

            hitSomething = true;
        }

        // Self / utility actions still count as "used" even if nobody was hit.
        return hitSomething || targeting == TargetType.Self || targeting == TargetType.AreaAroundSelf;
    }

    /// <summary>Every tile this action affects, given its target center.</summary>
    protected List<GridTile> AffectedTiles(GridTile center)
    {
        List<GridTile> tiles = new List<GridTile>();
        if (center == null) return tiles;

        if (areaRadius <= 0)
        {
            tiles.Add(center);
            return tiles;
        }

        TileMap map = GameManager.Instance.Map;
        Vector2Int c = new Vector2Int(center.TilePosition.X, center.TilePosition.Y);
        for (int dx = -areaRadius; dx <= areaRadius; dx++)
        {
            for (int dy = -areaRadius; dy <= areaRadius; dy++)
            {
                if (Mathf.Abs(dx) + Mathf.Abs(dy) > areaRadius) continue; // diamond AoE
                GridTile t = map.GetTile(new Vector2Int(c.x + dx, c.y + dy));
                if (t != null) tiles.Add(t);
            }
        }
        return tiles;
    }
}
