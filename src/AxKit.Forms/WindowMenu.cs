using System.Diagnostics;
using System.Runtime.InteropServices;
using AxKit.Core;
using AxKit.Core.Audio;
using static AxKit.Forms.User32;

namespace AxKit.Forms;

/// <summary>
/// The Window menu every window has (docs/axKit/SPEC.md AX-9; the bundle's menus by intent, Window, axKit and Help,
/// as the user asked on 2026-11-10): Open windows (the other windows of the bundle's apps, most recently used first),
/// Recently closed (the bundle's list, AX-9.4) and Close all windows. The lists are filled each time the menu opens,
/// the windows from what the system lists in Z order, which is Alt+Tab's order, so nothing about windows is stored.
/// The lists and labels are <see cref="AxKitWindows"/> and <see cref="RecentlyClosed"/>, tested; the rest is checked
/// with NVDA. The statics start a window of any app (<see cref="Start"/>, <see cref="StartWith"/>) and list and
/// activate the bundle's windows (<see cref="OpenWindows"/>, <see cref="Activate"/>) for every caller.
/// </summary>
public sealed class WindowMenu : ToolStripMenuItem
{
    private readonly AxKitForm _owner;
    private readonly ToolStripMenuItem _recentlyClosed = new("&Recently closed");
    private readonly ToolStripMenuItem _openWindows = new("&Open windows");

