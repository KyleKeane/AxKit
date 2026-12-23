using AxFile.Core;
using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Forms;

namespace AxFile;

/// <summary>
/// axFile's window (SPEC.md AF-2): a menu bar, the address field with the folder's full path, the folder list with a
/// folder's entries under it, the window's two stops for Tab (the maintainer, 2026-12-20: "the address bar and the
/// item list is the main stable parts of axfile so there are only two tabs always"), and a status bar with the newest
/// operation and the folder's path. Enter is the verb (G2): a folder opens in the list, a file in the program Windows
/// has for it; Shift+Enter reads a file in axPreview; in the address field, the folder typed. The folder reads and the
/// operations run on background tasks. The window is a navigator, the bundle's item window (<see cref="ItemForm"/>;
/// docs/axKit/framework.md FW-4.8): a folder is a level and its entries the rows, and the address field is the item
/// window's field above its list (<see cref="AddressName"/>). The list, the field, the status bar, the selection's
/// marks, the notices, the fonts and the window's place are the item window's. The commands are axFile's own, each
/// on the item window's condition for its place. The window is in several files: this one (the menus, the hooks, the
/// keys), Browse (the folder, the list and the selection), Bookmarks (Ctrl+B's list, the submenu and Ctrl+Space),
/// Operations (the operations and the ways out), History (the operations' history, Recent operations and the
/// hand-overs to axMedia), Completion (the address field and the path fields), Programs and Watch (the watch of the
/// folder shown, AF-3.4).
/// </summary>
public sealed partial class FileForm : ItemForm
{
    private readonly FileSettings _settings;
    private readonly string? _startPath;
    private readonly MenuStrip _menu = new();
    private readonly ToolStripMenuItem _recentItem = new("Open &recent folder");
    private readonly ToolStripMenuItem _bookmarksItem = new("&Bookmarks");
    private readonly ToolStripMenuItem _drivesMenu = new("Driv&es");

    /// <summary>Bookmarks... (Ctrl+B), the first item of Navigation → Bookmarks ▸, put back in front of the places each time the submenu fills.</summary>
    private readonly ToolStripMenuItem? _bookmarksListItem;

    /// <summary>The folder list: the item window's navigator.</summary>
    private AxKitList _list => Navigator;

