using AxChatCloud.Core.Transcript;
using AxKit.Core;

namespace AxChatCloud.Tests;

/// <summary>
/// The rows of a question's list (SPEC.md D33, Rows and Arrival; the maintainer's decisions of 2026-12-19): the list of
/// a question Claude asks has the question's own lines as rows above the answers, always; nothing answers on them; the
/// list starts on the first answer, and on the question's first row when it arrives while a message is typed or takes
/// the place of a list that started so; every index from a row to an answer subtracts the question's rows, however
/// many; the answers keep their keys, labels and order; a list put in place of one the user has not answered keeps his
/// place; every question Claude asks ends with the short instruction, which is no row.
/// </summary>
[Trait("Holds", "answers")]
public class QuestionRowsTests
{
    private const string Caution = "Asked by Claude, an AI: read the explanation before you allow it";

    private static readonly QuestionOption[] Permission = [new("1", "No", Current: true), new("2", "No, and tell Claude why"), new("3", "Yes, once")];

    private static readonly string[] Labels = ["1. No, Bash del notes.txt", "2. No, and tell Claude why, Bash del notes.txt", "3. Yes, once, Bash del notes.txt"];

    /// <summary>A permission request whose text is <paramref name="text"/> (the caution alone when not given).</summary>
    private static Question Asked(bool claudeAsks = true, bool several = false, IReadOnlyList<QuestionOption>? options = null, IReadOnlyList<string>? text = null) =>
        new("Claude asks to use Bash: del notes.txt", text ?? [Caution], options ?? Permission)
        {
            Kind = AskType.Permission,
            ClaudeAsks = claudeAsks,
            AllowsSeveral = several,
        };

    /// <summary>One of Claude's own questions, a step of <paramref name="count"/>, with no text of its own: one row.</summary>
    private static Question Own(int number, int count, bool several = false) =>
        new("Which fruits do you like?", [], [new("1", "Apple"), new("2", "Banana"), new("3", "Cherry"), new("4", "Other")])
        {
            ClaudeAsks = true,
            AllowsSeveral = several,
            Step = count > 1 ? (number, count) : null,
        };

    [Fact]
    public void The_rows_of_a_permission_request_are_its_heading_with_the_title_and_the_caution_whole()
    {
        var asked = Asked();
        string[] lines = [asked.Heading + "Claude asks to use Bash: del notes.txt", Caution];
        Assert.Equal(lines, QuestionRows.LinesOf(asked));
        Assert.StartsWith("Permission request: ", lines[0], StringComparison.Ordinal);
        // The caution of rule 11 is a row of its own, its words unchanged.
        Assert.Contains(AiCaution.Asked("Claude"), QuestionRows.LinesOf(asked));
    }

    [Fact]
    public void Each_line_of_the_text_is_a_row_blank_lines_none_and_the_quote_marker_left_off()
    {
        var asked = Asked(text: [Caution, ClaudeCodeTexts.QuoteMark + "First line\nSecond line, C:\\work\\a b.txt", "   ", "Last. Two sentences on one line."]);
        string[] lines = [asked.Heading + "Claude asks to use Bash: del notes.txt", Caution, "First line", "Second line, C:\\work\\a b.txt", "Last. Two sentences on one line."];
        Assert.Equal(lines, QuestionRows.LinesOf(asked));
    }

    [Fact]
    public void A_list_of_the_windows_own_has_no_rows_of_the_question_and_no_instruction()
    {
        var own = Asked(claudeAsks: false);
        Assert.Empty(QuestionRows.LinesOf(own));
        var rows = QuestionRows.For(own, typing: true, startedOnQuestion: true);
        Assert.Equal(0, rows.Count);
        Assert.False(rows.StartsOnQuestion);
        Assert.Equal(Labels, rows.Items(Labels));
        Assert.Equal(0, rows.AnswerAt(0));
        Assert.Equal(0, rows.Start(first: 0, kept: null));
        Assert.Null(QuestionRows.Instruction(own));
    }

