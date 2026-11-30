using AxClaude.Core.Flow;
using AxClaude.Core.Transcript;
using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Core.Pty;
using AxKit.Forms;

namespace AxClaude;

internal sealed partial class MainForm
{
    // ---- the message field and the sending (FR-2); the paced write queue is the console window's ----

    // The field's keys are the console window's (AxKit.Forms/ConsoleForm.Field.cs; framework step 11): Enter sends
    // and Shift+Enter is the field's own new line (FR-2.1); Escape is a guard that only speaks (FR-2.3, D20:
    // Escape is a reflex key for screen reader users, and Claude takes it as an interrupt); Ctrl+Enter sends as
    // Enter does. Plain Up and Down only move the caret (D13). What is axClaude's own follows.

    /// <summary>Enter and Ctrl+Enter in the message field: the message goes to Claude (FR-2.1).</summary>
    protected override void SendField() => SendInput();

    protected override string SendFieldName => "Send the message";

    protected override string EscapeGuardText => $"{BundleKeys.Text(AxClaudeKeys.Interrupt)} interrupts";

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

    /// <summary>Said when the mode key is held back because Claude asks something: on some questions Claude Code takes that key as a yes.</summary>
    private const string ModeKeyWaitsWords = AnswerFirstWords + "; the permission mode stays as it is while it asks";

    /// <summary>Said when a key of Claude Code's own (Actions, Send key; Send queued messages now) is held back because the control area shows what Claude asks.</summary>
    private const string KeyWaitsWords = AnswerFirstWords + "; no key of Claude Code's own is sent while its question is in the list";

    /// <summary>
    /// Whether a key of Claude Code's own may go to its screen now, asked by every command that sends one (the items
    /// of Send key, Send queued messages now): not while what Claude Code waits on has not been put to the user
    /// (<see cref="WaitsUnheard"/>), and not while the control area shows it, since an answer then comes from the
    /// list, which holds its keys for a moment and binds them to the question it shows (bundle rule 11; the third
    /// review of 2026-11-27: until then such a key went to a question inside its hold). With Answer from a list off,
    /// or for a list a slash command leaves to the message field, "Claude asks" was said and the keys are how Claude
    /// Code's own list is worked: they go. When not, the window says why.
    /// </summary>
    private bool KeyMayGoToClaude()
    {
        if (WaitsUnheard)
        {
            Refuse(QuestionOpensWords);
            return false;
        }

        if (_model.PromptPending && _wait is { Shown: true })
        {
            Refuse(KeyWaitsWords);
            return false;
        }

        return true;
    }

    /// <summary>
    /// Text that answers what Claude waits on: any text on an "Enter text for" row; else one of the question's keys,
    /// or several when it allows several. Never a key of a screen, and nothing for a question the window could not
    /// read, which the message field refuses before it asks here (the sixth review of 2026-11-27, L2: until then y, n
    /// or a number went into it, bound to nothing).
    /// </summary>
    private bool IsAnswer(string text) =>
        _model.AwaitsText || _model.PendingScreen is null && _model.PendingQuestion is { } question && question.Accepts(text);

    /// <summary>
    /// Nothing runs to take a message or a key: said, with the key that starts Claude again, or "Claude is starting"
    /// while a start still waits for Claude Code's version (events-and-grounding.md EG-2.4). True when it was said,
    /// and the caller sends nothing. Never silence on a key (FR-2.3, FR-2.4, FR-11; until 2026-11-22 the interrupt,
    /// a key of Claude Code's own and the next permission mode did nothing and said nothing while Claude was stopped).
    /// </summary>
    private bool StoppedSaid()
    {
        if (ProcessRunning)
        {
            return false;
        }

        Announce(_hookVersionWait ? "Claude is starting" : ClaudeStopped, true);
        return true;
    }

    /// <summary>
    /// Whether the message field's Enter is held back because what Claude waits on has not been put to the user yet
    /// (bundle rule 11: nothing the user did not hear is answered by a key). Over the stream an answer is axKit's own
    /// to hold back until the question has been shown and heard (stream-mode.md SM-7.4; the 2026-11-21 audit): a "2"
    /// typed for something Claude wrote, in the moment before a tool call's question settles into the area, would
    /// allow that call with nothing of it heard; also while the area still shows what waited before (the review of
    /// 2026-11-27, <see cref="StillAsked"/>). With the screen the same moment is the settle's 400 ms, and longer
    /// while typed keys go out: a "1" typed then was sent as the answer to a question not yet said, and a bare Enter
    /// went to whatever the screen showed (<see cref="WaitsUnheard"/>, since 2026-11-27, second review). With
    /// Answer from a list off, the question counts as put to the user once "Claude asks" was said, and typed
    /// answers go as before.
    /// </summary>
    private bool FieldWaitsForQuestion(bool typed) =>
        Streams
            ? typed && _model.PromptPending && (_wait is not { Shown: true } shown || !_model.StillAsks(shown.Asked))
            : WaitsUnheard;

