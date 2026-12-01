using AxJSON.Core;
using AxKit.Forms;

namespace AxJSON;

/// <summary>
/// axJSON's window-specific keys (SPEC.md AJ-2.2, AJ-2.3; bundle AX-8). A key is changed here and nowhere else: the
/// menu items, the key handling and the F1 text read this table. The editor shell's keys (new, open, save as, go to
/// line, word wrap, show in File Explorer) are <c>AxKit.Forms.EditorKeys</c>, the same in every editor window, and
/// <see cref="All"/> includes them; the bundle-wide keys are <c>AxKit.Forms.BundleKeys</c>. The letters follow axDown's
/// where the concept exists in both (L a list and an array, I an item in both); the others are JSON's own (AJ-D5).
/// </summary>
public static class AxJSONKeys
{
    public const Keys NextKey = Keys.Control | Keys.K;
    public const Keys PreviousKey = Keys.Control | Keys.Shift | Keys.K;

    /// <summary>J, the braces of JSON: O is Open in every editor window.</summary>
    public const Keys NextObject = Keys.Control | Keys.J;

    public const Keys PreviousObject = Keys.Control | Keys.Shift | Keys.J;
    public const Keys NextArray = Keys.Control | Keys.L;
    public const Keys PreviousArray = Keys.Control | Keys.Shift | Keys.L;
    public const Keys NextItem = Keys.Control | Keys.I;
    public const Keys PreviousItem = Keys.Control | Keys.Shift | Keys.I;
    public const Keys NextError = Keys.Control | Keys.E;
    public const Keys PreviousError = Keys.Control | Keys.Shift | Keys.E;

    /// <summary>Edit → Format (AJ-2.3): R for reformat (AX-8.18 rule 2; Ctrl+Shift+F until 2026-11-26, Ctrl+F being the bundle's find).</summary>
    public const Keys Format = Keys.Control | Keys.R;

    // The options (AJ-5) are Ctrl with a letter, rule 2 of AX-8.18, since 2026-11-30 (K3, the maintainer's decision
    // that Alt with an arrow moves in every list and text, so that axJSON's own moves, K4, have Alt+Up, Alt+Down,
    // Alt+Right and Alt+Left): P picks a value, D steps to the next value (Down, as Alt+Down did) and Ctrl+Shift+D,
    // its reverse, to the previous one, M adds a member. Alt with the four arrows from 2026-11-21 until then. None of
    // the four letters means anything to an edit control or NVDA; Ctrl+M, the EDIT control's Enter, is taken by the
    // command before the control sees it.

    /// <summary>Edit, Choose a value: the values the member at the caret can take, as a list the arrows move in. P for pick.</summary>
    public const Keys ChooseValue = Keys.Control | Keys.P;

    /// <summary>Edit, Next value: the member's value changed in line to the next of its values. D for down the list of values.</summary>
    public const Keys NextValue = Keys.Control | Keys.D;

    /// <summary>Edit, Previous value: the same, to the one before; the reverse of the next value with Shift.</summary>
    public const Keys PreviousValue = Keys.Control | Keys.Shift | Keys.D;

    /// <summary>Edit, Add a member: the members the object at the caret can have and does not have yet. M for member.</summary>
    public const Keys AddMember = Keys.Control | Keys.M;

    // The moves (SPEC.md AJ-6.1, batch K4, the maintainer's rules of 2026-11-30, AX-8.18): Alt with an arrow acts on the
    // unit, the value the caret is in (a member with its name, or an element of an array), Alt+Shift on its parent, the
    // object or array that holds it: Up and Down one place among the siblings, Page Up and Page Down to the first or
    // the last place, Right into the value before it, Left out of its parent, after it.
    public const Keys ValueUp = Keys.Alt | Keys.Up;
    public const Keys ValueDown = Keys.Alt | Keys.Down;
    public const Keys ValueFirst = Keys.Alt | Keys.PageUp;
    public const Keys ValueLast = Keys.Alt | Keys.PageDown;
    public const Keys ValueIn = Keys.Alt | Keys.Right;
    public const Keys ValueOut = Keys.Alt | Keys.Left;
    public const Keys ParentUp = Keys.Alt | Keys.Shift | Keys.Up;
    public const Keys ParentDown = Keys.Alt | Keys.Shift | Keys.Down;
    public const Keys ParentFirst = Keys.Alt | Keys.Shift | Keys.PageUp;
    public const Keys ParentLast = Keys.Alt | Keys.Shift | Keys.PageDown;
    public const Keys ParentIn = Keys.Alt | Keys.Shift | Keys.Right;
    public const Keys ParentOut = Keys.Alt | Keys.Shift | Keys.Left;