    /// <summary>The danger is the index: for 2, 3 and 5 rows of the question (1 below), every row past them is the answer that many rows up, and every answer that many rows down.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    public void Every_index_subtracts_the_rows_of_the_question_however_many(int moreLines)
    {
        var asked = Asked(text: [Caution, .. Enumerable.Range(1, moreLines).Select(i => $"Line {i}")]);
        var rows = QuestionRows.For(asked, typing: false, startedOnQuestion: false);
        var n = 2 + moreLines;
        Assert.Equal(n, rows.Count);
        Assert.Equal(n + 3, rows.Items(Labels).Count);
        Assert.Equal(Labels, rows.Items(Labels).Skip(n));
        for (var row = 0; row < n; row++)
        {
            Assert.Null(rows.AnswerAt(row));
        }

        for (var answer = 0; answer < Permission.Length; answer++)
        {
            Assert.Equal(answer, rows.AnswerAt(rows.RowOf(answer)));
            Assert.Equal(n + answer, rows.RowOf(answer));
        }

        // What is sent and said comes from the answer itself, never from the row: "3, Yes, once".
        Assert.Equal("3, Yes, once", Question.Named([Permission[rows.AnswerAt(n + 2)!.Value]]));
        // Not typing: the first answer, No.
        Assert.Equal(n, rows.Start(first: 0, kept: null));
        Assert.Equal("1. No, Bash del notes.txt", rows.Items(Labels)[rows.Start(first: 0, kept: null)]);
    }

    [Fact]
    public void A_question_of_one_row_has_its_answers_one_row_down()
    {
        var rows = QuestionRows.For(Own(1, 1), typing: false, startedOnQuestion: false);
        Assert.Equal(["Question: Which fruits do you like?"], rows.Lines);
        Assert.Equal(1, rows.Count);
        Assert.Null(rows.AnswerAt(0));
        Assert.Equal(0, rows.AnswerAt(1));
        Assert.Equal(3, rows.AnswerAt(4));
        Assert.Equal(1, rows.Start(first: 0, kept: null));
    }

    [Fact]
    public void A_question_that_arrives_while_a_message_is_typed_starts_on_its_first_row()
    {
        var rows = QuestionRows.For(Asked(), typing: true, startedOnQuestion: false);
        Assert.True(rows.StartsOnQuestion);
        Assert.Equal(0, rows.Start(first: 0, kept: null));
        Assert.Null(rows.AnswerAt(0));
    }

    [Fact]
    public void A_question_that_arrives_while_the_user_does_not_type_starts_on_the_answer_it_always_did()
    {
        var rows = QuestionRows.For(Asked(), typing: false, startedOnQuestion: false);
        Assert.False(rows.StartsOnQuestion);
        // No first for a permission request (rule 11), the confirming answer otherwise: the caller's first answer.
        Assert.Equal(2, rows.Start(first: 0, kept: null));
        Assert.Equal(4, rows.Start(first: 2, kept: null));
    }

    [Fact]
    public void Any_question_that_takes_the_place_of_a_list_that_started_on_its_question_starts_on_its_own()
    {
        // Another question, another core, one asked after Claude Code took the shown one back: no place kept, the fact alone.
        var other = new Question("Claude asks to use Write: notes.txt", [Caution], Permission) { Kind = AskType.Permission, ClaudeAsks = true, Core = "Write notes.txt" };
        var (rows, start) = QuestionRows.Open(other, first: 0, typing: false, startedOnQuestion: true, shown: null);
        Assert.True(rows.StartsOnQuestion);
        Assert.Equal(0, start);
        // The fact ended (an answer, the area closed): the first answer.
        Assert.Equal(2, QuestionRows.Open(other, first: 0, typing: false, startedOnQuestion: false, shown: null).Start);
    }

    [Fact]
    public void Several_answers_allowed_tick_only_answers_and_the_instruction_names_Space()
    {
        var rows = QuestionRows.For(Own(2, 2, several: true), typing: true, startedOnQuestion: false);
        Assert.Equal(["Question 2 of 2: Which fruits do you like?"], rows.Lines);
        Assert.True(rows.Several);
        Assert.Equal(new[] { 1, 3 }, rows.RowsOf([0, 2]));
        Assert.Equal(new[] { 0, 2 }, rows.AnswersAt([0, 1, 3]));
        Assert.Empty(rows.AnswersAt([0]));
        Assert.Equal("Arrows select, Space ticks, Enter submits", QuestionRows.Instruction(Own(2, 2, several: true)));
        Assert.Equal("Arrows select, Enter submits", QuestionRows.Instruction(Asked()));
    }

