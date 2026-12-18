using System.Text;
using System.Text.RegularExpressions;
using AxKit.Forms;

namespace AxKit.Tests;

/// <summary>
/// The questions of trust answer no to Enter and Escape (bundle rule 11, docs/axKit/SPEC.md AX-6.4): the folder's
/// trust before Claude Code works there (security rule SR-54), axHelp's files of the working folder (SR-61), and the
/// run of a list's action (SR-62). Each question is made inside a window's member, so its answers are read off the
/// member's source: the one default is the refusing answer, which Escape takes too, and no answer that goes on is a
/// default. <c>Notice.Ask</c>'s own answers are run, since the folder's question is made with it.
/// </summary>
[Trait("Holds", "trust")]
public sealed class RefusingDefaultTests
{
    /// <summary>An answer of a question as its source writes it: its label, and whether it is the default (Enter) and the cancel (Escape).</summary>
    private sealed record Answer(string Label, bool IsDefault, bool IsCancel);

    /// <summary>
    /// The text of a call's arguments that stands at their own level, from just after <paramref name="open"/>, the
    /// opening bracket, to its closing one: what nested brackets, braces and strings hold left out, so that a named
    /// argument of a lambda or a text inside it is never taken for the call's own.
    /// </summary>
    private static string OwnArguments(string text, int open)
    {
        var own = new StringBuilder();
        var depth = 0;
        for (var i = open + 1; i < text.Length; i++)
        {
            var c = text[i];
            if (c == '"')
            {
                // A string, kept as its quotes alone when it stands at the call's level; an escaped quote stays inside.
                var end = i + 1;
                while (end < text.Length && text[end] != '"')
                {
                    end += text[end] == '\\' ? 2 : 1;
                }

                if (depth == 0)
                {
                    own.Append(text, i, end - i + 1);
                }

                i = end;
                continue;
            }

            if (c is '(' or '{' or '[')
            {
                depth++;
            }
            else if (c is ')' or '}' or ']')
            {
                if (depth == 0)
                {
                    return own.ToString();
                }

                depth--;
            }
            else if (depth == 0)
            {
                own.Append(c);
            }
        }

        throw new InvalidOperationException("A call without its closing bracket.");
    }

    /// <summary>The answers made with <c>new OverlayChoice(</c> in a member's source, in their order.</summary>
    private static List<Answer> AnswersOf(string member) =>
        [.. Regex.Matches(member, @"new OverlayChoice\(").Select(made => OwnArguments(member, made.Index + made.Length - 1)).Select(own => new Answer(
            Regex.Match(own, "^\\s*\"(?<label>[^\"]*)\"").Groups["label"].Value,
            Regex.IsMatch(own, @"\bIsDefault:\s*true\b"),
            Regex.IsMatch(own, @"\bIsCancel:\s*true\b")))];

    /// <summary>The problems of a question's answers: not one default, the default not the refusing answer by its label, or not the cancel.</summary>
    private static List<string> DefaultProblems(IReadOnlyList<Answer> answers, string refusing)
    {
        var problems = new List<string>();
        var defaults = answers.Where(answer => answer.IsDefault).ToList();
        if (defaults.Count != 1 || defaults[0].Label != refusing || !defaults[0].IsCancel)
        {
            var said = defaults.Count == 0 ? "it has no default" : "its default is " + string.Join(", ", defaults.Select(answer => answer.Label + (answer.IsCancel ? " (Escape)" : string.Empty)));
            problems.Add($"{said}, not {refusing}, which Escape takes too");
        }

        if (!answers.Any(answer => answer.Label == refusing))
        {
            problems.Add($"it has no answer {refusing}");
        }

        return problems;
    }

    private static string Member(string file, string declaration) =>
        Regex.Replace(SourceTexts.Member(file, declaration), @"//[^\n]*", string.Empty);

    [Fact]
    public void The_folders_trust_question_answers_no_to_Enter_and_Escape()
    {
        const string rule = "Security rule SR-54: axChatCloud asks whether a folder is trusted before Claude Code first works there, with Enter and Escape as no and the yes a button of its own";
        var member = Member("src/AxChatCloud/MainForm.Stream.cs", "private void AskStreamTrust(string folder)");
        var asked = member.IndexOf("Notice.Ask(", StringComparison.Ordinal);
        Assert.True(asked >= 0, rule + ": AskStreamTrust no longer asks with Notice.Ask; read its answers here anew.");
        var own = OwnArguments(member, asked + "Notice.Ask".Length);
        Assert.True(Regex.IsMatch(own, @"\bcancelIsDefault:\s*true\b") && own.Contains("\"&Start Claude Code\"", StringComparison.Ordinal) && own.Contains("\"&Do not start\"", StringComparison.Ordinal),
            rule + ": the question is not asked with its own yes, its no, and the no as the default.");

        // What Notice.Ask makes of them: the no the one default, and Escape's.
        var made = Notice.Ask("Start Claude Code in this folder?", "text", "&Start Claude Code", () => { }, "&Do not start", null, cancelIsDefault: true);
        Assert.True(DefaultProblems([.. made.Choices.Select(choice => new Answer(choice.Text, choice.IsDefault, choice.IsCancel))], "&Do not start").Count == 0, rule + ": Notice.Ask with cancelIsDefault does not make the no the default.");
    }

    [Fact]
    public void The_working_folders_files_question_answers_cancel_to_Enter_and_Escape()
    {
        var problems = DefaultProblems(AnswersOf(Member("src/AxHelp/HelpForm.cs", "private void AskAboutFiles(")), "&Cancel");
        Assert.True(problems.Count == 0, "Security rule SR-61: Before axHelp starts its conversation in a folder, the files there are named in a notice, Cancel the answer to Enter and Escape: " + string.Join("; ", problems));
    }

    [Fact]
    public void A_list_actions_run_question_answers_cancel_to_Enter_and_Escape()
    {
        var problems = DefaultProblems(AnswersOf(Member("src/AxTask/TaskForm.Actions.cs", "private void StartRun(")), "&Cancel");
        Assert.True(problems.Count == 0, "Security rule SR-62: An action of an axTask list that runs a program is asked about with Cancel the default: " + string.Join("; ", problems));
    }

    [Fact]
    public void A_default_that_goes_on_two_defaults_and_a_default_Escape_does_not_take_are_found()
    {
        const string member = """
            ShowNotice(new Notice("t", "x",
            [
                new OverlayChoice("&Start anyway", () => Do(() => Ask(new OverlayChoice("&Inner", IsDefault: true))), IsDefault: true),
                new OverlayChoice("&Cancel", () => Say("Not started, IsDefault: true"), IsCancel: true),
            ]));
            """;
        var answers = AnswersOf(member);
        Assert.Equal([new Answer("&Start anyway", true, false), new Answer("&Inner", true, false), new Answer("&Cancel", false, true)], answers);
        Assert.NotEmpty(DefaultProblems(answers, "&Cancel"));

        Assert.Empty(DefaultProblems([new Answer("&Run it once", false, false), new Answer("&Cancel", true, true)], "&Cancel"));
        Assert.NotEmpty(DefaultProblems([new Answer("&Run it once", true, false), new Answer("&Cancel", true, true)], "&Cancel"));
        Assert.NotEmpty(DefaultProblems([new Answer("&Run it once", false, false), new Answer("&Cancel", true, false)], "&Cancel"));
        Assert.NotEmpty(DefaultProblems([new Answer("&Run it once", false, false)], "&Cancel"));
        Assert.NotEmpty(DefaultProblems(AnswersOf("Notice.Ask(\"t\", \"x\", \"&Start\", Start)"), "&Cancel"));
    }
}
