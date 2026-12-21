using System.Runtime.InteropServices;
using AxKit.Core;

namespace AxKit.Forms;

/// <summary>
/// The words of a hotkey window that is not in front, shown as a Windows notification (docs/axKit/SPEC.md AX-7.3e; the
/// maintainer's three decisions of 2026-12-21): NVDA speaks no UI Automation notification of a program that is not in
/// front, and reads a Windows notification as it appears, in the user's own voice and speed; nothing takes the focus.
/// The door alone calls it (<see cref="EventDoor.SayOrNotify"/>), after the kind's sound and after the record of what
/// was said got the words. The notification is the notification area's balloon (<c>Shell_NotifyIconW</c> with
/// <c>NIF_INFO</c>), which needs no package identity and which Windows 10 and 11 show as a notification and keep in
/// the notification centre; a toast would need an identity the copy from GitHub has not. A balloon needs an icon in
/// the notification area: one per process, named by the app, added at the first notification and taken away only at the
/// window's end (<see cref="Remove"/>), so that axKit never takes its notification away while the app runs (the third
/// decision: "Leave it in the centre"); the icon does nothing when pressed. Windows' own notification sound is not
/// asked for (<c>NIIF_NOSOUND</c>): the kind's sound from the door's table is the sound. Only a fixed sentence of the
/// window's is ever shown, never a text the user had in hand (it stays in Windows' notification centre). Nothing is
/// shown from a desktop that is not the one in front: a window script's run on its own desktop shows none on the
/// user's, whose notification area that desktop has not anyway, and the record of what was said holds the words.
/// UI thread only.
/// </summary>
internal static class BackgroundNotice
{
    private const uint NIM_ADD = 0;
    private const uint NIM_MODIFY = 1;
    private const uint NIM_DELETE = 2;
    private const uint NIM_SETVERSION = 4;
    private const uint NIF_ICON = 0x02;
    private const uint NIF_TIP = 0x04;
    private const uint NIF_INFO = 0x10;
    private const uint NIF_SHOWTIP = 0x80;
    private const uint NIIF_NOSOUND = 0x10;
    private const uint NOTIFYICON_VERSION_4 = 4;

    /// <summary>The icon's number within its window: one icon a process.</summary>
    private const uint IconId = 1;

    /// <summary>The window the icon was added with, 0 while there is none.</summary>
    private static nint _window;

