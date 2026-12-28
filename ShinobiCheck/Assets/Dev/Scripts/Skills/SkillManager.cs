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
        return brother.Progress.Evaluate(skill);
    }

    public bool TryUnlock(SkillNodeSO skill)
    {
        Player brother = ActiveBrother;
        if (!skill || !brother || !brother.Progress.Learn(skill)) return false;
        brother.Rebuild();

        EventBus.Trigger(SKILL_UNLOCKED); // refresh every node + connector + header
        return true;
    }
}
