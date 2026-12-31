using AxKit.Core;
using AxKit.Forms;
using AxTemplate.Core;

namespace AxTemplate;

/// <summary>
/// axTemplate's entry point inside axKit (docs/axKit/SPEC.md AX-1.7): <c>AxKit.exe template</c> calls <see cref="Run"/>, one
/// call into the bundle's <see cref="AppHost"/>. Two windows, each a start of its own (SPEC.md TP-1, TP-D8):
/// a plain start shows the browser, <see cref="BrowserForm"/>, and starts the launcher in the background when it
/// does not run yet (TP-1.1); <c>--launcher</c> is the launcher behind the hotkey, <see cref="LauncherForm"/>, one
/// copy at a time held by a named mutex as axClipboard's (TP-1.2): a second start of it hands "show" to the running
/// window and ends, or with <c>--hidden</c> just ends.
/// </summary>
public static class AxTemplateApp
{
    public static readonly string Name = Dispatch.Of(Dispatch.AxTemplate).Name;

    /// <summary>The argument that starts the launcher and not the browser.</summary>
    public const string LauncherArgument = "--launcher";

    private const string HiddenArgument = "--hidden";

#if AXKIT_TEST_BUILD
    /// <summary>
    /// The window scripts' door to the search key with a selection taken (TP-1.2, TP-4.9): the launcher with these words
    /// as that selection, in its field and selected; a plain second start is the key with none. Taken only in a test run
    /// (<see cref="Requests"/>); any other start refuses it as an unknown argument. The three doors are compiled into the
    /// Test build alone (docs/axKit/test-build.json): every start of Release refuses them.
    /// </summary>
    public const string SearchRequest = "--search";

    /// <summary>
    /// The window scripts' door to Replace at once (TP-1.2): these words as the text in hand, which, taken from no
    /// program, has no place to be put in, so a match is never pasted. Taken only in a test run (<see cref="Requests"/>).
    /// </summary>
    public const string ReplaceRequest = "--replace";

    /// <summary>
    /// The window scripts' door to New template from the selected text or word (TP-4.11): the window of the form of a
    /// new template with these words as its Text, made as the launcher makes it (<see cref="BrowserForm.ReadForQuickAdd"/>,
    /// then a <see cref="BrowserForm"/> with the <see cref="QuickAdd"/>), as the first window of a start of its own, since
    /// the launcher's process answers a script through its launcher's window alone. Nothing to give the front back to.
    /// Taken only in a test run (<see cref="Requests"/>).
    /// </summary>
    public const string NewRequest = "--new";

    /// <summary>
    /// Whether <see cref="SearchRequest"/>, <see cref="ReplaceRequest"/> and <see cref="NewRequest"/> are taken, as an argument and as a second
    /// start's hand-over: in a test run (<see cref="AutomationEnvironment.TestSwitchesTaken"/>; a test run is the
    /// condition under which the hotkey window registers no default key), so that no program of the user's session can
    /// make the launcher act on words of its choosing.
    /// </summary>
    public static bool Requests => AutomationEnvironment.TestSwitchesTaken;
#endif

    public const string Usage = """
        Usage: axKit template [--launcher | --hidden]
               axTemplate            the same, as the installed console command

          (nothing)          the browser, where templates are made and changed; the launcher is started with it
          --launcher         the launcher's search field, in front; it then keeps running and its hotkey brings it back
          --hidden           the launcher running with its window hidden until the hotkey, as at sign-in
          --help, --version  this text, or the version
        """;

    public static void Run(string[] args) =>
        AppHost.Run(Name, Name, Usage, args, arguments =>
        {
            var launcher = false;
            var hidden = false;
#if AXKIT_TEST_BUILD
            (string Kind, string Words)? request = null;
#endif
            var list = arguments.ToList();
            for (var i = 0; i < list.Count; i++)
            {
                var argument = list[i];
                if (argument == LauncherArgument)
                {
                    launcher = true;
                }
                else if (argument == HiddenArgument)
                {
                    hidden = true;
                }
#if AXKIT_TEST_BUILD
                else if (Requests && (argument == SearchRequest || argument == ReplaceRequest || argument == NewRequest) && i + 1 < list.Count && request is null)
                {
                    // TP-1.2: the words are the start's own, never a text taken from a program; a test run's alone.
                    request = (argument, list[++i]);
                }
#endif
                else
                {
                    AppHost.BadCommandLine(Name, $"Unknown argument {argument}.", Usage);
                    return null;
                }
            }

#if AXKIT_TEST_BUILD
            if (request is { Kind: NewRequest } asNew)
            {
                // TP-4.11 in a test run: the folder read before the window is made, as the launcher reads it, here on the
                // start's thread before any window exists; no launcher is started beside it.
                var newSettings = TemplateSettings.Load(TemplateSettings.DefaultPath, out var newError);
                return new BrowserForm(newSettings, newError, BrowserForm.ReadForQuickAdd(asNew.Words, 0));
            }

#endif

            // --hidden alone is the launcher too: the browser is never hidden, and the bundle's sign-in start writes
            // "<verb> --hidden" for every background app (AxKit.Core/SignInStart). A search or a replace is the
            // launcher's as well (a test run's of the Test build alone).
            var toLauncher = launcher || hidden;
#if AXKIT_TEST_BUILD
            toLauncher = toLauncher || request is not null;
            hidden = hidden && request is null;
#endif
            if (toLauncher)
            {
                // One launcher; the running one shows its field, unless this start only wanted it running. A running
                // one that does not answer is asked about (bundle AX-1.9).
                Func<nint, bool> handOver = running => hidden ? AppMessage.Answers(running) : AppMessage.SendTo(running, Name, AppMessage.Show, []);
#if AXKIT_TEST_BUILD
                if (request is { } asked)
                {
                    // A request goes with the "show".
                    handOver = running => AppMessage.SendTo(running, Name, AppMessage.Show, [asked.Kind, asked.Words]);
                }
#endif
                if (!AppHost.OneCopy(Name, "AxTemplateLauncher", Dispatch.AxTemplate, Name, hidden, handOver))
                {
                    return null;
                }

                var launcherSettings = TemplateSettings.Load(TemplateSettings.DefaultPath, out var launcherError);
                // As axOpen's (docs/axOpen/SPEC.md AS-1.1): the three keys registered before the window is made, the
                // two beside the search in the order of LauncherForm.ExtraHotkeys, so that a press waits for the window.
                HotkeyForm.RegisterAtStart(launcherSettings, [launcherSettings.ReplaceKey, launcherSettings.NewTemplateKey]);
#if AXKIT_TEST_BUILD
                return new LauncherForm(hidden, launcherSettings, launcherError, request);
#else
                return new LauncherForm(hidden, launcherSettings, launcherError);
#endif
            }

            // TP-1.1: the hotkey works from the first plain start on. The launcher's window is the one titled with
            // the app's name alone (HotkeyForm); the browser's title ends in it.
            if (HotkeyForm.FindRunning(Name) == 0)
            {
                WindowMenu.StartWith(Dispatch.AxTemplate, [HiddenArgument]);
            }

            var settings = TemplateSettings.Load(TemplateSettings.DefaultPath, out var settingsError);
            return new BrowserForm(settings, settingsError);
        });
}
