using System.Runtime.InteropServices;
using System.Text;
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
    public static (string? Program, string? Title) Describe(nint window)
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

        // An axKit window's title without the door's words of axKit Tools (docs/axKit/SPEC.md AX-9.6), as the app gave
        // it. A window of another program whose title happens to end in those very words loses them too: accepted, since
        // they say nothing of that program. The length asked first, so that a long title is read whole, its end with it.
        var room = GetWindowTextLength(window);
        if (room == 0)
        {
            return (program, null);
        }

        var buffer = new StringBuilder(room + 1);
        var length = GetWindowText(window, buffer, buffer.Capacity);
        return (program, length > 0 ? McpAccess.TitleWithoutDoor(buffer.ToString(0, length)) : null);
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowTextLength(nint hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(nint hWnd, StringBuilder text, int max);
}
