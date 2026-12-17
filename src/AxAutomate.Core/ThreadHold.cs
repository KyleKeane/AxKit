using System.Diagnostics;
using System.Globalization;

namespace AxAutomate.Core;

/// <summary>
/// The step <c>hold &lt;after-ms&gt; &lt;for-ms&gt;</c> at work (docs/axKit/automation.md section 3, "A window held
/// still"): the window's own thread suspended for a moment during the next step that presses keys, as a window is held
/// up when its thread is busy (a long conversation laid out, a build beside it), so that the keys wait in its queue and
/// NVDA's questions to it wait too. <see cref="Begin"/> is called as the key step is about to press its first key: with
/// <c>after</c> 0 the thread is suspended there, before any key; otherwise a thread of the runner waits <c>after</c>
/// milliseconds and suspends it. Either way that thread resumes it <c>for</c> milliseconds after the suspension. The
/// timing runs on a thread of its own because the key step's own thread may wait meanwhile: a key posted through the
/// window's channel is answered by the window's thread, which is held. <see cref="End"/> waits for that thread and
/// resumes the window's thread whatever happened, and is called once more at the run's end (<c>Run.Finish</c>), so no
/// path leaves a window frozen. Only the one thread is held, never the process, never another process.
/// </summary>
internal sealed class ThreadHold(int threadId, int afterMs, int forMs)
{
    private readonly object _gate = new();

    /// <summary>The window's thread, opened with the right to suspend and resume it, while it is suspended; 0 otherwise.</summary>
    private nint _held;

    private Thread? _timing;

    /// <summary>When <see cref="Begin"/> was called, the window's thread suspended and resumed (Unix milliseconds; 0 for not yet).</summary>
    public long BeganAt { get; private set; }

    public long SuspendedAt { get; private set; }

    public long ResumedAt { get; private set; }

    /// <summary>Why the thread could not be held; null while nothing went wrong.</summary>
    public string? Problem { get; private set; }

    /// <summary>The hold begins: the thread suspended now when <c>after</c> is 0, and the timing thread started.</summary>
    public void Begin()
    {
        BeganAt = Now();
        if (afterMs == 0)
        {
            Suspend();
        }

        _timing = new Thread(Timing) { IsBackground = true, Name = "hold" };
        _timing.Start();
    }

    /// <summary>The hold ends: the timing thread waited for, and the window's thread resumed if it is still held. Safe to call more than once.</summary>
    public void End()
    {
        _timing?.Join();
        Resume();
    }

    /// <summary>The hold's real times for the key step's detail, in milliseconds after <paramref name="firstKeyAt"/>: "hold: suspended at +45 ms, resumed at +347 ms".</summary>
    public string Detail(long firstKeyAt) =>
        Problem is { } problem
            ? "hold: " + problem
            : $"hold: suspended at {After(SuspendedAt, firstKeyAt)} ms, resumed at {After(ResumedAt, firstKeyAt)} ms after the first key";

    private static string After(long at, long from)
    {
        var ms = at - from;
        return (ms >= 0 ? "+" : string.Empty) + ms.ToString(CultureInfo.InvariantCulture);
    }

    private void Timing()
    {
        var clock = Stopwatch.StartNew();
        if (afterMs > 0)
        {
            Run.WaitUntil(clock, afterMs);
            Suspend();
        }

        clock.Restart();
        Run.WaitUntil(clock, forMs);
        Resume();
    }

    private void Suspend()
    {
        lock (_gate)
        {
            var handle = Native.OpenThread(Native.ThreadSuspendResume, false, threadId);
            if (handle == 0)
            {
                Problem = $"the window's thread {threadId} could not be opened";
                return;
            }

            if (Native.SuspendThread(handle) == uint.MaxValue)
            {
                Native.CloseHandle(handle);
                Problem = $"the window's thread {threadId} could not be suspended";
                return;
            }

            _held = handle;
            SuspendedAt = Now();
        }
    }

    private void Resume()
    {
        lock (_gate)
        {
            if (_held == 0)
            {
                return;
            }

            Native.ResumeThread(_held);
            Native.CloseHandle(_held);
            _held = 0;
            ResumedAt = Now();
        }
    }

    private static long Now() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
}
