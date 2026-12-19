using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace AxKit.TestShared;

/// <summary>
/// A child of a test that cannot start ends with its code, never with a dialog on the user's screen. Windows shows a
/// program's failed start (a missing library, 0xC0000135, or a console that went away while it started, 0xC0000142,
/// which test runs left as "PING.EXE - Application Error" dialogs in December 2026) as a dialog on the desktop the user
/// is on, even when the tests run on a desktop of their own; a child takes its error mode from the process that
/// started it. So the test process fails critical errors itself (SEM_FAILCRITICALERRORS), once, as the test assembly
/// loads, before any test starts a program. src\AxChatLocal.Core\ServerProcess.cs does the same for the chat server
/// and its help, around each start alone. Compiled into every test project through tests/Directory.Build.props.
/// </summary>
internal static class TestErrorMode
{
    /// <summary><c>SEM_FAILCRITICALERRORS</c>: no window of Windows' own for a critical error, a failed start among them.</summary>
    private const uint FailCriticalErrors = 0x1;

#pragma warning disable CA2255 // A module initializer in a test assembly is meant: it runs before any test.
    [ModuleInitializer]
    internal static void FailCriticalErrorsQuietly() => SetErrorMode(GetErrorMode() | FailCriticalErrors);
#pragma warning restore CA2255

    [DllImport("kernel32.dll")]
    private static extern uint GetErrorMode();

    [DllImport("kernel32.dll")]
    private static extern uint SetErrorMode(uint mode);
}
