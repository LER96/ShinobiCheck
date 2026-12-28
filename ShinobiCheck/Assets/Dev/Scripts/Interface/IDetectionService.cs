using System.Collections.Generic;

/// <summary>
/// Who notices the brothers, and how much. Meters change only on a step: a brother's own, or
/// an enemy's at the end of his turn.
/// </summary>
public interface IDetectionService
{
    DetectionRulesSO Rules { get; }

    /// <summary>How much an enemy this far away notices of him in one look.</summary>
    int Gain(Player brother, int distance, bool moved);

    /// <summary>Everyone who would notice something if he moved there now. Changes nothing.</summary>
    List<DetectionForecast> Forecast(Player brother, GridTile destination);

    /// <summary>Makes a forecast happen, once the move it was made for is over.</summary>
    void Apply(Player brother, List<DetectionForecast> step);

    /// <summary>An enemy's turn is over: he takes a look from where he is now.</summary>
    void LookAround(BaseEnemy enemy);

    /// <summary>A fight gets louder every round. Everyone in earshot comes to it.</summary>
    /// <returns>Those who had not noticed anything until now.</returns>
    List<BaseEnemy> HearFight(Player brother, int round);
}
