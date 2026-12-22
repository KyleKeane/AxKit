using AxKit.Core;

namespace AxKit.Forms;

/// <summary>
/// The launch sequence's taking of the selection (docs/axKit/framework.md FW-6.5; the maintainer's words of
/// 2026-12-21, "launch app by name grab selection if it exists, when app is launched put content in field and select
/// it, then play noise for app and event"), the same for every app that starts with it, axStart's search field's key
/// (docs/axStart/SPEC.md AS-4.5) and axTask's Add a task (docs/axTask/SPEC.md TK-10.2): the window that had the front
/// noted before anything of axKit takes it (<see cref="FrontToTakeFrom"/>), its selection read through the one take
/// (<see cref="SelectionInFront.Of"/>, SR-104) off the window's thread, any failure no selection, and made the one line
/// every app starts with (<see cref="LaunchText.From"/>). What follows is the app's: its window shown, the text put in
/// its first field by its one function and selected whole, its opening as with nothing taken. Moved from axStart's
/// window on its second use. The text is never logged.
/// </summary>
public static class LaunchSelection
{
    /// <summary>
    /// The window in front as the key was pressed, whose selection the start takes; 0 for none: while the app's window
    /// shows (<paramref name="shown"/>), so that a press then takes nothing of the app's own; when a window of this
    /// process is in front; and in a test run, whose hidden desktop has nothing of the user's to give and whose UI
    /// Automation would read the user's own window.
    /// </summary>
    public static nint FrontToTakeFrom(bool shown)
    {
        if (shown || AutomationEnvironment.Requested)
        {
            return 0;
        }

        var front = User32.GetForegroundWindow();
        User32.GetWindowThreadProcessId(front, out var owner);
        return owner == (uint)Environment.ProcessId ? 0 : front;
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
    /// The same for a start whose window is not made yet (axTask's Add a task, in a process of its own): the read waits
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
