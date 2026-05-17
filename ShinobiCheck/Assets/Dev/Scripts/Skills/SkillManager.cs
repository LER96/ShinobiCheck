using System.Collections.Generic;
using UnityEngine;

public class SkillManager : MonoBehaviour, ISkillService
{
    private Dictionary<int, SkillNodeSO> _unlockedSkills = new();
    public Dictionary<int, SkillNodeSO> UnlockedSkills => _unlockedSkills;

    private void Awake()
    {
        ServiceLocator.Register<ISkillService>(this);
    }

    private void OnDestroy()
    {
        ServiceLocator.Unregister<ISkillService>();
    }

    public List<SkillNodeSO> GetUnlockedSkills() => new(_unlockedSkills.Values);

    public bool TryUnlock(SkillNodeSO skill)
    {
        var player = ServiceLocator.Get<IPlayerService>().PlayerCharacter;
        var stats  = (PlayerSO)player.Data;

        if (stats.SkillPoints < skill.pointCost) return false;
        if (stats.currentLevel < skill.requiredLevel) return false;
        if (_unlockedSkills.ContainsKey(skill.tier)) return false;

        stats.SkillPoints -= skill.pointCost;
        _unlockedSkills.Add(skill.tier, skill);
        stats.SkillsCollected.Add(skill);
        player.Rebuild();
        return true;
    }
}