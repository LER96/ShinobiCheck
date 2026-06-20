using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// A single weapon/skill button in the ability bar. Shows icon, energy cost,
/// cooldown, and a selected highlight. Clicking selects the action.
/// </summary>
public class AbilityButtonUI : MonoBehaviour
{
    [SerializeField] private Image _icon;
    [SerializeField] private Image _selectedFrame;
    [SerializeField] private TMP_Text _nameLabel;
    [SerializeField] private TMP_Text _costLabel;
    [SerializeField] private GameObject _cooldownOverlay;
    [SerializeField] private TMP_Text _cooldownLabel;
    [SerializeField] private Button _button;

    private CombatActionSO _action;
    private PlayerLoadout _loadout;

    public void Bind(CombatActionSO action, PlayerLoadout loadout)
    {
        _action = action;
        _loadout = loadout;

        if (_icon != null && action.icon != null) _icon.sprite = action.icon;
        if (_nameLabel != null) _nameLabel.text = action.actionName;
        if (_costLabel != null) _costLabel.text = action.energyCost > 0 ? $"{action.energyCost} EN" : "";

        if (_button != null)
        {
            _button.onClick.RemoveListener(OnClick);
            _button.onClick.AddListener(OnClick);
        }
        Refresh();
    }

    private void OnClick()
    {
        if (_loadout == null || _action == null) return;
        _loadout.Select(_action);
        AbilityBarUI.NotifySelectionChanged();
    }

    public void Refresh()
    {
        if (_loadout == null || _action == null) return;

        int cd = _loadout.CooldownLeft(_action);
        bool ready = cd <= 0;

        if (_cooldownOverlay != null) _cooldownOverlay.SetActive(!ready);
        if (_cooldownLabel != null) _cooldownLabel.text = ready ? "" : cd.ToString();
        if (_selectedFrame != null) _selectedFrame.enabled = _loadout.Selected == _action;
        if (_button != null) _button.interactable = ready;
    }
}
