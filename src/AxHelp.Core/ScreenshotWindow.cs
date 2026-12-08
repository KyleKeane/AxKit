using AxKit.Core;

namespace AxHelp.Core;

/// <summary>
/// Whether the screenshot key takes its picture (SPEC.md HE-3.1a): no picture of the window in front when it is a
/// window of axKit's own whose app is sensitive (<see cref="App.Sensitive"/>: axClip, axPass, axChatLocal) or whose app
/// cannot be told, and none when such a window of axKit's lies over the window in front inside the picture. A window of
/// another program is not judged, whatever it shows, and neither is a picture file the user gives (HE-3.3). The window
/// side reads the facts (<c>AxKit.Forms/WindowOwner.InPicture</c>, <c>BundleWindows.InPicture</c>); this decides on them.
/// </summary>
public static class ScreenshotWindow
{
    /// <summary>A rectangle of the screen in its pixels, right and bottom outside it, as Windows gives a window's.</summary>
    public readonly record struct Area(int Left, int Top, int Right, int Bottom)
    {
        /// <summary>Whether the two share at least one pixel.</summary>
        public bool Meets(Area other) => Left < other.Right && other.Left < Right && Top < other.Bottom && other.Top < Bottom;
    }

    /// <summary>
    /// A window of axKit's as the picture's judgement reads it: its own title and its owners' titles, the nearest owner
    /// first (a dialog's own title names no app, its owner's does), each without the door's words of axKit Tools; the
    /// command line its process was started with, null when it could not be read; and where it is on the screen, null
    /// when Windows does not give it (such a window counts as in the picture).
    /// </summary>
    public sealed record Seen(IReadOnlyList<string> Titles, string? CommandLine, Area? Bounds);

    /// <summary>
    /// The part of the screen the picture copies, and whether it is the window in front's own rectangle: that rectangle
    /// kept to <paramref name="screen"/>, the screen the window is on, when the two meet; that whole screen when they do
    /// not (a window minimized or lying off its screen); <paramref name="primary"/>, the primary screen, when the window
    /// gives no rectangle (none, gone). When the picture is not the window's own rectangle it is a whole screen, and every
    /// window of axKit's on view is judged, not only those Windows lists above the window in front (HE-3.1a).
    /// </summary>
    public static (Area Picture, bool Own) PictureOf(Area? window, Area screen, Area primary)
    {
        if (window is not { } rectangle || rectangle.Right <= rectangle.Left || rectangle.Bottom <= rectangle.Top)
        {
            return (primary, false);
        }

        // Kept to the screen the window is on: a window dragged half off it gives a rectangle past the edge.
        var kept = new Area(Math.Max(rectangle.Left, screen.Left), Math.Max(rectangle.Top, screen.Top), Math.Min(rectangle.Right, screen.Right), Math.Min(rectangle.Bottom, screen.Bottom));
        return kept.Right > kept.Left && kept.Bottom > kept.Top ? (kept, true) : (screen, false);
    }

    /// <summary>
    /// Why no picture is taken, said as it is; null when it may be taken. <paramref name="front"/> is the window in front
    /// when it is axKit's, null for another program's window (not judged) or none; <paramref name="above"/> the windows of
    /// axKit's that Windows lists over it, top first, visible and not minimized; <paramref name="picture"/> the part of
    /// the screen the picture would copy. The window in front is refused for its app (<see cref="Sensitive"/>,
    /// <see cref="Untold"/>); a window over it is refused only where it meets the picture, or where Windows gives no
    /// rectangle of it, so that one hidden behind the window in front, or beside the picture, costs nothing.
    /// </summary>
    public static string? Refusal(Seen? front, IReadOnlyList<Seen> above, Area picture)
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

    /// <summary>
    /// The sensitive app a window of axKit's belongs to, if any, and whether its app is told at all. Each title is read
    /// as axKit writes titles (<see cref="AxKitWindows.AppOf"/>), the window's own first and then its owners'; the
    /// command line as a start reads it (<see cref="Dispatch.AppOfCommandLine"/>). Any of them naming a sensitive app is
    /// enough. While the command line tells no app, any part of a title that is a sensitive app's name is enough too,
    /// since a name of the user's in a title ("axDown, notes" as a database's name) could otherwise pass a sensitive
    /// window off as another app's; with the command line told, the process's app stands, and a title can add a
    /// sensitive app, never take one away. Told is false when neither a title nor the command line names any app.
    /// </summary>
    private static (App? Sensitive, bool Told) AppOf(Seen window)
    {
        var byTitles = window.Titles.Select(title => Dispatch.ByName(AxKitWindows.AppOf(title))).OfType<App>().ToList();
        var byCommandLine = Dispatch.AppOfCommandLine(window.CommandLine);
        var sensitive = byTitles.FirstOrDefault(app => app.Sensitive)
            ?? (byCommandLine is { Sensitive: true } ? byCommandLine : null)
            ?? (byCommandLine is null ? AnyPartSensitive(window.Titles) : null);
        return (sensitive, byTitles.Count > 0 || byCommandLine is not null);
    }

    /// <summary>The first sensitive app whose name is a whole part of one of the titles.</summary>
    private static App? AnyPartSensitive(IReadOnlyList<string> titles) =>
        titles.SelectMany(title => title.Split(AxKitWindows.Separator))
            .Select(part => Dispatch.ByName(part.Trim()))
            .FirstOrDefault(app => app is { Sensitive: true });

    /// <summary>The refusal for the window in front of a sensitive app: the app named, and what axHelp does.</summary>
    public static string Sensitive(string app) => $"No screenshot: {app} is a sensitive app, and axHelp takes no picture of its windows";

    /// <summary>The refusal for a sensitive app's window over the window in front, inside the picture.</summary>
    public static string InPicture(string app) => $"No screenshot: a window of {app} is in the picture, and axHelp takes no picture of a sensitive app's windows";

    /// <summary>The refusal for a window of axKit's whose app neither its titles nor its command line tell.</summary>
    public const string Untold = "No screenshot: axHelp cannot tell which app of axKit this window belongs to";
}
