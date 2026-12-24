using System.Collections.Concurrent;
using System.Diagnostics;
using AxChatLocal.Core;
using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Core.Transcript;
using AxKit.Forms;

namespace AxChatLocal;

/// <summary>
/// axChatLocal's window (SPEC.md CH-1.2, CH-2, CH-4): the bundle's conversation window (<see cref="ConversationForm"/>), the
/// conversation above and the message field under it, the control area in the field's place for the choice of a
/// model. A connection is saved by its page (CH-2.1, ChatForm.Connections.cs): the page of a running server has the
/// kind of server, the address and the key, and its button saves the connection, then Go. Go asks the server for its
/// models within ten seconds (CH-2.2); a failure says the server's words on the connection's page again (CH-2.3). A message goes with the whole conversation (<see cref="Conversation"/>) through
/// <see cref="ChatRun"/>, off the window's thread, through the one HTTP client (<see cref="AxKitHttp"/>) with the stop
/// key's cancellation; its events come back to a queue and are taken on the window's thread in batches of
/// <see cref="BatchMs"/> (root rule 3, as axChatCloud's frames), into the model (<see cref="ChatTranscript"/>), whose
/// lines the view shows; the reply is spoken a sentence at a time (<see cref="ReplySpeech"/>). The window reads the
/// model and the events and nothing of the API, and raises what reaches the user at the door (root rule 13).
/// </summary>
public sealed partial class ChatForm : ConversationForm
{
    /// <summary>How long the events of a reply gather before the window takes them, in milliseconds.</summary>
    private const int BatchMs = 100;

    private const string NotConnectedWords = "Not connected: Session, Saved connections or A new connection connects";

    private const string StillConnectedWords = "Still connected as before";

    /// <summary>The words when a list the user opened is left with Escape: Session, Models, a model's actions and Open a conversation.</summary>
    private const string CancelledWords = "Cancelled";

    /// <summary>
    /// The one wording of every refusal while a reply is coming (an opening, a connection, a page, a new conversation):
    /// it is refused, and the stop key, from the key table, stops the reply first. A message is never refused so: it
    /// waits its turn (CH-4.1a).
    /// </summary>
    private static string ReplyComingWords => "A reply is still coming: " + BundleKeys.Text(AxChatLocalKeys.Stop) + " stops it first";

    /// <summary>A server the window talks to, after Go: its dialect, its address as checked, the key (null for none), the model (empty for none), the title of its saved connection (CH-2.4), and whether it is the server axChatLocal started (CH-10).</summary>
    private sealed record Connection(ChatDialect Dialect, Uri Address, string? Key, string Model, string Saved, bool Started = false);

    private readonly ChatSettings _settings;
    private readonly ChatTranscript _transcript;
    private readonly Conversation _conversation = new();
    private readonly ReplySpeech _speech = new();

    /// <summary>The messages sent while a reply runs, each waiting its turn (CH-4.1a).</summary>
    private readonly MessageQueue _queue = new();

    /// <summary>The waiting message the request running sent (CH-4.1a), to be marked answered when its reply comes; null for a message sent at once.</summary>
    private Guid? _runQueued;

    /// <summary>The window's key handling for the reply's speech (CH-4.4): added with the window, removed as it closes.</summary>
    private readonly ReplyKeyFilter _replyKeys;

    /// <summary>The words of the reply that runs as they were raised to be said (CH-4.4), by which a key of the user's takes back those that still wait (<see cref="SilenceReply"/>); emptied with each request.</summary>
    private readonly List<string> _replyWords = [];
    private readonly ConcurrentQueue<ChatEvent> _arrived = new();
    private readonly CancellationTokenSource _closing = new();
    /// <summary>Options, Speech: the three choices of Speak replies (CH-4.4).</summary>
    private readonly ChoiceItems<ReplySpeechMode> _replySpeechItems;

    /// <summary>Session, Saved connections (CH-2.1), refilled each time it opens.</summary>
    private readonly ToolStripMenuItem _savedItem = new("Saved &connections");
    private Connection? _connection;

    /// <summary>This window's HTTP client (CH-7.1), made at its first use.</summary>
    private HttpClient? _http;

    /// <summary>
    /// The window's client (CH-7.2): no proxy, and each connection made only to a host whose every address is, at
    /// that moment, this computer's loopback for plain http, or this computer or the local network for https
    /// (<see cref="AddressRule.AddressesFor"/>); any other is refused before anything is sent.
    /// </summary>
    private HttpClient Http =>
        _http ??= AxKitHttp.ForChat((host, https) =>
        {
            var (addresses, refusal) = AddressRule.AddressesFor(host, https, AddressRule.Resolve);
            return addresses ?? throw new HttpRequestException(refusal);
        });

    /// <summary>The request running, cancelled by the stop key; null while none runs.</summary>
    private CancellationTokenSource? _run;

    /// <summary>The <see cref="Conversation.Identity"/> the request running was sent in: its reply is added to that conversation alone.</summary>
    private int _runFor;

    /// <summary>A kept conversation is being opened, read off the window's thread: no message is sent until it is shown or refused.</summary>
    private bool _opening;

    /// <summary>A reply is coming, or a request has not ended yet (a conversation cleared under it): no message is sent and nothing opened meanwhile.</summary>
    private bool Replying => _transcript.Working || _run is not null;

    /// <summary>1 while a batch of arrived events is waiting to be taken on the window's thread.</summary>
    private int _batchDue;

    private bool _responded;

    /// <summary>A Go's model list is on its way (CH-2.2): a second Go is refused until it answers.</summary>
    private bool _connecting;
    private readonly Stopwatch _replyClock = new();

    /// <summary>The models of a connection that arrived while a request showed, and what offers them again (<see cref="Offer"/>, CH-2.2).</summary>
    private readonly OfferWait _offerWait = new();

    private Action? _waitingOffer;

    /// <summary>What the models offered now came of: the object of the last Go, or the server of the last server start; every Go and every start makes a new one and drops the waiting offer (<see cref="OfferWait"/>).</summary>
    private object? _offerOrigin;

    /// <summary>A Go or a server start begins: the offer that waits came of another, and goes; the models it asks for are of the origin returned.</summary>
    private object BeginOffers(object? origin = null)
    {
        _offerWait.Drop();
        _waitingOffer = null;
        return _offerOrigin = origin ?? new object();
    }

    /// <summary>The request is gone from the area: the models that waited for it are offered, if no connection was taken meanwhile and the server of a started one still runs.</summary>
    private void MakeWaitingOffer()
    {
        if (IsDisposed || !_offerWait.Release(RequestShows, _offerOrigin))
        {
            return;
        }

        var offer = _waitingOffer;
        _waitingOffer = null;
        offer?.Invoke();
    }
    private TimeSpan? _lastReplyTook;

    /// <summary>The kept connection a start names (<c>AxKit.exe chatlocal &lt;name&gt;</c>, CH-1.3); null for none.</summary>
    private readonly string? _openName;

    public ChatForm(ChatSettings settings, string? settingsError, string? openName = null)
        : this(settings, settingsError, new ChatTranscript(), openName)
    {
    }

