using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// The single window at the bottom left. Every choice in a fight and on the map goes
/// through it: whoever owns the current step calls Show with a CommandMenu.
/// </summary>
public class CommandWindow : MonoBehaviour
{
    [SerializeField] private ShinobiThemeSO _theme;
    [SerializeField] private GameObject _root;

    [Header("Parts")]
    [SerializeField] private Image _panel;
    [SerializeField] private Image _sealStamp;
    [SerializeField] private TMP_Text _sealGlyph;
    [SerializeField] private TMP_Text _title;
    [SerializeField] private TMP_Text _subtitle;
    [SerializeField] private Transform _rowContainer;
    [SerializeField] private CommandRow _rowPrefab;
    [SerializeField] private GameObject _helpArea;
    [SerializeField] private Image _helpRule;
    [SerializeField] private TMP_Text _help;
    [SerializeField] private GameObject _fuseArea;
    [SerializeField] private Image _fuseTrack;
    [SerializeField] private Image _fuse;

    private readonly List<CommandRow> _rows = new();
    private CommandMenu _menu;
    private int _index = -1;

    public ShinobiThemeSO Theme => _theme;
    public CommandMenu Current  => _menu;

    private void Awake() => Hide();

    public void Show(CommandMenu menu, ShinobiThemeSO.BrotherLook look, int startAt = 0)
    {
        _menu  = menu;
        _index = -1;
        _root.SetActive(true);

        _panel.color     = look.panel;
        _sealStamp.color = _theme.seal;
        _sealGlyph.text  = menu.glyph;
        _title.text      = menu.title;
        _title.color     = look.text;
        _subtitle.text   = menu.subtitle;
        _subtitle.color  = _help.color = look.muted;
        _helpRule.color  = _fuseTrack.color = look.rule;
        _fuse.color      = _theme.seal;

        while (_rows.Count < menu.options.Count) _rows.Add(Instantiate(_rowPrefab, _rowContainer));
        for (int i = 0; i < _rows.Count; i++)
        {
            bool used = i < menu.options.Count;
            _rows[i].gameObject.SetActive(used);
            if (!used) continue;
            int at = i;
            _rows[i].Bind(menu.options[i], _theme, look, () => Highlight(at), OnPointerLeft, () => { Highlight(at); Choose(); });
        }

        bool hasHelp = menu.options.Exists(o => !string.IsNullOrEmpty(o.help));
        _helpArea.SetActive(hasHelp);
        _help.text = string.Empty;
        _fuseArea.SetActive(false);

        if (menu.keyboard && menu.options.Count > 0) Highlight(Mathf.Clamp(startAt, 0, menu.options.Count - 1));
    }

    public void Hide()
    {
        _menu = null;
        _root.SetActive(false);
    }

    /// <summary>The line that burns down while the player has to react. 1 = full.</summary>
    public void SetFuse(float remaining)
    {
        _fuseArea.SetActive(true);
        _fuse.fillAmount = remaining;
    }

    private void Update()
    {
        if (_menu == null || !_menu.keyboard || Keyboard.current == null) return;
        Keyboard kb = Keyboard.current;
        int count = _menu.options.Count;

        if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame)
            Highlight((_index - 1 + count) % count);
        else if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame)
            Highlight((_index + 1) % count);
        else if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
            Choose();
        else if (kb.escapeKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame)
            _menu.back?.Invoke();
    }

    // With the keyboard in play there is always a highlighted row; with the mouse alone only while on it.
    private void OnPointerLeft()
    {
        if (_menu != null && !_menu.keyboard) Highlight(-1);
    }

    private void Highlight(int index)
    {
        if (_menu == null || index == _index) return;
        _index = index;
        for (int i = 0; i < _menu.options.Count; i++) _rows[i].SetHighlighted(i == index);

        if (index < 0) { _help.text = string.Empty; return; }

        CommandOption option = _menu.options[index];
        _help.text = option.Enabled ? option.help : option.disabledReason;
        option.highlight?.Invoke();
    }

    private void Choose()
    {
        if (_menu == null || _index < 0) return;
        CommandOption option = _menu.options[_index];
        if (option.Enabled) option.choose?.Invoke();
    }
}
