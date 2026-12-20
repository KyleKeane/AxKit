using AxChatCloud.Core.Streaming;
using AxKit.Core;

namespace AxChatCloud.Core.Transcript;

/// <summary>Where a question of Claude's stands in the window (SPEC.md D33, Arrival): nothing waits, it waits behind a message being typed and is not shown, or the control area shows it.</summary>
public enum QuestionWaitState
{
    Nothing,
    Waits,
    Shown,
}

/// <summary>What the window does with what Claude waits on as it settles (<see cref="QuestionWait.Arrives"/>).</summary>
public enum QuestionArrival
{
    /// <summary>Shown in the control area, as every question was before 2026-12-19.</summary>
    Show,

    /// <summary>Not shown: it waits behind the message being typed, and its sound and its one sentence are heard.</summary>
    Waits,

    /// <summary>Not shown, in place of one that waited already of the same kind and core: nothing is heard again.</summary>
    WaitsStill,
}

/// <summary>What showed a question that waited (<see cref="QuestionWait.Show"/>): in both, nothing is sent then and the message is kept.</summary>
public enum QuestionShowing
{
    /// <summary>The message field's Enter, whatever the field holds; a plain message is then owed a send (<see cref="QuestionWait.ShowAtEnter"/>).</summary>
    AtEnter,

    /// <summary>The user's key, Claude's question again (F7, Ctrl+Q): the message is kept and owed nothing.</summary>
    AtKey,
}

/// <summary>Why a question that waited unseen no longer waits (<see cref="QuestionWait.End"/>).</summary>
public enum QuestionWaitEnd
{
    /// <summary>Claude Code took it back on its stream (stream-mode.md SM-7.3).</summary>
    TakenBack,

    /// <summary>The interrupt answered it no (SM-5.3).</summary>
    Interrupted,

    /// <summary>Claude Code stopped or was started again, and the question went with it.</summary>
    Stopped,

    /// <summary>Nothing waits any more, by another way than the three above.</summary>
    NothingWaits,
}

/// <summary>What becomes of a message owed a send when nothing waits on the user any more (<see cref="QuestionWait.Settled"/>).</summary>
public enum OwedOutcome
{
    /// <summary>No message was owed a send.</summary>
    None,

    /// <summary>The question, with every step and every question that came behind it, was answered by the user: the message goes now, through the field's own Enter.</summary>
    Send,

    /// <summary>The question ended another way, or the field no longer holds the message: nothing is sent, and the text stays in the field.</summary>
    Kept,
}

/// <summary>
/// A question that arrives while a message is being typed waits instead of taking the message field's place (SPEC.md
/// D33, Arrival; the maintainer's decision of 2026-12-19), while the user's switch, Questions wait while I type, is on:
/// the field keeps its text, its caret and the focus, the question's sound and one sentence of its kind are heard
/// ("Permission request waiting"), and it is shown when the user presses Enter in the message field or asks for it
/// with Claude's question again; nothing is sent then. The Enter that shows it owes the message a send (the
/// maintainer's word of 2026-12-19: "maybe you could just send that message after the question reply has been
/// processed"): once the user has answered the question, and every question that came behind it, and the answer is
/// written to Claude Code, the window sends the message by the field's own way; if the question ends any other way,
/// nothing is sent and the text stays in the field.
/// The state and what each event makes of it, so that the window holds no rule of its own: the window tells it the
/// facts (what Claude asks, whether the message field is the active control and holds text, the switch, what the
/// field holds and what it is to the run) and does what it answers. No time is part of any rule here. Nothing of a
/// question's text, a path, a command or an id is in any word it gives: the kind alone
/// (<see cref="QuestionOpening.Kind"/>).
/// </summary>
public sealed class QuestionWait
{
    /// <summary>Where the question stands now.</summary>
    public QuestionWaitState State { get; private set; }

    /// <summary>The kind of the question that waits or was shown last (a question, a permission request, an approval).</summary>
    public AskType Kind { get; private set; }

