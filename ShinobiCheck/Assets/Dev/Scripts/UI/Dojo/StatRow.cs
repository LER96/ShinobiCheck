using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>One stat in the dojo: its points, what they give, and the buttons to change them.</summary>
public class StatRow : MonoBehaviour, IPointerEnterHandler
{
    [SerializeField] private Image _seal;
    [SerializeField] private TMP_Text _glyph, _name, _effect;
    [SerializeField] private PieceRow _points;
    [SerializeField] private Button _raise, _takeBack;

    private Action _onHover;

    public void Bind(Action raise, Action takeBack, Action onHover)
    {
        _raise.onClick.AddListener(() => raise());
        _takeBack.onClick.AddListener(() => takeBack());
        _onHover = onHover;
    }

    /// <param name="canTakeBack">Only points spent during this visit can be taken back.</param>
    public void Show(StatRulesSO.Entry stat, PlayerProgress progress, bool canTakeBack, ShinobiThemeSO theme, ShinobiThemeSO.BrotherLook look)
    {
        int points   = progress.stats[stat.type];
        bool canRaise = progress.CanRaise(stat.type);

        _seal.color   = points > 0 ? theme.seal : look.muted;
        _glyph.text   = stat.glyph;
        _name.text    = stat.displayName;
        _name.color   = look.text;
        _effect.color = look.muted;
        _points.Show(points, progress.stats.Rules.maxPoints, theme.seal, look.muted);

        string now = points > 0 ? progress.stats.Describe(stat.type, points) : null;
        string next = canRaise ? $"<color=#{ColorUtility.ToHtmlStringRGB(theme.seal)}>{progress.stats.Describe(stat.type, points + 1)}</color>" : null;
        _effect.text = now == null ? next ?? stat.description : next == null ? now : $"{now}  ›  {next}";

        SetButton(_raise, canRaise, theme.seal);
        SetButton(_takeBack, canTakeBack, look.muted);
    }

    // Hidden rather than greyed out: a row of dead buttons says nothing.
    private static void SetButton(Button button, bool usable, Color colour)
    {
        button.gameObject.SetActive(usable);
        button.image.color = colour;
    }

    public void OnPointerEnter(PointerEventData eventData) => _onHover?.Invoke();
}
