namespace AxChatCloud.Core.Record;

/// <summary>
/// What an entry of an agent program's record is, reduced to the six kinds axChatCloud shows of an older conversation
/// (docs/axChatCloud/stream-mode.md SM-14.8; <c>StreamModel.ShowOlder</c>, <c>ConversationChoice.FirstWordsOf</c>).
/// Neutral: a program's own reader (for Claude Code, <c>ClaudeCodeTranscript</c>) maps its file to these kinds, every
/// other entry to Other, and everything after it reads only them.
/// </summary>
public enum RecordKind
{
    /// <summary>A message the user wrote that opens a turn, typed or queued, with its text; or one with text the program started by itself.</summary>
    Prompt,

    /// <summary>A tool's result: the call it answers and whether it failed, never its text.</summary>
    ToolResult,

    /// <summary>The user interrupted the turn.</summary>
    Interrupt,

    /// <summary>One block of text of a reply, with its source as the model wrote it.</summary>
    ReplyText,

    /// <summary>One tool call: its id and the tool's name, never its input.</summary>
    ToolCall,

    /// <summary>A compaction began a new part of the record.</summary>
    CompactBoundary,

    /// <summary>
    /// Any other entry of a kind read: what the program wrote in the user's place (a command, a shell line, a
    /// notification, a compaction's summary, a turn it started itself), thinking, a turn's end, the queue, a block,
    /// subtype or operation not known, or an agent's own entry. Nothing of it is shown.
    /// </summary>
    Other,
}

/// <summary>Who started a prompt.</summary>
public enum PromptOrigin
{
    /// <summary>Not said, or not a prompt.</summary>
    None,

    /// <summary>The user typed it at the prompt.</summary>
    Typed,

    /// <summary>The user sent it while a turn ran, and it waited in the queue.</summary>
    Queued,

    /// <summary>The program started the turn by itself (a background task or agent that finished).</summary>
    SelfStarted,
}

/// <summary>
/// What a program's reader made of one line of its record, for the counters of the reader (SM-14.4 to SM-14.6): an
/// entry read, a line of a kind not read, a line that is no JSON object, or an entry of a kind read that lacked what
/// the table needs (no uuid, no message, no content, no operation), which is still returned, as Other or with a local
/// id, and counted against the reader (SM-14.6).
/// </summary>
public enum RecordLine
{
    /// <summary>An entry of a kind read, in a shape known: returned.</summary>
    Read,

    /// <summary>A line of a kind not read, or with no type: nothing returned and nothing of it made into a string.</summary>
    Skipped,

    /// <summary>Not one JSON object: nothing returned.</summary>
    NotJson,

    /// <summary>An entry of a kind read that lacked what the table needs: returned, and counted (SM-14.6).</summary>
    Unknown,
}

/// <summary>
/// One entry of the session file, reduced to what axChatCloud uses (SM-14.4, SM-14.8). Text is held in memory only: it is
/// never written to a log, a report, the diagnostics or a file, but for Export conversation, which the user asks for
/// (FR-3.8, SM-14.7).
/// <see cref="Id"/> is the entry's uuid, or a local id made from the line's offset when it has none (SM-14.5).
/// </summary>
public sealed record RecordEntry(
    RecordKind Kind, string Id,
    string? Text = null,             // a Prompt's text, a ReplyText's source
    string? ToolName = null, string? ToolUseId = null, bool IsError = false,
    PromptOrigin Origin = PromptOrigin.None,
    bool Sidechain = false);
