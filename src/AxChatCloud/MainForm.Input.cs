using AxChatCloud.Core.Streaming;
using AxChatCloud.Core.Transcript;
using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Forms;

namespace AxChatCloud;

internal sealed partial class MainForm
{
    // ---- the message field and the sending (FR-2) ----

    // The field's keys are the console window's (AxKit.Forms/ConsoleForm.Field.cs; framework.md FW-4.2): Enter sends
    // and Shift+Enter is the field's own new line (FR-2.1); Escape is a guard that only speaks (FR-2.3, D20:
    // Escape is a reflex key for screen reader users, and Claude takes it as an interrupt); Ctrl+Enter sends as
    // Enter does. Plain Up and Down only move the caret (D13). What is axChatCloud's own follows.

    /// <summary>Enter and Ctrl+Enter in the message field: the message goes to Claude (FR-2.1).</summary>
    protected override void SendField() => SendInput();

    protected override string SendFieldName => "Send the message";

    protected override string EscapeGuardText => $"{BundleKeys.Text(AxChatCloudKeys.Interrupt)} interrupts";

    /// <summary>The literal lines around a quoted conversation line in the message, so Claude can tell it from the user's words (FR-2.9).</summary>
    private const string QuoteMarker = "_ start of copied line from conversation history _";
    private const string CommentMarker = "_ start of comment on the copied line _";

    /// <summary>
    /// Enter on a conversation line (FR-2.9): the line is appended to the message under the marker and a line
    /// naming its number, separated from what is there by a blank line, then the comment marker; the console
    /// window puts the focus into the field with the caret on the empty line under it, ready for the comment, and
    /// says "Line 12 copied". The conversation caret stays where it is, so Alt+2 comes back to the same line.
    /// </summary>
    protected override (string Field, string Said) WithLine(string existing, int number, int count, string line)
    {
        var quote = $"{QuoteMarker}\r\nLine {number} of {count}:\r\n{line}\r\n{CommentMarker}\r\n";
        return (existing.Length == 0 ? quote : existing + "\r\n\r\n" + quote, $"Line {number} copied");
    }

    /// <summary>
    /// The field is hidden behind Claude's question or the window's own list: the quote would land unseen and the
    /// comment in the list.
    /// </summary>
    protected override string? LineRefusedWhileAreaOpen => OwnListShows
        ? OwnListFirstWords + "; the message field is hidden while the list shows"
        : AnswerFirstWords + "; the message field is hidden while it asks";

    /// <summary>How every refusal starts that tells the user to answer what Claude asks before anything else goes to Claude Code.</summary>
    private const string AnswerFirstWords = "Answer Claude first";

    /// <summary>How a refusal starts while the window's own list shows, where Claude asked nothing.</summary>
    private const string OwnListFirstWords = "Choose in the list first, or Escape";

    /// <summary>The control area shows the window's own list (Choose the model, Choose the effort, the list of conversations), not what Claude waits on.</summary>
    private bool OwnListShows => _choosing is not null || _resuming is not null;

    /// <summary>
    /// Said when Actions, Send message (its entry in the command palette and a run through axKit Tools too) is refused
    /// while something waits on the user (FR-2.10, D33): "Not sent: Answer Claude first" for what Claude waits on.
    /// </summary>
    private const string SendRefusedWhileAskedWords = NotSent + AnswerFirstWords;

    /// <summary>
    /// The same refusal while the window's own list shows (Choose the model, Choose the effort, the list of
    /// conversations), where Claude asked nothing: "Not sent: Choose in the list first, or Escape".
    /// </summary>
    private const string SendRefusedWhileOwnListWords = NotSent + OwnListFirstWords;

    /// <summary>Which refusal Send message gets while something waits on the user: the window's own list, or what Claude waits on.</summary>
    private string SendRefusedWords => OwnListShows ? SendRefusedWhileOwnListWords : SendRefusedWhileAskedWords;

    /// <summary>
    /// Nothing runs to take a message or a key: said, with the key that starts Claude again. True when it was said,
    /// and the caller sends nothing. Never silence on a key (FR-2.3, FR-2.4, FR-11).
    /// </summary>
    private bool StoppedSaid()
    {
        if (ProcessRunning)
        {
            return false;
        }

        // A key that can do nothing now: a refusal, with its sound, as "Nothing to send" is.
        Refuse(ClaudeStopped);
        return true;
    }

