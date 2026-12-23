using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Forms;
using AxStart.Core;

namespace AxStart;

/// <summary>
/// axStart's window (SPEC.md AS-3): a menu bar, one search field with the caret always in it, the list of matches
/// under it that never takes the focus (AS-D2), and a status bar. The process runs from sign-in with the window
/// hidden (AS-D3); the hotkey, registered on this window (AS-4), shows it in front with the field empty, or holding the
/// text selected in the program in front (AS-4.5), and Enter,
/// Escape, Alt+F4 and the focus going to another program hide it again. Only Quit axStart ends
/// the process. The hidden window with its hotkey, its showing and hiding and the rule of the foreground are the
/// bundle's background window (<see cref="HotkeyForm"/>); the notices, the fonts, the update flow and the
/// announcements are the window base under it (<see cref="AxKitForm"/>).
/// </summary>
public sealed class StartForm : HotkeyForm
{
    private readonly StartSettings _settings;
    private readonly MenuStrip _menu = new();
    private readonly StatusStrip _status = new();
    private readonly ToolStripStatusLabel _countLabel;
    private IReadOnlyList<ProgramEntry> _programs = [];
    private IReadOnlyList<ProgramEntry> _matches = [];
    private bool _reading;

    /// <summary>Whether the search field's key is reading the selection of the program in front now (AS-4.5): a press of the key meanwhile is passed over.</summary>
    private bool _taking;

    /// <summary>Whether the showing under way brings a selection taken, which <see cref="PrepareShowing"/> selects whole in the field (AS-4.5).</summary>
    private bool _selectTaken;

    /// <summary>Whether the hide under way is a start's, after which a start that fails shows the field as it was; every other hide empties it (<see cref="OnVisibleChanged"/>).</summary>
    private bool _keepTextHidden;

    /// <summary>The words of a first start's <see cref="AxStartApp.SearchKeyRequest"/>, a test run's door alone, shown once the window is made; null otherwise.</summary>
    private string? _wordsAtStart;

    /// <param name="wordsAtStart">A test run's door alone (<see cref="AxStartApp.SearchKeyRequest"/>): the words the window comes up with as a selection taken, once it is made.</param>
    public StartForm(bool hidden, StartSettings settings, string? settingsError, string? wordsAtStart = null)
        : base(AxStartApp.Name, settings, StartSettings.DefaultPath, settingsError, hidden)
    {
        _settings = settings;
        _wordsAtStart = wordsAtStart;

        // ---- menus and keys (AS-3.3, AS-5.2, AS-5.3): one command list (docs/axKit/app-kit.md AK-2), each key from the
        // table; the match keys first, as the switch had them ----
        AddMatchKeys(AxStartKeys.NextMatch, AxStartKeys.PreviousMatch, AxStartKeys.FirstMatch, AxStartKeys.LastMatch);
        // The bundle's eight (AX-9.1): Session holds the programs read again, Hide and Quit; Context what acts on the
        // program the first match or the selection is on (AX-9.11).
        var start = new ToolStripMenuItem();
        Add(start, new Command("&Refresh programs", AxStartKeys.Refresh, () => Do(() => RefreshAsync(announce: true))) { Mark = CommandMark.Read });
        AddHideAndQuit(start, AxStartKeys.Hide);
        var context = new ToolStripMenuItem();
        Add(context, new Command("&Start", AxStartKeys.Start, () => StartSelected(administrator: false)) { Mark = CommandMark.Act });
        Add(context, new Command("Start as &administrator", AxStartKeys.StartAsAdministrator, () => StartSelected(administrator: true)) { Mark = CommandMark.Act });
        Add(context, new Command("Open file &location", AxStartKeys.OpenFileLocation, OpenFileLocation) { Mark = CommandMark.Open });
        Add(context, new Command("&Information", AxStartKeys.Information, SayInformation) { Mark = CommandMark.Read });

        var options = new ToolStripMenuItem();
        // AS-4.2, AS-4.4: the search field's key and the two keys that say what they will soon do, each the user's to
        // change or turn off.
        options.DropDownItems.Add(HotkeysMenu("&Search programs"));
        options.DropDownItems.Add(CreateTextMenu());
        options.DropDownItems.Add(CreateGeneralMenu(StartWithWindowsItem(), SayFirstMatchItem()));
        options.DropDownItems.Add(CreateDeveloperMenu());

        var help = CreateHelpMenu(HelpText.UserGuide, "Windows &resources",
            [("&Keyboard shortcuts in Windows", "https://support.microsoft.com/windows/keyboard-shortcuts-in-windows-dcc61a57-8ff0-cffe-9796-cb9706c75eec")]);

        // The bundle's menus (AX-9.1), Window, axKit and Help, end the bar in every window.
        PlaceMenuBar(_menu, start, new ToolStripMenuItem(), new ToolStripMenuItem(), context, options, help);
        MainMenuStrip = _menu;

        // ---- the field and the matches (AS-3.1, AS-D2): HotkeyForm's, named here ----
        SearchField.AccessibleName = "Search programs";
        Matches.AccessibleName = "Programs, 0";
        Matches.DoubleClick += (_, _) => StartSelected(administrator: false);

        // ---- the status bar (AS-3.1): the count of programs on the left ----
        (_countLabel, _) = StatusLayout.Pair(_status);

        // Docked from the last control to the first: the menu at the top, the status bar at the bottom, the field
        // under the menu, and the list (or the notice over both) what is left.
        Controls.AddRange([Overlay, Matches, SearchField, _status, _menu]);
        ApplyTextFont();
        Fill(null);
    }

