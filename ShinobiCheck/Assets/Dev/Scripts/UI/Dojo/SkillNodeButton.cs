using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static Constants;

/// <summary>One skill on the tree. Click it to read about it on the right.</summary>
public class SkillNodeButton : MonoBehaviour, IPointerEnterHandler
{
    [SerializeField] private Button _button;
    [SerializeField] private Image _disc, _ring, _chosen;
    [SerializeField] private TMP_Text _glyph, _name;
    [SerializeField] private GameObject _priceTag;
    [SerializeField] private TMP_Text _price;

    private Action _onLook;

    public void Bind(SkillNodeSO skill, Action onLook)
    {
        _glyph.text = skill.glyph;
        _name.text  = skill.skillName;
        _price.text = skill.pointCost.ToString();
        _onLook     = onLook;
        _button.onClick.AddListener(() => onLook());
    }

    public void Show(SkillNodeState state, bool chosen, ShinobiThemeSO theme, ShinobiThemeSO.BrotherLook look)
    {
        bool owned = state == SkillNodeState.Owned, available = state == SkillNodeState.Available;
        bool near  = owned || available || state == SkillNodeState.NeedsPoints;      // the rest is further down the branch

        _disc.color  = owned ? theme.seal : Faded(look.muted, 0.18f);
        _ring.color  = owned || available ? theme.seal : look.muted;
        _glyph.color = owned ? Color.white : near ? look.text : Faded(look.text, 0.35f);
        _name.color  = near ? look.text : Faded(look.text, 0.45f);
        _priceTag.SetActive(!owned);
        _priceTag.GetComponent<Image>().color = available ? theme.seal : look.muted;
        _chosen.enabled = chosen;
        _chosen.color   = look.text;
    }

    private static Color Faded(Color colour, float alpha) => new(colour.r, colour.g, colour.b, alpha);

    public void OnPointerEnter(PointerEventData eventData) => _onLook?.Invoke();
}
