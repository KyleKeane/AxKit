using System.Runtime.InteropServices;
using AxKit.Core;
using AxKit.Forms;
using AxPass.Core;

namespace AxPass;

/// <summary>
/// axPass's window (docs/axPass/SPEC.md; the shape is docs/axKit/item-apps.md's), on the item apps' shared window
/// <see cref="ItemForm"/>. This class holds what is axPass's: one KeePass database, its groups and entries from
/// KeePassXC's tool (<see cref="KeePassCli"/>), the master password held while unlocked, the locks, the menus and its
/// own keys. The commands are in <c>PassForm.Commands.cs</c>. Every run of the tool goes off the UI thread through
/// <c>Cli</c>, one at a time.
/// </summary>
public sealed partial class PassForm : ItemForm
{
    private readonly PassSettings _settings;
    private readonly MenuStrip _menu = new();
    private readonly ToolStripMenuItem _groupMenu = new("&Group");
    private readonly ToolStripMenuItem _entryMenu = new("&Entry");
    private readonly ToolStripMenuItem _fieldMenu = new("Fiel&d");
    private readonly System.Windows.Forms.Timer _lockTimer = new() { Interval = 30_000 };

    /// <summary>Clears a copied password after <see cref="PassLocks.ClipboardSeconds"/> (PW-5.4).</summary>
    private readonly System.Windows.Forms.Timer _clipboardTimer = new() { Interval = PassLocks.ClipboardSeconds * 1000 };

    /// <summary>The clipboard's sequence number right after axPass put a password there; null when none is waiting to be cleared.</summary>
    private uint? _clipboardSequence;

    /// <summary>The entries' fields read so far, by path; emptied when the window locks.</summary>
    private readonly Dictionary<string, ItemDocument> _entries = new(StringComparer.Ordinal);

    private readonly HashSet<string> _reading = new(StringComparer.Ordinal);

    /// <summary>The database open, and its master password while unlocked (PW-D2): null when locked.</summary>
    private string? _database;

    private string? _password;
    private PassTree? _tree;

    /// <summary>The group shown: empty for the top.</summary>
    private string _group = string.Empty;

    /// <summary>Set while a command of the tool runs: a second waits for it to end.</summary>
    private bool _busy;

    /// <summary>
    /// How many commands of the tool were asked for, run or not (the first line of <c>Ran</c> and of <c>ReadEntry</c>,
    /// the two ways a command starts): <c>PassWindowTests</c> holds by it that a refusal asked for none, also where
    /// KeePassXC is not installed. Nothing else reads it.
    /// </summary>
    private int _toolAsked;

    /// <summary>Whether this unlock's backup is made (PW-4.5): the first change after unlocking copies the file first.</summary>
    private bool _backedUp;

    /// <summary>
    /// Counts the unlocks asked for and made, the locks (Windows' own too, whatever the window's state) and the
    /// databases opened: what the tool answers is taken only while this is what it was when the tool was asked, so
    /// that nothing of a database reaches the window, a field or the clipboard after the lock (PW-4.3). The one
    /// place that compares it is <see cref="Tool"/>, which every wait of this window goes through.
    /// </summary>
    private int _unlock;

    /// <summary>The unlocks asked for, counted, so that a dropped answer knows whether a later one was asked.</summary>
    private int _unlocksAsked;

    /// <summary>The locks, Ctrl+L and Windows' own whatever the window's state, counted, so that a dropped answer says "the window was locked" only when it was.</summary>
    private int _locks;

    /// <summary>
    /// The one way this window waits for work off its thread (KeePassXC's tool, a backup's copy): the answer, or
    /// null when the window was locked, unlocked again, pointed at another database or closed while the work ran,
    /// which is an answer for a state that is gone and is dropped. With the count compared in several places by
    /// hand, and the unlock itself and the new database outside it, the password of one database, answered late,
    /// would open it under the unlock notice of another, and an unlock answered after Windows locked would leave the
    /// database open. With one way to wait there is no place to forget the comparison; <c>PassWindowTests</c> holds
    /// that no wait goes around it.
    /// </summary>
    private async Task<T?> Tool<T>(Func<T> work)
        where T : class
    {
        var unlock = _unlock;
        var result = await Task.Run(work);
        return unlock == _unlock && !IsDisposed ? result : null;
    }

    /// <summary>Whether KeePassXC's tool said, at this unlock or the last refresh, that the database has a Recycle Bin (PW-6.4, <see cref="PassBin.IsOn"/>).</summary>
    private bool _binOn;

    /// <summary>The group a deleted entry was seen to arrive in since the database was unlocked: the Recycle Bin, whatever its name; null until one was seen.</summary>
    private string? _binSeen;

    /// <summary>The group axPass takes for the Recycle Bin (<see cref="PassBin.Known"/>); null while it is not known, and while locked.</summary>
    private string? Bin => _tree is null ? null : PassBin.Known(_tree, _binSeen);

    /// <summary>
    /// How many entries the list as last read has under an entry's path (PW-6.8): more than one where entries of one
    /// name lie in one group, of which KeePassXC's tool reaches only the first. One for a group, and while locked.
    /// </summary>
    private int EntriesNamed(PassNode node) => node.IsGroup || _tree is null ? 1 : _tree.Count(node.Path, isGroup: false);

    /// <summary>
    /// The one refusal of a command that would send the tool a path it cannot tell apart: a group that shares its name
    /// with another in its group, or anything in such a group at any depth (PW-6.9, <see cref="PassTwins.GroupRefused"/>,
    /// the group nearest the top named), and an entry its row shares with another of its name (PW-6.8,
    /// <see cref="PassTwins.Refused"/>); the refused sound and the words, true when refused, and nothing is sent to the tool.
    /// </summary>
    private bool RefusedAsTwins(PassNode node)
    {
        if (TwinsSaid(node) is not { } words)
        {
            return false;
        }

        Refuse(words);
        return true;
    }