    /// <summary>The program file's own icon, kept for the life of the process: the notification area holds its handle.</summary>
    private static Icon? _icon;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NOTIFYICONDATAW
    {
        public int cbSize;
        public nint hWnd;
        public uint uID;
        public uint uFlags;
        public uint uCallbackMessage;
        public nint hIcon;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string szTip;

        public uint dwState;
        public uint dwStateMask;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string szInfo;

        /// <summary><c>uVersion</c>, in a union with <c>uTimeout</c>.</summary>
        public uint uVersion;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string szInfoTitle;

        public uint dwInfoFlags;
        public Guid guidItem;
        public nint hBalloonIcon;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern bool Shell_NotifyIconW(uint message, ref NOTIFYICONDATAW data);

    /// <summary>
    /// <paramref name="words"/> shown as a Windows notification titled with the app's name, from the icon of
    /// <paramref name="window"/>'s process; false when nothing was shown (not the desktop in front, or Windows refused),
    /// which the log says, never the words.
    /// </summary>
    internal static bool Show(HotkeyForm window, string words)
    {
        if (!InputDesktop.IsThisThreads())
        {
            Log.Info("A notification not shown: this desktop is not the one in front");
            return false;
        }

        var handle = window.Handle;
        if (_window != handle)
        {
            Remove();
            if (!Add(handle, window.AppName))
            {
                return false;
            }
        }

        var balloon = Data(handle);
        balloon.uFlags = NIF_INFO;
        balloon.szInfo = Fitted(words, 255);
        balloon.szInfoTitle = Fitted(window.AppName, 63);
        balloon.dwInfoFlags = NIIF_NOSOUND;
        if (Shell_NotifyIconW(NIM_MODIFY, ref balloon))
        {
            return true;
        }

        // The taskbar was made again (Explorer started again) and its icons are gone: the icon added once more.
        _window = 0;
        if (Add(handle, window.AppName) && Shell_NotifyIconW(NIM_MODIFY, ref balloon))
        {
            return true;
        }

        Log.Info("A notification not shown: Windows refused it");
        return false;
    }

    /// <summary>The icon taken out of the notification area at the end of the window it was added with (<see cref="HotkeyForm"/>'s handle destroyed for good); nothing for another window.</summary>
    internal static void Remove(nint window)
    {
        if (window != 0 && window == _window)
        {
            Remove();
        }
    }

    private static void Remove()
    {
        if (_window == 0)
        {
            return;
        }

        var data = Data(_window);
        Shell_NotifyIconW(NIM_DELETE, ref data);
        _window = 0;
    }

    /// <summary>The icon added, named <paramref name="name"/>, and set to the behaviour of Windows Vista and later.</summary>
    private static bool Add(nint window, string name)
    {
        _icon ??= (Environment.ProcessPath is { } path ? Icon.ExtractAssociatedIcon(path) : null) ?? SystemIcons.Application;
        var data = Data(window);
        data.uFlags = NIF_ICON | NIF_TIP | NIF_SHOWTIP;
        data.hIcon = _icon.Handle;
        data.szTip = Fitted(name, 127);
        if (!Shell_NotifyIconW(NIM_ADD, ref data))
        {
            Log.Info("The notification area's icon could not be added");
            return false;
        }

        data.uVersion = NOTIFYICON_VERSION_4;
        Shell_NotifyIconW(NIM_SETVERSION, ref data);
        _window = window;
        Log.Info("The notification area's icon added, for the words said from behind");
        return true;
    }

    private static NOTIFYICONDATAW Data(nint window) => new()
    {
        cbSize = Marshal.SizeOf<NOTIFYICONDATAW>(),
        hWnd = window,
        uID = IconId,
        szTip = string.Empty,
        szInfo = string.Empty,
        szInfoTitle = string.Empty,
    };

    /// <summary>A text within the room Windows gives it, in characters before the closing null.</summary>
    private static string Fitted(string text, int most) => text.Length <= most ? text : text[..most];

    /// <summary>Whether the thread's desktop is the one Windows shows and takes input on, by name.</summary>
    private static class InputDesktop
    {
        private const int UOI_NAME = 2;
        private const uint DESKTOP_READOBJECTS = 0x0001;

        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentThreadId();

        [DllImport("user32.dll")]
        private static extern nint GetThreadDesktop(uint threadId);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern nint OpenInputDesktop(uint flags, bool inherit, uint access);

        [DllImport("user32.dll")]
        private static extern bool CloseDesktop(nint desktop);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool GetUserObjectInformationW(nint handle, int index, char[] info, int length, out int needed);

        /// <summary>False when the desktop in front cannot be opened (a locked session's) or its name read: nothing is shown then.</summary>
        internal static bool IsThisThreads()
        {
            var input = OpenInputDesktop(0, false, DESKTOP_READOBJECTS);
            if (input == 0)
            {
                return false;
            }

            try
            {
                return NameOf(GetThreadDesktop(GetCurrentThreadId())) is { Length: > 0 } own
                    && string.Equals(own, NameOf(input), StringComparison.OrdinalIgnoreCase);
            }
            finally
            {
                CloseDesktop(input);
            }
        }

        private static string? NameOf(nint desktop)
        {
            if (desktop == 0)
            {
                return null;
            }

            var name = new char[256];
            return GetUserObjectInformationW(desktop, UOI_NAME, name, name.Length * sizeof(char), out _)
                ? new string(name).Split('\0')[0]
                : null;
        }
    }
}
