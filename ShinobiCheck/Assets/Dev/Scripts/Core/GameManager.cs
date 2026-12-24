using UnityEngine;
using static Constants;

/// <summary>
/// Owns the game's state machine and the level lifecycle hand-off. That is all
/// it does now — the character roster lives in CharacterRegistry and the round
/// loop in TurnService.
/// </summary>
public class GameManager : MonoBehaviour, IGameStateService
{
    [SerializeField] private GameState _state;

    public GameState CurrentGameState => _state;

    private void Awake()
    {
        ServiceLocator.Register<IGameStateService>(this);

        // Set directly, not via SetState — the serialized field may already read
        // Start, and the guard there would swallow the opening broadcast.
        _state = GameState.Start;
        EventBus.Trigger(GAME_STATE_CHANGED, _state);
    }

    private void Start() => EventBus.Register(MAP_READY, OnMapReady);

    private void OnDestroy()
    {
        ServiceLocator.Unregister<IGameStateService>();
        EventBus.Unregister(MAP_READY, OnMapReady);
    }

    public void SetState(GameState state)
    {
        if (_state == state) return;
        _state = state;
        EventBus.Trigger(GAME_STATE_CHANGED, state);

        if (state is GameState.Win or GameState.GameOver)
            ServiceLocator.Get<ITurnService>()?.Stop();
    }

    // The board is built and everyone is on it; hand the round loop its cue.
    private void OnMapReady()
    {
        SetState(GameState.Play);
        ServiceLocator.Get<ITurnService>()?.BeginRounds();
    }
}
