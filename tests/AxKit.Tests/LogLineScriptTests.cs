using System.Diagnostics;
using System.Globalization;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// The coordinator's log line stamped with the clock (<c>tools/log-line.ps1</c>; the inventory of the errors of
/// 2026-12-23: times written ahead of the clock, the log's entry written by a one-off command four times), run by
/// Windows PowerShell on a page of the test's own: a line goes at the end of the newest section with the time of the
/// clock (and the date when that section is of another day), a new section goes at the head before the first section,
/// the words come from a file for a long text, and the page keeps its byte order mark and line ends.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "shared-tool")]
public sealed class LogLineScriptTests
{
    private static ProcessResult Run(params string[] arguments)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(SourceTexts.RepositoryRoot(), "tools", "log-line.ps1") }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "log-line.ps1 did not end");
        return result;
    }

    /// <summary>A time of the line as written, "hh:mm (clock)", read back as minutes of the day.</summary>
    private static bool NearNow(string clock)
    {
        var at = DateTime.ParseExact(clock, "HH:mm", CultureInfo.InvariantCulture).TimeOfDay;
        var now = DateTime.Now.TimeOfDay;
        return Math.Abs((now - at).TotalMinutes) <= 2 || Math.Abs((now - at).TotalMinutes) >= 24 * 60 - 2;
    }

    [Fact]
    public void A_line_goes_at_the_end_of_the_newest_section_and_a_section_at_the_head_with_the_clocks_time()
    {
        using var temp = new TempFolder("log-line-script");
        var today = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var page = temp.File("HANDOFF.md", "# Handoff\r\n\r\nThe page's own lines.\r\n\r\n## " + today + ", after 01:00 (clock): TODAY\r\n- 01:00 (clock): first.\r\n\r\n## 2026-01-01, after 09:00 (clock): OLDER\r\n- 09:00 (clock): old.\r\n");

        Assert.Equal(0, Run("-File", page, "-Words", "second.").ExitCode);
        var lines = File.ReadAllText(page).Split("\r\n");
        Assert.Equal("- 01:00 (clock): first.", lines[5]);
        Assert.Matches(@"^- \d\d:\d\d \(clock\): second\.$", lines[6]);
        Assert.True(NearNow(lines[6][2..7]), lines[6]);
        Assert.Equal(string.Empty, lines[7]);
        Assert.Equal("## 2026-01-01, after 09:00 (clock): OLDER", lines[8]);

        var words = temp.File("words.txt", "a long text\non two lines\n");
        Assert.Equal(0, Run("-File", page, "-Section", "A NEW PART", "-WordsFile", words).ExitCode);
        lines = File.ReadAllText(page).Split("\r\n");
        Assert.Equal("The page's own lines.", lines[2]);
        Assert.Matches(@"^## " + today + @", after \d\d:\d\d \(clock\): A NEW PART$", lines[4]);
        Assert.Matches(@"^- \d\d:\d\d \(clock\): a long text on two lines$", lines[5]);
        Assert.Equal(string.Empty, lines[6]);
        Assert.StartsWith("## " + today + ", after 01:00 (clock): TODAY", lines[7], StringComparison.Ordinal);
        Assert.DoesNotContain('\n', File.ReadAllText(page).Replace("\r\n", string.Empty, StringComparison.Ordinal));
    }

    [Fact]
    public void A_line_in_a_section_of_another_day_says_its_date_and_missing_words_or_page_write_nothing()
    {
        using var temp = new TempFolder("log-line-script");
        var page = temp.File("HANDOFF.md", "# Handoff\n\n## 2026-01-01, after 09:00 (clock): OLDER\n- 09:00 (clock): old.\n");
        var bytes = File.ReadAllBytes(page);

        Assert.Equal(2, Run("-File", page).ExitCode);
        Assert.Equal(2, Run("-File", Path.Combine(temp.Path, "none.md"), "-Words", "x").ExitCode);
        Assert.Equal(bytes, File.ReadAllBytes(page));

        Assert.Equal(0, Run("-File", page, "-Words", "late.").ExitCode);
        var lines = File.ReadAllText(page).Split('\n');
        var today = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        Assert.Matches(@"^- " + today + @" \d\d:\d\d \(clock\): late\.$", lines[4]);
    }
}
