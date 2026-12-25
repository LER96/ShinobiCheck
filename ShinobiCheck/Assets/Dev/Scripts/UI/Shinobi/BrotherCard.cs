using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>One brother at the bottom right: his portrait, health and energy. Click it to take control of him.</summary>
public class BrotherCard : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private Image _panel;
    [SerializeField] private Image _ring;
    [SerializeField] private TMP_Text _glyph;
    [Tooltip("Shows the portrait from his data file. Use a round picture with transparent corners.")]
    [SerializeField] private Image _portrait;
    [SerializeField] private TMP_Text _name;
    [SerializeField] private TMP_Text[] _captions;
    [SerializeField] private PieceRow _health;
    [SerializeField] private PieceRow _energy;
    [SerializeField] private CanvasGroup _group;
    [SerializeField] private float _waitingScale = 0.8f;

    public Player Brother { get; private set; }

    public void Bind(Player brother) => Brother = brother;

    public void OnPointerClick(PointerEventData click)
    {
        var party = ServiceLocator.Get<IPartyService>();
        if (party.CanSwitch) party.Switch(Brother);
    }

    public void Refresh(ShinobiThemeSO theme, bool inControl)
    {
        ShinobiThemeSO.BrotherLook look = theme.For(Brother);
        _panel.color = look.panel;
        _ring.color  = _glyph.color = _name.color = look.text;
        _glyph.text  = look.glyph;

        // Until he has a portrait, the painted character stands in for it.
        _portrait.sprite = Brother.Data.Portrait;
        _portrait.gameObject.SetActive(_portrait.sprite);
        _glyph.enabled = !_portrait.sprite;
        _name.text   = look.displayName;
        foreach (TMP_Text caption in _captions) caption.color = look.muted;

        _health.Show(Brother.CurrentHP,     Mathf.CeilToInt(Brother.MaxHP),     theme.seal, look.muted);
        _energy.Show(Brother.CurrentEnergy, Mathf.CeilToInt(Brother.MaxEnergy), look.text,  look.muted);

        _group.alpha = Brother.IsDead ? 0.35f : inControl ? 1f : 0.85f;
        transform.DOKill();
        transform.DOScale(inControl ? 1f : _waitingScale, 0.25f).SetEase(Ease.OutCubic).SetLink(gameObject);
    }
}
