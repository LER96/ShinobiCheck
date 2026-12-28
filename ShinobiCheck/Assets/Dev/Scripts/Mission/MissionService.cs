using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Constants;

/// <summary>Watches the level for its bonus objectives and pays out when the brothers go home.</summary>
public class MissionService : MonoBehaviour, IMissionService
{
    private readonly Dictionary<PlayerSO, int> _killXp = new();
    private int _fightTurns;

    public LevelSO Level { get; private set; }
    public MissionRecord Record { get; private set; } = new();

    private void Awake()
    {
        ServiceLocator.Register<IMissionService>(this);
        EventBus.Register<LevelSO>(LEVEL_LOADED, OnLevelLoaded);
        EventBus.Register<TurnPhase>(TURN_PHASE_CHANGED, OnPhaseChanged);
        EventBus.Register<Character>(COMBAT_ACTIVE_COMBATANT, OnCombatant);
        EventBus.Register<Player>(BROTHER_CAUGHT, OnBrotherCaught);
        EventBus.Register<Character>(CHARACTER_DIE, OnCharacterDied);
    }

    private void OnDestroy()
    {
        ServiceLocator.Unregister<IMissionService>();
        EventBus.Unregister<LevelSO>(LEVEL_LOADED, OnLevelLoaded);
        EventBus.Unregister<TurnPhase>(TURN_PHASE_CHANGED, OnPhaseChanged);
        EventBus.Unregister<Character>(COMBAT_ACTIVE_COMBATANT, OnCombatant);
        EventBus.Unregister<Player>(BROTHER_CAUGHT, OnBrotherCaught);
        EventBus.Unregister<Character>(CHARACTER_DIE, OnCharacterDied);
    }

    private void Update()
    {
        if (Level && !Record.finished) Record.seconds += Time.deltaTime;
    }

    private void OnLevelLoaded(LevelSO level)
    {
        Level  = level;
        Record = new MissionRecord();
        _killXp.Clear();
        _fightTurns = 0;
        foreach (Player brother in ServiceLocator.Get<IPartyService>().Brothers) brother.Progress.BeginMission();
    }

    // A turn is a round on the map or the brother's turn in a fight, so a long fight costs time too.
    private void OnPhaseChanged(TurnPhase phase) => CountTurns();
    private void OnCombatant(Character character)
    {
        if (character is not Player) return;
        _fightTurns++;
        CountTurns();
    }

    private void CountTurns()
    {
        if (Record.finished) return;
        Record.turns = ServiceLocator.Get<ITurnService>().Round + _fightTurns;
        EventBus.Trigger(MISSION_CHANGED);
    }

    private void OnBrotherCaught(Player brother)
    {
        if (Record.finished) return;
        Record.detected = true;
        EventBus.Trigger(MISSION_CHANGED);
    }

    private void OnCharacterDied(Character character)
    {
        if (Record.finished) return;
        if (character is Player) Record.someoneFell = true;
        else
            Record.finished = ServiceLocator.Get<ICharacterService>().Enemies.All(e => e.IsDead);
        EventBus.Trigger(MISSION_CHANGED);
    }

    public void AddKill(Player killer, int xp)
    {
        if (!killer) return;
        var data = (PlayerSO)killer.Data;
        _killXp.TryGetValue(data, out int before);
        _killXp[data] = before + xp;
    }

    public void Leave()
    {
        if (Record.finished) ServiceLocator.Get<ICampaignService>().Finish(Level, Record, _killXp);
        SceneFlow.Load(SceneFlow.Dojo);
    }

    public void Retry() => SceneFlow.Load(Level.scene);
}
