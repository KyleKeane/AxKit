using System.ComponentModel;
using System.Diagnostics;
using AxKit.Core;
using AxKit.Forms;
using AxProcess.Core;

namespace AxProcess;

/// <summary>
/// axProcess's window (SPEC.md PR-2): a menu bar, one list and a status bar. The window is a navigator, the bundle's
/// item window (<see cref="ItemForm"/>; docs/axKit/framework.md FW-4.6): the top level, "This computer", holds three
/// lists, Processes, Services and Startup, and Right or Enter goes into one, Left or Backspace back. The window
/// starts inside Processes. It has no second pane: Enter on a row shows its details as a notice with what can be
/// done to it. Every read that can take time runs on a background task (AX-7.5; three short ones stay on the key's
/// thread, the window's note, rule 2) and nothing refreshes by itself (PR-D2). The list, its
/// selection, find, the Context menu and a navigator's keys are the item window's; this class holds the three reads
/// and the commands on their rows.
/// </summary>
public sealed class ProcessForm : ItemForm
{
    /// <summary>The three lists of the top level (PR-2.2); their names are the rows' keys there.</summary>
    private enum View
    {
        Processes,
        Services,
        Startup,
    }

    private static readonly TimeSpan SampleInterval = TimeSpan.FromSeconds(1);

    private readonly ProcessSettings _settings;
    private readonly MenuStrip _menu = new();
    private readonly ToolStripMenuItem _listMenu = new("&List");
    private readonly ToolStripMenuItem _processMenu = new("&Process");
    private readonly ToolStripMenuItem _serviceMenu = new("S&ervice");
    private readonly ToolStripMenuItem _startupMenu = new("S&tartup");

    /// <summary>The level shown: one of the three lists, or null at the top, "This computer".</summary>
    private View? _level = View.Processes;

    /// <summary>Which of the three lists has been read.</summary>
    private readonly bool[] _loaded = new bool[3];

    /// <summary>The row each list was left on, by its key, to come back to (PR-2.2).</summary>
    private readonly string?[] _kept = new string?[3];

    private IReadOnlyList<ProcessRow> _processes = [];
    private IReadOnlyList<ServiceRow> _services = [];
    private IReadOnlyList<StartupEntry> _startup = [];
    private double? _processor;

    private bool _announcedFirstRead;

