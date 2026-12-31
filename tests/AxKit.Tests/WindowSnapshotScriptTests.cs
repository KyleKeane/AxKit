using System.Diagnostics;
using AxWorkflow.Core;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// The window checks played from a snapshot of the commit (<c>tools/window-run.ps1</c>, <c>Get-WindowSnapshot</c>;
/// <c>tools/run-scripts.ps1 -Record</c>; <c>tools/window-passes.ps1</c>; docs/axKit/user-workflows.md WF-6.3, WF-6.8),
/// which release.ps1 trusts through the record: the snapshot is the commit's tree and names its commit, whatever the
/// working tree holds; a whole snapshot is reused and a folder of another commit, or one whose pages a stopped run
/// changed, never is; a snapshot of an older commit goes unless a live run uses it or it holds a record not brought
/// home; a leftover that cannot go is refused; a build that fails in the snapshot plays nothing and leaves the
/// checkout's record as it was; a script not in the commit, and a commit this branch does not hold into the checkout's
/// record, are refused; a page the run wrote comes home whole or goes beside; and window-passes.ps1 -Check counts no
/// pass recorded at a commit this branch does not hold. Run by Windows PowerShell in a repository of the test's own
/// with a second branch, its snapshots under a folder of the test's own (the child's TEMP).
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "workflows")]
[Collection(BuiltRunnerCollection.Name)]
public sealed class WindowSnapshotScriptTests(BuiltRunner runner)
{
    /// <summary>A driver of Send-WindowRecord: the runner given (a stand-in), the played file and the file it is brought into; the code and each line printed.</summary>
    private const string SendDriver = """
        param([string]$Runner, [string]$Played, [string]$Into)
        . (Join-Path $PSScriptRoot 'window-run.ps1')
        $brought = Send-WindowRecord $Runner (Split-Path -Parent $PSScriptRoot) $Played $Into 'abc1234'
        "code: $($brought.Code)"
        $brought.Lines | ForEach-Object { "line: $_" }
        exit 0
        """;

    /// <summary>
    /// A driver of the helper: the snapshot of a commit under the base given, its folder, commit and short id printed,
    /// and closed unless asked to stay in use; with -SendPage, the page of the snapshot written with -Ours and brought
    /// home by Send-SnapshotPage, its line printed.
    /// </summary>
    private const string Driver = """
        param([string]$Commit = 'HEAD', [string]$Base, [switch]$StayInUse, [string]$SendPage = '', [string]$Ours = '')
        . (Join-Path $PSScriptRoot 'window-run.ps1')
        $snapshot = Get-WindowSnapshot (Split-Path -Parent $PSScriptRoot) $Commit $Base
        if (-not $snapshot.Folder) { "none: $($snapshot.Line)"; exit 2 }
        "folder: $($snapshot.Folder)"
        "commit: $($snapshot.Commit)"
        "short: $($snapshot.Short)"
        if ($SendPage) {
            [IO.File]::WriteAllText((Join-Path $snapshot.Folder "docs\axKit\$SendPage"), $Ours)
            "page: $(Send-SnapshotPage (Split-Path -Parent $PSScriptRoot) $snapshot $SendPage)"
        }
        if (-not $StayInUse) { Close-WindowSnapshot $snapshot }
        exit 0
        """;

    /// <summary>A project whose build fails at once, as a broken AxKit.exe would.</summary>
    private const string FailingProject = "<Project><Target Name=\"Restore\" /><Target Name=\"Build\"><Error Text=\"A planted failure.\" /></Target></Project>\n";

    private const string Record = "{\n  \"format\": \"axkit-workflow-record 1\",\n  \"goals\": []\n}\n";

    /// <summary>Dispatch.Apps with one app, as tools/apps.ps1 reads it.</summary>
    private const string Dispatch = "public const string Calc = \"calc\";\npublic static readonly IReadOnlyList<App> Apps =\n[\n    new(\"axCalc\", Calc, \"AxCalc\", AppGroup.Tools, Opens.Nothing)\n    {\n        Icon = new(\"Ca\", 1, 2, 3),\n    },\n];\n";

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

    private static string Head(string repository) => Git(repository, "rev-parse", "HEAD").Printed.Trim();

