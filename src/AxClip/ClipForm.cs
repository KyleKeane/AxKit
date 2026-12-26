using System.Runtime.InteropServices;
using AxClip.Core;
using AxKit.Core;
using AxKit.Forms;
using static AxKit.Forms.User32;

namespace AxClip;

/// <summary>
/// axClip's window (SPEC.md CP-2): a menu bar, one search field with the caret always in it, the list of items under
/// it that never takes the focus (as axStart's, AS-D2), and a status bar. The window listens to the clipboard for the
/// life of the process (CP-3) and is the bundle's background window (<see cref="HotkeyForm"/>): hidden until the
/// hotkey, hidden again on Enter, Escape and another program coming to the front, with the front given back.
/// </summary>
public sealed class ClipForm : HotkeyForm
{
    private const int WM_CLIPBOARDUPDATE = 0x031D;


    /// <summary>How long after the window hid a paste waits for the program to be in front again (CP-4.1).</summary>
    private const int PasteDelayMs = 150;

    /// <summary>A clipboard another program holds open is read again after this long (CP-3.3).</summary>
    private const int RetryMs = 100;

    /// <summary>How many times a change of the clipboard is read in all, the first read included: the first and two again at most (CP-3.3).</summary>
    private const int ReadAttempts = 3;

    private readonly ClipSettings _settings;
    private readonly ClipHistory _history;
    private readonly MenuStrip _menu = new();

    private readonly StatusStrip _status = new();
    private readonly ToolStripStatusLabel _countLabel;
    private readonly ToolStripStatusLabel _recordingLabel;
    private readonly ToolStripMenuItem _pauseItem;

    private IReadOnlyList<ClipEntry> _matches = [];
    private bool _paused;

    public ClipForm(bool hidden, ClipSettings settings, string? settingsError)
        : base(AxClipApp.Name, settings, ClipSettings.DefaultPath, settingsError, hidden)
    {
        _settings = settings;
        // CP-3.4: the history lives in memory only; a kept one an earlier version left in the file was removed as the
        // settings were loaded, and that is said once, at the first showing.
        _history = new ClipHistory();
        SayAtStart(settings.KeptHistoryRemoved ? ClipSettings.KeptHistoryRemovedText : null);

        // ---- menus and keys (CP-2.4, CP-5.1, CP-5.2): one command list (docs/axKit/app-kit.md AK-2), each key from the
        // table; the match keys first, as the switch had them ----
        AddMatchKeys(AxClipKeys.NextMatch, AxClipKeys.PreviousMatch, AxClipKeys.FirstMatch, AxClipKeys.LastMatch);
        // The bundle's eight (AX-9.1): Session holds Hide and Quit; Actions the history as a whole; Context what acts on
        // the clip the first match or the selection is on (AX-9.11).
        var clip = new ToolStripMenuItem();
        AddHideAndQuit(clip, AxClipKeys.Hide);
        var actions = new ToolStripMenuItem();
        // Never for axKit Tools, whatever the door: the clearing and a removal have no undo. The door's own question
        // offers the clearing to the user (HoldingAtDoor).
        CommandPalette.NeverForAxKitTools(Add(actions, new Command("C&lear history...", AxClipKeys.ClearHistory, ClearHistory) { Mark = CommandMark.Act }), WithheldReason.GoneForGood);
        var context = new ToolStripMenuItem();
        Add(context, new Command("&Paste", AxClipKeys.Paste, Paste) { Mark = CommandMark.Act, Payload = PastePayload });
        Add(context, new Command("&Copy without pasting", AxClipKeys.CopyOnly, CopyOnly) { Mark = CommandMark.Act });
        Add(context, new Command("&Read in full", AxClipKeys.ReadInFull, ReadInFull) { Mark = CommandMark.Read });
        // Act, as Remove is in every window (docs/axKit/command-language.md CL-7.3): the clip is gone for good, no Ctrl+Z.
        CommandPalette.NeverForAxKitTools(Add(context, new Command("Re&move", AxClipKeys.Remove, RemoveSelected) { Mark = CommandMark.Act }), WithheldReason.GoneForGood);

        var options = new ToolStripMenuItem();
        options.DropDownItems.Add(HotkeyItem());
        _pauseItem = CommandPalette.AsChoice(Add(options, new Command("&Pause recording", AxClipKeys.PauseRecording, TogglePause) { Mark = CommandMark.Change }));
        options.DropDownItems.Add(CreateTextMenu());
        options.DropDownItems.Add(CreateGeneralMenu(StartWithWindowsItem(), SayFirstMatchItem()));
        options.DropDownItems.Add(CreateDeveloperMenu());

        var help = CreateHelpMenu(HelpText.UserGuide, "Windows &resources",
            [("&Clipboard in Windows", "https://support.microsoft.com/windows/clipboard-in-windows-c436501e-985d-1c8d-97ea-fe46ddf338c6")]);

        PlaceMenuBar(_menu, clip, actions, new ToolStripMenuItem(), context, options, help);
        MainMenuStrip = _menu;

        // ---- the field and the items (CP-2.1, AS-D2): HotkeyForm's, named here ----
        SearchField.AccessibleName = "Search the clipboard";
        Matches.DoubleClick += (_, _) => Paste();

        (_countLabel, _recordingLabel) = StatusLayout.Pair(_status);

        Controls.AddRange([Overlay, Matches, SearchField, _status, _menu]);
        ApplyTextFont();
        Fill();
    }

