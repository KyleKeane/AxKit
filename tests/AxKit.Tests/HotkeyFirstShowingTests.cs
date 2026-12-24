using System.Runtime.InteropServices;
using AxKit.Core;
using AxKit.Forms;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// The first showing of a hotkey window after a hidden start (docs/axStart/SPEC.md AS-1.1, AS-4.1; the maintainer's
/// reports of 2026-12-15 and 2026-12-19: after a start with --hidden, the first press of the hotkey showed the window
/// and NVDA said nothing; the log had a "Shown" with no "Activated" after it, and every later one had). A window of the
/// test's own on <see cref="HotkeyForm"/>, started as <c>--hidden</c> starts it (<c>Application.Run</c>, whose first
/// showing makes the handle alone) while another window of the thread is in front, is shown as the hotkey shows it
/// (<c>WM_HOTKEY</c> posted to its handle), hidden as Escape hides it, and shown again: each showing must be an
/// activation of its own, with the focus in the field. Before the mend the first was not: WinForms puts a top-most
/// window on top as it makes the handle, which activated the hidden window, and a window that is active already gets
/// no activation as it shows. The test runs on the tests' own desktop (test.ps1), so no window of it reaches the user's.
/// </summary>
[Collection(nameof(ForegroundTaken))]
public sealed class HotkeyFirstShowingTests
{
    private const int WM_HOTKEY = 0x0312;
    private const int WM_ACTIVATE = 0x0006;

    /// <summary>
    /// What one showing came to, read at the thread's first idle moment after the hotkey, once the hotkey and every
    /// message it posted have been handled (never a fixed time after it: GitHub's build of 2026-12-23 read it 700 ms
    /// later, by when a window of another test class running beside this one had taken the front on the runner's desktop,
    /// and the trace had a "WM_ACTIVATE inactive while shown" before the reading): whether Windows activated the window for it, whether WinForms
    /// raised Activated, whether the window is active with the focus in its field, and whether the window was always on
    /// top at the moment the focus came into the field. The last is one of the two things NVDA asks: it takes a focus
    /// event only while the control's window belongs to the window in front or its top window is always on top (NVDA's
    /// <c>eventHandler.shouldAcceptEvent</c>). The other, the window in front as the focus came, is what the order of
    /// <c>ShowWindowInFront</c> gives (shown without an activation, then the front taken); it cannot be asked here,
    /// where no window is ever in front, and is heard by tests/nvda-scripts/axStart-first-showing.txt.
    /// </summary>
    private sealed record Showing(bool ActivatedByWindows, bool ActivatedEvent, bool ActiveWindow, bool FocusInField, bool OnTopAsTheFocusCame);