    // The jumps (SPEC.md AJ-6.2, batch K4): the bundle's text keys by the unit and by the parent (AX-8.19), the value
    // in a JSON file where they are the line and the paragraph in every text: Ctrl+Up and Ctrl+Down the previous and
    // the next sibling, Ctrl+Shift with them the parent's, Ctrl+Page Up and Ctrl+Page Down the first and the last
    // sibling (KeyTests lists them as taking the bundle keys' place). In a file of another kind (opened with All files)
    // they stay the text's own (EditorApp.StructuredFile).
    public const Keys PreviousSibling = Keys.Control | Keys.Up;
    public const Keys NextSibling = Keys.Control | Keys.Down;
    public const Keys PreviousParentSibling = Keys.Control | Keys.Shift | Keys.Up;
    public const Keys NextParentSibling = Keys.Control | Keys.Shift | Keys.Down;
    public const Keys FirstSibling = Keys.Control | Keys.PageUp;
    public const Keys LastSibling = Keys.Control | Keys.PageDown;

    /// <summary>Every key of the window with its name, the editor shell's first, for the collision test and the F1 text.</summary>
    public static readonly IReadOnlyList<(string Name, Keys Key)> All =
    [
        ..EditorKeys.All,
        ("Next key", NextKey),
        ("Previous key", PreviousKey),
        ("Next object", NextObject),
        ("Previous object", PreviousObject),
        ("Next array", NextArray),
        ("Previous array", PreviousArray),
        ("Next item", NextItem),
        ("Previous item", PreviousItem),
        ("Next error", NextError),
        ("Previous error", PreviousError),
        ("Format", Format),
        ("Choose a value", ChooseValue),
        ("Next value", NextValue),
        ("Previous value", PreviousValue),
        ("Add a member", AddMember),
        ("Value up", ValueUp),
        ("Value down", ValueDown),
        ("Value first", ValueFirst),
        ("Value last", ValueLast),
        ("Value into the one before", ValueIn),
        ("Value out of its parent", ValueOut),
        ("Parent up", ParentUp),
        ("Parent down", ParentDown),
        ("Parent first", ParentFirst),
        ("Parent last", ParentLast),
        ("Parent into the one before", ParentIn),
        ("Parent out of its own parent", ParentOut),
        ("Previous sibling", PreviousSibling),
        ("Next sibling", NextSibling),
        ("Previous sibling of the parent", PreviousParentSibling),
        ("Next sibling of the parent", NextParentSibling),
        ("First sibling", FirstSibling),
        ("Last sibling", LastSibling),
    ];

    /// <summary>The keys of AJ-2.2 as pairs, one per kind, with the outline's functions: the editor and every notice text take this list (bundle AX-7.2).</summary>
    public static readonly IReadOnlyList<TextJump> Jumps =
    [
        new(NextKey, PreviousKey, "key", JsonOutline.NextKey, JsonOutline.PreviousKey),
        new(NextObject, PreviousObject, "object", JsonOutline.NextObject, JsonOutline.PreviousObject),
        new(NextArray, PreviousArray, "array", JsonOutline.NextArray, JsonOutline.PreviousArray),
        new(NextItem, PreviousItem, "item", JsonOutline.NextItem, JsonOutline.PreviousItem),
        new(NextError, PreviousError, "error", JsonOutline.NextError, JsonOutline.PreviousError),
    ];
}
