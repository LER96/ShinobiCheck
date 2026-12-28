using System;
using UnityEngine;

public enum ObjectiveType { NotDetected, WithinTurns, WithinMinutes, NobodyFalls }
public enum ObjectiveState { Open, Done, Failed }

/// <summary>A bonus goal of a level. Missing it costs nothing but its XP.</summary>
[Serializable]
public struct MissionObjective
{
    public ObjectiveType type;
    [Tooltip("Turns or minutes. The other types don't use it.")]
    public int amount;
    [Tooltip("XP each brother gets for it.")]
    public int xp;

    public string Text => type switch
    {
        ObjectiveType.NotDetected   => "Don't get detected",
        ObjectiveType.WithinTurns   => $"Finish within {amount} turns",
        ObjectiveType.WithinMinutes => $"Finish within {amount} minutes",
        _                           => "Keep both brothers standing"
    };
}
