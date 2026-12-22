using System.Diagnostics;
using System.Runtime.InteropServices;

namespace KeyProbe;

/// <summary>
/// The probe's one window, "Key probe": a single-line text and a multi-line text, each named by its instruction, and
/// nothing else. Escape does nothing here (it is measured); Alt+F4 ends the probe. The messages are read by a message
/// filter, not by subclassing the texts: the filter sees each key message as the window's thread takes it from its
/// queue, before WinForms' own handling of dialog keys (Tab, Enter, Escape) can take it, and GetKeyState,
/// GetMessageTime and GetMessageExtraInfo then say what they say of that very message. Raw Input comes to the window
/// itself, in front or behind (RIDEV_INPUTSINK).
/// </summary>
internal sealed class ProbeForm : Form
{
    public const string LineName = "Hold Backspace here for two seconds, let go, then press Tab";
    public const string MultiName = "Hold Enter here for two seconds, let go; then, if you can, hold Enter and press Escape once while it is down; Alt+F4 ends the probe";

    /// <summary>The keys the sampler watches.</summary>
    private static readonly int[] SampledKeys = [ProbeLines.VkBackspace, ProbeLines.VkEnter, ProbeLines.VkEscape];

    private readonly ProbeFile _file;
    private readonly bool _sending;
    private readonly TextBox _line;
    private readonly TextBox _multi;
    private readonly KeyFilter _filter;
    private Thread? _sampler;
    private volatile bool _closing;
    private nint _handle;

    public ProbeForm(ProbeFile file, bool sending)
    {
        _file = file;
        _sending = sending;
        Text = "Key probe";
        AccessibleName = "Key probe";
        ClientSize = new Size(640, 360);
        StartPosition = FormStartPosition.CenterScreen;

        // Something for Backspace to take: spaces, which NVDA reads as blank rather than spelling out.
        _line = new TextBox
        {
            AccessibleName = LineName,
            Dock = DockStyle.Top,
            TabIndex = 0,
            Text = new string(' ', 400),
        };
        _multi = new TextBox
        {
            AccessibleName = MultiName,
            Dock = DockStyle.Fill,
            Multiline = true,
            AcceptsReturn = true,
            AcceptsTab = false,
            ScrollBars = ScrollBars.Vertical,
            TabIndex = 1,
        };

        // The caret at the end of the line, after WinForms' own selection of the whole text on the first focus.
        _line.GotFocus += (_, _) => BeginInvoke(() => _line.Select(_line.TextLength, 0));

        // The control docked to fill goes in first, so that the one at the top keeps its place above it.
        Controls.Add(_multi);
        Controls.Add(_line);
        ActiveControl = _line;
        _filter = new KeyFilter(this);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        _handle = Handle;
        var devices = new[]
        {
            new Native.RawInputDevice { UsagePage = 1, Usage = 6, Flags = Native.RidevInputSink, Target = Handle },
        };
        if (!Native.RegisterRawInputDevices(devices, 1, (uint)Marshal.SizeOf<Native.RawInputDevice>()))
        {
            _file.Note($"Raw Input could not be registered: error {Marshal.GetLastWin32Error()}.");
        }
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        Application.AddMessageFilter(_filter);
        _sampler = new Thread(Sample) { IsBackground = true, Name = "Key probe sampler", Priority = ThreadPriority.AboveNormal };
        _sampler.Start();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _line.Select();
        if (_sending)
        {
            new Thread(Send) { IsBackground = true, Name = "Key probe sender" }.Start();
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _closing = true;
        Application.RemoveMessageFilter(_filter);
        _sampler?.Join(1000);
        _file.End();
        base.OnFormClosed(e);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == Native.WmInput)
        {
            Raw(m.LParam, m.WParam);
        }

        // DefWindowProc too, which Windows asks for after a WM_INPUT.
        base.WndProc(ref m);
    }

    /// <summary>A key message for one of the texts, written as the filter takes it.</summary>
    private void KeyMessage(ref Message m)
    {
        var text = m.HWnd == _line.Handle ? "line" : m.HWnd == _multi.Handle ? "multi" : null;
        if (text is null)
        {
            return;
        }

        var now = ProbeFile.Now;
        var kind = m.Msg switch
        {
            Native.WmKeyDown => ProbeLines.KeyDown,
            Native.WmKeyUp => ProbeLines.KeyUp,
            Native.WmSysKeyDown => ProbeLines.SysKeyDown,
            Native.WmSysKeyUp => ProbeLines.SysKeyUp,
            Native.WmChar => ProbeLines.CharKind,
            _ => null,
        };
        if (kind is null)
        {
            return;
        }

        if (kind == ProbeLines.CharKind)
        {
            _file.Add(ProbeLines.Char(now, text, (int)m.WParam));
            return;
        }

        var vk = (int)m.WParam;
        _file.Add(ProbeLines.Message(now, kind, text, vk, m.LParam, Native.GetMessageTime(), Native.GetMessageExtraInfo(),
            Native.GetKeyState(vk), Native.GetAsyncKeyState(vk)));
    }

