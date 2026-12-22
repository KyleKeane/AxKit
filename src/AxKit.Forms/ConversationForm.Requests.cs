using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Core.Mcp;
using AxKit.Core.Transcript;

namespace AxKit.Forms;

public abstract partial class ConversationForm
{
    // ---- an AI assistant's request that waits behind the message being typed (docs/axKit/mcp.md MC-7.3b) ----
    //
    // The maintainer, 2026-12-20, "Keep in 6.1": a request through axKit Tools that would take the message field's
    // place while the field is the active control of the window in front and holds text waits instead. The field keeps
    // its text, its caret and the focus; the request's own sound and "Automation request waiting" are heard, never
    // interrupting; Enter in the field, or the window's key that reads what waits again, shows it, and nothing is sent
    // then nor owed a send after the answer. The rule is Core's RequestWait; the window tells it the facts and does what
    // it answers. While it waits it is the list that waits to the gate (OfferedRequestHeld): nothing runs and nothing
    // more is asked through axKit Tools until the user has answered it. Nothing answers it but its own list, shown.

    /// <summary>Whether a request waits behind the message, and what each event makes of it (Core's rule).</summary>
    private readonly RequestWait _requestWait = new();

    /// <summary>The request that waits behind the message being typed, not shown; null otherwise.</summary>
    private OfferedRequest? _waitingRequest;

    /// <summary>An AI's request is a list in the control area, in the field's place (MC-7.3), unless it waits behind the message being typed (MC-7.3b); the field comes back with the focus when it is answered.</summary>
    protected override bool ShowOfferedRequest(OfferedRequest request) => RequestTakenToWait(request) || ShowRequestInArea(request, atKey: false);

    /// <summary>
    /// The request's list in the control area, the field hidden behind it; at its answer the field comes back with the
    /// focus, its text and its caret as they were. While the user reads the conversation it arrives without the focus
    /// (<see cref="QuestionStaysWithReader"/>; the maintainer, 2026-12-22), its kind and the focus key said, and he goes to
    /// it with that key; never so when his own key showed it (<paramref name="atKey"/>).
    /// </summary>
    private bool ShowRequestInArea(OfferedRequest request, bool atKey)
    {
        var beside = !atKey && QuestionStaysWithReader;
        var shown = ShowOfferedRequestIn(Area, request, () => Input.Visible = false, () =>
        {
            Input.Visible = !NoticeOpen;
            // The request arrived by itself: the Enter that answered it, pressed twice, must not send the field.
            FocusFieldByItself();
        }, atKey, besideReader: beside ? PlaceKeyText : null);
        if (shown)
        {
            MarkRequestShown();
        }

        if (shown && beside)
        {
            // Its words, said by the base, are said again as the window comes to the front until it is visited (OnActivated).
            _unvisited.LeftBeside(new BesideReaderWords(EventKind.AiAsksToRun, AskType.Automation, Background: false));
        }

        return shown;
    }

    /// <summary>To the gate a request that waits behind the message is the question that waits (MC-7.3): nothing runs and nothing more is asked until the user has answered it.</summary>
    protected override bool OfferedRequestHeld => _requestWait.Waiting;

    /// <summary>
    /// A message is being typed in this window now (MC-7.3b, Core's <see cref="RequestWait.Typing"/>): it is the axKit
    /// window in front, the message field shows and has the focus, and it holds more than blanks. The one reading of
    /// these facts: a request waits behind it, and axChatCloud rings the bells of a piece of Claude's reply then.
    /// </summary>
    protected bool MessageBeingTyped => RequestWait.Typing(BundleWindows.InFront() == Handle, Input.Visible && Input.Focused, Input.Text);

    /// <summary>
    /// A request as it would be shown now (MC-7.3b): true when the window takes it to wait behind the message being
    /// typed (Core's <see cref="RequestWait.Arrives"/> with <see cref="MessageBeingTyped"/>, in a window whose field it waits behind),
    /// and then its sound, the kind <see cref="EventKind.AiAsksToRun"/>'s as its showing would raise it, and one
    /// sentence of its kind alone, never interrupting and without the user's word, since nothing arrived in front of
    /// him; true too for a second request while one waits, which is dropped with a log line (the gate refuses it before,
    /// <c>McpRun.RequestWaits</c>). False when it is to be shown as before; nothing has happened then.
    /// </summary>
    protected bool RequestTakenToWait(OfferedRequest request)
    {
        switch (_requestWait.Arrives(RequestsWaitBehindField && MessageBeingTyped))
        {
            case RequestArrival.Show:
                return false;
            case RequestArrival.Behind:
                Log.Info(RequestWait.LogStart + "a second request came while one waited: it is not asked, and nothing of it ran");
                return true;
        }

        _waitingRequest = request;
        if (NoticeChime)
        {
            RequestSound(EventKind.AiAsksToRun);
        }

        Announce(EventKind.AiAsksToRun, RequestWait.WaitingWords, false);
        RecordRequestWait(RequestWait.WaitingWords);
        return true;
    }

