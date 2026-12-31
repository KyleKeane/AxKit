using System.Runtime.InteropServices;
using AxKit.Core;
using static AxKit.Forms.User32;

namespace AxKit.Forms;

/// <summary>
/// The window of a background app that a global hotkey brings up (docs/axOpen/SPEC.md AS-1, AS-3.4, AS-4): the
/// process runs with the window hidden, the hotkey, registered by the start before the window is made
/// (<see cref="RegisterAtStart"/>), shows it in front, and the window hides again on Escape, Alt+F4 and the focus going
/// to another program. Only Quit ends the process. What is here: the keys registered at the start and the presses that
/// waited for the window, the first showing that only makes the handle, the hotkey and its notice, the showing and
/// hiding with the one rule of the foreground, the hide when another program comes to the front, and the search for the
/// running window.
/// The hotkey, Start with Windows and Say the first match are the app's <see cref="HotkeySettings"/>, read here; the
/// app fills in the window's size and its controls on showing (<see cref="PrepareShowing"/>, <see cref="AfterShowing"/>).
/// </summary>
public abstract class HotkeyForm : AxKitForm
{
    private const int WM_HOTKEY = 0x0312;
    private const int WM_ACTIVATE = 0x0006;
    private const int HotkeyId = 1;
    private const int MOD_NOREPEAT = 0x4000;

    /// <summary>How long after a start the foreground is left to the program started before the rule of <see cref="GiveForegroundBack"/> is applied (AS-3.4).</summary>
    private const int StartSettleMs = 3000;

    /// <summary>How long after the window showed the front is looked at (<see cref="TakeTheFrontOnceMore"/>): after Windows has settled the activation, before a person has typed a word.</summary>
    private const int FrontCheckMs = 250;

    private readonly bool _hidden;
    private readonly HotkeySettings _settings;
    private Hotkey? _registered;

    /// <summary>
    /// The window the foreground goes back to whenever this process holds it while the window is hidden (AS-3.4), and
    /// the rule itself (<see cref="ForegroundReturn"/>, shared with axChatCloud's window that hides on closing);
    /// <see cref="ShowWindowInFront"/> sets it, and so does <see cref="HideIfAnotherProgramIsInFront"/> when the
    /// window stays up under another program while its door to axKit Tools is open (CP-D3).
    /// </summary>
    private readonly ForegroundReturn _front = new();

    private Hotkey? _captured;
    private bool _capturing;

    private const string HotkeyNoticeTitle = "Hotkey";

    /// <summary>
    /// The Hotkey notice takes the next key: only while that notice is the one showing. A notice shown over it (an
    /// error) replaces it without its Cancel, and the flag alone would then keep the hotkey from hiding the window until
    /// the next hide: what is asked is the notice on view, never a flag that may be stale.
    /// </summary>
    private bool Capturing => _capturing && NoticeOpen && Overlay.Shown is { Title: HotkeyNoticeTitle };
    private bool _quitting;

    /// <summary>
    /// Options, General's Start with Windows for a background app: the toggle that writes the Run key through
    /// <see cref="SignInStart.Apply"/>, or, in the Store's copy, where the package's startup task decides and Windows
    /// lists it under Settings, Apps, Startup (docs/axKit/SPEC.md AX-13.4), an item that opens that page and says so;
    /// an app without an entry of its own in the package (AX-13.2: the eight are taken) has no startup task there.
    /// One that runs in the background all the same (<see cref="App.InBackground"/>: axTemplate's launcher) is
    /// started with the others by axKit itself (AX-13.4b), and its item is the toggle of its own setting, which
    /// that start asks; any other says how it is started instead.
    /// </summary>
    protected ToolStripMenuItem StartWithWindowsItem()
    {
        if (!PackageIdentity.IsPackaged || Dispatch.ByName(AppName) is { InBackground: true })
        {
            // In the Store's copy Apply writes nothing: the setting alone is what the start with the others reads.
            return Toggle("&Start with Windows", _settings.StartWithWindows, v =>
            {
                ChangeSettings<HotkeySettings>(settings => settings.StartWithWindows = v);
                SignInStart.Apply(AppName, AppVerb, v);
            }, CommandMark.Act); // Writes the user's Run key: act for axKit Tools.
        }

        // A setting's item: never through axKit Tools (the toggle above is withheld by Toggle).
        if (Dispatch.ByName(AppName) is { StoreEntry: false })
        {
            return CommandPalette.NeverForAxKitTools(CommandPalette.Marked(new ToolStripMenuItem("&Start with Windows (not in the Store's copy)", null, (_, _) =>
                Announce($"The Store's copy has no sign-in start for {AppName}: the Store allows eight apps with startup tasks, and they are taken. Start {AppName} from any axKit window, Window menu, New window; it then keeps running until Quit", true)), CommandMark.Read), WithheldReason.Setting);
        }

        return CommandPalette.NeverForAxKitTools(CommandPalette.Marked(new ToolStripMenuItem("&Start with Windows (Windows Settings)...", null, (_, _) =>
        {
            Announce(SignInStart.OpenWindowsStartupSettings()
                ? $"Windows Settings, Startup apps, is open: turn axKit {AppName} on or off there"
                : "Windows Settings could not be opened. Settings, Apps, Startup is where axKit " + AppName + " is turned on or off", true);
        }), CommandMark.Act), WithheldReason.Setting);
    }

    /// <summary>Options, Hotkey... (AS-4.2): the notice that takes the next key.</summary>
    protected ToolStripMenuItem HotkeyItem() => CommandPalette.NeverForAxKitTools(CommandPalette.Marked(new ToolStripMenuItem("&Hotkey...", null, (_, _) => ShowHotkeyNotice()), CommandMark.Open), WithheldReason.Setting); // A setting: never through axKit Tools (mcp.md MC-7).

    /// <summary>
    /// Options, Hotkeys, for an app with more than one system-wide key of the user's (axTemplate's three,
    /// docs/axTemplate/SPEC.md TP-1.3; axOpen's three, docs/axOpen/SPEC.md AS-4.4): a submenu with the app's own hotkey under <paramref name="mainName"/> and
    /// every named key of <see cref="ExtraHotkeys"/> under its name, each opening the Hotkey notice for that key.
    /// Called in the app's constructor, once its settings are kept.
    /// </summary>
    protected ToolStripMenuItem HotkeysMenu(string mainName)
    {
        _mainName = mainName;
        _hotkeysMenu = true;
        var menu = new ToolStripMenuItem("&Hotkeys");
        // A setting each: never through axKit Tools (mcp.md MC-7).
        menu.DropDownItems.Add(CommandPalette.NeverForAxKitTools(CommandPalette.Marked(new ToolStripMenuItem(mainName + "...", null, (_, _) => ShowHotkeyNotice()), CommandMark.Open), WithheldReason.Setting));
        var extras = ExtraHotkeys;
        for (var i = 0; i < extras.Count; i++)
        {
            var which = i;
            if (extras[i].Name is { } name)
            {
                menu.DropDownItems.Add(CommandPalette.NeverForAxKitTools(CommandPalette.Marked(new ToolStripMenuItem(name + "...", null, (_, _) => ShowHotkeyNotice(which)), CommandMark.Open), WithheldReason.Setting));
            }
        }

        return menu;
    }

    /// <summary>The name of the app's own hotkey in Options, Hotkeys, with its mnemonic; null while the app has the one item Hotkey.</summary>
    private string? _mainName;

