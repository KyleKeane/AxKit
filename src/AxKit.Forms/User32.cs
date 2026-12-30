using System.Runtime.InteropServices;
using AxKit.Core;

namespace AxKit.Forms;

/// <summary>
/// The Win32 calls and messages more than one piece of the bundle makes, declared once. A file uses them through
/// <c>using static AxKit.Forms.User32;</c>. A call only one file makes stays declared in that file, next to its use.
/// </summary>
public static class User32
{
    public const int WM_KEYDOWN = 0x0100;
    public const int WM_KEYUP = 0x0101;
    public const int WM_SYSCOMMAND = 0x0112;
    public const int EM_SCROLLCARET = 0x00B7;
    public const int EM_GETLINECOUNT = 0x00BA;

    [DllImport("user32.dll")]
    public static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    public static extern bool PostMessage(nint hWnd, int msg, nint wParam, nint lParam);

    [DllImport("user32.dll")]
    public static extern bool SetForegroundWindow(nint hWnd);

    [DllImport("user32.dll")]
    public static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    public static extern bool IsWindowVisible(nint hWnd);

    [DllImport("user32.dll")]
    public static extern uint GetWindowThreadProcessId(nint hWnd, out uint processId);

    /// <summary><see cref="GetWindow"/>'s command for the window's owner.</summary>
    public const uint GW_OWNER = 4;

    [DllImport("user32.dll")]
    public static extern nint GetWindow(nint hWnd, uint cmd);

    [DllImport("user32.dll")]
    public static extern bool IsIconic(nint hWnd);

    /// <summary>A window's rectangle on the screen (<c>GetWindowRect</c>), null when Windows gives none (the window gone).</summary>
    public static ScreenArea? WindowArea(nint window) =>
        GetWindowRect(window, out var rect) ? new ScreenArea(rect.Left, rect.Top, rect.Right, rect.Bottom) : null;

    [StructLayout(LayoutKind.Sequential)]
    internal struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(nint hWnd, out RECT rect);

    /// <summary>The control with the keyboard focus in the calling thread's windows, active or not.</summary>
    [DllImport("user32.dll")]
    public static extern nint GetFocus();

    /// <summary>The window above a window by <paramref name="flags"/> (GA_ROOT, 2: the top-level window it is in).</summary>
    [DllImport("user32.dll")]
    internal static extern nint GetAncestor(nint hWnd, uint flags);

    /// <summary>A window's long value by its index (a style, GWL_STYLE -16, GWL_EXSTYLE -20).</summary>
    [DllImport("user32.dll")]
    public static extern nint GetWindowLongPtrW(nint hWnd, int index);

    /// <summary>The calling thread's own reading of the keyboard, a byte for each virtual key, 0x80 for down: the notice's hold until the keys are let go, the automation channel's modifiers.</summary>
    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool GetKeyboardState(byte[] state);

    /// <summary>The calling thread's keyboard state set, as a control's key handling reads it: the text box's own Left in <c>PlaceCaret</c> (put back at once after it), the automation channel's held keys.</summary>
    [DllImport("user32.dll")]
    internal static extern bool SetKeyboardState(byte[] state);

    /// <summary>Whether the calling thread is inside a message another thread or another program sent (the user's moment, <see cref="MessageCount"/>).</summary>
    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool InSendMessage();

    /// <summary>The time the message the thread took last was made, in milliseconds since Windows started, wrapping (<c>GetMessageTime</c>): an Enter's time for <see cref="AnswerKeys"/>.</summary>
    [DllImport("user32.dll")]
    public static extern int GetMessageTime();

    /// <summary>Milliseconds since the user's last key or mouse move in this session (<c>GetLastInputInfo</c>), -1 when Windows cannot tell: the wait of axKit Tools for a busy user, axPass's lock.</summary>
    public static long IdleMilliseconds()
    {
        var info = new LastInputInfo { Size = (uint)Marshal.SizeOf<LastInputInfo>() };
        return GetLastInputInfo(ref info) ? unchecked((uint)Environment.TickCount - info.Time) : -1;
    }

    /// <summary>The window flashed on the taskbar until it comes to the front (<c>FlashWindowEx</c>, all of it, until in front): a console window's turn that ended while the user was away, a notice a run through axKit Tools caused.</summary>
    public static void FlashUntilForeground(nint window)
    {
        var info = new FlashInfo { Size = (uint)Marshal.SizeOf<FlashInfo>(), Window = window, Flags = FlashAll | FlashTimerNoForeground };
        FlashWindowEx(ref info);
    }

    private const uint FlashAll = 3;
    private const uint FlashTimerNoForeground = 12;

    [StructLayout(LayoutKind.Sequential)]
    private struct LastInputInfo
    {
        public uint Size;
        public uint Time;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct FlashInfo
    {
        public uint Size;
        public nint Window;
        public uint Flags;
        public uint Count;
        public uint Timeout;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetLastInputInfo(ref LastInputInfo info);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool FlashWindowEx(ref FlashInfo info);

    // ---- a font as a control holds it, measured (the text box's scroll step, a list's row height) ----

    /// <summary>The text metric of a font (the fields nobody reads are there for the structure's size).</summary>
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct TEXTMETRICW
    {
        public int tmHeight;
        public int tmAscent;
        public int tmDescent;
        public int tmInternalLeading;
        public int tmExternalLeading;
        public int tmAveCharWidth;
        public int tmMaxCharWidth;
        public int tmWeight;
        public int tmOverhang;
        public int tmDigitizedAspectX;
        public int tmDigitizedAspectY;
        public char tmFirstChar;
        public char tmLastChar;
        public char tmDefaultChar;
        public char tmBreakChar;
        public byte tmItalic;
        public byte tmUnderlined;
        public byte tmStruckOut;
        public byte tmPitchAndFamily;
        public byte tmCharSet;
    }

    [DllImport("user32.dll")]
    internal static extern IntPtr GetDC(IntPtr hWnd);

    [DllImport("user32.dll")]
    internal static extern int ReleaseDC(IntPtr hWnd, IntPtr hdc);

    [DllImport("gdi32.dll")]
    internal static extern IntPtr SelectObject(IntPtr hdc, IntPtr gdiObject);

    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
    internal static extern bool GetTextMetricsW(IntPtr hdc, out TEXTMETRICW metrics);
}
