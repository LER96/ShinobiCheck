using System;
using System.Collections.Generic;
using UnityEngine;

public enum StatType { Vigor, Breath, Blade, Guard, Veil, Senses, Swiftness, Tempo }

/// <summary>What the stats are called and what one point in each is worth. Both brothers use the same ones.</summary>
[CreateAssetMenu(fileName = "Stat Rules", menuName = "ScriptableObject/Player/Stat Rules")]
public class StatRulesSO : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        public StatType type;
        public string displayName;
        [Tooltip("One Japanese character. It has to be in the YujiBoku font asset.")]
        public string glyph;
        [TextArea] public string description;
    }

    [SerializeField] private List<Entry> _stats = new();
    [Tooltip("Most points one stat can hold.")]
    public int maxPoints = 5;

    [Header("Vigor")]
    public float healthPerPoint = 1f;

    [Header("Breath")]
    public int energyPerPoint = 1;
    [Tooltip("Points for one more energy back each round.")]
    [Min(1)] public int pointsPerRecovery = 2;

    [Header("Blade")]
    public float damagePerPoint = 0.2f;

    [Header("Guard")]
    [Tooltip("Seconds added to block and to deflect.")]
    public float secondsPerPoint = 0.5f;
    [Tooltip("Share of the damage a block stops on top of the usual half.")]
    public float blockPerPoint = 0.08f;

    [Header("Veil")]
    [Tooltip("How much slower enemies notice him.")]
    public float quietPerPoint = 0.08f;
    public float escapePerPoint = 0.05f;

    [Header("Senses")]
    [Tooltip("Tiles away an enemy can be for his sight to be read, without points.")]
    public int senseTiles = 3;
    public int senseTilesPerPoint = 1;
    [Tooltip("World units added to his circle of light. A tile is 4.")]
    public int lightPerPoint = 2;

    [Header("Swiftness")]
    public float speedPerPoint = 0.12f;
    [Tooltip("Points for one free step each round.")]
    [Min(1)] public int pointsPerFreeStep = 2;

    [Header("Tempo")]
    [Tooltip("Chance to strike twice.")]
    public float secondStrikePerPoint = 0.15f;

    public IReadOnlyList<Entry> Stats => _stats;
}
