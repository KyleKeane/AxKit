using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using AxAutomate.Core;

namespace AxAutomate;

/// <summary>
/// One window run at a time on a computer (docs/axKit/user-workflows.md WF-D-29): the runs share the clipboard and the
/// system hotkeys, and several agents may start runs from worktrees of their own in the same hour. A named system
/// mutex; a run that does not get it at once says so, once, and waits. The NVDA tier takes the same one, so no hidden
/// run starts under a pass and no pass starts under a hidden run. The test runs (test.ps1) take locks of their own,
/// named here too: <see cref="TestRuns"/> slots on the computer, so that a window run on the hidden desktop goes on
/// beside them, and a pass with NVDA takes every slot, so that no test run goes on beside it.
/// While it holds a lock, a run keeps its holder file (<see cref="HolderFolder"/>, as tools\test-slot.ps1 keeps the
/// test runs'): who holds it, from which worktree or checkout, the process id and since when, so that a wait says whom
/// it waits for and tools\slots.ps1 prints them. The file is information only: the mutex alone decides, and a file a
/// crash left behind blocks no one.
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
    public static Mutex? Take(TimeSpan limit, Action<string> say)
    {
        var mutex = TakeOne(Name, limit, () =>
        {
            say(Waiting);
            say(WaitingFor([Name]));
        });
        if (mutex is not null)
        {
            WriteHolder(Name);
            // The runner lets the lock go in its own finally (Program.cs) and ends right after: the file goes with the
            // process. A run that was killed leaves it, and it is then stale.
            AppDomain.CurrentDomain.ProcessExit += (_, _) => RemoveHolder(Name);
        }

        return mutex;
    }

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
                    say(WaitingFor(Enumerable.Range(1, TestRuns).Select(TestRunSlot).ToList()));
                    said = true;
                }
            });
            if (slot is null)
            {
                Release(taken);
                return null;
            }

            WriteHolder(TestRunSlot(number));
            taken.Add(slot);
        }

        return taken;
    }

    /// <summary>
    /// Gives back the slots <see cref="TakeTestRuns"/> took, on the thread that took them, each holder file first. They
    /// were taken in order from the first, so the slot at index i is number i + 1.
    /// </summary>
    public static void Release(List<Mutex> slots)
    {
        for (var index = 0; index < slots.Count; index++)
        {
            RemoveHolder(TestRunSlot(index + 1));
            slots[index].ReleaseMutex();
            slots[index].Dispose();
        }

        slots.Clear();
    }

    /// <summary>
    /// The folder of the holder files under the temporary folder, one file a lock, named by the lock's name with .json;
    /// tools\test-slot.ps1's <c>$lockHolderFolder</c> is the same, and <c>FrontTests</c> holds the two equal.
    /// </summary>
    public const string HolderFolder = "axkit-locks";

    /// <summary>The holder file of a lock.</summary>
    public static string HolderPath(string name) => Path.Combine(Path.GetTempPath(), HolderFolder, name + ".json");

    /// <summary>One line on whom a wait waits for: each lock's name with what its holder file says.</summary>
    public static string WaitingFor(IReadOnlyList<string> names) => "Waiting for: " + string.Join("; ", names.Select(name => name + " " + HeldWords(name))) + ".";

    /// <summary>
    /// What is known of a lock that is held, in the words tools\test-slot.ps1's Get-HeldLockWords gives: by whom, or
    /// that no holder file says, or that the file is stale.
    /// </summary>
    public static string HeldWords(string name)
    {
        var holder = ReadHolder(name);
        if (holder is null)
        {
            return "held by a run that keeps no holder file";
        }

        return holder.Stale ? $"held; its holder file is stale ({holder.Words}, whose process has ended)" : "held by " + holder.Words;
    }

    /// <summary>What a holder file says: in words (who, from which folder by its last part, process, since), and whether it is stale.</summary>
    private sealed record Holder(string Words, bool Stale);

    /// <summary>
    /// The holder file of a lock this process has just taken, written whole: a temporary file, then moved over the
    /// old one. Who: the runner and its kind of run; where: the repository it plays for. An error is swallowed: a run
    /// never stops for its holder file.
    /// </summary>
    private static void WriteHolder(string name)
    {
        var path = HolderPath(name);
        var temporary = path + "." + Environment.ProcessId + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var where = Environment.GetEnvironmentVariable(StreamStandIn.RepositoryVariable) is { Length: > 0 } repository
                ? repository
                : RunOptions.FindRepository() ?? Environment.CurrentDirectory;
            using (var stream = File.Create(temporary))
            using (var json = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
            {
                json.WriteStartObject();
                json.WriteString("lock", name);
                json.WriteString("who", Run.Nvda ? "AxAutomate, a pass with NVDA" : "AxAutomate, a window run on the hidden desktop");
                json.WriteString("where", where);
                json.WriteNumber("process", Environment.ProcessId);
                json.WriteString("since", DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture));
                json.WriteEndObject();
            }

            File.Move(temporary, path, overwrite: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            try
            {
                File.Delete(temporary);
            }
            catch (Exception again) when (again is IOException or UnauthorizedAccessException)
            {
                // Left: the temporary file of a holder file is information too, and harms no one.
            }
        }
    }

    /// <summary>The holder file taken away by its own process, before the lock is let go; another process's file is left alone.</summary>
    private static void RemoveHolder(string name)
    {
        var path = HolderPath(name);
        try
        {
            if (!File.Exists(path))
            {
                return;
            }

            using var document = JsonDocument.Parse(File.ReadAllText(path));
            if (document.RootElement.TryGetProperty("process", out var process) && process.TryGetInt32(out var id) && id == Environment.ProcessId)
            {
                File.Delete(path);
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            // The file is information only: a file that cannot be read or removed is left, and named stale once its
            // process has ended.
        }
    }

    /// <summary>
    /// What a lock's holder file says, or null when there is none or it cannot be read. Stale when its process has
    /// ended, or its process id now names a process started after the file was written.
    /// </summary>
    private static Holder? ReadHolder(string name)
    {
        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(HolderPath(name)));
            var root = document.RootElement;
            var who = root.GetProperty("who").GetString() ?? string.Empty;
            var where = root.GetProperty("where").GetString() ?? string.Empty;
            var id = root.GetProperty("process").GetInt32();
            var since = root.GetProperty("since").GetString() ?? string.Empty;
            var from = where.Length > 0 ? Path.GetFileName(where.TrimEnd('\\', '/')) : "an unknown folder";
            return new Holder($"{who}, from {from}, process {id}, since {since}", IsStale(id, since));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            return null;
        }
    }

    /// <summary>Whether the process a holder file names has ended, or its id now names a later process.</summary>
    private static bool IsStale(int id, string since)
    {
        Process process;
        try
        {
            process = Process.GetProcessById(id);
        }
        catch (ArgumentException)
        {
            return true;
        }

        using (process)
        {
            try
            {
                var written = DateTime.Parse(since, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal);
                return process.StartTime.ToUniversalTime() > written.AddSeconds(1);
            }
            catch (Exception error) when (error is FormatException or InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException)
            {
                // A process whose start time cannot be read (another account's) is taken as the holder.
                return false;
            }
        }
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
