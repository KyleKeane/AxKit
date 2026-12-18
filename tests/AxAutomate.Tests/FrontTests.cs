using AxAutomate.Core;

namespace AxAutomate.Tests;

/// <summary>
/// The NVDA tier's rules of the foreground (Front, docs/axKit/automation.md section 3): when the runner asks, when it
/// takes the foreground itself, when the whole run stops, and when Escape leaves a menu.
/// </summary>
[Trait("Holds", "workflows")]
public sealed class FrontTests
{
    [Fact]
    public void The_window_is_asked_first_and_the_runner_takes_the_foreground_twice_at_most()
    {
        var moves = Enumerable.Range(0, Front.Looks).Select(Front.At).ToList();
        Assert.Equal(FrontMove.Ask, moves[0]);
        Assert.Equal(1, moves.Count(move => move == FrontMove.Ask));
        // Each take is an Alt key press that reaches the window in front: two a step, never more.
        Assert.Equal(2, moves.Count(move => move == FrontMove.Take));
        Assert.True(moves.IndexOf(FrontMove.Take) > 0);
        // After the last take there are looks left to see the window come up.
        Assert.True(moves.LastIndexOf(FrontMove.Take) < Front.Looks - 5);
    }

    [Fact]
    public void The_run_stops_only_when_its_first_shown_window_cannot_come_to_the_front()
    {
        Assert.True(Front.StopsRun(inFront: false, everInFront: false, windowShows: true));
        // In front: nothing to stop.
        Assert.False(Front.StopsRun(inFront: true, everInFront: false, windowShows: true));
        // A window of the run was in front before: this failure is one step's, and the run goes on.
        Assert.False(Front.StopsRun(inFront: false, everInFront: true, windowShows: true));
        // A background app started hidden shows no window and is never brought to the front.
        Assert.False(Front.StopsRun(inFront: false, everInFront: false, windowShows: false));
    }

    [Fact]
    public void After_a_start_a_use_or_an_adopt_the_window_made_current_must_itself_be_in_front()
    {
        // Another window of the run is in front, the current one shows: not in front yet, or the keys of the next
        // steps go to the other window.
        Assert.False(Front.Is(own: true, currentShows: true, currentInFront: false, anyOfRunInFront: true));
        Assert.True(Front.Is(own: true, currentShows: true, currentInFront: true, anyOfRunInFront: true));
        // A current window that shows nothing cannot come to the front: any window of the run counts.
        Assert.True(Front.Is(own: true, currentShows: false, currentInFront: false, anyOfRunInFront: true));
        Assert.False(Front.Is(own: true, currentShows: false, currentInFront: false, anyOfRunInFront: false));
        // Before a key, any window of the run: a key may be meant for a window another one opened.
        Assert.True(Front.Is(own: false, currentShows: true, currentInFront: false, anyOfRunInFront: true));
        Assert.False(Front.Is(own: false, currentShows: true, currentInFront: false, anyOfRunInFront: false));
        // The step that could not bring its window in front of another of the run says so in one line.
        Assert.DoesNotContain('\n', Front.AnotherOfTheRun);
        Assert.Contains("another window of the run", Front.AnotherOfTheRun, StringComparison.Ordinal);
    }

    [Fact]
    public void A_stopped_run_says_one_plain_line_that_nvda_pass_shows()
    {
        var line = Front.CannotTake("explorer");
        Assert.StartsWith("The NVDA tier could not bring its window to the front: ", line, StringComparison.Ordinal);
        Assert.Contains("explorer", line, StringComparison.Ordinal);
        Assert.DoesNotContain('\n', line);
    }

    [Fact]
    public void Escape_leaves_a_menu_only_in_the_runs_own_window_in_front()
    {
        Assert.True(Front.LeavesMenu(windowInFront: true, menuActive: true));
        Assert.False(Front.LeavesMenu(windowInFront: true, menuActive: false));
        // Never a key to a window outside the run.
        Assert.False(Front.LeavesMenu(windowInFront: false, menuActive: true));
    }

