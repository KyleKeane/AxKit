using System.Diagnostics;
using System.Text;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// <c>tools/flaky.ps1</c>, run by Windows PowerShell on a stand-in folder of recorded answers (<c>-From</c>: gh is never
/// started) and a table of the test's own: the Wilson interval's worked example (2 failures of 50), the reading of a
/// stand-in log of a run that passed at its second attempt, the local record of a failure a later run passed on the same
/// state, a flaky test off the table named as such, and what <c>-Check</c> refuses.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "procedure")]
public sealed class FlakyScriptTests
{
    private const string Progress = "AxDevMcp.Tests.ProgressTests.A_call_with_a_progress_token";

    private static ProcessResult Flaky(params string[] arguments)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(SourceTexts.RepositoryRoot(), "tools", "flaky.ps1") }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "flaky.ps1 did not end");
        return result;
    }

    private static string Table(string cause = "timing", string evidence = "the build of 1234abcd", string item = "an item", string causes = "timing,shared-state,ordering,load,script-changed-under-test")
    {
        var list = string.Join(",", causes.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(c => $"{{\"id\":\"{c}\",\"words\":\"w\",\"mend\":\"m\"}}"));
        return "{\"about\":\"a\",\"causes\":[" + list + "],\"tests\":[{\"test\":\"" + Progress + "\",\"cause\":\"" + cause + "\",\"evidence\":\"" + evidence + "\",\"mend\":\"m\",\"item\":\"" + item + "\"}]}";
    }

    private static string TableFile(TempFolder folder, string text) => folder.File("flaky.json", text);

    private static string LogLine(string test) => "build\tRun tests\t2026-12-20T10:00:00Z [xUnit.net 00:00:03.45]     " + test + " [FAIL]\n";

    /// <summary>Fifty runs of the build on GitHub, ids 1 to 50; the runs 7 and 31 passed at their second attempt, 40 failed at its second.</summary>
    private static TempFolder FiftyRuns()
    {
        var folder = new TempFolder("flaky-from");
        var runs = new StringBuilder("[");
        for (var id = 1; id <= 50; id++)
        {
            var attempt = id is 7 or 31 or 40 ? 2 : 1;
            var conclusion = id == 40 ? "failure" : "success";
            runs.Append(id > 1 ? "," : "").Append($"{{\"databaseId\":{id},\"attempt\":{attempt},\"conclusion\":\"{conclusion}\",\"createdAt\":\"2026-12-20T10:00:00Z\"}}");
        }

        folder.File("gh-runs.json", runs.Append(']').ToString());
        folder.File("logs/7.txt", LogLine("AxKit.Tests.FooTests.Bar") + LogLine(Progress) + "Failed AxKit.Tests.FooTests.Noise [1 ms]\n");
        folder.File("logs/31.txt", LogLine("AxKit.Tests.FooTests.Bar"));
        folder.File("logs/40.txt", LogLine("AxKit.Tests.FooTests.NotCounted"));
        return folder;
    }

    [Fact]
    public void Two_failures_in_fifty_runs_are_the_rate_004_with_the_interval_0011_to_0135_the_most_flaky_first_and_a_test_off_the_table_is_named()
    {
        using var from = FiftyRuns();
        using var table = new TempFolder("flaky-table");

        var result = Flaky("-From", from.Path, "-Table", TableFile(table, Table()));

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("- AxKit.Tests.FooTests.Bar: 2 flaky failures in 50 runs; rate 0.04; 95 percent interval 0.011 to 0.135; cause not yet named", result.Output, StringComparison.Ordinal);
        Assert.Contains($"- {Progress}: 1 flaky failures in 50 runs; rate 0.02; 95 percent interval 0.004 to 0.105; cause timing", result.Output, StringComparison.Ordinal);
        var printed = result.Output ?? string.Empty;
        Assert.True(printed.IndexOf("FooTests.Bar:", StringComparison.Ordinal) < printed.IndexOf("ProgressTests.A_call", StringComparison.Ordinal), "the most flaky is first");
        Assert.DoesNotContain("NotCounted", result.Output, StringComparison.Ordinal);
        Assert.DoesNotContain("Noise", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void A_theorys_failed_name_with_its_parameters_is_the_test_and_a_run_with_no_name_read_is_counted_unread()
    {
        using var from = new TempFolder("flaky-theory");
        using var table = new TempFolder("flaky-table");
        from.File("gh-runs.json",
            "[{\"databaseId\":11,\"attempt\":2,\"conclusion\":\"success\",\"createdAt\":\"2026-12-20T10:00:00Z\"},"
            + "{\"databaseId\":12,\"attempt\":2,\"conclusion\":\"success\",\"createdAt\":\"2026-12-20T10:00:00Z\"},"
            + "{\"databaseId\":13,\"attempt\":1,\"conclusion\":\"success\",\"createdAt\":\"2026-12-20T10:00:00Z\"}]");
        // Both parameter sets of the theory failed in run 11: one flaky failure of the test, the parameters cut.
        from.File("logs/11.txt", LogLine("AxKit.Tests.FooTests.Spins(charged: False)") + LogLine("AxKit.Tests.FooTests.Spins(charged: True)"));
        // Run 12 passed at its second attempt and its log names no test.
        from.File("logs/12.txt", "build\tRun tests\t2026-12-20T10:00:00Z The process exited with code 1\n");

        var result = Flaky("-From", from.Path, "-Table", TableFile(table, Table()));

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("- AxKit.Tests.FooTests.Spins: 1 flaky failures in 3 runs;", result.Output, StringComparison.Ordinal);
        Assert.DoesNotContain("charged", result.Output, StringComparison.Ordinal);
        Assert.Contains("\nunread: run 12\n", result.Output?.Replace("\r\n", "\n"), StringComparison.Ordinal);
        Assert.DoesNotContain("unread: run 11", result.Output, StringComparison.Ordinal);
        Assert.Contains("2 passed at a later attempt, 1 of them with a test name read", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void A_window_that_holds_none_of_the_runs_counts_none_and_a_table_test_shows_with_no_runs()
    {
        using var from = FiftyRuns();
        using var table = new TempFolder("flaky-table");

        var result = Flaky("-From", from.Path, "-Since", "2026-12-25", "-Table", TableFile(table, Table()));

        Assert.Equal(0, result.ExitCode);
        Assert.DoesNotContain("FooTests.Bar", result.Output, StringComparison.Ordinal);
        Assert.Contains($"- {Progress}: 0 flaky failures in 0 runs; no rate; cause timing", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void A_local_failure_is_flaky_only_when_the_same_state_later_passed_and_the_runs_of_its_class_are_the_count()
    {
        using var from = new TempFolder("flaky-local");
        using var table = new TempFolder("flaky-table");
        from.File("test-failures.jsonl",
            "{\"time\":\"2026-12-20T10:00:00+00:00\",\"worktree\":\"w\",\"project\":\"AxKit\",\"classes\":[\"WidgetTests\"],\"failed\":[\"AxKit.Tests.WidgetTests.Spins\"],\"state\":\"s1\",\"head\":\"h\"}\n" +
            "{\"time\":\"2026-12-20T10:30:00+00:00\",\"worktree\":\"w\",\"project\":\"AxKit\",\"classes\":[\"WidgetTests\"],\"failed\":[\"AxKit.Tests.WidgetTests.Different\"],\"state\":\"s3\",\"head\":\"h\"}\n" +
            "{\"time\":\"2026-12-20T13:00:00+00:00\",\"worktree\":\"w\",\"project\":\"AxKit\",\"classes\":[\"WidgetTests\"],\"failed\":[\"AxKit.Tests.WidgetTests.Late\"],\"state\":\"s1\",\"head\":\"h\"}\n");
        from.File("passed-runs/w.json", "{\"worktree\":\"w\",\"runs\":[{\"state\":\"s1\",\"head\":\"h\",\"project\":\"AxKit\",\"classes\":[\"WidgetTests\"],\"all\":false,\"at\":\"2026-12-20T11:00:00+00:00\"}]}");

        var result = Flaky("-From", from.Path, "-Table", TableFile(table, Table()));

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("- AxKit.Tests.WidgetTests.Spins: 1 flaky failures in 4 runs; rate 0.25;", result.Output, StringComparison.Ordinal);
        Assert.DoesNotContain("Different", result.Output, StringComparison.Ordinal);
        Assert.DoesNotContain("Late", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Check_passes_a_table_in_form_and_the_one_of_the_repository()
    {
        using var table = new TempFolder("flaky-table");

        var made = Flaky("-Check", "-Table", TableFile(table, Table()));
        Assert.Equal(0, made.ExitCode);
        Assert.Contains("flaky: 5 causes, 1 tests: ok", made.Output, StringComparison.Ordinal);

        var real = Flaky("-Check");
        Assert.Equal(0, real.ExitCode);
        Assert.Contains("causes, ", real.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Check_refuses_a_cause_off_the_list_a_test_without_evidence_a_test_without_an_item_and_a_cause_missing_from_the_list()
    {
        using var table = new TempFolder("flaky-table");

        var cause = Flaky("-Check", "-Table", TableFile(table, Table(cause: "bad-luck")));
        Assert.Equal(1, cause.ExitCode);
        Assert.Contains("the cause 'bad-luck', which is off the list", cause.Output, StringComparison.Ordinal);

        var evidence = Flaky("-Check", "-Table", TableFile(table, Table(evidence: "")));
        Assert.Equal(1, evidence.ExitCode);
        Assert.Contains("has no evidence", evidence.Output, StringComparison.Ordinal);

        var item = Flaky("-Check", "-Table", TableFile(table, Table(item: "")));
        Assert.Equal(1, item.ExitCode);
        Assert.Contains("has no item", item.Output, StringComparison.Ordinal);

        var mended = Flaky("-Check", "-Table", TableFile(table, Table(item: "mended 909d9913")));
        Assert.Equal(0, mended.ExitCode);

        var missing = Flaky("-Check", "-Table", TableFile(table, Table(causes: "timing,shared-state")));
        Assert.Equal(1, missing.ExitCode);
        Assert.Contains("the cause 'ordering' of the closed list is missing", missing.Output, StringComparison.Ordinal);

        var extra = Flaky("-Check", "-Table", TableFile(table, Table(causes: "timing,shared-state,ordering,load,script-changed-under-test,luck")));
        Assert.Equal(1, extra.ExitCode);
        Assert.Contains("the cause 'luck' is off the closed list", extra.Output, StringComparison.Ordinal);
    }
}
