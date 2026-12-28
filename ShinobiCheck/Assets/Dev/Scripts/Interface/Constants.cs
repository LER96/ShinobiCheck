using UnityEngine;

public class Constants
{
    public enum BehaviourState { Running, Success, Failure }
    public enum TileType
    {
        Active, Inactive, Hover, Selected,
        Path, Occupied, Walkable, Block, PlayerStart, EnemyStart
    }
    public enum EnemyState { Patrol, Suspicion, Combat }
    public enum SkillType { Radar, Sight, Energy, HP, Mobility, Stealth, Control, Attack }

    // Visual/logical state of a node in the skill tree.
    public enum SkillNodeState { Owned, Available, NeedsParent, NeedsLevel, NeedsPoints }

    // Which brother a spawn / save slot refers to.
    public enum BrotherId { Light, Shadow }

    // Combat crowd-control statuses.
    public enum StatusType { None, Blind, Stun }

    // How a fight finished. Only PlayerDefeated ends the run.
    public enum CombatOutcome { EnemiesDefeated, Escaped, PlayerDefeated }

    [System.Serializable]
    public struct PlayerXpPerLevel { public int level; public int xp; }

    [System.Serializable]
    public struct SkillTreeBtnPerLevel { public int Level; public SkillNodeSO skill; }

    // Camera
    public const string CAMERA_SET_TARGET   = "Camera Target";
    public const string COMBAT_FRAME_TARGET = "Combat Frame Target";

    // Turns
    public const string GAME_PLAYER_TURN = "Player's Turn";
    public const string GAME_ENEMY_TURN  = "Enemy's Turn";
    public const string TURN_PHASE_CHANGED = "Turn Phase Changed";   // Action<TurnPhase>

    // Characters
    public const string CHARACTER_JOIN = "Character Join";
    public const string CHARACTER_DIE  = "Character Die";
    public const string CHARACTER_STATS_CHANGED = "Character Stats Changed";  // Action<Character>

    // HUD
    public const string HUD_BIND_CHARACTER = "HUD Bind Character";            // Action<Character>

    // Party
    public const string PARTY_ACTIVE_CHANGED = "Party Active Changed";        // Action<Player>

    // Player
    public const string PLAYER_GAIN_XP       = "Gain XP";
    public const string PLAYER_LEVELED_UP    = "Player Leveled Up";
    public const string PLAYER_SKILL_CHANGED = "Skill Changed";

    public const string SKILL_UNLOCKED= "Skill Unlocked";        // signal
    public const string SKILL_FOCUSED = "Skill Focused";         // Action<SkillNodeSO>

    // Map
    public const string MAP_READY = "Map Ready";
    public const string MAP_BOARD_SET = "Map Board Set";         // signal: tiles, moves and sight are up to date
    public const string MAP_MOVE_HOVERED = "Map Move Hovered";   // Action<GridTile> — null when the mouse leaves

    // Mission
    public const string BROTHER_CAUGHT  = "Brother Caught";   // Action<Player> — an enemy's meter for him filled up
    public const string MISSION_CHANGED = "Mission Changed";  // signal: turns or objectives

    // Level lifecycle
    public const string LEVEL_LOADED   = "Level Loaded";    // Action<LevelSO> — grid built, everyone spawned
    public const string LEVEL_UNLOADED = "Level Unloaded";  // signal

    // Game state
    public const string GAME_STATE_CHANGED = "Game State Changed";

    // Combat HUD (turn order)
    public const string COMBAT_STARTED            = "Combat Started";            // signal
    public const string COMBAT_ENDED              = "Combat Ended";              // signal
    public const string COMBAT_TURN_ORDER_CHANGED = "Combat Turn Order Changed"; // signal
    public const string COMBAT_ACTIVE_COMBATANT   = "Combat Active Combatant";   // Action<Character>
    public const string COMBAT_RESULT             = "Combat Result";             // Action<CombatOutcome>
}