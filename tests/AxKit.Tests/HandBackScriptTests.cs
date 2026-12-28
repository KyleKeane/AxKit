using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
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
    /// A stand-in for <c>tools/planted-faults.ps1 -Try</c>: says which holder; fails for the expect "never-fails"; and
    /// for <c>-Proofs</c> (what <c>tools/test-proofs.ps1 -Try</c> runs), says each proof's test, failing for the why
    /// "never-fails".
    /// </summary>
    private const string FaultsStandIn = """
        param([string]$Try = '', [string]$Proofs = '')
        if ($Proofs) {
            $all = @(([IO.File]::ReadAllText($Proofs) | ConvertFrom-Json).entries)
            $all | ForEach-Object { "tried proof $($_.test)" }
            if (@($all | Where-Object { "$($_.why)" -eq 'never-fails' }).Count -gt 0) { exit 1 }
            exit 0
        }
        $entry = [IO.File]::ReadAllText($Try) | ConvertFrom-Json
        "tried $($entry.holder)"
        if ("$($entry.expect)" -eq 'never-fails') { exit 1 }
        exit 0
        """;

    private const string EmptyProofs = "{\n  \"about\": \"x\",\n  \"entries\": [\n  ]\n}\n";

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

    /// <summary>The same class with its counterexample.</summary>
    private const string NewTestsWithCounterexample = """
        namespace Some;

        public sealed class NewTests
        {
            [Fact]
            public void Holds_one()
            {
                Assert.Equal(1, Count());
            }

            [Fact]
            public void Refuses_two()
            {
                Assert.NotEqual(2, Count());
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
        foreach (var script in new[] { "hand-back.ps1", "hand-back-record.ps1", "ordinal.ps1", "test-proofs.ps1" })
        {
            Write(repository, "tools/" + script, File.ReadAllText(Path.Combine(tools, script)));
        }

        Write(repository, "docs/axKit/test-proofs.json", EmptyProofs);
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

    /// <summary>What Test-HandBack says of the worktree: "ok", or "no: " and why.</summary>
    private static string TestHandBack(TempFolder folder, string worktree)
    {
        var tools = Path.Combine(worktree, "tools");
        var command = $". '{Path.Combine(tools, "ordinal.ps1")}'; . '{Path.Combine(tools, "hand-back-record.ps1")}'; "
            + $"$said = Test-HandBack '{worktree}' '{Records(folder)}'; if ($said.Ok) {{ 'ok' }} else {{ 'no: ' + $said.Why }}";
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-Command", command })
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "Test-HandBack did not end");
        return result.Printed.Trim();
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
        Assert.Equal(new[] { "unit", "files", "kept", "pages", "touches", "test-1", "lint", "play", "notes", "numbers", "faults", "proofs", "counter", "report", "state" }, ids);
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

    [Fact]
    public void A_new_holder_needs_its_entry_proved_by_a_run_and_each_new_entry_is_tried()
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
            + "    { \"rule\": \"procedure\", \"holder\": \"Some.Tests/NewTests\", \"proof\": \"run\", \"fault\": [], \"expect\": \"A_test\" },\n"
            + "    { \"rule\": \"procedure\", \"holder\": \"tools/other.ps1\", \"proof\": \"run\", \"fault\": [], \"expect\": \"never-fails\" }\n  ]\n}\n");

        var with = HandBack(folder, worktree, report);

        Assert.True(with.ExitCode == 1, with.Printed + with.Error);
        Assert.Contains("ok: faults: 2 planted fault(s) to try.", with.Printed);
        Assert.Contains("ok: fault-1: procedure / Some.Tests/NewTests failed on its planted fault", with.Printed);
        Assert.Contains("tried Some.Tests/NewTests", CheckOutput(folder, "fault-1"));
        Assert.Contains("refused: fault-2: procedure / tools/other.ps1 was not seen to fail", with.Printed);
        Assert.Equal("hand-back: refused, 1 to mend", LastLine(with));
    }

    /// <summary>
    /// Every test seen to fail (the rule tests-real): a test method the work added without its entry in
    /// test-proofs.json, and a class it extended with no counterexample, are refused, each named; with their entries and
    /// a refusing case, each new entry is tried (tools/test-proofs.ps1 -Try), and the table, an entry list, need not be
    /// named in the unit.
    /// </summary>
    [Fact]
    public void A_test_method_added_without_its_proof_or_its_counterexample_is_refused_and_its_proof_is_tried()
    {
        using var folder = new TempFolder("hand-back-script");
        var (_, worktree) = Make(folder);
        Unit(folder, "ordinary", "tests/Some.Tests/");
        Write(worktree, "tests/Some.Tests/NewTests.cs", NewTestsHolding);
        var report = folder.File("report.md", ReportWhole);

        var without = HandBack(folder, worktree, report);

        Write(worktree, "tests/Some.Tests/NewTests.cs", NewTestsWithCounterexample);
        Write(worktree, "docs/axKit/test-proofs.json", "{\n  \"about\": \"x\",\n  \"entries\": [\n"
            + "    { \"kind\": \"fixed\", \"test\": \"Some.Tests/NewTests.Holds_one\", \"fault\": [{ \"file\": \"src.txt\", \"find\": \"one\", \"put\": \"two\" }], \"why\": \"a count of two breaks it\" },\n"
            + "    { \"kind\": \"fixed\", \"test\": \"Some.Tests/NewTests.Refuses_two\", \"fault\": [{ \"file\": \"src.txt\", \"find\": \"one\", \"put\": \"two\\nthree\" }], \"why\": \"a count of three breaks it\" }\n  ]\n}\n");

        var with = HandBack(folder, worktree, report);

        Assert.True(without.ExitCode == 1, without.Printed + without.Error);
        Assert.Contains("refused: proofs: 1 test method(s) added or changed without a proof entry: Some.Tests/NewTests.Holds_one;", without.Printed);
        Assert.Contains("refused: counter: 1 thing(s) to mend: class Some.Tests/NewTests: none of its 1 new case(s) holds a counterexample", without.Printed);
        Assert.Equal("hand-back: refused, 2 to mend", LastLine(without));
        Assert.True(with.ExitCode == 0, with.Printed + with.Error);
        Assert.Contains("ok: files: all 2 changed file(s)", with.Printed);
        Assert.Contains("ok: proofs: 2 test method(s) added or changed, each named by an entry", with.Printed);
        Assert.Contains("ok: proofs-try: 2 test proof(s) planted in a copy", with.Printed);
        Assert.Contains("tried proof Some.Tests/NewTests.Refuses_two", CheckOutput(folder, "proofs-try"));
        Assert.Equal("hand-back: ok", LastLine(with));
    }

    /// <summary>The table of proofs for NewTestsWithCounterexample, the second entry's why as given ("never-fails" is the stand-in's test that holds on its fault).</summary>
    private static string ProofsFor(string secondWhy) =>
        "{\n  \"about\": \"x\",\n  \"entries\": [\n"
        + "    { \"kind\": \"fixed\", \"test\": \"Some.Tests/NewTests.Holds_one\", \"fault\": [{ \"file\": \"src.txt\", \"find\": \"one\", \"put\": \"two\" }], \"why\": \"a count of two breaks it\" },\n"
        + "    { \"kind\": \"fixed\", \"test\": \"Some.Tests/NewTests.Refuses_two\", \"fault\": [{ \"file\": \"src.txt\", \"find\": \"one\", \"put\": \"two\\nthree\" }], \"why\": \"" + secondWhy + "\" }\n  ]\n}\n";

    /// <summary>
    /// The proofs-try check refuses in two ways, each with its counterexample: a proof whose test does not fail on its
    /// fault ("not all proved"), and a table of proofs that does not read ("did not try"); the same work with a proof
    /// that fails on its fault, and a table that reads, passes.
    /// </summary>
    [Fact]
    public void A_proof_not_seen_to_fail_or_a_table_that_does_not_read_refuses_proofs_try()
    {
        using var folder = new TempFolder("hand-back-script");
        var (_, worktree) = Make(folder);
        Unit(folder, "ordinary", "tests/Some.Tests/");
        Write(worktree, "tests/Some.Tests/NewTests.cs", NewTestsWithCounterexample);
        var report = folder.File("report.md", ReportWhole);

        Write(worktree, "docs/axKit/test-proofs.json", ProofsFor("never-fails"));
        var notProved = HandBack(folder, worktree, report);
        Write(worktree, "docs/axKit/test-proofs.json", ProofsFor("a count of three breaks it"));
        var proved = HandBack(folder, worktree, report);
        Write(worktree, "docs/axKit/test-proofs.json", "{ not json\n");
        var unread = HandBack(folder, worktree, report);

        Assert.Contains("refused: proofs-try: 2 test proof(s) tried, not all proved (exit 1)", notProved.Printed);
        Assert.Contains("hand-back: refused", LastLine(notProved));
        Assert.Contains("ok: proofs-try: 2 test proof(s) planted in a copy", proved.Printed);
        Assert.Equal("hand-back: ok", LastLine(proved));
        Assert.Contains("refused: proofs-try: tools\\test-proofs.ps1 -TryNew did not try:", unread.Printed);
        Assert.Contains("does not read", unread.Printed);
        Assert.DoesNotContain("not all proved", unread.Printed);
        Assert.Contains("hand-back: refused", LastLine(unread));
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
}
