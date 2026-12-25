public enum TurnPhase { None, Player, Enemy }

/// <summary>
/// The single owner of the round loop.
///
/// Before this existed, GAME_PLAYER_TURN was fired from six places across four
/// files — including four separate spots in BaseEnemy, so a board with N enemies
/// kicked the player phase N times per round. Now enemies report completion and
/// the service decides when the phase is actually over.
/// </summary>
public interface ITurnService
{
    TurnPhase Phase { get; }
    int Round { get; }

    /// <summary>Starts round 1. Called once the level is built.</summary>
    void BeginRounds();

    /// <summary>Pass Turn. Ends the whole player phase, not one character's go.</summary>
    void EndPlayerPhase();

    /// <summary>Ends the player phase only when no brother has energy left to move.</summary>
    void EndPlayerPhaseIfExhausted();

    /// <summary>An enemy has finished acting. When the last one reports, the player phase begins.</summary>
    void ReportEnemyDone(BaseEnemy enemy);

    /// <summary>
    /// Combat handing control back to the map, mid-round. The brother who fought catches his breath:
    /// he gets a round's energy, so his last blow never leaves him unable to take a step.
    /// </summary>
    void ResumePlayerPhase(Player fighter);

    void Stop();
}
