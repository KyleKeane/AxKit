using System.Diagnostics;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// <c>tools/time-log.ps1</c> (the line of times a long run writes when it ends) and <c>tools/times.ps1</c> (the page of
/// the log with the median of each kind), run by Windows PowerShell on made-up lines in temporary folders, never the
/// real log: the line's fixed order, a what that can hold no path, a failure that never stops the run, and the medians.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "procedure")]
public sealed class TimesScriptTests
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

    private static ProcessResult Times(string file, params string[] arguments) =>
        Run(["-File", Tool("times.ps1"), "-File", file, .. arguments]);

    [Fact]
    public void A_line_has_its_keys_in_a_fixed_order_and_a_what_holds_no_path_or_output()
    {
        using var folder = new TempFolder("times-log");
        var file = Path.Combine(folder.Path, "nested", "times.jsonl");
        var command = $". '{Tool("time-log.ps1")}'; Write-TimeLine 'test' 'axKit; class Guard\\Tests C:\\secret\\place \"quoted\"' (Get-Date).AddSeconds(-7) $true 3 -File '{file}'; Write-TimeLine 'push' 'push check' (Get-Date) $false -File '{file}'";
        Assert.Equal(0, Run("-Command", command).ExitCode);

        var lines = File.ReadAllLines(file);
        Assert.Equal(2, lines.Length);
        Assert.Matches("^\\{\"kind\":\"test\",\"what\":\"axKit; class GuardTests Csecretplace quoted\",\"started\":\"\\d{4}-\\d\\d-\\d\\dT\\d\\d:\\d\\d:\\d\\d[+-]\\d\\d:\\d\\d\",\"seconds\":[78],\"waited\":3,\"passed\":true\\}$", lines[0]);
        Assert.EndsWith("\"seconds\":0,\"waited\":0,\"passed\":false}", lines[1], StringComparison.Ordinal);
        Assert.NotEqual(0xEF, File.ReadAllBytes(file)[0]);
    }

    [Fact]
    public void A_file_that_cannot_be_written_never_stops_the_run()
    {
        using var folder = new TempFolder("times-log");
        var blocked = folder.File("a-file", "x");
        var command = $". '{Tool("time-log.ps1")}'; Write-TimeLine 'test' 'x' (Get-Date) $true -File '{Path.Combine(blocked, "times.jsonl")}'; 'went on'";
        var result = Run("-Command", command);
        Assert.Equal(0, result.ExitCode);
        Assert.Contains("went on", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void The_page_has_the_median_of_the_runs_that_passed_for_each_kind_and_each_what()
    {
        using var folder = new TempFolder("times-page");
        var file = folder.File("times.jsonl", string.Join('\n',
            Line("test", "axKit", 100, 0, true),
            Line("test", "axKit", 300, 10, true),
            Line("test", "axKit", 900, 0, false),
            Line("test", "axFile", 50, 0, true),
            "this line does not read",
            Line("window", "axCalc, axFile", 20, 0, true)) + "\n");

        var page = Times(file);
        Assert.Equal(0, page.ExitCode);
        var rows = page.Output!.ReplaceLineEndings("\n").Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Contains("test: 4 run(s), 3 passed, median 100 s, waited median 0 s", rows);
        Assert.Contains("  axKit: 3 run(s), 2 passed, median 200 s, waited median 5 s", rows);
        Assert.Contains("  axFile: 1 run(s), 1 passed, median 50 s, waited median 0 s", rows);
        Assert.Contains("window: 1 run(s), 1 passed, median 20 s, waited median 0 s", rows);
        Assert.True(Array.IndexOf(rows, "test: 4 run(s), 3 passed, median 100 s, waited median 0 s") < Array.IndexOf(rows, "window: 1 run(s), 1 passed, median 20 s, waited median 0 s"));

        var last = Times(file, "-Last", "2");
        Assert.Contains("window: 1 run(s)", last.Output, StringComparison.Ordinal);
        Assert.DoesNotContain("axKit:", last.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void A_missing_log_is_said_and_never_fails()
    {
        using var folder = new TempFolder("times-page");
        var page = Times(Path.Combine(folder.Path, "nowhere.jsonl"));
        Assert.Equal(0, page.ExitCode);
        Assert.Contains("no line yet", page.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void A_line_gains_its_holder_as_a_last_folder_part_and_its_inFlight_after_the_wait()
    {
        using var folder = new TempFolder("times-log");
        var file = Path.Combine(folder.Path, "times.jsonl");
        var command = $". '{Tool("time-log.ps1")}'; Write-TimeLine 'test' 'axKit' (Get-Date) $true 3 -File '{file}' -Holder 'C:\\work\\agent-one\\' -InFlight 2; Write-TimeLine 'test' 'axKit' (Get-Date) $true 3 -File '{file}' -Holder 'bad name;\"x' -InFlight 0; Write-TimeLine 'test' 'axKit' (Get-Date) $true 3 -File '{file}'";
        Assert.Equal(0, Run("-Command", command).ExitCode);

        var lines = File.ReadAllLines(file);
        Assert.Equal(3, lines.Length);
        Assert.Contains("\"waited\":3,\"holder\":\"agent-one\",\"inFlight\":2,\"passed\":true}", lines[0], StringComparison.Ordinal);
        Assert.Contains("\"waited\":3,\"holder\":\"badnamex\",\"inFlight\":0,\"passed\":true}", lines[1], StringComparison.Ordinal);
        // Counterexample: a call that gives neither writes neither key, as every older caller's line.
        Assert.EndsWith("\"waited\":3,\"passed\":true}", lines[2], StringComparison.Ordinal);
    }

    [Fact]
    public void The_queue_page_groups_the_runs_by_inFlight_and_counts_the_lines_without_it()
    {
        using var folder = new TempFolder("times-page");
        var file = folder.File("times.jsonl", string.Join('\n',
            QueueLine("test", 20, 0, 0),
            QueueLine("test", 40, 0, 0),
            QueueLine("test", 100, 10, 1),
            QueueLine("test", 60, 30, 1),
            QueueLine("window", 10, 0, 2),
            QueueLine("test", 5, 0, 10),
            Line("test", "axKit", 7, 0, true),
            Line("commit", "commit step", 9, 0, true)) + "\n");

        var page = Times(file, "-Queue");
        Assert.Equal(0, page.ExitCode);
        var rows = page.Output!.ReplaceLineEndings("\n").Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Contains("inFlight 0: 2 run(s)", rows);
        Assert.Contains("  test: 2 run(s), median wait 0 s, median length 30 s", rows);
        Assert.Contains("inFlight 1: 2 run(s)", rows);
        Assert.Contains("  test: 2 run(s), median wait 20 s, median length 80 s", rows);
        Assert.Contains("inFlight 2: 1 run(s)", rows);
        Assert.Contains("  window: 1 run(s), median wait 0 s, median length 10 s", rows);
        Assert.Contains("without inFlight: 2", rows);
        Assert.Contains("Throughput: 6 run(s) ended in 130 s, 166.2 per hour.", rows);
        // Counterexample: the levels are in number order (10 after 2, not before it as text), and a line without
        // inFlight makes no row of its own.
        Assert.True(Array.IndexOf(rows, "inFlight 2: 1 run(s)") < Array.IndexOf(rows, "inFlight 10: 1 run(s)"));
        Assert.DoesNotContain(rows, row => row.StartsWith("commit", StringComparison.Ordinal) || row.Contains("commit:", StringComparison.Ordinal));
    }

    [Fact]
    public void The_queue_page_of_a_log_without_any_inFlight_says_so_and_never_fails()
    {
        using var folder = new TempFolder("times-page");
        var file = folder.File("times.jsonl", Line("test", "axKit", 7, 0, true) + "\n");
        var page = Times(file, "-Queue");
        Assert.Equal(0, page.ExitCode);
        Assert.Contains("without inFlight: 1", page.Output, StringComparison.Ordinal);
        Assert.Contains("Throughput: no run to count.", page.Output, StringComparison.Ordinal);
    }

    private static string QueueLine(string kind, int seconds, int waited, int inFlight) =>
        $"{{\"kind\":\"{kind}\",\"what\":\"axKit\",\"started\":\"2026-12-21T10:00:00+01:00\",\"seconds\":{seconds},\"waited\":{waited},\"holder\":\"agent-one\",\"inFlight\":{inFlight},\"passed\":true}}";

    private static string Line(string kind, string what, int seconds, int waited, bool passed) =>
        $"{{\"kind\":\"{kind}\",\"what\":\"{what}\",\"started\":\"2026-12-21T10:00:00+01:00\",\"seconds\":{seconds},\"waited\":{waited},\"passed\":{(passed ? "true" : "false")}}}";
}
