using AxChatCloud.Core.Record;
using AxChatCloud.Core.Transcript;
using AxKit.Core.Transcript;

namespace AxChatCloud.Core.Streaming;

/// <summary>What a typed text is to the run, by the slash commands the run named (<see cref="StreamModel.TypedTextOf"/>, docs/axChatCloud/stream-mode.md SM-5.8, SM-5.9).</summary>
public enum TypedText
{
    /// <summary>A message: a text that starts with no slash and no shell mark, or a path such as /tmp/notes.</summary>
    Message,

    /// <summary>A line that starts with the shell mark (<c>!</c>): the screen runs it in its shell; the stream gives it to Claude as a message (measured 2026-11-25, SM-5.6).</summary>
    ShellLine,

    /// <summary>A command the run takes, or any command while the run has named none yet: sent as a command.</summary>
    Command,

    /// <summary>A command of Claude Code's own that the run does not take: one of its screen alone. Never sent; the run would answer that it "isn't available in this environment" (measured 2026-11-26).</summary>
    ScreenCommand,

    /// <summary>A name the run does not know as a command: sent anyway, it goes to Claude as a message (measured 2026-11-26).</summary>
    UnknownCommand,
}

/// <summary>
/// The conversation and the facts of a session as Claude Code's non-interactive stream gives them
/// (docs/axChatCloud/stream-mode.md SM-3, SM-4): what axChatCloud's window reads of Claude Code, its lines on the bundle's
/// <see cref="LineStore"/> and the facts and events below. It is handed each line of the stream read down
/// (<see cref="Take"/>), each message the window sends (<see cref="Send"/>) and each question Claude Code asks
/// (<see cref="Ask"/>), and keeps the lines a window shows, labelled as Claude Code's screen labels them
/// (<c>you:</c>, <c>claude:</c>, <c>tool:</c>), so that every key of the conversation finds them. A line is final when
/// it is added. What it does with each kind of line is settled by the recordings in tests/fixtures/streams, which
/// <c>StreamModelTests</c> replay; their page says what the recordings showed. Single threaded: call everything from
/// one thread.
/// </summary>
public sealed class StreamModel : LineStore
{
    /// <summary>
    /// A message the window sent, with its block: placed at once when Claude was idle, else when Claude takes it up.
    /// Awaited while it is in the list. When Claude Code tells the states (<see cref="_states"/>): taken up at its
    /// <see cref="MessageState.Started"/>, no longer awaited at its <see cref="MessageState.Completed"/> or
    /// <see cref="MessageState.Cancelled"/>, or at the end of the turn that took it up or names it answered, or when
    /// Claude Code says it holds none (<see cref="HoldsNone"/>). Without them: taken up when its line comes back, which
    /// ends its wait, or no longer awaited once its turn is over (<see cref="TakeEnd"/>). Every wait ends with the run
    /// (<see cref="NewRun"/>).
    /// </summary>
    private sealed class Sent(string text, List<Line> block, int turnsBefore, string id)
    {
        public string Text { get; } = text;

        /// <summary>The id the window wrote it with (<see cref="ClaudeCodeStream.UserLine"/>), by which Claude Code tells its state (stream-mode.md SM-5.10); empty when it has none.</summary>
        public string Id { get; } = id;

        public List<Line> Block { get; } = block;

        /// <summary>How many turns had begun when it was sent: a turn begun after it is the one it started. The way without the states alone goes by it.</summary>
        public int TurnsBefore { get; } = turnsBefore;

        public bool Placed { get; set; }

        /// <summary>Claude Code told it <see cref="MessageState.Started"/>: Claude read it. A message cancelled before that was never read.</summary>
        public bool Started { get; set; }

        /// <summary>
        /// Claude Code told it <see cref="MessageState.Queued"/>: Claude Code read its line and holds it. Only such a
        /// message is ended as not taken when Claude Code says that it holds nothing (<see cref="HoldsNone"/>): one whose
        /// line Claude Code had not read when it wrote that is left alone.
        /// </summary>
        public bool ToldQueued { get; set; }

        /// <summary>With the states: its line came back by its id. Claude Code has it in the running turn, out of its queue, even before it tells it started (the fixture mid-turn), so it is never ended as not taken.</summary>
        public bool CameBack { get; set; }

        /// <summary>The line <see cref="NotRunLine"/> that <see cref="HoldsNone"/> put under its block: taken out again when Claude Code tells it started after all (<see cref="TakenAfterAll"/>).</summary>
        public Line? NotTakenLine { get; set; }
    }

    /// <summary>The messages written and still awaited, oldest first. While one is here a turn is still to come or runs.</summary>
    private readonly List<Sent> _sent = [];

    /// <summary>
    /// Claude Code tells each message's state by its id (stream-mode.md SM-5.10): its start line names the capability
    /// (<see cref="StreamLine.MessageStates"/>), or a state line came, which comes before the first start line. The one
    /// switch between the two ways of following the messages: by their states with it, by their texts and the turns
    /// without it (an older Claude Code; the recordings whose names end in -plain, and worker).
    /// </summary>
    private bool _states;

    /// <summary>The ids of everything the window wrote in this run, messages and commands: a message come back is the user's only with one of them (when <see cref="_states"/>).</summary>
    private readonly HashSet<string> _written = new(StringComparer.Ordinal);

    /// <summary>Without the states: the messages no longer awaited at the last end of a turn, though they never came back (<see cref="TakeEnd"/>): one that comes back after all is not placed twice.</summary>
    private List<Sent> _givenUp = [];

    /// <summary>With the states: the messages of this run ended as not taken because Claude Code said it held nothing (<see cref="HoldsNone"/>). One Claude Code tells started after all is awaited again as any started message, its block placed once.</summary>
    private readonly List<Sent> _notTaken = [];

    /// <summary>The last end line was that of a turn the user interrupted (<see cref="ClaudeCodeStream.Interrupted"/>), which rings no bell: a message ended as not taken after it rings none either (<see cref="HoldsNoneBetweenEnds"/>).</summary>
    private bool _endInterrupted;

    /// <summary>How many turns have begun in this run (a start line that began one).</summary>
    private int _turnsBegun;

    /// <summary>The messages that waited and were taken up since <see cref="MessageTaken"/> was last raised: said together at the first line that is no message come back and no state line.</summary>
    private int _takenUnsaid;

    /// <summary>The lines of the tool calls that have no result yet, by the call's id: a result that failed turns its call's line into an error's.</summary>
    private readonly Dictionary<string, Line> _calls = new(StringComparer.Ordinal);

    /// <summary>The calls that are a question of Claude's and get no line: the question is the window's to show and to record.</summary>
    private readonly HashSet<string> _questions = new(StringComparer.Ordinal);

    /// <summary>The folder Claude works in, with its separator at the end, by which a file a call names is shortened; empty when not known.</summary>
    private string _folder = string.Empty;

    /// <summary>Between a turn's start (a message written while idle, a start line) and its end line.</summary>
    private bool _turn;

    /// <summary>The slash commands the window sent whose end line has not come: what the assistant writes meanwhile, with no message come back, is a command's print and no reply.</summary>
    private int _commands;

    /// <summary>A message, or a command that runs the model, has come back in the turn that runs: from there on its texts are Claude's replies.</summary>
    private bool _taken;

    /// <summary><see cref="ResponseStarted"/> was raised for the response that runs: the turn's, or the message's taken up last in it.</summary>
    private bool _responded;

    /// <summary>
    /// The turn that runs began with a slash command of the window's awaited and no message: its end line is that
    /// command's, whatever turns it counts. A command Claude Code runs by itself counts none (/model); a skill or a
    /// custom command runs the model and counts them, and without this its end would leave the command awaited, and
    /// Claude working, for good (recorded 2026-11-25, the fixture custom-command).
    /// </summary>
    private bool _commandTurn;

    /// <summary>The command that runs said words of its own ("Conversation cleared", "Conversation compacted"): its end says no Done after them.</summary>
    private bool _ownWords;

    /// <summary>
    /// The folder Claude works in, for shortening the files its calls name; null when not known. Said with every
    /// start of Claude Code and not once with the model: a window keeps its model while its folder changes.
    /// </summary>
    public void WorksIn(string? folder) => _folder = string.IsNullOrEmpty(folder) ? string.Empty : folder.TrimEnd('\\', '/') + "\\";

