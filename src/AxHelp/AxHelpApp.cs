using AxHelp.Core;
using AxKit.Core;
using AxKit.Forms;

namespace AxHelp;

/// <summary>
/// axHelp's entry point inside axKit (docs/axKit/SPEC.md AX-1.7; SPEC.md HE-1): <c>AxKit.exe help [--hidden |
/// &lt;picture&gt;]</c> calls <see cref="Run"/>, one call into the bundle's <see cref="AppHost"/>; <c>AxKit.exe describe</c>,
/// a former name's verb (<c>Dispatch.Former</c>, AX-1.1a), comes here too. One axHelp runs at a time, held by a
/// named mutex, as axStart: a start while it runs hands "show", or "open" with the picture file, to its hidden
/// window (<see cref="AppMessage"/>) and ends, or with --hidden just ends; otherwise <see cref="HelpForm"/> runs.
/// </summary>
public static class AxHelpApp
{
    public static readonly string Name = Dispatch.Of(Dispatch.AxHelp).Name;

    /// <summary>
    /// The title of axHelp's own window, by which a second start finds it (HE-1.2): not "axHelp", which is the
    /// conversation's (<see cref="HelpForm.ConversationTitle"/>), so that a start never hands its message to axChatCloud.
    /// </summary>
    public const string WindowTitle = "axHelp hotkeys";

    public const string Usage = """
        Usage: axKit help [--hidden | <picture>]
               axHelp               the same, as the installed console command

          (nothing)         axHelp's window, which says what its two hotkeys do; axHelp then keeps running in the background
          <picture>         that picture file put into the conversation (a .png, .jpg, .jpeg, .gif or .webp file)
          --hidden          axHelp running in the background until a hotkey, as at sign-in
          --help, --version this text, or the version
        """;

#if AXKIT_TEST_BUILD
    /// <summary>
    /// The window scripts' door to the conversation's hotkey with a selection taken (HE-2.10), as axStart's (AS-4.5):
    /// followed by words, a second start hands them to the running axHelp, which brings up its conversation with them in
    /// its message field, selected whole, not sent. The door reads nothing from any program (a system-wide key
    /// cannot be pressed on the hidden desktop, and in a test run the hotkey takes only from a window of the run's own program). Taken only in a test run
    /// (<see cref="Requests"/>), and compiled into the Test build alone (docs/axKit/test-build.json): any other start,
    /// and every start of Release, refuses it as an unknown argument.
    /// </summary>
    public const string SelectionRequest = "--selection";

    /// <summary>Whether <see cref="SelectionRequest"/> is taken: in a test run (<see cref="AutomationEnvironment.TestSwitchesTaken"/>), as axStart's doors are.</summary>
    public static bool Requests => AutomationEnvironment.TestSwitchesTaken;
#endif

    public static void Run(string[] args) =>
        AppHost.Run(Name, Name, Usage, args, arguments =>
        {
            var hidden = false;
            string? picture = null;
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
                else if (Requests && argument == SelectionRequest && words is null && i + 1 < arguments.Length)
                {
                    // HE-2.10 in a test run: the hotkey with these words as the selection taken, for a running axHelp.
                    words = arguments[++i];
                }
#endif
                else if (argument.StartsWith("--", StringComparison.Ordinal))
                {
                    AppHost.BadCommandLine(Name, $"Unknown argument {argument}.", Usage);
                    return null;
                }
                else if (picture is not null)
                {
                    AppHost.BadCommandLine(Name, $"{Name} takes one picture.", Usage);
                    return null;
                }
                else
                {
                    picture = Path.GetFullPath(argument);
                }
            }

            // HE-3.3: a file that is not a picture, or is gone, is refused here, before any window or hand-over.
            if (picture is not null && (hidden ? "--hidden and a picture do not go together." : PictureFile.Refusal(picture)) is { } refusal)
            {
                AppHost.BadCommandLine(Name, refusal, Usage);
                return null;
            }

            // One axHelp: the running one takes the picture or shows its window, unless this start only wanted it
            // running. A running one that does not answer is asked about (bundle AX-1.9).
            Func<nint, bool> handOver = running => picture is not null ? AppMessage.SendTo(running, Name, AppMessage.Open, [picture])
                : hidden ? AppMessage.Answers(running)
                : AppMessage.SendTo(running, Name, AppMessage.Show, []);
#if AXKIT_TEST_BUILD
            if (picture is null && words is { } taken)
            {
                // A test run's words go with the "show".
                handOver = running => AppMessage.SendTo(running, Name, AppMessage.Show, [SelectionRequest, taken]);
            }
#endif
            if (!AppHost.OneCopy(Name, "AxHelp", Dispatch.AxHelp, WindowTitle, hidden, handOver))
            {
                return null;
            }

            var settings = HelpSettings.Load(HelpSettings.DefaultPath, out var settingsError);
            // As axStart's (docs/axStart/SPEC.md AS-1.1): both keys registered before the window is made, the
            // screenshot's as HelpForm.ExtraHotkeys has it, so that a press waits for the window.
            HotkeyForm.RegisterAtStart(settings, [settings.ScreenshotKey]);
            return new HelpForm(hidden, settings, settingsError, picture);
        });
}
