namespace AxKit.Forms;

/// <summary>
/// A text editor app of the bundle as the editor shell sees it (docs/axKit/SPEC.md AX-6.2; docs/axJSON/SPEC.md AJ-D4):
/// everything that differs between axDown and axJSON, as data. <see cref="TextEditorForm"/> is the window of both;
/// <see cref="EditorHost.Run"/> starts one on this record.
/// </summary>
/// <param name="Name">The app's name, the middle of its window titles ("notes.md, axDown, C:\work\notes.md").</param>
/// <param name="Verb">The verb <c>AxKit.exe</c> takes for it (<c>AxKit.Core.Dispatch</c>).</param>
/// <param name="SettingsName">The settings file's and the log's name, "axDown" for <c>axDown.json</c> and <c>axDown.log</c>.</param>
/// <param name="FileFilter">The Open and Save dialogs' filter.</param>
/// <param name="DefaultExtension">The extension Save as adds to a new document's name, "md".</param>
/// <param name="Shortcuts">The F1 text.</param>
/// <param name="UserGuide">The embedded user guide, read when Help → User guide is chosen.</param>
/// <param name="Jumps">The key pairs that move through the text by its structure, for the editor and every notice text (AX-7.2).</param>
/// <param name="ResourcesLabel">The Help submenu of pages about the file format, "Markdown &amp;resources".</param>
/// <param name="Resources">Its items: a label with a mnemonic and the page it opens in the browser.</param>
/// <param name="Commands">The app's own commands on the whole text, at the end of the Edit menu: axJSON's Format.</param>
/// <param name="Offers">The app's commands that offer a list at the caret, after the commands in the Edit menu: axJSON's values and members (AJ-5); null for none.</param>
/// <param name="ReadOnly">A viewer (axPreview, docs/axPreview/SPEC.md AP-D4): the text is read-only, there is no Edit menu, no Save and no history; the File menu has Reload and Edit in the editor instead; the window keeps one instance and takes a file handed over by a start (<see cref="AppMessage"/>).</param>
/// <param name="Refuse">For a viewer: the notice for a file that is not opened (a text too large), or null when it opens; the window then keeps what it had (AP-2.2).</param>
/// <param name="Render">For a viewer: what a file shows, from the renderer that takes it (AP-7); null reads every file as text.</param>
/// <param name="Details">For a viewer: the Details list's lines of a file, given its page's Contents lines (AP-6), run off the UI thread; null for a window without the list.</param>
/// <param name="Format">The app's commands that change the format of the caret's line or of the selection, in a Format submenu of Actions: axDown's headings, bold, italic, code, list item and block quote (docs/axDown/SPEC.md AD-12); null for none.</param>
/// <param name="Templates">The app's own templates, first in Actions, Insert template, before the files of the user's templates folder (docs/axDown/SPEC.md AD-13): axDown's link, table and code block; empty for an editor that has the user's alone (axJSON); null for no such menu (the viewer).</param>
/// <param name="Moves">The app's commands that move what the caret is in, in a Move submenu of Actions after Format: axDown's line, heading section and list item moves (docs/axDown/SPEC.md AD-12.7); null for none.</param>
/// <param name="Places">The places of the text's structure the app's keys go to, in the Navigate menu after Next and Previous: axDown's and axPreview's start and end of the heading section (AD-2.3b), axJSON's siblings of a value (docs/axJSON/SPEC.md AJ-6.2); null for none.</param>
/// <param name="StructuredFile">Whether a file, by its name, is of the kind whose structure the places and a pair's second keys follow, in the place of the bundle's text keys (AX-8.19): axJSON's JSON files; null for Markdown files (axDown, axPreview). In a file of any other kind the places are unavailable and the keys the text's own.</param>
/// <param name="MainAction">The app's own main action on Ctrl+Enter (<c>BundleKeys.MainAction</c>, AX-8.10 rule 3), first in Actions after Undo and Redo, at the caret: axDown's new section or list item (docs/axDown/SPEC.md AD-12.8); its key is the bundle's whatever the change names, and in no key table. Null: Ctrl+Enter saves, as Ctrl+S does (axJSON, the maintainer's word of 2026-11-26); the viewer has none.</param>
public sealed record EditorApp(
    string Name,
    string Verb,
    string SettingsName,
    string FileFilter,
    string DefaultExtension,
    string Shortcuts,
    Func<string> UserGuide,
    IReadOnlyList<TextJump> Jumps,
    string ResourcesLabel,
    IReadOnlyList<(string Label, string Url)> Resources,
    IReadOnlyList<EditorCommand> Commands,
    bool ReadOnly = false,
    Func<string, Notice?>? Refuse = null,
    Func<string, ViewerPage>? Render = null,
    Func<string, IReadOnlyList<string>, IReadOnlyList<string>>? Details = null,
    IReadOnlyList<EditorOffer>? Offers = null,
    IReadOnlyList<EditorChange>? Format = null,
    IReadOnlyList<EditorTemplate>? Templates = null,
    IReadOnlyList<EditorChange>? Moves = null,
    IReadOnlyList<EditorPlace>? Places = null,
    Func<string, bool>? StructuredFile = null,
    EditorChange? MainAction = null);

