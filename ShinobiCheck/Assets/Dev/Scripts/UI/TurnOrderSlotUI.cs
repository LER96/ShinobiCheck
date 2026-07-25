using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// One portrait in the combat turn-order bar. Bound by CombatTurnOrderHUD.
/// </summary>
public class TurnOrderSlotUI : MonoBehaviour
{
    [SerializeField] private Image _portrait;
    [SerializeField] private Image _activeFrame;   // shown only on the acting combatant
    [SerializeField] private Image _healthFill;    // optional Filled image (fillAmount 0..1)
    [SerializeField] private TMP_Text _nameLabel;

    public void Bind(Character character, bool isCurrent)
    {
        if (!character)
        {
            gameObject.SetActive(false);
            return;
        }
        gameObject.SetActive(true);

        CharacterSO data = character.Data;
        if (_portrait && data  && data.Portrait)
            _portrait.sprite = data.Portrait;

        if (_nameLabel)
            _nameLabel.text = (data && !string.IsNullOrEmpty(data.DisplayName))
                ? data.DisplayName
                : character.name;

        if (_activeFrame ) _activeFrame.enabled = !isCurrent;
        if (_healthFill) _healthFill.fillAmount = character.HealthRatio;
    }
}
