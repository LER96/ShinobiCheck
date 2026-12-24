using System.Collections.Generic;
using UnityEngine;
using static Constants;

/// <summary>
/// Owns the brothers and the active-control handoff. Replaces PlayerManager.
///
/// Switching is free and unlimited within the player phase — it is a control
/// affordance, not a tactical resource. Taxing it would penalise using both
/// brothers, which is the whole point of having two.
/// </summary>
public class PartyService : MonoBehaviour, IPartyService
{
    [SerializeField] private List<Player> _brothers = new();
    [SerializeField] private Player _active;

    public IReadOnlyList<Player> Brothers => _brothers;
    public Player Active  => _active;
    public bool   AnyAlive => _brothers.Count > 0;

    // Mid-move would desync the tween with the camera; alone there is nobody to switch to.
    public bool CanSwitch => _brothers.Count > 1 && _active && !_active.IsMoving;

    private void Awake()
    {
        ServiceLocator.Register<IPartyService>(this);
        _brothers.Clear();
        _active = null;
        EventBus.Register<Character>(CHARACTER_DIE, OnCharacterDied);
    }

    private void OnDestroy()
    {
        ServiceLocator.Unregister<IPartyService>();
        EventBus.Unregister<Character>(CHARACTER_DIE, OnCharacterDied);
    }

    public void Register(Player brother)
    {
        if (!brother || _brothers.Contains(brother)) return;
        _brothers.Add(brother);
        if (!_active) Switch(brother);          // first one in takes control
    }

    public bool ToggleActive()
    {
        if (!CanSwitch) return false;
        int index = _brothers.IndexOf(_active);
        return Switch(_brothers[(index + 1) % _brothers.Count]);
    }

    public bool Switch(Player brother)
    {
        if (!brother || !_brothers.Contains(brother)) return false;
        if (_active == brother) return true;

        _active = brother;
        Announce();
        return true;
    }

    public void ForceActive(Player brother)
    {
        if (!brother || !_brothers.Contains(brother)) return;
        if (_active == brother) return;

        _active = brother;
        Debug.Log($"[Party] Control forced to {brother.name} — he was caught.");
        Announce();
    }

    public Player Nearest(Vector2Int from)
    {
        Player best = null;
        int bestDistance = int.MaxValue;

        foreach (Player brother in _brothers)
        {
            if (!brother || !brother.gameObject.activeInHierarchy) continue;

            Vector2Int at = brother.CharacterPosition;
            int distance = Mathf.Max(Mathf.Abs(at.x - from.x), Mathf.Abs(at.y - from.y));
            if (distance >= bestDistance) continue;

            bestDistance = distance;
            best = brother;
        }
        return best;
    }

    // Camera, HUD and anyone tracking control all move together.
    private void Announce()
    {
        EventBus.Trigger(CAMERA_SET_TARGET, _active.transform);
        EventBus.Trigger(HUD_BIND_CHARACTER, (Character)_active);
        EventBus.Trigger(PARTY_ACTIVE_CHANGED, _active);
    }

    private void OnCharacterDied(Character character)
    {
        if (character is not Player fallen) return;
        if (!_brothers.Remove(fallen)) return;

        Debug.Log($"[Party] {fallen.name} is down. {_brothers.Count} left.");

        if (_active != fallen) return;

        _active = _brothers.Count > 0 ? _brothers[0] : null;
        if (_active) Announce();               // control passes to whoever is left
    }
}
