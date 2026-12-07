using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using AxKit.Core;
using static AxKit.Forms.User32;

namespace AxKit.Forms;

/// <summary>
/// The one place that finds the windows of other axKit processes: the visible ones for the Window menu,
/// Close all windows, the hand-over to an app's open window and the AI tools' order (<see cref="Visible"/>), a hidden
/// one by its title for a background app's second start (<see cref="Titled"/>), and the check of one window a
/// hand-over is sent to or came from (<see cref="Reachable(nint)"/>). Every one of them asks
/// <see cref="RunMembership.Reaches(int)"/>: a window of a test run finds only the windows of its own run, never the
/// user's own, which a script's Close all windows reached in the NVDA tier, where the run's windows are on the user's
/// desktop (docs/axKit/automation.md, "Only the run's own windows"). Outside a run nothing is left out.
/// <c>WindowReachTests</c> fails when another file of <c>src</c> lists windows or processes by name itself.
/// </summary>
public static class BundleWindows
{
    /// <summary>
    /// The visible, unowned, titled top-level windows of every process with this one's name, in Z order: the most
    /// recently used first. In a test run, only those of the run's own processes.
    /// </summary>
    public static IReadOnlyList<AxKitWindow> Visible()
    {
        var processes = Process.GetProcessesByName(Process.GetCurrentProcess().ProcessName);
        var ids = new HashSet<int>(processes.Select(p => p.Id).Where(RunMembership.Reaches));
        foreach (var process in processes)
        {
            process.Dispose();
        }

        var windows = new List<AxKitWindow>();
        EnumWindows((handle, _) =>
        {
            if (IsWindowVisible(handle) && GetWindow(handle, GW_OWNER) == 0)
            {
                GetWindowThreadProcessId(handle, out var id);
                if (ids.Contains((int)id))
                {
                    var title = TitleOf(handle);
                    if (title.Length > 0)
                    {
                        windows.Add(new AxKitWindow(handle, title));
                    }
                }
            }

            return true;
        }, 0);
        return windows;
    }

    /// <summary>
    /// The window in front, for a run an AI tool asks that must be heard (docs/axKit/mcp.md MC-7.5a): Windows' foreground
    /// window. A test run's hidden desktop has none of its own (Windows gives the user's desktop's), so there, and only in
    /// a test run, the first of <see cref="Visible"/>, the run's window highest in Z order on this desktop, stands for it;
    /// on the NVDA tier, where a run's windows are on the user's desktop, the foreground is Windows' own.
    /// </summary>
    public static nint InFront()
    {
        var front = User32.GetForegroundWindow();
        if (AppPaths.RunMark is null || OnThisDesktop(front))
        {
            return front;
        }

        return Visible() is [var first, ..] ? first.Handle : 0;
    }

    /// <summary>Whether a window is a top-level window of this thread's desktop: Windows lists only those to the thread.</summary>
    private static bool OnThisDesktop(nint window)
    {
        var found = false;
        if (window != 0)
        {
            EnumWindows((handle, _) =>
            {
                found = handle == window;
                return !found;
            }, 0);
        }

        return found;
    }

    /// <summary>
    /// The window, hidden or not, with exactly this title in another process of this very program file
    /// (<see cref="ThisProgram.Runs"/>), and in a test run of the run's own; 0 when none. The program file says which
    /// window is this copy of axKit's, since a window of any program can carry the title (a folder named axStart in
    /// Explorer); it is no proof and guards nothing.
    /// </summary>
    public static nint Titled(string title)
    {
        var process = (uint)Environment.ProcessId;
        for (var window = FindWindowExW(0, 0, null, title); window != 0; window = FindWindowExW(0, window, null, title))
        {
            GetWindowThreadProcessId(window, out var owner);
            if (owner != process && ThisProgram.Runs(owner) && Reachable(owner))
            {
                return window;
            }
        }

        return 0;
    }

    /// <summary>
    /// Whether a window is one this process may hand something to or take something from: in a test run, only a
    /// window of the run; outside a run, any. Which program file its process runs is not asked (the maintainer's
    /// decision of 2026-12-02: axKit does not prove itself to itself, bundle AX-11.13, which took the check of the
    /// security audit's S-13 away).
    /// </summary>
    public static bool Reachable(nint window)
    {
        GetWindowThreadProcessId(window, out var processId);
        return Reachable(processId);
    }

    private static bool Reachable(uint processId) => RunMembership.Reaches((int)processId);

    /// <summary>
    /// The other processes of this very program file in this Windows session, by id, and in a test run only the
    /// run's own: for a background app's start that ends a copy which does not answer (<see cref="AppHost.OneCopy"/>,
    /// AX-1.9), which then keeps those started with its verb. The program file is asked here as in <see cref="Titled"/>: these
    /// processes are ended, and a start never ends another program, whatever its name.
    /// </summary>
    public static IReadOnlyList<int> OtherProcesses()
    {
        using var self = Process.GetCurrentProcess();
        var ids = new List<int>();
        foreach (var process in Process.GetProcessesByName(self.ProcessName))
        {
            using (process)
            {
                if (process.Id != self.Id && process.SessionId == self.SessionId && ThisProgram.Runs((uint)process.Id) && Reachable((uint)process.Id))
                {
                    ids.Add(process.Id);
                }
            }
        }

        return ids;
    }

    private static string TitleOf(nint handle)
    {
        var length = GetWindowTextLength(handle);
        if (length == 0)
        {
            return string.Empty;
        }

        var buffer = new StringBuilder(length + 1);
        GetWindowText(handle, buffer, buffer.Capacity);
        return buffer.ToString();
    }

    private const uint GW_OWNER = 4;

    private delegate bool EnumWindowsProc(nint hWnd, nint lParam);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc callback, nint lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern nint FindWindowExW(nint parent, nint after, string? className, string title);

    [DllImport("user32.dll")]
    private static extern nint GetWindow(nint hWnd, uint cmd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowTextLength(nint hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(nint hWnd, StringBuilder text, int max);
}
