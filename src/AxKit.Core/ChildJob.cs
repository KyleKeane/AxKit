using System.Diagnostics;
using System.Runtime.InteropServices;

namespace AxKit.Core;

/// <summary>
/// A Windows job that ties what a program started to this process's life: every process put into it, and every
/// process those start, is ended when the job is ended and when this process ends, however it ends, since Windows
/// closes the job's handle with the process and the job is made to end its processes then. A pseudo console does this
/// for a console program by itself; a program run over pipes has nothing of the kind, and without a job would go on
/// without its window when axKit crashes or is ended.
///
/// Plain: one handle under one lock, every member safe to call from any thread and after <see cref="Dispose"/>. Where
/// Windows refuses a job, <see cref="TryCreate"/> gives null and the caller decides whether the program runs without
/// one; a program Windows will not put into a job that was made is ended, never left running outside it
/// (<see cref="AddOrEnd"/>, which every start uses).
/// </summary>
public sealed class ChildJob : IDisposable
{
    private readonly object _gate = new();
    private nint _handle;

    private ChildJob(nint handle) => _handle = handle;

    /// <summary>A new job that ends its processes when its handle closes; null when Windows gives none.</summary>
    public static ChildJob? TryCreate()
    {
        var handle = CreateJobObjectW(0, null);
        if (handle == 0)
        {
            return null;
        }

        var limits = new ExtendedLimits { Basic = new BasicLimits { LimitFlags = KillOnJobClose } };
        if (!SetInformationJobObject(handle, ExtendedLimitInformation, ref limits, Marshal.SizeOf<ExtendedLimits>()))
        {
            CloseHandle(handle);
            return null;
        }

        return new ChildJob(handle);
    }

    /// <summary>Puts a process into the job; what it starts from now on is in it too. False when Windows refuses or the process is gone. Internal, so that the compiler holds every start outside this project to <see cref="AddOrEnd"/>.</summary>
    internal bool Add(Process process)
    {
        lock (_gate)
        {
            try
            {
                return _handle != 0 && AssignProcessToJobObject(_handle, process.Handle);
            }
            catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException)
            {
                return false;
            }
        }
    }

    /// <summary>
    /// The words of a start whose program Windows would not put into its job (<see cref="AddOrEnd"/>), for the window's
    /// own sentence of a failed start, after it ("Answer could not be started: " and these) or alone (axChatLocal's page).
    /// </summary>
    public const string RefusedWords = "Windows would not put the program into the job that ends it with its window, so it was ended at once";

    /// <summary>The exit code of a process <see cref="Process.Kill()"/> ended: .NET ends it through TerminateProcess with -1.</summary>
    private const int KilledCode = -1;

    /// <summary>
    /// How long <see cref="AddOrEnd"/> waits for a process it ended to be gone, to read whose end it was. Windows
    /// signals a terminated process within milliseconds; the bound only keeps the caller's thread (a window's) from
    /// waiting on a process that does not go, and past it the start fails, as it would without the wait. Nothing that
    /// ends in the ordinary way depends on its length.
    /// </summary>
    private static readonly TimeSpan GoneWait = TimeSpan.FromSeconds(2);

    /// <summary>
    /// Puts a process into the job, or ends it: a program is never left running outside its job. Where Windows refuses
    /// it (a process already in a job that allows no nesting, a job closed meanwhile), the process is ended with
    /// everything it started, let go (its pipes closed), and <see cref="InvalidOperationException"/> is thrown with
    /// <see cref="RefusedWords"/>, so that the start fails. Windows refuses a process that has ended, or is ending, by
    /// itself too: after the end, the exit code tells (<see cref="KilledCode"/> is this end; any other is the program's
    /// own), and one that ended by itself is no failed start: its own end and exit code stand, and only what it started
    /// and left is ended, which no job holds. A program that ends itself with -1 in that moment is taken as refused,
    /// and its start fails. Safe as <see cref="ProcessRun"/>'s started callback, whose process is let go by the run as
    /// well. The end of the tree takes a picture of every process of the computer and runs on the caller's thread.
    /// </summary>
    public void AddOrEnd(Process process)
    {
        if (Add(process))
        {
            return;
        }

        try
        {
            process.Kill(entireProcessTree: true);
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException or AggregateException)
        {
            // Gone already, or a process of its tree Windows would not end: what could be ended was.
        }

        if (EndedByItself(process))
        {
            return;
        }

        process.Dispose();
        throw new InvalidOperationException(RefusedWords);
    }

    /// <summary>
    /// Whether the process, ended above, had ended by itself: gone within <see cref="GoneWait"/> with an exit code that is
    /// not <see cref="KilledCode"/>. False when it is not gone or Windows does not say, so that the start fails.
    /// </summary>
    private static bool EndedByItself(Process process)
    {
        try
        {
            return process.WaitForExit(GoneWait) && process.ExitCode != KilledCode;
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException)
        {
            return false;
        }
    }

    /// <summary>Ends every process of the job, at once. Nothing when the job is closed.</summary>
    public void Terminate()
    {
        lock (_gate)
        {
            if (_handle != 0)
            {
                TerminateJobObject(_handle, 1);
            }
        }
    }

    /// <summary>Closes the job, which ends what is still in it.</summary>
    public void Dispose()
    {
        lock (_gate)
        {
            if (_handle != 0)
            {
                CloseHandle(_handle);
                _handle = 0;
            }
        }
    }

    private const int ExtendedLimitInformation = 9;
    private const uint KillOnJobClose = 0x2000;

    [StructLayout(LayoutKind.Sequential)]
    private struct BasicLimits
    {
        public long PerProcessUserTimeLimit;
        public long PerJobUserTimeLimit;
        public uint LimitFlags;
        public nuint MinimumWorkingSetSize;
        public nuint MaximumWorkingSetSize;
        public uint ActiveProcessLimit;
        public nuint Affinity;
        public uint PriorityClass;
        public uint SchedulingClass;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct IoCounters
    {
        public ulong ReadOperationCount;
        public ulong WriteOperationCount;
        public ulong OtherOperationCount;
        public ulong ReadTransferCount;
        public ulong WriteTransferCount;
        public ulong OtherTransferCount;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ExtendedLimits
    {
        public BasicLimits Basic;
        public IoCounters Io;
        public nuint ProcessMemoryLimit;
        public nuint JobMemoryLimit;
        public nuint PeakProcessMemoryUsed;
        public nuint PeakJobMemoryUsed;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern nint CreateJobObjectW(nint attributes, string? name);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetInformationJobObject(nint job, int informationClass, ref ExtendedLimits information, int length);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AssignProcessToJobObject(nint job, nint process);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool TerminateJobObject(nint job, uint exitCode);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(nint handle);
}
