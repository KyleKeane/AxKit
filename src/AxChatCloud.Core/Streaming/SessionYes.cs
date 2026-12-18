namespace AxChatCloud.Core.Streaming;

/// <summary>
/// The window's own yes for the session (docs/axChatCloud/stream-mode.md SM-7.4, SPEC.md FR-14.6; the maintainer's
/// decision of 2026-12-18): the questions the user answered with "Yes, and do not ask again in this session", where
/// Claude Code offered no lasting yes of its own, kept in the window's memory alone and written nowhere. The window holds
/// one and clears it with every end of Claude Code's process, so that it lasts exactly as long as the session it was
/// given in; Claude Code, Forget this session's remembered answers, clears it at once. Pure: the window asks
/// <see cref="Covers"/> before it shows a question, and answers a covered one yes by itself, saying so. Never logged.
/// </summary>
public sealed class SessionYes
{
    /// <summary>
    /// What a yes for the session is given for (<see cref="KeyOf"/>): the tool's name and, when a hook asks, the hook's
    /// reason exactly as it came, so that the yes covers that hook asking that about that tool and nothing else; without
    /// a hook, the tool's name alone, every use of it that Claude Code asks about without a hook. Compared ordinally.
    /// </summary>
    public sealed record Key(string Tool, bool HookAsks, string HookReason);

    private readonly HashSet<Key> _given = [];

    /// <summary>
    /// The key of a question: null for what is no tool call (a question of Claude's own, also one whose questions
    /// could not be read, a plan), which is never answered for the user.
    /// </summary>
    public static Key? KeyOf(StreamAsk ask) =>
        ask.IsQuestion || ask.Tool is ClaudeCodeStream.PlanTool or ClaudeCodeStream.QuestionTool ? null
        : new Key(ask.Tool, ask.HookAsks, ask.HookAsks ? ask.Reason : string.Empty);

    /// <summary>The yes for the session given to the question's key; whether it is new. A question with no key adds nothing.</summary>
    public bool Add(StreamAsk ask) => KeyOf(ask) is { } key && _given.Add(key);

    /// <summary>Whether a yes for the session was given to the question's key; never for what has no key.</summary>
    public bool Covers(StreamAsk ask) => KeyOf(ask) is { } key && _given.Contains(key);

    /// <summary>How many yeses for the session are remembered.</summary>
    public int Count => _given.Count;

    /// <summary>Every yes for the session forgotten; how many there were.</summary>
    public int Clear()
    {
        var count = _given.Count;
        _given.Clear();
        return count;
    }
}
