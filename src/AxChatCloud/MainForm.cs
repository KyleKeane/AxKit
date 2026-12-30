using AxChatCloud.Core;
using AxChatCloud.Core.Streaming;
using AxChatCloud.Core.Transcript;
using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Core.Transcript;
using AxKit.Forms;

namespace AxChatCloud;

/// <summary>
/// axChatCloud's window (SPEC.md §6): the bundle's console window (<see cref="ConsoleForm"/>: the conversation, the
/// message field, the control area, the status bar, the recording, the export, find, the signals and the music)
/// around Claude Code over its stream. What is Claude's stays here: the menus, the attention and the question flow in
/// the control area (D33), the project folder, New session, the restart with --continue. One class in partial files,
/// one per section (see src/AxChatCloud/CLAUDE.md).
/// </summary>
internal sealed partial class MainForm : ConsoleForm
{
    /// <summary>
    /// The one sentence of a stopped Claude with the key that starts it, its text from the key table: a refusal when a
    /// key for Claude meets a Claude Code that is not running, and the words of a window brought up after Claude
    /// stopped while it was put away (FR-9.6).
    /// </summary>
    private static string ClaudeStopped => $"{StoppedText}. {BundleKeys.Text(AxChatCloudKeys.RestartClaude)} starts it";

    /// <summary>The command line's options; its Claude path is cleared when it no longer exists and an install put Claude in its own place.</summary>
    private StartupOptions _options;
    private readonly AppSettings _settings;

    /// <summary>What the window reads of Claude Code (docs/axChatCloud/stream-mode.md SM-3.1): the conversation's lines and the facts, by one class.</summary>
    private readonly StreamModel _model;

    /// <summary>The settle after which what Claude waits on is acted on (FR-7.2, D33): started by the bell and by a change of what waits; <see cref="OnFrameSettled"/> on its tick.</summary>
    private readonly System.Windows.Forms.Timer _attention = new() { Interval = SettleMs };

    /// <summary>Reply speech waits this long after the lines' arrival, so that a question that follows them drops them (D33); <see cref="SpeakHeld"/> on its tick.</summary>
    private readonly System.Windows.Forms.Timer _speechHold = new() { Interval = SpeechHoldMs };

    /// <summary>The reply lines waiting for <see cref="_speechHold"/>; a question's rows among them are dropped once Claude turns out to be waiting, the rest is spoken.</summary>
    private readonly List<Line> _heldLines = [];

    /// <summary>The pass over the transcript, at each change of it, behind the tick and the spoken replies (FR-7.8, FR-7.4).</summary>
    private readonly Arrivals _arrivals = new();
    private ChoiceItems<ReplySpeechMode>? _replySpeechItems;

    private string? _folder;

    /// <summary>The bell rang (FR-7.2): "Done" once the settle is over, unless a question waits.</summary>
    private bool _bellPending;

    /// <summary>The word of the bell that rang last, as the model gave it when it rang (<see cref="StreamModel.BellWords"/>): "Done", or "Done with background work" at the end of a turn Claude Code began by itself (FR-7.3b).</summary>
    private string _doneWords = StreamModel.DoneWords;

    /// <summary>
    /// When the bell last rang, in the system's milliseconds, while the Done it may bring has not been said; 0
    /// otherwise. FR-7.2a (the maintainer's choice of 2026-11-22: "Done" is heard first, then the reply): the bell
    /// and the turn's last reply lines come close together, and those lines would otherwise go to NVDA a quarter of a
    /// second later, before Done was decided, so that Done would be heard only after the whole reply.
    /// </summary>
    private long _doneAwaitedSince;

    /// <summary>Whether reply lines still held wait for a Done (FR-7.2a): the bell rang less than <see cref="DoneFirstMs"/> ago and its Done has not been said.</summary>
    private bool DoneAwaited => _doneAwaitedSince != 0 && Environment.TickCount64 - _doneAwaitedSince < DoneFirstMs;

    /// <summary>The question Claude asked last (shown or not), which the field for the user's own words names and whose step says what comes next.</summary>
    private Question? _askedQuestion;

    /// <summary>Bundle AX-11.6: the line said when the user signs in to Anthropic through Claude Code (/login, or Claude's error asking for it).</summary>
    private const string SignInReminder = "You are signing in to Anthropic through Claude Code; the account and its terms are between you and Anthropic";

    /// <summary>A typed text held back once because it would not do over the stream what the user expects (<see cref="StreamHolds"/>: a ! line, a name the run takes as no command), sent after all when Enter is pressed again with the same text.</summary>
    private string? _keptMessage;

    private bool _readyAnnounced;
    private bool _messageSent;
    /// <summary>Claude's arguments from the command line or the New session notice (FR-8.6); null is the default, --continue (FR-9.1). Restart keeps them.</summary>
    private List<string>? _claudeArgs;

