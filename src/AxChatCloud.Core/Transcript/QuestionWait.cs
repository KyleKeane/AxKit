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

/// <summary>What showed a question that waited (<see cref="QuestionWait.Show"/>): in both, nothing is sent and the message is kept.</summary>
public enum QuestionShowing
{
    /// <summary>The message field's Enter, whatever the field holds.</summary>
    AtEnter,

    /// <summary>The user's key, Claude's question again (F7).</summary>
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

/// <summary>
/// A question that arrives while a message is being typed waits instead of taking the message field's place (SPEC.md
/// D33, Arrival; the maintainer's decision of 2026-12-19): the field keeps its text, its caret and the focus, the
/// question's sound and one sentence of its kind are heard ("Permission request waiting"), and it is shown when the
/// user presses Enter in the message field or asks for it with Claude's question again; nothing is sent then, and the
/// message stays in the field for after the answer.
/// The state and what each event makes of it, so that the window holds no rule of its own: the window tells it the
/// facts (what Claude asks, whether the message field has the focus and holds text) and does what it answers. No time
/// is part of any rule here. Nothing of a question's text, a path, a command or an id is in any word it gives: the
/// kind alone (<see cref="QuestionOpening.Kind"/>).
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

    /// <summary>
    /// What Claude waits on has settled (the window's settle, D33): <paramref name="asked"/> is the question, null for
    /// the field of the user's own words after an answer that asks for them; <paramref name="typing"/> whether the
    /// message field has the focus and holds text at this moment. It waits only when Claude asks it by itself (a
    /// question of Claude's, a permission request, an approval, as its first step) and the user is typing; the next
    /// question of a set after the user's answer, the field for his own words and the window's own lists are his
    /// doing and are shown, and so is a question whose arrival the user's Enter met before it was put to him
    /// (<see cref="EnterBeforeShown"/>). A question shown in place of one that waits is heard anew only when its kind or
    /// its core differs.
    /// </summary>
    public QuestionArrival Arrives(Question? asked, bool typing)
    {
        var enter = _enterBeforeShown;
        _enterBeforeShown = false;
        var byItself = asked is { ClaudeAsks: true } && (asked.Step is null || asked.Step.Value.Number == 1);
        if (!byItself || !typing || enter)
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

    /// <summary>Nothing waits any more (<see cref="QuestionWaitEnd"/> says why, for the record): true when a question waited unseen until now, so that the window records its end; the state is nothing in every case.</summary>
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

    /// <summary>The one sentence heard when a question starts to wait, never interrupting: "Question waiting", "Permission request waiting", "Approval waiting" (the kinds' words of <see cref="QuestionOpening.Kind"/>, as the questions' names have them). First drafts for the maintainer's ear.</summary>
    public string WaitingWords => KindWords + " waiting";

    /// <summary>The kind's words, "Permission request".</summary>
    private string KindWords => QuestionOpening.Kind(Kind, background: false);

    /// <summary>What the recent actions keep, and the log after <see cref="LogStart"/>, when a question that waited is shown: its kind and what showed it.</summary>
    public string ShownRecord(QuestionShowing why) => KindWords + why switch
    {
        QuestionShowing.AtEnter => " shown at Enter, the message kept",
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

    /// <summary>How each of the log's lines of a question that waits starts.</summary>
    public const string LogStart = "Question flow: ";
}
