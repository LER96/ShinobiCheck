using UnityEngine;

public class Constants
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

    public enum SkillType { Radar, Sight, Energy, HP , Mobility, Stealth, Control }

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
    
    
    public const string PLAYER_GAIN_XP= "gain Xp";
    
    public const string GAME_PLAYER_TURN = "Player's Turn";
    public const string GAME_ENEMY_TURN="Enemy's Turn";
    
    public const string CAMERA_SET_TARGET= "Camera Target";
}