    public ProcessForm(ProcessSettings settings, string? settingsError)
        : base(AxProcessApp.Name, settings, ProcessSettings.DefaultPath, settingsError)
    {
        _settings = settings;
        SetTitle(new Opened("This computer"));

        // ---- menus and keys (PR-6.1, PR-6.2): one command list (docs/axKit/app-kit.md AK-2), each key from the tables ----
        // The first menu holds what every level has (AX-6: the thing worked on, then Exit); each kind of row has a
        // menu of its own, off the bar, and Context holds the one of the row you are on, so that a process command
        // is never at hand among the services (the user's ask, 2026-10-24; AX-9.11). Enter, Delete, the
        // selection keys, find and the Context menu's keys are the navigator's (the item window's commands,
        // registered after these by PlaceControls); the menu items for them here only show the keys.
        var computer = new ToolStripMenuItem("&Session");
        Add(computer, new Command("&Refresh", AxProcessKeys.Refresh, () => Do(() => RefreshAsync(announce: true))) { Mark = CommandMark.Read });
        computer.DropDownItems.Add(new ToolStripSeparator());
        computer.DropDownItems.Add(CreateExitItem());

        // Actions: what is about the computer as a whole (AX-9.1), and the selection's two that act on every row.
        var actions = new ToolStripMenuItem();
        Add(actions, new Command("&Summary", AxProcessKeys.Summary, SaySummary) { Mark = CommandMark.Read });
        actions.DropDownItems.Add(new ToolStripSeparator());
        actions.DropDownItems.Add(Item("Select &all", SelectAllRows, SelectionKeys.SelectAll, CommandMark.Change));
        actions.DropDownItems.Add(Item("D&eselect all", SelectNoRows, SelectionKeys.SelectNone, CommandMark.Change));

        // Copy line and Show program are in more than one menu: one command each, placed in every menu that has it.
        var copyLine = new Command("&Copy line", AxProcessKeys.CopyLine, CopyLine) { Mark = CommandMark.Act };
        var showProgram = new Command("Show program in ax&File", AxProcessKeys.ShowProgram, ShowProgram) { Mark = CommandMark.Open };

        _listMenu.DropDownItems.Add(Item("&Open", OpenSelected, ItemKeys.Open, CommandMark.Open));
        Add(_listMenu, copyLine);

        // Delete is the navigator's key and, by the kind of row, two things (PR-6.2): End process on a process,
        // Remove on a startup program; with rows selected, all of them, after one question (PR-3.3a, PR-5.6a).
        // Context acts on what the keys act on (AX-8.16): while rows are selected, End process and Remove act on them,
        // and an item for the row you are on alone (ForOneRow) is there and unavailable.
        _processMenu.DropDownItems.Add(CommandPalette.ForOneRow(Item("&Details", OpenSelected, ItemKeys.Open, CommandMark.Act)));
        _processMenu.DropDownItems.Add(Item("&End process...", () => WithRow(DeleteRow), ItemKeys.Delete, CommandMark.Act));
        // Ctrl+Enter, the bundle's main action (AX-8.10), is a second key of End process, on a process in the list,
        // with the question Delete asks (the maintainer, 2026-11-26); on a service, a startup program or a list, the
        // edge sound.
        AddKey(KeyKind.Acts, new Command("End process", BundleKeys.MainAction, () => WithRow(DeleteRow)) { When = () => InNavigator() && SelectedRow()?.Tag is ProcessRow, Mark = CommandMark.Act });
        CommandPalette.ForOneRow(Add(_processMenu, new Command("End process &tree...", Keys.None, () => EndProcess(tree: true)) { Mark = CommandMark.Act }));
        CommandPalette.ForOneRow(Add(_processMenu, showProgram));
        CommandPalette.ForOneRow(Add(_processMenu, copyLine));
        AddSelectionItems(_processMenu);

        _serviceMenu.DropDownItems.Add(Item("&Details", OpenSelected, ItemKeys.Open, CommandMark.Act));
        Add(_serviceMenu, new Command("&Start", Keys.None, () => ControlSelectedService(ServiceAction.Start)) { Mark = CommandMark.Act });
        Add(_serviceMenu, new Command("S&top", Keys.None, () => ControlSelectedService(ServiceAction.Stop)) { Mark = CommandMark.Act });
        Add(_serviceMenu, new Command("&Restart", Keys.None, () => ControlSelectedService(ServiceAction.Restart)) { Mark = CommandMark.Act });
        Add(_serviceMenu, copyLine);

        // Turn off, Turn on and Remove change what starts with Windows (PR-5.4 to PR-5.6): act, so a run through axKit Tools asks first.
        _startupMenu.DropDownItems.Add(CommandPalette.ForOneRow(Item("&Details", OpenSelected, ItemKeys.Open, CommandMark.Act)));
        CommandPalette.ForOneRow(Add(_startupMenu, new Command("Turn &off", Keys.None, () => ChangeSelectedStartup(StartupAction.TurnOff)) { Mark = CommandMark.Act }));
        CommandPalette.ForOneRow(Add(_startupMenu, new Command("Turn o&n", Keys.None, () => ChangeSelectedStartup(StartupAction.TurnOn)) { Mark = CommandMark.Act }));
        _startupMenu.DropDownItems.Add(Item("&Remove...", () => WithRow(DeleteRow), ItemKeys.Delete, CommandMark.Act));
        CommandPalette.ForOneRow(Add(_startupMenu, showProgram));
        CommandPalette.ForOneRow(Add(_startupMenu, copyLine));
        AddSelectionItems(_startupMenu);

        // Navigation: the three lists, each a jump from anywhere, and the way up (AX-9.1).
        var view = new ToolStripMenuItem();
        // On Alt+1, 2 and 3 (bundle AX-8.14; AX-8.18 rule 3).
        Add(view, new Command("&Processes", AxProcessKeys.ViewProcesses, () => Do(() => ShowListAsync(View.Processes))) { Mark = CommandMark.Open });
        Add(view, new Command("&Services", AxProcessKeys.ViewServices, () => Do(() => ShowListAsync(View.Services))) { Mark = CommandMark.Open });
        Add(view, new Command("Start&up", AxProcessKeys.ViewStartup, () => Do(() => ShowListAsync(View.Startup))) { Mark = CommandMark.Open });
        view.DropDownItems.Add(new ToolStripSeparator());
        view.DropDownItems.Add(Item("Up to This &computer", UpLevel, ItemKeys.Up, CommandMark.Open));

        // Options begins with Filter and Sort by, the item window's as in every navigator (PR-3.2: the orders of the
        // processes are this app's).
        var options = new ToolStripMenuItem();
        options.DropDownItems.Add(CreateTextMenu());
        options.DropDownItems.Add(CreateGeneralMenu());
        options.DropDownItems.Add(CreateDeveloperMenu());

        var help = CreateHelpMenu(HelpText.UserGuide, "Windows &resources",
        [
            ("&Task Manager", "https://learn.microsoft.com/en-us/windows/win32/taskman/task-manager"),
            ("&Services", "https://learn.microsoft.com/en-us/windows/win32/services/services"),
        ]);

        // The bundle's menus (AX-9.1), Window, axKit and Help, end the bar in every window.
        PlaceMenuBar(_menu, computer, actions, view, CreateContextMenu(MenuOf, _listMenu, _processMenu, _serviceMenu, _startupMenu), options, help);

        PlaceControls(_menu);
        Fill(select: null);
    }

    /// <summary>The selection's two items of a row's menu; the keys are the item window's commands.</summary>
    private void AddSelectionItems(ToolStripMenuItem menu)
    {
        menu.DropDownItems.Add(new ToolStripSeparator());
        menu.DropDownItems.Add(Item("Se&lect or deselect", SelectRow, SelectionKeys.Select, CommandMark.Change));
        menu.DropDownItems.Add(Item("Select to &here", SelectToHere, SelectionKeys.SelectTo, CommandMark.Change));
    }

    // ---- what the navigator asks for (the item window, docs/axKit/framework.md FW-4.6) ----

    /// <summary>A row has no more to show than its line; its details are a notice, on Enter.</summary>
    protected override SecondPane Pane => SecondPane.None;

