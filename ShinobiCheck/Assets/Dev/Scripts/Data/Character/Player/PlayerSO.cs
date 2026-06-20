using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;
using static Constants;

[CreateAssetMenu(fileName ="PlayerData", menuName ="ScriptableObject/Player/Data")]
public class PlayerSO : CharacterSO
{
    public int RadarRadius;
    public int SkillPoints;
    public int currentXP;
    public int currentLevel;
    public int SmokeBombs;
    [Tooltip("Higher stealth = better chance to evade when escaping combat.")]
    public int Stealth;
    [SerializeField] List<PlayerXpPerLevel> levelXPRequire= new List<PlayerXpPerLevel>();
    [SerializeField] List<SkillNodeSO> _skillCollected= new List<SkillNodeSO>();

    public List<SkillNodeSO> SkillsCollected { get => _skillCollected; set=> _skillCollected = value; }
    public List<PlayerXpPerLevel> XpPerLevels => levelXPRequire;
}
