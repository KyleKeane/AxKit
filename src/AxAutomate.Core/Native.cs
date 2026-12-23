using System.Diagnostics;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

namespace AxAutomate.Core;

internal static class Native
{
    [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
    public static extern bool PlaySoundW(string? sound, nint module, uint flags);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct STARTUPINFO
    {
        public int cb;
        public string? lpReserved;
        public string? lpDesktop;
        public string? lpTitle;
        public int dwX, dwY, dwXSize, dwYSize, dwXCountChars, dwYCountChars, dwFillAttribute, dwFlags;
        public short wShowWindow, cbReserved2;
        public nint lpReserved2, hStdInput, hStdOutput, hStdError;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct PROCESS_INFORMATION
    {
        public nint hProcess, hThread;
        public int dwProcessId, dwThreadId;
    }

    /// <summary>This process's environment block as Windows keeps it, the hidden per-drive folders (=C:) included.</summary>
    [DllImport("kernel32.dll")]
    public static extern nint GetEnvironmentStringsW();

    [DllImport("kernel32.dll")]
    public static extern bool FreeEnvironmentStringsW(nint block);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern nint CreateDesktopW(string name, nint device, nint devmode, int flags, uint access, nint attributes);

    [DllImport("user32.dll")]
    public static extern bool CloseDesktop(nint desktop);

    private delegate bool EnumWindowsProc(nint window, nint parameter);

    [DllImport("user32.dll")]
    private static extern bool EnumDesktopWindows(nint desktop, EnumWindowsProc callback, nint parameter);

    /// <summary>The processes with a top-level window on the desktop.</summary>
    public static HashSet<int> DesktopProcesses(nint desktop)
    {
        var ids = new HashSet<int>();
        EnumDesktopWindows(desktop, (window, _) =>
        {
            GetWindowThreadProcessId(window, out var id);
            ids.Add(id);
            return true;
        }, 0);
        return ids;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct PROCESSENTRY32W
    {
        public int dwSize;
        public int cntUsage;
        public int th32ProcessID;
        public nint th32DefaultHeapID;
        public int th32ModuleID;
        public int cntThreads;
        public int th32ParentProcessID;
        public int pcPriClassBase;
        public int dwFlags;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string szExeFile;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern nint CreateToolhelp32Snapshot(uint flags, int processId);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern bool Process32FirstW(nint snapshot, ref PROCESSENTRY32W entry);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern bool Process32NextW(nint snapshot, ref PROCESSENTRY32W entry);

    /// <summary>
    /// Every living descendant of the process, from one snapshot of the processes and their parents. A child must have
    /// started after its parent, so that a parent's number reused by a newer process never adopts an older one.
    /// </summary>
    public static HashSet<int> Descendants(int root)
    {
        var parents = new Dictionary<int, int>();
        var snapshot = CreateToolhelp32Snapshot(0x2, 0);
        if (snapshot == -1)
        {
            return [];
        }

        try
        {
            var entry = new PROCESSENTRY32W { dwSize = Marshal.SizeOf<PROCESSENTRY32W>() };
            for (var more = Process32FirstW(snapshot, ref entry); more; more = Process32NextW(snapshot, ref entry))
            {
                parents[entry.th32ProcessID] = entry.th32ParentProcessID;
            }
        }
        finally
        {
            CloseHandle(snapshot);
        }

        var family = new HashSet<int> { root };
        for (var grew = true; grew;)
        {
            grew = false;
            foreach (var (child, parent) in parents)
            {
                if (!family.Contains(child) && family.Contains(parent) && StartedAfter(child, parent))
                {
                    family.Add(child);
                    grew = true;
                }
            }
        }

        family.Remove(root);
        return family;
    }

    private static bool StartedAfter(int child, int parent)
    {
        try
        {
            using var first = Process.GetProcessById(parent);
            using var second = Process.GetProcessById(child);
            return second.StartTime >= first.StartTime;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return false;
        }
    }


    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern bool CreateProcessW(string? application, StringBuilder commandLine, nint processAttributes, nint threadAttributes,
        bool inheritHandles, int flags, nint environment, string? directory, ref STARTUPINFO startup, out PROCESS_INFORMATION info);

    [DllImport("kernel32.dll")]
    public static extern bool CloseHandle(nint handle);

    [DllImport("user32.dll")]
    public static extern bool AllowSetForegroundWindow(int processId);

    // ---- the NVDA tier's keyboard: SendInput, as a keyboard types ----

    private const int INPUT_KEYBOARD = 1;
    private const uint KEYEVENTF_EXTENDEDKEY = 0x0001;
    private const uint KEYEVENTF_KEYUP = 0x0002;
    private const uint KEYEVENTF_UNICODE = 0x0004;

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public nint dwExtraInfo;
    }

    [StructLayout(LayoutKind.Explicit, Size = 40)]
    private struct INPUT
    {
        [FieldOffset(0)]
        public int type;

        [FieldOffset(8)]
        public KEYBDINPUT ki;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint count, INPUT[] inputs, int size);

    [DllImport("user32.dll")]
    public static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    public static extern int GetWindowThreadProcessId(nint window, out int processId);

    /// <summary>The process of the window in front.</summary>
    public static int ForegroundProcess()
    {
        GetWindowThreadProcessId(GetForegroundWindow(), out var id);
        return id;
    }

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc callback, nint parameter);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(nint window);

    [DllImport("user32.dll")]
    private static extern nint GetWindow(nint window, uint command);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(nint window);

    /// <summary>
    /// The thread of the window a process of the run shows: its first visible WinForms top-level window without an
    /// owner, on the run's own desktop (<paramref name="desktop"/>) or, with 0, on this desktop (the NVDA tier); 0 when
    /// it shows none. The window's own thread, which the step <c>hold</c> holds still (<see cref="ThreadHold"/>), never
    /// another thread of the process: Windows' text services show windows of their own in it on a thread of their own
    /// ("UAC Input Indicator", visible and without an owner; the first run of hold, 2026-12-16, held that thread and
    /// not the window's), and .NET's hidden window for system events has one too.
    /// </summary>
    public static int WindowThread(nint desktop, int processId)
    {
        var thread = 0;
        EnumWindowsProc look = (window, _) =>
        {
            var owner = GetWindowThreadProcessId(window, out var id);
            // 4 is GW_OWNER.
            if (id == processId && IsWindowVisible(window) && GetWindow(window, 4) == 0 && IsFormsWindow(window))
            {
                thread = owner;
                return false;
            }

            return true;
        };
        if (desktop != 0)
        {
            EnumDesktopWindows(desktop, look, 0);
        }
        else
        {
            EnumWindows(look, 0);
        }

        return thread;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassNameW(nint window, StringBuilder name, int size);

    /// <summary>Whether the window is one of WinForms' own, by its class name ("WindowsForms10.Window.8.app..."); never one Windows' text services make in the process.</summary>
    private static bool IsFormsWindow(nint window)
    {
        var name = new StringBuilder(64);
        return GetClassNameW(window, name, name.Capacity) > 0 && name.ToString().StartsWith("WindowsForms", StringComparison.Ordinal);
    }

    /// <summary>THREAD_SUSPEND_RESUME: the one right <see cref="OpenThread"/> asks for.</summary>
    public const uint ThreadSuspendResume = 0x0002;

    [DllImport("kernel32.dll", SetLastError = true)]
    public static extern nint OpenThread(uint access, bool inheritHandle, int threadId);

    /// <summary>The thread's previous suspend count, or uint.MaxValue on failure.</summary>
    [DllImport("kernel32.dll", SetLastError = true)]
    public static extern uint SuspendThread(nint thread);

    /// <summary>The thread's previous suspend count, or uint.MaxValue on failure.</summary>
    [DllImport("kernel32.dll", SetLastError = true)]
    public static extern uint ResumeThread(nint thread);

    /// <summary>
    /// The NVDA tier: the window a process shows on this desktop, its first visible top-level window without an owner
    /// in Z order; 0 when it shows none (a background app started hidden). Only ever asked of a process the run started.
    /// </summary>
    public static nint ShownWindow(int processId)
    {
        nint found = 0;
        EnumWindows((window, _) =>
        {
            GetWindowThreadProcessId(window, out var id);
            // 4 is GW_OWNER.
            if (id == processId && IsWindowVisible(window) && GetWindow(window, 4) == 0)
            {
                found = window;
                return false;
            }

            return true;
        }, 0);
        return found;
    }

    /// <summary>
    /// The NVDA tier: the runner takes the foreground for a window of the run. Windows lets a program
    /// bring a window forward only when it has the right to the foreground, which a runner started from a terminal
    /// behind the desktop has not; a key press of the program's own gives it. So: Alt down, the window set in front
    /// (and its process given the right too, for its own activation right after), Alt up, whatever happens between.
    /// The Alt going down reaches the window in front, the one key the runner ever sends to a window outside the run;
    /// a window that only sees Alt go down opens no menu, and it loses the foreground at once. The Alt going up
    /// reaches the run's window, which saw no Alt go down and so should open no menu either; the caller asks the
    /// window all the same (<see cref="Front.LeavesMenu"/>).
    /// </summary>
    public static void TakeForeground(nint window, int processId)
    {
        const ushort alt = 0x12;
        Send([Key(alt, up: false)]);
        try
        {
            // Security rule SR-116: Every right to the foreground axKit hands on goes to one process by its id.
            AllowSetForegroundWindow(processId);
            SetForegroundWindow(window);
            Thread.Sleep(50);
        }
        finally
        {
            Send([Key(alt, up: true)]);
        }
    }

    /// <summary>The program whose window is in front, by its process name alone (never a title, which can hold a file's or a person's name); "no program" when no window is.</summary>
    public static string ForegroundProgram()
    {
        var id = ForegroundProcess();
        if (id == 0)
        {
            return "no program";
        }

        try
        {
            using var process = Process.GetProcessById(id);
            return process.ProcessName;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return "a program that has ended";
        }
    }

    /// <summary>
    /// The start of a key step's failure when Windows took fewer inputs than <c>SendInput</c> was given (another
    /// desktop's input, a program that blocks input, UIPI): nothing was pressed, so the step fails there and then
    /// (docs/axKit/automation.md section 3, "A key that did not arrive"). The key's name follows it.
    /// </summary>
    public const string NotTaken = "Windows did not take the key";

    /// <summary>
    /// Key presses as the channel's keys step spells them, "ctrl+shift+p escape down", each one pressed and released with
    /// its modifiers. <paramref name="inFront"/> is asked before each press: a key goes only to a window of the run, never
    /// to the user's own (keys would otherwise reach the user's axChatCloud window between scripts). Each press whose key
    /// went down is added to <paramref name="pressed"/> (a new list when none is given), so that a step that fails
    /// midway still knows what it sent; a key Windows did not take throws <see cref="NotTaken"/> with the key's name,
    /// after its key-up and its modifiers' have been sent all the same.
    /// </summary>
    public static List<KeyPress> Keys(string presses, Func<bool> inFront, List<KeyPress>? pressed = null)
    {
        pressed ??= [];
        foreach (var press in presses.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (!inFront())
            {
                throw new InvalidOperationException("no window of the run is in front; the key was not sent");
            }

            var (modifiers, key) = Chord(press);
            var before = Speech.LogLength();
            // As fingers do it: the modifiers held a moment before the key, the key held a moment, the modifiers let go
            // after; NVDA takes the keys it has scripts for (Ctrl with an arrow moves by word or paragraph) off the
            // hook and sends them on itself, and one of two in the same instant would otherwise be lost now and then.
            var taken = Send(modifiers.Select(vk => Key(vk, up: false)));
            try
            {
                var at = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                if (taken && Send([Key(key, up: false)]))
                {
                    pressed.Add(new KeyPress(at, press));
                }
                else
                {
                    taken = false;
                }
            }
            finally
            {
                // Every key that went down goes up, whatever Windows took.
                Send([Key(key, up: true)]);
                Send(Enumerable.Reverse(modifiers).Select(vk => Key(vk, up: true)));
            }

            if (!taken)
            {
                throw new InvalidOperationException($"{NotTaken} {press}");
            }

            Speech.SettleAfterKey(before, 400);
        }

        return pressed;
    }

    /// <summary>
    /// The step <c>quick</c> with NVDA: one press of a run at a person's pace, a real key as <see cref="Keys"/> sends
    /// it (the modifiers down before the key and up after it, the key down and up), held only
    /// <see cref="QuickHoldMs"/>, and never waiting for NVDA: the caller paces the presses. The moment the key went
    /// down, in Unix milliseconds. A key Windows did not take throws <see cref="NotTaken"/> with the key's name, after
    /// its key-up and its modifiers' have been sent all the same.
    /// </summary>
    public static long Tap(string press)
    {
        var (modifiers, key) = Chord(press);
        var taken = true;
        if (modifiers.Count > 0)
        {
            taken = SendInput((uint)modifiers.Count, [.. modifiers.Select(vk => Key(vk, up: false))], Marshal.SizeOf<INPUT>()) == modifiers.Count;
            Thread.Sleep(QuickHoldMs);
        }

        var at = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        try
        {
            taken = taken && SendInput(1, [Key(key, up: false)], Marshal.SizeOf<INPUT>()) == 1;
            Thread.Sleep(QuickHoldMs);
        }
        finally
        {
            SendInput(1, [Key(key, up: true)], Marshal.SizeOf<INPUT>());
            if (modifiers.Count > 0)
            {
                SendInput((uint)modifiers.Count, [.. Enumerable.Reverse(modifiers).Select(vk => Key(vk, up: true))], Marshal.SizeOf<INPUT>());
            }
        }

        return taken ? at : throw new InvalidOperationException($"{NotTaken} {press}");
    }

    /// <summary>
    /// The step <c>held</c> with NVDA: one key-down of a key with no modifier, as a keyboard sends a held key's press and
    /// each of its repeats (Windows marks a key-down of a key already down as a repeat itself); false when Windows did
    /// not take it. The caller lets the key go with <see cref="KeyUp"/> on every path out of the step.
    /// </summary>
    public static bool KeyDown(string key) => SendInput(1, [Key(VirtualKey(key), up: false)], Marshal.SizeOf<INPUT>()) == 1;

    /// <summary>The key a <see cref="KeyDown"/> held let go, whichever window is in front: a key left down is the worst the step could do.</summary>
    public static void KeyUp(string key) => SendInput(1, [Key(VirtualKey(key), up: true)], Marshal.SizeOf<INPUT>());

    /// <summary>How long a key of <see cref="Tap"/> is held, and its modifiers before it: short enough for a held arrow's repeat, 30 ms apart.</summary>
    private const int QuickHoldMs = 8;

    /// <summary>A press as the scripts spell it, "ctrl+shift+p", as its modifiers' codes and its key's.</summary>
    private static (List<ushort> Modifiers, ushort Key) Chord(string press)
    {
        var parts = press.Split('+');
        var modifiers = parts[..^1].Select(part => part.ToLowerInvariant() switch
        {
            "ctrl" => (ushort)0x11,
            "shift" => (ushort)0x10,
            "alt" => (ushort)0x12,
            // NVDA's own modifier, Insert: one of NVDA's modifier keys by default in both its keyboard layouts (the
            // modifier keys are a setting apart from the layout; CapsLock is one only when the user chose it). The
            // layout decides what a chord does: NVDA+End reads the status bar in the desktop layout, NVDA+Shift+End
            // in the laptop layout. "nvda+1" turns input help on and off, which names what NVDA does with the next
            // key (a probe, 2026-11-01).
            "nvda" or "insert" => (ushort)0x2D,
            _ => throw new ArgumentException($"unknown modifier {part}"),
        }).ToList();
        return (modifiers, VirtualKey(parts[^1]));
    }

    /// <summary>The inputs sent, then a moment's pause; whether Windows took every one (<c>SendInput</c>'s answer). None to send is taken.</summary>
    private static bool Send(IEnumerable<INPUT> inputs)
    {
        var batch = inputs.ToArray();
        if (batch.Length == 0)
        {
            return true;
        }

        var taken = SendInput((uint)batch.Length, batch, Marshal.SizeOf<INPUT>());
        Thread.Sleep(30);
        return taken == batch.Length;
    }

    /// <summary>
    /// Characters as typed, each a Unicode key press, each only while a window of the run is in front. A character
    /// Windows did not take throws, "Windows did not take the character" (<see cref="NotTaken"/>'s fault for a text).
    /// </summary>
    public static void Type(string text, Func<bool> inFront)
    {
        var before = Speech.LogLength();
        foreach (var c in text)
        {
            if (!inFront())
            {
                throw new InvalidOperationException("no window of the run is in front; the character was not sent");
            }

            INPUT[] inputs =
            [
                new INPUT { type = INPUT_KEYBOARD, ki = new KEYBDINPUT { wScan = c, dwFlags = KEYEVENTF_UNICODE } },
                new INPUT { type = INPUT_KEYBOARD, ki = new KEYBDINPUT { wScan = c, dwFlags = KEYEVENTF_UNICODE | KEYEVENTF_KEYUP } },
            ];
            if (SendInput(2, inputs, Marshal.SizeOf<INPUT>()) != 2)
            {
                throw new InvalidOperationException("Windows did not take the character");
            }

            Thread.Sleep(20);
        }

        Speech.SettleAfterKey(before, 400);
    }

    [DllImport("user32.dll")]
    private static extern uint MapVirtualKeyW(uint code, uint mapType);

    /// <summary>
    /// One key as a keyboard sends it: its scan code, and the extended flag for Page Up to Delete and the arrows. Without
    /// the flag those are the numeric keypad's keys, which NVDA's desktop layout takes for its review cursor and never
    /// passes on (the first full NVDA pass, 2026-10-31: no caret moved).
    /// </summary>
    private static INPUT Key(ushort vk, bool up)
    {
        var extended = vk is >= 0x21 and <= 0x2E;
        var flags = (up ? KEYEVENTF_KEYUP : 0) | (extended ? KEYEVENTF_EXTENDEDKEY : 0);
        return new() { type = INPUT_KEYBOARD, ki = new KEYBDINPUT { wVk = vk, wScan = (ushort)MapVirtualKeyW(vk, 0), dwFlags = flags } };
    }

    /// <summary>
    /// A key's code by its name in the one chord vocabulary (<see cref="AxKit.Core.KeyChord"/>,
    /// docs/axKit/user-workflows.md WF-2.2): the names the channel's <c>keys</c> takes and the window writes its
    /// commands' chords in, so that a chord a window lists is one this tier can press too (the step <c>do</c>). The
    /// modifiers, NVDA's own among them, stay <see cref="Keys"/>'s.
    /// </summary>
    private static ushort VirtualKey(string name) =>
        AxKit.Core.KeyChord.Code(name) is { } code ? (ushort)code : throw new ArgumentException($"unknown key {name}");
}
