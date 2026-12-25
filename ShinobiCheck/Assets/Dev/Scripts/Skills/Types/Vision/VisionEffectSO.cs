/// <summary>How much of an enemy's sight a brother can read. Each level adds to the one before.</summary>
public enum SightLevel
{
    None,
    Direction,      // where he looks and where he steps next
    Range,          // and every tile he watches
    Route           // and his whole route
}

/// <summary>A Vision skill. It only changes what is drawn: enemies see the same either way.</summary>
public abstract class VisionEffectSO : SkillEffectSO
{
    public abstract SightLevel Level { get; }

    public override void Apply(Player player) { }
}
