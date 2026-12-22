namespace AxAutomate.Core;

/// <summary>
/// The run's own folder taken out of what a refusal judges (docs/axKit/automation.md section 3, "A refusal and the
/// run's own folder"; <c>RunPathsTests</c>). The run's folder is named after its script
/// (<c>%TEMP%\axkit-automate\&lt;id&gt;\axTask-your-reports-window-42</c>), and the run's home folder is under it
/// (<c>home\AxKit\reports</c>): a window's title that holds such a path is said whenever the window is, so a refused
/// word that stands only in the path ("reports", "Home") failed a script that was right (the pass of 2026-12-21).
/// So, before a refusal of any kind judges a text, every path of the run's folder is taken out of it
/// (<see cref="Without"/>), unless the refused text itself names a path (<see cref="NamesAPath"/>): a refusal of a
/// path in the run's folder is written with its separator and sees the text whole. An expectation is never changed.
/// </summary>
public static class RunPaths
{
    /// <summary>
    /// The characters that end a path: a white space, a control character, and the characters no name of a file can
    /// hold but the separators (<c>&lt; &gt; : " | ? *</c>), with the comma and the semicolon that stand after a path
    /// in a title or a sentence. A name with a space in it is cut at its space.
    /// </summary>
    private static bool Ends(char c) => char.IsWhiteSpace(c) || char.IsControl(c) || c is '<' or '>' or ':' or '"' or '|' or '?' or '*' or ',' or ';';

    /// <summary>
    /// The text with every path of the run's folder taken out: the folder as the run was given it, with back slashes,
    /// with forward slashes and with doubled back slashes (as JSON writes it), without regard to case, and what follows
    /// it up to the path's end (<see cref="Ends"/>). The folder counts only where a separator, the path's end or the
    /// text's end follows it, so that a folder whose name only starts like the run's is not cut. An empty folder cuts
    /// nothing.
    /// </summary>
    public static string Without(string text, string folder)
    {
        var plain = folder.Trim().Replace('/', '\\').TrimEnd('\\');
        if (plain.Length == 0)
        {
            return text;
        }

        // The doubled spelling first: the plain one is never part of it.
        foreach (var spelling in new[] { plain.Replace("\\", "\\\\"), plain, plain.Replace('\\', '/') })
        {
            text = Cut(text, spelling);
        }

        return text;
    }

    /// <summary>Whether a refused text names a path itself (a back slash or a slash in it): it is judged against the text whole.</summary>
    public static bool NamesAPath(string refused) => refused.Contains('\\') || refused.Contains('/');

    /// <summary>The text a refusal of <paramref name="refused"/> judges: whole when the refused text names a path, else without the run's paths.</summary>
    public static string Judged(string text, string refused, string folder) => NamesAPath(refused) ? text : Without(text, folder);

    /// <summary>Every place where the folder's one spelling stands, with the rest of its path, taken out.</summary>
    private static string Cut(string text, string spelling)
    {
        var at = text.IndexOf(spelling, StringComparison.OrdinalIgnoreCase);
        while (at >= 0)
        {
            var end = at + spelling.Length;
            if (end < text.Length && !(text[end] is '\\' or '/') && !Ends(text[end]))
            {
                // Another folder whose name starts like the run's: left as it is.
                at = text.IndexOf(spelling, end, StringComparison.OrdinalIgnoreCase);
                continue;
            }

            while (end < text.Length && !Ends(text[end]))
            {
                end++;
            }

            text = text[..at] + text[end..];
            at = text.IndexOf(spelling, at, StringComparison.OrdinalIgnoreCase);
        }

        return text;
    }
}