    /// <param name="settingsPath">Where the settings are saved; the app's own file unless a probe says otherwise, so that a probe never writes the user's.</param>
    public FileForm(string? path, FileSettings settings, string? settingsError, string? settingsPath = null)
        : base(AxFileApp.Name, settings, settingsPath ?? FileSettings.DefaultPath, settingsError)
    {
        _settings = settings;
        _startPath = path;
        // AF-2.1a: where this window starts, read once here; a choice of Start in counts from the next start.
        _startsInAddress = settings.StartIn == StartPlace.AddressField;
        SetTitle(null);

        // ---- menus and keys (AF-6.1, AF-6.2): one command list (docs/axKit/app-kit.md AK-2), each key from the tables;
        // a key's When is where it acts: the folder list (InNavigator), the address field (InAddress) or anywhere ----
        // Folder is the thing worked on, in the standard order of a first menu (bundle AX-6): Open and the recent
        // folders, the ways around, Show current folder in, Exit.
        var folder = new ToolStripMenuItem("&Session");
        Add(folder, new Command("&New window", AxFileKeys.NewWindow, NewWindow) { Mark = CommandMark.Open });
        Add(folder, new Command("&Open folder...", AxFileKeys.OpenFolder, OpenFolderDialog) { Mark = CommandMark.Open });
        CommandPalette.RefreshedOnOpening(_recentItem, FillRecent);
        FillRecent();
        folder.DropDownItems.Add(_recentItem);
        folder.DropDownItems.Add(new ToolStripSeparator());
        // F5 waits in the address field, as Find and Undo do: the key there is the field's, and a refresh under what is
        // typed would say the folder over it. In the rename box it still refreshes, closing the box (AF-4.2).
        Add(folder, new Command("Re&fresh", AxFileKeys.Refresh, () => Do(() => RefreshAsync(announce: true))) { When = () => !InAddress(), Mark = CommandMark.Read });
        folder.DropDownItems.Add(new ToolStripSeparator());

        // Navigation (AX-9.1): the ways around, and the bookmarks.
        var navigation = new ToolStripMenuItem();
        // AF-3.9, AF-9.1: the pinned folders and files by name, refilled when the submenu opens, Bookmarks... (Ctrl+B)
        // first: the list that filters as it is typed in, where the submenu is the same places to arrow through. The
        // command that adds and removes them is in Context, the entry's menu.
        _bookmarksListItem = Add(_bookmarksItem, new Command("&Bookmarks...", AxFileKeys.Bookmarks, ShowBookmarks) { Mark = CommandMark.Open });
        CommandPalette.RefreshedOnOpening(_bookmarksItem, FillBookmarksMenu);
        FillBookmarksMenu();
        navigation.DropDownItems.Add(_bookmarksItem);
        // Drives (AF-3.11): the drives to go to, This PC, and the drive's own Eject and Properties; refilled when it
        // opens, since a stick may have come or gone.
        CommandPalette.NoEntry(_drivesMenu).DropDownOpening += (_, _) => FillDrives();
        FillDrives();
        navigation.DropDownItems.Add(_drivesMenu);
        // AF-3.3: the address field, its whole path selected, from anywhere in the window; Alt+D too, the address
        // field's key of Windows (the maintainer, 2026-12-19); the menu shows F12. It opens no notice any more
        // (2026-12-20): the field is always there, and what is typed in it is the user's own. A tool's text is a path
        // (mcp.md MC-7.0), typed into the field and gone to as Enter goes (FillOwnFieldForRun).
        Add(navigation, new Command("&Go to folder", AxFileKeys.GoToFolder, GoToFolder) { Mark = CommandMark.Open, TakesPath = true });
        AddKey(KeyKind.Moves, new Command("&Go to folder", AxFileKeys.GoToFolderAlso, GoToFolder) { Mark = CommandMark.Open });
        Add(navigation, new Command("&Up one level", AxFileKeys.Up, GoUp) { When = InNavigator, Mark = CommandMark.Open });
        // AF-3.9: the selected entries while any are selected in the folder list, else the entry in focus. Its item is
        // in Context, the entry's menu, which acts by the same rule. Its key is the bundle's mode key, which a list may
        // give a toggle of the row's own (AX-8.4a): it acts in the folder list alone, and elsewhere (the rename box,
        // the address field, a form) it stays the mode key; in Ctrl+B's list it takes the bookmark out.
        AddKey(KeyKind.Acts, new Command("Add to or remove from Bookmarks", AxFileKeys.Bookmark, ToggleBookmark) { When = InNavigator, Mark = CommandMark.Change });

        // The address field (AF-3.3): its keys, before the item window's, while it has the focus. Enter goes to the
        // folder typed and puts the focus in the list; Escape puts the folder's own path back and stays in the field;
        // the completion by level on Alt with the arrows (FileForm.Completion.cs); Ctrl+Space the bookmark of the place
        // the field names; Down and Up alone are the field's own.
        AddKey(KeyKind.Acts, new Command("Go to the folder typed", AxFileKeys.Open, GoToAddress) { When = InAddress, Mark = CommandMark.Open });
        AddKey(KeyKind.Moves, new Command("Put the folder's path back", AxFileKeys.Clear, PutPathBack) { When = InAddress, Mark = CommandMark.Read });
        AddKey(KeyKind.Acts, new Command("Add to or remove from Bookmarks", AxFileKeys.Bookmark, ToggleAddressBookmark) { When = InAddress, Mark = CommandMark.Change });
        AddKey(KeyKind.Moves, new Command("The next completion", AxFileKeys.PathNext, () => Do(() => CompleteAsync(1))) { When = InAddress, Mark = CommandMark.Read });
        AddKey(KeyKind.Moves, new Command("The previous completion", AxFileKeys.PathPrevious, () => Do(() => CompleteAsync(-1))) { When = InAddress, Mark = CommandMark.Read });
        AddKey(KeyKind.Moves, new Command("Into the completed folder", AxFileKeys.PathInto, IntoCompletedFolder) { When = InAddress, Mark = CommandMark.Read });
        AddKey(KeyKind.Moves, new Command("Back a level", AxFileKeys.PathBack, BackALevel) { When = InAddress, Mark = CommandMark.Read });
        // What was typed and not gone to is dropped as the focus leaves the field, except for a notice over it (the
        // palette, F1): the text waits there until the focus comes back. The list taking the focus drops it in any case.
        AddressField.Enter += (_, _) => _addressUnderNotice = false;
        AddressField.Leave += (_, _) =>
        {
            if (!_addressUnderNotice)
            {
                ShowAddress();
            }
        };
        _list.Enter += (_, _) =>
        {
            _addressUnderNotice = false;
            ShowAddress();
        };

        // Actions (AX-9.1): what axFile does in the folder shown, the same wherever the focus is.
        var actions = new ToolStripMenuItem();
        // AF-4.14: one Undo, the same name whatever it would take back; what it undid is said after it runs ("Undone: ...").
        // Ctrl+Z in the rename box and the address field is the field's own undo of the typing (AF-6.2); in the folder
        // list, the newest operation. It takes back the newest operation wherever the selection is, so for axKit Tools it names no
        // target and its question says the operation by its own words, which the Yes compares (mcp.md MC-7.3a).
        CommandPalette.ActsOnNoSelection(Add(actions, new Command("Un&do", AxFileKeys.Undo, Undo) { When = NotRenaming, Mark = CommandMark.Act, Payload = () => AxKit.Core.Mcp.McpRun.TakesBack(_actions.Newest()?.Text) }));
        // AF-9.3: the window's operations, newest first, to read again and go to where one left things.
        Add(actions, new Command("Recent &operations...", Keys.None, ShowRecentOperations) { Mark = CommandMark.Read });
        actions.DropDownItems.Add(new ToolStripSeparator());
        Add(actions, new Command("&New folder...", AxFileKeys.NewFolder, NewFolder) { Mark = CommandMark.Act, Text = TextTaken.Name });
        Add(actions, new Command("New text &file", AxFileKeys.NewFile, NewFile) { Mark = CommandMark.Act });
        Add(actions, new Command("New &Markdown file", Keys.None, () => NewFile(".md")) { Mark = CommandMark.Act });
        Add(actions, new Command("New &JSON file", Keys.None, () => NewFile(".json")) { Mark = CommandMark.Act });
        // Security rule SR-108: A command whose question could not show what it would send is never offered to axKit Tools.
        // Never for axKit Tools: what it pastes is the clipboard's list of files, cut or copied, which any program may
        // have set and which a question asked inside a tool's call cannot read (the clipboard's door), so no question
        // could show it.
        CommandPalette.NeverForAxKitTools(Add(actions, new Command("&Paste", AxFileKeys.Paste, Paste) { When = InNavigator, Mark = CommandMark.Act }), WithheldReason.Clipboard);
        actions.DropDownItems.Add(new ToolStripSeparator());
        // AF-1.3: the way to the other windows, on the folder shown. The base makes the submenu around its File
        // Explorer item, open as every window's File Explorer item (docs/axKit/command-exceptions.json); no key, as in
        // every window.
        folder.DropDownItems.Add(CreateShowInMenu("Show current folder &in", Item("File &Explorer", ShowFolderInExplorer, Keys.None, CommandMark.Open), () => TryFolder(out var shown) ? shown : null, FolderMissing));
        folder.DropDownItems.Add(new ToolStripSeparator());
        folder.DropDownItems.Add(CreateExitItem());

        // Context (AX-9.11, AF-4.6): the entry's commands, held in a menu off the bar. The bar's drop-down is the one WinForms makes
        // (AX-6.6): a hand-made one loses its owner item when it closes, and the bar then opens its neighbours' menus
        // on Left and Right.
        var item = new ToolStripMenuItem("&Entry");
        FillItemMenu(item);

        // Selection (AF-3.7, AF-D10): Select all and Deselect all in Actions, the entry's mark and Select to here last
        // in the entry's Context. Context acts on what the keys act on (bundle AX-8.16, AX-9.11; the maintainer's word
        // of 2026-12-19): on the marked entries while any are marked, its first line then saying how many, and a
        // command for one entry alone there and unavailable (FillItemMenu).
        // The keys of the selection are the item window's commands (AX-8.16), the Shift ranges among them; these
        // items only show them.
        // Escape: the marks cleared (AF-3.7), and Ctrl+Delete the filter (AF-3.8); both are the item window's commands.
        actions.DropDownItems.Add(Item("Select &all", SelectAllRows, SelectionKeys.SelectAll, CommandMark.Change));
        actions.DropDownItems.Add(Item("D&eselect all", SelectNoRows, SelectionKeys.SelectNone, CommandMark.Change));

        // The keys without a menu item. Between the two stops, the address field and the folder list (AF-2.1), go the
        // item window's pane keys; Right and Left (AF-D12) are its Into and Up a level (EntryRefused, UpLevel), and
        // Context from the keyboard (AF-4.6, AF-D13, AX-9.11) its Context keys, in the folder list. Find is the
        // list's, never the address field's, where the field's own keys are. Find acts: it opens the Find notice with
        // its field (KeyKind's stricter reading, 2026-12-21); Find next and previous act too while nothing was searched: they open that notice.
        AddKey(KeyKind.Acts, new Command("Find", BundleKeys.Find, ShowFindNotice) { When = NotRenaming, Mark = CommandMark.Read, Text = TextTaken.Free });
        AddKey(KeyKind.Acts, new Command("Find next", BundleKeys.FindNext, () => FindInList(1)) { When = NotRenaming, Mark = CommandMark.Read });
        AddKey(KeyKind.Acts, new Command("Find previous", BundleKeys.FindPrevious, () => FindInList(-1)) { When = NotRenaming, Mark = CommandMark.Read });

        // Options, as the other windows' (AX-6): the filter and the order (AF-3.8) first, which the item window puts
        // there as in every navigator, then every setting in the submenu for what it is about.
        var options = new ToolStripMenuItem();
        options.DropDownItems.AddRange(CreateProgramItems());
        options.DropDownItems.Add(new ToolStripSeparator());
        options.DropDownItems.Add(CreateTextMenu());
        // AF-2.2: what the list leaves out, two switches; the folder is read again on a flip.
        options.DropDownItems.Add(CreateGeneralMenu(
            Toggle("Show &hidden files and folders", _settings.ShowHidden, v =>
            {
                ChangeSettings<FileSettings>(settings => settings.ShowHidden = v);
                Do(() => RefreshAsync(announce: false));
            }),
            Toggle("Show files and folders starting with a &period", _settings.ShowDotFiles, v =>
            {
                ChangeSettings<FileSettings>(settings => settings.ShowDotFiles = v);
                Do(() => RefreshAsync(announce: false));
            })));
        // AF-2.1a: where the window starts, on the menu itself: a choice under General would be deeper than menus go.
        options.DropDownItems.Add(CreateStartInMenu());
        options.DropDownItems.Add(CreateDeveloperMenu());

        var help = CreateHelpMenu(HelpText.UserGuide, "File &resources",
            [("&Keyboard shortcuts in Windows", "https://support.microsoft.com/windows/keyboard-shortcuts-in-windows-dcc61a57-8ff0-cffe-9796-cb9706c75eec")]);

        // The bundle's menus (AX-9.1), Window, axKit and Help, end the bar in every window.
        // Context holds the entry's menu on an entry. Copy path is named after what it copies as Context opens, after
        // the item window's fill (CopyPathName).
        PlaceMenuBar(_menu, folder, actions, navigation, CommandPalette.RefreshedOnOpening(CreateContextMenu(_ => item, item), CopyPathName), options, help);

        // ---- the list (AF-2.1, AF-2.2): the item window's navigator; its own keys stay native (AF-3.6) ----
        // Its type-ahead (AF-3.6) goes over the rows' names, which are the shown entries' (the item window's), and a
        // right click opens Context on the entry under it (AF-4.6, AF-D13; the item window's too).
        _list.DoubleClick += (_, _) => OpenEntry();
        // AF-3.9: the user's key landed on a bookmark's row: its sound, before NVDA reads the row. Never for a fill,
        // and never for a row written again in place: Space marks a row by writing it anew, and the list selects it
        // again, which is a change of the selection and no move (the item window's CameOntoRow, which judges it). On
        // a row that is selected too, the item window's click of the selection is raised first, then this bell.
        _list.UserMovedSelection += (_, _) =>
        {
            if (CameOntoRow && CurrentEntry() is { } entry && _settings.IsFavorite(entry.Path))
            {
                EventDoor.Raise(EventKind.LandedOnFavorite);
            }
        };

        // AF-3.4: coming back to the window reads the folder again when another program changed it; not when one of
        // the Windows dialogs closes, which activates the window too (the base's DialogShowing). No bookmark's bell
        // plays as the window comes back (AF-3.9: it rang before NVDA read the window, far from the row's name; the
        // maintainer's word of 2026-12-22 took it out).
        Activated += (_, _) =>
        {
            _active = true;
            if (!DialogShowing)
            {
                Do(RefreshIfChangedAsync);
            }
        };

        // AF-3.4: the folder's watch reads and speaks only while this window is the active one; what waits when it is
        // left is dropped, and coming back reads silently (above).
        Deactivate += (_, _) =>
        {
            _active = false;
            _batch.Forget();
        };

        // AF-3.4: the rename box closing gives the focus back to the folder list; a change the watch held back meanwhile is read then.
        _list.GotFocus += (_, _) => PostWatchFreed();

        // The item window places the address field, the list and the status bar, and adds its own keys after
        // axFile's: a key axFile has a command for in the same place stays axFile's.
        PlaceControls(_menu);
        Fill(select: null);
        UpdateStatusBar();
    }

