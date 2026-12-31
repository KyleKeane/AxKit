using AxKit.Core.Events;

namespace AxKit.Core;

/// <summary>
/// When a start plays the sound of a window opening (docs/axKit/SPEC.md AX-7.11a) before its window is made: as early
/// as the process knows a window will show, and never for a start that shows none. <c>AxKit.Forms/AppHost</c> asks
/// <see cref="AtStart"/> before it calls the app's window. A start that shows nothing plays nothing: one with
/// <see cref="Hidden"/> (at sign-in, a conversation kept ready in the background), and one that hands its paths to the
/// app's open window and ends (<see cref="MayHandOver"/>): there the window that takes them plays it as it comes to the
/// front. A hotkey window's start plays it where the one copy is settled (<c>AppHost.OneCopy</c>), since a second
/// start of a hotkey app hands over and ends. Pure, tested in <c>WindowOpeningTests</c>.
/// </summary>
public static class WindowOpening
{
    /// <summary>The argument of a start that runs in the background with no window shown (AX-1.9; <c>SignInStart</c>).</summary>
    public const string Hidden = "--hidden";

    /// <summary>
    /// The variable of the new process's own environment block (set to "1") by which an axKit window that starts an app
    /// says it has played the mark of the opening sound already, at once, before the process existed
    /// (<c>AxKit.Forms/WindowMenu.StartKept</c>): the new process plays the app's figure alone and removes the variable
    /// from its environment at its start. Never a guess by time. A start made any other way has none and plays both.
    /// </summary>
    public const string MarkPlayedVariable = "AXKIT_OPENING_MARK_PLAYED";

    /// <summary>The argument of axMedia and axRead for a window of its own while one is open (and of axTemplate's test-run door, TP-4.11).</summary>
    public const string New = "--new";

    /// <summary>
    /// Whether this start of an app that keeps one window (<see cref="App.KeepsOneWindow"/>) may hand its paths to the
    /// open window and end: a path is given and no <see cref="New"/>. Whether a window is open is the caller's to ask.
    /// </summary>
    public static bool MayHandOver(App app, IReadOnlyList<string> args) =>
        app.KeepsOneWindow && !args.Contains(New) && args.Any(argument => !argument.StartsWith("--", StringComparison.Ordinal));

    /// <summary>
    /// Whether the start plays the sound before its window is made: not with <see cref="Hidden"/>, not when it hands
    /// over (<paramref name="handsOver"/>: <see cref="MayHandOver"/> and the app has an open window), and not for a
    /// hotkey window, whose start plays it once it is the one copy (axOpen, axClipboard, axHelp, and axTemplate's launcher:
    /// any start of axTemplate with arguments but its test-run <see cref="New"/>).
    /// </summary>
    public static bool AtStart(App app, IReadOnlyList<string> args, bool handsOver)
    {
        if (args.Contains(Hidden) || handsOver || app.Window == WindowType.Hotkey)
        {
            return false;
        }

        return !(app.InBackground && args.Count > 0 && !args.Contains(New));
    }
}
