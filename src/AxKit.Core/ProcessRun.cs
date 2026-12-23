using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace AxKit.Core;

/// <summary>
/// What a program run to its end gave (<see cref="ProcessRun"/>): its exit code, what it printed on each stream, and
/// whether the time ran out. <see cref="Finished"/> tells, after a timeout, whether the program itself had ended and
/// only a program it started still held its output open (a credential helper, a hook's daemon): then the exit code
/// is the program's and the output is all it printed. After a timeout that ended the program (<see cref="Finished"/>
/// false) the exit code is -1 and the output is what it had printed until then, a part: never a result to read as
/// the whole. <see cref="Stopped"/> is that case, and the compiler holds every caller to asking it: of a stopped
/// run <see cref="Output"/> is null, so that it can be read only after <see cref="Stopped"/> was asked (or the null
/// itself). A test that read the sources for the word would accept it anywhere in a caller's file, which holds
/// nothing. A caller that wants what was printed whatever became of the run, to show it as that, says so by asking
/// for <see cref="Printed"/>.
/// </summary>
public sealed record ProcessResult
{
    /// <summary>A run's result; <paramref name="Output"/> is what the program printed, whole or, for a run ended at its limit, the part until then.</summary>
    public ProcessResult(int ExitCode, string Output, string Error, bool TimedOut, bool Finished, bool Cut = false)
    {
        this.ExitCode = ExitCode;
        Printed = Output;
        this.Error = Error;
        this.TimedOut = TimedOut;
        this.Finished = Finished;
        this.Cut = Cut;
    }

    /// <summary>
    /// The program printed more on an output than the run's limit of characters kept: what is kept of that output is
    /// its beginning, and the rest was read and dropped. Never of a run without that limit.
    /// </summary>
    public bool Cut { get; }

    /// <summary>The program's own exit code; -1 for a run ended at its limit, which is never a success.</summary>
    public int ExitCode { get; }

    /// <summary>Everything the program printed, of a run that came to its own end; null of one ended at its limit, whose output is a part and no result.</summary>
    public string? Output => Stopped ? null : Printed;

    /// <summary>What the program printed, whatever became of the run: all of it, or the part until the limit. For showing as what it is, never for reading a result from.</summary>
    public string Printed { get; }

    /// <summary>What the program wrote as errors, whole or until the limit.</summary>
    public string Error { get; }

    /// <summary>The time ran out, whether or not the program itself had finished.</summary>
    public bool TimedOut { get; }

    /// <summary>The program itself came to its end.</summary>
    public bool Finished { get; }

    /// <summary>The program was ended at the time limit before it had finished: its output is a part, its exit code none, and nothing of it is a result.</summary>
    [System.Diagnostics.CodeAnalysis.MemberNotNullWhen(false, nameof(Output))]
    public bool Stopped => TimedOut && !Finished;
}

/// <summary>
/// A program run without a window to its end, under a time limit (the one runner of every such program, so that
/// no caller writes its own): standard input given as lines, each ended by a line feed, then closed; both outputs read to their end, under the limit as well as the wait, so that a full pipe never holds the
/// program and a pipe a child keeps open never hangs the caller; on a timeout the whole process tree is ended, and
/// what was printed until then is kept. The caller sets the program, its arguments as a list, its environment and its
/// encodings on the start info; this sets the redirections. A program that cannot be started throws as
/// <see cref="Process.Start()"/> does.
/// </summary>
public static class ProcessRun
{
    /// <summary>
    /// <paramref name="started"/> is handed the process right after it started, before anything is written to it:
    /// for a caller that puts it into a job of its own (<see cref="ChildJob"/>), so that it ends with the caller
    /// however the caller ends (axTask's actions). The program is started on the calling thread before the task is
    /// handed back (nothing is awaited before the start), so that a caller may change a state of the whole process
    /// around the call for the start alone (axChatLocal's error mode for llama-server's help). <paramref name="most"/>
    /// is the most characters kept of each output, null for all: past it the rest is read and dropped, so that the
    /// program is never held by a full pipe, and the result says so (<see cref="ProcessResult.Cut"/>).
    /// </summary>
    public static async Task<ProcessResult> RunAsync(ProcessStartInfo start, IReadOnlyList<string> input, TimeSpan timeout, CancellationToken cancellation = default, Action<Process>? started = null, int? most = null)
    {
        // The time limit is a token whose clock starts once the program has started and the caller was handed it;
        // the run itself, the door first, is the overload below.
        using var time = new CancellationTokenSource();
        return await RunAsync(start, input, time.Token, cancellation, process =>
        {
            started?.Invoke(process);
            time.CancelAfter(timeout);
        }, most).ConfigureAwait(false);
    }

