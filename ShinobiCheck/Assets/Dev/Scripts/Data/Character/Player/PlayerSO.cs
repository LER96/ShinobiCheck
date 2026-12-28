using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using static Constants;

/// <summary>What a brother starts the game with. Never written while playing: his live values are in PlayerProgress.</summary>
[CreateAssetMenu(fileName ="PlayerData", menuName ="ScriptableObject/Player/Data")]
public class PlayerSO : CharacterSO
{
    [Header("Starting Values")]
    [FormerlySerializedAs("currentLevel")] [SerializeField] int _startLevel = 1;
    [FormerlySerializedAs("currentXP")]    [SerializeField] int _startXP;
    [FormerlySerializedAs("SkillPoints")]  [SerializeField] int _startSkillPoints;
    [FormerlySerializedAs("SmokeBombs")]   [SerializeField] int _startSmokeBombs;
    [Tooltip("Higher stealth = better chance to evade when escaping combat.")]
    [FormerlySerializedAs("Stealth")]      [SerializeField] int _startStealth;
    [FormerlySerializedAs("RadarRadius")]  [SerializeField] int _radarRadius;
    [FormerlySerializedAs("_skillCollected")] [SerializeField] List<SkillNodeSO> _startSkills = new();

    [Header("Stats")]
    [SerializeField] StatRulesSO _statRules;

    [Header("Levels")]
    [SerializeField] List<PlayerXpPerLevel> levelXPRequire = new();

    public int StartLevel       => _startLevel;
    public int StartXP          => _startXP;
    public int StartSkillPoints => _startSkillPoints;
    public int StartSmokeBombs  => _startSmokeBombs;
    public int StartStealth     => _startStealth;
    public int RadarRadius      => _radarRadius;
    public StatRulesSO StatRules => _statRules ? _statRules : CreateInstance<StatRulesSO>();   // the defaults, when none is set
    public IReadOnlyList<SkillNodeSO> StartSkills => _startSkills;
    public List<PlayerXpPerLevel> XpPerLevels => levelXPRequire;
}