    /// <summary>
    /// The words of <see cref="RefusedAsTwins"/> without the refusal, for the item window, which says them itself
    /// (F2's <c>RenameRefused</c>, Space's <c>NothingToSelect</c>); null where the node is no such row.
    /// </summary>
    private string? TwinsSaid(PassNode node)
    {
        if (_tree?.TwinGroupOf(node.Path, node.IsGroup) is { } twin)
        {
            return TwinGroupSaid(twin, PassTwins.GroupRefused);
        }

        var count = EntriesNamed(node);
        return PassTwins.Are(count) ? PassTwins.Refused(node.Name, count, BundleKeys.Text(ItemKeys.Refresh)) : null;
    }

    /// <summary>
    /// <see cref="RefusedAsTwins"/> for a group as the place where a command would make or move something (New entry,
    /// New group, the group chosen for Move to a group): refused where it is, or lies in, a group of two or more of one
    /// name (PW-6.9); never the top, which is empty.
    /// </summary>
    private bool RefusedAsTwinPlace(string group) => group.Length > 0 && RefusedAsTwins(PassTree.NodeOf(group, isGroup: true));

    /// <summary>
    /// The words of <see cref="PassTwins"/> for a group of two or more of one name (PW-6.9), <paramref name="twin"/> its
    /// path in the list as last read: its name, how many share it, the refresh key.
    /// </summary>
    private string TwinGroupSaid(string twin, Func<string, int, string, string> words) =>
        words(PassTree.NodeOf(twin, isGroup: true).Name, _tree?.Count(twin, isGroup: true) ?? 0, BundleKeys.Text(ItemKeys.Refresh));

