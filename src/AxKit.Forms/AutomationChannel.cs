using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using AxKit.Core;
using static AxKit.Forms.User32;

namespace AxKit.Forms;

/// <summary>
/// The automation channel of a window (docs/axKit/automation.md, tier 2): on only when the environment variable
/// <c>AXKIT_AUTOMATION</c> is set, as the test runner sets it for the processes it starts on its own desktop. One named
/// pipe, <c>axkit-auto-&lt;process id&gt;</c>, one instance of it for the window's life (<see cref="Serve"/>), one
/// command per line and one JSON answer per line: <c>keys</c>,
/// <c>type</c>, <c>focus</c>, <c>text</c>, <c>list</c>, <c>said</c>, <c>state</c>, <c>menu</c>, <c>close</c>,
/// <c>activate</c>, <c>problems</c> (the command list's, AK-2.4), <c>commands</c> (the palette's lines),
/// <c>commands data</c> (the window's commands as data, each with its key as a chord and the chord that would run it
/// now, docs/axKit/user-workflows.md WF-2.3), <c>choose</c> (one menu item by exactly its label and its menus), and for
/// the workflow graph's crawl (docs/axKit/workflow-graph.md) <c>places</c> (the window's places and the focusable
/// controls of no place), <c>goto</c> (the focus put on a place by its id), <c>events</c> (the kinds of event raised
/// since the last ask), <c>press</c> (keys as <c>keys</c> posts them, the answer not waiting for what they open) and
/// <c>dismiss</c> (a Windows dialog closed as its Cancel closes it); for a key held down <c>down</c> and <c>up</c>
/// (its key-downs, every one after the first marked as a repeat, and its key-up), and <c>keydowns</c> (how many
/// key-downs the window's own loop has taken, never which). <c>state</c> and every focus move of the timeline carry the place and what is over it.
/// Keys are posted to the focused control through the window's own message queue with the modifiers set in the
/// thread's keyboard state, so that <c>ProcessCmdKey</c> and the controls see them as typed; nothing reaches another
/// program. A key's name is one of <see cref="KeyChord"/>'s, the vocabulary the listing writes its chords in.
/// </summary>
internal sealed class AutomationChannel : IMessageFilter
{
    /// <summary>The scan code in the keys the channel posts: the message filter knows them by it and sets their modifiers as each is handled.</summary>
    private const int Marker = 0x7F;

    /// <summary>The modifiers of each posted key press, in order, applied when its key down reaches the message loop.</summary>
    private readonly Queue<Keys> _modifiers = new();

    private const int WM_CHAR = 0x0102;
    private const int WM_SYSKEYDOWN = 0x0104;
    private const int WM_SYSKEYUP = 0x0105;

    /// <summary>The answers as plain as JSON allows: "+", "'", "·" and the like as themselves, so that a script's text matches them.</summary>
    private static readonly JsonSerializerOptions Plain = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private readonly AxKitForm _form;

    /// <summary>Kept alive for the life of the hook: the focus events of the window's thread (EVENT_OBJECT_FOCUS).</summary>
    private readonly WinEventProc _onFocusEvent;

    /// <summary>
    /// The window's timeline, oldest first, taken by <c>said</c>: each announcement (<c>say</c>, with whether it
    /// interrupts), each sound (<c>sound</c>, by name), each move of the focus to another control (<c>focus</c>, its
    /// name, role and value) and each change of the focused control's value (<c>value</c>: the caret's line, the
    /// selected item), which is what NVDA reads on its own; each with the milliseconds since the channel opened.
    /// </summary>
    private readonly List<object> _said = [];

    /// <summary>The ids of the kinds of event raised since the last <c>events</c> (docs/axKit/workflow-graph.md WG-2.1), oldest first.</summary>
    private readonly List<string> _events = [];
    private readonly object _gate = new();
    private readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew();
    private readonly System.Windows.Forms.Timer _focusWatch = new() { Interval = 50 };
    private nint _focused;
    private string? _value;

    private AutomationChannel(AxKitForm form)
    {
        _form = form;
        Announcer.Raised += (text, interrupt) =>
        {
            Record(new { kind = "say", text, interrupt });
            NoteWord(text);
        };
        // AX-7.14: a list's resting row sent again after a burst, for `last` alone (never on the timeline, which the
        // expectations read).
        RestingRow.Rested += (_, row) => NoteWord(row);
        Sounds.Played += name => Record(new { kind = "sound", text = name, interrupt = false });
        // The kinds of event raised, apart from the timeline, which the scripts' expectations read: the crawl's `events`.
        EventDoor.Noted += kind =>
        {
            lock (_gate)
            {
                _events.Add(AxKit.Core.Events.EventPresenter.Id(kind));
            }
        };
        Application.AddMessageFilter(this);
        _focusWatch.Tick += (_, _) => WatchFocus();
        _focusWatch.Start();
        // Every focus change as it happens, not only what a poll catches: a trip into a field and back is two moves.
        _onFocusEvent = (_, _, _, _, _, _, _) => WatchFocus();
        SetWinEventHook(EventObjectFocus, EventObjectFocus, 0, _onFocusEvent, (uint)Environment.ProcessId, 0, 0);
    }