    /// <param name="owner">The window: its handle is the one checked in the lists and closed last by Close all windows.</param>
    public WindowMenu(AxKitForm owner)
        : base("&Window")
    {
        _owner = owner;
        // The lists made as the menu opens, and again before the command palette reads it, so that an open window or a
        // recently closed file is one search away (AX-10.2).
        DropDownItems.Add(_openWindows);
        DropDownItems.Add(_recentlyClosed);
        DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("&Close all windows", null, (_, _) => CloseAll()), CommandMark.Act));
        // AX-7.10: this window's status bar, said by axKit itself; the bundle's key, shown here, held as a value for
        // the window's list of its commands (docs/axKit/user-workflows.md WF-2.1) and handled by the base.
        DropDownItems.Add(new ToolStripSeparator());
        DropDownItems.Add(CommandPalette.Keyed(CommandPalette.Marked(new ToolStripMenuItem("&Say the status", null, (_, _) => owner.SayStatus())
        {
            ShortcutKeyDisplayString = BundleKeys.Text(BundleKeys.SayStatus),
        }, CommandMark.Read), BundleKeys.SayStatus));
        CommandPalette.RefreshedOnOpening(this, Fill);
        Fill();
    }

    /// <summary>
    /// The axKit menu's Apps and Access layers (AX-9.2; the maintainer, 2026-11-23: "we should split axKit Apps and
    /// axKit Access Layers in the menus ... these are very importantly different things", then "you should move the
    /// apps and access layets into the axkit menu rather than the window menu"): a new window of a standalone app
    /// under Apps, of an access layer under Access layers, each by group in the order of its function keys
    /// (AX-8.18 rule 6).
    /// </summary>
    public static (ToolStripMenuItem Apps, ToolStripMenuItem Layers) CreateAppMenus()
    {
        var apps = new ToolStripMenuItem("&Apps");
        AddApps(apps.DropDownItems, Dispatch.Apps.Where(app => !app.IsAccessLayer), NewWindowItem);
        var layers = new ToolStripMenuItem("Access &layers");
        AddApps(layers.DropDownItems, Dispatch.Apps.Where(app => app.IsAccessLayer), NewWindowItem);
        return (apps, layers);
    }

    /// <summary>An app's item under Apps or Access layers, a new window of it, with the app's key as it holds (AX-8.18 rule 6, <see cref="AppLaunchKeys.Current"/>, the user's file over the defaults) shown, which the base handles in every window; no key shown for an app the file took it from.</summary>
    private static ToolStripMenuItem NewWindowItem(App app)
    {
        var item = OpensApp(new ToolStripMenuItem(AxKitWindows.AppLabel(app), null, (_, _) => Start(app.Verb, null)), app.Verb);
        if (AppLaunchKeys.Of(app.Name) is { } key)
        {
            item.ShortcutKeyDisplayString = key.Text;
            CommandPalette.Keyed(item, BundleKeys.LaunchKey(key));
        }

        return item;
    }

    private void Fill()
    {
        _recentlyClosed.DropDownItems.Clear();
        var closed = RecentlyClosed.Load();
        for (var i = 0; i < closed.Count; i++)
        {
            var item = closed[i];
            if (Dispatch.ByName(item.App) is { } app)
            {
                _recentlyClosed.DropDownItems.Add(OpensApp(new ToolStripMenuItem(AxKitWindows.Label(i, RecentlyClosed.Title(item)), null, (_, _) => Start(app.Verb, item.Path.Length == 0 ? null : item.Path)), app.Verb));
            }
        }

        RecentMenu.NoneWhenEmpty(_recentlyClosed, "&Nothing recently closed");

        var windows = OpenWindows();
        var current = Current();
        FillWindows(_openWindows, AxKitWindows.Others(windows, current), current, "&No other open windows");
    }

    /// <summary>Starting an app is open, but an access layer runs its program as it opens (<see cref="App.RunsAProgram"/>): act (docs/axKit/mcp.md MC-3.1, app-kit.md AK-2.5).</summary>
    public static CommandMark OpenMark(string verb) => Dispatch.OfVerb(verb) is not { } app || app.RunsAProgram ? CommandMark.Act : CommandMark.Open;

    /// <summary>
    /// A menu item that opens an app (a new window, a recently closed one, Show in, axFile's Open with), marked by
    /// <see cref="OpenMark"/>, and withheld from axKit Tools when the app is sensitive (<see cref="App.Sensitive"/>;
    /// docs/axKit/mcp.md MC-6.5: a sensitive app is never opened by a tool, by a menu item no more than by axkit_open).
    /// Every item that opens an app is made through this.
    /// </summary>
    public static ToolStripMenuItem OpensApp(ToolStripMenuItem item, string verb)
    {
        CommandPalette.Marked(item, OpenMark(verb));
        // Security rule SR-5: axkit_open never opens a sensitive app.
        return Dispatch.Of(verb).Sensitive ? CommandPalette.NeverForAxKitTools(item, WithheldReason.SensitiveApp) : item;
    }

    private nint Current() => _owner.IsHandleCreated ? _owner.Handle : 0;

    private static void FillWindows(ToolStripMenuItem list, IReadOnlyList<AxKitWindow> windows, nint current, string none)
    {
        list.DropDownItems.Clear();
        for (var i = 0; i < windows.Count; i++)
        {
            var window = windows[i];
            list.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem(AxKitWindows.Label(i, window.Title), null, (_, _) => Activate(window.Handle))
            {
                Checked = window.Handle == current,
            }, CommandMark.Open));
        }

        RecentMenu.NoneWhenEmpty(list, none);
    }

    /// <summary>
    /// AX-9.8: the close command Alt+F4 sends, posted to every other axKit window and then to this one; each window
    /// closes as it does on Alt+F4 and asks there what it would ask then (unsaved changes, Claude working). In a test
    /// run the other windows are the run's own alone (<see cref="BundleWindows.Visible"/>): never the user's.
    /// </summary>
    private void CloseAll()
    {
        var current = Current();
        foreach (var window in AxKitWindows.Others(OpenWindows(), current))
        {
            PostMessage(window.Handle, WM_SYSCOMMAND, SC_CLOSE, 0);
        }

        if (current != 0)
        {
            PostMessage(current, WM_SYSCOMMAND, SC_CLOSE, 0);
        }
    }

    /// <summary>The visible windows of the bundle's processes, most recently used first; in a test run only the run's own (<see cref="BundleWindows.Visible"/>, the one place that lists them).</summary>
    public static IReadOnlyList<AxKitWindow> OpenWindows() => BundleWindows.Visible();

    /// <summary>Brings the window to the front, restored when it was minimized. Windows allows it because the user's own key in the foreground window asked.</summary>
    public static void Activate(nint handle)
    {
        if (IsIconic(handle))
        {
            ShowWindow(handle, SW_RESTORE);
        }

        SetForegroundWindow(handle);
    }

    /// <summary>
    /// The apps as menu items in the bundle's order, a separator before each new group (AX-9.2): every list
    /// of apps in the windows is made here (Apps and Access layers, axFile's Open with axKit apps and access layers), so that a new app of
    /// <see cref="Dispatch.Apps"/> is in all of them.
    /// </summary>
    public static void AddApps(ToolStripItemCollection items, IEnumerable<App> apps, Func<App, ToolStripMenuItem> item)
    {
        AppGroup? group = null;
        foreach (var app in apps)
        {
            if (group is { } last && last != app.Group)
            {
                items.Add(new ToolStripSeparator());
            }

            group = app.Group;
            items.Add(item(app));
        }
    }

    /// <summary>A new window of the app: this program file with the app's verb and, for a recently closed item, its path; a new process (B-2).</summary>
    public static void Start(string verb, string? path) => StartWith(verb, path is null ? [] : [path]);

    /// <summary>The app started with several arguments after its verb (axMedia's paths and --add, a viewer's --new); a new process, which may hand its paths to the app's open window and end (AppMessage).</summary>
    public static void StartWith(string verb, IReadOnlyList<string> arguments, bool forTool = false) => StartKept(verb, arguments, forTool)?.Dispose();

    /// <summary>
    /// As <see cref="StartWith"/>, with the started process handed back for a caller that keeps one window of its own
    /// and must know whether it still lives before its window exists (axHelp's conversation, docs/axHelp/SPEC.md
    /// HE-2.1); null when it could not be started. The caller disposes it. A start in a run through axKit Tools, or one
    /// <paramref name="forTool"/> names so (axkit_open's Open), tells the new process so, which judges its paths again
    /// before it opens them (<see cref="ToolDoor.JudgedAgainAtStart"/>).
    /// </summary>
    public static Process? StartKept(string verb, IReadOnlyList<string> arguments, bool forTool = false)
    {
        // The door of an app's start: in a run through axKit Tools the user was not asked about, only what axkit_open
        // starts without a question (ToolDoor.AppStart); the door says why, once.
        if (Environment.ProcessPath is not { } exe || ToolDoor.AppStart(verb, arguments) is not null)
        {
            return null;
        }

        var info = new ProcessStartInfo(exe) { UseShellExecute = false };
        // A new window of a test run joins the run; nothing else ever inherits its variables (security rule SR-35).
        AutomationEnvironment.PassTo(info);
        if (forTool || ToolScope.State != ToolRunState.Outside)
        {
            info.Environment[ToolDoor.ToolStartVariable] = "1";
        }
        info.ArgumentList.Add(verb);
        foreach (var argument in arguments)
        {
            info.ArgumentList.Add(argument);
        }

        // The mark of the window's opening at once, before the process exists; the new process is told, and plays the app's figure alone (AX-7.11a).
        // The variable is set or removed on every start, so that nothing a starter's own environment holds reaches the child.
        info.Environment.Remove(WindowOpening.MarkPlayedVariable);
        if (PlayMarkForStart(verb, arguments))
        {
            info.Environment[WindowOpening.MarkPlayedVariable] = "1";
        }

        try
        {
            // Outside call, program, axKit: starts another window of axKit from the axKit menu (Apps, Access layers), the Window menu (Show
            // current folder in, axFile's Open with axKit apps and access layers): this very program file with the app's verb and path; axHelp starts its conversation, an axChatCloud window, the same way, hidden as axHelp itself starts in the background only when the user turned on its setting Keep the conversation ready in the background, off at first (docs/axHelp/SPEC.md HE-2.7); and an open window starts the app an AI assistant opens with axkit_open (docs/axKit/mcp.md MC-6.5).
            return Process.Start(info);
        }
        catch (System.ComponentModel.Win32Exception ex)
        {
            // The program file blocked (a policy, an antivirus): logged, since the menu has closed and the caller is any window;
            // the verb and Windows' error number alone, since the exception's text names the program's path and its folder.
            // A caller that keeps the window says a line of its own (axPreview's Ctrl+E).
            Log.Error($"axKit {verb} could not be started: Windows error {ex.NativeErrorCode}");
            return null;
        }
    }

    /// <summary>
    /// Plays the mark of the opening sound for the start of an app that shows a window (<see cref="WindowOpening.AtStart"/>,
    /// the same question the new process asks, a hand-over to an open window asked here too), and says whether it did, so
    /// that the new process plays the app's figure alone. Not while the sounds are muted or Sound on opening a window is
    /// off, and not for an app whose own whole opening the user has put in the sounds folder (AX-7.12): that file is
    /// the mark and the figure in one, which the new process plays whole as before.
    /// </summary>
    private static bool PlayMarkForStart(string verb, IReadOnlyList<string> arguments)
    {
        if (Dispatch.OfVerb(verb) is not { } app || EventDoor.Muted || !Theme.WindowSoundOn(AppPaths.ThemeFile))
        {
            return false;
        }

        var handsOver = WindowOpening.MayHandOver(app, arguments) && AppMessage.NewestWindow(app.Name, OpenWindows) != 0;
        if (!WindowOpening.AtStart(app, arguments, handsOver))
        {
            return false;
        }

        if (WindowSounds.FigureOf(app.Name, app.Window) is { } figure && File.Exists(Path.Combine(AppPaths.SoundsFolder, figure.FileName + ".wav")))
        {
            return false;
        }

        EventDoor.WindowOpened(null, null);
        return true;
    }

    private const int SW_RESTORE = 9;
    private const nint SC_CLOSE = 0xF060;

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(nint hWnd, int cmd);
}