    /// <summary>Space selects processes and startup programs (AX-8.16): Delete then ends or removes all the selected.</summary>
    protected override bool HasSelection => true;

    /// <summary>What Delete acts on can be selected: a process, a startup program. A list and a service cannot, since nothing here acts on several of them.</summary>
    protected override bool CanSelectRow(ItemRow row) => row.Tag is ProcessRow or StartupEntry;

    /// <summary>Why a service cannot be selected, which the item window says; none on a list of the top, where the item window says its own "Nothing to select here".</summary>
    protected override string? NothingToSelect(ItemRow? row) =>
        row?.Tag is ServiceRow ? "Services are not selected: nothing here acts on several of them" : null;

    /// <summary>The level by its own name, not by the status bar's second part, which is the memory in use and changes.</summary>
    protected override string LevelIdentity() => _level?.ToString() ?? "This computer";

    /// <summary>
    /// A navigator's keys with no use here: nothing is renamed, undone or made new. F2, Ctrl+Z, Ctrl+N and
    /// Ctrl+Shift+N are no commands of the window; the four methods below are what the item window asks every app
    /// for, and none is reached through a key.
    /// </summary>
    protected override IReadOnlyCollection<Keys> KeysWithoutUse => [ItemKeys.Rename, ItemKeys.Undo, ItemKeys.New, ItemKeys.NewList];

    /// <summary>
    /// The level shown: at the top the three lists, each with its count once it has been read; in a list its rows
    /// as last read. The list is named with its count, "Processes, 214", or "Processes, reading" before its first
    /// read; the title is the computer; the status bar's second part is the memory in use.
    /// </summary>
    protected override (IReadOnlyList<ItemRow> Rows, string Name, Opened? Title, string Place) ReadLevel() =>
        (LevelRows(), LevelName(), new Opened("This computer"), MemoryText());

    private IReadOnlyList<ItemRow> LevelRows() => _level switch
    {
        View.Processes => [.. _processes.Select(row => new ItemRow(IsList: false, row.Id.ToString(), row.Name, row.Label, row))],
        View.Services => [.. _services.Select(row => new ItemRow(IsList: false, row.Name, row.DisplayName, row.Label, row))],
        View.Startup => [.. _startup.Select(entry => new ItemRow(IsList: false, entry.Key, entry.Name, entry.Label, entry))],
        _ => [TopRow(View.Processes), TopRow(View.Services), TopRow(View.Startup)],
    };

    /// <summary>A list as a row of the top level: "Processes, 214" once read, "Processes" before.</summary>
    private ItemRow TopRow(View view) => new(IsList: true, view.ToString(), view.ToString(), _loaded[(int)view] ? ListName(view) : view.ToString());

    private string LevelName() =>
        _level is not { } view ? "This computer, 3 lists"
        : _loaded[(int)view] ? ListName(view)
        : $"{view}, reading";

    private string ListName(View view) => view switch
    {
        View.Processes => ProcessTable.ListName(_processes.Count),
        View.Services => ServiceRow.ListName(_services.Count),
        _ => StartupEntry.ListName(_startup.Count),
    };

    /// <summary>
    /// Right and Enter on a list of the top level: the list is read off the UI thread on its first visit, then
    /// shown and said once (<see cref="ShowListAsync"/>). The item window's own way in fills at once, so it is
    /// turned down with an empty reason, which says nothing: the app does the going in itself.
    /// </summary>
    protected override string? EntryRefused(ItemRow row)
    {
        if (Enum.TryParse<View>(row.Key, out var view))
        {
            Do(() => ShowListAsync(view));
        }

        return string.Empty;
    }

    /// <summary>Left and Backspace in a list: up to This computer, on the list left; at the top nothing, the edge sound.</summary>
    protected override string? LeaveList()
    {
        if (_level is not { } view)
        {
            return null;
        }

        _kept[(int)view] = SelectedKey();
        _level = null;
        return view.ToString();
    }

    /// <summary>Enter on a row of a list, the navigator's Open: its details, with what can be done to it.</summary>
    protected override void OpenItem(ItemRow row) => Do(ActAsync);

    /// <summary>
    /// Delete, the navigator's key, by the kind of row (PR-6.2): a process is ended, a startup program removed,
    /// each after a question; a service is not ended, and a list of the top level is no thing to end. What it acts
    /// on is the item window's answer (<see cref="ItemForm.RowsInHand"/>, bundle AX-8.16): the selected rows
    /// whenever any is selected, one alone too and wherever the row you are on is, all of them after one question;
    /// the row you are on when none is.
    /// </summary>
    protected override void DeleteRow(ItemRow row)
    {
        var rows = RowsInHand();
        switch (rows.Count == 0 ? null : rows[0].Tag)
        {
            case ProcessRow one when rows.Count == 1:
                EndProcess(one, tree: false);
                return;
            case ProcessRow:
                EndProcesses([.. rows.Select(each => each.Tag).OfType<ProcessRow>()]);
                return;
            case StartupEntry one when rows.Count == 1:
                ChangeStartup(one, StartupAction.Remove);
                return;
            case StartupEntry:
                RemoveStartups([.. rows.Select(each => each.Tag).OfType<StartupEntry>()]);
                return;
            // Refusals of the list window: the refused sound, then the words (bundle AX-7.3c).
            case ServiceRow:
                Refuse("A service is not ended: Enter shows it, with Stop where it can be stopped");
                return;
            default:
                Refuse("A list: Right goes into it");
                return;
        }
    }

