using AxKit.Core;
using AxKit.Forms;
using AxStart.Core;

namespace AxStart;

/// <summary>
/// axStart's entry point inside axKit (docs/axKit/SPEC.md AX-1.7; SPEC.md AS-1.1, AS-1.2): <c>AxKit.exe start
/// [--hidden]</c> calls <see cref="Run"/>, one call into the bundle's <see cref="AppHost"/>. One axStart runs at a
/// time, held by a named mutex: a start while it runs hands "show" to its hidden window (<see cref="AppMessage"/>)
/// and ends, or with --hidden just ends; otherwise <see cref="StartForm"/> runs, hidden with --hidden.
/// </summary>
public static class AxStartApp
{
    public static readonly string Name = Dispatch.Of(Dispatch.AxStart).Name;

    public const string Usage = """
        Usage: axKit start [--hidden]
               axstart              the same, as the installed console command

          (nothing)         axStart's search field, in front; axStart then keeps running and its hotkey brings the field back
          --hidden          axStart running with its window hidden until the hotkey, as at sign-in
          --help, --version this text, or the version
        """;

#if AXKIT_TEST_BUILD
    /// <summary>
    /// The window scripts' door to Ctrl+Shift+Period, add a task (AS-4.4): what the key does, as if it were pressed,
    /// axTask's form Add a task started and nothing of axStart shown. Taken only in a test run (<see cref="Requests"/>);
    /// any other start refuses it as an unknown argument. The three doors are compiled into the Test build alone
    /// (docs/axKit/test-build.json): every start of Release refuses them.
    /// </summary>
    public const string AddTaskRequest = "--task-key";

    /// <summary>The window scripts' door to Ctrl+Shift+Slash, run an automation (AS-4.4), as <see cref="AddTaskRequest"/>.</summary>
    public const string AutomationRequest = "--automation-key";

    /// <summary>
    /// The window scripts' door to the search field's key with a selection taken (AS-4.5): followed by words, what the
    /// key does with them as the text selected in the program in front, the window shown with them in its field,
    /// selected whole. The door reads nothing from any program (a system-wide key cannot be pressed on
    /// the hidden desktop, and in a test run the key takes only from a window of the run's own program). Taken only in a test run (<see cref="Requests"/>).
    /// </summary>
    public const string SearchKeyRequest = "--search-key";

    /// <summary>
    /// Whether <see cref="AddTaskRequest"/>, <see cref="AutomationRequest"/> and <see cref="SearchKeyRequest"/> are
    /// taken, as an argument and as a second start's hand-over: in a test run
    /// (<see cref="AutomationEnvironment.TestSwitchesTaken"/>; a test run is the condition under which the hotkey window
    /// registers no default key), as axTemplate's doors are.
    /// </summary>
    public static bool Requests => AutomationEnvironment.TestSwitchesTaken;
#endif

    public static void Run(string[] args) =>
        AppHost.Run(Name, Name, Usage, args, arguments =>
        {
            var hidden = false;
#if AXKIT_TEST_BUILD
            string? request = null;
            string? words = null;
#endif
            for (var i = 0; i < arguments.Length; i++)
            {
                var argument = arguments[i];
                if (argument == "--hidden")
                {
                    hidden = true;
                }
#if AXKIT_TEST_BUILD
                else if (Requests && argument is AddTaskRequest or AutomationRequest && request is null)
                {
                    // AS-4.4 in a test run: the key's own work, with no window of axStart's shown by it.
                    request = argument;
                }
                else if (Requests && argument == SearchKeyRequest && request is null && i + 1 < arguments.Length)
                {
                    // AS-4.5 in a test run: the search field's key with these words as the selection taken.
                    request = argument;
                    words = arguments[++i];
                }
#endif
                else
                {
                    AppHost.BadCommandLine(Name, $"Unknown argument {argument}.", Usage);
                    return null;
                }
            }

            // AS-1.2: one axStart; the running one shows its field, unless this start only wanted it running. A
            // running one that does not answer is asked about (bundle AX-1.9).
            Func<nint, bool> handOver = running => hidden ? AppMessage.Answers(running) : AppMessage.SendTo(running, Name, AppMessage.Show, []);
#if AXKIT_TEST_BUILD
            // A request goes with the "show" to a running axStart, which does what the key does and shows nothing; a
            // first start with one runs hidden, and its key is pressed before the window is made.
            // A first start with the search key's words runs hidden too, and its window comes up with them once made.
            if (request is { } asked)
            {
                hidden = true;
                IReadOnlyList<string> lines = words is null ? [asked] : [asked, words];
                handOver = running => AppMessage.SendTo(running, Name, AppMessage.Show, lines);
            }
#endif
            if (!AppHost.OneCopy(Name, "AxStart", Dispatch.AxStart, Name, hidden, handOver))
            {
                return null;
            }

            var settings = StartSettings.Load(StartSettings.DefaultPath, out var settingsError);
            // AS-1.1: the keys registered before the window is made, the two of AS-4.4 in the order of
            // StartForm.ExtraHotkeys, so that a press while the window is made waits for it.
            HotkeyForm.RegisterAtStart(settings, [settings.AddTaskKey, settings.AutomationKey]);
#if AXKIT_TEST_BUILD
            if (request is AddTaskRequest or AutomationRequest)
            {
                // AS-4.4 in a test run: the key pressed before the window was ready, answered as a real press is.
                HotkeyForm.PressAtStart(request == AddTaskRequest ? 0 : 1);
            }

            return new StartForm(hidden, settings, settingsError, words);
#else
            return new StartForm(hidden, settings, settingsError);
#endif
        });
}
