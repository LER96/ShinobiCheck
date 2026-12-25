using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Health or energy as a row of checkers pieces. A part-used piece is part-filled, so
/// half a heart still shows as half a piece.
/// </summary>
public class PieceRow : MonoBehaviour
{
    [Tooltip("The first piece. Its child is the filled part; the rest are copied from it.")]
    [SerializeField] private Image _emptyPiece;

    private readonly List<Image> _empty = new();
    private readonly List<Image> _full  = new();

    public void Show(float value, int max, Color full, Color empty)
    {
        while (_empty.Count < max)
        {
            Image piece = _empty.Count == 0 ? _emptyPiece : Instantiate(_emptyPiece, transform);
            _empty.Add(piece);
            _full.Add(piece.transform.GetChild(0).GetComponent<Image>());
        }

        for (int i = 0; i < _empty.Count; i++)
        {
            _empty[i].gameObject.SetActive(i < max);
            _empty[i].color     = empty;
            _full[i].color      = full;
            _full[i].fillAmount = Mathf.Clamp01(value - i);
        }
    }
}
