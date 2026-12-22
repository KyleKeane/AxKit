using AxChatCloud.Core.Transcript;

namespace AxChatCloud.Core.Streaming;

/// <summary>What Actions, Clear the conversation does when it is chosen (docs/axChatCloud/SPEC.md FR-2.13).</summary>
public enum ClearStep
{
    /// <summary>Claude Code is not running: refused, as a message is.</summary>
    Stopped,

    /// <summary>Something waits on the user's answer: refused, as a message is, since nothing is written to Claude Code then (FR-2.10).</summary>
    Asked,

    /// <summary>Claude is idle: the clear goes at once, as a typed <c>/clear</c> and Enter.</summary>
    Now,

    /// <summary>A turn runs: the clear waits for its end, so that the turn's last text is not cut off.</summary>
    Waits,
}

/// <summary>
/// Clear the conversation (SPEC.md FR-2.13): the window's command for Claude Code's <c>/clear</c>, sent by the same
/// way as the typed command. Chosen while a turn runs (by the user, or through axKit Tools after the user's yes, the
/// turn that asked for it being the one that runs), it waits for the turn's end and its Done, and then goes.
/// </summary>
public static class ConversationClear
{
    /// <summary>What the command writes, the slash command typed whole (stream-mode.md SM-5.5, SM-8.4); its name is the "clear" entry of <see cref="SlashCommands"/>, the one place of it.</summary>
    public static readonly string Command = "/" + SlashCommands.All.Single(command => command.Name == "clear").Name;

    /// <summary>Said when the command waits for the turn's end, and again when it is chosen while it waits.</summary>
    public const string WaitsWords = "The conversation is cleared when Claude is done";

    /// <summary>Why a clear that waited is dropped: the run of Claude Code it waited on ended.</summary>
    public const string DroppedStopped = "Claude stopped";

    /// <summary>Why a clear that waited is dropped: the user sent a message, which the clear would take away at that message's own end.</summary>
    public const string DroppedByMessage = "you sent a message";

    /// <summary>Why a clear that waited is dropped: the user interrupted the turn it waited on, whose last text it was to come after.</summary>
    public const string DroppedByInterrupt = "you interrupted Claude";

    /// <summary>The line of the conversation when a clear that waits is dropped, with why (one of the three above): nothing was cleared.</summary>
    public static string DroppedLine(string why) => "Clear the conversation waited for Claude to finish, and is dropped: " + why + ". Nothing was cleared.";

    /// <summary>
    /// Whether a message the user sends while a clear waits takes its place without a line: the typed command itself.
    /// Every other message drops the waiting clear with its line (<see cref="DroppedByMessage"/>).
    /// </summary>
    public static bool TakesItsPlace(string message) => message.Trim() == Command;

    /// <summary>What the command does now: refused while Claude is stopped or something waits on the user, at once while Claude is idle, after the turn while one runs.</summary>
    public static ClearStep At(bool running, bool asked, bool working) =>
        !running ? ClearStep.Stopped
        : asked ? ClearStep.Asked
        : working ? ClearStep.Waits
        : ClearStep.Now;

    /// <summary>
    /// Whether a clear that waits goes now: Claude runs, works no more, asks nothing, and the turn's Done is not owed
    /// any more (<paramref name="doneOwed"/>), so that the turn's last text is said in full before the cleared line.
    /// </summary>
    public static bool Due(bool running, bool asked, bool working, bool doneOwed) =>
        At(running, asked, working) == ClearStep.Now && !doneOwed;
}
