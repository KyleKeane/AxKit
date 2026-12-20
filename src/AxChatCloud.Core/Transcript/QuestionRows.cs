using AxKit.Core;

namespace AxChatCloud.Core.Transcript;

/// <summary>
/// The rows of a question's list in the control area and what each row is (SPEC.md D33, Arrival and Rows; the
/// maintainer's decisions of 2026-12-19). The list of a question Claude asks has the question itself above the answers,
/// always, one row per line of it (<see cref="Lines"/>, <see cref="LinesOf"/>): Up from the first answer walks up
/// through the question line by line, and Down comes back to the answers. Nothing answers on a question row: Enter,
/// Escape, Space and a typed character there read the question again, and no answer is given without a move to its
/// row. The list starts on the first answer as a new question always did (No first for a permission request, the
/// confirming answer otherwise), and on the question's first row (<see cref="StartsOnQuestion"/>) when it arrived
/// while the user was typing a message (he typed in a flurry over a question that had just opened, and his Enter for
/// the message gave an answer), or took the place of a list that started so and is not answered. The answers keep
/// their keys, their labels and their places among themselves; only their rows move down by the question's rows, which
/// every index here subtracts. No time and no number decides anything here: the window hands in the facts it reads at
/// the arrival (the message field is the window's active control and holds text; the list shown started on its
/// question and is not answered; the place the user is on in it), each as one.
/// </summary>
public sealed record QuestionRows(IReadOnlyList<string> Lines, bool StartsOnQuestion, bool Several)
{
    /// <summary>How many rows of the question stand above the answers: 0 for a list of the window's own.</summary>
    public int Count => Lines.Count;

    /// <summary>
    /// The rows of the question above the answers of <paramref name="asked"/>'s list, a first draft for the maintainer's
    /// ear: none for a list of the window's own (not a question Claude asks); else the heading with the title ("Permission
    /// request: Claude asks to use Bash: del a.txt", "Question 1 of 2: Which colour?"), then each line of the question's
    /// text as Claude Code's question holds it, the caution of rule 11 among them as its own row, in its place and order
    /// and unchanged. A text with line breaks in it is one row per line; a blank line is no row; the quote marker Claude
    /// Code draws in front of a question's line is left off, as in the list's name (<see cref="Unquoted"/>). Nothing is
    /// cut within a line, so a command or a path stays whole on its row, and a question of Claude's or a permission
    /// request keeps every line, however many (End reaches the last answer). A plan to approve
    /// (<see cref="AskType.Approval"/>) is the one exception (the coordinator's decision of 2026-12-19): its rows are the
    /// heading with its title and its caution alone, the first line of its text (<c>StreamAsking</c>'s plan), since the
    /// plan is in the conversation and its answer Read the whole plan opens it; hundreds of rows would stand above its
    /// answers otherwise.
    /// </summary>
    public static IReadOnlyList<string> LinesOf(Question asked)
    {
        if (!asked.ClaudeAsks)
        {
            return [];
        }

        List<string> lines = [];
        AddLines(lines, asked.Heading, asked.Title);
        foreach (var text in asked.Kind == AskType.Approval ? asked.Text.Take(1) : asked.Text)
        {
            AddLines(lines, string.Empty, text);
        }

        return lines;
    }

