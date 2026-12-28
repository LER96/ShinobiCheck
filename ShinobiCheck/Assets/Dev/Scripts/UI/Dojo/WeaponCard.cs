using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>One weapon in the inventory. Click it to put it in the chosen slot.</summary>
public class WeaponCard : MonoBehaviour, IPointerEnterHandler
{
    [SerializeField] private Button _button;
    [SerializeField] private Image _back, _seal;
    [SerializeField] private TMP_Text _glyph, _name, _numbers;
    [Tooltip("Small portraits of the brothers who carry it: Hikaru, then Kage.")]
    [SerializeField] private Image[] _carriers;

    private Action _onHover;

    public void Bind(SkillNodeSO weapon, Sprite[] portraits, Action onClick, Action onHover)
    {
        _glyph.text   = weapon.glyph;
        _name.text    = weapon.skillName;
        _numbers.text = $"{weapon.combatDamageModifier:0.#} damage, {weapon.staminaCost} energy";
        for (int i = 0; i < _carriers.Length; i++) _carriers[i].sprite = portraits[i];
        _button.onClick.AddListener(() => onClick());
        _onHover = onHover;
    }

    /// <param name="mine">The brother you are choosing for carries it.</param>
    public void Show(bool mine, bool[] carriedBy, Color seal)
    {
        _seal.color = seal;
        _back.color = mine ? new Color(seal.r, seal.g, seal.b, 0.18f) : new Color(0f, 0f, 0f, 0.06f);
        for (int i = 0; i < _carriers.Length; i++) _carriers[i].enabled = carriedBy[i];
    }

    public void OnPointerEnter(PointerEventData eventData) => _onHover?.Invoke();
}
