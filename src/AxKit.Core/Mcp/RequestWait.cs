namespace AxKit.Core.Mcp;

/// <summary>What a conversation window does with an AI assistant's request as it would be shown (<see cref="RequestWait.Arrives"/>).</summary>
public enum RequestArrival
{
    /// <summary>Shown in the message field's place at once, as every request was before 2026-12-20.</summary>
    Show,

    /// <summary>Not shown: it waits behind the message being typed, and its sound and its one sentence are heard.</summary>
    Waits,

    /// <summary>Another request waits already: this one is neither shown nor taken, so that nothing comes in front of the one that waits.</summary>
    Behind,
}

/// <summary>What showed a request that waited (<see cref="RequestWait.Show"/>): in both, nothing is sent and the field keeps its text.</summary>
public enum RequestShowing
{
    /// <summary>The message field's Enter (or Ctrl+Enter), consumed whole: no message, no command, no line to a shell.</summary>
    AtEnter,

    /// <summary>The window's key that reads what waits again (axChatCloud's F7 and Ctrl+Q).</summary>
    AtKey,
}

/// <summary>Why a request that waited unseen no longer waits (<see cref="RequestWait.End"/>), for the record: it is dropped unanswered, and nothing of it ran.</summary>
public enum RequestWaitEnd
{
    /// <summary>The program the window runs stopped and took its requests with it (axChatCloud's run of Claude Code, as a shown request goes then).</summary>
    Stopped,

    /// <summary>A sensitive window's door to axKit Tools closed (docs/axKit/mcp.md MC-4.6).</summary>
    DoorClosed,

    /// <summary>The window closed.</summary>
    WindowClosed,
}

/// <summary>
/// An AI assistant's request through axKit Tools (docs/axKit/mcp.md MC-7.3b) that would be shown in a conversation
/// window's message field's place while the user is typing a message there waits instead (the maintainer, 2026-12-20,
/// "Keep in 6.1", the same waiting question as Claude's in axChatCloud, SPEC.md D33, Arrival): the field keeps its
/// text, its caret and the focus, the request's own sound and one sentence of its kind are heard ("Automation request
/// waiting"), never interrupting, and it is shown when the user presses Enter in the field or the window's key that
/// reads what waits again; nothing is sent then, and nothing is owed a send after the answer (unlike Claude's
/// questions: a typed line in axTerminal is a command of a shell, and nothing runs that the user did not send himself,
/// root rule 11). The state and what each event makes of it, so that the windows hold no rule of their own: the window
/// tells it the facts (whether it is the axKit window in front, whether the message field has the focus, what the
/// field holds) and does what it answers. No time is part of any rule here. Nothing of a request's text, its command, a
/// path or what it would send is in any word it gives: the kind alone (<see cref="QuestionOpening.Kind"/>).
/// </summary>
public sealed class RequestWait
{
    /// <summary>A request waits behind the message and is not shown.</summary>
    public bool Waiting { get; private set; }

    /// <summary>
    /// A message is being typed (MC-7.3b), the one meaning of it in a conversation window: <paramref name="inFront"/>
    /// (the window is the axKit window in front), <paramref name="fieldActive"/> (the message field shows and has the
    /// focus) and <paramref name="field"/>, the field's text, holds more than blanks. A request waits behind it, and in
    /// axChatCloud a piece of Claude's reply that arrives then rings its bells (its SPEC.md FR-7.3c); the window reads
    /// the facts once, <c>ConversationForm.MessageBeingTyped</c>.
    /// </summary>
    public static bool Typing(bool inFront, bool fieldActive, string field) => inFront && fieldActive && field.Trim().Length > 0;

    /// <summary>
    /// A request would be shown now: it waits when a message is being typed (<paramref name="typing"/>, by
    /// <see cref="Typing"/>); it is shown otherwise: an empty field, a field that is not the active control, a window
    /// behind, as before. While one waits, another is <see cref="RequestArrival.Behind"/>: never shown or queued in front
    /// of it (the gate refuses a second request before this is asked, <c>McpRun.RequestWaits</c>; this holds it all the same).
    /// </summary>
    public RequestArrival Arrives(bool typing)
    {
        if (Waiting)
        {
            return RequestArrival.Behind;
        }

        if (!typing)
        {
            return RequestArrival.Show;
        }

        Waiting = true;
        return RequestArrival.Waits;
    }

    /// <summary>The user's Enter in the message field or the window's key (<see cref="RequestShowing"/>): true when a request waited and is to be shown now; false, and nothing changes, otherwise.</summary>
    public bool Show()
    {
        if (!Waiting)
        {
            return false;
        }

        Waiting = false;
        return true;
    }

    /// <summary>The request that waited is dropped unanswered (<see cref="RequestWaitEnd"/> says why, for the record): true when one waited, so that the window records its end; nothing waits afterwards in every case.</summary>
    public bool End()
    {
        var waited = Waiting;
        Waiting = false;
        return waited;
    }

    /// <summary>The kind's words, "Automation request" (<see cref="QuestionOpening.AutomationKind"/>, the one table).</summary>
    private static string KindWords => QuestionOpening.Kind(AskType.Automation, background: false);

    /// <summary>The one sentence heard when a request starts to wait, never interrupting: "Automation request waiting", built as the sentence of Claude's waiting questions is (axChatCloud's <c>QuestionWait.WaitingWords</c>). A first draft for the maintainer's ear.</summary>
    public static string WaitingWords => KindWords + " waiting";

    /// <summary>What the recent actions keep, and the log after <see cref="LogStart"/>, when a request that waited is shown: its kind and what showed it; nothing was sent.</summary>
    public static string ShownRecord(RequestShowing why) => KindWords + (why == RequestShowing.AtEnter
        ? " shown at Enter, nothing sent, the field kept"
        : " shown at the user's key, the field kept");

    /// <summary>What the recent actions keep, and the log after <see cref="LogStart"/>, when a request that waited unseen is dropped: its kind and why.</summary>
    public static string EndedRecord(RequestWaitEnd why) => KindWords + " waiting ended, not asked and not run: " + why switch
    {
        RequestWaitEnd.Stopped => "the program stopped",
        RequestWaitEnd.DoorClosed => "the door to axKit Tools closed",
        _ => "the window closed",
    };

    /// <summary>How each of the log's lines of a request that waits starts.</summary>
    public const string LogStart = "Request flow: ";
}
