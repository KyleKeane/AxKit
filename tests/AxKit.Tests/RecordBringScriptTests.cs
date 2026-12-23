using System.Diagnostics;
using AxAutomate.Core;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// The record a run of a snapshot wrote, brought into the checkout's record by the command line
/// (<c>AxAutomate --bring-record</c>, <c>tools/AxAutomate/RecordRun.cs</c> <c>Bring</c>; docs/axKit/user-workflows.md
/// WF-6.8), which release.ps1 trusts through tools/window-passes.ps1: git is asked which commit comes after which, on a
/// repository of the test's own with real commits and a second branch. A result held at a newer commit stays, an older
/// one gives way, a failure held at a newer commit stays over the run's pass while the pass moves on, and a run at a
/// commit this branch does not hold is written beside, never into the record.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "workflows")]
[Collection(BuiltRunnerCollection.Name)]
public sealed class RecordBringScriptTests(BuiltRunner runner)
{
    private static RecordedRun Run(string result, string commit, string date = "2026-12-22") => new(result, "6.0.0", commit, date);

    private static IReadOnlyList<RecordedGoal> With(IReadOnlyList<RecordedGoal> goals, string goal, RecordedRun run) =>
        WorkflowRecord.With(goals, "Calculate", goal, BringRepository.Script, WorkflowRecord.Desktop, run);

    private static RecordedTier Tier(string repository, string goal) =>
        WorkflowRecord.Read(File.ReadAllText(BringRepository.RecordPath(repository))).Single(entry => entry.Goal == goal).Tiers[WorkflowRecord.Desktop];

    /// <summary>The record held, the run's record written in the test's own TEMP, and the bring run.</summary>
    private ProcessResult Bring(string repository, string temp, IReadOnlyList<RecordedGoal> held, IReadOnlyList<RecordedGoal> played)
    {
        BringRepository.Write(repository, "docs/axKit/workflow-record.json", WorkflowRecord.Write(held));
        var file = Path.Combine(temp, "played.json");
        File.WriteAllText(file, WorkflowRecord.Write(played));
        return BringRepository.Bring(runner, repository, temp, file);
    }

    [Fact]
    public void A_result_held_at_a_newer_commit_stays_and_one_held_at_an_older_commit_gives_way()
    {
        using var repository = new TempFolder("record-bring");
        using var temp = new TempFolder("record-bring-temp");
        var (c1, c2, c3, _) = BringRepository.Make(repository.Path);

        var held = With(With([], "Add", Run("passed", c3)), "Clear", Run("passed", c1));
        var played = With(With([], "Add", Run("passed", c2)), "Clear", Run("passed", c2));
        var result = Bring(repository.Path, temp.Path, held, played);
        Assert.True(result.ExitCode == 0, result.Printed + result.Error);

        // Add: the run of C2 never replaces what the checkout recorded at C3.
        Assert.Equal(c3, Tier(repository.Path, "Add").Last.Commit);
        Assert.Equal(c3, Tier(repository.Path, "Add").Passed!.Commit);
        // Clear: the run of C2 replaces what was recorded at C1.
        Assert.Equal(c2, Tier(repository.Path, "Clear").Last.Commit);
        Assert.Equal(c2, Tier(repository.Path, "Clear").Passed!.Commit);
    }

    [Fact]
    public void A_failure_held_at_a_newer_commit_stays_over_the_runs_pass_and_the_pass_moves_on()
    {
        using var repository = new TempFolder("record-bring");
        using var temp = new TempFolder("record-bring-temp");
        var (c1, c2, c3, _) = BringRepository.Make(repository.Path);

        var held = With(With([], "Add", Run("passed", c1)), "Add", Run("failed", c3));
        var result = Bring(repository.Path, temp.Path, held, With([], "Add", Run("passed", c2)));
        Assert.True(result.ExitCode == 0, result.Printed + result.Error);

        var tier = Tier(repository.Path, "Add");
        Assert.Equal("failed", tier.Last.Result);
        Assert.Equal(c3, tier.Last.Commit);
        Assert.Equal(c2, tier.Passed!.Commit);
    }

    [Fact]
    public void A_run_at_a_commit_this_branch_does_not_hold_is_written_beside_and_never_into_the_record()
    {
        using var repository = new TempFolder("record-bring");
        using var temp = new TempFolder("record-bring-temp");
        var (c1, _, _, b) = BringRepository.Make(repository.Path);

        var result = Bring(repository.Path, temp.Path, With([], "Add", Run("passed", c1)), With([], "Add", Run("passed", b)));
        Assert.Equal(5, result.ExitCode);
        Assert.Contains("is neither HEAD nor a commit before it", result.Printed, StringComparison.Ordinal);
        Assert.Equal(c1, Tier(repository.Path, "Add").Last.Commit);
        Assert.Single(Directory.GetFiles(Path.Combine(temp.Path, "axkit-work"), $"workflow-record-{b}-*.json"));
    }
}

