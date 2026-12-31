namespace AxKit.Core;

/// <summary>What a hotkey window does as another program comes to the front (<see cref="HotkeyWindow.WhenAnotherProgramIsInFront"/>).</summary>
public enum AnotherProgramInFront
{
    /// <summary>Nothing: the window is hidden already, or a notice of its own waits for the user.</summary>
    Nothing,

    /// <summary>The window hides, as the Start menu does (docs/axOpen/SPEC.md AS-3.5).</summary>
    Hide,

    /// <summary>
    /// The window stays up, under the other program like any window, and that program is kept as the one to give the
    /// front back to and to paste into (a sensitive window whose door to axKit Tools is open: docs/axKit/mcp.md
    /// MC-4.6, docs/axClipboard/SPEC.md CP-6.4 and CP-D3).
    /// </summary>
    KeepUp,
}

/// <summary>
/// The decisions of the hotkey window (<c>AxKit.Forms/HotkeyForm</c>; docs/axOpen/SPEC.md AS-3.5, docs/axKit/mcp.md
/// MC-4.6, AS-1.1), pure so that they are tested by table: whether it hides when another program comes to the front,
/// whether it lies on top of every program, and which presses that came before the window was ready it answers. Kept up while its door is open, axClipboard would otherwise stay on top of every
/// program, and AI help's picture of the program in front would hold axClipboard's list.
/// </summary>
public static class HotkeyWindow
{
    /// <summary>
    /// What the window does as another program comes to the front: nothing while it is hidden; kept up while a
    /// sensitive window's door to axKit Tools is open (only the user's own hide closes that door); nothing while a
    /// notice of its own is open; else it hides. The window asks the foreground's owner after this (its own process
    /// and NVDA change nothing).
    /// </summary>
    public static AnotherProgramInFront WhenAnotherProgramIsInFront(bool visible, bool noticeOpen, bool doorOpen) =>
        !visible ? AnotherProgramInFront.Nothing
        : doorOpen ? AnotherProgramInFront.KeepUp
        : noticeOpen ? AnotherProgramInFront.Nothing
        : AnotherProgramInFront.Hide;

    /// <summary>
    /// Whether the window lies on top of every program: as the hotkey shows it, yes, as the Start menu does; while a
    /// sensitive window's door to axKit Tools is open, no, since it stays up then and another program the user goes to
    /// must lie over it, its screen picture included.
    /// </summary>
    public static bool OnTop(bool doorOpen) => !doorOpen;

    /// <summary>
    /// The presses of the window's keys that came before the window was ready (docs/axOpen/SPEC.md AS-1.1), each the
    /// id of its key in the order they came: what the window answers once it is ready, each key once, in the order it
    /// was first pressed, so that two presses of the window's own key are one showing and not a showing and a hide; and
    /// the window's own key (<paramref name="ownKey"/>) not at all when the start shows the window itself
    /// (<paramref name="startShows"/>: a start shown at once, or a key that is taken, whose notice shows it), where a
    /// press could only hide it again.
    /// </summary>
    public static IReadOnlyList<int> WaitedPresses(IReadOnlyList<int> pressed, int ownKey, bool startShows) =>
        [.. pressed.Distinct().Where(id => !(startShows && id == ownKey))];
}
