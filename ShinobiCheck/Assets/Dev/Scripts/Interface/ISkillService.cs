using UnityEngine;
using System.Collections.Generic;
using static Constants;

public interface ISkillService
{
    bool TryUnlock(SkillNodeSO skill);
    List<SkillNodeSO> GetUnlockedSkills();

    // Has this exact skill been bought?
    bool IsUnlocked(SkillNodeSO skill);

    // Current state of a node (for the hex tree colouring + preview).
    SkillNodeState Evaluate(SkillNodeSO skill);
}