    /// <summary>
    /// The request that waits behind the message is shown now, at the user's Enter in the field or the window's key
    /// that reads what waits again (<paramref name="why"/>): through <see cref="ShowRequestAtKey"/>, with the focus,
    /// no sound and not the user's word; the field keeps its text, unsent. Not while the control area or a notice is in
    /// use or a Windows dialog shows, nor where the window's <see cref="ShowRequestAtKey"/> declines (axChatCloud while
    /// Claude asks something of its own, which comes first); never in a run through axKit Tools, where a key of the
    /// user's is not. True when the key was taken (shown, or refused in a tool's run); false, and the caller goes on,
    /// when none waits or it cannot show now.
    /// </summary>
    protected bool ShowWaitingRequest(RequestShowing why)
    {
        if (_waitingRequest is not { } request || Area.Current is not null || NoticeOpen || DialogShowing)
        {
            return false;
        }

        if (ToolScope.State != ToolRunState.Outside)
        {
            // Only the user's own key shows it; a tool's run never reaches here past the gate, and is held all the same.
            return true;
        }

        if (!ShowRequestAtKey(request))
        {
            return false;
        }

        _requestWait.Show();
        _waitingRequest = null;
        RecordRequestWait(RequestWait.ShownRecord(why));
        return true;
    }

    /// <summary>
    /// Shows a request that waited, at the user's own Enter or key: by default its list in the control area as any
    /// request's (<see cref="ShowOfferedRequestIn"/> with atKey); axChatCloud asks it in its own line of offers. False
    /// when its place is taken or the window declines it now, and the key goes on to the window's own handler.
    /// </summary>
    protected virtual bool ShowRequestAtKey(OfferedRequest request) => ShowRequestInArea(request, atKey: true);

    /// <summary>The request that waited unseen is dropped unanswered (<paramref name="why"/>), without a sound: nothing of it ran, and its end is recorded; nothing when none waited.</summary>
    protected void EndRequestWait(RequestWaitEnd why)
    {
        _waitingRequest = null;
        if (_requestWait.End())
        {
            RecordRequestWait(RequestWait.EndedRecord(why));
        }
    }

    /// <summary>Whether a request waits behind the message, not shown.</summary>
    protected bool RequestWaits => _requestWait.Waiting;

    /// <summary>A sensitive window's door closed: a request that waits behind the message goes with it (MC-7.3b).</summary>
    private protected override void DoorClosed() => EndRequestWait(RequestWaitEnd.DoorClosed);

    /// <summary>
    /// One moment of a request that waits (it waits, it is shown, it ends), in the log and in the recent actions: fixed
    /// words and the kind alone, never the request's text, its command or what it would send. Each is an event of the
    /// window, a <see cref="RecentActionKind.Notice"/>, never a said line: what a sensitive window says is not recorded
    /// (<c>RecordsAnnouncements</c>), and these words hold nothing of such a window's content (the second reader's
    /// finding of 2026-12-20).
    /// </summary>
    private void RecordRequestWait(string words)
    {
        Log.Info(RequestWait.LogStart + words);
        Recent.Add(RecentActionKind.Notice, words, DateTime.UtcNow);
    }

    /// <summary>
    /// Whether a request waits behind this window's field at all (MC-7.3b): true for a field that holds a message or a
    /// command the user is typing. A window whose field holds what the request itself works on says false, and its
    /// requests are shown at once as before (axCalc: Answer is asked with the expression in the field, which an
    /// assistant may have put there itself).
    /// </summary>
    protected virtual bool RequestsWaitBehindField => true;

    /// <summary>
    /// What of the user's waits to be sent in this window, for the state axKit Tools read (docs/axKit/mcp.md MC-6.5,
    /// <c>messageWaits</c>, read by the window base's <c>McpState</c> alone): by default text in the field, whatever has
    /// the focus; axChatCloud adds the messages queued in Claude Code and the message owed a send behind a question. The
    /// field's text is asked only whether it holds more than blanks (Core's <see cref="MessageWaits.Of"/>), never handed
    /// on. Null in a window whose field holds no message of the user's (<see cref="RequestsWaitBehindField"/> false: axCalc).
    /// </summary>
    protected internal virtual MessageWaits? WaitingMessages => RequestsWaitBehindField ? MessageWaits.Of(Input.Text, 0, false) : null;
}
