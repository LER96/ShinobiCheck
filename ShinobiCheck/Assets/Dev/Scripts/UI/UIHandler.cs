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
        EventBus.Register<Character>(CHARACTER_DIE, OnCharacterDied);
        EventBus.Register<Character>(CHARACTER_STATS_CHANGED, OnStatsChanged);
    }

    private void OnDestroy()
    {
        EventBus.Unregister<Player>(PARTY_ACTIVE_CHANGED, OnActiveChanged);
        EventBus.Unregister<TurnPhase>(TURN_PHASE_CHANGED, OnPhaseChanged);
        EventBus.Unregister<GameState>(GAME_STATE_CHANGED, OnStateChanged);
        EventBus.Unregister<Character>(CHARACTER_DIE, OnCharacterDied);
        EventBus.Unregister<Character>(CHARACTER_STATS_CHANGED, OnStatsChanged);
    }

    private void OnActiveChanged(Player active)  => Refresh();
    private void OnPhaseChanged(TurnPhase phase) => Refresh();
    private void OnStateChanged(GameState state) => Refresh();
    private void OnCharacterDied(Character character) => Refresh();
    private void OnStatsChanged(Character character)  { if (character is Player) Refresh(); }

    private void Refresh()
    {
        if (!ServiceLocator.TryGet<IGameStateService>(out var game) || game.CurrentGameState is GameState.Start or GameState.Battle) return;

        var turns = ServiceLocator.Get<ITurnService>();
        var party = ServiceLocator.Get<IPartyService>();
        var mission = ServiceLocator.Get<IMissionService>();
        if (game.CurrentGameState == GameState.GameOver)
        {
            var over = new CommandMenu { glyph = "忍", title = "You have fallen", keyboard = false, subtitle = "Both brothers are down" };
            over.options.Add(new CommandOption { glyph = "戦", label = "Try again", choose = mission.Retry });
            over.options.Add(new CommandOption { glyph = "道", label = "Return to the dojo", choose = mission.Leave });
            _window.Show(over, _window.Theme.For(party.Active));
            return;
        }
        if (game.CurrentGameState != GameState.Play || turns.Phase != TurnPhase.Player || !party.Active)
        {
            _window.Hide();
            return;
        }

        ShinobiThemeSO theme = _window.Theme;
        Player other = party.Brothers.FirstOrDefault(b => b != party.Active);

        // The map is played with the mouse, and Tab and Q work on their own, so the arrows
        // and Enter are left alone here: Enter must not end the turn by accident.
        bool cleared = ServiceLocator.Get<ICharacterService>().Enemies.All(e => e.IsDead);
        string who = theme.For(party.Active).displayName;
        var menu = new CommandMenu { glyph = "忍", title = cleared ? "Level cleared" : "Move", keyboard = false,
                                     subtitle = !party.Active.CanAct ? $"{who} is out of energy this round"
                                              : party.Active.FreeSteps > 0 ? $"{who} has {party.Active.FreeSteps} free step{(party.Active.FreeSteps > 1 ? "s" : "")}"
                                              : cleared ? "No enemies are left" : $"{who} is ready" };
        menu.options.Add(new CommandOption { glyph = "替", key = "Tab",
            label = other ? $"Switch to {theme.For(other).displayName}" : "Switch",
            disabledReason = other ? null : "Your brother is down.",
            choose = () => party.ToggleActive() });
        menu.options.Add(new CommandOption { glyph = "了", label = "End turn", key = "Q",
            choose = turns.EndPlayerPhase });
        if (cleared) menu.options.Add(new CommandOption { glyph = "道", label = "Return to the dojo", choose = mission.Leave });

        _window.Show(menu, theme.For(party.Active));
    }
}
