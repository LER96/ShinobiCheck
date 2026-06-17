using UnityEngine;
using static Constants;

[CreateAssetMenu(fileName = "NewSkill", menuName = "ScriptableObject/SkillNode")]
public class SkillNodeSO : ScriptableObject
{
    [Header("Skill Core")] 
    public int id;
    public string skillName;
    public SkillType tree;
    public int tier; // 1-5
    public int pointCost = 1;
    public int requiredLevel;
    public SkillNodeSO parent;

    [Header("Main Skill")]
    public SkillEffectSO effect; // Drag the logic SO here

    [Header("Visual")]
    public Sprite icon;
    [TextArea] public string description;
    
    [Header("Combat Data")]
    public int staminaCost; // How much energy/stamina this attack consumes
    public float combatDamageModifier = 1.0f;
}
