namespace AxAutomate.Core;

/// <summary>What the runner does at one look at the foreground while no window of the run is in front (<see cref="Front.At"/>).</summary>
public enum FrontMove
{
    /// <summary>Nothing: the look after next may find the window in front.</summary>
    Wait,

    /// <summary>The window is asked to activate itself, with the runner's leave (AllowSetForegroundWindow): enough whenever Windows grants the runner the foreground.</summary>
    Ask,

    /// <summary>The runner takes the foreground for the window itself, with one Alt key press.</summary>
    Take,
}

/// <summary>
/// The NVDA tier's rules of the foreground, pure (docs/axKit/automation.md, section 3). NVDA follows the
/// window in front and the keys go to it, so a window of the run must be in front before any key. A full pass once
/// failed 120 of 123 scripts with "no window of the run is in front": the desktop was in front as the pass began, and
/// Windows then lets no other program's window come forward on its own asking. So the runner asks first and, where
/// that is not enough, takes the foreground itself (<see cref="Run"/>, <c>Native.TakeForeground</c>); and when even
/// that fails for the first window of the whole run, the run stops with one line instead of failing every script.
/// </summary>
public static class Front
{
    /// <summary>How often the foreground is looked at before a step gives up, 100 ms apart: three seconds.</summary>
    public const int Looks = 30;

    /// <summary>
    /// What to do at a look that found no window of the run in front: ask at once, take at half a second and again
    /// at a second and a half, wait otherwise. Two takes at most per step: each is an Alt key press that reaches the
    /// window in front, the only key the runner ever sends while a window outside the run is in front.
    /// </summary>
    public static FrontMove At(int look) => look switch
    {
        0 => FrontMove.Ask,
        5 or 15 => FrontMove.Take,
        _ => FrontMove.Wait,
    };

    /// <summary>
    /// Whether the window in front is one a step may go on with. Before a key it is any window of the run
    /// (<paramref name="anyOfRunInFront"/>): a key may be meant for a window another one opened. Right after a
    /// start, a use or an adopt (<paramref name="own"/>) it is the window made current itself, when it shows
    /// (<paramref name="currentShows"/>): with another window of the run left in front, the keys of the steps that
    /// follow would go to that one. A current window that shows nothing (a background app started hidden) cannot
    /// come to the front, so any window of the run counts for it.
    /// </summary>
    public static bool Is(bool own, bool currentShows, bool currentInFront, bool anyOfRunInFront) =>
        own && currentShows ? currentInFront : anyOfRunInFront;

    /// <summary>What a start, a use or an adopt says when another window of the run stayed in front of the one made current.</summary>
    public const string AnotherOfTheRun =
        "another window of the run stayed in front after the window was asked to come forward and the runner took the foreground for it twice; no key is sent to the wrong window";

    /// <summary>
    /// Whether the whole run stops: a window that shows could not be brought to the front, and no window of the run
    /// has been in front yet, so every script after it would fail at its first key the same way. Once a window has
    /// been in front, a later failure is one step's (another program came up meanwhile), and the run goes on. A window
    /// that does not show (a background app started hidden) is never brought to the front and stops nothing.
    /// </summary>
    public static bool StopsRun(bool inFront, bool everInFront, bool windowShows) => !inFront && !everInFront && windowShows;

    /// <summary>
    /// After the step <c>away</c>: whether the window is brought back to the front. Only while it still shows a window;
    /// one that hid as it was left (a hotkey window) is not brought back, since taking the front for it would show it
    /// again, which the user's leaving it never does (with NVDA, where the user's own window got the front as it hid).
    /// </summary>
    public static bool BringsBackAfterAway(bool windowShows) => windowShows;

    /// <summary>
    /// The step <c>away</c> with NVDA: the window is left for a window of the runner's own process, which is another
    /// program in front of it; on the hidden desktop the channel's own window leaves it, and no foreground is taken.
    /// </summary>
    public static bool LeavesToRunnersWindow(bool nvda) => nvda;

    /// <summary>After the take of the step <c>away</c> with NVDA: the window was left when the runner's own process has the foreground.</summary>
    public static bool LeftForRunner(int foregroundProcess, int runnerProcess) => foregroundProcess == runnerProcess;

    /// <summary>The detail of the step <c>away</c> for a window that hid as it was left.</summary>
    public const string AwayHidden = "left; it hid as it was left, so it is not brought back";

    /// <summary>The one line a stopped run says; <paramref name="inFront"/> names the program whose window stayed in front.</summary>
    public static string CannotTake(string inFront) =>
        $"The NVDA tier could not bring its window to the front: the window in front stayed {inFront}'s, after the run's window asked for the foreground and the runner took it twice with an Alt key press. No other key was sent, and the run stops here: bring any window but the desktop to the front, or unlock the session, and start the pass again.";

    /// <summary>
    /// After a take: whether Escape is pressed, once the window says its menu bar is active (the Alt key's release
    /// reached it). Only while that very window is in front: never a key to a window outside the run.
    /// </summary>
    public static bool LeavesMenu(bool windowInFront, bool menuActive) => windowInFront && menuActive;
}