    /// <summary>A plan of many lines has two rows above its answers, its heading with the title and its caution: the plan is in the conversation, and Read the whole plan opens it (the coordinator's decision of 2026-12-19).</summary>
    [Fact]
    public void A_plan_to_approve_has_its_heading_and_its_caution_alone_above_its_answers()
    {
        var planCaution = AiCaution.PlanAsked("Claude");
        QuestionOption[] answers = [new("1", "No, keep planning") { AsksForWords = true }, new("2", "Yes, and manually approve edits"), new("3", "Yes, and use auto mode"), new("4", "Read the whole plan")];
        var plan = new Question("Claude's plan", [planCaution, "# Plan", .. Enumerable.Range(1, 300).Select(i => $"{i}. Step {i}")], answers) { Kind = AskType.Approval, ClaudeAsks = true };
        var rows = QuestionRows.For(plan, typing: false, startedOnQuestion: false);
        Assert.Equal([plan.Heading + "Claude's plan", planCaution], rows.Lines);
        Assert.Equal(2, rows.Count);
        Assert.Equal(2, rows.Start(first: 0, kept: null));
        Assert.Equal(3, rows.AnswerAt(5));
    }

    /// <summary>A permission request of many lines (a long command) keeps every line as a row: End reaches its last answer.</summary>
    [Fact]
    public void A_permission_request_of_many_lines_keeps_every_line_as_a_row()
    {
        var command = string.Join("\n", Enumerable.Range(1, 120).Select(i => $"echo line {i}"));
        var rows = QuestionRows.For(Asked(text: [Caution, command]), typing: false, startedOnQuestion: false);
        Assert.Equal(2 + 120, rows.Count);
        Assert.Equal("echo line 120", rows.Lines[^1]);
        Assert.Equal(2, rows.AnswerAt(rows.Count + 2));
    }

    [Fact]
    public void A_list_rebuilt_in_place_keeps_the_row_of_the_question_the_user_is_on()
    {
        var asked = Asked(text: [Caution, "Line 1", "Line 2"]);
        var shown = QuestionRows.For(asked, typing: true, startedOnQuestion: false);
        // Rebuilt while he is on the third row of the question: the field is hidden now, so he is not typing.
        var (rows, start) = QuestionRows.Open(asked, first: 0, typing: false, startedOnQuestion: false, new QuestionRows.Place(shown, Permission, 2));
        Assert.True(rows.StartsOnQuestion);
        Assert.Equal(2, start);
        // The same question with fewer lines: its last row of the question.
        Assert.Equal(1, QuestionRows.For(Asked(), typing: false, startedOnQuestion: true).KeptRow(shown, 3, Permission, Permission));
    }

    [Fact]
    public void A_list_rebuilt_in_place_keeps_the_answer_the_user_is_on_by_key_and_text()
    {
        var shown = QuestionRows.For(Asked(), typing: false, startedOnQuestion: false);
        // On "2. No, and tell Claude why", row 3 below the two rows of the question.
        var (rows, start) = QuestionRows.Open(Asked(text: [Caution, "One more line"]), first: 0, typing: false, startedOnQuestion: false, new QuestionRows.Place(shown, Permission, 3));
        Assert.Equal(1, rows.AnswerAt(start));
        Assert.Equal(4, start);
        // An answer the new list does not have: no place kept, and it starts as a new question, on No.
        QuestionOption[] other = [new("1", "No", Current: true), new("3", "Yes, once")];
        var (_, fresh) = QuestionRows.Open(Asked(options: other), first: 0, typing: false, startedOnQuestion: false, new QuestionRows.Place(shown, Permission, 3));
        Assert.Equal(2, fresh);
    }

    [Fact]
    public void A_question_of_several_steps_starts_each_step_by_the_facts_of_its_own_arrival()
    {
        // The first step arrived while he typed; once answered, the fact has ended, and the next step starts on its first answer.
        var first = QuestionRows.For(Own(1, 2), typing: true, startedOnQuestion: false);
        Assert.Equal(0, first.Start(first: 0, kept: null));
        var second = QuestionRows.For(Own(2, 2), typing: false, startedOnQuestion: false);
        Assert.Equal(["Question 2 of 2: Which fruits do you like?"], second.Lines);
        Assert.Equal(1, second.Start(first: 0, kept: null));
    }
}
