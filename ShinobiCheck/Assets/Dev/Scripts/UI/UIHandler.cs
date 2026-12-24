using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Constants;

/// <summary>
/// The gameplay HUD. Unchanged on screen; the wiring runs the other way now.
///
/// Characters no longer write into these bars — they raise
/// CHARACTER_STATS_CHANGED and the HUD redraws only for the character it is
/// bound to. PartyService will move that binding when you switch brothers;
/// until then the Player binds itself.
/// </summary>
public class UIHandler : MonoBehaviour, IUIService
{
    [SerializeField] private Button _passTurnButton;
    [SerializeField] private Button _switchBrotherButton;
    [SerializeField] private TMP_Text _switchBrotherLabel;
    [SerializeField] private EnergybarUI _energyBar;
    [SerializeField] private HPBarUI _hpBar;

    private Character _bound;
    private int _hpSlots, _energySlots;

    public EnergybarUI EnergyBar => _energyBar;
    public HPBarUI HPBar => _hpBar;
    public Character Bound => _bound;

    private void Awake()
    {
        ServiceLocator.Register<IUIService>(this);
        EventBus.Register<Character>(HUD_BIND_CHARACTER,      Bind);
        EventBus.Register<Character>(CHARACTER_STATS_CHANGED, OnStatsChanged);
        EventBus.Register<TurnPhase>(TURN_PHASE_CHANGED,      OnPhaseChanged);
        EventBus.Register<GameState>(GAME_STATE_CHANGED,      OnStateChanged);
    }

    private void Start()
    {
        _passTurnButton.onClick.AddListener(OnPassTurnClicked);
        if (_switchBrotherButton) _switchBrotherButton.onClick.AddListener(OnSwitchBrotherClicked);
        RefreshSwitchButton();
    }

    private void OnDestroy()
    {
        ServiceLocator.Unregister<IUIService>();
        EventBus.Unregister<Character>(HUD_BIND_CHARACTER,      Bind);
        EventBus.Unregister<Character>(CHARACTER_STATS_CHANGED, OnStatsChanged);
        EventBus.Unregister<TurnPhase>(TURN_PHASE_CHANGED,      OnPhaseChanged);
        EventBus.Unregister<GameState>(GAME_STATE_CHANGED,      OnStateChanged);
        _passTurnButton.onClick.RemoveListener(OnPassTurnClicked);
        if (_switchBrotherButton) _switchBrotherButton.onClick.RemoveListener(OnSwitchBrotherClicked);
    }

    /// <summary>Point the HUD at a character and redraw it from scratch.</summary>
    public void Bind(Character character)
    {
        _bound = character;
        if (!_bound) return;

        _hpSlots = _energySlots = -1;      // force both bars to be rebuilt
        Redraw();
        RefreshSwitchButton();
    }

    // Hand control to the other brother. Free — it is a control affordance, not
    // a tactical cost. PartyService moves the camera and rebinds this HUD.
    private void OnSwitchBrotherClicked()
    {
        ServiceLocator.Get<IPartyService>()?.ToggleActive();
    }

    private void OnPhaseChanged(TurnPhase phase) => RefreshSwitchButton();
    private void OnStateChanged(GameState state)
    {
        // Passing and switching belong to the map. In a fight they do nothing, and Tab picks a target instead.
        // Scaled away rather than deactivated, so they keep their place and the bars above don't shift.
        Vector3 scale = state == GameState.Battle ? Vector3.zero : Vector3.one;
        _passTurnButton.transform.parent.localScale = scale;
        if (_switchBrotherButton) _switchBrotherButton.transform.parent.localScale = scale;

        RefreshSwitchButton();
    }

    private void RefreshSwitchButton()
    {
        if (!_switchBrotherButton) return;
        bool hasParty = ServiceLocator.TryGet<IPartyService>(out var party);
        _switchBrotherButton.interactable = hasParty && party.CanSwitch;

        if (!_switchBrotherLabel || !hasParty) return;
        Player other = party.Brothers.FirstOrDefault(b => b != party.Active);
        _switchBrotherLabel.text = other ? $"Switch to {other.name}" : "Switch";
    }

    private void OnStatsChanged(Character character)
    {
        if (character != _bound) return;   // the fix: everyone else is ignored
        Redraw();
    }

    private void Redraw()
    {
        // The maximums change after binding too: when stats load and when a skill raises them.
        if (_hpSlots     != (int)_bound.MaxHP)     _hpBar.SetSlots(_hpSlots = (int)_bound.MaxHP);
        if (_energySlots != (int)_bound.MaxEnergy) _energyBar.SetSlots(_energySlots = (int)_bound.MaxEnergy);

        _hpBar.UpdateSlider(_bound.CurrentHP);
        _energyBar.UpdateSlider(_bound.CurrentEnergy);
    }

    // Pass Turn ends the whole player phase, not one character's go.
    private void OnPassTurnClicked() => ServiceLocator.Get<ITurnService>()?.EndPlayerPhase();
}
