using AxChatCloud.Core.Transcript;
using AxKit.Core;

namespace AxChatCloud.Tests;

/// <summary>
/// A question that arrives while a message is being typed waits (SPEC.md D33, Arrival; the maintainer's decision of
/// 2026-12-19): every event in every state of <see cref="QuestionWait"/>, and the words it gives, its kind alone.
/// </summary>
public class QuestionWaitTests
{
    private static Question Asked(AskType kind = AskType.Permission, string? core = "Bash del notes.txt", (int, int)? step = null, bool claudeAsks = true) =>
        new("Claude asks to use Bash: del notes.txt", ["Asked by Claude, an AI: read the explanation before you allow it"], [new QuestionOption("1", "No"), new QuestionOption("3", "Yes, once")])
        {
            Kind = kind,
            Core = core,
            Step = step,
            ClaudeAsks = claudeAsks,
        };

    /// <summary>A wait in each of the three states: nothing, a question waiting, a question shown.</summary>
    private static QuestionWait In(QuestionWaitState state)
    {
        var wait = new QuestionWait();
        if (state == QuestionWaitState.Waits)
        {
            Assert.Equal(QuestionArrival.Waits, wait.Arrives(Asked(), typing: true));
        }
        else if (state == QuestionWaitState.Shown)
        {
            Assert.Equal(QuestionArrival.Show, wait.Arrives(Asked(), typing: false));
        }

        Assert.Equal(state, wait.State);
        return wait;
    }

    [Fact]
    public void Nothing_waits_at_first()
    {
        var wait = new QuestionWait();
        Assert.Equal(QuestionWaitState.Nothing, wait.State);
        Assert.False(wait.Waiting);
    }

    [Theory]
    [InlineData(QuestionWaitState.Nothing)]
    [InlineData(QuestionWaitState.Shown)]
    public void A_question_of_Claudes_that_arrives_while_the_user_types_waits(QuestionWaitState state)
    {
        var wait = In(state);
        Assert.Equal(QuestionArrival.Waits, wait.Arrives(Asked(), typing: true));
        Assert.Equal(QuestionWaitState.Waits, wait.State);
        Assert.True(wait.Waiting);
    }

    [Theory]
    [InlineData(QuestionWaitState.Nothing)]
    [InlineData(QuestionWaitState.Waits)]
    [InlineData(QuestionWaitState.Shown)]
    public void A_question_that_arrives_while_the_user_does_not_type_is_shown_as_before(QuestionWaitState state)
    {
        var wait = In(state);
        Assert.Equal(QuestionArrival.Show, wait.Arrives(Asked(), typing: false));
        Assert.Equal(QuestionWaitState.Shown, wait.State);
    }

    [Theory]
    [InlineData(AskType.Question)]
    [InlineData(AskType.Permission)]
    [InlineData(AskType.Approval)]
    public void Each_kind_Claude_asks_by_itself_waits(AskType kind)
    {
        var wait = new QuestionWait();
        Assert.Equal(QuestionArrival.Waits, wait.Arrives(Asked(kind, core: null), typing: true));
        Assert.Equal(kind, wait.Kind);
    }

    [Theory]
    [InlineData(QuestionWaitState.Nothing)]
    [InlineData(QuestionWaitState.Waits)]
    [InlineData(QuestionWaitState.Shown)]
    public void What_the_user_brought_is_shown_while_he_types(QuestionWaitState state)
    {
        // The next question of a set after his answer, the field for his own words (no question), a list of the
        // window's own (Claude asks nothing there): his doing, shown as before.
        foreach (var asked in new Question?[] { Asked(AskType.Question, null, (2, 2)), null, Asked(AskType.Question, null, claudeAsks: false) })
        {
            var wait = In(state);
            Assert.Equal(QuestionArrival.Show, wait.Arrives(asked, typing: true));
            Assert.Equal(QuestionWaitState.Shown, wait.State);
        }
    }

    [Fact]
    public void The_first_question_of_a_set_waits()
    {
        Assert.Equal(QuestionArrival.Waits, new QuestionWait().Arrives(Asked(AskType.Question, null, (1, 2)), typing: true));
    }

    [Fact]
    public void A_question_in_place_of_one_that_waits_is_heard_again_only_when_its_kind_or_core_differs()
    {
        var wait = In(QuestionWaitState.Waits);
        Assert.Equal(QuestionArrival.WaitsStill, wait.Arrives(Asked(), typing: true));
        Assert.Equal(QuestionArrival.Waits, wait.Arrives(Asked(core: "Bash del other.txt"), typing: true));
        Assert.Equal(QuestionArrival.Waits, wait.Arrives(Asked(AskType.Approval, core: "Bash del other.txt"), typing: true));
        Assert.Equal(QuestionWaitState.Waits, wait.State);
        Assert.Equal(AskType.Approval, wait.Kind);
    }

