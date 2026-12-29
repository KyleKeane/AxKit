using System.Diagnostics;
using System.Security.Cryptography;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// The planted faults (<c>tools/planted-faults.ps1</c>), run by Windows PowerShell in a repository of the test's own
/// with the real script and its helpers, a stand-in map of the rules that names two checks, a check that reads its file
/// and one that looks at nothing: a check that passes on its fault fails the run, a fault that cannot be applied fails
/// it too and never passes, the repository the run starts from is not changed by a byte, and -Check names a holder
/// the record lacks (docs/axKit/plan.md, phase 2, lock 3: a lock nobody has seen fail is no lock).
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "procedure")]
public sealed class PlantedFaultsScriptTests
{
    private const string RecordFile = "docs/axKit/planted-faults.json";

    /// <summary>The map of the rules, as tools/rules.ps1 -List prints it: two checks that hold the rule procedure.</summary>
    private const string RulesStandIn = """
        param([switch]$List)
        "procedure`tscript`ttools/check-reads.ps1"
        "procedure`tscript`ttools/check-blind.ps1"
        exit 0
        """;

    /// <summary>A check that reads its file and fails on the word bad in it.</summary>
    private const string ReadingCheck = """
        param([switch]$Check)
        $root = Split-Path -Parent $PSScriptRoot
        $text = [IO.File]::ReadAllText((Join-Path $root 'data.txt'))
        if ($text.Contains('bad')) { Write-Host 'data.txt says bad.'; exit 1 }
        Write-Host 'data.txt holds.'
        exit 0
        """;

    /// <summary>A check that looks at nothing: it passes whatever the files hold.</summary>
    private const string BlindCheck = """
        param([switch]$Check)
        Write-Host 'Everything holds.'
        exit 0
        """;

    private const string ProvedEntry =
        """{ "rule": "procedure", "holder": "tools/check-reads.ps1", "proof": "run", "fault": [{ "file": "data.txt", "find": "good", "put": "bad" }], "expect": "data.txt says bad" }""";

    private const string BlindEntry =
        """{ "rule": "procedure", "holder": "tools/check-blind.ps1", "proof": "run", "fault": [{ "file": "data.txt", "append": "bad\n" }], "expect": "bad" }""";

    private const string BlindNotYet =
        """{ "rule": "procedure", "holder": "tools/check-blind.ps1", "proof": "not yet", "why": "it looks at nothing" }""";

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

