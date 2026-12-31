namespace AxKit.Core;

/// <summary>What a second start of a background app does about the first copy (<see cref="BackgroundStart.Decide"/>).</summary>
public enum SecondStart
{
    /// <summary>The first copy runs and answered, or this start may not ask: this process ends.</summary>
    End,

    /// <summary>The first copy holds the app's mutex and does not answer: the user is asked whether to end it and start again.</summary>
    Ask,

    /// <summary>A start with --hidden, and the copy holding the mutex did not answer: this start waits for the mutex to be let go (<see cref="BackgroundStart.LetGoWait"/>), then is the copy; else it ends.</summary>
    Wait,
}

/// <summary>
/// A background app that does not answer (docs/axKit/SPEC.md AX-1.9). axOpen, axClipboard and axHelp
/// run one copy each, hidden, held by a named mutex; a second start hands its wish to the first copy's window and
/// ends. When the first copy hangs, its hotkey is dead and a second start would otherwise do nothing, without a
/// word. Here are the decision, the question's words and the test of which processes are that copy; the window side is
/// <c>AxKit.Forms/AppHost.OneCopy</c>. Pure, tested in <c>tests/AxKit.Tests/BackgroundStartTests</c>.
/// </summary>
public static class BackgroundStart
{
    /// <summary>
    /// What the second start does. <paramref name="windowFound"/>: the first copy's window is there;
    /// <paramref name="answered"/>: it took the hand-over, or answered at all, in time. The copy answered: this start
    /// ends. A start with --hidden (the sign-in's, Windows' restart after an update, the first app opened after one),
    /// which only wants the app running, never asks: it waits for the mutex to be let go, since the copy that holds it
    /// may be ending (AX-13.4c). A start inside a test run that is not hidden never asks either and ends: nobody is
    /// there to answer. A window found and silent, and no window while the mutex is held (after the caller has waited
    /// for a copy that was still starting), both ask.
    /// </summary>
    public static SecondStart Decide(bool windowFound, bool answered, bool hidden, bool testRun)
    {
        if (windowFound && answered)
        {
            return SecondStart.End;
        }

        if (hidden)
        {
            return SecondStart.Wait;
        }

        return testRun ? SecondStart.End : SecondStart.Ask;
    }

    /// <summary>
    /// How long a start with --hidden waits for the mutex a copy that did not answer holds (docs/axKit/SPEC.md AX-1.9,
    /// AX-13.4c). After an update from the Store, Windows' restart and the first app opened both start the background
    /// apps hidden, and the old version's process may still be ending, or another copy of axKit (a development build,
    /// the GitHub install) may hold the same mutex and end soon after. A process lets go of its mutex as Windows ends
    /// it, within a second or two of being told to; ten seconds leave room for a slow computer at a sign-in, when many
    /// programs start at once, and are short enough that a start held by a copy that will not end does not linger.
    /// The three seconds of looking for the copy's window come before it.
    /// </summary>
    public static readonly TimeSpan LetGoWait = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Waits up to <paramref name="bound"/> for <paramref name="mutex"/> to be let go and takes it: true when it is now
    /// this thread's (let go in time, nobody held it, or its holder ended without letting go), false when it is still
    /// held. Never longer than the bound, so a mutex never let go cannot hang a start.
    /// </summary>
    public static bool TakeWhenLetGo(Mutex mutex, TimeSpan bound)
    {
        try
        {
            return mutex.WaitOne(bound);
        }
        catch (AbandonedMutexException)
        {
            // The holder ended without letting go (a process Windows ended for the update): the mutex is this thread's now.
            return true;
        }
    }

    /// <summary>The question, in a message box of Windows since no window of the app exists yet (AX-7.2); No is the default.</summary>
    public static string Question(string app) => $"{app} is running but does not answer. End it and start again?";

    /// <summary>What is said when Yes found nothing it may end, or the copy would not go: nothing was started.</summary>
    public static string NotEnded(string app) =>
        $"{app} could not be ended, so it was not started again. Sign out of Windows and in again, or end its AxKit.exe in Task Manager, then start {app}.";

    /// <summary>
    /// Whether a process's command line is the app's: its first argument after the program is the app's verb
    /// ("clipboard", "open", "help"), the case not minded. The caller has checked that the process runs this very
    /// program file; the name of a process alone is never enough, and every other app of the bundle runs the same
    /// file with another verb.
    /// </summary>
    public static bool IsCopyOf(string? commandLine, string verb) =>
        Dispatch.CommandLineWords(commandLine) is { Count: >= 2 } arguments && string.Equals(arguments[1], verb, StringComparison.OrdinalIgnoreCase);
}
