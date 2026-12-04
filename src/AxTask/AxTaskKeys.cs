using AxKit.Forms;

namespace AxTask;

/// <summary>
/// axTask's window-specific keys (SPEC.md TK-7; bundle AX-8): the item apps' shared keys (<see cref="ItemKeys"/>,
/// docs/axKit/item-apps.md IA-3) and axTask's own. A key is changed here or in <see cref="ItemKeys"/> and nowhere else:
/// the commands (<c>ItemForm.AddSharedKeys</c>, the menus of <c>TaskForm</c>) and the F1
/// text read these tables. The bundle-wide keys (F1, the palette, find, Ctrl+S, text size) are <c>BundleKeys</c>.
/// </summary>
public static class AxTaskKeys
{
    public const Keys OpenInAxJson = Keys.Control | Keys.J;
    public const Keys ShowInAxFile = Keys.Control | Keys.E;
    /// <summary>Hide or show the done tasks: H for hide (AX-8.18 rule 2; Ctrl+Shift+D until 2026-11-26).</summary>
    public const Keys HideDone = Keys.Control | Keys.H;

    /// <summary>All tasks, a place of the window: Alt+0 (AX-8.18 rule 4, 2026-11-26); Ctrl+0 from 2026-11-07, when the digits 1 to 9 became the list's action keys (docs/axKit/reports.md RP-8.4), until then.</summary>
    public const Keys AllTasks = Keys.Alt | Keys.D0;

    /// <summary>Words found in every list, the user's own and every project's (TK-7b.4).</summary>
    public const Keys FindEverywhere = Keys.Control | Keys.Shift | Keys.F;

    /// <summary>The move key. On a list among the sections: its section chosen (TK-3a.3). On an item, or with items selected: the list they move to (TK-4.7).</summary>
    public const Keys MoveToSection = Keys.Control | Keys.M;

    /// <summary>Review due items (TK-4.12): Ctrl with D for due, acting on the list you are in (AX-8.18 rule 2).</summary>
    public const Keys ReviewDue = Keys.Control | Keys.D;

    /// <summary>
    /// New list from a template (TK-4.1b): Ctrl+Shift with T for template, the wider form of making something as
    /// Ctrl+Shift+N, New list, is of Ctrl+N (AX-8.18 rule 2); Ctrl+T stays free for a new item from a template.
    /// </summary>
    public const Keys NewListFromTemplate = Keys.Control | Keys.Shift | Keys.T;

    /// <summary>Read with details (TK-4.13): the item you are on and where it stands on its list's timeline; F8, read with details in every window (AX-8.18 rule 5).</summary>
    public const Keys ReadWithDetails = Keys.F8;

    // An item moved in its list's own order (SPEC.md TK-4.9) is the item window's move since 2026-11-30 (K3,
    // ItemKeys.MoveUp and the rest, in ItemKeys.All): Alt+Up, Alt+Down, Alt+Page Up and Alt+Page Down, axTask's own
    // keys earlier that day, Ctrl+Shift with Up, Down, Home and End from 2026-11-21 until then.

    /// <summary>
    /// The eighteen keys an action of a list may have, and no other (docs/axTask/forms-framework.md AF-6.1): 1 to 9
    /// are Ctrl+1 to Ctrl+9, 10 to 18 Ctrl+Shift+1 to Ctrl+Shift+9. No action can take a key of the window or the
    /// bundle, by construction.
    /// </summary>
    public static Keys ActionKey(int key) => key <= 9
        ? Keys.Control | (Keys)((int)Keys.D0 + key)
        : Keys.Control | Keys.Shift | (Keys)((int)Keys.D0 + key - 9);

    /// <summary>
    /// At a top level, the next heading of level 1 or 2 (TK-3a.2, TK-D14): the same keys as action keys 1 and 2, which
    /// act in a list only, so that each place gives them one meaning.
    /// </summary>
    public const Keys NextHeading1 = Keys.Control | Keys.D1;

    public const Keys NextHeading2 = Keys.Control | Keys.D2;

    /// <summary>At a top level, the heading of level 1 or 2 before the selection (TK-3a.2).</summary>
    public const Keys PreviousHeading1 = Keys.Control | Keys.Shift | Keys.D1;

    public const Keys PreviousHeading2 = Keys.Control | Keys.Shift | Keys.D2;

    /// <summary>At a top level, the next and previous heading of level 3, the symbols under Tags (TK-D20); in a list Ctrl+3 is action key 3.</summary>
    public const Keys NextHeading3 = Keys.Control | Keys.D3;

    public const Keys PreviousHeading3 = Keys.Control | Keys.Shift | Keys.D3;

    /// <summary>Every key of the window with its name, for the collision test and the F1 text.</summary>
    public static readonly IReadOnlyList<(string Name, Keys Key)> All =
    [
        .. ItemKeys.All,
        // The bundle's selection keys (AX-8.16, TK-4.7), in the navigator; Space and Escape are in ItemKeys.All, each with its second meaning in the detail pane.
        .. SelectionKeys.WithoutSpaceAndEscape,
        ("Open in axJSON", OpenInAxJson),
        ("Show in axFile", ShowInAxFile),
        ("Hide or show done tasks", HideDone),
        ("All tasks", AllTasks),
        ("Move: a list to a section, an item or the selected items to a list", MoveToSection),
        ("Find in every list", FindEverywhere),
        ("Review due items", ReviewDue),
        ("New list from a template", NewListFromTemplate),
        ("Read with details", ReadWithDetails),
        // Ctrl+1 to Ctrl+3 are one entry each: the next heading at a top level, the action key in a list (TK-D14, TK-D20).
        ("Action key 1 in a list, the next heading of level 1 at a top level", NextHeading1),
        ("Action key 2 in a list, the next heading of level 2 at a top level", NextHeading2),
        ("Action key 3 in a list, the next heading of level 3 at a top level", NextHeading3),
        .. Enumerable.Range(4, 6).Select(digit => ($"Action key {digit}", ActionKey(digit))),
        // Ctrl+Shift+1 to Ctrl+Shift+3 likewise: the heading before at a top level, the action key in a list.
        ("Action key Shift+1 in a list, the previous heading of level 1 at a top level", PreviousHeading1),
        ("Action key Shift+2 in a list, the previous heading of level 2 at a top level", PreviousHeading2),
        ("Action key Shift+3 in a list, the previous heading of level 3 at a top level", PreviousHeading3),
        .. Enumerable.Range(4, 6).Select(digit => ($"Action key Shift+{digit}", ActionKey(digit + 9))),
    ];
}
