using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The two brothers and which one you are currently driving.
///
/// This replaces IPlayerService, whose single PlayerCharacter field was read
/// from twenty places with three different meanings. Each caller now has to say
/// which it wants:
///
///   Active          — input, camera, HUD, ability bar. The brother you control.
///   Nearest / Any   — enemy vision and targeting. Either brother will do.
///   (an argument)   — combat. The specific brother in this fight.
/// </summary>
public interface IPartyService
{
    IReadOnlyList<Player> Brothers { get; }
    Player Active { get; }

    /// <summary>What the map camera and the fog follow. Glides across when control changes hands.</summary>
    Transform Focus { get; }

    bool AnyAlive { get; }
    bool CanSwitch { get; }

    /// <summary>The switch button. False when mid-move or alone.</summary>
    bool ToggleActive();

    /// <summary>Deliberate switch. Refuses if the brother is not in the party.</summary>
    bool Switch(Player brother);

    /// <summary>
    /// An enemy caught this brother — control snaps to him whether or not a
    /// voluntary switch would have been allowed.
    /// </summary>
    void ForceActive(Player brother);

    /// <summary>Closest living brother to a board cell, for enemy targeting.</summary>
    Player Nearest(Vector2Int from);

    void Register(Player brother);
}
