using System.Collections.Generic;
using UnityEngine;
using static Constants;

/// <summary>
/// Works out what every enemy notices. A move is applied from the same forecast the player was
/// shown while choosing it, so the preview can't disagree with what happens.
/// </summary>
public class DetectionService : MonoBehaviour, IDetectionService
{
    [SerializeField] private DetectionRulesSO _rules;

    public DetectionRulesSO Rules => _rules;

    private IReadOnlyList<BaseEnemy> Enemies => ServiceLocator.Get<ICharacterService>().Enemies;
    private IMapService Map => ServiceLocator.Get<IMapService>();

    private void Awake()     => ServiceLocator.Register<IDetectionService>(this);
    private void OnDestroy() => ServiceLocator.Unregister<IDetectionService>();

    public int Gain(Player brother, int distance, bool moved) =>
        Mathf.CeilToInt(_rules.Gain(distance, moved) * brother.Stats.NoticedFactor - 0.001f);

    public List<DetectionForecast> Forecast(Player brother, GridTile destination)
    {
        var steps = new List<DetectionForecast>();
        Vector2Int landing = destination.TilePositionInt;
        BaseEnemy victim   = destination.JumpTarget;
        var opponent       = destination.CharacterTile as BaseEnemy;      // walking up to him starts a fight

        foreach (BaseEnemy enemy in Enemies)
        {
            if (enemy == victim && !Survives(victim)) continue;

            var step = new DetectionForecast { enemy = enemy, before = enemy.Awareness.Of(brother.Brother) };
            step.after = step.before;

            if (enemy == victim || enemy == opponent)
            {
                step.sees  = true;
                step.after = DetectionRulesSO.Caught;
            }
            else if (!opponent && enemy.Sees(landing))
            {
                step.sees   = true;
                step.after += Gain(brother, Map.GetDistance(enemy.CharacterPosition, landing), true);
            }

            if (victim && enemy != victim && (enemy.Sees(landing) || enemy.Sees(victim.CharacterPosition)))
            {
                step.sees   = true;
                step.after += _rules.WitnessGain;
            }

            step.after = Mathf.Min(step.after, DetectionRulesSO.Caught);
            steps.Add(step);
        }

        for (int i = 0; i < steps.Count; i++)
        {
            if (steps[i].after < _rules.SuspiciousAt && HearsAlarm(steps, i))
            {
                DetectionForecast step = steps[i];
                step.after = _rules.SuspiciousAt;
                steps[i]   = step;
            }
        }
        steps.RemoveAll(s => !s.sees && s.after == s.before);
        return steps;
    }

    public bool Survives(BaseEnemy victim) => victim.IsStrong && victim.CurrentHP > _rules.DamageToStrong;

    // An enemy who has just caught somebody warns the ones near him.
    private bool HearsAlarm(List<DetectionForecast> steps, int listener)
    {
        foreach (DetectionForecast s in steps)
            if (s.before < DetectionRulesSO.Caught && s.after >= DetectionRulesSO.Caught && InEarshot(s.enemy, steps[listener].enemy))
                return true;
        return false;
    }

    private bool InEarshot(BaseEnemy caller, BaseEnemy listener) =>
        caller != listener && Map.GetDistance(caller.CharacterPosition, listener.CharacterPosition) <= caller.AlertRadius;

    public void Apply(Player brother, List<DetectionForecast> step)
    {
        foreach (DetectionForecast s in step)
            if (s.enemy && !s.enemy.IsDead) s.enemy.Notice(brother, s.after, s.sees);
    }

    public void LookAround(BaseEnemy enemy)
    {
        foreach (Player brother in ServiceLocator.Get<IPartyService>().Brothers)
        {
            if (!enemy.Sees(brother.CharacterPosition)) continue;

            int before = enemy.Awareness.Of(brother.Brother);
            int gain   = Gain(brother, Map.GetDistance(enemy.CharacterPosition, brother.CharacterPosition), brother.MovedThisRound);
            enemy.Notice(brother, before + gain, true);
            if (before < DetectionRulesSO.Caught && before + gain >= DetectionRulesSO.Caught) RaiseAlarm(enemy, brother);
        }
        enemy.EndRound();
    }

    public List<BaseEnemy> HearFight(Player brother, int round)
    {
        var drawnIn = new List<BaseEnemy>();
        foreach (BaseEnemy enemy in Enemies)
        {
            if (enemy.IsDead || enemy.Awareness.Of(brother.Brother) >= DetectionRulesSO.Caught) continue;
            if (Map.GetDistance(enemy.CharacterPosition, brother.CharacterPosition) > _rules.FightNoise(round)) continue;

            if (enemy.BT.CurrentState == EnemyState.Patrol) drawnIn.Add(enemy);
            enemy.Notice(brother, Mathf.Max(_rules.SuspiciousAt, enemy.Awareness.Of(brother.Brother)), false);
        }
        return drawnIn;
    }

    private void RaiseAlarm(BaseEnemy caller, Player brother)
    {
        foreach (BaseEnemy enemy in Enemies)
            if (InEarshot(caller, enemy) && enemy.Awareness.Of(brother.Brother) < _rules.SuspiciousAt)
                enemy.Notice(brother, _rules.SuspiciousAt, false);
    }
}