    public StreamModel()
        : base(0, 0)
    {
    }

    /// <summary>Claude waits for an answer of the user's: a question Claude Code asked, or the user's own words after Other.</summary>
    public bool PromptPending { get; private set; }

    /// <summary>The question Claude waits on, with its answers; null while it waits on none, or on the user's own words.</summary>
    public Question? PendingQuestion { get; private set; }

    /// <summary>The row that asks for the user's own words, in Claude Code's wording (<see cref="ClaudeCodeTexts.TextPromptFor"/>); null while none are awaited.</summary>
    public string? TextPrompt { get; private set; }

    /// <summary>
    /// Claude works: from a message written while it was idle, or a start line, until an end line that leaves no
    /// message of the window's awaited and no command's end due. With the states a message is awaited until Claude Code
    /// tells it completed or cancelled, the turn that took it up ends, or Claude Code says it holds none
    /// (<see cref="HoldsNone"/>); without them, until its line comes back or its turn is over. Without the states the
    /// end line's own count of waiting messages is not gone by: a message written while a reply was being written
    /// starts a turn of its own after an end line that counted none, when the message carried no origin (the fixture
    /// while-writing-plain).
    /// </summary>
    public bool Working { get; private set; }

    /// <summary>The messages written while Claude worked that Claude has not taken up yet (with the states: not yet told started), whose block is not yet in the conversation.</summary>
    public int QueuedMessages { get; private set; }

    /// <summary>The permission mode in force, in Claude Code's words for it (<see cref="ClaudeCodeStream.ModeWords"/>); null until a line has named one.</summary>
    public string? Mode { get; private set; }

    /// <summary>The background work in words, "1 shell" or "1 shell, 2 agents"; null when none runs.</summary>
    public string? Background { get; private set; }

    /// <summary>The agents that run in the background, each with its type and description; empty when none runs.</summary>
    public IReadOnlyList<BackgroundAgent> BackgroundAgents { get; private set; } = [];

    /// <summary>The description of each shell that runs in the background, as Claude Code lists it ("Run ping in background"); empty when none runs.</summary>
    public IReadOnlyList<string> BackgroundShells { get; private set; } = [];

    /// <summary>The permission mode in force by Claude Code's own name (<see cref="Mode"/> has its words for it); empty while not known. What the window's mode key counts on from (<see cref="ClaudeCodeStream.NextMode"/>).</summary>
    public string ModeName { get; private set; } = string.Empty;

    /// <summary>Every permission mode this run has been in, by Claude Code's own names, in the order it was.</summary>
    public IReadOnlyList<string> ModesSeen => _modesSeen;

    private readonly List<string> _modesSeen = [];

    /// <summary>The session's id as the last start line gave it: what a later run is given to take the conversation up. An id: never shown, said or logged.</summary>
    public string Session { get; private set; } = string.Empty;

    /// <summary>Claude Code's version as the first start line gave it; empty before.</summary>
    public string Version { get; private set; } = string.Empty;

    /// <summary>The model in use by its full name, as the last start line gave it; empty before the first turn.</summary>
    public string ModelInUse { get; private set; } = string.Empty;

    /// <summary>The models the run can be given, as the answer to the first request listed them (SM-5.5); empty until it came.</summary>
    public IReadOnlyList<StreamModelChoice> Models { get; private set; } = [];

    /// <summary>
    /// The slash commands the run takes, by name without the slash, as the answer to the first request listed them and
    /// each start line names them again (SM-5.8); empty until then. The user's own commands and skills are among them:
    /// never logged as a list.
    /// </summary>
    public IReadOnlyList<string> Commands { get; private set; } = [];

    /// <summary>
    /// What a typed text is to the run (SM-5.8, SM-5.9): a message, a shell line, a command it takes, a command of
    /// Claude Code's screen alone (known by name to <see cref="SlashCommands"/> and not on the run's list), or a name the
    /// run does not know. A text is a command when it starts with the slash and its first word is a name (letters,
    /// digits, '-', '_', ':', '.'), so that a path is a message. While the run has named no command, every command
    /// counts as taken.
    /// </summary>
    public TypedText TypedTextOf(string text)
    {
        var trimmed = text.TrimStart();
        if (trimmed.Length > 0 && trimmed[0] == ClaudeCodeTexts.PromptBang)
        {
            return TypedText.ShellLine;
        }

        if (trimmed.Length < 2 || trimmed[0] != ClaudeCodeTexts.CommandStart)
        {
            return TypedText.Message;
        }

        var end = trimmed.IndexOfAny([' ', '\t', '\r', '\n']);
        var name = end < 0 ? trimmed[1..] : trimmed[1..end];
        if (name.Length == 0 || !name.All(c => char.IsLetterOrDigit(c) || c is '-' or '_' or ':' or '.'))
        {
            return TypedText.Message;
        }

        if (Commands.Count == 0 || Commands.Contains(name, StringComparer.OrdinalIgnoreCase))
        {
            return TypedText.Command;
        }

        // A name Claude Code's own table knows, by its name or an alias (/settings for /config): taken when the run
        // lists it by any of them, else a command of the screen alone.
        if (SlashCommands.Find(trimmed) is { } known)
        {
            return known.Aliases.Prepend(known.Name).Any(alias => Commands.Contains(alias, StringComparer.OrdinalIgnoreCase))
                ? TypedText.Command
                : TypedText.ScreenCommand;
        }

        return TypedText.UnknownCommand;
    }

    /// <summary>The command of a typed text as it was typed, its slash and its name ("/help"), for the words that say it was not sent.</summary>
    public static string CommandWord(string text)
    {
        var trimmed = text.Trim();
        var end = trimmed.IndexOfAny([' ', '\t', '\r', '\n']);
        return end < 0 ? trimmed : trimmed[..end];
    }

    /// <summary>Whether a typed text is Claude Code's sign-in command, which the window answers with its own question to sign in (SM-6.2).</summary>
    public static bool IsSignIn(string text) => SlashCommands.Find(text)?.Name == ClaudeCodeTexts.LoginCommandName;

    /// <summary>
    /// Claude Code's error asks the user to sign in (SM-6.2; an error text of the service's, or a failed turn's end, that
    /// names its sign-in command): the window asks whether to sign in. Raised once for a turn.
    /// </summary>
    public event Action? SignInAsked;

    /// <summary>The turn that runs has raised <see cref="SignInAsked"/>.</summary>
    private bool _signInAsked;

    /// <summary>The first request waited its limit unanswered while the process ran: Claude Code is up without a mode named.</summary>
    private bool _upUnnamed;

    /// <summary>Claude Code is up and takes messages, what the window's Ready waits for: a mode is named, or the first request went unanswered for its limit (SM-4.10), since a Claude Code that does not answer it is ready before its first turn.</summary>
    public bool Up => Mode is not null || _upUnnamed;

    /// <summary>
    /// The first request has waited its limit and no answer came, while the process runs: Claude Code is taken to be
    /// up, so that the window says Ready by its own rule without waiting for a first turn. Nothing when a mode is named.
    /// </summary>
    public void FirstRequestUnanswered()
    {
        if (Mode is not null || _upUnnamed)
        {
            return;
        }

        _upUnnamed = true;
        RaiseChanged();
    }

    /// <summary>
    /// The record of the user's answer to Claude's own questions, as Claude Code's screen prints it in the answered
    /// question's place (<see cref="LineKind.AnswerRecord"/>; <see cref="StreamAsking.AnswerRecord"/> gives the rows):
    /// Claude Code's words about the user, not Claude's reply, so it is no reply line and is not spoken as one.
    /// </summary>
    public void AddAnswerRecord(IReadOnlyList<string> rows)
    {
        if (rows.Count == 0)
        {
            return;
        }

        foreach (var row in rows)
        {
            _lines.Add(Final(LineKind.AnswerRecord, row));
        }

        RaiseChanged();
    }

