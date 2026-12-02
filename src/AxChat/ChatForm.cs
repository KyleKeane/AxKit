using System.Collections.Concurrent;
using System.Diagnostics;
using AxChat.Core;
using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Forms;

namespace AxChat;

/// <summary>
/// axChat's window (SPEC.md CH-1.2, CH-2, CH-4): the bundle's conversation window (<see cref="ConversationForm"/>), the
/// conversation above and the message field under it, the control area in the field's place for the choice of a
/// model. The connection form (CH-2.1) opens at the start and from Session, Connect: the dialect, the address, the
/// key, Go. Go asks the server for its models within ten seconds (CH-2.2); a failure says the server's words in the
/// form again (CH-2.3). A message goes with the whole conversation (<see cref="Conversation"/>) through
/// <see cref="ChatRun"/>, off the window's thread, through the one HTTP client (<see cref="AxKitHttp"/>) with the stop
/// key's cancellation; its events come back to a queue and are taken on the window's thread in batches of
/// <see cref="BatchMs"/> (root rule 3, as axClaude's frames), into the model (<see cref="ChatTranscript"/>), whose
/// lines the view shows; the reply is spoken a sentence at a time (<see cref="ReplySpeech"/>). The window reads the
/// model and the events and nothing of the API, and raises what reaches the user at the door (root rule 13).
/// </summary>
public sealed partial class ChatForm : ConversationForm
{
    /// <summary>How long the events of a reply gather before the window takes them, in milliseconds.</summary>
    private const int BatchMs = 100;

    private const string NotConnectedWords = "Not connected: Session, Connect to opens the form";

    private const string StillConnectedWords = "Still connected as before";

    /// <summary>A server the window talks to, after Go: its dialect, its address as checked, the key (null for none), whether it is on this computer or the local network, the model (empty for none), and whether it is the server axChat started (CH-10).</summary>
    private sealed record Connection(ChatDialect Dialect, Uri Address, string? Key, bool Local, string Model, bool Started = false);

    private readonly ChatSettings _settings;
    private readonly ChatTranscript _transcript;
    private readonly Conversation _conversation = new();
    private readonly ReplySpeech _speech = new();
    private readonly ConcurrentQueue<ChatEvent> _arrived = new();
    private readonly CancellationTokenSource _closing = new();
    private readonly ToolStripMenuItem _speakItem;
    private Connection? _connection;

    /// <summary>The trust of the servers' certificates (CH-7.2, batch C5): each kept connection's trusted certificate pinned, and the certificate a connection refused, for the question.</summary>
    private readonly ServerTrust _trust = new();

    /// <summary>This window's two clients (CH-7.1), made at their first use, each asking <see cref="_trust"/> before anything is sent.</summary>
    private HttpClient? _httpLocal;

    private HttpClient? _httpRemote;

    /// <summary>The client for a server on this computer or the local network (no proxy), or for one on the internet.</summary>
    private HttpClient Http(bool local) =>
        local ? _httpLocal ??= AxKitHttp.ForChat(local: true, _trust.Check) : _httpRemote ??= AxKitHttp.ForChat(local: false, _trust.Check);

    /// <summary>The request running, cancelled by the stop key; null while none runs.</summary>
    private CancellationTokenSource? _run;

    /// <summary>The <see cref="Conversation.Identity"/> the request running was sent in (M-a): its reply is added to that conversation alone.</summary>
    private int _runFor;

    /// <summary>A kept conversation is being opened, read off the window's thread (M-a): no message is sent until it is shown or refused.</summary>
    private bool _opening;

    /// <summary>A reply is coming, or a request has not ended yet (a conversation cleared under it, M-a): no message is sent and nothing opened meanwhile.</summary>
    private bool Replying => _transcript.Working || _run is not null;

    /// <summary>1 while a batch of arrived events is waiting to be taken on the window's thread.</summary>
    private int _batchDue;

    private bool _responded;

    /// <summary>A Go's model list is on its way (CH-2.2): a second Go is refused until it answers.</summary>
    private bool _connecting;
    private readonly Stopwatch _replyClock = new();
    private TimeSpan? _lastReplyTook;

    /// <summary>The kept connection a start names (<c>AxKit.exe chat &lt;name&gt;</c>, CH-1.3); null for none.</summary>
    private readonly string? _openName;

    public ChatForm(ChatSettings settings, string? settingsError, string? openName = null)
        : this(settings, settingsError, new ChatTranscript(), openName)
    {
    }

