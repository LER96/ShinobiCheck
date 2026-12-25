using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// What the camera should draw attention to right now. FightBlur and TargetMarker write it, and
/// FightFocusFeature draws it. Static because a renderer feature is an asset and can't reach the scene.
/// </summary>
public static class FightFocus
{
    /// <summary>0 = no depth blur, 1 = full.</summary>
    public static float Blur;
    /// <summary>Distances from the camera between which everything is sharp.</summary>
    public static float Near, Far;

    /// <summary>True while a target is being chosen. The glow outlives it by its fade.</summary>
    public static bool Aiming;
    public static readonly List<Renderer> Glowing = new();
    /// <summary>HDR. Black = no glow.</summary>
    public static Color Glow;

    // The values would otherwise survive into the next play session when domain reload is off.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        Blur = Near = Far = 0f;
        Aiming = false;
        Glow = Color.black;
        Glowing.Clear();
    }
}