    public MainForm(StartupOptions options, AppSettings settings, string? settingsError)
        : this(options, settings, settingsError, new StreamModel())
    {
    }

    /// <summary>The model is made first so that the base and this class both hold it: the base as a LineStore, this class as Claude's.</summary>
    private MainForm(StartupOptions options, AppSettings settings, string? settingsError, StreamModel model)
        : base(AxChatCloudApp.Name, settings, AppSettings.DefaultPath, settingsError, model, AxChatCloudKeys.Transcript, "Conversation", "Message to Claude")
    {
        _options = options;
        _claudeArgs = options.ClaudeArgs is { } given ? [.. given] : null;
        _settings = settings;
        _model = model;
        // D33, Arrival (the maintainer's decision of 2026-12-23): what the area shows has its name, the question, only
        // while the focus is in it, so that nothing reads it again while he is elsewhere.
        Area.NamedWithFocus = true;
        // FR-8.1: a remembered folder that is never a project (Windows' own, from an older start) is not taken.
        // Bundle AX-9.5a: the remembered folder is looked at only on a drive of this computer.
        string? notOpened = null;
        MarkStartFolder(options.Folder is not null);
        _folder = options.Folder ?? (LocalPaths.AtStart(settings.LastProjectFolder, Directory.Exists, out notOpened) is { } last && !StartupOptions.IsNeverAProject(last) ? last : null);
        SayAtStart(notOpened);
        // Each of these says first what is still owed of what came before it (SayWhatIsOwed, FR-7.2b).
        _model.ResponseStarted += () =>
        {
            SayWhatIsOwed();
            // FR-7.3a: each of the window's own status words can be switched off in Options, Announcements. In a turn
            // Claude Code began by itself the words say that the response is to work in the background (FR-7.3b).
            if (_settings.AnnounceResponding)
            {
                Announce(_model.ResponseWords, false);
            }

            if (_settings.SoundOnBell)
            {
                EventDoor.Raise(EventKind.Responding);
            }
        };
        _model.ReplyArrived += () =>
        {
            // FR-7.3c: a piece of Claude's reply, one stop of the C key, arrived while a message is being typed (the
            // meaning of MC-7.3b), when every key cuts the reply's spoken words: two bells, with the chimes on. One more
            // sound at that moment, queued behind what plays; nothing else of the arrival changes.
            if (ReplyPiece.Rings(MessageBeingTyped, _settings.SoundOnBell))
            {
                EventDoor.Raise(EventKind.ReplyWhileTyping);
            }
        };
        _model.MessageTaken += count =>
        {
            SayWhatIsOwed();
            // FR-7.7: messages that waited went into the conversation, said once for all taken together; the switch
            // of "Sent" and "Queued" holds the words.
            if (_settings.AnnounceSent)
            {
                Announce(ConversationWords.Taken(count), false);
            }
        };
        _model.MessageCancelled += () =>
        {
            SayWhatIsOwed();
            // FR-7.7: a message that waited was cancelled before Claude read it; the same switch holds the words.
            if (_settings.AnnounceSent)
            {
                Announce(StreamModel.CancelledWords, false);
            }
        };
        _model.Announcement += text =>
        {
            SayWhatIsOwed();
            if (_settings.AnnounceClaudeNotices)
            {
                Announce(text, false);
            }
        };
        _model.Bell += () =>
        {
            // FR-7.2a: a Done may follow this bell, and the reply lines not yet spoken wait for it (DoneAwaited).
            // Every bell starts the settle, which says "Done" or shows what Claude asks.
            _doneAwaitedSince = Environment.TickCount64;
            _bellPending = true;
            _doneWords = _model.BellWords;
            _attention.Stop();
            _attention.Start();
        };
        _attention.Tick += (_, _) =>
        {
            _attention.Stop();
            if (_putAway)
            {
                // FR-9.6: a question that arrives while the window is put away waits, unspoken, until it is shown.
                SettledWhilePutAway();
                return;
            }

            OnFrameSettled();
        };
        _speechHold.Tick += (_, _) =>
        {
            // FR-7.2a: while a Done is awaited the held lines stay held, and the timer asks again on its next tick;
            // Done speaks them right after itself (SayDoneBySettle).
            if (!DoneAwaited)
            {
                SpeakHeld();
            }
        };
        WireBackground();
        WireStream();
        BuildMenus();
        SetStatus("Claude: starting", string.Empty);
        UpdateFolderUi();
        ApplyTextFont();
        RestoreWindow();
        if (_options.StartsHidden)
        {
            // FR-9.6: put away from the start, silent, and shown once without activation and without a pixel
            // (ShowWithoutActivation; a maximized window would be activated as it shows, so it starts at its normal
            // size and takes its own state when it is first brought up).
            _putAway = true;
            EventDoor.Muted = true;
            _stateWhenBroughtUp = WindowState;
            WindowState = FormWindowState.Normal;
            Opacity = 0;
        }
    }

