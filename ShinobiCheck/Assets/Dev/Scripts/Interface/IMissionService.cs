/// <summary>Follows the running mission: its bonus objectives, and leaving it.</summary>
public interface IMissionService
{
    LevelSO Level { get; }
    MissionRecord Record { get; }

    /// <summary>XP for a kill. It is only paid if the mission is finished.</summary>
    void AddKill(Player killer, int xp);

    /// <summary>Back to the dojo. Pays out when the mission is finished.</summary>
    void Leave();
    void Retry();
}
