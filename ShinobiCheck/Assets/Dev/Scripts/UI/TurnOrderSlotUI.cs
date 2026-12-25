using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>One square of the turn-order strip: a checkers disc for a brother, a pawn for an enemy.</summary>
public class TurnOrderSlotUI : MonoBehaviour
{
    [SerializeField] private Image _square;
    [SerializeField] private Image _pawn;
    [SerializeField] private Image _disc;
    [SerializeField] private Image _discRing;
    [SerializeField] private TMP_Text _glyph;
    [SerializeField] private Image _currentFrame;
    [SerializeField] private Color _lightSquare = new(0.894f, 0.855f, 0.773f);
    [SerializeField] private Color _darkSquare  = new(0.141f, 0.118f, 0.122f);

    public void Bind(Character character, bool isCurrent, bool onLightSquare, ShinobiThemeSO theme)
    {
        gameObject.SetActive(true);
        _square.color = onLightSquare ? _lightSquare : _darkSquare;
        _currentFrame.enabled = isCurrent;
        _currentFrame.color   = theme.seal;

        var brother = character as Player;
        _pawn.enabled = !brother;
        _pawn.color   = onLightSquare ? _darkSquare : _lightSquare;
        _disc.enabled = _discRing.enabled = _glyph.enabled = brother;
        if (!brother) return;

        ShinobiThemeSO.BrotherLook look = theme.For(brother);
        _disc.color = look.panel;
        _discRing.color = _glyph.color = look.text;
        _glyph.text = look.glyph;
    }
}