    /// <summary>The saved window state of a hidden start, taken when the window is first brought up; null otherwise.</summary>
    private FormWindowState? _stateWhenBroughtUp;

    protected override void OnShown(EventArgs e)
    {
        if (_options.StartsHidden && _putAway)
        {
            // The hidden start (FR-9.6): hidden again before anything else, Claude started below as in any start.
            Hide();
            _front.GiveBack(Handle);
            Log.Info("Started hidden; Claude is loaded for the first showing");
        }

        // The base puts the focus in the field first: a notice shown by what follows (Claude not found) takes it from there and gives it back.
        base.OnShown(e);
        // In a window the stream feeds, the recording holds the stream's lines as Claude Code wrote them (SM-6.5).
        if (_options.RecordPath is { } record)
        {
            StartRecording(record);
        }

        // --message (FR-9.2): the text in the message field, for the user to read and send; axHelp's screenshot.
        if (_options.Message is { Length: > 0 } message)
        {
            Input.Text = message.ReplaceLineEndings("\r\n");
            // The caret at the end, so that typing goes after the text (axHelp's screenshot path, then the question).
            Input.SelectionStart = Input.Text.Length;
        }

        var chosen = _folder is null ? PickFolder(null) : null;
        if (IsDisposed || Disposing)
        {
            // Closed while Windows' folder picker was open (found 2026-12-20: the showing went on with a window
            // already disposed, and the first line added to the conversation threw): nothing more of the showing.
            Log.Info("Closed while the folder picker was open; the showing ended there");
            return;
        }

        if (chosen is not null)
        {
            SetFolder(chosen);
        }

        if (_folder is null)
        {
            _model.AddSystemLine($"No project folder. Press {BundleKeys.Text(AxChatCloudKeys.NewSession)} to choose one.");
        }
        else
        {
            StartClaude();
        }
    }

    /// <summary>
    /// Said when text arrives in the message field from another window, a "message" or a "selection" hand-over: any
    /// program of the user's can send one, and text that appears in the field without a word could be sent with the next
    /// Enter unread.
    /// </summary>
    internal const string TextAdded = "Text added to your message from another window, not sent";

    /// <summary>
    /// A start's "message" (FR-9.2; axHelp's screenshot into its conversation, docs/axHelp/SPEC.md HE-3): the text
    /// added to the message field on a line of its own, not sent, the caret at its end and the window in front, so
    /// that the user types the question after it and presses Enter. A "selection" (FR-9.2a; axHelp's hotkey with the
    /// text selected in another program, docs/axHelp/SPEC.md HE-2.10): added the same way and selected whole, so that
    /// typing replaces it; nothing is sent but by the user's own Enter.
    /// </summary>
    /// <remarks>
    /// "show" (FR-9.6) brings the window up as it is, the focus in the message field; "end" asks a window that hides
    /// on closing to close, which it does at once only with nothing to lose (<see cref="EndRequested"/>): axHelp's
    /// hotkey and axHelp's Quit. The window base has checked only that the sender names a window of its own and, in a
    /// test run, that the sending window is of the run (<see cref="AppMessage.SenderRefusal"/>); which program file sent it is
    /// not asked (bundle AX-11.13), so any program of the user's can hand a "message" or a "selection": each is said,
    /// "Text added to your message from another window, not sent", and goes no further than the field without his Enter.
    /// </remarks>
    protected override Action? TakeHandOver(HandOver message) => message.Verb switch
    {
        AppMessage.Message when message.Paths.Count == 1 => () =>
        {
            _keeperLeft = false;
            Input.Text = Input.Text.Length == 0 ? message.Paths[0] : Input.Text.TrimEnd() + "\r\n" + message.Paths[0];
            Input.SelectionStart = Input.Text.Length;
            BringUp();
            // Said, since any program of the user's can send it: text that appears in
            // the field without a word could be sent with the next Enter unread.
            Announce(TextAdded, true);
        },
        // The text selected in another program (axHelp's hotkey, docs/axHelp/SPEC.md HE-2.10): added as a "message" is,
        // and selected whole, so that typing replaces it; one Enter of the user's alone sends it, and the same words say so.
        AppMessage.Selection when message.Paths.Count == 1 => () =>
        {
            _keeperLeft = false;
            var start = Input.Text.Length == 0 ? 0 : Input.Text.TrimEnd().Length + 2;
            Input.Text = Input.Text.Length == 0 ? message.Paths[0] : Input.Text.TrimEnd() + "\r\n" + message.Paths[0];
            Input.Select(start, Input.Text.Length - start);
            BringUp();
            Announce(TextAdded, true);
        },
        AppMessage.Show => () =>
        {
            _keeperLeft = false;
            BringUp();
            SayUnsentMessage();
        },
        AppMessage.End when _options.HideOnClose => EndRequested,
        _ => null,
    };