    // ---- what the window base asks for ----

    protected override string Shortcuts => HelpText.Shortcuts;

    protected override void HideForNotice()
    {
        SearchField.Visible = false;
        Matches.Visible = false;
    }

    protected override void ShowAfterNotice()
    {
        SearchField.Visible = true;
        Matches.Visible = true;
    }

    protected override Control FocusTarget => SearchField;

    /// <summary>What Start run through axKit Tools would start (docs/axKit/mcp.md MC-7.3): the selected program's name.</summary>
    protected override AxKit.Core.Mcp.RunTarget McpTarget() => AxKit.Core.Mcp.RunTarget.Of(Selected?.Name ?? string.Empty);

    protected override void ApplyFont(Font font)
    {
        SearchField.Font = font;
        Matches.Font = font;
    }


    protected override IEnumerable<string> DiagnosticsLines =>
    [
        $"Programs: {_programs.Count}",
        $"Hotkey: {_settings.Key}, {(HotkeyRegistered ? "registered" : "not registered")}",
        $"Add a task: {(object?)_settings.AddTaskKey ?? "no key"}, {(ExtraHotkeyRegistered(0) ? "registered" : "not registered")}",
        $"Run an automation: {(object?)_settings.AutomationKey ?? "no key"}, {(ExtraHotkeyRegistered(1) ? "registered" : "not registered")}",
    ];

    /// <summary>
    /// AS-4.4: the two keys beside the search field's, in this order (the start registers their keys in it,
    /// AxStartApp.Run, and the diagnostics read them by it), each from any
    /// program: Add a task, Ctrl+Shift+Period, which starts axTask's form Add a task, and Run an automation,
    /// Ctrl+Shift+Slash, whose work is not built yet: it raises its kind, whose sound is a recorded voice that says what
    /// the key will soon do, and does nothing else. Neither shows axStart's window, and a shown axStart keeps its field
    /// and its list.
    /// </summary>
    protected override IReadOnlyList<ExtraHotkey> ExtraHotkeys =>
    [
        new("&Add a task", StartAddTask,
            text => ChangeSettings<StartSettings>(settings => settings.AddTaskHotkeyText = text)),
        new("Run an a&utomation", SayAutomationSoon,
            text => ChangeSettings<StartSettings>(settings => settings.AutomationHotkeyText = text)),
    ];

