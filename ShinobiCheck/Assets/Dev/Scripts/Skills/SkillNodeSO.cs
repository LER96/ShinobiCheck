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
    [Tooltip("One Japanese character, painted beside the name in the attack list.")]
    public string glyph = "術";
    
    [Header("Combat Data")]
    public int staminaCost; // How much energy/stamina this attack consumes
    public float combatDamageModifier = 1.0f;
    [Tooltip("True = a weapon (Wakizashi, Katana, Kunai...). False = a skill (Lightning Slash, Fire Bomb...). Used to group the combat ability bar.")]
    public bool isWeapon;

    [Header("Status Effect (crowd control)")]
    [Tooltip("Status inflicted on enemies. Blind = their next attacks miss; Stun = they skip their turn.")]
    public StatusType appliesStatus = StatusType.None;
    [Tooltip("How many enemy phases the status lasts.")]
    public int statusTurns;

    [Header("Weapon")]
    [Tooltip("How many more enemies the blow hits besides the target.")]
    public int extraTargets;

    // No damage and a status effect: it lands on every enemy, so there is no target to pick.
    public bool HitsEveryone => combatDamageModifier <= 0f && appliesStatus != StatusType.None;
}