/// <summary>
/// The command line of the window checks, <c>tools/AxAutomate</c> (AxAutomate.exe), built once from this repository's
/// sources into a folder of the tests' own (its build and intermediate files there too, never under the repository),
/// for the tests that run its <c>--bring-record</c> on repositories of their own: <see cref="RecordBringScriptTests"/>
/// and <see cref="RecordBesideScriptTests"/>, one collection, so that the build is made once for both.
/// </summary>
public sealed class BuiltRunner : IDisposable
{
    private readonly TempFolder _folder = new("built-runner");

    public BuiltRunner()
    {
        var project = Path.Combine(SourceTexts.RepositoryRoot(), "tools", "AxAutomate", "AxAutomate.Runner.csproj");
        var start = new ProcessStartInfo("dotnet");
        foreach (var argument in new[] { "build", project, "-c", "Release", "--artifacts-path", _folder.Path, "--nologo", "-v", "q", "--disable-build-servers" })
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Built = result.ExitCode == 0 ? Directory.GetFiles(_folder.Path, "AxAutomate.exe", SearchOption.AllDirectories).FirstOrDefault() ?? string.Empty : string.Empty;
        Said = result.Printed + result.Error;
    }

    /// <summary>The built AxAutomate.exe; empty when the build failed (<see cref="Said"/> says why).</summary>
    public string Built { get; }

    /// <summary>What the build printed.</summary>
    public string Said { get; }

    public void Dispose() => _folder.Dispose();
}

/// <summary>The collection of the tests that run the built command line.</summary>
[CollectionDefinition(Name)]
public sealed class BuiltRunnerCollection : ICollectionFixture<BuiltRunner>
{
    public const string Name = "The built command line of the window checks";
}

/// <summary>A repository of a test's own with one window script and a short history, for <c>--bring-record</c>.</summary>
internal static class BringRepository
{
    public const string Script = "tests/scripts/axCalc/01-basics.txt";

    /// <summary>Git in the repository; what it printed, trimmed.</summary>
    public static string Git(string repository, params string[] arguments)
    {
        var start = new ProcessStartInfo("git");
        foreach (var argument in new[] { "-C", repository }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.True(result.ExitCode == 0, $"git {string.Join(' ', arguments)}: {result.Error}");
        return result.Printed.Trim();
    }

    /// <summary>
    /// The repository: on main the commits C1, C2 and C3, one after the other, each holding the script of the workflow
    /// "Calculate" with its goals Add and Clear; B on the branch other, made from C1; main checked out. The short ids in
    /// that order.
    /// </summary>
    public static (string C1, string C2, string C3, string B) Make(string path)
    {
        Git(path, "init", "-q", "-b", "main");
        Git(path, "config", "user.name", "test");
        Git(path, "config", "user.email", "test");
        Git(path, "config", "core.autocrlf", "false");
        // The command line takes a folder for the repository by its AxKit.sln.
        Write(path, "AxKit.sln", "\n");
        Write(path, Script, "# Workflow: Calculate\nstart calc\n# Goal: Add\ntype 1+1\n# Goal: Clear\nkeys ctrl+delete\n");
        var c1 = Commit(path, "1");
        var c2 = Commit(path, "2");
        var c3 = Commit(path, "3");
        Git(path, "checkout", "-q", "-b", "other", c1);
        var b = Commit(path, "b");
        Git(path, "checkout", "-q", "main");
        return (c1, c2, c3, b);
    }

    private static string Commit(string path, string text)
    {
        Write(path, "a.txt", text + "\n");
        Git(path, "add", "-A");
        Git(path, "commit", "-q", "-m", "Commit " + text);
        return Git(path, "rev-parse", "--short", "HEAD");
    }

    public static void Write(string folder, string name, string text)
    {
        var file = Path.Combine(folder, name.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
    }

    /// <summary>The built command line's <c>--bring-record</c> of the file into the repository's record, with the child's TEMP the folder given.</summary>
    public static ProcessResult Bring(BuiltRunner runner, string repository, string temp, string played)
    {
        Assert.True(runner.Built.Length > 0, "The command line did not build: " + runner.Said);
        var start = new ProcessStartInfo(runner.Built);
        foreach (var argument in new[] { "--bring-record", played, "--repository", repository })
        {
            start.ArgumentList.Add(argument);
        }

        start.Environment["TEMP"] = temp;
        start.Environment["TMP"] = temp;
        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "--bring-record did not end");
        return result;
    }

    public static string RecordPath(string repository) => Path.Combine(repository, "docs", "axKit", "workflow-record.json");
}
