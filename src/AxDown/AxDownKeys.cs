using AxKit.Forms;

namespace AxDown;

/// <summary>
/// axDown's window-specific keys (SPEC.md AD-5; bundle AX-8). The editor shell's keys (new, open, save as, undo, redo,
/// go to line, say the line number, word wrap) are <c>AxKit.Forms.EditorKeys</c>, the same in every editor window; the Markdown
/// navigation keys of SPEC.md §9 are <c>AxKit.Forms.MarkdownKeys</c>, shared with axPreview; <see cref="All"/> includes
/// both. The bundle-wide keys (F1, find, save, text size, the controls) are <c>AxKit.Forms.BundleKeys</c>. The collision
/// test in <c>tests/AxKit.Tests</c> fails when a key here equals one of those.
/// </summary>
public static class AxDownKeys
{
    // The format commands with a key (SPEC.md AD-12.5): bold as in every editor, and the two that add and take a
    // number sign of a heading, Word's keys for a heading's level. The others are in Actions, Format and the palette.
    public const Keys Bold = Keys.Control | Keys.B;
    public const Keys HeadingDeeper = Keys.Alt | Keys.Shift | Keys.Right;
    public const Keys HeadingShallower = Keys.Alt | Keys.Shift | Keys.Left;

    // The moves (SPEC.md AD-12.7, the maintainer's rules of 2026-11-30): Alt with an arrow acts on the unit,
    // the logical line, or for Right and Left the line's unit one level in or out, a plain line, a list item or a heading
    // with its section (2026-12-30); Alt+Shift with Up and Down on its parent, the heading section (Alt+Shift with Right
    // and Left stay the one line's heading level, above); Alt with Page Up and Page Down moves the line to its section's
    // top or bottom, Alt+Shift with them the section first or last among its own.
    public const Keys LineUp = Keys.Alt | Keys.Up;
    public const Keys LineDown = Keys.Alt | Keys.Down;
    public const Keys SectionUp = Keys.Alt | Keys.Shift | Keys.Up;
    public const Keys SectionDown = Keys.Alt | Keys.Shift | Keys.Down;
    public const Keys LineToSectionTop = Keys.Alt | Keys.PageUp;
    public const Keys LineToSectionBottom = Keys.Alt | Keys.PageDown;
    public const Keys SectionFirst = Keys.Alt | Keys.Shift | Keys.PageUp;
    public const Keys SectionLast = Keys.Alt | Keys.Shift | Keys.PageDown;
    public const Keys UnitDeeper = Keys.Alt | Keys.Right;
    public const Keys UnitShallower = Keys.Alt | Keys.Left;

    /// <summary>
    /// Every key of the window with its name, for the collision test, made from the window's own record
    /// (<see cref="AxDownApp.App"/>), so that no key of a command is left out: the editor shell's keys, then each pair
    /// of the Markdown jumps with its second keys ("Next heading", "Next heading (also, by the parent)"), then every
    /// command with a key (the format commands, the moves, the places of the heading section), named by its menu label
    /// without its mnemonic and its dots: the names <c>MarkdownKeys.Named</c> gives axPreview. The main action, New
    /// section or list item (SPEC.md AD-12.8), is on the bundle's Ctrl+Enter (<c>BundleKeys.MainAction</c>), which no
    /// window's table names (AX-8.10). A property, read when asked, so that the record and this table never wait on
    /// each other's start.
    /// </summary>
    public static IReadOnlyList<(string Name, Keys Key)> All => [..EditorKeys.All, ..Named(AxDownApp.App)];

    /// <summary>
    /// The keys of an editor app's record with their names: its jump pairs with their second keys, then its commands
    /// with a key, by label. Written alike in <c>AxJSONKeys</c>; its one place would be the shell's (<c>EditorKeys</c>).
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
            // "Line to the &top of the section" is named "Line to the top of the section".
            yield return (label.Replace("&", string.Empty, StringComparison.Ordinal).TrimEnd('.'), key);
        }
    }

    /// <summary>The keys of SPEC.md §9 as pairs, one per kind, for the shell.</summary>
    public static IReadOnlyList<TextJump> Jumps => MarkdownKeys.Jumps;
}
