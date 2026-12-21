using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Forms;
using AxStart.Core;

namespace AxStart;

/// <summary>
/// axStart's window (SPEC.md AS-3): a menu bar, one search field with the caret always in it, the list of matches
/// under it that never takes the focus (AS-D2), and a status bar. The process runs from sign-in with the window
/// hidden (AS-D3); the hotkey, registered on this window (AS-4), shows it in front with the field empty, and Enter,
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

    public StartForm(bool hidden, StartSettings settings, string? settingsError, string? request = null)
        : base(AxStartApp.Name, settings, StartSettings.DefaultPath, settingsError, hidden)
    {
        _settings = settings;
        _firstRequest = request;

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
    /// AS-4.4: the two keys beside the search field's, in this order (the diagnostics read them by it), each from any
    /// program: Add a task, Ctrl+Shift+Period, which starts axTask's form Add a task, and Run an automation,
    /// Ctrl+Shift+Slash, whose work is not built yet: it raises its kind, whose sound is a recorded voice that says what
    /// the key will soon do, and does nothing else. Neither shows axStart's window, and a shown axStart keeps its field
    /// and its list.
    /// </summary>
    protected override IReadOnlyList<ExtraHotkey> ExtraHotkeys =>
    [
        new("&Add a task", _settings.AddTaskKey, StartAddTask,
            text => ChangeSettings<StartSettings>(settings => settings.AddTaskHotkeyText = text)),
        new("Run an a&utomation", _settings.AutomationKey, SayAutomationSoon,
            text => ChangeSettings<StartSettings>(settings => settings.AutomationHotkeyText = text)),
    ];

    /// <summary>
    /// Ctrl+Shift+Period (AS-4.4, axTask's SPEC TK-10.1): axTask started in its form Add a task alone, a start of its
    /// own, as axStart starts any app of axKit (AS-2.3); the right to the front handed to that process alone, which this
    /// one holds from the key, so that the form comes up in front of the program the key was pressed in.
    /// </summary>
    private static void StartAddTask()
    {
        Log.Info("Add a task's key: axTask's form started");
        using var started = WindowMenu.StartKept(Dispatch.AxTask, [Dispatch.TaskQuickAdd]);
        if (started is not null)
        {
            AllowSetForegroundWindow(started.Id);
        }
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
    /// (Windows' hotkeys cannot be pressed on the hidden desktop); otherwise the window's own showing.
    /// </summary>
    protected override Action? TakeHandOver(HandOver message) =>
        AxStartApp.Requests && message.Verb == AppMessage.Show && message.Paths.Count == 1 && message.Paths[0] is AxStartApp.AddTaskRequest or AxStartApp.AutomationRequest
            ? () => PressedByRequest(message.Paths[0])
            : base.TakeHandOver(message);

    /// <summary>A start's request of a test run (<see cref="AxStartApp.Requests"/>): the key it names, as if pressed.</summary>
    private static void PressedByRequest(string request)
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

    /// <summary>A request of the start that made this window, carried out once the window is made; null for none.</summary>
    private readonly string? _firstRequest;

    /// <summary>The field emptied (unless a start failed) and the window centred on the screen of the program that had the focus (AS-3.4).</summary>
    protected override void PrepareShowing(Rectangle area, bool keepText)
    {
        if (!NoticeOpen && !keepText)
        {
            SearchField.Clear();
        }

        var width = Math.Max(MinimumSize.Width, area.Width / 4);
        // The bar's height at that width, every row of it (bundle AX-9.1: it wraps in a narrow window), not at the width it has now.
        var bar = MenuBarHeightAt(_menu, width - (Width - ClientSize.Width));
        var height = Math.Max(MinimumSize.Height, Height - ClientSize.Height + bar + SearchField.Height + Matches.ItemHeight * 12 + _status.Height + 4);
        Bounds = new Rectangle(area.Left + (area.Width - width) / 2, area.Top + (area.Height - height) / 2, width, height);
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
        if (_firstRequest is { } request)
        {
            BeginInvoke(() => PressedByRequest(request));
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
        ShowMatches(_matches.Select(entry => entry.Name).ToList(), _programs.Count == 0 ? "Reading the programs" : ProgramMatch.NoMatch(SearchField.Text), $"Programs, {_matches.Count}", index);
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
        HideWindow(giveBack: false);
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

    /// <summary>What a command on a match says with none: the list's one line, "No programs match xyz".</summary>
    private void SayFirstOrNothing() => Announce(NothingSaid, true);
}