    /// <summary>
    /// The run with a limit that is a token, cancelled by whoever holds it: a test ends the limit itself
    /// once the program has printed, so that what it asserts never depends on how fast the computer started the
    /// program. <paramref name="timeLimit"/> stands for the time limit: a run ended by it is a timeout, as the public
    /// overload's is; <paramref name="cancellation"/> is the caller giving up, which throws.
    /// </summary>
    internal static async Task<ProcessResult> RunAsync(ProcessStartInfo start, IReadOnlyList<string> input, CancellationToken timeLimit, CancellationToken cancellation, Action<Process>? started, int? most = null)
    {
        // Security rule SR-17: No program is started in a run through axKit Tools the user was not asked about.
        // A run through axKit Tools the user was not asked about starts no program (ToolDoor); thrown as a refused start.
        ToolDoor.StartProgram();
        start.UseShellExecute = false;
        start.CreateNoWindow = true;
        start.RedirectStandardInput = true;
        start.RedirectStandardOutput = true;
        start.RedirectStandardError = true;
        // Outside call, program, Claude Code, KeePassXC, llama-server, Windows, List actions: the one place a program is started without a
        // window and run to its end with both outputs read; which program and why is said at each call of Run and
        // RunAsync, in its own comment.
        using var process = new Process { StartInfo = start };
        process.Start();
        started?.Invoke(process);

        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellation, timeLimit);
        // The reads start before the input is written: a program that answers as it reads could fill a pipe first.
        // Each keeps what it has read as it reads, so that a run that is ended still says what it printed.
        using var readsEnd = new CancellationTokenSource();
        var output = new KeptOutput(most ?? int.MaxValue);
        var error = new KeptOutput(most ?? int.MaxValue);
        var reads = Task.WhenAll(ReadAsync(process.StandardOutput, output, readsEnd.Token), ReadAsync(process.StandardError, error, readsEnd.Token));
        bool finished;
        try
        {
            try
            {
                foreach (var line in input)
                {
                    await process.StandardInput.WriteAsync(line.AsMemory(), limit.Token).ConfigureAwait(false);
                    await process.StandardInput.WriteAsync("\n".AsMemory(), limit.Token).ConfigureAwait(false);
                }

                process.StandardInput.Close();
            }
            catch (IOException)
            {
                // The program ended, or closed its input, before it read all of it: not an error of the run. What it
                // wrote and its exit code say why, and the caller gets them.
            }

            await process.WaitForExitAsync(limit.Token).ConfigureAwait(false);
            // The program has ended, and its outputs end with it, unless a program it started holds one open: the
            // reads are waited for under the limit too.
            await reads.WaitAsync(limit.Token).ConfigureAwait(false);
            return new ProcessResult(process.ExitCode, Text(output), Text(error), TimedOut: false, Finished: true, Cut: WasCut(output) || WasCut(error));
        }
        catch (OperationCanceledException)
        {
            // Whether the program itself had finished, taken before the kill, which ends it either way.
            finished = process.HasExited;
        }

        try
        {
            process.Kill(entireProcessTree: true);
        }
        catch (Exception kill) when (kill is InvalidOperationException or Win32Exception or AggregateException)
        {
            // Gone already, or a process of its tree could not be ended (.NET's AggregateException): the run is
            // reported as ended at its limit either way, never thrown from here.
        }

