using UnityEngine;
using System.Collections.Generic;

public class SkillManager : MonoBehaviour
{
    public static SkillManager Instance;

    // Store which skill is chosen for each Tier (1-5)
    private Dictionary<int, SkillNodeSO> _unlockedSkills = new Dictionary<int, SkillNodeSO>();

    public Dictionary<int, SkillNodeSO> UnlockedSkills => _unlockedSkills;

    void Awake() => Instance = this;

    public List<SkillNodeSO> GetUnlockedSkills() => new List<SkillNodeSO>(_unlockedSkills.Values);

    public bool TryUnlock(SkillNodeSO skill)
    {
        Player player = PlayerManager.Instance.PlayerCharacter;
        PlayerSO stats = (PlayerSO) player.Data;

        if (stats.SkillPoints >= skill.pointCost && stats.currentLevel >= skill.requiredLevel && !_unlockedSkills.ContainsKey(skill.tier))
        {
            stats.SkillPoints -= skill.pointCost;
            _unlockedSkills.Add(skill.tier, skill);
            stats.SkillsCollected.Add(skill);
            player.Rebuild(); // Immediately update the player
            return true;
        }
        return false;
    }
}