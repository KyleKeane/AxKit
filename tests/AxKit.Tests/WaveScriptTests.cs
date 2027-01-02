using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// The wave of builders (<c>tools/wave.ps1</c>), run by Windows PowerShell in a repository of the test's own, with
/// worktrees, unit files, hand-back records, a record of brings, a list "builds" and test slots of its own: -Status
/// says each unit's state, the last of briefed, running, handed back, brought, committed and pushed that holds, a
/// briefed unit ready or held back by the file it shares, and keeps one entry a unit in the list with the unit file's
/// fields, written only when a value changed; a wave's start is refused, one line a
/// check, for a brief without its lines, a file in two units at once, no free test slot, a commit not pushed and a
/// checkout not clean.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "procedure")]
public sealed class WaveScriptTests
{
    /// <summary>The scripts the wave tool runs and dot-sources, copied from the repository.</summary>
    private static readonly string[] Scripts =
    [
        "wave.ps1", "brief.ps1", "siblings.ps1", "ordinal.ps1", "tracking-lines.ps1", "bring-record.ps1",
        "hand-back-record.ps1", "items.ps1", "test-slot.ps1",
    ];

    /// <summary>The list "builds" as a stand-in: the shape of the list.json the wave tool's unit hands over.</summary>
    private const string ListConfig = """
        {
          "format": "axkit-list 2",
          "details": { "Notes": "A stand-in of the builds." },
          "item fields": [
            { "title": "Unit", "type": "text", "value": "" },
            { "title": "State", "type": "choice", "value": "briefed", "options": [ "briefed", "running", "handed back", "brought", "committed", "pushed" ] },
            { "title": "Since", "type": "datetime", "value": "" },
            { "title": "Worktree", "type": "text", "value": "" },
            { "title": "Commit", "type": "text", "value": "" },
            { "title": "Item", "type": "text", "value": "" },
            { "title": "Model", "type": "text", "value": "" },
            { "title": "Type", "type": "text", "value": "" },
            { "title": "Class", "type": "choice", "value": "ordinary", "options": [ "ordinary", "trust" ] },
            { "title": "Files", "type": "longtext", "value": "" },
            { "title": "Tests", "type": "text", "value": "" },
            { "title": "Scripts", "type": "text", "value": "" },
            { "title": "Done when", "type": "longtext", "value": "" },
            { "title": "Base", "type": "text", "value": "" },
            { "title": "Done", "type": "check", "value": false }
          ],
          "actions": []
        }
        """;

    private static ProcessResult Git(string repository, params string[] arguments)
    {
        var start = new ProcessStartInfo("git");
        foreach (var argument in new[] { "-C", repository }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, $"git {string.Join(' ', arguments)} did not end");
        return result;
    }