    private void Record(object item)
    {
        lock (_gate)
        {
            _said.Add(new { t = _clock.ElapsedMilliseconds, item });
        }
    }

    /// <summary>The window's last word (an announcement, or a list's resting row sent again) and when, for <c>last</c> (AX-7.14).</summary>
    private string _lastWord = string.Empty;

    private long _lastWordAt = -1;

    /// <summary>When the last key was posted, for <c>last</c>.</summary>
    private long _lastKeyAt = -1;

    private void NoteWord(string word)
    {
        lock (_gate)
        {
            _lastWord = word;
            _lastWordAt = _clock.ElapsedMilliseconds;
        }
    }

    /// <summary>
    /// <c>last</c> (AX-7.14, a script's <c>expect last</c>): the window's last word and when, when its last key was
    /// posted, and the row its list rests on (the focused list's, or the first list shown, a hotkey window's matches).
    /// </summary>
    private object Last()
    {
        var list = Control.FromChildHandle(GetFocus()) as ListBox ?? WindowReading.FirstVisibleList(_form);
        var selected = list is { SelectedIndex: >= 0 } && list.SelectedIndex < list.Items.Count ? list.Items[list.SelectedIndex]?.ToString() : null;
        lock (_gate)
        {
            return new { word = _lastWord, at = _lastWordAt, keyAt = _lastKeyAt, selected };
        }
    }

    /// <summary>The focus and its value, compared every 50 ms on the window's thread: a move or a change goes on the timeline.</summary>
    private void WatchFocus()
    {
        var handle = GetFocus();
        var control = Control.FromChildHandle(handle);
        var value = control is null ? null : WindowReading.ValueOf(control);
        if (handle != _focused)
        {
            _focused = handle;
            _value = value;
            // With the place it moved to and what is over it (docs/axKit/workflow-graph.md WG-1.2).
            Record(new { kind = "focus", text = $"{control?.AccessibleName} ({control?.AccessibilityObject.Role}): {value}", interrupt = false, at = $"{_form.PlaceNow()}|{_form.OverId()}" });
        }
        else if (value != _value)
        {
            _value = value;
            Record(new { kind = "value", text = value ?? string.Empty, interrupt = false });
        }
    }

    public static bool Requested => AutomationEnvironment.Requested;

    /// <summary>Starts the channel for the window when the run asks for it; once per process.</summary>
    public static void StartIfRequested(AxKitForm form)
    {
        if (!Requested || _started)
        {
            return;
        }

        _started = true;
        var channel = new AutomationChannel(form);
        var thread = new Thread(channel.Serve) { IsBackground = true, Name = "AxKit automation" };
        thread.Start();
        Log.Info($"Automation channel open: axkit-auto-{Environment.ProcessId}");
    }

    private static bool _started;

    /// <summary>How long a client may take to send its first line, the run's secret, once it has connected: as long as axKit Tools' pipe gives a request.</summary>
    private const int FirstLineLimitMs = 2000;

