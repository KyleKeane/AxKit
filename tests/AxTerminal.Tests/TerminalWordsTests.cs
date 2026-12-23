using AxTerminal.Core;

namespace AxTerminal.Tests;

/// <summary>What the window says of the shell (SPEC.md AT-2.3, AT-5.1, AT-D8), from plain values.</summary>
public sealed class TerminalWordsTests
{
    [Fact]
    public void The_word_of_a_commands_end_comes_from_its_exit_code()
    {
        Assert.Equal(TerminalWords.Done, TerminalWords.Finished(null));
        Assert.Equal(TerminalWords.Done, TerminalWords.Finished(0));
        Assert.Equal(TerminalWords.Failed, TerminalWords.Finished(ShellTexts.ErrorWithoutCode));
        Assert.Equal($"{TerminalWords.Failed}, exit code 3", TerminalWords.Finished(3));
    }

    [Fact]
    public void The_word_of_an_end_stands_before_the_output_and_ready_after_the_banner()
    {
        Assert.Equal($"{TerminalWords.Done}. hello", TerminalWords.WithFinished(TerminalWords.Done, "hello", announceDone: true));
        Assert.Equal($"{TerminalWords.Failed}, exit code 1. oops", TerminalWords.WithFinished(TerminalWords.Finished(1), "oops", announceDone: true));
        // The banner's own full stop is not doubled.
        Assert.Equal($"Windows PowerShell. {TerminalWords.Ready}", TerminalWords.WithFinished(TerminalWords.Ready, "Windows PowerShell. ", announceDone: true));
        Assert.Equal(TerminalWords.Done, TerminalWords.WithFinished(TerminalWords.Done, null, announceDone: true));
        Assert.Equal("hello", TerminalWords.WithFinished(null, "hello", announceDone: true));
    }

    [Fact]
    public void With_done_off_the_output_goes_alone_and_failed_is_still_said()
    {
        Assert.Equal("hello", TerminalWords.WithFinished(TerminalWords.Done, "hello", announceDone: false));
        Assert.Null(TerminalWords.WithFinished(TerminalWords.Done, null, announceDone: false));
        Assert.Equal($"{TerminalWords.Failed}. oops", TerminalWords.WithFinished(TerminalWords.Failed, "oops", announceDone: false));
        Assert.Equal(TerminalWords.Ready, TerminalWords.WithFinished(TerminalWords.Ready, null, announceDone: false));
        Assert.Null(TerminalWords.WithFinished(null, null, announceDone: true));
    }

    [Fact]
    public void The_status_state_follows_the_shell()
    {
        Assert.Equal(TerminalWords.ShellEnded, TerminalWords.State(shellRunning: false, hasMarks: true, running: true, "dir", hasPrompt: true));
        Assert.Equal(string.Empty, TerminalWords.State(shellRunning: true, hasMarks: false, running: false, null, hasPrompt: false));
        Assert.Equal("Running: dir", TerminalWords.State(shellRunning: true, hasMarks: true, running: true, "dir", hasPrompt: true));
        Assert.Equal(TerminalWords.Starting, TerminalWords.State(shellRunning: true, hasMarks: true, running: false, null, hasPrompt: false));
        Assert.Equal(TerminalWords.Idle, TerminalWords.State(shellRunning: true, hasMarks: true, running: false, null, hasPrompt: true));
    }

    [Fact]
    public void F7_says_the_state_then_the_prompt_or_the_directory()
    {
        var now = new DateTime(2026, 12, 23, 10, 0, 0);
        Assert.Equal($"{TerminalWords.ShellEnded}, C:\\work",
            TerminalWords.WhatIsRunning(shellRunning: false, hasMarks: true, running: false, null, null, now, null, "PowerShell", "C:\\work"));
        Assert.Equal("Running: ping, 12 seconds, PS C:\\work>",
            TerminalWords.WhatIsRunning(shellRunning: true, hasMarks: true, running: true, "ping", now.AddSeconds(-12.7), now, "PS C:\\work>", "PowerShell", "C:\\work"));
        Assert.Equal("Running: ping, 0 seconds, C:\\work",
            TerminalWords.WhatIsRunning(shellRunning: true, hasMarks: true, running: true, "ping", null, now, null, "PowerShell", "C:\\work"));
        Assert.Equal($"{TerminalWords.NoMarks}, C:\\work",
            TerminalWords.WhatIsRunning(shellRunning: true, hasMarks: false, running: false, null, null, now, null, "Custom", "C:\\work"));
        Assert.Equal($"{TerminalWords.Starting}, C:\\work",
            TerminalWords.WhatIsRunning(shellRunning: true, hasMarks: true, running: false, null, null, now, null, "PowerShell", "C:\\work"));
        Assert.Equal($"{TerminalWords.Idle}, PowerShell, PS C:\\work>",
            TerminalWords.WhatIsRunning(shellRunning: true, hasMarks: true, running: false, null, null, now, "PS C:\\work>", "PowerShell", "C:\\work"));
    }
}
