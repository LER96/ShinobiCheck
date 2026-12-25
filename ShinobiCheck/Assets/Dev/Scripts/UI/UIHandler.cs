using System.Linq;
using UnityEngine;
using static Constants;

/// <summary>
/// The command window on the map: switch brother or end the turn. In a fight the window
/// belongs to BattleUIHandler, so this stays out of the way.
/// </summary>
public class UIHandler : MonoBehaviour
{
    [SerializeField] private CommandWindow _window;

    private void Awake()
    {
        EventBus.Register<Player>(PARTY_ACTIVE_CHANGED, OnActiveChanged);
        EventBus.Register<TurnPhase>(TURN_PHASE_CHANGED, OnPhaseChanged);
        EventBus.Register<GameState>(GAME_STATE_CHANGED, OnStateChanged);
    }

    private void OnDestroy()
    {
        EventBus.Unregister<Player>(PARTY_ACTIVE_CHANGED, OnActiveChanged);
        EventBus.Unregister<TurnPhase>(TURN_PHASE_CHANGED, OnPhaseChanged);
        EventBus.Unregister<GameState>(GAME_STATE_CHANGED, OnStateChanged);
    }

    private void OnActiveChanged(Player active)  => Refresh();
    private void OnPhaseChanged(TurnPhase phase) => Refresh();
    private void OnStateChanged(GameState state) => Refresh();

    private void Refresh()
    {
        if (!ServiceLocator.TryGet<IGameStateService>(out var game) || game.CurrentGameState == GameState.Battle) return;

        var turns = ServiceLocator.Get<ITurnService>();
        var party = ServiceLocator.Get<IPartyService>();
        if (game.CurrentGameState != GameState.Play || turns.Phase != TurnPhase.Player || !party.Active)
        {
            _window.Hide();
            return;
        }

        ShinobiThemeSO theme = _window.Theme;
        Player other = party.Brothers.FirstOrDefault(b => b != party.Active);

        // The map is played with the mouse, and Tab and Q work on their own, so the arrows
        // and Enter are left alone here: Enter must not end the turn by accident.
        var menu = new CommandMenu { glyph = "忍", title = "Move", keyboard = false,
                                     subtitle = $"{theme.For(party.Active).displayName} is ready" };
        menu.options.Add(new CommandOption { glyph = "替", key = "Tab",
            label = other ? $"Switch to {theme.For(other).displayName}" : "Switch",
            disabledReason = other ? null : "Your brother is down.",
            choose = () => party.ToggleActive() });
        menu.options.Add(new CommandOption { glyph = "了", label = "End turn", key = "Q",
            choose = turns.EndPlayerPhase });

        _window.Show(menu, theme.For(party.Active));
    }
}
