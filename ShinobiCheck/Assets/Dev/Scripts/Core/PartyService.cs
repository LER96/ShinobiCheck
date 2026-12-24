using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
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
    [Tooltip("Seconds the view takes to glide from one brother to the other.")]
    [SerializeField] private float _switchGlideTime = 0.8f;

    private Transform _focus;
    private Vector3   _focusOffset;      // where the focus is relative to the active brother; eases to zero
    private Tween     _glide;

    public IReadOnlyList<Player> Brothers => _brothers;
    public Player Active  => _active;
    public Transform Focus => _focus;
    public bool   AnyAlive => _brothers.Count > 0;

    // Mid-move would desync the tween with the camera; alone there is nobody to switch to.
    // A fight still takes over the whole game, so control stays with the brother in it.
    public bool CanSwitch => _brothers.Count > 1 && _active && !_active.IsMoving
                             && ServiceLocator.Get<IGameStateService>().CurrentGameState == GameState.Play
                             && ServiceLocator.Get<ITurnService>().Phase == TurnPhase.Player;

    // Input for the party as a whole lives here, so two brothers don't both answer one key.
    private void Update()
    {
        if (Keyboard.current == null) return;
        if (Keyboard.current.tabKey.wasPressedThisFrame) ToggleActive();
        if (Keyboard.current.qKey.wasPressedThisFrame)   ServiceLocator.Get<ITurnService>().EndPlayerPhase();
    }

    // An offset rather than a tween to a fixed point, so the glide still lands on him if he moves.
    private void LateUpdate()
    {
        if (_active) _focus.position = _active.transform.position + _focusOffset;
    }

    private void GlideToActive(bool instantly)
    {
        _glide?.Kill();
        _focusOffset = instantly ? Vector3.zero : _focus.position - _active.transform.position;
        if (!instantly)
            _glide = DOTween.To(() => _focusOffset, x => _focusOffset = x, Vector3.zero, _switchGlideTime)
                            .SetEase(Ease.InOutSine);
    }

    private void Awake()
    {
        ServiceLocator.Register<IPartyService>(this);
        _brothers.Clear();
        _active = null;
        _focus  = new GameObject("Party Focus").transform;
        EventBus.Register<Character>(CHARACTER_DIE, OnCharacterDied);
    }

    private void OnDestroy()
    {
        ServiceLocator.Unregister<IPartyService>();
        _glide?.Kill();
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

        GiveControlTo(brother);
        return true;
    }

    public void ForceActive(Player brother)
    {
        if (!brother || !_brothers.Contains(brother)) return;
        if (_active == brother) return;

        Debug.Log($"[Party] Control forced to {brother.name} — he was caught.");
        GiveControlTo(brother);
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
    private void GiveControlTo(Player brother)
    {
        bool isFirst = !_active;           // nobody to glide from yet
        _active = brother;
        GlideToActive(isFirst);

        EventBus.Trigger(CAMERA_SET_TARGET, _focus);
        EventBus.Trigger(HUD_BIND_CHARACTER, (Character)_active);
        EventBus.Trigger(PARTY_ACTIVE_CHANGED, _active);
    }

    private void OnCharacterDied(Character character)
    {
        if (character is not Player fallen) return;
        if (!_brothers.Remove(fallen)) return;

        Debug.Log($"[Party] {fallen.name} is down. {_brothers.Count} left.");

        if (_active != fallen) return;

        if (_brothers.Count > 0) GiveControlTo(_brothers[0]);   // control passes to whoever is left
        else                     _active = null;
    }
}
