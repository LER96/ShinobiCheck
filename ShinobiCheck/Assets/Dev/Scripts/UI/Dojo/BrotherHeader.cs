using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The top of the stats and skills pages: which brother, his level and what he has to spend.</summary>
public class BrotherHeader : MonoBehaviour
{
    [Serializable]
    private struct Portrait
    {
        public Button button;
        public Image  picture, ring;
        public TMP_Text points;            // how many he has left to spend
    }

    [SerializeField] private Image _panel;
    [SerializeField] private Portrait[] _brothers;
    [SerializeField] private TMP_Text _name, _level, _xp, _points;
    [SerializeField] private Image _xpTrack, _xpFill, _rule;

    private bool _wired;

    /// <param name="kind">"stat" or "skill": the points this page spends.</param>
    public void Refresh(DojoScreen dojo, string kind, Func<PlayerProgress, int> pointsOf)
    {
        if (!_wired) Wire(dojo);

        PlayerProgress progress = dojo.Progress;
        ShinobiThemeSO.BrotherLook look = dojo.Look;
        Color seal = dojo.Theme.seal;

        _panel.color  = look.panel;
        _name.color   = _level.color = look.text;
        _xp.color     = look.muted;
        _rule.color   = _xpTrack.color = look.rule;
        _xpFill.color = seal;

        _name.text  = look.displayName;
        _level.text = $"Level {progress.level}";
        int needed  = progress.XpForNextLevel;
        _xp.text    = needed > 0 ? $"{progress.xp} / {needed} XP" : "Highest level";
        _xpFill.fillAmount = needed > 0 ? (float)progress.xp / needed : 1f;

        int left = pointsOf(progress);
        _points.text  = $"{left} {kind} point{(left == 1 ? "" : "s")}";
        _points.color = left > 0 ? seal : look.muted;

        for (int i = 0; i < _brothers.Length; i++)
        {
            bool chosen = i == dojo.Brother;
            int  open   = pointsOf(dojo.ProgressOf(i));
            _brothers[i].ring.color    = chosen ? seal : look.muted;
            _brothers[i].picture.color = chosen ? Color.white : new Color(1f, 1f, 1f, 0.55f);
            _brothers[i].points.transform.parent.gameObject.SetActive(open > 0);
            _brothers[i].points.text = open.ToString();
        }
    }

    private void Wire(DojoScreen dojo)
    {
        _wired = true;
        for (int i = 0; i < _brothers.Length; i++)
        {
            int at = i;
            _brothers[i].picture.sprite = dojo.Campaign.brothers[i].Portrait;
            _brothers[i].button.onClick.AddListener(() => dojo.Choose(at));
        }
    }
}