    /// <summary>
    /// Ctrl+Shift+Period (AS-4.4, axTask's SPEC TK-10.1): axTask started in its form Add a task alone, a start of its
    /// own, as axStart starts any app of axKit (AS-2.3); the right to the front handed to that process alone, which this
    /// one holds from the key, so that the form comes up in front of the program the key was pressed in. A start that
    /// failed is heard where the key was pressed (bundle AX-7.3e, the maintainer's decision of 2026-12-21): the sound of a
    /// failure, then <see cref="StartSettings.AddTaskNotStarted"/> through the door, a Windows notification from the
    /// hidden window; the reason is in the log already (<see cref="WindowMenu.StartKept"/>).
    /// </summary>
    private void StartAddTask()
    {
        using var started = WindowMenu.StartKept(Dispatch.AxTask, [Dispatch.TaskQuickAdd]);
        if (started is null)
        {
            Log.Info("Add a task's key: axTask's form did not start");
            EventDoor.Raise(EventKind.Failed);
            EventDoor.SayOrNotify(EventKind.Failed, this, StartSettings.AddTaskNotStarted);
            return;
        }

        Log.Info("Add a task's key: axTask's form started");
        // Security rule SR-116: Every right to the foreground axKit hands on goes to one process by its id.
        AllowSetForegroundWindow(started.Id);
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool AllowSetForegroundWindow(int processId);

    /// <summary>Ctrl+Shift+Slash (AS-4.4): the voice that says it will soon run an automation, and nothing more.</summary>
    private static void SayAutomationSoon()
    {
        Log.Info("Run an automation's key: not built yet, said by its sound");
        EventDoor.Raise(EventKind.AutomationSoon);
    }

    /// <summary>
    /// A second start's "show" (AS-1.2): in a test run alone, with <see cref="AxStartApp.AddTaskRequest"/> or
    /// <see cref="AxStartApp.AutomationRequest"/>, what that key does, the window scripts' door to the two keys
    /// (Windows' hotkeys cannot be pressed on the hidden desktop), and with <see cref="AxStartApp.SearchKeyRequest"/> and
    /// its words, the search field's key with them as the selection taken (AS-4.5); otherwise the window's own showing.
    /// </summary>
    protected override Action? TakeHandOver(HandOver message) =>
        !AxStartApp.Requests || message.Verb != AppMessage.Show ? base.TakeHandOver(message)
        : message.Paths is [AxStartApp.AddTaskRequest or AxStartApp.AutomationRequest] ? () => PressedByRequest(message.Paths[0])
        : message.Paths is [AxStartApp.SearchKeyRequest, var words] ? () => ShowTaken(words)
        : base.TakeHandOver(message);

    /// <summary>
    /// The search field's key (AS-4.5, the maintainer's decision of 2026-12-21), pressed while the window is not in
    /// front: the text selected in the program in front is read first, before this window takes the front, and the
    /// window comes up with it in its field, selected whole, the matches made from it (<see cref="ShowWithSelectionAsync"/>).
    /// With nothing to take from (<see cref="LaunchSelection.FrontToTakeFrom"/>: none while the window shows, in a test
    /// run or with a window of this process in front), the base's own showing, as before. The base hides the window
    /// itself when the key is pressed in it.
    /// </summary>
    protected override bool OnHotkey()
    {
        if (_taking)
        {
            // A second press while the first one's read has not ended: one read, one showing (as axTemplate's search).
            Log.Info("The hotkey pressed while its read ran: passed over");
            return true;
        }

        var front = LaunchSelection.FrontToTakeFrom(Visible);
        if (front == 0)
        {
            return false;
        }

        Do(() => ShowWithSelectionAsync(front));
        return true;
    }

    /// <summary>
    /// The selection of <paramref name="front"/> read off the UI thread through the launch sequence's take
    /// (<see cref="LaunchSelection.TakeAsync"/> over <see cref="SelectionInFront.Of"/>: UI Automation alone, no key
    /// sent, the clipboard never touched, nothing from a console, a sensitive or untold window of axKit's or a password
    /// field, the read given up after <see cref="SelectionInFront.ReadMs"/>, the time axTask's Add a task waits too),
    /// then the window shown with it. Any failure is no selection: the window comes up as without one. The text is
    /// never logged.
    /// </summary>
    private async Task ShowWithSelectionAsync(nint front)
    {
        _taking = true;
        string selection;
        try
        {
            selection = await LaunchSelection.TakeAsync(front);
        }
        finally
        {
            _taking = false;
        }

        // A quit or an update's close during the read shows nothing; a showing that came meanwhile (a second start's)
        // keeps what it holds, what the user typed there included: the selection is for a window that comes up from hidden.
        if (IsDisposed || Visible)
        {
            return;
        }

        ShowTaken(selection);
    }

    /// <summary>
    /// The window shown with <paramref name="selection"/> as the words searched (AS-4.5, <see cref="ProgramMatch.SearchFrom"/>):
    /// in the field, selected whole, so that typing replaces it, and the matches made from it at once; said as typed text
    /// is, by the same path (the maintainer's decision of 2026-12-21): after the pause the first match, or "No matching
    /// programs", as Say the first match while typing says. With no words, the window's own showing, the field empty.
    /// Nothing of it is handed to a program started.
    /// </summary>
    private void ShowTaken(string? selection)
    {
        var words = ProgramMatch.SearchFrom(selection);
        if (words.Length == 0)
        {
            ShowWindowInFront();
            return;
        }

        _selectTaken = true;
        // Emptied first: the field of a window shown already may hold text, and the same words put
        // in again would be no change of the text, so the first match, said as the text changes, would not be.
        SearchField.Clear();
        ShowWindowInFront(words, said: null);
        if (_selectTaken)
        {
            // The window had the focus already, so no showing came through PrepareShowing: the text selected here.
            _selectTaken = false;
            SearchField.SelectAll();
        }
    }

    /// <summary>A start's request of a test run (<see cref="AxStartApp.Requests"/>): the key it names, as if pressed.</summary>
    private void PressedByRequest(string request)
    {
        if (request == AxStartApp.AddTaskRequest)
        {
            StartAddTask();
        }
        else
        {
            SayAutomationSoon();
        }
    }

    /// <summary>The field emptied (unless a start failed, or a selection was taken, which is selected whole) and the window centred on the screen of the program that had the focus (AS-3.4, AS-4.5).</summary>
    protected override void PrepareShowing(Rectangle area, bool keepText)
    {
        if (!NoticeOpen && !keepText)
        {
            SearchField.Clear();
        }

        // AS-4.5: a selection taken is in the field, selected whole before the window shows, so that the focus arrives on it so.
        if (_selectTaken)
        {
            _selectTaken = false;
            SearchField.SelectAll();
        }

        var width = Math.Max(MinimumSize.Width, area.Width / 4);
        // The bar's height at that width, every row of it (bundle AX-9.1: it wraps in a narrow window), not at the width it has now.
        var bar = MenuBarHeightAt(_menu, width - (Width - ClientSize.Width));
        var height = Math.Max(MinimumSize.Height, Height - ClientSize.Height + bar + SearchField.Height + Matches.ItemHeight * 12 + _status.Height + 4);
        Bounds = new Rectangle(area.Left + (area.Width - width) / 2, area.Top + (area.Height - height) / 2, width, height);
    }

    /// <summary>
    /// AS-4.5: the field emptied as the window hides, so that a selection taken (or anything typed) is not kept in a
    /// hidden window until the next showing; a start's hide alone keeps it (<see cref="_keepTextHidden"/>), for the
    /// showing again after a start that failed. Nothing is heard of it: the window is hidden, an empty field says no
    /// match, and the next showing empties the field anyway (<see cref="PrepareShowing"/>) or puts a new selection in it.
    /// </summary>
    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (!Visible && !_keepTextHidden && !IsDisposed && !Disposing)
        {
            SearchField.Clear();
        }
    }