    /// <summary>The core of the question that waits (<see cref="Question.Core"/>): a permission request's tool and target, null for the others.</summary>
    private string? _core;

    /// <summary>The message field's Enter came before the question was put to the user, and was refused: the arrival is then shown, as the refusal said.</summary>
    private bool _enterBeforeShown;

    /// <summary>The message the Enter that showed a waiting question owes a send, exactly as the field held it; null when none is owed.</summary>
    private string? _owed;

    /// <summary>The user's answer was written to Claude Code since the last question was shown while a message is owed a send.</summary>
    private bool _answered;

    /// <summary>
    /// What Claude waits on has settled (the window's settle, D33): <paramref name="asked"/> is the question, null for
    /// the field of the user's own words after an answer that asks for them; <paramref name="typing"/> whether the
    /// message field is the window's active control and holds text at this moment; <paramref name="waitsWhileTyping"/>
    /// the user's switch, Questions wait while I type (on in a new install). It waits only when the switch is on,
    /// Claude asks it by itself (a question of Claude's, a permission request, an approval, as its first step) and the
    /// user is typing; the next question of a set after the user's answer, the field for his own words and the
    /// window's own lists are his doing and are shown, and so is a question whose arrival the user's Enter met before
    /// it was put to him (<see cref="EnterBeforeShown"/>), and every question while a message is owed a send: that
    /// one is shown at once, and the send waits behind it too. A question shown in place of one that waits is heard
    /// anew only when its kind or its core differs. A message kept by an end and not yet said so (<see cref="DropOwed"/>)
    /// stays to be said: what arrives is heard first, and the settle after its answer says the message kept
    /// (<see cref="Settled"/>), so that an Enter that felt like a send never ends in silence.
    /// </summary>
    public QuestionArrival Arrives(Question? asked, bool typing, bool waitsWhileTyping = true)
    {
        var enter = _enterBeforeShown;
        _enterBeforeShown = false;
        var byItself = asked is { ClaudeAsks: true } && (asked.Step is null || asked.Step.Value.Number == 1);
        if (Owes && asked is { ClaudeAsks: true })
        {
            // A question of Claude's after the answer, or in place of the one shown: the send follows its answer too.
            _answered = false;
        }

        if (!waitsWhileTyping || !byItself || !typing || enter || Owes)
        {
            State = QuestionWaitState.Shown;
            if (asked is not null)
            {
                Kind = asked.Kind;
            }

            return QuestionArrival.Show;
        }

        var same = State == QuestionWaitState.Waits && asked!.Kind == Kind && asked.Core == _core;
        State = QuestionWaitState.Waits;
        Kind = asked!.Kind;
        _core = asked.Core;
        return same ? QuestionArrival.WaitsStill : QuestionArrival.Waits;
    }

    /// <summary>
    /// The message field's Enter was refused because what Claude waits on had not been put to the user yet (D33,
    /// <c>FieldWaitsForQuestion</c>, "its question opens in a moment"): the arrival that follows is shown, so that those
    /// words stay true. Nothing while a question waits: then the Enter shows it.
    /// </summary>
    public void EnterBeforeShown()
    {
        if (State != QuestionWaitState.Waits)
        {
            _enterBeforeShown = true;
        }
    }

    /// <summary>The user's Enter or key (<see cref="QuestionShowing"/>): true when a question waited and is to be shown now; false, and nothing changes, otherwise.</summary>
    public bool Show()
    {
        if (State != QuestionWaitState.Waits)
        {
            return false;
        }

        State = QuestionWaitState.Shown;
        return true;
    }