    /// <summary>
    /// The pipe's thread. One instance of the pipe serves every client in turn for the window's life, as axKit Tools'
    /// pipe does, so that the name is never free between two clients for another program to
    /// take: a client that leaves, or is let go, is disconnected and the instance waits for the next one; only a fault
    /// of the pipe itself gives the instance up, and it is made again after a pause. A client that has not sent its
    /// first line within <see cref="FirstLineLimitMs"/> is let go (<see cref="Converse"/>), so that one that connects
    /// and sends nothing cannot hold the window's one instance. The pipe stays synchronous, as every exchange of a
    /// script's steps goes through it: its reads and writes wait on this thread and never on the thread pool.
    /// </summary>
    private void Serve()
    {
        NamedPipeServerStream? pipe = null;
        var failures = 0;
        try
        {
            while (!_form.IsDisposed)
            {
                try
                {
                    // Outside call, pipe, Test automation: the window's pipe of an automated test run only
                    // (AXKIT_AUTOMATION, set by tools/AxAutomate), which only this account may open, so that the test tool
                    // can drive the window; never opened in normal use (docs/axKit/automation.md).
                    pipe ??= NamedPipeServerStreamAcl.Create($"axkit-auto-{Environment.ProcessId}", PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.None, 0, 0, UserPipe.Security());
                    pipe.WaitForConnection();
                    failures = 0;
                    try
                    {
                        Converse(pipe);
                    }
                    catch (IOException)
                    {
                        // The client left in the middle of an exchange: the instance is kept and disconnected like any
                        // other, so that the name stays held.
                    }

                    pipe.Disconnect();
                }
                catch (UnauthorizedAccessException ex)
                {
                    // The pipe's name taken by another program first: the channel ends, the window goes on (security rule SR-35).
                    Log.Error("Automation channel closed: its pipe is held by another program", ex);
                    return;
                }
                catch (Exception ex) when (ex is IOException or ObjectDisposedException or InvalidOperationException)
                {
                    // A fault of the pipe itself: this instance is given up and made again after a pause.
                    pipe?.Dispose();
                    pipe = null;
                    if (_form.IsDisposed)
                    {
                        return;
                    }

                    if (++failures > 20)
                    {
                        // One line when the channel gives up, a name another program holds (pipe busy) among the causes.
                        Log.Error($"Automation channel closed after {failures} failures in a row ({ex.GetType().Name})");
                        return;
                    }

                    Thread.Sleep(Math.Min(2000, 50 * failures));
                }
            }
        }
        finally
        {
            pipe?.Dispose();
        }
    }

    /// <summary>
    /// One client, connected: its first line within <see cref="FirstLineLimitMs"/> (<see cref="FirstLineCame"/>), which
    /// must be the run's secret, or the client is let go; then the window's app as the first answer, and one answer
    /// for each command line until the client closes its end. The runner, once it has proved the secret, holds the
    /// pipe for as long as its script drives the window, with no limit between two commands.
    /// </summary>
    private void Converse(NamedPipeServerStream pipe)
    {
        using var reader = new StreamReader(pipe, new UTF8Encoding(false), true, 1024, leaveOpen: true);
        using var writer = new StreamWriter(pipe, new UTF8Encoding(false), 1024, leaveOpen: true) { AutoFlush = true };
        // Security rule SR-31: A request on an axKit pipe is at most 64 KB.
        if (!FirstLineCame(pipe))
        {
            Log.Info("Automation channel: a client that sent no first line in time, or left, was let go");
            return;
        }

        // Security rule SR-35: The automation channel of a test run answers only a client that proves the run's secret first.
        // The runner proves the run's secret on its first line; any other client is let go.
        if (!Proves(UserPipe.ReadLine(reader)))
        {
            Log.Info("Automation channel: a client without the run's secret was refused");
            return;
        }

        // With the window's app, which a run in axAutomate's window holds to its rule of the sensitive apps
        // before any step reaches the window (docs/axAutomate/SPEC.md AU-6b.10).
        try
        {
            writer.WriteLine(JsonSerializer.Serialize(new { ok = true, app = _form.AppName }, Plain));
            while (UserPipe.ReadLine(reader) is { } line)
            {
                string answer;
                try
                {
                    answer = (string)_form.Invoke(() => Execute(line));
                }
                catch (Exception ex)
                {
                    // Whatever went wrong is the script's answer, never the end of the window.
                    answer = JsonSerializer.Serialize(new { error = ex.GetType().Name + ": " + ex.Message });
                }

                writer.WriteLine(answer);
            }
        }
        finally
        {
            // The client has gone, at the loop's end or by a write that met a closed pipe (a runner stopped, or killed,
            // during a held key): no key it held stays down in the window.
            try
            {
                _form.Invoke(new Action(LetGoHeld));
            }
            catch (Exception ex) when (ex is InvalidOperationException or ObjectDisposedException)
            {
                // The window is closing: nothing of it holds a key any more.
            }
        }
    }

