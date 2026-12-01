using AxKit.Core;

namespace AxKit.Forms;

/// <summary>
/// The Markdown navigation keys of the text editor shell (docs/axDown/SPEC.md §9, AD-D7): NVDA's browse-mode letters
/// with Ctrl for the next item, Ctrl+Shift for the previous. axDown and axPreview take the same table (from axDown on
/// its second use, 2026-10-24), so that a file read in one and edited in the other is under the same keys (G2). A key
/// is changed here and nowhere else.
/// </summary>
public static class MarkdownKeys
{
    public const Keys NextHeading = Keys.Control | Keys.H;
    public const Keys PreviousHeading = Keys.Control | Keys.Shift | Keys.H;

    /// <summary>Ctrl+1 to Ctrl+6: the next heading of that level; Ctrl+Shift+1 to Ctrl+Shift+6: the previous one.</summary>
    public static Keys NextHeadingLevel(int level) => Keys.Control | (Keys.D0 + level);

    public static Keys PreviousHeadingLevel(int level) => Keys.Control | Keys.Shift | (Keys.D0 + level);

    public const Keys NextLink = Keys.Control | Keys.K;
    public const Keys PreviousLink = Keys.Control | Keys.Shift | Keys.K;
    public const Keys NextList = Keys.Control | Keys.L;
    public const Keys PreviousList = Keys.Control | Keys.Shift | Keys.L;
    public const Keys NextListItem = Keys.Control | Keys.I;
    public const Keys PreviousListItem = Keys.Control | Keys.Shift | Keys.I;
    public const Keys NextBlockQuote = Keys.Control | Keys.Q;
    public const Keys PreviousBlockQuote = Keys.Control | Keys.Shift | Keys.Q;
    public const Keys NextTable = Keys.Control | Keys.T;
    public const Keys PreviousTable = Keys.Control | Keys.Shift | Keys.T;

    /// <summary>Ctrl+P and Ctrl+Shift+P: the next and the previous paragraph, a paragraph as every text field has it (batch K2, the maintainer's word of 2026-11-30; p in navigation mode).</summary>
    public const Keys NextParagraph = Keys.Control | Keys.P;
    public const Keys PreviousParagraph = Keys.Control | Keys.Shift | Keys.P;

    /// <summary>
    /// The arrows by the parent (AX-8.18, AX-8.19; batch K2): in a Markdown text the parent of the lines is the heading
    /// section, so Ctrl+Shift+Down and Ctrl+Shift+Up go to the next and the previous heading of any level, as Ctrl+H and
    /// Ctrl+Shift+H do (the maintainer accepted the overlap as useful), where every other text goes by paragraph; in a
    /// document that is no Markdown file (a .txt, a log) they go by paragraph too (the second look at K2, M3).
    /// </summary>
    public const Keys NextHeadingByParent = Keys.Control | Keys.Shift | Keys.Down;
    public const Keys PreviousHeadingByParent = Keys.Control | Keys.Shift | Keys.Up;

    /// <summary>Ctrl+Page Up and Ctrl+Page Down: the first and the last line of the heading section, the parent's start and end (batch K2), where every other text goes to the paragraph's.</summary>
    public const Keys SectionStart = Keys.Control | Keys.PageUp;
    public const Keys SectionEnd = Keys.Control | Keys.PageDown;

    /// <summary>
    /// The F1 texts' words of a Markdown text's line, heading and paragraph keys, from the tables, written once (axDown
    /// and axPreview, in place of <see cref="EditKeys.KeysLine"/>, whose parent is the paragraph); <paramref name="editable"/>
    /// adds the new line keys. The heading's meaning is a Markdown file's alone (the second look at K2, M3), and a new
    /// document's in axDown, which is a Markdown one (the last look at K2, L6).
    /// </summary>
    public static string KeysLine(bool editable) =>
        EditKeys.LineKeysLine
        + $" In a Markdown file (.md or .markdown, and a new document of axDown) the heading is the parent of the lines: {BundleKeys.Text(PreviousHeadingByParent)} and {BundleKeys.Text(NextHeadingByParent)} go to the previous or the next heading, as {BundleKeys.Text(PreviousHeading)} and {BundleKeys.Text(NextHeading)} do; "
        + $"{BundleKeys.Text(SectionStart)} and {BundleKeys.Text(SectionEnd)} to the first or the last line of the heading section, the heading and everything under it. "
        + "In any other file these four go by paragraph, as in every text. "
        + $"{BundleKeys.Text(NextParagraph)} and {BundleKeys.Text(PreviousParagraph)} go to the next or the previous paragraph, the lines up to a blank line."
        + (editable ? " " + EditKeys.NewLineKeysLine : string.Empty);

    /// <summary>The section's edges as places of the editor shell's Navigate menu: Ctrl+Page Up and Ctrl+Page Down.</summary>
    public static readonly IReadOnlyList<EditorPlace> Places =
    [
        new("Start of the heading &section", SectionStart, MarkdownSections.SectionStart),
        new("End of the heading s&ection", SectionEnd, MarkdownSections.SectionEnd),
    ];

    /// <summary>The keys with their names, for a window's <c>All</c> (the collision test and the F1 text).</summary>
    public static readonly IReadOnlyList<(string Name, Keys Key)> Named =
    [
        ("Next heading", NextHeading),
        ("Previous heading", PreviousHeading),
        ..Enumerable.Range(1, 6).Select(level => ($"Next heading level {level}", NextHeadingLevel(level))),
        ..Enumerable.Range(1, 6).Select(level => ($"Previous heading level {level}", PreviousHeadingLevel(level))),
        ("Next link", NextLink),
        ("Previous link", PreviousLink),
        ("Next list", NextList),
        ("Previous list", PreviousList),
        ("Next list item", NextListItem),
        ("Previous list item", PreviousListItem),
        ("Next block quote", NextBlockQuote),
        ("Previous block quote", PreviousBlockQuote),
        ("Next table", NextTable),
        ("Previous table", PreviousTable),
        ("Next paragraph", NextParagraph),
        ("Previous paragraph", PreviousParagraph),
        ("Next heading (also, by the parent)", NextHeadingByParent),
        ("Previous heading (also, by the parent)", PreviousHeadingByParent),
        ("Start of the heading section", SectionStart),
        ("End of the heading section", SectionEnd),
    ];

    /// <summary>The keys as pairs, one per kind: the shell handles them through this list, and the notice text takes the same list (bundle AX-7.2).</summary>
    public static readonly IReadOnlyList<TextJump> Jumps =
    [
        TextJump.Markdown(NextHeading, PreviousHeading, ElementKind.Heading) with { NextAlso = NextHeadingByParent, PreviousAlso = PreviousHeadingByParent },
        ..Enumerable.Range(1, 6).Select(level => TextJump.Markdown(NextHeadingLevel(level), PreviousHeadingLevel(level), ElementKind.Heading, level)),
        TextJump.Markdown(NextLink, PreviousLink, ElementKind.Link),
        TextJump.Markdown(NextList, PreviousList, ElementKind.List),
        TextJump.Markdown(NextListItem, PreviousListItem, ElementKind.ListItem),
        TextJump.Markdown(NextBlockQuote, PreviousBlockQuote, ElementKind.BlockQuote),
        TextJump.Markdown(NextTable, PreviousTable, ElementKind.Table),
        TextJump.Markdown(NextParagraph, PreviousParagraph, ElementKind.Paragraph),
    ];
}
