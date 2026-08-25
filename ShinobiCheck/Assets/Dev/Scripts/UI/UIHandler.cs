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
    [SerializeField] private EnergybarUI _energyBar;
    [SerializeField] private HPBarUI _hpBar;

    private Character _bound;

    public EnergybarUI EnergyBar => _energyBar;
    public HPBarUI HPBar => _hpBar;
    public Character Bound => _bound;

    private void Awake()
    {
        ServiceLocator.Register<IUIService>(this);
        EventBus.Register<Character>(HUD_BIND_CHARACTER,      Bind);
        EventBus.Register<Character>(CHARACTER_STATS_CHANGED, OnStatsChanged);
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
        _passTurnButton.onClick.RemoveListener(OnPassTurnClicked);
        if (_switchBrotherButton) _switchBrotherButton.onClick.RemoveListener(OnSwitchBrotherClicked);
    }

    /// <summary>Point the HUD at a character and redraw it from scratch.</summary>
    public void Bind(Character character)
    {
        _bound = character;
        if (!_bound) return;

        _hpBar.SetSlots((int)_bound.MaxHP);
        _energyBar.SetSlots((int)_bound.MaxEnergy);
        Redraw();
        RefreshSwitchButton();
    }

    // Hand control to the other brother. Free — it is a control affordance, not
    // a tactical cost. PartyService moves the camera and rebinds this HUD.
    private void OnSwitchBrotherClicked()
    {
        ServiceLocator.Get<IPartyService>()?.ToggleActive();
    }

    private void RefreshSwitchButton()
    {
        if (!_switchBrotherButton) return;
        _switchBrotherButton.interactable =
            ServiceLocator.TryGet<IPartyService>(out var party) && party.CanSwitch;
    }

    private void OnStatsChanged(Character character)
    {
        if (character != _bound) return;   // the fix: everyone else is ignored
        Redraw();
    }

    private void Redraw()
    {
        _hpBar.UpdateSlider(_bound.CurrentHP);
        _energyBar.UpdateSlider(_bound.CurrentEnergy);
    }

    // Pass Turn ends the whole player phase, not one character's go.
    private void OnPassTurnClicked()
    {
        if (_bound is Player player && player.IsMoving) return;
        ServiceLocator.Get<ITurnService>()?.EndPlayerPhase();
    }
}
