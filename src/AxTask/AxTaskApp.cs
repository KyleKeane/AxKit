using AxKit.Core;
using AxKit.Forms;
using AxTask.Core;

namespace AxTask;

/// <summary>
/// axTask's entry point inside axKit (docs/axKit/SPEC.md AX-1.7): <c>AxKit.exe task [&lt;folder&gt;]</c> calls
/// <see cref="Run"/>, one call into the bundle's <see cref="AppHost"/> with the one path of the command line, the
/// settings and <see cref="TaskForm"/>. With <see cref="Dispatch.TaskQuickAdd"/> alone (SPEC.md TK-10, axStart's key
/// from anywhere) the window is Add a task's form alone, in a start of its own that ends with it.
/// </summary>
public static class AxTaskApp
{
    public static readonly string Name = Dispatch.Of(Dispatch.AxTask).Name;

    public const string Usage = """
        Usage: axKit task [<folder or item> | --quick-add]
               axtask [<folder or item> | --quick-add]  the same, as the installed console command

          <folder or item>  the top folder of lists, or an item's .json file, opened in its list; without one, the
                            folder and the list of the last run
          --quick-add       the form Add a task alone, as axStart's key from anywhere opens it: a title, a list and the
                            dates; its end goes back to the program in front before it
          --help, --version this text, or the version
        """;

#if AXKIT_TEST_BUILD
    /// <summary>
    /// The window scripts' door to Add a task started with a selection (SPEC.md TK-10.2): after
    /// <see cref="Dispatch.TaskQuickAdd"/>, followed by words, the form comes up with them as the text selected in the
    /// program in front. The door reads nothing from any program (in a test run the start takes only from a window of the
    /// run's own program). Taken only in a test run (<see cref="AutomationEnvironment.TestSwitchesTaken"/>), as axStart's
    /// <c>--search-key</c>, and compiled into the Test build alone (docs/axKit/test-build.json): any other start, and
    /// every start of Release, is no start of Add a task and is refused as the command line it is.
    /// </summary>
    public const string SelectionRequest = "--selection";
#endif

    public static void Run(string[] args)
    {
        // Security rule SR-124: Every other app that holds a secret in memory asks Windows to leave the heap out of its crash report.
        // First, before AppHost.Run makes anything: the approval passphrase and a list action's hidden field (AX-11.14a).
        CrashReport.LeaveHeapOut();
        AppHost.Run(Name, Name, Usage, args, arguments =>
        {
#if AXKIT_TEST_BUILD
            if (arguments is [Dispatch.TaskQuickAdd] || (AutomationEnvironment.TestSwitchesTaken && arguments is [Dispatch.TaskQuickAdd, SelectionRequest, _]))
#else
            if (arguments is [Dispatch.TaskQuickAdd])
#endif
            {
                // TK-10.1: the program in front as the key was pressed, which gets the front back as the form ends; in a
                // test run only a window of the run's own program.
                var back = LaunchSelection.FrontToTakeFrom(shown: false);
                var quickSettings = TaskSettings.Load(TaskSettings.DefaultPath, out var quickError);
                // TK-10.2: the selection of that program, taken before this window is made, by the launch sequence's
                // take; in a test run of the Test build the door's words in its place.
#if AXKIT_TEST_BUILD
                var selection = arguments is [_, _, var words] ? words : LaunchSelection.Take(back);
#else
                var selection = LaunchSelection.Take(back);
#endif
                return new TaskForm(null, quickSettings, quickError, TaskForm.ReadForQuickAdd(quickSettings.TopFolder, back, selection));
            }

            if (!AppHost.OnePath(Name, "folder or item", Usage, arguments, out var path))
            {
                return null;
            }

            var settings = TaskSettings.Load(TaskSettings.DefaultPath, out var settingsError);
            return new TaskForm(path, settings, settingsError);
        });
    }
}
