using System.Diagnostics;
using System.Runtime.InteropServices;

namespace AxKit.Core;

/// <summary>
/// A Windows job that ties what a program started to this process's life (the 2026-11-21 audit of the stream source):
/// every process put into it, and every process those start, is ended when the job is ended and when this process
/// ends, however it ends, since Windows closes the job's handle with the process and the job is made to end its
/// processes then. A pseudo console does this for a console program by itself; a program run over pipes has nothing
/// of the kind, and went on without its window when axKit crashed or was ended.
///
/// Plain: one handle under one lock, every member safe to call from any thread and after <see cref="Dispose"/>. Where
/// Windows refuses a job, <see cref="TryCreate"/> gives null and the caller runs the program without one, as before.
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

    /// <summary>Puts a process into the job; what it starts from now on is in it too. False when Windows refuses or the process is gone.</summary>
    public bool Add(Process process)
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
    /// The job's handle, for a process created in the job from its first instruction
    /// (<c>PROC_THREAD_ATTRIBUTE_JOB_LIST</c>, axChat's server); 0 once the job is closed. It stays this job's only
    /// while the job is not disposed: the caller that creates a process with it owns the job.
    /// </summary>
    public nint Handle
    {
        get
        {
            lock (_gate)
            {
                return _handle;
            }
        }
    }

    /// <summary>Whether the process of this handle (one with the right to query) is in the job; false when Windows cannot say or the job is closed.</summary>
    public bool Holds(nint process)
    {
        lock (_gate)
        {
            return _handle != 0 && IsProcessInJob(process, _handle, out var inJob) && inJob;
        }
    }

    /// <summary>
    /// The ids of the processes in the job now (<c>JobObjectBasicProcessIdList</c>): the program put into it and every
    /// process it started that is still running. Empty when the job is closed; null when Windows gives no list, or one
    /// that does not hold every process of the job, or the job holds more than <see cref="MaxListed"/> (axChat's
    /// watchdog takes that as a violation, never as a job that has ended: the second look at axChat's C3, M4).
    /// </summary>
    public IReadOnlyList<int>? ProcessIds()
    {
        lock (_gate)
        {
            var capacity = 16;
            while (_handle != 0)
            {
                // JOBOBJECT_BASIC_PROCESS_ID_LIST: the count assigned and the count in the list (two DWORDs), then the
                // ids, each the size of a pointer, from the eighth byte.
                var size = 8 + (capacity * IntPtr.Size);
                var buffer = Marshal.AllocHGlobal(size);
                try
                {
                    var listed = QueryInformationJobObject(_handle, BasicProcessIdList, buffer, size, 0);
                    var error = Marshal.GetLastPInvokeError();
                    var assigned = listed ? Marshal.ReadInt32(buffer, 0) : 0;
                    var count = listed ? Marshal.ReadInt32(buffer, 4) : 0;
                    if (listed && count == assigned && count <= capacity)
                    {
                        var ids = new int[count];
                        for (var i = 0; i < count; i++)
                        {
                            ids[i] = (int)Marshal.ReadIntPtr(buffer, 8 + (i * IntPtr.Size));
                        }

                        return ids;
                    }

                    // A list too short for the job: asked again with room for more, up to the most axKit ever lists.
                    if ((!listed && error != MoreData) || capacity >= MaxListed)
                    {
                        return null;
                    }

                    capacity *= 4;
                }
                finally
                {
                    Marshal.FreeHGlobal(buffer);
                }
            }

            return [];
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
    private const int BasicProcessIdList = 3;
    private const uint KillOnJobClose = 0x2000;
    private const int MoreData = 234;

    /// <summary>The most ids a list is grown to hold; a job of more is no job axKit made.</summary>
    private const int MaxListed = 4096;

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
    private static extern bool QueryInformationJobObject(nint job, int informationClass, nint information, int length, nint returnLength);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool TerminateJobObject(nint job, uint exitCode);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool IsProcessInJob(nint process, nint job, out bool result);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(nint handle);
}
