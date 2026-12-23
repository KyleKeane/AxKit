using System.Text;
using System.Text.Json;

namespace AxChatCloud.Core.Streaming;

/// <summary>What one thing in a line of the stream is, in axChatCloud's own words.</summary>
public enum StreamKind
{
    /// <summary>A line or a block of a kind not known here: passed over, never an error.</summary>
    Unknown,

    /// <summary>The process is up and takes messages (its first line, and again before each later turn).</summary>
    Started,

    /// <summary>Text Claude wrote: a whole message, or one part of it between two tool calls.</summary>
    Text,

    /// <summary>Claude's thinking, with its text; most thinking blocks have none (an empty field with a signature).</summary>
    Thinking,

    /// <summary>Claude calls a tool.</summary>
    ToolCall,

    /// <summary>A tool's result came back; <see cref="StreamPart.Error"/> when it failed or was refused.</summary>
    ToolResult,

    /// <summary>The turn is over: the last line of a turn.</summary>
    Ended,

    /// <summary>The answer to a control request of the host's (an interrupt).</summary>
    Control,

    /// <summary>A piece of a message as it is written, only with partial messages asked for. The window never asks for them: read by <c>tools/ClaudeProbe</c> alone, which measures them.</summary>
    Delta,

    /// <summary>Something Claude Code says about itself: a status, a task started, a limit. Known and not spoken.</summary>
    Note,

    /// <summary>
    /// A message of the user's that Claude took up: the host's own line come back, with its text (only with
    /// <see cref="ClaudeCodeStream.ReplayOption"/>). It comes just before the reply it starts, never earlier, and for
    /// a message written while a tool ran, inside the running turn (the fixtures of tests/fixtures/streams).
    /// </summary>
    Message,

    /// <summary>What a slash command printed, come back in the user's place inside Claude Code's own tag (<c>/compact</c>: "Compacted"); the text is what stands in the tag.</summary>
    CommandOutput,

    /// <summary>
    /// A slash command that runs the model (a skill, a custom command) taken up: its own line come back as a replay of
    /// Claude Code's tags, just before the turn it starts (the fixture custom-command). The text is the command as
    /// typed, its slash, its name and its arguments, read out of the tags.
    /// </summary>
    Command,

    /// <summary>
    /// A change of state of a message the host wrote with an id (<see cref="ClaudeCodeStream.UserLine"/>): Claude Code's
    /// line of its own for it, with <see cref="StreamPart.MessageId"/>, <see cref="StreamPart.State"/> and
    /// <see cref="StreamPart.Idle"/> (Claude Code 2.1.334, measured 2026-12-05 by the coordinator's trials:
    /// docs/axChatCloud/stream-mode.md SM-5.10). The text is Claude Code's own word for the state, for the probe's printout.
    /// </summary>
    Lifecycle,

    /// <summary>
    /// Claude Code asks the host, on the stream itself, before a tool call that needs the user's word, for Claude's own
    /// question and for a plan (a control request of the kind <c>can_use_tool</c>, with the permission tool's option
    /// given <see cref="ClaudeCodeStream.PermissionToolStdio"/>; measured with 2.1.334 on 2026-12-16,
    /// docs/axChatCloud/stream-mode.md SM-7.3). The text is the request's id, which the answer carries
    /// (<see cref="ClaudeCodeStream.AnswerLine"/>; an id: never shown or logged), the tool the tool asked about;
    /// <see cref="StreamLine.Ask"/> is the question read down, null when it could not be read.
    /// </summary>
    Asked,

    /// <summary>
    /// Claude Code takes back a question it asked on the stream (a control request of its own that cancels one; measured
    /// with 2.1.334 on 2026-12-16: on an interrupt while the question waits, with the question's id, and a later answer
    /// to it changes nothing). The text is the id of the question taken back.
    /// </summary>
    AskWithdrawn,
}

/// <summary>The state of a message the host wrote, as Claude Code tells it by the message's id (<see cref="StreamKind.Lifecycle"/>).</summary>
public enum MessageState
{
    /// <summary>A word of Claude Code's not known here.</summary>
    Unknown,

    /// <summary>Claude Code read the message and holds it: at once when the line is read.</summary>
    Queued,

    /// <summary>Claude takes the message up: for one written while Claude works, right after its line comes back.</summary>
    Started,

    /// <summary>The response to the message is over.</summary>
    Completed,

    /// <summary>The message was cancelled: by an interrupt that cancels the waiting messages, or an interrupt of its own turn.</summary>
    Cancelled,

    /// <summary>
    /// The message will not run in this session: Claude Code's words discarded (the session ended with it still
    /// waiting) and refused (the session declined it before it waited). Never recorded: both are read from Claude
    /// Code's own description of its state line (2.1.334, read 2026-12-05), which names them ends like cancelled.
    /// </summary>
    NotRun,
}

/// <summary>Who a user line of the stream is from, by its origin's kind; <see cref="None"/> for a line that names no origin (every line before the window wrote one).</summary>
public enum MessageOrigin
{
    /// <summary>The line names no origin.</summary>
    None,

    /// <summary>A person: the host's own message, written with the origin the window gives it.</summary>
    Human,

    /// <summary>Claude Code's notice of a background task, written in the user's place.</summary>
    TaskNotification,

    /// <summary>Any other kind (Claude Code's pages name a channel, a peer, a coordinator, an automatic continuation, an unclassified one).</summary>
    Other,
}

/// <summary>
/// One model the first request's answer lists (the fixture choices): the name Claude Code takes for it
/// (<c>/model haiku</c>), the name it shows, its words about it, and the efforts it takes, low to high, empty when it
/// takes none.
/// </summary>
public sealed record StreamModelChoice(string Value, string Name, string Description, IReadOnlyList<string> Efforts);

/// <summary>
/// One thing a line holds. <see cref="Text"/> is the text of a <see cref="StreamKind.Text"/>, a
/// <see cref="StreamKind.Delta"/>, a <see cref="StreamKind.Message"/> or a <see cref="StreamKind.CommandOutput"/>,
/// the subtype of a <see cref="StreamKind.Note"/>, the first line of what a failed
/// <see cref="StreamKind.ToolResult"/> gave back, else empty; <see cref="Tool"/> the tool's name of a call.
/// <see cref="Error"/>: a result that failed or was refused, a text that is the service's error and no reply.
/// </summary>
public sealed record StreamPart(StreamKind Kind, string Text, string Tool, bool Error)
{
    /// <summary>The call's id, on a <see cref="StreamKind.ToolCall"/> and on the <see cref="StreamKind.ToolResult"/> that answers it: what pairs the two. An id: never shown.</summary>
    public string Call { get; init; } = string.Empty;

    /// <summary>What a <see cref="StreamKind.ToolCall"/> is about, in the call's own words: the command, the file, the pattern, the address; empty when the input names none.</summary>
    public string About { get; init; } = string.Empty;

    /// <summary>
    /// What a <see cref="StreamKind.ToolResult"/> gave back, whole, as the model was given it: what a command printed,
    /// a file's lines, a tool's words (docs/axChatCloud/stream-mode.md SM-4.11). Empty when it gave back nothing, and for
    /// the words a refusal or an interrupt gives the model alone, which the user is not told again.
    /// </summary>
    public string Output { get; init; } = string.Empty;

    /// <summary>On a <see cref="StreamKind.Lifecycle"/> part: the id of the message whose state it tells, the id the host wrote it with. An id: never shown.</summary>
    public string MessageId { get; init; } = string.Empty;

    /// <summary>On a <see cref="StreamKind.Lifecycle"/> part: the message's state; <see cref="MessageState.Unknown"/> for a word not known here, and on every other part.</summary>
    public MessageState State { get; init; }

    /// <summary>On a <see cref="StreamKind.Lifecycle"/> part: Claude Code says that the session is idle as it writes it (the last such line of a turn can say so).</summary>
    public bool Idle { get; init; }
}

/// <summary>
/// One thing that runs in the background, as Claude Code lists it: its <see cref="Kind"/> in Claude Code's word
/// (<see cref="Shell"/>, <see cref="AgentKind"/>), its description, and for an agent its type.
/// </summary>
public sealed record StreamTask(string Id, string Kind, string Description, string Agent)
{
    /// <summary>Claude Code's word for a command run in the background.</summary>
    public const string Shell = "local_bash";

    /// <summary>Claude Code's word for a subagent.</summary>
    public const string AgentKind = "local_agent";
}

/// <summary>
/// One line of the stream read down to what axChatCloud needs. <see cref="FromWorker"/>: the line belongs to work Claude
/// handed to a subagent. For an <see cref="StreamKind.Ended"/> line: <see cref="Failed"/>, <see cref="Terminal"/>
/// (Claude Code's word for how the turn ended), <see cref="Denials"/> (tool calls refused in the turn) and
/// <see cref="Queued"/> (messages still waiting, counted only among messages written with the origin
/// <see cref="MessageOrigin.Human"/>, which the window writes). Denials is read by <c>tools/ClaudeProbe</c> alone; the
/// model reads the count only when it came as a number (<see cref="QueuedCounted"/>) and Claude Code tells the states:
/// the number 0 says that Claude Code holds no message. Without the states the count is not gone by: it is 0 for a
/// message written while a reply was being written when the message carries no origin (the fixture
/// while-writing-plain). For a
/// <see cref="StreamKind.Started"/> line: Claude Code's
/// <see cref="Version"/>, the permission <see cref="Mode"/> in force, the <see cref="Session"/> and the
/// <see cref="Commands"/> the run takes.
/// </summary>
public sealed record StreamLine(IReadOnlyList<StreamPart> Parts, bool FromWorker, bool Failed, string Terminal, int Denials, int Queued, string Version, string Mode)
{
    /// <summary>A line with nothing known in it.</summary>
    public static readonly StreamLine Nothing = new([], false, false, string.Empty, 0, 0, string.Empty, string.Empty);

    /// <summary>The session's id, on a <see cref="StreamKind.Started"/> line: what a later run is given to take the conversation up again. An id: never shown, said or logged.</summary>
    public string Session { get; init; } = string.Empty;

    /// <summary>
    /// The slash commands this run takes as a message, by name without the slash, on a <see cref="StreamKind.Started"/>
    /// line and on the answer to the first request (<see cref="ClaudeCodeStream.InitializeLine"/>), which lists them
    /// before any message; the user's own commands and skills are among them, so the names are never logged as a list.
    /// </summary>
    public IReadOnlyList<string> Commands { get; init; } = [];

    /// <summary>The model in use by its full name, on a <see cref="StreamKind.Started"/> line (<c>claude-haiku-5-5</c>); empty when not named.</summary>
    public string Model { get; init; } = string.Empty;

    /// <summary>The models the run can be given, on the answer to the first request (<see cref="ClaudeCodeStream.InitializeLine"/>); empty on every other line.</summary>
    public IReadOnlyList<StreamModelChoice> Models { get; init; } = [];

