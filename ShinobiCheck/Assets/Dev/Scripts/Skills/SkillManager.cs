using System.Collections.Generic;
using UnityEngine;
using static Constants;

public class SkillManager : MonoBehaviour, ISkillService
{
    // Branching tree: own many nodes, gated by parent prerequisites (not one-per-tier).
    private readonly HashSet<SkillNodeSO> _unlocked = new();
    public IReadOnlyCollection<SkillNodeSO> UnlockedSkills => _unlocked;

    private void Awake()
    {
        ServiceLocator.Register<ISkillService>(this);
    }

    private void OnDestroy()
    {
        ServiceLocator.Unregister<ISkillService>();
    }

    public List<SkillNodeSO> GetUnlockedSkills() => new(_unlocked);

    public bool IsUnlocked(SkillNodeSO skill) => skill != null && _unlocked.Contains(skill);

    public SkillNodeState Evaluate(SkillNodeSO skill)
    {
        if (skill == null) return SkillNodeState.NeedsLevel;
        if (IsUnlocked(skill)) return SkillNodeState.Owned;

        if (!ServiceLocator.TryGet<IPlayerService>(out var ps) || ps.PlayerCharacter == null)
            return SkillNodeState.NeedsLevel;

        var stats = (PlayerSO)ps.PlayerCharacter.Data;

        // Order = the colour priority shown on the node.
        if (skill.parent != null && !IsUnlocked(skill.parent)) return SkillNodeState.NeedsParent;
        if (stats.currentLevel < skill.requiredLevel)          return SkillNodeState.NeedsLevel;
        if (stats.SkillPoints < skill.pointCost)               return SkillNodeState.NeedsPoints;
        return SkillNodeState.Available;
    }

    public bool TryUnlock(SkillNodeSO skill)
    {
        if (skill == null) return false;
        if (IsUnlocked(skill)) return false;

        var player = ServiceLocator.Get<IPlayerService>().PlayerCharacter;
        var stats  = (PlayerSO)player.Data;

        if (stats.SkillPoints < skill.pointCost) return false;
        if (stats.currentLevel < skill.requiredLevel) return false;
        if (skill.parent != null && !IsUnlocked(skill.parent)) return false; // branch prerequisite

        stats.SkillPoints -= skill.pointCost;
        _unlocked.Add(skill);
        stats.SkillsCollected.Add(skill);
        player.Rebuild();

        EventBus.Trigger(SKILL_UNLOCKED); // refresh every node + connector + header
        return true;
    }
}