    /// <summary>
    /// The message field's Enter while a question waits (<see cref="QuestionShowing.AtEnter"/>): the question is shown
    /// as by <see cref="Show"/>, and <paramref name="field"/>, the field's text as it is, is owed a send when it is a
    /// plain message (<see cref="OwesASend"/>) and the user's switch, <paramref name="waitsWhileTyping"/>, is on at this
    /// Enter: with it off (turned off while the question waited) nothing is owed, and the text comes back to the field
    /// unsent after the answer, as off says. A kept message not yet said so is said no more. True when a question waited
    /// and is to be shown now.
    /// </summary>
    public bool ShowAtEnter(TypedText typed, string field, bool waitsWhileTyping = true)
    {
        if (!Show())
        {
            return false;
        }

        _kept = null;
        if (waitsWhileTyping && OwesASend(typed, field))
        {
            _owed = field;
            _answered = false;
        }

        return true;
    }

    /// <summary>
    /// Whether the field's text at the Enter that shows a waiting question is owed a send: a plain message
    /// (<see cref="TypedText.Message"/>) with more than blanks. A slash command, a name taken as one, a <c>!</c> line
    /// and an empty field owe nothing: nothing runs after the answer that the user did not send himself (FR-2.10,
    /// bundle rule 11).
    /// </summary>
    public static bool OwesASend(TypedText typed, string field) => typed == TypedText.Message && field.Trim().Length > 0;

    /// <summary>A message is owed a send: the field holds it, and it cannot be edited until it goes or is kept.</summary>
    public bool Owes => _owed is not null;

    /// <summary>The user's answer to a question of Claude's was written to Claude Code (the window's one place that writes his answer, not a no of the interrupt or of Escape): with a message owed, it may now follow.</summary>
    public void AnswerWritten()
    {
        if (Owes)
        {
            _answered = true;
        }
    }

    /// <summary>
    /// Nothing waits on the user any more (the window's settle): a message owed is sent when the user's answer was
    /// written since the last question shown, <paramref name="field"/>, the field's text now, is still exactly the
    /// message, and <paramref name="nothingOver"/>: the control area shows nothing and no notice is open (never a send
    /// under an AI assistant's request or any list); kept otherwise. Either way it is owed no more. With none owed, a
    /// message an end kept (<see cref="DropOwed"/>) gives <see cref="OwedOutcome.Kept"/> once, at the first settle
    /// where nothing waits, a question answered in between or not, while the field still holds exactly that message:
    /// a field the user has changed since is his own again, and nothing is said of it.
    /// </summary>
    public OwedOutcome Settled(string field, bool nothingOver = true)
    {
        if (Owes)
        {
            var send = _answered && nothingOver && field == _owed;
            _owed = null;
            _answered = false;
            _kept = null;
            return send ? OwedOutcome.Send : OwedOutcome.Kept;
        }

        if (_kept is not null)
        {
            var still = field == _kept;
            _kept = null;
            return still ? OwedOutcome.Kept : OwedOutcome.None;
        }

        return OwedOutcome.None;
    }

    /// <summary>
    /// The question ended by another way than the user's answer, or the user ended the owing after his answer (taken
    /// back, every interrupt, Escape, a list of the window's own opened): a message owed is kept unsent, owed nothing by
    /// any question after it, and the next settle with nothing waiting gives <see cref="OwedOutcome.Kept"/> once, so that
    /// the window says so with what it says there and not on top of the words of the end itself ("Cancelled"); a
    /// question that arrives first is answered first and the settle after it says so; a new owing or a send takes
    /// its place and nothing is said. A stop is <see cref="Forget"/>. True when one was owed, so that the window lets
    /// the field be edited again.
    /// </summary>
    public bool DropOwed()
    {
        var owed = Owes;
        if (owed)
        {
            _kept = _owed;
        }

        _owed = null;
        _answered = false;
        return owed;
    }

    /// <summary>
    /// A message went from the field (the window's one way of sending a message): one owed a send is owed no more and
    /// nothing is said of it, whether it was the owed send itself or the user's own send in the moment before the
    /// settle (Actions, Send message after the answer, while the area still showed).
    /// </summary>
    public void MessageSent()
    {
        _owed = null;
        _answered = false;
        _kept = null;
    }

