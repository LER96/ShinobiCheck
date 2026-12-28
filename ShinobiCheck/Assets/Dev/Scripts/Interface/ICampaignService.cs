using System.Collections.Generic;

/// <summary>What carries over from one level to the next. It outlives every scene.</summary>
public interface ICampaignService
{
    /// <summary>A brother's level, stats and skills, created from his start values the first time.</summary>
    PlayerProgress ProgressOf(PlayerSO brother);

    /// <summary>The weapons both brothers choose from.</summary>
    WeaponInventory Inventory { get; }

    /// <summary>The level to play. Null = the one the scene is set up with.</summary>
    LevelSO SelectedLevel { get; set; }
    bool IsCompleted(LevelSO level);

    /// <summary>Pays both brothers for a finished mission. The dojo shows the report once.</summary>
    void Finish(LevelSO level, MissionRecord record, IReadOnlyDictionary<PlayerSO, int> killXp);
    MissionReport TakeReport();
}
