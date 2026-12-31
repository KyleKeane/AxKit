using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using AxKit.Core;
using AxKit.Core.Mcp;
using static AxKit.Forms.User32;

namespace AxKit.Forms;

/// <summary>
/// The one place that finds the windows of other axKit processes: the visible ones for the Window menu,
/// Close all windows, the hand-over to an app's open window and the order of axKit Tools (<see cref="Visible"/>), a hidden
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
        var ids = AxKitProcesses();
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
    /// The processes with this one's name (this one among them), by id; in a test run only the run's own. A window of
    /// one of them is axKit's to the Window menu and to axHelp's picture; the name is no proof (bundle AX-11.13).
    /// </summary>
    private static HashSet<int> AxKitProcesses()
    {
        var processes = Process.GetProcessesByName(Process.GetCurrentProcess().ProcessName);
        var ids = new HashSet<int>(processes.Select(p => p.Id).Where(RunMembership.Reaches));
        foreach (var process in processes)
        {
            process.Dispose();
        }

        return ids;
    }

    /// <summary>
    /// For axHelp's picture (docs/axHelp/SPEC.md HE-3.1a), which judges axKit's windows alone, from one listing of the
    /// processes (<see cref="AxKitProcesses"/>): whether <paramref name="front"/> belongs to one of them, and their
    /// windows that Windows lists above it, the top first, visible and not minimized, owned ones included (a dialog, a
    /// menu that is open). Every such window on view when <paramref name="allOnView"/> (the picture is a whole screen)
    /// or when <paramref name="front"/> is none of the top-level windows (none, gone). What can lie over the window in
    /// front inside its picture; a window under it is hidden by it.
    /// </summary>
    public static (bool FrontIsAxKits, IReadOnlyList<nint> Above) InPicture(nint front, bool allOnView)
    {
        var ids = AxKitProcesses();
        GetWindowThreadProcessId(front, out var frontId);
        var above = new List<nint>();
        EnumWindows((handle, _) =>
        {
            if (handle == front && !allOnView)
            {
                return false;
            }

            if (IsWindowVisible(handle) && !IsIconic(handle))
            {
                GetWindowThreadProcessId(handle, out var id);
                if (ids.Contains((int)id))
                {
                    above.Add(handle);
                }
            }

            return true;
        }, 0);
        return (front != 0 && frontId != 0 && ids.Contains((int)frontId), above);
    }

    /// <summary>
    /// The window in front, for a run through axKit Tools that must be heard (docs/axKit/mcp.md MC-7.5a): Windows' foreground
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
    /// The top-level window, hidden or not, whose title is exactly this one once the door's words are taken off
    /// (<see cref="TitleOf"/>), in another process of this very program file (<see cref="ThisProgram.Runs"/>), and in a
    /// test run of the run's own; 0 when none. Every top-level window is walked and compared, never searched by
    /// Windows for a whole title, since the title ends in the door's state, which changes (axClipboard's while its door is
    /// open). The program file says which window is this copy of axKit's, since a window of any program can carry the
    /// title (a folder named axOpen in Explorer); it is no proof and guards nothing.
    /// </summary>
    public static nint Titled(string title)
    {
        var process = (uint)Environment.ProcessId;
        nint found = 0;
        EnumWindows((handle, _) =>
        {
            if (TitleOf(handle) == title)
            {
                GetWindowThreadProcessId(handle, out var owner);
                if (owner != process && ThisProgram.Runs(owner) && Reachable(owner))
                {
                    found = handle;
                    return false;
                }
            }

            return true;
        }, 0);
        return found;
    }

    /// <summary>
    /// Whether a window is one this process may hand something to or take something from: in a test run, only a
    /// window of the run; outside a run, any. Which program file its process runs is not asked (the maintainer's
    /// decision of 2026-12-02: axKit does not prove itself to itself, bundle AX-11.13, which took the check of an
    /// earlier security audit away).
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

    /// <summary>
    /// A window's title as the bundle reads it: Windows' title with the door's words of axKit Tools taken off
    /// (<see cref="McpAccess.TitleWithoutDoor"/>, docs/axKit/SPEC.md AX-9.6), so that the Window menu, Close all
    /// windows, an app read off a title (<see cref="AxKitWindows.AppOf"/>) and a second start's search see the title the
    /// app gave, whatever the door's state.
    /// </summary>
    private static string TitleOf(nint handle) => McpAccess.TitleWithoutDoor(RawTitle(handle));

    /// <summary>
    /// Whether a window's title, as Windows shows it, ends in the door's words of axKit Tools (AX-9.6): a window that
    /// knows the hand-overs "door" and "said". A window of a version before those words knows neither, and axMedia's
    /// took every verb as a play, so neither is sent to a window without them.
    /// </summary>
    public static bool ShowsDoor(nint handle)
    {
        var title = RawTitle(handle);
        return McpAccess.TitleWithoutDoor(title).Length < title.Length;
    }

    /// <summary>A window's title as Windows shows it, read whole (<see cref="WindowText"/>); empty for none.</summary>
    private static string RawTitle(nint handle) => WindowText(handle).Text;

    /// <summary>
    /// The one read of another window's title from Windows, the door's words still on it: its length asked first, so
    /// that a long title is read whole, its end with it. Count is what Windows answered for the text it copied, 0 for
    /// none (no title, the window gone); Text is the buffer as it came back, empty for none. The door's words are taken
    /// off by each reader (<see cref="TitleOf"/>, <c>WindowOwner</c>), and <see cref="ShowsDoor"/> reads them.
    /// </summary>
    internal static (int Count, string Text) WindowText(nint window)
    {
        var length = GetWindowTextLength(window);
        if (length == 0)
        {
            return (0, string.Empty);
        }

        var buffer = new StringBuilder(length + 1);
        var count = GetWindowText(window, buffer, buffer.Capacity);
        return (count, buffer.ToString());
    }

    private delegate bool EnumWindowsProc(nint hWnd, nint lParam);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc callback, nint lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowTextLength(nint hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(nint hWnd, StringBuilder text, int max);
}
