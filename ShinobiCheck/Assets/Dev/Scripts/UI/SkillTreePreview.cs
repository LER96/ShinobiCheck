using UnityEngine;
using UnityEngine.UI;
using TMPro;
using static Constants;

/// <summary>
/// The left-hand preview panel: shows the focused node's icon, name, cost,
/// description and current state. Driven by the SKILL_FOCUSED event.
/// </summary>
public class SkillTreePreview : MonoBehaviour
{
    [SerializeField] private Image _icon;
    [SerializeField] private TMP_Text _nameLabel;
    [SerializeField] private TMP_Text _costLabel;
    [SerializeField] private TMP_Text _descriptionLabel;
    [SerializeField] private TMP_Text _stateLabel;

    private void OnEnable()  => EventBus.Register<SkillNodeSO>(SKILL_FOCUSED, Show);
    private void OnDisable() => EventBus.Unregister<SkillNodeSO>(SKILL_FOCUSED, Show);

    private void Show(SkillNodeSO skill)
    {
        if (skill == null) return;

        if (_icon != null)
        {
            _icon.sprite  = skill.icon;
            _icon.enabled = skill.icon != null;
        }
        if (_nameLabel != null)        _nameLabel.text = skill.skillName;
        if (_costLabel != null)        _costLabel.text = $"{skill.pointCost} pt";
        if (_descriptionLabel != null) _descriptionLabel.text = skill.description;

        if (_stateLabel != null && ServiceLocator.TryGet<ISkillService>(out var skills))
        {
            _stateLabel.text = skills.Evaluate(skill) switch
            {
                SkillNodeState.Owned       => "Owned",
                SkillNodeState.Available   => "Available",
                SkillNodeState.NeedsParent => "Requires the previous skill",
                SkillNodeState.NeedsLevel  => $"Requires level {skill.requiredLevel}",
                SkillNodeState.NeedsPoints => "Not enough points",
                _                          => "",
            };
        }
    }
}