    /// <summary>
    /// The older conversation of a session taken up again (docs/axChatCloud/stream-mode.md SM-8.2): the stream writes
    /// nothing of it (measured), so the window reads the session's file and hands its entries here before the new
    /// run's first line, and they become these lines: each message the user wrote as its <c>you:</c> line under
    /// <c># Input n from previous session</c>, and before the first reply line after it a blank line,
    /// <c># Output n from previous session Reply from Claude</c> and a blank line, n counted from 1 apart from the
    /// live exchanges, which go on counting from 1; a reply's text as its <c>claude:</c> lines, made plain as a live
    /// reply's (SM-4.5); a tool call as its <c>tool:</c> line with the tool's name alone (the reader never reads a
    /// call's input), turned into <c>tool error:</c> when its result failed; an interrupt and a compaction as a line
    /// of the app's. Passed over: what Claude Code wrote in the user's place (commands, notes, a turn it began
    /// itself), a subagent's entries, thinking, the queue, a question of Claude's own. Every line is final and none
    /// is a reply of this run: the window says nothing of them. Returns how many lines were added.
    /// </summary>
    public int ShowOlder(IReadOnlyList<RecordEntry> entries)
    {
        var before = _lines.Count;
        var calls = new Dictionary<string, Line>(StringComparer.Ordinal);
        var exchanges = 0;
        var outputDue = false;
        foreach (var entry in entries)
        {
            if (entry.Sidechain)
            {
                continue;
            }

            switch (entry.Kind)
            {
                case RecordKind.Prompt when entry.Origin != PromptOrigin.SelfStarted && !string.IsNullOrWhiteSpace(entry.Text):
                    exchanges++;
                    var marker = Final(LineKind.InputMarker, $"# Input {exchanges} {PreviousSession}");
                    marker.HeadingLevel = 1;
                    _lines.Add(marker);
                    var message = entry.Text.Trim().Replace("\r\n", "\n").Split('\n');
                    _lines.Add(Final(LineKind.UserEcho, $"{ClaudeCodeTexts.YouLabel} {message[0].TrimEnd()}"));
                    foreach (var line in message.Skip(1))
                    {
                        _lines.Add(Final(LineKind.Plain, line.TrimEnd()));
                    }

                    outputDue = true;
                    break;

                case RecordKind.ReplyText when !string.IsNullOrWhiteSpace(entry.Text):
                    OutputMarker(exchanges, ref outputDue);
                    Add(LineKind.ClaudeReply, ClaudeCodeTexts.ClaudeLabel, ClaudeCodeMarkdown.Plain(entry.Text.Replace("\r\n", "\n").Split('\n')));
                    break;

                case RecordKind.ToolCall when entry.ToolName is { Length: > 0 } tool && tool != ClaudeCodeStream.QuestionTool:
                    OutputMarker(exchanges, ref outputDue);
                    var call = Final(LineKind.Tool, $"{ClaudeCodeTexts.ToolLabel} {tool}");
                    _lines.Add(call);
                    if (entry.ToolUseId is { Length: > 0 } id)
                    {
                        calls[id] = call;
                    }

                    break;

                case RecordKind.ToolResult when entry.IsError && entry.ToolUseId is { } answered && calls.Remove(answered, out var failed):
                    failed.Kind = LineKind.ToolError;
                    failed.Text = ClaudeCodeTexts.ToolErrorLabel + failed.Text[ClaudeCodeTexts.ToolLabel.Length..];
                    break;

                case RecordKind.Interrupt:
                    _lines.Add(Final(LineKind.System, "System: " + InterruptedWords));
                    break;

                case RecordKind.CompactBoundary:
                    _lines.Add(Final(LineKind.System, "System: " + CompactedWords));
                    break;
            }
        }

        var added = _lines.Count - before;
        if (added > 0)
        {
            Trim();
            RaiseChanged();
        }

        return added;
    }

    /// <summary>The view holds a conversation, older or of this window: a message, a command's echo or a reply. An older conversation is shown only into a view that holds none, so that a restart never shows it twice.</summary>
    public bool HoldsConversation => _lines.Any(line => line.Kind is LineKind.InputMarker or LineKind.UserEcho or LineKind.ClaudeReply);

    /// <summary>The words of a marker of the older conversation.</summary>
    private const string PreviousSession = "from previous session";

    /// <summary>The output marker of an older exchange, before its first reply line, with a blank line on each side.</summary>
    private void OutputMarker(int exchange, ref bool due)
    {
        if (!due)
        {
            return;
        }

        due = false;
        var marker = Final(LineKind.OutputMarker, $"# Output {exchange} {PreviousSession} Reply from Claude");
        marker.HeadingLevel = 1;
        _lines.AddRange([Final(LineKind.UserMessage, string.Empty), marker, Final(LineKind.UserMessage, string.Empty)]);
    }

    /// <summary>Claude began its reply: at a turn's first reply, thinking, tool or error line, and again at the first after a message taken up in the turn (<see cref="MessageTaken"/>).</summary>
    public event Action? ResponseStarted;

    /// <summary>
    /// Messages sent while Claude worked were taken up, with how many: each one's block went into the conversation as
    /// Claude took it up, inside a running turn or at the start of the next (SPEC.md FR-7.7): at its state line
    /// <see cref="MessageState.Started"/> when Claude Code tells the states, else when its line came back. Messages that
    /// waited are taken one line after the other (the fixture two-mid-turn: both lines come back, then both are told
    /// started), so this is raised once for all of them, at the first line of the stream after them that is no message
    /// come back and no state line, before anything of that line. Not raised for a message placed when it was sent.
    /// </summary>
    public event Action<int>? MessageTaken;

    /// <summary>
    /// A message that waited was cancelled before Claude read it (Claude Code told it <see cref="MessageState.Cancelled"/>
    /// before <see cref="MessageState.Started"/>; the fixture cancel-waiting): its block went into the conversation with
    /// the line that says so, and the window says <see cref="CancelledWords"/> (SPEC.md FR-7.7).
    /// </summary>
    public event Action? MessageCancelled;

    /// <summary>What the window says for <see cref="MessageCancelled"/>.</summary>
    public const string CancelledWords = "Message cancelled";

    /// <summary>The line of the app's under the block of a message cancelled before Claude read it.</summary>
    public const string CancelledLine = "Message cancelled, Claude did not read it";

    /// <summary>Said, as a note of Claude Code's, when Claude Code tells that a message will not run in this session (<see cref="MessageState.NotRun"/>), or says it holds none that it told queued (<see cref="HoldsNone"/>; SPEC.md FR-7.7).</summary>
    public const string NotRunWords = "Message not taken";

    /// <summary>The line of the app's under the block of such a message, and of one a run that is over never took up (<see cref="NewRun"/>).</summary>
    public const string NotRunLine = "Message not taken, Claude did not read it";

    /// <summary>Claude Code said something of its own, with its words: a change of mode, the conversation emptied or compacted, an interrupt.</summary>
    public event Action<string>? Announcement;

    /// <summary>A turn began that no message of the window's started: Claude Code goes on by itself, after work in the background ended (SPEC.md FR-7.3b).</summary>
    public event Action? TurnSelfStarted;

    /// <summary>What the window says for <see cref="TurnSelfStarted"/> (SPEC.md FR-7.3b, section 6.4).</summary>
    public const string SelfStartedWords = "Claude goes on by itself";

    /// <summary>What the window says for <see cref="ResponseStarted"/> (SPEC.md FR-7.3a, section 6.4), and in a turn Claude Code began by itself (<see cref="SelfStartedTurn"/>).</summary>
    public const string RespondingWords = "Responding";
    public const string RespondingToBackgroundWords = "Responding to background work";

    /// <summary>
    /// The turn that runs was begun by Claude Code itself (<see cref="TurnSelfStarted"/>), after work in the background
    /// ended, and no message or command of the user's has been taken into it: its response is to that work (SPEC.md
    /// FR-7.3b). False between turns, at a new run, and from the moment a message of the user's is taken into the turn,
    /// whose response is then to that message.
    /// </summary>
    public bool SelfStartedTurn { get; private set; }

    /// <summary>The window's words at the start of a response (<see cref="ResponseStarted"/>): <see cref="RespondingToBackgroundWords"/> in a turn Claude Code began by itself, else <see cref="RespondingWords"/>.</summary>
    public string ResponseWords => SelfStartedTurn ? RespondingToBackgroundWords : RespondingWords;

    /// <summary>The word of a turn's end (SPEC.md FR-7.2, section 6.4), and of the end of a turn Claude Code began by itself (FR-7.3b).</summary>
    public const string DoneWords = "Done";
    public const string DoneWithBackgroundWords = "Done with background work";

