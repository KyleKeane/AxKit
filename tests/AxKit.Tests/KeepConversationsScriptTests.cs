using System.Diagnostics;
using System.Globalization;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// The copy of Claude Code's records of axKit's conversations (<c>tools/keep-conversations.ps1</c>; the maintainer,
/// 2027-01-01: kept "so that claude does not erase them"), run by Windows PowerShell on a folder of Claude Code's and a
/// copy of the test's own: what is new or longer is copied, nothing that was kept is lost, no other project is taken,
/// and the one line it prints names no record, no folder and no word of one.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "procedure")]
public sealed class KeepConversationsScriptTests : IDisposable
{
    private const string Project = "C--work-axkit-development-axkit";

    private readonly TempFolder _claude = new("keep-conversations-from");
    private readonly TempFolder _copy = new("keep-conversations-to");

    public void Dispose()
    {
        _claude.Dispose();
        _copy.Dispose();
    }

    private (int ExitCode, string Output) Run(params string[] arguments) => RunTo(_copy.Path, arguments);

    private (int ExitCode, string Output) RunTo(string copy, params string[] arguments)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(SourceTexts.RepositoryRoot(), "tools", "keep-conversations.ps1"), "-From", _claude.Path, "-To", copy }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "keep-conversations.ps1 did not end");

        // One line, whatever happened, without a path, a project's folder or a word of a record.
        var line = Assert.Single((result.Output ?? string.Empty).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        Assert.StartsWith("conversations: ", line, StringComparison.Ordinal);
        Assert.Equal(result.ExitCode == 0, line.EndsWith(": ok", StringComparison.Ordinal));
        Assert.DoesNotContain(_claude.Path, line, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("C--", line, StringComparison.Ordinal);
        Assert.DoesNotContain("secret", line, StringComparison.OrdinalIgnoreCase);
        return (result.ExitCode, line);
    }

    private string Record(string name, string text) => _claude.File(Path.Combine("projects", name), text);

    private string Kept(string name) => File.ReadAllText(Path.Combine(_copy.Path, name));

    private string[] KeptNames() => [.. Directory.GetFiles(_copy.Path, "*", SearchOption.AllDirectories)
        .Select(file => Path.GetRelativePath(_copy.Path, file))
        .Where(name => name is not ("copy.lock" or "last-copy.txt"))
        .Order(StringComparer.Ordinal)];

    [Fact]
    public void AxKits_records_and_their_agents_are_copied_and_no_other_folder_is()
    {
        Record(Project + @"\one.jsonl", "a secret\n");
        Record(Project + @"\one\subagents\agent-1.jsonl", "an agent's secret\n");
        Record(@"C--work-axclaude\two.jsonl", "older\n");
        Record(@"C--work-axit-chat\three.jsonl", "older still\n");
        _claude.File("history.jsonl", "typed\n");

        Record(@"C--work-taxit\other.jsonl", "another project\n");
        Record(@"C--work-garden\other.jsonl", "another project\n");
        Record(@"C--Users-Someone-AppData-Local-Temp-axkit-automate-1-plain\run.jsonl", "a window run\n");
        Record(@"C--axkit-probe-work\probe.jsonl", "a probe\n");

        var result = Run();
        Assert.Equal(0, result.ExitCode);
        Assert.Contains("5 records kept, 5 new, 0 longer", result.Output, StringComparison.Ordinal);
        Assert.Equal(
            new[] { @"C--work-axclaude\two.jsonl", @"C--work-axit-chat\three.jsonl", Project + @"\one.jsonl", Project + @"\one\subagents\agent-1.jsonl", "history.jsonl" }.Order(StringComparer.Ordinal),
            KeptNames());
        Assert.Equal("an agent's secret\n", Kept(Project + @"\one\subagents\agent-1.jsonl"));
    }

    [Fact]
    public void A_record_that_grew_is_added_to_and_one_that_Claude_Code_deleted_stays_kept()
    {
        var grows = Record(Project + @"\grows.jsonl", "first\n");
        var goes = Record(Project + @"\goes.jsonl", "kept for good\n");
        Assert.Equal(0, Run().ExitCode);

        File.AppendAllText(grows, "second\n");
        File.Delete(goes);
        var result = Run();
        Assert.Equal(0, result.ExitCode);
        Assert.Contains("2 records kept, 0 new, 1 longer", result.Output, StringComparison.Ordinal);
        Assert.Equal("first\nsecond\n", Kept(Project + @"\grows.jsonl"));
        Assert.Equal("kept for good\n", Kept(Project + @"\goes.jsonl"));

        Assert.Contains("2 records kept, 0 new, 0 longer", Run().Output, StringComparison.Ordinal);
    }

    [Fact]
    public void A_record_that_became_shorter_or_was_written_anew_is_kept_beside_the_older_one()
    {
        var record = Record(Project + @"\one.jsonl", "first\nsecond\n");
        Assert.Equal(0, Run().ExitCode);

        File.WriteAllText(record, "first\n");
        Assert.Contains("1 changed and kept beside the older", Run().Output, StringComparison.Ordinal);
        Assert.Equal("first\nsecond\n", Kept(Project + @"\one.jsonl"));
        Assert.Equal("first\n", Kept(Project + @"\one.kept-2.jsonl"));

        // The next run compares with the newest: nothing to do, then its growth added to it alone.
        Assert.Contains("2 records kept, 0 new, 0 longer", Run().Output, StringComparison.Ordinal);
        File.AppendAllText(record, "third\n");
        Assert.Contains("0 new, 1 longer", Run().Output, StringComparison.Ordinal);
        Assert.Equal("first\nthird\n", Kept(Project + @"\one.kept-2.jsonl"));

        // Longer, but its kept part is not what it was.
        File.WriteAllText(record, "other words, and more of them\n");
        Assert.Equal(0, Run().ExitCode);
        Assert.Equal("first\nsecond\n", Kept(Project + @"\one.jsonl"));
        Assert.Equal("first\nthird\n", Kept(Project + @"\one.kept-2.jsonl"));
        Assert.Equal("other words, and more of them\n", Kept(Project + @"\one.kept-3.jsonl"));
    }

    [Fact]
    public void A_record_being_written_is_copied_as_far_as_it_is_and_one_that_cannot_be_read_stops_no_other()
    {
        var written = Record(Project + @"\a-written.jsonl", "first\n");
        var shut = Record(Project + @"\b-shut.jsonl", "shut\n");
        Record(Project + @"\c-free.jsonl", "free\n");
        using (var writer = new FileStream(written, FileMode.Append, FileAccess.Write, FileShare.Read))
        using (new FileStream(shut, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            var result = Run();
            Assert.Equal(1, result.ExitCode);
            Assert.Contains("1 could not be read or written: run tools\\keep-conversations.ps1 again", result.Output, StringComparison.Ordinal);
            Assert.False(File.Exists(Path.Combine(_copy.Path, "last-copy.txt")));
            Assert.Equal("first\n", Kept(Project + @"\a-written.jsonl"));
            Assert.Equal("free\n", Kept(Project + @"\c-free.jsonl"));
            writer.Write("second\n"u8);
        }

        Assert.Equal(0, Run().ExitCode);
        Assert.Equal("first\nsecond\n", Kept(Project + @"\a-written.jsonl"));
        Assert.Equal("shut\n", Kept(Project + @"\b-shut.jsonl"));
    }

    [Fact]
    public void A_copy_stopped_midway_is_finished_by_the_next_run()
    {
        Record(Project + @"\one.jsonl", "first\nsecond\n");
        _copy.File(Project + @"\one.jsonl", "first\nsec");

        Assert.Contains("1 record kept, 0 new, 1 longer", Run().Output, StringComparison.Ordinal);
        Assert.Equal("first\nsecond\n", Kept(Project + @"\one.jsonl"));
    }

    [Fact]
    public void A_path_longer_than_Windows_short_limit_is_copied()
    {
        var name = Path.Combine(Project + "--claude-worktrees-" + new string('a', 90), new string('b', 90), new string('c', 90) + ".jsonl");
        Record(name, "far down\n");

        Assert.Equal(0, Run().ExitCode);
        Assert.Equal("far down\n", Kept(name));
    }

    [Fact]
    public void Check_copies_nothing_and_says_whether_the_copy_is_behind_and_when_it_was_made()
    {
        Assert.Contains("Claude Code has no record of axKit here", Run("-Check").Output, StringComparison.Ordinal);

        var record = Record(Project + @"\one.jsonl", "first\n");
        var behind = Run("-Check");
        Assert.Equal(1, behind.ExitCode);
        Assert.Contains("1 record is new or changed since the copy, no finished copy is recorded: run tools\\keep-conversations.ps1", behind.Output, StringComparison.Ordinal);
        Assert.Empty(Directory.GetFileSystemEntries(_copy.Path));

        Assert.Equal(0, Run().ExitCode);
        var made = Kept("last-copy.txt");
        Assert.True(DateTime.TryParseExact(made, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out _), made);
        Assert.Contains("every record is kept, last copied " + made + ": ok", Run("-Check").Output, StringComparison.Ordinal);

        File.AppendAllText(record, "second\n");
        Assert.Equal(1, Run("-Check").ExitCode);
        Assert.Equal("first\n", Kept(Project + @"\one.jsonl"));
    }

    [Fact]
    public void One_copy_is_made_at_a_time_and_the_second_waits_for_the_first()
    {
        Record(Project + @"\one.jsonl", "first\n");
        using (new FileStream(Path.Combine(_copy.Path, "copy.lock"), FileMode.Create, FileAccess.ReadWrite, FileShare.None))
        {
            var second = Run("-WaitSeconds", "1");
            Assert.Equal(1, second.ExitCode);
            Assert.Contains("another copy is still being made", second.Output, StringComparison.Ordinal);
            Assert.Empty(KeptNames());

            var check = Run("-Check");
            Assert.Equal(0, check.ExitCode);
            Assert.Contains("a copy is being made now", check.Output, StringComparison.Ordinal);
        }

        Assert.Equal(0, Run().ExitCode);
    }

    [Fact]
    public void The_copy_never_goes_into_a_repository_or_onto_the_network()
    {
        Record(Project + @"\one.jsonl", "first\n");
        Directory.CreateDirectory(Path.Combine(_copy.Path, ".git"));
        var inside = Path.Combine(_copy.Path, "records");

        var result = RunTo(inside);
        Assert.Equal(1, result.ExitCode);
        Assert.Contains("inside a git repository", result.Output, StringComparison.Ordinal);
        Assert.False(Directory.Exists(inside));

        Assert.Contains("on the network", RunTo(@"\\no-such-computer\records").Output, StringComparison.Ordinal);
    }

    /// <summary>The session's start prints the line of -Check and asks when the copy is behind.</summary>
    [Fact]
    public void The_sessions_start_prints_the_line_of_the_check()
    {
        var session = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "tools", "session-start.ps1"));
        Assert.Contains("@{ Run = { Invoke-Check 'keep-conversations.ps1' @('-Check') }; Starts = '^conversations: '; Last = $false; Lists = $false; Named = 'tools\\keep-conversations.ps1 -Check'; Asks = $true }", session, StringComparison.Ordinal);
    }
}