    // ---- what the navigator asks for (the item window, docs/axKit/framework.md FW-4.8) ----

    /// <summary>
    /// The address field above the folder list (AF-2.1, AF-3.3; the maintainer, 2026-12-20: "keep the address bar as a
    /// permanent fixture in axfile"): its name is its instruction (his rule, "Type the master password to unlock
    /// mine"). No second pane: the field and the list are the window's two stops for Tab.
    /// </summary>
    protected override string? AddressName => "Address: type a folder and press Enter";

    /// <summary>
    /// The address field's keys shown over the list while its text differs from the folder shown (AF-3.3; the
    /// maintainer's decision of 2026-12-21, "Yes, today's keys in those lines"): what Enter, Escape and Tab do there, as
    /// they do it. For the eye alone: nothing is said as they come and go.
    /// </summary>
    protected override IReadOnlyList<string> AddressKeyLines() =>
        string.Equals(AddressField.Text, _folder ?? string.Empty, StringComparison.OrdinalIgnoreCase) ? [] : AddressKeyWords;

    /// <summary>The lines of <see cref="AddressKeyLines"/>, one key each.</summary>
    private static readonly IReadOnlyList<string> AddressKeyWords = ["Enter, go to this folder.", "Escape, put the path back.", "Tab, back to the list."];

