using AxJSON.Core;
using AxKit.Forms;

namespace AxJSON;

/// <summary>
/// axJSON's window-specific keys (SPEC.md AJ-2.2, AJ-2.3; bundle AX-8). A key is changed here and nowhere else: the
/// menu items, the key handling and the F1 text read this table. The editor shell's keys (new, open, save as, undo,
/// redo, go to line, word wrap) are <c>AxKit.Forms.EditorKeys</c>, the same in every editor window, and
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

    /// <summary>Edit → Format (AJ-2.3): R for reformat (AX-8.18 rule 2), Ctrl+F being the bundle's find.</summary>
    public const Keys Format = Keys.Control | Keys.R;

    // The options (AJ-5) are Ctrl with a letter, rule 2 of AX-8.18 (the maintainer's decision that Alt
    // with an arrow moves in every list and text, so that axJSON's own moves have Alt+Up, Alt+Down, Alt+Right and
    // Alt+Left): P picks a value, D steps to the next value (Down) and Ctrl+Shift+D, its reverse, to the previous one,
    // M adds a member. None of the four letters means anything to an edit control or NVDA; Ctrl+M, the EDIT control's
    // Enter, is taken by the command before the control sees it.

    /// <summary>Edit, Choose a value: the values the member at the caret can take, as a list the arrows move in. P for pick.</summary>
    public const Keys ChooseValue = Keys.Control | Keys.P;

    /// <summary>Edit, Next value: the member's value changed in line to the next of its values. D for down the list of values.</summary>
    public const Keys NextValue = Keys.Control | Keys.D;

    /// <summary>Edit, Previous value: the same, to the one before; the reverse of the next value with Shift.</summary>
    public const Keys PreviousValue = Keys.Control | Keys.Shift | Keys.D;

    /// <summary>Edit, Add a member: the members the object at the caret can have and does not have yet. M for member.</summary>
    public const Keys AddMember = Keys.Control | Keys.M;

    // The moves (SPEC.md AJ-6.1, the maintainer's rules of 2026-11-30, AX-8.18): Alt with an arrow acts on the unit,
    // the value the caret is in (a member with its name, or an element of an array), Alt+Shift on its parent, the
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

    // The jumps (SPEC.md AJ-6.2): the bundle's text keys by the unit and by the parent (AX-8.19), the value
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

    /// <summary>
    /// Every key of the window with its name, for the collision test, made from the window's own record
    /// (<see cref="AxJSONApp.App"/>), so that no key of a command is left out: the editor shell's keys, then each pair
    /// of the jumps ("Next key", "Previous key"), then every command with a key (Format, the options, the moves, the
    /// places), named by its menu label without its mnemonic and its dots. A property, read when asked, so that the
    /// record and this table never wait on each other's start.
    /// </summary>
    public static IReadOnlyList<(string Name, Keys Key)> All => [..EditorKeys.All, ..Named(AxJSONApp.App)];

    /// <summary>
    /// The keys of an editor app's record with their names: its jump pairs with their second keys, then its commands
    /// with a key, by label. Written alike in <c>AxDownKeys</c>; its one place would be the shell's (<c>EditorKeys</c>).
    /// </summary>
    private static IEnumerable<(string Name, Keys Key)> Named(EditorApp app)
    {
        foreach (var jump in app.Jumps)
        {
            yield return ("Next " + jump.Name, jump.Next);
            yield return ("Previous " + jump.Name, jump.Previous);
            if (jump.NextAlso != Keys.None)
            {
                yield return ($"Next {jump.Name} (also, by the parent)", jump.NextAlso);
            }

            if (jump.PreviousAlso != Keys.None)
            {
                yield return ($"Previous {jump.Name} (also, by the parent)", jump.PreviousAlso);
            }
        }

        IEnumerable<(string Label, Keys Key)> commands =
        [
            ..app.Commands.Select(command => (command.Label, command.Key)),
            ..(app.Offers ?? []).Select(offer => (offer.Label, offer.Key)),
            ..(app.Format ?? []).Select(change => (change.Label, change.Key)),
            ..(app.Moves ?? []).Select(change => (change.Label, change.Key)),
            ..(app.Places ?? []).Select(place => (place.Label, place.Key)),
        ];
        foreach (var (label, key) in commands.Where(command => command.Key != Keys.None))
        {
            // "&Choose a value..." is named "Choose a value".
            yield return (label.Replace("&", string.Empty, StringComparison.Ordinal).TrimEnd('.'), key);
        }
    }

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