    /// <summary>
    /// Whether the client's first line has come whole within <see cref="FirstLineLimitMs"/>: the pipe is looked at
    /// without taking anything from it (PeekNamedPipe) until the end of a line is in it, so that the line is then read
    /// at once, and this thread never waits in a read for a client that sends nothing or half a line, a wait nothing
    /// could end on a synchronous pipe. False when no line's end came in time, when none is in the first
    /// <see cref="UserPipe.MaxRequest"/> bytes (no request is longer), and when the pipe cannot be looked at (the
    /// client has gone).
    /// </summary>
    private static bool FirstLineCame(NamedPipeServerStream pipe)
    {
        var waiting = new byte[UserPipe.MaxRequest];
        var clock = System.Diagnostics.Stopwatch.StartNew();
        while (PeekNamedPipe(pipe.SafePipeHandle, waiting, waiting.Length, out var count, 0, 0))
        {
            if (Array.IndexOf(waiting, (byte)'\n', 0, count) >= 0)
            {
                return true;
            }

            if (count == waiting.Length || clock.ElapsedMilliseconds >= FirstLineLimitMs)
            {
                return false;
            }

            Thread.Sleep(20);
        }

        return false;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool PeekNamedPipe(Microsoft.Win32.SafeHandles.SafePipeHandle pipe, byte[] buffer, int size, out int read, nint available, nint leftThisMessage);

    /// <summary>Whether the first line is the run's secret, compared in constant time.</summary>
    private static bool Proves(string? line) =>
        line is not null && AutomationEnvironment.Secret is { } secret
        && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(line), Encoding.UTF8.GetBytes(secret));

    private string Execute(string line)
    {
        var space = line.IndexOf(' ');
        var verb = space < 0 ? line : line[..space];
        var argument = space < 0 ? string.Empty : line[(space + 1)..];
        if (verb == "commands" && argument.Trim() == "data")
        {
            // The listing's text is the JSON object already (docs/axKit/user-workflows.md section 5.2): through the
            // serializer below, where every other answer goes, it would arrive as a JSON string, which
            // CommandListing.Read takes for no listing.
            return CommandListing.Write(_form.CommandRows());
        }

        object result = verb switch
        {
            "keys" => Keys(argument),
            "type" => Type(argument),
            "focus" => Focus(),
            "text" => Text(),
            "list" => List(),
            "commands" => Commands(),
            "problems" => new { problems = _form.CommandProblems() },
            "said" => Said(),
            "state" => _form.AutomationState(),
            "menu" => Menu(argument),
            "choose" => Choose(argument),
            "close" => Close(),
            "activate" => Activate(),
            // A script's away step (docs/axKit/automation.md section 2, SPEC AX-7.15): the window left, then `activate`.
            "leave" => Leave(),
            // The workflow graph's crawl (docs/axKit/workflow-graph.md WG-1, WG-2): the window's places, the focus put on
            // one, and the kinds of event raised since the last ask.
            "places" => _form.PlacesListing(),
            "goto" => _form.GoToPlace(argument.Trim()) is { } refused ? (object)new { error = refused } : new { ok = true },
            "events" => Events(),
            // A key pressed without waiting for what it opens: a Windows dialog holds the thread in its own loop, which
            // still answers the channel, so the crawl reads "dialog" and closes it; `keys` would wait for it to close.
            "press" => Keys(argument, pump: false),
            "dismiss" => Dismiss(),
            "last" => Last(),
            // A key held down (a script's held step, docs/axKit/automation.md section 2): its key-down, the repeat's mark
            // on every one after the first, and its key-up.
            "down" => Down(argument.Trim()),
            "up" => Up(argument.Trim()),
            // With NVDA, the count of key-downs the window's own loop has taken, never which keys: a key step's lost
            // key names itself (section 3, "A key that did not arrive").
            "keydowns" => new { taken = MessageCount.KeyDowns },
            _ => new { error = $"unknown command {verb}" },
        };
        return JsonSerializer.Serialize(result, Plain);
    }

    /// <summary>Key presses, separated by spaces: "ctrl+shift+p", "escape", "down down enter"; each handled before the answer unless <paramref name="pump"/> is false (the crawl's <c>press</c>).</summary>
    private object Keys(string text, bool pump = true)
    {
        foreach (var press in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var (key, modifiers) = ParseKey(press);
            var target = GetFocus();
            if (target == 0)
            {
                target = _form.Handle;
            }

            var alt = modifiers.HasFlag(System.Windows.Forms.Keys.Alt);
            var marked = (nint)(1 | (Marker << 16) | (alt ? 1 << 29 : 0));
            _modifiers.Enqueue(modifiers);
            lock (_gate)
            {
                _lastKeyAt = _clock.ElapsedMilliseconds;
            }

            PostKey(target, alt ? WM_SYSKEYDOWN : WM_KEYDOWN, (nint)key, marked);
            PostKey(target, alt ? WM_SYSKEYUP : WM_KEYUP, (nint)key, marked | unchecked((nint)0xC0000000));
            if (pump)
            {
                Application.DoEvents();
            }
        }

        return new { ok = true };
    }

    /// <summary>The scan code of a held key's messages (<see cref="Down"/>): the message filter sets the key down in the thread's keyboard state as its key-down is handled, and up as its key-up is.</summary>
    private const int HeldMarker = 0x7E;