    private void SendInput()
    {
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

        if (!Streams && _model.PromptPending && WaitIdentity() is null)
        {
            // Claude Code asks something the window cannot read: nothing is bound to it, so nothing typed goes to it
            // (QueuedWrite.StillWaitsOn; the sixth review of 2026-11-27, L2). The text stays; Send key and Interrupt work it.
            Refuse(UnreadableWords);
            return;
        }

        if (AnswersInArea && text.Length > 0 && _model.PromptPending && !IsAnswer(text) && text != _keptMessage)
        {
            // D33: text sent into a question is lost (Claude answers "Please answer y or n." and drops it) or taken
            // as a key of the screen. It stays in the field; the same text sent again goes anyway (a typed answer).
            _keptMessage = text;
            var about = _model.PendingQuestion is { } waiting ? $": {waiting.Title}"
                : _model.PendingScreen is { } screen ? $": {screen.Title}" : string.Empty;
            Refuse($"Not sent, Claude asks{about}. Enter again sends");
            return;
        }

        if (Streams && text.Length > 0 && !_model.PromptPending && StreamHolds(text))
        {
            // Over the stream a typed text that would not do there what the user expects (a command of the screen alone,
            // a ! line) is said first, and stays in the field (stream-mode.md SM-5.8, SM-5.9).
            return;
        }

        _keptMessage = null;
        _fieldGivenBack = null;
        Input.Clear();
        if (text.Length == 0)
        {
            if (Streams)
            {
                // No prompt row takes a bare Enter over the stream (stream-mode.md SM-5.7).
                Refuse("Nothing to send");
                return;
            }

            EmptyFieldEnter();
            return;
        }

        var answer = _model.PromptPending;
        if (answer && IsAnswer(text))
        {
            // Over the stream, the typed key of the answer that only explains opens its text (stream-mode.md SM-7.4).
            if (Streams && StreamExplained(text))
            {
                return;
            }

            // Typed like the control area's answers, one keystroke each ("1,3" for several answers, the words of an
            // answer of the user's own on one line).
            SendAnswer(text.Replace('\n', ' '));
            if (_settings.AnnounceSent)
            {
                Announce("Sent", false);
            }

            return;
        }

        // A question that follows belongs to the slash command sent last (QuestionRouter); an answer keeps it for the
        // next step of the same screen, a message ends it.
        if (!answer)
        {
            _lastCommand = SlashCommands.Find(text);
        }

        // A message sent into a question on purpose (the kept message sent again, or the guard off) gets its block too (FR-2.10).
        // "Queued" also for a turn that has ended and is not yet over (events-and-grounding.md EG-6.4): its reply's rows
        // may still be arriving, and the model holds the message's block back until Claude takes the message up.
        var queued = ClaudeInTurn;
        _model.Send(text, evenWhilePrompting: true);
        _messageSent = true;

        // Bundle AX-11.6: signing in goes to Anthropic through Claude Code, said once in the window's own words. Not over
        // the stream, which cannot sign in (stream-mode.md SM-6.2): there it would not be true.
        var signIn = !Streams && !answer && _lastCommand?.Name == ClaudeCodeTexts.LoginCommandName ? SignInReminder : null;
        if (signIn is not null)
        {
            _model.AddSystemLine(signIn);
        }

        // FR-7.3a: "Sent" and "Queued" can be switched off; the sign-in reminder is said whatever the switch. Said when
        // the message's Enter goes (QueueWrites), never before: a message whose writes are dropped says "Not sent"
        // alone (D33, the fourth review of 2026-11-27, L4; until then "Sent", then "Not sent").
        var sent = _settings.AnnounceSent ? (queued && !answer ? "Queued" : "Sent") : null;
        QueueWrites(text, fromField: true, () =>
        {
            if (string.Join(". ", new[] { sent, signIn }.OfType<string>()) is { Length: > 0 } said)
            {
                Announce(said, false);
            }

            if (_settings.SoundOnBell)
            {
                EventDoor.Raise(EventKind.Sent);
            }
        });
    }

    /// <summary>
    /// Queues a message or a command for Claude: the text and Enter as separate writes, since text plus CR in one
    /// chunk is treated as a paste (SPEC.md 4.4); the lines of a multi-line message are joined with a lone newline
    /// write, Claude's Ctrl+J. Every message and command passes here (the field's, an offered command's line, a
    /// command of the menus, the app's own /feedback), so here the core learns that one was sent (MainForm.Flow.cs).
    /// Over the stream a message is one line, written whole (stream-mode.md SM-5.1): nothing is typed or paced.
    /// Here, too, Claude Code's prompt row is emptied first of a message an interrupt put back there or one given back
    /// (<see cref="ClearRestoredMessage"/>, FR-2.3a), only while it holds exactly that text.
    /// A message is in flight until Claude Code has taken it (SPEC.md D33, "One message in flight"; the sixth review of
    /// 2026-11-27, F1), and every write of it asks again, right before it goes, whether it still goes where it was
    /// meant to (<see cref="MessageChecks"/>): its text goes only onto a bare prompt row; its Enter only once the frame
    /// shows the message whole on that row; then the Enter is sent once more if the row still holds it a second and a
    /// half later, and the queue waits until the row is bare again, three seconds at most. Everything queued behind it
    /// (a second message, an offered command's line, a menu's command) waits, in order. <paramref name="fromField"/>
    /// for the message field's own message, which is put back into the field when it was not sent, and whose row is
    /// compared without its hidden characters (M1). The message counts as sent when its Enter goes, from inside that
    /// check and nowhere else: then the core learns of it (<see cref="FlowSent"/>) and <paramref name="sent"/> says so;
    /// from then on it is Claude Code's and never given back (the eighth review of 2026-11-28, M-A), and every way its
    /// flight ends is decided in one place (<see cref="FlightEnded"/>; the ninth review of 2026-11-29, H1). A message whose
    /// Enter has not gone is given back (<see cref="WritesDropped"/>): out of the conversation
    /// (<see cref="ClaudeModel.TakeBack"/>), into the field or, when the field holds other text, into the
    /// conversation's line that says so, as <paramref name="shown"/> when given (a line an AI offered, under the AI
    /// caution's words: the seventh review of 2026-11-27, K5), never lost while the window stays open. Every word
    /// about the flight is Core's (<see cref="MessageFlight"/>, which holds <paramref name="fromField"/> as
    /// <see cref="MessageFlight.Own"/> and <paramref name="shown"/> as <see cref="MessageFlight.Shown"/>; the tenth
    /// review of 2026-11-29). A message queued ends the keeping of the lines written out on a stop (M3).
    /// </summary>
    private void QueueWrites(string text, bool fromField = false, Action? sent = null, string? shown = null)
    {
        // Something is sent in the new run: a line written out on a stop is kept only until then, through every later
        // stop, restart and New session (the tenth review of 2026-11-29, M3: until then the next stop forgot it).
        _givenBackOnStop.Clear();
        if (Streams)
        {
            StreamMessage(text);
            FlowSent(text);
            sent?.Invoke();
            return;
        }

        var flight = new MessageFlight(_model, text, WaitIdentity, () => Environment.TickCount64, own: fromField, shown: shown);
        ClearRestoredMessage(flight.Goes);
        _unsent.Add(flight);
        // The message's writes are its flight's, in its order (the lines, Ctrl+J between, the Enter, the Enter again,
        // the wait until Claude Code has taken it), each check with what the window adds (MessageChecks).
        foreach (var (write, delay, check) in flight.Writes())
        {
            Enqueue(write, delay, MessageChecks(flight, check, () =>
            {
                FlowSent(text);
                sent?.Invoke();
            }));
        }

        StartWrites();
    }