    /// <summary>
    /// The window's word for the bell rung last (the event Bell):<see cref="DoneWithBackgroundWords"/>
    /// when it rang at the end of a turn Claude Code began by itself and nothing of the user's was taken into
    /// (<see cref="SelfStartedTurn"/> as the turn ended), else <see cref="DoneWords"/>. Set before each bell, so that
    /// the window reads it as the bell rings and keeps it until its Done is said.
    /// </summary>
    public string BellWords { get; private set; } = DoneWords;

    /// <summary>The status bar's state while Claude works (SPEC.md FR-10.2), and while it works in a turn Claude Code began by itself (FR-7.3b).</summary>
    public const string WorkingWords = "working";
    public const string WorkingOnBackgroundWords = "working on background work";

    /// <summary>The status bar's state while Claude works: <see cref="WorkingOnBackgroundWords"/> while <see cref="SelfStartedTurn"/> holds, else <see cref="WorkingWords"/>.</summary>
    public string WorkStateWords => SelfStartedTurn ? WorkingOnBackgroundWords : WorkingWords;

    /// <summary>Said while Claude Code shortens the conversation, and where it cut it.</summary>
    public const string CompactingWords = "Compacting the conversation";
    public const string CompactedWords = "Conversation compacted";

    /// <summary>Said, and written as a line of the app's, when a turn ends by the user's interrupt.</summary>
    public const string InterruptedWords = "Interrupted";

    /// <summary>Said by the window at the interrupt key while a turn runs, before the turn's end brings <see cref="InterruptedWords"/>: the key is heard to have done something.</summary>
    public const string InterruptingWords = "Interrupting";

    /// <summary>
    /// Said, and written as a line of the app's with the hook's reason after it, when a hook of Claude Code's settings
    /// blocked the user's message, so that Claude never read it (<see cref="ClaudeCodeStream.BlockedReason"/>; SPEC.md
    /// FR-7.7). No Done follows, as after an interrupt.
    /// </summary>
    public const string BlockedWords = "Message blocked by a hook";

    /// <summary>Said, and written as a line of the app's, when Claude Code empties its conversation (/clear).</summary>
    public const string ClearedWords = "Conversation cleared";
    private const string ClearedLine = "Conversation cleared by /clear; the previous one stays on disk, and /resume brings it back";

    /// <summary>One line of the stream, read down by <see cref="ClaudeCodeStream.Read"/>.</summary>
    public void Take(StreamLine line)
    {
        if (line.Parts.Count > 0 && line.Parts.All(part => part.Kind == StreamKind.Lifecycle))
        {
            // A message's state told by its id (stream-mode.md SM-5.10). Such a line is never where the messages
            // taken are said: two messages taken together are told started on two lines, one after the other (the
            // fixture two-mid-turn), and the next line that is no state says them once.
            var told = false;
            foreach (var part in line.Parts)
            {
                told |= TakeState(part);
            }

            if (line.Parts.Any(part => part.Idle))
            {
                // Claude Code says the session is idle: it holds no message (SM-5.10).
                told |= HoldsNoneBetweenEnds([]);
            }

            if (told)
            {
                Trim();
                RaiseChanged();
            }

            return;
        }

        var changed = false;
        if (_takenUnsaid > 0 && !line.Parts.Any(part => part.Kind == StreamKind.Message))
        {
            // The messages taken up one after the other are said once, before anything of this line (FR-7.7): the
            // first line after them that is no message come back and no state line.
            var taken = _takenUnsaid;
            _takenUnsaid = 0;
            MessageTaken?.Invoke(taken);
        }

        if (line.Tasks is { } tasks)
        {
            changed |= TakeTasks(tasks);
        }

        foreach (var part in line.Parts)
        {
            switch (part.Kind)
            {
                case StreamKind.Started:
                    Session = line.Session;
                    Version = Version.Length > 0 ? Version : line.Version;
                    ModelInUse = line.Model.Length > 0 ? line.Model : ModelInUse;
                    Commands = line.Commands.Count > 0 ? line.Commands : Commands;
                    _states |= line.MessageStates;
                    changed |= SetMode(line.Mode, announce: false);
                    if (!_turn)
                    {
                        _turn = true;
                        _turnsBegun++;
                        _taken = false;
                        _responded = false;
                        // A turn that begins with a command awaited and no message is that command's own.
                        _commandTurn = _commands > 0 && _sent.Count == 0;
                        // No message of the window's waits to be taken and no command runs: Claude Code began this turn.
                        if (_sent.Count == 0 && _commands == 0)
                        {
                            SelfStartedTurn = true;
                            TurnSelfStarted?.Invoke();
                        }
                    }

                    changed |= !Working;
                    Working = true;
                    break;

                case StreamKind.Message:
                    changed |= _states ? TakeMessageById(part.Text, line.MessageId) : TakeMessage(part.Text);
                    break;

                case StreamKind.Command:
                    changed |= TakeCommand(part.Text);
                    break;

                case StreamKind.CommandOutput when !line.FromWorker && _commands > 0 && part.Text.Length > 0:
                    // What a slash command printed, come back as a line of its own (/compact's "Compacted", the
                    // fixture compact): plain rows under the command's echo, as the screen shows them and as a
                    // command's print that comes as a text is shown.
                    foreach (var printed in part.Text.Replace("\r\n", "\n").Split('\n'))
                    {
                        _lines.Add(Final(LineKind.Plain, printed.TrimEnd()));
                    }

                    changed = true;
                    break;

                case StreamKind.Text when !line.FromWorker:
                    changed = true;
                    TakeText(part);
                    break;

                case StreamKind.Thinking when !line.FromWorker:
                    Respond();
                    if (part.Text.Trim().Length > 0)
                    {
                        // A thinking block with text is shown under its label, made plain as a reply is; most blocks
                        // have no text and add no line.
                        Arrived(Add(LineKind.Thinking, ClaudeCodeTexts.ThinkingLabel, ClaudeCodeMarkdown.Plain(part.Text.Trim().Replace("\r\n", "\n").Split('\n'))));
                        changed = true;
                    }

                    break;

                case StreamKind.ToolCall when !line.FromWorker:
                    if (part.Tool == ClaudeCodeStream.QuestionTool)
                    {
                        _questions.Add(part.Call);
                        break;
                    }

                    Respond();
                    var call = Final(LineKind.Tool, $"{ClaudeCodeTexts.ToolLabel} {part.Tool}{About(part.About)}");
                    _lines.Add(call);
                    if (part.Call.Length > 0)
                    {
                        _calls[part.Call] = call;
                    }

                    changed = true;
                    break;

                case StreamKind.ToolResult when !line.FromWorker:
                    changed |= TakeResult(part);
                    break;

                case StreamKind.Note:
                    changed |= TakeNote(part.Text, line);
                    break;

                case StreamKind.Control:
                    // The answer to the request a host sends first names the mode in force and the version, before
                    // any message: the first mode known is no change, and is not said.
                    Version = Version.Length > 0 ? Version : line.Version;
                    Models = line.Models.Count > 0 ? line.Models : Models;
                    Commands = line.Commands.Count > 0 ? line.Commands : Commands;
                    changed |= SetMode(line.Mode, announce: false);
                    if (!part.Error && line.StillQueuedListed)
                    {
                        // The answer to the window's interrupt lists the messages Claude Code still holds (SM-5.10).
                        changed |= HoldsNoneBetweenEnds(line.StillQueued);
                    }

                    break;

                case StreamKind.Ended:
                    changed = true;
                    if (line.Failed)
                    {
                        // A failed turn's end holds the error's words again: an error that came as no text of its own
                        // still asks for the sign-in.
                        AskSignInWhenNamed(part.Text);
                    }

                    TakeEnd(line, part.Text);
                    break;
            }
        }

        if (changed)
        {
            Trim();
            RaiseChanged();
        }
    }