    /// <summary>A repository on main with the tools, the driver, a failing AxKit project, one app's window and script, the inventory and a record, committed.</summary>
    private static TempFolder Repository()
    {
        var repository = new TempFolder("window-snapshot");
        var path = repository.Path;
        Assert.Equal(0, Git(path, "init", "-q", "-b", "main").ExitCode);
        Git(path, "config", "user.name", "test");
        Git(path, "config", "user.email", "test");
        Git(path, "config", "core.autocrlf", "false");
        var tools = Path.Combine(SourceTexts.RepositoryRoot(), "tools");
        foreach (var tool in new[] { "window-run.ps1", "run-scripts.ps1", "redact.ps1", "window-passes.ps1", "apps.ps1", "ordinal.ps1", "build-kind.ps1" })
        {
            Write(path, "tools/" + tool, File.ReadAllText(Path.Combine(tools, tool)));
        }

        // The list build-kind.ps1 reads the configuration the snapshot is built in from.
        Write(path, "docs/axKit/test-build.json", File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "docs", "axKit", "test-build.json")));

        Write(path, "tools/snapshot-driver.ps1", Driver);
        Write(path, "tools/send-driver.ps1", SendDriver);
        // The runner of a commit that can write a record of its own: Get-SnapshotRunnerRefusal reads its options.
        Write(path, "tools/AxAutomate/Options.cs", "class RunOptions { const string RecordFile = \"--record-file\"; }\n");
        Write(path, "AxKit.sln", "\n");
        Write(path, "a.txt", "committed\n");
        Write(path, "src/AxKit/AxKit.csproj", FailingProject);
        Write(path, "src/AxKit.Core/Dispatch.cs", Dispatch);
        Write(path, "src/AxCalc/CalcForm.cs", "class CalcForm { }\n");
        // A goal with no step: the real runner plays it without starting a window.
        Write(path, "tests/scripts/axCalc/01-basics.txt", "# Workflow: Calculate\n# Goal: Add\n");
        Write(path, "docs/axKit/workflow-record.json", Record);
        Write(path, "docs/axKit/window-commands.json", "the commit's inventory\n");
        Commit(path, "The first commit");
        return repository;
    }

    private static void Write(string folder, string name, string text)
    {
        var path = Path.Combine(folder, name.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    private static void Commit(string folder, string message)
    {
        Assert.Equal(0, Git(folder, "add", "-A").ExitCode);
        Assert.Equal(0, Git(folder, "commit", "-q", "-m", message).ExitCode);
    }

    /// <summary>The window runner's lock (tools/AxAutomate/RunLock.cs, Name): one window run at a time on the computer.</summary>
    private const string WindowRunLock = "AxKit.AxAutomate.WindowRun";

    /// <summary>The folder of the locks' holder files under the temporary folder (RunLock.cs, HolderFolder).</summary>
    private const string HolderFolder = "axkit-locks";

    /// <summary>How often a run that plays the real runner is looked at for its lock.</summary>
    private static readonly TimeSpan Look = TimeSpan.FromMilliseconds(250);

    /// <summary>The start of a script of the repository by Windows PowerShell, with the child's TEMP the folder given, so that its snapshots are made there.</summary>
    private static ProcessStartInfo StartOf(string repository, string temp, string script, string[] arguments)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(repository, "tools", script) }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        start.Environment["TEMP"] = temp;
        start.Environment["TMP"] = temp;
        return start;
    }

    /// <summary>A script of the repository run by Windows PowerShell, with the child's TEMP the folder given, so that its snapshots are made there.</summary>
    private static ProcessResult Run(string repository, string temp, string script, params string[] arguments)
    {
        var result = ProcessRun.Run(StartOf(repository, temp, script, arguments), [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, $"{script} did not end");
        return result;
    }

    /// <summary>
    /// A script that plays the real runner, whose time limit starts when the runner has taken the window runs' lock
    /// (RunLock, one window run at a time on the computer), not when the test asked for it: a window run of another
    /// worktree may hold the lock for many minutes, and that wait is no fault of the script. The runner's holder file,
    /// in the child's TEMP, says when it took the lock; from then the limit is whole. Before it, the limit counts only
    /// the time the lock was free of any other run, so that a script that never reaches the lock still ends. Once the
    /// run has ended, the holder file is gone: the runner let it go with the lock.
    /// </summary>
    private static ProcessResult RunAfterTheLock(string repository, string temp, string script, params string[] arguments)
    {
        var holder = Path.Combine(temp, HolderFolder, WindowRunLock + ".json");
        using var limit = new CancellationTokenSource();
        var run = ProcessRun.RunAsync(StartOf(repository, temp, script, arguments), [], limit.Token, CancellationToken.None, started: null);
        var beforeTheLock = Stopwatch.StartNew();
        while (!run.Wait(Look))
        {
            if (File.Exists(holder))
            {
                limit.CancelAfter(ScriptLimit.ForOneStart);
                break;
            }

            if (HeldByAnotherRun())
            {
                beforeTheLock.Stop();
            }
            else
            {
                beforeTheLock.Start();
            }

            if (beforeTheLock.Elapsed > ScriptLimit.ForOneStart)
            {
                limit.Cancel();
                break;
            }
        }

        var result = run.GetAwaiter().GetResult();
        Assert.False(result.TimedOut, $"{script} did not end");
        Assert.False(File.Exists(holder), "The runner's holder file was left after its run ended.");
        return result;
    }

    /// <summary>Whether a run holds the window runs' lock now: taken without waiting and given back at once, on this thread.</summary>
    private static bool HeldByAnotherRun()
    {
        using var probe = new Mutex(false, WindowRunLock);
        try
        {
            if (!probe.WaitOne(0))
            {
                return true;
            }
        }
        catch (AbandonedMutexException)
        {
            // Its holder ended without letting it go: this wait owns it now, and gives it back below.
        }

        probe.ReleaseMutex();
        return false;
    }

    private static ProcessResult Driven(string repository, string temp, params string[] arguments) =>
        Run(repository, temp, "snapshot-driver.ps1", ["-Base", Path.Combine(temp, "axkit-scratch"), .. arguments]);

    private static string Line(ProcessResult result, string start) =>
        result.Printed.ReplaceLineEndings("\n").Split('\n').Single(line => line.StartsWith(start, StringComparison.Ordinal))[start.Length..];

    private static string Snapshot(string repository, string temp, params string[] arguments)
    {
        var result = Driven(repository, temp, arguments);
        Assert.True(result.ExitCode == 0, result.Printed + result.Error);
        return Line(result, "folder: ");
    }

    /// <summary>The record with one goal of axCalc's script, its last result and pass on the desktop tier at the commit given.</summary>
    private static string RecordAt(string commit) =>
        "{\n  \"format\": \"axkit-workflow-record 1\",\n  \"goals\": [\n    {\"workflow\": \"Calculate\", \"goal\": \"Add\", \"script\": \"tests/scripts/axCalc/01-basics.txt\", \"tiers\": {\"desktop\": "
        + "{\"last\": {\"result\": \"passed\", \"version\": \"6.0.0\", \"commit\": \"" + commit + "\", \"date\": \"2026-12-22\"}, \"passed\": {\"version\": \"6.0.0\", \"commit\": \"" + commit + "\", \"date\": \"2026-12-22\"}}}}\n  ]\n}\n";

    [Fact]
    public void The_snapshot_is_the_commits_tree_and_names_its_commit_whatever_the_working_tree_holds()
    {
        using var repository = Repository();
        using var temp = new TempFolder("window-snapshot-temp");
        Write(repository.Path, "a.txt", "changed after the commit\n");
        Write(repository.Path, "new.txt", "never committed\n");

        var folder = Snapshot(repository.Path, temp.Path);
        Assert.Equal("committed\n", File.ReadAllText(Path.Combine(folder, "a.txt")));
        Assert.False(File.Exists(Path.Combine(folder, "new.txt")));
        Assert.False(Path.Exists(Path.Combine(folder, ".git")));
        var marker = File.ReadAllLines(Path.Combine(folder, ".axkit-snapshot"));
        Assert.Equal(Head(repository.Path), marker[0]);
        Assert.Equal(Git(repository.Path, "rev-parse", "--short", "HEAD").Printed.Trim(), marker[1]);
        Assert.Equal("snapshot-" + marker[1], Path.GetFileName(folder));
    }

    [Fact]
    public void A_whole_snapshot_is_reused_and_a_folder_of_another_commit_is_never_reused()
    {
        using var repository = Repository();
        using var temp = new TempFolder("window-snapshot-temp");
        var folder = Snapshot(repository.Path, temp.Path);
        var proof = Path.Combine(folder, ".axkit-run", "proof");
        File.WriteAllText(proof, "made by the test");
        Assert.Equal(folder, Snapshot(repository.Path, temp.Path));
        Assert.True(File.Exists(proof), "A whole snapshot of the same commit was made again instead of reused.");

        // The same folder, named for this commit, holding another commit's tree: made again, never played.
        var marker = Path.Combine(folder, ".axkit-snapshot");
        File.WriteAllText(marker, "0123456789abcdef0123456789abcdef01234567\n" + File.ReadAllLines(marker)[1] + "\n");
        File.WriteAllText(Path.Combine(folder, "a.txt"), "another commit's text\n");
        Assert.Equal(folder, Snapshot(repository.Path, temp.Path));
        Assert.False(File.Exists(proof), "A folder that names another commit was reused.");
        Assert.Equal("committed\n", File.ReadAllText(Path.Combine(folder, "a.txt")));
        Assert.Equal(Head(repository.Path), File.ReadAllLines(marker)[0]);
    }

    [Fact]
    public void A_snapshot_whose_inventory_a_stopped_run_changed_is_made_again()
    {
        using var repository = Repository();
        using var temp = new TempFolder("window-snapshot-temp");
        var folder = Snapshot(repository.Path, temp.Path);
        var inventory = Path.Combine(folder, "docs", "axKit", "window-commands.json");
        File.WriteAllText(inventory, "rows a run wrote and never put back\n");
        Assert.Equal(folder, Snapshot(repository.Path, temp.Path));
        Assert.Equal("the commit's inventory\n", File.ReadAllText(inventory));
    }

    [Fact]
    public void A_snapshot_of_an_older_commit_goes_unless_a_live_run_uses_it_or_it_holds_a_record_not_brought_home()
    {
        using var repository = Repository();
        using var temp = new TempFolder("window-snapshot-temp");
        var first = Snapshot(repository.Path, temp.Path);
        Write(repository.Path, "a.txt", "the second commit\n");
        Commit(repository.Path, "The second commit");
        var second = Snapshot(repository.Path, temp.Path);
        Assert.NotEqual(first, second);
        Assert.False(Directory.Exists(first), "The snapshot of the older commit was left.");

        // A live process (this test's own) uses the second: the third commit's snapshot leaves it.
        File.WriteAllText(Path.Combine(second, ".axkit-run", $"in-use-{Environment.ProcessId}"), "in use\n");
        Write(repository.Path, "a.txt", "the third commit\n");
        Commit(repository.Path, "The third commit");
        var third = Snapshot(repository.Path, temp.Path);
        Assert.True(Directory.Exists(second), "A snapshot a live run uses was removed.");
        Assert.Equal("the third commit\n", File.ReadAllText(Path.Combine(third, "a.txt")));

        // A record a stopped run never brought home keeps the third, named with the command that brings it.
        File.WriteAllText(Path.Combine(third, ".axkit-run", "played-99999999.json"), Record);
        Write(repository.Path, "a.txt", "the fourth commit\n");
        Commit(repository.Path, "The fourth commit");
        var result = Driven(repository.Path, temp.Path);
        Assert.Equal(0, result.ExitCode);
        Assert.True(Directory.Exists(third), "A snapshot holding a record not brought home was removed.");
        Assert.Contains("played-99999999.json: bring it with", result.Printed, StringComparison.Ordinal);
    }

    [Fact]
    public void A_leftover_folder_that_cannot_go_is_refused_and_never_played()
    {
        using var repository = Repository();
        using var temp = new TempFolder("window-snapshot-temp");
        var folder = Snapshot(repository.Path, temp.Path);
        var marker = Path.Combine(folder, ".axkit-snapshot");
        File.WriteAllText(marker, "0123456789abcdef0123456789abcdef01234567\n" + File.ReadAllLines(marker)[1] + "\n");
        using (new FileStream(Path.Combine(folder, "a.txt"), FileMode.Open, FileAccess.Read, FileShare.None))
        {
            var result = Driven(repository.Path, temp.Path);
            Assert.Equal(2, result.ExitCode);
            Assert.Contains("could not be removed", result.Printed, StringComparison.Ordinal);
        }

        // The new tree never went inside the leftover.
        Assert.Empty(Directory.GetDirectories(folder, "snapshot-*"));
    }

    [Fact]
    public void A_page_the_run_wrote_comes_home_while_the_checkouts_is_the_commits_and_goes_beside_otherwise()
    {
        using var repository = Repository();
        using var temp = new TempFolder("window-snapshot-temp");
        var checkout = Path.Combine(repository.Path, "docs", "axKit", "window-commands.json");

        var result = Driven(repository.Path, temp.Path, "-SendPage", "window-commands.json", "-Ours", "rows-of-the-run");
        Assert.True(result.ExitCode == 0, result.Printed + result.Error);
        Assert.Contains("brought into the checkout whole", Line(result, "page: "), StringComparison.Ordinal);
        Assert.Equal("rows-of-the-run", File.ReadAllText(checkout));
        Assert.Equal("the commit's inventory\n", File.ReadAllText(Path.Combine(Line(result, "folder: "), "docs", "axKit", "window-commands.json")));

        // The checkout's page is no longer the commit's: the run's goes beside, the checkout's stays.
        File.WriteAllText(checkout, "rows the checkout wrote since\n");
        result = Driven(repository.Path, temp.Path, "-SendPage", "window-commands.json", "-Ours", "rows-of-a-second-run");
        Assert.StartsWith("Not brought", Line(result, "page: "), StringComparison.Ordinal);
        Assert.Equal("rows the checkout wrote since\n", File.ReadAllText(checkout));
        var beside = Assert.Single(Directory.GetFiles(Path.Combine(temp.Path, "axkit-work"), "window-commands-*.json"));
        Assert.Equal("rows-of-a-second-run", File.ReadAllText(beside));
        Assert.Equal("the commit's inventory\n", File.ReadAllText(Path.Combine(Line(result, "folder: "), "docs", "axKit", "window-commands.json")));
    }

    [Fact]
    public void A_failed_build_in_the_snapshot_plays_nothing_and_leaves_the_record_as_it_was()
    {
        using var repository = Repository();
        using var temp = new TempFolder("window-snapshot-temp");
        var record = Path.Combine(repository.Path, "docs", "axKit", "workflow-record.json");
        var before = File.ReadAllBytes(record);
        var trial = Path.Combine(temp.Path, "trial-record.json");

        var result = Run(repository.Path, temp.Path, "run-scripts.ps1", "tests\\scripts\\axCalc\\01-basics.txt", "-Record");
        Assert.True(result.ExitCode == 2, result.Printed + result.Error);
        Assert.Contains("did not build: nothing played, and the record is as it was", result.Printed, StringComparison.Ordinal);
        Assert.Equal(before, File.ReadAllBytes(record));

        result = Run(repository.Path, temp.Path, "run-scripts.ps1", "tests\\scripts\\axCalc\\01-basics.txt", "-Record", "-RecordFile", trial);
        Assert.Equal(2, result.ExitCode);
        Assert.False(File.Exists(trial), "A run whose build failed wrote a record.");
        Assert.Equal(before, File.ReadAllBytes(record));

        // The run no longer uses its snapshot once it ended.
        var snapshot = Assert.Single(Directory.GetDirectories(Path.Combine(temp.Path, "axkit-scratch"), "snapshot-*"));
        Assert.Empty(Directory.GetFiles(Path.Combine(snapshot, ".axkit-run"), "in-use-*"));
    }

    [Fact]
    public void A_script_not_in_the_commit_and_a_program_named_by_hand_are_refused_under_record()
    {
        using var repository = Repository();
        using var temp = new TempFolder("window-snapshot-temp");
        Write(repository.Path, "tests/scripts/axCalc/02-new.txt", "# Workflow: Not committed\nstart calc\n");

        var result = Run(repository.Path, temp.Path, "run-scripts.ps1", "tests\\scripts\\axCalc\\02-new.txt", "-Record");
        Assert.Equal(2, result.ExitCode);
        Assert.Contains("is not in the commit", result.Printed, StringComparison.Ordinal);

        result = Run(repository.Path, temp.Path, "run-scripts.ps1", "tests\\scripts\\axCalc\\01-basics.txt", "-Record", "-Exe", Path.Combine(temp.Path, "AxKit.exe"));
        Assert.Equal(2, result.ExitCode);
        Assert.Contains("-Exe goes with a run of the working tree", result.Printed, StringComparison.Ordinal);
    }

    [Fact]
    public void A_commit_this_branch_does_not_hold_is_refused_into_the_checkouts_record_and_allowed_into_a_file_of_its_own()
    {
        using var repository = Repository();
        using var temp = new TempFolder("window-snapshot-temp");
        Assert.Equal(0, Git(repository.Path, "checkout", "-q", "-b", "other").ExitCode);
        Write(repository.Path, "src/AxCalc/CalcForm.cs", "class CalcForm { int changedOnTheOtherBranch; }\n");
        Commit(repository.Path, "A window change on another branch");
        var other = Head(repository.Path);
        var otherShort = Git(repository.Path, "rev-parse", "--short", "HEAD").Printed.Trim();
        Assert.Equal(0, Git(repository.Path, "checkout", "-q", "main").ExitCode);
        var record = Path.Combine(repository.Path, "docs", "axKit", "workflow-record.json");
        var before = File.ReadAllBytes(record);

        var result = Run(repository.Path, temp.Path, "run-scripts.ps1", "tests\\scripts\\axCalc\\01-basics.txt", "-Record", "-Commit", other);
        Assert.Equal(2, result.ExitCode);
        Assert.Contains("is not HEAD or a commit before it", result.Printed, StringComparison.Ordinal);

        // Into a file of its own the commit is played and its record written there. The snapshot's build is put in
        // place as a finished one: the real runner, and a stand-in program the goal without steps never starts.
        Assert.True(runner.Built.Length > 0, "The command line did not build: " + runner.Said);
        var run = Path.Combine(Snapshot(repository.Path, temp.Path, "-Commit", other), ".axkit-run");
        var from = Path.GetDirectoryName(runner.Built)!;
        foreach (var file in Directory.GetFiles(from, "*", SearchOption.AllDirectories))
        {
            var to = Path.Combine(run, "runner", Path.GetRelativePath(from, file));
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            File.Copy(file, to);
        }

        Write(run, "program/AxKit.exe", "a stand-in that no step starts\n");
        Write(run, "built", other + "\n");
        var trial = Path.Combine(temp.Path, "other-record.json");
        result = RunAfterTheLock(repository.Path, temp.Path, "run-scripts.ps1", "tests\\scripts\\axCalc\\01-basics.txt", "-Record", "-Commit", other, "-RecordFile", trial, "-Inventory", "off");
        Assert.True(File.Exists(trial), result.Printed + result.Error);
        var goal = Assert.Single(WorkflowRecord.Read(File.ReadAllText(trial)));
        Assert.Equal("Add", goal.Goal);
        Assert.Equal(otherShort, goal.Tiers[WorkflowRecord.Desktop].Last.Commit);
        Assert.Equal(before, File.ReadAllBytes(record));
    }

    [Fact]
    public void A_commit_whose_runner_cannot_write_a_record_of_its_own_is_refused_before_any_build()
    {
        using var repository = Repository();
        using var temp = new TempFolder("window-snapshot-temp");
        Write(repository.Path, "tools/AxAutomate/Options.cs", "class RunOptions { }\n");
        Commit(repository.Path, "The runner as it was before its record file");

        var result = Run(repository.Path, temp.Path, "run-scripts.ps1", "tests\\scripts\\axCalc\\01-basics.txt", "-Record");
        Assert.Equal(2, result.ExitCode);
        Assert.Contains("was made before the runner could write a record of its own", result.Printed, StringComparison.Ordinal);
        Assert.DoesNotContain("did not build", result.Printed, StringComparison.Ordinal);
        var snapshot = Assert.Single(Directory.GetDirectories(Path.Combine(temp.Path, "axkit-scratch"), "snapshot-*"));
        Assert.False(Directory.Exists(Path.Combine(snapshot, ".axkit-run", "program")), "A build was started.");
    }

    [Fact]
    public void A_junction_of_a_snapshots_name_is_named_and_what_it_points_to_is_left_whole()
    {
        using var repository = Repository();
        using var temp = new TempFolder("window-snapshot-temp");
        Snapshot(repository.Path, temp.Path);
        var target = Path.Combine(temp.Path, "pointed-to");
        Directory.CreateDirectory(target);
        var kept = Path.Combine(target, "keep.txt");
        File.WriteAllText(kept, "never the scratch's\n");
        var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"));
        foreach (var argument in new[] { "/c", "mklink", "/J", Path.Combine(temp.Path, "axkit-scratch", "snapshot-0123abc"), target })
        {
            start.ArgumentList.Add(argument);
        }

        Assert.Equal(0, ProcessRun.Run(start, [], ScriptLimit.ForOneStart).ExitCode);

        var result = Driven(repository.Path, temp.Path);
        Assert.True(result.ExitCode == 0, result.Printed + result.Error);
        Assert.Contains("snapshot-0123abc is a junction or link", result.Printed, StringComparison.Ordinal);
        Assert.True(File.Exists(kept), "The folder a junction points to was emptied.");
    }

    /// <summary>
    /// A junction made inside an older snapshot's tree (the second reading of the snapshot, 2026-12-22, its third
    /// limit): the snapshot goes with the next commit's run, the junction with it, and the folder it points to is left
    /// whole, since the removal stops at every junction or link.
    /// </summary>
    [Fact]
    public void A_junction_inside_an_older_snapshot_goes_with_it_and_what_it_points_to_is_left_whole()
    {
        using var repository = Repository();
        using var temp = new TempFolder("window-snapshot-temp");
        var first = Snapshot(repository.Path, temp.Path);
        var target = Path.Combine(temp.Path, "pointed-to");
        Directory.CreateDirectory(Path.Combine(target, "inner"));
        var kept = Path.Combine(target, "inner", "keep.txt");
        File.WriteAllText(kept, "never the scratch's\n");
        var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"));
        foreach (var argument in new[] { "/c", "mklink", "/J", Path.Combine(first, "src", "linked"), target })
        {
            start.ArgumentList.Add(argument);
        }

        Assert.Equal(0, ProcessRun.Run(start, [], ScriptLimit.ForOneStart).ExitCode);
        Write(repository.Path, "a.txt", "the second commit\n");
        Commit(repository.Path, "The second commit");

        Snapshot(repository.Path, temp.Path);

        Assert.False(Directory.Exists(first), "The snapshot of the older commit was left.");
        Assert.True(File.Exists(kept), "The folder a junction inside the snapshot points to was emptied.");
    }

    [Fact]
    public void A_record_a_stopped_run_left_in_the_snapshot_of_the_same_commit_is_named_and_kept_through_a_remake()
    {
        using var repository = Repository();
        using var temp = new TempFolder("window-snapshot-temp");
        var folder = Snapshot(repository.Path, temp.Path);
        var played = Path.Combine(folder, ".axkit-run", "played-99999999.json");
        File.WriteAllText(played, Record);

        var result = Driven(repository.Path, temp.Path);
        Assert.Contains("played-99999999.json: bring it with", result.Printed, StringComparison.Ordinal);
        Assert.True(File.Exists(played));

        // A stopped run's changed inventory has the snapshot made again: the record goes with it.
        File.WriteAllText(Path.Combine(folder, "docs", "axKit", "window-commands.json"), "rows a run wrote and never put back\n");
        result = Driven(repository.Path, temp.Path);
        Assert.Contains("played-99999999.json: bring it with", result.Printed, StringComparison.Ordinal);
        Assert.True(File.Exists(played), "A record not brought home went with the old tree.");
        Assert.Equal("the commit's inventory\n", File.ReadAllText(Path.Combine(folder, "docs", "axKit", "window-commands.json")));
    }

    [Fact]
    public void A_bringing_that_crashed_leaves_the_played_record_until_its_copy_is_there_whole()
    {
        using var repository = Repository();
        using var temp = new TempFolder("window-snapshot-temp");
        var crashing = Path.Combine(temp.Path, "crashing-runner.cmd");
        File.WriteAllText(crashing, "@exit /b 9\r\n");
        var played = Path.Combine(temp.Path, "played-1.json");
        var into = Path.Combine(temp.Path, "into.json");

        // The copy is made: the played file goes, and the line names the copy.
        File.WriteAllText(played, Record);
        var result = Run(repository.Path, temp.Path, "send-driver.ps1", "-Runner", crashing, "-Played", played, "-Into", into);
        Assert.True(result.Printed.Contains("code: 5", StringComparison.Ordinal), result.Printed + result.Error);
        Assert.Contains("ended with exit code 9", result.Printed, StringComparison.Ordinal);
        var copy = Assert.Single(Directory.GetFiles(Path.Combine(temp.Path, "axkit-work"), "workflow-record-abc1234-*.json"));
        Assert.Equal(Record, File.ReadAllText(copy));
        Assert.False(File.Exists(played));

        // No copy can be made (the work folder's name is a file): the played file stays, named.
        Directory.Delete(Path.Combine(temp.Path, "axkit-work"), recursive: true);
        File.WriteAllText(Path.Combine(temp.Path, "axkit-work"), "a file where the folder would be\n");
        File.WriteAllText(played, Record);
        result = Run(repository.Path, temp.Path, "send-driver.ps1", "-Runner", crashing, "-Played", played, "-Into", into);
        Assert.True(result.Printed.Contains("code: 5", StringComparison.Ordinal), result.Printed + result.Error);
        Assert.Contains("could not be copied beside either: it stays at %TEMP%\\played-1.json", result.Printed, StringComparison.Ordinal);
        Assert.True(File.Exists(played), "The played record went though no copy of it was made.");
    }

    [Fact]
    public void Window_passes_counts_no_pass_recorded_at_a_commit_this_branch_does_not_hold()
    {
        using var repository = Repository();
        using var temp = new TempFolder("window-snapshot-temp");
        var record = Path.Combine(repository.Path, "docs", "axKit", "workflow-record.json");
        var first = Head(repository.Path);

        // A pass at HEAD's own commit is current.
        File.WriteAllText(record, RecordAt(first));
        Commit(repository.Path, "The record of a pass at the first commit");
        var result = Run(repository.Path, temp.Path, "window-passes.ps1", "-Check");
        Assert.True(result.ExitCode == 0, result.Printed + result.Error);

        // Another branch changes the window; the record on main names that branch's commit: never current here.
        Assert.Equal(0, Git(repository.Path, "checkout", "-q", "-b", "other").ExitCode);
        Write(repository.Path, "src/AxCalc/CalcForm.cs", "class CalcForm { int changedOnTheOtherBranch; }\n");
        Commit(repository.Path, "A window change on another branch");
        var other = Git(repository.Path, "rev-parse", "--short", "HEAD").Printed.Trim();
        Assert.Equal(0, Git(repository.Path, "checkout", "-q", "main").ExitCode);
        File.WriteAllText(record, RecordAt(other));
        Commit(repository.Path, "The record of a pass at the other branch's commit");

        result = Run(repository.Path, temp.Path, "window-passes.ps1", "-Check");
        Assert.Equal(1, result.ExitCode);
        Assert.Contains("recorded at a commit this branch does not hold", result.Printed, StringComparison.Ordinal);
    }

    /// <summary>A record with one goal of each script given, its result and pass on the desktop tier at the commit.</summary>
    private static string RecordOf(string commit, params string[] scripts) =>
        "{\n  \"format\": \"axkit-workflow-record 1\",\n  \"goals\": [\n"
        + string.Join(",\n", scripts.Select(script =>
            "    {\"workflow\": \"" + script + "\", \"goal\": \"Answer\", \"script\": \"" + script + "\", \"tiers\": {\"desktop\": "
            + "{\"last\": {\"result\": \"passed\", \"version\": \"6.0.0\", \"commit\": \"" + commit + "\", \"date\": \"2026-12-22\"}, \"passed\": {\"version\": \"6.0.0\", \"commit\": \"" + commit + "\", \"date\": \"2026-12-22\"}}}}"))
        + "\n  ]\n}\n";

    /// <summary>
    /// A folder of tests/scripts that is no app of Dispatch.Apps (the folder of axKit Tools' scripts, found by reading
    /// the folder) is judged and played beside the apps: its code is src/AxKit, the shared projects and the apps its
    /// scripts open; one whose scripts name no app that can be read stands on all of src.
    /// </summary>
    [Fact]
    public void Window_passes_judges_and_plays_the_script_folders_that_are_no_apps()
    {
        using var repository = Repository();
        using var temp = new TempFolder("window-snapshot-temp");
        var path = repository.Path;
        var record = Path.Combine(path, "docs", "axKit", "workflow-record.json");
        string[] scripts = ["tests/scripts/axCalc/01-basics.txt", "tests/scripts/bridge/01-answer.txt", "tests/scripts/blind/01-answer.txt"];
        Write(path, scripts[1], "# Workflow: Answer\nstart calc\nmcp call axkit_windows\n");
        Write(path, scripts[2], "# Workflow: Answer\nkeys enter\n");
        Commit(path, "Two folders of scripts that are no app's");

        var result = Run(path, temp.Path, "window-passes.ps1", "-Check");
        Assert.Equal(1, result.ExitCode);
        Assert.Contains("bridge has no recorded pass", result.Printed, StringComparison.Ordinal);
        Assert.Contains("script folders that are no app's: 0 current, 2 changed", result.Printed, StringComparison.Ordinal);

        void Passed()
        {
            File.WriteAllText(record, RecordOf(Head(path), scripts));
            Commit(path, "A record of passes");
        }

        Passed();
        result = Run(path, temp.Path, "window-passes.ps1", "-Check");
        Assert.True(result.ExitCode == 0, result.Printed + result.Error);
        Assert.Contains("1 app(s) current, 0 changed", result.Printed, StringComparison.Ordinal);
        Assert.Contains("script folders that are no app's: 2 current, 0 changed", result.Printed, StringComparison.Ordinal);

        // The program's own project is no app's window code, and both folders drive it.
        Write(path, "src/AxKit/Program.cs", "class Program { }\n");
        Commit(path, "A change of the program");
        result = Run(path, temp.Path, "window-passes.ps1", "-Check");
        Assert.Equal(1, result.ExitCode);
        Assert.Contains("bridge's code changed after its last recorded pass", result.Printed, StringComparison.Ordinal);
        Assert.Contains("1 app(s) current, 0 changed", result.Printed, StringComparison.Ordinal);
        Assert.Contains("script folders that are no app's: 0 current, 2 changed", result.Printed, StringComparison.Ordinal);

        // A project no script of bridge opens is not its code; blind's apps cannot be read, so all of src is.
        Passed();
        Write(path, "src/AxElsewhere/Other.cs", "class Other { }\n");
        Commit(path, "A change of a project no script opens");
        result = Run(path, temp.Path, "window-passes.ps1", "-Check");
        Assert.Contains("blind's code changed", result.Printed, StringComparison.Ordinal);
        Assert.DoesNotContain("bridge", result.Printed, StringComparison.Ordinal);

        // The window of an app a script opens is the folder's code too.
        Passed();
        Write(path, "src/AxCalc/CalcForm.cs", "class CalcForm { int changed; }\n");
        Commit(path, "A change of the app's window");
        result = Run(path, temp.Path, "window-passes.ps1", "-Check");
        Assert.Contains("bridge's code changed", result.Printed, StringComparison.Ordinal);

        result = Run(path, temp.Path, "window-passes.ps1", "-Check", "-Nvda");
        Assert.Contains("bridge has no pass with NVDA", result.Printed, StringComparison.Ordinal);
        Assert.Contains("script folders that are no app's: 0 current, 2 changed", result.Printed, StringComparison.Ordinal);

        // -Only takes a folder's name, and -Run plays it from the snapshot (whose build fails here).
        result = Run(path, temp.Path, "window-passes.ps1", "-Run", "-Only", "bridge");
        Assert.Contains("1 folder(s) of scripts: bridge", result.Printed, StringComparison.Ordinal);
        Assert.Contains("the build failed", result.Printed, StringComparison.Ordinal);
        result = Run(path, temp.Path, "window-passes.ps1", "-Run", "-Only", "nothing");
        Assert.Contains("No app or script folder is named nothing", result.Printed, StringComparison.Ordinal);
    }

    /// <summary>The run that plays the real runner watches the lock and the holder file the runner names, or its limit would start at the ask again.</summary>
    [Fact]
    public void The_run_after_the_lock_watches_the_lock_and_the_holder_file_the_runner_names()
    {
        var runLock = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "tools", "AxAutomate", "RunLock.cs"));
        Assert.Contains($"private const string Name = \"{WindowRunLock}\";", runLock, StringComparison.Ordinal);
        Assert.Contains($"public const string HolderFolder = \"{HolderFolder}\";", runLock, StringComparison.Ordinal);
        Assert.Contains("Path.Combine(Path.GetTempPath(), HolderFolder, name + \".json\")", runLock, StringComparison.Ordinal);
    }

    [Fact]
    public void The_helper_and_the_runner_name_the_snapshots_file_alike()
    {
        var helper = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "tools", "window-run.ps1"));
        var runner = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "tools", "AxAutomate", "RecordRun.cs"));
        Assert.Contains("$script:SnapshotMarker = '.axkit-snapshot'", helper, StringComparison.Ordinal);
        Assert.Contains("public const string SnapshotMarker = \".axkit-snapshot\";", runner, StringComparison.Ordinal);
        // Played from the snapshot: the runner, the program and the scripts all come from its folder.
        Assert.Contains("& $Runner $target --exe $Exe --repository $Root --record --record-file $Played", helper, StringComparison.Ordinal);
    }
}
