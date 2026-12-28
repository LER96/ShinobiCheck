using System;
using System.Collections.Generic;
using System.Linq;
using static Constants;

/// <summary>
/// One brother's live level, XP, stats and skills. It starts as a copy of his PlayerSO, so nothing
/// earned while playing is written back into the asset or shared with his brother. CampaignService
/// keeps it from one level to the next.
/// </summary>
[Serializable]
public class PlayerProgress
{
    public int level;
    public int xp;
    public int skillPoints;
    public int statPoints;
    public int smokeBombs;
    public int stealth;
    public int radarRadius;
    public List<SkillNodeSO> skills;
    /// <summary>The weapons he takes along, one for each slot. An empty slot is null.</summary>
    [NonSerialized] public readonly SkillNodeSO[] carried = new SkillNodeSO[WeaponSlots];
    public readonly BrotherStats stats;

    public const int WeaponSlots = 3;

    private readonly WeaponInventory _inventory;
    private readonly int _smokeBombsPerMission;
    private readonly List<PlayerXpPerLevel> _xpPerLevel;

    /// <param name="inventory">Shared with his brother.</param>
    public PlayerProgress(PlayerSO start, WeaponInventory inventory = null)
    {
        _inventory  = inventory ?? new WeaponInventory();
        level       = start.StartLevel;
        xp          = start.StartXP;
        skillPoints = start.StartSkillPoints;
        smokeBombs  = _smokeBombsPerMission = start.StartSmokeBombs;
        stealth     = start.StartStealth;
        radarRadius = start.RadarRadius;
        skills      = new List<SkillNodeSO>(start.StartSkills);
        _xpPerLevel = start.XpPerLevels;
        stats       = new BrotherStats(start.StatRules);
        foreach (SkillNodeSO weapon in skills.Where(s => s && s.isWeapon)) AddWeapon(weapon);
    }

    /// <summary>XP this level needs, or 0 at the highest level.</summary>
    public int XpForNextLevel => level - 1 < _xpPerLevel.Count ? _xpPerLevel[level - 1].xp : 0;

    /// <returns>True when he went up at least one level.</returns>
    public bool AddXp(int amount)
    {
        int before = level;
        xp += amount;
        while (XpForNextLevel > 0 && xp >= XpForNextLevel)
        {
            xp -= XpForNextLevel;
            level++;
            skillPoints++;
            statPoints++;
        }
        return level > before;
    }

    /// <summary>What he can attack with: the weapons he carries, and every technique he knows.</summary>
    public IEnumerable<SkillNodeSO> Attacks => carried.Where(w => w).Concat(skills.Where(s => s && s.tree == SkillType.Attack && !s.isWeapon));

    /// <summary>Puts a weapon from the inventory in a slot. If he already carries it, the two slots trade places.</summary>
    public void Carry(int slot, SkillNodeSO weapon)
    {
        if (!_inventory.Has(weapon)) return;
        int before = Array.IndexOf(carried, weapon);
        if (before >= 0) carried[before] = carried[slot];
        carried[slot] = weapon;
    }

    /// <summary>Empties a slot. He never goes without any weapon.</summary>
    public bool PutBack(int slot)
    {
        if (!carried[slot] || carried.Count(w => w) == 1) return false;
        carried[slot] = null;
        return true;
    }

    /// <summary>For a level that allows fewer weapons: closes the gaps, then drops what doesn't fit.</summary>
    public void CarryAtMost(int limit)
    {
        SkillNodeSO[] kept = carried.Where(w => w).Take(limit).ToArray();
        for (int i = 0; i < carried.Length; i++) carried[i] = i < kept.Length ? kept[i] : null;
    }

    private void AddWeapon(SkillNodeSO weapon)
    {
        _inventory.Add(weapon);
        int free = Array.IndexOf(carried, null);
        if (free >= 0) Carry(free, weapon);
    }

    public void BeginMission() => smokeBombs = _smokeBombsPerMission;

    public bool CanRaise(StatType stat) => statPoints > 0 && !stats.IsFull(stat);

    public bool Raise(StatType stat)
    {
        if (!CanRaise(stat)) return false;
        statPoints--;
        stats.Add(stat, 1);
        return true;
    }

    public void TakeBack(StatType stat)
    {
        if (stats[stat] == 0) return;
        statPoints++;
        stats.Add(stat, -1);
    }

    // A skill further up the same branch includes the ones it builds on.
    private bool Knows(SkillNodeSO skill)
    {
        if (_inventory.Has(skill)) return true;              // his brother may have learned it
        foreach (SkillNodeSO owned in skills)
            for (SkillNodeSO s = owned; s; s = s.parent)
                if (s == skill) return true;
        return false;
    }

    /// <summary>Whether he can learn this skill now, and if not, what is missing.</summary>
    public SkillNodeState Evaluate(SkillNodeSO skill)
    {
        if (Knows(skill))                                     return SkillNodeState.Owned;
        if (skill.parent && !Knows(skill.parent))             return SkillNodeState.NeedsParent;
        if (level < skill.requiredLevel)                      return SkillNodeState.NeedsLevel;
        if (skillPoints < skill.pointCost)                    return SkillNodeState.NeedsPoints;
        return SkillNodeState.Available;
    }

    public bool Learn(SkillNodeSO skill)
    {
        if (Evaluate(skill) != SkillNodeState.Available) return false;
        skillPoints -= skill.pointCost;
        skills.Add(skill);
        if (skill.isWeapon) AddWeapon(skill);
        return true;
    }
}
