using System.Runtime.InteropServices;

namespace AxAutomate.Core;

/// <summary>
/// The NVDA tier's other program for the step <c>away</c>: a small top-level window of the runner's own process, titled
/// as the channel's is ("axKit test run, another window"), made on a thread of its own with a message loop and ended
/// with <see cref="Dispose"/>. The runner takes the foreground for it (<see cref="Native.TakeForeground"/>), so the window
/// under test sees another program come in front, as at Alt+Tab to another program (a hotkey window hides then,
/// docs/axStart/SPEC.md AS-3.5, which the channel's own one-pixel window of the window's own process never makes it do).
/// </summary>
public sealed class RunnerWindow : IDisposable
{
    /// <summary>The title the channel's own window of the same step has.</summary>
    public const string Title = "axKit test run, another window";

    private const int WS_POPUP = unchecked((int)0x80000000);
    private const int WS_VISIBLE = 0x10000000;
    private const int WS_EX_TOOLWINDOW = 0x80;
    private const uint WM_QUIT = 0x0012;

    private readonly Thread _thread;
    private readonly ManualResetEventSlim _made = new();
    private nint _handle;
    private uint _threadId;

    /// <summary>Makes the window and its message loop; <see cref="Handle"/> is 0 when Windows would not make it.</summary>
    public RunnerWindow()
    {
        _thread = new Thread(Loop) { IsBackground = true, Name = "away window" };
        _thread.Start();
        _made.Wait(5000);
    }

    /// <summary>The window, 0 when it could not be made.</summary>
    public nint Handle => _handle;

    private void Loop()
    {
        _threadId = GetCurrentThreadId();
        _handle = CreateWindowExW(WS_EX_TOOLWINDOW, "STATIC", Title, WS_POPUP | WS_VISIBLE, 0, 0, 1, 1, 0, 0, 0, 0);
        _made.Set();
        if (_handle == 0)
        {
            return;
        }

        while (GetMessageW(out var message, 0, 0, 0) > 0)
        {
            TranslateMessage(ref message);
            DispatchMessageW(ref message);
        }

        DestroyWindow(_handle);
    }

    /// <summary>The window ended: its loop is told to quit and destroys it on its own thread.</summary>
    public void Dispose()
    {
        if (_handle != 0)
        {
            PostThreadMessageW(_threadId, WM_QUIT, 0, 0);
            _thread.Join(2000);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Message
    {
        public nint Window;
        public uint Id;
        public nint WParam;
        public nint LParam;
        public uint Time;
        public int X;
        public int Y;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern nint CreateWindowExW(int exStyle, string className, string title, int style, int x, int y, int width, int height, nint parent, nint menu, nint instance, nint parameter);

    [DllImport("user32.dll")]
    private static extern int GetMessageW(out Message message, nint window, uint min, uint max);

    [DllImport("user32.dll")]
    private static extern bool TranslateMessage(ref Message message);

    [DllImport("user32.dll")]
    private static extern nint DispatchMessageW(ref Message message);

    [DllImport("user32.dll")]
    private static extern bool DestroyWindow(nint window);

    [DllImport("user32.dll")]
    private static extern bool PostThreadMessageW(uint thread, uint message, nint wParam, nint lParam);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();
}
