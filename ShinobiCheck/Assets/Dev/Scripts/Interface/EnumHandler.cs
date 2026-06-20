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

    public enum SkillType { Radar, Sight, Energy, Mobility, Stealth, Control }

    // --- Combat ---
    public enum CombatActionType { Weapon, Skill }

    // How an action picks its target tile.
    public enum TargetType { SingleEnemy, Tile, AreaAroundTarget, AreaAroundSelf, Self }

    // Status effects an action can inflict.
    public enum StatusType { None, Blind, Stun }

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