    /// <summary>The caret in the field, and a fresh read: a program installed since the last showing is there by the time the typing is done (AS-2.1).</summary>
    protected override void AfterShowing()
    {
        if (!NoticeOpen)
        {
            SearchField.Select();
        }

        Do(() => RefreshAsync(announce: false));
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Do(() => RefreshAsync(announce: false));
        if (_wordsAtStart is { } words)
        {
            // A test run's first start with the search key's words (AS-4.5): posted, as the base's own showing is; once.
            _wordsAtStart = null;
            BeginInvoke(() => ShowTaken(words));
        }
    }

    // ---- the matches (AS-2.2, AS-3.2, AS-3.3) ----

    private ProgramEntry? Selected => Matches.SelectedIndex >= 0 && Matches.SelectedIndex < _matches.Count ? _matches[Matches.SelectedIndex] : null;

    protected override int MatchCount => _matches.Count;

    protected override string SpokenMatch(int index) => ProgramMatch.Spoken(_matches[index], index, _matches.Count);

    protected override string NothingSaid => Matches.Items.Count > 0 ? Matches.Items[0].ToString() ?? string.Empty : "No programs";


    protected override void Refill() => Fill(null);

    /// <summary>The list made again from the typed text, the selection on <paramref name="keep"/> when it is still there, the first otherwise.</summary>
    private void Fill(string? keep)
    {
        _matches = ProgramMatch.Find(_programs, SearchField.Text, _settings.Starts);
        var index = keep is null ? 0 : Math.Max(0, _matches.ToList().FindIndex(entry => entry.Name == keep));
        ShowMatches(_matches.Select(entry => entry.Name).ToList(), _programs.Count == 0 ? "Reading the programs" : ProgramMatch.NoMatch, $"Programs, {_matches.Count}", index);
        _countLabel.Text = $"{_programs.Count} programs";
    }

