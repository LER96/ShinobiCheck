/// <summary>What has happened in this mission so far. No scene access, so the objectives can be tested alone.</summary>
public class MissionRecord
{
    public int   turns;
    public float seconds;
    public bool  detected;
    public bool  someoneFell;
    public bool  finished;

    public ObjectiveState StateOf(MissionObjective objective)
    {
        bool kept = objective.type switch
        {
            ObjectiveType.NotDetected   => !detected,
            ObjectiveType.WithinTurns   => turns <= objective.amount,
            ObjectiveType.WithinMinutes => seconds <= objective.amount * 60f,
            _                           => !someoneFell
        };
        return !kept ? ObjectiveState.Failed : finished ? ObjectiveState.Done : ObjectiveState.Open;
    }
}
