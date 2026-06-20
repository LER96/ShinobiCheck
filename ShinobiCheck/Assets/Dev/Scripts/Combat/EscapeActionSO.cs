using UnityEngine;
using static EnumHandler;

/// <summary>
/// The player's "try to escape" action: throw a smoke bomb to blind nearby enemies
/// and attempt to flee. Higher Stealth = higher chance to evade.
/// Create via: Assets > Create > ScriptableObject > Combat > Escape.
/// </summary>
[CreateAssetMenu(fileName = "Escape Smoke Bomb", menuName = "ScriptableObject/Combat/Escape")]
public class EscapeActionSO : CombatActionSO
{
    [Header("Escape Odds")]
    [Range(0f, 1f)] public float baseEvadeChance = 0.25f;
    [Tooltip("Evade chance added per point of the user's Stealth stat.")]
    public float stealthScale = 0.05f;
    [Range(0f, 1f)] public float maxEvadeChance = 0.95f;

    /// <summary>The chance the player would evade right now (for HUD preview).</summary>
    public float EvadeChanceFor(Character user)
        => Mathf.Clamp(baseEvadeChance + user.Stealth * stealthScale, 0f, maxEvadeChance);

    public override bool Execute(Character user, GridTile targetTile)
    {
        // Smoke always blinds enemies caught in the cloud around the player.
        GridTile center = user.CharacterTile;
        foreach (GridTile tile in AffectedTiles(center))
        {
            if (tile.CharacterTile is BaseEnemy enemy && applyStatus != StatusType.None)
                enemy.ApplyStatus(applyStatus, statusDuration);
        }

        float chance = EvadeChanceFor(user);
        bool evaded = Random.value <= chance;

        if (evaded && CombatManager.Instance != null)
            CombatManager.Instance.EndCombat(true); // player slips away, combat ends

        // The smoke is thrown either way; only the getaway depends on stealth.
        return true;
    }
}