    /// <summary>
    /// The Close axChatCloud? notice (FR-1.7): closing now would cut Claude off in the middle of a turn, or stop the work it
    /// runs in the background after the turn, so the question comes first, inside the window (D23). It says what Claude
    /// is doing and what closing does to it. A message typed and not sent asks the same way (the maintainer's word of
    /// 2026-12-06: closing with unsent text "should notify the user in the same way it does when the background
    /// processes that there is an unsent message that will not be saved between sessions"), alone or after what Claude
    /// is doing. None while Claude neither works nor has work in the background and the field is empty. Enter closes,
    /// Escape keeps the window: the buttons are the console window's (Close anyway, Keep working).
    /// </summary>
    protected override ConsoleQuestion? ClosingQuestion()
    {
        // The field's text, also while it is hidden behind a question of Claude's (FR-2.10).
        var unsent = Input.Text.Trim().Length > 0;
        if (!ClaudeBusy && ClaudeBackground is null)
        {
            return unsent
                ? new ConsoleQuestion("Close axChatCloud?",
                    ClosingWords.Unsent + (RestartPending ? ", and the updated axChatCloud starts again." : "."),
                    "&Keep working")
                : null;
        }

        var background = ClaudeBackground;
        string state;
        if (ClaudeBusy)
        {
            state = _model.PromptPending ? "Claude is waiting for your answer" : "Claude is still working";
            if (_model.QueuedMessages > 0)
            {
                state += _model.QueuedMessages == 1
                    ? " and a message you sent is still waiting for it"
                    : $" and {_model.QueuedMessages} messages you sent are still waiting for it";
            }

            if (background is not null)
            {
                state += $", and it has work running in the background ({background})";
            }
        }
        else
        {
            state = $"Claude has work running in the background ({background})";
        }

        var stops = ClaudeBusy ? "Claude stops in the middle of its work" : "the background work stops";
        var consequence = !RestartPending
            ? $"If you close now, {stops}."
            : $"If you close now, {stops} and the updated axChatCloud starts again.";
        return new ConsoleQuestion("Close axChatCloud?",
            $"{state}. {consequence}\n" +
            "What is done so far is saved. Start axChatCloud again to carry on." +
            (unsent ? "\n" + ClosingWords.Unsent + "." : string.Empty),
            "&Keep working");
    }

    /// <summary>Claude is in the middle of a turn: working, waiting for an answer, or holding a message sent while it worked.</summary>
    private bool ClaudeBusy => ProcessRunning && (ClaudeWorks || _model.PromptPending || _model.QueuedMessages > 0);

    /// <summary>The work Claude runs in the background, which outlives the turn ("1 shell"); null when none runs or Claude is stopped.</summary>
    private string? ClaudeBackground => ProcessRunning ? _model.Background : null;

    // ---- what the window base and the console window ask for (bundle AX-6.5) ----

    protected override string Shortcuts => HelpText.Shortcuts;

    /// <summary>The music plays while Claude works and is not asking (FR-7.9).</summary>
    protected override bool Working => ClaudeWorks && !_model.PromptPending;

    /// <summary>Ctrl+S, the bundle's save key: the conversation exported as text (FR-3.8), since the window holds no document of its own.</summary>
    protected override void SaveCommand() => ExportConversation();

    /// <summary>How the new version starts after Update and restart: on this folder, and on the conversation when a message was sent (FR-9.1).</summary>
    protected override IReadOnlyList<string> RestartArguments() => _options.RestartArguments(_folder, _messageSent);

    protected override string UpdateRestartText =>
        "closes axChatCloud, installs it and starts it again on the same folder; the conversation is picked up again if one is open";

    /// <summary>FR-13.3: the program, Claude, the folder and the state, after the base's version line and before its paths.</summary>
    protected override IEnumerable<string> DiagnosticsLines =>
    [
        $"Program: {Environment.ProcessPath ?? "(unknown)"} (process {Environment.ProcessId})",
        $"Claude: {ClaudeCodeProgram.Find(_options.ClaudePath ?? _settings.ClaudePath) ?? "(not found)"}",
        $"Claude Code version: {_claudeVersion ?? "(not asked)"}",
        $"Project folder: {_folder ?? "(none)"}",
        $"Claude state: {StateLabel.Text}",
        // The stream's numbers (stream-mode.md SM-9.4): numbers and fixed words only.
        .. StreamDiagnostics(),
    ];
}