    /// <summary>
    /// Whether the message field's Enter is held back because what Claude waits on has not been put to the user yet
    /// (bundle rule 11: nothing the user did not hear is answered by a key). An answer is axKit's own to hold back
    /// until the question has been shown and heard (stream-mode.md SM-7.4): a "2" typed for something Claude wrote,
    /// in the moment before a tool call's question settles into the area, would allow that call with nothing of it
    /// heard; also while the area still shows what waited before (<see cref="StillAsked"/>). An Enter refused here has
    /// the question shown at its settle, as "its question opens in a moment" says, though the field holds text
    /// (<see cref="QuestionWait.EnterBeforeShown"/>, D33, Arrival).
    /// </summary>
    private bool FieldWaitsForQuestion(bool typed) =>
        typed && _model.PromptPending && (_wait is not { Shown: true } shown || !_model.StillAsks(shown.Asked));

    private void SendInput()
    {
        // What Claude Code asks is answered by the user alone (ToolDoor.QuestionCheck): in a run through axKit Tools
        // nothing typed goes while Claude Code waits on a question.
        if (ProgramAsks && ToolDoor.QuestionCheck() is not null)
        {
            return;
        }

        // The text stays in the field: nothing was sent, and it is wanted again after a restart, or in a moment.
        if (StoppedSaid())
        {
            return;
        }

        if (_model.PromptPending && Area.Current is not null)
        {
            // FR-2.10, D33: while the control area shows what Claude waits on, the message field is hidden and nothing
            // of it goes. Only Actions, Send message reaches it then (the field's own Enter cannot), and an answer is
            // chosen in the area alone, under the hold every answering key there has. The text stays in the field.
            Refuse(SendRefusedWords);
            return;
        }

        // D33, Arrival (the maintainer's decisions of 2026-12-19): a question of Claude's that came while this message
        // was typed waits behind it, unseen, announced once. Enter shows it, whatever the field holds (a message, a slash
        // command, a ! line, nothing): nothing is sent or run now, and the text stays in the field. A plain message is
        // owed a send: it goes by this same way once the user has answered (SettleOwedSend). FR-2.10 stands whole:
        // nothing is written to Claude Code while it waits on the user.
        if (ShowWaitingQuestion(QuestionShowing.AtEnter))
        {
            return;
        }

        var text = Input.Text.Replace("\r\n", "\n").Trim();
        if (FieldWaitsForQuestion(text.Length > 0))
        {
            // What Claude waits on has not been put to the user yet: nothing typed here goes to it. The text stays, and
            // what waits is shown at its settle, as the words say, though the field holds text (QuestionWait).
            _questionWait.EnterBeforeShown();
            Refuse(QuestionOpensWords);
            return;
        }

        if (_model.PromptPending)
        {
            // Whatever the area shows: nothing is written to Claude Code while something waits on the user.
            Refuse(SendRefusedWords);
            return;
        }

        if (text.Length > 0 && StreamHolds(text))
        {
            // A typed text that would not do over the stream what the user expects (a command of Claude Code's own
            // screen, a ! line) is said first, and stays in the field (stream-mode.md SM-5.8, SM-5.9).
            return;
        }

        _keptMessage = null;
        Input.Clear();
        if (text.Length == 0)
        {
            // Nothing takes a bare Enter over the stream (stream-mode.md SM-5.7).
            Refuse("Nothing to send");
            return;
        }

        // A message owed a send behind a question is owed no more, whichever way it went (D33, Arrival).
        _questionWait.MessageSent();
        Input.ReadOnly = false;
        // FR-2.13: a clear that waits never outlives the user's next message, which it would take away at that
        // message's own end; a typed /clear takes its place without a line.
        DropWaitingClearFor(text);
        WriteMessage(text, said: true);
    }

    /// <summary>
    /// The one way a message or a slash command goes to Claude Code, the field's Enter and Clear the conversation
    /// alike: its block in the model, its line on the stream, and "Sent" or "Queued" with the sent sound when
    /// <paramref name="said"/>. Nothing waits on the user when it is called (the callers' checks).
    /// </summary>
    private void WriteMessage(string text, bool said)
    {
        // "Queued" while Claude works: Claude Code holds the message and takes it up inside the running turn after a
        // tool's result, or at the start of the next turn (SM-5.1).
        var queued = ClaudeWorks;
        // The message's id, which the model keeps and the line carries (stream-mode.md SM-5.10).
        var id = ClaudeCodeStream.NewMessageId();
        _model.Send(text, id: id);
        _messageSent = true;
        // Over the stream a message is one line, written whole (stream-mode.md SM-5.1).
        StreamMessage(text, id);
        if (!said)
        {
            return;
        }

        // FR-7.3a: "Sent" and "Queued" can be switched off.
        if (_settings.AnnounceSent)
        {
            Announce(queued ? ConversationWords.Queued : "Sent", false);
        }

        if (_settings.SoundOnBell)
        {
            EventDoor.Raise(EventKind.Sent);
        }
    }

    /// <summary>A clear chosen while Claude worked, which goes at the turn's end (<see cref="ClearWhenDue"/>, FR-2.13).</summary>
    private bool _clearWaits;

