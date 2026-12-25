using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>What the command window shows for one step: a title and a list of choices.</summary>
public class CommandMenu
{
    public string glyph;
    public string title;
    public string subtitle;
    public Action back;                       // null = nothing to go back to
    public bool   keyboard = true;            // arrows and Enter move and choose
    public readonly List<CommandOption> options = new();
}

public class CommandOption
{
    public string label;
    public string help;
    public string glyph;
    public Sprite icon;                       // used instead of the glyph
    public string key;                        // shown as a key cap, e.g. "Tab"
    public int    cost;                       // energy pieces
    public int    count = -1;                 // "x3"; negative = not shown
    public Character health;                  // shows this character's health pieces
    public bool   opensMenu;
    public string disabledReason;             // set = can't be chosen, and this is why
    public Action choose;
    public Action highlight;

    public bool Enabled => string.IsNullOrEmpty(disabledReason);
}
