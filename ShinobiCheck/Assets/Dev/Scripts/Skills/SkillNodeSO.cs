using UnityEngine;
using static EnumHandler;

[CreateAssetMenu(fileName = "NewSkill", menuName = "ScriptableObject/SkillNode")]
public class SkillNodeSO : ScriptableObject
{
    public string skillName;
    public SkillType tree;
    public int tier; // 1-5
    public int pointCost = 1;
    public int requiredLevel;

    public SkillEffectSO effect; // Drag the logic SO here

    [TextArea] public string description;
    public Sprite icon;
}
