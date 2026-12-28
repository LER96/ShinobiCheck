using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The world as one long scroll, a section for each region. A path climbs through its levels to the
/// boss. Regions that are still closed lie in the dark until the ruler before them falls.
/// </summary>
public class WorldMapPage : DojoPage
{
    [Serializable]
    private struct Section
    {
        public Image picture, emblem;
        public TMP_Text title, status;
        public GameObject closed;
        public TMP_Text closedReason;
        public RectTransform path;
    }

    [SerializeField] private Section[] _sections;
    [SerializeField] private LevelNode _node;
    [Tooltip("Copied for every stretch of path between two levels.")]
    [SerializeField] private Image _trail;
    [Tooltip("How far the path swings to either side.")]
    [SerializeField] private float _swing = 92f;

    private readonly List<(LevelNode node, LevelSO level)> _nodes = new();

    public override void Refresh(DojoScreen dojo)
    {
        CampaignSO campaign = dojo.Campaign;
        if (_nodes.Count == 0) Build(dojo);

        for (int i = 0; i < _sections.Length; i++)
        {
            CampaignSO.Region region = campaign.regions[i];
            bool open = campaign.IsOpen(region, dojo.IsDone);
            int  all  = region.levels.Count + region.bosses.Count;
            int  done = region.levels.Count(dojo.IsDone) + region.bosses.Count(dojo.IsDone);

            _sections[i].closed.SetActive(!open);
            _sections[i].status.text = !open ? "" : done == all ? "Conquered" : $"{done} of {all}";
            if (i > 0) _sections[i].closedReason.text = $"Closed until {campaign.regions[i - 1].ruler} falls";
        }
        foreach (var (node, level) in _nodes)
            node.Show(campaign.IsOpen(level, dojo.IsDone), dojo.IsDone(level), dojo.Theme.seal);
    }

    private void Build(DojoScreen dojo)
    {
        for (int i = 0; i < _sections.Length; i++)
        {
            CampaignSO.Region region = dojo.Campaign.regions[i];
            _sections[i].picture.sprite = region.picture;
            _sections[i].emblem.sprite  = region.emblem;
            _sections[i].title.text     = region.title;

            List<LevelSO> stops = region.levels.Concat(region.bosses).ToList();
            RectTransform path  = _sections[i].path;
            float rise = path.rect.height / stops.Count;
            Vector2 before = default;
            for (int s = 0; s < stops.Count; s++)
            {
                LevelSO level = stops[s];
                bool last  = s == stops.Count - 1;
                var  at    = new Vector2(last ? 0f : s % 2 == 0 ? -_swing : _swing, rise * (s + 0.5f));
                LevelNode node = Instantiate(_node, path);
                ((RectTransform)node.transform).anchoredPosition = at;
                node.Bind(level, s + 1, () => dojo.ShowBriefing(level));
                _nodes.Add((node, level));

                if (s > 0) DrawTrail(path, before, at);
                before = at;
            }
        }
    }

    // Under the nodes, so it seems to pass behind them.
    private void DrawTrail(RectTransform path, Vector2 from, Vector2 to)
    {
        Image trail = Instantiate(_trail, path);
        trail.gameObject.SetActive(true);
        var rect = (RectTransform)trail.transform;
        rect.SetAsFirstSibling();
        rect.anchoredPosition = (from + to) / 2f;
        rect.sizeDelta        = new Vector2(Vector2.Distance(from, to), rect.sizeDelta.y);
        rect.localRotation    = Quaternion.FromToRotation(Vector3.right, to - from);
    }
}
