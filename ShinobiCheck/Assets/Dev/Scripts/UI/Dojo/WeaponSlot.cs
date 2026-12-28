using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>One of a brother's three weapon slots. Click it to choose it, then pick a weapon.</summary>
public class WeaponSlot : MonoBehaviour, IPointerEnterHandler
{
    [SerializeField] private Button _button, _putBack;
    [SerializeField] private Image _back, _frame, _seal;
    [SerializeField] private TMP_Text _glyph, _name;

    private Action _onHover;

    public void Bind(Action onClick, Action onPutBack, Action onHover)
    {
        _button.onClick.AddListener(() => onClick());
        _putBack.onClick.AddListener(() => onPutBack());
        _onHover = onHover;
    }

    public void Show(SkillNodeSO weapon, bool chosen, bool canPutBack, Color seal)
    {
        _seal.enabled = _glyph.enabled = weapon;
        _seal.color   = seal;
        _glyph.text   = weapon ? weapon.glyph : "";
        _name.text    = weapon ? weapon.skillName : "Empty";
        _name.color   = new Color(0.11f, 0.09f, 0.09f, weapon ? 1f : 0.45f);
        _frame.color  = chosen ? seal : new Color(0.11f, 0.09f, 0.09f, 0.22f);
        _back.color   = chosen ? new Color(seal.r, seal.g, seal.b, 0.12f) : new Color(0f, 0f, 0f, 0.05f);
        _putBack.gameObject.SetActive(weapon && canPutBack);
    }

    public void OnPointerEnter(PointerEventData eventData) => _onHover?.Invoke();
}
