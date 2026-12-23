namespace AxAutomate;

/// <summary>
/// One window run at a time on a computer (docs/axKit/user-workflows.md WF-D-29): the runs share the clipboard and the
/// system hotkeys, and several agents may start runs from worktrees of their own in the same hour. A named system
/// mutex; a run that does not get it at once says so, once, and waits. The NVDA tier takes the same one, so no hidden
/// run starts under a pass and no pass starts under a hidden run. The test runs (test.ps1) take locks of their own,
/// named here too: <see cref="TestRuns"/> slots on the computer, so that a window run on the hidden desktop goes on
/// beside them, and a pass with NVDA takes every slot, so that no test run goes on beside it.
/// </summary>
internal static class RunLock
{
    /// <summary>The mutex every window run takes around its scripts (the build before them runs beside other runs).</summary>
    private const string Name = "AxKit.AxAutomate.WindowRun";

    /// <summary>
    /// How many test runs go on at once on the computer; tools\test-slot.ps1's <c>$testRuns</c> (read in by test.ps1
    /// and tools\planted-faults.ps1) is the same number, and
    /// <c>FrontTests</c> holds the two equal. Measured on 2026-12-20 on the development computer (19.5 GB, 8 logical
    /// processors), <c>test.ps1 AxKit</c> in copies of one worktree, beside the other builders' own work: alone 123 s,
    /// 13.7 GB free at the least; two at once 300 to 320 s each, 11.4 GB free, every test passing, and with a window run
    /// beside them its 24 scripts passing too; three at once 360 to 390 s each, 10.3 GB free, and with a window run beside
    /// them a script of held keys failed (axCalc's 07-held-enter.txt, a notice not open within 10 s). The processors are
    /// full from two runs on, so a third only slows the others; the memory is never what runs short. Two saves the wait
    /// of a short run behind a long one, the window runs keep going beside them, and nothing failed.
    /// </summary>
    public const int TestRuns = 2;

    /// <summary>The name of a test run's slot, from 1 to <see cref="TestRuns"/>; test.ps1 names them the same.</summary>
    public static string TestRunSlot(int number) => "AxKit.TestRun." + number;

    /// <summary>Said once by a run that has to wait.</summary>
    public const string Waiting = "Waiting for another window run to end: one plays at a time, since the clipboard and the system hotkeys are shared.";

    /// <summary>Said once by a pass with NVDA that has to wait for the test runs.</summary>
    public const string WaitingForTests = "Waiting for the test runs on this computer to end: a pass with NVDA plays with none beside it.";

    /// <summary>Said by a run that waited the whole limit; such a run ends as one that could not start.</summary>
    public const string GaveUp = "Another window run did not end within 60 minutes.";

    /// <summary>Said by a pass with NVDA that waited the whole limit for the test runs.</summary>
    public const string TestsGaveUp = "The test runs on this computer did not end within 60 minutes.";

    /// <summary>
    /// The lock, taken on the calling thread, which also releases it (ReleaseMutex, then Dispose); null when another
    /// run still held it after the limit. A mutex abandoned by a run that was ended counts as taken: it is this run's.
    /// </summary>
    public static Mutex? Take(TimeSpan limit, Action<string> say) => TakeOne(Name, limit, () => say(Waiting));

    /// <summary>
    /// Every test run's slot, for a pass with NVDA, taken in order on the calling thread, which also releases them; null
    /// when one was still held after the limit (those already taken are then given back). A test run holds one slot
    /// only, so taking them in order waits for no one twice and never meets another taker halfway.
    /// </summary>
    public static List<Mutex>? TakeTestRuns(TimeSpan limit, Action<string> say)
    {
        var until = DateTime.UtcNow + limit;
        var said = false;
        var taken = new List<Mutex>();
        for (var number = 1; number <= TestRuns; number++)
        {
            var left = until - DateTime.UtcNow;
            var slot = TakeOne(TestRunSlot(number), left > TimeSpan.Zero ? left : TimeSpan.Zero, () =>
            {
                if (!said)
                {
                    say(WaitingForTests);
                    said = true;
                }
            });
            if (slot is null)
            {
                Release(taken);
                return null;
            }

            taken.Add(slot);
        }

        return taken;
    }

    /// <summary>Gives back the slots <see cref="TakeTestRuns"/> took, on the thread that took them.</summary>
    public static void Release(List<Mutex> slots)
    {
        foreach (var slot in slots)
        {
            slot.ReleaseMutex();
            slot.Dispose();
        }

        slots.Clear();
    }

    /// <summary>One named mutex taken: at once, or after <paramref name="waiting"/> and a wait of the limit at most; an abandoned one is this run's.</summary>
    private static Mutex? TakeOne(string name, TimeSpan limit, Action waiting)
    {
        var mutex = new Mutex(false, name);
        try
        {
            if (mutex.WaitOne(0))
            {
                return mutex;
            }

            waiting();
            if (mutex.WaitOne(limit))
            {
                return mutex;
            }
        }
        catch (AbandonedMutexException)
        {
            // The run that held it ended without releasing it: the wait that threw this owns the mutex.
            return mutex;
        }

        mutex.Dispose();
        return null;
    }
}