    private ChatForm(ChatSettings settings, string? settingsError, ChatTranscript transcript, string? openName)
        : base(AxChatApp.Name, settings, ChatSettings.DefaultPath, settingsError, transcript, AxChatKeys.Transcript, "Conversation", "Message", showMarkers: true)
    {
        _settings = settings;
        _transcript = transcript;
        _openName = openName;
        _transcript.ShowThinking = settings.ShowThinking;
        PinKeptCertificates();
        SetTitle(null);

        // ---- menus and keys (CH-8.1): one command list (docs/axKit/app-kit.md AK-2), each key from the tables ----
        var session = new ToolStripMenuItem();
        session.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("&Connect to...", null, (_, _) => ConnectTo()), CommandMark.Open));
        session.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("C&onnections...", null, (_, _) => EditConnections()), CommandMark.Open));
        session.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("Choose the &model...", null, (_, _) => ChooseModel()), CommandMark.Open));
        Add(session, new Command("&New conversation...", AxChatKeys.NewConversation, NewConversation) { Mark = CommandMark.Change });
        // CH-5.3: the kept conversations, decrypted for the list alone, off the window's thread.
        session.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("Open a con&versation...", null, (_, _) => OpenConversation()), CommandMark.Open));
        session.DropDownItems.Add(Item("&Save conversation as text...", SaveConversation, BundleKeys.Save, CommandMark.Change));
        session.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("&Forget the kept key", null, (_, _) => ForgetKey()), CommandMark.Change));
        session.DropDownItems.Add(new ToolStripSeparator());
        // The llama.cpp server axChat starts itself (CH-10): starting it runs a program of the user's, an act.
        session.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("S&tart the server", null, (_, _) => StartServer(null)), CommandMark.Act));
        session.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("Sto&p the server", null, (_, _) => StopServer()), CommandMark.Change));
        session.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("Mo&dels...", null, (_, _) => ShowModels()), CommandMark.Open));
        session.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("Choose the server p&rogram...", null, (_, _) => ChooseServerProgram()), CommandMark.Change));
        session.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("Choose the model fo&lder...", null, (_, _) => ChooseModelFolder()), CommandMark.Change));
        // CH-10.6: the watchdog's state on demand, the window's own reading on the bundle's read in full key.
        Add(session, new Command("S&afety", AxChatKeys.Safety, SaySafety) { Mark = CommandMark.Read });
        // CH-10.6 (C5): the firewall rule offered, never run by axChat: a notice with the command and Copy.
        session.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("&Block the server's traffic...", null, (_, _) => ShowFirewallRule()), CommandMark.Open));
        session.DropDownItems.Add(new ToolStripSeparator());
        session.DropDownItems.Add(CreateExitItem());

        var actions = new ToolStripMenuItem();
        // The message goes to the server the user connected to: an act that reaches past the window (MC-D7).
        Add(actions, new Command("Send the &message", BundleKeys.MainAction, SendMessage) { When = () => Input.Focused, Mark = CommandMark.Act });
        Add(actions, new Command("S&top the reply", AxChatKeys.Stop, StopReply) { Mark = CommandMark.Change });
        Add(actions, new Command("Say the &details", AxChatKeys.Details, SayDetails) { Mark = CommandMark.Read });

        var navigation = new ToolStripMenuItem();
        Add(navigation, new Command("&Message field", AxChatKeys.GoToField, () => GoTo(BottomControl)) { Mark = CommandMark.Open });
        Add(navigation, new Command("&Conversation", AxChatKeys.GoToConversation, () => GoTo(Transcript)) { Mark = CommandMark.Open });
        Add(navigation, new Command("&Latest response", AxChatKeys.LatestResponse, Transcript.JumpToLatestResponse) { Mark = CommandMark.Open });
        navigation.DropDownItems.Add(new ToolStripSeparator());
        AddFindItems(navigation);
        navigation.DropDownItems.Add(new ToolStripSeparator());
        AddBookmarkItems(navigation);

        // Options (CH-8.1): the window's own first, then Text, General, Developer.
        var options = new ToolStripMenuItem();
        _speakItem = Toggle("S&peak replies", settings.SpeakReplies, on =>
        {
            _settings.SpeakReplies = on;
            SaveSettings();
            Announce(EventKind.Changed, on ? "Replies spoken" : "Replies not spoken", true);
        });
        options.DropDownItems.Add(_speakItem);
        options.DropDownItems.Add(Toggle("Show the model's &thinking", settings.ShowThinking, on =>
        {
            _settings.ShowThinking = on;
            _transcript.ShowThinking = on;
            SaveSettings();
            Announce(EventKind.Changed, on ? "Thinking shown" : "Thinking hidden", true);
        }));
        // CH-5.3 (decided 2026-11-25: off until turned on) and D4: keeping and how long.
        options.DropDownItems.Add(Toggle("Keep &conversations", settings.KeepConversations, KeepConversations));
        options.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("Keep conversations &for...", null, (_, _) => ChooseKeepFor()), CommandMark.Change));
        options.DropDownItems.Add(CreateTextMenu());
        options.DropDownItems.Add(CreateGeneralMenu());
        options.DropDownItems.Add(CreateDeveloperMenu());

        var help = CreateHelpMenu(HelpText.UserGuide, "Chat &resources",
            [("llama.cpp's server", "https://github.com/ggml-org/llama.cpp/tree/master/tools/server")]);

        // The bundle's menus (AX-9.1), Window, axKit and Help, end the bar in every window.
        PlaceMenuBar(MenuBar, session, actions, navigation, CreateTranscriptContext("&Quote this line into the message"), options, help);

        // Send the message is Ctrl+Enter, the bundle's main action (AX-8.10 rule 3), as in axClaude, and Enter in the
        // field sends too, a key of its own (CommandMeaningsTests: one name, one chord across the apps); Escape in the field is the guard,
        // which only speaks (CH-4.5); in the conversation Escape goes back to the field and Enter quotes the line, the
        // conversation window's own.
        AddKey(new Command("Send: Enter in the message field", AxChatKeys.Enter, SendMessage) { When = () => Input.Focused, Mark = CommandMark.Act });
        AddKey(new Command("The guard: Escape sends nothing", AxChatKeys.Escape, Guard) { When = () => Input.Focused, Mark = CommandMark.Read });
        // CH-5.3: Delete in Open a conversation's list removes the kept conversation selected, after a question.
        AddKey(new Command("Remove the kept conversation: Delete in Open a conversation's list", AxChatKeys.RemoveKept, RemoveKept) { When = InKeptList, Mark = CommandMark.Act });
        Transcript.LineChosen += QuoteLine;

        UpdateStatus();
        ApplyTextFont();
        RestoreWindow();
    }

    // ---- what the conversation window asks for ----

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

        SetStatus(Replying ? "Replying" : "Ready", $"{connection.Dialect.Name}, model {ModelChoice.Shown(connection.Model)}");
    }

    // ---- what the window base asks for ----

    protected override string Shortcuts => HelpText.Shortcuts;

    /// <summary>Numbers and fixed words only (CH-7.4): never an address, a key, a message or a reply.</summary>
    protected override IEnumerable<string> DiagnosticsLines =>
        [$"Connection: {(_connection is null ? "none" : _connection.Started ? "the server axChat started" : _connection.Local ? "this computer or the local network" : "the internet")}, exchanges {_transcript.ExchangeCount}, {(Replying ? "replying" : "idle")}, the server axChat starts {(_server is null ? "not running" : "running")}, the watchdog {(_lastViolation is { } last ? "stopped it: " + last.Violation.Problem : "found nothing")}, {_settings.Connections.Count} connections kept"];

    protected override void SaveCommand() => SaveConversation();

    /// <summary>
    /// The start (CH-1.3): the kept connection the command line names, else the one used last, opened with no form;
    /// with none kept, the connection form. The focus is in the field first, then what opens comes over it.
    /// </summary>
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        BeginInvoke(OpenAtStart);
        // D4: the kept conversations older than their retention removed at the start, said once.
        BeginInvoke(RemoveOldKept);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _closing.Cancel();
        _run?.Cancel();
        EventDoor.Working(false);
        // CH-10.1: the server axChat started ends with its window, and every model process with it.
        _server?.Dispose();
        _server = null;
        // M1: the kept file shown is held no longer, after the writes before it.
        LetGoOfKept();
        base.OnFormClosing(e);
    }

    /// <summary>M-c: the last keep is waited for, two seconds at most, before the window is gone and the process may end.</summary>
    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        SettleKeeping();
        _httpLocal?.Dispose();
        _httpRemote?.Dispose();
        base.OnFormClosed(e);
    }

    // ---- connecting (CH-2) ----

    /// <summary>
    /// The connection form (CH-2.1): Dialect, Address, Key and Go. The address starts with the last connection's, or
    /// the dialect's default, and follows the dialect while it still holds the default of the one before (kept once
    /// typed). The key is hidden and empty; a kept key is said in the field's name. With <paramref name="failure"/>
    /// (CH-2.3) the form comes back after a failed Go with what was typed, the key emptied, and its text the failure.
    /// </summary>
    private void ShowConnectForm(string? failure, ChatDialect? dialectTyped = null, string? addressTyped = null)
    {
        if (Replying)
        {
            Refuse(ReplyComingWords);
            return;
        }

        var start = dialectTyped ?? Dialects.Find(_settings.Dialect);
        var controls = new FormControls();
        var dialects = controls.AddList("Choose the kind of server", [.. Dialects.Presets.Select(dialect => dialect.Name)], Dialects.Presets.ToList().IndexOf(start));
        var address = controls.AddText("Type the server's address", addressTyped ?? (_settings.Address.Length > 0 && dialectTyped is null && Dialects.Find(_settings.Dialect) == start ? _settings.Address : start.DefaultAddress));
        var key = controls.AddText(KeyFieldName(address.Text, null));
        key.UseSystemPasswordChar = true;
        // CH-7.3, root rule 3: the kept keys read once, off the window's thread, as the form opens; the field's name
        // then follows the address typed without a read at each key press.
        IReadOnlySet<string>? kept = null;
        Do(async () =>
        {
            kept = await Task.Run(() => ChatKeys.KeptNames(AppPaths.ChatKeysFolder));
            if (!key.IsDisposed)
            {
                key.AccessibleName = KeyFieldName(address.Text, kept);
            }
        });
        var shownDialect = start;
        dialects.SelectedIndexChanged += (_, _) =>
        {
            var chosen = Dialects.Presets[Math.Max(0, dialects.SelectedIndex)];
            // CH-2.1: the address follows the dialect while it holds the last dialect's default or nothing.
            if (address.Text.Trim().Length == 0 || address.Text.Trim() == shownDialect.DefaultAddress)
            {
                address.Text = chosen.DefaultAddress;
            }

            shownDialect = chosen;
        };
        address.TextChanged += (_, _) => key.AccessibleName = KeyFieldName(address.Text, kept);

        var text = failure is null
            ? "Connect to a chat server. Choose the kind of server, check its address, type its key if it needs one, and press Go: axChat asks the server for its models. Nothing is sent before Go."
            : $"Not connected. {failure}. Change what is needed and press Go again.";
        if (failure is not null)
        {
            EventDoor.Raise(EventKind.Failed);
        }

        ShowForm(failure is null ? "Connect" : "Not connected", text, controls, "&Go",
            () => Go(Dialects.Presets[Math.Max(0, dialects.SelectedIndex)], address.Text, key.Text),
            missing: () => AddressRule.Check(address.Text) is { Refusal: { } why } ? (address, why) : null,
            cancelled: () => Announce(_connection is null ? NotConnectedWords : StillConnectedWords, false),
            sayText: failure is not null);
    }

    /// <summary>The Key field's name, an instruction that says whether a key is kept for the address typed (CH-7.3): <paramref name="kept"/> the names of the kept keys, null until they are read.</summary>
    private static string KeyFieldName(string addressText, IReadOnlySet<string>? kept) =>
        kept is not null && AddressRule.Check(addressText).Address is { } address && kept.Contains(ChatKeys.NameFor(address))
            ? "A key is kept for this address: type a new one to change it, or leave it empty to use it"
            : "Type the server's key, or leave it empty for a server without one";

    /// <summary>
    /// Go (CH-2.2): the models asked for within ten seconds, off the window's thread. One is taken; several are offered
    /// in the control area; none listed, the dialect's default or none. A failure brings the form back (CH-2.3). The
    /// first request axChat makes, and only on this press (CH-7.1).
    /// </summary>
    private void Go(ChatDialect dialect, string addressText, string typedKey, string? keptModel = null)
    {
        var (checkedAddress, refusal) = AddressRule.Check(addressText);
        if (checkedAddress is not { } address)
        {
            // A kept connection of an earlier version with a plain http address (C5): the form, with why.
            ShowConnectForm(refusal, dialect, addressText);
            return;
        }

        if (_connecting)
        {
            // CH-2.2: one Go at a time; the first one's answer decides.
            Refuse("Already connecting");
            return;
        }

        var local = AddressRule.IsLocal(address.Host);
        _connecting = true;
        Announce(EventKind.Busy, "Connecting", false);
        Do(async () =>
        {
            ModelsAnswer answer;
            string? kept;
            var clock = Stopwatch.StartNew();
            try
            {
                // Root rule 3: the kept key is read off the window's thread, as the request runs.
                kept = await Task.Run(() => ChatKeys.Read(AppPaths.ChatKeysFolder, address));
                var key = typedKey.Length > 0 ? typedKey : kept;
                // C5b, M2: a refusal noted by an earlier request is no reason for this one's failure.
                _trust.ForgetRefused(address);
                answer = await Task.Run(() => ChatRun.ModelsAsync(Http(local), address, key, _closing.Token));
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
            Log.Info($"axChat: the model list answered {answer.Status} in {clock.ElapsedMilliseconds} ms, {answer.Models?.Count ?? 0} models");
            if (answer.Failure is { } refusal && refusal.Contains(ChatErrors.CertificateNotTrusted, StringComparison.Ordinal) && _trust.Refused(address) is { } seen)
            {
                // CH-7.2 (C5): a certificate Windows could not verify is asked about once; one other than the trusted
                // one is refused with both fingerprints, never asked again.
                if (seen.State == TrustState.Unknown)
                {
                    AskTrust(seen, address, () => Go(dialect, addressText, typedKey, keptModel), () => ShowConnectForm(TrustRefusedWords(address), dialect, addressText));
                }
                else
                {
                    ShowConnectForm(ServerTrust.ChangedWords(address.Host, seen), dialect, addressText);
                }

                return;
            }

            if (answer.Failure is { } failure)
            {
                if (ChatKeys.Refused(answer.Status) && typedKey.Length == 0 && kept is not null)
                {
                    // CH-2.3: a kept key the server refused is forgotten.
                    await Task.Run(() => ChatKeys.Forget(AppPaths.ChatKeysFolder, address));
                }

                ShowConnectForm(failure, dialect, addressText);
                return;
            }

            var used = typedKey.Length > 0 ? typedKey : kept;
            if (typedKey.Length > 0)
            {
                // CH-7.3: kept for this Windows account once the server took it.
                await Task.Run(() => ChatKeys.Keep(AppPaths.ChatKeysFolder, address, typedKey));
            }

            var preferred = keptModel is { Length: > 0 } ? keptModel
                : address.AbsoluteUri == AddressRule.Check(_settings.Address).Address?.AbsoluteUri && _settings.Model.Length > 0 ? _settings.Model
                : dialect.DefaultModel;
            Offer(new Connection(dialect, address, used, local, string.Empty), answer.Models ?? [], preferred, keptModel is { Length: > 0 });
        });
    }

    /// <summary>
    /// The model of a connection that answered (CH-2.2): one listed is taken; several are offered in the field's place
    /// with <paramref name="preferred"/> selected, or, for a kept connection (<paramref name="takeKept"/>, CH-2.4), its
    /// kept model is taken at once when the server lists it.
    /// </summary>
    private void Offer(Connection connection, IReadOnlyList<string> models, string preferred, bool takeKept)
    {
        if (Replying)
        {
            // M1: no list in the field's place while a reply is coming, only to be refused at the choice (Connect).
            Refuse(ConnectionNotTakenWords);
            return;
        }

        if (takeKept && models.Contains(preferred, StringComparer.Ordinal))
        {
            Connect(connection with { Model = preferred });
            return;
        }

        var (taken, offered, start) = ModelChoice.Of(models, preferred);
        if (taken is not null)
        {
            Connect(connection with { Model = taken });
            return;
        }

        // CH-2.2: several models, offered in the field's place with the remembered or the dialect's own selected.
        Input.Visible = false;
        Area.ShowList("Choose the model", [.. offered.Select(ModelChoice.Shown)], start, null, focus: true, hold: true,
            (index, _) =>
            {
                CloseArea();
                Connect(connection with { Model = offered[index] });
            },
            () =>
            {
                CloseArea();
                Announce(EventKind.Cancelled, _connection is null ? NotConnectedWords : StillConnectedWords, true);
            });
    }

    /// <summary>
    /// The connection taken (CH-2.4a): to the server the conversation was held with (the server axChat starts counts as
    /// one whatever its port), or with no conversation yet, at once; from the server it was held with to another, only
    /// after the question Ctrl+N asks, which starts on its confirming answer, so that a conversation never goes to
    /// another server unasked, and No keeps the connection as it was. A conversation opened, or one whose server is no
    /// longer connected, is connected at once, since connecting sends nothing of it, and the question of an opened
    /// conversation follows (the second look at C4, H1): nothing is sent there before the user answers Send it. While a
    /// reply is coming no connection is taken and nothing is asked (the second look at C4c, M1): a Go or a server start
    /// that answers off the window's thread meanwhile is refused, and the connection stays as it was.
    /// </summary>
    private void Connect(Connection next)
    {
        if (Replying)
        {
            Refuse(ConnectionNotTakenWords);
            return;
        }

        if (_conversation.Turns.Count == 0 || HeldWith(next))
        {
            Connected(next);
            return;
        }

        if (_connection is not { } current || !HeldWith(current))
        {
            Connected(next, askFirst: true);
            return;
        }

        ShowNotice(Notice.Ask("Start a new conversation?",
            $"This conversation was held with the server at {HostOf(current)}. A connection to {HostOf(next)} starts a new one, so that nothing of it is sent to another server. {(IsKept ? "The conversation stays kept: Session, Open a conversation brings it back." : "The conversation is kept nowhere: save it as text first (Session) to keep it.")} No stays connected as before.",
            "&New conversation", () =>
            {
                if (Replying)
                {
                    // M1: the question answered after a reply began: the conversation and the connection stay.
                    Refuse(ConnectionNotTakenWords);
                    return;
                }

                ClearConversation();
                Connected(next);
            },
            "&No", () => Announce(EventKind.Cancelled, StillConnectedWords, true)));
    }

    /// <summary>What a connection that answered while a reply is coming gets (M1): it is not taken, and the stop key stops the reply first.</summary>
    private string ConnectionNotTakenWords => ReplyComingWords + "; " + (_connection is null ? "not connected" : "still connected as before");

    /// <summary>
    /// Connected (CH-2.2): the connection kept by its name for the next start (CH-2.4, without a key), the caution
    /// written for a model the conversation has none for (CH-6.1), the words said, the focus in the field. With
    /// <paramref name="askFirst"/>, the conversation shown was held with another server: the words open CH-2.4a's
    /// question instead, and nothing of it is sent before its answer (H1).
    /// </summary>
    private void Connected(Connection connection, bool askFirst = false)
    {
        _connection = connection;
        _conversation.Model = connection.Model;
        KeepConnection(connection);
        // CH-5.1: the kept connection's system prompt goes first in every request from now on.
        _conversation.SystemPrompt = Connections.Find(_settings.Connections, _settings.LastConnection)?.SystemPrompt ?? string.Empty;
        var model = ModelChoice.Shown(connection.Model);
        _transcript.AddSystemLine($"Connected to {connection.Dialect.Name} at {connection.Address.Authority}, model {model}");
        // CH-6.1, root rule 11: the words are AiCaution's, never written afresh.
        _transcript.AddCaution(CautionWho(connection));
        SetTitle(new Opened(model));
        UpdateStatus();
        EventDoor.Raise(EventKind.Ready);
        Input.Focus();
        if (askFirst)
        {
            _transcript.AddSystemLine($"The conversation shown was held with another server: nothing of it is sent to {HostOf(connection)} unless you say so");
            AskSendElsewhere(connection, sendAfter: null, $"Connected to {connection.Dialect.Name}, model {model}. ");
            return;
        }

        Announce(EventKind.Ready, $"Connected to {connection.Dialect.Name}, model {model}", true);
    }

    // ---- the conversation (CH-4) ----

    /// <summary>Enter in the field (CH-4.1): the message sent with the conversation before it; the field empties.</summary>
    private void SendMessage()
    {
        var text = Input.Text.TrimEnd();
        if (_connection is not { } connection)
        {
            Refuse(NotConnectedWords);
            return;
        }

        if (Replying)
        {
            Refuse("A reply is still coming: " + BundleKeys.Text(AxChatKeys.Stop) + " stops it");
            return;
        }

        if (_opening)
        {
            // M-a: the conversation shown is about to be replaced; the message stays in the field.
            Refuse(OpeningWords);
            return;
        }

        if (text.Trim().Length == 0)
        {
            Refuse("Type a message");
            return;
        }

        if (_conversation.Turns.Count > 0 && !HeldWith(connection))
        {
            // CH-2.4a, H1: a conversation held with another server goes to this one only at the user's word; the message stays in the field.
            AskSendElsewhere(connection, sendAfter: SendMessage);
            return;
        }

        Input.Clear();
        StartRequest(connection, text, again: false);
    }

    /// <summary>
    /// A message's request (CH-4.1, CH-4.4): its exchange block in the conversation shown, the conversation sent through
    /// <see cref="ChatRun"/> off the window's thread with the stop key's cancellation. <paramref name="again"/> sends the
    /// message waiting for its reply once more, after exchanges were left out (CH-5.2), in a block of its own.
    /// </summary>
    private void StartRequest(Connection connection, string text, bool again)
    {
        // CH-2.4a: the conversation is held with the server it is sent to; its kept file holds that server's mark.
        HoldWith(connection);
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
        _speech.Reset();
        _responded = false;
        _replyClock.Restart();
        _run = new CancellationTokenSource();
        var stop = _run.Token;
        EventDoor.Raise(EventKind.Sent);
        EventDoor.Working(true);
        UpdateStatus();
        var http = Http(connection.Local);
        Do(async () =>
        {
            // The second guard (the second look at C1, M1): a request that ends without its end event, whatever the
            // reason, still ends the reply, so that the window never waits for it.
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
            Log.Info($"axChat: the reply's request answered {status} in {_replyClock.ElapsedMilliseconds} ms");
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
            // M-a: the conversation this reply was asked in is no longer shown: nothing of it reaches the one shown.
            if (batch.Any(one => one.Kind is ChatEventKind.Finished or ChatEventKind.Failed))
            {
                EndedElsewhere();
            }

            return;
        }

        if (!_responded && batch.Any(one => one.Kind is ChatEventKind.Text))
        {
            _responded = true;
            EventDoor.Working(false);
            EventDoor.Raise(EventKind.Responding);
        }

        // CH-6.3, CH-D6: a tool call is a line of the model's (ChatTranscript) and nothing more; the server ends the
        // turn there itself (finish_reason "tool_calls"), and axChat runs no tools.
        _transcript.Take(batch);
        var end = batch.LastOrDefault(one => one.Kind is ChatEventKind.Finished or ChatEventKind.Failed);
        var stopped = end is { Kind: ChatEventKind.Finished, Why: FinishReason.Stopped };
        var words = _settings.SpeakReplies && !stopped ? _speech.Next(_transcript.ReplyLines, ended: end is not null) : null;
        if (end is not null)
        {
            // The reply's last words and its end in one notification (AX-7.3; a burst of two NVDA may cut short).
            Ended(end, words);
        }
        else if (words is not null)
        {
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
        EventDoor.Working(false);
        _lastReplyTook = _replyClock.Elapsed;
        _replyClock.Stop();
        // Not disposed: the request may still hold its token for a moment after its last event; nothing else holds it.
        _run = null;
        var reply = _transcript.ReplySource;
        if (end is { Kind: ChatEventKind.Failed, Overflow: { } overflow } && reply.Trim().Length == 0 && _stoppedBecause is null)
        {
            // CH-5.2: the conversation is longer than the model takes. The message stays while the user is asked
            // whether to send it again without the oldest exchanges; nothing is left out without his word.
            var leaveOut = ContextShortening.Count(_conversation.Turns, _conversation.SystemPrompt, overflow);
            if (leaveOut > 0)
            {
                Log.Info($"axChat: the reply ended, the conversation longer than the model takes, {leaveOut} exchanges offered to leave out");
                OfferShortening(leaveOut, overflow);
                return;
            }

            // M3: nothing is offered that cannot fit; the words name the system prompt when there is one.
            end = end with { Text = end.Text + ". " + ContextShortening.NothingFits(_conversation.SystemPrompt, Conversation.SentExchanges(_conversation.Turns).Count > 0) };
        }

        // A reply that brought no words leaves no turn: the message is taken back, so that two messages never stand
        // in a row, and put back into an empty field to be sent again; a field that holds other text keeps it, and
        // the message is written out at the end of the conversation (CH-4.6). Either is said, whatever the end.
        var backInField = string.Empty;
        if (reply.Trim().Length > 0)
        {
            _conversation.AddReply(reply);
            // CH-5.3: while Options, Keep conversations is on, the conversation is kept after each reply.
            KeepNow();
        }
        else
        {
            backInField = TakeBack();
        }

        Log.Info($"axChat: the reply ended, {(end.Kind == ChatEventKind.Failed ? "failed" : end.Why.ToString())}, {_lastReplyTook.Value.TotalMilliseconds:0} ms, {_transcript.TokensOut} tokens");
        var before = lastWords is null ? string.Empty : lastWords + " ";
        if (_stoppedBecause is { } why)
        {
            // CH-10.6: the watchdog stopped the server while this reply came; its words are the end's.
            _stoppedBecause = null;
            Announce(EventKind.ProgramEnded, why + backInField, true);
            return;
        }
        if (end.Kind == ChatEventKind.Failed)
        {
            // One line of failure is said with no sound (the kind's words, docs/axKit/families.json).
            Announce(EventKind.Failed, before + "Failed: " + end.Text + backInField, true);
            return;
        }

        if (end.Why == FinishReason.Stopped)
        {
            // Cancelled has no sound of its own (the table, EventPresenter): the word alone, at once, over the reply's speech.
            Announce(EventKind.Cancelled, "Stopped" + backInField, true);
            return;
        }

        var said = end.Why switch
        {
            FinishReason.Length => ChatTranscript.LengthLine,
            FinishReason.Refused => ChatTranscript.RefusedLine,
            FinishReason.ToolCall => "The model asked to use a tool; axChat runs no tools",
            _ => reply.Trim().Length == 0 ? ChatTranscript.NoReplyLine : "Done",
        };
        EventDoor.Raise(EventKind.TurnDone);
        Announce(EventKind.TurnDone, before + said + backInField, false);
    }

    /// <summary>
    /// The end of a reply whose conversation left the window while it came (M-a): the request's state ended, nothing of
    /// the reply added, kept or taken back into the conversation shown, and the end said in fixed words.
    /// </summary>
    private void EndedElsewhere()
    {
        EventDoor.Working(false);
        _replyClock.Stop();
        _run = null;
        Log.Info("axChat: a reply ended after its conversation left the window; it was not added to another");
        UpdateStatus();
        if (_stoppedBecause is { } why)
        {
            // CH-10.6: the watchdog's words are the end's, as at any reply's end.
            _stoppedBecause = null;
            Announce(EventKind.ProgramEnded, why, true);
            return;
        }

        Announce(EventKind.Cancelled, "The reply to the conversation before ended; it is not part of this one", false);
    }

    /// <summary>What a message gets while a kept conversation is being opened (M-a).</summary>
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
        Announce(EventKind.Said, $"Enter sends the message; {BundleKeys.Text(AxChatKeys.Stop)} stops a reply", true);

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
            // L5: the conversation shown is about to be replaced by the one being opened.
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

        ShowNotice(Notice.Ask("Start a new conversation?", "This conversation is kept nowhere: once it is gone it cannot be brought back. Save it as text first (Session) to keep it, or turn on Options, Keep conversations.", "&New conversation",
            () => StartNewConversation("New conversation")));
    }

    /// <summary>The new conversation of Ctrl+N: the old one gone from the window, the connection's line and the caution written again, <paramref name="said"/> said.</summary>
    private void StartNewConversation(string said)
    {
        ClearConversation();
        if (_connection is { } connection)
        {
            _transcript.AddSystemLine($"New conversation with {connection.Dialect.Name}, model {ModelChoice.Shown(connection.Model)}");
            // CH-6.1: the new conversation, and its saved text, carry the caution as the first one did.
            _transcript.AddCaution(CautionWho(connection));
        }

        UpdateStatus();
        Announce(EventKind.Done, said, true);
    }

    /// <summary>The conversation and its lines gone (CH-4.8, CH-2.4a); the connection stays. A conversation kept stays in its file, which this window holds no longer; the next one gets a file of its own (CH-5.3).</summary>
    private void ClearConversation()
    {
        // M-a: a reply still coming belongs to the conversation that goes: it is stopped, and its end adds nothing here.
        _run?.Cancel();
        _conversation.Clear();
        _transcript.Clear();
        LetGoOfKept();
        _keptFile = null;
        _startedAt = null;
        _heldWith = null;
        _heldMark = null;
        _heldNames = null;
        _heldWords = "another server";
    }

    /// <summary>Who the caution names (CH-6.1): the model as said, or the server's model when none is named.</summary>
    private static string CautionWho(Connection connection)
    {
        var model = ModelChoice.Shown(connection.Model);
        return model == "none" ? "the server's model" : model;
    }

    /// <summary>Enter on a line of the conversation: the line quoted into the message field, on a line of its own, the caret after it.</summary>
    private void QuoteLine(int number, int count, string text)
    {
        if (Area.Current is not null)
        {
            Refuse("Answer the list first");
            return;
        }

        var quote = "> " + text;
        Input.Text = Input.TextLength == 0 ? quote + "\r\n" : Input.Text.TrimEnd() + "\r\n" + quote + "\r\n";
        Input.Select(Input.TextLength, 0);
        Input.Focus();
        Announce(EventKind.Done, $"Line {number} quoted", true);
    }

    /// <summary>Session, Forget the kept key (CH-7.3): the key of the last connection's address forgotten.</summary>
    private void ForgetKey()
    {
        var address = _connection?.Address ?? AddressRule.Check(_settings.Address).Address;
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
                // Data written, a saved conversation: the user's Ctrl+S, to the file he chose in Windows' save dialog (CH-4.8).
                await File.WriteAllLinesAsync(path, lines);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // CH-7.4 (the second look at C4, L4): the log gets fixed words alone, never the path or the reason; the window says both.
                Log.Info("axChat: a conversation could not be saved as text");
                var words = $"{path} could not be written: {ex.Message}";
                _transcript.AddSystemLine(words);
                ShowError("Error", words);
                return;
            }

            Announce(EventKind.Done, "Saved " + Path.GetFileName(path), true);
        });
    }
}