    [Fact]
    public void A_question_after_one_that_ended_is_heard_whatever_its_kind()
    {
        var wait = In(QuestionWaitState.Waits);
        Assert.True(wait.End());
        Assert.Equal(QuestionArrival.Waits, wait.Arrives(Asked(), typing: true));
    }

    [Fact]
    public void A_question_shown_and_then_asked_again_while_the_user_types_is_heard()
    {
        var wait = In(QuestionWaitState.Shown);
        Assert.Equal(QuestionArrival.Waits, wait.Arrives(Asked(), typing: true));
    }

    [Theory]
    [InlineData(QuestionWaitState.Nothing, false, QuestionWaitState.Nothing)]
    [InlineData(QuestionWaitState.Waits, true, QuestionWaitState.Shown)]
    [InlineData(QuestionWaitState.Shown, false, QuestionWaitState.Shown)]
    public void The_users_Enter_or_key_shows_only_a_question_that_waits(QuestionWaitState state, bool shows, QuestionWaitState after)
    {
        var wait = In(state);
        Assert.Equal(shows, wait.Show());
        Assert.Equal(after, wait.State);
        // A second press shows nothing more.
        Assert.False(wait.Show());
    }

    [Theory]
    [InlineData(QuestionWaitState.Nothing, false)]
    [InlineData(QuestionWaitState.Waits, true)]
    [InlineData(QuestionWaitState.Shown, false)]
    public void An_end_says_whether_a_question_waited_unseen(QuestionWaitState state, bool waited)
    {
        var wait = In(state);
        Assert.Equal(waited, wait.End());
        Assert.Equal(QuestionWaitState.Nothing, wait.State);
        Assert.False(wait.End());
    }

    [Theory]
    [InlineData(QuestionWaitState.Nothing)]
    [InlineData(QuestionWaitState.Shown)]
    public void An_Enter_refused_before_the_question_was_put_to_the_user_has_the_arrival_shown(QuestionWaitState state)
    {
        // "Not sent: Claude asks something, and its question opens in a moment" stays true.
        var wait = In(state);
        wait.EnterBeforeShown();
        Assert.Equal(QuestionArrival.Show, wait.Arrives(Asked(), typing: true));
        // Once: the next arrival is decided by the field again.
        Assert.Equal(QuestionArrival.Waits, wait.Arrives(Asked(core: "Bash del other.txt"), typing: true));
    }

    [Fact]
    public void An_Enter_while_a_question_waits_marks_nothing_for_the_next_arrival()
    {
        var wait = In(QuestionWaitState.Waits);
        wait.EnterBeforeShown();
        Assert.Equal(QuestionArrival.WaitsStill, wait.Arrives(Asked(), typing: true));
    }

    [Fact]
    public void An_end_forgets_an_Enter_refused_before_the_question_was_put_to_the_user()
    {
        var wait = new QuestionWait();
        wait.EnterBeforeShown();
        wait.End();
        Assert.Equal(QuestionArrival.Waits, wait.Arrives(Asked(), typing: true));
    }

    [Theory]
    [InlineData(AskType.Question, "Question waiting")]
    [InlineData(AskType.Permission, "Permission request waiting")]
    [InlineData(AskType.Approval, "Approval waiting")]
    public void The_sentence_names_the_kind_alone(AskType kind, string words)
    {
        var wait = new QuestionWait();
        wait.Arrives(Asked(kind), typing: true);
        Assert.Equal(words, wait.WaitingWords);
    }

    [Fact]
    public void The_records_hold_the_kind_and_the_moment_and_nothing_of_the_question()
    {
        var wait = new QuestionWait();
        wait.Arrives(Asked(), typing: true);
        string[] records =
        [
            wait.WaitingWords,
            wait.ShownRecord(QuestionShowing.AtEnter),
            wait.ShownRecord(QuestionShowing.AtKey),
            wait.EndedRecord(QuestionWaitEnd.TakenBack),
            wait.EndedRecord(QuestionWaitEnd.Interrupted),
            wait.EndedRecord(QuestionWaitEnd.Stopped),
            wait.EndedRecord(QuestionWaitEnd.NothingWaits),
        ];
        Assert.Equal(records.Length, records.Distinct().Count());
        foreach (var record in records)
        {
            Assert.StartsWith("Permission request", record, StringComparison.Ordinal);
            Assert.DoesNotContain("del", record, StringComparison.Ordinal);
            Assert.DoesNotContain("Bash", record, StringComparison.Ordinal);
        }

        Assert.Equal("Permission request shown at Enter, the message kept", wait.ShownRecord(QuestionShowing.AtEnter));
        Assert.Equal("Permission request waiting ended: Claude Code took it back", wait.EndedRecord(QuestionWaitEnd.TakenBack));
    }
}
