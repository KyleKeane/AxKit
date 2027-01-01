namespace AxKit.Core.Contracts;

/// <summary>Every window of release 6, its app first.</summary>
public enum WindowId
{
    AiChat,
    AiPick,
    ClipboardSearch,
    EditEditor,
    FileFolder,

    /// <summary>The Bookmarks of the search windows' round: axFile's list of bookmarks, in the order the user arranged there.</summary>
    FilePick,

    HelpAsk,

    /// <summary>What axHelp's key opens: what is typed is the question, and the list is <see cref="WindowTable.HelpRows"/>.</summary>
    HelpPick,

    InboxList,
    ListLists,

    /// <summary>The names of axList's lists: the Lists of the round, and what axList's own key opens, on the list used last.</summary>
    ListPick,

    /// <summary>The form of one new item, opened from the search over the lists; it has no key of its own from any program.</summary>
    ListQuickAdd,

    NetworkMain,
    OpenSearch,

    /// <summary>The Open windows of the round, and no window of a key of its own: Enter goes to the window.</summary>
    OpenWindows,

    ReadViewer,
    SettingsMain,
    TerminalMain,
    UtilitiesMain,
    VaultMain,
    VaultPut,
    WorkflowMain,

    /// <summary>The Workflows of the round, axKit's own alone; opened by its own key it has the user's too.</summary>
    WorkflowSearch,
}

/// <summary>The types of window (docs/axKit/pieces.md, "Windows"). The type says which parts a window has.</summary>
public enum WindowType
{
    /// <summary>A read-only text that grows, and the message field under it.</summary>
    Conversation,

    /// <summary>One text.</summary>
    Editor,

    /// <summary>One list in levels; in axFile the address field stands above it (<see cref="WindowRow.AddressField"/>).</summary>
    Navigator,

    /// <summary>A field with a list under it, over the program in front.</summary>
    Hotkey,

    /// <summary>A form alone, over the program in front.</summary>
    Form,
}

/// <summary>A row of the list axHelp's key opens (<see cref="WindowTable.HelpRows"/>).</summary>
public enum HelpRow
{
    /// <summary>Asks what was typed, in axHelp's conversation.</summary>
    Ask,

    /// <summary>A picture of the window the user came from, taken as the row is chosen.</summary>
    PictureOfTheWindow,

    /// <summary>A picture of the whole screen, taken as the row is chosen.</summary>
    PictureOfTheScreen,

    /// <summary>
    /// One row for each workflow of the databases whose switch <see cref="WorkflowSwitchId.ShownInHelpsList"/> is on, by its
    /// name, the database locked or not; to run it while that is locked, the master password is asked first.
    /// </summary>
    ShownWorkflows,
}

/// <summary>
/// A window of release 6. <paramref name="Name"/> is its id as text, for a page, a log and a settings file;
/// <paramref name="ReadsOnly"/> whether it shows what it holds and never changes it, and
/// <paramref name="AddressField"/> whether the address field always stands above its list. Its title is a word and its parts
/// are a screen's, so neither is here.
/// </summary>
public sealed record WindowRow(WindowId Id, string Name, AppId App, WindowType Type, bool ReadsOnly = false, bool AddressField = false);

/// <summary>What a search shows where Tab reached it from axOpen's. Nowhere is a password asked there, and no row stands for what is left out.</summary>
public enum PlaceShows
{
    /// <summary>All it has: none of it is encrypted, or its name is not.</summary>
    Everything,

    /// <summary>What is not encrypted. The conversations kept with a local model or a server are, and are left out.</summary>
    NothingEncrypted,

    /// <summary>axKit's own alone. The user's are left out, from a discoverable database too.</summary>
    AxKitsOwn,

    /// <summary>
    /// The windows that are open, by their titles; one of a protected app, or one in which something encrypted is unlocked, by
    /// the app's name alone. What was closed lately is not there.
    /// </summary>
    WindowsThatAreOpen,
}

/// <summary>One place of the round of Tab.</summary>
public sealed record SearchPlace(WindowId Window, PlaceShows Shows);

