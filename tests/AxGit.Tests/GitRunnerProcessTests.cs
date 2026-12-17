using AxGit.Core;
using AxKit.Core;

namespace AxGit.Tests;

/// <summary>
/// Running git as a process (docs/axGIT/SPEC.md AG-1.5), against a fake git.cmd the test writes: the output and the
/// exit code, the timeout that stops a command, and a program git started that keeps the output open after git has
/// finished (a signing agent, which would otherwise hold the window at "Working").
/// </summary>
[Collection(GitProgram.Collection)]
public sealed class GitRunnerProcessTests : IDisposable
{
    private readonly TempFolder _dir = new("axgit-tests");
    private readonly string _program = GitRunner.Program;

    public void Dispose()
    {
        GitRunner.Program = _program;
        _dir.Dispose();
    }

    /// <summary>A fake git: a batch file with the body given, which the runner starts in git's place.</summary>
    private void Fake(string body)
    {
        GitRunner.Program = _dir.File("git.cmd", "@echo off\r\n" + body + "\r\n");
    }

    [Fact]
    public async Task A_missing_git_is_said_as_such()
    {
        GitRunner.Program = Path.Combine(_dir.Path, "no-such-git.exe");
        await Assert.ThrowsAsync<GitNotFoundException>(() => GitRunner.RunAsync(null, ["--version"], GitRunner.Short));
    }

    /// <summary>AG-1.5c: a file that is no program is there, and Windows refuses its start with another error than "not found".</summary>
    [Fact]
    public async Task A_git_that_is_there_and_does_not_start_is_not_said_as_missing()
    {
        GitRunner.Program = _dir.File("git.exe", "not a program");
        var refused = await Assert.ThrowsAsync<GitNotStartedException>(() => GitRunner.RunAsync(null, ["--version"], GitRunner.Short));
        Assert.False(refused.ByAxKitTools);
        // Windows' own reason alone: never the program's path or a folder, which the start's own message holds.
        Assert.NotEqual(string.Empty, refused.Message);
        Assert.DoesNotContain(_dir.Path, refused.Message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("git.exe", refused.Message, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>AG-1.5c: the start axKit's own door refuses, in a run through axKit Tools the user was not asked about, carries the door's sentence and its mark.</summary>
    [Fact]
    public async Task A_start_refused_in_a_run_through_axKit_Tools_is_not_said_as_missing()
    {
        Fake("echo hello");
        var refused = await Assert.ThrowsAsync<GitNotStartedException>(() =>
            ToolScope.Run(new ToolRun(ToolRunState.Unasked, "Claude", null), () => GitRunner.RunAsync(null, ["--version"], GitRunner.Short)));
        Assert.True(refused.ByAxKitTools);
        Assert.Equal(ToolDoor.Refusal(Door.StartProgram), refused.Message);
    }

    [Fact]
    public async Task The_output_and_the_exit_code_come_back()
    {
        Fake("echo hello\r\necho oops 1>&2\r\nexit /b 3");
        var result = await GitRunner.RunAsync(@"C:\repo", ["status"], TimeSpan.FromSeconds(30));
        Assert.Equal(3, result.ExitCode);
        Assert.False(result.Ok);
        Assert.Equal("hello", result.Output.Trim());
        Assert.Equal("oops", result.Error.Trim());
    }

    [Fact]
    public async Task A_command_past_the_timeout_is_stopped()
    {
        Fake("ping -n 30 127.0.0.1 >nul");
        var result = await GitRunner.RunAsync(null, ["fetch"], TimeSpan.FromSeconds(1));
        Assert.Equal(-1, result.ExitCode);
        Assert.Contains("did not finish", result.Error);
    }

    [Fact]
    public async Task A_program_git_started_that_keeps_the_output_open_ends_at_the_timeout()
    {
        // The fake exits at once, but the ping it started inherits its output pipe and keeps it open.
        Fake("echo early\r\nstart \"\" /b ping -n 20 127.0.0.1\r\nexit /b 0");
        var result = await GitRunner.RunAsync(null, ["commit"], TimeSpan.FromSeconds(2));
        Assert.Equal(0, result.ExitCode);
        Assert.Contains("kept its output open", result.Error);
        // What git itself printed is kept: were the output of such a run empty, a status read this way would be an
        // empty status, "nothing changed", with exit code 0. The ping writes into the same output after it, which is
        // why a list is never read from such a run (the window's LoadAsync).
        Assert.StartsWith("early", result.Output);
        Assert.True(result.Ok);
        Assert.True(result.OutputHeldOpen);
    }

    /// <summary>
    /// A git older than 2.44 does not know GIT_NO_LAZY_FETCH and fetches what a partial clone left out by itself, so
    /// axGIT runs no command with it, the opening first, and says why. Read from a fake git that gives its version and
    /// nothing else; no test depends on the git installed.
    /// </summary>
    [Fact]
    public async Task A_git_older_than_2_44_runs_no_command()
    {
        GitTests.UseOwnHooksFolder();
        Fake("echo git version 2.43.0.windows.1");
        var root = Directory.CreateDirectory(Path.Combine(_dir.Path, "repo")).FullName;
        var session = new GitSession(root);
        var opened = await session.OpenAsync();
        Assert.True(opened.NotRun, opened.AllText);
        Assert.False(session.Opened);
        Assert.Equal("axGIT needs Git 2.44 or later, and this one says git version 2.43.0.windows.1: an older git fetches what a partial clone left out by itself, without asking. Update Git, or use the repository in axTerminal.", opened.Error);

        // Git updated in place: the next command asks again and is no longer refused for the version.
        Fake("echo git version 2.44.0.windows.1");
        opened = await session.OpenAsync();
        Assert.DoesNotContain("needs Git 2.44", opened.Error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_command_stopped_at_the_timeout_keeps_what_it_printed_and_is_no_success()
    {
        Fake("echo so far\r\nping -n 30 127.0.0.1 >nul");
        var result = await GitRunner.RunAsync(null, ["status"], TimeSpan.FromSeconds(2));
        Assert.False(result.Ok);
        Assert.True(result.TimedOut);
        Assert.Equal("so far", result.Output.Trim());
    }
}
