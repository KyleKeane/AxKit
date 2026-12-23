using System.Diagnostics;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// The pure part of <c>tools/first-start.ps1</c> (<c>tools/first-start-rows.ps1</c>), run by Windows PowerShell on
/// made-up forms: the answer that agrees to nothing, never a yes (the count's one rule, docs/axKit/plan.md phase 2,
/// 11), a form with no such answer left unanswered, and a form read into its row with its kind and the answer it
/// starts on. The planted fault: a choice that took the first answer, or the first that starts on "No" whatever
/// follows, fails the first two tests.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "procedure")]
public sealed class FirstStartScriptTests
{
    private static string Evaluate(string expression)
    {
        var rows = Path.Combine(SourceTexts.RepositoryRoot(), "tools", "first-start-rows.ps1");
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-Command", $". '{rows}'; {expression}" })
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "the script did not end");
        Assert.Equal(0, result.ExitCode);
        return (result.Output ?? string.Empty).ReplaceLineEndings("\n").Trim();
    }

    [Fact]
    public void The_answer_taken_is_the_first_that_declines_and_never_a_yes()
    {
        var picked = Evaluate(string.Join("; ",
            "Select-FirstStartDecline @('&Turn on', '&Not now')",
            "Select-FirstStartDecline @('Yes', 'No')",
            "Select-FirstStartDecline @('Install Claude Code now', 'Later', 'Cancel')",
            "Select-FirstStartDecline @('Read the details', 'Do not install', 'Close')",
            "Select-FirstStartDecline @('No, allow it this time', 'Cancel')",
            "Select-FirstStartDecline @('&Close')"));
        Assert.Equal("1\n1\n1\n1\n1\n0", picked);
    }

    [Fact]
    public void A_form_whose_answers_all_agree_gets_no_answer()
    {
        var picked = Evaluate(string.Join("; ",
            "Select-FirstStartDecline @('Allow', 'Turn on only', 'Install')",
            "Select-FirstStartDecline @()",
            "Select-FirstStartDecline @('Later, install it', 'Yes')"));
        Assert.Equal("-1\n-1\n-1", picked);
    }

    [Fact]
    public void A_form_is_read_into_a_row_with_its_kind_and_the_answer_it_starts_on()
    {
        var row = Evaluate(
            "ConvertTo-FirstStartRow 'axFile' 1 1 'question' 'Add axKit to Claude Code' 'Claude Code may use axKit Tools.' @('&Turn on', '&Not now') 0 | ConvertTo-Json -Compress");
        Assert.Contains("\"kind\":\"consent\"", row, StringComparison.Ordinal);
        Assert.Contains("\"title\":\"Add axKit to Claude Code\"", row, StringComparison.Ordinal);
        Assert.Contains("\"answers\":[\"Turn on\",\"Not now\"]", row, StringComparison.Ordinal);
        Assert.Contains("\"startsOn\":\"Turn on\"", row, StringComparison.Ordinal);
        Assert.Contains("\"startsYes\":true", row, StringComparison.Ordinal);
        Assert.Contains("\"answered\":\"Not now\"", row, StringComparison.Ordinal);

        var boxFirst = Evaluate(
            "ConvertTo-FirstStartRow 'axTerminal' 1 1 'question' 'Before axTerminal connects to Windows PowerShell' 'Its terms are the licence.' @('&Connect', '&Not now') -1 'I understand (CheckButton)' | ConvertTo-Json -Compress");
        Assert.Contains("\"kind\":\"consent\"", boxFirst, StringComparison.Ordinal);
        Assert.Contains("\"startsOn\":\"\"", boxFirst, StringComparison.Ordinal);
        Assert.Contains("\"focusAt\":\"I understand (CheckButton)\"", boxFirst, StringComparison.Ordinal);
        Assert.Contains("\"startsYes\":false", boxFirst, StringComparison.Ordinal);
        Assert.Contains("\"answered\":\"Not now\"", boxFirst, StringComparison.Ordinal);

        var kinds = Evaluate(string.Join("; ",
            "Get-FirstStartKind 'Welcome' 'Press F1 for help.' @('Close')",
            "Get-FirstStartKind 'axKit 6.1.0 is out' 'A newer release is ready.' @('Update now', 'Later')",
            "Get-FirstStartKind 'Theme' 'Which look do you want?' @('Use the dark one', 'Cancel')",
            "Get-FirstStartKind 'Could not read the settings' 'The file did not read.' @('Close')"));
        Assert.Equal("reminder\nupdate\nquestion\nerror", kinds);
    }
}