    /// <summary>The keys held down through <see cref="Down"/> and not yet let go (<see cref="Up"/>).</summary>
    private readonly HashSet<Keys> _held = [];

    /// <summary>
    /// The second parameter of a held key's message: a repeat count of 1, <see cref="HeldMarker"/> as its scan code, and
    /// bit 30 (the key was down before, what <see cref="AnswerKeys.IsRepeat"/> reads) on a <paramref name="repeat"/> and
    /// on the key-up, which also carries bit 31 (the key goes up), as a keyboard's messages do.
    /// </summary>
    internal static nint HeldKeyParameter(bool repeat, bool up) =>
        (nint)(1L | ((long)HeldMarker << 16) | (repeat || up ? WasDown : 0) | (up ? GoesUp : 0));

    /// <summary>Bit 30 of a key message's second parameter, written here and read only by <see cref="AnswerKeys.IsRepeat"/> (<c>HeldEnterTests</c>).</summary>
    private const long WasDown = 0x4000_0000;

    /// <summary>Bit 31 of a key message's second parameter: the key goes up.</summary>
    private const long GoesUp = 0x8000_0000;

    /// <summary>
    /// <c>down &lt;key&gt;</c>: one key-down of a key with no modifier posted to the focused control, as a keyboard sends a
    /// held key's press and then each of its repeats: the first while the key is up, every later one, until
    /// <see cref="Up"/>, with the repeat's mark. Not handled before the answer, as <c>press</c>: the runner paces them.
    /// </summary>
    private object Down(string name)
    {
        var (key, modifiers) = ParseKey(name);
        if (modifiers != System.Windows.Forms.Keys.None)
        {
            return new { error = "a key held down takes no modifier" };
        }

        var repeat = !_held.Add(key);
        lock (_gate)
        {
            _lastKeyAt = _clock.ElapsedMilliseconds;
        }

        PostKey(Focused(), WM_KEYDOWN, (nint)key, HeldKeyParameter(repeat, up: false));
        return new { ok = true, repeat };
    }

    /// <summary><c>up &lt;key&gt;</c>: the key-up of a key <see cref="Down"/> holds, posted to the focused control; nothing for a key not held.</summary>
    private object Up(string name)
    {
        var (key, _) = ParseKey(name);
        if (_held.Remove(key))
        {
            PostKey(Focused(), WM_KEYUP, (nint)key, HeldKeyParameter(repeat: true, up: true));
        }

        return new { ok = true };
    }

    /// <summary>Every key <see cref="Down"/> holds let go, its key-up posted as <see cref="Up"/> posts it: when the client leaves the channel.</summary>
    private void LetGoHeld()
    {
        foreach (var key in _held.ToList())
        {
            _held.Remove(key);
            PostKey(Focused(), WM_KEYUP, (nint)key, HeldKeyParameter(repeat: true, up: true));
        }
    }

    /// <summary>
    /// The key messages this channel posted and the window's loop has not yet taken (<see cref="PostKey"/>): the message
    /// filter rewrites the thread's keyboard state only for one of these (<see cref="TakePosted"/>), never for a key of
    /// the keyboard whose scan code happens to be a marker's. At most <see cref="MaxPosted"/>: one a loop of Windows'
    /// own took without the filter is dropped in time.
    /// </summary>
    private readonly List<(nint Window, int Message, nint Key, nint Parameter)> _posted = [];

    private const int MaxPosted = 256;

    /// <summary>A key message posted to the window's own thread, noted so that the filter knows it as the channel's.</summary>
    private void PostKey(nint window, int message, nint key, nint parameter)
    {
        if (_posted.Count >= MaxPosted)
        {
            _posted.RemoveAt(0);
        }

        _posted.Add((window, message, key, parameter));
        if (!PostMessage(window, message, key, parameter))
        {
            _posted.RemoveAt(_posted.Count - 1);
        }
    }

    /// <summary>Whether the message the filter sees is one the channel posted (<see cref="PostKey"/>), taken off the list if so.</summary>
    private bool TakePosted(Message m)
    {
        var index = _posted.IndexOf((m.HWnd, m.Msg, m.WParam, m.LParam));
        if (index < 0)
        {
            return false;
        }

        _posted.RemoveAt(index);
        return true;
    }

    /// <summary>The control with the thread's focus, or the window itself when none has it: where a key goes.</summary>
    private nint Focused() => GetFocus() is var focus and not 0 ? focus : _form.Handle;

