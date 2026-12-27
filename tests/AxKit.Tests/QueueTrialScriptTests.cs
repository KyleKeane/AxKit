using System.Diagnostics;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// <c>tools/queue-trial.ps1</c> (a trial of the test slots with stand-in builders) and the <c>-Since</c> filter of
/// <c>tools/times.ps1</c> that prints one trial's lines alone: the arguments refused before any process is started, and
/// the filter on a made-up log in a temporary folder. A real trial is never run here: it would take the computer's slots.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "procedure")]
public sealed class QueueTrialScriptTests
{
    private static ProcessResult Run(params string[] arguments)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass" }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "the script did not end");
        return result;
    }

    private static string Tool(string name) => Path.Combine(SourceTexts.RepositoryRoot(), "tools", name);

    private static ProcessResult Trial(params string[] arguments) =>
        Run(["-File", Tool("queue-trial.ps1"), .. arguments]);

    [Theory]
    [InlineData("0")]
    [InlineData("11")]
    [InlineData("-3")]
    public void A_number_of_builders_outside_one_to_ten_is_refused_before_anything_starts(string builders)
    {
        var result = Trial("-Builders", builders);
        Assert.Equal(1, result.ExitCode);
        Assert.Contains("-Builders takes 1 to 10", result.Output, StringComparison.Ordinal);
        Assert.DoesNotContain("started at", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void A_class_word_that_is_none_and_a_window_script_that_is_not_there_are_refused_with_a_good_number()
    {
        var badClass = Trial("-Builders", "1", "-Class", "two words");
        Assert.Equal(1, badClass.ExitCode);
        Assert.Contains("-Class takes one word", badClass.Output, StringComparison.Ordinal);

        var noScript = Trial("-Builders", "1", "-Window", "tests\\scripts\\nowhere\\00-none.txt");
        Assert.Equal(1, noScript.ExitCode);
        Assert.Contains("-Window names no script file", noScript.Output, StringComparison.Ordinal);

        var noFolder = Trial("-Builders", "1", "-Roots", Path.Combine(Path.GetTempPath(), "axkit-test-no-such-folder"));
        Assert.Equal(1, noFolder.ExitCode);
        Assert.Contains("-Roots names a folder without test.ps1", noFolder.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Since_keeps_the_lines_that_started_at_or_after_it_and_a_time_that_is_none_is_refused()
    {
        using var folder = new TempFolder("queue-since");
        var file = folder.File("times.jsonl", string.Join('\n',
            Line("2026-12-21T09:00:00+01:00", 1),
            Line("2026-12-21T10:00:00+01:00", 2),
            Line("2026-12-21T10:30:00+01:00", 2),
            Line("2026-12-21T09:45:00+00:00", 3)) + "\n");

        var kept = Run("-File", Tool("times.ps1"), "-File", file, "-Queue", "-Since", "2026-12-21T10:00:00+01:00");
        Assert.Equal(0, kept.ExitCode);
        var rows = kept.Output!.ReplaceLineEndings("\n").Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Contains("inFlight 2: 2 run(s)", rows);
        // Counterexample: the line before the time is out; the one written in another zone is read by the moment it names
        // (09:45 at +00:00 is 10:45 at +01:00), so that it stays.
        Assert.DoesNotContain("inFlight 1: 1 run(s)", rows);
        Assert.Contains("inFlight 3: 1 run(s)", rows);

        var none = Run("-File", Tool("times.ps1"), "-File", file, "-Queue", "-Since", "yesterday-ish");
        Assert.Equal(1, none.ExitCode);
        Assert.Contains("-Since takes an ISO time", none.Output, StringComparison.Ordinal);
    }

    private static string Line(string started, int inFlight) =>
        $"{{\"kind\":\"test\",\"what\":\"axKit\",\"started\":\"{started}\",\"seconds\":10,\"waited\":0,\"holder\":\"agent-one\",\"inFlight\":{inFlight},\"passed\":true}}";
}