    /// <summary>The menu of the row you are on, whose items Context holds (PR-6.1, AX-9.11).</summary>
    private ToolStripMenuItem? MenuOf(ItemRow row) => row.Tag switch
    {
        ProcessRow => _processMenu,
        ServiceRow => _serviceMenu,
        StartupEntry => _startupMenu,
        _ => _listMenu,
    };

    // ---- what the window base asks for ----

    protected override string Shortcuts => HelpText.Shortcuts;

    /// <summary>
    /// What an act command run through axKit Tools would act on (docs/axKit/mcp.md MC-7.3): the process with its ID, the service or
    /// the startup program you are on, and the selection with it while there is one, so that the target changes when
    /// the selection does.
    /// </summary>
    protected override AxKit.Core.Mcp.RunTarget McpTarget()
    {
        var text = SelectedRow()?.Tag switch
        {
            ProcessRow process => $"the process {process.Name}, ID {process.Id}",
            ServiceRow service => $"the service {service.DisplayName}",
            StartupEntry startup => $"the startup program {startup.Name}",
            _ => string.Empty,
        };
        return text.Length == 0 ? AxKit.Core.Mcp.RunTarget.None
            : Selection.Count == 0 ? AxKit.Core.Mcp.RunTarget.Of(text)
            : new AxKit.Core.Mcp.RunTarget($"{text}, and {Selection.Count} selected", text + "\n" + string.Join("\n", Selection.Keys.Order(StringComparer.OrdinalIgnoreCase))) { Names = SelectedNames() };
    }

    protected override IEnumerable<string> DiagnosticsLines =>
        [$"Level: {LevelIdentity()}, {Rows.Count} rows, processes sorted by {ProcessTable.SortName(_settings.SortBy)}"];