    /// <summary>
    /// Actions, Clear the conversation (FR-2.13): Claude Code's <c>/clear</c>, sent by the same way as the typed
    /// command, so that what is heard is the same ("Sent", then the cleared line once), the field left as it is. By the
    /// user's hands it asks nothing, as typing <c>/clear</c> asks nothing; through axKit Tools it is act, so the window
    /// asks the user first (docs/axKit/mcp.md MC-7.3). While a turn runs, the turn that asked for it among them, it
    /// waits for the turn's end and its Done (<see cref="ClearWhenDue"/>), so that the turn's last text is not cut off.
    /// </summary>
    private void ClearConversation()
    {
        // What Claude Code asks is answered by the user alone (ToolDoor.QuestionCheck), as for a message.
        if (ProgramAsks && ToolDoor.QuestionCheck() is not null)
        {
            return;
        }

        switch (ConversationClear.At(ProcessRunning, _model.PromptPending, ClaudeWorks))
        {
            case ClearStep.Stopped:
                Refuse(ClaudeStopped);
                return;
            case ClearStep.Asked:
                // Nothing is written to Claude Code while something waits on the user (FR-2.10): Send message's words.
                Refuse(SendRefusedWords);
                return;
            case ClearStep.Waits:
                _clearWaits = true;
                Log.Info("Clear the conversation waits for the turn's end");
                Announce(ConversationClear.WaitsWords, false);
                return;
            default:
                _clearWaits = false;
                SendClear(said: true);
                return;
        }
    }

    /// <summary>The clear by the typed command's own way: a command the run does not take is said as typed it would be (<see cref="StreamHolds"/>).</summary>
    private void SendClear(bool said)
    {
        if (!StreamHolds(ConversationClear.Command))
        {
            WriteMessage(ConversationClear.Command, said);
        }
    }

    /// <summary>
    /// A clear that waits goes once the turn has ended and its Done has been said (<see cref="ConversationClear.Due"/>),
    /// with no "Sent": what is heard is the turn's last text, then the cleared line once. Asked at every change of the
    /// conversation and at every settle.
    /// </summary>
    private void ClearWhenDue()
    {
        if (_clearWaits && ConversationClear.Due(ProcessRunning, _model.PromptPending, ClaudeWorks, _bellPending))
        {
            _clearWaits = false;
            Log.Info("Clear the conversation goes at the turn's end");
            SendClear(said: false);
        }
    }

    /// <summary>
    /// A clear that waited is dropped, on record in the conversation with why: with the run of Claude Code it waited on
    /// (every end passes <see cref="StopProcess"/>), at the user's interrupt of the turn (<see cref="Interrupt"/>), and
    /// at the user's next message (<see cref="DropWaitingClearFor"/>).
    /// </summary>
    private void ForgetWaitingClear(string why)
    {
        if (_clearWaits)
        {
            _clearWaits = false;
            _model.AddSystemLine(ConversationClear.DroppedLine(why));
        }
    }

    /// <summary>The user's message while a clear waits: the typed /clear takes its place without a line, any other message drops it with its line.</summary>
    private void DropWaitingClearFor(string message)
    {
        if (ConversationClear.TakesItsPlace(message))
        {
            _clearWaits = false;
            return;
        }

        ForgetWaitingClear(ConversationClear.DroppedByMessage);
    }

    /// <summary>
    /// The interrupt (FR-2.3): the request that ends the running turn (stream-mode.md SM-5.3), or no to a question
    /// Claude Code waits on. It must work at every moment.
    /// </summary>
    private void Interrupt()
    {
        // The interrupt is the no of a question Claude Code waits on: the user's alone (ToolDoor.QuestionCheck).
        if (_model.PromptPending && ToolDoor.QuestionCheck() is not null)
        {
            return;
        }

        if (_resuming is null && _stream is not null && _asking is not null)
        {
            // A question that waited behind the message unseen gets the interrupt's no, as any question Claude Code
            // waits on (D33, Arrival; StreamInterrupt): the user's interrupt, never an answer of the window's.
            EndWait(QuestionWaitEnd.Interrupted);
        }

        // Every interrupt ends a message's owing, whether or not a question is still asked at this instant: the moment
        // after the user's answer and before the settle included, so that his message never starts a turn right after
        // he stopped Claude. It is kept in the field (D33, Arrival).
        OwedKept();
        // FR-2.13: a clear that waited for this turn's end is dropped with it: it was to come after the turn's last text,
        // and an interrupted end has reply lines not yet said.
        ForgetWaitingClear(ConversationClear.DroppedByInterrupt);
        StreamInterrupt();
    }

    /// <summary>Claude Code's next permission mode (FR-11): the request that sets the next mode (stream-mode.md SM-5.4).</summary>
    private void NextPermissionMode() => StreamNextMode();
}
