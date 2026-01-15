using NUnit.Framework;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;
using static EnumHandler;

public class SlotSkillTree : MonoBehaviour
{
    [SerializeField] SkillTreeSO _treeData;
    [SerializeField] Image _icon;
    [SerializeField] List<SkillButton> _btns = new List<SkillButton>();

    public SkillTreeSO TreeData { get => _treeData; set=> _treeData = value; }

    private void Start()
    {
        SetData(_treeData);
    }

    void SetData(SkillTreeSO data)
    {
        _treeData = data;
        if (_treeData == null) return;

        _icon.sprite = _treeData.Icon;
        for (int i = 0; i < _treeData.SkillsPerLevel.Count; i++)
        {
            SetSkillPerLevel(_treeData.SkillsPerLevel[i]);
        }
    }

    void SetSkillPerLevel(SkillTreeBtnPerLevel skillLevel)
    {
        int level = skillLevel.Level - 1;
        if (level - 1 >= _btns.Count) return;
        _btns[level].gameObject.SetActive(true);
        _btns[level].SkillData = skillLevel.skill;
    }

}
