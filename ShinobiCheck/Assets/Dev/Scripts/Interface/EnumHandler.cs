using UnityEngine;

public class EnumHandler
{
    public enum BehaviourState { Running, Success, Failure };
    public enum TileType
    {
        Active,
        Inactive,
        Hover,
        Selected,
        Path,
        Occupied,
        Walkable,
        Block,
        PlayerStart,
        EnemyStart
    }
    
    public enum EnemyState { Patrol, Suspicion, Combat }

    public enum SkillType { Radar, Sight, Energy, Mobility, Stealth, Control }

    [System.Serializable]
    public struct PlayerXpPerLevel
    {
        public int level;
        public int xp;
    }

    [System.Serializable]
    public struct SkillTreeBtnPerLevel
    {
        public int Level;
        public SkillNodeSO skill;
    }
}