    /// <summary>The messages queued whose flight is not over yet, oldest first (one message in flight, D33): Core's <see cref="MessageFlight"/> each, which holds the text, whose it is and how it is written out.</summary>
    private readonly List<MessageFlight> _unsent = [];

    /// <summary>The reason a check that said over gave (<see cref="MessageChecks"/>, Core's <see cref="GivenBack"/>), or that the user's interrupt or the stop gave; asked by default, as an answer's keys dropped in front of a message mean.</summary>
    private GivenBack _givenBack = GivenBack.Asked;

    /// <summary>
    /// A message given back that was typed in part or whole, which Claude Code's prompt row may hold: the next message
    /// empties the row of it first, only while the row holds exactly that text (<see cref="ClearRestoredMessage"/>).
    /// </summary>
    private string? _rowHoldsUnsent;

    /// <summary>The text given back into the message field, while the field still holds it: closing the window asks first (L1).</summary>
    private string? _fieldGivenBack;

    /// <summary>The conversation's lines of the last messages given back or written out when Claude stopped, written again after a stop that empties the conversation (<see cref="Relaunch"/>); empty when none was written.</summary>
    private readonly List<string> _givenBackOnStop = [];

    /// <summary>
    /// A flight whose end waits on a later frame (<see cref="MessageFlight.Undecided"/>): Claude Code asked something
    /// after its Enter (the ninth review of 2026-11-29, M2), or the interrupt came before a frame with output after its
    /// Enter, or nothing after its Enter showed what became of it (the tenth review, M1; the eleventh, M1). Each frame's
    /// end asks Core's <see cref="MessageFlight.Decide"/> (<see cref="WatchDraftAfterEnter"/>).
    /// Null when none waits; ended when axClaude types onto the row, and on every stop.
    /// </summary>
    private MessageFlight? _mark;

    /// <summary>The flight whose draft was said as left on Claude Code's row, while the row still shows a draft: closing asks first, and a stop writes it out (the ninth review of 2026-11-29, L3).</summary>
    private MessageFlight? _draftLeft;

    /// <summary>How many Enters of the empty field are queued and not yet asked (<see cref="EmptyFieldEnter"/>): dropped with the queue, they are said (the ninth review of 2026-11-29, L4; the tenth, L8).</summary>
    private int _emptyEntersWaiting;

    /// <summary>
    /// What a write of a queued message asks right before it is written (<see cref="ConsoleForm.Enqueue"/>): its
    /// flight's check (Core's <see cref="MessageFlight"/>, the rules <see cref="QueuedWrite"/>'s, which the tests run
    /// over the recordings: the seventh review of 2026-11-27, L9), with what the window adds to any of them. Its first
    /// write goes only onto a bare prompt row, its other text and line breaks while it still goes where it was meant
    /// to, its Enter once the frame shows it whole on the row; after the Enter, the Enter again once while the row
    /// still holds it (FR-2.1), and the wait until Claude Code has taken it, three seconds at most, which ends its
    /// flight. When Claude Code has begun to ask something before the Enter, or asks something else than the question
    /// a message sent into it was for, a check says over: nothing more is typed, no Enter answers the question, and the
    /// message and those queued after it are given back (<see cref="WritesDropped"/>), with the reason the flight
    /// gives. After the Enter no check says over (the eighth review of 2026-11-28, M-A): its flight's end, at the limit
    /// or sooner, is decided in the one place (<see cref="FlightEnded"/>), a draft still on Claude Code's row said
    /// once, and the user decides. The message counts as sent only when its Enter's check says it goes
    /// (<paramref name="sent"/>, from inside that check and nowhere else). Its first write going ends the watch of a
    /// flight whose end waited on a later frame (<see cref="_mark"/>): from then on a draft on the row is this one's.
    /// Its flight's end is handled once, when it turns over. A message typed into a question keeps that watch (L3 of
    /// the eleventh review of 2026-11-30): a draft on the row under the question is not its own.
    /// </summary>
    private Func<WriteCheck> MessageChecks(MessageFlight flight, Func<WriteCheck> check, Action sent) => () =>
    {
        var typed = flight.Typed;
        var entered = flight.Entered;
        var again = flight.EnteredAgain;
        var done = flight.Done;
        var answer = check();
        if (!typed && flight.Typed)
        {
            // From then on a draft on the row is this one's; one typed into a question keeps the watch of a draft under
            // the question (the eleventh review of 2026-11-30, L3, as the empty field's Enter does).
            _mark = flight.IntoQuestion ? _mark : null;
        }

        if (!entered && flight.Entered)
        {
            sent();
        }

        if (!again && flight.EnteredAgain)
        {
            Log.Info("Enter sent again: the message was still on Claude's prompt row");
        }

        if (!done && flight.Done)
        {
            // Its flight is over, and what waits behind it goes.
            _unsent.Remove(flight);
            if (FlightEnded(flight, GivenBack.Asked) is { } said)
            {
                Announce(EventKind.NotSent, said, false);
            }
        }

        if (answer == WriteCheck.Over)
        {
            _givenBack = flight.Why;
        }

        return answer;
    };

