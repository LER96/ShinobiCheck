using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// One weapon/skill button in the combat ability bar.
/// </summary>
public class CombatAbilityButton : MonoBehaviour
{
    [SerializeField] private Image _icon;
    [SerializeField] private TMP_Text _nameLabel;
    [SerializeField] private TMP_Text _costLabel;
    [SerializeField] private Button _button;

    private SkillNodeSO _skill;

    public int Cost => _skill != null ? _skill.staminaCost : 0;

    public void Bind(SkillNodeSO skill, Action<SkillNodeSO> onClick)
    {
        _skill = skill;
        if (_icon != null && skill.icon != null) _icon.sprite = skill.icon;
        if (_nameLabel != null) _nameLabel.text = skill.skillName;
        if (_costLabel != null) _costLabel.text = skill.staminaCost > 0 ? $"{skill.staminaCost} SP" : "";

        if (_button != null)
        {
            _button.onClick.RemoveAllListeners();
            _button.onClick.AddListener(() => onClick?.Invoke(_skill));
        }
    }

    public void SetInteractable(bool value)
    {
        if (_button != null) _button.interactable = value;
    }
}