    /// <summary>Whether this window started in the address field (AF-2.1a, Start in), read from the settings as it was made.</summary>
    private readonly bool _startsInAddress;

    /// <summary>The start in the address field (AF-2.1a; the maintainer's ask of 2026-12-22), as Start in said when the window was made; the path comes in as the start's folder is shown (<see cref="StartAsync"/>).</summary>
    protected override bool StartsInAddress => _startsInAddress;

    /// <summary>
    /// Options → Start in (AF-2.1a): the list or the address field, one checked, as Sort by is made. A choice
    /// is written through the settings door and said; it counts from the next start, this window staying as it
    /// started. A setting, withheld from axKit Tools as the switches beside it are.
    /// </summary>
    private ToolStripMenuItem CreateStartInMenu()
    {
        var menu = CommandPalette.NeverForAxKitTools(new ToolStripMenuItem("Start &in"), WithheldReason.Setting);
        ChoiceItems<StartPlace> choices = null!;
        choices = new ChoiceItems<StartPlace>(menu, FileSettings.StartChoices, _settings.StartIn, place =>
        {
            if (SettingsChanged<FileSettings>(settings => settings.StartIn = place))
            {
                choices.Check(place);
                Announce(FileSettings.StartInSaid(place), true);
            }
        });
        return menu;
    }