    /// <summary>
    /// The Windows dialog the window shows closed, as its Cancel closes it (the crawl's <c>dismiss</c>, after a key
    /// opened one): the window that holds the thread's focus, when it is none of the app's own forms, is sent WM_CLOSE.
    /// The thread's own focus, so that no other program's window is ever reached (<c>WindowReachTests</c>).
    /// </summary>
    private object Dismiss()
    {
        var dialog = GetAncestor(GetFocus(), GA_ROOT);
        if (dialog == 0 || Control.FromHandle(dialog) is not null)
        {
            return new { error = "no Windows dialog has the focus" };
        }

        PostMessage(dialog, WM_CLOSE, 0, 0);
        return new { ok = true };
    }

    private const int WM_CLOSE = 0x0010;

    private const uint GA_ROOT = 2;

    [DllImport("user32.dll")]
    private static extern nint GetAncestor(nint window, uint flags);

    [DllImport("user32.dll")]
    private static extern bool PostMessageW(nint window, int message, nint wParam, nint lParam);

    /// <summary>
    /// The modifiers of a posted key, set in the thread's keyboard state just as its key down is handled, and cleared
    /// as its key up is: set when it was posted, a state the system's own keyboard reset in between (an activation)
    /// lost them, once in several hundred chords.
    /// </summary>
    public bool PreFilterMessage(ref Message m)
    {
        // Only a key message this channel posted itself (TakePosted): with NVDA a real key whose scan code is a marker's
        // can reach the window, and must never have the thread's keyboard state written over.
        if (m.Msg is not (WM_KEYDOWN or WM_SYSKEYDOWN or WM_KEYUP or WM_SYSKEYUP) || !TakePosted(m))
        {
            return false;
        }

        if (((m.LParam.ToInt64() >> 16) & 0xFF) == Marker)
        {
            SetModifiers(m.Msg is WM_KEYDOWN or WM_SYSKEYDOWN && _modifiers.TryDequeue(out var modifiers) ? modifiers : System.Windows.Forms.Keys.None, _held);
        }
        else if (((m.LParam.ToInt64() >> 16) & 0xFF) == HeldMarker)
        {
            // A held key is down in the thread's own reading of the keyboard from its first key-down to its key-up, as
            // a real key is: a notice the user opens while it is down waits for it to be let go (OverlayPanel). Its
            // key-down was added to the held keys before it was posted, and its key-up taken away. Windows keeps Enter
            // and Escape so set, and reads F1, Space, letters and arrows up again at once (2026-12-21).
            SetModifiers(System.Windows.Forms.Keys.None, _held);
        }

        return false;
    }

    /// <summary>
    /// Characters into the focused control, as typed: each as its UTF-16 unit, posted with the wide form of the call,
    /// so that a script's <c>→</c> arrives as the arrow it names. Through the bundle's <c>PostMessage</c>, which
    /// is the narrow form, a character past 255 would lose its high byte and arrive as another (the check of AD-3.3a
    /// needs a character a code page cannot hold).
    /// </summary>
    private object Type(string text)
    {
        var target = GetFocus();
        foreach (var c in text)
        {
            PostMessageW(target, WM_CHAR, c, 1);
        }

        Application.DoEvents();
        return new { ok = true };
    }

    private object Focus()
    {
        var control = Control.FromChildHandle(GetFocus());
        if (control is null)
        {
            return new { name = (string?)null };
        }

        return new { name = control.AccessibleName, role = control.AccessibilityObject.Role.ToString(), value = WindowReading.ValueOf(control) };
    }

    /// <summary>The focused list's items, or the list named, with the selected index: a question's answers, axFile's entries, axProcess's views.</summary>
    private object List()
    {
        // The focused list, or else the window's first visible list (a window shown without activation has no focus).
        if ((Control.FromChildHandle(GetFocus()) as ListBox ?? WindowReading.FirstVisibleList(_form)) is not ListBox list)
        {
            return new { error = "no list" };
        }

        return new { name = list.AccessibleName, items = list.Items.Cast<object>().Take(200).Select(item => item.ToString()).ToArray(), selected = list.SelectedIndex, count = list.Items.Count };
    }

    /// <summary>Every command of the window's menus as the command palette lists it, with its menu and key.</summary>
    private object Commands() => _form.MenuLines(CommandOrigin.Choose).Select(entry => entry.Text).ToArray();

    /// <summary>The focused text control's lines, the last 60, for a script that checks what a transcript or an editor holds.</summary>
    private static object Text()
    {
        if (Control.FromChildHandle(GetFocus()) is not TextBoxBase box)
        {
            return new { error = "the focus is not in a text control" };
        }

        // Security rule SR-81: A hidden field's text (a password) is never read out to a program.
        // Not by this command nor by any other; NVDA says "protected".
        if (WindowReading.IsSecret(box))
        {
            return new { lines = new[] { "protected" }, caretLine = 0, count = 1 };
        }