    /// <summary>The Applications folder read again on its thread; the list swapped in with the selection kept by name (AS-2.1).</summary>
    private async Task RefreshAsync(bool announce)
    {
        if (_reading)
        {
            return;
        }

        _reading = true;
        try
        {
            var programs = await AppsFolder.ReadAsync();
            if (IsDisposed)
            {
                return;
            }

            _programs = ProgramMatch.WithBundleApps(programs, Dispatch.Apps.Where(app => app.Verb != Dispatch.AxStart).Select(app => (app.Name, app.Verb, app.StartMenuName)));
            Log.Info($"Read {programs.Count} programs");
            Fill(Selected?.Name);
            if (announce)
            {
                Announce($"Programs refreshed, {_programs.Count} programs", true);
            }
        }
        finally
        {
            _reading = false;
        }
    }

    // ---- what is done with a match (AS-2.3, AS-2.4, AS-3.3) ----

    private void StartSelected(bool administrator)
    {
        if (Selected is not { } entry)
        {
            SayFirstOrNothing();
            return;
        }

        if (administrator && entry.Kind == ProgramKind.AxKit)
        {
            Refuse("Not for an app of axKit");
            return;
        }

        // Hidden first, so that the program comes up in front; the foreground is not handed back, or the program,
        // started by a process no longer in front, would open behind.
        Log.Info("Hidden: a program started");
        // The field keeps its text through this hide alone: a start that fails shows the window again as it was.
        _keepTextHidden = true;
        try
        {
            HideWindow(giveBack: false);
        }
        finally
        {
            _keepTextHidden = false;
        }

        string? error = null;
        if (entry.AppVerb is { } verb)
        {
            // An app of axKit (AS-2.3): a new window of this very program file, as every window's own menu starts one.
            WindowMenu.Start(verb, null);
        }
        else
        {
            error = AppsFolder.Start(entry, administrator);
        }

        if (error is not null)
        {
            ShowWindowInFront(keepText: true);
            Announce(error, true);
            return;
        }

        // Started: the text kept through the hide is emptied now, as every other hide empties it (OnVisibleChanged).
        SearchField.Clear();
        ChangeSettings<StartSettings>(settings => settings.Started(entry.Name));
        Do(GiveForegroundBackLaterAsync);
    }

    private void OpenFileLocation()
    {
        if (Selected is not { } entry)
        {
            SayFirstOrNothing();
            return;
        }

        if (entry.Target is not { } target)
        {
            Refuse($"No file location for {entry.Name}");
            return;
        }

        HideWindow(giveBack: false);
        WindowMenu.Start(Dispatch.AxFile, target);
        Do(GiveForegroundBackLaterAsync);
    }

    private void SayInformation()
    {
        if (Selected is not { } entry)
        {
            SayFirstOrNothing();
            return;
        }

        Announce(entry.Information, true);
    }

    /// <summary>What a command on a match says with none: the list's one line, "No matching programs".</summary>
    private void SayFirstOrNothing() => Announce(NothingSaid, true);
}