    /// <summary>
    /// Records that the user sent a message (SPEC.md FR-4.1, FR-4.7): while Claude is idle
    /// its exchange block goes into the conversation at once; while Claude works it is held and goes in when the
    /// message's line comes back, which is when Claude takes it up, so that the message and its reply arrive
    /// together. A slash command gets no block: its line is the echo Claude Code's screen prints, <c>you: /model</c>.
    /// False when no block applies (empty text, a slash command, an answer to a waiting question).
    /// <paramref name="id"/> is the id the window writes the message with (<see cref="ClaudeCodeStream.NewMessageId"/>),
    /// by which Claude Code tells its state (stream-mode.md SM-5.10). A command's id is kept as the window's too, and
    /// nothing waits on its states: a command is awaited until its own end line (its states come, the recordings
    /// compact, clear, model, choices, custom-command).
    /// </summary>
    public bool Send(string text, string id = "")
    {
        var trimmed = text.Trim();
        if (trimmed.Length == 0)
        {
            return false;
        }

        // A command the run takes gets its echo; a name it does not take goes to Claude as a message (measured
        // 2026-11-26), so it gets a message's block (SM-5.8).
        if (TypedTextOf(trimmed) is TypedText.Command or TypedText.ScreenCommand)
        {
            Written(id);
            _commands++;
            _lines.Add(Final(LineKind.UserEcho, $"{ClaudeCodeTexts.YouLabel} {trimmed}"));
            Working = true;
            RaiseChanged();
            return false;
        }

        if (PromptPending)
        {
            return false;
        }

        Written(id);
        var sent = new Sent(trimmed, ExchangeBlock(trimmed), _turnsBegun, id);
        _sent.Add(sent);
        if (!Working)
        {
            Place(sent);
        }

        Working = true;
        Count();
        RaiseChanged();
        return true;
    }

    /// <summary>
    /// The exchange block of a sent message (SPEC.md FR-4.1): the input marker, the message's lines, a blank line, the
    /// output marker and a blank line, with the next number and, when asked for, the time. Both markers are level 1
    /// headings, so that the heading keys stop at every exchange; Claude's own headings are level 2 and deeper.
    /// </summary>
    private List<Line> ExchangeBlock(string message)
    {
        ExchangeCount++;
        var stamp = TimeStamps ? $" ({Clock():HH:mm})" : string.Empty;
        var block = new List<Line> { NewLine(LineKind.InputMarker, $"# Input {ExchangeCount}{stamp}", 1) };
        foreach (var messageLine in message.Replace("\r\n", "\n").Split('\n'))
        {
            block.Add(NewLine(LineKind.UserMessage, messageLine.TrimEnd()));
        }

        block.Add(NewLine(LineKind.UserMessage, string.Empty));
        block.Add(NewLine(LineKind.OutputMarker, $"# Output {ExchangeCount} Reply from Claude{stamp}", 1));
        block.Add(NewLine(LineKind.UserMessage, string.Empty));
        return block;
    }

    /// <summary>Claude waits for the user's own words, after Other was chosen on one of its questions (<see cref="AskWords"/>).</summary>
    public bool AwaitsText => TextPrompt is not null;

    /// <summary>
    /// The number of what waits now: the next number with every <see cref="Ask"/> and <see cref="AskWords"/>, so that
    /// a request, each step of it and each list of the window's own has its own, also when two read the same (two calls
    /// of one tool about one file). The window shows a control for a number and takes its answer only while that
    /// number still waits (<see cref="StillAsks"/>): the next request is here at once, while the control of the one
    /// before it stays in the window for a moment.
    /// </summary>
    public int Asked => _asked;

    private int _asked;

    /// <summary>Whether what was asked under this number still waits: nothing else was asked since, and it was not answered or taken back.</summary>
    public bool StillAsks(int asked) => PromptPending && asked == _asked;

    /// <summary>Claude Code asked a question: Claude waits on it until <see cref="Answered"/>.</summary>
    public void Ask(Question question)
    {
        _asked++;
        PendingQuestion = question;
        TextPrompt = null;
        PromptPending = true;
        RaiseChanged();
    }

    /// <summary>
    /// The user chose Other on a question of Claude's: Claude waits for their own words, asked for with the row
    /// Claude Code's screen shows for them (<paramref name="prompt"/>), until the next <see cref="Ask"/> or
    /// <see cref="Answered"/>.
    /// </summary>
    public void AskWords(string prompt)
    {
        _asked++;
        PendingQuestion = null;
        TextPrompt = prompt;
        PromptPending = true;
        RaiseChanged();
    }

    /// <summary>The question was answered, or taken back: nothing waits.</summary>
    public void Answered()
    {
        if (!PromptPending)
        {
            return;
        }

        PendingQuestion = null;
        TextPrompt = null;
        PromptPending = false;
        RaiseChanged();
    }

    /// <summary>A line of the app's own, at the end of the conversation.</summary>
    public override void AddSystemLine(string text)
    {
        _lines.Add(Final(LineKind.System, "System: " + text));
        RaiseChanged();
    }

    /// <summary>Records the question Claude waits on as the line <c>Question: title</c>, once, found again with q (SPEC.md D33).</summary>
    public void MarkQuestion()
    {
        if (PendingQuestion is not { } question)
        {
            return;
        }

        var text = "Question: " + question.Title;
        for (var i = _lines.Count - 1; i >= 0; i--)
        {
            if (_lines[i].Kind == LineKind.Bookmark)
            {
                continue;
            }

            if (_lines[i].Kind == LineKind.Question && _lines[i].Text == text)
            {
                return;
            }

            break;
        }

        _lines.Add(Final(LineKind.Question, text));
        RaiseChanged();
    }

    /// <summary>Empties the conversation for a new session: every line goes, the messages held with them, and the blocks and bookmarks count from 1 again.</summary>
    public void Clear()
    {
        _lines.Clear();
        _sent.Clear();
        ExchangeCount = 0;
        ResetBookmarks();
        ForgetRun();
    }

    /// <summary>
    /// The run of Claude Code is over, and the conversation stays: Claude Code ended by itself, or the window stopped it
    /// to start it again. A message the run never took up goes into the conversation here, at the end of that run,
    /// with <see cref="NotRunLine"/> under its block, so that what was sent is on record with no reply after it and
    /// the line says why; one whose line came back by its id gets its block alone, since Claude Code had it. What was
    /// known of the run is forgotten (no wait, no ids, no mode carry into the next run).
    /// </summary>
    public void NewRun()
    {
        foreach (var sent in _sent.Where(sent => !sent.Placed))
        {
            Place(sent);
            if (!sent.CameBack)
            {
                _lines.Add(Final(LineKind.System, "System: " + NotRunLine));
            }
        }

        _sent.Clear();
        ForgetRun();
    }

    /// <summary>No frames: nothing to complete but to say that the lines may have changed.</summary>
    protected override void CompleteFrame() => RaiseChanged();

    private void ForgetRun()
    {
        _calls.Clear();
        _questions.Clear();
        _givenUp = [];
        _notTaken.Clear();
        _endInterrupted = false;
        _states = false;
        _written.Clear();
        _turnsBegun = 0;
        _takenUnsaid = 0;
        _turn = false;
        SelfStartedTurn = false;
        BellWords = DoneWords;
        _taken = false;
        _responded = false;
        _commandTurn = false;
        _ownWords = false;
        _commands = 0;
        Working = false;
        QueuedMessages = 0;
        Mode = null;
        ModeName = string.Empty;
        _modesSeen.Clear();
        PendingQuestion = null;
        TextPrompt = null;
        PromptPending = false;
        Background = null;
        BackgroundAgents = [];
        BackgroundShells = [];
        Session = string.Empty;
        ModelInUse = string.Empty;
        Models = [];
        Commands = [];
        _signInAsked = false;
        _upUnnamed = false;
    }

    /// <summary>
    /// A message came back, when Claude Code tells the states (<see cref="_states"/>): it is the user's only when its id
    /// is one the window wrote, and then it changes nothing but that the turn's texts are replies from here on and that
    /// an awaited message with that id is marked as come back (<see cref="Sent.CameBack"/>; its block went in, or goes
    /// in, at its <see cref="MessageState.Started"/>, and it is awaited until its end). A message
    /// with an id the window never wrote (another host's, or a prompt Claude Code was given by something else) is on
    /// record all the same, with its block, as a message this model was never told of is without the states. Claude
    /// Code's notice of a task is a note already (<see cref="ClaudeCodeStream.TaskNoticeText"/>), never here.
    /// </summary>
    private bool TakeMessageById(string text, string id)
    {
        _taken = true;
        if (id.Length > 0 && _written.Contains(id))
        {
            if (_sent.FirstOrDefault(candidate => candidate.Id == id) is { } sent)
            {
                sent.CameBack = true;
            }

            return false;
        }

        var trimmed = text.Trim();
        return PlaceTaken(new Sent(trimmed, ExchangeBlock(trimmed), _turnsBegun, id));
    }

