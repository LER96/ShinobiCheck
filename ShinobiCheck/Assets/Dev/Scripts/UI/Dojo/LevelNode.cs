using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>One level on the world map: a number, or the piece of the boss who waits there.</summary>
public class LevelNode : MonoBehaviour
{
    [SerializeField] private Button _button;
    [SerializeField] private Image _disc, _ring, _emblem, _lock;
    [SerializeField] private TMP_Text _number, _name;

    [Header("Look")]
    [SerializeField] private Color _ink   = new(0.11f, 0.09f, 0.09f);
    [SerializeField] private Color _paper = new(0.94f, 0.91f, 0.85f);
    [SerializeField] private float _bossSize = 1.35f;

    private bool _open, _done;

    public void Bind(LevelSO level, int number, Action onChoose)
    {
        _name.text   = level.displayName;
        _number.text = number.ToString();
        _emblem.sprite  = level.bossEmblem;
        _emblem.enabled = level.bossEmblem;
        _number.enabled = !level.bossEmblem;
        if (level.bossEmblem) _button.transform.localScale = Vector3.one * _bossSize;
        _button.onClick.AddListener(() => onChoose());
    }

    public void Show(bool open, bool done, Color seal)
    {
        _open = open;
        _done = done;
        _button.interactable = open;
        _disc.color = done ? seal : _paper;
        _ring.color = done ? _paper : open ? seal : _ink;
        _number.color = _emblem.color = done ? Color.white : _ink;
        _name.color = open ? _ink : new Color(_ink.r, _ink.g, _ink.b, 0.55f);
        _lock.enabled = !open;
        _disc.color   = new Color(_disc.color.r, _disc.color.g, _disc.color.b, open ? 1f : 0.6f);
        _ring.transform.localScale = Vector3.one;
    }

    // The ones still to do breathe, so the eye finds the way on.
    private void Update()
    {
        if (_open && !_done) _ring.transform.localScale = Vector3.one * (1.06f + 0.06f * Mathf.Sin(Time.time * 3f));
    }
}