    // ---- what the window bases ask for ----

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

    protected override void ApplyFont(Font font)
    {
        SearchField.Font = font;
        Matches.Font = font;
    }


    protected override IEnumerable<string> DiagnosticsLines =>
    [
        $"Items: {_history.Items.Count}, {(_paused ? "paused" : "recording")}, history in memory",
        $"Hotkey: {_settings.Key}, {(HotkeyRegistered ? "registered" : "not registered")}",
    ];


    /// <summary>The field emptied and the window centred on the screen of the program that had the focus (CP-2.2).</summary>
    protected override void PrepareShowing(Rectangle area, bool keepText)
    {
        if (!NoticeOpen && !keepText)
        {
            SearchField.Clear();
        }

        Fill();
        var width = Math.Max(MinimumSize.Width, area.Width / 3);
        // The bar's height at that width, every row of it (bundle AX-9.1: it wraps in a narrow window), not at the width it has now.
        var bar = MenuBarHeightAt(_menu, width - (Width - ClientSize.Width));
        var height = Math.Max(MinimumSize.Height, Height - ClientSize.Height + bar + SearchField.Height + Matches.ItemHeight * 12 + _status.Height + 4);
        Bounds = new Rectangle(area.Left + (area.Width - width) / 2, area.Top + (area.Height - height) / 2, width, height);
    }

    protected override void AfterShowing()
    {
        if (!NoticeOpen)
        {
            SearchField.Select();
        }
    }

    /// <summary>
    /// The hotkey pressed while the window is not in front (CP-2.6, the maintainer's word of 2026-12-22): the bundle's
    /// launch sequence, the hotkey window's one call (<see cref="HotkeyForm.ShowWithSelection"/>): the text selected in
    /// the program in front read first (UI Automation alone, no key sent, the clipboard never read for it, nothing from a
    /// console, a password field or a sensitive window of axKit's, SR-104), then the window with it in the search field,
    /// selected whole, the items made from it and said as typed words are. Nothing to take from: the plain showing.
    /// </summary>
    protected override bool OnHotkey() => ShowWithSelection(ClipHistory.SearchFrom);

#if AXKIT_TEST_BUILD
    /// <summary>
    /// A second start's "show" (CP-1.1): in a test run alone, with <see cref="AxClipApp.SearchKeyRequest"/> and its
    /// words, the hotkey with them as the selection taken (CP-2.6), the window scripts' door, compiled into the Test build
    /// alone (docs/axKit/test-build.json); otherwise the window's own showing, the base's, which Release has alone.
    /// </summary>
    protected override Action? TakeHandOver(HandOver message) =>
        AxClipApp.Requests && message.Verb == AppMessage.Show && message.Paths is [AxClipApp.SearchKeyRequest, var words]
            ? () => ShowTaken(ClipHistory.SearchFrom(words))
            : base.TakeHandOver(message);
#endif

    /// <summary>CP-2.6: the field emptied as the window hides, so that a selection taken (or anything typed) is not kept in the hidden window until the next showing; nothing is heard of it.</summary>
    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (!Visible && !IsDisposed && !Disposing && SearchField.TextLength > 0)
        {
            SearchField.Clear();
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (!AddClipboardFormatListener(Handle))
        {
            Log.Error("The clipboard listener could not be added");
        }
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        RemoveClipboardFormatListener(Handle);
        base.OnHandleDestroyed(e);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_CLIPBOARDUPDATE)
        {
            // After the writer has let the clipboard go; one still held is read again after RetryMs, three reads in all.
            BeginInvoke(() => ReadClipboard(1));
        }

