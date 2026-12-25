using System.Collections.Generic;
using UnityEngine;
using static Constants;

/// <summary>
/// How much one enemy has noticed of each brother, from 0 to 100. What he does always follows
/// from the higher of the two meters. No scene access, so the rules can be tested on their own.
/// </summary>
public class EnemyAwareness
{
    private readonly DetectionRulesSO _rules;
    private readonly int[]  _meter = new int[2];      // by BrotherId
    private readonly bool[] _seen  = new bool[2];     // since his last turn
    private bool _alert;                              // something drew his attention, and his meter has not run out yet

    public EnemyAwareness(DetectionRulesSO rules) => _rules = rules;

    public int Of(BrotherId brother) => _meter[(int)brother];
    public int Highest => Mathf.Max(_meter[0], _meter[1]);
    public EnemyState State => StateAt(Highest);

    /// <summary>
    /// Once suspicious he keeps searching until the meter is empty, so watching it run down tells
    /// you how long he will go on.
    /// </summary>
    public EnemyState StateAt(int meter) =>
        meter >= DetectionRulesSO.Caught                      ? EnemyState.Combat :
        meter >= _rules.SuspiciousAt || (_alert && meter > 0) ? EnemyState.Suspicion : EnemyState.Patrol;

    public void Set(BrotherId brother, int meter, bool seen)
    {
        _meter[(int)brother] = Mathf.Clamp(meter, 0, DetectionRulesSO.Caught);
        _seen[(int)brother] |= seen;
        _alert = State != EnemyState.Patrol;
    }

    /// <summary>Forgets a little of every brother he did not see this round.</summary>
    public void EndRound()
    {
        for (int i = 0; i < _meter.Length; i++)
        {
            if (!_seen[i]) _meter[i] = Mathf.Max(0, _meter[i] - _rules.LossPerRound);
            _seen[i] = false;
        }
        _alert = State != EnemyState.Patrol;
    }
}
