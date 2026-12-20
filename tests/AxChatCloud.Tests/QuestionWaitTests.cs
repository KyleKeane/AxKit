using AxChatCloud.Core.Streaming;
using AxChatCloud.Core.Transcript;
using AxKit.Core;

namespace AxChatCloud.Tests;

/// <summary>
/// A question that arrives while a message is being typed waits (SPEC.md D33, Arrival; the maintainer's decision of
/// 2026-12-19): every event in every state of <see cref="QuestionWait"/>, and the words it gives, its kind alone. With
/// the switch Questions wait while I type, and the message an Enter owes a send after the answer.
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

    /// <summary>A question that waited, shown at the field's Enter with a plain message: the message is owed a send.</summary>
    private static QuestionWait Owing(string message = "and the tests too")
    {
        var wait = In(QuestionWaitState.Waits);
        Assert.True(wait.ShowAtEnter(TypedText.Message, message));
        Assert.True(wait.Owes);
        return wait;
    }

    [Fact]
    public void Nothing_waits_at_first()
    {
        var wait = new QuestionWait();
        Assert.Equal(QuestionWaitState.Nothing, wait.State);
        Assert.False(wait.Waiting);
        Assert.False(wait.Owes);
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
    [InlineData(QuestionWaitState.Nothing)]
    [InlineData(QuestionWaitState.Shown)]
    public void With_the_switch_off_a_question_is_shown_at_once_while_the_user_types(QuestionWaitState state)
    {
        // Questions wait while I type, off: what is built without the wait, the list starting on the question's row.
        var wait = In(state);
        Assert.Equal(QuestionArrival.Show, wait.Arrives(Asked(), typing: true, waitsWhileTyping: false));
        Assert.Equal(QuestionWaitState.Shown, wait.State);
        Assert.False(wait.Waiting);
        Assert.True(wait.StartsOnQuestion(typing: true, atKey: false));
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
        Assert.False(wait.Owes);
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

    // ---- the message an Enter owes a send (the maintainer's word of 2026-12-19) ----

    [Fact]
    public void Enter_with_a_plain_message_shows_the_question_and_owes_the_message_a_send()
    {
        var wait = In(QuestionWaitState.Waits);
        Assert.True(wait.ShowAtEnter(TypedText.Message, "and the tests too"));
        Assert.Equal(QuestionWaitState.Shown, wait.State);
        Assert.True(wait.Owes);
        // The list starts on the question's first row, as at any question shown at his Enter.
        Assert.True(wait.StartsOnQuestion(typing: false, atKey: false));
    }

    [Theory]
    [InlineData(TypedText.Command, "/compact")]
    [InlineData(TypedText.UnknownCommand, "/nosuchthing")]
    [InlineData(TypedText.ScreenCommand, "/hooks")]
    [InlineData(TypedText.ShellLine, "!dir")]
    [InlineData(TypedText.Message, "")]
    [InlineData(TypedText.Message, "   \n  ")]
    public void Enter_with_a_command_a_shell_line_or_blanks_shows_the_question_and_owes_nothing(TypedText typed, string field)
    {
        var wait = In(QuestionWaitState.Waits);
        Assert.True(wait.ShowAtEnter(typed, field));
        Assert.Equal(QuestionWaitState.Shown, wait.State);
        Assert.False(wait.Owes);
        Assert.False(QuestionWait.OwesASend(typed, field));
    }

    [Fact]
    public void The_users_key_shows_the_question_and_owes_nothing()
    {
        // F7 and Ctrl+Q keep the text unsent.
        var wait = In(QuestionWaitState.Waits);
        Assert.True(wait.Show());
        Assert.False(wait.Owes);
        wait.AnswerWritten();
        Assert.Equal(OwedOutcome.None, wait.Settled("and the tests too"));
    }

    [Theory]
    [InlineData(QuestionWaitState.Nothing)]
    [InlineData(QuestionWaitState.Shown)]
    public void Enter_with_no_question_waiting_shows_nothing_and_owes_nothing(QuestionWaitState state)
    {
        var wait = In(state);
        Assert.False(wait.ShowAtEnter(TypedText.Message, "and the tests too"));
        Assert.False(wait.Owes);
    }

    [Fact]
    public void The_message_is_sent_after_the_users_answer_is_written_and_nothing_waits()
    {
        var wait = Owing();
        wait.AnswerWritten();
        Assert.Equal(OwedOutcome.Send, wait.Settled("and the tests too"));
        Assert.False(wait.Owes);
        // Once.
        Assert.Equal(OwedOutcome.None, wait.Settled("and the tests too"));
    }

    [Fact]
    public void The_message_is_kept_when_the_question_ends_with_no_answer_of_the_users()
    {
        // Claude closed it by itself, or the area went by a way no end recorded: nothing sent.
        var wait = Owing();
        Assert.Equal(OwedOutcome.Kept, wait.Settled("and the tests too"));
        Assert.False(wait.Owes);
    }

    [Fact]
    public void The_message_is_kept_when_the_field_no_longer_holds_it_exactly()
    {
        var wait = Owing();
        wait.AnswerWritten();
        Assert.Equal(OwedOutcome.Kept, wait.Settled("and the tests too, and more"));
    }

    [Fact]
    public void Each_other_end_keeps_the_message_and_says_so_once()
    {
        // The take-back, every interrupt, Escape, a list of the window's own: the window drops what is owed.
        var wait = Owing();
        Assert.True(wait.DropOwed());
        Assert.False(wait.Owes);
        Assert.False(wait.DropOwed());
        // The settle says it once, with what it says there.
        Assert.Equal(OwedOutcome.Kept, wait.Settled("and the tests too"));
        Assert.Equal(OwedOutcome.None, wait.Settled("and the tests too"));
    }

    [Fact]
    public void A_question_after_an_end_owes_nothing_and_the_settle_after_its_answer_says_the_message_kept()
    {
        var wait = Owing();
        Assert.True(wait.DropOwed());
        // A question arrives before any settle said the message kept: it is heard first, and its answer sends nothing.
        Assert.Equal(QuestionArrival.Show, wait.Arrives(Asked(core: "Bash del other.txt"), typing: false));
        Assert.False(wait.Owes);
        Assert.False(wait.StartsOnQuestion(typing: false, atKey: false));
        wait.AnswerWritten();
        // The settle after that answer: the Enter that felt like a send does not end in silence. Once.
        Assert.Equal(OwedOutcome.Kept, wait.Settled("and the tests too"));
        Assert.Equal(OwedOutcome.None, wait.Settled("and the tests too"));
    }

    /// <summary>A kept message is said only while the field still holds exactly it: a field the user changed since is his own, and nothing is said of it, then or later.</summary>
    [Fact]
    public void A_kept_message_the_user_changed_since_is_said_no_more()
    {
        var wait = Owing();
        Assert.True(wait.DropOwed());
        Assert.Equal(QuestionArrival.Show, wait.Arrives(Asked(core: "Bash del other.txt"), typing: false));
        wait.AnswerWritten();
        Assert.Equal(OwedOutcome.None, wait.Settled("and the tests too, and more"));
        Assert.Equal(OwedOutcome.None, wait.Settled("and the tests too"));
    }

    /// <summary>Finding of 2026-12-19: an end that no settle followed left the kept sentence set, and the next owing was then kept, said wrongly and left owed.</summary>
    [Fact]
    public void A_new_owing_after_a_kept_message_not_yet_said_is_sent_after_its_answer()
    {
        var wait = Owing();
        Assert.True(wait.DropOwed());
        // No settle; a later question waits, and its Enter owes a new message.
        wait.End();
        Assert.Equal(QuestionArrival.Waits, wait.Arrives(Asked(), typing: true));
        Assert.True(wait.ShowAtEnter(TypedText.Message, "a new message"));
        wait.AnswerWritten();
        Assert.Equal(OwedOutcome.Send, wait.Settled("a new message"));
        Assert.False(wait.Owes);
        Assert.Equal(OwedOutcome.None, wait.Settled("a new message"));
    }

    [Fact]
    public void A_kept_message_not_yet_said_is_said_no_more_once_a_new_message_owed_or_sent()
    {
        var owedAgain = Owing();
        Assert.True(owedAgain.DropOwed());
        owedAgain.End();
        owedAgain.Arrives(Asked(), typing: true);
        Assert.True(owedAgain.ShowAtEnter(TypedText.Message, "a new message"));
        // Escape on the new question: kept again, and said once.
        Assert.True(owedAgain.DropOwed());
        Assert.Equal(OwedOutcome.Kept, owedAgain.Settled("a new message"));
        Assert.Equal(OwedOutcome.None, owedAgain.Settled("a new message"));

        var sent = Owing();
        Assert.True(sent.DropOwed());
        sent.MessageSent();
        Assert.Equal(OwedOutcome.None, sent.Settled(string.Empty));
    }

    /// <summary>A stop or a restart leaves nothing owed and nothing unsaid that a later run can meet: no settle follows a stop.</summary>
    [Fact]
    public void A_stop_forgets_the_owed_message_and_a_later_run_says_nothing_stale_and_sends_nothing()
    {
        var wait = Owing();
        wait.AnswerWritten();
        Assert.True(wait.Forget());
        Assert.False(wait.Owes);
        Assert.False(wait.Forget());
        wait.End();
        // The later run: a question shown, answered and closed.
        Assert.Equal(QuestionArrival.Show, wait.Arrives(Asked(), typing: false));
        wait.AnswerWritten();
        Assert.Equal(OwedOutcome.None, wait.Settled("and the tests too"));
        Assert.Equal(QuestionArrival.Waits, wait.Arrives(Asked(), typing: true));
    }

    [Fact]
    public void An_end_with_no_settle_then_a_question_of_a_later_run_says_nothing_stale_and_sends_nothing()
    {
        var wait = Owing();
        Assert.True(wait.DropOwed());
        wait.End();
        Assert.Equal(QuestionArrival.Show, wait.Arrives(Asked(), typing: false));
        wait.AnswerWritten();
        // The field holds other words by then: nothing of the earlier message is said, and nothing is sent.
        Assert.Equal(OwedOutcome.None, wait.Settled("other words"));
        Assert.False(wait.Owes);
    }

    /// <summary>Finding of 2026-12-19: the interrupt in the moment after the answer, before the settle, ends the owing; the settle then sends nothing.</summary>
    [Fact]
    public void An_end_after_the_answer_and_before_the_settle_keeps_the_message()
    {
        var wait = Owing();
        wait.AnswerWritten();
        Assert.True(wait.DropOwed());
        Assert.Equal(OwedOutcome.Kept, wait.Settled("and the tests too"));
    }

    /// <summary>Finding of 2026-12-19: never a send under an AI assistant's request, a list or a notice.</summary>
    [Fact]
    public void The_message_is_kept_when_something_shows_over_the_field_at_the_settle()
    {
        var wait = Owing();
        wait.AnswerWritten();
        Assert.Equal(OwedOutcome.Kept, wait.Settled("and the tests too", nothingOver: false));
        Assert.False(wait.Owes);
        Assert.Equal(OwedOutcome.None, wait.Settled("and the tests too"));
    }

    /// <summary>Finding of 2026-12-19: the switch turned off while a question waits; the Enter that shows it owes nothing.</summary>
    [Fact]
    public void Enter_with_the_switch_off_shows_the_question_and_owes_nothing()
    {
        var wait = In(QuestionWaitState.Waits);
        Assert.True(wait.ShowAtEnter(TypedText.Message, "and the tests too", waitsWhileTyping: false));
        Assert.Equal(QuestionWaitState.Shown, wait.State);
        Assert.False(wait.Owes);
        wait.AnswerWritten();
        Assert.Equal(OwedOutcome.None, wait.Settled("and the tests too"));
    }

    [Fact]
    public void A_message_sent_by_the_users_own_way_before_the_settle_is_owed_nothing_and_nothing_is_said()
    {
        var wait = Owing();
        wait.AnswerWritten();
        wait.MessageSent();
        Assert.False(wait.Owes);
        Assert.Equal(OwedOutcome.None, wait.Settled(string.Empty));
    }

    [Fact]
    public void An_end_of_a_question_waiting_unseen_leaves_a_message_owed_to_its_own_end()
    {
        var wait = Owing();
        wait.End();
        Assert.True(wait.Owes);
    }

    [Fact]
    public void A_second_question_after_the_answer_is_shown_at_once_and_the_send_waits_behind_it()
    {
        var wait = Owing();
        wait.AnswerWritten();
        // Claude asks again the moment the answer goes, and the message field would count as typed in: shown at once,
        // on its first row.
        Assert.Equal(QuestionArrival.Show, wait.Arrives(Asked(core: "Bash del other.txt"), typing: true));
        Assert.True(wait.StartsOnQuestion(typing: false, atKey: false));
        // Its answer not given yet: nothing is sent.
        Assert.Equal(OwedOutcome.Kept, Clone(wait).Settled("and the tests too"));
        wait.AnswerWritten();
        Assert.Equal(OwedOutcome.Send, wait.Settled("and the tests too"));
    }

    [Fact]
    public void The_steps_of_a_set_are_answered_once_and_the_send_follows_the_last()
    {
        var wait = In(QuestionWaitState.Waits);
        Assert.True(wait.ShowAtEnter(TypedText.Message, "and the tests too"));
        // Step 2 after his first answer, which writes nothing yet.
        Assert.Equal(QuestionArrival.Show, wait.Arrives(Asked(AskType.Question, null, (2, 2)), typing: false));
        Assert.True(wait.Owes);
        // The whole set's answer is written once, after the last step.
        wait.AnswerWritten();
        Assert.Equal(OwedOutcome.Send, wait.Settled("and the tests too"));
    }

    [Fact]
    public void The_field_of_the_users_own_words_keeps_the_send_waiting_for_its_answer()
    {
        var wait = Owing();
        Assert.Equal(QuestionArrival.Show, wait.Arrives(null, typing: false));
        wait.AnswerWritten();
        Assert.Equal(OwedOutcome.Send, wait.Settled("and the tests too"));
    }

    [Fact]
    public void A_second_question_taken_back_after_the_answer_keeps_the_message()
    {
        var wait = Owing();
        wait.AnswerWritten();
        Assert.Equal(QuestionArrival.Show, wait.Arrives(Asked(core: "Bash del other.txt"), typing: false));
        Assert.True(wait.DropOwed());
        Assert.Equal(OwedOutcome.Kept, wait.Settled("and the tests too"));
    }

    [Fact]
    public void A_question_after_the_send_waits_again_while_the_user_types()
    {
        var wait = Owing();
        wait.AnswerWritten();
        Assert.Equal(OwedOutcome.Send, wait.Settled("and the tests too"));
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
            wait.ShownRecord(QuestionShowing.AtEnter, owed: true),
            wait.ShownRecord(QuestionShowing.AtKey),
            wait.EndedRecord(QuestionWaitEnd.TakenBack),
            wait.EndedRecord(QuestionWaitEnd.Interrupted),
            wait.EndedRecord(QuestionWaitEnd.Stopped),
            wait.EndedRecord(QuestionWaitEnd.NothingWaits),
            wait.OwedSentRecord,
            wait.OwedKeptRecord,
        ];
        Assert.Equal(records.Length, records.Distinct().Count());
        foreach (var record in records)
        {
            Assert.StartsWith("Permission request", record, StringComparison.Ordinal);
            Assert.DoesNotContain("del", record, StringComparison.Ordinal);
            Assert.DoesNotContain("Bash", record, StringComparison.Ordinal);
        }

        Assert.Equal("Permission request shown at Enter, the message kept", wait.ShownRecord(QuestionShowing.AtEnter));
        Assert.Equal("Permission request shown at Enter, the message owed a send", wait.ShownRecord(QuestionShowing.AtEnter, owed: true));
        Assert.Equal("Permission request answered, the owed message sent", wait.OwedSentRecord);
        Assert.Equal("Permission request ended, the owed message kept, not sent", wait.OwedKeptRecord);
        Assert.Equal("Permission request waiting ended: Claude Code took it back", wait.EndedRecord(QuestionWaitEnd.TakenBack));
        Assert.Equal("Message not sent, still in the field", QuestionWait.OwedKeptWords);
    }

    /// <summary>A copy of a wait owing a send, in the same state, for a branch of a test.</summary>
    private static QuestionWait Clone(QuestionWait from)
    {
        var copy = Owing();
        Assert.Equal(QuestionArrival.Show, copy.Arrives(Asked(core: "Bash del other.txt"), typing: true));
        Assert.Equal(from.Owes, copy.Owes);
        return copy;
    }
}
