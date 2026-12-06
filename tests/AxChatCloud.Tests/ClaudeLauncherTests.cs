using System.Diagnostics;
using AxChatCloud.Core.Pty;

namespace AxChatCloud.Tests;

public class ClaudeLauncherTests
{
    /// <summary>A fake claude.cmd with the body given, in a folder of its own that goes with the test.</summary>
    private sealed class FakeClaude : IDisposable
    {
        private readonly TempFolder _dir = new("axchatcloud-tests");

        public FakeClaude(string body)
        {
            Command = _dir.File("claude.cmd", "@echo off\r\n" + body + "\r\n");
        }

        public string Command { get; }

        public void Dispose() => _dir.Dispose();
    }

    [Fact]
    public void The_child_environment_keeps_the_config_folder_and_drops_the_other_claude_variables()
    {
        var before = (Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR"), Environment.GetEnvironmentVariable("CLAUDECODE"));
        try
        {
            Environment.SetEnvironmentVariable("CLAUDE_CONFIG_DIR", @"D:\claude-config");
            Environment.SetEnvironmentVariable("CLAUDECODE", "1");
            var env = ClaudeLauncher.BuildEnvironment();
            Assert.Equal(@"D:\claude-config", env["CLAUDE_CONFIG_DIR"]);
            Assert.False(env.ContainsKey("CLAUDECODE"));
        }
        finally
        {
            Environment.SetEnvironmentVariable("CLAUDE_CONFIG_DIR", before.Item1);
            Environment.SetEnvironmentVariable("CLAUDECODE", before.Item2);
        }
    }

    [Fact]
    public void The_child_environment_carries_the_questions_pipe_when_given_and_never_an_inherited_one()
    {
        // docs/axChatCloud/stream-mode.md SM-7.3: the relay Claude Code starts finds the window's pipe in the environment
        // the window gave. A window started from inside another axChatCloud's session inherits that window's variable,
        // and its Claude Code's questions must never go there.
        var variable = AxChatCloud.Core.Streaming.AskRelay.Variable;
        var before = Environment.GetEnvironmentVariable(variable);
        try
        {
            Environment.SetEnvironmentVariable(variable, "AxKit-ask-outer;" + new string('0', 64));
            Assert.False(ClaudeLauncher.BuildEnvironment().ContainsKey(variable));
            Assert.False(ClaudeLauncher.BuildEnvironment(askPipe: string.Empty).ContainsKey(variable));

            var mine = AxChatCloud.Core.Streaming.AskRelay.NewPipeName("S-1-5-21-1");
            var env = ClaudeLauncher.BuildEnvironment(askPipe: mine);
            Assert.Equal(mine, env[variable]);
            Assert.Single(env.Keys, key => key.Equals(variable, StringComparison.OrdinalIgnoreCase));

            // SPEC.md FR-1.3 (the second look at step 5, F4): no variable of axChatCloud's own but the pipe. The names are
            // this process's, less the CLAUDE ones but the config folder and less an inherited pipe, plus the pipe given.
            var expected = Environment.GetEnvironmentVariables().Keys.Cast<string>()
                .Where(key => !(key.StartsWith("CLAUDE", StringComparison.OrdinalIgnoreCase) && !key.Equals(AxChatCloud.Core.ClaudeCodeSettings.ConfigDirVariable, StringComparison.OrdinalIgnoreCase)))
                .Where(key => !key.Equals(variable, StringComparison.OrdinalIgnoreCase))
                .Append(variable);
            Assert.Equal(expected.Order(StringComparer.OrdinalIgnoreCase), env.Keys.Order(StringComparer.OrdinalIgnoreCase), StringComparer.OrdinalIgnoreCase);
        }
        finally
        {
            Environment.SetEnvironmentVariable(variable, before);
        }
    }

    /// <summary>SM-6.2: auth status's exit code alone says whether Claude Code is signed in; any other end is not known.</summary>
    [Theory]
    [InlineData("exit /b 0", true)]
    [InlineData("exit /b 1", false)]
    [InlineData("exit /b 2", null)]
    public async Task Auth_status_says_signed_in_by_its_exit_code_alone(string end, bool? signedIn)
    {
        // The account's words on standard output, as Claude Code prints them: read and dropped.
        using var claude = new FakeClaude("if not \"%~1 %~2\"==\"auth status\" exit /b 9\r\necho {\"loggedIn\":true,\"email\":\"someone\"}\r\n" + end);
        Assert.Equal(signedIn, await ClaudeLauncher.SignedInAsync(claude.Command,TimeSpan.FromSeconds(30)));
    }

    /// <summary>FR-1.3: the sign-in question's Claude Code gets the launcher's environment, not this process's whole one.</summary>
    [Fact]
    public async Task Auth_status_runs_without_the_CLAUDE_variables_of_this_process()
    {
        // Names of this test's own, so that no other test of the run meets them.
        var outer = "CLAUDE_AXKIT_TEST_" + Guid.NewGuid().ToString("N");
        var plain = "AXKIT_TEST_" + Guid.NewGuid().ToString("N");
        try
        {
            Environment.SetEnvironmentVariable(outer, "of an outer session");
            Environment.SetEnvironmentVariable(plain, "kept");
            using var claude = new FakeClaude($"if defined {outer} exit /b 1\r\nif not defined {plain} exit /b 2\r\nexit /b 0");
            Assert.True(await ClaudeLauncher.SignedInAsync(claude.Command, TimeSpan.FromSeconds(30)));
        }
        finally
        {
            Environment.SetEnvironmentVariable(outer, null);
            Environment.SetEnvironmentVariable(plain, null);
        }
    }

    [Fact]
    public async Task Auth_status_that_does_not_answer_in_time_is_not_known()
    {
        using var claude = new FakeClaude("ping -n 30 127.0.0.1 >nul\r\nexit /b 0");
        var watch = Stopwatch.StartNew();
        Assert.Null(await ClaudeLauncher.SignedInAsync(claude.Command,TimeSpan.FromSeconds(1)));
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(20), $"took {watch.Elapsed}");
    }

