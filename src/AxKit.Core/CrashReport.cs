namespace AxKit.Core;

/// <summary>
/// What Windows' error reporting takes of a process that crashes (security rule SR-85): <see cref="LeaveHeapOut"/> asks
/// Windows to leave the process's memory out of its crash report. Moved unchanged from axPass's entry point; an app
/// that holds a secret in memory calls it as the first statement of its <c>Run</c>, before <c>AppHost.Run</c> makes
/// anything, and nothing else calls it.
/// </summary>
public static class CrashReport
{
    /// <summary>
    /// Asks Windows to leave the heap out of this process's crash report, so that a crash report never carries what the
    /// process holds in memory, a password among it. The answer of WerSetFlags is not looked at.
    /// </summary>
    public static void LeaveHeapOut()
    {
        WerSetFlags(WerFaultReportingFlagNoHeap);
    }

    private const uint WerFaultReportingFlagNoHeap = 0x1;

    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    private static extern int WerSetFlags(uint flags);
}
