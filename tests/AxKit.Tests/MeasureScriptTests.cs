using System.Diagnostics;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// <c>tools/measure.ps1</c>, run by Windows PowerShell on copies of <c>docs/axKit/measurements.json</c> in temporary
/// folders, never the real file: a file that does not hold its form, or holds no measurement, is refused with the line
/// to correct, the newest measurement is printed against the one before with a line for each number that changed, and
/// an appended measurement leaves what stood above it byte for byte as it was. That the real file holds is
/// tools\pages.ps1's quick check (measure.ps1 -Check), at every push and first in GitHub's build.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "shared-tool")]
public sealed class MeasureScriptTests
{
    private static ProcessResult Measure(string file, params string[] arguments)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(SourceTexts.RepositoryRoot(), "tools", "measure.ps1"), "-File", file }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "measure.ps1 did not end");
        return result;
    }

    private static string RealFile() => Path.Combine(SourceTexts.RepositoryRoot(), "docs", "axKit", "measurements.json");

    private const string About = "Made-up about, long enough to say what a field means in a file of measurements kept for a test and nothing else, one hundred characters at least.";

    private static string One(int id, string at, int scripts, string commit = "abc1234") =>
        $$$"""{"id":{{{id}}},"at":"{{{at}}}","commit":"{{{commit}}}","srcChanged":false,"processorLoadPercent":10,"shape":{"projects":[{"name":"AxCalc","files":3,"lines":100}],"types":[{"id":"editor","files":2}],"apps":[{"app":"axCalc","type":"editor","windowLines":100}]},"newApp":[{"type":"editor","askedByType":[],"smallestApp":"axCalc"}],"starts":null,"counts":{"scripts":{{{scripts}}},"goals":5,"checks":6,"commandsInInventory":7,"commandsReached":3,"commandsReachedInAGoal":2,"plantedFaults":{"total":4} } }""";

    private static string File_(string format, params string[] measurements) =>
        "{\n  \"format\": \"" + format + "\",\n  \"about\": \"" + About + "\",\n  \"measurements\": [\n    " + string.Join(",\n    ", measurements) + "\n  ]\n}\n";

    [Fact]
    public void A_file_that_does_not_hold_is_refused_with_a_line_for_each_fault()
    {
        using var folder = new TempFolder("measure-check");
        var wrongFormat = folder.File("a.json", File_("axkit-measurements 0", One(1, "2026-12-22T10:00:00Z", 1)));
        var result = Measure(wrongFormat, "-Check");
        Assert.Equal(1, result.ExitCode);
        Assert.Contains("The format is 'axkit-measurements 0'", result.Output, StringComparison.Ordinal);

        var gap = folder.File("b.json", File_("axkit-measurements 1", One(1, "2026-12-22T10:00:00Z", 1), One(3, "2026-12-22T11:00:00Z", 1)));
        Assert.Contains("Measurement 2 has the id 3", Measure(gap, "-Check").Output, StringComparison.Ordinal);

        var back = folder.File("c.json", File_("axkit-measurements 1", One(1, "2026-12-22T10:00:00Z", 1), One(2, "2026-12-21T11:00:00Z", 1)));
        Assert.Contains("Measurement 2 is dated before the one above it", Measure(back, "-Check").Output, StringComparison.Ordinal);

        var noCommit = folder.File("d.json", File_("axkit-measurements 1", One(1, "2026-12-22T10:00:00Z", 1, commit: "")));
        Assert.Contains("Measurement 1 names no commit", Measure(noCommit, "-Check").Output, StringComparison.Ordinal);

        // The first measurement is phase 3's baseline (docs/axKit/framework.md FW-7.6): a list with none is refused by
        // -Check, while -Write still takes the first into it.
        var empty = folder.File("e.json", "{\n  \"format\": \"axkit-measurements 1\",\n  \"about\": \"" + About + "\",\n  \"measurements\": [\n  ]\n}\n");
        var none = Measure(empty, "-Check");
        Assert.Equal(1, none.ExitCode);
        Assert.Contains("The list holds no measurement", none.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Without_a_switch_the_newest_is_printed_against_the_one_before_with_a_line_for_each_change()
    {
        using var folder = new TempFolder("measure-compare");
        var file = folder.File("a.json", File_("axkit-measurements 1", One(1, "2026-12-22T10:00:00Z", 10), One(2, "2026-12-22T11:00:00Z", 12, commit: "def5678")));
        var result = Measure(file);
        Assert.Equal(0, result.ExitCode);
        var lines = result.Output!.ReplaceLineEndings("\n").Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Contains("  counts.scripts: 10 -> 12", lines);
        Assert.Contains("commit def5678", result.Output, StringComparison.Ordinal);
        Assert.DoesNotContain(lines, line => line.StartsWith("  counts.goals", StringComparison.Ordinal));
    }

    [Fact]
    public void An_appended_measurement_leaves_what_stood_above_it_as_it_was()
    {
        using var folder = new TempFolder("measure-write");
        var before = File.ReadAllText(RealFile());
        var file = folder.File("a.json", before);
        var result = Measure(file, "-Write");
        Assert.Equal(0, result.ExitCode);

        var after = File.ReadAllText(file);
        var closing = before.LastIndexOf("\n  ]", StringComparison.Ordinal);
        var kept = before[..closing].TrimEnd();
        Assert.StartsWith(kept, after, StringComparison.Ordinal);
        Assert.EndsWith("\n  ]\n}\n", after.ReplaceLineEndings("\n"), StringComparison.Ordinal);
        Assert.Equal(0, Measure(file, "-Check").ExitCode);
        Assert.Contains("\"starts\":null", after, StringComparison.Ordinal);
    }
}
