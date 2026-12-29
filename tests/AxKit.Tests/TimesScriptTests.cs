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
    public void A_line_gains_its_holder_as_a_last_folder_part_and_a_window_pass_its_inFlight()
    {
        using var folder = new TempFolder("times-log");
        var file = Path.Combine(folder.Path, "times.jsonl");
        var command = $". '{Tool("time-log.ps1")}'; Write-TimeLine 'window' 'axCalc' (Get-Date) $true 3 -File '{file}' -Holder 'C:\\work\\agent-one\\' -InFlight 2; Write-TimeLine 'test' 'axKit' (Get-Date) $true 3 -File '{file}' -Holder 'bad name;\"x'; Write-TimeLine 'test' 'axKit' (Get-Date) $true 3 -File '{file}'";
        Assert.Equal(0, Run("-Command", command).ExitCode);

        var lines = File.ReadAllLines(file);
        Assert.Equal(3, lines.Length);
        // tools/window-passes.ps1 still passes -InFlight; nothing reads it since the queue page left (2026-12-29).
        Assert.Contains("\"waited\":3,\"holder\":\"agent-one\",\"inFlight\":2,\"passed\":true}", lines[0], StringComparison.Ordinal);
        Assert.EndsWith("\"waited\":3,\"holder\":\"badnamex\",\"passed\":true}", lines[1], StringComparison.Ordinal);
        // Counterexample: a call that gives neither writes neither key, as every older caller's line.
        Assert.EndsWith("\"waited\":3,\"passed\":true}", lines[2], StringComparison.Ordinal);
    }

    [Fact]
    public void Test_ps1_and_run_scripts_ps1_write_no_inFlight_and_times_ps1_has_no_queue_page()
    {
        // The in-flight chain read only by the queue trial left on 2026-12-29: the two runs every builder starts no longer
        // count the locks, and the page has no -Queue. The window passes (tools/window-passes.ps1, the maintainer's) keep
        // theirs until he says.
        foreach (var path in new[] { Path.Combine(SourceTexts.RepositoryRoot(), "test.ps1"), Tool("run-scripts.ps1") })
        {
            var text = File.ReadAllText(path);
            Assert.DoesNotContain("Get-LocksInFlight", text, StringComparison.Ordinal);
            Assert.DoesNotContain("-InFlight", text, StringComparison.Ordinal);
        }

        using var folder = new TempFolder("times-page");
        var file = folder.File("times.jsonl", Line("test", "axKit", 7, 0, true) + "\n");
        var page = Times(file, "-Queue");
        Assert.NotEqual(0, page.ExitCode);
    }

    private static string Line(string kind, string what, int seconds, int waited, bool passed) =>
        $"{{\"kind\":\"{kind}\",\"what\":\"{what}\",\"started\":\"2026-12-21T10:00:00+01:00\",\"seconds\":{seconds},\"waited\":{waited},\"passed\":{(passed ? "true" : "false")}}}";
}