    /// <summary>Ctrl+S, the bundle's save key: nothing to save, and the keys that act said (PR-6.2).</summary>
    protected override void SaveCommand() => Refuse("Nothing to save here. F5 refreshes, Delete ends a process");

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Do(() => RefreshAsync(announce: false));
    }

    // ---- the levels and their reads (PR-2.2, PR-2.3) ----

    /// <summary>
    /// F5, the first showing and every command's end: the list shown read again on a background task and filled
    /// on the row it was on; at the top, all three lists, so that each row has its count.
    /// </summary>
    private async Task RefreshAsync(bool announce, string? select = null)
    {
        if (RefusedWhileWorking())
        {
            return;
        }

        var level = _level;
        foreach (var view in level is { } one ? new[] { one } : [View.Processes, View.Services, View.Startup])
        {
            if (!await LoadAsync(view))
            {
                return;
            }
        }

        // The row you are on now, which may have moved during the read; the one asked for when the level is still the same.
        Fill(_level == level && select is not null ? select : SelectedKey());
        if (announce)
        {
            Announce("Refreshed: " + Navigator.AccessibleName, true);
        }
        else if (!_announcedFirstRead)
        {
            // The list was empty when the window took the focus; its name and first row are said once, not interrupting.
            _announcedFirstRead = true;
            Announce(NameAndRow(), false);
        }
    }

    /// <summary>"Processes, 214. chrome, 350 MB, process 1234": the list's name, a full stop, the row you are on.</summary>
    private string NameAndRow()
    {
        var name = Navigator.AccessibleName ?? string.Empty;
        return Navigator.SelectedItem is string item ? $"{name}. {item}" : name;
    }

    /// <summary>Reads one list into its rows; false when another read runs.</summary>
    private async Task<bool> LoadAsync(View view)
    {
        if (!BeginWork(ReadingState))
        {
            return false;
        }

        try
        {
            switch (view)
            {
                case View.Processes:
                    var (rows, processor) = await Task.Run(ReadProcesses);
                    _processor = processor;
                    _processes = ProcessTable.Sorted(rows, _settings.SortBy);
                    break;
                case View.Services:
                    _services = await Task.Run(ServiceManager.List);
                    break;
                default:
                    _startup = await Task.Run(StartupList.Read);
                    break;
            }

            _loaded[(int)view] = true;
            return true;
        }
        finally
        {
            EndWork();
            if (!IsDisposed)
            {
                UpdateStatusBar();
            }
        }
    }

    /// <summary>Two samples a second apart (PR-D3), with the whole computer's busy share over the same second.</summary>
    private static (IReadOnlyList<ProcessRow> Rows, double? Processor) ReadProcesses()
    {
        var timesBefore = SystemInfo.Times();
        var first = ProcessTable.Sample();
        var watch = Stopwatch.StartNew();
        Thread.Sleep(SampleInterval);
        var second = ProcessTable.Sample();
        var timesAfter = SystemInfo.Times();
        return (ProcessTable.Rows(first, second, watch.Elapsed, Environment.ProcessorCount), SystemTimes.Busy(timesBefore, timesAfter));
    }

    /// <summary>
    /// Into a list: Right or Enter on its row at the top, or Alt+1, 2 and 3 from anywhere. Read on the first
    /// visit, then shown on the row it was left on, and its name said with that row. The level changes only once
    /// the read is in, so that the rows shown are always the level's.
    /// </summary>
    private async Task ShowListAsync(View view)
    {
        if (RefusedWhileWorking())
        {
            return;
        }

        if (!_loaded[(int)view] && !await LoadAsync(view))
        {
            return;
        }

        if (_level is { } from)
        {
            _kept[(int)from] = SelectedKey();
        }

        _level = view;
        Fill(_kept[(int)view]);
        Announce(NameAndRow(), true);
    }

    private ProcessRow? CurrentProcess() => SelectedRow()?.Tag as ProcessRow;

    private ServiceRow? CurrentService() => SelectedRow()?.Tag as ServiceRow;

    private StartupEntry? CurrentStartup() => SelectedRow()?.Tag as StartupEntry;

    // ---- Options → Sort by (PR-3.2): the item window's menu and words, the processes' three orders ----
    // The orders are of the processes: by memory, by processor time, by name. Services and startup programs are
    // listed by name whatever is chosen. The choice is kept in the settings, and the rows are put in the new
    // order without a new read.

    private static readonly ProcessSort[] Orders = [ProcessSort.Memory, ProcessSort.Processor, ProcessSort.Name];

    protected override IReadOnlyList<string> SortNames => [.. Orders.Select(ProcessTable.SortName)];

    protected override int SortChoice
    {
        get => Array.IndexOf(Orders, _settings.SortBy);
        set => ChangeSettings<ProcessSettings>(settings => settings.SortBy = Orders[value]);
    }

    protected override bool OrdersRowsItself => true;

    protected override void SortChanged()
    {
        if (_loaded[(int)View.Processes])
        {
            _processes = ProcessTable.Sorted(_processes, _settings.SortBy);
        }
    }

    // ---- the rows (PR-3, PR-4, PR-5) ----

    /// <summary>Enter, or the Details items: the notice of the row you are on, by its kind.</summary>
    private async Task ActAsync()
    {
        switch (SelectedRow()?.Tag)
        {
            case ProcessRow row:
                var lines = await Task.Run(() => SystemInfo.Details(row));
                ShowNotice(new Notice(row.Name, string.Join("\n", lines),
                [
                    new OverlayChoice("&End process...", () => EndProcess(row, tree: false)),
                    new OverlayChoice("Show program in ax&File", () => ShowProgramOf(row)),
                    new OverlayChoice("&Close", IsDefault: true, IsCancel: true),
                ]));
                return;
            case ServiceRow service:
                ShowServiceDetails(service);
                return;
            case StartupEntry entry:
                ShowStartupDetails(entry);
                return;
            default:
                RefuseNoRow();
                return;
        }
    }

    /// <summary>
    /// The details of a startup program (PR-5.3), with Turn off or Turn on, Remove and Show program in axFile: read from
    /// the list as it was read, so shown at once, as the first result of the user's Enter. A process's details are
    /// read from the system first, and hold their keys for a moment as everything does that comes after an await.
    /// </summary>
    private void ShowStartupDetails(StartupEntry entry)
    {
        var turn = entry.Enabled
            ? new OverlayChoice("Turn &off", () => ChangeStartup(entry, StartupAction.TurnOff))
            : new OverlayChoice("Turn o&n", () => ChangeStartup(entry, StartupAction.TurnOn));
        var close = new OverlayChoice("&Close", IsDefault: true, IsCancel: true);
        // A Store app's task (PR-5.9) is not removed and names no program: its details offer the switch alone.
        ShowNotice(new Notice(entry.Name, string.Join("\n", entry.Details), entry.Task is not null
            ? [turn, close]
            : [
                turn,
                new OverlayChoice("&Remove...", () => ChangeStartup(entry, StartupAction.Remove)),
                new OverlayChoice("Show program in ax&File", () => ShowProgramOf(entry)),
                close,
            ]).ByUser());
    }

    /// <summary>Delete on a process, Context → End process tree (PR-3.3): the process you are on.</summary>
    private void EndProcess(bool tree)
    {
        if (CurrentProcess() is not { } row)
        {
            RefuseNoRow();
            return;
        }

        EndProcess(row, tree);
    }

    /// <summary>A question, then the end on a background task and a new read (PR-3.3).</summary>
    private void EndProcess(ProcessRow row, bool tree)
    {
        if (row.Id == Environment.ProcessId)
        {
            Announce(ProcessEnd.ThisWindow, true);
            return;
        }

        // PR-3.3: a tree that holds this window is not ended, and that is said in place of the question. The walk of
        // the parents stays on the key's thread (the note's rule 2): its answer is the refusal or the question, the
        // first result of the user's own command.
        if (tree && ProcessEnd.StartedBy(Environment.ProcessId, row.Id, SystemInfo.ParentOf, SystemInfo.StartedOf))
        {
            Announce(ProcessEnd.HoldsThisWindow(row.Name), true);
            return;
        }

        var title = tree ? $"End {row.Name} and the processes it started?" : $"End {row.Name} (process {row.Id})?";
        // Held by time all the same (Notice.ByUser, AX-6.4): its default ends the process.
        // PR-3.3: a screen reader's process, or a tree that holds one, says so first. Only the screen readers' own
        // processes have their parents walked, on the key's thread like the walk above.
        var screenReader = tree
            ? ProcessEnd.TreeHoldsScreenReader(row, _processes, SystemInfo.ParentOf, SystemInfo.StartedOf)
            : ProcessEnd.IsScreenReader(row.Name);
        ShowNotice(Notice.Ask(title, ProcessEnd.QuestionText(screenReader), tree ? "End process &tree" : "&End process", () => Do(async () =>
        {
            var result = await Task.Run(() => Kill(row, tree));
            Announce(ProcessEnd.Said(row.Name, result), true);
            await RefreshAsync(announce: false);
        })).ByUser());
    }

    /// <summary>
    /// Delete with several processes selected (PR-3.3a, AX-8.16): one question that names them, then each ended
    /// on a background task, one sentence for all, "Ended 3 processes", with what could not be ended after it;
    /// the selection given up and the list read again. This window is never among them.
    /// </summary>
    private void EndProcesses(IReadOnlyList<ProcessRow> rows)
    {
        if (rows.Any(row => row.Id == Environment.ProcessId))
        {
            Announce(ProcessEnd.ThisWindowAmongSelected, true);
            return;
        }

        // Held by time all the same (Notice.ByUser, AX-6.4): its default ends the processes.
        ShowNotice(Notice.Ask($"End {rows.Count} processes?", ProcessEnd.QuestionTextOfSeveral(rows), "&End processes", () => Do(async () =>
        {
            var results = await Task.Run(() => rows.Select(row => (row.Name, Result: Kill(row, tree: false))).ToList());
            var ended = results.Count(one => one.Result.Ended);
            var failed = results.Where(one => !one.Result.Ended).Select(one => ProcessEnd.Said(one.Name, one.Result)).ToList();
            Announce(ProcessEnd.SaidOfSeveral(ended, rows.Count, failed), true);
            Selection.Clear();
            await RefreshAsync(announce: false);
        })).ByUser());
    }

    /// <summary>The end itself, off the UI thread: what it came to, whose sentence is <see cref="ProcessEnd.Said"/>. The ID must still be the same program's, since Windows reuses IDs.</summary>
    private static EndResult Kill(ProcessRow row, bool tree)
    {
        try
        {
            using var process = Process.GetProcessById(row.Id);
            if (!process.ProcessName.Equals(row.Name, StringComparison.OrdinalIgnoreCase))
            {
                return new EndResult(EndOutcome.AlreadyEnded);
            }

            try
            {
                process.Kill(entireProcessTree: tree);
            }
            catch (InvalidOperationException) when (tree)
            {
                // Windows' end of a tree refuses one that holds the process asking (it came to hold it since the
                // question): nothing was ended, and it is not said to have ended already.
                return new EndResult(EndOutcome.HoldsThisWindow);
            }
            catch (AggregateException ex)
            {
                // Some of the tree could not be ended (a process of another user's, a protected one).
                Log.Info($"Ended {LogNames.Program(row.Name)} ({row.Id}) with its tree, but for {ex.InnerExceptions.Count}");
                return new EndResult(EndOutcome.NotAllEnded, [.. ex.InnerExceptions.Select(inner => inner.Message)]);
            }

            process.WaitForExit(5000);
            Log.Info($"Ended {LogNames.Program(row.Name)} ({row.Id}){(tree ? " with its tree" : string.Empty)}");
            return new EndResult(EndOutcome.Ended);
        }
        catch (ArgumentException)
        {
            return new EndResult(EndOutcome.AlreadyEnded);
        }
        catch (InvalidOperationException)
        {
            return new EndResult(EndOutcome.AlreadyEnded);
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 5)
        {
            return new EndResult(EndOutcome.Denied);
        }
        catch (Win32Exception ex)
        {
            return new EndResult(EndOutcome.Failed, [ex.Message]);
        }
    }

    /// <summary>Ctrl+E (PR-3.5, PR-5.3): the program file of the row you are on in axFile, selected in its folder.</summary>
    private void ShowProgram() => ShowProgramOf(SelectedRow()?.Tag);

    /// <summary>
    /// The program file of a process or a startup program in axFile. A details notice gives the row its details
    /// are of, not the row under the arrow keys, which a refresh or a key pressed while the details were read could
    /// have moved. The path and its check are short reads on the key's thread (the note's rule 2).
    /// </summary>
    private void ShowProgramOf(object? of)
    {
        string? path;
        string name;
        switch (of)
        {
            case ProcessRow row:
                path = SystemInfo.ProgramPath(row.Id);
                name = row.Name;
                break;
            case StartupEntry entry:
                path = CommandLine.ProgramOf(entry.Command);
                name = entry.Name;
                break;
            case ServiceRow:
                Refuse("Show program is for a process or a startup program");
                return;
            default:
                RefuseNoRow();
                return;
        }

        if (path is null || !File.Exists(path))
        {
            Announce($"Windows does not say where {name}'s program is", true);
            return;
        }

        WindowMenu.Start(Dispatch.AxFile, path);
    }

    /// <summary>Ctrl+C: the row's line, without the ", selected" its item may end in.</summary>
    private void CopyLine()
    {
        if (SelectedRow() is not { } row)
        {
            RefuseNoRow();
            return;
        }

        CopyText(row.Label, "Copied");
    }

    /// <summary>
    /// F7 (PR-2.5): the processes of the last read, or counted now, the memory now, the processor of the last read.
    /// On the key's thread, as the note's rule 2 says: a count of the processes and one call for the memory, said at
    /// once; the count is made only before the first read of Processes is in.
    /// </summary>
    private void SaySummary()
    {
        var count = _loaded[(int)View.Processes] ? _processes.Count : CountProcesses();
        var (total, available) = SystemInfo.Memory();
        Announce(ProcessTable.Summary(count, total, available, _processor), true);
    }

    /// <summary>How many processes run now; each Process object Windows gave for the count is let go at once.</summary>
    private static int CountProcesses()
    {
        var processes = Process.GetProcesses();
        foreach (var process in processes)
        {
            process.Dispose();
        }

        return processes.Length;
    }

    // ---- services (PR-4) ----

    private void ShowServiceDetails(ServiceRow row)
    {
        var choices = new List<OverlayChoice>();
        if (row.State == ServiceState.Stopped)
        {
            choices.Add(new OverlayChoice("&Start", () => ControlService(row, ServiceAction.Start)));
        }

        if (row.State == ServiceState.Running && row.CanStop)
        {
            choices.Add(new OverlayChoice("S&top", () => ControlService(row, ServiceAction.Stop)));
            choices.Add(new OverlayChoice("&Restart", () => ControlService(row, ServiceAction.Restart)));
        }

        choices.Add(new OverlayChoice("&Close", IsDefault: true, IsCancel: true));
        ShowNotice(new Notice(row.DisplayName, string.Join("\n", row.Details), choices).ByUser());
    }

    private void ControlSelectedService(ServiceAction action)
    {
        if (CurrentService() is not { } row)
        {
            RefuseNoRow();
            return;
        }

        ControlService(row, action);
    }

    /// <summary>Start, Stop, Restart (PR-4.3) on a background task, with the wait for the new state, then a new read.</summary>
    private void ControlService(ServiceRow row, ServiceAction action) => Do(async () =>
    {
        var (ran, result) = await RunWork(ServiceChange.Working(action, row.DisplayName), () => action switch
        {
            ServiceAction.Start => ServiceManager.Start(row.Name),
            ServiceAction.Stop => ServiceManager.Stop(row.Name),
            _ => Restart(row.Name),
        });
        if (!ran)
        {
            return;
        }

        Log.Info($"Service {LogNames.Program(row.Name)} {ServiceChange.Verb(action)}: {(result.Done ? "done" : result.Denied ? "denied" : result.TimedOut ? "timed out" : result.Error)}");
        Announce(ServiceChange.Said(action, row.DisplayName, result), true);
        await RefreshAsync(announce: false);
    });

    /// <summary>A stop, then a start once the stop is done; a stop that did not finish is the answer.</summary>
    private static ServiceResult Restart(string name)
    {
        var stop = ServiceManager.Stop(name);
        return stop.Done ? ServiceManager.Start(name) : stop;
    }

    // ---- startup (PR-5.4 to PR-5.7) ----

    private void ChangeSelectedStartup(StartupAction action)
    {
        if (CurrentStartup() is not { } entry)
        {
            RefuseNoRow();
            return;
        }

        ChangeStartup(entry, action);
    }

    /// <summary>
    /// Turn off, Turn on, Remove: what is refused is said before anything else (an entry of the whole computer, one
    /// already off or on, a Store app's task removed or held by a policy); a removal asks first, Cancel the default
    /// (PR-5.6); the others act at once.
    /// </summary>
    private void ChangeStartup(StartupEntry entry, StartupAction action)
    {
        if (StartupChange.Refusal(action, entry, StartupPlaces.Current.Administrator) is { } refused)
        {
            SayRefusal(action, entry, refused);
            return;
        }

        if (action != StartupAction.Remove)
        {
            ApplyStartup(entry, action);
            return;
        }

        ShowNotice(Notice.Ask(StartupChange.RemoveQuestion(entry), StartupChange.RemoveText(entry), "&Remove", () => ApplyStartup(entry, action), cancelIsDefault: true).ByUser());
    }

    /// <summary>
    /// A change refused before anything is tried, in its one sentence (PR-5.7): a Store app's task's refusals
    /// (PR-5.9) are the item window's, the refused sound through the door first (bundle AX-7.3c); the others are said
    /// as they always were.
    /// </summary>
    private void SayRefusal(StartupAction action, StartupEntry entry, StartupOutcome refused)
    {
        var said = StartupChange.Said(action, entry, new StartupResult(refused));
        if (StartupChange.IsRefusedKind(refused))
        {
            Refuse(said);
            return;
        }

        Announce(said, true);
    }

    /// <summary>
    /// The change on a background task, its one sentence, then the list read again on the same entry, or after a
    /// removal on the one that followed it (PR-5.7). In a test run the places are the run's own (PR-5.8).
    /// </summary>
    private void ApplyStartup(StartupEntry entry, StartupAction action) => Do(async () =>
    {
        var at = _startup.ToList().IndexOf(entry);
        var neighbour = at < 0 ? null : at + 1 < _startup.Count ? _startup[at + 1].Key : at > 0 ? _startup[at - 1].Key : null;
        var (ran, result) = await RunWork(
            (action switch { StartupAction.TurnOff => "Turning off ", StartupAction.TurnOn => "Turning on ", _ => "Removing " }) + entry.Name + "…",
            () => StartupList.Apply(StartupPlaces.Current, entry, action));
        if (!ran)
        {
            return;
        }

        Log.Info($"Startup entry {LogNames.Program(entry.Name)} ({StartupEntry.PlaceText(entry.Place)}) {action}: {result.Outcome}{(result.Error is { } error ? ", " + error : string.Empty)}");
        // A Store app's task found held by a policy, or in a state not known, at the write itself (PR-5.9): refused,
        // and the list read again, since its state is no longer the one the row says.
        var refusedAtWrite = StartupChange.IsRefusedKind(result.Outcome);
        if (refusedAtWrite)
        {
            SayRefusal(action, entry, result.Outcome);
        }
        else
        {
            Announce(StartupChange.Said(action, entry, result), true);
        }

        if (!refusedAtWrite && result.Outcome is not (StartupOutcome.Done or StartupOutcome.Gone))
        {
            return;
        }

        // The list read again, in place: the row stays on the entry, or goes to its neighbour when it is gone.
        var gone = action == StartupAction.Remove || result.Outcome == StartupOutcome.Gone;
        var select = _level == View.Startup && gone && SelectedKey() == entry.Key ? neighbour : null;
        if (await LoadAsync(View.Startup))
        {
            Fill(_level == View.Startup && select is not null ? select : SelectedKey());
        }
    });

    /// <summary>
    /// Delete with several startup programs selected (PR-5.6a, AX-8.16): what cannot be removed here (an entry of
    /// the whole computer without administrator rights, a Store app's task) is said and stays; one question names the others, Cancel
    /// the default; each is removed on a background task; one sentence for all, "Removed 3 startup programs", with
    /// what could not be removed after it; the selection given up and the list read again.
    /// </summary>
    private void RemoveStartups(IReadOnlyList<StartupEntry> entries)
    {
        var administrator = StartupPlaces.Current.Administrator;
        var allowed = entries.Where(entry => StartupChange.Refusal(StartupAction.Remove, entry, administrator) is null).ToList();
        var refused = entries.Except(allowed).ToList();
        // What cannot be removed here, each kind in a line of its own: the whole computer's (PR-5.5), a Store app's
        // task, which is the app's own (PR-5.9).
        var notRemoved = StartupChange.NotRemovedLines(refused);
        if (allowed.Count == 0)
        {
            var first = refused[0];
            if (notRemoved.Count > 1)
            {
                // Both kinds and nothing to remove: both named, as the question would name them, the refused sound first.
                Refuse(string.Join(". ", notRemoved));
                return;
            }

            SayRefusal(StartupAction.Remove, first, StartupChange.Refusal(StartupAction.Remove, first, administrator)!.Value);
            return;
        }

        var text = "Each entry is deleted for good from its Run key or its Startup folder, not sent to the Recycle Bin. The programs themselves stay on the computer.\n"
            + string.Join(", ", allowed.Select(entry => entry.Name));
        foreach (var line in notRemoved)
        {
            text += "\n" + line;
        }

        ShowNotice(Notice.Ask($"Remove {Count(allowed.Count, "startup program")} from the programs that start with Windows?", text, "&Remove", () => Do(async () =>
        {
            var (ran, results) = await RunWork(
                $"Removing {Count(allowed.Count, "startup program")}…",
                () => allowed.Select(entry => (Entry: entry, Result: StartupList.Apply(StartupPlaces.Current, entry, StartupAction.Remove))).ToList());
            if (!ran)
            {
                return;
            }

            foreach (var (entry, result) in results)
            {
                Log.Info($"Startup entry {LogNames.Program(entry.Name)} ({StartupEntry.PlaceText(entry.Place)}) Remove: {result.Outcome}{(result.Error is { } error ? ", " + error : string.Empty)}");
            }

            var done = results.Count(one => one.Result.Outcome is StartupOutcome.Done or StartupOutcome.Gone);
            var failed = results.Where(one => one.Result.Outcome is not (StartupOutcome.Done or StartupOutcome.Gone))
                .Select(one => StartupChange.Said(StartupAction.Remove, one.Entry, one.Result).TrimEnd('.')).ToList();
            Announce(failed.Count == 0 ? $"Removed {Count(done, "startup program")}" : $"Removed {done} of {Count(allowed.Count, "startup program")}. {string.Join(". ", failed)}", true);
            Selection.Clear();
            if (await LoadAsync(View.Startup))
            {
                Fill(SelectedKey());
            }
        }), cancelIsDefault: true).ByUser());
    }

    // ---- the status bar (PR-2.4) ----

    /// <summary>The status bar shown again: what is being done or the level's name on the left, the memory in use on the right.</summary>
    private void UpdateStatusBar()
    {
        SetPlace(MemoryText());
        ShowStatus();
    }

    private static string MemoryText()
    {
        var (total, available) = SystemInfo.Memory();
        return total > 0 ? $"Memory {Math.Round((total - available) * 100d / total):0}% in use" : string.Empty;
    }
}
