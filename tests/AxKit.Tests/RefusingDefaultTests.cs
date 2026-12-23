using System.Text;
using System.Text.RegularExpressions;
using AxKit.Forms;

namespace AxKit.Tests;

/// <summary>
/// The questions of trust answer no to Enter and Escape (bundle rule 11, docs/axKit/SPEC.md AX-6.4): the folder's
/// trust before Claude Code works there (security rule SR-54), axHelp's files of the working folder (SR-61), the
/// run of a list's action (SR-62), and the update notice, whose Enter is Later (AX-3.1). Each question is made inside a window's member, so its answers are read off the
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

    /// <summary>
    /// The reminder before a first connection (AX-11.4, AX-11.15): its default, Connect or Install, goes on only once its
    /// box is checked, and the box starts unchecked, so Enter on the form as it comes allows nothing; Not now is Escape.
    /// </summary>
    [Fact]
    public void The_consent_reminders_default_allows_nothing_until_its_box_is_checked()
    {
        var notice = Member("src/AxKit.Forms/AxKitForm.Consent.cs", "private Notice ConsentNotice(");
        var answers = AnswersOf(notice);
        Assert.True(answers.Count == 2 && answers[0].IsDefault && !answers[0].IsCancel && answers[1].Label == "&Not now" && answers[1].IsCancel && !answers[1].IsDefault,
            "AX-11.4: the reminder no longer has its two answers, the default that goes on and Not now as Escape; read its answers here anew.");
        Assert.True(notice.Contains("Consent = target.BoxFor(who)", StringComparison.Ordinal), "AX-11.4: the reminder is no longer made with its check box, which is what holds its default back.");

        var run = Member("src/AxKit.Forms/OverlayPanel.cs", "private void Run(OverlayChoice choice)");
        Assert.True(run.Contains("(choice.NeedsConsent || (choice.IsDefault && !choice.IsCancel)) && Shown?.Consent is not null && !_consent.Checked", StringComparison.Ordinal),
            "AX-11.4: the notice no longer refuses its default while the consent's box is unchecked.");
    }

    /// <summary>
    /// Add axKit to Claude Code (AX-11.15, MC-6.8): asked once for the bundle, after the one read of the earlier
    /// agreements, under the bundle's app and with its own words; never under the window's own app.
    /// </summary>
    [Fact]
    public void Add_axKit_to_Claude_Code_asks_once_for_the_bundle_with_its_own_words()
    {
        var add = Member("src/AxKit.Forms/AxKitToolsSetup.cs", "public void AddToClaudeCode()");
        var asked = add.IndexOf("_form.HasConsent(", StringComparison.Ordinal);
        Assert.True(asked >= 0 && add.IndexOf("_form.HasConsent(", asked + 1, StringComparison.Ordinal) < 0, "AX-11.15: Add axKit to Claude Code no longer asks its reminder once, through HasConsent.");
        Assert.True(add.Contains("!Consent.AddToClaudeCodeAgreed(AppPaths.ConsentFile, _form.ConsentApp)", StringComparison.Ordinal), "AX-11.15: Add axKit to Claude Code no longer reads the bundle's agreement and the window's earlier one through Consent.AddToClaudeCodeAgreed.");
        var own = OwnArguments(add, asked + "_form.HasConsent".Length);
        Assert.True(own.StartsWith("ConsentTarget.AddToClaudeCode, AddToClaudeCodeTitle,", StringComparison.Ordinal) && own.TrimEnd().EndsWith(", Consent.BundleApp", StringComparison.Ordinal),
            "AX-11.15: Add axKit to Claude Code's reminder is no longer asked with its own words under the bundle's app: " + own);
    }

    /// <summary>
    /// AI help's Install Claude Code now (AH-1.4, AX-11.15): the yes is AI help's, recorded under "AI help", never under
    /// the window's own app, where it would count for the window's full connection to Claude Code or for Add axKit to
    /// Claude Code; and the installer hands that app on to the reminder.
    /// </summary>
    [Fact]
    public void AI_helps_install_records_its_yes_under_AI_help_alone()
    {
        var flow = Regex.Replace(File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "AiHelpFlow.cs")), @"//[^\n]*", string.Empty);
        Assert.Contains("private const string AiApp = \"AI help\";", flow, StringComparison.Ordinal);
        var installs = Regex.Matches(flow, @"InstallProgram\(").Select(call => OwnArguments(flow, call.Index + call.Length - 1)).ToList();
        Assert.NotEmpty(installs);
        Assert.All(installs, own => Assert.True(own.Contains("ConsentTarget.AiHelp", StringComparison.Ordinal) && own.TrimEnd().EndsWith("app: AiApp", StringComparison.Ordinal),
            "AI help installs Claude Code without its own app, so the yes would be the window's: " + own));

        var install = Member("src/AxKit.Forms/ProgramInstaller.cs", "public void InstallProgram(");
        var asked = install.IndexOf("_form.HasConsent(", StringComparison.Ordinal);
        Assert.True(asked >= 0 && OwnArguments(install, asked + "_form.HasConsent".Length).TrimEnd().EndsWith(", app", StringComparison.Ordinal),
            "ProgramInstaller no longer hands the caller's app on to the reminder.");
    }

    /// <summary>The question that turns an app's read of axKit Tools on (MC-6.1, AX-11.15): its default turns it on alone and never adds axKit to Claude Code.</summary>
    [Fact]
    public void The_read_questions_default_never_adds_axKit_to_Claude_Code()
    {
        var answers = AnswersOf(Member("src/AxKit.Forms/AxKitToolsSetup.cs", "private void AskRead(bool forAll, ToolsAccess access)"));
        var add = Assert.Single(answers, answer => answer.Label == "&Turn on and add to Claude Code");
        Assert.False(add.IsDefault, "MC-6.1: Turn on and add to Claude Code is the default again; the default never does the larger thing.");
        Assert.Contains(answers, answer => answer.Label == "Turn on &only" && answer.IsDefault);
        Assert.Contains(answers, answer => answer.Label == "&Turn on" && answer.IsDefault);
    }

    /// <summary>
    /// The update notice (AX-3.1): Later is the answer of Enter and of Escape, and it carries no action, so that Enter at
    /// once downloads, installs and restarts nothing (the maintainer's decision of 2026-12-22, "Yes, start on the other
    /// answer"). Its order and its install answers stay.
    /// </summary>
    [Fact]
    public void The_update_notices_default_is_Later_which_installs_nothing()
    {
        var notice = Member("src/AxKit.Forms/UpdateFlow.cs", "private void ShowUpdateNotice(ReleaseInfo release");
        var answers = AnswersOf(notice);
        var problems = DefaultProblems(answers, "&Later");
        Assert.True(problems.Count == 0, "AX-3.1: the update notice starts on Later, Enter's answer and Escape's: " + string.Join("; ", problems));
        Assert.Equal(new[] { "I &accept all terms, install and restart", "I accept all terms, install and &close", "&Later" }, answers.Select(answer => answer.Label).ToArray());

        // Later's arguments are its label, IsDefault and IsCancel, and nothing else: no action, so it only closes the notice.
        var later = Regex.Match(notice, @"new OverlayChoice\(\s*""&Later""");
        Assert.True(later.Success, "AX-3.1: the update notice has no answer Later.");
        var open = later.Index + "new OverlayChoice".Length;
        Assert.Equal("\"&Later\", IsDefault: true, IsCancel: true", Regex.Replace(WholeArguments(notice, open), @"\s+", " ").Trim());
    }

    /// <summary>
    /// No answer anywhere in the update flow that starts the download or the install is a default: the default of any
    /// notice of the flow never installs, whatever notice is made later.
    /// </summary>
    [Fact]
    public void No_answer_of_the_update_flow_that_installs_is_a_default()
    {
        var flow = Regex.Replace(File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "UpdateFlow.cs")).ReplaceLineEndings("\n"), @"//[^\n]*", string.Empty);
        var installing = 0;
        foreach (Match made in Regex.Matches(flow, @"new OverlayChoice\("))
        {
            var open = made.Index + made.Length - 1;
            var whole = WholeArguments(flow, open);
            if (!whole.Contains("AcceptAndInstall(", StringComparison.Ordinal) && !whole.Contains("InstallUpdate(", StringComparison.Ordinal))
            {
                continue;
            }

            installing++;
            Assert.False(Regex.IsMatch(OwnArguments(flow, open), @"\bIsDefault:\s*true\b"), "AX-3.1: an answer that installs is a default, so that Enter installs: " + whole);
        }

        Assert.True(installing >= 2, "AX-3.1: the update flow's install answers are no longer made with new OverlayChoice; read them here anew.");
    }

    /// <summary>A call's arguments whole, from just after <paramref name="open"/>, the opening bracket, to its closing one.</summary>
    private static string WholeArguments(string text, int open)
    {
        var depth = 0;
        for (var i = open; i < text.Length; i++)
        {
            if (text[i] == '"')
            {
                i++;
                while (i < text.Length && text[i] != '"')
                {
                    i += text[i] == '\\' ? 2 : 1;
                }

                continue;
            }

            if (text[i] is '(' or '{' or '[')
            {
                depth++;
            }
            else if (text[i] is ')' or '}' or ']')
            {
                depth--;
                if (depth == 0)
                {
                    return text[(open + 1)..i];
                }
            }
        }

        throw new InvalidOperationException("A call without its closing bracket.");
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
