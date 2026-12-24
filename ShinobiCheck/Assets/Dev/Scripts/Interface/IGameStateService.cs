/// <summary>
/// The game's state machine, and nothing else.
///
/// The character roster moved to ICharacterService, the turn loop to
/// ITurnService, and the TileMap reference is gone — everything that used it
/// only needed IMapService.
/// </summary>
public interface IGameStateService
{
    GameState CurrentGameState { get; }
    void SetState(GameState state);
}
