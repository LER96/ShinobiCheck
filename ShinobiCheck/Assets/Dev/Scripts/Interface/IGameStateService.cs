using System.Collections.Generic;

public interface IGameStateService
{
    TileMap TileMap { get; set; }
    GameState CurrentGameState { get; }
    List<Character> Characters { get; }
    void SetState(GameState state);
}