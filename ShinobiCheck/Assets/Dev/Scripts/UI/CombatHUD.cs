using System.Collections.Generic;
using UnityEngine;
using TMPro;

/// <summary>
/// Draws the combat turn-order bar and highlights whose turn it is.
/// Pool a TurnOrderSlotUI prefab under a horizontal layout container.
/// </summary>
public class CombatHUD : MonoBehaviour
{
    [SerializeField] private TurnOrderSlotUI _slotPrefab;
    [SerializeField] private Transform _slotContainer;
    [SerializeField] private TMP_Text _roundLabel;
    [SerializeField] private GameObject _root; // optional wrapper hidden when combat ends
    [SerializeField] private int _maxSlots = 8;

    private readonly List<TurnOrderSlotUI> _slots = new List<TurnOrderSlotUI>();

    private void OnEnable()
    {
        CombatManager.OnTurnOrderChanged += Refresh;
        CombatManager.OnTurnStarted += HandleTurnStarted;
        CombatManager.OnRoundChanged += HandleRoundChanged;
        CombatManager.OnCombatEnded += HandleCombatEnded;
    }

    private void OnDisable()
    {
        CombatManager.OnTurnOrderChanged -= Refresh;
        CombatManager.OnTurnStarted -= HandleTurnStarted;
        CombatManager.OnRoundChanged -= HandleRoundChanged;
        CombatManager.OnCombatEnded -= HandleCombatEnded;
    }

    private void HandleTurnStarted(Character c) => Refresh();
    private void HandleRoundChanged(int round)
    {
        if (_roundLabel != null) _roundLabel.text = $"Round {round}";
    }
    private void HandleCombatEnded()
    {
        if (_root != null) _root.SetActive(false);
    }

    private void Refresh()
    {
        if (CombatManager.Instance == null) return;
        if (_root != null) _root.SetActive(CombatManager.Instance.InCombat);

        IReadOnlyList<Character> order = CombatManager.Instance.TurnOrder;
        Character current = CombatManager.Instance.CurrentActor;

        int shown = Mathf.Min(order.Count, _maxSlots);
        EnsureSlots(shown);

        for (int i = 0; i < _slots.Count; i++)
        {
            if (i < shown)
                _slots[i].Bind(order[i], order[i] == current);
            else
                _slots[i].gameObject.SetActive(false);
        }
    }

    private void EnsureSlots(int count)
    {
        while (_slots.Count < count)
        {
            TurnOrderSlotUI slot = Instantiate(_slotPrefab, _slotContainer);
            _slots.Add(slot);
        }
    }
}
