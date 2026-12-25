using System.Collections.Generic;
using UnityEngine;
using static Constants;

/// <summary>
/// Draws the combat turn-order bar (player + active enemies) and highlights whose
/// turn it is. Driven entirely by Core/CombatManager via EventBus, so it has no
/// hard reference to the combat logic.
/// Wire a TurnOrderSlotUI prefab under a horizontal layout container.
/// </summary>
public class CombatTurnOrderHUD : MonoBehaviour
{
    [SerializeField] private TurnOrderSlotUI _slotPrefab;
    [SerializeField] private Transform _slotContainer;
    [SerializeField] private GameObject _root;   // wrapper toggled on/off with combat
    [SerializeField] private int _maxSlots = 8;
    [SerializeField] private ShinobiThemeSO _theme;

    private readonly List<TurnOrderSlotUI> _slots = new();
    private Character _active;

    private void OnEnable()
    {
        EventBus.Register(COMBAT_STARTED, OnCombatStarted);
        EventBus.Register(COMBAT_ENDED, OnCombatEnded);
        EventBus.Register(COMBAT_TURN_ORDER_CHANGED, Refresh);
        EventBus.Register<Character>(COMBAT_ACTIVE_COMBATANT, OnActiveChanged);
    }

    private void OnDisable()
    {
        EventBus.Unregister(COMBAT_STARTED, OnCombatStarted);
        EventBus.Unregister(COMBAT_ENDED, OnCombatEnded);
        EventBus.Unregister(COMBAT_TURN_ORDER_CHANGED, Refresh);
        EventBus.Unregister<Character>(COMBAT_ACTIVE_COMBATANT, OnActiveChanged);
    }

    private void Start()
    {
        if (_root != null) _root.SetActive(false);
    }

    private void OnCombatStarted()
    {
        if (_root != null) _root.SetActive(true);
        Refresh();
    }

    private void OnCombatEnded()
    {
        _active = null;
        if (_root != null) _root.SetActive(false);
    }

    private void OnActiveChanged(Character combatant)
    {
        _active = combatant;
        Refresh();
    }

    private void Refresh()
    {
        if (!ServiceLocator.TryGet<ICombatService>(out var combat)) return;
        if (combat is not CombatManager cm) return;

        List<Character> order = cm.BuildTurnOrder();
        int shown = Mathf.Min(order.Count, _maxSlots);
        EnsureSlots(shown);

        for (int i = 0; i < _slots.Count; i++)
        {
            if (i < shown)
                _slots[i].Bind(order[i], order[i] == _active, i % 2 == 0, _theme);
            else
                _slots[i].gameObject.SetActive(false);
        }
    }

    private void EnsureSlots(int count)
    {
        while (_slots.Count < count)
            _slots.Add(Instantiate(_slotPrefab, _slotContainer));
    }
}