    /// <summary>No second pane: the address field and the folder list are the window's two stops for Tab (AF-2.1).</summary>
    protected override SecondPane Pane => SecondPane.None;

    /// <summary>Space selects entries (AF-3.7): the operations act on the selected ones.</summary>
    protected override bool HasSelection => true;

    protected override string RowNoun => "entry";

    /// <summary>The one line of an empty folder (AF-2.2); none before a folder is shown. The line of a folder whose entries all fail the filter is the item window's (AF-3.8).</summary>
    protected override string? EmptyLine => _folder is null ? null : EmptyFolderText;

    /// <summary>What the read left out (AF-2.2), as the last line, so that the count is there when wanted.</summary>
    protected override string? AfterRowsLine => _hidden > 0 || _dot > 0 ? FolderListing.NotShownText(_hidden, _dot) : null;

    /// <summary>The status bar's first part (AF-2.3): the newest file operation's line; how many are selected follows it, the item window's.</summary>
    protected override string? StatusState => Working ?? _actions.Latest?.Line ?? string.Empty;

    /// <summary>
    /// The folder shown as the navigator's level (AF-2.1, AF-2.2): a row for each entry, in the chosen order (a
    /// folder a list, a file an item, its key its path), the list named with its count, the title "folder" and the
    /// folder's full path after the app's name ("This PC" for This PC), the status bar's second part its path. The
    /// item window then shows the rows that pass its filter and says so in the list's name. Before a folder is shown there are no rows and the list is "No folder".
    /// A bookmark's row says so right after its name (AF-3.9, <see cref="Entry.RowLabel"/>); its name, its key and its
    /// entry stay as they are, so that type-to-find, find and the paths never meet the word.
    /// </summary>
    protected override (IReadOnlyList<ItemRow> Rows, string Name, Opened? Title, string Place) ReadLevel()
    {
        if (_folder is null)
        {
            return ([], "No folder", null, string.Empty);
        }

        var bookmarks = _settings.FavoriteKeys();
        return ([.. _sorted.Select(entry => new ItemRow(entry.IsFolder, entry.Path, entry.Name, entry.RowLabel(bookmarks.Contains(FileSettings.FavoriteKey(entry.Path))), entry))],
            FolderListing.ListName(_entries.Count), FolderListing.IsThisPC(_folder) ? new Opened(PathName.Of(_folder)) : Opened.At(_folder), _folder);
    }

