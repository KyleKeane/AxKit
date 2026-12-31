using System.Runtime.InteropServices;
using AxCalc;
using AxChatCloud;
using AxClipboard;
using AxDown;
using AxFile;
using AxJSON;
using AxKit.Core;
using AxMedia;
using AxPass;
using AxRead;
using AxProcess;
using AxOpen;
using AxList;
using AxTerminal;
using AxMCP;
using AxHelp;
using AxWorkflow;
using AxTemplate;
using AxChatLocal;

namespace axKit;

/// <summary>
/// The one entry point of the bundle (docs/axKit/SPEC.md AX-1). It decides which app the command line means and hands
/// the rest of the arguments to that app's <c>Run</c>; everything after, including the crash handling and the log,
/// belongs to the app. A message box is used only here, where no window exists yet.
/// </summary>
internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        // AX-1.7b: the first mark of the start's times; what came before it is Windows and the runtime.
        StartTimes.Mark(StartStage.Main);
        // The former verb `ask`, the permission relay retired on 2026-12-16 (docs/axChatCloud/stream-mode.md SM-7.3):
        // a window of 6.0.0 that outlived an update in place can still name this program file as Claude Code's
        // permission tool. It ends at once and without a word, since a message box here would be a window nobody
        // asked for; Claude Code then finds no tool, and nothing is allowed. It goes when no copy of 6.0.0 can still
        // be running: with 7.0.
        if (args is ["ask", ..])
        {
            Environment.ExitCode = 1;
            return;
        }

        Start(args);
    }

    /// <summary>Every start: the Open with links, a test run's variables, then the app the command line means.</summary>
    private static void Start(string[] args)
    {
        if (StartedAsOpenWithLink(args))
        {
            return;
        }

        // First of all: a test run's variables read and taken out of the environment, so that nothing this process
        // starts inherits them (security rule SR-35).
        AutomationEnvironment.Capture();
        // A process of a test run takes the run's mark before any window exists: the windows of a run list, message
        // and close only each other, never the user's own (RunMembership). Nothing outside a run.
        RunMembership.Join();
        // Security rule SR-45: Every program axKit starts is named by its full path.
        // And the current folder kept out of every program search by bare name, in this process and in the shells and
        // programs it starts.
        SystemPrograms.KeepCurrentFolderOffSearches();
        // The folders of Axit, the bundle's name up to 4.0.0, taken over before anything reads a setting (AX-5.4).
        AppPaths.TakeOverOldFolders();
        // What the user keeps, moved into Documents\axKit by the first start of a version that keeps it there (AX-5.11).
        AppPaths.TakeOverUserFolders();
        // axKit Tools' switches (docs/axKit/mcp.md MC-6.1): an entry no door is read from is taken out of the file by
        // the first start that meets one, before any window or the broker reads a door. A file without one is read
        // and not written, and nothing is thrown here, where no app's handling of a failure runs yet.
        AxKit.Core.Mcp.McpAccess.OnlyStandardAtStart();
        // The user's own app keys (AX-8.18 rule 6), read once before any window exists, so that every menu, F1 text
        // and key of this process has the same table; a refused entry is a line of axKit.log.
        AxKit.Forms.BundleKeys.LoadAppKeys();
        ApplicationConfiguration.Initialize();
        // AX-7.7: the windows are light or dark as Windows is; a high contrast theme takes over as it always has.
        Application.SetColorMode(SystemColorMode.System);
        DeleteOldProgramFiles();
        StartTimes.Mark(StartStage.Prepared);

        // The Store's copy (AX-13.2): started through one of the package's console commands (axDown.exe, whose path
        // is the command line's first word) or from one of its entries, that app is the verb when the command line
        // carries none.
        if (PackageIdentity.IsPackaged)
        {
            args = Dispatch.WithApplicationVerb(args, PackageIdentity.ApplicationId, PackageIdentity.CommandLineProgram);
        }
        var launch = Dispatch.Decide(args);
        if (launch.Error is not null)
        {
            MessageBox.Show(launch.Error + "\n\n" + Dispatch.Usage, "axKit", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        if (Runs.TryGetValue(launch.App, out var run))
        {
            // A window a run through axKit Tools started judges its paths again where it opens them: a place made a
            // link meanwhile is refused, and the process ends with the reason in the log.
            if (ToolDoor.JudgedAgainAtStart(launch.Arguments) is not null)
            {
                return;
            }

            StartBackgroundApps(launch.App, launch.Arguments);
            // AX-1.6: the taskbar's id is the app's project name, AxKit.AxChatCloud and so on.
            SetAppId("AxKit." + Dispatch.Of(launch.App).Project);
            run(launch.Arguments);
        }
        else if (launch.App == Dispatch.Mcp)
        {
            // No window: MCP on standard input and output until the client closes it (docs/axKit/mcp.md MC-1.1).
            AxKit.Forms.McpBroker.Run();
        }
        else if (launch.App == Dispatch.Listing)
        {
            // No window: the apps for the installer, which reads standard output (AX-1.4). A program without a
            // console writes to the handle it was given; started from a console with nothing to catch it, nothing shows.
            using var output = new StreamWriter(Console.OpenStandardOutput(), new System.Text.UTF8Encoding(false));
            output.WriteLine(Dispatch.ListingJson());
        }
        else
        {
            // --help or --version for the bundle itself (AX-1.4).
            var text = launch.Arguments[0] == "--version" ? $"axKit {BundleInfo.Version}" : $"axKit {BundleInfo.Version}\n\n{Dispatch.Usage}";
            MessageBox.Show(text, "axKit", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    /// <summary>
    /// Every app's entry point by its verb (AX-1.7), one line per app of <see cref="Dispatch.Apps"/>; a new app adds
    /// its line here (tools/new-app.ps1 does), and <c>InventoryTests</c> fails on an app without one. Each line is a
    /// lambda and not the method itself: a delegate to <c>Run</c> would load every app's file at every start, a lambda
    /// loads the file of the app started and no other (AX-1.7b; measured 2026-12-20 with tools\start-time.ps1).
    /// </summary>
    private static readonly Dictionary<string, Action<string[]>> Runs = new()
    {
        [Dispatch.AxChatCloud] = arguments => AxChatCloudApp.Run(arguments),
        [Dispatch.AxDown] = arguments => AxDownApp.Run(arguments),
        [Dispatch.AxJSON] = arguments => AxJSONApp.Run(arguments),
        [Dispatch.AxTerminal] = arguments => AxTerminalApp.Run(arguments),
        [Dispatch.AxFile] = arguments => AxFileApp.Run(arguments),
        [Dispatch.AxMedia] = arguments => AxMediaApp.Run(arguments),
        [Dispatch.AxRead] = arguments => AxReadApp.Run(arguments),
        [Dispatch.AxOpen] = arguments => AxOpenApp.Run(arguments),
        [Dispatch.AxProcess] = arguments => AxProcessApp.Run(arguments),
        [Dispatch.AxList] = arguments => AxListApp.Run(arguments),
        [Dispatch.AxPass] = arguments => AxPassApp.Run(arguments),
        [Dispatch.AxCalc] = arguments => AxCalcApp.Run(arguments),
        [Dispatch.AxClipboard] = arguments => AxClipboardApp.Run(arguments),
        [Dispatch.AxMCP] = arguments => AxMCPApp.Run(arguments),
        [Dispatch.AxHelp] = arguments => AxHelpApp.Run(arguments),
        [Dispatch.AxWorkflow] = arguments => AxWorkflowApp.Run(arguments),
        [Dispatch.AxTemplate] = arguments => AxTemplateApp.Run(arguments),
        [Dispatch.AxChatLocal] = arguments => AxChatLocalApp.Run(arguments),
    };

    /// <summary>
    /// AX-2.3: Windows' Open with lists one program per program file, so the installer gives each app with file types a
    /// hard link of AxKit.exe under its own name (axDown.exe) for its ProgID. Started under such a name, the process
    /// starts AxKit.exe beside it with the same arguments and ends, so that every window runs as AxKit.exe: the hand-over
    /// to an open window, the window lists and axKit Tools tell this program by its path. The new process may take the
    /// foreground, which this one was given by the shell.
    /// </summary>
    private static bool StartedAsOpenWithLink(string[] args)
    {
        if (Environment.ProcessPath is not { } path
            || string.Equals(Path.GetFileName(path), "AxKit.exe", StringComparison.OrdinalIgnoreCase)
            || !File.Exists(Path.Combine(AppContext.BaseDirectory, "AxKit.exe")))
        {
            return false;
        }

        var start = new System.Diagnostics.ProcessStartInfo(Path.Combine(AppContext.BaseDirectory, "AxKit.exe"))
        {
            UseShellExecute = false,
            WorkingDirectory = Environment.CurrentDirectory,
        };
        foreach (var arg in args)
        {
            start.ArgumentList.Add(arg);
        }

        // Outside call, program, axKit: starts AxKit.exe itself with the same arguments when this process was started
        // under an app's hard-linked name from Windows' Open with (axDown.exe), so that every window runs as AxKit.exe
        // (AX-2.3).
        using var started = System.Diagnostics.Process.Start(start);
        if (started is not null)
        {
            // Security rule SR-116: Every right to the foreground axKit hands on goes to one process by its id.
            // The right to the foreground for that process alone, not for any program of the user's that asks
            // in the same moment (as ASFW_ANY would give it).
            AllowSetForegroundWindow(started.Id);
        }

        return true;
    }

    [DllImport("user32.dll")]
    private static extern bool AllowSetForegroundWindow(int processId);

    /// <summary>
    /// AX-13.4a, AX-13.4b: the Store's copy starts its background apps itself where Windows does not
    /// (<see cref="StoreFirstStart"/>, which holds the rules). The first start of any app after the install starts
    /// them all, hidden, since Windows runs the startup tasks only from the next sign-in. axTemplate's launcher has
    /// no startup task, so it is also started with the first start after an update, and whenever a startup task
    /// starts its app hidden, unless its own Start with Windows setting is off. The first start after an update also
    /// starts each app whose startup task Windows holds as on (AX-13.4c, <see cref="StartupTaskState"/>), for when
    /// Windows did not start it again itself; one Windows did start ends its second start by itself. A start that
    /// fails is left to the next of these.
    /// </summary>
    private static void StartBackgroundApps(string startedApp, IReadOnlyList<string> arguments)
    {
        if (!StoreFirstStart.Applies(PackageIdentity.IsPackaged, AutomationEnvironment.Requested) || Environment.ProcessPath is not { } path)
        {
            return;
        }

        // The marker is written before anything is started for a first start or an update; when it cannot be
        // written, neither is due, so that a folder that cannot be written never means several starts with every window.
        var marker = StoreFirstStart.Marker();
        if (marker != BundleInfo.Version && !StoreFirstStart.Mark(BundleInfo.Version))
        {
            marker = BundleInfo.Version;
        }

        var hidden = arguments.Contains("--hidden");
        var verbs = StoreFirstStart.ToStart(startedApp, hidden, marker, BundleInfo.Version, StartWithWindowsOff, StartupTaskState.HoldsOn);
        // The verbs alone, at the first start after the install or an update (AX-13.4c): with the background apps' own
        // starting lines, the log tells whether Windows' restart or this start brought one back after an update.
        if (marker != BundleInfo.Version)
        {
            Log.Info($"{(marker is null ? "First start after the install" : "First start after an update")}: background apps to start hidden: {(verbs.Count == 0 ? "none" : string.Join(", ", verbs))}");
        }

        if (verbs.Count == 0)
        {
            return;
        }

        if (hidden)
        {
            StartHidden(path, verbs);
            return;
        }

        // A window the user opened comes first (AX-13.4a; KyleKeane/AxKit-reports issue 15: otherwise a background app
        // would say nothing on its first start): a background app started before it is in front can take the
        // foreground as its hidden window is made and give it back to the window in front when it started, which was
        // not this one. Started once this window is in front, each gives the foreground back to it (HotkeyForm's rule,
        // AS-3.4).
        new Thread(() =>
        {
            for (var waited = 0; waited < 5000 && !OwnWindowInFront(); waited += 100)
            {
                Thread.Sleep(100);
            }

            StartHidden(path, verbs);
        }) { IsBackground = true, Name = "Background apps" }.Start();
    }

    /// <summary>Whether the window in front is this process's own.</summary>
    private static bool OwnWindowInFront()
    {
        AxKit.Forms.User32.GetWindowThreadProcessId(AxKit.Forms.User32.GetForegroundWindow(), out var owner);
        return owner == (uint)Environment.ProcessId;
    }



    private static void StartHidden(string path, IReadOnlyList<string> verbs)
    {
        foreach (var verb in verbs)
        {
            try
            {
                var start = new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = false };
                start.ArgumentList.Add(verb);
                start.ArgumentList.Add("--hidden");
                // Outside call, program, axKit: starts AxKit.exe itself as a background app (axOpen, axClipboard, axHelp,
                // axTemplate's launcher), hidden, at the first start of the Store's copy after its install; at the first
                // start after an update the launcher and each app whose startup task Windows holds as on; and the
                // launcher with the sign-in's startup tasks (AX-13.4a, AX-13.4b, AX-13.4c).
                using var started = System.Diagnostics.Process.Start(start);
            }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
            {
                // Windows starts it at the next sign-in, or the next of these starts does.
            }
        }
    }

    /// <summary>Whether the app's own settings file says its Start with Windows is off; a file that is not there or cannot be read does not.</summary>
    private static bool StartWithWindowsOff(App app)
    {
        try
        {
            var file = AppPaths.SettingsFile(app.Name);
            return File.Exists(file) && SignInStart.TurnedOff(File.ReadAllText(file));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>
    /// AX-2.8: an update installed in place renames the program file that was running to AxKit.old.exe, since a
    /// running file cannot be overwritten or deleted, and an app's Open with link the same way (axDown.old.exe). The next
    /// start removes them; one still running waits for the next. Only in the installation folder and only the names the
    /// installer makes: AxKit.exe run from a folder of downloads would otherwise delete
    /// another program's setup.old.exe.
    /// </summary>
    private static void DeleteOldProgramFiles()
    {
        // Security rule SR-117: At its start the program deletes old program files an update left behind only in the installation folder.
        if (!string.Equals(Path.GetFullPath(AppContext.BaseDirectory).TrimEnd('\\'), Path.GetFullPath(AppPaths.InstallFolder).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        try
        {
            var patterns = new[] { "AxKit.old*.exe" }.Concat(Dispatch.Apps.Where(app => app.OpenWith.Count > 0).Select(app => app.Name + ".old.*.exe"));
            foreach (var old in patterns.SelectMany(pattern => Directory.GetFiles(AppContext.BaseDirectory, pattern)).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                try
                {
                    File.Delete(old); // Data written, old-program-files: the program file an update left behind.
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

    /// <summary>AX-1.6: the taskbar groups windows by this id, so each app gets its own, set before any window exists.</summary>
    private static void SetAppId(string id)
    {
        try
        {
            SetCurrentProcessExplicitAppUserModelID(id);
        }
        catch (Exception)
        {
            // Cosmetic: the apps still run, grouped under one taskbar button.
        }
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SetCurrentProcessExplicitAppUserModelID(string appId);
}