/// <summary>
/// A place of the text's structure an editor app's key goes to (docs/axDown/SPEC.md AD-2.3b): its menu label with a
/// mnemonic, its key, and the function that finds the place from the text and the caret, with what is said there;
/// null where the caret is there already or there is none, which the edge sound alone answers.
/// </summary>
public sealed record EditorPlace(string Label, Keys Key, Func<string, int, AxKit.Core.Element?> At);

/// <summary>A template of an editor app's own (docs/axDown/SPEC.md AD-13): its menu label with a mnemonic, and its text with the marks of <c>AxKit.Core.TextTemplate</c>.</summary>
public sealed record EditorTemplate(string Label, string Text);

/// <summary>Where the viewer's Ctrl+E goes (docs/axPreview/SPEC.md AP-7.3): the file's editor, axMedia, or the program Windows has for it.</summary>
public enum ViewerWayOut
{
    Editor,
    Player,
    Windows,
}

/// <summary>What the viewer shows of a file (AP-7.1): the text as a document, the renderer's name for the status bar, the lines of the details' Contents group, and the way out; a text file's way out is its editor.</summary>
public sealed record ViewerPage(AxKit.Core.TextDocument Document, string Kind, IReadOnlyList<string> Contents, ViewerWayOut WayOut)
{
    /// <summary>A text file shown as itself, whose status bar names its encoding and line ending.</summary>
    public bool IsText => WayOut == ViewerWayOut.Editor;

    /// <summary>The finished page of a renderer that answers in two steps (AP-7.1): awaited by the shell off its thread and shown in this page's place while the same file is open; null for a page that is whole.</summary>
    public Func<CancellationToken, Task<ViewerPage>>? Later { get; init; }

    /// <summary>What the shell says once when a finished page arrives; null for nothing.</summary>
    public string? Said { get; init; }
}

/// <summary>A command of an editor app on the whole text (AJ-2.3): its menu label with a mnemonic, its key from the app's table, and the function that rewrites the text.</summary>
public sealed record EditorCommand(string Label, Keys Key, Func<string, Rewrite> Run);

/// <summary>What a command made of the text, and the one announcement for it ("Formatted", "Not valid JSON: line 12, expected a comma"); the text unchanged when nothing could be done.</summary>
public sealed record Rewrite(string Text, string Message);

/// <summary>
/// A command of an editor app that offers a list at the caret (docs/axJSON/SPEC.md AJ-5): its menu label with a
/// mnemonic, its key from the app's table, and the function that gives the offer for the text, the caret and the
/// file's path (null for a document not saved yet). The shell shows the list in place of the Go to line field,
/// writes the chosen line's change as one undo step and says its sentence.
/// </summary>
public sealed record EditorOffer(string Label, Keys Key, Func<string, int, string?, Offered> At);

/// <summary>
/// What an <see cref="EditorOffer"/> gives: a list (its name, its lines, the line it starts on, the change each line
/// makes); or one change made at once, with no list (<paramref name="Edit"/>: a value stepped in line); or, with
/// neither, the one sentence that says why nothing is offered, with the edge sound when <paramref name="Edge"/>
/// (the last of the values).
/// </summary>
public sealed record Offered(string? Said, string Name = "", IReadOnlyList<string>? Lines = null, int Selected = 0, Func<int, TextEdit>? Choose = null, TextEdit? Edit = null, bool Edge = false);

/// <summary>
/// A command of an editor app that changes the format where the user is (docs/axDown/SPEC.md AD-12): its menu
/// label with a mnemonic, its key from the app's table or none, and the function that gives the change for the
/// text and the selection (its start and its length, 0 for a caret alone). The shell writes the change as one undo
/// step and says its sentence; in navigation mode it changes nothing, as every command that edits. With
/// <paramref name="AtCaret"/> the function is given the caret alone (the selection's active end, length 0): axJSON's
/// moves of the value the caret is in, which a selection made forwards must not take from its anchor.
/// </summary>
public sealed record EditorChange(string Label, Keys Key, Func<string, int, int, TextEdit> At, bool AtCaret = false);

/// <summary>One change to the text of an editor: what replaces which characters, where the caret stands after, and what is said. A change of no characters by no text only says its sentence, with the edge sound first when <paramref name="Edge"/> (nothing more to change that way). <paramref name="Selected"/>: the length of the selection after, from <paramref name="Caret"/> on, the active end where it was before (axDown's line moves, AD-12.7); 0 for a caret alone.</summary>
public sealed record TextEdit(int Start, int Length, string Text, int Caret, string Said, bool Edge = false, int Selected = 0);
