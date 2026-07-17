using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// One glyph in a deflect button-sequence (e.g. shows "A" or an icon, and a check
/// mark once the player has pressed it correctly).
/// </summary>
public class QTEStepIcon : MonoBehaviour
{
    [SerializeField] private Image _icon;
    [SerializeField] private TMP_Text _label;
    [SerializeField] private GameObject _doneMark;   // shown once this step is hit

    public void Set(Sprite icon, string label, bool done)
    {
        if (_icon != null)
        {
            _icon.sprite  = icon;
            _icon.enabled = icon != null;
        }
        if (_label != null) _label.text = label;
        SetDone(done);
    }

    public void SetDone(bool done)
    {
        if (_doneMark != null) _doneMark.SetActive(done);
    }
}
