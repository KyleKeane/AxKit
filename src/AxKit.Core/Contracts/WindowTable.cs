namespace AxKit.Core.Contracts;

/// <summary>Every window of release 6, its app first.</summary>
public enum WindowId
{
    AiChat,
    AiPick,
    ClipboardSearch,
    EditEditor,
    FileFolder,
    HelpAsk,
    InboxList,
    ListLists,
    ListQuickAdd,
    NetworkMain,
    OpenSearch,
    ReadViewer,
    SettingsMain,
    TerminalMain,
    UtilitiesMain,
    VaultMain,
    VaultPut,
    WorkflowMain,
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

/// <summary>
/// A window of release 6. <paramref name="Name"/> is its id as text, for a page, a log and a settings file;
/// <paramref name="ReadsOnly"/> whether it shows what it holds and never changes it, and
/// <paramref name="AddressField"/> whether the address field always stands above its list. Its title is a word and its parts
/// are a screen's, so neither is here.
/// </summary>
public sealed record WindowRow(WindowId Id, string Name, AppId App, WindowType Type, bool ReadsOnly = false, bool AddressField = false);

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
        new(WindowId.HelpAsk, "help.ask", AppId.Help, WindowType.Conversation),
        new(WindowId.InboxList, "inbox.list", AppId.Inbox, WindowType.Navigator),
        new(WindowId.ListLists, "list.lists", AppId.List, WindowType.Navigator),
        new(WindowId.ListQuickAdd, "list.quickadd", AppId.List, WindowType.Form),
        new(WindowId.NetworkMain, "network.main", AppId.Network, WindowType.Navigator),
        new(WindowId.OpenSearch, "open.search", AppId.Open, WindowType.Hotkey),
        new(WindowId.ReadViewer, "read.viewer", AppId.Read, WindowType.Editor, ReadsOnly: true),
        new(WindowId.SettingsMain, "settings.main", AppId.Settings, WindowType.Navigator),
        new(WindowId.TerminalMain, "terminal.main", AppId.Terminal, WindowType.Conversation),
        new(WindowId.UtilitiesMain, "utilities.main", AppId.Utilities, WindowType.Navigator),
        new(WindowId.VaultMain, "vault.main", AppId.Vault, WindowType.Navigator),
        new(WindowId.VaultPut, "vault.put", AppId.Vault, WindowType.Hotkey),
        new(WindowId.WorkflowMain, "workflow.main", AppId.Workflow, WindowType.Navigator),
    ];

    /// <summary>The row of a window.</summary>
    public static WindowRow Of(WindowId id) => Rows.Single(row => row.Id == id);

    /// <summary>The table as a page of Markdown.</summary>
    public static string Page() => TablePage.Of(
        "The windows of release 6",
        ["Window", "App", "Type", "Reads only", "Address field"],
        Rows.Select(row => (IReadOnlyList<string>)[row.Name, AppTable.Of(row.App).Name, TablePage.Words(row.Type), row.ReadsOnly ? "yes" : "no", row.AddressField ? "yes" : "no"]));
}
