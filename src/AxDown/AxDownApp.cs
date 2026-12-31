using AxKit.Core;
using AxKit.Forms;

namespace AxDown;

/// <summary>
/// axDown's entry point inside axKit (docs/axKit/SPEC.md AX-1.7; SPEC.md AD-1.4): <c>AxKit.exe down [&lt;file&gt;]</c>
/// calls <see cref="Run"/>, which hands the editor shell (<c>AxKit.Forms.EditorHost</c>, <c>TextEditorForm</c>) what
/// axDown is: its name and verb, its settings file, its file types, its texts, its Markdown keys and its resources.
/// </summary>
public static class AxDownApp
{
    // Above App, which reads it as the class is made: a field is given its value in the order written.
    public static readonly string Name = Dispatch.Of(Dispatch.AxDown).Name;

    public const string Usage = """
        Usage: axKit down [<file>]
               axdown [<file>]  the same, as the installed console command

          <file>            the file to open; a path that does not exist yet is a new document with that name
          --help, --version this text, or the version
        """;

    /// <summary>axDown as the editor shell sees it (bundle AX-6.2, AJ-D4).</summary>
    public static readonly EditorApp App = new(
        Name: Name,
        Verb: Dispatch.AxDown,
        SettingsName: Name,
        FileFilter: "Markdown and text files (*.md;*.markdown;*.txt)|*.md;*.markdown;*.txt|All files (*.*)|*.*",
        DefaultExtension: "md",
        Shortcuts: HelpText.Shortcuts,
        UserGuide: HelpText.UserGuide,
        Jumps: AxDownKeys.Jumps,
        ResourcesLabel: "Markdown &resources",
        Resources:
        [
            ("Markdown &basics", "https://commonmark.org/help/"),
            ("&GitHub Flavored Markdown", "https://github.github.com/gfm/"),
        ],
        Commands: [],
        Format: FormatCommands(),
        Templates:
        [
            // SPEC.md AD-13.3: the selected words become the link's text, and the caret waits where the address goes.
            new EditorTemplate("&Link", "[{selection}]({caret})"),
            // Two columns and two rows, the caret in the first cell.
            new EditorTemplate("&Table", "| {caret} |  |\n| --- | --- |\n|  |  |"),
            // A fenced block with the selection inside it and the caret after it.
            new EditorTemplate("&Code block", "```\n{selection}{caret}\n```"),
        ],
        Moves: MoveCommands(),
        Places: MarkdownKeys.Places,
        // SPEC.md AD-12.8: Ctrl+Enter, the main action, adds another of what the caret is in (the maintainer, 2026-12-30).
        MainAction: new EditorChange("&New section or list item", BundleKeys.MainAction, (text, caret, _) => Edit(MarkdownContinue.Add(text, caret)), AtCaret: true));

    /// <summary>
    /// Actions, Move (SPEC.md AD-12.7): each item one function of <see cref="MarkdownMove"/>, Alt with an
    /// arrow on the unit (the line; for Right and Left a plain line, a list item or a heading with its section), Alt+Shift
    /// on its parent (the heading section), Alt with Page Up or Page Down to the parent's edge.
    /// </summary>
    private static IReadOnlyList<EditorChange> MoveCommands() =>
    [
        new("Line &up", AxDownKeys.LineUp, (text, start, length) => Edit(MarkdownMove.LineUp(text, start, length))),
        new("Line &down", AxDownKeys.LineDown, (text, start, length) => Edit(MarkdownMove.LineDown(text, start, length))),
        new("Line to the &top of the section", AxDownKeys.LineToSectionTop, (text, start, length) => Edit(MarkdownMove.LineToEdge(text, start, length, toEnd: false))),
        new("Line to the &bottom of the section", AxDownKeys.LineToSectionBottom, (text, start, length) => Edit(MarkdownMove.LineToEdge(text, start, length, toEnd: true))),
        new("&Section up", AxDownKeys.SectionUp, (text, start, _) => Edit(MarkdownMove.Section(text, start, -1))),
        new("S&ection down", AxDownKeys.SectionDown, (text, start, _) => Edit(MarkdownMove.Section(text, start, 1))),
        new("Section &first among its level", AxDownKeys.SectionFirst, (text, start, _) => Edit(MarkdownMove.SectionToEdge(text, start, toEnd: false))),
        new("Section &last among its level", AxDownKeys.SectionLast, (text, start, _) => Edit(MarkdownMove.SectionToEdge(text, start, toEnd: true))),
        // One command each for every unit, chosen by the line (2026-12-30): a plain line, a list item, a heading with its section.
        new("List item dee&per", AxDownKeys.UnitDeeper, (text, start, _) => Edit(MarkdownMove.Depth(text, start, deeper: true))),
        new("List item s&hallower", AxDownKeys.UnitShallower, (text, start, _) => Edit(MarkdownMove.Depth(text, start, deeper: false))),
    ];

    /// <summary>
    /// Actions, Format (SPEC.md AD-12): each item one function of <see cref="MarkdownEdit"/> on the caret's line
    /// or the selection, a toggle; three have a key (<see cref="AxDownKeys"/>).
    /// </summary>
    private static IReadOnlyList<EditorChange> FormatCommands()
    {
        var items = new List<EditorChange>();
        for (var level = 1; level <= MarkdownEdit.DeepestHeading; level++)
        {
            var heading = level;
            items.Add(new EditorChange($"Heading &{level}", Keys.None, (text, start, _) => Edit(MarkdownEdit.Heading(text, start, heading))));
        }

        items.Add(new EditorChange("Heading &deeper", AxDownKeys.HeadingDeeper, (text, start, _) => Edit(MarkdownEdit.HeadingDeeper(text, start))));
        items.Add(new EditorChange("Heading &shallower", AxDownKeys.HeadingShallower, (text, start, _) => Edit(MarkdownEdit.HeadingShallower(text, start))));
        items.Add(new EditorChange("&Bold", AxDownKeys.Bold, (text, start, length) => Edit(MarkdownEdit.Bold(text, start, length))));
        items.Add(new EditorChange("&Italic", Keys.None, (text, start, length) => Edit(MarkdownEdit.Italic(text, start, length))));
        items.Add(new EditorChange("&Code", Keys.None, (text, start, length) => Edit(MarkdownEdit.Code(text, start, length))));
        items.Add(new EditorChange("&List item", Keys.None, (text, start, length) => Edit(MarkdownEdit.ListItem(text, start, length))));
        items.Add(new EditorChange("Block &quote", Keys.None, (text, start, length) => Edit(MarkdownEdit.BlockQuote(text, start, length))));
        return items;
    }

    private static TextEdit Edit(MarkdownChange change) => new(change.Start, change.Length, change.Text, change.Caret, change.Said, change.Edge, change.Selected);

    public static void Run(string[] args) => EditorHost.Run(App, Usage, args);
}