    /// <summary>A repository with one commit: the script and its helpers, the stand-ins, the record of the given entries and the file the checks read.</summary>
    private static TempFolder Repository(params string[] entries)
    {
        var repository = new TempFolder("planted-faults");
        Assert.Equal(0, Git(repository.Path, "init", "-q").ExitCode);
        Git(repository.Path, "config", "user.name", "test");
        Git(repository.Path, "config", "user.email", "test");
        Git(repository.Path, "config", "core.autocrlf", "false");
        var tools = Path.Combine(SourceTexts.RepositoryRoot(), "tools");
        foreach (var real in new[] { "planted-faults.ps1", "ordinal.ps1", "own-desktop.ps1", "run-folder.ps1", "test-slot.ps1", "build-kind.ps1", "hand-back-record.ps1" })
        {
            repository.File("tools/" + real, File.ReadAllText(Path.Combine(tools, real)));
        }

        // The list build-kind.ps1 reads the configuration the checks are built in from.
        repository.File("docs/axKit/test-build.json", File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "docs", "axKit", "test-build.json")));

        repository.File("tools/rules.ps1", RulesStandIn);
        repository.File("tools/check-reads.ps1", ReadingCheck);
        repository.File("tools/check-blind.ps1", BlindCheck);
        repository.File("data.txt", "good\n");
        repository.File(RecordFile, "{\n  \"about\": \"The record of a test.\",\n  \"entries\": [\n    " + string.Join(",\n    ", entries) + "\n  ]\n}\n");
        Assert.Equal(0, Git(repository.Path, "add", "-A").ExitCode);
        Assert.Equal(0, Git(repository.Path, "commit", "-q", "-m", "The first commit").ExitCode);
        return repository;
    }

    private static ProcessResult Planted(TempFolder repository, params string[] arguments)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell) { WorkingDirectory = repository.Path };
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(repository.Path, "tools", "planted-faults.ps1") }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "planted-faults.ps1 did not end");
        return result;
    }

    /// <summary>Every file of the repository, git's own folder aside, by its path, with the hash of its bytes.</summary>
    private static SortedDictionary<string, string> Hashes(TempFolder repository)
    {
        var hashes = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(repository.Path, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(repository.Path, file);
            if (relative.StartsWith(".git" + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            {
                continue;
            }

            hashes[relative] = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file)));
        }

        return hashes;
    }

    [Fact]
    public void A_check_that_passes_on_its_fault_fails_the_run_and_one_that_fails_on_it_is_proved()
    {
        using var repository = Repository(ProvedEntry, BlindEntry);

        var result = Planted(repository);

        Assert.True(result.ExitCode == 1, result.Printed + result.Error);
        Assert.Contains("proved: procedure / tools/check-reads.ps1: failed, saying 'data.txt says bad'", result.Printed);
        Assert.Contains("NOT PROVED: procedure / tools/check-blind.ps1: it passed with the fault planted", result.Printed);
        Assert.Contains("Planted faults: 2 entries, 1 proved, 1 not proved, 0 not run", result.Printed);
    }

    [Fact]
    public void A_fault_that_cannot_be_applied_fails_the_run_and_never_passes()
    {
        var missing = ProvedEntry.Replace("\"find\": \"good\"", "\"find\": \"a text the file does not hold\"", StringComparison.Ordinal);
        using var repository = Repository(missing, BlindNotYet);

        var result = Planted(repository);

        // Refused with the record, before anything is copied or run: the same holding -Check does at every commit.
        Assert.True(result.ExitCode == 1, result.Printed + result.Error);
        Assert.Contains("procedure / tools/check-reads.ps1 finds in data.txt a text it no longer holds, 'a text the file does not hold'", result.Printed);
        Assert.DoesNotContain("Copying the repository", result.Printed);
        Assert.DoesNotContain("proved:", result.Printed);
    }

    [Fact]
    public void The_repository_the_run_starts_from_is_not_changed_by_a_byte()
    {
        // Every kind of change at once: a find, a whole file written, a file removed.
        var everyChange = """{ "rule": "procedure", "holder": "tools/check-reads.ps1", "proof": "run", "fault": [{ "file": "data.txt", "find": "good", "put": "bad" }, { "file": "notes/new.txt", "write": "a new file\n" }, { "file": "tools/check-blind.ps1", "remove": true }], "expect": "data.txt says bad" }""";
        using var repository = Repository(everyChange, BlindNotYet);
        var before = Hashes(repository);
        var statusBefore = Git(repository.Path, "status", "--porcelain").Printed;

        var result = Planted(repository);

        Assert.True(result.ExitCode == 0, result.Printed + result.Error);
        Assert.Contains("proved: procedure / tools/check-reads.ps1", result.Printed);
        Assert.Equal(before, Hashes(repository));
        Assert.Equal(statusBefore, Git(repository.Path, "status", "--porcelain").Printed);
        Assert.Equal("good\n", File.ReadAllText(Path.Combine(repository.Path, "data.txt")));
    }

    [Fact]
    public void Check_names_a_holder_of_the_map_that_has_no_entry_and_passes_once_it_has_one()
    {
        using var lacking = Repository(ProvedEntry);
        using var whole = Repository(ProvedEntry, BlindNotYet);

        var named = Planted(lacking, "-Check");
        var held = Planted(whole, "-Check");

        Assert.Equal(1, named.ExitCode);
        Assert.Contains("procedure / tools/check-blind.ps1 has no entry in the record", named.Printed);
        Assert.True(held.ExitCode == 0, held.Printed + held.Error);
        Assert.Contains("planted-faults.json holds: 2 entries for the holders of the rules, 1 proved by the whole run, 0 by hand, 1 not yet proved.", held.Printed);
        Assert.EndsWith("2 checks, 1 proved by a run, 0 by hand, 1 not yet", held.Printed.TrimEnd());
    }

    /// <summary>
    /// -Try plants one fault from a file in the record's form, which no record holds yet (the inventory of 2026-12-23: a
    /// planted fault tried by hand each time): proved, it gives the entry back for the record; a holder that passes on
    /// it is not proved; an entry whose holder the map does not give is refused before anything is copied; and the
    /// record is neither read for it (its blind holder has no entry here) nor written.
    /// </summary>
    [Fact]
    public void Try_plants_one_fault_from_a_file_gives_the_entry_back_when_proved_and_leaves_the_record_alone()
    {
        using var repository = Repository(BlindNotYet);
        var record = File.ReadAllBytes(Path.Combine(repository.Path, RecordFile));
        using var faults = new TempFolder("planted-faults-try");
        var tried = faults.File("tried.json", """{ "rule": "procedure", "holder": "tools/check-reads.ps1", "fault": [{ "file": "data.txt", "find": "good", "put": "bad" }], "expect": "data.txt says bad" }""");
        var blind = faults.File("blind.json", BlindEntry);
        var stranger = faults.File("stranger.json", """{ "rule": "procedure", "holder": "tools/no-such-check.ps1", "fault": [{ "file": "data.txt", "find": "good", "put": "bad" }], "expect": "bad" }""");

        var proved = Planted(repository, "-Try", tried);
        var notProved = Planted(repository, "-Try", blind);
        var refused = Planted(repository, "-Try", stranger);

        Assert.True(proved.ExitCode == 0, proved.Printed + proved.Error);
        Assert.Contains("proved: procedure / tools/check-reads.ps1: failed, saying 'data.txt says bad'", proved.Printed);
        Assert.Contains("Tried and proved. The entry for docs\\axKit\\planted-faults.json, as it was tried: {\"rule\":\"procedure\",\"holder\":\"tools/check-reads.ps1\"", proved.Printed);
        Assert.Equal(1, notProved.ExitCode);
        Assert.Contains("NOT PROVED: procedure / tools/check-blind.ps1: it passed with the fault planted", notProved.Printed);
        Assert.DoesNotContain("Tried and proved", notProved.Printed);
        Assert.Equal(1, refused.ExitCode);
        Assert.Contains("procedure / tools/no-such-check.ps1 names a holder that tools\\rules.ps1 -List does not give", refused.Printed);
        Assert.DoesNotContain("Copying the repository", refused.Printed);
        Assert.Equal(record, File.ReadAllBytes(Path.Combine(repository.Path, RecordFile)));
    }

    /// <summary>
    /// -Since, the round's end (the maintainer's yes of 2026-12-29: the round's end tries the planted faults the
    /// hand-back tried before): nothing changed since the commit is nothing to try and no failure; then the entry the
    /// record changed, the entry the record added, the entry whose script changed, the entry whose test class's source
    /// is a new untracked file and the entry whose fault's file changed (its holder and its line alike unchanged) are
    /// tried, and an entry the round left alone is not; -Holder that matches none of the round's entries says so; a
    /// commit that is not there, or -Since beside -Check, is a usage error.
    /// </summary>
    [Fact]
    public void Since_tries_the_entries_the_round_added_or_changed_and_those_whose_holder_or_fault_file_it_changed()
    {
        const string BaseRules = """
            param([switch]$List)
            "procedure`tscript`ttools/check-reads.ps1"
            "procedure`tscript`ttools/check-blind.ps1"
            "procedure`tscript`ttools/check-other.ps1"
            "procedure`ttest`tFake.Tests/SomeTests"
            "procedure`ttest`tFake.Tests/OtherTests"
            exit 0
            """;
        const string OtherCheck = """
            param([switch]$Check)
            $root = Split-Path -Parent $PSScriptRoot
            $text = [IO.File]::ReadAllText((Join-Path $root 'other.txt'))
            if ($text.Contains('bad')) { Write-Host 'other.txt says bad.'; exit 1 }
            exit 0
            """;
        const string OtherEntry =
            """{ "rule": "procedure", "holder": "tools/check-other.ps1", "proof": "run", "fault": [{ "file": "other.txt", "find": "good", "put": "bad" }], "expect": "other.txt says bad" }""";
        const string NewEntry =
            """{ "rule": "procedure", "holder": "tools/check-new.ps1", "proof": "run", "fault": [{ "file": "data.txt", "find": "good", "put": "bad" }], "expect": "data.txt says bad" }""";
        static string TestEntry(string name) =>
            "{ \"rule\": \"procedure\", \"holder\": \"Fake.Tests/" + name + "\", \"proof\": \"run\", \"fault\": [{ \"file\": \"data.txt\", \"find\": \"good\", \"put\": \"bad\" }], \"expect\": \"A_test\" }";
        static string Record(params string[] entries) =>
            "{\n  \"about\": \"The record of a test.\",\n  \"entries\": [\n    " + string.Join(",\n    ", entries) + "\n  ]\n}\n";
        using var repository = Repository(ProvedEntry, BlindEntry, OtherEntry, TestEntry("SomeTests"), TestEntry("OtherTests"));
        repository.File("tools/rules.ps1", BaseRules);
        repository.File("tools/check-other.ps1", OtherCheck);
        repository.File("other.txt", "good\n");
        repository.File("tests/Fake.Tests/OtherTests.cs", "public sealed class OtherTests\n{\n}\n");
        Assert.Equal(0, Git(repository.Path, "add", "-A").ExitCode);
        Assert.Equal(0, Git(repository.Path, "commit", "-q", "-m", "The round's base").ExitCode);
        var round = Git(repository.Path, "rev-parse", "HEAD").Printed.Trim();

        var nothing = Planted(repository, "-Since", round);
        var unknown = Planted(repository, "-Since", "no-such-commit");
        var withCheck = Planted(repository, "-Since", round, "-Check");
        File.AppendAllText(Path.Combine(repository.Path, "tools", "check-reads.ps1"), "# a line the round added\n");
        repository.File("tests/Fake.Tests/SomeTests.cs", "public sealed class SomeTests\n{\n}\n");
        repository.File("other.txt", "good\nand a line the round added\n");
        repository.File("tools/check-new.ps1", ReadingCheck);
        repository.File("tools/rules.ps1", BaseRules.Replace("exit 0", "\"procedure`tscript`ttools/check-new.ps1\"\nexit 0", StringComparison.Ordinal));
        repository.File(RecordFile, Record(ProvedEntry, BlindEntry.Replace("\"expect\": \"bad\"", "\"expect\": \"bad again\"", StringComparison.Ordinal), OtherEntry, TestEntry("SomeTests"), TestEntry("OtherTests"), NewEntry));
        var filtered = Planted(repository, "-Since", round, "-Holder", "no-such-holder");
        var tried = Planted(repository, "-Since", round);

        Assert.True(nothing.ExitCode == 0, nothing.Printed + nothing.Error);
        Assert.Contains($"No entry of the record was added or changed since {round}, and no holder or fault file of one changed: nothing to try.", nothing.Printed);
        Assert.DoesNotContain("Copying the repository", nothing.Printed);
        Assert.Equal(2, unknown.ExitCode);
        Assert.Contains("no-such-commit is no commit of this repository", unknown.Printed);
        Assert.Equal(2, withCheck.ExitCode);
        Assert.Contains("Give -Since alone", withCheck.Printed);
        Assert.True(filtered.ExitCode == 0, filtered.Printed + filtered.Error);
        Assert.Contains($"No entry of the round matches -Rule or -Holder: 5 entries of the round since {round}, none of them chosen; nothing to try.", filtered.Printed);
        Assert.DoesNotContain("No entry of the record was added", filtered.Printed);
        Assert.True(tried.ExitCode == 1, tried.Printed + tried.Error);
        Assert.Contains($"The round's entries since {round}: procedure / tools/check-reads.ps1; procedure / tools/check-blind.ps1; procedure / tools/check-other.ps1; procedure / Fake.Tests/SomeTests; procedure / tools/check-new.ps1.", tried.Printed);
        Assert.Contains("proved: procedure / tools/check-reads.ps1: failed, saying 'data.txt says bad'", tried.Printed);
        Assert.Contains("NOT PROVED: procedure / tools/check-blind.ps1: it passed with the fault planted", tried.Printed);
        Assert.Contains("proved: procedure / tools/check-other.ps1: failed, saying 'other.txt says bad'", tried.Printed);
        Assert.Contains("proved: procedure / tools/check-new.ps1: failed, saying 'data.txt says bad'", tried.Printed);
        Assert.Contains("NOT PROVED: procedure / Fake.Tests/SomeTests", tried.Printed);
        Assert.DoesNotContain("Fake.Tests/OtherTests", tried.Printed);
        Assert.Contains("Planted faults: 5 entries, 3 proved, 2 not proved", tried.Printed);
    }

    [Fact]
    public void Check_holds_each_fault_to_the_repository_as_it_is_and_names_a_find_held_twice()
    {
        // A find the file no longer holds, a file to remove that is not there: both refused at the commit, not an
        // hour into a release. A find the file holds twice passes, named with the line the run replaces.
        var stale = ProvedEntry.Replace("\"find\": \"good\"", "\"find\": \"fine\"", StringComparison.Ordinal);
        var gone = BlindEntry.Replace("\"append\": \"bad\\n\"", "\"remove\": true", StringComparison.Ordinal).Replace("\"data.txt\"", "\"notes/gone.txt\"", StringComparison.Ordinal);
        using var broken = Repository(stale, gone);
        using var twice = Repository(ProvedEntry, BlindNotYet);
        File.WriteAllText(Path.Combine(twice.Path, "data.txt"), "good\nand good again\n");

        var refused = Planted(broken, "-Check");
        var named = Planted(twice, "-Check");

        Assert.Equal(1, refused.ExitCode);
        Assert.Contains("procedure / tools/check-reads.ps1 finds in data.txt a text it no longer holds, 'fine': write the find as data.txt reads now", refused.Printed);
        Assert.Contains("procedure / tools/check-blind.ps1 changes notes/gone.txt, which is not in the repository", refused.Printed);
        Assert.True(named.ExitCode == 0, named.Printed + named.Error);
        Assert.Contains("procedure / tools/check-reads.ps1 finds 'good' 2 times in data.txt: the run replaces the first, on line 1.", named.Printed);
    }
}