    /// <summary>
    /// On a note of the kind status: Claude Code's word for what it is doing beside a turn (<c>compacting</c> while
    /// it shortens the conversation), empty when that is over. Such a note can also name the permission mode now in
    /// force (<see cref="Mode"/>), after the host or Claude Code changed it.
    /// </summary>
    public string Status { get; init; } = string.Empty;

    /// <summary>
    /// On the note that lists the work in the background (<c>background_tasks_changed</c>): everything that runs
    /// there now, whole each time; empty when nothing runs. Null on every other line, which says nothing of it.
    /// </summary>
    public IReadOnlyList<StreamTask>? Tasks { get; init; }

    /// <summary>
    /// On an <see cref="StreamKind.Ended"/> line: how many turns of the model it counts. None for a slash command
    /// that Claude Code ran by itself (<c>/model</c>, <c>/clear</c>, <c>/compact</c>): such an end is no turn's end.
    /// </summary>
    public int Turns { get; init; }

    /// <summary>
    /// On an <see cref="StreamKind.Ended"/> line: its count of waiting messages came as a number, so that
    /// <see cref="Queued"/> is Claude Code's count. False when the count is missing, null or of another kind:
    /// <see cref="Queued"/> is then 0 and says nothing.
    /// </summary>
    public bool QueuedCounted { get; init; }

    // What Claude Code tells of the messages the host wrote with an id (docs/axChatCloud/stream-mode.md SM-5.10).
    // The model goes by MessageId, Answered, MessageStates, the end's count and an interrupt's StillQueued (StreamModel);
    // Cancelled is the probe's.

    /// <summary>On a user line: its id, the one the host wrote a message with when the line is that message come back, else one of Claude Code's own. An id: never shown.</summary>
    public string MessageId { get; init; } = string.Empty;

    /// <summary>On a user line: who it is from, by its origin's kind.</summary>
    public MessageOrigin Origin { get; init; }

    /// <summary>On an <see cref="StreamKind.Ended"/> line: the ids of the messages the turn answered, several when one response answered several.</summary>
    public IReadOnlyList<string> Answered { get; init; } = [];

    /// <summary>On a <see cref="StreamKind.Started"/> line: Claude Code names the capability by which it tells each message's state by its id (<see cref="ClaudeCodeStream.LifecycleCapability"/>).</summary>
    public bool MessageStates { get; init; }

    /// <summary>On the answer to an interrupt: the ids of the messages that still wait and will run after it.</summary>
    public IReadOnlyList<string> StillQueued { get; init; } = [];

    /// <summary>The answer lists the messages that still wait (<see cref="StillQueued"/>, empty when none waits), as the answer to an interrupt does; false for an answer with no such list.</summary>
    public bool StillQueuedListed { get; init; }

    /// <summary>On the answer to an interrupt that cancels the waiting messages (<see cref="ClaudeCodeStream.InterruptAndCancelLine"/>): the ids of those it cancelled.</summary>
    public IReadOnlyList<string> Cancelled { get; init; } = [];

    /// <summary>On a line of <see cref="StreamKind.Asked"/>: the question read down; null when it could not be read (answered no, the user not asked), and on every other line.</summary>
    public StreamAsk? Ask { get; init; }

    /// <summary>Whether the line holds a part of this kind.</summary>
    public bool Has(StreamKind kind) => Parts.Any(part => part.Kind == kind);
}

/// <summary>A line's shape with no value in it: its name (the type, with what tells its kind), its keys in order, and for a message the keys of each kind of block.</summary>
public sealed record StreamShape(string Name, IReadOnlyList<string> Keys, IReadOnlyDictionary<string, IReadOnlyList<string>> Blocks);

/// <summary>One choice of a question of Claude's own: its name and what Claude says about it.</summary>
public sealed record AskChoice(string Label, string Description);

/// <summary>One of the questions Claude asks the user in one call of its question tool: its text, whether several choices may be taken, and the choices.</summary>
public sealed record AskQuestion(string Text, bool Several, IReadOnlyList<AskChoice> Choices);

/// <summary>
/// What Claude Code asked its permission tool (<see cref="ClaudeCodeStream.ReadAsk"/>): the tool, the call's id, what
/// the call is about, its input as it came, and, for Claude's own question tool, the questions.
/// </summary>
public sealed record StreamAsk(string Tool, string Call, string About, JsonElement Input, IReadOnlyList<AskQuestion> Questions)
{
    /// <summary>A question of Claude's own to the user, and no tool call that needs the user's word.</summary>
    public bool IsQuestion => Questions.Count > 0;

    /// <summary>
    /// <see cref="About"/> is not the whole of what the call is about: only the first line of a command of several,
    /// or the first 200 characters of a long one, or the call's input holds more than the member it names (a file's
    /// new content beside its path). A window that asks about the call says so, since allowing it runs all of it.
    /// </summary>
    public bool AboutCut { get; init; }

    /// <summary>
    /// <see cref="About"/> is Claude's own description of the call (the input's <c>description</c> or <c>title</c>),
    /// since the input names nothing this place knows as the thing acted on (a tool of a server of the user's): a
    /// window says it as Claude's words, never as the action itself (root rule 11).
    /// </summary>
    public bool AboutDescribes { get; init; }

    /// <summary>
    /// <see cref="About"/> is a path, the file or folder the call acts on (the input's <c>file_path</c>,
    /// <c>notebook_path</c> or <c>path</c>), and no command: a label names it by its file's name, whole
    /// (<c>PermissionCore</c>).
    /// </summary>
    public bool AboutIsPath { get; init; }

    /// <summary>
    /// The path the call acts on as it came, whole, when <see cref="AboutIsPath"/> (<see cref="About"/> is cut when
    /// long); empty otherwise. For what a window decides by the place and not by the words shown.
    /// </summary>
    public string PathAsWritten { get; init; } = string.Empty;

    /// <summary>
    /// A hook of the user's or the project's settings forces the question (its answer "ask"; Claude Code names the
    /// reason's kind <c>hook</c>, measured 2026-12-16): no lasting yes of Claude Code's holds for it, since the hook asks
    /// again at every call, and the window's yes for the session covers only the same reason about the same tool
    /// (docs/axChatCloud/stream-mode.md SM-7.4; SPEC.md FR-14.6).
    /// </summary>
    public bool HookAsks { get; init; }

    /// <summary>
    /// Why Claude Code asks, in the words that came with the question: the hook's own reason for a hook's question
    /// (<see cref="HookAsks"/>), else Claude Code's (a file outside the working folders, a part of a command); empty when
    /// none came. Text of the program's or of a hook's: shown with its hidden characters written out, never trusted,
    /// never logged.
    /// </summary>
    public string Reason { get; init; } = string.Empty;

    /// <summary>What Claude Code suggests the user's yes could also allow from now on, each read down; empty when it suggests nothing.</summary>
    public IReadOnlyList<AskSuggestion> Suggestions { get; init; } = [];

    /// <summary>
    /// The suggestions as they came, to be given back unchanged with a yes (<see cref="ClaudeCodeStream.AllowWithSuggested"/>):
    /// axKit makes no rule of its own. Undefined when Claude Code suggested nothing.
    /// </summary>
    public JsonElement Suggested { get; init; }
}

/// <summary>What kind of lasting yes Claude Code suggests (its <c>type</c>); <see cref="Unknown"/> for a kind not measured, or one not whole, which a window offers no answer for.</summary>
public enum SuggestionKind
{
    /// <summary>A kind not known here, or one whose parts did not read: no lasting yes is offered (fail closed).</summary>
    Unknown,

    /// <summary>Rules that allow a tool, or a tool for some input (<c>addRules</c> with the behavior <c>allow</c>; measured for a shell command and a web fetch).</summary>
    AddRules,

    /// <summary>A permission mode for the session (<c>setMode</c>; measured: <c>acceptEdits</c> for an edit or a write).</summary>
    SetMode,

    /// <summary>Folders Claude may work in besides its own (<c>addDirectories</c>; measured for a write to another folder and a PowerShell command).</summary>
    AddDirectories,
}

/// <summary>Where Claude Code keeps what a suggestion allows (its <c>destination</c>); <see cref="Unknown"/> for a place not known here.</summary>
public enum SuggestionPlace
{
    /// <summary>A place not known here: no lasting yes is offered (fail closed).</summary>
    Unknown,

    /// <summary>This session alone, in Claude Code's memory: a new start asks again.</summary>
    Session,

    /// <summary>The folder's local settings file, which Claude Code writes (measured: a new session in the folder does not ask).</summary>
    LocalSettings,

    /// <summary>The project's shared settings file.</summary>
    ProjectSettings,

    /// <summary>The user's own settings file, for every folder.</summary>
    UserSettings,
}

/// <summary>One rule of a suggestion: the tool, and the input it holds for (Claude Code's rule content, a command's start or a domain), empty for the whole tool.</summary>
public sealed record AskRule(string Tool, string Content);

/// <summary>How far one rule of a suggestion reaches (<see cref="ClaudeCodeStream.ReachOf"/>), for the words that say it (<see cref="LastingReach"/>).</summary>
public enum RuleReach
{
    /// <summary>A shape of rule not known here: how far it reaches is not said, and that Claude may ask again is.</summary>
    NotKnown,

    /// <summary>A rule without content: every use of its tool.</summary>
    EveryUse,

    /// <summary>A command rule without a wildcard: that exact command alone.</summary>
    ExactCommand,

    /// <summary>A command rule that ends in Claude Code's mark for a prefix: every command that starts with what stands before it.</summary>
    CommandsStartingWith,

    /// <summary>A rule for one site: every use of its tool there.</summary>
    Site,
}

/// <summary>
/// The tools whose rule reaches further than their name, by Claude Code's own documentation of its permission rules
/// (<see cref="ClaudeCodeStream.FamilyOf"/>), for the words that name the family (<see cref="LastingReach"/>).
/// </summary>
public enum RuleFamily
{
    /// <summary>No family known: the rule is said by its tool's name.</summary>
    None,

    /// <summary>An Edit rule: every built-in tool that changes files, Write and NotebookEdit too.</summary>
    FileChanges,

    /// <summary>A Read rule: applied to the searches of files, Grep and Glob, as well.</summary>
    FileReading,

    /// <summary>A rule that names an MCP server with no tool part: every tool of that server.</summary>
    Server,
}

/// <summary>
/// One lasting yes Claude Code suggests with a question (<c>permission_suggestions</c>), read down from its closed words:
/// its kind, where it is kept, the mode of a <see cref="SuggestionKind.SetMode"/>, the rules of an
/// <see cref="SuggestionKind.AddRules"/>, the folders of an <see cref="SuggestionKind.AddDirectories"/>.
/// <see cref="Word"/> is Claude Code's own word for the kind, as it came: for the log, a plain word alone
/// (<see cref="ClaudeCodeStream.LogWord"/>).
/// </summary>
public sealed record AskSuggestion(SuggestionKind Kind, SuggestionPlace Place, string Mode, IReadOnlyList<AskRule> Rules, IReadOnlyList<string> Directories, string Word);

