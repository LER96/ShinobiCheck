using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The player's equipped weapons and skills, plus runtime cooldown tracking and
/// the "currently selected" action. Lives on the Player GameObject.
/// Cooldowns are tracked here (not on the SO) because SOs are shared assets.
/// </summary>
public class PlayerLoadout : MonoBehaviour
{
    [Header("Weapons")]
    [Tooltip("The basic, always-available weapon (Wakizashi). Free, no targeting needed.")]
    [SerializeField] private CombatActionSO _defaultWeapon;
    [SerializeField] private List<CombatActionSO> _weapons = new List<CombatActionSO>();

    [Header("Skills")]
    [SerializeField] private List<CombatActionSO> _skills = new List<CombatActionSO>();

    [Header("Escape")]
    [SerializeField] private EscapeActionSO _escape;

    private Player _player;
    private CombatActionSO _selected;
    private readonly Dictionary<CombatActionSO, int> _cooldowns = new Dictionary<CombatActionSO, int>();

    public IReadOnlyList<CombatActionSO> Weapons => _weapons;
    public IReadOnlyList<CombatActionSO> Skills => _skills;
    public EscapeActionSO Escape => _escape;
    public CombatActionSO DefaultWeapon => _defaultWeapon;
    public CombatActionSO Selected => _selected;

    private void Awake()
    {
        _player = GetComponent<Player>();

        // Make sure the default weapon is part of the weapon list and starts selected.
        if (_defaultWeapon != null && !_weapons.Contains(_defaultWeapon))
            _weapons.Insert(0, _defaultWeapon);
        _selected = _defaultWeapon;
    }

    #region Cooldowns

    public int CooldownLeft(CombatActionSO action)
        => action != null && _cooldowns.TryGetValue(action, out int v) ? v : 0;

    public bool IsReady(CombatActionSO action)
        => action != null && CooldownLeft(action) <= 0;

    /// <summary>Count every cooldown down by one. Call at the end of the player's turn.</summary>
    public void TickCooldowns()
    {
        if (_cooldowns.Count == 0) return;
        List<CombatActionSO> keys = new List<CombatActionSO>(_cooldowns.Keys);
        foreach (CombatActionSO k in keys)
        {
            _cooldowns[k]--;
            if (_cooldowns[k] <= 0) _cooldowns.Remove(k);
        }
    }

    #endregion

    #region Selection & Use

    public void Select(CombatActionSO action)
    {
        if (action == null || !IsReady(action)) return;
        _selected = action;
    }

    public bool RequiresTargeting(CombatActionSO action)
        => action != null && action != _defaultWeapon;

    /// <summary>
    /// Fire the selected action at the chosen tile. Charges energy, starts the cooldown,
    /// then reverts the selection to the default weapon. Returns true if it fired.
    /// </summary>
    public bool UseSelectedOn(GridTile targetTile)
    {
        if (_selected == null || _player == null) return false;
        if (!IsReady(_selected)) return false;

        // UseEnergy takes a delta (negative spends); returns false if it can't afford it.
        if (_selected.energyCost > 0 && !_player.UseEnergy(-_selected.energyCost))
            return false;

        bool fired = _selected.Execute(_player, targetTile);
        if (fired && _selected.cooldown > 0)
        {
            // +1 so the end-of-turn tick lands the cooldown at exactly 'cooldown' turns.
            _cooldowns[_selected] = _selected.cooldown + 1;
        }

        _selected = _defaultWeapon; // back to the basic attack after a special action
        return fired;
    }

    /// <summary>Throw the smoke bomb and try to flee (Stealth-based).</summary>
    public void TryEscape()
    {
        if (_escape == null || _player == null) return;
        if (!IsReady(_escape)) return;
        if (_escape.energyCost > 0 && !_player.UseEnergy(-_escape.energyCost)) return;

        _escape.Execute(_player, _player.CharacterTile);
        if (_escape.cooldown > 0)
            _cooldowns[_escape] = _escape.cooldown + 1;
    }

    #endregion
}
