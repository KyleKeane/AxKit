using AxHelp.Core;
using AxKit.Core;
using AxKit.Core.Ai;
using AxKit.Core.Events;
using AxKit.Forms;
using static AxKit.Forms.User32;

namespace AxHelp;

/// <summary>
/// axHelp's window (SPEC.md HE-2, HE-3; the user's ask of 2026-11-10: "just like axClaude ... a seamless conversation"):
/// a background process on <see cref="HotkeyForm"/> with two hotkeys. The conversation's hotkey brings up the
/// conversation, an axChatCloud window on Claude's working folder titled "axHelp", started when none is open
/// (<see cref="OpenConversation"/>); the screenshot's hotkey takes a picture of the window in front into that folder and
/// puts its path into the conversation's message field. The window itself, shown by a start without the hotkey, is one
/// text that says this, with the menus. Nothing of the conversation is here: it is axChatCloud's and Claude Code's.
/// </summary>
public sealed class HelpForm : HotkeyForm
{
    /// <summary>The conversation window's title, axChatCloud's <c>--title</c> (the user's ask: "just say axHelp").</summary>
    public const string ConversationTitle = "axHelp";

    private readonly HelpSettings _settings;
    private readonly MenuStrip _menu = new();
    private readonly StatusStrip _status = new();
    private readonly AxKitTextBox _text = new()
    {
        Multiline = true,
        ReadOnly = true,
        Dock = DockStyle.Fill,
        AccessibleName = "axHelp",
        TabIndex = 0,
    };

    private readonly string? _picture;

    /// <summary>The kind's place, and the text of the window's own table (<see cref="AxHelpPlaces"/>, docs/axKit/workflow-graph.md WG-1.1).</summary>
    protected override IReadOnlyList<(Place Place, Control Control)> Places => [.. base.Places, (AxHelpPlaces.Text, _text)];

    /// <summary>axHelp started with --hidden, as at sign-in (HE-2.7): the one start that may start the conversation hidden too.</summary>
    private readonly bool _startedHidden;

    /// <summary>
    /// The process axHelp last started for the conversation, kept so that a press while its window is still coming up
    /// waits for that window, however long, and never starts a second one, and so that Quit can end a process whose
    /// window never came (<see cref="Conversation"/>); null before any start and once it has ended.
    /// </summary>
    private System.Diagnostics.Process? _conversation;

    /// <summary>
    /// HE-2.10: the selection that waits for a conversation started hidden for it, handed over once its window exists
    /// (<see cref="HandSelectionWhenOpen"/>); a later press replaces it, so that the field gets one text. Null when none
    /// waits. Kept in memory alone, never logged.
    /// </summary>
    private string? _pendingSelection;

