using AxKit.Core;

namespace AxKit.Tests;

/// <summary>The start line's command line (security rule SR-95): the message's words never reach the log.</summary>
public sealed class CommandLineTextTests
{
    [Fact]
    public void The_message_is_logged_as_its_length()
    {
        var line = CommandLineText.ForLog([@"C:\work", "--message", "Issue 12: words from a stranger", "--", "--resume"]);
        Assert.Equal(@"C:\work --message <message, 31 characters> -- <claude arguments, 1 parts>", line);
        Assert.DoesNotContain("stranger", line);
    }

    /// <summary>
    /// Claude Code's own arguments after <c>--</c> (a session's id, an inline <c>--mcp-config</c> that can hold a token)
    /// are counted and never written, whatever follows them (bundle SPEC AX-5.1a).
    /// </summary>
    [Fact]
    public void Claude_Codes_own_arguments_after_the_double_dash_are_counted_never_written()
    {
        const string id = "e585e125-b63e-4a5e-af77-b2eb1f6ddaa2";
        const string config = """{"mcpServers":{"x":{"command":"node","env":{"API_KEY":"planted-token-0000"}}}}""";
        var line = CommandLineText.ForLog(["chatcloud", @"C:\work", "--", "--resume", id, "--mcp-config", config, "--message", "words"]);
        Assert.Equal(@"chatcloud C:\work -- <claude arguments, 6 parts>", line);
        Assert.DoesNotContain(id, line);
        Assert.DoesNotContain("planted-token", line);
        Assert.DoesNotContain("words", line);
        Assert.Equal("chatcloud -- <claude arguments, 0 parts>", CommandLineText.ForLog(["chatcloud", "--"]));
    }

    /// <summary>A command handed to axTerminal holds an item's values (axTerminal's SPEC AT-1.5a): its parts are counted, never written.</summary>
    [Fact]
    public void A_handed_command_is_logged_as_the_number_of_its_parts()
    {
        var line = CommandLineText.ForLog(["terminal", @"C:\work", "--command", "gh", "issue", "comment", "--body", "words of an item"]);
        Assert.Equal(@"terminal C:\work --command <command, 5 parts>", line);
        Assert.DoesNotContain("words", line);
    }

    /// <summary>
    /// The test run's doors of the launch sequence (axHelp's <c>--selection</c>, axClipboard's <c>--search-key</c>) carry
    /// words in place of a selection; refused outside a test run, a start typed by hand still reaches the start line:
    /// their words are logged as their length, as a message's are.
    /// </summary>
    [Fact]
    public void A_selection_s_words_are_logged_as_their_length()
    {
        var help = CommandLineText.ForLog(["help", "--selection", "my bank password"]);
        Assert.Equal("help --selection <words, 16 characters>", help);
        Assert.DoesNotContain("bank", help);
        var clip = CommandLineText.ForLog(["clipboard", "--search-key", "private words"]);
        Assert.Equal("clipboard --search-key <words, 13 characters>", clip);
        Assert.DoesNotContain("private", clip);
        Assert.Equal("--selection", CommandLineText.ForLog(["--selection"]));
    }

    [Fact]
    public void Other_arguments_pass_as_they_are()
    {
        Assert.Equal("--message", CommandLineText.ForLog(["--message"]));
        Assert.Equal(string.Empty, CommandLineText.ForLog([]));
        Assert.Equal("down notes.md", CommandLineText.ForLog(["down", "notes.md"]));
    }

    /// <summary>A sensitive app's start line (MC-4.6) counts its arguments: a database's path never reaches the log.</summary>
    [Fact]
    public void A_sensitive_app_s_start_line_counts_its_arguments()
    {
        var line = CommandLineText.ForStartLine(sensitive: true, ["pass", @"C:\work\Bank.kdbx"]);
        Assert.Equal("2, not written", line);
        Assert.DoesNotContain("Bank", line);
        Assert.Equal("0, not written", CommandLineText.ForStartLine(sensitive: true, []));
        Assert.Equal(CommandLineText.ForLog(["down", "notes.md"]), CommandLineText.ForStartLine(sensitive: false, ["down", "notes.md"]));
    }

    /// <summary>A command line a sensitive app cannot start on (MC-4.6): the log keeps fixed words, since the message can repeat an argument.</summary>
    [Fact]
    public void A_sensitive_app_s_bad_command_line_is_logged_without_its_message()
    {
        var kept = CommandLineText.ForBadLine(sensitive: true, "axChatLocal takes one connection's title: Work server");
        Assert.Equal("the message is shown and not written", kept);
        Assert.Equal("axCalc takes no arguments: 1", CommandLineText.ForBadLine(sensitive: false, "axCalc takes no arguments: 1"));
    }
}