    private ChatForm(ChatSettings settings, string? settingsError, ChatTranscript transcript, string? openName)
        : base(AxChatLocalApp.Name, settings, ChatSettings.DefaultPath, settingsError, transcript, AxChatLocalKeys.Transcript, "Conversation", "Message", showMarkers: true)
    {
        _settings = settings;
        _transcript = transcript;
        _openName = openName;
        _transcript.ShowThinking = settings.ShowThinking;
        _replyKeys = new ReplyKeyFilter(this);
        Application.AddMessageFilter(_replyKeys);
        SetTitle(null);
        Area.Cleared += (_, _) =>
        {
            if (IsHandleCreated)
            {
                BeginInvoke(MakeWaitingOffer);
            }
        };

        // ---- menus and keys (CH-8.1): one command list (docs/axKit/app-kit.md AK-2), each key from the tables ----
        var session = new ToolStripMenuItem();
        // CH-2.1: the saved connections, a submenu filled as it opens, each connecting at once (an act: it reaches a
        // server or starts one); a new connection's two steps; the list of saved ones to change.
        CommandPalette.RefreshedOnOpening(_savedItem, FillSaved);
        FillSaved();
        session.DropDownItems.Add(_savedItem);
        session.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("A new connect&ion...", null, (_, _) => AskKind()), CommandMark.Open));
        session.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("C&hange a saved connection...", null, (_, _) => AskChange()), CommandMark.Open));
        session.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("Choose the &model...", null, (_, _) => ChooseModel()), CommandMark.Open));
        // Act, asked first for axKit Tools: on a conversation kept nowhere it opens the window's own question, whose answer
        // takes the conversation away for good; the tool's question comes first, the window's after it.
        Add(session, new Command("&New conversation...", AxChatLocalKeys.NewConversation, NewConversation) { Mark = CommandMark.Act });
        // CH-5.3: the kept conversations, decrypted for the list alone, off the window's thread.
        session.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("Open a con&versation...", null, (_, _) => OpenConversation()), CommandMark.Open));
        session.DropDownItems.Add(Item("&Save conversation as text...", SaveConversation, BundleKeys.Save, CommandMark.Act)); // Writes a file: asked first for axKit Tools (mcp.md MC-7).
        // Never for axKit Tools, whatever the door: no undo.
        session.DropDownItems.Add(CommandPalette.NeverForAxKitTools(CommandPalette.Marked(new ToolStripMenuItem("&Forget the kept key", null, (_, _) => ForgetKey()), CommandMark.Change), WithheldReason.GoneForGood));
        session.DropDownItems.Add(new ToolStripSeparator());
        // The llama.cpp server axChatLocal starts itself (CH-10): starting it runs a program of the user's, an act.
        session.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("S&tart the server", null, (_, _) => StartTheServer()), CommandMark.Act));
        // Ends a program and every model process it started: act, and never for axKit Tools, whatever the door.
        session.DropDownItems.Add(CommandPalette.NeverForAxKitTools(CommandPalette.Marked(new ToolStripMenuItem("Sto&p the server", null, (_, _) => StopServer()), CommandMark.Act), WithheldReason.EndsAProgram));
        session.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("Mo&dels...", null, (_, _) => ShowModels()), CommandMark.Open));
        // CH-10.6: where the server listens and whether a firewall rule holds it, on demand, on the bundle's read in full key.
        Add(session, new Command("S&afety", AxChatLocalKeys.Safety, SaySafety) { Mark = CommandMark.Read });
        // CH-10.6: the firewall rule offered, never run by axChatLocal: a notice with the command and Copy.
        session.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("&Block the server's traffic...", null, (_, _) => ShowFirewallRule()), CommandMark.Open));
        session.DropDownItems.Add(new ToolStripSeparator());
        session.DropDownItems.Add(CreateExitItem());

        var actions = new ToolStripMenuItem();
        // The message goes to the server the user connected to: an act that reaches past the window (MC-D7).
        Add(actions, new Command("Send the &message", BundleKeys.MainAction, SendMessage) { When = () => Input.Focused, Mark = CommandMark.Act, Payload = () => AxKit.Core.Mcp.McpRun.SentOrNothing(Input.Text.TrimEnd()) });
        // Act, asked first for axKit Tools (mcp.md MC-7.3): it cancels the user's request, which no Ctrl+Z sends again, as
        // axChatCloud's Interrupt is act.
        Add(actions, new Command("S&top the reply", AxChatLocalKeys.Stop, StopReply) { Mark = CommandMark.Act });
        Add(actions, new Command("Say the &details", AxChatLocalKeys.Details, SayDetails) { Mark = CommandMark.Read });

        var navigation = new ToolStripMenuItem();
        Add(navigation, new Command("&Message field", AxChatLocalKeys.GoToField, () => GoTo(BottomControl)) { Mark = CommandMark.Open });
        Add(navigation, new Command("&Conversation", AxChatLocalKeys.GoToConversation, () => GoTo(Transcript)) { Mark = CommandMark.Open });
        Add(navigation, new Command("&Latest response", AxChatLocalKeys.LatestResponse, Transcript.JumpToLatestResponse) { Mark = CommandMark.Open });
        navigation.DropDownItems.Add(new ToolStripSeparator());
        AddFindItems(navigation);
        navigation.DropDownItems.Add(new ToolStripSeparator());
        AddBookmarkItems(navigation);

        // Options (CH-8.1, the maintainer's word of 2026-12-05: "the axchatlocal options menu needs to be made simple to
        // match axchatcloud"): axChatCloud's submenus in its order and under its names, each item the conversation
        // window's own where axChatCloud's is (ConversationForm.Signals.cs); then axChatLocal's own, Conversations; then
        // Text, General, Developer.
        var options = new ToolStripMenuItem();
        var sounds = new ToolStripMenuItem("&Sounds");
        sounds.DropDownItems.Add(CreateChimesItem("&Chimes: ready, sent, replying, done"));
        // The music plays from a message's going to the reply's first words (CH-4.4); Ctrl+M anywhere flips the same item.
        sounds.DropDownItems.Add(CreateMusicItem("&Background music while a reply is on its way", AxChatLocalKeys.ToggleMusic));
        options.DropDownItems.Add(sounds);

        // CH-4.4: axChatCloud's three choices, one checked; the choice is said, since the menu closes on it.
        var speech = new ToolStripMenuItem("S&peech");
        _replySpeechItems = new ChoiceItems<ReplySpeechMode>(speech, ReplySpeechChoices, settings.ReplySpeech, SetReplySpeech);
        options.DropDownItems.Add(speech);

        // CH-4.1a: the one word of the window's own that a switch keeps silent; "Sent" is never said here (a message that
        // goes at once has its sound alone), and the connection's words are the answer to the user's own Connect.
        var announcements = new ToolStripMenuItem("&Announcements");
        announcements.DropDownItems.Add(Toggle("\"&Queued\" after a message that waits its turn", settings.AnnounceQueued, on => ChangeSettings<ChatSettings>(settings => settings.AnnounceQueued = on)));
        options.DropDownItems.Add(announcements);

        // When the reply is done: the conversation window's menu; the word's switch is axChatLocal's own setting.
        options.DropDownItems.Add(CreateDoneMenu("When the reply is &done", settings.AnnounceDone, on => ChangeSettings<ChatSettings>(settings => settings.AnnounceDone = on)));

        // axChatLocal's own (CH-4.3, CH-5.3): what the conversation shows and whether it is kept, and how long.
        var conversations = new ToolStripMenuItem("&Conversations");
        conversations.DropDownItems.Add(Toggle("Show the model's &thinking", settings.ShowThinking, on =>
        {
            ChangeSettings<ChatSettings>(settings => settings.ShowThinking = on);
            _transcript.ShowThinking = on;
            Announce(EventKind.Changed, on ? "Thinking shown" : "Thinking hidden", true);
        }));
        // CH-5.3 (the maintainer's decision of 2026-11-25: off until turned on) and D4: keeping and how long.
        conversations.DropDownItems.Add(Toggle("Keep &conversations", settings.KeepConversations, KeepConversations));
        conversations.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("Keep conversations &for...", null, (_, _) => ChooseKeepFor()), CommandMark.Change));
        options.DropDownItems.Add(conversations);
        options.DropDownItems.Add(CreateTextMenu());
        // General: the conversation window's switch of where an AI assistant's request that arrives takes the focus.
        options.DropDownItems.Add(CreateGeneralMenu(CreateQuestionFocusItem()));
        options.DropDownItems.Add(CreateDeveloperMenu());

        var help = CreateHelpMenu(HelpText.UserGuide, "Chat &resources",
            [("llama.cpp's server", "https://github.com/ggml-org/llama.cpp/tree/master/tools/server")]);

        // The bundle's menus (AX-9.1), Window, axKit and Help, end the bar in every window.
        PlaceMenuBar(MenuBar, session, actions, navigation, CreateTranscriptContext("&Quote this line into the message"), options, help);

        // Send the message is Ctrl+Enter, the bundle's main action (AX-8.10 rule 3), as in axChatCloud, and Enter in the
        // field sends too, a key of its own (CommandMeaningsTests: one name, one chord across the apps); Escape in the field is the guard,
        // which only speaks (CH-4.5); in the conversation Escape goes back to the field and Enter quotes the line, the
        // conversation window's own.
        AddKey(KeyKind.Acts, new Command("Send: Enter in the message field", AxChatLocalKeys.Enter, SendMessage) { When = () => Input.Focused, Mark = CommandMark.Act });
        AddKey(KeyKind.Reads, new Command("The guard: Escape sends nothing", AxChatLocalKeys.Escape, Guard) { When = () => Input.Focused, Mark = CommandMark.Read });
        // CH-5.3: Delete in Open a conversation's list removes the kept conversation selected, after a question.
        AddKey(KeyKind.Acts, new Command("Remove the kept conversation: Delete in Open a conversation's list", AxChatLocalKeys.RemoveKept, RemoveKept) { When = InKeptList, Mark = CommandMark.Act });
        Transcript.LineChosen += QuoteLine;

        UpdateStatus();
        ApplyTextFont();
        RestoreWindow();
    }

    // ---- what the conversation window asks for ----

    /// <summary>The working music's source (CH-4.4): a request on its way and no words of its reply yet.</summary>
    protected override bool SourceWorking => _run is not null && !_responded;

    /// <summary>Options, Speech, Speak replies (CH-4.4): one of the three choices, said, since the menu closes on it; it holds from the next words the window says.</summary>
    private void SetReplySpeech(ReplySpeechMode mode)
    {
        ChangeSettings<ChatSettings>(settings => settings.ReplySpeech = mode);
        _replySpeechItems.Check(mode);
        Announce(EventKind.Changed, MenuText.Plain(ReplySpeechChoices.First(choice => choice.Mode == mode).Text), true);
    }

    /// <summary>Nothing of its own follows a change of the lines: what is spoken is the batch's (<see cref="TakeArrived"/>).</summary>
    protected override void OnTranscriptChanged()
    {
    }

    /// <summary>The status bar: the state on the left; the dialect and the model on the right.</summary>
    protected override void UpdateStatus()
    {
        if (_connection is not { } connection)
        {
            SetStatus("Not connected", string.Empty);
            return;
        }

        // CH-4.1a: the messages waiting beside Replying, as axChatCloud's status bar says them.
        var state = Replying ? "Replying" : "Ready";
        SetStatus(MessageQueue.StatusWords(_queue.Waiting) is { } waiting ? state + " | " + waiting : state, $"{connection.Dialect.Name}, model {ModelChoice.Shown(connection.Model)}");
    }

    // ---- what the window base asks for ----

    protected override string Shortcuts => HelpText.Shortcuts;

    /// <summary>The one sensitive app whose window stays in pictures of the screen (bundle AX-11.14; the maintainer's answer of 2026-12-14).</summary>
    protected override bool LeftOutOfScreenPictures => false;

    /// <summary>Numbers and fixed words only (CH-7.4): never an address, a key, a message or a reply.</summary>
    protected override IEnumerable<string> DiagnosticsLines =>
        [$"Connection: {(_connection is null ? "none" : _connection.Started ? "the server axChatLocal started" : "this computer or the local network")}, exchanges {_transcript.ExchangeCount}, {(Replying ? "replying" : "idle")}, the server axChatLocal starts {(_running is null ? "not running" : "running")}, {_settings.Connections.Count} connections saved"];

    protected override void SaveCommand() => SaveConversation();

    /// <summary>
    /// The start (CH-1.3): the saved connection the command line names, else the one used last, opened with no page;
    /// with none, the saved ones or a new connection's kinds. The focus is in the field first, then what opens comes over it.
    /// </summary>
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        BeginInvoke(OpenAtStart);
        // D4: the kept conversations older than their retention removed at the start, said once.
        BeginInvoke(RemoveOldKept);
    }

    /// <summary>
    /// The Close axChatLocal? notice (CH-4.9; the maintainer's word of 2026-12-06 for axChatCloud, and "axchatlocal
    /// should have all the same things stabilized"): a message typed and not sent, also while a page or a question
    /// hides the field, and the messages that wait in the queue are not saved between sessions, and a reply still being
    /// written stops with nothing of it kept (the close cancels it before its end keeps it), so the question comes
    /// first. Its words are <see cref="MessageQueue.ClosingText"/>'s.
    /// </summary>
    protected override ConsoleQuestion? ClosingQuestion() =>
        MessageQueue.ClosingText(_queue.Waiting, Input.Text.Trim().Length > 0, Replying, RestartPending) is { } text
            ? new ConsoleQuestion("Close axChatLocal?", text, "&Keep working")
            : null;

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        // CH-4.9: the question first, before anything is stopped; Keep working leaves everything as it was.
        if (AskedBeforeClosing(e))
        {
            base.OnFormClosing(e);
            return;
        }

        _closing.Cancel();
        _run?.Cancel();
        EventDoor.Working(false);
        // CH-10.1: the server axChatLocal started ends with its window, and every model process with it; its record goes,
        // the key in it with it (a started connection keeps its own copy until the window is gone). Not ServerGone:
        // nothing of the window's title or status line is changed while it closes.
        _running?.Process.Dispose();
        _running = null;
        base.OnFormClosing(e);
    }

    /// <summary>The last write of a kept conversation is waited for, two seconds at most, before the window is gone and the process may end.</summary>
    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        if (!_keeping.Wait(TimeSpan.FromSeconds(2)))
        {
            // CH-7.4: fixed words alone.
            Log.Info("axChatLocal: a kept conversation's write was still unfinished when the window closed");
        }

        // CH-10.4a: the download that ran was stopped with the window's closing (its cancellation is linked to it); its
        // last write is waited for, five seconds at most, so that nothing writes the partial file after the window.
        try
        {
            if (_download is { IsCompleted: false } download && !download.Wait(TimeSpan.FromSeconds(5)))
            {
                Log.Info("axChatLocal: the download of the model was still unfinished when the window closed");
            }
        }
        catch (AggregateException)
        {
            // It ended with an error of its own, which the window's own end of it would have logged: nothing writes now.
        }

        Application.RemoveMessageFilter(_replyKeys);
        _http?.Dispose();
        base.OnFormClosed(e);
    }

    /// <summary>
    /// The window's key handling for the reply's speech (CH-4.4; the maintainer's word of 2026-12-05: "axchatlocal
    /// continues reading long answers even i have taken an action"), the one place it is decided: every key pressed in
    /// this window, its menus included, before anything else handles it (Ctrl alone, NVDA's key to stop speech, a
    /// move, typing, a menu, a command) ends the reading of the reply that runs (<see cref="ReplySpeech.Silence"/>).
    /// A filter of the thread's messages, so that no control that takes a key for itself (a notice holding its keys,
    /// a text's navigation mode, an open menu) keeps it from being seen. The key that sends a message does not
    /// silence the reply it starts: the request resets the reading after it (<see cref="StartRequest"/>). Nor does
    /// that key held down a moment too long: a repeat is no press, by the bundle's one rule
    /// (<see cref="ConversationForm.IsKeyRepeat"/>), which also knows the Enter that NVDA sends on from a text as fresh
    /// presses while it is held; read by the mark alone, the Enter that sent a message, held half a second, silenced
    /// the whole reply before a word of it (the second reading of 2026-12-15).
    /// </summary>
    private sealed class ReplyKeyFilter(ChatForm form) : IMessageFilter
    {
        private const int WmKeyDown = 0x0100;
        private const int WmSysKeyDown = 0x0104;

        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg is WmKeyDown or WmSysKeyDown && !IsKeyRepeat(m) && form._run is not null && !form.IsDisposed && form.Owns(m.HWnd))
            {
                form.SilenceReply();
            }

            return false;
        }
    }

    /// <summary>
    /// The user pressed a key while the reply runs (CH-4.4): nothing more of it is said, and its words that still
    /// wait to be said (the window joins what is raised within a third of a second) are taken back, so that nothing of
    /// the reply is heard after the key but its end.
    /// </summary>
    private void SilenceReply()
    {
        _speech.Silence();
        TakeBackWaiting(_replyWords.Contains);
        _replyWords.Clear();
    }

    /// <summary>Whether a key message is for this window: the window, a control in it, or a menu of its bar or of a control of it.</summary>
    private bool Owns(nint handle)
    {
        var control = Control.FromChildHandle(handle);
        while (control is ToolStripDropDown dropDown)
        {
            // A drop-down is a window of its own: the menu it hangs from, or the control a context menu was opened on.
            control = dropDown.OwnerItem?.Owner ?? (dropDown as ContextMenuStrip)?.SourceControl;
        }

        return control is not null && (ReferenceEquals(control, this) || ReferenceEquals(control.FindForm(), this));
    }

    // ---- connecting (CH-2) ----

    /// <summary>
    /// The page of a server that is already running (CH-2.1, CH-2.2), a connection of the kind
    /// <see cref="ConnectionKinds.Running"/>, in its three modes (<see cref="PageMode"/>): the title (a new connection's
    /// alone), the kind of server, the address, the key (a new one's and after a failure: a saved connection's page saves
    /// and never connects, so it asks no key), the system prompt, then the mode's buttons. Nothing on the page changes
    /// another field (the locked flow): the kind of server names the server and changes no address. The key is hidden,
    /// never in the saved connection, its field one fixed name; <paramref name="typedKey"/> is a key typed before the page
    /// opened again. Connect saves the connection, then Go; Save saves alone. With <paramref name="failure"/> (CH-2.3) the
    /// page comes back after a failed Go with the connection as saved, the key emptied, and its text the failure.
    /// </summary>
    private void ShowRunningPage(KeptConnection values, PageMode mode, string? failure, string typedKey)
    {
        if (Replying)
        {
            Refuse(ReplyComingWords);
            return;
        }

        var start = Dialects.Find(values.Dialect);
        var controls = new FormControls();
        var title = AddTitle(controls, values, mode);
        var dialects = controls.AddList("Choose which server it is", [.. Dialects.Presets.Select(dialect => dialect.Name)], Dialects.Presets.ToList().IndexOf(start));
        var address = controls.AddText("Type the server's address", values.Address.Length > 0 ? values.Address : start.DefaultAddress);
        AxKitTextBox? key = null;
        if (mode != PageMode.Change)
        {
            // CH-2.1, the locked flow: one fixed name, whatever the address; nothing on the page changes another field.
            key = controls.AddText(KeyFieldName, typedKey);
            key.UseSystemPasswordChar = true;
        }

        var prompt = AddPrompt(controls, values);
        KeptConnection Typed()
        {
            var changed = values.Duplicate();
            changed.Name = title?.Text.Trim() ?? values.Name;
            changed.Dialect = Dialects.Presets[Math.Max(0, dialects.SelectedIndex)].Name;
            changed.Address = AddressRule.Check(address.Text).Address?.AbsoluteUri.TrimEnd('/') ?? address.Text.Trim();
            changed.SystemPrompt = prompt.Text.ReplaceLineEndings("\n").Trim();
            return changed;
        }

        AddPageButtons(controls, values, mode, () => (Typed(), key?.Text ?? string.Empty), restored =>
        {
            var dialect = Dialects.Find(restored.Dialect);
            dialects.SelectedIndex = Math.Max(0, Dialects.Presets.ToList().IndexOf(dialect));
            address.Text = restored.Address.Length > 0 ? restored.Address : dialect.DefaultAddress;
            prompt.Text = restored.SystemPrompt.ReplaceLineEndings("\r\n");
        });

        const string about = "A connection to a chat server that is already running on this computer or your local network.";
        var text = PageText(mode, values,
            mode == PageMode.New
                ? $"{about} Check its address, and type its key if it needs one. Connect saves the connection, then asks the server for its models; nothing is sent before. The key is never saved with the connection: once the server takes it, it is kept for your Windows account."
                : about,
            "Not connected", "Connect", failure);
        if (failure is not null)
        {
            EventDoor.Raise(EventKind.Failed);
        }

        ShowForm(PageHeading(mode, values, ConnectPageHeading, NotConnectedHeading), text, controls, mode == PageMode.Change ? "&Save" : "C&onnect",
            () =>
            {
                var keyNow = key?.Text ?? string.Empty;
                PageAct(mode, Typed(), keyNow, changed => Go(Dialects.Find(changed.Dialect), changed.Address, keyNow, changed.Name, opening: false));
            },
            missing: () => PageProblem(title, prompt)
                ?? (AddressRule.Check(address.Text) is { Refusal: { } why } ? (address, why) : null),
            cancelled: () => LeavePage(mode, values.Name),
            sayText: failure is not null,
            // Fixed words in the recent actions (Notice.Recorded): a saved connection's page is titled by its name.
            recorded: mode switch { PageMode.New => ConnectPageHeading, PageMode.Change => ChatForm.SavedPageRecorded, _ => NotConnectedHeading });
    }

    /// <summary>The heading of a new connection's page to a running server, and its words in the recent actions.</summary>
    private const string ConnectPageHeading = "Connect to a running server";

    /// <summary>The heading of that page after a failure, and its words in the recent actions.</summary>
    private const string NotConnectedHeading = "Not connected";

    /// <summary>
    /// Go (CH-2.2): the models asked for within ten seconds, off the window's thread. One is taken; several are offered
    /// in the control area with the saved connection's model, else the dialect's default, selected; none listed, the
    /// dialect's default or none; <paramref name="opening"/> (a saved connection opened with no page, CH-2.4) takes its
    /// model at once when the server lists it. A failure brings the page of <paramref name="saved"/> back (CH-2.3). The
    /// first request axChatLocal makes, and only on this press (CH-7.1).
    /// </summary>
    private void Go(ChatDialect dialect, string addressText, string typedKey, string saved, bool opening)
    {
        var keptModel = Connections.Find(_settings.Connections, saved)?.Model ?? string.Empty;
        var (checkedAddress, refusal) = AddressRule.Check(addressText);
        if (checkedAddress is not { } address)
        {
            ShowSavedPage(saved, refusal);
            return;
        }

        if (_connecting)
        {
            // CH-2.2: one Go at a time; the first one's answer decides.
            Refuse("Already connecting");
            return;
        }

        _connecting = true;
        // The models of an older Go or server start that wait behind a request are no offer of this one.
        var origin = BeginOffers();
        Announce(EventKind.Busy, "Connecting", false);
        Do(async () =>
        {
            ModelsAnswer answer;
            string? kept = null;
            var clock = Stopwatch.StartNew();
            try
            {
                // CH-7.2: the address rule is asked by the client as it connects, and there alone; a host it refuses
                // comes back as the request's failure, in the rule's own words.
                // Root rule 3: the kept key is read off the window's thread, as the request runs.
                kept = await Task.Run(() => ChatKeys.Read(AppPaths.ChatKeysFolder, address));
                var key = typedKey.Length > 0 ? typedKey : kept;
                answer = await Task.Run(() => ChatRun.ModelsAsync(Http, address, key, _closing.Token));
            }
            finally
            {
                _connecting = false;
            }

            if (IsDisposed)
            {
                return;
            }

            // CH-7.4: numbers and fixed words only.
            Log.Info($"axChatLocal: the model list answered {answer.Status} in {clock.ElapsedMilliseconds} ms, {answer.Models?.Count ?? 0} models");
            if (answer.Failure is { } failure)
            {
                if (ChatKeys.Refused(answer.Status) && typedKey.Length == 0 && kept is not null)
                {
                    // CH-2.3: a kept key the server refused is forgotten.
                    await Task.Run(() => ChatKeys.Forget(AppPaths.ChatKeysFolder, address));
                }

                ShowSavedPage(saved, failure);
                return;
            }

            var used = typedKey.Length > 0 ? typedKey : kept;
            if (typedKey.Length > 0)
            {
                // CH-7.3: kept for this Windows account once the server took it.
                await Task.Run(() => ChatKeys.Keep(AppPaths.ChatKeysFolder, address, typedKey));
            }

            var preferred = keptModel.Length > 0 ? keptModel : dialect.DefaultModel;
            Offer(new Connection(dialect, address, used, string.Empty, saved), answer.Models ?? [], preferred, opening && keptModel.Length > 0, origin);
        });
    }

    /// <summary>
    /// The model of a connection that answered (CH-2.2): one listed is taken; several are offered in the field's place
    /// with <paramref name="preferred"/> selected, or, for a kept connection (<paramref name="takeKept"/>, CH-2.4), its
    /// kept model is taken at once when the server lists it. <paramref name="after"/> follows what is said of the
    /// connection, in the same announcement (a server start's sentence about the firewall rule, CH-10.6).
    /// </summary>
    private void Offer(Connection connection, IReadOnlyList<string> models, string preferred, bool takeKept, object origin, string after = "")
    {
        if (Replying || _opening)
        {
            // No list in the field's place while a reply is coming or a kept conversation is read, only to be refused at the choice (Connect).
            Refuse(NotTakenWords(connection) + after);
            return;
        }

        if (takeKept && models.Contains(preferred, StringComparer.Ordinal))
        {
            Connect(connection with { Model = preferred }, after);
            return;
        }

        var (taken, offered, start) = ModelChoice.Of(models, preferred);
        if (taken is not null)
        {
            Connect(connection with { Model = taken }, after);
            return;
        }

        // Never in the place of a request that waits unanswered, and never refused aloud: the models come of the server's
        // answer, no key of the user's asked for them. They wait, and are offered when the request is gone (MakeWaitingOffer).
        if (RequestShows)
        {
            _offerWait.Hold(origin);
            _waitingOffer = () =>
            {
                // The server axChatLocal started may have ended meanwhile: then its models are no offer.
                if (!connection.Started || _running is not null)
                {
                    Offer(connection, models, preferred, takeKept, origin, after);
                }
            };
            return;
        }

        _offerWait.Drop();

        // CH-2.2: several models, offered in the field's place with the remembered or the dialect's own selected.
        Input.Visible = false;
        // Comes of the server's answer, also at the window's start with no command of the user's (CH-1.3): arrived.
        Area.ShowList(ModelChoice.ListName, [.. offered.Select(ModelChoice.Shown)], start, null, focus: true, hold: true, byItself: true,
            (index, _) =>
            {
                CloseArea();
                Connect(connection with { Model = offered[index] }, after);
            },
            () =>
            {
                CloseArea();
                Announce(EventKind.Cancelled, (_connection is null ? NotConnectedWords : StillConnectedWords) + after, true);
            },
            // Arrived: its Escape is two steps too, the first saying that leaving cancels the choice.
            leaving: Leaving.Cancels);
    }

    /// <summary>
    /// The connection taken (CH-2.4a): with no conversation yet, with one no message of which went from this window
    /// (a kept one just opened), or to the server its messages went to (the server axChatLocal starts counts as one
    /// whatever its port), at once; to another server only after the question Ctrl+N asks, which starts on its
    /// confirming answer, so that a conversation never goes to another server unasked, and No leaves the connection
    /// as it was. While a reply is coming or a kept conversation is being opened no connection is taken and nothing is
    /// asked: a Go or a server start that answers off the window's thread meanwhile is refused, and the connection stays
    /// as it was, so that no question is asked of a conversation the opening is about to replace. <paramref name="after"/>
    /// follows what is said (<see cref="Offer"/>).
    /// </summary>
    private void Connect(Connection next, string after = "")
    {
        if (Replying || _opening)
        {
            Refuse(NotTakenWords(next) + after);
            return;
        }

        if (_conversation.Turns.Count == 0 || _heldWith is not { } held || SameServer(held, next))
        {
            Connected(next, after);
            return;
        }

        var stays = _connection is null ? NotConnectedWords : StillConnectedWords;
        ShowNotice(Notice.Ask(NewConversationQuestion,
            $"This conversation was held with the server at {HostOf(held)}. A connection to {HostOf(next)} starts a new one, so that nothing of it is sent to another server. {(IsKept ? "The conversation stays kept: Session, Open a conversation brings it back." : "The conversation is kept nowhere: save it as text first (Session) to keep it.")} No leaves the conversation and the connection as they are.",
            "&New conversation", () =>
            {
                if (Replying || _opening)
                {
                    // The question answered after a reply began: the conversation and the connection stay.
                    Refuse(NotTakenWords(next) + after);
                    return;
                }

                Connected(next, ClearConversation() + after);
            },
            "&No", () => Announce(EventKind.Cancelled, stays + after, true)) with { Recorded = NewConversationQuestion });
    }

    /// <summary>The title of both questions before a new conversation, and their words in the recent actions.</summary>
    private const string NewConversationQuestion = "Start a new conversation?";

    /// <summary>
    /// What a connection that answered while it cannot be taken gets: while a reply is coming, that the stop key stops
    /// the reply first; while a kept conversation is being opened, that; then the connection as it stays, and, for the
    /// server axChatLocal started, that it runs on (CH-2.4a).
    /// </summary>
    private string NotTakenWords(Connection next) =>
        (Replying ? ReplyComingWords : OpeningConnectionWords) + "; " + StaysWords + (next.Started ? "; " + ServerRunsWords : string.Empty);

    /// <summary>The connection as it stays after a connection not taken.</summary>
    private string StaysWords => _connection is null ? "not connected" : "still connected as before";

    /// <summary>The words of a connection not taken while a kept conversation is being opened (CH-2.4a).</summary>
    private const string OpeningConnectionWords = "A kept conversation is being opened";

    /// <summary>The words of a server start whose connection was not taken: the server goes on running (CH-2.4a).</summary>
    private const string ServerRunsWords = "the server axChatLocal started is running";

    /// <summary>
    /// Connected (CH-2.2): the connection kept by its name for the next start (CH-2.4, without a key), the caution
    /// written for a model the conversation has none for (CH-6.1), the words said, the focus in the field;
    /// <paramref name="after"/> follows them (the waiting messages back in the field, CH-4.1a).
    /// </summary>
    private void Connected(Connection connection, string after = "")
    {
        _connection = connection;
        _offerWait.Drop();
        _waitingOffer = null;
        _conversation.Model = connection.Model;
        KeepConnection(connection);
        // CH-5.1: the kept connection's system prompt goes first in every request from now on.
        _conversation.SystemPrompt = Connections.Find(_settings.Connections, connection.Saved)?.SystemPrompt ?? string.Empty;
        var model = ModelChoice.Shown(connection.Model);
        _transcript.AddSystemLine($"Connected to {connection.Dialect.Name} at {connection.Address.Authority}, model {model}");
        // CH-6.1, root rule 11: the words are AiCaution's, never written afresh.
        _transcript.AddCaution(ModelChoice.CautionWho(connection.Model));
        SetTitle(new Opened(model));
        UpdateStatus();
        // The chimes are Options, Sounds, Chimes (CH-8.1), asked before each of them as axChatCloud asks.
        if (_settings.SoundOnBell)
        {
            EventDoor.Raise(EventKind.Ready);
        }

        Input.Focus();
        Announce(EventKind.Ready, $"Connected to {connection.Dialect.Name}, model {model}{after}", true);
    }

    // ---- the conversation (CH-4) ----

    /// <summary>
    /// Enter in the field (CH-4.1): the message sent with the conversation before it; the field empties. While a reply
    /// runs, or messages wait already, it joins the queue (CH-4.1a), with the Sent sound and "Queued", and goes when its
    /// turn comes (<see cref="NextWaiting"/>).
    /// </summary>
    private void SendMessage()
    {
        var text = Input.Text.TrimEnd();
        if (_connection is not { } connection)
        {
            Refuse(NotConnectedWords);
            return;
        }

        if (_opening)
        {
            // The conversation shown is about to be replaced; the message stays in the field.
            Refuse(OpeningWords);
            return;
        }

        if (text.Trim().Length == 0)
        {
            Refuse("Type a message");
            return;
        }

        Input.Clear();
        if (Replying || _queue.Waiting > 0)
        {
            // CH-4.1a (the maintainer's word of 2026-12-05): a message of its own waits behind the reply that runs and
            // the messages before it; its time is kept with it, shown nowhere.
            _queue.Add(text, DateTime.Now);
            if (_settings.SoundOnBell)
            {
                EventDoor.Raise(EventKind.Sent);
            }

            UpdateStatus();
            if (_settings.AnnounceQueued)
            {
                Announce(EventKind.Sent, ConversationWords.Queued, false);
            }

            return;
        }

        StartRequest(connection, text, again: false);
    }

    /// <summary>
    /// A message's request (CH-4.1, CH-4.4): its exchange block in the conversation shown, the conversation sent through
    /// <see cref="ChatRun"/> off the window's thread with the stop key's cancellation. <paramref name="again"/> sends the
    /// message waiting for its reply once more, after exchanges were left out (CH-5.2), in a block of its own;
    /// <paramref name="queued"/> names a message that waited (CH-4.1a), sent at the end of the reply before it, whose
    /// Sent sound was heard when it joined the queue. The reply is read from its start (CH-4.4): the key that sent it
    /// silenced nothing of it.
    /// </summary>
    private void StartRequest(Connection connection, string text, bool again, Guid? queued = null)
    {
        // CH-2.4a: the conversation is held with the server it is sent to, and kept under that connection's name.
        _heldWith = connection;
        _keptAs = (connection.Saved, connection.Dialect.Name, connection.Model);
        _transcript.Send(text, "the model");
        if (again)
        {
            _conversation.MessageSentAgain(_transcript.ExchangeCount);
        }
        else
        {
            if (_conversation.Turns.Count == 0)
            {
                // CH-5.3: the conversation is named by when its first message went.
                _startedAt = DateTime.Now;
            }

            _conversation.AddMessage(text, _transcript.ExchangeCount);
        }

        var body = OpenAiChat.RequestBody(_conversation);
        _runFor = _conversation.Identity;
        _runQueued = queued;
        _speech.Reset();
        _replyWords.Clear();
        _responded = false;
        _replyClock.Restart();
        _run = new CancellationTokenSource();
        var stop = _run.Token;
        if (queued is null && _settings.SoundOnBell)
        {
            EventDoor.Raise(EventKind.Sent);
        }

        // The working music, Options, Sounds (SourceWorking): from now to the reply's first words.
        UpdateMusic();
        UpdateStatus();
        var http = Http;
        Do(async () =>
        {
            // The second guard: a request that ends without its end event, whatever the reason, still ends the reply,
            // so that the window never waits for it.
            var ended = false;
            var status = 0;
            try
            {
                status = await Task.Run(() => ChatRun.ReplyAsync(http, connection.Address, connection.Key, body, one =>
                {
                    ended |= one.Kind is ChatEventKind.Finished or ChatEventKind.Failed;
                    Arrive(one);
                }, stop));
            }
            finally
            {
                if (!ended)
                {
                    Arrive(ChatEvent.Failure(ChatErrors.Unreadable));
                }
            }

            // CH-7.4: numbers and fixed words only.
            Log.Info($"axChatLocal: the reply's request answered {status} in {_replyClock.ElapsedMilliseconds} ms");
            if (ChatKeys.Refused(status) && connection.Key is not null)
            {
                // CH-2.3: a kept key the server refused is forgotten, at a reply as at Go.
                await Task.Run(() => ChatKeys.Forget(AppPaths.ChatKeysFolder, connection.Address));
            }
        });
    }

    /// <summary>An event of the reply, on the request's thread: queued, and a batch asked for on the window's thread (root rule 3).</summary>
    private void Arrive(ChatEvent one)
    {
        _arrived.Enqueue(one);
        if (Interlocked.Exchange(ref _batchDue, 1) == 1 || IsDisposed)
        {
            return;
        }

        try
        {
            BeginInvoke(() => After(BatchMs, TakeArrived));
        }
        catch (InvalidOperationException)
        {
            // The window closed meanwhile: nothing to show the reply in.
        }
    }

    /// <summary>
    /// A batch of the reply's events taken on the window's thread: the reply's sound at its first words (CH-4.4), the
    /// lines into the model, the sentences finished since the last batch said, and at its end the words of the end
    /// (CH-4.4 to CH-4.6) and the reply kept in the conversation.
    /// </summary>
    private void TakeArrived()
    {
        Interlocked.Exchange(ref _batchDue, 0);
        var batch = new List<ChatEvent>();
        while (_arrived.TryDequeue(out var one))
        {
            batch.Add(one);
        }

        if (batch.Count == 0 || IsDisposed)
        {
            return;
        }

        if (!_conversation.IsStill(_runFor))
        {
            // The conversation this reply was asked in is no longer shown: nothing of it reaches the one shown.
            if (batch.Any(one => one.Kind is ChatEventKind.Finished or ChatEventKind.Failed))
            {
                EndedElsewhere();
            }

            return;
        }

        if (!_responded && batch.Any(one => one.Kind is ChatEventKind.Text))
        {
            _responded = true;
            UpdateMusic();
            if (_settings.SoundOnBell)
            {
                EventDoor.Raise(EventKind.Responding);
            }
        }

        // CH-6.3, CH-D6: a tool call is a line of the model's (ChatTranscript) and nothing more; the server ends the
        // turn there itself (finish_reason "tool_calls"), and axChatLocal runs no tools.
        _transcript.Take(batch);
        var end = batch.LastOrDefault(one => one.Kind is ChatEventKind.Finished or ChatEventKind.Failed);
        var stopped = end is { Kind: ChatEventKind.Finished, Why: FinishReason.Stopped };
        var words = !stopped ? _speech.Next(_transcript.ReplyLines, ended: end is not null, _settings.ReplySpeech) : null;
        if (end is not null)
        {
            // The reply's last words and its end in one notification (AX-7.3; a burst of two NVDA may cut short).
            Ended(end, words);
        }
        else if (words is not null)
        {
            _replyWords.Add(words);
            Announce(EventKind.ReplySpoken, words, false);
        }

        UpdateStatus();
    }

    /// <summary>
    /// The reply's end: kept in the conversation as far as it came, the end said after <paramref name="lastWords"/>,
    /// the reply's words not said yet, in the same notification (CH-4.4 to CH-4.6).
    /// </summary>
    private void Ended(ChatEvent end, string? lastWords)
    {
        _lastReplyTook = _replyClock.Elapsed;
        _replyClock.Stop();
        // Not disposed: the request may still hold its token for a moment after its last event; nothing else holds it.
        _run = null;
        UpdateMusic();
        var reply = _transcript.ReplySource;
        if (end is { Kind: ChatEventKind.Failed, Overflow: { } overflow } && reply.Trim().Length == 0)
        {
            // CH-5.2: the conversation is longer than the model takes. The message stays while the user is asked
            // whether to send it again without the oldest exchanges; nothing is left out without his word.
            var leaveOut = ContextShortening.Count(_conversation.Turns, _conversation.SystemPrompt, overflow);
            if (leaveOut > 0)
            {
                Log.Info($"axChatLocal: the reply ended, the conversation longer than the model takes, {leaveOut} exchanges offered to leave out");
                OfferShortening(leaveOut, overflow);
                return;
            }

            // Nothing is offered that cannot fit; the words name the system prompt when there is one.
            end = end with { Text = end.Text + ". " + ContextShortening.NothingFits(_conversation.SystemPrompt, Conversation.SentExchanges(_conversation.Turns).Count > 0) };
        }

        // A reply that brought no words leaves no turn: the message is taken back, so that two messages never stand
        // in a row, and put back into an empty field to be sent again; a field that holds other text keeps it, and
        // the message is written out at the end of the conversation (CH-4.6). Either is said, whatever the end.
        var backInField = string.Empty;
        if (reply.Trim().Length > 0)
        {
            _conversation.AddReply(reply);
            if (_runQueued is { } answered)
            {
                // CH-4.1a: the message that waited has its reply.
                _queue.Answered(answered);
            }

            // CH-5.3: while Options, Conversations, Keep conversations is on, the conversation is kept after each reply.
            KeepNow();
        }
        else
        {
            backInField = TakeBack();
        }

        _runQueued = null;
        Log.Info($"axChatLocal: the reply ended, {(end.Kind == ChatEventKind.Failed ? "failed" : end.Why.ToString())}, {_lastReplyTook.Value.TotalMilliseconds:0} ms, {_transcript.TokensOut} tokens");
        // CH-4.1a: the oldest waiting message goes now, whatever the end; what came first is heard first, the end's
        // words and then "Message taken", in the one notification of the end (a burst of two NVDA may cut short).
        var (next, waitingWords) = NextWaiting();
        // The last words close with a mark before the end's words, their own or a full stop (a reply cut off mid-sentence).
        var before = lastWords is null ? string.Empty : ReplySpeech.Closed(lastWords) + " ";
        if (end.Kind == ChatEventKind.Failed)
        {
            // A reply's failure comes some time after its message was sent, as an axTask list's program that failed:
            // the kind's sound (the notice's, EventPresenter), once, with its one line (docs/axKit/families.json).
            EventDoor.Raise(EventKind.Failed);
            Announce(EventKind.Failed, before + "Failed: " + end.Text + backInField + waitingWords, true);
        }
        else if (end.Why == FinishReason.Stopped)
        {
            // Cancelled has no sound of its own (the table, EventPresenter): the word alone, at once, over the reply's speech.
            Announce(EventKind.Cancelled, "Stopped" + backInField + waitingWords, true);
        }
        else
        {
            var said = end.Why switch
            {
                FinishReason.Length => ChatTranscript.LengthLine,
                FinishReason.Refused => ChatTranscript.RefusedLine,
                FinishReason.ToolCall => "The model asked to use a tool; axChatLocal runs no tools",
                _ => reply.Trim().Length == 0 ? ChatTranscript.NoReplyLine : _settings.AnnounceDone ? "Done" : string.Empty,
            };
            // The conversation window's one signal of a turn's end (Options, Sounds and When the reply is done): the
            // done chime, or the louder alert in the background, and the taskbar's flash, each as its switch says.
            Signal(question: false);
            // Without "Done" (Options, When the reply is done) what follows it is said after the last words alone.
            var ending = said.Length > 0 ? said + backInField + waitingWords : (backInField + waitingWords).TrimStart('.', ' ');
            var words = (before + ending).Trim();
            if (words.Length > 0)
            {
                Announce(EventKind.TurnDone, words, false);
            }
        }

        if (next is { } taken && _connection is { } connection)
        {
            // Its block goes into the conversation now; the reply's sound comes with its first words.
            StartRequest(connection, taken.Text, again: false, taken.Id);
        }
    }

    /// <summary>
    /// The waiting message to send at a reply's end (CH-4.1a), taken out of the queue, with the words that follow the
    /// end's: ". Message taken". With none waiting, nothing; when none can be sent (no connection any more, a kept
    /// conversation being opened), every waiting one goes back into the field instead, said (<see cref="ReturnWaiting"/>).
    /// </summary>
    private (QueuedMessage? Next, string Words) NextWaiting()
    {
        if (_queue.Waiting == 0)
        {
            return (null, string.Empty);
        }

        if (_connection is null || _opening)
        {
            return (null, ReturnWaiting());
        }

        return (_queue.TakeOldest(), ". " + ConversationWords.MessageTaken);
    }

    /// <summary>
    /// Every waiting message back into the message field, one under the other after what the field holds, so that
    /// nothing is lost (CH-4.1a): their conversation was replaced, or nothing can send them. Returns the words that
    /// follow what is said then, empty when none waited.
    /// </summary>
    private string ReturnWaiting()
    {
        var back = _queue.RemoveWaiting();
        if (back.Count == 0)
        {
            return string.Empty;
        }

        Input.Text = MessageQueue.FieldWith(Input.Text, back);
        Input.Select(Input.TextLength, 0);
        UpdateStatus();
        return ". " + MessageQueue.BackInFieldWords;
    }

    /// <summary>
    /// The end of a reply whose conversation left the window while it came: the request's state ended, nothing of
    /// the reply added, kept or taken back into the conversation shown, and the end said in fixed words.
    /// </summary>
    private void EndedElsewhere()
    {
        _replyClock.Stop();
        _run = null;
        UpdateMusic();
        Log.Info("axChatLocal: a reply ended after its conversation left the window; it was not added to another");
        UpdateStatus();
        Announce(EventKind.Cancelled, "The reply to the conversation before ended; it is not part of this one", false);
    }

    /// <summary>What a message gets while a kept conversation is being opened.</summary>
    private const string OpeningWords = "A kept conversation is being opened: the message stays in the field";

    /// <summary>
    /// The message that got no reply taken back out of the conversation (CH-4.6): into the field when it is empty, else
    /// written out at the end of the conversation, the field's text kept. Returns the words that say where it went,
    /// to follow the end's words; empty when there was no message to take back.
    /// </summary>
    private string TakeBack()
    {
        if (_conversation.TakeBackMessage() is not { } message)
        {
            return string.Empty;
        }

        if (Input.TextLength == 0)
        {
            Input.Text = message;
            Input.Select(Input.TextLength, 0);
            return ". The message is back in the field";
        }

        _transcript.AddTakenBack(message);
        return ". The field held other text: the message is written out at the end of the conversation";
    }

    /// <summary>Ctrl+I (CH-4.5): the request cancelled at once; the batch that follows says "Stopped".</summary>
    private void StopReply()
    {
        if (_run is not { } run)
        {
            // The bundle's one way to refuse (AX-7.3c): its sound with the words.
            Refuse("No reply to stop");
            return;
        }

        run.Cancel();
    }

    /// <summary>Escape in the field (CH-4.5): the guard, which only speaks.</summary>
    private void Guard() =>
        Announce(EventKind.Said, $"Enter sends the message; {BundleKeys.Text(AxChatLocalKeys.Stop)} stops a reply", true);

    /// <summary>F8 (CH-4.7): the model, the tokens of the last reply and of the conversation, how long the reply took.</summary>
    private void SayDetails()
    {
        if (_connection is not { } connection)
        {
            Announce(EventKind.Said, NotConnectedWords, true);
            return;
        }

        var words = $"{connection.Dialect.Name}, model {ModelChoice.Shown(connection.Model)}";
        if (Replying)
        {
            words += $". Replying for {_replyClock.Elapsed.TotalSeconds:0} seconds";
        }
        else if (_lastReplyTook is { } took)
        {
            words += $". The last reply took {took.TotalSeconds:0.0} seconds";
        }

        if (_transcript.TokensOut > 0)
        {
            words += $", {_transcript.TokensOut} tokens; the conversation {_transcript.ConversationTokens} tokens";
        }

        Announce(EventKind.Said, words, true);
    }

    /// <summary>
    /// Ctrl+N (CH-4.8): a new conversation on the same connection; after a question when the old one is kept nowhere,
    /// at once when it is kept (CH-5.3), since Session, Open a conversation brings it back.
    /// </summary>
    private void NewConversation()
    {
        if (Replying)
        {
            Refuse(ReplyComingWords);
            return;
        }

        if (_opening)
        {
            // The conversation shown is about to be replaced by the one being opened.
            Refuse("A kept conversation is being opened: a new conversation waits until it is shown");
            return;
        }

        if (_conversation.Turns.Count == 0)
        {
            Announce(EventKind.Said, "The conversation is empty already", true);
            return;
        }

        if (IsKept)
        {
            StartNewConversation("New conversation; the one before is kept");
            return;
        }

        // Held by time all the same (Notice.ByUser, AX-6.4): its default loses the conversation.
        ShowNotice(Notice.Ask(NewConversationQuestion, "This conversation is kept nowhere: once it is gone it cannot be brought back. Save it as text first (Session) to keep it, or turn on Options, Conversations, Keep conversations.", "&New conversation",
            () => StartNewConversation("New conversation")).ByUser() with { Recorded = NewConversationQuestion });
    }

    /// <summary>The new conversation of Ctrl+N: the old one gone from the window, the connection's line and the caution written again, <paramref name="said"/> said.</summary>
    private void StartNewConversation(string said)
    {
        said += ClearConversation();
        if (_connection is { } connection)
        {
            _transcript.AddSystemLine($"New conversation with {connection.Dialect.Name}, model {ModelChoice.Shown(connection.Model)}");
            // CH-6.1: the new conversation, and its saved text, carry the caution as the first one did.
            _transcript.AddCaution(ModelChoice.CautionWho(connection.Model));
        }

        UpdateStatus();
        Announce(EventKind.Done, said, true);
    }

    /// <summary>
    /// The conversation and its lines gone (CH-4.8, CH-2.4a); the connection stays. A conversation kept stays in its
    /// file; the next one gets a file of its own (CH-5.3). The messages that waited to be sent in it go back into the
    /// field (CH-4.1a): returns the words to say after the caller's, empty when none waited.
    /// </summary>
    private string ClearConversation()
    {
        // A reply still coming belongs to the conversation that goes: it is stopped, and its end adds nothing here.
        _run?.Cancel();
        var back = ReturnWaiting();
        _conversation.Clear();
        _transcript.Clear();
        _keptFile = null;
        _startedAt = null;
        _heldWith = null;
        _keptAs = (string.Empty, string.Empty, string.Empty);
        return back;
    }

    /// <summary>The message field with the line quoted into it, on a line of its own: what <see cref="QuoteLine"/> puts there, and what the question a run through axKit Tools asks names.</summary>
    protected override string FieldWithChosenLine(int number, int count, string line)
    {
        var quote = "> " + line;
        return Input.TextLength == 0 ? quote + "\r\n" : Input.Text.TrimEnd() + "\r\n" + quote + "\r\n";
    }

    /// <summary>Enter on a line of the conversation: the line quoted into the message field, on a line of its own, the caret after it.</summary>
    private void QuoteLine(int number, int count, string text)
    {
        if (Area.Current is not null)
        {
            Refuse("Answer the list first");
            return;
        }

        Input.Text = FieldWithChosenLine(number, count, text);
        Input.Select(Input.TextLength, 0);
        Input.Focus();
        Announce(EventKind.Done, $"Line {number} quoted", true);
    }

    /// <summary>Session, Forget the kept key (CH-7.3): the key of the last connection's address forgotten.</summary>
    private void ForgetKey()
    {
        var address = _connection?.Address ?? AddressRule.Check(Connections.Find(_settings.Connections, _settings.LastConnection)?.Address ?? string.Empty).Address;
        if (address is null)
        {
            Announce(EventKind.NothingFound, "No key is kept for this server", true);
            return;
        }

        // Root rule 3: the file is removed off the window's thread.
        Do(async () =>
        {
            var forgotten = await Task.Run(() => ChatKeys.Forget(AppPaths.ChatKeysFolder, address));
            Announce(forgotten ? EventKind.Done : EventKind.NothingFound, forgotten ? "The key is forgotten" : "No key is kept for this server", true);
        });
    }

    /// <summary>Ctrl+S (CH-4.8): the conversation as the view shows it, through the Windows save dialog; the user's own act, the one way it is written to disk.</summary>
    private void SaveConversation()
    {
        var lines = _transcript.Lines.Where(line => !line.Hidden).Select(line => line.Text).ToList();
        if (_conversation.Turns.Count == 0)
        {
            Announce(EventKind.NothingFound, "The conversation is empty", true);
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Title = "Save the conversation as text",
            Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*",
            DefaultExt = "txt",
            FileName = "conversation.txt",
        };
        if (ShowSystemDialog(dialog) != DialogResult.OK)
        {
            return;
        }

        var path = dialog.FileName;
        Do(async () =>
        {
            try
            {
                ToolDoor.WriteFile(path);
                // Data written, a saved conversation: the user's Ctrl+S, to the file he chose in Windows' save dialog (CH-4.8).
                await File.WriteAllLinesAsync(path, lines);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // CH-7.4: the log gets fixed words alone, never the path or the reason; the window says both.
                Log.Info("axChatLocal: a conversation could not be saved as text");
                var words = $"{path} could not be written: {ex.Message}";
                _transcript.AddSystemLine(words);
                ShowError(FailTitle, words, recorded: FailTitle);
                return;
            }

            Announce(EventKind.Done, "Saved " + Path.GetFileName(path), true);
        });
    }
}