    /// <summary>Whether the process axHelp started for the conversation still runs.</summary>
    private bool ConversationProcessRuns
    {
        get
        {
            if (_conversation is not { } process)
            {
                return false;
            }

            try
            {
                if (!process.HasExited)
                {
                    return true;
                }
            }
            catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                // Not ours to ask any more: as ended.
            }

            process.Dispose();
            _conversation = null;
            return false;
        }
    }

    /// <summary>
    /// The conversation's window started on Claude's working folder (HE-2.1), its process kept in place of the one
    /// before. The folder is trusted for Claude Code first (axChatCloud's stream asks before it works in a folder not
    /// trusted, docs/axChatCloud/stream-mode.md SM-7.1, which a hidden window would wait on unseen): it is axHelp's own,
    /// and its files that Claude Code would obey were checked just before (HE-2.9). The trust is the one write of the
    /// consent file left on a window's thread (root rule 3), named with why in <c>ConsentOffThreadTests</c>: it is made
    /// once for the folder, the conversation's window reads it as it starts, and the start follows the hotkey in the
    /// same breath, which keeps this process's right to bring that window to the front.
    /// </summary>
    private void StartConversation(string folder, string? message, bool hidden = false)
    {
        if (!FolderTrust.IsTrusted(AppPaths.ConsentFile, folder))
        {
            Log.Info(FolderTrust.Trust(AppPaths.ConsentFile, folder, BundleInfo.Version, DateTime.Now)
                ? "Claude's working folder trusted for Claude Code"
                : "Claude's working folder could not be trusted for Claude Code: the consent file did not take it, and the conversation asks");
        }

        _conversation?.Dispose();
        _conversation = WindowMenu.StartKept(Dispatch.AxChatCloud, HelpSettings.ConversationArguments(folder, _settings.Model, message, hidden));
    }

    /// <param name="picture">A picture file the start named (HE-3.3): put into the conversation once the window is made.</param>
    public HelpForm(bool hidden, HelpSettings settings, string? settingsError, string? picture)
        : base(AxHelpApp.Name, settings, HelpSettings.DefaultPath, settingsError, hidden || picture is not null)
    {
        _settings = settings;
        _picture = picture;
        _startedHidden = hidden && picture is null;
        // The window's own title differs from the conversation's, so that a second start never takes one for the other (HE-1.2).
        Title = AxHelpApp.WindowTitle;

        // ---- menus and keys (HE-6): one command list (docs/axKit/app-kit.md AK-2) ----
        // The bundle's eight (AX-9.1): Session holds Hide and Quit; Actions what axHelp does.
        var first = new ToolStripMenuItem();
        AddHideAndQuit(first, AxHelpKeys.Hide);
        var actions = new ToolStripMenuItem();
        Add(actions, new Command("&Open the conversation", AxHelpKeys.OpenConversation, () => OpenConversation(null)) { Mark = CommandMark.Act });
        // Ctrl+Enter, the bundle's main action (AX-8.10), is a second key of Open the conversation (the maintainer,
        // 2026-11-26): it sends nothing until you type and press Enter there.
        AddKey(KeyKind.Acts, new Command("Open the conversation", BundleKeys.MainAction, () => OpenConversation(null)) { Mark = CommandMark.Act });
        Add(actions, new Command("Put a picture &file into the conversation...", AxHelpKeys.PictureFile, ChoosePicture) { Mark = CommandMark.Act });
        Add(actions, new Command("Open the last &screenshot in axPreview", AxHelpKeys.OpenScreenshot, OpenLastScreenshot) { Mark = CommandMark.Open });
        actions.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("Claude's &working folder", null, (_, _) => OpenAiWorkingFolder()), CommandMark.Open));

        var options = new ToolStripMenuItem();
        options.DropDownItems.Add(HotkeyItem());
        // HE-2.3: the conversation's own model, given at its start, so that Claude Code's saved default never changes it.
        var model = new ToolStripMenuItem("Conversation &model");
        _ = new ChoiceItems<string>(model, HelpSettings.Models.Select(choice => (choice.Model, choice.Label)), _settings.Model, chosen =>
        {
            ChangeSettings<HelpSettings>(settings => settings.Model = chosen);
            Announce(FindConversation() != 0 ? $"{chosen}, from the conversation's next start: in its window, Session, End Claude and close this window, then the hotkey" : chosen, true);
        });
        options.DropDownItems.Add(model);
        // HE-2.7, HE-D9: off at first. On, Claude Code is loaded from sign-in, for a first press as quick as the later
        // ones; the item is all there is of it: no prompt, no reminder.
        options.DropDownItems.Add(Toggle("&Keep the conversation ready in the background", _settings.KeepConversationReady, v =>
        {
            ChangeSettings<HelpSettings>(settings => settings.KeepConversationReady = v);
            Announce(v
                ? "On: from axHelp's next start in the background, as at sign-in, Claude Code is started with it, may contact Anthropic then, and stays in memory"
                : "Off: Claude Code starts at the first press of the hotkey; closing the conversation still hides it", true);
        }, CommandMark.Act));
        options.DropDownItems.Add(CreateTextMenu());
        options.DropDownItems.Add(CreateGeneralMenu(StartWithWindowsItem()));
        options.DropDownItems.Add(CreateDeveloperMenu());

        var help = CreateHelpMenu(HelpText.UserGuide, "Claude &resources",
            [("&Claude Code", "https://code.claude.com/docs/en/overview")]);

        // The bundle's menus (AX-9.1), Window, axKit and Help, end the bar in every window.
        PlaceMenuBar(_menu, first, actions, new ToolStripMenuItem(), new ToolStripMenuItem(), options, help);
        MainMenuStrip = _menu;

        StatusLayout.Pair(_status);
        Controls.AddRange([Overlay, _text, _status, _menu]);
        ApplyTextFont();
        FillText();
    }

    // ---- what the window base asks for ----

    protected override string Shortcuts => HelpText.Shortcuts;

    protected override void HideForNotice() => _text.Visible = false;

    protected override void ShowAfterNotice() => _text.Visible = true;

    protected override Control FocusTarget => _text;

    protected override void ApplyFont(Font font) => _text.Font = font;

    protected override IEnumerable<string> DiagnosticsLines =>
    [
        $"Hotkey: {_settings.Key}, {(HotkeyRegistered ? "registered" : "not registered")}",
        $"Screenshot hotkey: {_settings.ScreenshotKey}, {(ExtraHotkeyRegistered(0) ? "registered" : "not registered")}",
        $"Conversation open: {(FindConversation() != 0 ? "yes" : "no")}",
    ];

    // ---- HotkeyForm: no list of matches here; the window is one text ----

    protected override int MatchCount => 0;

    protected override string SpokenMatch(int index) => string.Empty;

    protected override string NothingSaid => string.Empty;

    protected override void Refill()
    {
    }

    protected override void PrepareShowing(Rectangle area, bool keepText)
    {
        FillText();
        var width = Math.Max(MinimumSize.Width, area.Width / 3);
        var height = Math.Max(MinimumSize.Height, area.Height / 2);
        Bounds = new Rectangle(area.Left + (area.Width - width) / 2, area.Top + (area.Height - height) / 2, width, height);
    }

    protected override void AfterShowing()
    {
        if (!NoticeOpen)
        {
            _text.Select();
            _text.SelectionStart = 0;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        // A former name's sign-in start is removed; its verb still starts axHelp (Dispatch.Former).
        foreach (var former in Dispatch.Former.Where(former => former.Now == Dispatch.AxHelp))
        {
            SignInStart.Apply(former.Name, former.Verb, false);
        }
        if (_picture is not null)
        {
            BeginInvoke(() => PutPicture(_picture));
        }
        else if (_startedHidden)
        {
            BeginInvoke(StartConversationHidden);
        }
    }

    /// <summary>
    /// axHelp ends (Quit axHelp, an update's close; never a hide): the conversation is asked to end with it, hidden
    /// or on view (HE-1.3), since with axHelp gone nothing would bring a hidden one back and its Claude Code would run
    /// on unseen. Asked, not made to: a conversation with something to lose (Claude at work, a message typed, a
    /// question waiting) comes up and asks its own question (axChatCloud FR-9.6), and axHelp ends all the same, since
    /// its own process holds nothing. A process started a moment ago whose window does not exist yet is ended itself.
    /// Not at Windows' own end, which closes the conversation's window itself.
    /// </summary>
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (e.Cancel || e.CloseReason == CloseReason.WindowsShutDown)
        {
            return;
        }

        var open = FindConversation();
        switch (Conversation.AtQuit(open != 0, ConversationProcessRuns))
        {
            case ConversationEnd.AskToEnd:
                Log.Info("The conversation asked to end with axHelp");
                AppMessage.SendTo(open, ConversationTitle, AppMessage.End, []);
                break;
            case ConversationEnd.EndProcess:
                Log.Info("The conversation's process, started and without a window yet, ended with axHelp");
                try
                {
                    _conversation?.Kill(entireProcessTree: true);
                }
                catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
                {
                    Log.Error("The conversation's process could not be ended: " + ex.Message);
                }

                break;
        }
    }

    /// <summary>
    /// The conversation started hidden as axHelp starts hidden (HE-2.7), so that Claude Code is loaded at the first
    /// press: only with the setting on, axChatCloud's agreement for Claude Code already given (read from the bundle's
    /// consent file, nothing shown) and Claude Code installed; and never a second conversation.
    /// </summary>
    private void StartConversationHidden()
    {
        var agreed = Consent.Given(AppPaths.ConsentFile, Dispatch.Of(Dispatch.AxChatCloud).ConsentApp, ConsentTarget.ClaudeCode.Program);
        var installed = ClaudeCodeProgram.Find(null) is not null;
        if (!HelpSettings.StartsConversationHidden(_startedHidden, _settings.KeepConversationReady, agreed, installed)
            || Conversation.Next(FindConversation() != 0, ConversationProcessRuns, _yesBeingWritten) != ConversationStep.Start)
        {
            Log.Info($"The conversation not started ahead: the setting {(_settings.KeepConversationReady ? "on" : "off")}, agreed {agreed}, Claude Code {(installed ? "found" : "not found")}");
            return;
        }

        if (!AiWorkingFolder(out var folder))
        {
            return;
        }

        PrepareWorkingFolder(folder);
        // HE-2.9: never a silent start in a folder with files Claude Code would obey and the user has not accepted;
        // the start waits for the user's next ask, which shows the notice.
        // Security rule SR-61: Before axHelp starts its conversation in a folder.
        if (AiFolderCheck.NotAccepted(folder, AppPaths.ConsentFile, WorkingFolderFiles.Obeyed) is { Count: > 0 } files)
        {
            Log.Info($"The conversation not started ahead: {files.Count} files in Claude's working folder wait for the user's word");
            return;
        }

        Log.Info("The conversation started hidden, to be ready for the hotkey");
        // A moment at which Claude Code runs and may contact Anthropic without the user's key: axHelp's own start in
        // the background (sign-in), only with the setting the user turned on (HE-2.7, HE-D9; PRIVACY.md names it).
        // The start itself is WindowMenu.StartKept's outside call; Claude Code's is the console window's.
        StartConversation(folder, null, hidden: true);
    }

    /// <summary>
    /// The conversation's hotkey (HE-2.1, HE-2.10): the conversation, never this window, with the text selected in the
    /// program in front, through the bundle's launch sequence (<see cref="HotkeyForm.TakeSelectionThen"/>: read before
    /// anything of axKit takes the front, UI Automation alone, no key sent, the clipboard never read for it, nothing from a
    /// console, a password field or a sensitive window of axKit's, SR-104), put into its message field selected whole
    /// (<see cref="OpenConversation"/> with <c>selected</c>), sent only by the user's own Enter. Nothing to take from (a
    /// window of axHelp's own in front, a test run): the conversation as before. The conversation itself in front takes
    /// nothing either: the sequence refuses a window of this process alone, and the conversation is axChatCloud's, whose
    /// own text, a draft selected in its field among it, would come back into the field doubled.
    /// </summary>
    protected override bool OnHotkey()
    {
        if (GetForegroundWindow() is var front && front != 0 && front == FindConversation())
        {
            Log.Info("The hotkey pressed in the conversation: nothing taken");
            OpenConversation(null);
            return true;
        }

        if (!TakeSelectionThen(selection => OpenConversation(selection.Length > 0 ? selection : null, selected: selection.Length > 0)))
        {
            OpenConversation(null);
        }

        return true;
    }

    /// <summary>The screenshot's hotkey (HE-3.1, HE-4.1): the window in front, at this moment, into the conversation; said by this window's text, never in Options.</summary>
    protected override IReadOnlyList<ExtraHotkey> ExtraHotkeys => [new(null, () => TakeScreenshot(GetForegroundWindow()))];

    /// <summary>
    /// A second start (HE-1.2): "show" shows this window; "open" with a picture puts it into the conversation. In a test
    /// run alone, "show" with the window scripts' switch and its words is the hotkey with them as the selection taken
    /// (HE-2.10), the window scripts' door: a test run's hotkey takes nothing. The door is compiled into the Test build
    /// alone (docs/axKit/test-build.json).
    /// </summary>
    protected override Action? TakeHandOver(HandOver message)
    {
        if (message.Verb == AppMessage.Open && message.Paths.Count == 1)
        {
            return () => PutPicture(message.Paths[0]);
        }

#if AXKIT_TEST_BUILD
        if (AxHelpApp.Requests && message.Verb == AppMessage.Show && message.Paths is [AxHelpApp.SelectionRequest, var words])
        {
            var line = LaunchText.From(words);
            return () => OpenConversation(line.Length > 0 ? line : null, selected: line.Length > 0);
        }

#endif
        return base.TakeHandOver(message);
    }

    private void FillText() =>
        _text.Text = HelpText.Window(_settings.Key.ToString(), _settings.ScreenshotKey.ToString(), ExtraHotkeyRegistered(0) || !IsHandleCreated,
            AiSettings.Load(AiSettings.DefaultPath, out _).ResolvedWorkingFolder()).ReplaceLineEndings("\r\n");

    // ---- the conversation (HE-2) ----

    /// <summary>
    /// The conversation's window, on view or hidden by its close (HE-1.3): the window titled "axHelp" of another
    /// process of this very program file, found where a second start finds a hidden hotkey window
    /// (<see cref="HotkeyForm.FindRunning"/>; the Window menu's list holds visible windows only); 0 when none.
    /// </summary>
    private static nint FindConversation() => FindRunning(ConversationTitle);

    /// <summary>
    /// The conversation brought up (HE-2.1): the open one to the front, with <paramref name="message"/> put into its
    /// message field (axChatCloud's "message" hand-over); or a new axChatCloud window on Claude's working folder with
    /// <c>--title axHelp</c> and <c>--message</c>, which continues the folder's last conversation (axChatCloud FR-9.1).
    /// This window hides first, so that the conversation comes up in front. Before a start, the files in the folder
    /// that Claude Code would obey and the user has not accepted are asked about (HE-2.9, <see cref="AskAboutFiles"/>);
    /// <paramref name="yes"/> is the user's Start anyway just given: after one the consent file took, the check decides
    /// again and finds it (or asks again about what came or changed while the notice stood open); one the file did not
    /// take skips the check for its folder alone and only while the files are as they were shown
    /// (<see cref="AiFolderCheck.SkipsCheck"/>). <paramref name="shownBefore"/> is whether this window was in sight
    /// before the first question, which Start anyway hands on: the window is in sight then only for the question, so a
    /// second question's Cancel puts it back out of sight as the first one's would have. Null: as it is now.
    /// <paramref name="selected"/>: the message is the text selected in another program (HE-2.10), handed over as a
    /// "selection", which the conversation selects whole in its field, and never put on a command line, which every
    /// program of the account can read: a conversation not yet open is started hidden without it, and the text waits for
    /// its window and goes by the hand-over, which brings the window up.
    /// </summary>
    private void OpenConversation(string? message, StartAnyway? yes = null, bool? shownBefore = null, bool selected = false)
    {
        var shown = shownBefore ?? Visible;
        if (Visible)
        {
            HideWindow(giveBack: false);
        }

        if (_pendingSelection is not null)
        {
            // HE-2.10: a conversation started hidden for a selection comes up by that one hand-over. A later press replaces
            // what it will hand, and hands nothing itself, so that the field gets one text, selected whole.
            if (selected && message is not null)
            {
                _pendingSelection = message;
                Log.Info("A later selection replaces the one that waits for the conversation");
            }

            return;
        }

        var open = FindConversation();
        var step = Conversation.Next(open != 0, ConversationProcessRuns, _yesBeingWritten);
        if (step == ConversationStep.HandOver)
        {
            // The window brings itself up, hidden or behind others, and puts the focus in its message field (axChatCloud
            // FR-9.6): "show", or the "message" with its text. The hand-over passes on this process's right to the front.
            Log.Info("The conversation brought up");
            var handed = message is null
                ? AppMessage.SendTo(open, ConversationTitle, AppMessage.Show, [])
                : AppMessage.SendTo(open, ConversationTitle, selected ? AppMessage.Selection : AppMessage.Message, [message]);
            if (!handed)
            {
                WindowMenu.Activate(open);
            }

            return;
        }

        if (step == ConversationStep.Wait)
        {
            // Started (the start in the background, or a first press) and its window not made yet, or the user's Start
            // anyway still being written: wait for that one, never a second conversation or a second question. Nothing
            // is read or written while waiting; the user's Start anyway and whether this window was in sight before it
            // go on with the next look, as they came.
            After(300, () => OpenConversation(message, yes, shown, selected));
            return;
        }

        if (!AiWorkingFolder(out var folder))
        {
            return;
        }

        PrepareWorkingFolder(folder);
        // Security rule SR-61: Before axHelp starts its conversation in a folder.
        if (AiFolderCheck.NotAccepted(folder, AppPaths.ConsentFile, WorkingFolderFiles.Obeyed) is { Count: > 0 } files
            && !AiFolderCheck.SkipsCheck(yes, folder, AiFolderCheck.Mark(files)))
        {
            AskAboutFiles(folder, files, message, shown, selected);
            return;
        }

        // HE-2.10: a selection never goes on the command line; it waits for the window and goes by the hand-over. The
        // window starts hidden (axChatCloud's --hidden, as the start ahead's) and the hand-over brings it up with the
        // text in its field, so that it never shows without it and nothing lands under the user's typing.
        StartConversation(folder, selected ? null : message, hidden: selected);
        if (_conversation is null)
        {
            // HE-2.1a (bundle AX-7.3e, the maintainer's decision of 2026-12-21): the key is pressed in another program,
            // where NVDA would not hear this window: the sound of a failure, then one fixed sentence through the door, a
            // Windows notification from the hidden window. The reason is in the log already (WindowMenu.StartKept).
            Log.Info("The conversation did not start");
            EventDoor.Raise(EventKind.Failed);
            EventDoor.SayOrNotify(EventKind.Failed, this, Conversation.NotStarted);
        }
        else
        {
            Log.Info("The conversation started");
            if (selected && message is not null)
            {
                _pendingSelection = message;
                After(300, () => HandSelectionWhenOpen());
            }
        }

        Do(GiveForegroundBackLaterAsync);
    }

    /// <summary>
    /// HE-2.10: the selection for a conversation just started hidden, handed over as a "selection" once its window
    /// exists, however long that takes while its process runs, as a press meanwhile waits for it; never a second start.
    /// The hand-over brings the window up (axChatCloud FR-9.6, as a "message" does), with what was raised while it was
    /// hidden (a notice, the folder's question) shown as on its arrival. The text is the one that waits,
    /// <c>_pendingSelection</c>, which a later press replaces. A hand-over the window did not take is tried once more
    /// (<paramref name="again"/>); refused again, the window is brought up by the plain "show" a press hands over, so that
    /// nothing waits in a hidden window, and the failure is said (<see cref="SayNotHandedOver"/>); a process that ended
    /// without a window is a start that did not happen, said the same way. The text is lost then, and named nowhere.
    /// </summary>
    private void HandSelectionWhenOpen(bool again = false)
    {
        if (IsDisposed || _pendingSelection is not { } selection)
        {
            return;
        }

        var open = FindConversation();
        if (open != 0)
        {
            if (AppMessage.SendTo(open, ConversationTitle, AppMessage.Selection, [selection]))
            {
                _pendingSelection = null;
                Log.Info("The selection handed to the conversation just started");
                return;
            }

            if (!again)
            {
                Log.Info("The conversation just started did not take the selection: tried once more");
                After(300, () => HandSelectionWhenOpen(again: true));
                return;
            }

            _pendingSelection = null;
            Log.Info("The conversation just started did not take the selection again: brought up without it");
            if (!AppMessage.SendTo(open, ConversationTitle, AppMessage.Show, []))
            {
                WindowMenu.Activate(open);
            }

            SayNotHandedOver();
            return;
        }

        if (ConversationProcessRuns)
        {
            After(300, () => HandSelectionWhenOpen(again));
            return;
        }

        _pendingSelection = null;
        Log.Info("The selection was not handed over: the conversation ended before its window came");
        SayNotHandedOver();
    }

    /// <summary>
    /// HE-2.10, HE-2.1a: the conversation started hidden for the key's selection did not come up with it: the failure's
    /// sound, then the fixed sentence of a start that did not happen through the door, a Windows notification from the
    /// hidden window, as a failed start is heard (bundle AX-7.3e). Never the selection's words.
    /// </summary>
    private void SayNotHandedOver()
    {
        EventDoor.Raise(EventKind.Failed);
        EventDoor.SayOrNotify(EventKind.Failed, this, Conversation.NotStarted);
    }

    /// <summary>
    /// HE-2.9 (`ai-help.md` AH-7.8): before Claude Code starts in a folder with files it would obey that axKit did
    /// not write and the user has not accepted as they are now, this window comes up with the notice that names them all. Open the
    /// folder leaves the notice open; Start anyway remembers the files as they were named, one agreement, and starts; Cancel, the
    /// answer to Enter and Escape, starts nothing, and the window goes back out of sight when it was.
    /// </summary>
    private void AskAboutFiles(string folder, IReadOnlyList<ObeyedFile> files, string? message, bool shown, bool selected)
    {
        // What changed since the user's last yes, for the notice's words alone.
        var since = AiFolderCheck.Compare(folder, AppPaths.ConsentFile, AppPaths.AiFolderFilesFile, files);
        Log.Info($"The conversation waits: {files.Count} files in Claude's working folder that axKit did not write; since the last yes: {since.State}, {since.New.Count} new, {since.Changed.Count} changed, {since.Gone.Count} gone");
        ShowWindowInFront();
        ShowNotice(new Notice(AiFolderCheck.NoticeTitle, AiFolderCheck.NoticeText(files, since),
        [
            new OverlayChoice("&Open the folder", OpenAiWorkingFolder, StaysOpen: true),
            new OverlayChoice("&Start anyway and remember these files", () => Do(async () =>
            {
                // One agreement for the folder in the consent file (bundle AX-11.5a), then the snapshot of the files
                // beside it, written off the window's thread. One the file did not take is logged
                // there and counts for this start alone: the next start names the files again. Nothing is said: this
                // window goes out of sight for the conversation. While it is written, a second start waits
                // (_yesBeingWritten).
                _yesBeingWritten = true;
                bool written;
                try
                {
                    written = await Task.Run(() => AiFolderCheck.Accept(folder, AppPaths.ConsentFile, AppPaths.AiFolderFilesFile, files, BundleInfo.Version, DateTime.Now));
                }
                finally
                {
                    _yesBeingWritten = false;
                }

                if (!IsDisposed)
                {
                    OpenConversation(message, new StartAnyway(folder, AiFolderCheck.Mark(files), written), shown, selected);
                }
            })),
            new OverlayChoice("&Cancel", () =>
            {
                Announce("Not started", true);
                if (!shown)
                {
                    HideWindow();
                }
            }, IsDefault: true, IsCancel: true),
        ]));
    }

    /// <summary>
    /// The user's Start anyway is being written: a second start in that moment (the hotkey, a picture) waits for it, as
    /// for a conversation whose window is not made yet, rather than ask again.
    /// </summary>
    private bool _yesBeingWritten;

    /// <summary>The working folder's two files, written where missing before a start (HE-2.4); a failure is logged, the conversation starts all the same.</summary>
    private static void PrepareWorkingFolder(string folder)
    {
        try
        {
            foreach (var name in WorkingFolderFiles.WriteMissing(folder))
            {
                Log.Info($"Wrote {name} into Claude's working folder");
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The kind of failure and no more: an I/O exception's message holds the path, which is under the user's account.
            Log.Error("The working folder's files could not be written: " + ex.GetType().Name);
        }
    }

    // ---- screenshots and pictures (HE-3) ----

    /// <summary>
    /// The picture of <paramref name="window"/> (HE-3.1, HE-3.2): into the working folder's screenshots folder under the
    /// time, the oldest beyond <see cref="HelpSettings.ScreenshotsKept"/> deleted, the path on the clipboard, and the
    /// path into the conversation with the window named.
    /// </summary>
    private void TakeScreenshot(nint window)
    {
        // HE-3.1a: no picture when the window in front is axKit's and of a sensitive app or of one that cannot be told,
        // nor when such a window of axKit's lies over it inside the picture (every one on view when the picture is a whole
        // screen, not the window's own rectangle); nothing is written, copied or put into the conversation. The bounds
        // judged are the bounds copied.
        var (bounds, own) = ScreenPicture.Bounds(window);
        var (front, above) = WindowOwner.InPicture(window, allOnView: !own);
        if (ScreenshotWindow.Refusal(front, above, ScreenPicture.AreaOf(bounds)) is { } refused)
        {
            // HE-3.1a (bundle AX-7.3e, the maintainer's decision of 2026-12-21): the key is pressed in another program,
            // where NVDA would not hear this window: the refused sound, then the refusal through the door, a Windows
            // notification from the hidden window. A notification never names the sensitive app (Windows keeps it with
            // its time): it gives the fixed sentence; the refusal with the app's name is said by the window in front and
            // logged, never a window's title or anything it shows.
            Log.Info(refused);
            EventDoor.Raise(EventKind.Refused);
            EventDoor.SayOrNotify(EventKind.Refused, this, refused, ScreenshotWindow.Notified(refused));
            return;
        }

        if (!AiWorkingFolder(out var folder))
        {
            return;
        }

        var screenshots = Path.Combine(folder, "screenshots");
        var path = Path.Combine(screenshots, $"{DateTime.Now:yyyy-MM-dd HH.mm.ss}.png");
        if (ScreenPicture.Capture(bounds, path) is { } problem)
        {
            // HE-3.1b (bundle AX-7.3e): the key is pressed in another program, where NVDA would not hear this window: the
            // sound of a failure, then one fixed sentence through the door, a Windows notification from the hidden
            // window or said by the window when it is in front. The reason goes to the log alone.
            Log.Info("The screenshot could not be taken: " + problem);
            EventDoor.Raise(EventKind.Failed);
            EventDoor.SayOrNotify(EventKind.Failed, this, ScreenshotWindow.NotTaken);
            return;
        }

        Log.Info("Screenshot taken of the window in front");
        DeleteOldScreenshots(screenshots);
        CopyText(path, null);
        // The window named for Claude: a sensitive axKit app's by its name alone (MC-4.6).
        var (program, title) = WindowOwner.DescribeForAi(window);
        var named = string.IsNullOrWhiteSpace(title) ? program ?? "the window in front" : $"\"{title}\"";
        OpenConversation($"Screenshot of {named}: {path} ");
    }

    private static void DeleteOldScreenshots(string folder)
    {
        // Data written, screenshots: the older pictures deleted, the newest kept.
        if (KeptFiles.KeepNewest(folder, "*.png", HelpSettings.ScreenshotsKept) is > 0 and var failed)
        {
            Log.Error($"{failed} old screenshot(s) could not be deleted");
        }
    }

    /// <summary>A picture file of the user's into the conversation (HE-3.3): refused, said, when it is not one of the kinds Claude reads.</summary>
    private void PutPicture(string path)
    {
        if (PictureFile.Refusal(path) is { } refusal)
        {
            Announce(refusal, true);
            return;
        }

        OpenConversation($"Picture {Path.GetFileName(path)}: {path} ");
    }

    /// <summary>Ctrl+D: the Windows file picker on the Pictures folder, then the chosen file into the conversation.</summary>
    private void ChoosePicture()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Choose a picture to put into the conversation",
            Filter = PictureFile.Filter,
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
            CheckFileExists = true,
        };
        if (ShowSystemDialog(dialog) == DialogResult.OK)
        {
            PutPicture(dialog.FileName);
        }
    }

    /// <summary>Ctrl+O: the newest screenshot in axPreview, whose reader gives the text in it; the window hidden first.</summary>
    private void OpenLastScreenshot()
    {
        var folder = Path.Combine(AiSettings.Load(AiSettings.DefaultPath, out _).ResolvedWorkingFolder(), "screenshots");
        var last = Directory.Exists(folder) ? Directory.GetFiles(folder, "*.png").OrderByDescending(file => file, StringComparer.Ordinal).FirstOrDefault() : null;
        if (last is null)
        {
            Refuse("No screenshot yet: the screenshot's hotkey takes one");
            return;
        }

        HideWindow(giveBack: false);
        WindowMenu.Start(Dispatch.AxPreview, last);
        Do(GiveForegroundBackLaterAsync);
    }
}