    /// <summary>
    /// A message's state, as Claude Code tells it by the id the window wrote it with (stream-mode.md SM-5.10). Queued:
    /// Claude Code holds it, nothing said (the window said "Sent" or "Queued" when it wrote it). Started: Claude takes
    /// it up, and its block goes in now unless it went in when it was sent; one ended as not taken is awaited again
    /// (<see cref="TakenAfterAll"/>). Completed: no longer awaited. Cancelled: no longer awaited, and
    /// one that was never started was never read by Claude: its block goes in with the line that says so, and
    /// <see cref="MessageCancelled"/> is raised (the fixture cancel-waiting). A state of a message the window does not
    /// await (a command's, one an end line named answered, another host's) changes nothing; so does a word not known
    /// here: the message stays awaited. NotRun (Claude Code's words discarded and refused, never recorded): no longer
    /// awaited, and one never started gets <see cref="NotRunLine"/> under its block and <see cref="NotRunWords"/> said.
    /// </summary>
    private bool TakeState(StreamPart part)
    {
        _states = true;
        var sent = part.MessageId.Length == 0 ? null : _sent.FirstOrDefault(candidate => candidate.Id == part.MessageId);
        if (sent is null)
        {
            return part.State == MessageState.Started && TakenAfterAll(part.MessageId);
        }

        switch (part.State)
        {
            case MessageState.Queued:
                sent.ToldQueued = true;
                return false;

            case MessageState.Started:
                sent.Started = true;
                var placed = PlaceTaken(sent);
                Count();
                return placed;

            case MessageState.Completed:
                NoLongerAwaited(sent);
                return true;

            case MessageState.Cancelled:
                NoLongerAwaited(sent);
                if (!sent.Started)
                {
                    _lines.Add(Final(LineKind.System, "System: " + CancelledLine));
                    MessageCancelled?.Invoke();
                }

                return true;

            case MessageState.NotRun:
                // Claude Code will not run it in this session: the wait ends, and one never started says so in a
                // line and in words, as a note of Claude Code's.
                NoLongerAwaited(sent);
                if (!sent.Started)
                {
                    _lines.Add(Final(LineKind.System, "System: " + NotRunLine));
                    Announcement?.Invoke(NotRunWords);
                }

                return true;

            default:
                return false;
        }
    }

    /// <summary>
    /// Claude Code holds none of the messages it told queued and never told started, but those it names
    /// (<paramref name="stillHeld"/>, by id): the end line of a model's turn whose count of queued turns is the number 0
    /// (<see cref="TakeEnd"/>), a state line that says the session is idle, or the answer to the window's interrupt
    /// with its list of the messages still queued (SM-5.10). Each such message is no longer awaited: its block goes in
    /// with <see cref="NotRunLine"/> under it. Only with the states, and only messages told queued whose line has not
    /// come back, so that one whose line Claude Code had not read when it wrote the line, or one it has taken into the
    /// running turn, is left alone. Every recording agrees (<c>StreamModelTests</c>): at each end line the count is the
    /// number of such messages. No timer: without a line of Claude Code's that says so, a message stays awaited. The
    /// caller says <see cref="NotRunWords"/> once, after the bell when one rings. True when a message was ended.
    /// </summary>
    private bool HoldsNone(IReadOnlyList<string> stillHeld)
    {
        if (!_states)
        {
            return false;
        }

        var ended = _sent.Where(sent => sent.ToldQueued && !sent.CameBack && !sent.Started && !stillHeld.Contains(sent.Id)).ToList();
        foreach (var sent in ended)
        {
            NoLongerAwaited(sent);
            sent.NotTakenLine = Final(LineKind.System, "System: " + NotRunLine);
            _lines.Add(sent.NotTakenLine);
            _notTaken.Add(sent);
        }

        return ended.Count > 0;
    }

    /// <summary>
    /// <see cref="HoldsNone"/> where no end line follows to ring the bell (a state line that says the session is idle,
    /// the answer to the window's interrupt): when Claude no longer works after it, the bell rings, as at an end that
    /// leaves none awaited, unless the last end was that of an interrupted turn, which rings none; then
    /// <see cref="NotRunWords"/> is said as a note of Claude Code's, as at an end.
    /// </summary>
    private bool HoldsNoneBetweenEnds(IReadOnlyList<string> stillHeld)
    {
        if (!HoldsNone(stillHeld))
        {
            return false;
        }

        if (!Working && !_endInterrupted)
        {
            // The end of the wait of a message of the user's: no turn Claude Code began by itself.
            BellWords = DoneWords;
            RaiseBell();
        }

        Announcement?.Invoke(NotRunWords);
        return true;
    }

    /// <summary>
    /// A message ended as not taken (<see cref="HoldsNone"/>) that Claude Code tells started after all: awaited again as
    /// any message told started, so that its turn's end ends its wait, its reply is a reply and the taking is said; its
    /// block stands already and is not placed twice, and its <see cref="NotRunLine"/> is taken out of the conversation,
    /// so that it reads as any started message. False for any other id.
    /// </summary>
    private bool TakenAfterAll(string id)
    {
        if (id.Length == 0 || _notTaken.FirstOrDefault(candidate => candidate.Id == id) is not { } late)
        {
            return false;
        }

        _notTaken.Remove(late);
        if (late.NotTakenLine is { } notTakenLine)
        {
            // Gone already when the conversation's cap let it go: nothing to take out then.
            _lines.Remove(notTakenLine);
            late.NotTakenLine = null;
        }

        late.Started = true;
        _sent.Add(late);
        _responded = false;
        SelfStartedTurn = false;
        _takenUnsaid++;
        Working = true;
        Count();
        return true;
    }

    /// <summary>A message of the window's is no longer awaited (with the states): on record, its block in when it was not, and Claude works on only while a turn runs, a message is awaited or a command's end is due.</summary>
    private void NoLongerAwaited(Sent sent)
    {
        _sent.Remove(sent);
        Place(sent);
        Working = _turn || _sent.Count > 0 || _commands > 0;
        Count();
    }

    /// <summary>
    /// A message that waited is taken up: its block goes in now, inside the running turn or at the start of the next,
    /// and the response to it has not started, so its first reply, thinking or tool line raises
    /// <see cref="ResponseStarted"/> again (SPEC.md FR-7.7). It is said with the others taken up with it, at the first
    /// line that is no message come back and no state line (<see cref="Take"/>). False, and nothing raised, for a block
    /// that went in when it was sent.
    /// </summary>
    private bool PlaceTaken(Sent sent)
    {
        if (sent.Placed)
        {
            return false;
        }

        Place(sent);
        _responded = false;
        // A turn Claude Code began by itself is the user's too from here: the response now starting is to the message.
        SelfStartedTurn = false;
        _takenUnsaid++;
        return true;
    }

    /// <summary>
    /// A message came back, when Claude Code does not tell the states: its block goes in now unless it went in when it
    /// was sent, and it is no longer awaited.
    /// It is found by its text; when Claude Code gives it back with another text than the window wrote (not seen in a
    /// recording, and not promised either way), it is the oldest message still awaited, since messages come back in
    /// the order they were written. Otherwise such a message would stand twice in the conversation and stay
    /// awaited, and Claude working, for good.
    /// </summary>
    private bool TakeMessage(string text)
    {
        _taken = true;
        var trimmed = text.Trim();
        var sent = _sent.FirstOrDefault(candidate => candidate.Text == trimmed);
        if (sent is null && _givenUp.FirstOrDefault(candidate => candidate.Text == trimmed) is { } late)
        {
            // A message no longer awaited after its turn's end came back after all: its block stands already.
            _givenUp.Remove(late);
            return false;
        }

        sent ??= _sent.FirstOrDefault();
        if (sent is null)
        {
            // A message this model was never told of: on record all the same, with its block.
            sent = new Sent(trimmed, ExchangeBlock(trimmed), _turnsBegun, string.Empty);
        }
        else
        {
            _sent.Remove(sent);
        }

        var placed = PlaceTaken(sent);
        Count();
        return placed;
    }