    /// <summary>SM-6.2: auth login is run with its own words, and its end is all that counts, whatever its exit code.</summary>
    [Fact]
    public async Task Auth_login_that_ends_by_itself_has_ended()
    {
        using var claude = new FakeClaude("if not \"%~1 %~2\"==\"auth login\" exit /b 9\r\nexit /b 1");
        Assert.True(await ClaudeLauncher.SignInAsync(claude.Command,TimeSpan.FromSeconds(30), CancellationToken.None));
    }

    /// <summary>SM-6.2: the browser may never come back: the sign-in ends at its time limit, or at once when the user stops waiting.</summary>
    [Fact]
    public async Task Auth_login_ends_at_its_time_limit_and_when_stopped()
    {
        using var claude = new FakeClaude("ping -n 30 127.0.0.1 >nul\r\nexit /b 0");
        var watch = Stopwatch.StartNew();
        Assert.False(await ClaudeLauncher.SignInAsync(claude.Command, TimeSpan.FromSeconds(1), CancellationToken.None));
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(20), $"took {watch.Elapsed}");

        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(1));
        watch.Restart();
        Assert.False(await ClaudeLauncher.SignInAsync(claude.Command, TimeSpan.FromMinutes(5), stop.Token));
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(20), $"took {watch.Elapsed}");
    }

    [Fact]
    public async Task Auth_of_a_claude_that_cannot_start_is_not_known()
    {
        var nowhere = Path.Combine(Path.GetTempPath(), "axclaude-nowhere-" + TempFolder.Run + Guid.NewGuid().ToString("N"), "claude.exe");
        Assert.Null(await ClaudeLauncher.SignedInAsync(nowhere, TimeSpan.FromSeconds(5)));
        Assert.False(await ClaudeLauncher.SignInAsync(nowhere, TimeSpan.FromSeconds(5), CancellationToken.None));
    }

    /// <summary>SM-6.2: the sign-in is the account's: both auth calls run in the home folder, never a project's, whose settings can name programs.</summary>
    [Fact]
    public async Task Auth_runs_in_the_home_folder()
    {
        Assert.Equal(AxKit.Core.AutomationEnvironment.Home ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ClaudeLauncher.AuthFolder);
        // The folder it runs in, compared by the fake itself: it ends at once there and never ends anywhere else.
        using var claude = new FakeClaude("if /i \"%CD%\"==\"" + ClaudeLauncher.AuthFolder.TrimEnd('\\') + "\" exit /b 0\r\nping -n 30 127.0.0.1 >nul");
        Assert.True(await ClaudeLauncher.SignedInAsync(claude.Command, TimeSpan.FromSeconds(10)));
        Assert.True(await ClaudeLauncher.SignInAsync(claude.Command, TimeSpan.FromSeconds(10), CancellationToken.None));
    }

    [Fact]
    public void Split_at_whitespace_including_new_lines()
    {
        Assert.Equal(["--continue", "--permission-mode", "plan"], ClaudeLauncher.SplitArguments("  --continue\r\n--permission-mode   plan \n"));
    }

    [Fact]
    public void Empty_and_blank_text_give_no_arguments()
    {
        Assert.Empty(ClaudeLauncher.SplitArguments(string.Empty));
        Assert.Empty(ClaudeLauncher.SplitArguments(" \r\n\t"));
    }

    [Fact]
    public void Quotes_keep_spaces_and_an_escaped_quote_is_literal()
    {
        Assert.Equal(
            ["--append-system-prompt", "Always say \"hi\" first", "--name", "my feature"],
            ClaudeLauncher.SplitArguments("--append-system-prompt \"Always say \\\"hi\\\" first\" --name \"my feature\""));
        Assert.Equal(["ab c"], ClaudeLauncher.SplitArguments("a\"b c\""));
        Assert.Equal([string.Empty], ClaudeLauncher.SplitArguments("\"\""));
    }

    [Fact]
    public void Join_and_split_round_trip()
    {
        string[] arguments = ["--continue", "--name", "my feature", "say \"hi\"", string.Empty];
        var line = ClaudeLauncher.JoinArguments(arguments);
        Assert.Equal("--continue --name \"my feature\" \"say \\\"hi\\\"\" \"\"", line);
        Assert.Equal(arguments, ClaudeLauncher.SplitArguments(line));
    }

    [Fact]
    public void Backslashes_follow_the_windows_rules()
    {
        // Literal everywhere but in front of a quote: a quoted folder with its trailing backslash keeps the arguments after it.
        string[] arguments = ["--add-dir", @"C:\Dir With Space\", @"C:\plain\", @"back\\slash", "odd\\\"quote"];
        var line = ClaudeLauncher.JoinArguments(arguments);
        Assert.Equal(@"--add-dir ""C:\Dir With Space\\"" C:\plain\ back\\slash ""odd\\\""quote""", line);
        Assert.Equal(arguments, ClaudeLauncher.SplitArguments(line));
        Assert.Equal([@"C:\Dir With Space\", "--verbose"], ClaudeLauncher.SplitArguments(@"""C:\Dir With Space\\"" --verbose"));
    }

    [Fact]
    public void The_command_line_quotes_the_executable_and_the_arguments_that_need_it()
    {
        Assert.Equal(
            @"""C:\Tools\claude.exe"" --ax-screen-reader --name ""my feature""",
            ClaudeLauncher.BuildCommandLine(@"C:\Tools\claude.exe", ["--ax-screen-reader", "--name", "my feature"]).CommandLine);
        // The native program takes any character: nothing is refused.
        var odd = ClaudeLauncher.BuildCommandLine(@"C:\Tools\claude.exe", ["--add-dir", @"C:\R&D", "--name", "100% wow!"]);
        Assert.Null(odd.Refusal);
        Assert.Equal(@"""C:\Tools\claude.exe"" --add-dir C:\R&D --name ""100% wow!""", odd.CommandLine);
    }

    [Fact]
    public void A_cmd_wrapper_runs_through_cmd_exe_with_the_whole_line_quoted_once_more()
    {
        // cmd /s strips the outer quotes, leaving the quoted path and the arguments, each in quotes of its own; the extension's case does not matter.
        // S-1: cmd.exe by its full path, never one in the project folder.
        var cmd = "\"" + AxKit.Core.SystemPrograms.Cmd + "\"";
        Assert.Equal(
            cmd + @" /d /s /c """"C:\npm\claude.cmd"" ""--name"" ""my feature""""",
            ClaudeLauncher.BuildCommandLine(@"C:\npm\claude.cmd", ["--name", "my feature"]).CommandLine);
        Assert.StartsWith(cmd + " /d /s /c ", ClaudeLauncher.BuildCommandLine(@"C:\npm\CLAUDE.CMD", ["--continue"]).CommandLine);
    }

    [Fact]
    public void A_cmd_wrapper_gets_a_folder_named_R_and_D_in_quotes_and_is_refused_what_no_quoting_makes_safe()
    {
        // docs/axKit/repairs.json R-24.
        var cmd = "\"" + AxKit.Core.SystemPrograms.Cmd + "\"";
        var line = ClaudeLauncher.BuildCommandLine(@"C:\npm\claude.cmd", ["--ax-screen-reader", "--add-dir", @"C:\work\R&D"]);
        Assert.Null(line.Refusal);
        Assert.Equal(cmd + @" /d /s /c """"C:\npm\claude.cmd"" ""--ax-screen-reader"" ""--add-dir"" ""C:\work\R&D""""", line.CommandLine);

        foreach (var (argument, character) in new[] { (@"C:\work\100%", "a percent sign (%)"), ("wow!", "an exclamation mark (!)"), ("say \"hi\"", "a double quote (\")") })
        {
            var refusal = ClaudeLauncher.BuildCommandLine(@"C:\npm\claude.cmd", ["--name", argument]).Refusal;
            Assert.NotNull(refusal);
            Assert.StartsWith("claude.cmd is a batch program, which Windows runs through cmd.exe, and \"" + argument + "\" holds " + character, refusal);
            Assert.EndsWith(AxKit.Core.ClaudeCodeProgram.BatchAdvice, refusal);
        }
    }

    [Fact]
    public async Task A_real_claude_cmd_receives_the_arguments_as_they_were_sent()
    {
        // The session's own line, run by cmd.exe: what the batch file got, split as Windows splits it, is what was sent.
        using var claude = new FakeClaude(">\"%~dp0out.txt\" echo %*");
        string[] sent = ["--add-dir", @"C:\work\R&D", "--name", "a^b it's (1)", "x&mkdir pwned", @"C:\dir with space\"];
        var line = ClaudeLauncher.BuildCommandLine(claude.Command, sent);
        Assert.Null(line.Refusal);
        var folder = Path.GetDirectoryName(claude.Command)!;
        var result = await AxKit.Core.ProcessRun.RunAsync(new ProcessStartInfo(line.FileName, line.Arguments) { WorkingDirectory = folder }, [], TimeSpan.FromSeconds(30));
        Assert.Equal(0, result.ExitCode);
        Assert.Equal(sent, ClaudeLauncher.SplitArguments(File.ReadAllText(Path.Combine(folder, "out.txt"))));
        Assert.False(Directory.Exists(Path.Combine(folder, "pwned")));
    }

    [Fact]
    public async Task A_claude_cmd_in_a_folder_cmd_would_act_on_is_not_run()
    {
        // Asked of the version until 2026-12-04, when the version's question went with the screen; the sign-in's runs
        // take the same refusal (BuildCommandLine).
        using var temp = new TempFolder("axchatcloud-tests");
        var claude = temp.File(@"R&D\claude.cmd", "@exit /b 0\r\n");
        Assert.Null(await ClaudeLauncher.SignedInAsync(claude, TimeSpan.FromSeconds(10)));
        Assert.False(await ClaudeLauncher.SignInAsync(claude, TimeSpan.FromSeconds(10), CancellationToken.None));
    }
}
