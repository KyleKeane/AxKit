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

    /// <summary>The field is hidden behind Claude's question: the quote would land unseen and the comment in the list.</summary>
    protected override string? LineRefusedWhileAreaOpen => AnswerFirstWords + "; the message field is hidden while it asks";

    /// <summary>How every refusal starts that tells the user to answer what Claude asks before anything else goes to Claude Code.</summary>
    private const string AnswerFirstWords = "Answer Claude first";

    /// <summary>
    /// Text of the message field that answers what Claude waits on: one of the question's keys, or several when it
    /// allows several. Never the user's own words (after Other): those are typed into the control area's field,
    /// which answers by itself (<see cref="ShowOwnAnswer"/>); the message field is hidden behind it, and what it
    /// holds was typed before the question, for something else. Otherwise Actions, Send message would send that
    /// hidden text as the words of the answer.
    /// </summary>
    private bool IsAnswer(string text) => _model.PendingQuestion is { } question && question.Accepts(text);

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
    /// Said when text in the message field that is no answer is kept out of the question Claude asks (FR-2.10), built
    /// as every "Not sent" while a question waits (<see cref="NotSent"/>): "Not sent: Claude asks: Which colour?
    /// Enter again sends". A permission question's title says who asks already ("Claude asks to use Bash: ..."),
    /// and is said as it is, never "Claude asks: Claude asks to use".
    /// </summary>
    private string KeptWhileAskedWords(Question? waiting)
    {
        var asks = waiting is not { } question ? (_model.AwaitsText ? "Claude asks for your own words" : "Claude asks something")
            : question.Title.StartsWith(StreamAsking.Who + " asks", StringComparison.Ordinal) ? question.Title
            : "Claude asks: " + question.Title;
        return NotSent + asks + Stop(asks) + "Enter again sends";
    }

    /// <summary>
    /// Whether the message field's Enter is held back because what Claude waits on has not been put to the user yet
    /// (bundle rule 11: nothing the user did not hear is answered by a key). An answer is axKit's own to hold back
    /// until the question has been shown and heard (stream-mode.md SM-7.4): a "2" typed for something Claude wrote,
    /// in the moment before a tool call's question settles into the area, would allow that call with nothing of it
    /// heard; also while the area still shows what waited before (<see cref="StillAsked"/>).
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

        var text = Input.Text.Replace("\r\n", "\n").Trim();
        if (FieldWaitsForQuestion(text.Length > 0))
        {
            // What Claude waits on has not been put to the user yet: nothing typed here goes to it. The text stays.
            Refuse(QuestionOpensWords);
            return;
        }

        if (text.Length > 0 && _model.PromptPending && !IsAnswer(text) && !(text == _keptMessage && _keptAsked == _model.Asked))
        {
            // D33: text sent into a question would be taken as no answer. It stays in the field; the same text sent
            // again, while the same thing waits, goes anyway. What was kept out of an earlier question is kept out of
            // this one too, with its words (otherwise the same text would go into a later question unasked).
            _keptMessage = text;
            _keptAsked = _model.Asked;
            Refuse(KeptWhileAskedWords(_model.PendingQuestion));
            return;
        }

        if (text.Length > 0 && !_model.PromptPending && StreamHolds(text))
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

        var answer = _model.PromptPending;
        if (answer && IsAnswer(text))
        {
            // The typed key of the answer that only explains opens its text (stream-mode.md SM-7.4).
            if (StreamExplained(text))
            {
                return;
            }

            // Said as the list says it (the same words, the same switch): the answers by their keys and names, or the
            // user's own words. The sound is SendAnswer's; an answer that asks for the user's words plays it with the
            // words, as from the list (otherwise it would play twice from the field).
            IReadOnlyList<QuestionOption> chosen = _model.PendingQuestion is not { } asked ? [] : asked.Chosen(text);
            var said = chosen.Count == 0 ? OwnWordsSentWords(text.Replace('\n', ' ')) : AnswerSentWords(chosen);
            SendAnswer(text.Replace('\n', ' '), sound: !chosen.Any(option => option.AsksForWords));
            SayAnswerSent(said);
            return;
        }

        // A message sent into a question on purpose (the kept message sent again) gets its block too (FR-2.10), and is
        // said as any message is. "Queued" while Claude works: Claude Code holds the message and takes it up inside the
        // running turn after a tool's result, or at the start of the next turn (SM-5.1).
        var queued = ClaudeWorks;
        // The message's id, which the model keeps and the line carries (stream-mode.md SM-5.10).
        var id = ClaudeCodeStream.NewMessageId();
        _model.Send(text, evenWhilePrompting: true, id);
        _messageSent = true;
        // Over the stream a message is one line, written whole (stream-mode.md SM-5.1).
        StreamMessage(text, id);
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

        StreamInterrupt();
    }

    /// <summary>Claude Code's next permission mode (FR-11): the request that sets the next mode (stream-mode.md SM-5.4).</summary>
    private void NextPermissionMode() => StreamNextMode();
}
