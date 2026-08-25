using System.Collections.Generic;

/// <summary>
/// The roster of everyone currently on the board. Split out of GameManager so
/// that "who exists" is a separate concern from "what state the game is in".
/// Characters announce themselves via CHARACTER_JOIN and drop out on CHARACTER_DIE.
/// </summary>
public interface ICharacterService
{
    IReadOnlyList<Character>  All      { get; }
    IReadOnlyList<BaseEnemy>  Enemies  { get; }
    IReadOnlyList<Player>     Brothers { get; }

    bool AnyEnemyAlive  { get; }
    bool AnyBrotherAlive { get; }
}
