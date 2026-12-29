using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// A builder's hand-back (<c>tools/hand-back.ps1</c>, its record and <c>Test-HandBack</c> of
/// <c>tools/hand-back-record.ps1</c>), run by Windows PowerShell in a worktree of a repository of the test's own, with
/// stand-ins for the guard's table, the page checks, the page of what a change touches, the test run, the window run
/// and the planted faults: a worktree that holds every condition is handed back and its record holds until the
/// worktree changes; each broken condition is named, one line a check, and the record says refused.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "procedure")]
public sealed class HandBackScriptTests
{
    /// <summary>The guard's table as a stand-in: one ask for everyone.</summary>
    private const string GuardStandIn = """
        {
          "rows": [
            { "id": "T1", "tools": ["Edit", "Write"], "who": "everyone", "decision": "ask", "paths": ["{repo}/tools/kept.ps1"] }
          ]
        }
        """;

    /// <summary>A stand-in for <c>tools/pages.ps1</c>: gen.md is its one page; its check fails while pages-fail.txt is there.</summary>
    private const string PagesStandIn = """
        param([switch]$Written, [switch]$Check)
        if ($Written) { 'gen.md'; exit 0 }
        if (Test-Path -LiteralPath (Join-Path (Split-Path -Parent $PSScriptRoot) 'pages-fail.txt')) { 'stale: gen.md'; exit 1 }
        'every page is current'
        exit 0
        """;

    /// <summary>A stand-in for <c>tools/touches.ps1 -Changed</c>: one test line with two classes and one window line.</summary>
    private const string TouchesStandIn = """
        param([switch]$Changed)
        'Tests to run:'
        '  tests\Fake.Tests'
        '  .\test.ps1 Fake -Class OneTests, TwoTests'
        'Window scripts owed:'
        '  .\tools\run-scripts.ps1 tests\scripts\axCalc'
        exit 0
        """;

    /// <summary>A stand-in for <c>test.ps1</c>: says what it ran; fails while tests-fail.txt is there.</summary>
    private const string TestStandIn = """
        param([string]$Only = '', [string[]]$Class = @())
        "ran $Only with $($Class -join '+')"
        if (Test-Path -LiteralPath (Join-Path $PSScriptRoot 'tests-fail.txt')) { exit 1 }
        exit 0
        """;

    /// <summary>
    /// A stand-in for <c>test.ps1</c> that keeps the record of a run that passed as the real one does, through the real
    /// <c>Write-PassedRun</c> of <c>tools/hand-back-record.ps1</c>, in passed-runs under the folder's records: the state
    /// and head taken before the run, the record written after it.
    /// </summary>
    private const string RecordingTestStandIn = """
        param([string]$Only = '', [string[]]$Class = @(), [switch]$All)
        . (Join-Path $PSScriptRoot 'tools\ordinal.ps1')
        . (Join-Path $PSScriptRoot 'tools\hand-back-record.ps1')
        $state = Get-WorktreeState $PSScriptRoot
        $head = Get-WorktreeHead $PSScriptRoot
        "ran $Only with $($Class -join '+')"
        [void](Write-PassedRun $PSScriptRoot $Only $Class ([bool]$All) $state $head (Join-Path (Split-Path -Parent $PSScriptRoot) 'records'))
        exit 0
        """;

    /// <summary>
    /// A stand-in for <c>tools/planted-faults.ps1 -Try</c>: leaves planted-started.txt beside the worktree, says which
    /// holder, and fails for the expect "never-fails". The hand-back starts it no more (2026-12-29).
    /// </summary>
    private const string FaultsStandIn = """
        param([string]$Try = '')
        [IO.File]::WriteAllText((Join-Path (Split-Path -Parent (Split-Path -Parent $PSScriptRoot)) 'planted-started.txt'), 'started')
        $entry = [IO.File]::ReadAllText($Try) | ConvertFrom-Json
        "tried $($entry.holder)"
        if ("$($entry.expect)" -eq 'never-fails') { exit 1 }
        exit 0
        """;

    /// <summary>A new test class whose one case holds, with nothing on the refusing side.</summary>
    private const string NewTestsHolding = """
        namespace Some;

        public sealed class NewTests
        {
            [Fact]
            public void Holds_one()
            {
                Assert.Equal(1, Count());
            }
        }
        """;

    /// <summary>A stand-in for <c>tools/run-scripts.ps1</c>: says what it played.</summary>
    private const string PlayStandIn = """
        param([Parameter(ValueFromRemainingArguments = $true)][string[]]$Paths = @())
        "played $($Paths -join ' ')"
        exit 0
        """;

    private const string ReportWhole = "# Report\n\nDone.\n\n## Decisions the brief did not make\n\nNone.\n\n## Not verified\n\nNone.\n\n## Looks wrong, not touched\n\nNone.\n\n## Changelog\n\nFor developers: a line.\n";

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

    /// <summary>
    /// A repository on main whose first commit holds src.txt, the scripts, their stand-ins, the table, NotesTests'
    /// source and the files given; and a worktree of it on a branch of its own, in the folder's "worktree".
    /// </summary>
    private static (string Repository, string Worktree) Make(TempFolder folder, params (string Name, string Text)[] files)
    {
        var repository = Path.Combine(folder.Path, "repository");
        Directory.CreateDirectory(repository);
        Assert.Equal(0, Git(repository, "init", "-q", "-b", "main").ExitCode);
        Git(repository, "config", "user.name", "test");
        Git(repository, "config", "user.email", "test");
        Git(repository, "config", "core.autocrlf", "false");
        var root = SourceTexts.RepositoryRoot();
        var tools = Path.Combine(root, "tools");
        Write(repository, "src.txt", "one\n");
        foreach (var script in new[] { "hand-back.ps1", "hand-back-record.ps1", "ordinal.ps1" })
        {
            Write(repository, "tools/" + script, File.ReadAllText(Path.Combine(tools, script)));
        }

        Write(repository, "tests/AxKit.Tests/NotesTests.cs", File.ReadAllText(Path.Combine(root, "tests", "AxKit.Tests", "NotesTests.cs")));
        Write(repository, "tools/hooks/claude-guard.json", GuardStandIn);
        Write(repository, "tools/pages.ps1", PagesStandIn);
        Write(repository, "tools/touches.ps1", TouchesStandIn);
        Write(repository, "tools/planted-faults.ps1", FaultsStandIn);
        Write(repository, "tools/run-scripts.ps1", PlayStandIn);
        Write(repository, "test.ps1", TestStandIn);
        foreach (var (name, text) in files)
        {
            Write(repository, name, text);
        }

        Assert.Equal(0, Git(repository, "add", "-A").ExitCode);
        Assert.Equal(0, Git(repository, "commit", "-q", "-m", "The first commit").ExitCode);
        var worktree = Path.Combine(folder.Path, "worktree");
        Assert.Equal(0, Git(repository, "worktree", "add", "-q", "-b", "builder", worktree).ExitCode);
        return (repository, worktree);
    }

