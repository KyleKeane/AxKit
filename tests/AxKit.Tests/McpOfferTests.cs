using AxKit.Core;
using AxKit.Core.Mcp;

namespace AxKit.Tests;

/// <summary>The pure rules of <c>axkit_offer_command</c> (docs/axKit/mcp.md MC-9).</summary>
public sealed class McpOfferTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void No_command_is_refused(string? command) =>
        Assert.Contains("No command", McpOffer.Refusal(command));

    [Theory]
    [InlineData("git status\nrm -rf x")]
    [InlineData("git status\r")]
    [InlineData("echo a\u001b[2K")]
    [InlineData("echo\ta")]
    public void A_line_break_or_a_control_character_is_refused_since_the_user_hears_one_line(string command) =>
        Assert.Contains("one line", McpOffer.Refusal(command));

    [Fact]
    public void An_axClaude_window_refuses_every_offer_since_its_stream_cannot_send_one()
    {
        // stream-mode.md SM-5.6: a plain command is refused too, with what the tool can do instead.
        Assert.Equal(McpOffer.NotOverStream, McpOffer.InAxClaude("git status", claudeRuns: true));
        Assert.Contains("run it themselves", McpOffer.NotOverStream);
        Assert.Equal(McpOffer.NotRunning, McpOffer.InAxClaude("git status", claudeRuns: false));
        // A command that is refused anyway is told why first.
        Assert.Contains("No command", McpOffer.InAxClaude(null, claudeRuns: true));
        Assert.Contains("one line", McpOffer.InAxClaude("git status\nrm -rf x", claudeRuns: true));
    }

    [Fact]
    public void A_command_too_long_to_judge_by_ear_is_refused()
    {
        Assert.Null(McpOffer.Refusal(new string('a', McpOffer.MaxLength)));
        Assert.Contains("longer than", McpOffer.Refusal(new string('a', McpOffer.MaxLength + 1)));
    }

    [Fact]
    public void A_plain_command_is_offered_and_sent_after_the_shell_mark()
    {
        Assert.Null(McpOffer.Refusal("git branch -d automate"));
        Assert.Equal("! git branch -d automate", McpOffer.Line("  git branch -d automate "));
    }

    /// <summary>
    /// The third review of 2026-11-27: a space that is not the plain one (a no-break space, an em space) reads as a
    /// space and may be part of a word to a shell. In the command as the question and the explanation show it, it is
    /// written as its code; the line sent is the command as it was offered.
    /// </summary>
    [Fact]
    public void A_space_of_an_offered_command_that_is_not_the_plain_one_is_written_out_where_it_is_shown()
    {
        var command = "rm" + char.ConvertFromUtf32(0x00A0) + "-rf" + char.ConvertFromUtf32(0x2003) + "build";
        const string shown = "rm‹U+00A0›-rf‹U+2003›build";
        Assert.Equal(shown, McpOffer.Shown(command));
        Assert.Contains($"offers a command for you to run: {shown}. ", McpOffer.AskName("claude-code", command));
        Assert.Equal("! " + command, McpOffer.Line(command));
        Assert.Equal("git status", McpOffer.Shown(" git status "));
    }

    /// <summary>
    /// The second review of 2026-11-27: only control characters were kept out of an offered command. A direction
    /// override, a zero-width or a tag character stood in the question unseen and unheard, in a command the user
    /// judges by what they hear. They are written out as their codes wherever the command is shown; what is sent on
    /// Yes is the command as it was offered, which is what the question now says.
    /// </summary>
    [Fact]
    public void A_character_of_an_offered_command_that_is_neither_seen_nor_heard_is_written_out_where_it_is_shown()
    {
        var command = "del notes" + char.ConvertFromUtf32(0x202E) + "txt.exe" + char.ConvertFromUtf32(0x200B) + char.ConvertFromUtf32(0xE0041);
        // The seventh review of that day (K4): such an offer is refused, nothing of it runs, and the AI tool is told
        // why. Shown, as the AI tool is told it, and written out wherever a command is written (a line given back).
        Assert.Contains("nothing of it runs", McpOffer.Refusal(command));
        Assert.Contains("nothing of it runs", McpOffer.Refusal("echo a b"));
        Assert.Contains("nothing of it runs", McpOffer.Refusal("echo a‍b"));
        Assert.Null(McpOffer.Refusal("echo plain words"));
        const string shown = "del notes‹U+202E›txt.exe‹U+200B›‹U+E0041›";
        Assert.Equal(shown, McpOffer.Shown(" " + command + " "));
        Assert.Contains($"offers a command for you to run: {shown}. ", McpOffer.AskName("claude-code", command));
        Assert.Contains($"# The command\n\n{shown}\n\n", McpOffer.ExplainText("claude-code", command, null, null));
        Assert.Equal("! " + command, McpOffer.Line(command));

        // The AI tool's reason and its breakdown, its own words, likewise.
        var words = "safe" + char.ConvertFromUtf32(0x2066) + " really";
        Assert.EndsWith("Its reason: safe‹U+2066› really", McpOffer.AskText("claude-code", "x", words));
        Assert.Contains("safe‹U+2066› really", McpOffer.ExplainText("claude-code", "x", words, "one\n" + words));
    }

    [Fact]
    public void The_question_is_named_with_the_command_and_read_again_with_the_reason_on_one_line()
    {
        // The command first, then that an AI wrote it, every time the question is read (AX-11.12).
        Assert.Equal("Command offer: it runs on your computer, outside axKit. Claude offers a command for you to run: gcloud auth login. Written by Claude, an AI: read the explanation before you run it", McpOffer.AskName("claude-code", " gcloud auth login "));
        Assert.EndsWith("before you run it. Its reason: It asks questions in a browser.",
            McpOffer.AskText("claude-code", "gcloud auth login", "It asks\nquestions in a browser."));
        Assert.DoesNotContain("Its reason", McpOffer.AskText("claude-code", "x", null));
    }

    [Fact]
    public void The_list_starts_on_the_answer_that_only_explains_and_running_is_never_first()
    {
        Assert.Equal(0, McpOffer.Explain);
        Assert.StartsWith("1. Explain", McpOffer.Answers[McpOffer.Explain]);
        Assert.StartsWith("2. Yes", McpOffer.Answers[McpOffer.Run]);
        Assert.StartsWith("3. No", McpOffer.Answers[McpOffer.No]);
        Assert.StartsWith("4. No, copy", McpOffer.Answers[McpOffer.Copy]);
        Assert.StartsWith("5. No, and report", McpOffer.Answers[McpOffer.Concern]);
        Assert.Equal(5, McpOffer.Answers.Count);
    }

    [Fact]
    public void A_concern_opens_Claude_Code_s_feedback_with_the_command_the_reason_and_the_words_on_one_line()
    {
        var line = McpOffer.ConcernLine("claude-code", "rm -rf build", "To clean up.", "It deletes\nmore than it says.");
        Assert.Equal("/feedback Concern about a command Claude offered me to run myself (axKit, axkit_offer_command). The command: rm -rf build The reason given: To clean up. My concern: It deletes more than it says.", line);
        Assert.EndsWith("The reason given: none My concern: not stated", McpOffer.ConcernLine("claude-code", "x", null, " "));
        Assert.True(McpOffer.ConcernLine("claude-code", new string('a', 1000), new string('b', 300), new string('c', 300)).Length <= "/feedback ".Length + 1500);
    }

    /// <summary>
    /// L2 of the ninth review (2026-11-29): the reason and the user's words hold nothing that is neither seen nor heard,
    /// as an offered command may not (<see cref="DisplayText.HidesInCommand"/>): a format character is written as its
    /// code as a control character becomes a blank. Until then a zero-width space in the reason went into the
    /// /feedback line, Claude Code took it out of its prompt, and the line it showed was not the one typed.
    /// </summary>
    [Fact]
    public void A_reason_and_a_concern_hold_no_character_that_is_neither_seen_nor_heard()
    {
        Assert.Equal("a‹U+200B›b", McpOffer.Reason("a​b"));
        Assert.Equal("a b", McpOffer.Reason("a\tb"));
        Assert.Equal("one‹U+00A0›two", McpOffer.Reason("one two"));
        var line = McpOffer.ConcernLine("claude-code", "rm -rf build", "safe⁦ really​", "zero​width space");
        Assert.False(DisplayText.HidesInCommand(line), line);
        Assert.False(DisplayText.HoldsHidden(line), line);
        // The cut at 300 never leaves half of a pair, which would hide itself.
        Assert.Equal(new string('a', 299), McpOffer.Reason(new string('a', 299) + "\U0001F600"));
    }

    /// <summary>
    /// L4 of the tenth review (2026-11-29): the reason is cut after its codes are written, at a code's boundary, and the
    /// concern line's cut at 1500 never splits a code. Until then the cut came before the codes: 300 zero-width spaces
    /// made a reason of 2400 characters (the reviewer's probe).
    /// </summary>
    [Fact]
    public void A_reason_is_cut_after_its_codes_at_a_codes_boundary()
    {
        var reason = McpOffer.Reason(new string('​', 300));
        Assert.True(reason.Length <= 300, $"{reason.Length} characters");
        Assert.Equal(0, reason.Length % "‹U+200B›".Length);
        Assert.EndsWith("‹U+200B›", reason);
        Assert.Equal("ab‹U+200B›", McpOffer.Reason("ab​"));
        for (var pad = 0; pad < 12; pad++)
        {
            // The command is long enough that the cut at 1500 falls among the concern's codes.
            var line = McpOffer.ConcernLine("claude-code", new string('x', 1100 + pad), "r", new string('​', 300));
            Assert.Contains("‹U+200B›", line);
            Assert.True(line.Length <= "/feedback ".Length + 1500, $"{line.Length} characters");
            var open = line.LastIndexOf('‹');
            Assert.True(open < 0 || line.IndexOf('›', open) > open, $"a code split at the end: {line[^12..]}");
            Assert.False(DisplayText.HoldsHidden(line), line);
        }
    }

    /// <summary>
    /// L5 of the eleventh review (2026-11-30), the reviewer's probe: only a code's mark that opens within one code's
    /// length in front of the cut and closes past it cuts the text back. Until then a person's own "‹U+" early in a long
    /// reason, which never closed, cut the reason back to it, to nothing, and the concern line back to its command.
    /// </summary>
    [Fact]
    public void A_mark_written_early_in_a_long_text_keeps_the_text()
    {
        var reason = McpOffer.Reason("‹U+ is how axKit writes a code. " + new string('a', 400));
        Assert.Equal(300, reason.Length);
        Assert.StartsWith("‹U+ is how axKit writes a code.", reason);

        var line = McpOffer.ConcernLine("claude-code", "echo ‹U+ " + new string('x', 1400), "the reason", "my own concern words");
        Assert.Equal("/feedback ".Length + 1500, line.Length);
        Assert.Contains("The command: echo ‹U+ xxx", line);

        // A code the cut splits is still cut back to its mark.
        Assert.Equal(new string('a', 295), McpOffer.Reason(new string('a', 295) + "​"));
    }

    [Fact]
    public void The_explanation_has_the_command_the_reason_the_tool_s_breakdown_by_line_and_what_the_answers_do()
    {
        var text = McpOffer.ExplainText("claude-code", "git branch -D cleanup", "Deleting is yours.", "git branch: works on branches\r\n-D: deletes even when not merged\u001b[2J\nhttps://git-scm.com/docs/git-branch");
        // The caution comes first: who wrote it, that a refused command may be why it is offered, to read all of it, whose act running is.
        Assert.StartsWith("# Read this first\n\nClaude, an AI model, wrote this command and everything said about it below.", text);
        Assert.Contains("permission or safety checks refused it, so run it with care", text);
        Assert.Contains("Read all the details here", text);
        Assert.Contains("Running it is your own act", text);
        Assert.Contains("# The command\n\ngit branch -D cleanup\n\n", text);
        Assert.Contains("# Why Claude offers it\n\nDeleting is yours.\n\n", text);
        Assert.Contains("# What each part does, in Claude's words\n\ngit branch: works on branches\n-D: deletes even when not merged [2J\nhttps://git-scm.com/docs/git-branch\n\n", text);
        Assert.Contains("# What your answers do", text);
        var bare = McpOffer.ExplainText("claude-code", "x", null, null);
        Assert.Contains("No reason was given.", bare);
        Assert.DoesNotContain("What each part does", bare);
    }

    [Fact]
    public void The_tool_is_axClaude_s_and_needs_no_run_switch_since_the_user_is_asked_every_time()
    {
        Assert.Equal((Dispatch.AxClaude, false), McpTools.AppTools[McpTools.Offer]);
        var schema = McpTools.All.Single(tool => tool.Name == McpTools.Offer).InputSchema;
        Assert.Equal("command", schema["required"]![0]!.GetValue<string>());
    }
}
