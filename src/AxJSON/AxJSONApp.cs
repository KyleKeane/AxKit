using AxJSON.Core;
using AxKit.Core;
using AxKit.Forms;

namespace AxJSON;

/// <summary>
/// axJSON's entry point inside axKit (docs/axKit/SPEC.md AX-1.7; SPEC.md AJ-1): <c>AxKit.exe json [&lt;file&gt;]</c>
/// calls <see cref="Run"/>, which hands the editor shell (<c>AxKit.Forms.EditorHost</c>, <c>TextEditorForm</c>) what
/// axJSON is: its name and verb, its settings file, its file types, its texts, its JSON keys, its resources and its
/// Format command (AJ-D4).
/// </summary>
public static class AxJSONApp
{
    public const string Usage = """
        Usage: axKit json [<file>]
               axjson [<file>]  the same, as the installed console command

          <file>            the file to open; a path that does not exist yet is a new document with that name
          --help, --version this text, or the version
        """;

    /// <summary>axJSON as the editor shell sees it (bundle AX-6.2, AJ-D4).</summary>
    public static readonly EditorApp App = new(
        Name: "axJSON",
        Verb: Dispatch.AxJSON,
        SettingsName: "axJSON",
        FileFilter: "JSON files (*.json;*.jsonc)|*.json;*.jsonc|All files (*.*)|*.*",
        DefaultExtension: "json",
        Shortcuts: HelpText.Shortcuts,
        UserGuide: HelpText.UserGuide,
        Jumps: AxJSONKeys.Jumps,
        ResourcesLabel: "JSON &resources",
        Resources:
        [
            ("&JSON syntax", "https://www.json.org/json-en.html"),
            ("Claude Code &settings", "https://code.claude.com/docs/en/settings"),
        ],
        Commands:
        [
            new EditorCommand("&Format", AxJSONKeys.Format, text =>
            {
                var (formatted, message) = JsonFormat.Apply(text);
                return new Rewrite(formatted, message);
            }),
        ],
        Offers:
        [
            new EditorOffer("&Choose a value...", AxJSONKeys.ChooseValue, (text, caret, path) => Shown(JsonOffers.Values(text, caret, name => ReadLinked(path, name)))),
            new EditorOffer("Ne&xt value", AxJSONKeys.NextValue, (text, caret, path) => Stepped(JsonOffers.Step(text, caret, 1, name => ReadLinked(path, name)))),
            new EditorOffer("Pre&vious value", AxJSONKeys.PreviousValue, (text, caret, path) => Stepped(JsonOffers.Step(text, caret, -1, name => ReadLinked(path, name)))),
            // A for add: M is the Move submenu's (AJ-6.1) since K4.
            new EditorOffer("&Add a member...", AxJSONKeys.AddMember, (text, caret, path) => Shown(JsonOffers.Members(text, caret, name => ReadLinked(path, name)))),
        ],
        // No templates of its own yet: Actions, Insert template holds the files of the user's templates folder (docs/axDown/SPEC.md AD-13).
        Templates: [],
        Moves: MoveCommands(),
        Places: SiblingPlaces(),
        StructuredFile: JsonOutline.IsJsonFile);

    public static void Run(string[] args) => EditorHost.Run(App, Usage, args);