    /// <summary>
    /// The one place where the flight of a message whose Enter went ends (the ninth review of 2026-11-29, H1, M2): at the
    /// limit or once Claude Code took it (<see cref="MessageChecks"/>), or cut short when the queue was dropped
    /// (<see cref="WritesDropped"/>, which cuts it with <paramref name="why"/>, <see cref="MessageFlight.CutShort"/>),
    /// each read off the last whole frame, and what a later frame decides of an end that waited on it
    /// (<see cref="WatchDraftAfterEnter"/>): all go to <see cref="Settled"/>. Nothing is ever given back: its Enter
    /// went. Returns the words to say, or null.
    /// </summary>
    private string? FlightEnded(MessageFlight flight, GivenBack why) => Settled(flight, flight.CutShort(why));

    /// <summary>
    /// What the window does with a flight's end, Core's decision (<see cref="MessageFlight"/>): Taken, it is the message
    /// an interrupt may put back on the row, which the next message empties first (<see cref="_lastMessage"/>,
    /// FR-2.3a), only when it was seen taken (<see cref="MessageFlight.Restorable"/>; the eleventh review of
    /// 2026-11-30), and no other is. Left on the row: said once (<see cref="SayDraftLeft"/>), never emptied by axClaude.
    /// Asked, interrupted or unseen before a frame with output after the event: a later frame decides
    /// (<see cref="_mark"/>), and meanwhile no message is one to empty the row of (L1). Stopped: written out in the
    /// conversation, kept by a restart that empties it. Returns the words to say, or null.
    /// </summary>
    private string? Settled(MessageFlight flight, FlightEnd end)
    {
        switch (end)
        {
            case FlightEnd.Taken:
                _lastMessage = flight.Restorable;
                return null;
            case FlightEnd.LeftOnRow:
                return SayDraftLeft(flight);
            case FlightEnd.Asked or FlightEnd.Interrupted or FlightEnd.Unseen:
                _lastMessage = null;
                _mark = flight;
                return null;
            default:
                WriteOutOnStop(flight);
                return null;
        }
    }

    /// <summary>
    /// Claude Code's prompt row still shows a draft after a message's Enter (the eighth review of 2026-11-28, M-A; the
    /// ninth, H1 and M2: at the limit, at an interrupt, at a check that failed, or at the first frame after a question
    /// that asks nothing): the words to say once, as an outcome that came by itself, with Claude Code's own line about
    /// the draft when it drew one, and the conversation's line that names the message by its first words (L3); for a
    /// line an AI offered both start with the AI caution's words and the line as the question showed it (H2); after an
    /// interrupt words that never claim Claude Code had not taken it (the tenth review, M1); the advice to press Enter
    /// in the empty field only while it is empty (L6): Core's <see cref="MessageFlight.DraftLeftWords"/>. The message
    /// stays where it is: nothing is given back, sent again or emptied (no interrupt's Ctrl+U: <see cref="_lastMessage"/>
    /// is no message). The user decides with the keys there are: Enter in the empty field sends the draft
    /// (<see cref="EmptyFieldEnter"/>), the Send key menu's Ctrl+C clears it. Closing asks first while the row still
    /// shows a draft (<see cref="MessageAtStake"/>).
    /// </summary>
    private string SayDraftLeft(MessageFlight flight)
    {
        Log.Info("Claude's prompt row still showed a draft after a message's Enter: said, nothing given back");
        _lastMessage = null;
        _draftLeft = flight;
        var (said, line) = flight.DraftLeftWords(fieldEmpty: Input.TextLength == 0);
        _model.AddSystemLine(line);
        return said;
    }

    /// <summary>A message whose Enter went, which Claude stopped before axClaude saw Claude Code take it (H1): written out whole in the conversation, as a message given back on a stop is, and kept by a restart that empties it.</summary>
    private void WriteOutOnStop(MessageFlight flight) => WriteOut(flight.StoppedLine());

    /// <summary>A line that writes a message out, kept for the restart that empties the conversation (<see cref="_givenBackOnStop"/>).</summary>
    private void WriteOut(string line)
    {
        _model.AddSystemLine(line);
        _givenBackOnStop.Add(line);
    }

    /// <summary>
    /// Every whole frame (<see cref="OnTranscriptChanged"/>; the ninth review of 2026-11-29, M2; the tenth, M1): a
    /// draft said as left stops counting once the row is bare; a flight whose end waited on a later frame
    /// (<see cref="_mark"/>) is decided by Core (<see cref="MessageFlight.Decide"/>), the end handled as any other
    /// (<see cref="Settled"/>): a bare row or the command's own screen silently, as taken; a draft said once.
    /// </summary>
    private void WatchDraftAfterEnter()
    {
        if (_draftLeft is not null && _model.PromptDraft is { Length: 0 })
        {
            _draftLeft = null;
        }

        if (_mark is { } marked && marked.Decide() is { } end)
        {
            _mark = null;
            if (Settled(marked, end) is { } said)
            {
                Announce(EventKind.NotSent, said, false);
            }
        }
    }