    /// <summary>
    /// A slash command that runs the model was taken up (a skill, a custom command; the fixture custom-command): its
    /// own line comes back as Claude Code's tags, which are never shown. From here the turn's texts are Claude's
    /// replies, labelled, spoken and found as any reply, and no command's print. The window's own command has its
    /// echo since it was sent, as the screen shows one (<c>you: /name</c>); a command the window never sent gets the
    /// same echo here.
    /// </summary>
    private bool TakeCommand(string command)
    {
        _taken = true;
        if (_commands > 0)
        {
            // The turn that runs is this command's, whatever was awaited when it began: a message written after the
            // command and before its start line would otherwise leave the turn's end no command's (the start line
            // saw a message waiting), and the command awaited, and Claude working, for good. It is the user's turn too.
            _commandTurn = true;
            SelfStartedTurn = false;
            return false;
        }

        _lines.Add(Final(LineKind.UserEcho, $"{ClaudeCodeTexts.YouLabel} {command}"));
        return true;
    }

    /// <summary>A text of the assistant's: the service's error, a slash command's print, or a reply of Claude's, by what the turn is.</summary>
    private void TakeText(StreamPart part)
    {
        var lines = part.Text.Replace("\r\n", "\n").Split('\n');
        if (part.Error)
        {
            // An error is the turn's answer: the response has started with it.
            Respond();
            Arrived(Add(LineKind.Error, ClaudeCodeTexts.ErrorLabel, lines));
            AskSignInWhenNamed(part.Text);
            return;
        }

        if (_commands > 0 && !_taken)
        {
            // What a slash command prints, as the screen shows it, under the command's echo: the first row a command's
            // output, spoken as a reply's head is, the rest plain; its end then says Done (TakeEnd).
            for (var i = 0; i < lines.Length; i++)
            {
                _lines.Add(Final(i == 0 ? LineKind.CommandOutput : LineKind.Plain, lines[i].TrimEnd()));
            }

            return;
        }

        Respond();
        // Made to read as the screen shows a reply (SM-4.5): the stream gives the Markdown it was written in.
        Arrived(Add(LineKind.ClaudeReply, ClaudeCodeTexts.ClaudeLabel, ClaudeCodeMarkdown.Plain(lines)));
    }

    /// <summary>
    /// The lines of a labelled text: the label and the first line on one row, as Claude Code's screen prints them,
    /// the rest plain under it. A line written as a Markdown heading is one, a level under the exchange markers'
    /// (<c>#</c> is level 2), and keeps its marker, which the view hides when its option says so; on the labelled
    /// row the marker goes, since the label stands in front of it. Returns the labelled row; null when there were no
    /// lines (a text that was a code fence alone, made plain), and then nothing was added.
    /// </summary>
    private Line? Add(LineKind kind, string label, string[] lines)
    {
        Line? labelled = null;
        for (var i = 0; i < lines.Length; i++)
        {
            var text = lines[i].TrimEnd();
            var level = HeadingLevel(text);
            if (i == 0)
            {
                var first = level > 0 ? text.TrimStart('#').TrimStart(' ') : text;
                labelled = Final(kind, first.Length > 0 ? $"{label} {first}" : label);
                labelled.HeadingLevel = level;
                _lines.Add(labelled);
            }
            else
            {
                var plain = Final(LineKind.Plain, text);
                plain.HeadingLevel = level;
                _lines.Add(plain);
            }
        }

        return labelled;
    }

    /// <summary>
    /// A piece of Claude's reply entered the conversation live, as it arrived (SPEC.md FR-7.3c): raised once for each
    /// labelled row of this run that is a piece by the C key's own rule (<see cref="ReplyPiece.IsPiece"/>), as the row
    /// is put in, before the change is told. Never for a thinking block, a tool call, an error, a command's print, a
    /// question, a note of Claude Code's or a line of the user's, nor for a conversation read back in
    /// (<see cref="ShowOlder"/>).
    /// </summary>
    public event Action? ReplyArrived;

    /// <summary>A labelled row put into the conversation live: <see cref="ReplyArrived"/> when the row is a piece of Claude's reply; nothing for none.</summary>
    private void Arrived(Line? labelled)
    {
        if (labelled is not null && ReplyPiece.IsPiece(labelled))
        {
            ReplyArrived?.Invoke();
        }
    }

    /// <summary>The level of a line written as a Markdown heading, one to six marks and a space: one deeper than its marks, so that the exchange markers stay the only level 1; 0 for any other line.</summary>
    private static int HeadingLevel(string text)
    {
        var marks = 0;
        while (marks < text.Length && text[marks] == '#')
        {
            marks++;
        }

        return marks is >= 1 and <= 6 && marks < text.Length && text[marks] == ' ' ? Math.Min(marks + 1, 6) : 0;
    }

    /// <summary>
    /// A tool's result. A failure turns its call's line into an error's, as Claude Code's screen redraws it, with the
    /// first line of what came back under it. A call that went well gets what it printed under its line, as the
    /// screen's preview rows (SM-4.11, <see cref="ToolOutput"/>): the first lines and how many more, plain lines that
    /// are never spoken, since a reply ends at a tool's line. The whole output is not kept: the lines shown and the
    /// count of the rest are all the conversation has of it. A result whose call's line the conversation's cap has
    /// let go changes nothing.
    /// </summary>
    private bool TakeResult(StreamPart part)
    {
        if (_questions.Remove(part.Call) || !_calls.Remove(part.Call, out var call))
        {
            return false;
        }

        var at = _lines.LastIndexOf(call);
        if (at < 0)
        {
            // The call's line is gone with the oldest lines: its rows have no place, and never the top of the conversation.
            return false;
        }

        if (!part.Error)
        {
            // Under the call, ahead of a later call's line that came before this result (calls made together).
            var rows = new ToolOutput(part.Output).Shown.Select(text => Final(LineKind.Plain, text)).ToList();
            _lines.InsertRange(at + 1, rows);
            return rows.Count > 0;
        }

        call.Kind = LineKind.ToolError;
        call.Text = ClaudeCodeTexts.ToolErrorLabel + call.Text[ClaudeCodeTexts.ToolLabel.Length..];
        if (part.Text.Length > 0)
        {
            _lines.Insert(at + 1, Final(LineKind.Plain, part.Text));
        }

        return true;
    }

    /// <summary>Something Claude Code says about itself: the permission mode, a compaction, the conversation emptied.</summary>
    private bool TakeNote(string note, StreamLine line)
    {
        switch (note)
        {
            case ClaudeCodeStream.StatusNote:
                if (line.Status == ClaudeCodeStream.CompactingStatus)
                {
                    Announcement?.Invoke(CompactingWords);
                }

                return SetMode(line.Mode, announce: true);

            case ClaudeCodeStream.CompactedNote:
                _lines.Add(Final(LineKind.System, "System: " + CompactedWords));
                Announcement?.Invoke(CompactedWords);
                _ownWords = true;
                return true;

            case ClaudeCodeStream.ClearedNote:
                // Claude Code emptied its conversation (/clear) and goes on: the window's is emptied with it, and says so.
                _lines.Clear();
                _sent.Clear();
                _calls.Clear();
                _questions.Clear();
                ExchangeCount = 0;
                ResetBookmarks();
                QueuedMessages = 0;
                _lines.Add(Final(LineKind.System, "System: " + ClearedLine));
                Announcement?.Invoke(ClearedWords);
                _ownWords = true;
                return true;

            default:
                return false;
        }
    }

    /// <summary>An error's words that ask for the sign-in raise <see cref="SignInAsked"/>, once for a turn.</summary>
    private void AskSignInWhenNamed(string error)
    {
        if (_signInAsked || !ClaudeCodeStream.AsksToSignIn(error))
        {
            return;
        }

        _signInAsked = true;
        SignInAsked?.Invoke();
    }

