using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// <summary>
/// Button-sequence deflect mini-game. Shows a random sequence of inputs; the player
/// must press them in order (keyboard or gamepad) before the defense window closes.
/// Completing the sequence = a successful deflect; a wrong press fails immediately.
/// The time limit itself is enforced by CombatManager's defense window.
/// </summary>
public class DeflectSequenceQTE : MonoBehaviour
{
    [Serializable]
    public struct QTEButton
    {
        public Key key;            // keyboard key
        public GamepadButton pad;  // matching gamepad button
        public Sprite icon;        // glyph shown to the player (optional)
        public string label;       // fallback text, e.g. "A"
    }

    [Header("Input Pool")]
    [Tooltip("Possible inputs the sequence is built from. Set a keyboard key + gamepad button (+ icon/label) per entry.")]
    [SerializeField] private QTEButton[] _pool;

    [Header("Display")]
    [SerializeField] private QTEStepIcon _stepPrefab;
    [SerializeField] private Transform _iconContainer;

    [Header("Length")]
    [SerializeField] private int _minSteps = 3;
    [SerializeField] private int _maxSteps = 5;

    private readonly List<int> _sequence = new();       // indices into _pool
    private readonly List<QTEStepIcon> _icons = new();
    private int _index;
    private bool _active;
    private Action<bool> _onComplete;                   // true = deflect succeeded

    /// <summary>Start a fresh random sequence. <paramref name="onComplete"/> fires on success/fail.</summary>
    public void Begin(Action<bool> onComplete)
    {
        _onComplete = onComplete;
        BuildSequence();
        _index = 0;
        _active = _sequence.Count > 0;
        gameObject.SetActive(true);
    }

    /// <summary>Stop listening without reporting a result (e.g. the window timed out).</summary>
    public void Cancel()
    {
        _active = false;
        gameObject.SetActive(false);
    }

    private void BuildSequence()
    {
        foreach (QTEStepIcon icon in _icons)
            if (icon != null) Destroy(icon.gameObject);
        _icons.Clear();
        _sequence.Clear();

        if (_pool == null || _pool.Length == 0) return;

        int steps = Random.Range(_minSteps, _maxSteps + 1);
        for (int i = 0; i < steps; i++)
        {
            int idx = Random.Range(0, _pool.Length);
            _sequence.Add(idx);

            if (_stepPrefab != null && _iconContainer != null)
            {
                QTEStepIcon icon = Instantiate(_stepPrefab, _iconContainer);
                icon.Set(_pool[idx].icon, _pool[idx].label, false);
                _icons.Add(icon);
            }
        }
    }

    private void Update()
    {
        if (!_active) return;

        int pressed = ReadPressedPoolButton();
        if (pressed < 0) return; // nothing relevant pressed this frame

        if (pressed == _sequence[_index])
        {
            if (_index < _icons.Count) _icons[_index].SetDone(true);
            _index++;
            if (_index >= _sequence.Count) Finish(true);   // whole sequence hit
        }
        else
        {
            Finish(false); // wrong button -> deflect failed (change to `return;` for a lenient version)
        }
    }

    // Returns the pool index pressed this frame, or -1. Non-pool keys are ignored.
    private int ReadPressedPoolButton()
    {
        for (int i = 0; i < _pool.Length; i++)
        {
            if (Keyboard.current != null && _pool[i].key != Key.None &&
                Keyboard.current[_pool[i].key].wasPressedThisFrame)
                return i;

            if (Gamepad.current != null &&
                Gamepad.current[_pool[i].pad].wasPressedThisFrame)
                return i;
        }
        return -1;
    }

    private void Finish(bool success)
    {
        _active = false;
        _onComplete?.Invoke(success);
    }
}