    /// <summary>
    /// The queue was dropped with writes in it (ConsoleForm), or Claude stopped: every message whose Enter had not gone
    /// is given back (D33), in one place whatever dropped it; one whose Enter went is Claude Code's, its flight ends and
    /// it stays in the conversation (the eighth review of 2026-11-28, M-A, also on an interrupt, a stop and a check that
    /// failed, L1). Its block leaves the conversation, newest first so that
    /// each number is given again (<see cref="ClaudeModel.TakeBackAll"/>; the sixth review of 2026-11-27, L5), the
    /// message field's own messages come back into the field when it is empty, in order, a blank line between two, and
    /// every text that does not go into the field is written out in the conversation's line, on every path, a stop
    /// included (F2: until then a stop with other text in the field lost the message). The next message empties
    /// Claude Code's prompt row of what was typed of the first (<see cref="ClearRestoredMessage"/>), and one sentence
    /// says why, raised as <see cref="EventKind.NotSent"/>, an outcome that came by itself. Nothing is said when Claude
    /// stopped: the stop says its own. An answer's keys dropped with no message behind them leave this to their own
    /// check, which said so. <paramref name="failed"/> when a check threw (the seventh review of 2026-11-27, L2): the
    /// queue was dropped all the same, and the messages come back with that reason. The ninth review of 2026-11-29: a
    /// flight whose Enter went is cut short here and decided at once from the last whole frame, in the one place
    /// (<see cref="FlightEnded"/>, H1): a draft left on the row is said, a stop writes the message out, a failed check
    /// says its reason; and an Enter of the empty field that waited behind a message is said as not sent (L4).
    /// </summary>
    protected override void WritesDropped(bool failed)
    {
        var why = failed ? GivenBack.Failed : _givenBack;
        _givenBack = GivenBack.Asked;
        var stopped = why is GivenBack.Stopped or GivenBack.Ended;
        var enters = stopped ? 0 : _emptyEntersWaiting;
        _emptyEntersWaiting = 0;

        // A message whose Enter went is Claude Code's: its flight ends here, never given back (H1). Those whose Enter
        // had not gone are given back and written out first, and only then is a flight decided (the tenth review of
        // 2026-11-29, L7), so that a throw there loses none of them.
        var entered = _unsent.Where(one => one.Entered).ToList();
        var dropped = _unsent.Where(one => !one.Entered).ToList();
        _unsent.Clear();
        var said = dropped.Count > 0 ? GiveBack(dropped, why) : null;
        var cut = new List<string>();
        foreach (var flight in entered)
        {
            try
            {
                if (FlightEnded(flight, why) is { } words)
                {
                    cut.Add(words);
                }

                if (why == GivenBack.Failed)
                {
                    var (failedSaid, failedLine) = flight.FailedWords();
                    _model.AddSystemLine(failedLine);
                    if (dropped.Count == 0)
                    {
                        cut.Insert(0, failedSaid);
                    }
                }
            }
            catch (Exception e) when (e is not OutOfMemoryException)
            {
                // The decision threw: the message is written out whole, so that nothing sent is lost (L7). The log names
                // the exception's type alone, never a text that was sent.
                Log.Error($"Deciding the end of a message's flight failed ({e.GetType().Name}): the message is written out");
                WriteOut(flight.UndecidedLine());
            }
        }

        // Nothing is said when Claude stopped: the stop says its own.
        var all = cut.Append(said).Append(enters > 0 ? MessageFlight.EmptyEntersLost(enters) : null).OfType<string>().ToList();
        if (!stopped && all.Count > 0)
        {
            Announce(EventKind.NotSent, string.Join(". ", all), dropped.Count > 0 || why is GivenBack.Interrupted or GivenBack.Cleared);
        }
    }

    /// <summary>
    /// The messages whose Enter had not gone, given back (<see cref="WritesDropped"/>): out of the conversation, the
    /// message field's own into the field when it is empty, every other text written out. Returns the words to say,
    /// null on a stop.
    /// </summary>
    private string? GiveBack(List<MessageFlight> dropped, GivenBack why)
    {
        var stopped = why is GivenBack.Stopped or GivenBack.Ended;
        _model.TakeBackAll([.. dropped.Select(one => one.Text)]);
        _rowHoldsUnsent = dropped[0].Typed ? dropped[0].Text : null;
        var own = dropped.Where(one => one.Own).Select(one => one.Text).ToList();
        var restored = own.Count > 0 && Input.TextLength == 0;
        if (restored)
        {
            Input.Text = string.Join("\n\n", own).Replace("\n", "\r\n");
            Input.Select(Input.TextLength, 0);
            _fieldGivenBack = Input.Text;
        }

        // Every text that is not back in the field (F2): written out here, so that nothing typed is lost; a line an AI
        // offered as it was shown, under the AI caution's words (K5), never raw in axKit's voice.
        var elsewhere = dropped.Where(one => !(restored && one.Own)).Select(one => one.Shown ?? one.Text.Replace("\n", " / ")).ToList();
        Log.Info(why switch
        {
            GivenBack.Asked => "The rest of a message was not written: Claude Code began to ask something while it was typed",
            GivenBack.NotShown => "A message's Enter was never written: Claude's prompt row did not show the message",
            GivenBack.NotBare => "A message was not typed: Claude's prompt row held other text",
            GivenBack.NotDrawn => "A message was not typed: Claude's prompt row was not shown",
            GivenBack.Interrupted or GivenBack.Cleared => "A message was not taken: interrupted before its Enter",
            GivenBack.Failed => "A message was not taken: a check of the write queue failed",
            _ => "A message was not taken: Claude stopped",
        } + $"; {dropped.Count} message(s) given back, {(restored ? "into the message field" : "not into the field")}");

        var single = dropped.Count == 2;
        var after = dropped.Count > 1
            ? $" The {(single ? "message" : $"{dropped.Count - 1} messages")} sent after it {(single ? "was" : "were")} not typed either{(restored && own.Count > 1 ? (single ? " and is" : " and are") + " in the field after it" : string.Empty)}."
            : string.Empty;
        var field = !restored ? string.Empty : dropped[0].Own ? " The message is back in the message field." : " Your message is back in the message field.";
        var kept = elsewhere.Count == 0 ? string.Empty
            : (own.Count > 0 && !restored ? " The message field held other text, so it is here: " : " Not put into the field: ") + string.Join(" / ", elsewhere) + ".";
        var what = dropped[0].Own ? "your message" : "the line";
        var line = why switch
        {
            GivenBack.NotShown => $"Not sent yet: Claude's prompt row did not show {what}, so its Enter was not sent." + field + after + kept + (restored ? " Enter sends it again." : string.Empty),
            GivenBack.NotBare => $"Not sent: Claude's prompt row holds other text, so {what} was not typed. The Send key menu can empty the row." + field + after + kept,
            GivenBack.NotDrawn => $"Not sent: Claude's prompt row is not shown, so {what} was not typed." + field + after + kept,
            GivenBack.Failed => $"Not sent: axClaude could not check Claude's prompt row, an error that is in its log." + field + after + kept,
            GivenBack.Interrupted or GivenBack.Cleared => $"Not sent: you interrupted before Claude took {what}." + field + after + kept,
            GivenBack.Stopped or GivenBack.Ended => $"Not sent: Claude stopped before it took {what}." + field + after + kept,
            _ => $"Not sent: Claude asked something while {what} was being typed to it." + field + after + kept,
        };
        if (stopped)
        {
            // Nothing is said, but nothing is lost: a text not back in the field is written out.
            if (elsewhere.Count > 0)
            {
                WriteOut(line);
            }

            return null;
        }

        _model.AddSystemLine(line);
        var firstOwn = dropped[0].Own;
        var back = firstOwn ? "the message is back in the message field" : "your message is back in the message field";
        var said = why switch
        {
            GivenBack.NotShown => restored ? $"Not sent yet: {back}; Enter sends it again" : "Not sent yet: Claude's prompt row did not show it",
            GivenBack.NotBare => restored ? $"Not sent: Claude's prompt row holds other text; {back}" : "Not sent: Claude's prompt row holds other text",
            GivenBack.NotDrawn => restored ? $"Not sent: Claude's prompt row is not shown; {back}" : "Not sent: Claude's prompt row is not shown",
            GivenBack.Failed => restored ? $"Not sent: an error in axClaude; {back}" : "Not sent: an error in axClaude",
            GivenBack.Interrupted or GivenBack.Cleared => restored ? "Not sent: the message is back in the message field" : "Not sent",
            _ => NotSentWords(),
        };
        return dropped.Count > 1 ? $"{said}; the one after it was not typed either" : said;
    }

