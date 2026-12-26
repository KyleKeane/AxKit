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
    public void After_away_a_window_is_brought_back_only_while_it_shows()
    {
        Assert.True(Front.BringsBackAfterAway(windowShows: true));
        Assert.False(Front.BringsBackAfterAway(windowShows: false));
        Assert.Contains("not brought back", Front.AwayHidden);
    }

    [Fact]
    public void Away_with_NVDA_leaves_for_a_window_of_the_runner_and_on_the_hidden_desktop_does_not()
    {
        Assert.True(Front.LeavesToRunnersWindow(nvda: true));
        Assert.False(Front.LeavesToRunnersWindow(nvda: false));
        Assert.Equal("axKit test run, another window", RunnerWindow.Title);
        Assert.True(Front.LeftForRunner(foregroundProcess: 7, runnerProcess: 7));
        Assert.False(Front.LeftForRunner(foregroundProcess: 8, runnerProcess: 7));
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
    /// The pass counts NVDA as running only in its own session, never an update's temporary copy, and only on an
    /// unlocked screen: on 2026-12-21 the NVDA of the sign-in screen, in another session, let a pass start while this
    /// session ran nvda_noUIAccess, which loads no add-on, and nothing could be heard. Read off the source: no test
    /// can start NVDA.
    /// </summary>
    [Fact]
    public void Nvda_pass_counts_only_the_nvda_of_its_own_session_on_an_unlocked_screen()
    {
        var script = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "nvda-pass.ps1"));
        Assert.Contains("$session = (Get-Process -Id $PID).SessionId", script, StringComparison.Ordinal);
        Assert.Contains("Where-Object { $_.SessionId -eq $session }", script, StringComparison.Ordinal);
        Assert.Contains("$_.ProcessName -eq 'nvda'", script, StringComparison.Ordinal);
        Assert.Contains("$_.ProcessName -like 'nvda_*'", script, StringComparison.Ordinal);
        Assert.Contains("OpenInputDesktop(0, false, 0x0001)", script, StringComparison.Ordinal);
        Assert.Contains("CloseDesktop(desktop)", script, StringComparison.Ordinal);
        Assert.Contains("[AxKitNvdaPass.InputDesktop]::Name() -ne 'Default'", script, StringComparison.Ordinal);
        // The old check, any process named nvda in any session, is gone.
        Assert.DoesNotContain("if (-not (Get-Process nvda", script, StringComparison.Ordinal);
        // A listing needs no NVDA: -List ends before the check.
        var listing = script.IndexOf("if ($List) {", StringComparison.Ordinal);
        var called = System.Text.RegularExpressions.Regex.Match(script, @"^Assert-NvdaForThePass\r?$", System.Text.RegularExpressions.RegexOptions.Multiline);
        Assert.True(listing >= 0 && called.Success && listing < called.Index, "-List must end the script before NVDA is checked");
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
        // The release in the finally, the last of the runner's: the one before it gives the lock back when the test
        // runs did not end, before any capture's file is touched.
        var released = program.LastIndexOf("runLock.ReleaseMutex();", StringComparison.Ordinal);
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
    /// The test runs take locks of their own (measured 2026-12-20, RunLock.TestRuns): one of the computer's test-run
    /// slots, as many as RunLock.cs says and named as it names them, and the checkout's own lock, since two runs of one
    /// checkout build into the same bin; not the window runs' lock, since a run on the hidden desktop goes on beside the
    /// tests. test.ps1 takes them before it starts the tests and releases them after them, and an abandoned one (a run
    /// that was ended) is the next run's.
    /// </summary>
    [Fact]
    public void The_tests_take_a_slot_of_the_computer_and_their_checkouts_lock()
    {
        var root = SourceTexts.RepositoryRoot();
        var runLock = File.ReadAllText(Path.Combine(root, "tools", "AxAutomate", "RunLock.cs"));
        var count = System.Text.RegularExpressions.Regex.Match(runLock, @"public const int TestRuns = (\d+);");
        Assert.True(count.Success, "The number of test runs was not found in tools/AxAutomate/RunLock.cs");
        var slot = System.Text.RegularExpressions.Regex.Match(runLock, "TestRunSlot\\(int number\\) => \"([^\"]+)\" \\+ number;");
        Assert.True(slot.Success, "The name of a test run's slot was not found in tools/AxAutomate/RunLock.cs");
        var windowLock = System.Text.RegularExpressions.Regex.Match(runLock, "private const string Name = \"([^\"]+)\";");
        Assert.True(windowLock.Success, "The window runs' lock was not found in tools/AxAutomate/RunLock.cs");

        // The count and the wait stand once, in tools/test-slot.ps1, which test.ps1 and tools/planted-faults.ps1 read in.
        var slotFile = File.ReadAllText(Path.Combine(root, "tools", "test-slot.ps1"));
        Assert.Contains($"$testRuns = {count.Groups[1].Value}\r\n", slotFile.ReplaceLineEndings("\r\n"), StringComparison.Ordinal);
        Assert.Contains("function Wait-AnyLock(", slotFile, StringComparison.Ordinal);
        Assert.Contains("AbandonedMutexException", slotFile, StringComparison.Ordinal);

        var script = File.ReadAllText(Path.Combine(root, "test.ps1"));
        var loaded = script.IndexOf(". (Join-Path $root 'tools\\test-slot.ps1')", StringComparison.Ordinal);
        Assert.True(loaded >= 0, "test.ps1 does not read in tools/test-slot.ps1");
        Assert.DoesNotContain("$testRuns = ", script, StringComparison.Ordinal);
        Assert.DoesNotContain("function Wait-AnyLock", script, StringComparison.Ordinal);
        var slots = script.IndexOf($"System.Threading.Mutex($false, ('{slot.Groups[1].Value}' + $_))", StringComparison.Ordinal);
        Assert.True(slots > loaded, $"test.ps1 does not name the slots as RunLock.cs does, {slot.Groups[1].Value}<n>, after reading in their count");
        var checkout = script.IndexOf($"System.Threading.Mutex($false, ('{slot.Groups[1].Value}Checkout.' + $checkoutMark))", StringComparison.Ordinal);
        Assert.True(checkout >= 0, "test.ps1 does not take the checkout's own lock");
        Assert.DoesNotContain(windowLock.Groups[1].Value, script, StringComparison.Ordinal);

        // The slot taken keeps its holder file, named as the slots are, and loses it before the slot is let go.
        Assert.Contains($"return '{slot.Groups[1].Value}' + $Number", slotFile, StringComparison.Ordinal);
        Assert.Contains("$slotNames = @(1..$testRuns | ForEach-Object { Get-TestSlotName $_ })", script, StringComparison.Ordinal);
        Assert.Contains("$slot = Wait-AnyLock $slots ([TimeSpan]::Zero) $slotNames $slotHolder", script, StringComparison.Ordinal);
        Assert.Contains("$slot = Wait-AnyLock $slots $limit $slotNames $slotHolder", script, StringComparison.Ordinal);
        var unheld = script.IndexOf("Remove-LockHolder $slotNames[$slot]", StringComparison.Ordinal);
        Assert.True(unheld >= 0 && unheld < script.IndexOf("$slots[$slot].ReleaseMutex()", StringComparison.Ordinal), "test.ps1 does not take its holder file away before it lets its slot go");

        var planted = File.ReadAllText(Path.Combine(root, "tools", "planted-faults.ps1"));
        Assert.Contains(". (Join-Path $root 'tools\\test-slot.ps1')", planted, StringComparison.Ordinal);
        Assert.Contains($"@(1..$testRuns | ForEach-Object {{ New-Object System.Threading.Mutex($false, ('{slot.Groups[1].Value}' + $_)) }})", planted, StringComparison.Ordinal);
        Assert.DoesNotContain("function Wait-", planted, StringComparison.Ordinal);

        var taken = script.IndexOf("$slot = Wait-AnyLock $slots", StringComparison.Ordinal);
        Assert.True(taken > checkout && taken > slots, "test.ps1 does not wait for a slot after making its locks");
        var released = script.IndexOf("$slots[$slot].ReleaseMutex()", StringComparison.Ordinal);
        Assert.True(released > taken, "test.ps1 does not release its slot after taking it");
        Assert.True(script.IndexOf("$checkoutLock.ReleaseMutex()", released, StringComparison.Ordinal) > released, "test.ps1 does not release the checkout's lock after the slot");
        var started = 0;
        for (var at = script.IndexOf("Invoke-OnOwnDesktop dotnet test", StringComparison.Ordinal); at >= 0; at = script.IndexOf("Invoke-OnOwnDesktop dotnet test", at + 1, StringComparison.Ordinal))
        {
            started++;
            Assert.True(at > taken && at < released, $"test.ps1 starts tests outside its locks, at character {at}");
        }

        Assert.True(started >= 2, "test.ps1 no longer starts the tests where this test looks: it reads nothing");
    }

    /// <summary>
    /// A pass with NVDA plays with no test run beside it: the runner takes every test run's slot after the window runs'
    /// lock, only under --nvda, and gives them back before that lock in the same finally.
    /// </summary>
    [Fact]
    public void A_pass_with_nvda_takes_every_test_runs_slot()
    {
        var program = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "tools", "AxAutomate", "Program.cs"));
        var windowLock = program.IndexOf("RunLock.Take(", StringComparison.Ordinal);
        var slots = program.IndexOf("Run.Nvda ? RunLock.TakeTestRuns(", StringComparison.Ordinal);
        Assert.True(windowLock >= 0 && slots > windowLock, "The runner does not take the test runs' slots under --nvda after the window runs' lock");
        var given = program.IndexOf("RunLock.Release(testRuns);", StringComparison.Ordinal);
        var released = program.LastIndexOf("runLock.ReleaseMutex();", StringComparison.Ordinal);
        Assert.True(given > slots && given < released, "The runner does not give the slots back before the window runs' lock");
    }

    /// <summary>
    /// The runner and tools/test-slot.ps1 keep their holder files alike (2026-12-25): in one folder under the temporary
    /// folder, a file a lock named by it; the runner writes its lock's file once it took it and each slot's once taken,
    /// takes a slot's away before it lets the slot go and its lock's when it ends, says whom a wait waits for, and
    /// tools/slots.ps1 reads the locks by the same names.
    /// </summary>
    [Fact]
    public void The_runner_and_the_test_runs_keep_their_holder_files_alike()
    {
        var root = SourceTexts.RepositoryRoot();
        var runLock = File.ReadAllText(Path.Combine(root, "tools", "AxAutomate", "RunLock.cs"));
        var folder = System.Text.RegularExpressions.Regex.Match(runLock, "public const string HolderFolder = \"([^\"]+)\";");
        Assert.True(folder.Success, "The holder files' folder was not found in tools/AxAutomate/RunLock.cs");
        var windowLock = System.Text.RegularExpressions.Regex.Match(runLock, "private const string Name = \"([^\"]+)\";");
        Assert.True(windowLock.Success, "The window runs' lock was not found in tools/AxAutomate/RunLock.cs");
        Assert.Contains("Path.Combine(Path.GetTempPath(), HolderFolder, name + \".json\")", runLock, StringComparison.Ordinal);

        var slotFile = File.ReadAllText(Path.Combine(root, "tools", "test-slot.ps1"));
        Assert.Contains($"$lockHolderFolder = Join-Path ([IO.Path]::GetTempPath()) '{folder.Groups[1].Value}'", slotFile, StringComparison.Ordinal);
        Assert.Contains($"$windowRunLock = '{windowLock.Groups[1].Value}'", slotFile, StringComparison.Ordinal);
        Assert.Contains("return (Join-Path $lockHolderFolder ($Name + '.json'))", slotFile, StringComparison.Ordinal);

        // The runner: the lock's file once taken, gone with the process; each slot's once taken, gone before its release.
        var take = runLock.IndexOf("public static Mutex? Take(", StringComparison.Ordinal);
        var written = runLock.IndexOf("WriteHolder(Name);", take, StringComparison.Ordinal);
        Assert.True(take >= 0 && written > take, "The runner does not write its lock's holder file once it took the lock");
        Assert.Contains("AppDomain.CurrentDomain.ProcessExit += (_, _) => RemoveHolder(Name);", runLock, StringComparison.Ordinal);
        Assert.Contains("WriteHolder(TestRunSlot(number));", runLock, StringComparison.Ordinal);
        var removed = runLock.IndexOf("RemoveHolder(TestRunSlot(index + 1));", StringComparison.Ordinal);
        Assert.True(removed >= 0 && removed < runLock.IndexOf("slots[index].ReleaseMutex();", StringComparison.Ordinal), "The runner does not take a slot's holder file away before it lets the slot go");
        Assert.Contains("say(WaitingFor([Name]));", runLock, StringComparison.Ordinal);
        Assert.Contains("File.Move(temporary, path, overwrite: true);", runLock, StringComparison.Ordinal);

        var slots = File.ReadAllText(Path.Combine(root, "tools", "slots.ps1"));
        Assert.Contains("$lockNames = @(1..$testRuns | ForEach-Object { Get-TestSlotName $_ }) + @($windowRunLock)", slots, StringComparison.Ordinal);
        Assert.DoesNotContain("[switch]$Check", slots, StringComparison.Ordinal);
    }

    /// <summary>A driver of tools/test-slot.ps1's holder files, run by Windows PowerShell with the child's TEMP a folder of the test's own.</summary>
    private const string HolderDriver = """
        param([string]$Helper, [string]$Held, [string]$Free)
        $ErrorActionPreference = 'Stop'
        . $Helper
        # Held by the test, which wrote its holder file: the wait says whom it waits for, takes nothing, and the file of
        # another process stays.
        $heldLock = New-Object System.Threading.Mutex($false, $Held)
        $at = Wait-AnyLock @($heldLock) ([TimeSpan]::FromMilliseconds(300)) @($Held) (New-LockHolder 'driver.ps1' 'C:\work\agent-one')
        "waited: $at"
        Remove-LockHolder $Held
        "kept: $(Test-Path -LiteralPath (Get-LockHolderPath $Held))"
        # Free: taken, its file written whole and read back, taken away before the lock is let go.
        $freeLock = New-Object System.Threading.Mutex($false, $Free)
        $at = Wait-AnyLock @($freeLock) ([TimeSpan]::Zero) @($Free) (New-LockHolder 'driver.ps1 -Only AxKit' 'C:\work\agent-one')
        "taken: $at"
        $holder = Read-LockHolder $Free
        "who: $($holder.who)"
        "ours: $($holder.process -eq $PID)"
        "stale: $($holder.stale)"
        "line: $(Format-LockHolder $holder)"
        "temporary: $(@(Get-ChildItem -LiteralPath $lockHolderFolder -Filter '*.tmp').Count)"
        Remove-LockHolder $Free
        $freeLock.ReleaseMutex()
        "gone: $(-not (Test-Path -LiteralPath (Get-LockHolderPath $Free)))"
        # Stale: a process that has ended, and a process id that now names a later process.
        [IO.File]::WriteAllText((Get-LockHolderPath 'Ended'), '{"lock":"Ended","who":"test.ps1","where":"C:\\work\\agent-two","process":2147483647,"since":"2026-12-25T10:00:00Z"}')
        "ended: $((Read-LockHolder 'Ended').stale)"
        [IO.File]::WriteAllText((Get-LockHolderPath 'Reused'), ('{"lock":"Reused","who":"test.ps1","where":"C:\\work\\agent-two","process":' + $PID + ',"since":"2000-01-01T00:00:00Z"}'))
        "reused: $((Read-LockHolder 'Reused').stale)"
        "command: $(Format-HolderCommand 'test.ps1' ([ordered]@{ Only = 'AxKit'; All = [switch]$true; Class = @('GuardTests', 'ItemScript') }))"
        exit 0
        """;

    /// <summary>
    /// tools/test-slot.ps1's holder files, run: a wait for a held lock says once whom it waits for, from the holder's
    /// file; a lock taken gets its file, whole, naming who, the folder by its last part, this process and since when;
    /// the file goes before the lock is let go, and a file of another process is left; a file whose process has ended,
    /// or whose process id names a later process, is stale.
    /// </summary>
    [Fact]
    public void The_test_slots_holder_file_names_who_holds_it_and_goes_with_the_lock()
    {
        using var temp = new TempFolder("axautomate-holders");
        var driver = temp.File("driver.ps1", HolderDriver);
        var held = "AxKit.Test.Held." + Guid.NewGuid().ToString("N");
        var free = "AxKit.Test.Free." + Guid.NewGuid().ToString("N");
        temp.File(Path.Combine("axkit-locks", held + ".json"), $"{{\"lock\":\"{held}\",\"who\":\"the test\",\"where\":\"C:\\\\work\\\\agent-three\",\"process\":{Environment.ProcessId},\"since\":\"{DateTime.UtcNow.AddMinutes(1).ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", System.Globalization.CultureInfo.InvariantCulture)}\"}}");
        using var heldLock = new Mutex(false, held);
        Assert.True(heldLock.WaitOne(0));
        AxKit.Core.ProcessResult result;
        try
        {
            result = RunPowerShell(temp.Path, driver, "-Helper", Path.Combine(SourceTexts.RepositoryRoot(), "tools", "test-slot.ps1"), "-Held", held, "-Free", free);
        }
        finally
        {
            heldLock.ReleaseMutex();
        }

        Assert.True(result.ExitCode == 0, result.Printed + result.Error);
        var lines = result.Printed.ReplaceLineEndings("\n").Split('\n');
        var waiting = Assert.Single(lines, line => line.StartsWith("Waiting for: ", StringComparison.Ordinal));
        Assert.StartsWith($"Waiting for: {held} held by the test, from agent-three, process {Environment.ProcessId}, since ", waiting, StringComparison.Ordinal);
        Assert.Contains("waited: -1", lines);
        Assert.Contains("kept: True", lines);
        Assert.Contains("taken: 0", lines);
        Assert.Contains("who: driver.ps1 -Only AxKit", lines);
        Assert.Contains("ours: True", lines);
        Assert.Contains("stale: False", lines);
        var line = Assert.Single(lines, text => text.StartsWith("line: ", StringComparison.Ordinal));
        Assert.Matches(@"^line: driver\.ps1 -Only AxKit, from agent-one, process \d+, since \d{4}-\d\d-\d\dT\d\d:\d\d:\d\dZ$", line);
        Assert.Contains("temporary: 0", lines);
        Assert.Contains("gone: True", lines);
        Assert.Contains("ended: True", lines);
        Assert.Contains("reused: True", lines);
        Assert.Contains("command: test.ps1 -Only AxKit -All -Class GuardTests,ItemScript", lines);
    }

    /// <summary>tools/slots.ps1 prints one line a slot and one for the window runs' lock, free or held, and names a holder file whose process has ended stale.</summary>
    [Fact]
    public void Slots_prints_one_line_a_lock_and_names_a_stale_holder_file()
    {
        using var temp = new TempFolder("axautomate-slots");
        temp.File(Path.Combine("axkit-locks", "AxKit.AxAutomate.WindowRun.json"), "{\"lock\":\"AxKit.AxAutomate.WindowRun\",\"who\":\"AxAutomate, a window run on the hidden desktop\",\"where\":\"C:\\\\work\\\\agent-two\",\"process\":2147483647,\"since\":\"2026-12-25T10:00:00Z\"}");
        var result = RunPowerShell(temp.Path, Path.Combine(SourceTexts.RepositoryRoot(), "tools", "slots.ps1"));
        Assert.True(result.ExitCode == 0, result.Printed + result.Error);
        var lines = result.Printed.ReplaceLineEndings("\n").Split('\n', StringSplitOptions.RemoveEmptyEntries);
        var runLock = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "tools", "AxAutomate", "RunLock.cs"));
        var count = int.Parse(System.Text.RegularExpressions.Regex.Match(runLock, @"public const int TestRuns = (\d+);").Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal(count + 1, lines.Length);
        for (var number = 1; number <= count; number++)
        {
            Assert.Matches($@"^AxKit\.TestRun\.{number}: (free|held)", lines[number - 1]);
        }

        Assert.True(System.Text.RegularExpressions.Regex.IsMatch(lines[count], @"^AxKit\.AxAutomate\.WindowRun: (free; a stale holder file names |held; its holder file is stale \()AxAutomate, a window run on the hidden desktop, from agent-two, process 2147483647, since 2026-12-25T10:00:00Z"), "slots.ps1 printed: " + lines[count]);
    }

    /// <summary>A script run by Windows PowerShell with the child's TEMP the folder given, so that its holder files are the test's own.</summary>
    private static AxKit.Core.ProcessResult RunPowerShell(string temp, string script, params string[] arguments)
    {
        var start = new System.Diagnostics.ProcessStartInfo(AxKit.Core.SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", script }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        start.Environment["TEMP"] = temp;
        start.Environment["TMP"] = temp;
        var result = AxKit.Core.ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, $"{Path.GetFileName(script)} did not end");
        return result;
    }
}
