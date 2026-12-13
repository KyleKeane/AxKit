using System.Runtime.InteropServices;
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
    /// a <see cref="SeenWindow"/> of the window in front when it is a window of a process named as this one (null for another
    /// program's window, which is not judged), and of every window of axKit's that Windows lists above it, visible and
    /// not minimized, top first, or of every one on view when <paramref name="allOnView"/> (the picture is a whole
    /// screen): what can lie inside the picture (<see cref="BundleWindows.InPicture"/>, one listing of the processes).
    /// The name is no proof (bundle AX-11.13): it only decides which windows are asked about, and a window of axKit's
    /// whose app cannot be told is refused by the caller.
    /// </summary>
    public static (SeenWindow? Front, IReadOnlyList<SeenWindow> Above) InPicture(nint front, bool allOnView)
    {
        var (frontIsAxKits, above) = BundleWindows.InPicture(front, allOnView);
        return (frontIsAxKits ? SeenOf(front) : null, [.. above.Select(SeenOf)]);
    }

    private static SeenWindow SeenOf(nint window)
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
        ScreenArea? bounds = GetWindowRect(window, out var rect) ? new ScreenArea(rect.Left, rect.Top, rect.Right, rect.Bottom) : null;
        return new SeenWindow(titles, ThisProgram.CommandLineOf(owner), bounds);
    }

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
    /// since they say nothing of that program. Read by the bundle's one reader (<see cref="BundleWindows.WindowText"/>),
    /// the text as long as Windows counted it.
    /// </summary>
    private static string? TitleOf(nint window)
    {
        var (count, text) = BundleWindows.WindowText(window);
        return count <= 0 ? null : McpAccess.TitleWithoutDoor(text[..count]);
    }
}
