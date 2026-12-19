namespace AxKit.Core;

/// <summary>
/// Which app of axKit a window of axKit's belongs to, as far as a sensitive app goes (bundle AX-11.13): the one
/// judgement axHelp's screenshot (docs/axHelp/SPEC.md HE-3.1a, <c>AxHelp.Core/ScreenshotWindow</c>) and axTemplate's
/// keys that take the text in hand (docs/axTemplate/SPEC.md TP-4.9) make of a <see cref="SeenWindow"/>, here on its
/// second use. The window side reads the facts (<c>AxKit.Forms/WindowOwner.InPicture</c>).
/// </summary>
public static class SensitiveWindow
{
    /// <summary>
    /// The sensitive app a window of axKit's belongs to, if any, and whether its app is told at all. Each title is read
    /// as axKit writes titles (<see cref="AxKitWindows.AppOf"/>), the window's own first and then its owners'; the
    /// command line as a start reads it (<see cref="Dispatch.AppOfCommandLine"/>). Any of them naming a sensitive app is
    /// enough. While the command line tells no app, any part of a title that is a sensitive app's name is enough too,
    /// since a name of the user's in a title ("axDown, notes" as a database's name) could otherwise pass a sensitive
    /// window off as another app's; with the command line told, the process's app stands, and a title can add a
    /// sensitive app, never take one away. Told is false when neither a title nor the command line names any app.
    /// </summary>
    public static (App? Sensitive, bool Told) AppOf(SeenWindow window)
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
}
