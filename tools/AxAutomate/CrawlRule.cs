using AxKit.Core;

namespace AxWorkflow.Core;

/// <summary>
/// The workflow graph holds axKit's own words (docs/axKit/workflow-graph.md WG-2.1): which scripts' windows may be
/// crawled into it (<see cref="MayCrawl"/>, asked by <c>tools/AxAutomate/GraphRun.cs</c> after a script), and the
/// words of a window as the file holds them (<see cref="Clean"/>, used by <see cref="GraphCrawl"/>). Tested in
/// <c>CrawlRuleTests</c>.
/// </summary>
public static class CrawlRule
{
    private const string ScriptsFolder = "tests/scripts/";

    // The folders of tests/scripts whose windows read the computer or the user's session; no script of them is crawled.
    // An app's folder there has the app's name, read from its line of Dispatch.Apps.
    private static readonly string[] NotCrawledFolders =
    [
        Dispatch.Of(Dispatch.AxClipboard).Name,     // the test desktop shares the clipboard with the user's session
        Dispatch.Of(Dispatch.AxOpen).Name,    // the programs installed
        Dispatch.Of(Dispatch.AxProcess).Name,  // the programs running
        Dispatch.Of(Dispatch.AxTerminal).Name, // a shell's output
        Dispatch.Of(Dispatch.AxMedia).Name,    // the sound devices
    ];

    /// <summary>
    /// Whether a script's window may be crawled into the workflow graph, by the script's path from the repository's
    /// root and its needs line: never with a needs line (a model's words, a program's output), never one of
    /// tests/nvda-scripts or anywhere else outside tests/scripts, and never one of the folders of tests/scripts whose
    /// windows read the computer or the user's session (<see cref="NotCrawledFolders"/>), without regard to case.
    /// </summary>
    public static bool MayCrawl(string scriptFromRepository, string needs)
    {
        if (!string.IsNullOrWhiteSpace(needs))
        {
            return false;
        }

        // tests/nvda-scripts, and a script played from elsewhere, are not under tests/scripts.
        var path = scriptFromRepository.Replace('\\', '/');
        if (!path.StartsWith(ScriptsFolder, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var rest = path[ScriptsFolder.Length..];
        var slash = rest.IndexOf('/');
        var folder = slash < 0 ? string.Empty : rest[..slash];
        return !NotCrawledFolders.Contains(folder, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// A window's words without the computer's names: the run's folder as <c>{temp}</c>, then the profile folder as
    /// <c>{home}</c>, each with back slashes, with forward slashes and with doubled back slashes, without regard to
    /// case; then <see cref="Redaction.Redact"/>, which knows an account path, an account name and an e-mail address.
    /// An empty folder is not replaced.
    /// </summary>
    public static string Clean(string text, string temp, string profile)
    {
        text = Placeholder(text, temp, "{temp}");
        text = Placeholder(text, profile, "{home}");
        return Redaction.Redact(text);
    }

    private static string Placeholder(string text, string folder, string placeholder)
    {
        var plain = folder.Trim().Replace('/', '\\').TrimEnd('\\');
        if (plain.Length == 0)
        {
            return text;
        }

        // The doubled spelling first: the plain one is never part of it, and JSON writes a path so.
        text = text.Replace(plain.Replace("\\", "\\\\"), placeholder, StringComparison.OrdinalIgnoreCase);
        text = text.Replace(plain, placeholder, StringComparison.OrdinalIgnoreCase);
        return text.Replace(plain.Replace('\\', '/'), placeholder, StringComparison.OrdinalIgnoreCase);
    }
}