    private static void Write(string folder, string name, string text)
    {
        var path = Path.Combine(folder, name.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    private static void Commit(string repository, string message)
    {
        Assert.Equal(0, Git(repository, "add", "-A").ExitCode);
        Assert.Equal(0, Git(repository, "commit", "-q", "-m", message).ExitCode);
    }

    private static string Head(string repository) => Git(repository, "rev-parse", "HEAD").Printed.Trim();

    /// <summary>A repository on main whose first commit holds the scripts and src.txt, with origin/main at it; its base.</summary>
    private static (string Repository, string Base) Make(TempFolder folder)
    {
        var repository = Path.Combine(folder.Path, "repository");
        Directory.CreateDirectory(repository);
        Assert.Equal(0, Git(repository, "init", "-q", "-b", "main").ExitCode);
        Git(repository, "config", "user.name", "test");
        Git(repository, "config", "user.email", "test");
        Git(repository, "config", "core.autocrlf", "false");
        var tools = Path.Combine(SourceTexts.RepositoryRoot(), "tools");
        foreach (var script in Scripts)
        {
            Write(repository, "tools/" + script, File.ReadAllText(Path.Combine(tools, script)));
        }

        Write(repository, "src.txt", "one\n");
        Commit(repository, "The first commit");
        Assert.Equal(0, Git(repository, "update-ref", "refs/remotes/origin/main", "HEAD").ExitCode);
        return (repository, Head(repository));
    }

    /// <summary>A worktree of the repository beside it, on a branch of its own, at the repository's commit in hand.</summary>
    private static string Worktree(TempFolder folder, string repository, string name)
    {
        var path = Path.Combine(folder.Path, name);
        Assert.Equal(0, Git(repository, "worktree", "add", "-q", "-b", name, path).ExitCode);
        return path;
    }

    private static string Units(TempFolder folder) => Path.Combine(folder.Path, "units");

    private static string Records(TempFolder folder) => Path.Combine(folder.Path, "records");

    private static string Builds(TempFolder folder) => Path.Combine(folder.Path, "lists", "builds");

    /// <summary>A unit file as tools/brief.ps1 writes it.</summary>
    private static void Unit(TempFolder folder, string name, string commit, params string[] files) =>
        folder.File(Path.Combine("units", name + ".json"), JsonSerializer.Serialize(new
        {
            unit = name,
            item = "An item of the test",
            model = "opus",
            type = "general-purpose",
            @class = "ordinary",
            files,
            tests = new[] { "SomeTests" },
            scripts = Array.Empty<string>(),
            doneWhen = $"the {name} part is built (with its test); and more after it",
            @base = commit,
        }));

    /// <summary>
    /// A unit file of a brief with the type builder, as tools/brief.ps1 wrote it before 2026-12-29: with the fields hours
    /// and strand, which the list no longer takes.
    /// </summary>
    private static void OldBuilderUnit(TempFolder folder, string name, string commit, double hours, string strand, params string[] files) =>
        folder.File(Path.Combine("units", name + ".json"), JsonSerializer.Serialize(new
        {
            unit = name,
            item = "An item of the test",
            model = "opus",
            type = "builder",
            @class = "ordinary",
            files,
            tests = new[] { "SomeTests" },
            scripts = Array.Empty<string>(),
            doneWhen = $"the {name} part is built",
            @base = commit,
            hours,
            strand,
        }));

    /// <summary>A hand-back record of the worktree that holds: written by the record's own functions, of its state now.</summary>
    private static void HandedBack(TempFolder folder, string repository, string worktree, string unit, string commit)
    {
        var tools = Path.Combine(repository, "tools");
        var command = $". '{Path.Combine(tools, "ordinal.ps1")}'; . '{Path.Combine(tools, "hand-back-record.ps1")}'; $w = '{worktree}'; "
            + $"Write-HandBackRecord (Get-HandBackPath $w '{Records(folder)}') ([ordered]@{{ unit = '{unit}'; worktree = (Split-Path -Leaf $w); base = '{commit[..8]}'; "
            + "head = (Get-WorktreeHead $w); state = (Get-WorktreeState $w); at = '2026-12-25T10:00:00+00:00'; verdict = 'ok'; checks = @(); report = '' })";
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-Command", command })
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "the hand-back record was not written");
        Assert.True(result.ExitCode == 0, result.Printed + result.Error);
    }

    /// <summary>A hand-back record of a worktree that went on since (its bring committed there): it names the unit's worktree and holds no more.</summary>
    private static void StaleRecord(TempFolder folder, string worktree, string unit, string commit) =>
        folder.File(Path.Combine("records", worktree + ".json"), JsonSerializer.Serialize(new
        {
            unit,
            worktree,
            @base = commit,
            head = commit,
            state = "of-another-state",
            at = "2026-12-25T11:00:00+00:00",
            verdict = "ok",
            checks = Array.Empty<object>(),
            report = string.Empty,
        }));

    /// <summary>The record of brings in the repository's git folder, one entry a worktree, each brought ten minutes ago.</summary>
    private static void Brought(string repository, string commit, params (string Worktree, string Head)[] brings)
    {
        var time = DateTimeOffset.Now.AddMinutes(-10).ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture);
        var entries = brings.Select(one => new { worktree = one.Worktree, stood = commit, head = one.Head, time, item = "x", settled = "here" });
        File.WriteAllText(Path.Combine(repository, ".git", "axkit-brought.json"), JsonSerializer.Serialize(new { about = "x", brought = entries }));
    }