    /// <summary>
    /// The navigator's keys axFile has a command of its own for under another condition, or no use for: Ctrl+Z
    /// (Undo, axFile's own), F7 (nothing to read in full), and the section keys, a folder
    /// having no sections. Of the rest, some are axFile's own commands in the same place, which the item window
    /// leaves to it (Enter, F2, Delete, Backspace), and the others are the item window's (the pane keys, Right
    /// and Left, the selection's, Context's, Escape).
    /// </summary>
    protected override IReadOnlyCollection<Keys> KeysWithoutUse =>
        [ItemKeys.Undo, ItemKeys.ReadAll, ItemKeys.PreviousSection, ItemKeys.NextSection];

    /// <summary>The selection keys on a line that is no entry: that line (or "No folder"), which the item window says (AF-7).</summary>
    protected override string? NothingToSelect(ItemRow? row) => NoEntrySaid();

    // What the item window asks every app for and axFile reaches through its own commands, which carry axFile's
    // marks (a rename or a delete of a file is an act, AK-2.5): F2 is Rename, whose box and steps are the item
    // window's (Operations), Delete is Delete, Ctrl+N is New window and Ctrl+Shift+N New folder.

    /// <summary>Nothing refuses a rename here: axFile's Rename has said "No folder" or "Choose a drive first" before the box (AF-3.10).</summary>
    protected override string? RenameRefused(ItemRow row) => null;

    protected override void DeleteRow(ItemRow row) => Delete();

    protected override void NewItem() => NewFile();

    protected override void NewList() => NewFolder();