    /// <summary>The lines of <paramref name="text"/> as rows, the first after <paramref name="start"/>: one row per line, blank lines left out, each unquoted.</summary>
    private static void AddLines(List<string> rows, string start, string text)
    {
        var first = true;
        foreach (var line in text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n'))
        {
            var row = (first ? start : string.Empty) + Unquoted(line.TrimEnd('\r'));
            first = false;
            if (row.Trim().Length > 0)
            {
                rows.Add(row);
            }
        }
    }

    /// <summary>A line without the quote marker Claude Code draws in front of a question's text ("> Which colour …"), which NVDA read as "greater" (heard in the speech capture of 2026-10-23).</summary>
    public static string Unquoted(string line) => line.StartsWith(ClaudeCodeTexts.QuoteMark, StringComparison.Ordinal) ? line[ClaudeCodeTexts.QuoteMark.Length..] : line;

    /// <summary>
    /// The rows of <paramref name="asked"/>'s list: the question's rows above its answers (<see cref="LinesOf"/>), and
    /// whether it starts on the first of them: when it has them and either the user was typing a message as it arrived
    /// (<paramref name="typing"/>: the message field is the window's active control and holds text) or it takes the
    /// place of a list that started on its question and that the user has not answered (<paramref name="startedOnQuestion"/>,
    /// a fact of its own that ends when he answers or the area closes with nothing following): whatever question takes
    /// the place of such a list, another one included, one asked after Claude Code took the shown one back included,
    /// also starts on its question, since the Enter he may be about to press was meant for the message.
    /// <see cref="Several"/> when the question takes several answers.
    /// </summary>
    public static QuestionRows For(Question asked, bool typing, bool startedOnQuestion)
    {
        var lines = LinesOf(asked);
        return new(lines, lines.Count > 0 && (typing || startedOnQuestion), asked.AllowsSeveral);
    }

    /// <summary>The place the user is on in a list shown that he has not answered: its rows, its answers and the row the focus is on.</summary>
    public sealed record Place(QuestionRows Rows, IReadOnlyList<QuestionOption> Options, int Row);

    /// <summary>
    /// The rows of <paramref name="asked"/>'s list and the row it starts on, from the facts the window reads as it is
    /// shown: <paramref name="typing"/> and <paramref name="startedOnQuestion"/> as for <see cref="For"/> (a list shown
    /// that started on its question counts as such), and <paramref name="shown"/>, the place the user is on in the list
    /// this one replaces when his place is kept (the same question asked anew), else null. <paramref name="first"/> is
    /// the answer a new question starts on (No for a permission request, the confirming answer otherwise).
    /// </summary>
    public static (QuestionRows Rows, int Start) Open(Question asked, int first, bool typing, bool startedOnQuestion, Place? shown)
    {
        var rows = For(asked, typing, startedOnQuestion || shown is { Rows.StartsOnQuestion: true });
        return (rows, rows.Start(first, shown is { } on ? rows.KeptRow(on.Rows, on.Row, on.Options, asked.Options) : null));
    }

    /// <summary>
    /// The short instruction heard after every question Claude asks, at the end of its list's name and of what the read
    /// again key says, so that it comes after the question each time the question is read (the maintainer's words of
    /// 2026-12-19, "arrows select enter submits"); where several answers are allowed it says that Space ticks, so that
    /// it never says less than Enter does. Null for a list of the window's own. It is no row. First drafts for the
    /// maintainer's ear.
    /// </summary>
    public static string? Instruction(Question asked) =>
        !asked.ClaudeAsks ? null
        : asked.AllowsSeveral ? "Arrows select, Space ticks, Enter submits"
        : "Arrows select, Enter submits";

    /// <summary>The list's rows: the question's rows, then the answers' labels.</summary>
    public IReadOnlyList<string> Items(IReadOnlyList<string> answers) => [.. Lines, .. answers];

    /// <summary>The answer a row of the list is, by its place among the answers; null for a row of the question.</summary>
    public int? AnswerAt(int row) => row < Count ? null : row - Count;

    /// <summary>The row of the answer at <paramref name="answer"/>'s place among the answers.</summary>
    public int RowOf(int answer) => answer + Count;

    /// <summary>The answers of ticked rows, in their order; a tick on a row of the question is none (the list never lets one be ticked).</summary>
    public IReadOnlyList<int> AnswersAt(IReadOnlyList<int> rows) => [.. rows.Select(AnswerAt).OfType<int>()];

    /// <summary>The rows of the answers ticked as the list opens.</summary>
    public IReadOnlyList<int> RowsOf(IReadOnlyList<int> answers) => [.. answers.Select(RowOf)];

    /// <summary>
    /// The row the list starts on: <paramref name="kept"/>, the row of the place the user was on in the list this one
    /// replaces (<see cref="KeptRow"/>), when there is one; else the question's first row when it starts there; else the
    /// answer at <paramref name="first"/>, where a new question starts (No for a permission request, the confirming
    /// answer otherwise).
    /// </summary>
    public int Start(int first, int? kept) => kept ?? (StartsOnQuestion ? 0 : RowOf(first));

    /// <summary>
    /// A list put in place of one shown that the user has not answered (the same question asked anew): the row of
    /// this list that is the place he was on in <paramref name="shown"/>, at <paramref name="shownRow"/> among its
    /// <paramref name="shownOptions"/>. On a row of the question: the same row of this list's question, or its last
    /// when it has fewer. On an answer: the answer with the same key and text. Null when this list has no such row, and
    /// the list starts as a new one.
    /// </summary>
    public int? KeptRow(QuestionRows shown, int shownRow, IReadOnlyList<QuestionOption> shownOptions, IReadOnlyList<QuestionOption> options)
    {
        if (shown.AnswerAt(shownRow) is not { } at)
        {
            return Count == 0 || shownRow < 0 ? null : Math.Min(shownRow, Count - 1);
        }

        if (at < 0 || at >= shownOptions.Count)
        {
            return null;
        }

        var on = shownOptions[at];
        for (var i = 0; i < options.Count; i++)
        {
            if (options[i].Key == on.Key && options[i].Text == on.Text)
            {
                return RowOf(i);
            }
        }

        return null;
    }
}
