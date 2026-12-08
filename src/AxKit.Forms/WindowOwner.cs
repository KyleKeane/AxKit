using System.Runtime.InteropServices;
using System.Text;
using AxKit.Core;
using AxKit.Core.Mcp;
using static AxKit.Forms.User32;

namespace AxKit.Forms;

/// <summary>
/// Whose window another program's is (for axHelp, which names the window in front in a screenshot when
/// the hotkey was pressed, docs/axKit/ai-help.md AH-7): the program's name and the window's title, by the handle the
/// hotkey window kept (<see cref="HotkeyForm.ForegroundBefore"/>); null for what cannot be read.
/// </summary>
public static class WindowOwner
{
    public static (string? Program, string? Title) Describe(nint window) => Read(window, kept: false);

    /// <summary>
    /// <see cref="Describe"/> for what goes to AI help (axHelp's screenshot, AH-7): a window whose title names a sensitive
    /// axKit app is named by the app alone (<see cref="AxKitWindows.KeptTitle(string)"/>), whichever copy of axKit
    /// runs it, since its title names what it holds open (MC-4.6); any other title comes back as it is.
    /// </summary>
    public static (string? Program, string? Title) DescribeForAi(nint window) => Read(window, kept: true);

    /// <summary>
    /// What axHelp's screenshot asks of a window of axKit's before its picture is taken (docs/axHelp/SPEC.md HE-3.1a):
    /// its title and its owners' titles, the nearest owner first, each without the door's words, the command line its
    /// process was started with (null when it cannot be read), and its rectangle on the screen (null when Windows does
    /// not give it).
    /// </summary>
    public sealed record Seen(IReadOnlyList<string> Titles, string? CommandLine, Rectangle? Bounds);

    /// <summary>
    /// <see cref="Seen"/> of the window in front when it is a window of a process named as this one (null for another
    /// program's window, which is not judged), and of every window of axKit's that Windows lists above it, visible and
    /// not minimized, top first, or of every one on view when <paramref name="allOnView"/> (the picture is a whole
    /// screen): what can lie inside the picture (<see cref="BundleWindows.InPicture"/>, one listing of the processes).
    /// The name is no proof (bundle AX-11.13): it only decides which windows are asked about, and a window of axKit's
    /// whose app cannot be told is refused by the caller.
    /// </summary>
    public static (Seen? Front, IReadOnlyList<Seen> Above) InPicture(nint front, bool allOnView)
    {
        var (frontIsAxKits, above) = BundleWindows.InPicture(front, allOnView);
        return (frontIsAxKits ? SeenOf(front) : null, [.. above.Select(SeenOf)]);
    }

    private static Seen SeenOf(nint window)
    {
        var titles = new List<string>();
        // The owners' titles: a Windows dialog's own title names no app, the window that owns it does. A few steps at
        // most, so that an odd chain ends.
        for (var (step, at) = (0, window); at != 0 && step < 8; step++, at = GetWindow(at, GW_OWNER))
        {
            if (TitleOf(at) is { Length: > 0 } title)
            {
                titles.Add(title);
            }
        }

        GetWindowThreadProcessId(window, out var owner);
        Rectangle? bounds = GetWindowRect(window, out var rect) ? Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom) : null;
        return new Seen(titles, ThisProgram.CommandLineOf(owner), bounds);
    }

    private const uint GW_OWNER = 4;

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(nint hWnd, out RECT rect);

    [DllImport("user32.dll")]
    private static extern nint GetWindow(nint hWnd, uint cmd);

    private static (string? Program, string? Title) Read(nint window, bool kept)
    {
        if (window == 0)
        {
            return (null, null);
        }

        string? program = null;
        GetWindowThreadProcessId(window, out var owner);
        if (owner != 0)
        {
            try
            {
                using var process = System.Diagnostics.Process.GetProcessById((int)owner);
                program = process.ProcessName;
            }
            catch (ArgumentException)
            {
                // Gone already.
            }
        }

        if (TitleOf(window) is not { } title)
        {
            return (program, null);
        }

        return (program, kept ? AxKitWindows.KeptTitle(title) : title);
    }

    /// <summary>
    /// A window's title without the door's words of axKit Tools (docs/axKit/SPEC.md AX-9.6), as the app gave it; null
    /// for none. A window of another program whose title happens to end in those very words loses them too: accepted,
    /// since they say nothing of that program. The length asked first, so that a long title is read whole, its end with it.
    /// </summary>
    private static string? TitleOf(nint window)
    {
        var room = GetWindowTextLength(window);
        if (room == 0)
        {
            return null;
        }

        var buffer = new StringBuilder(room + 1);
        var length = GetWindowText(window, buffer, buffer.Capacity);
        return length <= 0 ? null : McpAccess.TitleWithoutDoor(buffer.ToString(0, length));
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowTextLength(nint hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(nint hWnd, StringBuilder text, int max);
}
