using AxKit.Core;

namespace AxKit.Forms;

/// <summary>
/// The launch sequence's taking of the selection (docs/axKit/framework.md FW-6.5; the maintainer's words of
/// 2026-12-21, "launch app by name grab selection if it exists, when app is launched put content in field and select
/// it, then play noise for app and event"), the same for every app that starts with it: axOpen's search field's key
/// (docs/axOpen/SPEC.md AS-4.5), axClipboard's hotkey (docs/axClipboard/SPEC.md CP-2.6), axHelp's conversation's hotkey
/// (docs/axHelp/SPEC.md HE-2.10), axList's Add a task (docs/axList/SPEC.md TK-10.2) and axTemplate's three keys
/// (docs/axTemplate/SPEC.md TP-4.9): the window that had the front noted before anything of axKit takes it
/// (<see cref="FrontToTakeFrom"/>), its selection read through the one take (<see cref="SelectionInFront"/>, SR-104) off
/// the window's thread, any failure no selection, and made the one line every app starts with
/// (<see cref="LaunchText.From"/>; axTemplate alone keeps the text whole with its place, <see cref="TakeInHandAsync"/>).
/// What follows is the window type's: a hotkey window's one call, <see cref="HotkeyForm.ShowWithSelection"/>, shows the
/// window with the line in its field selected whole after its opening; axHelp hands it to its conversation's field.
/// Moved from axOpen's window on its second use. The text is never logged.
/// </summary>
public static class LaunchSelection
{
    /// <summary>
    /// The window in front as the key was pressed, whose selection the start takes; 0 for none: while the app's window
    /// shows (<paramref name="shown"/>), so that a press then takes nothing of the app's own; when a window of this
    /// process is in front; and in a test run, a window that is not the run's own (<see cref="Takes"/>: its process
    /// carries the run's mark, <see cref="RunMembership.Reaches(int)"/>, and runs the run's program file), so that a run
    /// takes only from a window of its own processes. The read then takes only from the focused element in the window
    /// given here (<see cref="FocusedText.InWindow"/>), so that a focus in any other window gives nothing.
    /// </summary>
    public static nint FrontToTakeFrom(bool shown)
    {
        if (shown)
        {
            return 0;
        }

        var front = User32.GetForegroundWindow();
        User32.GetWindowThreadProcessId(front, out var owner);
        var testRun = AutomationEnvironment.Requested;
        // Security rule SR-104: The keys that take the text in hand.
        return Takes(owner == (uint)Environment.ProcessId, testRun, testRun && RunMembership.Reaches((int)owner), testRun ? ThisProgram.ImageOf(owner) : null, Environment.ProcessPath) ? front : 0;
    }

    /// <summary>
    /// Whether the window in front may be taken from: never one of this process (<paramref name="ofThisProcess"/>); in a
    /// test run (<paramref name="testRun"/>) only one of the run's own: its process carries the run's mark
    /// (<paramref name="frontOfRun"/>) and runs this very program file, the full paths <paramref name="frontProgram"/>
    /// and <paramref name="thisProgram"/> the same (<see cref="ThisProgram.SameFile"/>), none when either is unknown.
    /// Pure, tested.
    /// </summary>
    public static bool Takes(bool ofThisProcess, bool testRun, bool frontOfRun, string? frontProgram, string? thisProgram) =>
        !ofThisProcess && (!testRun || (frontOfRun && ThisProgram.SameFile(frontProgram, thisProgram)));

    /// <summary>
    /// <paramref name="window"/> itself outside a test run; in a test run the window only when it is the run's own, by
    /// the same rule as the take (<see cref="Takes"/>), else 0: the window axTemplate's Put in reads and pastes into
    /// (docs/axTemplate/SPEC.md TP-4.2), so that in a test run Put in reads nothing of another program's window either.
    /// </summary>
    public static nint WindowOfRun(nint window)
    {
        if (!AutomationEnvironment.Requested)
        {
            return window;
        }

        User32.GetWindowThreadProcessId(window, out var owner);
        // Security rule SR-104: The keys that take the text in hand.
        return Takes(owner == (uint)Environment.ProcessId, testRun: true, RunMembership.Reaches((int)owner), ThisProgram.ImageOf(owner), Environment.ProcessPath) ? window : 0;
    }

    /// <summary>
    /// The selection of <paramref name="front"/> as the line an app starts with, read on a thread of the pool, so that a
    /// window's thread goes on meanwhile; empty for none, for 0, and for any failure of the read.
    /// </summary>
    public static async Task<string> TakeAsync(nint front)
    {
        if (front == 0)
        {
            return string.Empty;
        }

        try
        {
            // Security rule SR-104: The keys that take the text in hand.
            return LaunchText.From(await Task.Run(() => SelectionInFront.Of(front)));
        }
        catch (Exception ex)
        {
            // Every failure of the read is no selection, and the app still comes up. The kind alone is logged.
            Log.Info("The selection could not be read: " + ex.GetType().Name);
            return string.Empty;
        }
    }

    /// <summary>
    /// The text in hand of <paramref name="front"/> whole, with its place in its field, for axTemplate's launcher, which
    /// pastes a template over it in that place after its one check (docs/axTemplate/SPEC.md TP-4.9, TP-4.10): the same
    /// take and refusals as <see cref="TakeAsync"/>, read on a thread of the pool, as <paramref name="taking"/> says (the
    /// selection alone for its search, the selection or the word at the caret for Replace at once and New template), with
    /// no bound of axKit's on the read, as the launcher's keys had before the take was shared (TP-4.9); null for none, for
    /// 0, and for any failure of the read. The line is the app's to make: its text keeps its lines, which the launcher
    /// says.
    /// </summary>
    public static async Task<(string Text, FocusedText.Place Where)?> TakeInHandAsync(nint front, TextInHand.Taking taking)
    {
        if (front == 0)
        {
            return null;
        }

        try
        {
            // Security rule SR-104: The keys that take the text in hand.
            return await Task.Run(() => SelectionInFront.InHand(front, taking, Timeout.Infinite));
        }
        catch (Exception ex)
        {
            // Every failure of the read is no text in hand. The kind alone is logged.
            Log.Info("The selection could not be read: " + ex.GetType().Name);
            return null;
        }
    }

    /// <summary>
    /// The same for a start whose window is not made yet (axList's Add a task, in a process of its own): the read waits
    /// here, on the start's thread, before any window exists, at most <see cref="SelectionInFront.ReadMs"/>.
    /// </summary>
    public static string Take(nint front)
    {
        if (front == 0)
        {
            return string.Empty;
        }

        try
        {
            // Security rule SR-104: The keys that take the text in hand.
            return LaunchText.From(SelectionInFront.Of(front));
        }
        catch (Exception ex)
        {
            // Every failure of the read is no selection, and the app still comes up. The kind alone is logged.
            Log.Info("The selection could not be read: " + ex.GetType().Name);
            return string.Empty;
        }
    }
}
