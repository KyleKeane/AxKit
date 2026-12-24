using System.Runtime.InteropServices;
using System.Text;

namespace AxKit.Core;

/// <summary>
/// What Windows says of a process: the program file it runs, the process that started it, its command line. Whether
/// another process runs this very program file (<see cref="Runs"/>) says which copy of axKit a window or a process
/// belongs to (a background app's second start, the copies a start may end) and names who asked in the log of axKit Tools;
/// it is no proof and no gate. It is not asked as one between axKit's own processes (an earlier security audit asked it
/// at the hand-over and at the pipes of the relays axKit had then; the maintainer's decision of 2026-12-02 took those checks away), since a
/// program of this account is outside what axKit defends against (bundle AX-11.13) and other accounts are kept out
/// by the pipes' access list and owner (<see cref="UserPipe"/>). In a test run the launch sequence takes a selection
/// only from a window whose process runs this program file (<see cref="SameFile"/>, AxKit.Forms/LaunchSelection), a
/// limit on what a run reads, not a proof of who asks.
/// </summary>
public static class ThisProgram
{
    /// <summary>Whether the process runs the same AxKit.exe as this one.</summary>
    public static bool Runs(uint processId) => SameFile(ImageOf(processId), Environment.ProcessPath);

    /// <summary>Whether two full paths of program files name the same file: equal, ordinal, capitals aside; false when either is unknown or empty. Pure, tested.</summary>
    public static bool SameFile(string? path, string? other) =>
        !string.IsNullOrEmpty(path) && !string.IsNullOrEmpty(other) && string.Equals(path, other, StringComparison.OrdinalIgnoreCase);

    /// <summary>The program file a process runs, or null when it is gone or may not be asked.</summary>
    public static string? ImageOf(uint processId)
    {
        var process = OpenProcess(ProcessQueryLimitedInformation, false, processId);
        if (process == 0)
        {
            return null;
        }

        try
        {
            // A long path whole (Windows allows 32767 characters): axProcess shows every process's program file through it.
            var size = 32768;
            var path = new StringBuilder(size);
            return QueryFullProcessImageNameW(process, 0, path, ref size) ? path.ToString(0, size) : null;
        }
        finally
        {
            CloseHandle(process);
        }
    }

    /// <summary>The process that started this one, by the id Windows kept for it; null when it cannot be read. The id may since name another process: the caller checks what it runs.</summary>
    public static uint? ParentId()
    {
        var info = new ProcessBasicInformation();
        return NtQueryInformationProcess(GetCurrentProcess(), 0, ref info, Marshal.SizeOf<ProcessBasicInformation>(), out _) == 0
            ? (uint)info.InheritedFromUniqueProcessId
            : null;
    }

    /// <summary>The process that started another one, as <see cref="ParentId"/>; null when it is gone or may not be asked.</summary>
    public static uint? ParentOf(uint processId)
    {
        var process = OpenProcess(ProcessQueryLimitedInformation, false, processId);
        if (process == 0)
        {
            return null;
        }

        try
        {
            var info = new ProcessBasicInformation();
            return NtQueryInformationProcess(process, 0, ref info, Marshal.SizeOf<ProcessBasicInformation>(), out _) == 0
                ? (uint)info.InheritedFromUniqueProcessId
                : null;
        }
        finally
        {
            CloseHandle(process);
        }
    }

    /// <summary>
    /// The command line a process was started with, as Windows keeps it (docs/axKit/SPEC.md AX-1.9);
    /// null when the process is gone or may not be asked. For telling which app of the bundle a process of this
    /// program file is, by its verb (<see cref="AxKit.Core.BackgroundStart.IsCopyOf"/>).
    /// </summary>
    public static string? CommandLineOf(uint processId)
    {
        var process = OpenProcess(ProcessQueryLimitedInformation, false, processId);
        if (process == 0)
        {
            return null;
        }

        try
        {
            // The first call says how many bytes the answer takes: a UNICODE_STRING, then the text it points into.
            NtQueryInformationProcess(process, ProcessCommandLineInformation, 0, 0, out var needed);
            if (needed <= 0)
            {
                return null;
            }

            var buffer = Marshal.AllocHGlobal(needed);
            try
            {
                if (NtQueryInformationProcess(process, ProcessCommandLineInformation, buffer, needed, out _) != 0)
                {
                    return null;
                }

                // UNICODE_STRING: the length in bytes (two bytes), the capacity (two bytes), then, at the pointer's own alignment, the text's address.
                var bytes = (ushort)Marshal.ReadInt16(buffer);
                var text = Marshal.ReadIntPtr(buffer, IntPtr.Size);
                return text == 0 ? null : Marshal.PtrToStringUni(text, bytes / 2);
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }
        finally
        {
            CloseHandle(process);
        }
    }

    /// <summary>NtQueryInformationProcess's class for the command line (Windows 8.1 and later).</summary>
    private const int ProcessCommandLineInformation = 60;

    [DllImport("ntdll.dll")]
    private static extern int NtQueryInformationProcess(nint process, int informationClass, nint information, int length, out int returned);

    private const uint ProcessQueryLimitedInformation = 0x1000;

    [StructLayout(LayoutKind.Sequential)]
    private struct ProcessBasicInformation
    {
        public nint ExitStatus;
        public nint PebBaseAddress;
        public nint AffinityMask;
        public nint BasePriority;
        public nint UniqueProcessId;
        public nint InheritedFromUniqueProcessId;
    }

    [DllImport("ntdll.dll")]
    private static extern int NtQueryInformationProcess(nint process, int informationClass, ref ProcessBasicInformation information, int length, out int returned);

    [DllImport("kernel32.dll")]
    private static extern nint GetCurrentProcess();

    [DllImport("kernel32.dll")]
    private static extern nint OpenProcess(uint access, bool inherit, uint processId);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern bool QueryFullProcessImageNameW(nint process, uint flags, StringBuilder path, ref int size);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(nint handle);
}