    /// <summary>
    /// Claude Code stopped or was started again (a stop, Force restart, New session, a folder change, an end of its
    /// own): nothing is owed and nothing is left to say, so that no later run meets a message of this one. No settle
    /// follows a stop to say a kept message, and a sentence raised at the stop would fall on "Claude stopped": the text
    /// stays in the field, editable, unsaid. True when one was owed, so that the window lets the field be edited again.
    /// </summary>
    public bool Forget()
    {
        var owed = Owes;
        _owed = null;
        _answered = false;
        _kept = null;
        return owed;
    }

    /// <summary>The message an end kept unsent (<see cref="DropOwed"/>), exactly as the field held it, while no settle has said so yet; null otherwise, and never set while one is owed.</summary>
    private string? _kept;

    /// <summary>Nothing waits any more (<see cref="QuestionWaitEnd"/> says why, for the record): true when a question waited unseen until now, so that the window records its end; the state is nothing in every case. A message owed a send is not touched here (<see cref="DropOwed"/>).</summary>
    public bool End()
    {
        var waited = State == QuestionWaitState.Waits;
        State = QuestionWaitState.Nothing;
        _enterBeforeShown = false;
        _core = null;
        return waited;
    }

    /// <summary>A question waits behind the message and is not shown.</summary>
    public bool Waiting => State == QuestionWaitState.Waits;

    /// <summary>
    /// Whether the list of a question shown now starts on the question's first row (<see cref="QuestionRows.For"/>'s
    /// typing): the user types a message as it arrives (<paramref name="typing"/>), it waited and is shown at his Enter
    /// or key (<paramref name="atKey"/>), or a message is owed a send behind it.
    /// </summary>
    public bool StartsOnQuestion(bool typing, bool atKey) => typing || atKey || Owes;

    /// <summary>The one sentence heard when a question starts to wait, never interrupting: "Question waiting", "Permission request waiting", "Approval waiting" (the kinds' words of <see cref="QuestionOpening.Kind"/>, as the questions' names have them). First drafts for the maintainer's ear.</summary>
    public string WaitingWords => KindWords + " waiting";

    /// <summary>The one sentence heard when a message owed a send is kept unsent, never interrupting. A first draft for the maintainer's ear.</summary>
    public const string OwedKeptWords = "Message not sent, still in the field";

    /// <summary>The kind's words, "Permission request".</summary>
    private string KindWords => QuestionOpening.Kind(Kind, background: false);

    /// <summary>What the recent actions keep, and the log after <see cref="LogStart"/>, when a question that waited is shown: its kind, what showed it, and whether the message is owed a send.</summary>
    public string ShownRecord(QuestionShowing why, bool owed = false) => KindWords + why switch
    {
        QuestionShowing.AtEnter => owed ? " shown at Enter, the message owed a send" : " shown at Enter, the message kept",
        _ => " shown at the user's key, the message kept",
    };

    /// <summary>What the recent actions keep, and the log after <see cref="LogStart"/>, when a question that waited unseen ends: its kind and why.</summary>
    public string EndedRecord(QuestionWaitEnd why) => KindWords + " waiting ended: " + why switch
    {
        QuestionWaitEnd.TakenBack => "Claude Code took it back",
        QuestionWaitEnd.Interrupted => "the interrupt answered it no",
        QuestionWaitEnd.Stopped => "Claude stopped",
        _ => "nothing waits any more",
    };

    /// <summary>The record when a message owed a send goes, after the user's answer.</summary>
    public string OwedSentRecord => KindWords + " answered, the owed message sent";

    /// <summary>The record when a message owed a send is kept unsent.</summary>
    public string OwedKeptRecord => KindWords + " ended, the owed message kept, not sent";

    /// <summary>How each of the log's lines of a question that waits starts.</summary>
    public const string LogStart = "Question flow: ";
}
