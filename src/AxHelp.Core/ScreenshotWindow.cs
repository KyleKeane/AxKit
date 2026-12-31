using AxKit.Core;

namespace AxHelp.Core;

/// <summary>
/// Whether the screenshot key takes its picture (SPEC.md HE-3.1a): no picture of the window in front when it is a
/// window of axKit's own whose app is sensitive (<see cref="App.Sensitive"/>: axClipboard, axPass, axChatLocal) or whose app
/// cannot be told, and none when such a window of axKit's lies over the window in front inside the picture. A window of
/// another program is not judged, whatever it shows, and neither is a picture file the user gives (HE-3.3). The window
/// side reads the facts (<c>AxKit.Forms/WindowOwner.InPicture</c>, <c>BundleWindows.InPicture</c>), each window a
/// <see cref="SeenWindow"/> with its rectangle a <see cref="ScreenArea"/>; this decides on them.
/// </summary>
public static class ScreenshotWindow
{
    /// <summary>
    /// The part of the screen the picture copies, and whether it is the window in front's own rectangle: that rectangle
    /// kept to <paramref name="screen"/>, the screen the window is on, when the two meet; that whole screen when they do
    /// not (a window minimized or lying off its screen); <paramref name="primary"/>, the primary screen, when the window
    /// gives no rectangle (none, gone). When the picture is not the window's own rectangle it is a whole screen, and every
    /// window of axKit's on view is judged, not only those Windows lists above the window in front (HE-3.1a).
    /// </summary>
    public static (ScreenArea Picture, bool Own) PictureOf(ScreenArea? window, ScreenArea screen, ScreenArea primary)
    {
        if (window is not { } rectangle || rectangle.Right <= rectangle.Left || rectangle.Bottom <= rectangle.Top)
        {
            return (primary, false);
        }

        // Kept to the screen the window is on: a window dragged half off it gives a rectangle past the edge.
        var kept = new ScreenArea(Math.Max(rectangle.Left, screen.Left), Math.Max(rectangle.Top, screen.Top), Math.Min(rectangle.Right, screen.Right), Math.Min(rectangle.Bottom, screen.Bottom));
        return kept.Right > kept.Left && kept.Bottom > kept.Top ? (kept, true) : (screen, false);
    }

    // Security rule SR-87: axHelp's screenshot key takes no picture while a sensitive app's window is in front or over the window in front.
    /// <summary>
    /// Why no picture is taken, said as it is; null when it may be taken. <paramref name="front"/> is the window in front
    /// when it is axKit's, null for another program's window (not judged) or none; <paramref name="above"/> the windows of
    /// axKit's that Windows lists over it, top first, visible and not minimized; <paramref name="picture"/> the part of
    /// the screen the picture would copy. The window in front is refused for its app (<see cref="Sensitive"/>,
    /// <see cref="Untold"/>); a window over it is refused only where it meets the picture, or where Windows gives no
    /// rectangle of it, so that one hidden behind the window in front, or beside the picture, costs nothing.
    /// </summary>
    public static string? Refusal(SeenWindow? front, IReadOnlyList<SeenWindow> above, ScreenArea picture)
    {
        if (front is not null)
        {
            var (sensitive, told) = AppOf(front);
            if (sensitive is not null)
            {
                return Sensitive(sensitive.Name);
            }

            if (!told)
            {
                return Untold;
            }
        }

        foreach (var window in above.Where(window => window.Bounds is not { } bounds || bounds.Meets(picture)))
        {
            var (sensitive, told) = AppOf(window);
            if (sensitive is not null)
            {
                return InPicture(sensitive.Name);
            }

            if (!told)
            {
                return Untold;
            }
        }

        return null;
    }

    /// <summary>The sensitive app a window of axKit's belongs to, and whether its app is told: the bundle's one judgement, <see cref="SensitiveWindow.AppOf"/>.</summary>
    private static (App? Sensitive, bool Told) AppOf(SeenWindow window) => SensitiveWindow.AppOf(window);

    /// <summary>The refusal for the window in front of a sensitive app: the app named, and what axHelp does.</summary>
    public static string Sensitive(string app) => $"No screenshot: {app} is a sensitive app, and axHelp takes no picture of its windows";

    /// <summary>The refusal for a sensitive app's window over the window in front, inside the picture.</summary>
    public static string InPicture(string app) => $"No screenshot: a window of {app} is in the picture, and axHelp takes no picture of a sensitive app's windows";

    /// <summary>The refusal for a window of axKit's whose app neither its titles nor its command line tell.</summary>
    public const string Untold = "No screenshot: axHelp cannot tell which app of axKit this window belongs to";

    /// <summary>
    /// The refusal of a sensitive app's window as a Windows notification gives it (HE-3.1a, bundle AX-7.3e; the
    /// coordinator's decision of 2026-12-21, by the maintainer's standing word that private is the default): one fixed
    /// sentence without the app's name, since Windows keeps a notification with its time and "axPass in front at 14:02"
    /// would be a trail. The sentences with the name (<see cref="Sensitive"/>, <see cref="InPicture"/>) are said by
    /// axHelp's window when it is in front, and logged.
    /// </summary>
    public const string SensitiveNotified = "No screenshot: a sensitive app's window is in the picture";

    /// <summary>What a notification gives for <paramref name="refusal"/>, one of <see cref="Refusal"/>'s: <see cref="Untold"/> as it is, which names no sensitive app; every other, <see cref="SensitiveNotified"/>.</summary>
    public static string Notified(string refusal) => refusal == Untold ? Untold : SensitiveNotified;

    /// <summary>
    /// The words of a picture that could not be copied or written (HE-3.1b): one fixed sentence, since the key is pressed
    /// in another program and its words go out as a Windows notification that stays in the notification centre; the
    /// reason, whose text can name the working folder's path, goes to the log alone.
    /// </summary>
    public const string NotTaken = "The screenshot could not be taken";
}
