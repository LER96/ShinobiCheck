using System.Collections.Generic;
using UnityEngine;
using static Constants;

/// <summary>
/// Owns the round loop: player phase, then enemy phase, then the next round.
///
/// It still broadcasts GAME_PLAYER_TURN / GAME_ENEMY_TURN so TileMap and
/// BaseEnemy keep working unchanged — what moves here is the decision about
/// *when* those fire, which used to be scattered across every enemy.
/// </summary>
public class TurnService : MonoBehaviour, ITurnService
{
    [SerializeField] private TurnPhase _phase = TurnPhase.None;
    [SerializeField] private int _round;
    [Tooltip("Energy each brother gets back at the start of a round.")]
    [SerializeField] private int _energyPerRound = 2;

    // Enemies still owed an action this phase. Counting them is what lets the
    // service know the phase is over instead of each enemy guessing.
    private readonly HashSet<BaseEnemy> _pending = new();

    public TurnPhase Phase => _phase;
    public int Round => _round;

    private void Awake() => ServiceLocator.Register<ITurnService>(this);

    private void OnDestroy()
    {
        ServiceLocator.Unregister<ITurnService>();
        EventBus.Unregister<Character>(CHARACTER_DIE, OnCharacterDied);
    }

    private void Start() => EventBus.Register<Character>(CHARACTER_DIE, OnCharacterDied);

    public void BeginRounds()
    {
        _round = 0;
        StartPlayerPhase();
    }

    public void Stop()
    {
        _phase = TurnPhase.None;
        _pending.Clear();
    }

    public void EndPlayerPhase()
    {
        if (!CanEndPlayerPhase()) return;

        var characters = ServiceLocator.Get<ICharacterService>();
        if (characters == null || !characters.AnyEnemyAlive)
        {
            StartPlayerPhase();          // nobody to act against; straight to the next round
            return;
        }

        _phase = TurnPhase.Enemy;
        _pending.Clear();
        foreach (BaseEnemy enemy in characters.Enemies)
            if (enemy && enemy.gameObject.activeInHierarchy) _pending.Add(enemy);

        EventBus.Trigger(TURN_PHASE_CHANGED, _phase);
        EventBus.Trigger(GAME_ENEMY_TURN);

        if (_pending.Count == 0) StartPlayerPhase();
    }

    public void EndPlayerPhaseIfExhausted()
    {
        foreach (Player brother in ServiceLocator.Get<IPartyService>().Brothers)
            if (brother.CanAfford(1)) return;
        EndPlayerPhase();
    }

    // A fight runs its own turns while the phase still reads Player, so passing has to
    // be refused there or the map enemies would act in the middle of it.
    private bool CanEndPlayerPhase()
    {
        if (_phase != TurnPhase.Player) return false;
        if (ServiceLocator.Get<IGameStateService>().CurrentGameState != GameState.Play) return false;

        foreach (Player brother in ServiceLocator.Get<IPartyService>().Brothers)
            if (brother.IsMoving) return false;
        return true;
    }

    public void ReportEnemyDone(BaseEnemy enemy)
    {
        if (_phase != TurnPhase.Enemy) return;
        if (!_pending.Remove(enemy)) return;
        if (_pending.Count == 0) StartPlayerPhase();
    }

    // Combat finished mid-round and is giving the board back. Same phase change
    // as a new round, without advancing the counter.
    public void ResumePlayerPhase(Player fighter)
    {
        _phase = TurnPhase.Player;
        _pending.Clear();
        if (!fighter.IsDead) fighter.UseEnergy(_energyPerRound);      // before the broadcast, as for a new round
        EventBus.Trigger(TURN_PHASE_CHANGED, _phase);
        EventBus.Trigger(GAME_PLAYER_TURN);
        EndPlayerPhaseIfExhausted();         // he may have fallen, and his brother be out of energy
    }

    private void StartPlayerPhase()
    {
        _round++;
        _phase = TurnPhase.Player;
        _pending.Clear();

        // Before the broadcast, so the board already offers the moves this pays for.
        foreach (Player brother in ServiceLocator.Get<IPartyService>().Brothers)
            brother.UseEnergy(_energyPerRound);

        EventBus.Trigger(TURN_PHASE_CHANGED, _phase);
        EventBus.Trigger(GAME_PLAYER_TURN);
    }

    // A dying enemy still owes the phase an action; drop it so the round can close.
    private void OnCharacterDied(Character character)
    {
        if (character is not BaseEnemy enemy) return;
        if (_phase == TurnPhase.Enemy) ReportEnemyDone(enemy);
    }
}