    /// <summary>
    /// The messages Claude Code had not taken, given back when Claude stops, with nothing said: the stop says its own. A
    /// text that cannot go back into the field is written out in the conversation (F2), and so is every message whose
    /// Enter went that the window still watched (the ninth review of 2026-11-29, H1): in flight, with an end not yet
    /// decided, or said as left while the row still shows a draft. When Claude Code ended by itself
    /// (<see cref="ConsoleForm.ProgramEnded"/>), a flight in flight is decided from its final frame, and one it plainly
    /// took is not written out (the tenth review, M2). The lines written out on an earlier stop stay kept until a
    /// message is queued (M3, <see cref="QueueWrites"/>).
    /// </summary>
    private void GiveBackUnsentOnStop()
    {
        if (_mark is { } marked)
        {
            WriteOutOnStop(marked);
        }

        if (_draftLeft is { } left && _model.PromptDraft is { Length: > 0 })
        {
            WriteOutOnStop(left);
        }

        _mark = null;
        _draftLeft = null;
        _givenBack = ProgramEnded ? GivenBack.Ended : GivenBack.Stopped;
        WritesDropped(failed: false);
        _givenBack = GivenBack.Asked;
    }

    /// <summary>
    /// Whether closing the window would lose a message (L1, the seventh review of 2026-11-27): one is still in flight,
    /// the message field still holds what was given back into it, or a flight whose Enter went may be lost (the ninth
    /// review of 2026-11-29, L3; <see cref="DraftAtStake"/>). The closing question then asks first
    /// (<see cref="ClosingQuestion"/>); "nothing sent is lost" holds only that far.
    /// </summary>
    private bool MessageAtStake => _unsent.Count > 0 || DraftAtStake is not null
        || (_fieldGivenBack is { } given && Input.TextLength > 0 && Input.Text == given);

    /// <summary>What the closing question says of a message whose Enter went that closing may lose, Core's words (<see cref="MessageFlight.AtStake"/>, the tenth review's L2: an end not yet decided with no row drawn and nothing asked is none); null when none is at stake.</summary>
    private string? DraftAtStake => _mark?.AtStake() ?? _draftLeft?.AtStake();

    /// <summary>
    /// Enter in the empty message field (FR-2.1): never a bare Enter checked against nothing (the fifth review of
    /// 2026-11-27, E2). While Claude Code asks (Answer from a list off, where the keys work Claude Code's own list),
    /// it goes only to that very question, asked right before it is written (<see cref="QueuedWrite.MessageGoes"/>).
    /// While nothing is asked, only when the frame shows a draft on Claude Code's prompt row, which the Enter then
    /// sends (one whose Enter Claude Code dropped); else "Nothing to send". Each case keeps its own words (the seventh
    /// review of 2026-11-27, L6): queued behind a message, a row with nothing on it by its turn skips this Enter
    /// alone, said as "Nothing to send", and what waits behind it goes on; a question drawn in between drops it and
    /// what waits behind it, which come back with that reason, Claude asked. Until then it dropped everything behind
    /// it in both cases, and the messages behind it said that Claude had asked. The eleventh review of 2026-11-30
    /// (L1): while the end of a message before it waits on a later frame (<see cref="_mark"/>), the last frame may still
    /// show that message from before the interrupt, so the Enter waits for its end, three seconds at most, then is
    /// said as not sent (Core's <see cref="MessageFlight.UndecidedWait"/>).
    /// </summary>
    private void EmptyFieldEnter()
    {
        var askedThen = _model.PromptPending;
        var waitedFor = WaitIdentity();
        if (!askedThen && _mark is not { Undecided: true } && _model.PromptDraft is not { Length: > 0 })
        {
            Refuse("Nothing to send");
            return;
        }

        // Dropped unasked with the queue, it is said (WritesDropped; the ninth review of 2026-11-29, L4). Behind a flight
        // that ends with a draft left on the row it goes no more (Core's MessageFlight.DropsEmptyEnter; the tenth
        // review, L1): it was pressed before that was said, and for a text with a hidden character it would be the
        // second Enter that is never sent.
        var ahead = _unsent.ToList();
        var firstAsked = -1L;
        _emptyEntersWaiting++;
        Enqueue(ClaudeCodeKeys.Enter, 50, () =>
        {
            // While the end of the message before it waits on a later frame, the last frame may still show that
            // message from before the interrupt: the Enter waits for its end (Core's MessageFlight.UndecidedWait; the
            // eleventh review of 2026-11-30, L1).
            var now = Environment.TickCount64;
            firstAsked = firstAsked < 0 ? now : firstAsked;
            var wait = askedThen ? WriteCheck.Goes : MessageFlight.UndecidedWait(_mark, now - firstAsked);
            if (wait == WriteCheck.NotYet)
            {
                return wait;
            }

            _emptyEntersWaiting--;
            if (wait == WriteCheck.Skip)
            {
                Announce(EventKind.NotSent, MessageFlight.EmptyEnterUndecidedSaid, false);
                return WriteCheck.Skip;
            }

            if (!askedThen && MessageFlight.DropsEmptyEnter(ahead))
            {
                Announce(EventKind.NotSent, MessageFlight.EmptyEnterBeforeDraftSaid, false);
                return WriteCheck.Skip;
            }

            if (askedThen ? QueuedWrite.MessageGoes(true, waitedFor, _model.PromptPending, WaitIdentity()) : !_model.PromptPending && _model.PromptDraft is { Length: > 0 })
            {
                // It sends the draft on the row: the watch of a flight whose end waited on a later frame is over (M2).
                _mark = askedThen ? _mark : null;
                return WriteCheck.Goes;
            }

            if (!askedThen && !_model.PromptPending)
            {
                Refuse("Nothing to send");
                return WriteCheck.Skip;
            }

            Refuse(NotSentWords());
            _givenBack = GivenBack.Asked;
            return WriteCheck.Over;
        });
        StartWrites();
    }

