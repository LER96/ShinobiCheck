using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds the weapon and skill buttons from the player's PlayerLoadout, plus the
/// escape button. Refreshes selection/cooldown state when those change.
/// </summary>
public class AbilityBarUI : MonoBehaviour
{
    // Raised by AbilityButtonUI when the player picks a different action.
    public static Action SelectionChanged;
    public static void NotifySelectionChanged() => SelectionChanged?.Invoke();

    [SerializeField] private AbilityButtonUI _buttonPrefab;
    [SerializeField] private Transform _weaponContainer;
    [SerializeField] private Transform _skillContainer;
    [SerializeField] private Button _escapeButton;

    private PlayerLoadout _loadout;
    private readonly List<AbilityButtonUI> _buttons = new List<AbilityButtonUI>();

    private IEnumerator Start()
    {
        // Wait for the player (and its loadout) to be ready.
        while (PlayerManager.Instance == null || PlayerManager.Instance.PlayerCharacter == null)
            yield return null;

        _loadout = PlayerManager.Instance.PlayerCharacter.Loadout;
        if (_loadout == null) yield break;

        foreach (CombatActionSO weapon in _loadout.Weapons) Spawn(weapon, _weaponContainer);
        foreach (CombatActionSO skill in _loadout.Skills) Spawn(skill, _skillContainer);

        if (_escapeButton != null)
        {
            _escapeButton.onClick.RemoveListener(OnEscape);
            _escapeButton.onClick.AddListener(OnEscape);
        }
        RefreshAll();
    }

    private void OnEnable()
    {
        SelectionChanged += RefreshAll;
        CombatManager.OnTurnStarted += HandleTurnStarted;
    }

    private void OnDisable()
    {
        SelectionChanged -= RefreshAll;
        CombatManager.OnTurnStarted -= HandleTurnStarted;
    }

    private void HandleTurnStarted(Character c) => RefreshAll();
    private void OnEscape() { if (_loadout != null) _loadout.TryEscape(); }

    private void Spawn(CombatActionSO action, Transform parent)
    {
        if (action == null || _buttonPrefab == null || parent == null) return;
        AbilityButtonUI button = Instantiate(_buttonPrefab, parent);
        button.Bind(action, _loadout);
        _buttons.Add(button);
    }

    private void RefreshAll()
    {
        foreach (AbilityButtonUI button in _buttons) button.Refresh();
    }
}
