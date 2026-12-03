namespace AxKit.Core;

/// <summary>What a hotkey window does as another program comes to the front (<see cref="HotkeyWindow.WhenAnotherProgramIsInFront"/>).</summary>
public enum AnotherProgramInFront
{
    /// <summary>Nothing: the window is hidden already, or a notice of its own waits for the user.</summary>
    Nothing,

    /// <summary>The window hides, as the Start menu does (docs/axStart/SPEC.md AS-3.5).</summary>
    Hide,

    /// <summary>
    /// The window stays up, under the other program like any window, and that program is kept as the one to give the
    /// front back to and to paste into (a sensitive window whose door to axKit Tools is open: docs/axKit/mcp.md
    /// MC-4.6, docs/axClip/SPEC.md CP-6.4 and CP-D3).
    /// </summary>
    KeepUp,
}

/// <summary>
/// The decisions of the hotkey window (<c>AxKit.Forms/HotkeyForm</c>; docs/axStart/SPEC.md AS-3.5, docs/axKit/mcp.md
/// MC-4.6), pure so that they are tested by table: whether it hides when another program comes to the front, and
/// whether it lies on top of every program. The closing look at 322f76d5, M1: kept up while its door was open, axClip
/// stayed on top of every program, and AI help's picture of the program in front held axClip's list.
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
}
