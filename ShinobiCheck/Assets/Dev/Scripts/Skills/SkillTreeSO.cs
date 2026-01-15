using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;
using static EnumHandler;

[CreateAssetMenu (fileName ="Skill Tree", menuName ="ScriptableObject/Skill/Tree")]
public class SkillTreeSO : ScriptableObject
{
    public Sprite Icon;
    [SerializeField] List<SkillTreeBtnPerLevel> _skillsPerLevel = new List<SkillTreeBtnPerLevel>();

    public List<SkillTreeBtnPerLevel> SkillsPerLevel => _skillsPerLevel;
}
