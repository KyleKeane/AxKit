using AxClipboard.Core;
using AxKit.Core;
using AxKit.Forms;

namespace AxClipboard;

/// <summary>
/// axClipboard's entry point inside axKit (docs/axKit/SPEC.md AX-1.7; SPEC.md CP-1.1): <c>AxKit.exe clipboard [--hidden]</c> calls
/// <see cref="Run"/>, one call into the bundle's <see cref="AppHost"/>. One axClipboard runs at a time, held by a named
/// mutex: a start while it runs hands "show" to its hidden window (<see cref="AppMessage"/>) and ends, or with
/// --hidden just ends; otherwise <see cref="ClipForm"/> runs, hidden with --hidden. As axOpen's (AS-1.2).
/// </summary>
public static class AxClipboardApp
{
    public static readonly string Name = Dispatch.Of(Dispatch.AxClipboard).Name;

    public const string Usage = """
        Usage: axKit clipboard [--hidden]
               axclipboard               the same, as the installed console command

          (nothing)         axClipboard's search field, in front; axClipboard then keeps running and its hotkey brings it back
          --hidden          axClipboard running with its window hidden until the hotkey, as at sign-in
          --help, --version this text, or the version
        """;

#if AXKIT_TEST_BUILD
    /// <summary>
    /// The window scripts' door to the hotkey with a selection taken (CP-2.6), as axOpen's (AS-4.5): followed by words,
    /// a second start hands them to the running axClipboard, which comes up with them as the text selected in the program in
    /// front, in its field, selected whole. The door reads nothing from any program (a system-wide key
    /// cannot be pressed on the hidden desktop, and in a test run the hotkey takes only from a window of the run's own program). Taken only in a test run
    /// (<see cref="Requests"/>), and compiled into the Test build alone (docs/axKit/test-build.json): any other start,
    /// and every start of Release, refuses it as an unknown argument.
    /// </summary>
    public const string SearchKeyRequest = "--search-key";

    /// <summary>Whether <see cref="SearchKeyRequest"/> is taken: in a test run (<see cref="AutomationEnvironment.TestSwitchesTaken"/>), as axOpen's doors are.</summary>
    public static bool Requests => AutomationEnvironment.TestSwitchesTaken;
#endif

    public static void Run(string[] args)
    {
        // Security rule SR-124: Every other app that holds a secret in memory asks Windows to leave the heap out of its crash report.
        // First, before AppHost.Run makes anything: the history in memory can hold passwords (AX-11.14a).
        CrashReport.LeaveHeapOut();
        AppHost.Run(Name, Name, Usage, args, arguments =>
        {
            var hidden = false;
#if AXKIT_TEST_BUILD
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
                else if (Requests && argument == SearchKeyRequest && words is null && i + 1 < arguments.Length)
                {
                    // CP-2.6 in a test run: the hotkey with these words as the selection taken, for a running axClipboard.
                    words = arguments[++i];
                }
#endif
                else
                {
                    AppHost.BadCommandLine(Name, $"Unknown argument {argument}.", Usage);
                    return null;
                }
            }

            // One axClipboard; the running one shows its field, unless this start only wanted it running. A running one
            // that does not answer is asked about (bundle AX-1.9).
            Func<nint, bool> handOver = running => hidden ? AppMessage.Answers(running) : AppMessage.SendTo(running, Name, AppMessage.Show, []);
#if AXKIT_TEST_BUILD
            if (words is { } taken)
            {
                // A test run's words go with the "show".
                handOver = running => AppMessage.SendTo(running, Name, AppMessage.Show, [SearchKeyRequest, taken]);
            }
#endif
            if (!AppHost.OneCopy(Name, "AxClipboard", Dispatch.AxClipboard, Name, hidden, handOver))
            {
                return null;
            }

            var settings = ClipSettings.Load(ClipSettings.DefaultPath, out var settingsError);
            // As axOpen's (AS-1.1): the hotkey registered before the window is made, so that a press waits for it.
            HotkeyForm.RegisterAtStart(settings, []);
            return new ClipForm(hidden, settings, settingsError);
        });
    }
}
