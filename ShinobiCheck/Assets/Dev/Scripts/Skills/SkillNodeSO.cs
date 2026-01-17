using UnityEngine;
using static EnumHandler;

[CreateAssetMenu(fileName = "NewSkill", menuName = "ScriptableObject/SkillNode")]
public class SkillNodeSO : ScriptableObject
{
    [Header("Skill Core")]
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
}