    /// <summary>
    /// FR-2.3a: since Claude Code 2.1.331 an interrupt can put the interrupted message back on Claude's prompt row,
    /// where the next message was typed after it and both went as one (the NVDA pass of 2026-11-24). After an
    /// interrupt, and after a message was given back that was typed in part or whole (<see cref="WritesDropped"/>),
    /// the row is emptied first: Ctrl+U for each of its lines, with Backspace between them, only while the row holds
    /// exactly that text, asked once as the first of them goes (<see cref="QueuedWrite.ClearGivenBack"/>, the same
    /// comparison as <see cref="ClaudeModel.PromptHolds"/>; the sixth review of 2026-11-27, F1: until then a given-back
    /// message's row was emptied whatever it showed, and a message counted as sent went with it). Otherwise nothing
    /// is cleared, and the next message waits for a bare row (<see cref="QueuedWrite.MessageFirst"/>), which says so
    /// when it does not come. Nothing is said here; the stream has no prompt row. Only a message whose Enter had not
    /// gone is ever given back (the eighth review of 2026-11-28, M-A), so its row was never seen holding it, and the
    /// row as last seen (the seventh review's L3, until then) has nothing to compare. The eleventh review of 2026-11-30
    /// (L1, FR-2.3a): an interrupted message is emptied only when it was seen taken (<see cref="MessageFlight.Restorable"/>);
    /// while the end of the message the interrupt cut still waits on a later frame (<see cref="_mark"/>), the first
    /// check waits for it (<see cref="MessageFlight.UndecidedWait"/>), since the last frame may be one from before the
    /// interrupt, and then empties the row only of that message, if it was seen taken.
    /// </summary>
    private void ClearRestoredMessage(Func<bool> messageGoes)
    {
        var interrupted = _interruptedSinceSend;
        var given = _rowHoldsUnsent;
        _interruptedSinceSend = false;
        _rowHoldsUnsent = null;
        var waiting = given is null && interrupted && _mark is { Undecided: true } ? _mark : null;
        var known = given ?? (interrupted ? _lastMessage : null);
        var lines = (waiting?.Text ?? known)?.Split('\n').Length ?? 0;
        if (Streams || lines == 0)
        {
            return;
        }

        bool? clears = null;
        var firstAsked = -1L;
        WriteCheck Clear()
        {
            if (clears is null)
            {
                if (waiting is not null)
                {
                    var now = Environment.TickCount64;
                    firstAsked = firstAsked < 0 ? now : firstAsked;
                    if (MessageFlight.UndecidedWait(_mark == waiting ? waiting : null, now - firstAsked) == WriteCheck.NotYet)
                    {
                        return messageGoes() ? WriteCheck.NotYet : Over();
                    }
                }

                var last = waiting is null ? known : waiting.Restorable;
                var check = last is null ? (messageGoes() ? WriteCheck.Skip : WriteCheck.Over) : QueuedWrite.ClearGivenBack(messageGoes(), _model.PromptHolds(last));
                if (check == WriteCheck.Over)
                {
                    _givenBack = GivenBack.Asked;
                    return check;
                }

                clears = check == WriteCheck.Goes;
                Log.Info(clears.Value
                    ? $"Claude's prompt held the message again ({lines} lines): emptied before the next one"
                    : "Claude's prompt row does not hold the message given back: nothing emptied");
            }

            return !messageGoes() ? Over() : clears.Value ? WriteCheck.Goes : WriteCheck.Skip;
        }

        WriteCheck Over()
        {
            _givenBack = GivenBack.Asked;
            return WriteCheck.Over;
        }

        for (var i = 0; i < lines; i++)
        {
            if (i > 0)
            {
                Enqueue(ClaudeCodeKeys.Backspace, 30, Clear);
            }

            Enqueue(ClaudeCodeKeys.CtrlU, 30, Clear);
        }
    }

    /// <summary>
    /// Claude → Send queued messages now (<see cref="AxClaudeKeys.SendNow"/>): Claude's Ctrl+X Ctrl+S, which makes it take up a
    /// message it holds without finishing the current step first (FR-2.8). The chord goes as two writes.
    /// </summary>
    private void SendNow()
    {
        if (Streams)
        {
            // stream-mode.md SM-5.7: the stream has no key for it; Claude Code takes a waiting message up by itself.
            SayNotWithStream();
            return;
        }

        if (_model.QueuedMessages == 0)
        {
            Announce("Nothing queued", false);
            return;
        }

        // The chord would go to what Claude Code asks, not to its prompt (KeyMayGoToClaude).
        if (!KeyMayGoToClaude())
        {
            return;
        }

        Enqueue(ClaudeCodeKeys.CtrlX, 30, still: null);
        Enqueue(ClaudeCodeKeys.CtrlS, 30, still: null);
        StartWrites();
        FlowActed(UserAction.SentNow);

        Announce("Sending now", false);
    }