    /// <summary>The unit file of the unit "u" in the folder's units, with the files and class given.</summary>
    private static void Unit(TempFolder folder, string unitClass, params string[] files) =>
        folder.File(Path.Combine("units", "u.json"), JsonSerializer.Serialize(new { unit = "u", @class = unitClass, files }));

    private static string Records(TempFolder folder) => Path.Combine(folder.Path, "records");

    /// <summary>The folder of the records of passed test runs, passed-runs under the records, where <see cref="RecordingTestStandIn"/> writes.</summary>
    private static string Passed(TempFolder folder) => Path.Combine(Records(folder), "passed-runs");

    private static ProcessResult HandBack(TempFolder folder, string checkout, params string[] arguments) => HandBackAs(null, checkout, arguments);

    /// <summary>
    /// The hand-back with a contributor's mark AXKIT_CONTRIBUTOR (tools/contributor.ps1) when <paramref name="contributor"/>
    /// is given; without it the mark is taken out of the environment, so that a run inside a contributor's session is a
    /// builder's.
    /// </summary>
    private static ProcessResult HandBackAs(string? contributor, string checkout, params string[] arguments)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(checkout, "tools", "hand-back.ps1") }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        start.Environment.Remove("AXKIT_CONTRIBUTOR");
        if (contributor is not null)
        {
            start.Environment["AXKIT_CONTRIBUTOR"] = contributor;
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "hand-back.ps1 did not end");
        return result;
    }

    /// <summary>The hand-back of the unit "u" with the report given, its unit files and records in the folder.</summary>
    private static ProcessResult HandBack(TempFolder folder, string worktree, string report) =>
        HandBack(folder, worktree, "-Unit", "u", "-Report", report, "-UnitFolder", Path.Combine(folder.Path, "units"), "-RecordFolder", Records(folder));

    /// <summary>What Windows PowerShell prints for the script given, with the worktree's ordinal.ps1 and hand-back-record.ps1 dot-sourced.</summary>
    private static string InPowerShell(string worktree, string script)
    {
        var tools = Path.Combine(worktree, "tools");
        var command = $". '{Path.Combine(tools, "ordinal.ps1")}'; . '{Path.Combine(tools, "hand-back-record.ps1")}'; " + script;
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-Command", command })
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "PowerShell did not end");
        return result.Printed.Trim();
    }

    /// <summary>What Test-HandBack says of the worktree: "ok", or "no: " and why.</summary>
    private static string TestHandBack(TempFolder folder, string worktree) =>
        InPowerShell(worktree, $"$said = Test-HandBack '{worktree}' '{Records(folder)}'; if ($said.Ok) {{ 'ok' }} else {{ 'no: ' + $said.Why }}");

    /// <summary>The worktree's test.ps1 (a stand-in) run by itself, with the arguments given.</summary>
    private static ProcessResult TestRun(string worktree, params string[] arguments)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(worktree, "test.ps1") }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "test.ps1 did not end");
        return result;
    }

    private static JsonElement Record(TempFolder folder) =>
        JsonDocument.Parse(File.ReadAllText(Path.Combine(Records(folder), "worktree.json"))).RootElement;

    private static string LastLine(ProcessResult result) => result.Printed.ReplaceLineEndings("\n").TrimEnd().Split('\n')[^1];

    private static string CheckOutput(TempFolder folder, string id) => File.ReadAllText(Path.Combine(Records(folder), "worktree", id + ".txt"));

    [Fact]
    public void A_worktree_that_holds_every_condition_is_handed_back_and_its_record_holds_until_it_changes()
    {
        using var folder = new TempFolder("hand-back-script");
        var (_, worktree) = Make(folder);
        Unit(folder, "ordinary", "src.txt", "tools/new-*.ps1 (new)");
        Write(worktree, "src.txt", "one\ntwo\n");
        Write(worktree, "tools/new-one.ps1", "exit 0\n");
        Write(worktree, "gen.md", "a page\n");
        var report = folder.File("report.md", ReportWhole);

        var result = HandBack(folder, worktree, report);

        Assert.True(result.ExitCode == 0, result.Printed + result.Error);
        Assert.Equal("hand-back: ok", LastLine(result));
        Assert.Contains("ok: files: all 3 changed file(s)", result.Printed);
        Assert.Contains("ok: lint: no window script changed.", result.Printed);
        Assert.Contains("ran Fake with OneTests+TwoTests", CheckOutput(folder, "test-1"));
        Assert.Contains(@".\tools\run-scripts.ps1 tests\scripts\axCalc", CheckOutput(folder, "touches"));
        var record = Record(folder);
        Assert.Equal("ok", record.GetProperty("verdict").GetString());
        Assert.Equal("u", record.GetProperty("unit").GetString());
        Assert.Equal("worktree", record.GetProperty("worktree").GetString());
        Assert.Equal(Git(worktree, "rev-parse", "HEAD").Printed.Trim(), record.GetProperty("head").GetString());
        Assert.Equal(64, record.GetProperty("state").GetString()!.Length);
        Assert.Equal(report, record.GetProperty("report").GetString());
        var ids = record.GetProperty("checks").EnumerateArray().Select(check => check.GetProperty("id").GetString()).ToList();
        Assert.Equal(new[] { "unit", "files", "kept", "pages", "touches", "test-1", "lint", "play", "notes", "numbers", "faults", "report", "state" }, ids);
        Assert.Equal("ok", TestHandBack(folder, worktree));

        Write(worktree, "tools/new-one.ps1", "exit 1\n");

        Assert.StartsWith("no: the worktree changed since its hand-back", TestHandBack(folder, worktree));
    }

    [Fact]
    public void Each_broken_condition_is_named_one_line_a_check_and_the_record_says_refused()
    {
        using var folder = new TempFolder("hand-back-script");
        var (_, worktree) = Make(folder);
        Unit(folder, "ordinary", "src.txt", "pages-fail.txt", "tests-fail.txt");
        Write(worktree, "src.txt", "one\ntwo\n");
        Write(worktree, "other.txt", "not the unit's\n");
        Write(worktree, "tools/kept.ps1", "exit 0\n");
        Write(worktree, "pages-fail.txt", "x\n");
        Write(worktree, "tests-fail.txt", "x\n");
        var report = folder.File("report.md", ReportWhole.Replace("## Changelog", "## Change list", StringComparison.Ordinal));

        var result = HandBack(folder, worktree, report);

        Assert.True(result.ExitCode == 1, result.Printed + result.Error);
        Assert.Contains("refused: files: 2 changed file(s) not the unit's: other.txt, tools/kept.ps1", result.Printed);
        Assert.Contains("refused: kept: 1 changed file(s) the guard keeps: tools/kept.ps1 (the maintainer's, row T1)", result.Printed);
        Assert.Contains(@"refused: pages: tools\pages.ps1 -Check failed (exit 1)", result.Printed);
        Assert.Contains(@"refused: test-1: .\test.ps1 Fake -Class OneTests, TwoTests failed (exit 1)", result.Printed);
        Assert.Contains("lacks the headed part(s): Changelog.", result.Printed);
        Assert.Equal("hand-back: refused, 5 to mend", LastLine(result));
        Assert.Equal("refused", Record(folder).GetProperty("verdict").GetString());
        Assert.StartsWith("no: the hand-back was refused (5 to mend: files, kept, pages, test-1, report)", TestHandBack(folder, worktree));
    }

    /// <summary>
    /// A contributor has no shell and cannot read each check's file: the refusal prints under the failing check the
    /// lines of its file that name the fault, among noise, at most 15, each cut to 300 characters, the profile folder as
    /// %USERPROFILE%, and the last line stays the verdict.
    /// </summary>
    [Fact]
    public void A_refused_check_prints_the_lines_of_its_file_that_say_why_cut_and_masked()
    {
        const string Failing = """
            param([string]$Only = '', [string[]]$Class = @())
            'noise one'
            "[FAIL] Some.Tests.Broken at $env:USERPROFILE\work\file.cs"
            'noise two'
            'Assert.Equal() Failure: ' + ('x' * 400)
            1..20 | ForEach-Object { "Expected value $_" }
            'quiet noise at the end'
            exit 1
            """;
        using var folder = new TempFolder("hand-back-script");
        var (_, worktree) = Make(folder, ("test.ps1", Failing));
        Unit(folder, "ordinary", "src.txt");
        Write(worktree, "src.txt", "one\ntwo\n");
        var report = folder.File("report.md", ReportWhole);

        var result = HandBack(folder, worktree, report);

        var lines = result.Printed.ReplaceLineEndings("\n").Split('\n');
        var start = Array.FindIndex(lines, line => line == "  test-1:");
        Assert.True(start >= 0, result.Printed);
        var printed = lines.Skip(start + 1).TakeWhile(line => line.StartsWith("    ", StringComparison.Ordinal)).ToList();
        Assert.Equal("hand-back: refused, 1 to mend", LastLine(result));
        Assert.Equal(15, printed.Count);
        Assert.Contains(printed, line => line.Contains("[FAIL] Some.Tests.Broken at %USERPROFILE%", StringComparison.Ordinal));
        Assert.DoesNotContain(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), string.Join('\n', printed));
        Assert.DoesNotContain("noise", string.Join('\n', printed));
        Assert.All(printed, line => Assert.True(line.Length <= 304, line));
        Assert.Contains(printed, line => line.StartsWith("    Assert.Equal()", StringComparison.Ordinal) && line.Length == 304);
    }

    /// <summary>
    /// The hand-back plants no fault (the maintainer's yes of 2026-12-29: the round's end tries the round's entries): a
    /// new holder needs its entry, and its entry's proof is run; with it, the hand-back holds though an entry added would
    /// not fail on its fault (the stand-in fails for "never-fails"), and tools/planted-faults.ps1 is never started.
    /// </summary>
    [Fact]
    public void A_new_holder_needs_its_entry_proved_by_a_run_and_an_entry_not_tried_is_handed_back()
    {
        using var folder = new TempFolder("hand-back-script");
        var (_, worktree) = Make(folder, ("docs/axKit/planted-faults.json", "{\n  \"about\": \"x\",\n  \"entries\": [\n  ]\n}\n"));
        Unit(folder, "ordinary", "tests/Some.Tests/");
        Write(worktree, "tests/Some.Tests/NewTests.cs", "namespace Some;\n\n[Trait(\"Holds\", \"procedure\")]\npublic sealed class NewTests\n{\n}\n");
        var report = folder.File("report.md", ReportWhole);

        var without = HandBack(folder, worktree, report);

        Assert.True(without.ExitCode == 1, without.Printed + without.Error);
        Assert.Contains("refused: faults: 1 thing(s) to mend: Some.Tests/NewTests holds procedure and has no entry", without.Printed);

        Write(worktree, "docs/axKit/planted-faults.json", "{\n  \"about\": \"x\",\n  \"entries\": [\n"
            + "    { \"rule\": \"procedure\", \"holder\": \"Some.Tests/NewTests\", \"proof\": \"not yet\", \"why\": \"a test\" }\n  ]\n}\n");

        var notYet = HandBack(folder, worktree, report);

        Assert.True(notYet.ExitCode == 1, notYet.Printed + notYet.Error);
        Assert.Contains("refused: faults: 1 thing(s) to mend: Some.Tests/NewTests holds procedure and its entry's proof is 'not yet'", notYet.Printed);

        Write(worktree, "docs/axKit/planted-faults.json", "{\n  \"about\": \"x\",\n  \"entries\": [\n"
            + "    { \"rule\": \"procedure\", \"holder\": \"Some.Tests/NewTests\", \"proof\": \"run\", \"fault\": [], \"expect\": \"A_test\" },\n"
            + "    { \"rule\": \"procedure\", \"holder\": \"tools/other.ps1\", \"proof\": \"run\", \"fault\": [], \"expect\": \"never-fails\" }\n  ]\n}\n");

        var with = HandBack(folder, worktree, report);

        Assert.True(with.ExitCode == 0, with.Printed + with.Error);
        Assert.Contains("ok: faults: 1 new holder(s), each with its entry; the entries are tried at the round's end", with.Printed);
        Assert.DoesNotContain("fault-1", with.Printed);
        Assert.False(File.Exists(Path.Combine(Records(folder), "worktree", "fault-1.txt")));
        Assert.False(File.Exists(Path.Combine(folder.Path, "planted-started.txt")));
        Assert.Equal("hand-back: ok", LastLine(with));
    }

    /// <summary>
    /// The per-change proofs left the hand-back (the maintainer's decision of 2026-12-28: mutation testing at each
    /// round's end in their place): a test class the work added, one case and no counterexample, with no proof written
    /// anywhere, is handed back, and no check of proofs, counterexamples or tried proofs runs.
    /// </summary>
    [Fact]
    public void A_test_method_added_is_handed_back_without_a_proof_or_a_counterexample()
    {
        using var folder = new TempFolder("hand-back-script");
        var (_, worktree) = Make(folder);
        Unit(folder, "ordinary", "tests/Some.Tests/");
        Write(worktree, "tests/Some.Tests/NewTests.cs", NewTestsHolding);
        var report = folder.File("report.md", ReportWhole);

        var result = HandBack(folder, worktree, report);

        Assert.True(result.ExitCode == 0, result.Printed + result.Error);
        Assert.Contains("ok: files: all 1 changed file(s)", result.Printed);
        Assert.DoesNotContain(": proofs", result.Printed);
        Assert.DoesNotContain(": counter:", result.Printed);
        Assert.Equal("hand-back: ok", LastLine(result));
    }

    /// <summary>
    /// The record keeps "tries": the hand-back runs of this worktree for this unit, this one included, 1 on the first,
    /// the earlier record's count plus one after; a record of the old form, without the field, counts 0 before this
    /// run; another unit's record starts again at 1.
    /// </summary>
    [Fact]
    public void The_record_counts_the_tries_of_this_worktree_for_this_unit()
    {
        using var folder = new TempFolder("hand-back-script");
        var (_, worktree) = Make(folder);
        Unit(folder, "ordinary", "src.txt");
        Write(worktree, "src.txt", "one\ntwo\n");
        var report = folder.File("report.md", ReportWhole);
        var path = Path.Combine(Records(folder), "worktree.json");

        var first = HandBack(folder, worktree, report);
        var firstTries = Record(folder).GetProperty("tries").GetInt32();
        var second = HandBack(folder, worktree, report);
        var secondTries = Record(folder).GetProperty("tries").GetInt32();
        var old = JsonNode.Parse(File.ReadAllText(path))!.AsObject();
        old.Remove("tries");
        File.WriteAllText(path, old.ToJsonString());
        var third = HandBack(folder, worktree, report);
        var thirdTries = Record(folder).GetProperty("tries").GetInt32();
        var other = JsonNode.Parse(File.ReadAllText(path))!.AsObject();
        other["unit"] = "another";
        other["tries"] = 7;
        File.WriteAllText(path, other.ToJsonString());
        var fourth = HandBack(folder, worktree, report);
        var fourthTries = Record(folder).GetProperty("tries").GetInt32();

        Assert.Equal("hand-back: ok", LastLine(first));
        Assert.Equal("hand-back: ok", LastLine(second));
        Assert.Equal("hand-back: ok", LastLine(third));
        Assert.Equal("hand-back: ok", LastLine(fourth));
        Assert.Equal(new[] { 1, 2, 1, 1 }, new[] { firstTries, secondTries, thirdTries, fourthTries });
        Assert.Equal("u", Record(folder).GetProperty("unit").GetString());
    }

    /// <summary>
    /// The table of the developers' documents is an entry list (the friction review of 2026-12-26: a unit adding a
    /// page under docs/axKit had to be widened by a test file): a unit need not name it, as it need not name owed.json;
    /// a file that is no entry list and not the unit's is still refused.
    /// </summary>
    [Fact]
    public void The_table_of_the_developers_documents_need_not_be_named_in_the_unit()
    {
        using var folder = new TempFolder("hand-back-script");
        var (_, worktree) = Make(folder, ("docs/axKit/developer-documents.json", "{\n  \"about\": \"x\",\n  \"entries\": [\n  ]\n}\n"));
        Unit(folder, "ordinary", "src.txt");
        Write(worktree, "src.txt", "one\ntwo\n");
        Write(worktree, "docs/axKit/developer-documents.json", "{\n  \"about\": \"x\",\n  \"entries\": [\n    { \"path\": \"docs/axKit/new.md\", \"why\": \"a test\" }\n  ]\n}\n");
        Write(worktree, "docs/axKit/other.json", "{}\n");
        var report = folder.File("report.md", ReportWhole);

        var result = HandBack(folder, worktree, report);

        Assert.True(result.ExitCode == 1, result.Printed + result.Error);
        Assert.Contains("refused: files: 1 changed file(s) not the unit's: docs/axKit/other.json;", result.Printed);
        Assert.DoesNotContain("developer-documents.json;", result.Printed);
    }

    /// <summary>
    /// A contributor's entry list is only added to (the maintainer's decision of 2026-12-27: no contributor changes or
    /// drops another unit's entry): an entry added after the last one, which gives that one its comma, is handed back;
    /// a line of the base changed or removed refuses the files check, naming the list and the line's start. A builder's
    /// hand-back (no mark), whose own tools change entries, and a list the unit's files name are not held to it.
    /// </summary>
    [Fact]
    public void An_entry_list_is_only_added_to_and_a_changed_or_removed_line_refuses()
    {
        const string Owed = "docs/axKit/owed.json";
        const string AtBase = "{\n  \"about\": \"x\",\n  \"owed\": [\n    \"hearing: one\",\n    \"hearing: two\"\n  ]\n}\n";
        using var folder = new TempFolder("hand-back-script");
        var (_, worktree) = Make(folder, (Owed, AtBase));
        Unit(folder, "ordinary", "src.txt");
        Write(worktree, "src.txt", "one\ntwo\n");
        Write(worktree, Owed, "{\n  \"about\": \"x\",\n  \"owed\": [\n    \"hearing: one\",\n    \"hearing: two\",\n    \"hearing: three\"\n  ]\n}\n");
        var report = folder.File("report.md", ReportWhole);
        string[] arguments = ["-Unit", "u", "-Report", report, "-UnitFolder", Path.Combine(folder.Path, "units"), "-RecordFolder", Records(folder)];

        var added = HandBackAs("agent-c", worktree, arguments);

        Write(worktree, Owed, "{\n  \"about\": \"x\",\n  \"owed\": [\n    \"hearing: one, changed\",\n    \"hearing: three\"\n  ]\n}\n");

        var changed = HandBackAs("agent-c", worktree, arguments);
        var byBuilder = HandBackAs(null, worktree, arguments);
        Unit(folder, "ordinary", "src.txt", Owed);
        var named = HandBackAs("agent-c", worktree, arguments);

        Assert.True(added.ExitCode == 0, added.Printed + added.Error);
        Assert.Contains("ok: files: all 2 changed file(s)", added.Printed);
        Assert.Equal("hand-back: ok", LastLine(added));
        Assert.True(changed.ExitCode == 1, changed.Printed + changed.Error);
        Assert.Contains("refused: files: 2 line(s) of an entry list changed or removed, where a unit only adds entries: "
            + "docs/axKit/owed.json: \"hearing: one\"; docs/axKit/owed.json: \"hearing: two\"; put each back", changed.Printed);
        Assert.DoesNotContain("hearing: three\"; ", changed.Printed);
        Assert.Equal("hand-back: refused, 1 to mend", LastLine(changed));
        Assert.True(byBuilder.ExitCode == 0, byBuilder.Printed + byBuilder.Error);
        Assert.DoesNotContain("line(s) of an entry list", byBuilder.Printed);
        Assert.True(named.ExitCode == 0, named.Printed + named.Error);
        Assert.DoesNotContain("line(s) of an entry list", named.Printed);
    }

    [Fact]
    public void Notes_over_the_limit_and_a_taken_script_number_are_refused_and_the_changed_scripts_are_played()
    {
        using var folder = new TempFolder("hand-back-script");
        var (_, worktree) = Make(folder, ("tests/scripts/axCalc/01-basics.txt", "goal: one\n"));
        Unit(folder, "ordinary", "tests/scripts/axCalc/*", "src/AxThing/CLAUDE.md");
        Write(worktree, "tests/scripts/axCalc/01-other.txt", "goal: two\n");
        Write(worktree, "src/AxThing/CLAUDE.md", new string('n', (32 * 1024) + 1));
        var report = folder.File("report.md", ReportWhole);

        var result = HandBack(folder, worktree, report);

        Assert.True(result.ExitCode == 1, result.Printed + result.Error);
        Assert.Contains("refused: notes: 1 notes file(s) over NotesTests' limit: src/AxThing/CLAUDE.md is 32769 bytes, at most 32768", result.Printed);
        Assert.Contains("refused: numbers: 1 window script number(s) taken: tests/scripts/axCalc/01-other.txt has the number 1, as tests/scripts/axCalc/01-basics.txt (here)", result.Printed);
        Assert.Contains(@"ok: lint: tools\lint-scripts.ps1 is not there yet", result.Printed);
        Assert.Contains(@"played tests\scripts\axCalc\01-other.txt", CheckOutput(folder, "play"));
        Assert.Equal("hand-back: refused, 2 to mend", LastLine(result));
    }

    [Fact]
    public void A_hand_back_without_its_unit_or_report_or_from_the_main_checkout_is_a_usage_error_and_takes_no_check_switch()
    {
        using var folder = new TempFolder("hand-back-script");
        var (repository, worktree) = Make(folder);
        var report = folder.File("report.md", ReportWhole);

        var noReport = HandBack(folder, worktree, "-Unit", "u");
        var fromMain = HandBack(folder, repository, report);

        Assert.Equal(2, noReport.ExitCode);
        Assert.Contains("Give the unit and the report", noReport.Printed);
        Assert.Equal(2, fromMain.ExitCode);
        Assert.Contains("is the main checkout", fromMain.Printed);
        Assert.False(File.Exists(Path.Combine(Records(folder), "worktree.json")));
        Assert.False(File.Exists(Path.Combine(Records(folder), "repository.json")));
        var script = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "tools", "hand-back.ps1"));
        var start = script.IndexOf("param(", StringComparison.Ordinal);
        var parameters = script[start..script.IndexOf("\n)", start, StringComparison.Ordinal)];
        Assert.DoesNotContain("$Check", parameters, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Backlog entries 41 and 46: a test line test.ps1 passed on the very state of the hand-back is taken as given, not
    /// run again, and its line says so; once a tracked file changes, or a file is staged, the worktree has another
    /// state, the record covers nothing, and the line runs.
    /// </summary>
    [Fact]
    public void A_test_line_that_passed_on_the_same_state_is_taken_as_given_and_runs_again_once_the_worktree_changed()
    {
        using var folder = new TempFolder("hand-back-script");
        var (_, worktree) = Make(folder, ("test.ps1", RecordingTestStandIn));
        Unit(folder, "ordinary", "src.txt");
        Write(worktree, "src.txt", "one\ntwo\n");
        var report = folder.File("report.md", ReportWhole);

        var first = HandBack(folder, worktree, report);
        var firstRun = CheckOutput(folder, "test-1");
        var second = HandBack(folder, worktree, report);
        var secondRun = CheckOutput(folder, "test-1");
        Write(worktree, "src.txt", "one\ntwo\nthree\n");
        var changed = HandBack(folder, worktree, report);
        var changedRun = CheckOutput(folder, "test-1");
        Assert.Equal(0, Git(worktree, "add", "src.txt").ExitCode);
        var staged = HandBack(folder, worktree, report);
        var stagedRun = CheckOutput(folder, "test-1");

        Assert.Equal("hand-back: ok", LastLine(first));
        Assert.Contains("ran Fake with OneTests+TwoTests", firstRun);
        Assert.DoesNotContain("taken as given", first.Printed);
        Assert.Equal("hand-back: ok", LastLine(second));
        Assert.Matches(@"ok: test-1: \.\\test\.ps1 Fake -Class OneTests, TwoTests passed at \S+ on this state, taken as given\.", second.Printed);
        Assert.DoesNotContain("ran Fake", secondRun);
        Assert.Contains("Not run here: test.ps1 passed on this state and head", secondRun);
        Assert.Equal("hand-back: ok", LastLine(changed));
        Assert.Contains("ran Fake with OneTests+TwoTests", changedRun);
        Assert.DoesNotContain("taken as given", changed.Printed);
        Assert.Equal("hand-back: ok", LastLine(staged));
        Assert.Contains("ran Fake with OneTests+TwoTests", stagedRun);
        Assert.DoesNotContain("taken as given", staged.Printed);
    }

    /// <summary>
    /// A record covers no more than its run ran: fewer classes than the line, another project, or the whole project
    /// without -All (a plain run leaves the slow classes out) cover nothing, and the line runs; the same classes or
    /// more, a run of every project, and the whole project with -All cover it. A record of another head or another
    /// state is not found (a clean worktree has the same state on every commit).
    /// </summary>
    [Fact]
    public void A_recorded_run_of_fewer_classes_another_project_or_without_the_slow_set_does_not_cover_the_line()
    {
        const string Cases = "$two = [pscustomobject]@{ project = 'Fake'; classes = @('OneTests', 'TwoTests'); all = $false }; "
            + "$one = [pscustomobject]@{ project = 'Fake'; classes = @('OneTests'); all = $false }; "
            + "$whole = [pscustomobject]@{ project = 'Fake'; classes = @(); all = $false }; "
            + "$wholeAll = [pscustomobject]@{ project = 'Fake'; classes = @(); all = $true }; "
            + "$every = [pscustomobject]@{ project = ''; classes = @('OneTests'); all = $false }; "
            + "$other = [pscustomobject]@{ project = 'Other'; classes = @('OneTests', 'TwoTests'); all = $true }; "
            + "@((Test-RunCovers $two 'Fake' @('OneTests', 'TwoTests')), (Test-RunCovers $two 'fake' @('TwoTests')), "
            + "(Test-RunCovers $whole 'Fake' @()), (Test-RunCovers $wholeAll 'Fake' @('OneTests')), (Test-RunCovers $every 'Fake' @('OneTests')), "
            + "(Test-RunCovers $one 'Fake' @('OneTests', 'TwoTests')), (Test-RunCovers $whole 'Fake' @('OneTests')), "
            + "(Test-RunCovers $other 'Fake' @('OneTests')), (Test-RunCovers $one 'Fake' @())) -join ' '";
        using var folder = new TempFolder("hand-back-script");
        var (_, worktree) = Make(folder, ("test.ps1", RecordingTestStandIn));
        Unit(folder, "ordinary", "src.txt");
        Write(worktree, "src.txt", "one\ntwo\n");
        var report = folder.File("report.md", ReportWhole);

        var covers = InPowerShell(worktree, Cases);
        var found = InPowerShell(worktree, $"$tree = '{worktree}'; $at = '{Records(folder)}'; "
            + "$state = Get-WorktreeState $tree; $head = Get-WorktreeHead $tree; "
            + "[void](Write-PassedRun $tree 'Fake' @('OneTests') $false $state $head $at); "
            + "@(($null -ne (Find-PassedRun $tree $state $head 'Fake' @('OneTests') $at)), "
            + "($null -ne (Find-PassedRun $tree $state 'another head' 'Fake' @('OneTests') $at)), "
            + "($null -ne (Find-PassedRun $tree 'another state' $head 'Fake' @('OneTests') $at))) -join ' '");
        var fewer = TestRun(worktree, "Fake", "-Class", "OneTests");
        var result = HandBack(folder, worktree, report);

        Assert.Equal("True True True True True False False False False", covers);
        Assert.Equal("True False False", found);
        Assert.True(fewer.ExitCode == 0, fewer.Printed + fewer.Error);
        Assert.Contains("\"OneTests\"", File.ReadAllText(Path.Combine(Passed(folder), "worktree.json")));
        Assert.Equal("hand-back: ok", LastLine(result));
        Assert.Contains("ran Fake with OneTests+TwoTests", CheckOutput(folder, "test-1"));
        Assert.DoesNotContain("taken as given", result.Printed);
    }

    /// <summary>
    /// A run that did not pass leaves no record: test.ps1 writes it in one place, after every exit of a run that failed,
    /// with the state taken before the run; and the writer writes nothing when the worktree changed under the run, while
    /// on a state that stayed it puts the run (state, head, project, classes, -All, time) first and keeps the newest.
    /// The order is read from test.ps1's text: an end of the script is a line, not a comment, with "throw", "exit (",
    /// "exit $variable" or "exit" and a number other than 0; an error that stops the script by its own (Stop) is not
    /// seen, and after the record only the run's last lines and "exit 0" stand.
    /// </summary>
    [Fact]
    public void A_failed_run_or_one_whose_worktree_changed_under_it_leaves_no_record()
    {
        var lines = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "test.ps1")).ReplaceLineEndings("\n").Split('\n');
        var code = lines.Select((text, at) => (Text: text, At: at)).Where(line => !line.Text.TrimStart().StartsWith('#')).ToList();
        var writes = code.Where(line => line.Text.Contains("Write-PassedRun", StringComparison.Ordinal)).Select(line => line.At).ToList();
        var failingExits = code.Where(line => Regex.IsMatch(line.Text, @"\bexit\s*(?:[1-9]\d*|\$\w+|\()|\bthrow\b")).Select(line => line.At).ToList();
        var stateTaken = code.FindIndex(line => line.Text.Contains("$passedState = Get-WorktreeState $root", StringComparison.Ordinal));
        var testsRun = code.FindIndex(line => line.Text.Contains("Invoke-OnOwnDesktop dotnet test", StringComparison.Ordinal));
        using var folder = new TempFolder("hand-back-script");
        var (_, worktree) = Make(folder);
        var passed = Passed(folder);
        var script = $"$tree = '{worktree}'; $at = '{Records(folder)}'; "
            + "$state = Get-WorktreeState $tree; $head = Get-WorktreeHead $tree; "
            + "[IO.File]::WriteAllText((Join-Path $tree 'src.txt'), 'changed under the run'); "
            + "$changed = Write-PassedRun $tree 'Fake' @('OneTests') $false $state $head $at; "
            + "$written = Test-Path -LiteralPath (Get-PassedRunPath $tree $at); "
            + "$now = Get-WorktreeState $tree; "
            + "$other = Write-PassedRun $tree 'Other' @() $false $now $head $at 2; "
            + "$third = Write-PassedRun $tree 'Third' @() $false $now $head $at 2; "
            + "$fake = Write-PassedRun $tree 'Fake' @('OneTests') $true $now $head $at 2; "
            + "@($changed, $written, $other, $third, $fake, $now) -join ' '";

        var said = InPowerShell(worktree, script).Split(' ');
        var runs = JsonDocument.Parse(File.ReadAllText(Path.Combine(passed, "worktree.json"))).RootElement.GetProperty("runs").EnumerateArray().ToList();

        Assert.Single(writes);
        Assert.NotEmpty(failingExits);
        Assert.All(failingExits, at => Assert.True(at < writes[0], $"test.ps1 line {at + 1} ends a run that did not pass after its record is written"));
        Assert.True(stateTaken >= 0 && testsRun >= 0 && code[stateTaken].At < code[testsRun].At, "test.ps1 takes the worktree's state before the tests run");
        Assert.Equal(new[] { "False", "False", "True", "True", "True" }, said.Take(5).ToArray());
        Assert.Equal(2, runs.Count);
        Assert.Equal("Fake", runs[0].GetProperty("project").GetString());
        Assert.Equal(said[5], runs[0].GetProperty("state").GetString());
        Assert.Equal(Git(worktree, "rev-parse", "HEAD").Printed.Trim(), runs[0].GetProperty("head").GetString());
        Assert.Equal(new[] { "OneTests" }, runs[0].GetProperty("classes").EnumerateArray().Select(word => word.GetString()).ToArray());
        Assert.True(runs[0].GetProperty("all").GetBoolean());
        Assert.False(string.IsNullOrEmpty(runs[0].GetProperty("at").GetString()));
        Assert.Equal("Third", runs[1].GetProperty("project").GetString());
        Assert.Empty(runs[1].GetProperty("classes").EnumerateArray());
    }

    /// <summary>
    /// Round-end mutants, backlog entry 66: a path with no folder (CLAUDE.md, README.md) is never a notes file though a
    /// rule names it as its top; a path under a notes folder is, whatever the case of its top; a file one folder under
    /// the top needs no folder rule to pass, and a folder rule needs a folder between the top and the file.
    /// </summary>
    [Fact]
    public void A_path_with_no_folder_is_no_notes_file_and_a_path_under_a_notes_folder_is()
    {
        const string Cases = "$rules = @([pscustomobject]@{ Top = 'CLAUDE.md'; Folder = ''; Pattern = '*.md' }, "
            + "[pscustomobject]@{ Top = 'README.md'; Folder = ''; Pattern = '*.md' }, "
            + "[pscustomobject]@{ Top = 'src'; Folder = ''; Pattern = 'CLAUDE.md' }, "
            + "[pscustomobject]@{ Top = 'docs'; Folder = 'notes*'; Pattern = '*.md' }); "
            + "@((Test-NotesPath 'CLAUDE.md' $rules), (Test-NotesPath 'README.md' $rules), "
            + "(Test-NotesPath 'src/AxThing/CLAUDE.md' $rules), (Test-NotesPath 'src/CLAUDE.md' $rules), "
            + "(Test-NotesPath 'docs/notes-a/x.md' $rules), (Test-NotesPath 'docs/x.md' $rules), "
            + "(Test-NotesPath 'docs/other/x.md' $rules), (Test-NotesPath 'src/AxThing/README.md' $rules), "
            + "(Test-NotesPath 'SRC/a/CLAUDE.md' $rules)) -join ' '";
        using var folder = new TempFolder("hand-back-script");
        var (_, worktree) = Make(folder);

        var said = InPowerShell(worktree, Cases);

        Assert.Equal("False False True True True False False False True", said);
    }

    /// <summary>
    /// A unit of class trust tries no planted fault either, and needs no entry over its files (until 2026-12-29 it
    /// tried each entry over them and was refused without one): the round's end tries the entries whose holder the
    /// round changed (tools/planted-faults.ps1 -Since). Entries added or changed, one of them over the unit's files, and
    /// a trust unit whose files no entry is over: each handed back, with nothing started.
    /// </summary>
    [Fact]
    public void A_trust_unit_tries_no_entry_and_needs_none_over_its_files()
    {
        const string Head = "{\n  \"about\": \"x\",\n  \"entries\": [\n";
        const string Tail = "  ]\n}\n";
        const string Faults = "docs/axKit/planted-faults.json";
        static string Entry(string holder, string file) =>
            "    { \"rule\": \"procedure\", \"holder\": \"" + holder + "\", \"proof\": \"run\", \"fault\": [{ \"file\": \"" + file + "\", \"find\": \"one\", \"put\": \"two\" }], \"expect\": \"never-fails\" }";
        var atBase = Head + Entry("tools/b.ps1", "untouched.txt") + ",\n" + Entry("tools/c.ps1", "src.txt") + "\n" + Tail;
        var now = Head + Entry("tools/a.ps1", "src.txt") + ",\n" + Entry("tools/b.ps1", "untouched.txt") + ",\n"
            + Entry("tools/c.ps1", "src.txt") + ",\n" + Entry("tools/d.ps1", "untouched.txt") + "\n" + Tail;
        using var folder = new TempFolder("hand-back-script");
        var (_, worktree) = Make(folder, (Faults, atBase));
        Write(worktree, "src.txt", "one\ntwo\n");
        Write(worktree, Faults, now);
        var report = folder.File("report.md", ReportWhole);

        Unit(folder, "trust", "src.txt");
        var over = HandBack(folder, worktree, report);
        Write(worktree, Faults, Head + Entry("tools/b.ps1", "untouched.txt") + "\n" + Tail);
        var none = HandBack(folder, worktree, report);

        Assert.True(over.ExitCode == 0, over.Printed + over.Error);
        Assert.Contains("ok: faults: 0 new holder(s), each with its entry", over.Printed);
        Assert.True(none.ExitCode == 0, none.Printed + none.Error);
        Assert.DoesNotContain("no entry of docs\\axKit\\planted-faults.json is over them", none.Printed);
        Assert.Equal("hand-back: ok", LastLine(none));
        Assert.False(File.Exists(Path.Combine(Records(folder), "worktree", "fault-1.txt")));
        Assert.False(File.Exists(Path.Combine(folder.Path, "planted-started.txt")));
    }

    /// <summary>
    /// Round-end mutants, backlog entry 68 (line 205 of hand-back.ps1): a list the base does not have at all is a new
    /// list, never named "its text at the base does not read" (that text is for a list the base has and git cannot
    /// read, which no test makes: a damaged object stops git diff first), and a contributor's hand-back with one new list
    /// and one list only added to is handed back.
    /// </summary>
    [Fact]
    public void A_list_the_base_does_not_have_is_new_and_never_one_whose_text_does_not_read()
    {
        const string Owed = "docs/axKit/owed.json";
        const string Quiet = "docs/axKit/quiet-keys.json";
        using var folder = new TempFolder("hand-back-script");
        var (_, worktree) = Make(folder, (Owed, "{\n  \"about\": \"x\",\n  \"owed\": [\n    \"hearing: one\"\n  ]\n}\n"));
        Unit(folder, "ordinary", "src.txt");
        Write(worktree, "src.txt", "one\ntwo\n");
        Write(worktree, Owed, "{\n  \"about\": \"x\",\n  \"owed\": [\n    \"hearing: one\",\n    \"hearing: two\"\n  ]\n}\n");
        Write(worktree, Quiet, "{\n  \"about\": \"x\"\n}\n");
        var report = folder.File("report.md", ReportWhole);
        string[] arguments = ["-Unit", "u", "-Report", report, "-UnitFolder", Path.Combine(folder.Path, "units"), "-RecordFolder", Records(folder)];

        var result = HandBackAs("agent-c", worktree, arguments);

        Assert.True(result.ExitCode == 0, result.Printed + result.Error);
        Assert.Equal("hand-back: ok", LastLine(result));
        Assert.Contains("ok: files: all 3 changed file(s)", result.Printed);
        Assert.DoesNotContain("does not read", result.Printed);
    }

    /// <summary>
    /// Reading 1 of 2026-12-28: a passed run is forged nowhere the guard does not keep. The runs are read from
    /// passed-runs under the hand-back records' folder alone (by default %TEMP%\axkit-work\hand-back\passed-runs, inside
    /// G17), the hand-back takes no folder of its own for them, and its record names the folder it read; Test-HandBack,
    /// the bring's gate, refuses a record of another folder, and passes one without the field (a hand-back from before,
    /// which read none).
    /// </summary>
    [Fact]
    public void Passed_runs_are_read_under_the_records_alone_and_a_record_of_another_folder_is_refused()
    {
        using var folder = new TempFolder("hand-back-script");
        var (_, worktree) = Make(folder);
        Unit(folder, "ordinary", "src.txt");
        Write(worktree, "src.txt", "one\ntwo\n");
        var report = folder.File("report.md", ReportWhole);
        var path = Path.Combine(Records(folder), "worktree.json");

        var result = HandBack(folder, worktree, report);
        var readFrom = Record(folder).GetProperty("passedRuns").GetString();
        var asWritten = TestHandBack(folder, worktree);
        var forged = JsonNode.Parse(File.ReadAllText(path))!.AsObject();
        forged["passedRuns"] = Path.Combine(folder.Path, "own");
        File.WriteAllText(path, forged.ToJsonString());
        var ofAnother = TestHandBack(folder, worktree);
        var old = JsonNode.Parse(File.ReadAllText(path))!.AsObject();
        old.Remove("passedRuns");
        File.WriteAllText(path, old.ToJsonString());
        var ofBefore = TestHandBack(folder, worktree);
        var byDefault = InPowerShell(worktree, "Get-PassedRunFolder");
        var script = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "tools", "hand-back.ps1"));
        var start = script.IndexOf("param(", StringComparison.Ordinal);
        var parameters = script[start..script.IndexOf("\n)", start, StringComparison.Ordinal)];

        Assert.Equal("hand-back: ok", LastLine(result));
        Assert.Equal(Passed(folder), readFrom);
        Assert.Equal("ok", asWritten);
        Assert.StartsWith("no: the hand-back read its passed test runs from " + Path.Combine(folder.Path, "own"), ofAnother);
        Assert.Equal("ok", ofBefore);
        Assert.Equal(Path.Combine(Path.GetTempPath(), "axkit-work", "hand-back", "passed-runs"), byDefault);
        Assert.DoesNotContain("Passed", parameters, StringComparison.OrdinalIgnoreCase);
    }
}
