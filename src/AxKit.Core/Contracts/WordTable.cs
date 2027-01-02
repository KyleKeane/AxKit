namespace AxKit.Core.Contracts;

/// <summary>
/// The words with one meaning in everything of axKit: first those of the maintainer's sitting of 2027-01-01, then those
/// the canon has for its own parts.
/// </summary>
public enum WordId
{
    Session,
    Conversation,
    Utility,
    Connector,
    HelpForThisWindow,
    Ask,
    AskAxHelp,
    Template,
    Pattern,
    Bookmark,
    HeadingSign,
    Notification,
    Dialog,
    Read,
    Edit,
    ReadOut,
    Change,
    ListOfCommands,
    SearchGroup,
    Part,
    Folder,
    FolderPicker,
    FilePicker,
    ClaudeMode,

    App,
    ProtectedApp,
    AccessLayer,
    Piece,
    Primitive,
    Component,
    Window,
    Row,
    Queue,
    Database,
    HiddenDatabase,
    DiscoverableDatabase,
    Alert,
    GraveAlert,
    Permission,
    Setting,
    Core,
}

/// <summary>
/// A word or phrase not used for a thing. Without a <paramref name="Sense"/> it is used for nothing, and the test looks for
/// it. With one it is wrong in that sense alone and may be right in another, which no test can tell: unheld.
/// </summary>
public sealed record OldWord(string Said, string? Sense)
{
    /// <summary>Whether the test looks for it.</summary>
    public bool Held => Sense is null;
}

/// <summary>
/// One word. <paramref name="Means"/> is its one meaning; <paramref name="Tags"/> are of the closed list of
/// spec/decisions.json. <paramref name="Place"/> is where the canon defines the thing, written as a link of that register:
/// the row of a table, or a page and its heading. <paramref name="Decision"/> is the decision that fixed the word, whose
/// link leads back here; empty while none is written.
/// </summary>
public sealed record WordRow(WordId Id, string Word, string Means, IReadOnlyList<OldWord> Not, IReadOnlyList<string> Tags, string Place, string Decision = "");