    /// <summary>A WM_INPUT: one line for a keyboard's.</summary>
    private void Raw(nint rawInput, nint wParam)
    {
        var now = ProbeFile.Now;
        var headerSize = (uint)Marshal.SizeOf<Native.RawInputHeader>();
        uint size = 0;
        Native.GetRawInputData(rawInput, Native.RidInput, 0, ref size, headerSize);
        if (size == 0)
        {
            return;
        }

        var buffer = Marshal.AllocHGlobal((int)size);
        try
        {
            if (Native.GetRawInputData(rawInput, Native.RidInput, buffer, ref size, headerSize) == uint.MaxValue)
            {
                return;
            }

            var header = Marshal.PtrToStructure<Native.RawInputHeader>(buffer);
            if (header.Type != Native.RimTypeKeyboard)
            {
                return;
            }

            var keyboard = Marshal.PtrToStructure<Native.RawKeyboard>(buffer + (int)headerSize);
            _file.Add(ProbeLines.Raw(now, keyboard.VKey, (keyboard.Flags & Native.RiKeyBreak) != 0, keyboard.MakeCode, keyboard.Flags,
                header.Device, keyboard.ExtraInformation, (long)wParam & 0xFF));
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    /// <summary>GetAsyncKeyState of Backspace, Enter and Escape every 5 ms, a line at each change, until the window closes.</summary>
    private void Sample()
    {
        var states = new bool?[SampledKeys.Length];
        var clock = Stopwatch.StartNew();
        var next = 0.0;
        while (!_closing)
        {
            if (clock.Elapsed.TotalMilliseconds >= next)
            {
                next += 5;
                for (var i = 0; i < SampledKeys.Length; i++)
                {
                    var down = (Native.GetAsyncKeyState(SampledKeys[i]) & 0x8000) != 0;
                    if (states[i] != down)
                    {
                        states[i] = down;
                        _file.Add(ProbeLines.Async(ProbeFile.Now, SampledKeys[i], down));
                    }
                }
            }

            // One millisecond at the timer's resolution of 1 ms (Program); the sampler never stalls the window's thread.
            Thread.Sleep(1);
        }
    }

    /// <summary>
    /// --send: once the window is in front, Backspace held (key-downs 33 ms apart for 1.5 s, then one key-up), Tab,
    /// Enter held the same way, Enter held with one Escape pressed while it is down; then the window closes. Before each
    /// key the window must still be in front: when it is not, the key held is let go and nothing more is sent.
    /// </summary>
    private void Send()
    {
        var waited = Stopwatch.StartNew();
        while (Native.GetForegroundWindow() != _handle)
        {
            if (waited.ElapsedMilliseconds > 10000 || _closing)
            {
                _file.Note("send: the window did not come to the front within ten seconds; nothing was sent.");
                CloseSoon();
                return;
            }

            Thread.Sleep(50);
        }

        Thread.Sleep(700);
        var done = Hold(ProbeLines.VkBackspace, escape: false)
            && Pause(400) && Press(ProbeLines.VkTab)
            && Pause(400) && Hold(ProbeLines.VkEnter, escape: false)
            && Pause(600) && Hold(ProbeLines.VkEnter, escape: true);
        if (!done)
        {
            _file.Note("send: the window left the front; the rest was not sent.");
        }

        Thread.Sleep(600);
        CloseSoon();
    }

    private bool Hold(int vk, bool escape)
    {
        var clock = Stopwatch.StartNew();
        const int count = 46; // 0, 33, ... 1485 ms: key-downs 33 ms apart for 1.5 s.
        for (var i = 0; i < count; i++)
        {
            while (clock.Elapsed.TotalMilliseconds < i * 33.0)
            {
                Thread.Sleep(1);
            }

            if (!InFront())
            {
                Key(vk, up: true);
                return false;
            }

            Key(vk, up: false);
            if (escape && i == count / 2)
            {
                Thread.Sleep(10);
                Key(ProbeLines.VkEscape, up: false);
                Thread.Sleep(30);
                Key(ProbeLines.VkEscape, up: true);
            }
        }

        Thread.Sleep(33);
        Key(vk, up: true);
        return true;
    }

    private bool Press(int vk)
    {
        if (!InFront())
        {
            return false;
        }

        Key(vk, up: false);
        Thread.Sleep(30);
        Key(vk, up: true);
        return true;
    }

    private static bool Pause(int ms)
    {
        Thread.Sleep(ms);
        return true;
    }

    private bool InFront() => !_closing && Native.GetForegroundWindow() == _handle;

    private void Key(int vk, bool up)
    {
        _file.Add(ProbeLines.Sent(ProbeFile.Now, vk, up));
        var input = new Native.Input
        {
            Type = Native.InputKeyboard,
            Keyboard = new Native.KeyboardInput
            {
                Key = (ushort)vk,
                Scan = (ushort)Native.MapVirtualKeyW((uint)vk, Native.MapVkToScan),
                Flags = up ? Native.KeyEventUp : 0,
                ExtraInfo = (nint)ProbeLines.ProbeMark,
            },
        };
        Native.SendInput(1, [input], Marshal.SizeOf<Native.Input>());
    }

    private void CloseSoon()
    {
        if (!_closing && IsHandleCreated)
        {
            BeginInvoke(Close);
        }
    }

    /// <summary>The filter that hands the window every key message of its texts; it takes none of them.</summary>
    private sealed class KeyFilter(ProbeForm form) : IMessageFilter
    {
        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg is Native.WmKeyDown or Native.WmKeyUp or Native.WmChar or Native.WmSysKeyDown or Native.WmSysKeyUp)
            {
                form.KeyMessage(ref m);
            }

            return false;
        }
    }
}
