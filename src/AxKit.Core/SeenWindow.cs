namespace AxKit.Core;

/// <summary>A rectangle of the screen in its pixels, right and bottom outside it, as Windows gives a window's.</summary>
public readonly record struct ScreenArea(int Left, int Top, int Right, int Bottom)
{
    /// <summary>Whether the two share at least one pixel.</summary>
    public bool Meets(ScreenArea other) => Left < other.Right && other.Left < Right && Top < other.Bottom && other.Top < Bottom;
}

/// <summary>
/// A window of axKit's as axHelp's screenshot judges it (docs/axHelp/SPEC.md HE-3.1a), read by the window side
/// (<c>AxKit.Forms/WindowOwner.InPicture</c>) and judged by <c>AxHelp.Core/ScreenshotWindow</c> through
/// <see cref="SensitiveWindow"/>, which axTemplate's text in hand asks as well: its own title and its
/// owners' titles, the nearest owner first (a dialog's own title names no app, its owner's does), each without the
/// door's words of axKit Tools; the command line its process was started with, null when it could not be read; and
/// where it is on the screen, null when Windows does not give it (such a window counts as in the picture).
/// </summary>
public sealed record SeenWindow(IReadOnlyList<string> Titles, string? CommandLine, ScreenArea? Bounds);
