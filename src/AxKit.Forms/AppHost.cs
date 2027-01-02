using AxKit.Core;
using AxKit.Core.Events;

namespace AxKit.Forms;

/// <summary>
/// Starts an app's window (docs/axKit/SPEC.md AX-1.7): the log, the crash handling, the start line in the log,
/// <c>--help</c> and <c>--version</c>, then the window the app makes from its arguments, and the exit line. Every
/// app's <c>Run</c> is one call into <see cref="Run"/>; what differs, the usage text and how the arguments become a
/// window, comes as parameters. The message boxes here are the only ones allowed in the bundle: no window exists
/// yet when they show (AX-7.2).
/// </summary>
public static class AppHost
{
    /// <param name="window">Makes the window from the arguments once <c>--help</c> and <c>--version</c> are answered; null when the app reported a bad command line itself (<see cref="BadCommandLine"/>).</param>
    public static void Run(string name, string logName, string usage, string[] args, Func<string[], Form?> window)
    {
        StartTimes.Mark(StartStage.Host);
        Log.UseApp(logName);

        // An exception in a UI handler is logged and reported instead of silently ending the process.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => ReportCrash(name, e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            Log.Error("Unhandled exception on a background thread", e.ExceptionObject as Exception);

        // The program path tells a development build from the installed one when both write to the same log.
        // Security rule SR-95: A start's --message text is written in the log as its length alone.
        // It may be a stranger's words from GitHub, and the log's tail goes into reports.
        // Security rule SR-96: A sensitive app's start line in the log counts its arguments and writes none of them.
        // A sensitive app's arguments by their count alone (MC-4.6): they can name the database it opens.
        Log.Info($"{name} {BundleInfo.Version} starting on .NET {Environment.Version} from {(Environment.ProcessPath is { } program ? LogNames.File(program) : "(unknown)")} as process {Environment.ProcessId}, arguments: {CommandLineText.ForStartLine(Dispatch.ByName(name)?.Sensitive == true, args)}");
        StartTimes.Mark(StartStage.Logged);

        if (args.Length == 1 && Dispatch.IsHelpFlag(args[0]))
        {
            MessageBox.Show(usage, name, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (args.Length == 1 && args[0] == "--version")
        {
            MessageBox.Show($"{name}, axKit {BundleInfo.Version}", name, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        OpeningAtStart(name, args);
        StartTimes.Mark(StartStage.Opening);
        try
        {
            // A background app registers its keys in here, before it makes its window (HotkeyForm.RegisterAtStart,
            // marked "key"; docs/axOpen/SPEC.md AS-1.1).
            if (window(args) is not { } form)
            {
                return;
            }

            StartTimes.Mark(StartStage.Made);
            MarkStart(form);
            Application.Run(form);
        }
        finally
        {
            // AS-1.1: no key stays registered by a start whose window was never made or whose making threw.
            HotkeyForm.LetGoOfStartKeys();
        }

        Log.Info($"{name} exiting");
    }

    /// <summary>
    /// The rest of the start's marks (AX-1.7b): the window's Load and Shown, then the first idle of the message loop,
    /// which writes the log's one line of the start's times. A hidden window passes neither Load nor Shown; its line
    /// has a dash there.
    /// </summary>
    private static void MarkStart(Form form)
    {
        form.Load += (_, _) => StartTimes.Mark(StartStage.Loaded);
        form.Shown += (_, _) => StartTimes.Mark(StartStage.Shown);
        EventHandler? idle = null;
        idle = (_, _) =>
        {
            Application.Idle -= idle;
            StartTimes.Mark(StartStage.Idle);
            using var process = System.Diagnostics.Process.GetCurrentProcess();
            Log.Info(StartTimes.Line(
                StartTimes.Since(process.StartTime.ToUniversalTime()),
                System.Runtime.JitInfo.GetCompilationTime().TotalMilliseconds,
                System.Runtime.JitInfo.GetCompiledMethodCount(),
                AppDomain.CurrentDomain.GetAssemblies().Length));
        };
        Application.Idle += idle;
    }

    /// <summary>
    /// The sound of a window opening (docs/axKit/SPEC.md AX-7.11a), at a start that will show a window, before the
    /// window is made: the first thing the user hears of the start, so that the wait for the window is known for what it
    /// is. When is <see cref="WindowOpening.AtStart"/>'s; a hotkey window's start plays it in <see cref="OneCopy"/>.
    /// Not while the theme file's switch is off (TH-6.8). The log says how long after the process started it was asked
    /// for, the measure of how early it comes.
    /// </summary>
    private static void OpeningAtStart(string name, string[] args)
    {
        // The starter's word that it played the mark already (WindowMenu.StartKept); taken out of the environment at once, so that no program started from here inherits it.
        var markPlayed = Environment.GetEnvironmentVariable(WindowOpening.MarkPlayedVariable) == "1";
        Environment.SetEnvironmentVariable(WindowOpening.MarkPlayedVariable, null);
        if (Dispatch.ByName(name) is not { } app)
        {
            return;
        }

        var handsOver = WindowOpening.MayHandOver(app, args) && AppMessage.NewestWindow(name, WindowMenu.OpenWindows) != 0;
        if (WindowOpening.AtStart(app, args, handsOver))
        {
            PlayOpening(app.Name, app.Window, markPlayed);
        }
    }

    /// <summary>The opening of a window of <paramref name="app"/> at a start, where the switch is on, and the log's line of how long after the process started it came.</summary>
    private static void PlayOpening(string app, WindowType? type, bool markPlayed = false)
    {
        if (!Theme.WindowSoundOn(AppPaths.ThemeFile))
        {
            return;
        }

        EventDoor.WindowOpenedAtStart(app, type, markPlayed);
        using var process = System.Diagnostics.Process.GetCurrentProcess();
        Log.Info($"The sound of the window opening handed to the sound device {(DateTime.Now - process.StartTime).TotalMilliseconds:0} ms after the process started");
    }

    /// <summary>The mutex of a background app, held for the life of the process, so that a second start finds the first.</summary>
    private static Mutex? _one;

    /// <summary>
    /// Whether this process is the one process of a background app (axOpen, axClipboard, axHelp; from their three copies):
    /// the app's mutex (<see cref="AppPaths.OneAtATime"/>, a test run's apart from the
    /// user's) taken and kept when free. False when another process holds it: the caller hands over to that one's
    /// window and ends.
    /// </summary>
    public static bool FirstInstance(string app)
    {
        _one = new Mutex(initiallyOwned: true, AppPaths.OneAtATime(app), out var first);
        if (!first)
        {
            _one.Dispose();
            _one = null;
        }

        return first;
    }

    /// <summary>
    /// The start of a background app that runs one copy (axOpen, axClipboard, axHelp; docs/axKit/SPEC.md AX-1.9).
    /// True when this process is that copy and goes on to make its window. Otherwise the first
    /// copy's window is looked for by <paramref name="title"/> (for three seconds, since a copy that is still
    /// starting has none yet) and <paramref name="handOver"/> gives it this start's wish and says whether it took
    /// it; this process then ends (false), unless the first copy did not answer and the user, asked in a message box
    /// whose default is No, has it ended: then every process of this very program file started with
    /// <paramref name="verb"/> is ended, and this process is the copy (true). The decision and the words are
    /// <see cref="BackgroundStart"/>'s. With --hidden and in a test run nothing is asked; a start with --hidden whose
    /// copy did not answer waits for the mutex to be let go and is the copy when it is (<see cref="TakeWhenLetGo"/>).
    /// </summary>
    /// <param name="handOver">Given the first copy's window: hands over what this start wants (or only asks whether it answers) and returns whether it answered.</param>
    public static bool OneCopy(string name, string app, string verb, string title, bool hidden, Func<nint, bool> handOver)
    {
        if (FirstInstance(app))
        {
            // AX-7.11a: the one copy, and a window to show unless hidden: the hotkey window's opening, before it is made.
            OpeningOfOneCopy(name, hidden);
            return true;
        }

        nint running = 0;
        for (var tries = 0; tries < 30 && (running = HotkeyForm.FindRunning(title)) == 0; tries++)
        {
            Thread.Sleep(100);
        }

        var answered = running != 0 && handOver(running);
        var decision = BackgroundStart.Decide(running != 0, answered, hidden, AutomationEnvironment.Home is not null);
        if (decision == SecondStart.Wait)
        {
            return TakeWhenLetGo(name, app);
        }

        if (decision == SecondStart.End)
        {
            if (!answered)
            {
                Log.Info($"{name} is running and did not answer; this start ends without asking");
            }

            return false;
        }

        Log.Info($"{name} is running and did not answer; asking whether to end it");
        if (MessageBox.Show(BackgroundStart.Question(name), name, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
        {
            return false;
        }

        var ended = EndCopies(verb);
        Log.Info($"{name}: ended {ended} process(es) that did not answer");
        // The mutex goes with the last process that held it; a moment may pass.
        for (var tries = 0; tries < 30; tries++)
        {
            if (FirstInstance(app))
            {
                OpeningOfOneCopy(name, hidden);
                return true;
            }

            Thread.Sleep(100);
        }

        MessageBox.Show(BackgroundStart.NotEnded(name), name, MessageBoxButtons.OK, MessageBoxIcon.Error);
        return false;
    }

    /// <summary>
    /// A start with --hidden whose copy did not answer (AX-1.9, AX-13.4c): waits for the app's mutex to be let go, up to
    /// <see cref="BackgroundStart.LetGoWait"/>, and is the copy when it was (true); else it ends (false), holding no key
    /// either way until this returns. The log says which, so that a log after an update tells the road. Hidden, so
    /// no opening is played.
    /// </summary>
    private static bool TakeWhenLetGo(string name, string app)
    {
        var mutex = new Mutex(initiallyOwned: false, AppPaths.OneAtATime(app));
        var clock = System.Diagnostics.Stopwatch.StartNew();
        if (BackgroundStart.TakeWhenLetGo(mutex, BackgroundStart.LetGoWait))
        {
            _one = mutex;
            Log.Info($"{name}: a hidden start found another copy holding its place and waited {clock.ElapsedMilliseconds} ms for it to end; this start is the copy now and registers its keys");
            return true;
        }

        mutex.Dispose();
        Log.Info($"{name}: a hidden start waited {BackgroundStart.LetGoWait.TotalSeconds:0} seconds for the copy holding its place to end; it did not, so this start ends without its keys");
        return false;
    }

    /// <summary>
    /// The opening of a hotkey window at its start (AX-7.11a), once this process is the one copy: none for a start
    /// with --hidden, which shows nothing; a second start that hands over plays none either, the running window
    /// playing it as it shows (<see cref="HotkeyForm"/>). The window's first showing takes it, so that it is heard once.
    /// The figure is the app's hotkey window's (axTemplate's launcher, not its browser).
    /// </summary>
    private static void OpeningOfOneCopy(string name, bool hidden)
    {
        if (!hidden)
        {
            PlayOpening(name, WindowType.Hotkey);
        }
    }

    /// <summary>
    /// Ends the other processes of this very program file whose command line names <paramref name="verb"/>, in this
    /// Windows session, and returns how many: never a process by its name alone, never another app of the bundle,
    /// never another program (AX-1.9).
    /// </summary>
    private static int EndCopies(string verb)
    {
        var ended = 0;
        // The processes of this very program file come from the one place that finds other processes (BundleWindows).
        foreach (var id in BundleWindows.OtherProcesses())
        {
            if (!BackgroundStart.IsCopyOf(ThisProgram.CommandLineOf((uint)id), verb))
            {
                continue;
            }

            try
            {
                using var process = System.Diagnostics.Process.GetProcessById(id);
                // The image path again, on the process object that is ended: an id can be given to another process meanwhile.
                // Security rule SR-136: A start that ends its app's other copy ends only processes of this very program file.
                if (!string.Equals(process.MainModule?.FileName, Environment.ProcessPath, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                process.Kill();
                process.WaitForExit(3000);
                ended++;
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException)
            {
                // Gone already, or not ours to end: the mutex tells whether the start can go on.
                Log.Info("A process that did not answer could not be ended: " + ex.Message);
            }
        }

        return ended;
    }

    /// <summary>
    /// The one path an app takes on its command line (a file, a folder): the full path, or null for none. False,
    /// with the command line reported, when there is more than one argument or an option the app does not know.
    /// </summary>
    public static bool OnePath(string name, string what, string usage, string[] args, out string? path)
    {
        path = null;
        if (args.Length > 1 || (args.Length == 1 && args[0].StartsWith("--", StringComparison.Ordinal)))
        {
            BadCommandLine(name, args.Length > 1 ? $"{name} opens one {what}." : $"Unknown option {args[0]}.", usage);
            return false;
        }

        path = args.Length == 1 ? Path.GetFullPath(args[0]) : null;
        return true;
    }

    /// <summary>A command line the app cannot start on: logged (a sensitive app's without the message, which can repeat the arguments) and shown, with the usage text when there is one.</summary>
    public static void BadCommandLine(string name, string message, string? usage)
    {
        Log.Error("Bad command line: " + CommandLineText.ForBadLine(Dispatch.ByName(name)?.Sensitive == true, message));
        MessageBox.Show(usage is null ? message : message + "\n\n" + usage, name, MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    /// <summary>The report goes into the window as a notice; a message box only when there is no window to put it in.</summary>
    private static void ReportCrash(string name, Exception exception)
    {
        Log.Error("Unhandled exception", exception);
        var message = $"{name} hit an unexpected error and will keep running if it can.\n\n{exception.GetType().Name}: {exception.Message}\n\nDetails were written to {Log.FilePath}";
        var window = Application.OpenForms.OfType<AxKitForm>().FirstOrDefault();
        if (window is { IsDisposed: false, IsHandleCreated: true })
        {
            try
            {
                window.ShowError("Unexpected error", message);
                return;
            }
            catch (Exception ex)
            {
                Log.Error("The error could not be shown in the window", ex);
            }
        }

        MessageBox.Show(message, $"{name} error", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
