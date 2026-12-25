using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>One choice in the command window.</summary>
public class CommandRow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    [SerializeField] private Image _stroke;            // red brush stroke behind the highlighted row
    [SerializeField] private TMP_Text _glyph;
    [SerializeField] private Image _icon;
    [SerializeField] private TMP_Text _label;
    [SerializeField] private TMP_Text _count;
    [SerializeField] private TMP_Text _arrow;
    [SerializeField] private PieceRow _pieces;
    [SerializeField] private Image _keyCap;
    [SerializeField] private TMP_Text _keyLabel;
    [SerializeField] private CanvasGroup _group;

    private CommandOption _option;
    private ShinobiThemeSO _theme;
    private ShinobiThemeSO.BrotherLook _look;
    private Action _onHover, _onLeave, _onClick;

    public void Bind(CommandOption option, ShinobiThemeSO theme, ShinobiThemeSO.BrotherLook look,
                     Action onHover, Action onLeave, Action onClick)
    {
        _option  = option;
        _theme   = theme;
        _look    = look;
        _onHover = onHover;
        _onLeave = onLeave;
        _onClick = onClick;

        _label.text = option.label;
        _glyph.text = option.glyph;
        _glyph.gameObject.SetActive(!option.icon);
        _icon.sprite = option.icon;
        _icon.gameObject.SetActive(option.icon);

        _count.text = $"x{option.count}";
        _count.gameObject.SetActive(option.count >= 0);
        _arrow.gameObject.SetActive(option.opensMenu);
        _pieces.gameObject.SetActive(option.cost > 0 || option.health);
        _keyLabel.text = option.key;
        _keyCap.gameObject.SetActive(!string.IsNullOrEmpty(option.key));

        _group.alpha = option.Enabled ? 1f : 0.42f;
        SetHighlighted(false);
    }

    public void SetHighlighted(bool on)
    {
        _stroke.enabled = on;
        _stroke.color   = _theme.seal;

        Color main  = on ? Color.white : _look.text;
        Color quiet = on ? Color.white : _look.muted;
        _label.color = _glyph.color = _icon.color = main;
        _count.color = _arrow.color = _keyCap.color = _keyLabel.color = quiet;

        if (_option.health)
            _pieces.Show(_option.health.CurrentHP, Mathf.CeilToInt(_option.health.MaxHP), on ? Color.white : _theme.seal, quiet);
        else if (_option.cost > 0)
            _pieces.Show(_option.cost, _option.cost, main, quiet);
    }

    public void OnPointerEnter(PointerEventData eventData) => _onHover?.Invoke();
    public void OnPointerExit(PointerEventData eventData)  => _onLeave?.Invoke();
    public void OnPointerClick(PointerEventData eventData) => _onClick?.Invoke();
}