    /// <summary>
    /// Actions, Move (SPEC.md AJ-6.1, batch K4): each item one function of <see cref="JsonMove"/>, Alt with an arrow on
    /// the value the caret is in, Alt+Shift on its parent; one undo step and one sentence each, the shell's. Each acts at
    /// the caret (<see cref="EditorChange.AtCaret"/>), whichever end of a selection it stands at.
    /// </summary>
    private static IReadOnlyList<EditorChange> MoveCommands() =>
    [
        new("Value &up", AxJSONKeys.ValueUp, (text, caret, _) => Edit(JsonMove.Step(text, caret, -1, parent: false)), AtCaret: true),
        new("Value &down", AxJSONKeys.ValueDown, (text, caret, _) => Edit(JsonMove.Step(text, caret, 1, parent: false)), AtCaret: true),
        new("Value &first", AxJSONKeys.ValueFirst, (text, caret, _) => Edit(JsonMove.ToEdge(text, caret, toEnd: false, parent: false)), AtCaret: true),
        new("Value &last", AxJSONKeys.ValueLast, (text, caret, _) => Edit(JsonMove.ToEdge(text, caret, toEnd: true, parent: false)), AtCaret: true),
        new("Value &into the one before", AxJSONKeys.ValueIn, (text, caret, _) => Edit(JsonMove.Into(text, caret, parent: false)), AtCaret: true),
        new("Value &out of its parent", AxJSONKeys.ValueOut, (text, caret, _) => Edit(JsonMove.Out(text, caret, parent: false)), AtCaret: true),
        new("Parent u&p", AxJSONKeys.ParentUp, (text, caret, _) => Edit(JsonMove.Step(text, caret, -1, parent: true)), AtCaret: true),
        new("Parent do&wn", AxJSONKeys.ParentDown, (text, caret, _) => Edit(JsonMove.Step(text, caret, 1, parent: true)), AtCaret: true),
        new("Parent fi&rst", AxJSONKeys.ParentFirst, (text, caret, _) => Edit(JsonMove.ToEdge(text, caret, toEnd: false, parent: true)), AtCaret: true),
        new("Parent las&t", AxJSONKeys.ParentLast, (text, caret, _) => Edit(JsonMove.ToEdge(text, caret, toEnd: true, parent: true)), AtCaret: true),
        new("Parent into the one &before", AxJSONKeys.ParentIn, (text, caret, _) => Edit(JsonMove.Into(text, caret, parent: true)), AtCaret: true),
        new("Parent out of its ow&n parent", AxJSONKeys.ParentOut, (text, caret, _) => Edit(JsonMove.Out(text, caret, parent: true)), AtCaret: true),
    ];

    /// <summary>
    /// Navigate's places (SPEC.md AJ-6.2, batch K4): the siblings of the value the caret is in, and of its parent, in a
    /// JSON file (<see cref="JsonOutline.IsJsonFile"/>), where the keys are the bundle's line and paragraph keys.
    /// </summary>
    private static IReadOnlyList<EditorPlace> SiblingPlaces() =>
    [
        new("Previous &sibling", AxJSONKeys.PreviousSibling, JsonMove.PreviousSibling),
        new("Next si&bling", AxJSONKeys.NextSibling, JsonMove.NextSibling),
        new("Previous sibling of the p&arent", AxJSONKeys.PreviousParentSibling, JsonMove.PreviousParentSibling),
        new("Next sibling of the paren&t", AxJSONKeys.NextParentSibling, JsonMove.NextParentSibling),
        new("F&irst sibling", AxJSONKeys.FirstSibling, JsonMove.FirstSibling),
        new("&Last sibling", AxJSONKeys.LastSibling, JsonMove.LastSibling),
    ];

    private static TextEdit Edit(JsonEdit edit) => new(edit.Start, edit.Length, edit.Text, edit.Caret, edit.Said, edit.Edge);

    /// <summary>The longest file a link is followed to (AJ-5.4): a list's configuration is a few thousand characters.</summary>
    private const long MaxLinkedFile = 1024 * 1024;

    /// <summary>A pure offer as the editor shell shows it.</summary>
    private static Offered Shown((JsonOffer? Offer, string? Said) result) => result.Offer is { } offer
        ? new Offered(null, offer.Name, offer.Lines, offer.Selected, chosen =>
        {
            var edit = offer.Choose(chosen);
            return new TextEdit(edit.Start, edit.Length, edit.Text, edit.Caret, edit.Said);
        })
        : new Offered(result.Said);

    /// <summary>A value stepped in line as the shell takes it: the one change made at once, or the sentence, with the edge sound at the last or the first value.</summary>
    private static Offered Stepped((JsonEdit? Edit, string Said, bool Edge) result) => result.Edit is { } edit
        ? new Offered(null, Edit: new TextEdit(edit.Start, edit.Length, edit.Text, edit.Caret, edit.Said))
        : new Offered(result.Said, Edge: result.Edge);

    /// <summary>
    /// The text of the file a document links to (AJ-5.4): a file of that name beside the document, read only on a
    /// drive of this computer (so that the window never waits on a network), only when it is small, and never
    /// anywhere else: the name is a plain file name by the time it comes here. Null when there is no such file.
    /// </summary>
    private static string? ReadLinked(string? path, string name)
    {
        if (path is null || System.IO.Path.GetDirectoryName(path) is not { Length: > 0 } folder || !LocalPaths.IsLocal(folder))
        {
            return null;
        }

        try
        {
            var linked = new FileInfo(System.IO.Path.Combine(folder, name));
            return linked.Exists && linked.Length <= MaxLinkedFile ? File.ReadAllText(linked.FullName) : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException or NotSupportedException)
        {
            return null;
        }
    }
}