    private static ProcessResult Wave(string repository, params string[] arguments)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(repository, "tools", "wave.ps1") }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "wave.ps1 did not end");
        return result;
    }

    private static ProcessResult Status(TempFolder folder, string repository) =>
        Wave(repository, "-Status", "-UnitsFolder", Units(folder), "-RecordFolder", Records(folder), "-Lists", Builds(folder));

    /// <summary>A wave's start with the briefs given, the folders of the test and the test slots named.</summary>
    private static ProcessResult Start(TempFolder folder, string repository, string[] slots, params string[] briefs) =>
        Wave(repository, briefs.Concat(new[]
        {
            "-Folder", Path.Combine(folder.Path, "briefs"), "-UnitsFolder", Units(folder), "-RecordFolder", Records(folder),
            "-SlotNames", string.Join(',', slots),
        }).ToArray());

    /// <summary>The list's entries by their Unit.</summary>
    private static Dictionary<string, (string File, JsonElement Entry)> Entries(TempFolder folder) =>
        Directory.GetFiles(Builds(folder), "*.json")
            .Where(file => Path.GetFileName(file) != "list.json")
            .Select(file => (File: file, Entry: JsonDocument.Parse(File.ReadAllText(file)).RootElement))
            .ToDictionary(one => one.Entry.GetProperty("Unit").GetString()!, one => one);

    private static string LastLine(ProcessResult result) => result.Printed.ReplaceLineEndings("\n").TrimEnd().Split('\n')[^1];

    private static string Brief(string unit, string files, bool doneWhen = true) =>
        $"# Brief: {unit}\n\nUnit: {unit}\nItem: an item\nModel: Opus\nClass: ordinary\nFiles: {files}\nTests: SomeTests\n"
        + (doneWhen ? "Done when: it is built\n" : string.Empty) + "Not in this round: none\n";

    [Fact]
    public void Status_says_each_units_state_from_the_records_and_keeps_its_entry_of_the_builds_list_current()
    {
        using var folder = new TempFolder("wave-script");
        var (repository, commit) = Make(folder);
        var running = Worktree(folder, repository, "wt-run");
        var handed = Worktree(folder, repository, "wt-hand");
        var brought = Worktree(folder, repository, "wt-brought");
        var committed = Worktree(folder, repository, "wt-com");
        Unit(folder, "u-briefed", commit, "tools/a.ps1 (new)");
        Unit(folder, "u-running", commit, "tools/b.ps1 (new)", "docs/axKit/planted-faults.json (one entry)");
        Unit(folder, "u-handed", commit, "tools/c.ps1");
        Unit(folder, "u-brought", commit, "tools/d.ps1");
        Unit(folder, "u-committed", commit, "tools/e.ps1");
        Unit(folder, "u-pushed", commit, "tools/f.ps1");
        Unit(folder, "u-proposal", commit, "none in the repository", "proposals only");
        // Briefed and held back: its file is the handed-back unit's, and changed in that unit's worktree.
        Unit(folder, "u-held", commit, "tools/c.ps1");
        OldBuilderUnit(folder, "u-builder", commit, 2.5, "spine", "tools/g.ps1");

        // Running: work not committed, no hand-back. Handed back: a record that holds.
        Write(running, "tools/b.ps1", "exit 0\n");
        Write(handed, "tools/c.ps1", "exit 0\n");
        HandedBack(folder, repository, handed, "u-handed", commit);
        // Brought, and brought then committed on main: the bring commits in the worktree; its record then holds no more.
        Write(brought, "tools/d.ps1", "exit 0\n");
        Commit(brought, "a builder's work as it stood");
        Write(committed, "tools/e.ps1", "exit 0\n");
        Commit(committed, "a builder's work as it stood");
        StaleRecord(folder, "wt-brought", "u-brought", commit);
        StaleRecord(folder, "wt-com", "u-committed", commit);
        Brought(repository, commit, ("wt-brought", Head(brought)), ("wt-com", Head(committed)));
        // Pushed: a commit whose message names the unit, on origin/main; then the brought work's commit, not pushed.
        Write(repository, "tools/f.ps1", "exit 0\n");
        Commit(repository, "axKit: the f part\n\nUnit u-pushed of the wave.");
        var pushedCommit = Head(repository);
        Assert.Equal(0, Git(repository, "update-ref", "refs/remotes/origin/main", pushedCommit).ExitCode);
        Write(repository, "tools/e.ps1", "exit 0\n");
        Commit(repository, "axKit: the e part");
        var laterCommit = Head(repository);
        folder.File(Path.Combine("lists", "builds", "list.json"), ListConfig);

        var first = Status(folder, repository);

        Assert.True(first.ExitCode == 0, first.Printed + first.Error);
        var lines = first.Printed.ReplaceLineEndings("\n").Split('\n');
        Assert.Contains("u-briefed: ready", lines);
        Assert.Contains("u-running: running (worktree wt-run)", lines);
        Assert.Contains("u-handed: handed back (worktree wt-hand)", lines);
        Assert.Contains("u-brought: brought (worktree wt-brought)", lines);
        Assert.Contains($"u-committed: committed (worktree wt-com, commit {laterCommit[..8]})", lines);
        Assert.Contains($"u-pushed: pushed (commit {pushedCommit[..8]})", lines);
        Assert.Contains("u-proposal: ready", lines);
        Assert.Contains("u-held: briefed (held back: tools/c.ps1 is in the unit u-held and the unit u-handed, handed back (and 1 more))", lines);
        Assert.Contains("u-builder: ready", lines);
        Assert.Contains("builds list: 9 entries written, 0 unchanged", first.Printed, StringComparison.Ordinal);
        var entries = Entries(folder);
        Assert.Equal(9, entries.Count);
        Assert.Equal("briefed", entries["u-held"].Entry.GetProperty("State").GetString());
        Assert.Equal("ready", entries["u-builder"].Entry.GetProperty("State").GetString());
        Assert.Equal("builder", entries["u-builder"].Entry.GetProperty("Role").GetString());
        Assert.Equal(string.Empty, entries["u-briefed"].Entry.GetProperty("Role").GetString());
        // The assignment queue's fields left on 2026-12-29: none is written, not even from an old unit file that has them.
        foreach (var field in new[] { "Hours", "Strand", "Taken by", "Taken at", "Why" })
        {
            Assert.False(entries["u-builder"].Entry.TryGetProperty(field, out _), $"the entry has the queue's field {field}");
            Assert.False(entries["u-briefed"].Entry.TryGetProperty(field, out _), $"the entry has the queue's field {field}");
        }
        Assert.Equal("u-briefed: the u-briefed part is built", entries["u-briefed"].Entry.GetProperty("Title").GetString());
        Assert.Equal("list.json", entries["u-briefed"].Entry.GetProperty("schema").GetString());
        Assert.Equal("committed", entries["u-committed"].Entry.GetProperty("State").GetString());
        Assert.Equal(laterCommit, entries["u-committed"].Entry.GetProperty("Commit").GetString());
        Assert.False(entries["u-committed"].Entry.GetProperty("Done").GetBoolean());
        Assert.Equal("wt-run", entries["u-running"].Entry.GetProperty("Worktree").GetString());
        Assert.Equal("tools/b.ps1 (new)\ndocs/axKit/planted-faults.json (one entry)", entries["u-running"].Entry.GetProperty("Files").GetString());
        Assert.True(entries["u-pushed"].Entry.GetProperty("Done").GetBoolean());

        // The next run, once the commit is pushed: that entry changes, and no other file is written again.
        var untouched = entries["u-briefed"].File;
        var longAgo = new DateTime(2001, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(untouched, longAgo);
        Assert.Equal(0, Git(repository, "update-ref", "refs/remotes/origin/main", laterCommit).ExitCode);

        var second = Status(folder, repository);

        Assert.True(second.ExitCode == 0, second.Printed + second.Error);
        Assert.Contains($"u-committed: pushed (worktree wt-com, commit {laterCommit[..8]})", second.Printed.ReplaceLineEndings("\n").Split('\n'));
        Assert.Contains("builds list: 1 entry written, 8 unchanged", second.Printed, StringComparison.Ordinal);
        var after = Entries(folder);
        Assert.Equal("pushed", after["u-committed"].Entry.GetProperty("State").GetString());
        Assert.True(after["u-committed"].Entry.GetProperty("Done").GetBoolean());
        Assert.Equal(longAgo, File.GetLastWriteTimeUtc(untouched));
    }

    [Fact]
    public void A_wave_is_refused_for_a_brief_without_its_lines_a_file_in_two_units_and_no_free_slot()
    {
        using var folder = new TempFolder("wave-script");
        var (repository, commit) = Make(folder);
        var other = Worktree(folder, repository, "wt-x");
        Write(other, "tools/r.ps1", "exit 0\n");
        Unit(folder, "u-other", commit, "tools/q.ps1");
        folder.File("briefs/brief-ok.md", Brief("u-ok", "tools/x.ps1 (new), docs/axKit/planted-faults.json (one entry)"));
        folder.File("briefs/brief-lacking.md", Brief("u-lacking", "tools/l.ps1", doneWhen: false));
        folder.File("briefs/brief-clash.md", Brief("u-clash", "tools/x.ps1, docs/axKit/planted-faults.json (one entry)"));
        folder.File("briefs/brief-flight.md", Brief("u-flight", "tools/q.ps1"));
        folder.File("briefs/brief-touched.md", Brief("u-touched", "tools/r.ps1"));
        var slots = new[] { $"AxKit.WaveTest.{Guid.NewGuid():N}.1", $"AxKit.WaveTest.{Guid.NewGuid():N}.2" };

        var alone = Start(folder, repository, slots, "ok");

        Assert.True(alone.ExitCode == 0, alone.Printed + alone.Error);
        Assert.Contains("ok: brief: each of the 1 brief(s) has its required lines.", alone.Printed, StringComparison.Ordinal);
        Assert.Contains($"ok: pushed: the commit in hand, {commit[..8]}, is origin/main's.", alone.Printed, StringComparison.Ordinal);
        Assert.Contains("ok: files: no file is in two briefs, in a unit in flight (1)", alone.Printed, StringComparison.Ordinal);
        Assert.Contains("ok: slots: 2 of the 2 test slot(s) free now.", alone.Printed, StringComparison.Ordinal);
        Assert.Contains("builders in flight: 0 running, 0 handed back, 1 briefed and not found running (u-other); with the 1 brief(s) given, 1 builder(s) against 2 test slot(s).", alone.Printed, StringComparison.Ordinal);
        Assert.Equal("wave: ok, 1 brief(s) may start.", LastLine(alone));
        Assert.False(File.Exists(Path.Combine(Units(folder), "u-ok.json")), "a wave's check writes no unit file");

        ProcessResult all;
        using (var first = new Mutex(true, slots[0]))
        using (var second = new Mutex(true, slots[1]))
        {
            try
            {
                all = Start(folder, repository, slots, "ok", "lacking", "clash", "flight", "touched");
            }
            finally
            {
                first.ReleaseMutex();
                second.ReleaseMutex();
            }
        }

        Assert.True(all.ExitCode == 1, all.Printed + all.Error);
        Assert.Contains("refused: brief: 1 of 5 brief(s) lack what a builder's brief must have", all.Printed, StringComparison.Ordinal);
        Assert.Contains("missing: Done when:", all.Printed, StringComparison.Ordinal);
        Assert.Contains("refused: files: 3 file(s) in two units at once", all.Printed, StringComparison.Ordinal);
        Assert.Contains("tools/x.ps1 is in the brief ok (unit u-ok) and the brief clash (unit u-clash)", all.Printed, StringComparison.Ordinal);
        Assert.Contains("tools/q.ps1 is in the brief flight (unit u-flight) and the unit u-other, ready", all.Printed, StringComparison.Ordinal);
        Assert.Contains("tools/r.ps1 is in the brief touched (unit u-touched) and changed, not brought, in the worktree wt-x", all.Printed, StringComparison.Ordinal);
        Assert.DoesNotContain("planted-faults.json is in", all.Printed, StringComparison.Ordinal);
        Assert.Contains("refused: slots: none of the 2 test slot(s) is free now", all.Printed, StringComparison.Ordinal);
        Assert.Contains("with the 5 brief(s) given, 5 builder(s) against 2 test slot(s), whose test runs take turns.", all.Printed, StringComparison.Ordinal);
        Assert.Equal("wave: refused, 3 to mend.", LastLine(all));
    }

    [Fact]
    public void A_wave_is_refused_from_a_commit_not_pushed_and_a_checkout_not_clean()
    {
        using var folder = new TempFolder("wave-script");
        var (repository, _) = Make(folder);
        folder.File("briefs/brief-ok.md", Brief("u-ok", "tools/x.ps1 (new)"));
        Write(repository, "src.txt", "one\ntwo\n");
        Commit(repository, "A commit not pushed");
        Write(repository, "stray.txt", "x\n");
        var slots = new[] { $"AxKit.WaveTest.{Guid.NewGuid():N}.1" };

        var result = Start(folder, repository, slots, "ok");

        Assert.True(result.ExitCode == 1, result.Printed + result.Error);
        Assert.Contains("ok: brief: each of the 1 brief(s) has its required lines.", result.Printed, StringComparison.Ordinal);
        Assert.Contains("    ok: its files are not read, since tools\\brief.ps1 stops at the commit not pushed", result.Printed, StringComparison.Ordinal);
        Assert.Contains($"refused: pushed: the commit in hand, {Head(repository)[..8]}, is not origin/main's", result.Printed, StringComparison.Ordinal);
        Assert.Contains("refused: clean: the checkout holds 1 change(s) not committed", result.Printed, StringComparison.Ordinal);
        Assert.Equal("wave: refused, 2 to mend.", LastLine(result));
    }

    [Fact]
    public void A_round_that_ended_without_its_mutants_or_its_planted_faults_is_said_and_holds_no_wave()
    {
        using var folder = new TempFolder("wave-script");
        var (repository, commit) = Make(folder);
        folder.File("briefs/brief-ok.md", Brief("u-ok", "tools/x.ps1 (new)"));
        var slots = new[] { $"AxKit.WaveTest.{Guid.NewGuid():N}.1" };

        var never = Start(folder, repository, slots, "ok");
        Brought(repository, commit, ("agent-a", commit));
        File.WriteAllText(Path.Combine(repository, ".git", "axkit-round-mutants"), string.Empty);
        File.WriteAllText(Path.Combine(repository, ".git", "axkit-round-round-faults"), string.Empty);
        File.SetLastWriteTime(Path.Combine(repository, ".git", "axkit-round-round-faults"), DateTime.Now.AddHours(-2));
        var ended = Start(folder, repository, slots, "ok");

        Assert.DoesNotContain("round:", never.Printed, StringComparison.Ordinal);
        Assert.True(ended.ExitCode == 0, ended.Printed + ended.Error);
        Assert.Contains("round: no run of the step round-faults since the last bring, agent-a (the last was ", ended.Printed, StringComparison.Ordinal);
        Assert.DoesNotContain("the step mutants", ended.Printed, StringComparison.Ordinal);
        Assert.Equal("wave: ok, 1 brief(s) may start.", LastLine(ended));
    }

    [Fact]
    public void A_call_without_briefs_or_with_briefs_and_status_is_a_usage_error_and_takes_no_check_switch()
    {
        using var folder = new TempFolder("wave-script");
        var (repository, _) = Make(folder);

        var nothing = Wave(repository, "-UnitsFolder", Units(folder));
        var both = Wave(repository, "ok", "-Status", "-UnitsFolder", Units(folder));

        Assert.Equal(2, nothing.ExitCode);
        Assert.Contains("Give the briefs of the wave, or -Status", nothing.Printed, StringComparison.Ordinal);
        Assert.Equal(2, both.ExitCode);
        Assert.Contains("not both", both.Printed, StringComparison.Ordinal);
        var script = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "tools", "wave.ps1"));
        var start = script.IndexOf("param(", StringComparison.Ordinal);
        var parameters = script[start..script.IndexOf("\n)", start, StringComparison.Ordinal)];
        Assert.DoesNotContain("$Check", parameters, StringComparison.OrdinalIgnoreCase);
    }
}