    /// <summary>
    /// The entry's menu (AF-4.6, AF-6.1), filled for the menu bar and again for the list's context menu: one flat
    /// list in File Explorer's order and words, with two submenus for the ways to open (Open with: Windows and the
    /// user's programs, AF-4.7, AF-4.11; Open with axKit apps and Open with axKit access layers, AF-4.9), and the hand-overs to axPreview
    /// and axMedia (AF-3.2, AF-5). Filled once, so that each command is registered once; only Open with is refilled as it opens.
    /// </summary>
    private void FillItemMenu(ToolStripMenuItem menu)
    {
        // Context acts on what the keys act on (bundle AX-8.16, AX-9.11; the maintainer's word of 2026-12-19): the
        // operations below act on the targets, the marked entries while any are marked; a command for one entry alone
        // (CommandPalette.ForOneRow) is there and unavailable then, and Context's first line says how many are marked.
        CommandPalette.ForOneRow(Add(menu, new Command("&Open", AxFileKeys.Open, OpenEntry) { When = InNavigator, Mark = CommandMark.Act }));
        var openWith = new ToolStripMenuItem("Open &with");
        CommandPalette.NoEntry(openWith).DropDownOpening += (_, _) => FillOpenWith(openWith);
        FillOpenWith(openWith);
        menu.DropDownItems.Add(openWith);
        // Every app that opens a path (AF-4.9), by group as in the Window menu, the standalone apps and the access layers
        // as two entries (the maintainer, 2026-11-23: "you can call open with axKit Apps and open with axKit Access
        // Layers as separate things"). Each opens the entry in focus alone.
        ToolStripMenuItem OpenItem(App app) => WindowMenu.OpensApp(new ToolStripMenuItem(AxKitWindows.AppLabel(app), null, (_, _) => OpenInAxKit(app)), app.Verb);
        var apps = CommandPalette.ForOneRow(new ToolStripMenuItem("Open with axKit &apps"));
        WindowMenu.AddApps(apps.DropDownItems, Dispatch.Apps.Where(app => app.Opens != Opens.Nothing && !app.IsAccessLayer), OpenItem);
        menu.DropDownItems.Add(apps);
        var layers = CommandPalette.ForOneRow(new ToolStripMenuItem("Open with axKit access layer&s"));
        WindowMenu.AddApps(layers.DropDownItems, Dispatch.Apps.Where(app => app.Opens != Opens.Nothing && app.IsAccessLayer), OpenItem);
        menu.DropDownItems.Add(layers);
        CommandPalette.ForOneRow(Add(menu, new Command("Pr&eview", AxFileKeys.Preview, OpenInPreview) { When = InNavigator, Mark = CommandMark.Open }));
        // Ctrl+Enter, the bundle's main action (AX-8.10), is a second key of Preview in the folder list (the maintainer,
        // 2026-11-26); Play folder in axMedia keeps its item here without a key.
        AddKey(KeyKind.Acts, new Command("Preview", BundleKeys.MainAction, OpenInPreview) { When = InNavigator, Mark = CommandMark.Open });
        CommandPalette.ForOneRow(Add(menu, new Command("Play folder in axMe&dia", Keys.None, PlayFolder) { When = InNavigator, Mark = CommandMark.Open }));
        // Act, the stricter of the two marks it had (open here, act in the Selection submenu it was in until
        // 2026-12-19): it starts axMedia on the targets, or hands them to the axMedia that runs.
        Add(menu, new Command("Add to axMedia's &queue", AxFileKeys.AddToQueue, AddToQueue) { When = InNavigator, Mark = CommandMark.Act });
        menu.DropDownItems.Add(new ToolStripSeparator());
        Add(menu, new Command("Cu&t", AxFileKeys.Cut, () => CopyOrCut(cut: true)) { When = InNavigator, Mark = CommandMark.Act });
        Add(menu, new Command("&Copy", AxFileKeys.Copy, () => CopyOrCut(cut: false)) { When = InNavigator, Mark = CommandMark.Act });
        menu.DropDownItems.Add(new ToolStripSeparator());
        // Posted, so that a menu has closed and the list has the focus back before the box takes it; F2 is posted the same way.
        CommandPalette.ForOneRow(Add(menu, new Command("Rena&me", AxFileKeys.Rename, () => BeginInvoke(() => Rename())) { When = InNavigator, Mark = CommandMark.Act }));
        Add(menu, new Command("&Delete", AxFileKeys.Delete, Delete) { When = InNavigator, Mark = CommandMark.Act });
        menu.DropDownItems.Add(new ToolStripSeparator());
        Add(menu, new Command("Mo&ve to folder...", Keys.None, MoveIntoNewFolder) { Mark = CommandMark.Act, TakesPath = true });
        Add(menu, new Command("Compress to &zip", Keys.None, Compress) { Mark = CommandMark.Act });
        CommandPalette.ForOneRow(Add(menu, new Command("E&xtract here", Keys.None, Extract) { Mark = CommandMark.Act }));
        menu.DropDownItems.Add(new ToolStripSeparator());
        // AF-3.9: the targets made bookmarks, or taken out when all are (the bookmark key's own rule, ToggleBookmark). A
        // setting outside Options, withheld from axKit Tools as Options is.
        menu.DropDownItems.Add(CommandPalette.NeverForAxKitTools(Item("Add to or remove from &Bookmarks", ToggleBookmark, AxFileKeys.Bookmark, CommandMark.Change), WithheldReason.Setting));
        menu.DropDownItems.Add(new ToolStripSeparator());
        // "Copy paths" while entries are marked, as the Selection submenu named it (CopyPathName, as Context opens).
        // P is its letter, as "Copy paths" had it: H is Select to here's, in every item window.
        // The entry's keys act in the folder list alone (InNavigator), as Open, Delete and the rest: in the address field
        // they wait, and the field keeps them (the list's commands belong to the list, 2026-12-20).
        _copyPathItem = Add(menu, new Command("Copy &path", AxFileKeys.CopyPath, CopyPath) { When = InNavigator, Mark = CommandMark.Act });
        CommandPalette.ForOneRow(Add(menu, new Command("Show in File Exp&lorer", Keys.None, ShowItemInExplorer) { Mark = CommandMark.Open }));
        // F8 says the entry, or how many are marked, so it stays available while entries are marked; in Ctrl+B's list
        // it says the bookmark's path (OnBookmarkKey).
        Add(menu, new Command("&Information", AxFileKeys.Information, SayInformation) { When = InNavigator, Mark = CommandMark.Read });
        CommandPalette.ForOneRow(Add(menu, new Command("Prope&rties", AxFileKeys.Properties, ShowProperties) { When = InNavigator, Mark = CommandMark.Act }));
        menu.DropDownItems.Add(new ToolStripSeparator());
        // AF-4.7: the shell's own menu, behind one item of ours (AF-D8).
        CommandPalette.ForOneRow(Add(menu, new Command("Windows men&u...", Keys.None, ShowWindowsMenu) { Mark = CommandMark.Act }));
        // The selection (AF-3.7, bundle AX-8.16): the entry's mark and the range, last and available whatever is marked;
        // the keys are the item window's commands, these items only show them.
        menu.DropDownItems.Add(new ToolStripSeparator());
        // E is Preview's letter in this menu, so the mark's is N.
        menu.DropDownItems.Add(Item("Select or deselect this e&ntry", SelectRow, SelectionKeys.Select, CommandMark.Change));
        menu.DropDownItems.Add(Item("Select to &here", SelectToHere, SelectionKeys.SelectTo, CommandMark.Change));
    }

    /// <summary>Context's Copy path, named "Copy paths" while entries are marked (<see cref="CopyPathName"/>).</summary>
    private ToolStripMenuItem? _copyPathItem;

    /// <summary>Copy path's name as Context opens or is read: "Copy paths" while entries are marked, as it acts on them all.</summary>
    private void CopyPathName()
    {
        if (_copyPathItem is not null)
        {
            _copyPathItem.Text = Selection.Count > 0 ? "Copy &paths" : "Copy &path";
        }
    }