    /// <summary>The end line of a turn, or of a slash command that Claude Code ran by itself, with the end's own text (<paramref name="ended"/>).</summary>
    private void TakeEnd(StreamLine line, string ended)
    {
        _signInAsked = false;
        var command = _commands > 0 && (line.Turns == 0 || _commandTurn);
        if (command)
        {
            _commands--;
        }

        var ownWords = _ownWords;
        // The Done of this end says background when the turn was Claude Code's own to the end (FR-7.3b).
        BellWords = SelfStartedTurn ? DoneWithBackgroundWords : DoneWords;
        _turn = false;
        SelfStartedTurn = false;
        _taken = false;
        _responded = false;
        _commandTurn = false;
        _ownWords = false;
        _calls.Clear();
        _questions.Clear();
        if (_states)
        {
            // The messages Claude took up (told started), and those the end names answered (user_message_uuids), are
            // no longer awaited: this turn was theirs, and the turn's first message is told completed only after the
            // end. One not yet taken up waits for its own states: a message written while a reply was being written,
            // or that waited through an interrupt, is told started after this end, and its turn follows (the
            // fixtures while-writing, interrupt-waiting).
            foreach (var answered in _sent.Where(sent => sent.Started || line.Answered.Contains(sent.Id)).ToList())
            {
                _sent.Remove(answered);
                Place(answered);
            }
        }
        else
        {
            // Without the states: a message placed when it was sent, and sent before this turn began, is no longer
            // awaited: it started the turn, which is over, and its block stands (not seen in a recording: a message
            // that never came back would leave Claude working for good). A message that was queued stays awaited: it
            // comes back after an end, as after an interrupt (the fixture interrupt-waiting-plain).
            _givenUp = _sent.Where(sent => sent.Placed && sent.TurnsBefore < _turnsBegun).ToList();
            _sent.RemoveAll(_givenUp.Contains);
        }

        var bellDue = false;
        var blocked = false;
        _endInterrupted = ClaudeCodeStream.Interrupted(line);
        if (_endInterrupted)
        {
            // The user's interrupt ended the turn: said in a word, and on record where the turn broke off, since no
            // Done follows and the stream writes no line of its own for it.
            _lines.Add(Final(LineKind.System, "System: " + InterruptedWords));
            Announcement?.Invoke(InterruptedWords);
        }
        else if (line.Turns == 0 && ClaudeCodeStream.BlockedReason(ended) is { } reason)
        {
            // A hook blocked the message: Claude Code ends it well, with no turn and nothing else (the fixture
            // prompt-blocked). Said in a word and on record under the message with the hook's reason; no Done, since
            // Claude answered nothing.
            blocked = true;
            _lines.Add(Final(LineKind.System, "System: " + BlockedWords + (reason.Length > 0 ? ": " + reason : string.Empty)));
            Announcement?.Invoke(BlockedWords);
        }
        else
        {
            // A turn of the model's ended: the window's rule for a bell says Done (SM-4.6). Also after a turn that
            // failed, whose error line stands in the conversation: a turn that said nothing at its end would leave
            // the user without a word. So does a command Claude Code ran without a turn, with what it
            // printed or alone (FR-16.7), but for one that said words of its own (/clear, /compact).
            bellDue = !(command && line.Turns == 0 && ownWords);
        }

        // The end of a model's turn, ended well or interrupted, whose count of queued turns is the number 0, with the
        // states: Claude Code holds no message, and one it told queued and never started will not be taken (a missing
        // or null count says nothing). Only these ends are read: the recordings show a message waiting through them
        // alone, counted (the fixtures while-writing and interrupt-waiting); a command's end, a failed end and a
        // blocked end end nothing by their count. Its block and line go in after this end's own line, and its words
        // after the bell.
        var turnEnd = !command && !blocked && (_endInterrupted || !line.Failed);
        var notTaken = _states && turnEnd && line.QueuedCounted && line.Queued == 0 && HoldsNone([]);

        // Another turn follows while a message of the window's is still awaited, or a command's end is still due.
        Working = _sent.Count > 0 || _commands > 0;
        Count();
        if (bellDue && !(_states && _sent.Count > 0))
        {
            // With the states no Done while a message of the user's is still awaited after this end: Claude goes on
            // with it, and the end that leaves none awaited rings (SPEC.md FR-7.2; otherwise Done would be heard while
            // Claude went on with a message that waited). Without them every such end rings.
            RaiseBell();
        }

        if (notTaken)
        {
            Announcement?.Invoke(NotRunWords);
        }
    }

    /// <summary>Everything that runs in the background, whole: each kind counted in words ("1 shell, 2 agents"), the agents with their types, and the shells' descriptions.</summary>
    private bool TakeTasks(IReadOnlyList<StreamTask> tasks)
    {
        var shells = tasks.Where(task => task.Kind == StreamTask.Shell).Select(task => task.Description).ToList();
        var agents = tasks.Where(task => task.Kind == StreamTask.AgentKind).Select(task => new BackgroundAgent(task.Agent, task.Description)).ToList();
        var others = tasks.Count - shells.Count - agents.Count;
        var parts = new List<string>();
        Counted(parts, shells.Count, ClaudeCodeTexts.CountedShell);
        Counted(parts, agents.Count, ClaudeCodeTexts.CountedAgent);
        Counted(parts, others, "task");
        var words = parts.Count == 0 ? null : string.Join(", ", parts);
        var same = words == Background && agents.SequenceEqual(BackgroundAgents) && shells.SequenceEqual(BackgroundShells);
        if (!same)
        {
            Background = words;
            BackgroundAgents = agents;
            BackgroundShells = shells;
        }

        return !same;
    }

    private static void Counted(List<string> parts, int count, string word)
    {
        if (count > 0)
        {
            parts.Add($"{count} {word}{(count == 1 ? string.Empty : "s")}");
        }
    }

    /// <summary>The permission mode a line names, in Claude Code's words for it (<see cref="ClaudeCodeStream.ModeWords"/>); a change after the first is said.</summary>
    private bool SetMode(string mode, bool announce)
    {
        if (ClaudeCodeStream.ModeWords(mode) is not { } words || words == Mode)
        {
            return false;
        }

        var first = Mode is null;
        Mode = words;
        ModeName = mode;
        if (!_modesSeen.Contains(mode))
        {
            _modesSeen.Add(mode);
        }

        if (announce && !first)
        {
            Announcement?.Invoke(words);
        }

        return true;
    }

    /// <summary>Raised once for a response, when its first reply, thinking or tool line comes: a turn's, and each message's taken up in it.</summary>
    private void Respond()
    {
        if (_responded)
        {
            return;
        }

        _responded = true;
        ResponseStarted?.Invoke();
    }

    private void Place(Sent sent)
    {
        if (sent.Placed)
        {
            return;
        }

        sent.Placed = true;
        foreach (var line in sent.Block)
        {
            line.Committed = true;
        }

        _lines.AddRange(sent.Block);
    }

    private void Count() => QueuedMessages = _sent.Count(sent => !sent.Placed);

    /// <summary>An id the window wrote a message or a command with, kept for the run (<see cref="_written"/>).</summary>
    private void Written(string id)
    {
        if (id.Length > 0)
        {
            _written.Add(id);
        }
    }

    /// <summary>What a call is about, in parentheses after the tool's name as the screen prints it; a file in Claude's folder by its path from there.</summary>
    private string About(string about)
    {
        if (about.Length == 0)
        {
            return string.Empty;
        }

        var shown = _folder.Length > 0 && about.StartsWith(_folder, StringComparison.OrdinalIgnoreCase) ? about[_folder.Length..] : about;
        return $" ({shown})";
    }

    /// <summary>The text without its control characters, a tab kept; the same text object when it holds none.</summary>
    internal static string Printable(string text)
    {
        var clean = true;
        foreach (var c in text)
        {
            if (char.IsControl(c) && c != '\t')
            {
                clean = false;
                break;
            }
        }

        return clean ? text : string.Concat(text.Where(c => !char.IsControl(c) || c == '\t'));
    }

    /// <summary>A line that is final as it is added.</summary>
    private Line Final(LineKind kind, string text)
    {
        // The stream brings control characters as they are: in a reply, a tool's subject or a failed result's first line. A text box ends its text at a character of code 0, and the
        // view would then put its whole text in again at every update; they are dropped here, the one place a line
        // of the stream is made. A tab stays.
        var line = NewLine(kind, Printable(text));
        line.Committed = true;
        return line;
    }
}