/// <summary>
/// One word, one meaning (src/AxKit.Core/notes/contracts.md): which word is used for what, and which is not. A word with a
/// capital is a name on the screen and meets only what is written so. Who uses a word is found by search and not kept here.
/// tools/decisions.ps1 reads these rows as text, for the words of its search and the links of the decisions both ways. A
/// row changes only at the maintainer's yes.
/// </summary>
public static class WordTable
{
    public static readonly IReadOnlyList<WordRow> Rows =
    [
        // ---- The sitting of 2027-01-01 ----
        new(WordId.Session, "session", "the time a permission for one window lasts, until the user closes that window or leaves the computer",
            [], ["table:permissions"], "PermissionTable:Session"),
        new(WordId.Conversation, "conversation", "what the user and an AI, or axHelp, said to each other in one window",
            [InOneSense("session", "a chat with an AI")], ["window:conversation", "app:ai"], "apps-of-6/axAI.md#Conversations"),
        new(WordId.Utility, "utility", "a small tool of axUtilities",
            [InOneSense("helper", "a small tool")], ["app:utilities", "table:utilities"], "apps-of-6/axUtilities.md#What it is"),
        new(WordId.Connector, "connector", "the background program behind axKit Tools",
            [Never("helper process"), InOneSense("helper", "the program behind axKit Tools")], ["piece:axkit-tools", "table:connections"], "ConnectionTable:Tools"),
        new(WordId.HelpForThisWindow, "help for this window", "axHelp inside one window, which acts in that window alone",
            [InOneSense("helper", "axHelp inside one window")], ["app:help"], "apps-of-6/axHelp.md#A window's own axHelp"),
        new(WordId.Ask, "Ask", "the permission of a window that lets a program's requests in",
            [], ["table:permissions"], "PermissionTable:AskOff"),
        new(WordId.AskAxHelp, "Ask axHelp", "the first row of the list that axHelp's key opens",
            [InOneSense("Ask", "the first row of axHelp's list")], ["app:help"], "apps-of-6/axHelp.md#The window"),
        new(WordId.Template, "template", "ready text in axVault",
            [], ["app:vault"], "FieldSwitchTable:Template"),
        new(WordId.Pattern, "pattern", "what a new list or form is made from",
            [Never("New list from a template"), InOneSense("template", "what a new list or form is made from")], ["app:list"], "KeyTable:ListNewFromTemplate"),
        new(WordId.Bookmark, "bookmark", "a line or row the user marked to come back to",
            [InOneSense("mark", "a marked line or row")], ["app:file", "window:conversation"], "EventTable:BookmarkAdded"),
        new(WordId.HeadingSign, "heading sign", "the number sign before a heading",
            [InOneSense("mark", "the number sign before a heading")], ["app:edit", "window:editor"], "apps-of-6/axEdit.md#The keys of a text"),
        new(WordId.Notification, "notification", "what arrives by itself",
            [Never("notice")], ["piece:queue", "table:events"], "pieces.md#The queue"),
        new(WordId.Dialog, "dialog", "what shows or asks something, in place of what the window holds",
            [Never("notice")], ["piece:dialog"], "PieceTable:Dialog"),
        new(WordId.Read, "Read", "the permission to read what a window holds",
            [], ["table:permissions"], "PermissionTable:Read"),
        new(WordId.Edit, "Edit", "the permission to change what a window holds",
            [], ["table:permissions"], "PermissionTable:Edit"),
        new(WordId.ReadOut, "Read out", "axList's submenu of what is read of an item",
            [InOneSense("Read", "axList's submenu")], ["app:list", "piece:menu"], "apps-of-6/axList.md#The window"),
        new(WordId.Change, "Change", "axList's submenu of what is changed in an item",
            [InOneSense("Edit", "axList's submenu")], ["app:list", "piece:menu"], "apps-of-6/axList.md#The window"),
        new(WordId.ListOfCommands, "list of commands", "every command of a window, in one list to search",
            [Never("command palette"), InOneSense("palette", "the list of commands")], ["piece:command-list"], "KeyTable:CommandsList"),
        new(WordId.SearchGroup, "search group", "one of the searches Tab goes through from axOpen's",
            [Never("search place"), InOneSense("place", "a search Tab goes to")], ["app:open", "window:hotkey"], "apps-of-6/axOpen.md#Tab in the search field"),
        new(WordId.Part, "part", "what Tab goes to in a window",
            [InOneSense("place", "a part of a window")], ["piece:window-base"], "pieces.md#Windows"),
        new(WordId.Folder, "folder", "where files are on the disk",
            [InOneSense("place", "where a file is")], ["app:file"], "apps-of-6/axFile.md#The window"),
        new(WordId.FolderPicker, "folder picker", "what the user chooses a folder in",
            [Never("place picker")], ["piece:place-picker"], "pieces.md#The field with a list under it"),
        new(WordId.FilePicker, "file picker", "what the user chooses a file in",
            [Never("place picker")], ["piece:place-picker"], "pieces.md#The field with a list under it"),
        new(WordId.ClaudeMode, "Claude mode", "Claude Code's own way of working in axAI, which one key changes",
            [Never("permission mode")], ["app:ai"], "KeyTable:AiNextMode"),

        // ---- The canon's own parts ----
        new(WordId.App, "app", "one of axKit's programs, named ax and a word of its own",
            [], ["app:all"], "apps-of-7.md#The rules every app keeps"),
        new(WordId.ProtectedApp, "protected app", "an app that is closed to every program for good and left out of pictures of the screen",
            [], ["app:all", "about:security"], "apps-of-7.md#The rules every app keeps"),
        new(WordId.AccessLayer, "access layer", "an interface with clear boundaries over an outside program",
            [], ["app:all", "about:principles"], "apps-of-7.md#The rules every app keeps"),
        new(WordId.Piece, "piece", "a primitive, a component or a window, of one closed list",
            [], ["about:principles"], "pieces.md#The rules of the layers"),
        new(WordId.Primitive, "primitive", "one thing the focus lands on",
            [], ["about:principles"], "pieces.md#The rules of the layers"),
        new(WordId.Component, "component", "a fixed combination of primitives",
            [], ["about:principles"], "pieces.md#The rules of the layers"),
        new(WordId.Window, "window", "a menu bar, one part or two and a status bar, of one of the types of window",
            [], ["piece:window-base"], "pieces.md#Windows"),
        new(WordId.Row, "row", "one thing in a list, said in one line",
            [], ["piece:row"], "PieceTable:Row"),
        new(WordId.Queue, "queue", "what arrived in one window and waits for the user",
            [], ["piece:queue"], "PieceTable:Queue"),
        new(WordId.Database, "database", "one file of entries or workflows, encrypted and locked only as a whole",
            [], ["table:databases"], "apps-of-6/axVault.md#Databases"),
        new(WordId.HiddenDatabase, "hidden database", "a database that shows its own title alone while it is locked",
            [], ["table:databases"], "apps-of-6/axVault.md#Databases"),
        new(WordId.DiscoverableDatabase, "discoverable database", "a database whose titles are kept unencrypted and show while it is locked",
            [], ["table:databases"], "apps-of-6/axVault.md#Databases"),
        new(WordId.Alert, "alert", "a question that holds something up until the user answers",
            [], ["table:alerts"], "AlertTable:Request"),
        new(WordId.GraveAlert, "grave alert", "the alert that only its own longer gesture answers",
            [], ["table:alerts", "about:security"], "AlertTable:Grave"),
        new(WordId.Permission, "permission", "what the user lets an AI, a program or axHelp do",
            [], ["table:permissions"], "apps-of-7.md#The rules every app keeps"),
        new(WordId.Setting, "setting", "a value the user chooses, axKit's and then the app's own",
            [], ["table:settings"], "apps-of-7.md#The rules every app keeps"),
        new(WordId.Core, "core", "the whole graph: the decisions, the tables, the rules, the practices and the checks",
            [], ["table:words"], "core-graph.md#The tables, and how each grows", "D-1117"),
    ];

    /// <summary>The row of a word.</summary>
    public static WordRow Of(WordId id) => Rows[(int)id];

    /// <summary>The table as a page of Markdown. An old word that no test can look for says that it is unheld.</summary>
    public static string Page() => TablePage.Of(
        "The words of release 6",
        ["Word", "Means", "Not", "Defined at", "Decision"],
        Rows.Select(row => (IReadOnlyList<string>)
        [
            row.Word,
            row.Means,
            row.Not.Count == 0 ? "-" : string.Join("; ", row.Not.Select(old => old.Held ? old.Said : $"{old.Said}, for {old.Sense} (unheld)")),
            row.Place,
            row.Decision.Length == 0 ? "-" : row.Decision,
        ]));

    private static OldWord Never(string said) => new(said, null);

    private static OldWord InOneSense(string said, string sense) => new(said, sense);
}
