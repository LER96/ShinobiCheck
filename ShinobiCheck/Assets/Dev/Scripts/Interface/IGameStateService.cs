using System.Collections.Generic;

public interface IGameStateService
{
    GameState CurrentGameState { get; }
    List<Character> Characters { get; }
    void SetState(GameState state);
}