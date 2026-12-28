using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using Random = UnityEngine.Random;

/// <summary>
/// Helldivers-style directional deflect. Shows a random sequence of arrows (↑ ↓ ← →);
/// the player must input them in order (arrow keys / WASD / D-pad / left stick) before
/// the timer runs out. Completing it = a successful deflect; a wrong arrow or a timeout
/// fails. Launched deliberately when the player chooses Deflect — it is never random.
/// </summary>
public class DeflectSequenceQTE : MonoBehaviour
{
    public enum Direction { Up, Down, Left, Right }

    [Header("Display")]
    [SerializeField] private QTEStepIcon _stepPrefab;
    [SerializeField] private Transform _iconContainer;
    [Tooltip("Optional arrow sprites, indexed Up, Down, Left, Right. If empty, the text glyphs ↑ ↓ ← → are used.")]
    [SerializeField] private Sprite[] _arrowSprites = new Sprite[4];

    [Header("Length & Timing")]
    [SerializeField] private int _minSteps = 4;
    [SerializeField] private int _maxSteps = 6;
    [Tooltip("Seconds to complete the whole sequence.")]
    [SerializeField] private float _timeLimit = 3f;
    [SerializeField] private Image _timerBar;   // Image, Type = Filled

    private static readonly string[] Glyphs = { "↑", "↓", "←", "→" }; // ↑ ↓ ← →

    private readonly List<Direction> _sequence = new();
    private readonly List<QTEStepIcon> _icons = new();
    private int _index;
    private float _timer, _total;
    private bool _active;
    private Action<bool> _onComplete;

    /// <summary>Start a fresh random arrow sequence. <paramref name="onComplete"/> fires true on success.</summary>
    public void Begin(float extraSeconds, Action<bool> onComplete)
    {
        _onComplete = onComplete;
        BuildSequence();
        _index = 0;
        _timer = _total = _timeLimit + extraSeconds;
        _active = _sequence.Count > 0;
        if (_timerBar) _timerBar.fillAmount = 1f;
        gameObject.SetActive(true);
    }

    /// <summary>Stop without reporting a result.</summary>
    public void Cancel()
    {
        _active = false;
        gameObject.SetActive(false);
    }

    private void BuildSequence()
    {
        foreach (QTEStepIcon icon in _icons)
            if (icon) Destroy(icon.gameObject);
        _icons.Clear();
        _sequence.Clear();

        int steps = Random.Range(_minSteps, _maxSteps + 1);
        for (int i = 0; i < steps; i++)
        {
            Direction d = (Direction)Random.Range(0, 4);
            _sequence.Add(d);

            if (_stepPrefab && _iconContainer)
            {
                QTEStepIcon icon = Instantiate(_stepPrefab, _iconContainer);
                Sprite sprite = (int)d < _arrowSprites.Length ? _arrowSprites[(int)d] : null;
                icon.Set(sprite, Glyphs[(int)d], false);
                _icons.Add(icon);
            }
        }
    }

    private void Update()
    {
        if (!_active) return;

        _timer -= Time.deltaTime;
        if (_timerBar) _timerBar.fillAmount = Mathf.Clamp01(_timer / _total);
        if (_timer <= 0f) { Finish(false); return; } // timed out

        if (!TryReadDirection(out Direction pressed)) return;

        if (pressed == _sequence[_index])
        {
            if (_index < _icons.Count) _icons[_index].SetDone(true);
            _index++;
            if (_index >= _sequence.Count) Finish(true);
        }
        else
        {
            Finish(false); // wrong arrow (change to `return;` for a lenient version)
        }
    }

    // Returns the direction pressed this frame, if any (arrows / WASD / D-pad / left stick).
    private bool TryReadDirection(out Direction dir)
    {
        Keyboard kb = Keyboard.current;
        Gamepad gp = Gamepad.current;

        if (Pressed(kb?.upArrowKey,    kb?.wKey, gp?.dpad.up,    gp?.leftStick.up))    { dir = Direction.Up;    return true; }
        if (Pressed(kb?.downArrowKey,  kb?.sKey, gp?.dpad.down,  gp?.leftStick.down))  { dir = Direction.Down;  return true; }
        if (Pressed(kb?.leftArrowKey,  kb?.aKey, gp?.dpad.left,  gp?.leftStick.left))  { dir = Direction.Left;  return true; }
        if (Pressed(kb?.rightArrowKey, kb?.dKey, gp?.dpad.right, gp?.leftStick.right)) { dir = Direction.Right; return true; }

        dir = Direction.Up;
        return false;
    }

    private static bool Pressed(params ButtonControl[] controls)
    {
        foreach (ButtonControl c in controls)
            if (c != null && c.wasPressedThisFrame) return true;
        return false;
    }

    private void Finish(bool success)
    {
        _active = false;
        _onComplete?.Invoke(success);
    }
}