        var lines = box.Lines;
        return new { lines = lines.Skip(Math.Max(0, lines.Length - 60)).ToArray(), caretLine = WindowReading.LogicalLine(box), count = lines.Length };
    }

    private object Said()
    {
        lock (_gate)
        {
            var said = _said.ToArray();
            _said.Clear();
            return said;
        }
    }

    private object Events()
    {
        lock (_gate)
        {
            var events = _events.ToArray();
            _events.Clear();
            return new { events };
        }
    }

    private object Menu(string name)
    {
        // A checked setting says its new state, as the palette makes it say (AX-10.2): the window's one click
        // (AxKitForm.ClickFor), for the channel's origin.
        var entry = _form.MenuLines(CommandOrigin.Choose)
            .FirstOrDefault(entry => entry.Text.StartsWith(name, StringComparison.OrdinalIgnoreCase));
        if (entry is null)
        {
            return new { error = $"no command {name}" };
        }

        entry.Run();
        return new { ok = true, command = entry.Text };
    }

    /// <summary>
    /// One menu item run by exactly its label and its menus, <c>choose {"label": "Word wrap", "menu": "Options, Text"}</c>
    /// (docs/axKit/user-workflows.md section 5.2): how a command with no key that acts is run by its name, where
    /// <c>menu</c> takes the first palette line that starts with a text. The window finds and clicks the item
    /// (<see cref="AxKitForm.Choose"/>); its refusal is the answer's error.
    /// </summary>
    private object Choose(string json)
    {
        string? label;
        string? menu;
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            label = Property(root, "label");
            menu = Property(root, "menu");
        }
        catch (JsonException)
        {
            label = null;
            menu = null;
        }

        if (label is null || menu is null)
        {
            return new { error = "choose takes one JSON object with the texts label and menu" };
        }

        return _form.Choose(label, menu) is { } refusal ? new { error = refusal } : new { ok = true };