/// <summary>The contract table of the windows (src/AxKit.Core/notes/contracts.md). A row changes only at the maintainer's yes.</summary>
public static class WindowTable
{
    public static readonly IReadOnlyList<WindowRow> Rows =
    [
        new(WindowId.AiChat, "ai.chat", AppId.Ai, WindowType.Conversation),
        new(WindowId.AiPick, "ai.pick", AppId.Ai, WindowType.Hotkey),
        new(WindowId.ClipboardSearch, "clipboard.search", AppId.Clipboard, WindowType.Hotkey),
        new(WindowId.EditEditor, "edit.editor", AppId.Edit, WindowType.Editor),
        new(WindowId.FileFolder, "file.folder", AppId.File, WindowType.Navigator, AddressField: true),
        new(WindowId.FilePick, "file.pick", AppId.File, WindowType.Hotkey),
        new(WindowId.HelpAsk, "help.ask", AppId.Help, WindowType.Conversation),
        new(WindowId.HelpPick, "help.pick", AppId.Help, WindowType.Hotkey),
        new(WindowId.InboxList, "inbox.list", AppId.Inbox, WindowType.Navigator),
        new(WindowId.ListLists, "list.lists", AppId.List, WindowType.Navigator),
        new(WindowId.ListPick, "list.pick", AppId.List, WindowType.Hotkey),
        new(WindowId.ListQuickAdd, "list.quickadd", AppId.List, WindowType.Form),
        new(WindowId.NetworkMain, "network.main", AppId.Network, WindowType.Navigator),
        new(WindowId.OpenSearch, "open.search", AppId.Open, WindowType.Hotkey),
        new(WindowId.OpenWindows, "open.windows", AppId.Open, WindowType.Hotkey),
        new(WindowId.ReadViewer, "read.viewer", AppId.Read, WindowType.Editor, ReadsOnly: true),
        new(WindowId.SettingsMain, "settings.main", AppId.Settings, WindowType.Navigator),
        new(WindowId.TerminalMain, "terminal.main", AppId.Terminal, WindowType.Conversation),
        new(WindowId.UtilitiesMain, "utilities.main", AppId.Utilities, WindowType.Navigator),
        new(WindowId.VaultMain, "vault.main", AppId.Vault, WindowType.Navigator),
        new(WindowId.VaultPut, "vault.put", AppId.Vault, WindowType.Hotkey),
        new(WindowId.WorkflowMain, "workflow.main", AppId.Workflow, WindowType.Navigator),
        new(WindowId.WorkflowSearch, "workflow.search", AppId.Workflow, WindowType.Hotkey),
    ];

    /// <summary>
    /// The round of Tab in axOpen's search, in order: programs, bookmarks, lists, conversations, workflows, open windows. Each is a
    /// window of its own app, in its own process. That the open windows come last is the assistant's. What was typed goes along, and the text that was selected as the first of
    /// them opened (<see cref="ConnectionId.SearchRound"/>). It shows only what is known without a password and makes nothing
    /// new (the maintainer, 2027-01-01; <see cref="KeyState.InTheRound"/>). axVault's and axClipboard's are never in it.
    /// </summary>
    public static readonly IReadOnlyList<SearchPlace> SearchPlaces =
    [
        new(WindowId.OpenSearch, PlaceShows.Everything),
        new(WindowId.FilePick, PlaceShows.Everything),
        new(WindowId.ListPick, PlaceShows.Everything),
        new(WindowId.AiPick, PlaceShows.NothingEncrypted),
        new(WindowId.WorkflowSearch, PlaceShows.AxKitsOwn),
        new(WindowId.OpenWindows, PlaceShows.WindowsThatAreOpen),
    ];

    /// <summary>The windows of the round, in order.</summary>
    public static readonly IReadOnlyList<WindowId> SearchRound = [.. SearchPlaces.Select(place => place.Window)];

    /// <summary>
    /// The list under the field axHelp's key opens, in order. That a picture and a workflow are rows there is the
    /// maintainer's (2027-01-01); the order, and that the rows under Ask narrow by what is typed, are the assistant's.
    /// </summary>
    public static readonly IReadOnlyList<HelpRow> HelpRows =
        [HelpRow.Ask, HelpRow.PictureOfTheWindow, HelpRow.PictureOfTheScreen, HelpRow.ShownWorkflows];

    /// <summary>
    /// The rows that take the selected text along, with the question, into axHelp's conversation
    /// (<see cref="ConnectionId.PickToHelp"/>). At any other row, or as the window hides, it is forgotten; no workflow run
    /// from there gets it (the assistant's).
    /// </summary>
    public static readonly IReadOnlyList<HelpRow> HelpRowsWithTheSelection = [HelpRow.Ask];

    /// <summary>The row of a window.</summary>
    public static WindowRow Of(WindowId id) => Rows.Single(row => row.Id == id);

    /// <summary>The table as a page of Markdown.</summary>
    public static string Page() => TablePage.Of(
        "The windows of release 6",
        ["Window", "App", "Type", "Reads only", "Address field"],
        Rows.Select(row => (IReadOnlyList<string>)[row.Name, AppTable.Of(row.App).Name, TablePage.Words(row.Type), row.ReadsOnly ? "yes" : "no", row.AddressField ? "yes" : "no"]));

    /// <summary>The round of Tab as a page of Markdown.</summary>
    public static string SearchPlacesPage() => TablePage.Of(
        "The searches Tab goes through from axOpen",
        ["Window", "What it shows there"],
        SearchPlaces.Select(place => (IReadOnlyList<string>)[Of(place.Window).Name, TablePage.Words(place.Shows)]));
}
