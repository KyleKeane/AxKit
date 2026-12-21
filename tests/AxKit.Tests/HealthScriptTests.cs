using System.Diagnostics;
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
