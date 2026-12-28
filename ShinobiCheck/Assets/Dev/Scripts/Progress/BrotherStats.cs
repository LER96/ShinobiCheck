using System;
using UnityEngine;

/// <summary>One brother's stat points and everything they change. No scene access, so it can be tested alone.</summary>
public class BrotherStats
{
    private readonly StatRulesSO _rules;
    private readonly int[] _points = new int[Enum.GetValues(typeof(StatType)).Length];

    public BrotherStats(StatRulesSO rules) => _rules = rules;

    public StatRulesSO Rules => _rules;
    public int this[StatType stat] => _points[(int)stat];
    public bool IsFull(StatType stat) => this[stat] >= _rules.maxPoints;
    public void Add(StatType stat, int amount) => _points[(int)stat] = Mathf.Clamp(this[stat] + amount, 0, _rules.maxPoints);

    public float ExtraHealth    => this[StatType.Vigor] * _rules.healthPerPoint;
    public int   ExtraEnergy    => this[StatType.Breath] * _rules.energyPerPoint;
    public int   ExtraRecovery  => this[StatType.Breath] / _rules.pointsPerRecovery;
    public float DamageFactor   => 1f + this[StatType.Blade] * _rules.damagePerPoint;
    public float ExtraSeconds   => this[StatType.Guard] * _rules.secondsPerPoint;
    /// <summary>Share of an attack that still gets through a block.</summary>
    public float ThroughBlock   => Mathf.Max(0f, 0.5f - this[StatType.Guard] * _rules.blockPerPoint);
    public float NoticedFactor  => Mathf.Max(0f, 1f - this[StatType.Veil] * _rules.quietPerPoint);
    public float ExtraEscape    => this[StatType.Veil] * _rules.escapePerPoint;
    public int   SenseTiles     => _rules.senseTiles + this[StatType.Senses] * _rules.senseTilesPerPoint;
    public int   ExtraLight     => this[StatType.Senses] * _rules.lightPerPoint;
    public float SpeedFactor    => 1f + this[StatType.Swiftness] * _rules.speedPerPoint;
    public int   FreeSteps      => this[StatType.Swiftness] / _rules.pointsPerFreeStep;
    public float SecondStrike   => this[StatType.Tempo] * _rules.secondStrikePerPoint;

    private static string Percent(float share) => $"{Mathf.RoundToInt(share * 100f)}%";

    /// <summary>What a stat gives with this many points, in words for the dojo.</summary>
    public string Describe(StatType stat, int points)
    {
        var at = new BrotherStats(_rules);
        at.Add(stat, points);
        return stat switch
        {
            StatType.Vigor     => $"+{at.ExtraHealth:0.#} health",
            StatType.Breath    => $"+{at.ExtraEnergy} energy" + (at.ExtraRecovery > 0 ? $", +{at.ExtraRecovery} each round" : ""),
            StatType.Blade     => $"+{Percent(at.DamageFactor - 1f)} damage",
            StatType.Guard     => $"+{at.ExtraSeconds:0.#} s to react, blocks stop {Percent(1f - at.ThroughBlock)}",
            StatType.Veil      => $"noticed {Percent(1f - at.NoticedFactor)} slower, +{Percent(at.ExtraEscape)} escape",
            StatType.Senses    => $"reads enemies {at.SenseTiles} tiles away",
            StatType.Swiftness => $"{Percent(at.SpeedFactor - 1f)} faster" + at.FreeSteps switch { 0 => "", 1 => ", 1 free step a round", _ => $", {at.FreeSteps} free steps a round" },
            _                  => $"{Percent(at.SecondStrike)} chance to strike twice"
        };
    }
}
