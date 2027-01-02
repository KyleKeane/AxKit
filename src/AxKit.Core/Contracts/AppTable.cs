namespace AxKit.Core.Contracts;

/// <summary>The fifteen apps of release 6, by the letter that opens each.</summary>
public enum AppId
{
    Ai,
    Clipboard,
    Edit,
    File,
    Help,
    Inbox,
    List,
    Network,
    Open,
    Read,
    Settings,
    Terminal,
    Utilities,
    Vault,
    Workflow,
}

/// <summary>Whether the app reaches the network, the whole app (docs/axKit/apps-of-7.md, rule 1).</summary>
public enum AppNetwork
{
    /// <summary>It makes no network request at all.</summary>
    Local,

    /// <summary>It can reach the network, through the connections opened in axNetwork.</summary>
    Connected,
}

/// <summary>Whether a program may ever reach the app, the whole app (docs/axKit/apps-of-7.md, rule 11).</summary>
public enum AppAccess
{
    /// <summary>A program reaches it as far as the user allows.</summary>
    Ordinary,

    /// <summary>It is closed to every program for good.</summary>
    Protected,
}

/// <summary>The kinds of file that one app opens when no app is named. An app's own ending is in its row, not here.</summary>
public enum FileKind
{
    Folder,

    /// <summary>Text and Markdown.</summary>
    Text,

    Json,
    Picture,
    SoundOrVideo,
    Zip,

    /// <summary>Every file of no other kind, a Word document and a PDF among them.</summary>
    AnyOther,
}

/// <summary>What the app can be started on.</summary>
public enum StartsOn
{
    Nothing,
    File,
    Folder,
    FileOrFolder,
    NotDecided,
}

/// <summary>What a start does while a window of the app is there.</summary>
public enum SecondStart
{
    /// <summary>One more window.</summary>
    NewWindow,

    /// <summary>The window that is there comes to the front, with what the start brought.</summary>
    TheWindowThere,

    NotDecided,
}

/// <summary>What of the app is ready from sign-in on.</summary>
public enum AtSignIn
{
    Nothing,

    /// <summary>Its key alone, which the background process holds.</summary>
    ItsKey,

    /// <summary>The app itself, hidden.</summary>
    TheApp,

    NotDecided,
}

/// <summary>What the app takes from the program in front as its key is pressed.</summary>
public enum TakenAtItsKey
{
    Nothing,
    Selection,
    SelectionOrPicture,
    NotDecided,
}

/// <summary>
/// An app of release 6. <paramref name="Name"/> is its name as shown and spoken; <paramref name="Ending"/> the ending
/// of the files it keeps in a form of its own, null for an app that keeps none; <paramref name="OpensFirst"/> the kinds
/// of file it opens when no app is named. Which programs it starts is said by the connections, which name the app.
/// </summary>
public sealed record AppRow(
    AppId Id,
    string Name,
    AppNetwork Network,
    AppAccess Access,
    string? Ending,
    IReadOnlyList<FileKind> OpensFirst,
    StartsOn StartsOn,
    SecondStart SecondStart,
    AtSignIn AtSignIn,
    TakenAtItsKey TakenAtItsKey)
{
    /// <summary>The letter that opens it in the short list of the apps.</summary>
    public char Letter => AppTable.Letter(Name);

    /// <summary>Its word: "file" for axFile. Every window and command of the app has an id that starts with it.</summary>
    public string Word => Name[2..].ToLowerInvariant();
}

