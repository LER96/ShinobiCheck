using UnityEngine;
using System.Collections.Generic;

public interface ISkillService
{
    bool TryUnlock(SkillNodeSO skill);
    List<SkillNodeSO> GetUnlockedSkills();
}