    [Fact]
    public void Every_showing_after_a_hidden_start_activates_the_window_with_the_focus_in_its_field()
    {
        using var folder = new TempFolder("hotkey-first-showing");
        var showings = new List<Showing>();
        var trace = new List<string>();
        var hiddenAndNotActiveAtStart = false;
        string? failure = null;
        // The window's sounds (the field's entry) are not played from a test process.
        var muted = EventDoor.Muted;
        EventDoor.Muted = true;
        try
        {
            var thread = new Thread(() =>
            {
                try
                {
                    // The program in front as the app starts hidden, which the front goes back to as the window hides.
                    using var behind = new Form { ShowInTaskbar = false, Text = "The program in front", StartPosition = FormStartPosition.Manual, Bounds = new Rectangle(0, 0, 300, 200) };
                    behind.Show();
                    using var window = new ProbeWindow(Path.Combine(folder.Path, "axStart.json"), trace);
                    // Each showing read once the hotkey's messages have all been handled: the thread's first idle after it.
                    EventHandler settled = (_, _) => window.TakeShowingOnceHandled(showings);
                    Application.Idle += settled;
                    // One step a tick, each after the messages of the one before have been handled.
                    var steps = new Queue<Action>(
                    [
                        () => hiddenAndNotActiveAtStart = !IsWindowVisible(window.Handle) && GetActiveWindow() != window.Handle,
                        window.PressHotkey,
                        window.HideAsEscapeHides,
                        // The front back with the program that had it, as the hide gives it back on the user's desktop
                        // (GiveForegroundBack); the tests' own desktop has no foreground to give.
                        behind.Activate,
                        window.PressHotkey,
                        window.HideAsEscapeHides,
                    ]);
                    using var timer = new System.Windows.Forms.Timer { Interval = 700 };
                    timer.Tick += (_, _) =>
                    {
                        if (steps.Count == 0)
                        {
                            timer.Stop();
                            Application.ExitThread();
                            return;
                        }

                        try
                        {
                            steps.Dequeue()();
                        }
                        catch (Exception ex)
                        {
                            failure ??= ex.ToString();
                        }
                    };
                    timer.Start();
                    Application.Run(window);
                    Application.Idle -= settled;
                }
                catch (Exception ex)
                {
                    failure ??= ex.ToString();
                }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            Assert.True(thread.Join(TimeSpan.FromSeconds(60)), "the window's thread ended");
        }
        finally
        {
            EventDoor.Muted = muted;
        }

        Assert.True(failure is null, failure);
        var what = string.Join(" | ", showings) + " || " + string.Join(", ", trace);
        Assert.True(hiddenAndNotActiveAtStart, "after a start with --hidden the window is hidden and not its thread's active window: " + what);
        Assert.Equal(2, showings.Count);
        var expected = new Showing(ActivatedByWindows: true, ActivatedEvent: true, ActiveWindow: true, FocusInField: true, OnTopAsTheFocusCame: true);
        Assert.True(showings[0] == expected, "the first showing after the hidden start: " + what);
        Assert.True(showings[1] == expected, "the second showing: " + what);
    }

    /// <summary>A hotkey window of the test's own: a field and its matches, nothing else; its hotkey one nobody uses.</summary>
    private sealed class ProbeWindow : HotkeyForm
    {
        private readonly List<string> _trace;
        private int _activations;
        private int _activatedEvents;
        private int _activationsBefore;
        private int _eventsBefore;
        private bool? _onTopAsTheFocusCame;
        private bool _showingAwaited;
        private bool _hotkeyHandled;

        public ProbeWindow(string settingsPath, List<string> trace)
            // An app of Dispatch.Apps by name, as the window base asks (axStart: not sensitive, no door to open). Its Start
            // with Windows is on, which in a process that is not the installed program writes nothing (SignInStart.Apply).
            : base("axStart", new ProbeSettings(), settingsPath, null, hidden: true)
        {
            _trace = trace;
            SearchField.AccessibleName = "Search the probe";
            // The first time the focus comes into the field in a showing: was the window always on top then?
            // (Whether the window was the one in front then cannot be asked here: the tests' own desktop has no window
            // in front at any moment. The script with NVDA hears that.)
            SearchField.GotFocus += (_, _) => _onTopAsTheFocusCame ??= (GetWindowLongPtr(Handle, GWL_EXSTYLE) & WS_EX_TOPMOST) != 0;
            Matches.AccessibleName = "Matches, 0";
            Controls.AddRange([Overlay, Matches, SearchField]);
        }

        /// <summary>The hotkey as Windows delivers it: WM_HOTKEY with the window's own hotkey id, posted to its handle.</summary>
        public void PressHotkey()
        {
            _activationsBefore = _activations;
            _eventsBefore = _activatedEvents;
            _onTopAsTheFocusCame = null;
            _showingAwaited = true;
            _hotkeyHandled = false;
            _trace.Add("the hotkey");
            PostMessage(Handle, WM_HOTKEY, 1, 0);
        }

        /// <summary>
        /// At the thread's idle moments: the showing the hotkey brought added to <paramref name="showings"/> at the first
        /// one after the hotkey was handled, when every message the showing sent or posted has been handled too.
        /// </summary>
        public void TakeShowingOnceHandled(List<Showing> showings)
        {
            if (_showingAwaited && _hotkeyHandled)
            {
                _showingAwaited = false;
                showings.Add(Showing());
                _trace.Add("read");
            }
        }

        /// <summary>Escape's Hide.</summary>
        public void HideAsEscapeHides()
        {
            _trace.Add("hidden");
            HideWindow();
        }

        public Showing Showing() => new(
            ActivatedByWindows: _activations > _activationsBefore,
            ActivatedEvent: _activatedEvents > _eventsBefore,
            ActiveWindow: GetActiveWindow() == Handle,
            FocusInField: SearchField.Focused && ContainsFocus,
            OnTopAsTheFocusCame: _onTopAsTheFocusCame == true);

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_ACTIVATE)
            {
                var active = (m.WParam & 0xFFFF) != 0;
                var visible = IsWindowVisible(Handle);
                _trace.Add($"WM_ACTIVATE {(active ? "active" : "inactive")} while {(visible ? "shown" : "hidden")}");
                if (active && visible)
                {
                    _activations++;
                }
            }

            base.WndProc(ref m);
            if (m.Msg == WM_HOTKEY)
            {
                _hotkeyHandled = true;
            }
        }

        protected override void OnActivated(EventArgs e)
        {
            _trace.Add("Activated");
            _activatedEvents++;
            base.OnActivated(e);
        }

        /// <summary>
        /// Not the window base's first showing: it opens the window's pipe of axKit Tools and may check for updates over
        /// the network, neither of which a test process may do. The showing and the activation under test are WinForms'
        /// and <see cref="HotkeyForm"/>'s.
        /// </summary>
        protected override void OnShown(EventArgs e)
        {
        }

        protected override string? PathInHand => null;

        protected override bool SavesWindowPlace => false;

        protected override void PrepareShowing(Rectangle area, bool keepText)
        {
            if (!keepText)
            {
                SearchField.Clear();
            }

            Bounds = new Rectangle(area.Left + 20, area.Top + 20, 500, 300);
        }

        protected override void AfterShowing()
        {
            if (!NoticeOpen)
            {
                SearchField.Select();
            }
        }

        protected override int MatchCount => 0;

        protected override string SpokenMatch(int index) => string.Empty;

        protected override string NothingSaid => "Nothing matches";

        protected override void Refill() => ShowMatches([], NothingSaid, "Matches, 0", 0);

        protected override string Shortcuts => string.Empty;

        protected override void HideForNotice() => SearchField.Visible = false;

        protected override void ShowAfterNotice() => SearchField.Visible = true;

        protected override Control FocusTarget => SearchField;

        protected override void ApplyFont(Font font) => SearchField.Font = font;
    }

    /// <summary>The probe's settings: a hotkey no script and no app of the bundle uses; nothing is written.</summary>
    private sealed class ProbeSettings : HotkeySettings
    {
        protected override Hotkey DefaultHotkey => Hotkey.Parse("Ctrl+Alt+Shift+F6")!;

        public override bool Change(string path, Action<WindowSettings> change) => false;
    }

    [DllImport("user32.dll")]
    private static extern bool PostMessage(nint hWnd, int msg, nint wParam, nint lParam);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(nint hWnd);

    [DllImport("user32.dll")]
    private static extern nint GetActiveWindow();

    private const int GWL_EXSTYLE = -20;
    private const long WS_EX_TOPMOST = 0x8;

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern nint GetWindowLongPtr(nint hWnd, int index);
}
