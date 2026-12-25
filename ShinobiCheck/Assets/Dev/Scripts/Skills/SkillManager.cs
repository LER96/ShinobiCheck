using System.Collections.Generic;
using UnityEngine;
using static Constants;

/// <summary>Reads and buys skills for the brother in control. Each brother owns his own list.</summary>
public class SkillManager : MonoBehaviour, ISkillService
{
    private void Awake() => ServiceLocator.Register<ISkillService>(this);

    private void OnDestroy() => ServiceLocator.Unregister<ISkillService>();

    private static Player ActiveBrother =>
        ServiceLocator.TryGet<IPartyService>(out var party) ? party.Active : null;

    public List<SkillNodeSO> GetUnlockedSkills()
    {
        Player brother = ActiveBrother;
        return brother ? new List<SkillNodeSO>(brother.Progress.skills) : new List<SkillNodeSO>();
    }

    public bool IsUnlocked(SkillNodeSO skill)
    {
        Player brother = ActiveBrother;
        return skill && brother && brother.Progress.skills.Contains(skill);
    }

    public SkillNodeState Evaluate(SkillNodeSO skill)
    {
        Player brother = ActiveBrother;
        if (!skill || !brother) return SkillNodeState.NeedsLevel;
        if (IsUnlocked(skill))  return SkillNodeState.Owned;

        // Order = the colour priority shown on the node.
        PlayerProgress progress = brother.Progress;
        if (skill.parent && !IsUnlocked(skill.parent))  return SkillNodeState.NeedsParent;
        if (progress.level < skill.requiredLevel)       return SkillNodeState.NeedsLevel;
        if (progress.skillPoints < skill.pointCost)     return SkillNodeState.NeedsPoints;
        return SkillNodeState.Available;
    }

    public bool TryUnlock(SkillNodeSO skill)
    {
        if (Evaluate(skill) != SkillNodeState.Available) return false;

        Player brother = ActiveBrother;
        brother.Progress.skillPoints -= skill.pointCost;
        brother.Progress.skills.Add(skill);
        brother.Rebuild();

        EventBus.Trigger(SKILL_UNLOCKED); // refresh every node + connector + header
        return true;
    }
}