    /// <summary>Whether the app's hotkeys are under Options, Hotkeys (<see cref="HotkeysMenu"/>), which the notice of a key that is taken names.</summary>
    private bool _hotkeysMenu;

    /// <summary>Where the user changes a hotkey, as the notice of a key that is taken names it.</summary>
    private string HotkeyPlace => _hotkeysMenu ? "Options, Hotkeys" : "Options, Hotkey";

    /// <summary>Options, General's Say the first match while typing (AS-3.2, CP-2.3).</summary>
    protected ToolStripMenuItem SayFirstMatchItem() => Toggle("Say the first &match while typing", _settings.SayFirstMatch, v => ChangeSettings<HotkeySettings>(settings => settings.SayFirstMatch = v));

    /// <summary>The end of the app's own menu: a separator, Hide with the app's key (AS-3.4: hidden at once, whatever the field holds; the next showing starts empty), and Quit, the one close that ends the process (AS-1.4).</summary>
    protected void AddHideAndQuit(ToolStripMenuItem menu, Keys hideKey)
    {
        // A separator only after the menu's own items: a Session may hold nothing else (AX-9.1).
        if (menu.DropDownItems.Count > 0)
        {
            menu.DropDownItems.Add(new ToolStripSeparator());
        }

        Add(menu, new Command("&Hide", hideKey, () =>
        {
            Log.Info("Hidden: Hide");
            HideWindow();
        }) { Mark = CommandMark.Change });
        menu.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem($"&Quit {AppName}", null, (_, _) => Quit()), CommandMark.Act));
    }

    /// <param name="hidden">Started with --hidden, as at sign-in: the window stays hidden until the hotkey.</param>
    protected HotkeyForm(string appName, HotkeySettings settings, string settingsPath, string? settingsError, bool hidden)
        : base(appName, settings, settingsPath, settingsError)
    {
        _hidden = hidden;
        _settings = settings;
        // The title is the app's name alone: the second start finds the hidden window by it (FindRunning), the door's
        // words taken off.
        Title = appName;
        ShowInTaskbar = false;
        // On top of every program as the hotkey shows it: set as the window shows (ShowWindowInFront), never here, where
        // WinForms would apply it as it makes the handle and so activate the hidden window.
        StartPosition = FormStartPosition.Manual;

        // AS-3.5: the focus gone to another program hides the window, as the Start menu does.
        Deactivate += (_, _) => BeginInvoke(() => HideIfAnotherProgramIsInFront());

        // AS-3.1, CP-2.1: the caret is always in the field; the list's keys are the field's (AS-3.3).
        SearchField.Dock = DockStyle.Top;
        SearchField.TabIndex = 0;
        SearchField.TextChanged += (_, _) => OnTyped();

        // The matches: for the eyes and NVDA's object navigation, never the focus (AS-D2): the bundle's list in
        // its mode under a field that keeps the caret (framework FW-4.12).
        Matches.Dock = DockStyle.Fill;
        Matches.Field = SearchField;

        _speak.Tick += (_, _) =>
        {
            _speak.Stop();
            SayFirst();
        };
    }

    // ---- what the app fills in ----

    /// <summary>The hotkey of the app's settings.</summary>
    protected Hotkey CurrentHotkey => _settings.Key;

    /// <summary>A new hotkey into the app's settings, saved.</summary>
    private void KeepHotkey(Hotkey key) => ChangeSettings<HotkeySettings>(settings => settings.HotkeyText = key.ToString());

    /// <summary>Before the window shows: its bounds on <paramref name="area"/>, the working area of the screen of the program that had the focus; the field emptied unless <paramref name="keepText"/>.</summary>
    protected abstract void PrepareShowing(Rectangle area, bool keepText);

    /// <summary>After the window came to the front: the focus into its control, a fresh read.</summary>
    protected abstract void AfterShowing();

    /// <summary>Whether the hotkey is registered now, for the diagnostics.</summary>
    protected bool HotkeyRegistered => _registered is not null;

    /// <summary>The window of the program that was in front when this one last showed, or that last came in front of it while it stayed up: where a paste goes (axClipboard).</summary>
    protected nint ForegroundBefore => _front.Window;

    /// <summary>How many matches the list shows now (none: the list holds one line that says so).</summary>
    protected abstract int MatchCount { get; }

    /// <summary>What a match says when the selection reaches it: "Notepad, 1 of 3".</summary>
    protected abstract string SpokenMatch(int index);

    /// <summary>What is said when nothing matches: the line the list shows in place of the matches.</summary>
    protected abstract string NothingSaid { get; }


    /// <summary>The matches made again from the field's text, through <see cref="ShowMatches"/>.</summary>
    protected abstract void Refill();

    // ---- the search field over the matches (AS-3, CP-2) ----

    /// <summary>The pause in the typing after which the first match is said (AS-3.2).</summary>
    private const int SpeakDelayMs = 300;

    private readonly System.Windows.Forms.Timer _speak = new() { Interval = SpeakDelayMs };

    /// <summary>The one field, which always has the caret (AS-3.1, CP-2.1); the app names it.</summary>
    protected AxKitTextBox SearchField { get; } = new();

    /// <summary>The matches under the field, never focused (AS-D2): the bundle's list with <see cref="AxKitList.Field"/> set; the app names it in <see cref="ShowMatches"/>.</summary>
    protected AxKitList Matches { get; } = new();

    /// <summary>The type's one place (<see cref="HotkeyPlaces"/>, docs/axKit/workflow-graph.md WG-1.1): the field; the matches never take the focus.</summary>
    protected internal override IReadOnlyList<(Place Place, Control Control)> Places => [(HotkeyPlaces.Field, SearchField)];

    /// <summary>The list made from <paramref name="labels"/>, or the one line <paramref name="nothing"/> when there are none, named <paramref name="name"/>, the selection on <paramref name="index"/>.</summary>
    protected void ShowMatches(IReadOnlyList<string> labels, string nothing, string name, int index) =>
        Matches.FillMatches(labels, nothing, name, index);

    // ---- the window base's hooks, written once for every hotkey window over the field and the matches (axHelp, which
    // shows a text in their place, writes its own) ----

    protected override void HideForNotice()
    {
        SearchField.Visible = false;
        Matches.Visible = false;
    }

    protected override void ShowAfterNotice()
    {
        SearchField.Visible = true;
        Matches.Visible = true;
    }

    protected override Control FocusTarget => SearchField;

    protected override void ApplyFont(Font font)
    {
        SearchField.Font = font;
        Matches.Font = font;
    }

    /// <summary>
    /// The keys that move through the matches with the caret kept in the field (AS-3.3, CP-2.4), as commands of the
    /// window's list (app-kit AK-2): the app's next and previous, Page Down, Page Up, and the app's first and last. The
    /// app calls this first in its constructor, so that these keys come before its own.
    /// </summary>
    protected void AddMatchKeys(Keys next, Keys previous, Keys first, Keys last)
    {
        // In the field alone: a list shown over the window, the door's question or an AI's request, keeps its own
        // arrows; otherwise the matches would move under it and the question could not be answered but with its first
        // row.
        AddKey(KeyKind.Moves, new Command("Next match", next, () => SelectMatch(Matches.SelectedIndex + 1)) { When = InField, Mark = CommandMark.Read });
        AddKey(KeyKind.Moves, new Command("Previous match", previous, () => SelectMatch(Matches.SelectedIndex - 1)) { When = InField, Mark = CommandMark.Read });
        AddKey(KeyKind.Moves, new Command("Page down", BundleKeys.PageDown, () => SelectMatch(Math.Min(Matches.SelectedIndex + Matches.PageRows, MatchCount - 1))) { When = InField, Mark = CommandMark.Read });
        AddKey(KeyKind.Moves, new Command("Page up", BundleKeys.PageUp, () => SelectMatch(Math.Max(Matches.SelectedIndex - Matches.PageRows, 0))) { When = InField, Mark = CommandMark.Read });
        AddKey(KeyKind.Moves, new Command("First match", first, () => SelectMatch(0)) { When = InField, Mark = CommandMark.Read });
        AddKey(KeyKind.Moves, new Command("Last match", last, () => SelectMatch(MatchCount - 1)) { When = InField, Mark = CommandMark.Read });
    }

    /// <summary>Whether the search field has the focus: the match keys act there alone.</summary>
    private bool InField() => SearchField.Focused;

    private void OnTyped()
    {
        Refill();
        _speak.Stop();
        if (_settings.SayFirstMatch && SearchField.Text.Trim().Length > 0)
        {
            _speak.Start();
        }
    }

    /// <summary>The first match and the count, or that nothing matches, after the typing paused (AS-3.2).</summary>
    private void SayFirst()
    {
        // Never after the window hid or over a notice the match opened.
        if (!Visible || NoticeOpen || SearchField.Text.Trim().Length == 0)
        {
            return;
        }

        Announce(MatchCount > 0 && Matches.SelectedIndex >= 0 ? SpokenMatch(Matches.SelectedIndex) : NothingSaid, true);
    }

    /// <summary>
    /// The selection moved to <paramref name="target"/> and said; at an end the edge earcon first, and the match it
    /// stays on said all the same, so that the last thing heard is the position and not the typed text (AS-3.3). Said
    /// once the keys of a burst are handled, the match the list rests on, once per burst (AX-7.14).
    /// </summary>
    private void SelectMatch(int target)
    {
        _speak.Stop();
        Matches.MoveFromField(target, MatchCount);
        // Nothing when the window hid meanwhile (an Enter in the same burst started the match), nor over a notice the
        // match opened.
        Matches.AtRest(() =>
        {
            if (Visible && !NoticeOpen)
            {
                Announce(MatchCount > 0 && Matches.SelectedIndex >= 0 ? SpokenMatch(Matches.SelectedIndex) : NothingSaid, true);
            }
        });
    }

    // ---- the window ----

    /// <summary>
    /// For a starting process (AS-1.2): the hidden window of another process of this very program file
    /// (<see cref="ThisProgram.Runs"/>) with the title <paramref name="title"/>, which a second start hands "show" to;
    /// 0 when none. The program file, not the process name: the user's own axHelp from one build and a
    /// test run's from another are two programs, and the test's hand-over must never show the user's window; in a
    /// test run, only a window of the run's own (<see cref="BundleWindows.Titled"/>, where the search is made).
    /// </summary>
    public static nint FindRunning(string title) => BundleWindows.Titled(title);

    /// <summary>
    /// The first showing, which Application.Run asks for before the handle exists (AS-1.1): the handle is made, so that
    /// the hotkey's presses and the hand-over reach the window, and nothing shows; <see cref="OnHandleCreated"/> then shows the
    /// window itself unless it started with --hidden. Every later showing (<see cref="ShowWindowInFront"/>) finds the handle made and goes through.
    /// </summary>
    protected override void SetVisibleCore(bool value)
    {
        if (!IsHandleCreated)
        {
            CreateHandle();
            value = false;
        }

        base.SetVisibleCore(value);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        // AS-1.3: the Run key as the setting says, on every start (the installed program alone writes it; the Store's copy never),
        // and never from a Start with Windows the load did not read (AX-5.3).
        SignInStart.ApplyAtStart(AppName, AppVerb, _settings.StartWithWindows, SettingsLoadError);
        RestartAfterUpdate();
        if (_keys is not null)
        {
            // The handle made again: the keys stay registered where they are, on the start's window of keys.
            _keys.Target = Handle;
            return;
        }

        // AS-1.1: the keys the start registered before the window was made (RegisterAtStart), taken over; none is
        // registered here. A window made without them (a test's) has none.
        _keys = _startKeys ?? new KeyWindow();
        _startKeys = null;
        var taken = new List<string>();
        if (_keys.Tried.Remove(HotkeyId, out var own))
        {
            _registered = own.Registered ? own.Key : null;
            if (!own.Registered)
            {
                taken.Add($"The hotkey {own.Key} is taken by another program.");
            }
        }

        // The app's other keys (axHelp's screenshot, docs/axHelp/SPEC.md HE-4; axTemplate's two, TP-1.3; axOpen's two,
        // AS-4.4), each the start's under its place in ExtraHotkeys: a named one that is taken is said with the app's own,
        // by its name, and one without a name the app says itself.
        _extras = ExtraHotkeys;
        _extraKeys = new Hotkey?[_extras.Count];
        _extraRegistered = new bool[_extras.Count];
        for (var i = 0; i < _extras.Count; i++)
        {
            if (!_keys.Tried.Remove(ExtraHotkeyId(i), out var tried))
            {
                continue;
            }

            _extraKeys[i] = tried.Key;
            _extraRegistered[i] = tried.Registered;
            if (!tried.Registered && _extras[i].Name is { } name)
            {
                taken.Add($"The hotkey {tried.Key} of {MenuText.Plain(name)} is taken by another program.");
            }
        }

        // A key the start registered that the window has no place for (the start's list longer than ExtraHotkeys): let go.
        _keys.LetGoOfTried();
        var startShows = taken.Count > 0 || !_hidden;
        if (taken.Count > 0)
        {
            // AS-4.3: never a window that cannot be reached. Posted: not inside the handle's creation, where Show would
            // re-enter SetVisibleCore, whose first call only makes the handle.
            BeginInvoke(() =>
            {
                ShowWindowInFront();
                ShowNotice(Notice.Plain("Hotkey", $"{string.Join(" ", taken)} {HotkeyPlace}, to choose another.").ByItself());
            });
        }
        else if (!_hidden)
        {
            // Posted for the same reason: Show inside the handle's creation would re-enter SetVisibleCore.
            BeginInvoke(() => ShowWindowInFront());
        }

        // AS-1.1: from now on a press comes to this window as it is made; one that came before waited, and is answered
        // now as any press is (WM_HOTKEY, below), each key once, posted after the start's own showing.
        _keys.Target = Handle;
        var waited = _keys.TakeWaiting();
        if (waited.Count > 0)
        {
            var answered = HotkeyWindow.WaitedPresses(waited, HotkeyId, startShows);
            Log.Info($"Hotkeys pressed before the window was ready: {waited.Count}; answered now: {answered.Count}");
            foreach (var id in answered)
            {
                PostMessage(Handle, WM_HOTKEY, id, 0);
            }
        }
    }

    private const int RESTART_NO_CRASH = 1;
    private const int RESTART_NO_HANG = 2;
    private const int RESTART_NO_REBOOT = 8;

    /// <summary>
    /// AX-13.4c: in the Store's copy, Windows starts this background app again, hidden, after the Store has ended it to
    /// install an update, so that its hotkey works with no app opened first (KyleKeane/AxKit-reports issue 13). Only after
    /// an update: a crash, a hang and a restart of Windows are left as they were (the sign-in's startup task starts it then). An app that was not
    /// running is not started.
    /// </summary>
    private void RestartAfterUpdate()
    {
        if (!PackageIdentity.IsPackaged || AutomationEnvironment.Requested)
        {
            return;
        }

        var result = RegisterApplicationRestart($"{AppVerb} --hidden", RESTART_NO_CRASH | RESTART_NO_HANG | RESTART_NO_REBOOT);
        Log.Info(result == 0 ? "Registered to start again after an update" : $"Not registered to start again after an update: {result:X}");
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern int RegisterApplicationRestart(string commandLine, int flags);

    protected override void OnHandleDestroyed(EventArgs e)
    {
        // The window's end, not a handle made again: every key let go, and the window of keys with them.
        if (!RecreatingHandle && _keys is not null)
        {
            if (_registered is not null)
            {
                _keys.Unregister(HotkeyId);
                _registered = null;
            }

            for (var i = 0; i < _extraRegistered.Length; i++)
            {
                if (_extraRegistered[i])
                {
                    _keys.Unregister(ExtraHotkeyId(i));
                    _extraRegistered[i] = false;
                }
            }

            _keys.DestroyHandle();
            _keys = null;
        }

        if (!RecreatingHandle)
        {
            // The notification area's icon of the words said from behind (BackgroundNotice), if this window added one.
            BackgroundNotice.Remove(Handle);
        }

        base.OnHandleDestroyed(e);
    }

    // ---- the keys registered at the start, before the window (AS-1.1) ----

    /// <summary>The keys the start registered (<see cref="RegisterAtStart"/>), until the window takes them over as its handle is made; null before and after.</summary>
    private static KeyWindow? _startKeys;

    /// <summary>The window's keys, from the start's (<see cref="RegisterAtStart"/>) or none; null until the handle is made and after the window's end.</summary>
    private KeyWindow? _keys;

    /// <summary>
    /// The keys of a hotkey window registered as early as the process can (docs/axOpen/SPEC.md AS-1.1): called by the
    /// app's start right after it has read the settings that name them, before it makes its window, so that a key pressed
    /// while the window is still being made waits for it and is not lost (registered only once the window had its handle,
    /// a key came about two seconds after a hidden start: the maintainer's report of 2026-12-20). The app's own key is
    /// <paramref name="settings"/>'s; <paramref name="beside"/> are the keys of <see cref="ExtraHotkeys"/>, in its
    /// order, null for one turned off. Each is registered, or found taken, and logged here; the window takes the results
    /// over as its handle is made, the notice of a taken key included. The log's line of start times marks the moment
    /// the app's own key was registered ("key"). One call a process.
    /// </summary>
    public static void RegisterAtStart(HotkeySettings settings, IReadOnlyList<Hotkey?> beside)
    {
        var keys = new KeyWindow();
        keys.Try(HotkeyId, settings.Key);
        StartTimes.Mark(StartStage.Key);
        for (var i = 0; i < beside.Count; i++)
        {
            if (beside[i] is { } key)
            {
                keys.Try(ExtraHotkeyId(i), key);
            }
        }

        _startKeys = keys;
    }

#if AXKIT_TEST_BUILD
    /// <summary>
    /// The window scripts' door to a key pressed before the window was ready (AS-1.1, AS-4.4), compiled into the Test
    /// build alone (docs/axKit/test-build.json): in a test run (<see cref="AutomationEnvironment.TestSwitchesTaken"/>,
    /// where the bundle's own keys are not registered and a system-wide key cannot be pressed on the hidden desktop), the press of the key <paramref name="which"/> (-1 the app's own, else its
    /// place in <see cref="ExtraHotkeys"/>) put in the start's queue as Windows puts it, after <see cref="RegisterAtStart"/>
    /// and before the window is made. Anywhere else it does nothing.
    /// </summary>
    public static void PressAtStart(int which)
    {
        if (AutomationEnvironment.TestSwitchesTaken && _startKeys is not null)
        {
            PostMessage(_startKeys.Handle, WM_HOTKEY, which < 0 ? HotkeyId : ExtraHotkeyId(which), 0);
        }
    }
#endif

    /// <summary>
    /// The keys of a start whose window was never made, or whose making threw, let go (AS-1.1): no key stays registered
    /// by a process without its window. <see cref="AppHost.Run"/> calls it as the window's run ends, however it ends;
    /// once the window took the keys over there is nothing left here.
    /// </summary>
    internal static void LetGoOfStartKeys()
    {
        if (_startKeys is null)
        {
            return;
        }

        _startKeys.LetGoOfTried();
        _startKeys.DestroyHandle();
        _startKeys = null;
    }

    /// <summary>
    /// The window the hotkeys are registered on (AS-4.1): a message-only window (no list of windows, no search by title
    /// and no switch finds it), made by the start before the hotkey window so that Windows delivers a key from the moment
    /// it is registered, and kept until the hotkey window's end. A press that comes before the hotkey window is ready
    /// waits here; once it is ready, every press is handed to it as the <c>WM_HOTKEY</c> it is, at once, in any message
    /// loop, a Windows dialog's too, as a window's own hotkey is.
    /// </summary>
    private sealed class KeyWindow : NativeWindow
    {
        private const nint HWND_MESSAGE = -3;
        private const uint PM_REMOVE = 1;

        private readonly List<int> _waiting = [];

        public KeyWindow() => CreateHandle(new CreateParams { Parent = HWND_MESSAGE });

        /// <summary>The keys the start tried, by id: the key and whether Windows gave it; the hotkey window takes each over once.</summary>
        public Dictionary<int, (Hotkey Key, bool Registered)> Tried { get; } = [];

        /// <summary>The hotkey window the presses go to; 0 until it is ready.</summary>
        public nint Target { get; set; }

        /// <summary>One key of the start registered, or found taken, and logged.</summary>
        public void Try(int id, Hotkey key)
        {
            var registered = RegisterKey(this, id, key);
            Tried[id] = (key, registered);
            LogKey(id, key, registered);
        }

        /// <summary>The key under <paramref name="id"/> let go.</summary>
        public void Unregister(int id) => UnregisterHotKey(Handle, id);

        /// <summary>Every key the start registered and nobody took over let go.</summary>
        public void LetGoOfTried()
        {
            foreach (var (id, tried) in Tried)
            {
                if (tried.Registered)
                {
                    Unregister(id);
                    Log.Info($"The hotkey {tried.Key} let go: no window took it over");
                }
            }

            Tried.Clear();
        }

        /// <summary>
        /// The presses that came before the hotkey window was ready, by the ids of their keys in the order they came: those
        /// a message loop already handed here, then those still in the thread's queue, taken out of it.
        /// </summary>
        public List<int> TakeWaiting()
        {
            while (PeekMessage(out var message, Handle, WM_HOTKEY, WM_HOTKEY, PM_REMOVE))
            {
                _waiting.Add((int)message.WParam);
            }

            List<int> waited = [.. _waiting];
            _waiting.Clear();
            return waited;
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY)
            {
                if (Target != 0)
                {
                    SendMessage(Target, WM_HOTKEY, m.WParam, m.LParam);
                }
                else
                {
                    _waiting.Add((int)m.WParam);
                }

                return;
            }

            base.WndProc(ref m);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeMessage
    {
        public nint Window;
        public uint Msg;
        public nint WParam;
        public nint LParam;
        public uint Time;
        public int X;
        public int Y;
    }

    [DllImport("user32.dll", EntryPoint = "PeekMessageW")]
    private static extern bool PeekMessage(out NativeMessage message, nint hWnd, uint first, uint last, uint remove);

    // ---- what an app may do with its hotkeys (axHelp, axTemplate) ----

    /// <summary>
    /// A system-wide key of the app beside its own (axHelp's screenshot, docs/axHelp/SPEC.md HE-4.1; axTemplate's
    /// two, docs/axTemplate/SPEC.md TP-1.3; axOpen's two, docs/axOpen/SPEC.md AS-4.4): its name with its mnemonic, which Options, Hotkeys and the notice of a
    /// key that is taken use (null for one the app says itself and keeps out of Options, axHelp's screenshot); what a
    /// press does, from any program; and how a new key is kept in the app's settings, as its text, the empty text for no
    /// key. The key itself is the start's (<see cref="RegisterAtStart"/>, at the same place in its list).
    /// </summary>
    protected sealed record ExtraHotkey(string? Name, Action Pressed, Action<string>? Keep = null);

    /// <summary>
    /// The app's system-wide keys beside its own, none by default, in the order of the keys the start registered
    /// (<see cref="RegisterAtStart"/>); read once, when the window's handle is made, and their keys kept here as the user
    /// changes them.
    /// </summary>
    protected virtual IReadOnlyList<ExtraHotkey> ExtraHotkeys => [];

    private IReadOnlyList<ExtraHotkey> _extras = [];
    private Hotkey?[] _extraKeys = [];
    private bool[] _extraRegistered = [];

    /// <summary>The first id of the keys beside the app's own: axHelp's screenshot keeps the 2 it always had.</summary>
    private const int FirstExtraId = 2;

    private static int ExtraHotkeyId(int index) => FirstExtraId + index;

    /// <summary>Whether the key <paramref name="index"/> of <see cref="ExtraHotkeys"/> is registered now, for the diagnostics and the window's text.</summary>
    protected bool ExtraHotkeyRegistered(int index) => index >= 0 && index < _extraRegistered.Length && _extraRegistered[index];

    /// <summary>
    /// The hotkey pressed while the window is not in front: true when the app did the hotkey's work itself and the
    /// window stays as it is (axHelp brings its conversation up instead, HE-2.1; axTemplate's launcher and axOpen read
    /// the selection of the program in front first, TP-4.9, AS-4.5); false, the default, shows the window.
    /// </summary>
    protected virtual bool OnHotkey() => false;

    // ---- the launch sequence (docs/axKit/framework.md FW-6.5) ----

    /// <summary>Whether the hotkey is reading the selection of the program in front now (<see cref="TakeSelectionThen"/>): a press of it meanwhile is passed over.</summary>
    private bool _taking;

    /// <summary>Whether the showing under way brings a selection taken, which <see cref="ShowWindowInFront(bool)"/> selects whole in the field once the app's <see cref="PrepareShowing"/> has run.</summary>
    private bool _selectTaken;

    /// <summary>
    /// The launch sequence of a hotkey window with a search field, the one call of the app's <see cref="OnHotkey"/>
    /// (axOpen's search, AS-4.5; axClipboard's, docs/axClipboard/SPEC.md CP-2.6): the selection of the program in front taken
    /// before the window takes the front (<see cref="TakeSelectionThen"/>), then the window shown with it in its field,
    /// selected whole, after its opening (<see cref="ShowTaken"/>), made the app's own line by <paramref name="line"/>
    /// when given. False, the base's own showing, with nothing to take from; a read that ends after a showing or a close
    /// shows nothing, since a showing that came meanwhile keeps what it holds.
    /// </summary>
    protected bool ShowWithSelection(Func<string?, string>? line = null) =>
        TakeSelectionThen(selection =>
        {
            if (!Visible)
            {
                ShowTaken(line is null ? selection : line(selection));
            }
        });

    /// <summary>
    /// The taking of the launch sequence for a hotkey (<see cref="LaunchSelection"/>): the window in front as the key was
    /// pressed (<see cref="LaunchSelection.FrontToTakeFrom"/>: none while this window shows, with a window of this
    /// process in front, or in a test run with one that is not the run's own), its selection read off the window's thread through the one take, at most
    /// <see cref="SelectionInFront.ReadMs"/>, then <paramref name="taken"/> with the line, empty for none. False with
    /// nothing to take from, and nothing read; true when the read started, or a press came while one runs and was passed
    /// over. Only a hotkey's press calls it: never a second start's hand-over, a menu command or axKit Tools, so that no
    /// start by a program takes another program's selection (<c>LaunchSequenceSourceTests</c>).
    /// </summary>
    protected bool TakeSelectionThen(Action<string> taken)
    {
        if (_taking)
        {
            // A second press while the first one's read has not ended: one read, one showing.
            Log.Info("The hotkey pressed while its read ran: passed over");
            return true;
        }

        var front = LaunchSelection.FrontToTakeFrom(Visible);
        if (front == 0)
        {
            return false;
        }

        Do(async () =>
        {
            _taking = true;
            string selection;
            try
            {
                selection = await LaunchSelection.TakeAsync(front);
            }
            finally
            {
                _taking = false;
            }

            // A quit or an update's close during the read does nothing.
            if (!IsDisposed)
            {
                taken(selection);
            }
        });
        return true;
    }

    /// <summary>
    /// The window shown with <paramref name="words"/> in its field (FW-6.5), selected whole so that typing replaces them,
    /// the matches made from them at once and said as typed text is, by the same path (the first match after the pause,
    /// or the app's own words for none, as the setting says; the maintainer's decision of 2026-12-21). With no words,
    /// the window's own showing, the field empty.
    /// </summary>
    protected void ShowTaken(string words)
    {
        if (words.Length == 0)
        {
            ShowWindowInFront();
            return;
        }

        _selectTaken = true;
        // Emptied first: the field of a window shown already may hold text, and the same words put in again would be no
        // change of the text, so the first match, said as the text changes, would not be.
        SearchField.Clear();
        ShowWindowInFront(words, said: null);
        if (_selectTaken)
        {
            // The window had the focus already, so no showing came through PrepareShowing: the text selected here.
            _selectTaken = false;
            SearchField.SelectAll();
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        // AS-1.4: Alt+F4 and Close all windows hide the window; Quit, the update's own close (AX-3.2) and Windows' own
        // end end the process.
        if (!_quitting && !ClosingForUpdate && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            HideWindow();
        }

        base.OnFormClosing(e);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_ACTIVATE && (m.WParam & 0xFFFF) != 0 && IsWindowVisible(Handle))
        {
            _activations++;
        }

        if (m.Msg == WM_ACTIVATE && (m.WParam & 0xFFFF) != 0 && !IsWindowVisible(Handle))
        {
            // AS-3.4: the hidden window must never hold the keyboard. Windows activates it when it hides, and the
            // user's typing would go into a window nobody can see.
            Log.Info("Activated while hidden; the front given back");
            BeginInvoke(GiveForegroundBack);
        }

        if (m.Msg == WM_HOTKEY && m.WParam == HotkeyId)
        {
            if (Capturing)
            {
                // The hotkey pressed in Hotkey…: the key in use chosen again.
                CaptureKey(CurrentHotkey);
            }
            else if (Visible && ContainsFocus)
            {
                Log.Info("Hidden: the hotkey");
                HideWindow();
            }
            else if (!OnHotkey())
            {
                ShowWindowInFront();
            }

            return;
        }

        if (m.Msg == WM_HOTKEY && (int)m.WParam - FirstExtraId is var index && index >= 0 && index < _extras.Count)
        {
            if (Capturing && _extraKeys[index] is { } key)
            {
                // A key of the app's own pressed in Hotkey…: chosen, and refused there as another key's.
                CaptureKey(key);
            }
            else
            {
                _extras[index].Pressed();
            }

            return;
        }

        base.WndProc(ref m);
    }

    /// <summary>A second start's "show" (AS-1.2), through the base: the window shown with the focus in its field once the sender has its answer.</summary>
    protected override Action? TakeHandOver(HandOver message) => message.Verb == AppMessage.Show ? () => ShowWindowInFront() : null;

    // ---- showing and hiding (AS-3.4, AS-4.1) ----

    /// <summary>The window in front, centred by the app on the screen of the program that had the focus, with the field empty (unless <paramref name="keepText"/>: a start that failed) and the caret in it.</summary>
    protected void ShowWindowInFront(bool keepText = false)
    {
        if (Visible && ContainsFocus)
        {
            return;
        }

        // AX-7.11a: the window comes up from out of sight (the hotkey, a second start's "show", a start shown at once):
        // its opening before anything else of the showing. A start's first showing has played it before the window was
        // made (AppHost.OneCopy) and takes that one, so that it is heard once.
        if (!Visible && !EventDoor.TakeOpeningAtStart())
        {
            SoundOnOpening();
        }

        // AS-3.4: the window the foreground goes back to when this one hides, when it is another program's (this
        // process's own windows, after a start that failed or a hide Windows answered with one of them, are not it).
        var before = _front.Remember();
        PrepareShowing(Screen.FromHandle(before).WorkingArea, keepText);
        if (_selectTaken)
        {
            // FW-6.5: a selection taken is in the field, selected whole before the window shows, so that the focus arrives on it so.
            _selectTaken = false;
            SearchField.SelectAll();
        }

        Log.Info("Shown");
        var fromHidden = !Visible;
        var activations = _activations;
        var onTop = fromHidden && HotkeyWindow.OnTop(doorOpen: false);
        if (onTop)
        {
            // AS-3.1, AS-4.1: on top of every program before it shows, and without activating it. NVDA takes the focus
            // event of the field only while the field's window belongs to the window in front or its top window is
            // always on top (NVDA's eventHandler.shouldAcceptEvent), so the window is on top by the time the focus
            // comes, the second ground beside the order below. By itself this was not enough: with it alone the first
            // showing after a start with --hidden was spoken one time in three (the passes with NVDA of 2026-12-19).
            // Windows' own call with SWP_NOACTIVATE, never WinForms' TopMost here: its SetWindowPos activates the
            // hidden window (below).
            SetWindowPos(Handle, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOSIZE | SWP_NOMOVE | SWP_NOACTIVATE);
        }

        // In this order, as a switch between two programs goes: the window shown and not yet active
        // (ShowWithoutActivation), then made the one in front, which activates it and puts the focus in the field. The
        // focus so comes into a window that is in front already. Show used to activate, and put the focus in the field
        // while the program before still had the front; NVDA asks of a focus event whether the field belongs to the
        // window in front and whether it has the focus there, drops the event when not, and nothing fires again. The
        // first showing after a hidden start makes the controls and takes a tenth of a second, and that one showing
        // was activated, focused and never spoken; in this order it was spoken eight times of eight (the passes with
        // NVDA of 2026-12-19, tests/nvda-scripts/axOpen-first-showing.txt).
        Show();
        WindowMenu.Activate(Handle);
        if (_activations == activations)
        {
            // The front was not given: active in its own thread at least, the focus in the field, as Show alone left
            // it until now; TakeTheFrontOnceMore asks for the front again.
            SetActiveWindow(Handle);
        }

        if (fromHidden)
        {
            // AS-3.1: WinForms' own TopMost made to agree with the window, shown and activated by now. A showing from
            // hidden always has the door to axKit Tools closed (closed at every start and every hide), whose own open
            // and close change it after (AxKitForm.PlaceForDoor, MC-4.6). Never set before the window is active, nor
            // in the constructor: WinForms applies TopMost with a SetWindowPos that activates, which made the hidden
            // window of a start with --hidden its thread's active window, and a window that is active already gets no
            // activation as it shows, so the first press of the hotkey after such a start was silent (the maintainer's
            // reports of 2026-12-15 and 2026-12-19).
            TopMost = HotkeyWindow.OnTop(doorOpen: false);
        }

        if (_activations == activations)
        {
            // The case of those reports, should it come back by another way: no WM_ACTIVATE for this showing.
            Log.Info("Shown without an activation");
        }

        AfterShowing();
        After(FrontCheckMs, TakeTheFrontOnceMore);
    }

    /// <summary>How many times Windows activated the window while it showed, for the log's line of a showing that was no activation (<see cref="ShowWindowInFront(bool)"/>).</summary>
    private int _activations;

    /// <summary>
    /// The window shows without being activated (WinForms then shows it with SW_SHOWNOACTIVATE): what activates it is
    /// <see cref="ShowWindowInFront(bool)"/>'s taking of the front right after, so that the focus enters the field of
    /// a window that is in front already, which is when NVDA takes it.
    /// </summary>
    protected override bool ShowWithoutActivation => true;

    /// <summary>A hotkey window is on view only because his own key, pressed anywhere, brought it: the word Attention is never said before a notice it shows (AX-6.4; the maintainer, 2026-12-21).</summary>
    protected override bool OpenedByGlobalKey => true;

    /// <summary>
    /// The window in front with <paramref name="text"/> in its field and the matches made from it, as a key of the
    /// app's brings it with a text it took (axTemplate's search with the selection taken, docs/axTemplate/SPEC.md
    /// TP-4.9). The first match is said as the setting says; <paramref name="said"/>, when given, is said in its place
    /// after the same pause.
    /// </summary>
    protected void ShowWindowInFront(string text, string? said)
    {
        SearchField.Text = text;
        SearchField.SelectionStart = text.Length;
        if (said is not null)
        {
            _speak.Stop();
        }

        ShowWindowInFront(keepText: true);
        if (said is null)
        {
            return;
        }

        After(SpeakDelayMs, () =>
        {
            if (!Visible || NoticeOpen)
            {
                return;
            }

            Announce(said, true);
        });
    }

    /// <summary>
    /// A moment after the window showed (AS-3.4): a window that shows and did not get the front leaves the keyboard
    /// with the program behind it, and what the user types for the launcher goes there (the maintainer's report of
    /// 2026-12-15, once, under load; no line of the log said which window had the front). When another program has
    /// the front, the log names it and the front is asked for once more; the line after says whether it came.
    /// </summary>
    private void TakeTheFrontOnceMore()
    {
        if (IsDisposed || !Visible)
        {
            return;
        }

        GetWindowThreadProcessId(GetForegroundWindow(), out var owner);
        if (owner == (uint)Environment.ProcessId)
        {
            return;
        }

        var name = FrontName(owner);
        if (name.StartsWith("nvda", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        Log.Info($"Shown, but {Logged(name)} has the front; the front asked for once more");
        WindowMenu.Activate(Handle);
        GetWindowThreadProcessId(GetForegroundWindow(), out owner);
        Log.Info(owner == (uint)Environment.ProcessId ? "The front taken at the second asking" : $"The front not given: {Logged(FrontName(owner))} keeps it");
    }

    /// <summary>Who has the front, by its program name only; no window at all has it between two programs and on a desktop nobody sees.</summary>
    private static string FrontName(uint owner) => owner == 0 ? NoWindow : ProcessName(owner);

    /// <summary>What <see cref="FrontName"/> says when no window has the front.</summary>
    private const string NoWindow = "no window";

    /// <summary>What <see cref="ProcessName"/> says of a process that ended before it was asked.</summary>
    private const string EndedProgram = "a program that has ended";

    /// <summary>A program's name as the log may hold it (bundle AX-5.1a, <see cref="LogNames.Program(string?)"/>); the fixed words for no window and an ended program as they are.</summary>
    private static string Logged(string name) => name is NoWindow or EndedProgram ? name : LogNames.Program(name);

    /// <summary>
    /// The window hidden, and the foreground given back by the rule of <see cref="GiveForegroundBack"/>, unless
    /// <paramref name="giveBack"/> is off: after a start, the program started takes the front itself, and a process
    /// no longer in front could not start it in front.
    /// </summary>
    protected void HideWindow(bool giveBack = true)
    {
        // MC-4.6: a sensitive window's door closes as the window hides, as it does as the window closes: its notice
        // says it lasts until then, and a hidden axClipboard runs from sign-in to sign-out.
        // Nothing more is said: every hide is the user's own while the door is open (the automatic hide when another
        // program comes to the front waits for it to close, HideIfAnotherProgramIsInFront), and the notice said so.
        // Security rule SR-4: A sensitive window's open door closes when Windows locks.
        CloseSensitiveDoorFor("the window hid");

        _speak.Stop();
        if (NoticeOpen)
        {
            CloseNotice(null);
        }

        _capturing = false;
        // AX-7.11: the next showing enters the field afresh, so that its entry sound plays every time and not only on
        // the first (the maintainer's choice, 2026-11-24); a field still active from before would get no entry.
        ActiveControl = null;
        Hide();
        if (giveBack)
        {
            GiveForegroundBack();
        }
    }

    /// <summary>
    /// The one rule of the foreground (AS-3.4): while the window is hidden, this process never keeps it. Whenever the
    /// process holds it with the window hidden (Windows activates a hidden window of the process that hid one or that
    /// started hidden; a start brought nothing up), the window in front before gets it, allowed because this process
    /// is in front at that moment (<see cref="ForegroundReturn.GiveBack"/>). Called as the window hides, on an
    /// activation while hidden, and once three seconds after a start; nothing happens when another program has the front.
    /// </summary>
    protected void GiveForegroundBack() => _front.GiveBack(Handle);

    /// <summary>After a start (AS-3.4): a program without a window, or a declined administrator prompt, leaves the front to this hidden process; the rule gives it back.</summary>
    protected async Task GiveForegroundBackLaterAsync()
    {
        await Task.Delay(StartSettleMs);
        GiveForegroundBack();
    }

    /// <summary>
    /// The focus went elsewhere (AS-3.5): the window hides when another program took the front, as the Start menu
    /// does; it stays for a picker of its own (the font) and for NVDA's own windows (its menu, its settings), since
    /// NVDA is how the window is seen, not another program. It stays, too, while a sensitive window's door of axKit
    /// Tools is open (MC-4.6): a hide would close that door, and the user who opened it and went to the assistant would
    /// find it closed without a word. Only the user's own hide closes it then (Escape, Hide, Alt+F4, the hotkey, Close
    /// all windows, a paste or copy that hides), as the door's notice says. Kept up so, the window is not on top of
    /// every program (<see cref="HotkeyWindow.OnTop"/>, set by the door), and the program that came to the front is the
    /// one the front goes back to and a paste goes into (CP-D3): the user who comes back by the hotkey came from it.
    /// The decision is <see cref="HotkeyWindow.WhenAnotherProgramIsInFront"/>'s.
    /// </summary>
    private void HideIfAnotherProgramIsInFront()
    {
        var step = HotkeyWindow.WhenAnotherProgramIsInFront(Visible, NoticeOpen, SensitiveDoorOpen);
        if (step == AnotherProgramInFront.Nothing)
        {
            return;
        }

        GetWindowThreadProcessId(GetForegroundWindow(), out var owner);
        if (owner == (uint)Environment.ProcessId)
        {
            return;
        }

        // Which process took the front, by its program name only, for the case of a hide nobody asked for.
        var name = ProcessName(owner);
        if (name.StartsWith("nvda", StringComparison.OrdinalIgnoreCase))
        {
            Log.Info("NVDA came to the front; the window stays");
            return;
        }

        if (step == AnotherProgramInFront.KeepUp)
        {
            _front.Remember();
            Log.Info($"{Logged(name)} came to the front; the window stays up while its door to axKit Tools is open");
            return;
        }

        Log.Info($"Hidden: {Logged(name)} came to the front");
        HideWindow();
    }

    private static string ProcessName(uint processId)
    {
        try
        {
            using var process = System.Diagnostics.Process.GetProcessById((int)processId);
            return process.ProcessName;
        }
        catch (ArgumentException)
        {
            return EndedProgram;
        }
    }

    /// <summary>The app's Quit item: the one close that ends the process (AS-1.4).</summary>
    protected void Quit()
    {
        _quitting = true;
        Close();
    }

    // ---- the hotkey (AS-4) ----

    /// <summary>The hotkey registered in place of the one before; false, with nothing registered, when another program holds it.</summary>
    private bool Register(Hotkey key)
    {
        if (_registered is not null)
        {
            _keys!.Unregister(HotkeyId);
            _registered = null;
        }

        if (!RegisterKey(_keys!, HotkeyId, key))
        {
            LogKey(HotkeyId, key, registered: false);
            return false;
        }

        _registered = key;
        LogKey(HotkeyId, key, registered: true);
        return true;
    }

    /// <summary>The log's line of a key tried at the start, or of the app's own key changed: registered or not, the app's own or one beside it.</summary>
    private static void LogKey(int id, Hotkey key, bool registered) => Log.Info(id == HotkeyId
        ? registered ? $"Hotkey {key} registered" : $"The hotkey {key} could not be registered"
        : registered ? $"Hotkey {key} registered beside the app's own" : $"The hotkey {key} beside the app's own could not be registered");

    /// <summary>
    /// One key registered on the window of keys under <paramref name="id"/>; false when another program holds it. In a
    /// test run a key of the bundle's own system-wide keys (<see cref="BundleKeys.SystemWide"/>, the defaults) is not
    /// registered at all and counts as taken by nobody: a hotkey is shared with the user's own session on the same
    /// computer, and a run's window that took one would take it from the user's own axKit (docs/axKit/automation.md).
    /// </summary>
    private static bool RegisterKey(KeyWindow keys, int id, Hotkey key)
    {
        if (AutomationEnvironment.Requested && IsSystemWideDefault(key))
        {
            Log.Info($"The hotkey {key} is one of the bundle's own system-wide keys: not registered in a test run");
            return true;
        }

        return RegisterHotKey(keys.Handle, id, (uint)(key.Modifiers | MOD_NOREPEAT), (uint)key.Key);
    }

    /// <summary>Whether <paramref name="key"/> is one of <see cref="BundleKeys.SystemWide"/>; none of those has the Windows key.</summary>
    private static bool IsSystemWideDefault(Hotkey key)
    {
        if ((key.Modifiers & Hotkey.Windows) != 0)
        {
            return false;
        }

        var keys = (Keys)key.Key
            | ((key.Modifiers & Hotkey.Control) != 0 ? Keys.Control : Keys.None)
            | ((key.Modifiers & Hotkey.Shift) != 0 ? Keys.Shift : Keys.None)
            | ((key.Modifiers & Hotkey.Alt) != 0 ? Keys.Alt : Keys.None);
        return BundleKeys.SystemWide.Any(systemWide => systemWide.Key == keys);
    }

    /// <summary>
    /// Options → Hotkey… (AS-4.2), or one key of Options, Hotkeys: a field that takes the next key pressed with its
    /// modifiers; Enter keeps it. <paramref name="which"/> is -1 for the app's own hotkey, otherwise the index of the key
    /// in <see cref="ExtraHotkeys"/>, whose notice also has Turn it off.
    /// </summary>
    protected void ShowHotkeyNotice(int which = -1)
    {
        _captured = null;
        _capturing = true;
        var now = which < 0 ? CurrentHotkey : _extraKeys[which];
        var nowText = now?.ToString() ?? "no key";
        List<OverlayChoice> choices = [new OverlayChoice("&Save", () => ApplyHotkey(which, _captured), IsDefault: true)];
        if (which >= 0)
        {
            choices.Add(new OverlayChoice("Turn it &off", () => TurnHotkeyOff(which)));
        }

        choices.Add(new OverlayChoice("&Cancel", () => _capturing = false, IsCancel: true));
        var text = which < 0
            ? $"Press the key that brings {AppName} up, with Ctrl, Alt or the Windows key, then Enter. Now: {nowText}."
            : $"Press the key for {HotkeyName(which)}, with Ctrl, Alt or the Windows key, then Enter. Now: {nowText}.";
        ShowNotice(new Notice(HotkeyNoticeTitle, text, choices)
        {
            Input = new OverlayInput("Press the new key:", "Press the new key", now?.ToString() ?? string.Empty, "Press a key first", KeyHook: OnHotkeyField),
        }.ByUser());
    }

    /// <summary>The plain name of a hotkey: -1 the app's own (its name in Options, Hotkeys, or the app's), otherwise its name in <see cref="ExtraHotkeys"/>.</summary>
    private string HotkeyName(int which) =>
        which < 0 ? (_mainName is { } main ? MenuText.Plain(main) : AppName) : MenuText.Plain(_extras[which].Name ?? AppName);

    /// <summary>What is said of a hotkey kept: "Hotkey Ctrl+Shift+Space" for the app's own, "Replace at once: Ctrl+Shift+Left bracket" for another.</summary>
    private string HotkeySaid(int which, Hotkey? key) =>
        which < 0 ? $"Hotkey {key}" : $"{HotkeyName(which)}: {key?.ToString() ?? "no key"}";

    /// <summary>Which other key of the app's own is <paramref name="key"/> already, by its name; null when none is.</summary>
    private string? OwnKeyElsewhere(int which, Hotkey key)
    {
        if (which >= 0 && CurrentHotkey == key)
        {
            return HotkeyName(-1);
        }

        for (var i = 0; i < _extraKeys.Length; i++)
        {
            if (i != which && _extraKeys[i] == key)
            {
                return HotkeyName(i);
            }
        }

        return null;
    }

    /// <summary>Turn it off, in the notice of a key beside the app's own: the key unregistered and kept as none, which stays so.</summary>
    private void TurnHotkeyOff(int which)
    {
        _capturing = false;
        if (_extraRegistered[which])
        {
            _keys!.Unregister(ExtraHotkeyId(which));
            _extraRegistered[which] = false;
        }

        _extraKeys[which] = null;
        _extras[which].Keep?.Invoke(string.Empty);
        Announce(HotkeySaid(which, null), true);
    }

    /// <summary>A key in the Hotkey field: taken as the new hotkey, or refused with the reason; Enter, Escape and Tab stay the notice's.</summary>
    private bool OnHotkeyField(Keys keyData)
    {
        var code = keyData & Keys.KeyCode;
        var modifiers = keyData & Keys.Modifiers;
        if ((modifiers == Keys.None && code is Keys.Return or Keys.Escape or Keys.Tab) || keyData == (Keys.Shift | Keys.Tab))
        {
            return false;
        }

        if (code is Keys.ShiftKey or Keys.ControlKey or Keys.Menu or Keys.LWin or Keys.RWin)
        {
            return true;
        }

        var flags = ((modifiers & Keys.Control) != 0 ? Hotkey.Control : 0)
            | ((modifiers & Keys.Alt) != 0 ? Hotkey.Alt : 0)
            | ((modifiers & Keys.Shift) != 0 ? Hotkey.Shift : 0)
            | (WindowsKeyDown() ? Hotkey.Windows : 0);
        CaptureKey(new Hotkey(flags, (int)code));
        return true;
    }

    private void CaptureKey(Hotkey key)
    {
        if (key.Refusal() is { } refusal)
        {
            Announce(refusal, true);
            return;
        }

        _captured = key;
        Overlay.SetInputText(key.ToString());
        Announce(key.ToString(), true);
    }

    private void ApplyHotkey(int which, Hotkey? key)
    {
        _capturing = false;
        var old = which < 0 ? CurrentHotkey : _extraKeys[which];
        if (key is null || key == old)
        {
            Announce(HotkeySaid(which, old), true);
            return;
        }

        if (OwnKeyElsewhere(which, key) is { } other)
        {
            Announce($"{key} is the key of {other} already", true);
            return;
        }

        if (which < 0)
        {
            if (!Register(key))
            {
                Register(CurrentHotkey);
                Announce($"{key} is taken by another program", true);
                return;
            }

            KeepHotkey(key);
            Announce(HotkeySaid(which, key), true);
            return;
        }

        var id = ExtraHotkeyId(which);
        var keys = _keys!;
        if (_extraRegistered[which])
        {
            keys.Unregister(id);
            _extraRegistered[which] = false;
        }

        if (!RegisterKey(keys, id, key))
        {
            _extraRegistered[which] = old is not null && RegisterKey(keys, id, old);
            Announce($"{key} is taken by another program", true);
            return;
        }

        _extraRegistered[which] = true;
        _extraKeys[which] = key;
        _extras[which].Keep?.Invoke(key.ToString());
        Announce(HotkeySaid(which, key), true);
    }

    private static bool WindowsKeyDown() => GetKeyState(0x5B) < 0 || GetKeyState(0x5C) < 0;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(nint hWnd, int id, uint modifiers, uint key);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(nint hWnd, int id);

    private const nint HWND_TOPMOST = -1;
    private const uint SWP_NOSIZE = 0x0001;
    private const uint SWP_NOMOVE = 0x0002;
    private const uint SWP_NOACTIVATE = 0x0010;

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(nint hWnd, nint after, int x, int y, int width, int height, uint flags);

    [DllImport("user32.dll")]
    private static extern nint SetActiveWindow(nint hWnd);


    [DllImport("user32.dll")]
    private static extern short GetKeyState(int key);
}