    [Fact]
    public void Nvda_pass_shows_the_stopped_runs_lines()
    {
        var script = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "nvda-pass.ps1"));
        Assert.Contains("|STOPPED|", script, StringComparison.Ordinal);
        Assert.Contains("|The NVDA tier|", script, StringComparison.Ordinal);
    }

    /// <summary>
    /// The files of NVDA's capture (the flag that turns it on, its log) are touched only by a run that holds the run
    /// lock, so only by the one run there is: a run started on the hidden desktop while a pass with NVDA ran took the
    /// flag away before it waited for the lock, and the pass heard nothing from then on (2026-12-13).
    /// </summary>
    [Fact]
    public void The_captures_files_are_touched_only_under_the_run_lock()
    {
        var program = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "tools", "AxAutomate", "Program.cs"));
        var taken = program.IndexOf("RunLock.Take(", StringComparison.Ordinal);
        var released = program.IndexOf("runLock.ReleaseMutex();", StringComparison.Ordinal);
        Assert.True(taken >= 0 && released > taken, "The run lock's taking and release were not found in the runner");
        var touched = 0;
        foreach (var file in new[] { "Speech.FlagPath", "Speech.LogPath" })
        {
            for (var at = program.IndexOf(file, StringComparison.Ordinal); at >= 0; at = program.IndexOf(file, at + 1, StringComparison.Ordinal))
            {
                touched++;
                Assert.True(at > taken && at < released, $"{file} is used outside the run lock, at character {at} of tools/AxAutomate/Program.cs");
            }
        }

        Assert.True(touched >= 4, "The runner no longer names the capture's files: this test reads nothing");
        // No other source touches them: the engine reads the log, and names the two paths once.
        var root = SourceTexts.RepositoryRoot();
        foreach (var path in Directory.GetFiles(Path.Combine(root, "tools"), "*.cs", SearchOption.AllDirectories).Concat(Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories)))
        {
            var relative = Path.GetRelativePath(root, path).Replace('\\', '/');
            if (relative.Contains("/bin/", StringComparison.Ordinal) || relative.Contains("/obj/", StringComparison.Ordinal) || relative is "tools/AxAutomate/Program.cs" or "src/AxAutomate.Core/Speech.cs")
            {
                continue;
            }

            Assert.DoesNotContain("Speech.FlagPath", File.ReadAllText(path), StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// The tests run under the window runner's lock, by its name, so that a test run and a window run never go on
    /// beside each other on the computer (a test run beside a window pass failed a timing check, 2026-12-16):
    /// test.ps1 takes the mutex before it starts the tests and releases it after them.
    /// </summary>
    [Fact]
    public void The_tests_run_under_the_window_runs_lock()
    {
        var root = SourceTexts.RepositoryRoot();
        var runLock = File.ReadAllText(Path.Combine(root, "tools", "AxAutomate", "RunLock.cs"));
        var name = System.Text.RegularExpressions.Regex.Match(runLock, "private const string Name = \"([^\"]+)\";");
        Assert.True(name.Success, "The run lock's name was not found in tools/AxAutomate/RunLock.cs");

        var script = File.ReadAllText(Path.Combine(root, "test.ps1"));
        var taken = script.IndexOf($"System.Threading.Mutex($false, '{name.Groups[1].Value}')", StringComparison.Ordinal);
        Assert.True(taken >= 0, $"test.ps1 does not take the run lock by its name, {name.Groups[1].Value}");
        var released = script.IndexOf("$runLock.ReleaseMutex()", StringComparison.Ordinal);
        Assert.True(released > taken, "test.ps1 does not release the run lock after taking it");
        var started = 0;
        for (var at = script.IndexOf("Invoke-OnOwnDesktop dotnet test", StringComparison.Ordinal); at >= 0; at = script.IndexOf("Invoke-OnOwnDesktop dotnet test", at + 1, StringComparison.Ordinal))
        {
            started++;
            Assert.True(at > taken && at < released, $"test.ps1 starts tests outside the run lock, at character {at}");
        }

        Assert.True(started >= 2, "test.ps1 no longer starts the tests where this test looks: it reads nothing");
    }
}