/// <summary>
/// Claude Code's non-interactive stream, the one place that knows its words (root CLAUDE.md rule 12): the options
/// that start it, the lines a host writes on standard input, and each line of standard output read down to a neutral
/// <see cref="StreamLine"/>. With <c>-p --input-format stream-json --output-format stream-json --verbose</c> Claude
/// Code is one process that takes a JSON line for each message and writes a JSON line for each thing that happens:
/// no screen, no rows to tell apart, no frames. Measured against Claude Code 2.1.326 on 2026-11-17 with
/// <c>tools/ClaudeProbe stream</c>, which plays a set of cases and is the check to run when Claude Code changes;
/// what the window rests on of it, and what the documentation does not promise, is <c>docs/axChatCloud/stream-mode.md</c>
/// (SM-6.7). The reader is tolerant:
/// a line that is no JSON object, a type or a block not known, a field missing all give <see cref="StreamLine.Nothing"/>
/// or an <see cref="StreamKind.Unknown"/> part, never an exception. A window made for the stream starts and reads Claude Code through it (src/AxChatCloud/MainForm.Stream.cs).
/// </summary>
public static class ClaudeCodeStream
{
    /// <summary>The options of a process that takes messages on standard input and writes the stream; <c>--verbose</c> is required with it (the run ends at once without).</summary>
    public static readonly IReadOnlyList<string> Options = ["-p", "--input-format", "stream-json", "--output-format", "stream-json", "--verbose"];

    /// <summary>The extension of a recording of the stream (the window's Record raw stream, stream-mode.md SM-6.5): its lines as they came, one JSON object a line.</summary>
    public const string RecordingExtension = "jsonl";

    /// <summary>With it, a message is also written piece by piece (<see cref="StreamKind.Delta"/>) before its whole line. The window does not start Claude Code with it: <c>tools/ClaudeProbe</c> alone does, to measure the pieces.</summary>
    public const string PartialOption = "--include-partial-messages";

    /// <summary>With it, each message the host writes comes back on the output as a line of the user's, as an acknowledgement that it was taken.</summary>
    public const string ReplayOption = "--replay-user-messages";

    /// <summary>The option that names what Claude Code asks before a tool call that needs the user's word, and for Claude's own questions: an MCP tool, or the stream itself (<see cref="PermissionToolStdio"/>).</summary>
    public const string PermissionToolOption = "--permission-prompt-tool";

    /// <summary>The option that keeps the run's session out of Claude Code's store; for a check, never for the user's conversation.</summary>
    public const string NoSessionOption = "--no-session-persistence";

    /// <summary>The option that takes up a saved session, followed by the session's id (<see cref="StreamLine.Session"/>).</summary>
    public const string ResumeOption = "--resume";

    /// <summary>The short form of <see cref="ResumeOption"/>.</summary>
    public const string ResumeShortOption = "-r";

    /// <summary>The option that takes up the folder's last session: in the stream the newest of any source's, in the interactive program the newest it began itself (measured 2026-11-25, docs/axChatCloud/stream-mode.md section 13).</summary>
    public const string ContinueOption = "--continue";

    /// <summary>The short form of <see cref="ContinueOption"/>.</summary>
    public const string ContinueShortOption = "-c";

    /// <summary>The option that names the model of a run, followed by the model's name.</summary>
    public const string ModelOption = "--model";

    /// <summary>
    /// The option that starts a run in a permission mode, followed by the mode's name (<see cref="PlanMode"/>,
    /// <see cref="AcceptEditsMode"/>): the window names it only in New session's presets, the user's own choice, and
    /// never in <see cref="StartArguments"/>.
    /// </summary>
    public const string PermissionModeOption = "--permission-mode";

    /// <summary>
    /// The value of <see cref="PermissionToolOption"/> by which Claude Code asks its questions on the stream itself, as
    /// control requests (<see cref="StreamKind.Asked"/>), and takes their answers on its input
    /// (<see cref="AnswerLine"/>): the value the Agent SDK gives it, documented for the SDK alone and measured for the
    /// program by <c>tools/ClaudeProbe stream</c>'s cases <c>control-*</c> (docs/axChatCloud/stream-mode.md SM-7.3).
    /// </summary>
    public const string PermissionToolStdio = "stdio";

    /// <summary>
    /// The arguments a window starts Claude Code's stream with (docs/axChatCloud/stream-mode.md SM-4.2): the stream's
    /// options, each message sent back when it is taken, the file of axKit Tools when the window gives Claude Code the
    /// tools (SPEC.md FR-9.7, docs/axKit/mcp.md MC-6.9), the permission tool on the stream itself
    /// (<see cref="PermissionToolStdio"/>), which Claude Code asks before a call that needs the user's word, for its own
    /// questions and for a plan (SM-7.3); then the window's own model, unless the user's arguments name one, and the
    /// user's arguments last, as they were given. The file's option takes every word up to the next option, so an
    /// option always follows it. Nothing here asks less than the user's own Claude Code would (SM-7.2): no permission
    /// mode is named. And the session is kept in Claude Code's store, since it is the user's conversation: never
    /// <see cref="NoSessionOption"/>.
    /// </summary>
    public static IReadOnlyList<string> StartArguments(string? model, IReadOnlyList<string> userArguments, string? toolsConfigFile = null)
    {
        List<string> arguments = [.. Options, ReplayOption];
        if (!string.IsNullOrEmpty(toolsConfigFile))
        {
            arguments.AddRange(AxKit.Core.Mcp.McpClaudeCode.ConfigArguments(toolsConfigFile));
        }

        // Security rule SR-43: axChatCloud names no permission mode of its own when it starts Claude Code's stream.
        arguments.AddRange([PermissionToolOption, PermissionToolStdio]);
        if (!string.IsNullOrEmpty(model) && !userArguments.Contains(ModelOption))
        {
            arguments.Add(ModelOption);
            arguments.Add(model);
        }

        arguments.AddRange(userArguments);
        return arguments;
    }

    /// <summary>The tool whose call is Claude's own question to the user: its input holds the questions, and the answer goes back with the same input and <c>answers</c>.</summary>
    public const string QuestionTool = "AskUserQuestion";

    /// <summary>
    /// The tool Claude calls in plan mode to leave it with a plan for the user's approval: its input holds the plan
    /// (<see cref="PlanMember"/>), and Claude Code asks its permission tool before the call, as the screen asks
    /// "Ready to code?" (docs/axChatCloud/stream-mode.md SM-7.7).
    /// </summary>
    public const string PlanTool = "ExitPlanMode";

    /// <summary>The member of <see cref="PlanTool"/>'s input that holds the plan, as Claude wrote it in Markdown.</summary>
    public const string PlanMember = "plan";

    /// <summary>
    /// The permission tool's answer that lets the call run and sets the session's permission mode (one of Claude
    /// Code's own names, <see cref="StreamLine.Mode"/>): the answer to a plan, whose yes says which mode the work goes
    /// on in, as the screen's "Yes, and use auto mode" and "Yes, manually approve edits" do. Documented for the Agent
    /// SDK's callback as a permission update of the kind <c>setMode</c>; measured for the raw tool by the probe's
    /// cases plan-auto and plan-manual (SM-7.7).
    /// </summary>
    public static string AllowWithMode(JsonElement input, string mode) => Json(writer =>
    {
        writer.WriteString("behavior", "allow");
        writer.WritePropertyName("updatedInput");
        input.WriteTo(writer);
        writer.WriteStartArray("updatedPermissions");
        writer.WriteStartObject();
        writer.WriteString("type", "setMode");
        writer.WriteString("mode", mode);
        writer.WriteString("destination", "session");
        writer.WriteEndObject();
        writer.WriteEndArray();
    });

    /// <summary>
    /// What Claude is told when the user does not approve a plan and wants to keep planning, with the user's own words
    /// (the screen's "No, keep planning", which asks for them): Claude stays in plan mode and plans again (SM-7.7).
    /// </summary>
    public static string KeepPlanning(string words) => KeepPlanningWords + " The user says: " + words.Trim();

    /// <summary>How <see cref="KeepPlanning"/> begins: words for the model, which a reader of the stream does not show the user again.</summary>
    private const string KeepPlanningWords = "The user did not approve the plan and wants to keep planning.";

    /// <summary>
    /// The line that sends a message of the user's, or a slash command, which goes as a message: its text, its id
    /// (<see cref="NewMessageId"/>, made by the caller, which keeps it) and the origin of a person. With the id Claude
    /// Code tells the message's state by it (<see cref="StreamKind.Lifecycle"/>), gives it back on the message's own line
    /// come back, and names it at the end of the turn that answered it (<see cref="StreamLine.Answered"/>); with the
    /// origin it counts the message among those that wait (measured with 2.1.334 on 2026-12-05,
    /// docs/axChatCloud/stream-mode.md SM-5.10). A Claude Code without the capability reads the message as before.
    /// </summary>
    public static string UserLine(string text, string id) => Json(writer =>
    {
        writer.WriteString("type", "user");
        writer.WriteStartObject("message");
        writer.WriteString("role", "user");
        writer.WriteString("content", text);
        writer.WriteEndObject();
        writer.WriteString("uuid", id);
        writer.WriteStartObject("origin");
        writer.WriteString("kind", HumanOrigin);
        writer.WriteEndObject();
    });

    /// <summary>A new id for a message the host writes: a UUID in its usual form, as Claude Code takes one.</summary>
    public static string NewMessageId() => Guid.NewGuid().ToString("D");

    /// <summary>The line that ends the running turn and leaves the process alive; Claude Code answers it with a <see cref="StreamKind.Control"/> line that carries the same id. A message that waits still runs after it (<see cref="StreamLine.StillQueued"/>; the fixture interrupt-waiting).</summary>
    public static string InterruptLine(string id) => Json(writer =>
    {
        writer.WriteString("type", "control_request");
        writer.WriteString("request_id", id);
        writer.WriteStartObject("request");
        writer.WriteString("subtype", "interrupt");
        writer.WriteEndObject();
    });

    /// <summary>
    /// The line that ends the running turn as <see cref="InterruptLine"/> does and also cancels every message that
    /// waits: each is told cancelled (<see cref="MessageState.Cancelled"/>), and the answer lists them
    /// (<see cref="StreamLine.Cancelled"/>; measured with 2.1.334 on 2026-12-05, the probe's recording cancel-waiting).
    /// Nothing of the window writes it yet: the choice between the two is to be designed with the maintainer.
    /// </summary>
    public static string InterruptAndCancelLine(string id) => Json(writer =>
    {
        writer.WriteString("type", "control_request");
        writer.WriteString("request_id", id);
        writer.WriteStartObject("request");
        writer.WriteString("subtype", "interrupt");
        writer.WriteBoolean("cancel_queued", true);
        writer.WriteEndObject();
    });

