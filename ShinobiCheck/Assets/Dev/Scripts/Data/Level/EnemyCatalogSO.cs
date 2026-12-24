using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Maps the archetype ids designers type in the sheet ("pawn_t1", "pawn_t4")
/// to the actual enemy data assets. Lives in the project, not the scene, so
/// the importer can resolve ids at bake time — a typo becomes a console error
/// during import instead of a null-ref halfway through a playtest.
/// </summary>
[CreateAssetMenu(fileName = "EnemyCatalog", menuName = "ScriptableObject/Enemy/Catalog")]
public class EnemyCatalogSO : ScriptableObject
{
    [SerializeField] private List<BaseEnemySO> _archetypes = new();

    [Tooltip("Used when a sheet cell names no archetype (plain 'E1' instead of 'E1:pawn_t1').")]
    [SerializeField] private BaseEnemySO _fallback;

    public IReadOnlyList<BaseEnemySO> Archetypes => _archetypes;
    public BaseEnemySO Fallback => _fallback;

    public bool TryResolve(string archetypeId, out BaseEnemySO archetype)
    {
        if (string.IsNullOrWhiteSpace(archetypeId))
        {
            archetype = _fallback;
            return archetype != null;
        }

        foreach (BaseEnemySO candidate in _archetypes)
        {
            if (candidate == null) continue;
            if (string.Equals(candidate.ID, archetypeId, System.StringComparison.OrdinalIgnoreCase))
            {
                archetype = candidate;
                return true;
            }
        }

        archetype = null;
        return false;
    }

    /// <summary>Every id the sheet is allowed to use — for error messages.</summary>
    public string KnownIds()
    {
        var ids = new List<string>();
        foreach (BaseEnemySO archetype in _archetypes)
            if (archetype != null) ids.Add(archetype.ID);
        return ids.Count == 0 ? "(catalog is empty)" : string.Join(", ", ids);
    }
}