    public PassForm(string? path, PassSettings settings, string? settingsError)
        : base(AxPassApp.Name, settings, PassSettings.DefaultPath, settingsError)
    {
        _settings = settings;

        // ---- menus and keys: one command list (docs/axKit/app-kit.md AK-2), each key from the tables (PW-7) ----
        // The shared keys (ItemKeys) are ItemForm's commands, registered after these by PlaceControls; the items here
        // for them only show them. A key in a second menu is an item showing it too: its command is the first menu's.
        // Enter on a locked window unlocks it, before Enter opens (ItemForm's, later on the list).
        AddKey(KeyKind.Acts, new Command("Unlock", ItemKeys.Open, UnlockOrOpen) { When = () => _password is null && InNavigator(), Mark = CommandMark.Open });
        var session = new ToolStripMenuItem("&Session");
        Add(session, new Command("&Open database...", AxPassKeys.OpenDatabase, ChooseDatabase) { When = NotRenaming, Mark = CommandMark.Open });
        session.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("&New database...", null, (_, _) => NewDatabase()), CommandMark.Act));
        session.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("&Back up now", null, (_, _) => Do(BackUpNowAsync)), CommandMark.Act));
        session.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("Show backups in ax&File", null, (_, _) => ShowBackups()), CommandMark.Open));
        // F5 and the item read the database again (item-apps.md: "read the folder again"), not only the navigator
        // filled again from the tree already read. It runs KeePassXC's tool with the master password on its input: act,
        // asked first for axKit Tools (mcp.md MC-D7).
        Add(session, new Command("&Refresh", ItemKeys.Refresh, () => Do(RefreshDatabaseAsync)) { When = NotRenaming, Mark = CommandMark.Act });
        session.DropDownItems.Add(new ToolStripSeparator());
        session.DropDownItems.Add(CreateExitItem());

        // Actions: what acts on the database as a whole, the same wherever the focus is (AX-9.1); Context holds what
        // acts on the group, the entry or the field the focus is on (AX-9.11, B-19).
        var actions = new ToolStripMenuItem("");
        // A change of the database asks first for axKit Tools, the entry named and never a secret shown: act, here
        // and for Rename and Change.
        actions.DropDownItems.Add(CommandPalette.TakingText(Item("New &entry...", NewItem, ItemKeys.New, CommandMark.Act), TextTaken.Name));
        actions.DropDownItems.Add(CommandPalette.TakingText(Item("New &group...", NewList, ItemKeys.NewList, CommandMark.Act), TextTaken.Name));
        actions.DropDownItems.Add(new ToolStripSeparator());
        // Undo starts the tool and changes the database (the undo of a new entry deletes it for good): act, so that a
        // run through axKit Tools asks first. It undoes the newest change, wherever it was: the question names no row, and
        // says the step's own words, which the Yes compares.
        actions.DropDownItems.Add(CommandPalette.Carrying(CommandPalette.ActsOnNoSelection(Item("&Undo", Undo, ItemKeys.Undo, CommandMark.Act)), () => AxKit.Core.Mcp.McpRun.TakesBack(_undo.Count == 0 ? null : _undo[^1].Said)));
        // The bundle's selection (AX-8.16, PW-6.4a): Space selects an entry, and Delete then moves the selected to the Recycle Bin.
        actions.DropDownItems.Add(Item("Select &all entries", SelectAllRows, SelectionKeys.SelectAll, CommandMark.Change));
        actions.DropDownItems.Add(Item("&Deselect all", SelectNoRows, SelectionKeys.SelectNone, CommandMark.Change));
        actions.DropDownItems.Add(new ToolStripSeparator());
        Add(actions, new Command("&Lock", AxPassKeys.Lock, Lock) { When = NotRenaming, Mark = CommandMark.Change });

        // Context acts on what the keys act on (AX-8.16, PW-6.4a): while entries are selected, an item for the one row
        // you are on alone (ForOneRow) is there and unavailable; To the Recycle Bin acts on the selected entries.
        _groupMenu.DropDownItems.Add(CommandPalette.ForOneRow(Item("&Open", OpenSelected, ItemKeys.Open, CommandMark.Open)));
        _groupMenu.DropDownItems.Add(Item("To the &Recycle Bin", () => WithRow(DeleteRow), ItemKeys.Delete, CommandMark.Act));

        _entryMenu.DropDownItems.Add(CommandPalette.ForOneRow(Item("&Open its fields", OpenSelected, ItemKeys.Open, CommandMark.Open)));
        // Never for axKit Tools, whatever the door (MC-4.1): a copy of a protected field puts it where any program
        // reads it.
        CommandPalette.ForOneRow(CommandPalette.NeverForAxKitTools(Add(_entryMenu, new Command("Copy &user name", AxPassKeys.CopyUserName, CopyUserName) { When = NotRenaming, Mark = CommandMark.Act }), WithheldReason.Secret));
        CommandPalette.ForOneRow(CommandPalette.NeverForAxKitTools(Add(_entryMenu, new Command("Copy &password", AxPassKeys.CopyPassword, CopyPassword) { When = NotRenaming, Mark = CommandMark.Act }), WithheldReason.Secret));
        // Ctrl+Enter, the bundle's main action (AX-8.10), is a second key of Copy password, on an entry of an unlocked
        // database (the maintainer, 2026-11-26); anywhere else it plays the edge sound.
        // The condition only looks: it is asked whenever the keys are listed, for F1, the palette and the key test,
        // so it never asks SelectedEntry, which says "Select an entry first" aloud.
        AddKey(KeyKind.Acts, new Command("Copy password", BundleKeys.MainAction, CopyPassword) { When = () => NotRenaming() && _password is not null && SelectedRow() is { Tag: PassNode { IsGroup: false } }, Mark = CommandMark.Act });
        // Security rule SR-108: A command whose question could not show what it would send is never offered to axKit Tools.
        // Never for axKit Tools: the entry's address goes to the browser, and the question names the entry, not the
        // address.
        CommandPalette.ForOneRow(CommandPalette.NeverForAxKitTools(Add(_entryMenu, new Command("Open U&RL", AxPassKeys.OpenUrl, OpenEntryUrl) { When = NotRenaming, Mark = CommandMark.Act }), WithheldReason.NotShownWhole));
        _entryMenu.DropDownItems.Add(CommandPalette.ForOneRow(Item("Read in &full", ReadAll, ItemKeys.ReadAll, CommandMark.Read)));
        _entryMenu.DropDownItems.Add(CommandPalette.ForOneRow(Item("Rena&me", RenameSelected, ItemKeys.Rename, CommandMark.Act)));
        // A move starts the tool and changes the database: act, as Undo.
        CommandPalette.ForOneRow(Add(_entryMenu, new Command("Move to a gr&oup...", AxPassKeys.MoveEntry, MoveEntry) { When = InNavigator, Mark = CommandMark.Act }));
        _entryMenu.DropDownItems.Add(Item("To the Recycle &Bin", () => WithRow(DeleteRow), ItemKeys.Delete, CommandMark.Act));
        _entryMenu.DropDownItems.Add(new ToolStripSeparator());
        _entryMenu.DropDownItems.Add(Item("&Select or deselect", SelectRow, SelectionKeys.Select, CommandMark.Change));
        _entryMenu.DropDownItems.Add(Item("Select to &here", SelectToHere, SelectionKeys.SelectTo, CommandMark.Change));

        // Its notice's field takes the field's new value (a password's notice hides it, which axKit Tools never fill).
        _fieldMenu.DropDownItems.Add(CommandPalette.TakingText(Item("&Change...", ChangeField, ItemKeys.Open, CommandMark.Act), TextTaken.Free));
        _fieldMenu.DropDownItems.Add(Item("&Read in full", ReadAll, ItemKeys.ReadAll, CommandMark.Read));
        _fieldMenu.DropDownItems.Add(CommandPalette.NeverForAxKitTools(Item("Copy &user name", CopyUserName, AxPassKeys.CopyUserName, CommandMark.Act), WithheldReason.Secret));
        _fieldMenu.DropDownItems.Add(CommandPalette.NeverForAxKitTools(Item("Copy &password", CopyPassword, AxPassKeys.CopyPassword, CommandMark.Act), WithheldReason.Secret));

        var lockAfter = new ToolStripMenuItem("&Lock after");
        ChoiceItems<int> lockChoices = null!;
        lockChoices = new ChoiceItems<int>(lockAfter, new[] { 5, 10, 30, 60, 0 }.Select(minutes => (minutes, minutes == 0 ? "&Never" : $"&{minutes} minutes")), settings.LockMinutes, minutes =>
        {
            ChangeSettings<PassSettings>(settings => settings.LockMinutes = minutes);
            lockChoices.Check(minutes);
            Announce(minutes == 0 ? $"axPass locks only on {BundleKeys.Text(AxPassKeys.Lock)}" : $"axPass locks after {minutes} minutes without a key", true);
        });

        var options = new ToolStripMenuItem("&Options");
        options.DropDownItems.Add(lockAfter);
        options.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("&KeePassXC's tool...", null, (_, _) => ChooseCli()), CommandMark.Act));
        options.DropDownItems.Add(CreateTextMenu());
        options.DropDownItems.Add(CreateGeneralMenu());
        options.DropDownItems.Add(CreateDeveloperMenu());

        var help = CreateHelpMenu(HelpText.UserGuide, "KeePass &resources",
            [("KeePass&XC", "https://keepassxc.org/"), ("The KDBX &format", "https://keepass.info/help/kb/kdbx.html")]);

        PlaceMenuBar(_menu, session, actions, new ToolStripMenuItem(), CreateContextMenu(_groupMenu, _entryMenu, _fieldMenu), options, help);
        PlaceControls(_menu);

        _lockTimer.Tick += (_, _) => LockWhenIdle();
        _clipboardTimer.Tick += (_, _) => ClearCopiedPassword();
        // Bundle AX-9.5a: a database of the command line that is not on a drive of this computer is taken as
        // given, and KeePassXC's tool, off this thread, says so when it is not there; the remembered one is looked at
        // only on a drive of this computer.
        string? notOpened = null;
        _database = path is not null && LocalPaths.ExistsQuickly(path, File.Exists) ? Path.GetFullPath(path)
            : LocalPaths.AtStart(_settings.LastDatabase, File.Exists, out notOpened, "Open database");
        SayAtStart(notOpened);
        Fill(select: null);
    }

    // ---- what the window base asks for ----

    protected override string Shortcuts => HelpText.Shortcuts;


    // Never the password, nor anything of the database but whether one is open.
    protected override IEnumerable<string> DiagnosticsLines => [$"A database open: {_database is not null}, unlocked: {_password is not null}, the tool found: {ToolPath() is not null}"];

    /// <summary>The title of the notice that KeePassXC's tool is missing, and its words in the recent actions.</summary>
    private const string NotInstalledTitle = "KeePassXC is not installed";

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _lockTimer.Start();
        // Security rule SR-89: axPass locks its database when Windows locks.
        // PW-4.3: locked when Windows locks, the user switches or disconnects, and on sleep.
        Microsoft.Win32.SystemEvents.SessionSwitch += OnSessionSwitch;
        Microsoft.Win32.SystemEvents.PowerModeChanged += OnPowerModeChanged;
        if (ToolPath() is null)
        {
            ShowNotice(new Notice(NotInstalledTitle, "axPass reads and writes KeePass databases through KeePassXC's command-line tool, which comes with KeePassXC.\r\n\r\nInstall it now installs KeePassXC (Windows asks whether the installer may make changes: choose Yes); axPass then asks for the master password. Or install it by hand from keepassxc.org. If KeePassXC is installed somewhere else, Options, KeePassXC's tool tells axPass where.",
            [
                new OverlayChoice("&Install KeePassXC now", () => InstallProgram(ProgramInstall.KeePassXC, () => ToolPath() is not null, () =>
                {
                    if (_database is not null)
                    {
                        ShowUnlock(null);
                    }
                })),
                new OverlayChoice("&Open keepassxc.org", () => OpenUrl(ProgramInstall.KeePassXC.Page), StaysOpen: true),
                OverlayChoice.Close,
            ]).ByItself() with { Recorded = NotInstalledTitle });
        }
        else if (_database is not null)
        {
            ShowUnlock(null);
        }
    }

    /// <summary>The database, for Recently closed (AX-9.4): its path only.</summary>
    protected override string? PathInHand => _database;

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _unlock++;
        _password = null;
        _lockTimer.Stop();
        ClearCopiedPassword();
        Microsoft.Win32.SystemEvents.SessionSwitch -= OnSessionSwitch;
        Microsoft.Win32.SystemEvents.PowerModeChanged -= OnPowerModeChanged;
        base.OnFormClosing(e);
    }

    private void OnSessionSwitch(object? sender, Microsoft.Win32.SessionSwitchEventArgs e)
    {
        // Which switches lock is PassLocks' (security rule SR-89).
        if (PassLocks.OfSessionSwitch(e.Reason.ToString()) is { } reason)
        {
            LockFromWindows(reason);
        }
    }

    private void OnPowerModeChanged(object? sender, Microsoft.Win32.PowerModeChangedEventArgs e)
    {
        if (PassLocks.OfPowerMode(e.Mode.ToString()) is { } reason)
        {
            LockFromWindows(reason);
        }
    }

    /// <summary>Windows' events come on a thread of their own: the lock runs on the window's.</summary>
    private void LockFromWindows(string reason)
    {
        if (IsDisposed || !IsHandleCreated)
        {
            return;
        }

        BeginInvoke(() =>
        {
            // The door to axKit Tools closes whatever the window's state, locked already included (PW-4.6), so that
            // after the next unlock no program reads without the user opening it again.
            CloseSensitiveDoorFor(reason);
            // Counted whatever the window's state: an unlock the tool is still answering must not open the
            // database after Windows locked (while it ran there was no password yet, and nothing was done).
            _unlock++;
            _locks++;
            if (_password is not null)
            {
                Log.Info($"Locked: {reason}");
                Lock();
            }
        });
    }

    /// <summary>Enter in the navigator of a locked window: the unlock notice, or the database chosen when none is open.</summary>
    private void UnlockOrOpen()
    {
        if (_database is null)
        {
            ChooseDatabase();
        }
        else
        {
            ShowUnlock(null);
        }
    }

    /// <summary>The selection's menus act only while the database is unlocked.</summary>
    protected override bool SelectionMenusAvailable => _password is not null;

    protected override string NothingWhileUnavailable => "Locked: Enter unlocks the database";

    // ---- the levels ----

    protected override (IReadOnlyList<ItemRow> Rows, string Name, Opened? Title, string Place) ReadLevel()
    {
        if (_database is null)
        {
            return ([], $"No database open: {BundleKeys.Text(AxPassKeys.OpenDatabase)} opens one, Session, New database makes one", null, string.Empty);
        }

        var name = PassTree.DatabaseName(_database);
        if (_password is null || _tree is null)
        {
            return ([], $"{name}, locked: Enter unlocks", new Opened(name, _database), _database);
        }

        if (!_tree.HasGroup(_group))
        {
            _group = string.Empty;
        }
        else if (_tree.TwinGroupOf(_group, isGroup: true) is { } twin)
        {
            // PW-6.9: the group shown came to share its name with another (or lies in one that did; F5 after a change in
            // KeePassXC): nothing in it is shown, so the level is the one the row of the two is in.
            _group = PassTree.NodeOf(twin, isGroup: true).Group;
        }

        var rows = new List<ItemRow>();
        foreach (var node in _tree.Level(_group, Bin))
        {
            if (node.IsGroup && _tree.Count(node.Path, isGroup: true) is var groups && PassTwins.Are(groups))
            {
                // PW-6.9: two or more groups of one name, which the tool cannot tell apart: said with the row, not
                // entered, and no count of what they hold.
                rows.Add(new ItemRow(true, GroupKey(node.Path), node.Name, PassTwins.GroupRowText(node.Name, groups), node));
            }
            else if (node.IsGroup)
            {
                rows.Add(new ItemRow(true, GroupKey(node.Path), node.Name, $"{node.Name}, group, {Count(_tree.CountIn(node.Path), "item")}", node));
            }
            else if (PassTwins.Are(_tree.Count(node.Path, isGroup: false)))
            {
                // PW-6.8: two or more entries of one name, of which the tool reaches only the first: said with the row,
                // and nothing of either shown.
                rows.Add(new ItemRow(false, node.Path, node.Name, PassTwins.RowText(node.Name, _tree.Count(node.Path, isGroup: false)), node));
            }
            else
            {
                var user = _entries.TryGetValue(node.Path, out var fields) && EntryFields.ValueOf(fields, EntryFields.UserName) is { Length: > 0 } u ? ", " + u : string.Empty;
                rows.Add(new ItemRow(false, node.Path, node.Name, node.Name + user, node));
            }
        }

        var level = _group.Length == 0 ? name : _group[(_group.LastIndexOf('/') + 1)..];
        // The listing's lines, as the group's row counts them (PW-6.8, PW-6.9): two entries, or two groups, of one name count two.
        var count = rows.Count == 0 ? $"empty: {BundleKeys.Text(ItemKeys.New)} adds an entry" : Count(_tree.CountIn(_group), "item");
        return (rows, $"{level}, {count}", new Opened(_group.Length == 0 ? name : $"{_group.Replace("/", ", ")}, {name}", _database), _database);
    }

    /// <summary>A group's key: its path with the slash the tool gives a group, so that a group and an entry of one name differ.</summary>
    private static string GroupKey(string path) => path + "/";

    protected override void EnterList(ItemRow row) => _group = ((PassNode)row.Tag!).Path;

    /// <summary>
    /// Enter and Right on a row of two or more groups of one name (PW-6.9): not opened, since KeePassXC's tool cannot
    /// tell them apart; the words refused by the item window in place of the move, its refused sound before them.
    /// </summary>
    protected override string? EntryRefused(ItemRow row)
    {
        if (row.Tag is PassNode { IsGroup: true } group && _tree?.TwinGroupOf(group.Path, isGroup: true) is { } twin)
        {
            return TwinGroupSaid(twin, PassTwins.NotOpened);
        }

        return null;
    }

    protected override string? LeaveList()
    {
        if (_group.Length == 0)
        {
            return null;
        }

        var select = GroupKey(_group);
        var slash = _group.LastIndexOf('/');
        _group = slash < 0 ? string.Empty : _group[..slash];
        return select;
    }

    // ---- the detail pane ----

    protected override ItemDetail DetailOf(ItemRow? row)
    {
        switch (row)
        {
            case null:
                return new ItemDetail("Details", null, null, [new ItemDetailLine(Navigator.AccessibleName ?? string.Empty)]);
            case { Tag: PassNode inTwins } when _tree?.TwinGroupOf(inTwins.Path, inTwins.IsGroup) is { } twin:
                // PW-6.9: the row of two groups of one name, and a row in such a group (shown until the next Fill after a
                // listing that made it so, an Undo's): one line, with no count of what the groups hold, no name of
                // anything in them, and no read, which would send the tool a path it cannot tell apart.
                return new ItemDetail("Details of " + inTwins.Name, row.Key, null, [new ItemDetailLine(TwinGroupSaid(twin, PassTwins.GroupDetail))]);
            case { IsList: true, Tag: PassNode group }:
                return new ItemDetail("Details of " + group.Name, row.Key, null,
                [
                    new ItemDetailLine($"A group of {Count(_tree?.CountIn(group.Path) ?? 0, "item")}"),
                    new ItemDetailLine(PassBin.Holds(Bin, group.Path) ? "In the Recycle Bin: Delete removes for good" : "A group is renamed in KeePassXC's own window"),
                ]);
            case { Tag: PassNode entry } when EntriesNamed(entry) is var twins && PassTwins.Are(twins):
                // PW-6.8: no field of either entry, not even one read before the second appeared, and no read of the first.
                return new ItemDetail("Details of " + entry.Name, entry.Path, null, [new ItemDetailLine(PassTwins.Detail(entry.Name, twins, BundleKeys.Text(ItemKeys.Refresh)))]);
            case { Tag: PassNode entry }:
                if (_entries.TryGetValue(entry.Path, out var fields))
                {
                    return new ItemDetail("Fields of " + entry.Name, entry.Path, fields, [], entry.Path);
                }

                ReadEntry(entry.Path);
                return new ItemDetail("Fields of " + entry.Name, entry.Path, null, [new ItemDetailLine("Reading the entry")]);
            default:
                return new ItemDetail("Details", null, null, []);
        }
    }

    /// <summary>An entry's fields read off the UI thread (PW-5.3) and the detail pane filled again when it is still the one selected.</summary>
    private async void ReadEntry(string path)
    {
        _toolAsked++;
        // PW-6.9: never a path in a group of two or more of one name, which the tool cannot tell apart.
        if (_tree?.TwinGroupOf(path, isGroup: false) is not null)
        {
            return;
        }

        if (_password is not { } password || _database is not { } database || ToolPath() is not { } cli || !_reading.Add(path))
        {
            return;
        }

        try
        {
            if (await Tool(() => KeePassCli.Run(cli, KeePassCli.On(KeePassCliTexts.Show, database, null, path), [password])) is not { } result)
            {
                return;
            }

            if (result.Succeeded)
            {
                // PW-6.8: never kept for a path a listing taken in meanwhile shows as two entries' (the tool gave the first).
                // PW-6.9: nor for a path in a group a listing taken in meanwhile shows as two groups' (either group's entry).
                if (PassTwins.Are(_tree?.Count(path, isGroup: false) ?? 0) || _tree?.TwinGroupOf(path, isGroup: false) is not null)
                {
                    return;
                }

                _entries[path] = EntryFields.Parse(result.Output);
                if (SelectedKey() == path)
                {
                    var index = Navigator.SelectedIndex;
                    Fill(path);
                    if (Navigator.SelectedIndex != index && index >= 0 && index < Navigator.Items.Count)
                    {
                        Navigator.SelectedIndex = index;
                    }
                }
            }
            else
            {
                // Fixed words and the code alone: the tool's own words name the entry by its path (PW-4.6).
                Log.Error($"An entry could not be read: KeePassXC's tool ended with code {result.ExitCode}");
            }
        }
        catch (Exception ex) when (ex is IOException or System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            Log.Error("An entry could not be read", ex);
        }
        finally
        {
            _reading.Remove(path);
        }
    }

    // ---- the password, the locks ----

    /// <summary>The tool's path; null when KeePassXC is not installed.</summary>
    private string? ToolPath() => KeePassCli.Find(_settings.CliPath);

    /// <summary>PW-4.2: the master password in a hidden field; <paramref name="refused"/> says the last one did not open it.</summary>
    private void ShowUnlock(string? refused)
    {
        if (_database is not { } database)
        {
            return;
        }

        // Bundle AX-11.5: before the first master password goes to KeePassXC's tool.
        if (!HasConsent(ConsentTarget.KeePassXC, () => ShowUnlock(refused), () => Refuse("Not connected to KeePassXC. Enter unlocks")))
        {
            return;
        }

        var name = PassTree.DatabaseName(database);
        ShowNotice(new Notice("Unlock " + name, (refused is null ? string.Empty : refused + "\r\n\r\n") + database + ".",
        [
            new OverlayChoice("&Unlock", () =>
            {
                var typed = Overlay.InputText;
                Overlay.SetInputText(string.Empty);
                Do(() => UnlockAsync(database, typed));
            }, IsDefault: true),
            new OverlayChoice("&Cancel", IsCancel: true),
        ])
        {
            // Every notice here gives its fixed words to the recent actions (PW-4.6): its title names the database.
            Recorded = "Unlock a database",
            // The field says what to do, since every password field reads the same otherwise (PW-6.7).
            Input = new OverlayInput("Master password of " + name + ":", "Type the master password to unlock " + name, string.Empty, "Type the master password", Hidden: true),
        });
    }

    /// <summary>
    /// PW-4.2: the database unlocked with the password typed. The unlock is counted as it is asked for, so that an
    /// earlier one still being answered (of this database or another) is dropped, and each of the tool's two
    /// answers is taken only while nothing else happened meanwhile (<see cref="Tool"/>): another database
    /// chosen, a lock, Windows locking.
    /// </summary>
    private async Task UnlockAsync(string database, string password)
    {
        if (ToolPath() is not { } cli)
        {
            return;
        }

        _unlock++;
        var asked = ++_unlocksAsked;
        var locks = _locks;
        Announce("Unlocking " + PassTree.DatabaseName(database), true);
        if (await Tool(() => KeePassCli.Run(cli, KeePassCli.On(KeePassCliTexts.List, database, KeePassCliTexts.ListOptions), [password])) is not { } result)
        {
            NotUnlocked(database, asked, locks);
            return;
        }

        if (!result.Succeeded)
        {
            ShowUnlock(result.SaidNothing ? $"The password does not open {PassTree.DatabaseName(database)}." : result.Why);
            return;
        }

        // PW-6.4: whether the database has a Recycle Bin, in the tool's own words; a tool that does not say so in the
        // words known leaves it not known, and a delete then asks first.
        if (await Tool(() => KeePassCli.Run(cli, KeePassCli.On(KeePassCliTexts.Info, database), [password])) is not { } info)
        {
            NotUnlocked(database, asked, locks);
            return;
        }

        _unlock++;
        // Nothing of the database open before, or of this one before its lock, is carried in: a new database made
        // from an unlocked window would otherwise keep the other one's undo steps.
        var doorClosed = ForgetDatabase(DatabaseUnlocked);
        _database = database;
        _password = password;
        _binOn = info.Succeeded && PassBin.IsOn(info.Output);
        TakeTree(PassTree.Parse(result.Output));
        KeepRecent<PassSettings>(settings => settings.LastDatabase = database);
        Fill(select: null);
        Navigator.Select();
        // PW-4.6: a door the user had opened closed with the unlock, said once after the level, in its one announcement.
        AnnounceLevel(doorClosed ? ToolsClosed : null);
    }

    /// <summary>
    /// An unlock whose answer was dropped (<see cref="Tool"/>): when the window was really locked since it was asked
    /// (<paramref name="locks"/>, Windows' lock or Ctrl+L), no later unlock was asked (<paramref name="asked"/>),
    /// and this database is still the window's and locked with no notice showing, the unlock notice comes back and
    /// says so, for the user to find on return. Otherwise a second Unlock while the tool was slow would drop the
    /// first answer and say "the window was locked", though it was not, and the notice would stay over the database
    /// the second one opened.
    /// </summary>
    private void NotUnlocked(string database, int asked, int locks)
    {
        if (!IsDisposed && PassLocks.DroppedByLock(asked, _unlocksAsked, locks, _locks) && _password is null && _database == database && !NoticeOpen)
        {
            ShowUnlock("Not unlocked: the window was locked while KeePassXC's tool was answering. Type the master password again.");
        }
    }

    /// <summary>
    /// Ctrl+L, the idle lock and Windows' own (PW-4.3): the password and everything read dropped, the unlock notice
    /// shown; and the door to axKit Tools closed as the window's hiding closes it (PW-4.6), the title with it, so that
    /// after the next unlock no program reads without the user opening it again.
    /// </summary>
    private void Lock()
    {
        // Security rule SR-4: A sensitive window's open door closes when Windows locks.
        CloseSensitiveDoorFor(DatabaseLocked);
        _locks++;
        if (_password is null)
        {
            // Locked already; an unlock still being answered is dropped, since Lock was asked for after it.
            _unlock++;
            if (_database is not null)
            {
                ShowUnlock(null);
            }

            return;
        }

        _unlock++;
        ForgetDatabase(DatabaseLocked);
        Fill(select: null);
        Announce("Locked", true);
        ShowUnlock(null);
    }

    /// <summary>The cause of the door's close at a lock, in the log's line "The door to axKit Tools closed: ...".</summary>
    private const string DatabaseLocked = "the database locked";

    /// <summary>The cause of the door's close when another database is opened or made, in the log's line.</summary>
    private const string OtherDatabase = "another database opened";

    /// <summary>The cause of the door's close when an unlock is made, in the log's line.</summary>
    private const string DatabaseUnlocked = "a database unlocked";

    /// <summary>PW-4.6: what an unlock or another database says once when it closed a door to axKit Tools the user had opened; nothing when none was open.</summary>
    private const string ToolsClosed = "axKit Tools closed";

    /// <summary>
    /// PW-4.6: <see cref="ToolsClosed"/> said once after the notice that another database opens (its unlock, a new
    /// one's master password), queued after what NVDA reads of the notice's field and never over it, as a form's words
    /// are; said all the same when no notice is open by then.
    /// </summary>
    private void SayToolsClosedAfterNotice()
    {
        BeginInvoke(() =>
        {
            if (!IsDisposed)
            {
                Announce(ToolsClosed, false);
            }
        });
    }

    /// <summary>
    /// Everything the window holds of the database open forgotten: the state of <see cref="ForgetDatabaseState"/>,
    /// the selection and a copied password. Called by <see cref="Lock"/>, by <c>OpenDatabase</c> and by an unlock
    /// that is made, so that nothing of one database, or of one unlock, reaches the next; with each of the three
    /// resetting its own list by hand, the unlock of a new database made from an unlocked window would keep the
    /// other database's undo steps. The door to axKit Tools closes here too (PW-4.6), each caller naming its own
    /// <paramref name="cause"/> for the log, so that a program the user let in for one database never reads the next
    /// one, nor this one after an unlock, before the user opens the door again; the locks close it first themselves.
    /// True when a door was open and closed here, for the caller to say so once (<see cref="ToolsClosed"/>).
    /// </summary>
    private bool ForgetDatabase(string cause)
    {
        // Security rule SR-4: A sensitive window's open door closes when Windows locks.
        var doorClosed = CloseSensitiveDoorFor(cause);
        ForgetDatabaseState();
        Selection.Clear();
        ClearCopiedPassword();
        return doorClosed;
    }

    /// <summary>
    /// The fields that belong to a database, each set back to what it is with none open: the password, the tree,
    /// the group shown, the backup of this unlock, the Recycle Bin known and seen, the entries read and being
    /// read, the undo steps. <c>PassWindowTests</c> holds the list of these fields against the class, so that a
    /// new field is placed here or among the window's own.
    /// </summary>
    private void ForgetDatabaseState()
    {
        _password = null;
        _tree = null;
        _group = string.Empty;
        _backedUp = false;
        _binOn = false;
        _binSeen = null;
        _entries.Clear();
        _reading.Clear();
        _undo.Clear();
    }

    /// <summary>PW-4.3: locked after the minutes without a key or a mouse move anywhere in Windows.</summary>
    private void LockWhenIdle()
    {
        if (_password is null || _settings.LockMinutes == 0)
        {
            return;
        }

        // Security rule SR-90: axPass locks its database after the idle minutes the user chose in Options (Lock after).
        if (PassLocks.IdleOver(User32.IdleMilliseconds(), _settings.LockMinutes))
        {
            Log.Info("Locked after the idle minutes");
            Lock();
        }
    }

    /// <summary>The whole list read again from the database (F5, and after a change), the selection on <paramref name="select"/>.</summary>
    private async Task ReloadAsync() => await ReloadAsync(SelectedKey());

    /// <summary>F5 and Session, Refresh: the database read again, the selection kept, and said.</summary>
    private async Task RefreshDatabaseAsync()
    {
        var before = _tree;
        // Whether the database has a Recycle Bin is asked again too (PW-6.4): KeePassXC's own window may have changed it.
        // A tool that does not answer that leaves it not known to be on, as at the unlock, and the list is read
        // all the same, as the unlock goes on.
        if (await Ran(KeePassCliTexts.Info, null) is not { } info)
        {
            return;
        }

        _binOn = info.Succeeded && PassBin.IsOn(info.Output);
        if (!_binOn)
        {
            // A bin seen before counts no more once the tool does not say the bin is on.
            _binSeen = null;
        }

        await ReloadAsync();
        if (!ReferenceEquals(before, _tree))
        {
            Announce("Refreshed: " + Navigator.AccessibleName, true);
        }
    }

    private async Task ReloadAsync(string? select)
    {
        if (await Cli(KeePassCliTexts.List, KeePassCliTexts.ListOptions) is { } result)
        {
            TakeTree(PassTree.Parse(result.Output));
            Fill(select);
        }
    }

    /// <summary>
    /// The one way the window takes in a listing of the database (every <c>ls</c>, F5's and the unlock's included;
    /// PW-6.8): the tree, and the entries' fields kept from earlier reads dropped for every path the new listing holds
    /// more than once, and for every path the listing before it held more than once. Fields kept under such a path may
    /// be either entry's: read before a second of the name arrived, and still there once one of the two was renamed
    /// in KeePassXC and F5 pressed, they would show, and Ctrl+B and Ctrl+U would act on, the other entry's under the
    /// row of the one left. The entry is read again when it is selected. So too (PW-6.9) the fields of every path in a
    /// group that either listing shows as two or more groups of one name, at any depth: read from one group's entry,
    /// they would show under the other's once one of the groups is renamed.
    /// </summary>
    private void TakeTree(PassTree tree)
    {
        var before = _tree;
        foreach (var path in _entries.Keys.Where(path => PassTwins.Are(tree.Count(path, isGroup: false)) || PassTwins.Are(before?.Count(path, isGroup: false) ?? 0)
            || tree.TwinGroupOf(path, isGroup: false) is not null || before?.TwinGroupOf(path, isGroup: false) is not null).ToList())
        {
            _entries.Remove(path);
        }

        _tree = tree;
    }

    /// <summary>
    /// One command of the tool on the open database, off the UI thread, with the master password first on its input
    /// and <paramref name="input"/> after it; null after saying why it did not run or failed.
    /// </summary>
    private async Task<CliResult?> Cli(string command, IEnumerable<string>? options, string[]? rest = null, string[]? input = null)
    {
        if (await Ran(command, options, rest, input) is not { } result)
        {
            return null;
        }

        if (!result.Succeeded)
        {
            Announce(result.Why, true);
            return null;
        }

        return result;
    }

    /// <summary>
    /// <see cref="Cli"/> without the last step: the tool's answer whether it succeeded or not, for the one caller
    /// that goes on after a failure (F5's question about the Recycle Bin); null after saying why it did not run,
    /// and, in silence, for an answer that came back after a lock.
    /// </summary>
    private async Task<CliResult?> Ran(string command, IEnumerable<string>? options, string[]? rest = null, string[]? input = null)
    {
        _toolAsked++;
        if (_password is not { } password || _database is not { } database)
        {
            Announce("Locked: Enter unlocks", true);
            return null;
        }

        if (ToolPath() is not { } cli)
        {
            Announce("KeePassXC's tool is not there any more", true);
            return null;
        }

        if (_busy)
        {
            Announce("Still working on the last command", true);
            return null;
        }

        _busy = true;
        try
        {
            if (Backups.Changes(command) && !_backedUp)
            {
                // PW-4.5: the file as it was, copied before the first change after unlocking; no change without it.
                try
                {
                    // Locked while the copy was made: the change does not run after the lock.
                    if (await Tool(() => Backups.Make(database, DateTime.Now)) is null)
                    {
                        return null;
                    }

                    _backedUp = true;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    Announce("No backup could be made, so nothing changed: " + ex.Message, true);
                    return null;
                }
            }

            // PW-4.3: an answer that comes after the window locked, or after another database was opened or this one
            // unlocked again, is dropped (Tool), for every command: otherwise a password asked for just before the
            // lock would be put on the clipboard after it, where the lock's own clearing had already passed.
            return await Tool(() => KeePassCli.Run(cli, KeePassCli.On(command, database, options, rest ?? []), [password, .. input ?? []]));
        }
        finally
        {
            _busy = false;
        }
    }

    /// <summary>Session, Back up now (PW-4.5): a copy of the database in its backup folder at once.</summary>
    private async Task BackUpNowAsync()
    {
        if (_database is not { } database)
        {
            Refuse("No database open");
            return;
        }

        try
        {
            // The copy is made either way; its name is said only while the window is as it was when it was asked for.
            if (await Tool(() => Backups.Make(database, DateTime.Now)) is { } copy)
            {
                Announce($"Backed up: {Path.GetFileName(copy)}, in {Path.GetFileName(Backups.FolderFor(database))}", true);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Fail("The backup could not be made: " + ex.Message);
        }
    }

    /// <summary>Session, Show backups in axFile: the backup folder, where a backup opens like any database (Ctrl+O).</summary>
    private void ShowBackups()
    {
        if (_database is not { } database)
        {
            Refuse("No database open");
        }
        else if (!Directory.Exists(Backups.FolderFor(database)))
        {
            Announce("No backups yet: the first change after unlocking makes one, or Session, Back up now", true);
        }
        else
        {
            WindowMenu.Start(Dispatch.AxFile, Backups.FolderFor(database));
        }
    }
}