/// <summary>The contract table of the apps (src/AxKit.Core/notes/contracts.md). A row changes only at the maintainer's yes.</summary>
public static class AppTable
{
    public static readonly IReadOnlyList<AppRow> Rows =
    [
        // A conversation that is open already is gone to where it is picked, never opened a second time.
        new(AppId.Ai, "axAI", AppNetwork.Connected, AppAccess.Protected, ".axai", [],
            StartsOn.Folder, SecondStart.NewWindow, AtSignIn.ItsKey, TakenAtItsKey.Selection),
        new(AppId.Clipboard, "axClipboard", AppNetwork.Local, AppAccess.Protected, null, [],
            StartsOn.Nothing, SecondStart.TheWindowThere, AtSignIn.TheApp, TakenAtItsKey.Nothing),
        new(AppId.Edit, "axEdit", AppNetwork.Local, AppAccess.Ordinary, null, [FileKind.Text, FileKind.Json, FileKind.AnyOther],
            StartsOn.File, SecondStart.NewWindow, AtSignIn.Nothing, TakenAtItsKey.Nothing),
        new(AppId.File, "axFile", AppNetwork.Local, AppAccess.Ordinary, null, [FileKind.Folder, FileKind.SoundOrVideo, FileKind.Zip],
            StartsOn.FileOrFolder, SecondStart.NewWindow, AtSignIn.Nothing, TakenAtItsKey.Nothing),
        // The one app that takes a picture: at a row of the list its key opens (WindowTable.HelpRows), not at the key itself.
        new(AppId.Help, "axHelp", AppNetwork.Local, AppAccess.Protected, null, [],
            StartsOn.Nothing, SecondStart.TheWindowThere, AtSignIn.ItsKey, TakenAtItsKey.SelectionOrPicture),
        new(AppId.Inbox, "axInbox", AppNetwork.Local, AppAccess.Protected, null, [],
            StartsOn.Nothing, SecondStart.NotDecided, AtSignIn.ItsKey, TakenAtItsKey.Nothing),
        new(AppId.List, "axList", AppNetwork.Local, AppAccess.Ordinary, ".axlist", [],
            StartsOn.File, SecondStart.NewWindow, AtSignIn.ItsKey, TakenAtItsKey.Selection),
        new(AppId.Network, "axNetwork", AppNetwork.Connected, AppAccess.Protected, null, [],
            StartsOn.NotDecided, SecondStart.NotDecided, AtSignIn.NotDecided, TakenAtItsKey.Nothing),
        new(AppId.Open, "axOpen", AppNetwork.Local, AppAccess.Ordinary, null, [],
            StartsOn.Nothing, SecondStart.TheWindowThere, AtSignIn.TheApp, TakenAtItsKey.Selection),
        // In release 6 it opens plain text, code and Markdown, and a picture for its words. A Word document, slides, an
        // OpenDocument text and a PDF are release 7's (the maintainer, 2027-01-01), and no kind of file here until then.
        new(AppId.Read, "axRead", AppNetwork.Local, AppAccess.Ordinary, null, [FileKind.Picture],
            StartsOn.File, SecondStart.TheWindowThere, AtSignIn.Nothing, TakenAtItsKey.Nothing),
        new(AppId.Settings, "axSettings", AppNetwork.Local, AppAccess.Protected, ".axsettings", [],
            StartsOn.NotDecided, SecondStart.NotDecided, AtSignIn.Nothing, TakenAtItsKey.Nothing),
        new(AppId.Terminal, "axTerminal", AppNetwork.Connected, AppAccess.Ordinary, null, [],
            StartsOn.Folder, SecondStart.NewWindow, AtSignIn.Nothing, TakenAtItsKey.Nothing),
        new(AppId.Utilities, "axUtilities", AppNetwork.Local, AppAccess.Ordinary, ".axutility", [],
            StartsOn.NotDecided, SecondStart.NotDecided, AtSignIn.NotDecided, TakenAtItsKey.Nothing),
        new(AppId.Vault, "axVault", AppNetwork.Local, AppAccess.Protected, ".axvault", [],
            StartsOn.File, SecondStart.TheWindowThere, AtSignIn.ItsKey, TakenAtItsKey.Selection),
        new(AppId.Workflow, "axWorkflow", AppNetwork.Local, AppAccess.Protected, ".axworkflow", [],
            StartsOn.File, SecondStart.NotDecided, AtSignIn.ItsKey, TakenAtItsKey.Selection),
    ];

    /// <summary>The apps after release 6, by name alone: their letters are kept for them.</summary>
    public static readonly IReadOnlyList<string> LaterNames =
        ["axBrowse", "axData", "axGraph", "axJournal", "axKeep", "axMail", "axPlan", "axQuiz", "axXray", "axZip"];

    /// <summary>The row of an app.</summary>
    public static AppRow Of(AppId id) => Rows.Single(row => row.Id == id);

    /// <summary>An app's letter: its name's first after "ax".</summary>
    public static char Letter(string name) => char.ToUpperInvariant(name[2]);

    /// <summary>The table as a page of Markdown.</summary>
    public static string Page() => TablePage.Of(
        "The apps of release 6",
        ["App", "Letter", "Network", "Programs", "Own ending", "Opens first", "Starts on", "A second start", "From sign-in", "Taken at its key"],
        Rows.Select(row => (IReadOnlyList<string>)
        [
            row.Name,
            row.Letter.ToString(),
            TablePage.Words(row.Network),
            TablePage.Words(row.Access),
            row.Ending ?? "none",
            row.OpensFirst.Count == 0 ? "none" : string.Join(", ", row.OpensFirst.Select(kind => TablePage.Words(kind))),
            TablePage.Words(row.StartsOn),
            TablePage.Words(row.SecondStart),
            TablePage.Words(row.AtSignIn),
            TablePage.Words(row.TakenAtItsKey),
        ])) + "\nAfter release 6, by name alone: " + string.Join(", ", LaterNames) + ".\n";
}