    /// <summary>The permission tool's answer that lets the call run with this input (the input as it was asked, or changed).</summary>
    public static string AllowAnswer(JsonElement input) => Json(writer =>
    {
        writer.WriteString("behavior", "allow");
        writer.WritePropertyName("updatedInput");
        input.WriteTo(writer);
    });

    /// <summary>
    /// The line that sets the permission mode of the running session (the interactive program's Shift+Tab); Claude Code
    /// answers it with a <see cref="StreamKind.Control"/> line that carries the same id. The mode is one of Claude
    /// Code's own names (<see cref="StreamLine.Mode"/> gives the one in force at the start). Documented as a method of
    /// the Agent SDK only; the line is measured by the probe's case mode.
    /// </summary>
    public static string ModeLine(string id, string mode) => Json(writer =>
    {
        writer.WriteString("type", "control_request");
        writer.WriteString("request_id", id);
        writer.WriteStartObject("request");
        writer.WriteString("subtype", "set_permission_mode");
        writer.WriteString("mode", mode);
        writer.WriteEndObject();
    });

    /// <summary>
    /// The line that asks Claude Code what a host of its stream may ask at the start, before any message (the Agent
    /// SDK's first request; undocumented for the command line, measured by the probe's case initialize). Claude Code
    /// answers it with a <see cref="StreamKind.Control"/> line that carries the same id.
    /// </summary>
    public static string InitializeLine(string id) => Json(writer =>
    {
        writer.WriteString("type", "control_request");
        writer.WriteString("request_id", id);
        writer.WriteStartObject("request");
        writer.WriteString("subtype", "initialize");
        writer.WriteEndObject();
    });

