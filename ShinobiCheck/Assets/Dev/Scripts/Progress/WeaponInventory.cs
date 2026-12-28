using System.Collections.Generic;

/// <summary>Every weapon the brothers own. It belongs to both: what one learns, the other can carry too.</summary>
public class WeaponInventory
{
    private readonly List<SkillNodeSO> _weapons = new();

    public IReadOnlyList<SkillNodeSO> Weapons => _weapons;
    public bool Has(SkillNodeSO weapon) => _weapons.Contains(weapon);

    public void Add(SkillNodeSO weapon)
    {
        if (Has(weapon)) return;
        _weapons.Add(weapon);
        _weapons.Sort((a, b) => a.id.CompareTo(b.id));       // always in the same order, whoever learned it first
    }
}
