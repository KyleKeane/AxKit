using AxKit.Core;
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
    private IReadOnlyList<ProgramEntry> _recent = [];
    private IReadOnlyList<ProgramEntry> _matches = [];
    private bool _reading;

    public StartForm(bool hidden, StartSettings settings, string? settingsError)
        : base(AxStartApp.Name, settings, StartSettings.DefaultPath, settingsError, hidden)
    {
        _settings = settings;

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
        options.DropDownItems.Add(HotkeyItem());
        options.DropDownItems.Add(CreateTextMenu());
        options.DropDownItems.Add(CreateGeneralMenu(StartWithWindowsItem(), SayFirstMatchItem()));
        options.DropDownItems.Add(CreateDeveloperMenu());

        var help = CreateHelpMenu(HelpText.UserGuide, "Windows &resources",
            [("&Keyboard shortcuts in Windows", "https://support.microsoft.com/windows/keyboard-shortcuts-in-windows-dcc61a57-8ff0-cffe-9796-cb9706c75eec")]);

        // The bundle's menus (AX-9.1), Window, axKit and Help, end the bar in every window.
        PlaceMenuBar(_menu, start, new ToolStripMenuItem(), new ToolStripMenuItem(), context, options, help);
        MainMenuStrip = _menu;

        // ---- the field and the matches (AS-3.1, AS-D2): HotkeyForm's, named here ----
        SearchField.AccessibleName = "Search programs and recently closed";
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
    ];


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
        _matches = ProgramMatch.Find(_programs, _recent, SearchField.Text, _settings.Starts);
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
            // The bundle's Recently closed (AS-2.5, AX-9.5), read off the UI thread: its entries whose file is gone
            // are left out by the check of each path.
            var recent = await Task.Run(ReadRecent);
            if (IsDisposed)
            {
                return;
            }

            _programs = programs;
            _recent = recent;
            Log.Info($"Read {programs.Count} programs");
            Fill(Selected?.Name);
            if (announce)
            {
                Announce($"Programs refreshed, {programs.Count} programs", true);
            }
        }
        finally
        {
            _reading = false;
        }
    }

    /// <summary>What was closed lately in an axKit window, the newest first, as matches named as the Window menu names them (AS-2.5).</summary>
    private static IReadOnlyList<ProgramEntry> ReadRecent() =>
    [
        .. RecentlyClosed.Load()
            .Where(item => Dispatch.ByName(item.App) is not null)
            .Select(item => ProgramEntry.Recent(RecentlyClosed.Title(item), Dispatch.ByName(item.App)!.Verb, item.Path)),
    ];

    // ---- what is done with a match (AS-2.3, AS-2.4, AS-2.5, AS-3.3) ----

    private void StartSelected(bool administrator)
    {
        if (Selected is not { } entry)
        {
            SayFirstOrNothing();
            return;
        }

        if (entry.Kind == ProgramKind.Recent)
        {
            if (administrator)
            {
                Refuse("Not for a recently closed item");
                return;
            }

            // Opened again in its app, as the Window menu's Recently closed does: a new window of this program file.
            Log.Info("Hidden: a recently closed item opened again");
            HideWindow(giveBack: false);
            WindowMenu.Start(entry.AppVerb!, entry.Target);
            Do(GiveForegroundBackLaterAsync);
            return;
        }

        // Hidden first, so that the program comes up in front; the foreground is not handed back, or the program,
        // started by a process no longer in front, would open behind.
        Log.Info("Hidden: a program started");
        HideWindow(giveBack: false);
        if (AppsFolder.Start(entry, administrator) is { } error)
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
