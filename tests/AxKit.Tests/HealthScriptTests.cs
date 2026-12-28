using System.Diagnostics;
using System.Text.Json.Nodes;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// <c>tools/health.ps1</c>, the line of health numbers written for every push, run by Windows PowerShell against a
/// planted repository and a planted management folder in temporary folders (never the real ones): one line a commit, the
/// same commit never twice, a source that is missing leaves its number out, the table has a row for each number, and the
/// summary is ok unless a rule or a security rule lost its holder.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "procedure")]
public sealed class HealthScriptTests
{
    private static ProcessResult Run(string program, IEnumerable<string> arguments)
    {
        var start = new ProcessStartInfo(program);
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, $"{program} did not end");
        return result;
    }

    private static ProcessResult Git(string repository, params string[] arguments) =>
        Run("git", new[] { "-C", repository, "-c", "user.name=tester", "-c", "user.email=tester", "-c", "commit.gpgsign=false" }.Concat(arguments));

    /// <summary>The outputs folder a run is given when the test names none: one that is not there (a name inside the planted repository that is never made), so that the real one is never read.</summary>
    private static string NoOutputs(string repository) => Path.Combine(repository, "no-outputs-folder");

    private static ProcessResult Health(string repository, string management, params string[] arguments) =>
        Run(SystemPrograms.PowerShell, new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(SourceTexts.RepositoryRoot(), "tools", "health.ps1"), "-Root", repository, "-Management", management }
            .Concat(arguments.Contains("-Outputs") ? [] : ["-Outputs", NoOutputs(repository)]).Concat(arguments));

    /// <summary>A repository with one commit: a test file of two facts and a theory, a source file of three lines, a script.</summary>
    private static void Plant(TempFolder repository)
    {
        repository.File("tests/Sample.cs", "public class Sample\n{\n    [Fact]\n    public void A() { }\n\n    [Theory]\n    public void B() { }\n\n    [Fact(Skip = \"x\")]\n    public void C() { }\n}\n");
        repository.File("tests/scripts/app/one.txt", "# Goal: x\n");
        repository.File("src/Big.cs", "a\nb\nc\n");
        repository.File("src/obj/Generated.cs", "not\ncounted\n");
        repository.File("tools/one.ps1", "# one\n");
        Assert.Equal(0, Git(repository.Path, "init", "-q").ExitCode);
        Commit(repository.Path, "The first commit");
    }

    private static string Commit(string repository, string message)
    {
        Assert.Equal(0, Git(repository, "add", "-A").ExitCode);
        Assert.Equal(0, Git(repository, "commit", "-q", "--allow-empty", "-m", message).ExitCode);
        return Git(repository, "rev-parse", "--short=8", "HEAD").Printed.Trim();
    }

    private static string[] LinesOf(TempFolder management) =>
        File.ReadAllLines(Path.Combine(management.Path, "health", "health.jsonl"));

    [Fact]
    public void A_line_is_written_once_for_a_commit_in_a_fixed_order_and_a_source_that_is_missing_leaves_its_number_out()
    {
        using var repository = new TempFolder("health-repository");
        using var management = new TempFolder("health-management");
        Plant(repository);
        var first = Git(repository.Path, "rev-parse", "--short=8", "HEAD").Printed.Trim();

        var written = Health(repository.Path, management.Path, "-Write");
        Assert.Equal(0, written.ExitCode);
        Assert.Contains($"Health: line of {first} written.", written.Output, StringComparison.Ordinal);
        // The same commit again replaces its line.
        Assert.Equal(0, Health(repository.Path, management.Path, "-Write").ExitCode);
        var lines = LinesOf(management);
        Assert.Single(lines);

        var bytes = File.ReadAllBytes(Path.Combine(management.Path, "health", "health.jsonl"));
        Assert.NotEqual(0xEF, bytes[0]);
        Assert.StartsWith($"{{\"commit\":\"{first}\",\"date\":\"", lines[0], StringComparison.Ordinal);
        Assert.Contains("\"tests\":3,\"testClasses\":1,\"windowScripts\":1,", lines[0], StringComparison.Ordinal);
        Assert.True(lines[0].Contains("\"sourceLines\":3,\"largestFile\":\"src/Big.cs\",\"largestFileLines\":3,\"toolLines\":1,\"oneUseScripts\":0}", StringComparison.Ordinal), lines[0]);
        Assert.DoesNotContain("\"builtByHand\"", lines[0], StringComparison.Ordinal);
        Assert.DoesNotContain("\"appsReplaced\"", lines[0], StringComparison.Ordinal);
        // The planted repository has no goal counts, no security record, no components, no owed.ps1: left out, never 0, and named.
        Assert.DoesNotContain("\"nvdaScripts\"", lines[0], StringComparison.Ordinal);
        Assert.DoesNotContain("\"goals\"", lines[0], StringComparison.Ordinal);
        Assert.DoesNotContain("\"owed\"", lines[0], StringComparison.Ordinal);
        Assert.DoesNotContain("\"securityRules\"", lines[0], StringComparison.Ordinal);
        Assert.DoesNotContain("\"apps\"", lines[0], StringComparison.Ordinal);
        Assert.Contains("left out of the line", written.Error, StringComparison.Ordinal);
        Assert.Contains("securityRules", written.Error, StringComparison.Ordinal);

        // A second commit makes a second line, the first untouched.
        repository.File("src/Big.cs", "a\nb\nc\nd\n");
        var second = Commit(repository.Path, "The second commit");
        Assert.Equal(0, Health(repository.Path, management.Path, "-Write").ExitCode);
        var both = LinesOf(management);
        Assert.Equal(2, both.Length);
        Assert.Equal(lines[0], both[0]);
        Assert.StartsWith($"{{\"commit\":\"{second}\"", both[1], StringComparison.Ordinal);
        Assert.Contains("\"sourceLines\":4,", both[1], StringComparison.Ordinal);
    }

    /// <summary>The page of <c>components.ps1 -Shape</c> in the planted repository: two apps, their window projects and the two shared ones.</summary>
    private const string ShapeStub = """
        param([switch]$Shape)
        Write-Output '## Projects'
        Write-Output '- AxOne: 3 files, 120 lines'
        Write-Output '- AxOne.Core: 2 files, 999 lines'
        Write-Output '- AxTwo: 1 files, 80 lines'
        Write-Output '- AxKit.Core: 4 files, 700 lines'
        Write-Output '- AxKit.Forms: 5 files, 300 lines'
        Write-Output '- AxKit: 1 files, 10 lines'
        Write-Output '## The apps'
        Write-Output '- axOne: navigator; OneForm > ItemForm > AxKitForm > Form; replaces 4 members.'
        Write-Output '- axTwo: editor; no window class of its own; replaces 2 members.'
        """;

    [Fact]
    public void The_numbers_of_drift_are_read_from_the_shape_page_the_components_file_and_the_outputs_folder()
    {
        using var repository = new TempFolder("health-repository");
        using var management = new TempFolder("health-management");
        using var outputs = new TempFolder("health-outputs");
        Plant(repository);
        repository.File("tools/components.ps1", ShapeStub);
        repository.File("docs/axKit/components.json", """
            { "apps": [ { "app": "axOne" }, { "app": "axTwo" } ],
              "built by hand": [ { "file": "AxOne/A.cs", "line": "Controls.Add(x);", "why": "a" }, { "file": "AxTwo/B.cs", "line": "new Panel()", "why": "b" } ] }
            """);
        Assert.Equal(0, Git(repository.Path, "add", "-A").ExitCode);
        Assert.Equal(0, Git(repository.Path, "commit", "-q", "-m", "Shape and components").ExitCode);
        // The newest tag is made now: a script of the outputs folder older than it does not count, newer ones do, other files never.
        Assert.Equal(0, Git(repository.Path, "tag", "v1.0.0").ExitCode);
        var old = outputs.File("old.ps1", "# old\n");
        File.SetLastWriteTime(old, new DateTime(2020, 1, 1));
        outputs.File("fresh.ps1", "# fresh\n");
        File.SetLastWriteTime(Path.Combine(outputs.Path, "fresh.ps1"), DateTime.Now.AddMinutes(5));
        outputs.File("notes.txt", "x\n");
        outputs.File("sub/inside.ps1", "# below the folder\n");

        var written = Health(repository.Path, management.Path, "-Write", "-Outputs", outputs.Path);
        Assert.Equal(0, written.ExitCode);
        var line = LinesOf(management).Single();
        Assert.Contains("\"apps\":2,\"appsReplaced\":6,\"appWindowLines\":200,\"sharedLines\":1000,\"builtByHand\":2,\"oneUseScripts\":1}", line, StringComparison.Ordinal);
    }

    [Fact]
    public void The_seconds_of_the_newest_push_check_that_passed_are_read_from_the_log_of_times_and_left_out_without_one()
    {
        using var repository = new TempFolder("health-repository");
        using var management = new TempFolder("health-management");
        Plant(repository);
        var without = Health(repository.Path, management.Path, "-Write");
        Assert.Equal(0, without.ExitCode);
        Assert.DoesNotContain("pushSeconds", LinesOf(management)[0], StringComparison.Ordinal);
        Assert.Contains("pushSeconds", without.Error, StringComparison.Ordinal);

        management.File(".process/times.jsonl", string.Join('\n',
            "{\"kind\":\"push\",\"what\":\"push check\",\"started\":\"2026-12-21T10:00:00+01:00\",\"seconds\":40,\"waited\":0,\"passed\":true}",
            "{\"kind\":\"test\",\"what\":\"axKit\",\"started\":\"2026-12-21T10:01:00+01:00\",\"seconds\":999,\"waited\":0,\"passed\":true}",
            "{\"kind\":\"push\",\"what\":\"push check\",\"started\":\"2026-12-21T10:02:00+01:00\",\"seconds\":55,\"waited\":0,\"passed\":true}",
            "{\"kind\":\"push\",\"what\":\"push check\",\"started\":\"2026-12-21T10:03:00+01:00\",\"seconds\":3,\"waited\":0,\"passed\":false}") + "\n");
        Assert.Equal(0, Health(repository.Path, management.Path, "-Write").ExitCode);
        Assert.EndsWith("\"oneUseScripts\":0,\"pushSeconds\":55}", LinesOf(management).Single(), StringComparison.Ordinal);
    }

    [Fact]
    public void The_summary_says_a_rise_of_drift_and_the_lines_of_both_kinds_of_project_and_calls_nothing_of_them_a_fault()
    {
        using var repository = new TempFolder("health-repository");
        using var management = new TempFolder("health-management");
        Plant(repository);
        var released = Git(repository.Path, "rev-parse", "--short=8", "HEAD").Printed.Trim();
        Assert.Equal(0, Git(repository.Path, "tag", "v1.0.0").ExitCode);
        Commit(repository.Path, "After the release");

        string Line(string commit, int replaced, int windows, int shared, int byHand, int oneUse) =>
            $"{{\"commit\":\"{commit}\",\"date\":\"2026-12-18T00:00:00+00:00\",\"owed\":1,\"appsReplaced\":{replaced},\"appWindowLines\":{windows},\"sharedLines\":{shared},\"builtByHand\":{byHand},\"oneUseScripts\":{oneUse}}}";
        var file = Path.Combine(management.Path, "health", "health.jsonl");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        // Replaced members rose by one of fifty (under a tenth: still said), by-hand places fell, lines of both kinds changed, one script.
        File.WriteAllLines(file, [Line(released, 50, 1000, 100, 6, 0), Line("11111111", 51, 1020, 500, 5, 2)]);
        var rose = Health(repository.Path, management.Path, "-Summary");
        Assert.Equal(0, rose.ExitCode);
        var said = rose.Output!.Trim();
        Assert.Contains("appsReplaced 51 (+1, rose)", said, StringComparison.Ordinal);
        Assert.Contains("oneUseScripts 2 (+2, rose)", said, StringComparison.Ordinal);
        Assert.Contains("appWindowLines 1020 (+20)", said, StringComparison.Ordinal);
        Assert.Contains("sharedLines 500 (+400)", said, StringComparison.Ordinal);
        Assert.DoesNotContain("builtByHand", said, StringComparison.Ordinal);
        Assert.EndsWith("ok", said, StringComparison.Ordinal);

        // A line of an earlier time without the numbers still reads: nothing is compared, and nothing is said.
        File.WriteAllLines(file, ["{\"commit\":\"" + released + "\",\"date\":\"2026-12-18T00:00:00+00:00\",\"owed\":1}", Line("11111111", 51, 1020, 500, 5, 2)]);
        var earlier = Health(repository.Path, management.Path, "-Summary");
        Assert.Equal(0, earlier.ExitCode);
        Assert.DoesNotContain("appsReplaced", earlier.Output, StringComparison.Ordinal);
        Assert.EndsWith("ok", earlier.Output!.Trim(), StringComparison.Ordinal);
    }

    [Fact]
    public void The_table_has_a_row_for_each_number_with_the_change_and_a_missing_management_folder_never_fails()
    {
        using var repository = new TempFolder("health-repository");
        using var management = new TempFolder("health-management");
        Plant(repository);
        Assert.Equal(0, Health(repository.Path, management.Path, "-Write").ExitCode);
        repository.File("tests/Sample.cs", File.ReadAllText(Path.Combine(repository.Path, "tests", "Sample.cs")) + "\n    [Fact]\n    public void D() { }\n");
        var second = Commit(repository.Path, "The second commit");
        Assert.Equal(0, Health(repository.Path, management.Path, "-Write").ExitCode);

        var table = Health(repository.Path, management.Path);
        Assert.Equal(0, table.ExitCode);
        var rows = table.Output!.ReplaceLineEndings("\n").Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Contains(rows, row => row.StartsWith("commit: ", StringComparison.Ordinal) && row.EndsWith(second, StringComparison.Ordinal));
        Assert.Contains("tests: 3, 4; +1", rows);
        Assert.Contains("testClasses: 1, 1", rows);
        Assert.Single(rows, row => row.StartsWith("tests: ", StringComparison.Ordinal));
        Assert.Contains(rows, row => row.StartsWith("largestFile: src/Big.cs", StringComparison.Ordinal));
        Assert.DoesNotContain(rows, row => row.StartsWith("goals", StringComparison.Ordinal));
        Assert.DoesNotContain(rows, row => row.Contains('+') && row.StartsWith("testClasses", StringComparison.Ordinal));

        var last = Health(repository.Path, management.Path, "-Last", "1");
        Assert.DoesNotContain("tests: 3", last.Output, StringComparison.Ordinal);

        var missing = Path.Combine(management.Path, "nowhere");
        var none = Health(repository.Path, missing, "-Write");
        Assert.Equal(0, none.ExitCode);
        Assert.Contains("not beside this one", none.Output, StringComparison.Ordinal);
        Assert.False(Directory.Exists(missing));
    }

    // ---- the swarm's health (-Swarm, -Alarms): made-up rounds in a temporary folder of the shape -From reads ----

    /// <summary>One round of a planted swarm: its units (the first FirstTry of them hold at the first call, the others at the second), the flags, readers' Highs (none given: no reading), backlog entries opened, pushes (the last Red of them red), the coordinator's faults and the minutes of each unit's hand_back call (none given: no call in the usage log).</summary>
    private sealed record Round(int Number, int Units, int FirstTry, int Flags = 0, int? High = null, int Opened = 0, int Pushes = 0, int Red = 0, int Faults = 0, double? Minutes = null, int Settled = 0);

    private static string PlantSwarm(TempFolder folder, string stamp, params Round[] rounds)
    {
        var from = Path.Combine(folder.Path, "swarm-" + stamp);
        foreach (var part in new[] { "units", "hand-back", "reports", "reflection" }) { Directory.CreateDirectory(Path.Combine(from, part)); }
        var start = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
        var readings = new List<string>();
        var backlog = new List<string>();
        var pushes = new List<string>();
        var faults = new List<string>();
        var usage = new List<string>();
        var settled = new List<string>();
        foreach (var round in rounds)
        {
            var at = start.AddDays(round.Number);
            for (var number = 0; number < round.Units; number++)
            {
                var unit = $"u{round.Number}-{number}";
                var worktree = $"contrib-r{round.Number}-{number}";
                File.WriteAllText(Path.Combine(from, "units", unit + ".json"), new JsonObject { ["unit"] = unit, ["round"] = round.Number }.ToJsonString());
                File.WriteAllText(Path.Combine(from, "hand-back", worktree + ".json"), new JsonObject { ["unit"] = unit, ["worktree"] = worktree, ["at"] = at.ToString("o"), ["verdict"] = "ok", ["tries"] = number < round.FirstTry ? 1 : 2 }.ToJsonString());
                File.WriteAllLines(Path.Combine(from, "reports", unit + ".frictions.jsonl"), Enumerable.Range(0, number == 0 ? round.Flags : 0).Select(n => new JsonObject { ["time"] = at.ToString("o"), ["unit"] = unit, ["kind"] = "awkward", ["words"] = "w" + n }.ToJsonString()));
                if (round.Minutes is double minutes)
                {
                    usage.Add(new JsonObject { ["time"] = at.ToString("o"), ["server"] = "dev", ["tool"] = "hand_back", ["agent"] = "c", ["unit"] = unit, ["ms"] = (long)(minutes * 60000), ["exit"] = 0, ["error"] = false }.ToJsonString());
                }
            }

            if (round.High is int high) { readings.Add(new JsonObject { ["time"] = at.ToString("o"), ["unit"] = $"u{round.Number}-0", ["reading"] = "reader-1", ["high"] = high, ["normal"] = 0, ["low"] = 0, ["toMain"] = 0 }.ToJsonString()); }
            backlog.AddRange(Enumerable.Range(0, round.Opened).Select(n => new JsonObject { ["time"] = at.AddHours(1).ToString("o"), ["n"] = n }.ToJsonString()));
            settled.AddRange(Enumerable.Range(0, round.Settled).Select(_ => new JsonObject { ["time"] = at.AddHours(1).ToString("o"), ["n"] = 100 + settled.Count, ["commit"] = "c" }.ToJsonString()));
            for (var push = 0; push < round.Pushes; push++)
            {
                var red = push >= round.Pushes - round.Red;
                // The last red push of a round is a success on a second attempt; the others of the red ones failed.
                var second = red && push == round.Pushes - 1;
                pushes.Add(new JsonObject { ["time"] = at.AddHours(2).AddMinutes(push).ToString("o"), ["sha"] = "abc" + push, ["conclusion"] = red && !second ? "failure" : "success", ["attempt"] = second ? 2 : 1 }.ToJsonString());
            }

            faults.AddRange(Enumerable.Range(0, round.Faults).Select(n => new JsonObject { ["time"] = at.AddHours(3).ToString("o"), ["kind"] = "awkward", ["words"] = "slip" + n }.ToJsonString()));
        }

        File.WriteAllLines(Path.Combine(from, "reflection", "readings.jsonl"), readings);
        File.WriteAllLines(Path.Combine(from, "reflection", "backlog.jsonl"), backlog);
        File.WriteAllLines(Path.Combine(from, "reflection", "backlog-settled.jsonl"), settled);
        File.WriteAllLines(Path.Combine(from, "usage-dev-mcp.jsonl"), usage);
        File.WriteAllLines(Path.Combine(from, "pushes.jsonl"), pushes);
        File.WriteAllLines(Path.Combine(from, "reports", "coordinator-1226.frictions.jsonl"), faults);
        return from;
    }

    private static ProcessResult Swarm(params string[] arguments) =>
        Run(SystemPrograms.PowerShell, new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(SourceTexts.RepositoryRoot(), "tools", "health.ps1") }.Concat(arguments));

    private static string[] SwarmLines(ProcessResult result) => (result.Output ?? string.Empty).ReplaceLineEndings("\n").Split('\n', StringSplitOptions.RemoveEmptyEntries);

    private static string Indicator(string[] lines, string id) => lines.Single(line => line.StartsWith("- " + id + ":", StringComparison.Ordinal));

    /// <summary>Rounds of one unit each holding a reader's High count, to chart the c chart against the rules.</summary>
    private static Round[] Highs(params int[] highs) =>
        highs.Select((high, at) => new Round(at + 1, 1, 1, High: high)).ToArray();

    [Fact]
    public void A_p_chart_of_first_tries_has_its_worked_center_and_limits_and_fewer_rounds_than_the_minimum_say_too_few()
    {
        using var folder = new TempFolder("health-swarm");
        var from = PlantSwarm(folder, "p", new Round(1, 3, 1), new Round(2, 2, 2), new Round(3, 4, 4));
        var result = Swarm("-Swarm", "-From", from);
        Assert.Equal(0, result.ExitCode);
        var lines = SwarmLines(result);
        Assert.Equal("# The swarm's health", lines[0]);
        Assert.Equal("- first-try: last 1 (round 3); center 0.78 as the fixed point; limits 0.15 to 1 as the basin; rolling 0.78; trend none (too few rounds); alarms: none", Indicator(lines, "first-try"));
        Assert.Equal("Alarms: 0", lines[^1]);
        Assert.Contains(lines, line => line.StartsWith("- red-builds:", StringComparison.Ordinal));
        Assert.Equal(8, lines.Count(line => line.StartsWith("- ", StringComparison.Ordinal)));
    }

    [Fact]
    public void The_Mann_Kendall_trend_of_four_rounds_is_none_and_of_five_is_rising_with_no_correction_for_ties()
    {
        using var folder = new TempFolder("health-swarm");
        var four = SwarmLines(Swarm("-Swarm", "-From", PlantSwarm(folder, "four", new Round(1, 5, 1), new Round(2, 5, 2), new Round(3, 5, 3), new Round(4, 5, 4))));
        Assert.Contains("trend none (Z 1.7);", Indicator(four, "first-try"), StringComparison.Ordinal);
        var five = SwarmLines(Swarm("-Swarm", "-From", PlantSwarm(folder, "five", new Round(1, 5, 1), new Round(2, 5, 2), new Round(3, 5, 3), new Round(4, 5, 4), new Round(5, 5, 5))));
        Assert.Contains("trend rising (Z 2.2);", Indicator(five, "first-try"), StringComparison.Ordinal);
        // The refused tries fall as the first tries rise: a falling trend, which is good for them.
        Assert.Contains("trend falling (Z -2.2);", Indicator(five, "refused-tries-per-unit"), StringComparison.Ordinal);
    }

    [Fact]
    public void A_last_round_beyond_the_lower_limit_of_first_try_raises_the_alarm_and_one_beyond_the_upper_limit_raises_none()
    {
        using var folder = new TempFolder("health-swarm");
        var low = PlantSwarm(folder, "low", new Round(1, 10, 9), new Round(2, 10, 9), new Round(3, 10, 9), new Round(4, 10, 9), new Round(5, 10, 9), new Round(6, 10, 0));
        var printed = SwarmLines(Swarm("-Swarm", "-From", low));
        Assert.EndsWith("alarms: the last point is beyond a limit", Indicator(printed, "first-try"), StringComparison.Ordinal);
        var one = Swarm("-Alarms", "-From", low);
        Assert.Equal(0, one.ExitCode);
        var said = SwarmLines(one);
        Assert.Single(said);
        // The two rule alarms come first; the cusum alarms of the same two indicators join after them.
        Assert.StartsWith("Health: 4 alarm(s): first-try the last point is beyond a limit; ", said[0], StringComparison.Ordinal);
        Assert.Contains("first-try cusum: a shift on the bad side", said[0], StringComparison.Ordinal);

        var high = PlantSwarm(folder, "high", new Round(1, 10, 5), new Round(2, 10, 5), new Round(3, 10, 5), new Round(4, 10, 5), new Round(5, 10, 5), new Round(6, 10, 10));
        Assert.EndsWith("alarms: none", Indicator(SwarmLines(Swarm("-Swarm", "-From", high)), "first-try"), StringComparison.Ordinal);
        Assert.Equal("Health: no alarm", Assert.Single(SwarmLines(Swarm("-Alarms", "-From", high))));
    }

    [Fact]
    public void The_u_c_individuals_and_p_charts_have_their_limits_by_their_own_formulas()
    {
        using var folder = new TempFolder("health-swarm");
        var from = PlantSwarm(folder, "charts",
            new Round(1, 2, 2, Flags: 0, High: 1, Opened: 1, Pushes: 2, Faults: 1), new Round(2, 2, 2, Flags: 0, High: 1, Opened: 1, Pushes: 2, Faults: 1),
            new Round(3, 2, 2, Flags: 0, High: 1, Opened: 1, Pushes: 2, Faults: 1), new Round(4, 2, 2, Flags: 0, High: 1, Opened: 1, Pushes: 2, Faults: 1),
            new Round(5, 2, 2, Flags: 6, High: 9, Opened: 1, Pushes: 2, Red: 2, Faults: 4));
        var lines = SwarmLines(Swarm("-Swarm", "-From", from));
        Assert.StartsWith("- flags-per-unit: last 3 (round 5); center 0.6 as the fixed point; limits 0 to 2.24 as the basin; rolling 1;", Indicator(lines, "flags-per-unit"), StringComparison.Ordinal);
        Assert.StartsWith("- reader-highs: last 9 (round 5); center 2.6 as the fixed point; limits 0 to 7.44 as the basin; rolling 3.67;", Indicator(lines, "reader-highs"), StringComparison.Ordinal);
        Assert.Equal("- backlog-open: last 5 (round 5); center 3 as the fixed point; limits 0.34 to 5.66 as the basin; rolling 4; trend rising (Z 2.2); alarms: none", Indicator(lines, "backlog-open"));
        Assert.StartsWith("- red-builds: last 1 (round 5); center 0.2 as the fixed point; limits 0 to 1 as the basin; rolling 0.33;", Indicator(lines, "red-builds"), StringComparison.Ordinal);
        Assert.StartsWith("- coordinator-faults: last 4 (round 5); center 1.6 as the fixed point; limits 0 to 5.39 as the basin;", Indicator(lines, "coordinator-faults"), StringComparison.Ordinal);
    }

    [Fact]
    public void The_median_minutes_of_the_hand_back_calls_are_charted_as_individuals()
    {
        using var folder = new TempFolder("health-swarm");
        var from = PlantSwarm(folder, "minutes", new Round(1, 1, 1, Minutes: 1), new Round(2, 1, 1, Minutes: 2), new Round(3, 1, 1, Minutes: 3), new Round(4, 1, 1, Minutes: 4));
        var lines = SwarmLines(Swarm("-Swarm", "-From", from));
        Assert.StartsWith("- hand-back-minutes: last 4 (round 4); center 2.5 as the fixed point; limits -0.16 to 5.16 as the basin; rolling 3; trend none (Z 1.7);", Indicator(lines, "hand-back-minutes"), StringComparison.Ordinal);
    }

    [Fact]
    public void Each_early_warning_rule_fires_alone_on_its_own_series_of_readers_Highs()
    {
        using var folder = new TempFolder("health-swarm");
        string Alarmed(string stamp, params int[] highs) => string.Join('\n', SwarmLines(Swarm("-Alarms", "-From", PlantSwarm(folder, stamp, Highs(highs)))));

        // Two of the last three beyond two thirds of the way to the upper limit (mean 4, limit 10, two thirds at 8), none beyond the limit.
        Assert.Equal("Health: 1 alarm(s): reader-highs two of the last three are beyond two thirds of the way to a limit", Alarmed("two", 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 9, 9));
        // The last seven above the mean, none far from it.
        Assert.Equal("Health: 1 alarm(s): reader-highs the last seven are on the bad side of the center", Alarmed("seven", 1, 1, 1, 1, 1, 3, 3, 3, 3, 3, 3, 3));
        // The last six each worse than the one before, all under the mean but the first of the seven.
        Assert.Equal("Health: 1 alarm(s): reader-highs the last six are each worse than the one before", Alarmed("six", 10, 10, 10, 10, 10, 10, 1, 2, 3, 4, 5, 6));
        // A point beyond a limit.
        Assert.StartsWith("Health: 2 alarm(s): reader-highs the last point is beyond a limit", Alarmed("one",1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 30));
        // The same rise of the good side raises nothing: the first tries of a rising series are no alarm, and a fall of the Highs to nought is none.
        Assert.Equal("Health: no alarm", Alarmed("none", 6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 0));
    }

    [Fact]
    public void A_source_that_cannot_be_read_ends_with_1_and_a_wrong_use_with_2_and_the_alarms_never_change_the_exit_code()
    {
        using var folder = new TempFolder("health-swarm");
        var from = PlantSwarm(folder, "missing", new Round(1, 1, 1));
        File.Delete(Path.Combine(from, "pushes.jsonl"));
        var missing = Swarm("-Swarm", "-From", from);
        Assert.Equal(1, missing.ExitCode);
        Assert.Contains("cannot read the source", missing.Output, StringComparison.Ordinal);
        Assert.Equal(2, Swarm("-Swarm", "-Write", "-From", from).ExitCode);
        Assert.Equal(1, Swarm("-Swarm", "-From", from, "-Table", Path.Combine(folder.Path, "nowhere.json")).ExitCode);
    }

    // ---- the methods: the arithmetic of tools/pilot-records.ps1 on worked series, and the page that prints them ----

    /// <summary>The lines a PowerShell expression prints after tools/pilot-records.ps1 is dot-sourced (the functions only; no file is read).</summary>
    private static string[] Arithmetic(string expression)
    {
        var script = Path.Combine(SourceTexts.RepositoryRoot(), "tools", "pilot-records.ps1");
        var result = Run(SystemPrograms.PowerShell, new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-Command", ". '" + script + "'; " + expression });
        Assert.Equal(0, result.ExitCode);
        return (result.Output ?? string.Empty).ReplaceLineEndings("\n").Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => line.Trim()).ToArray();
    }

    [Fact]
    public void The_cusum_of_the_worked_example_has_its_sums_its_alarm_on_the_bad_side_and_none_on_the_good_side()
    {
        var bad = Arithmetic("$c = Get-Cusum @(0,0,1,1,1,1,1) 0.5 2 1; ($c.Plus | ForEach-Object { Format-Number $_ }) -join ' '; $c.Alarm; $c.Change");
        Assert.Equal(new[] { "0 0 0.5 1 1.5 2 2.5", "True", "2" }, bad);
        // The same sums with the fall as the bad side: the good side raises nothing.
        var good = Arithmetic("$c = Get-Cusum @(0,0,1,1,1,1,1) 0.5 2 -1; $c.Alarm; $c.Change");
        Assert.Equal(new[] { "False", "-1" }, good);
    }

    [Fact]
    public void The_kalman_estimate_of_the_worked_example_holds_its_level_and_its_variance_and_its_band()
    {
        var lines = Arithmetic("$k = Get-Kalman @(1,1) @(1,1) 0.1; Format-Number $k.X; [Math]::Round($k.P, 3).ToString([Globalization.CultureInfo]::InvariantCulture); Format-Number $k.Half");
        Assert.Equal(new[] { "1", "0.524", "1.42" }, lines);
    }

    [Fact]
    public void A_planted_disturbance_has_its_return_time_and_its_time_constant_and_a_return_time_that_rises_is_seen()
    {
        // The distance from the center 4, 2, 1 over rounds 2 to 4: ln 4, ln 2, ln 1, a slope of -ln 2, tau 1 over ln 2 = 1.44; back in 2 rounds.
        var one = Arithmetic("$r = Get-ReturnTimes @(1,2,3,4) @(0,4,2,1) 0 @(1,1,1,1) 1 2 1; ($r.Times -join ' ') + ' ' + (Format-Number $r.Taus[0])");
        Assert.Equal(new[] { "2 1.44" }, one);
        // Two disturbances, back after 1 round and after 2; one that has not returned is left out; a disturbance on the good side is none.
        var two = Arithmetic("$r = Get-ReturnTimes @(1..9) @(0,3,0,0,4,2,0.5,0,5) 0 @(1,1,1,1,1,1,1,1,1) 1 2 1; $r.Times -join ' '");
        Assert.Equal(new[] { "1 2" }, two);
        var none = Arithmetic("$r = Get-ReturnTimes @(1..4) @(0,-4,-2,0) 0 @(1,1,1,1) 1 2 1; '[' + ($r.Times -join ' ') + ']'");
        Assert.Equal(new[] { "[]" }, none);
    }

    [Fact]
    public void Widening_swings_give_a_rising_variance_and_an_early_warning_and_a_steady_series_gives_none()
    {
        var widening = Arithmetic("$e = Get-Ews @(0,1,0,1,3,5,8) 4 0.5; Format-Number $e.VarianceTau; Format-Number $e.AutocorrelationTau; $e.Warning");
        Assert.Equal(new[] { "1", "1", "True" }, widening);
        var steady = Arithmetic("$e = Get-Ews @(1,1,1,1,1,1,1) 4 0.5; Format-Number $e.VarianceTau; $e.Warning");
        Assert.Equal(new[] { "0", "False" }, steady);
        // The same widening with too few points (six, where seven are needed): no warning.
        Assert.Equal(new[] { "False" }, Arithmetic("$e = Get-Ews @(0,1,0,1,3,5) 4 0.5; $e.Warning"));
    }

    [Fact]
    public void The_methods_are_printed_after_the_indicators_and_a_cusum_alarm_joins_the_alarms_on_the_bad_side_only()
    {
        using var folder = new TempFolder("health-swarm");
        var bad = SwarmLines(Swarm("-Swarm", "-From", PlantSwarm(folder, "cusum-bad", Highs(0, 0, 0, 0, 0, 0, 6, 6, 6, 6))));
        var methods = Array.IndexOf(bad, "## Methods");
        Assert.True(methods > Array.FindLastIndex(bad, line => line.StartsWith("- ", StringComparison.Ordinal)));
        foreach (var id in new[] { "cusum", "kalman", "return", "ews", "queue" })
        {
            Assert.Contains("### " + id, bad);
        }

        Assert.Contains(bad, line => line.StartsWith("Watches: ", StringComparison.Ordinal));
        Assert.Contains("reader-highs: C+ 7.3, C- 0; alarm: the sum of the bad side is past h, the change point is round 7", bad.Select(line => line.Trim()));
        Assert.Contains(bad, line => line.StartsWith("reader-highs: estimate ", StringComparison.Ordinal) || line.StartsWith("  reader-highs: estimate ", StringComparison.Ordinal));
        Assert.Contains("reader-highs cusum: a shift on the bad side since round 7", Swarm("-Alarms", "-From", PlantSwarm(folder, "cusum-bad-b", Highs(0, 0, 0, 0, 0, 0, 6, 6, 6, 6))).Output, StringComparison.Ordinal);

        var good = SwarmLines(Swarm("-Swarm", "-From", PlantSwarm(folder, "cusum-good", Highs(6, 6, 6, 6, 0, 0, 0, 0, 0, 0))));
        var line = good.Single(row => row.TrimStart().StartsWith("reader-highs: C+ ", StringComparison.Ordinal));
        Assert.StartsWith("reader-highs: C+ 0, C- ", line.Trim(), StringComparison.Ordinal);
        Assert.EndsWith("alarm: none", line, StringComparison.Ordinal);
    }

    [Fact]
    public void A_widening_series_gives_an_early_warning_a_steady_one_none_and_rising_return_times_say_slowing()
    {
        using var folder = new TempFolder("health-swarm");
        var widening = Swarm("-Alarms", "-From", PlantSwarm(folder, "widening", Highs(0, 1, 0, 1, 3, 5, 8))).Output;
        Assert.Contains("reader-highs early warning of a shift: variance and lag-1 autocorrelation both rise", widening, StringComparison.Ordinal);
        var steady = Swarm("-Alarms", "-From", PlantSwarm(folder, "steady", Highs(2, 2, 2, 2, 2, 2, 2))).Output;
        Assert.DoesNotContain("early warning", steady, StringComparison.Ordinal);

        // Two disturbances of 9 over a level of 1: back after 1 round, then after 2.
        var slowing = Swarm("-Alarms", "-From", PlantSwarm(folder, "slowing", Highs(1, 1, 1, 1, 9, 1, 1, 1, 1, 1, 1, 9, 5, 3, 1, 1, 1, 1))).Output;
        Assert.Contains("reader-highs return time slowing", slowing, StringComparison.Ordinal);
        var steadyReturn = Swarm("-Alarms", "-From", PlantSwarm(folder, "not-slowing", Highs(1, 1, 1, 1, 9, 1, 1, 1, 1, 1, 1, 9, 1, 1, 1, 1, 1, 1))).Output;
        Assert.DoesNotContain("return time slowing", steadyReturn, StringComparison.Ordinal);
    }

    [Fact]
    public void The_backlog_is_a_queue_with_rho_a_round_and_its_open_level_is_absolute_and_never_negative()
    {
        using var folder = new TempFolder("health-swarm");
        var from = PlantSwarm(folder, "queue", new Round(1, 1, 1, Opened: 4), new Round(2, 1, 1, Opened: 2, Settled: 3), new Round(3, 1, 1, Opened: 1, Settled: 2));
        var lines = SwarmLines(Swarm("-Swarm", "-From", from));
        // Opened 4, 6, 7 at the rounds' ends, settled 0, 3, 5: open 4, 3, 2.
        Assert.Contains("last 2 (round 3)", Indicator(lines, "backlog-open"), StringComparison.Ordinal);
        Assert.Contains("rolling 3;", Indicator(lines, "backlog-open"), StringComparison.Ordinal);
        Assert.Contains("rho by round: round 1 none settled, round 2 0.67, round 3 0.5", lines.Select(line => line.Trim()));
        Assert.Contains("last rho 0.5 (stable); rolling 0.58 over the last 3 rounds; open at the last round's end 2", lines.Select(line => line.Trim()));

        // A settled entry written twice counts once.
        File.AppendAllLines(Path.Combine(from, "reflection", "backlog-settled.jsonl"), [File.ReadAllLines(Path.Combine(from, "reflection", "backlog-settled.jsonl"))[^1]]);
        Assert.Contains("last 2 (round 3)", Indicator(SwarmLines(Swarm("-Swarm", "-From", from)), "backlog-open"), StringComparison.Ordinal);

        // More settled than opened: the level is 0, never below.
        var over = SwarmLines(Swarm("-Swarm", "-From", PlantSwarm(folder, "over", new Round(1, 1, 1, Opened: 1), new Round(2, 1, 1, Settled: 3))));
        Assert.Contains("last 0 (round 2)", Indicator(over, "backlog-open"), StringComparison.Ordinal);
        Assert.Contains("round 2 0,", over.Select(line => line.Trim()).Single(line => line.StartsWith("rho by round", StringComparison.Ordinal)) + ",", StringComparison.Ordinal);
        Assert.Contains("(not stable)", string.Join('\n', SwarmLines(Swarm("-Swarm", "-From", PlantSwarm(folder, "load", new Round(1, 1, 1, Opened: 3, Settled: 1))))), StringComparison.Ordinal);
    }

    [Fact]
    public void The_summary_is_ok_unless_a_rule_or_a_security_rule_lost_its_holder_since_the_release()
    {
        using var repository = new TempFolder("health-repository");
        using var management = new TempFolder("health-management");
        Plant(repository);
        var released = Git(repository.Path, "rev-parse", "--short=8", "HEAD").Printed.Trim();
        Assert.Equal(0, Git(repository.Path, "tag", "v1.0.0").ExitCode);
        Commit(repository.Path, "After the release");

        // No lines yet: said, ok.
        var none = Health(repository.Path, management.Path, "-Summary");
        Assert.Equal(0, none.ExitCode);
        Assert.EndsWith("ok", none.Output!.Trim(), StringComparison.Ordinal);

        string Line(string commit, int owed, int rules, int security, int source) =>
            $"{{\"commit\":\"{commit}\",\"date\":\"2026-12-18T00:00:00+00:00\",\"owed\":{owed},\"rulesHeldByNone\":{rules},\"securityRulesNoTest\":{security},\"sourceLines\":{source}}}";
        var file = Path.Combine(management.Path, "health", "health.jsonl");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        // The oldest line is before the release; the line of the release is the base, so owed rose by 3 and the code grew by half.
        File.WriteAllLines(file, [Line("00000000", 99, 9, 9, 10), Line(released, 5, 0, 0, 100), Line("11111111", 8, 0, 0, 150)]);
        var ok = Health(repository.Path, management.Path, "-Summary");
        Assert.Equal(0, ok.ExitCode);
        var said = ok.Output!.Trim();
        Assert.StartsWith($"health: since release line {released}: owed 8 (+3); rulesHeldByNone 0, unchanged; securityRulesNoTest 0, unchanged; sourceLines 150 (+50)", said, StringComparison.Ordinal);
        Assert.EndsWith("ok", said, StringComparison.Ordinal);

        File.WriteAllLines(file, [Line(released, 5, 0, 0, 100), Line("11111111", 5, 0, 1, 100)]);
        var worse = Health(repository.Path, management.Path, "-Summary");
        Assert.Equal(1, worse.ExitCode);
        Assert.Contains("securityRulesNoTest rose", worse.Output, StringComparison.Ordinal);
        Assert.DoesNotContain("ok", worse.Output!.Trim().Split(' ')[^1], StringComparison.Ordinal);
    }
}