        static string? Property(JsonElement root, string name) => JsonElements.GetString(root, name);
    }

    /// <summary>The NVDA tier (docs/axKit/automation.md, tier 3): the window to the front, so that NVDA follows it and the keyboard reaches it; only on the user's desktop, at the user's word.</summary>
    private object Activate()
    {
        // A window put away stays put away: only its own program's hand-over brings it up (axChatCloud FR-9.6).
        if (_form.PutAway)
        {
            return new { ok = false };
        }

        // The thread's own activation first: on the test desktop, where no foreground is to be had, it is what fires
        // OnActivated, so that the window says what it kept for its first activation (AX-7.3).
        SetActiveWindow(_form.Handle);
        _form.Activate();
        SetForegroundWindow(_form.Handle);
        // Back from a script's away step: the other window goes only now, inactive, so that its end activates nothing.
        EndOtherWindow();
        return new { ok = GetForegroundWindow() == _form.Handle, menu = MenuBarActive() };
    }

    /// <summary>
    /// Whether the menu bar is in the keyboard's hands: one of its menus selected or open while the mouse is not over
    /// the bar (a pointer resting there selects an item too, and is no menu mode). The NVDA tier's runner asks after
    /// it took the foreground with an Alt key press, whose release reaches this window: a bar left active would take
    /// the script's first keys, so the runner leaves it with Escape (docs/axKit/automation.md, section 3).
    /// </summary>
    private bool MenuBarActive()
    {
        if (_form.MainMenuStrip is not { } bar || bar.ClientRectangle.Contains(bar.PointToClient(Cursor.Position)))
        {
            return false;
        }

        return bar.Items.Cast<ToolStripItem>().Any(item => item.Selected || item.Pressed);
    }

    /// <summary>
    /// The window left, as when another window comes in front of it (a script's <c>away</c> step, docs/axKit/automation.md
    /// section 2; bundle SPEC AX-7.15): another window, the channel's own, one pixel wide, with no text but its title,
    /// is made on this thread and activated, so Windows sends this window its deactivation and takes the focus from its
    /// control, as Alt+Tab away does; the runner's next <c>activate</c> brings this window back as a return to it does,
    /// and only then is the other window destroyed (<see cref="EndOtherWindow"/>), so that its end activates nothing. On
    /// the test desktop no other process's window can take the activation from this one (that desktop has no window in
    /// front, and each window keeps its own focus), so the other window is this thread's own. The answer says whether
    /// it was left: false for a window put away, which stays as it is (axChatCloud FR-9.6), or hidden.
    /// </summary>
    private object Leave()
    {
        if (_form.PutAway || !_form.Visible)
        {
            return new { ok = false };
        }

        _otherWindow ??= new NativeWindow();
        if (_otherWindow.Handle == 0)
        {
            _otherWindow.CreateHandle(new CreateParams
            {
                Caption = "axKit test run, another window",
                Style = unchecked((int)(WS_POPUP | WS_VISIBLE)),
                ExStyle = WS_EX_TOOLWINDOW,
                Width = 1,
                Height = 1,
            });
        }

        SetActiveWindow(_otherWindow.Handle);
        return new { ok = GetActiveWindow() == _otherWindow.Handle };
    }

    /// <summary>The other window of a script's <c>away</c> step, while the window is left (<see cref="Leave"/>).</summary>
    private NativeWindow? _otherWindow;

    /// <summary>The other window of <see cref="Leave"/> destroyed, once this window has the activation back.</summary>
    private void EndOtherWindow()
    {
        if (_otherWindow is { Handle: not 0 })
        {
            _otherWindow.DestroyHandle();
        }
    }

    private const uint WS_POPUP = 0x80000000;
    private const uint WS_VISIBLE = 0x10000000;
    private const int WS_EX_TOOLWINDOW = 0x80;

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern nint SetActiveWindow(nint hWnd);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern nint GetActiveWindow();

    private object Close()
    {
        _form.BeginInvoke(_form.Close);
        return new { ok = true };
    }

    private static (Keys Key, Keys Modifiers) ParseKey(string press)
    {
        var modifiers = System.Windows.Forms.Keys.None;
        var parts = press.Split('+');
        foreach (var part in parts[..^1])
        {
            modifiers |= part.ToLowerInvariant() switch
            {
                "ctrl" => System.Windows.Forms.Keys.Control,
                "shift" => System.Windows.Forms.Keys.Shift,
                "alt" => System.Windows.Forms.Keys.Alt,
                _ => throw new ArgumentException($"unknown modifier {part}"),
            };
        }

        // The key's code from the one chord vocabulary (docs/axKit/user-workflows.md WF-2.2): a virtual key code is
        // the value of the key in WinForms' Keys.
        var name = parts[^1];
        var key = KeyChord.Code(name) is { } code ? (Keys)code : throw new ArgumentException($"unknown key {name}");
        return (key, modifiers);
    }

    /// <summary>
    /// The thread's keyboard state with the run's keys alone down: exactly these modifiers, which is what WinForms reads
    /// as ModifierKeys, and the keys <paramref name="held"/> holds (<see cref="Down"/>), every other key up with its
    /// toggle kept, and Caps Lock off: a letter a script presses is the letter it names whatever the computer's Caps Lock
    /// is (with it on, <c>keys n</c> arrived as a capital, which the edit program's dialog does not take: axTerminal's
    /// script 14 failed so on 2026-12-16). Every other key up, since the thread's state can hold keys the run never
    /// pressed (axTask's script 35 on 2026-12-21: a notice opened by a held Enter waited for three keys, and an Escape
    /// after Enter's release was taken as held). Only this thread's own copy of the state is written, in a test run's
    /// window; the keyboard itself is not touched.
    /// </summary>
    private static void SetModifiers(Keys modifiers, IReadOnlyCollection<Keys> held)
    {
        var state = new byte[256];
        GetKeyboardState(state);
        // From Backspace on, as OverlayPanel reads the keys down: the mouse buttons are left as they are.
        for (var key = (int)System.Windows.Forms.Keys.Back; key < state.Length; key++)
        {
            state[key] &= 0x7F;
        }

        foreach (var key in held)
        {
            state[(int)key & 0xFF] |= 0x80;
        }

        Set(state, 0x11, modifiers.HasFlag(System.Windows.Forms.Keys.Control));
        Set(state, 0x10, modifiers.HasFlag(System.Windows.Forms.Keys.Shift));
        Set(state, 0x12, modifiers.HasFlag(System.Windows.Forms.Keys.Alt));
        // VK_CAPITAL: neither down nor toggled on.
        state[0x14] = 0;
        SetKeyboardState(state);

        static void Set(byte[] state, int key, bool down) => state[key] = (byte)(down ? 0x80 : 0);
    }

    private const uint EventObjectFocus = 0x8005;

    private delegate void WinEventProc(nint hook, uint eventType, nint hwnd, int idObject, int idChild, uint thread, uint time);

    [DllImport("user32.dll")]
    private static extern nint SetWinEventHook(uint eventMin, uint eventMax, nint module, WinEventProc callback, uint processId, uint threadId, uint flags);



    [DllImport("user32.dll")]
    private static extern bool SetKeyboardState(byte[] state);
}
