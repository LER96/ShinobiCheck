using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>Raise a brother's stats. Points spent during this visit can still be taken back.</summary>
public class StatsPage : DojoPage
{
    [SerializeField] private BrotherHeader _header;
    [SerializeField] private Transform _list;
    [SerializeField] private StatRow _row;
    [SerializeField] private TMP_Text _help;

    private readonly List<(StatRow row, StatRulesSO.Entry stat)> _rows = new();
    private readonly Dictionary<(int brother, StatType stat), int> _onArrival = new();

    public override void Refresh(DojoScreen dojo)
    {
        if (_rows.Count == 0) Build(dojo);

        PlayerProgress progress = dojo.Progress;
        _header.Refresh(dojo, "stat", p => p.statPoints);
        _help.color = dojo.Look.muted;
        foreach (var (row, stat) in _rows)
            row.Show(stat, progress, progress.stats[stat.type] > _onArrival[(dojo.Brother, stat.type)], dojo.Theme, dojo.Look);
    }

    private void Build(DojoScreen dojo)
    {
        foreach (StatRulesSO.Entry stat in dojo.Progress.stats.Rules.Stats)
        {
            for (int i = 0; i < dojo.Campaign.brothers.Count; i++) _onArrival[(i, stat.type)] = dojo.ProgressOf(i).stats[stat.type];

            StatRow row = Instantiate(_row, _list);
            row.Bind(() => { dojo.Progress.Raise(stat.type);    dojo.Refresh(); },
                     () => { dojo.Progress.TakeBack(stat.type); dojo.Refresh(); },
                     () => _help.text = stat.description);
            _rows.Add((row, stat));
        }
    }
}
