using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The brothers' progress between levels. Not a scene object, because it has to survive loading the
/// next one. It lasts until the game is closed: nothing is saved to disk yet.
/// </summary>
public class CampaignService : ICampaignService
{
    private readonly Dictionary<PlayerSO, PlayerProgress> _progress = new();
    private readonly HashSet<LevelSO> _completed = new();
    private MissionReport _report;

    public LevelSO SelectedLevel { get; set; }
    public WeaponInventory Inventory { get; } = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Create() => ServiceLocator.Register<ICampaignService>(new CampaignService());

    public PlayerProgress ProgressOf(PlayerSO brother)
    {
        if (!_progress.TryGetValue(brother, out PlayerProgress progress))
            _progress[brother] = progress = new PlayerProgress(brother, Inventory);
        return progress;
    }

    public bool IsCompleted(LevelSO level) => _completed.Contains(level);

    public void Finish(LevelSO level, MissionRecord record, IReadOnlyDictionary<PlayerSO, int> killXp)
    {
        _completed.Add(level);
        _report = new MissionReport { level = level };
        _report.lines.Add(new MissionReport.Line { text = "Every enemy defeated", xp = level.missionXp, earned = true });
        int shared = level.missionXp;
        foreach (MissionObjective objective in level.objectives)
        {
            bool earned = record.StateOf(objective) == ObjectiveState.Done;
            if (earned) shared += objective.xp;
            _report.lines.Add(new MissionReport.Line { text = objective.Text, xp = objective.xp, earned = earned });
        }

        foreach (var (brother, progress) in _progress)
        {
            killXp.TryGetValue(brother, out int kills);
            var result = new MissionReport.BrotherResult { brother = brother, killXp = kills, totalXp = shared + kills, levelBefore = progress.level };
            progress.AddXp(result.totalXp);
            result.levelAfter = progress.level;
            _report.brothers.Add(result);
        }
    }

    public MissionReport TakeReport()
    {
        MissionReport report = _report;
        _report = null;
        return report;
    }
}