        base.WndProc(ref m);
    }

    // ---- what is kept (CP-3) ----

    /// <summary>
    /// A change of the clipboard: its text kept when the policy says so (CP-3.1), the list made again; a clipboard
    /// another program holds open read again a little later (CP-3.3), <see cref="ReadAttempts"/> reads in all.
    /// Nothing is said: a copy is the user's own act in another program. The marks and the text are read in three
    /// steps, so the clipboard's sequence number is taken before and after: when it changed, another copy landed in
    /// between (a password's would otherwise be read with the marks of the copy before it), and the whole is read
    /// again as a held clipboard is.
    /// </summary>
    private void ReadClipboard(int attempt)
    {
        // The one way to read again, from the three places that need it: a held clipboard, no text yet, a change
        // while reading. After the last attempt the copy is left out and logged.
        void ReadAgain()
        {
            if (attempt < ReadAttempts)
            {
                Do(async () =>
                {
                    await Task.Delay(RetryMs);
                    ReadClipboard(attempt + 1);
                });
            }
            else
            {
                Log.Info("The clipboard could not be read");
            }
        }

        string? text;
        bool excluded;
        int? historyValue;
        var sequence = PrivateClipboard.Sequence;
        try
        {
            if (!AxClipboard.ContainsText())
            {
                // A program may empty the clipboard and fill it in two steps: no text yet is read again as a held
                // clipboard is, then let go without a word (the NVDA pass missed one of three copies made by
                // clip.exe, 2026-11-01).
                if (attempt < ReadAttempts)
                {
                    ReadAgain();
                }

                return;
            }

            excluded = PrivateClipboard.HasExcludingFormat();
            // A value that is there and cannot be read comes back as 0, which keeps the copy out (CP-3.1).
            historyValue = PrivateClipboard.FlagValue(ClipboardFormats.History, Handle);
            text = AxClipboard.GetText();
        }
        catch (ExternalException)
        {
            // The clipboard is held open by another program.
            ReadAgain();
            return;
        }

        if (PrivateClipboard.Sequence != sequence)
        {
            ReadAgain();
            return;
        }

        if (!ClipPolicy.Keeps(text, excluded, historyValue, _paused))
        {
            return;
        }

        var keep = Selected?.Text;
        _history.Add(text!);
        Fill(keep);
    }

    private void TogglePause()
    {
        _paused = !_paused;
        _pauseItem.Checked = _paused;
        UpdateStatus();
        Announce(_paused ? "Recording paused" : "Recording", true);
    }

    // ---- the items (CP-2.3, CP-2.4) ----

    private ClipEntry? Selected => Matches.SelectedIndex >= 0 && Matches.SelectedIndex < _matches.Count ? _matches[Matches.SelectedIndex] : null;

    protected override int MatchCount => _matches.Count;

    protected override string SpokenMatch(int index) => ClipHistory.Spoken(_matches[index], index, _matches.Count);

    protected override string NothingSaid => _history.Nothing(SearchField.Text);


    protected override void Refill() => Fill();

    /// <summary>The list made again from the typed text, the selection on <paramref name="keep"/> when it is still there, the newest otherwise.</summary>
    private void Fill(string? keep = null)
    {
        _matches = _history.Find(SearchField.Text);
        var index = keep is null ? 0 : Math.Max(0, _matches.ToList().FindIndex(entry => entry.Text == keep));
        ShowMatches(_matches.Select(entry => entry.Label).ToList(), _history.Nothing(SearchField.Text), $"Clipboard, {_matches.Count}", index);
        UpdateStatus();
    }

    private void UpdateStatus()
    {
        var count = _history.Items.Count;
        _countLabel.Text = count == 1 ? "1 item" : $"{count} items";
        _recordingLabel.Text = _paused ? "Paused" : "Recording";
        StatusLayout.Fit(_status, _countLabel, _recordingLabel);
    }


    // ---- using an item (CP-4) ----

    /// <summary>Enter (CP-4.1): the item on the clipboard, the window hidden with the front given back, then Ctrl+V once that program is in front again.</summary>
    private void Paste()
    {
        if (Selected is not { } entry)
        {
            Announce(_history.Nothing(SearchField.Text), true);
            return;
        }

        if (!CopyText(entry.Text, null))
        {
            return;
        }

        var target = ForegroundBefore;
        Log.Info("Hidden: a paste");
        HideWindow();
        Do(async () =>
        {
            await Task.Delay(PasteDelayMs);
            if (ClipPaste.SendsCtrlV(target, GetForegroundWindow()))
            {
                KeySender.SendCtrlV();
                Log.Info("Pasted");
            }
            else
            {
                // CP-D3: nothing typed into a window the user did not come from; the text waits on the clipboard.
                Log.Info("The paste was left undone: another window is in front");
            }
        });
    }

    /// <summary>
    /// What Paste sends, for the question a run through axKit Tools asks (docs/axKit/mcp.md MC-7.3a): the window it goes into,
    /// named by its title and program as <see cref="Paste"/> finds it (<c>ForegroundBefore</c>, the one window a paste
    /// ever goes to, CP-D3), and the selected clip whole; the window's handle and the clip are what the user's Yes
    /// compares, so a paste into another window or of another clip is not run.
    /// </summary>
    private AxKit.Core.Mcp.RunPayload PastePayload()
    {
        var target = ForegroundBefore;
        var (program, title) = WindowOwner.Describe(target);
        return AxKit.Core.Mcp.McpRun.SentPaste(Selected?.Text, AxKit.Core.Mcp.McpRun.WindowNamed(program, title), target);
    }

    /// <summary>Shift+Enter (CP-4.2).</summary>
    private void CopyOnly()
    {
        if (Selected is not { } entry)
        {
            Announce(_history.Nothing(SearchField.Text), true);
            return;
        }

        // No word of it (the maintainer's choice of 2026-11-23): NVDA speaks the window the hide gives the front back
        // to, and never heard a "Copied" said as the window hid. Coming back is the sign; a copy that failed stays and says why.
        if (CopyText(entry.Text, null))
        {
            HideWindow();
        }
    }

    /// <summary>Read in full, F7 (CP-4.3): the whole text in a notice.</summary>
    private void ReadInFull()
    {
        if (Selected is not { } entry)
        {
            Announce(_history.Nothing(SearchField.Text), true);
            return;
        }

        var lines = entry.LineCount;
        ShowNotice(Notice.Plain($"Clipboard text, {lines} {(lines == 1 ? "line" : "lines")}", entry.Text).ByUser() with { Recorded = "Clipboard text" });
    }

    private void RemoveSelected()
    {
        if (Selected is not { } entry)
        {
            Announce(_history.Nothing(SearchField.Text), true);
            return;
        }

        var index = Matches.SelectedIndex;
        _history.Remove(entry);
        Fill();
        if (_matches.Count > 0)
        {
            Matches.SelectedIndex = Math.Min(index, _matches.Count - 1);
        }

        Announce("Removed", true);
    }

    private void ClearHistory()
    {
        var count = _history.Items.Count;
        if (count == 0)
        {
            Announce("The clipboard history is empty", true);
            return;
        }

        // Held by time all the same (Notice.ByUser, AX-6.4): its default loses the clipboard history.
        ShowNotice(Notice.Ask(ClearQuestion, count == 1 ? "Its item cannot be brought back." : $"Its {count} items cannot be brought back.", "C&lear", ClearNow).ByUser() with { Recorded = ClearQuestion });
    }

    /// <summary>The title of the question before the history is cleared, and its words in the recent actions.</summary>
    private const string ClearQuestion = "Clear the clipboard history?";

    /// <summary>The history emptied and said: Clear history's answer, and the door's own clearing before it opens (<see cref="HoldingAtDoor"/>).</summary>
    private void ClearNow()
    {
        _history.Clear();
        Fill();
        Announce("Clipboard history cleared", true);
    }

    /// <summary>
    /// What the door's notice asks about (the maintainer, 2026-12-03): the history's
    /// count, read as the notice opens and again at the answer, the window's own clearing, done before the door opens,
    /// and the sentence its details say of a copy made while the door is open (<see cref="CopiedWhileOpen"/>).
    /// </summary>
    protected override DoorHolding? HoldingAtDoor => new("history", () => _history.Items.Count, () => _history.Changes, ClearNow, CopiedWhileOpen);

    /// <summary>CP-6.4: the door's details say that a copy made while it is open joins the history, where an AI assistant reads it.</summary>
    private const string CopiedWhileOpen = "What you copy while it is open to axKit Tools joins the history, and an AI assistant can read it there.";

    // ---- the clipboard's listener (CP-3); the marks are read through AxKit.Forms/PrivateClipboard, the paste's keys are AxKit.Forms/KeySender (CP-D3) ----

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AddClipboardFormatListener(nint hwnd);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RemoveClipboardFormatListener(nint hwnd);
}