    /// <summary>The permission tool's answer to a question of Claude's: the input as asked, with the answer chosen for each question's text.</summary>
    public static string QuestionAnswer(JsonElement input, IReadOnlyDictionary<string, string> answers) => Json(writer =>
    {
        writer.WriteString("behavior", "allow");
        writer.WriteStartObject("updatedInput");
        if (input.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in input.EnumerateObject().Where(property => property.Name != "answers"))
            {
                property.WriteTo(writer);
            }
        }

        writer.WriteStartObject("answers");
        foreach (var (question, answer) in answers)
        {
            writer.WriteString(question, answer);
        }

        writer.WriteEndObject();
        writer.WriteEndObject();
    });

    /// <summary>The permission tool's answer that refuses the call, with what Claude is told.</summary>
    public static string DenyAnswer(string message) => Json(writer =>
    {
        writer.WriteString("behavior", "deny");
        writer.WriteString("message", message);
    });

    /// <summary>
    /// What a window answers for a question it could not read (<see cref="StreamLine.Ask"/> null): a no in words that
    /// say the user was not asked, so that Claude is not told the user refused (docs/axChatCloud/stream-mode.md SM-7.3).
    /// </summary>
    public const string NotReadWords = "axKit could not read this request, so the user was not asked and it was not allowed.";

    /// <summary>
    /// The yes that also gives back what Claude Code itself suggested (<see cref="StreamAsk.Suggested"/>), unchanged,
    /// as the answer's <c>updatedPermissions</c>: Claude Code keeps it where the suggestion says (measured 2026-12-16:
    /// a rule for the folder's local settings is written by Claude Code into <c>.claude\settings.local.json</c>, and the
    /// same command is not asked about again, in that session or a new one; docs/axChatCloud/stream-mode.md SM-7.4).
    /// axKit adds, changes and keeps nothing of it.
    /// </summary>
    public static string AllowWithSuggested(JsonElement input, JsonElement suggested) => Json(writer =>
    {
        writer.WriteString("behavior", "allow");
        writer.WritePropertyName("updatedInput");
        input.WriteTo(writer);
        writer.WritePropertyName("updatedPermissions");
        suggested.WriteTo(writer);
    });

    /// <summary>
    /// The line that answers a question Claude Code asked on the stream (<see cref="StreamKind.Asked"/>): a control
    /// response for the request's id, with the answer (<see cref="AllowAnswer"/>, <see cref="DenyAnswer"/> and the
    /// rest of this class) inside it, as the Agent SDK writes it (measured by the probe's cases <c>control-*</c>). The
    /// answer is one of this class's own lines, so it is written as it is.
    /// </summary>
    public static string AnswerLine(string requestId, string answer) => Json(writer =>
    {
        writer.WriteString("type", "control_response");
        writer.WriteStartObject("response");
        writer.WriteString("subtype", "success");
        writer.WriteString("request_id", requestId);
        writer.WritePropertyName("response");
        writer.WriteRawValue(answer, skipInputValidation: true);
        writer.WriteEndObject();
    });

    /// <summary>A rule as Claude Code writes it in its settings and its own screen shows it: the tool, then its content in brackets when it has one (<c>Bash(git init:*)</c>).</summary>
    public static string RuleText(AskRule rule) => rule.Content.Length == 0 ? rule.Tool : $"{rule.Tool}({rule.Content})";

    /// <summary>
    /// The tools whose rule content is a command (Claude Code's permission rules: <c>Bash(git init)</c> the exact command,
    /// <c>Bash(git init:*)</c> every command that starts with it; measured with Claude Code 2.1.334, the fixtures
    /// suggest-rule, a PowerShell command, and the probe's case control-suggested-shell, a Bash command).
    /// </summary>
    private static readonly string[] CommandTools = ["Bash", "PowerShell"];

    /// <summary>How a command rule's content ends when it allows every command that starts with what stands before it.</summary>
    private const string RulePrefixEnd = ":*";

    /// <summary>The tool whose rule content may name one site (<see cref="RuleDomainStart"/>): Claude Code's web fetch.</summary>
    private const string SiteTool = "WebFetch";

    /// <summary>How the web fetch's rule content starts when it allows its every use on one site (measured 2026-12-16).</summary>
    private const string RuleDomainStart = "domain:";

    /// <summary>
    /// How far one rule Claude Code suggests reaches, read from its own syntax (root rule 12: this is the one place
    /// that knows it), with the command, its start or the site it names (empty for <see cref="RuleReach.EveryUse"/>
    /// and <see cref="RuleReach.NotKnown"/>). A shape not measured here, such as a wildcard inside a command or a
    /// file pattern, is <see cref="RuleReach.NotKnown"/>: its words say so, never a guess.
    /// </summary>
    public static (RuleReach Reach, string Subject) ReachOf(AskRule rule)
    {
        if (rule.Content.Length == 0)
        {
            return (RuleReach.EveryUse, string.Empty);
        }

        if (CommandTools.Contains(rule.Tool, StringComparer.Ordinal))
        {
            if (rule.Content.EndsWith(RulePrefixEnd, StringComparison.Ordinal) && rule.Content.Length > RulePrefixEnd.Length
                && !rule.Content[..^RulePrefixEnd.Length].Contains('*'))
            {
                return (RuleReach.CommandsStartingWith, rule.Content[..^RulePrefixEnd.Length]);
            }

            return rule.Content.Contains('*') ? (RuleReach.NotKnown, string.Empty) : (RuleReach.ExactCommand, rule.Content);
        }

        if (rule.Tool == SiteTool && rule.Content.StartsWith(RuleDomainStart, StringComparison.Ordinal) && rule.Content.Length > RuleDomainStart.Length && !rule.Content.Contains('*'))
        {
            return (RuleReach.Site, rule.Content[RuleDomainStart.Length..]);
        }

        return (RuleReach.NotKnown, string.Empty);
    }

    /// <summary>
    /// The tools whose rule reaches further than their name (Claude Code's permissions page, as stream-mode.md SM-7.4
    /// records it; not measured by axKit): an Edit rule holds for every built-in tool that changes files, a Read rule is
    /// applied to Grep and Glob as well; each with the other tools it names. A name of an MCP server is
    /// <see cref="FamilyOf"/>'s own case.
    /// </summary>
    private static readonly (string Tool, RuleFamily Family, string[] Others)[] RuleFamilies =
    [
        ("Edit", RuleFamily.FileChanges, ["Write", "NotebookEdit"]),
        ("Read", RuleFamily.FileReading, ["Grep", "Glob"]),
    ];

    /// <summary>The modes that allow nothing by themselves: manual (Claude Code's <c>default</c>) and plan.</summary>
    private static readonly string[] ModesAllowingNothing = [ManualMode, PlanMode];

    /// <summary>Whether a mode allows nothing by itself (<see cref="ModesAllowingNothing"/>); any other mode, auto and bypass permissions among them, allows more.</summary>
    public static bool AllowsNothingByItself(string mode) => ModesAllowingNothing.Contains(mode, StringComparer.Ordinal);

    /// <summary>How the name of an MCP tool or server starts in a rule, and what parts it (<c>mcp__server__tool</c>).</summary>
    private const string McpMark = "mcp__";

    /// <summary>Between the server and the tool in an MCP tool's name.</summary>
    private const string McpSeparator = "__";

    /// <summary>The tool part that stands for every tool of a server (<c>mcp__server__*</c>).</summary>
    private const string McpEveryTool = "*";

    /// <summary>
    /// The tools a rule of which is measured to reach that tool alone, so that a sentence of its reach may end that
    /// anything else is asked as before. Empty (checked 2026-12-22): the recordings and the probe's cases show the shapes
    /// Claude Code suggests (an exact command, a command's start, a site) and that a new session obeyed a rule, never
    /// what else a rule allowed; until a measurement says a tool stands alone, every rule's sentence ends hedged.
    /// </summary>
    private static readonly string[] MeasuredAlone = [];

    /// <summary>
    /// The family a rule's tool reaches by Claude Code's own documentation (root rule 12: this is the one place that
    /// knows it), with the other tools it names and, for <see cref="RuleFamily.Server"/>, the server's name: a name
    /// <c>mcp__server</c>, or <c>mcp__server__*</c>, holds for every tool of that server; <c>mcp__server__tool</c>
    /// names one tool and has no family. Compared ordinally, as Claude Code writes the names.
    /// </summary>
    public static (RuleFamily Family, IReadOnlyList<string> Others, string Server) FamilyOf(string tool)
    {
        foreach (var (name, family, others) in RuleFamilies)
        {
            if (tool == name)
            {
                return (family, others, string.Empty);
            }
        }

        if (tool.StartsWith(McpMark, StringComparison.Ordinal) && tool.Length > McpMark.Length)
        {
            var rest = tool[McpMark.Length..];
            var parts = rest.Split(McpSeparator, 2, StringSplitOptions.None);
            if (parts[0].Length > 0 && (parts.Length == 1 || parts[1] == McpEveryTool))
            {
                return (RuleFamily.Server, [], parts[0]);
            }
        }

        return (RuleFamily.None, [], string.Empty);
    }

    /// <summary>Whether a rule of this tool is measured to reach that tool alone (<see cref="MeasuredAlone"/>).</summary>
    public static bool StandsAlone(string tool) => MeasuredAlone.Contains(tool, StringComparer.Ordinal) && FamilyOf(tool).Family == RuleFamily.None;

    /// <summary>
    /// The file in which Claude Code keeps what a suggestion allows, relative to the folder it works in for the
    /// project's two files and to the user's home for the user's own (Claude Code's settings files, as its pages name
    /// them; the local one measured 2026-12-16); null for <see cref="SuggestionPlace.Session"/>, which no file keeps,
    /// and for a place not known.
    /// </summary>
    public static string? PlaceFile(SuggestionPlace place) => place switch
    {
        SuggestionPlace.LocalSettings => @".claude\settings.local.json",
        SuggestionPlace.ProjectSettings => @".claude\settings.json",
        SuggestionPlace.UserSettings => @".claude\settings.json",
        _ => null,
    };

    /// <summary>
    /// A word that came from Claude Code (a suggestion's kind), as a log line may hold it: the word when it is a plain
    /// one of at most 40 ASCII letters and digits, else a mark that something else stood there. Nothing of a path, a
    /// command or a rule reaches the log.
    /// </summary>
    public static string LogWord(string word) =>
        word.Length is > 0 and <= 40 && word.All(char.IsAsciiLetterOrDigit) ? word : "(another word)";

    /// <summary>The input of a call that came with none, or with one that is no object.</summary>
    private static readonly JsonElement NoInput = JsonDocument.Parse("{}").RootElement.Clone();

    /// <summary>
    /// How deep a question and its answer may nest, the one depth of every place that reads or writes them: the read
    /// of a line of the stream (<see cref="ReadDown"/>, which carries the question), the read of the question
    /// (<see cref="ReadAsk"/>), and the answer written with the call's input in it. With a depth of its own for each,
    /// a call Claude Code asks about could be read and not answered, or be refused in the window unasked.
    /// </summary>
    public const int AskDepth = 1024;

    /// <summary>
    /// A question of Claude Code's, read down from the bytes of its object alone (the request of a control request of
    /// the kind <c>can_use_tool</c>, docs/axChatCloud/stream-mode.md SM-7.3): as <see cref="Read"/> reads it from a line
    /// of the stream (<see cref="AskOf"/>), for the tests of a question's words. Null for what is no such question: no
    /// JSON object, or no tool named. The input is kept as it came, since an answer that allows the call hands it back.
    /// </summary>
    public static StreamAsk? ReadAsk(ReadOnlySpan<byte> question)
    {
        try
        {
            var reader = new Utf8JsonReader(question, new JsonReaderOptions { MaxDepth = AskDepth });
            using var document = JsonDocument.ParseValue(ref reader);
            return AskOf(document.RootElement);
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            // No JSON, or a value of another kind than the reader takes it for: no question that can be asked.
            return null;
        }
    }

    /// <summary>
    /// A question read down from its object (the request of a control request of the kind <c>can_use_tool</c>): the tool, the call, the input kept as it came, Claude's own
    /// questions, who asks and why, and what Claude Code suggests, kept as it came to be given back. Null without a
    /// tool's name. Everything it keeps outlives the document it was read from.
    /// </summary>
    private static StreamAsk? AskOf(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object || Text(root, "tool_name") is not { Length: > 0 } tool)
        {
            return null;
        }

        var input = root.TryGetProperty("input", out var given) && given.ValueKind == JsonValueKind.Object ? given.Clone() : NoInput;
        var about = Subject(input);
        var (key, whole) = SubjectMember(input);
        var suggested = root.TryGetProperty(SuggestionsMember, out var listed) && listed.ValueKind == JsonValueKind.Array && listed.GetArrayLength() > 0 ? listed.Clone() : default;
        return new StreamAsk(tool, Text(root, "tool_use_id"), about, input, tool == QuestionTool ? Questions(input) : [])
        {
            AboutCut = whole.Trim() != about || HoldsMore(tool, input, key),
            AboutDescribes = key is "description" or "title",
            AboutIsPath = key is "file_path" or "notebook_path" or "path",
            PathAsWritten = key is "file_path" or "notebook_path" or "path" ? whole : string.Empty,
            // A hook's question by the kind of its reason, or by the hook's event that only a hook's question names
            // (measured 2026-12-16: decision_reason_type "hook", decision_reason_hook_event "PreToolUse"). Either
            // makes it a hook's, so that no lasting yes is offered for it.
            HookAsks = Text(root, ReasonKindMember) == HookReasonKind || root.TryGetProperty(HookEventMember, out _),
            Reason = Text(root, ReasonMember),
            Suggestions = suggested.ValueKind == JsonValueKind.Array ? [.. suggested.EnumerateArray().Select(SuggestionOf)] : [],
            Suggested = suggested,
        };
    }

    /// <summary>The member of a question that holds what Claude Code suggests a yes could also allow.</summary>
    private const string SuggestionsMember = "permission_suggestions";

    /// <summary>The members of a question that say why it is asked: the reason's words, its kind, and for a hook the hook's event (measured 2026-12-16).</summary>
    private const string ReasonMember = "decision_reason";
    private const string ReasonKindMember = "decision_reason_type";
    private const string HookEventMember = "decision_reason_hook_event";

    /// <summary>The kind of reason of a question a hook forces.</summary>
    private const string HookReasonKind = "hook";

    /// <summary>The members a suggestion of each kind, and a rule of one, may have (measured 2026-12-16); any other member makes it <see cref="SuggestionKind.Unknown"/>.</summary>
    private static readonly string[] RulesMembers = ["type", "behavior", "destination", "rules"];
    private static readonly string[] ModeMembers = ["type", "mode", "destination"];
    private static readonly string[] DirectoriesMembers = ["type", "directories", "destination"];
    private static readonly string[] RuleMembers = ["toolName", "ruleContent"];

    /// <summary>
    /// One suggestion read down from its closed words. Of a kind, a place or a mode not known, one with a member its
    /// kind does not have, or one whose parts are missing or of another kind (rules that are no list, a rule without its
    /// tool or with a content that is no text, a rule that does not allow, no folder), the kind is
    /// <see cref="SuggestionKind.Unknown"/>: a window then offers no lasting yes at all (fail closed).
    /// </summary>
    private static AskSuggestion SuggestionOf(JsonElement entry)
    {
        var word = Text(entry, "type");
        var place = Text(entry, "destination") switch
        {
            "session" => SuggestionPlace.Session,
            "localSettings" => SuggestionPlace.LocalSettings,
            "projectSettings" => SuggestionPlace.ProjectSettings,
            "userSettings" => SuggestionPlace.UserSettings,
            _ => SuggestionPlace.Unknown,
        };
        var mode = Text(entry, "mode");
        List<AskRule> rules = [];
        var listed = entry.ValueKind == JsonValueKind.Object && entry.TryGetProperty("rules", out var found) ? found : default;
        var rulesWhole = listed.ValueKind == JsonValueKind.Array;
        if (rulesWhole)
        {
            foreach (var rule in listed.EnumerateArray())
            {
                var content = rule.ValueKind == JsonValueKind.Object && rule.TryGetProperty("ruleContent", out var given) ? given : default;
                if (!OnlyMembers(rule, RuleMembers) || Text(rule, "toolName") is not { Length: > 0 } tool
                    || content.ValueKind is not (JsonValueKind.Undefined or JsonValueKind.String))
                {
                    rulesWhole = false;
                    continue;
                }

                rules.Add(new AskRule(tool, content.ValueKind == JsonValueKind.String ? content.GetString() ?? string.Empty : string.Empty));
            }
        }

        var directories = Texts(entry, "directories");
        var kind = word switch
        {
            "addRules" when OnlyMembers(entry, RulesMembers) && Text(entry, "behavior") == "allow" && rules.Count > 0 && rulesWhole => SuggestionKind.AddRules,
            "setMode" when OnlyMembers(entry, ModeMembers) && mode.Length > 0 => SuggestionKind.SetMode,
            "addDirectories" when OnlyMembers(entry, DirectoriesMembers) && directories.Count > 0 && directories.Count == ListLength(entry, "directories") => SuggestionKind.AddDirectories,
            _ => SuggestionKind.Unknown,
        };
        return new AskSuggestion(place == SuggestionPlace.Unknown ? SuggestionKind.Unknown : kind, place, mode, rules, directories, word);
    }

    /// <summary>Whether <paramref name="element"/> is an object whose every member is one of <paramref name="allowed"/>.</summary>
    private static bool OnlyMembers(JsonElement element, string[] allowed) =>
        element.ValueKind == JsonValueKind.Object && element.EnumerateObject().All(member => allowed.Contains(member.Name, StringComparer.Ordinal));

    /// <summary>
    /// The longest line, in characters, that carries a question the window reads (SM-7.3): the former road refused a
    /// call over 1 MB, and the stream's host reads a line of any length whole, so a question has its bound here. A
    /// longer question is not read, and so answered no unasked (<see cref="NotReadWords"/>).
    /// </summary>
    public const int AskLimit = 1 << 20;

    /// <summary>
    /// Does once, on the reader's thread, what the window will do with a question later: writes the answers that hand
    /// the call back (and the suggestions, when they came) and reads every name and text of the input, which the
    /// explanation reads. A value that cannot be decoded throws here, so that the question is not read, never later
    /// on the window's thread at Explain or at a yes.
    /// </summary>
    private static void Proved(StreamAsk ask)
    {
        _ = AllowAnswer(ask.Input);
        if (ask.Suggested.ValueKind == JsonValueKind.Array)
        {
            _ = AllowWithSuggested(ask.Input, ask.Suggested);
        }

        ReadAll(ask.Input);
    }

    /// <summary>Reads every member's name and every text of <paramref name="element"/>, at every depth.</summary>
    private static void ReadAll(JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var member in element.EnumerateObject())
                {
                    _ = member.Name;
                    ReadAll(member.Value);
                }

                break;
            case JsonValueKind.Array:
                foreach (var item in element.EnumerateArray())
                {
                    ReadAll(item);
                }

                break;
            case JsonValueKind.String:
                _ = element.GetString();
                break;
        }
    }

    /// <summary>How many items a list holds; 0 for a key that is missing or holds no list.</summary>
    private static int ListLength(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var list) && list.ValueKind == JsonValueKind.Array ? list.GetArrayLength() : 0;

    /// <summary>The questions of a call of <see cref="QuestionTool"/>: each with its text, whether several choices may be taken, and its choices; one without a text is passed over.</summary>
    private static IReadOnlyList<AskQuestion> Questions(JsonElement input)
    {
        var questions = new List<AskQuestion>();
        if (!input.TryGetProperty("questions", out var list) || list.ValueKind != JsonValueKind.Array)
        {
            return questions;
        }

        foreach (var asked in list.EnumerateArray())
        {
            if (Text(asked, "question") is not { Length: > 0 } text)
            {
                continue;
            }

            var choices = new List<AskChoice>();
            if (asked.TryGetProperty("options", out var options) && options.ValueKind == JsonValueKind.Array)
            {
                foreach (var option in options.EnumerateArray())
                {
                    if (Text(option, "label") is { Length: > 0 } label)
                    {
                        choices.Add(new AskChoice(label, Text(option, "description")));
                    }
                }
            }

            questions.Add(new AskQuestion(text, Flag(asked, "multiSelect"), choices));
        }

        return questions;
    }

    /// <summary>
    /// One line of the stream, read down; <see cref="StreamLine.Nothing"/> for what is no JSON object, and for a line
    /// in which a value is of another kind than the reader takes it for (a count that is no number, a text cut in the
    /// middle of a character): a line that is not understood is passed over, never thrown on, since a window reads
    /// the stream on a thread where an exception would end it with the conversation.
    /// </summary>
    public static StreamLine Read(string line)
    {
        try
        {
            return ReadDown(line);
        }
        catch (InvalidOperationException)
        {
            return StreamLine.Nothing;
        }
    }

    private static StreamLine ReadDown(string line)
    {
        JsonDocument document;
        try
        {
            // To the one depth of a question (AskDepth): a question on the stream holds the call's input, and one nested
            // deeper than the reader's default would not be read at all, so never answered.
            document = JsonDocument.Parse(line, new JsonDocumentOptions { MaxDepth = AskDepth });
        }
        catch (JsonException)
        {
            return StreamLine.Nothing;
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return StreamLine.Nothing;
            }

            var type = Text(root, "type");
            var subtype = Text(root, "subtype");
            var worker = root.TryGetProperty("parent_tool_use_id", out var parent) && parent.ValueKind == JsonValueKind.String;
            switch (type)
            {
                case "system" when subtype == "init":
                    return StreamLine.Nothing with
                    {
                        Parts = [new(StreamKind.Started, string.Empty, string.Empty, false)],
                        Version = Text(root, "claude_code_version"),
                        Mode = Text(root, "permissionMode"),
                        Session = Text(root, "session_id"),
                        Commands = Names(Texts(root, "slash_commands")),
                        Model = Text(root, "model"),
                        MessageStates = Texts(root, "capabilities").Contains(LifecycleCapability),
                    };
                case "system" when subtype == "status":
                    return StreamLine.Nothing with { Parts = [new(StreamKind.Note, subtype, string.Empty, false)], Status = Text(root, "status"), Mode = Text(root, "permissionMode") };
                case "system" when subtype == TasksChanged:
                    return StreamLine.Nothing with { Parts = [new(StreamKind.Note, subtype, string.Empty, false)], Tasks = Tasks(root) };
                case "system":
                    return StreamLine.Nothing with { Parts = [new(StreamKind.Note, subtype, string.Empty, false)] };
                case "rate_limit_event":
                // The conversation was emptied and a new session begins (the slash command /clear, measured 2026-11-17):
                // the start line that follows names the new session.
                case "conversation_reset":
                    return StreamLine.Nothing with { Parts = [new(StreamKind.Note, type, string.Empty, false)] };
                case "assistant":
                    return StreamLine.Nothing with { Parts = Blocks(root, true, MessageOrigin.None), FromWorker = worker };
                case "user":
                    var origin = OriginOf(root);
                    return StreamLine.Nothing with { Parts = Blocks(root, false, origin), FromWorker = worker, MessageId = Text(root, "uuid"), Origin = origin };
                case LifecycleLine:
                    var state = Text(root, "state");
                    return StreamLine.Nothing with
                    {
                        Parts = [new(StreamKind.Lifecycle, state, string.Empty, false) { MessageId = Text(root, "command_uuid"), State = StateOf(state), Idle = Flag(root, "idle") }],
                    };
                case "result":
                    return StreamLine.Nothing with
                    {
                        Parts = [new(StreamKind.Ended, Text(root, "result"), string.Empty, Flag(root, "is_error"))],
                        Failed = Flag(root, "is_error"),
                        Terminal = Text(root, "terminal_reason"),
                        Denials = root.TryGetProperty("permission_denials", out var denials) && denials.ValueKind == JsonValueKind.Array ? denials.GetArrayLength() : 0,
                        Queued = Count(root, "queued_turn_count"),
                        QueuedCounted = IsCount(root, "queued_turn_count"),
                        Turns = Count(root, "num_turns"),
                        Answered = Texts(root, "user_message_uuids"),
                    };
                case "control_request" when root.TryGetProperty("request", out var request) && Text(request, "subtype") == AskRequest:
                    // A question of Claude Code's on the stream itself (SM-7.3): its id is what the answer carries, so it
                    // is read first, and a question that does not read is still a question, answered no unasked.
                    var requestId = Text(root, "request_id");
                    StreamAsk? ask;
                    try
                    {
                        // Over its bound a question is not read (the host reads a line of any length whole); one read
                        // is proved now, on the reader's thread, for everything the window will do with it later.
                        ask = line.Length > AskLimit ? null : AskOf(request);
                        if (ask is not null)
                        {
                            Proved(ask);
                        }
                    }
                    catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
                    {
                        // A value that cannot be decoded, such as a lone half of a character's pair in a text: the
                        // question cannot be shown or answered, so it is not read.
                        ask = null;
                    }

                    return requestId.Length == 0
                        ? StreamLine.Nothing with { Parts = [new(StreamKind.Unknown, type, string.Empty, false)] }
                        : StreamLine.Nothing with { Parts = [new(StreamKind.Asked, requestId, ask?.Tool ?? string.Empty, false)], Ask = ask };
                case WithdrawLine when Text(root, "request_id") is { Length: > 0 } withdrawn:
                    return StreamLine.Nothing with { Parts = [new(StreamKind.AskWithdrawn, withdrawn, string.Empty, false)] };
                case "control_response":
                    var failed = !(root.TryGetProperty("response", out var response) && Text(response, "subtype") == "success");
                    // The answer to the request a host sends first (InitializeLine) names the permission mode in
                    // force and Claude Code's version, before any message, and the models with their efforts. It
                    // also names the account: never read.
                    var told = root.TryGetProperty("response", out var answered) && answered.ValueKind == JsonValueKind.Object && answered.TryGetProperty("response", out var inner) ? inner : default;
                    return StreamLine.Nothing with
                    {
                        Parts = [new(StreamKind.Control, answered.ValueKind == JsonValueKind.Object ? Text(answered, "request_id") : string.Empty, string.Empty, failed)],
                        Failed = failed,
                        Mode = Text(told, "current_permission_mode"),
                        Version = Text(told, "claude_code_version"),
                        Models = ModelsOf(told),
                        Commands = CommandsOf(told),
                        // The answer to an interrupt: the messages that still wait, and those it cancelled.
                        StillQueued = Texts(told, "still_queued"),
                        StillQueuedListed = IsList(told, "still_queued"),
                        Cancelled = Texts(told, "cancelled"),
                    };
                case "stream_event":
                    var piece = root.TryGetProperty("event", out var happened) && happened.TryGetProperty("delta", out var delta) ? Text(delta, "text") : string.Empty;
                    return StreamLine.Nothing with { Parts = [new(StreamKind.Delta, piece, string.Empty, false)], FromWorker = worker };
                default:
                    return StreamLine.Nothing with { Parts = [new(StreamKind.Unknown, type, string.Empty, false)] };
            }
        }
    }

    /// <summary>A line's shape with no value in it, for the record of what the stream looks like; null for what is no JSON object.</summary>
    public static StreamShape? ShapeOf(string line)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(line);
        }
        catch (JsonException)
        {
            return null;
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            var type = Text(root, "type");
            var name = type switch
            {
                "system" or "result" => type + "/" + Text(root, "subtype"),
                "stream_event" => type + "/" + (root.TryGetProperty("event", out var happened) ? Text(happened, "type") : string.Empty),
                "control_response" => type + "/" + (root.TryGetProperty("response", out var response) ? Text(response, "subtype") : string.Empty),
                _ => type,
            };
            var blocks = new SortedDictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
            if (root.TryGetProperty("message", out var message) && message.ValueKind == JsonValueKind.Object
                && message.TryGetProperty("content", out var content) && content.ValueKind == JsonValueKind.Array)
            {
                foreach (var block in content.EnumerateArray().Where(block => block.ValueKind == JsonValueKind.Object))
                {
                    blocks[Text(block, "type")] = Keys(block);
                }
            }

            return new StreamShape(name, Keys(root), blocks);
        }
    }

    /// <param name="origin">A user line's origin (<see cref="OriginOf"/>), by which a notice of Claude Code's is told from a message; none for an assistant's line.</param>
    private static List<StreamPart> Blocks(JsonElement root, bool assistant, MessageOrigin origin)
    {
        var parts = new List<StreamPart>();
        if (!root.TryGetProperty("message", out var message) || message.ValueKind != JsonValueKind.Object
            || !message.TryGetProperty("content", out var content))
        {
            return parts;
        }

        // A user line whose content is one text, or a replayed one whose content is a list of texts alone, read as one
        // text with the texts joined by a line break: a Claude Code may give the host's message back so (none recorded
        // does), and without the states the message is found by its text.
        var replayedTexts = !assistant && content.ValueKind == JsonValueKind.Array && Flag(root, "isReplay") && !Flag(root, "isSynthetic")
            ? TextsAlone(content)
            : null;
        if (content.ValueKind == JsonValueKind.String || replayedTexts is not null)
        {
            // Marked as a replay: the host's own message come back, what a slash command printed, in Claude Code's tag,
            // or the notice of a background task that ended. Any other: a note of Claude Code's in the user's place
            // (the summary a compaction leaves), which is no message.
            var said = replayedTexts ?? content.GetString() ?? string.Empty;
            if (!Flag(root, "isReplay") || Flag(root, "isSynthetic"))
            {
                parts.Add(new(StreamKind.Note, UserText, string.Empty, false));
            }
            else if (origin == MessageOrigin.TaskNotification
                || (origin == MessageOrigin.None && said.TrimStart().StartsWith(TaskNoticeOpen, StringComparison.Ordinal)))
            {
                // Claude Code's notice of a background task, given to the model inside the turn after the next tool
                // result (2.1.334, the fixture background-mid-turn): never a message of the user's. The system line
                // task_notification before it has already changed the background work. Told by its origin, whatever
                // its text, since the window writes its messages with an origin of their own; by its tag on a line
                // that names no origin.
                parts.Add(new(StreamKind.Note, TaskNoticeText, string.Empty, false));
            }
            else if (said.StartsWith(CommandOutputOpen, StringComparison.Ordinal))
            {
                var end = said.IndexOf(CommandOutputClose, StringComparison.Ordinal);
                parts.Add(new(StreamKind.CommandOutput, said[CommandOutputOpen.Length..(end < 0 ? said.Length : end)].Trim(), string.Empty, false));
            }
            else if (Tagged(said, CommandNameOpen, CommandNameClose) is { Length: > 0 } command)
            {
                // A command that runs the model, taken up: its own line is Claude Code's tags, never shown as they came.
                var arguments = Tagged(said, CommandArgsOpen, CommandArgsClose) ?? string.Empty;
                parts.Add(new(StreamKind.Command, arguments.Trim().Length > 0 ? command.Trim() + " " + arguments.Trim() : command.Trim(), string.Empty, false));
            }
            else
            {
                parts.Add(new(StreamKind.Message, said, string.Empty, false));
            }

            return parts;
        }

        if (content.ValueKind != JsonValueKind.Array)
        {
            return parts;
        }

        // A text of the assistant's that is the service's error and no reply (a model that does not exist).
        var failure = assistant && Flag(root, "is_api_error_message");
        foreach (var block in content.EnumerateArray().Where(block => block.ValueKind == JsonValueKind.Object))
        {
            parts.Add(Text(block, "type") switch
            {
                "text" when assistant => new(StreamKind.Text, Text(block, "text"), string.Empty, failure),
                "text" => new(StreamKind.Note, UserText, string.Empty, false),
                "thinking" => new(StreamKind.Thinking, Text(block, "thinking"), string.Empty, false),
                "tool_use" => new(StreamKind.ToolCall, string.Empty, Text(block, "name"), false) { Call = Text(block, "id"), About = block.TryGetProperty("input", out var input) ? Subject(input) : string.Empty },
                "tool_result" => Result(block),
                var other => new(StreamKind.Unknown, other, string.Empty, false),
            });
        }

        return parts;
    }

    /// <summary>The texts of a list of blocks that are all texts, joined by a line break; null when the list is empty or holds a block of another kind.</summary>
    private static string? TextsAlone(JsonElement content)
    {
        var texts = new List<string>();
        foreach (var block in content.EnumerateArray())
        {
            if (block.ValueKind != JsonValueKind.Object || Text(block, "type") != "text")
            {
                return null;
            }

            texts.Add(Text(block, "text"));
        }

        return texts.Count == 0 ? null : string.Join("\n", texts);
    }

    /// <summary>The subtype of the note that lists the work in the background.</summary>
    private const string TasksChanged = "background_tasks_changed";

    // ---- The states of a message the host wrote with an id (docs/axChatCloud/stream-mode.md SM-5.10) ----

    /// <summary>The type of Claude Code's line that tells a message's state by its id.</summary>
    private const string LifecycleLine = "command_lifecycle";

    /// <summary>The subtype of a control request of Claude Code's that asks the host before a tool call (<see cref="StreamKind.Asked"/>).</summary>
    private const string AskRequest = "can_use_tool";

    /// <summary>The type of Claude Code's line that takes back a request it made (<see cref="StreamKind.AskWithdrawn"/>).</summary>
    private const string WithdrawLine = "control_cancel_request";

    /// <summary>The capability the start line names when Claude Code tells each message's state (<see cref="StreamLine.MessageStates"/>).</summary>
    public const string LifecycleCapability = "msg_lifecycle_v1";

    /// <summary>The capabilities of the start line this reader reads: what a recording keeps of the list (tools/ClaudeProbe's maker).</summary>
    public static readonly IReadOnlyList<string> CapabilitiesRead = [LifecycleCapability];

    /// <summary>The origin's kind of a person's message: the window's own, and the one it writes.</summary>
    private const string HumanOrigin = "human";

    /// <summary>The origin's kind of Claude Code's notice of a background task.</summary>
    private const string TaskNotificationOrigin = "task-notification";

    /// <summary>A user line's origin by its kind; <see cref="MessageOrigin.None"/> when it names none, or no kind as a text.</summary>
    private static MessageOrigin OriginOf(JsonElement root)
    {
        if (!root.TryGetProperty("origin", out var origin) || Text(origin, "kind") is not { Length: > 0 } kind)
        {
            return MessageOrigin.None;
        }

        return kind switch
        {
            HumanOrigin => MessageOrigin.Human,
            TaskNotificationOrigin => MessageOrigin.TaskNotification,
            _ => MessageOrigin.Other,
        };
    }

    /// <summary>A message's state by Claude Code's word for it; <see cref="MessageState.Unknown"/> for any other word.</summary>
    private static MessageState StateOf(string word) => word switch
    {
        "queued" => MessageState.Queued,
        "started" => MessageState.Started,
        "completed" => MessageState.Completed,
        "cancelled" => MessageState.Cancelled,
        "discarded" or "refused" => MessageState.NotRun,
        _ => MessageState.Unknown,
    };

    // What a note's text is for the notes a model acts on (a StreamKind.Note carries Claude Code's own word for it).

    /// <summary>The note that says what Claude Code does beside a turn (<see cref="StreamLine.Status"/>) or names the permission mode now in force.</summary>
    public const string StatusNote = "status";

    /// <summary>The note that marks where a compaction cut the conversation.</summary>
    public const string CompactedNote = "compact_boundary";

    /// <summary>The note that says the conversation was emptied and a new session begins (<c>/clear</c>).</summary>
    public const string ClearedNote = "conversation_reset";

    /// <summary>The <see cref="StreamLine.Status"/> of a status note while Claude Code shortens the conversation.</summary>
    public const string CompactingStatus = "compacting";

    /// <summary>The text of the note that stands for a line of the user's that is no message of theirs.</summary>
    public const string UserText = "user text";

    /// <summary>The text of the note that stands for Claude Code's notice of a background task, replayed in the user's place: no message of theirs.</summary>
    public const string TaskNoticeText = "task notice";

    /// <summary>Claude Code's tag that opens the notice of a background task, when it comes back in the user's place.</summary>
    private const string TaskNoticeOpen = "<task-notification>";

    /// <summary>Claude Code's tag around what a slash command printed, when that comes back in the user's place.</summary>
    private const string CommandOutputOpen = "<local-command-stdout>";
    private const string CommandOutputClose = "</local-command-stdout>";

    /// <summary>
    /// Claude Code's tags around a command that runs the model, when its own line comes back:
    /// <c>&lt;command-message&gt;probe-greet&lt;/command-message&gt;\n&lt;command-name&gt;/probe-greet&lt;/command-name&gt;</c>
    /// (2.1.332, the fixture custom-command), with its arguments in a third tag of their own when it has any.
    /// </summary>
    private const string CommandNameOpen = "<command-name>";
    private const string CommandNameClose = "</command-name>";
    private const string CommandArgsOpen = "<command-args>";
    private const string CommandArgsClose = "</command-args>";

    /// <summary>What stands between a tag and its end in a text; null when the tag is not there.</summary>
    private static string? Tagged(string text, string open, string close)
    {
        var start = text.IndexOf(open, StringComparison.Ordinal);
        if (start < 0)
        {
            return null;
        }

        start += open.Length;
        var end = text.IndexOf(close, start, StringComparison.Ordinal);
        return end < 0 ? null : text[start..end];
    }

    private static bool OneWord(string text) => !text.Any(c => char.IsWhiteSpace(c) || char.IsControl(c));

    /// <summary>The models of the first request's answer: each with a name Claude Code takes; the efforts are the texts of its list.</summary>
    private static IReadOnlyList<StreamModelChoice> ModelsOf(JsonElement told)
    {
        if (told.ValueKind != JsonValueKind.Object || !told.TryGetProperty("models", out var list) || list.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        var models = new List<StreamModelChoice>();
        foreach (var model in list.EnumerateArray())
        {
            // A name or a level is sent back after its slash command as one word: one with a space or a control
            // character in it could add a word of its own, and is passed over.
            if (Text(model, "value") is { Length: > 0 } value && OneWord(value))
            {
                models.Add(new(value, Text(model, "displayName"), Text(model, "description"), [.. Texts(model, "supportedEffortLevels").Where(OneWord)]));
            }
        }

        return models;
    }

    /// <summary>The names of the slash commands the first request's answer lists, each an object with its name; without the slash.</summary>
    private static IReadOnlyList<string> CommandsOf(JsonElement told)
    {
        if (told.ValueKind != JsonValueKind.Object || !told.TryGetProperty("commands", out var list) || list.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        var names = new List<string>();
        foreach (var command in list.EnumerateArray())
        {
            if (command.ValueKind == JsonValueKind.Object && Text(command, "name") is { Length: > 0 } name)
            {
                names.Add(name);
            }
        }

        return Names(names);
    }

    /// <summary>Command names without a slash in front, empty ones left out.</summary>
    private static IReadOnlyList<string> Names(IEnumerable<string> names) =>
        [.. names.Select(name => name.TrimStart('/')).Where(name => name.Length > 0)];

    /// <summary>
    /// The members of a tool's input that say what a call is about, in the order they are looked for: a command
    /// before its description, a file before a pattern's folder. The first that is there with a text is taken.
    /// </summary>
    private static readonly string[] SubjectKeys = ["command", "file_path", "notebook_path", "pattern", "url", "query", "description", "skill", "title", "path", "prompt"];

    /// <summary>What a tool call is about: the first of <see cref="SubjectKeys"/> its input holds, its first line, 200 characters at most.</summary>
    private static string Subject(JsonElement input)
    {
        // The first line that holds something: a command that begins with a line break is still named by its start
        // (otherwise its title would name nothing, and say nothing of more).
        var first = FirstLine(SubjectMember(input).Whole.TrimStart());
        return first.Length > 200 ? first[..200] : first;
    }

    /// <summary>The member <see cref="Subject"/> is taken from, by its name, and its whole text, all its lines; both empty when the input holds none.</summary>
    private static (string Key, string Whole) SubjectMember(JsonElement input)
    {
        foreach (var key in SubjectKeys)
        {
            if (Text(input, key) is { Length: > 0 } value && value.Trim().Length > 0)
            {
                return (key, value);
            }
        }

        return (string.Empty, string.Empty);
    }

    /// <summary>
    /// Whether a call's input holds more to read than the member its title names: another member with a text, a list
    /// or an object in it (a file's content, an edit's old and new text, a query for a server's tool). Claude's own
    /// description of a call is no part of what runs and does not count; numbers and switches do not either. One of
    /// Claude Code's own tools that is named by its file (Write, Edit, Read) says by its name what happens to the
    /// file, and the words of more are kept for where they tell something: said at every write, they would no
    /// longer be heard at the command that was cut.
    /// </summary>
    private static bool HoldsMore(string tool, JsonElement input, string subjectKey)
    {
        if (input.ValueKind != JsonValueKind.Object
            || (subjectKey is "file_path" or "notebook_path" && !tool.StartsWith("mcp__", StringComparison.Ordinal)))
        {
            return false;
        }

        foreach (var member in input.EnumerateObject())
        {
            if (member.Name == subjectKey || member.Name == "description")
            {
                continue;
            }

            if (member.Value.ValueKind is JsonValueKind.Array or JsonValueKind.Object
                || (member.Value.ValueKind == JsonValueKind.String && member.Value.GetString() is { Length: > 0 }))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>A tool's result: whose call it answers, whether it failed, the first line of what it gave back when it did, and all of what it gave back (<see cref="StreamPart.Output"/>).</summary>
    private static StreamPart Result(JsonElement block)
    {
        var failed = Flag(block, "is_error");
        var said = string.Empty;
        if (block.TryGetProperty("content", out var content))
        {
            // A text, or blocks of which the texts are read one under the other (an image's block has none).
            said = content.ValueKind == JsonValueKind.String
                ? content.GetString() ?? string.Empty
                : content.ValueKind == JsonValueKind.Array
                    ? string.Join("\n", content.EnumerateArray().Select(part => Text(part, "text")).Where(text => text.Length > 0))
                    : string.Empty;
        }

        // Words meant for the model alone, when the user refused or interrupted the call, also with the user's own words
        // after them (a plan sent back for more planning among them): the user knows, and is not told again. Only on
        // a result that failed, as each of these is (the fixtures denied and interrupt): a call that went well and
        // printed a text that begins with the same words is shown like any other.
        if (failed && (said.StartsWith(NotProceeding, StringComparison.Ordinal) || said.StartsWith(RefusedWords, StringComparison.Ordinal)
            || said.StartsWith(KeepPlanningWords, StringComparison.Ordinal)))
        {
            said = string.Empty;
        }

        return new(StreamKind.ToolResult, failed ? FirstLine(said) : string.Empty, string.Empty, failed) { Call = Text(block, "tool_use_id"), Output = said };
    }

    /// <summary>
    /// Whether an error's words ask the user to sign in: they name Claude Code's sign-in command, as its errors for a
    /// lapsed or missing sign-in do ("Please run /login"; not recorded over the stream, since signing out would be
    /// needed to record it: the words are the screen's, docs/axChatCloud/stream-mode.md SM-6.2).
    /// </summary>
    public static bool AsksToSignIn(string error) =>
        error.Contains(Transcript.ClaudeCodeTexts.CommandStart + Transcript.ClaudeCodeTexts.LoginCommandName, StringComparison.Ordinal);

    /// <summary>What a host's permission tool tells Claude when the user refuses a call (<see cref="DenyAnswer"/>): words for the model, which a reader of the stream does not show the user again.</summary>
    public const string RefusedWords = "The user refused this tool call.";

    /// <summary>
    /// What Claude is told when the user refuses a call and says why (docs/axChatCloud/stream-mode.md SM-7.4, the answer
    /// "No, and tell Claude why"): <see cref="RefusedWords"/>, then the user's own words, which come back to Claude as
    /// the refused call's result (measured 2026-11-26: Claude reads them).
    /// </summary>
    public static string RefusedWithWords(string words) => RefusedWords + " The user says: " + words.Trim();

    /// <summary>How Claude Code's own result of a call the user interrupted or refused begins (the fixture interrupt); the rest tells the model to stop and wait.</summary>
    private const string NotProceeding = "The user doesn't want to proceed with this tool use.";

    /// <summary>How the end line's text begins for a message that a UserPromptSubmit hook blocked (the fixture prompt-blocked, 2.1.334); the hook's reason follows.</summary>
    private const string BlockedByHook = "UserPromptSubmit operation blocked by hook:";

    /// <summary>What follows the hook's reason in that text: the message itself, written out again.</summary>
    private const string BlockedPrompt = "Original prompt:";

    /// <summary>
    /// The reason a hook gave for blocking the user's message, from the text of an end line
    /// (<see cref="StreamKind.Ended"/>): empty when the hook gave none, null when the end is no such end. Claude Code
    /// ends a blocked message well, with no turn of the model's, and tells it completed (the fixture prompt-blocked):
    /// this text alone says that Claude never read it. The message written out again after the reason is left out.
    /// </summary>
    public static string? BlockedReason(string ended)
    {
        if (!ended.StartsWith(BlockedByHook, StringComparison.Ordinal))
        {
            return null;
        }

        var reason = ended[BlockedByHook.Length..];
        var prompt = reason.IndexOf(BlockedPrompt, StringComparison.Ordinal);
        reason = prompt < 0 ? reason : reason[..prompt];
        return string.Join(" ", reason.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }

    private static string FirstLine(string text)
    {
        var end = text.IndexOfAny(['\r', '\n']);
        return (end < 0 ? text : text[..end]).Trim();
    }

    /// <summary>Everything the note lists as running in the background; a task without an id or a kind is passed over.</summary>
    private static IReadOnlyList<StreamTask> Tasks(JsonElement root)
    {
        var tasks = new List<StreamTask>();
        if (!root.TryGetProperty("tasks", out var list) || list.ValueKind != JsonValueKind.Array)
        {
            return tasks;
        }

        foreach (var task in list.EnumerateArray().Where(task => task.ValueKind == JsonValueKind.Object))
        {
            var kind = Text(task, "task_type");
            if (kind.Length > 0)
            {
                tasks.Add(new(Text(task, "id"), kind, Text(task, "description"), Text(task, "subagent_type")));
            }
        }

        return tasks;
    }

    /// <summary>
    /// The permission mode in the words Claude Code's interactive mode line has for it ("manual mode on",
    /// "accept edits on"), which the window has always said; a mode not known here by its own name, and nothing for
    /// no name.
    /// </summary>
    public static string? ModeWords(string mode) => mode switch
    {
        "" => null,
        ManualMode => "manual mode on",
        AcceptEditsMode => "accept edits on",
        PlanMode => "plan mode on",
        AutoMode => "auto mode on",
        BypassPermissionsMode => "bypass permissions on",
        _ => mode + " mode on",
    };

    /// <summary>Claude Code's name of the manual mode, which asks before each tool call that needs the user's word.</summary>
    public const string ManualMode = "default";

    /// <summary>Claude Code's name of the mode in which it allows the edits of files without asking (measured: what it suggests for a Write or an Edit in the folder).</summary>
    public const string AcceptEditsMode = "acceptEdits";

    /// <summary>Claude Code's name of plan mode, which a typed /plan sets over the stream (axChatCloud FR-16.7).</summary>
    public const string PlanMode = "plan";

    /// <summary>Claude Code's name of auto mode, which a yes to a plan may set (SM-7.7).</summary>
    public const string AutoMode = "auto";

    /// <summary>Claude Code's name of the mode that asks nothing; the window never asks for it (<see cref="NextMode"/>).</summary>
    public const string BypassPermissionsMode = "bypassPermissions";

    /// <summary>The permission modes every Claude Code has, in the order the interactive program's Shift+Tab goes through them.</summary>
    private static readonly string[] ModesOfEveryRun = [ManualMode, AcceptEditsMode, PlanMode];

    /// <summary>
    /// The mode after <paramref name="current"/> for a window's mode key (docs/axChatCloud/stream-mode.md SM-5.4), each
    /// by Claude Code's own name: the three modes every run has, in the interactive program's order, then each other
    /// mode this run has itself been in (<paramref name="seen"/>, in the order it was): the user's own settings or
    /// arguments put the run there, so the key may come back to it. A mode the run was never in is never asked for,
    /// so the key does not reach the mode that asks nothing unless the user started Claude Code with it. From a mode
    /// that is not in the round, the first.
    /// </summary>
    public static string NextMode(string current, IEnumerable<string> seen)
    {
        List<string> round = [.. ModesOfEveryRun, .. seen.Where(mode => mode.Length > 0 && !ModesOfEveryRun.Contains(mode)).Distinct()];
        return round[(round.IndexOf(current) + 1) % round.Count];
    }

    /// <summary>How the <see cref="StreamLine.Terminal"/> of an end line begins when the user's interrupt ended the turn (measured: <c>aborted_tools</c>, the fixture interrupt).</summary>
    private const string AbortedTerminal = "aborted";

    /// <summary>Whether an end line is the end of a turn the user interrupted (<see cref="InterruptLine"/>).</summary>
    public static bool Interrupted(StreamLine end) => end.Failed && end.Terminal.StartsWith(AbortedTerminal, StringComparison.Ordinal);

    private static string Text(JsonElement element, string name) => AxKit.Core.JsonElements.GetString(element, name) ?? string.Empty;

    private static bool Flag(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.True;

    /// <summary>
    /// A count, or 0 for a key that is missing or holds no whole number. The value's kind is asked first: the reader's
    /// own TryGetInt32 throws on a null or a text, and a turn's end line with a count of null would otherwise be passed
    /// over whole, and the turn would never end.
    /// </summary>
    private static int Count(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var count) ? count : 0;

    /// <summary>Whether the key holds a whole number that is no less than 0: a count that says something, which a missing or null count does not (<see cref="Count"/> reads both as 0).</summary>
    private static bool IsCount(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var count) && count >= 0;

    /// <summary>Whether the key holds a list (empty or not), on an object.</summary>
    private static bool IsList(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var list) && list.ValueKind == JsonValueKind.Array;

    /// <summary>The texts of a list of texts; empty for a key that is missing or holds something else.</summary>
    private static IReadOnlyList<string> Texts(JsonElement element, string name)
    {
        if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(name, out var list) || list.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        var texts = new List<string>();
        foreach (var item in list.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.String && item.GetString() is { Length: > 0 } text)
            {
                texts.Add(text);
            }
        }

        return texts;
    }

    private static List<string> Keys(JsonElement element) =>
        [.. element.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal)];

    /// <summary>
    /// One JSON object as a line. Written with the encoder that escapes only what JSON itself asks for: the default one
    /// writes every character outside ASCII, and a quote mark, an angle bracket, an ampersand and a plus sign, as six
    /// characters each, so that the answer that hands a large call's input back would grow past the frame's limit and
    /// the user's yes would come back as "the window could not be reached". A line here goes to Claude Code's input or
    /// over a pipe between axKit's own processes, never into a page.
    /// </summary>
    private static string Json(Action<Utf8JsonWriter> write)
    {
        using var buffer = new MemoryStream();
        using (var writer = new Utf8JsonWriter(buffer, new JsonWriterOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping, MaxDepth = AskDepth }))
        {
            writer.WriteStartObject();
            write(writer);
            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(buffer.ToArray());
    }
}