    /// <summary>
    /// Escape to Claude (FR-2.3), and what is still queued to type goes: an answer typed out a key at a time must not
    /// land after it. Over the stream, the request that ends the running turn (stream-mode.md SM-5.3).
    /// The one command that sends Claude Code a key whatever it asks (<see cref="KeyMayGoToClaude"/> is not asked):
    /// it is the key that stops Claude, it must work at every moment, and its Escape is a no to whatever Claude Code
    /// asks, never a yes; at a question not yet heard it takes the question back, which the window then says.
    /// </summary>
    private void Interrupt()
    {
        if (Streams)
        {
            StreamInterrupt();
            return;
        }

        if (StoppedSaid())
        {
            return;
        }

        // A message Claude Code had not taken is given back with what was dropped (WritesDropped).
        InterruptWrites();
        // The keys of an answer still being typed out were just dropped: the user's act ends now, not when its last
        // key would have gone (UserActedNow(typing) in SendAnswer). Until 2026-11-27 the settle went on waiting for
        // those keys (AnsweredWait.SettleWaits), and after an interrupted answer of seventy characters nothing Claude
        // Code showed was acted on for four seconds. The area holds its keys as after any key of the user's.
        UserActedNow();
        Area.Hold(UserActionMs);
        // A question the screen shows ends with this key as with an answer (MarkWaitAnswered).
        MarkWaitAnswered();
        Write(ClaudeCodeKeys.Escape, still: null);
        _interruptedSinceSend = true;
        FrameAfterInterrupt();
        FlowActed(UserAction.Escaped);
    }

    /// <summary>
    /// The queue dropped as by the interrupt (<see cref="GivenBack.Interrupted"/>): a message whose Enter had not gone
    /// is given back, and a flight whose Enter went is cut short as interrupted (<see cref="WritesDropped"/>,
    /// <see cref="MessageFlight.CutShort"/>), a draft said before anything more is written (the tenth review of
    /// 2026-11-29, M4). <paramref name="why"/> is <see cref="GivenBack.Cleared"/> for the Send key menu's Ctrl+C, which
    /// clears Claude Code's row (the eleventh review of 2026-11-30, M4).
    /// </summary>
    private void InterruptWrites(GivenBack why = GivenBack.Interrupted)
    {
        _givenBack = why;
        ClearWrites();
        _givenBack = GivenBack.Asked;
    }

    /// <summary>An end the interrupt left to a later frame (<see cref="FlightEnd.Interrupted"/>) is decided by a frame with output after the interrupt (the eleventh review of 2026-11-30, M1): output Claude Code writes without the cursor's brackets makes such a frame once it has been quiet for a tenth of a second.</summary>
    private void FrameAfterInterrupt()
    {
        if (_mark is not null)
        {
            EndFrameWhenQuiet();
        }
    }

    /// <summary>Claude Code's next permission mode (FR-11): its own Shift+Tab, or over the stream the request that sets the next mode (stream-mode.md SM-5.4).</summary>
    private void NextPermissionMode()
    {
        if (Streams)
        {
            StreamNextMode();
            return;
        }

        if (StoppedSaid())
        {
            return;
        }

        // On plan approval Claude Code takes this key as an answer ("shift+tab to approve with this feedback"), and
        // at a file's question as "allow all edits": never to a question that has not been put to the user yet
        // (WaitsUnheard, as the message field's Enter), and never while Claude asks at all (the third review of
        // 2026-11-27: until then it went to a question inside its hold, a yes before a word of it was said). An
        // answer comes from the list, or with the list off from the message field.
        if (WaitsUnheard)
        {
            Refuse(QuestionOpensWords);
            return;
        }

        if (_model.PromptPending)
        {
            Refuse(ModeKeyWaitsWords);
            return;
        }

        Write(ClaudeCodeKeys.ShiftTab, still: null);
    }

    /// <summary>
    /// A key of Claude Code's own prompt and menus, as the terminal's bytes (FR-2.4). The stream has no prompt and no
    /// menu to take it: the one sentence (stream-mode.md SM-5.7).
    /// </summary>
    private void SendKey(string key)
    {
        if (Streams)
        {
            SayNotWithStream();
            return;
        }

        if (StoppedSaid())
        {
            return;
        }

        // Not to what Claude asks while the list shows it, or before it was put to the user (KeyMayGoToClaude).
        if (!KeyMayGoToClaude())
        {
            return;
        }

        // With the list off, a key of Claude Code's own can answer the question its screen shows (MarkWaitAnswered).
        MarkWaitAnswered();
        // Ctrl+C (or Escape) during a flight whose Enter went interrupts it, as the interrupt does, before the key goes
        // (the tenth review of 2026-11-29, M4: until then the key cleared the row under a flight still in the queue, and
        // its end was read off the row the key had emptied). The eleventh review of 2026-11-30 (M4): no frame is ended
        // here, which cut one in the middle of Claude Code's drawing. A frame with output after the Enter decides now,
        // and a draft it shows is said with Core's words that Ctrl+C clears it; else a frame with output after the key
        // decides (M1), and a bare row then is not counted as seen taken (MessageFlight.SeenTaken).
        var interrupts = (key == ClaudeCodeKeys.CtrlC || key == ClaudeCodeKeys.Escape) && _unsent.Any(one => one.Entered);
        if (interrupts)
        {
            InterruptWrites(key == ClaudeCodeKeys.CtrlC ? GivenBack.Cleared : GivenBack.Interrupted);
        }

        Write(key, still: null);
        _interruptedSinceSend |= key == ClaudeCodeKeys.CtrlC;
        if (interrupts)
        {
            FrameAfterInterrupt();
        }
    }
}