    // Where a key acts (AF-6.2) is the item window's condition for its place: InNavigator, the folder list itself
    // having the focus, not the rename box over it or the address field; InAddress, the address field; NotRenaming,
    // neither the rename box nor the address field.

    // ---- what the window base asks for ----

    protected override string Shortcuts => HelpText.Shortcuts;

    /// <summary>A rename box left open is closed first; the address field and the list are hidden by the item window.</summary>
    protected override void HideForNotice()
    {
        EndRename();
        base.HideForNotice();
    }

    /// <summary>Whether a notice opened over the address field: what is typed there stays until the focus comes back to it, or the list takes it.</summary>
    private bool _addressUnderNotice;

    /// <summary>A notice opening over the address field keeps what was typed in it (<see cref="_addressUnderNotice"/>).</summary>
    protected override void OnNoticeOpened(Control? focusBefore)
    {
        base.OnNoticeOpened(focusBefore);
        _addressUnderNotice = ReferenceEquals(focusBefore, AddressField);
    }

    /// <summary>An announcement is raised on the control that has the focus (AF-7): the address field while it does, the folder list otherwise.</summary>
    protected override Control AnnounceSource => AddressField.Focused ? AddressField : _list;

    protected override string UpdateRestartText => $"closes {AxFileApp.Name}, installs it and starts it again on the same folder";

    protected override IEnumerable<string> DiagnosticsLines =>
    [
        $"Folder: {_folder ?? "(none)"}",
        $"Operations: {_actions.Count}, undoable {_actions.Entries.Count(entry => entry.CanUndo)}",
        $"Bookmarks: {_settings.Favorites.Count}",
    ];

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Do(() => StartAsync(_startPath));
    }

    /// <summary>A change the folder's watch held back while a notice showed is read once the focus is back (AF-3.4).</summary>
    protected override void OnNoticeClosed()
    {
        base.OnNoticeClosed();
        PostWatchFreed();
    }

    /// <summary>The folder's watch is let go with the window (AF-3.4).</summary>
    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        StopWatch();
        base.OnFormClosed(e);
    }

    /// <summary>The folder shown, for Recently closed (AX-9.4); nothing at This PC.</summary>
    protected override string? PathInHand => RealFolder;

    /// <summary>
    /// What an act command run through axKit Tools would act on (docs/axKit/mcp.md MC-7.3): the selected entries, or the current one,
    /// in the folder shown, by their names ("report.pdf in files") and, for the Run's comparison, by their full paths, so
    /// that the same names in another folder of the same name are another target. For the question's explanation, the
    /// selected entries' names each whole, one a line, and the folder's full path.
    /// </summary>
    protected override AxKit.Core.Mcp.RunTarget McpTarget()
    {
        var entries = SelectedEntries();
        var selected = entries.Select(entry => entry.Name).ToList();
        if (entries.Count == 0 && CurrentEntry() is { } entry)
        {
            entries.Add(entry);
        }

        var folder = RealFolder is { } real ? PathName.Of(real) : "This PC";
        var names = AxKit.Core.Mcp.McpRun.Names([.. entries.Select(entry => entry.Name)]);
        var identity = string.Join("\n", [RealFolder ?? "This PC", .. entries.Select(entry => entry.Path)]);
        return new AxKit.Core.Mcp.RunTarget(names.Length > 0 ? $"{names} in {folder}" : $"the folder {folder}", identity) { Names = selected, Folder = RealFolder ?? string.Empty };
    }

    protected override void WndProc(ref Message m)
    {
        // AF-4.7: while Windows' own menu for an entry shows, the shell fills its submenus through the owner's messages.
        if (Shell.ForwardMenuMessage(ref m))
        {
            return;
        }

        base.WndProc(ref m);
    }



    /// <summary>The status bar (AF-2.3) shown again: the newest file operation's line on the left (<see cref="StatusState"/>; never a selection line), the folder's full path on the right; and the address field following the folder shown while the user is not typing in it.</summary>
    private void UpdateStatusBar()
    {
        SetPlace(_folder ?? string.Empty);
        ShowStatus();
        if (!AddressField.Focused && !_addressUnderNotice)
        {
            ShowAddress();
        }

        // The folder shown changed under a text typed in the field: whether it differs is asked again (AF-3.3).
        FollowAddressKeys();
    }

    /// <summary>
    /// The address field holds the folder shown (AF-3.3): its full path, "This PC" at This PC, empty before a folder is
    /// shown. Called as the folder changes while the field is not in use, and as the focus leaves it, so that what was
    /// typed and not gone to is never mistaken for where the list is.
    /// </summary>
    private void ShowAddress()
    {
        var text = _folder ?? string.Empty;
        if (AddressField.Text != text)
        {
            AddressField.Text = text;
        }
    }
}