        cancellation.ThrowIfCancellationRequested();
        // What the program printed before it ended, or before it was ended, is in the pipes: the reads get a moment to
        // take it, however close to the limit it was printed, and are then ended with what they have.
        await Task.WhenAny(reads, Task.Delay(Drain, CancellationToken.None)).ConfigureAwait(false);
        readsEnd.Cancel();
        return new ProcessResult(finished ? process.ExitCode : -1, Text(output), Text(error), TimedOut: true, Finished: finished, Cut: WasCut(output) || WasCut(error));
    }

    /// <summary>The same, waited for on the calling thread, for code that runs on a thread of its own already (axPass's tool, under <c>Task.Run</c>).</summary>
    public static ProcessResult Run(ProcessStartInfo start, IReadOnlyList<string> input, TimeSpan timeout) =>
        RunAsync(start, input, timeout).GetAwaiter().GetResult();

    /// <summary>
    /// How long the reads go on after the time ran out, for what is already in the pipes. Once the tree is ended the
    /// reads end by themselves at the pipes' end, unless a program outside the tree holds a pipe open, so a longer
    /// wait costs nothing in the ordinary case; it leaves room for a loaded computer (a test run on the 7 GB computer)
    /// that is slow to give the reads' threads their turn. A run that comes to its own end never waits here.
    /// </summary>
    private static readonly TimeSpan Drain = TimeSpan.FromSeconds(3);

    /// <summary>
    /// One output read to its end into <paramref name="text"/>, piece by piece, so that what was read is there
    /// whenever the run is ended (one read to the end, cancelled, gives nothing: a run that timed out would have
    /// printed nothing, and a caller could take an empty output with exit code 0 for a result). The read runs on a
    /// background thread of its own and waits in a synchronous read, so that it never waits for a thread of the
    /// pool: .NET's asynchronous read of such a pipe is a piece of work on the pool, and in a process whose pool is
    /// busy (a loaded test run, a window with much going on) it may not have run when the run ends at its limit,
    /// and what the program printed would be lost (<c>ProcessRunStarvedTests</c>). It ends without a word when it is
    /// cancelled (the read it waits in is cancelled through Windows, <see cref="Cancel"/>), when the pipe breaks and
    /// when the process is let go; any other exception ends the task with it, never the process. What awaits the
    /// task goes on on the pool, not on the reading thread. Past the most characters <paramref name="text"/> keeps,
    /// the read goes on to the pipe's end and drops what it reads.
    /// </summary>
    internal static Task ReadAsync(StreamReader reader, KeptOutput text, CancellationToken end) =>
        Task.Factory.StartNew(() => Read(reader, text, end), CancellationToken.None, TaskCreationOptions.LongRunning | TaskCreationOptions.RunContinuationsAsynchronously, TaskScheduler.Default);

    /// <summary>
    /// One output as it is read: what is kept of it, at most <see cref="Most"/> characters, and whether the program
    /// printed more, which was read and dropped (<see cref="Cut"/>). Its lock is the object itself.
    /// </summary>
    internal sealed class KeptOutput(int most)
    {
        public StringBuilder Text { get; } = new();

        public int Most { get; } = most;

        public bool Cut { get; set; }
    }

    /// <summary>The read of <see cref="ReadAsync"/>, on its own thread.</summary>
    private static void Read(StreamReader reader, KeptOutput text, CancellationToken end)
    {
        var buffer = new char[4096];
        var thread = new ReadingThread(OpenThread(ThreadTerminate, false, GetCurrentThreadId()), Environment.CurrentManagedThreadId);
        try
        {
            using var cancel = end.Register(Cancel, thread);
            try
            {
                while (!end.IsCancellationRequested && reader.Read(buffer.AsSpan()) is var count and > 0)
                {
                    lock (text)
                    {
                        var room = text.Most - text.Text.Length;
                        text.Text.Append(buffer, 0, Math.Min(count, room));
                        text.Cut |= count > room;
                    }
                }
            }
            finally
            {
                // Before the registration is let go, which waits for a cancel under way: the cancel stops trying.
                thread.Reading = false;
            }
        }
        catch (Exception ex) when (ex is OperationCanceledException or IOException or ObjectDisposedException)
        {
            // Ended, or nothing more can be read: what was read stays.
        }
        finally
        {
            CloseHandle(thread.Handle);
        }
    }

    /// <summary>
    /// Cancels the synchronous read the reading thread waits in (Windows' CancelSynchronousIo), which then ends with
    /// an exception the read takes as its end. A cancel that comes while the thread is not in a read finds nothing,
    /// and the thread may be about to start one, so it is tried again until it cancels a read or the thread has
    /// stopped reading, as .NET cancels its own synchronous reads; the thread looks at the token before every read.
    /// Never on the reading thread itself: a token cancelled before the thread registered calls this at once, on that
    /// thread, which then sees the token before it reads.
    /// </summary>
    private static void Cancel(object? state)
    {
        var thread = (ReadingThread)state!;
        if (thread.ManagedId == Environment.CurrentManagedThreadId)
        {
            return;
        }

        var spin = default(SpinWait);
        while (thread.Reading && !CancelSynchronousIo(thread.Handle))
        {
            if (Marshal.GetLastPInvokeError() != ErrorNotFound)
            {
                // The thread cannot be reached (no handle): trying again would not change that.
                return;
            }

            spin.SpinOnce();
        }
    }

    /// <summary>The thread of one output's read, for <see cref="Cancel"/>: its handle, its managed id, and whether it still reads.</summary>
    private sealed class ReadingThread(nint handle, int managedId)
    {
        public nint Handle { get; } = handle;

        public int ManagedId { get; } = managedId;

        public volatile bool Reading = true;
    }

    /// <summary>The access right CancelSynchronousIo needs on the thread's handle.</summary>
    private const int ThreadTerminate = 0x0001;

    /// <summary>CancelSynchronousIo's answer when the thread waits in no synchronous read.</summary>
    private const int ErrorNotFound = 1168;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern nint OpenThread(int access, bool inheritHandle, int threadId);

    [DllImport("kernel32.dll")]
    private static extern int GetCurrentThreadId();

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CancelSynchronousIo(nint thread);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(nint handle);

    private static string Text(KeptOutput text)
    {
        lock (text)
        {
            return text.Text.ToString();
        }
    }

    private static bool WasCut(KeptOutput text)
    {
        lock (text)
        {
            return text.Cut;
        }
    }
}
