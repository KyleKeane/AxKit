using AxKit.Core.Ai;

namespace AxKit.Core;

/// <summary>
/// The paths axKit Tools never reach, whoever answers (docs/axKit/mcp.md MC-7.0, the lock-down of 2026-12-03): a path
/// an AI tool gives (<c>axkit_open</c>'s, or the text of a command that names a path, Go to folder) is refused, with no
/// question, when it is in axKit's own folders (the settings folder, <see cref="AppPaths.SettingsFolder"/>, with
/// mcp.json and consent.json, and the local folder, <see cref="AppPaths.LocalFolder"/>, with the logs), inside any
/// folder named <c>.claude</c> or <c>.git</c> at any depth, a file named <c>.mcp.json</c>, or a rule file of Claude's
/// working folder (CLAUDE.md, CLAUDE.local.md; ai-help.md AH-2.1). The rules are the closed list <see cref="Rules"/>,
/// pure in <see cref="RefusalIn"/> and tested over a table in <c>ToolPathsTests</c>. A link (a junction or a symbolic
/// link) is followed: a path refuses when the place it leads to does (<see cref="Refusal"/>). A file the user opened
/// himself is no tool's path, and stays readable as it was.
/// </summary>
public static class ToolPaths
{
    /// <summary>Every rule, in the order they are asked, as its refusal says it after "it is ".</summary>
    public static readonly IReadOnlyList<string> Rules =
    [
        "in axKit's own folders, where its settings, its consent and its logs are",
        "inside a .claude folder, where Claude Code keeps its settings and memory",
        "inside a .git folder, where Git keeps a repository's history and settings",
        "a .mcp.json file, a list of the tools Claude Code may start",
        "a rule file of Claude's working folder, which Claude Code reads as standing instructions",
    ];

    /// <summary>The words of a refusal: the path and the rule.</summary>
    public static string Words(string path, int rule) => $"Not done: axKit Tools never reach {path}: it is {Rules[rule]}.";

    /// <summary>
    /// Which rule refuses the path, its refusal, or null when none does. Pure: <paramref name="axKitFolders"/> are
    /// axKit's own folders and <paramref name="claudeFolder"/> Claude's working folder, null when there is none. The
    /// path is made full first, so a relative path or one with <c>..</c> in it is judged where it leads.
    /// </summary>
    public static string? RefusalIn(string path, IReadOnlyList<string> axKitFolders, string? claudeFolder)
    {
        string full;
        try
        {
            full = Path.GetFullPath(path);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }

        var trimmed = Path.TrimEndingDirectorySeparator(full);
        if (axKitFolders.Any(folder => IsUnder(trimmed, folder)))
        {
            return Words(path, 0);
        }

        var parts = trimmed.Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries);
        // Every part but the drive: a folder named .claude or .git, or the path itself one (the folder is the place).
        if (parts.Skip(1).Any(part => string.Equals(part, ".claude", StringComparison.OrdinalIgnoreCase)))
        {
            return Words(path, 1);
        }

        if (parts.Skip(1).Any(part => string.Equals(part, ".git", StringComparison.OrdinalIgnoreCase)))
        {
            return Words(path, 2);
        }

        var name = Path.GetFileName(trimmed);
        if (string.Equals(name, ".mcp.json", StringComparison.OrdinalIgnoreCase))
        {
            return Words(path, 3);
        }

        if (claudeFolder is not null
            && (string.Equals(name, "CLAUDE.md", StringComparison.OrdinalIgnoreCase) || string.Equals(name, "CLAUDE.local.md", StringComparison.OrdinalIgnoreCase))
            && IsUnder(trimmed, claudeFolder))
        {
            return Words(path, 4);
        }

        return null;
    }

    /// <summary>
    /// The refusal of a path an AI tool gave, null when none: <see cref="RefusalIn"/> over axKit's own folders and
    /// Claude's working folder as they are now, for the path as given and for the place it leads to when a part of it
    /// is a link (a junction to a .git folder refuses as the folder does).
    /// </summary>
    public static string? Refusal(string path) => RefusalFollowing(path, [AppPaths.SettingsFolder, AppPaths.LocalFolder], ClaudeFolder());

    /// <summary>
    /// <see cref="RefusalIn"/> for the path as given and, when a part of it is a link on this computer's own drives,
    /// for the place it leads to, the refusal naming both; the folders handed in, so that a test gives its own.
    /// </summary>
    public static string? RefusalFollowing(string path, IReadOnlyList<string> folders, string? claude)
    {
        if (RefusalIn(path, folders, claude) is { } refused)
        {
            return refused;
        }

        // A link is followed on this computer's own drives alone: asking a share what it holds would reach the network.
        return LocalPaths.IsLocal(path) && Followed(path) is { } led && RefusalIn(led, folders, claude) is { } there
            ? there.Replace(led, path + ", which leads to " + led, StringComparison.Ordinal)
            : null;
    }

    /// <summary>
    /// The refusal of a command's text when the text is a path (rooted after its environment variables are expanded):
    /// Go to folder with <c>%APPDATA%\AxKit</c> refuses; a text that is no path (a line number, a word to find) is
    /// left to the command.
    /// </summary>
    public static string? RefusalOfText(string text) => PathOfText(text) is { } path ? Refusal(path) : null;

    /// <summary>
    /// The path a command's text is, after its environment variables and a leading <c>~</c> are expanded, when it is a
    /// full path; null for a text that is none. A command run for an AI tool with such a text asks the user first,
    /// whatever its mark (the lock-down of 2026-12-03, point 5).
    /// </summary>
    public static string? PathOfText(string text)
    {
        var trimmed = text.Trim().Trim('"');
        if (trimmed.Length == 0)
        {
            return null;
        }

        var expanded = Environment.ExpandEnvironmentVariables(trimmed);
        if (expanded.StartsWith('~'))
        {
            expanded = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + expanded[1..];
        }

        bool rooted;
        try
        {
            rooted = Path.IsPathFullyQualified(expanded);
        }
        catch (ArgumentException)
        {
            return null;
        }

        return rooted ? expanded : null;
    }

    private static bool IsUnder(string path, string folder)
    {
        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
        return string.Equals(path, root, StringComparison.OrdinalIgnoreCase)
            || path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }

    private static string? ClaudeFolder()
    {
        try
        {
            return AiSettings.Load(AiSettings.DefaultPath, out _).ResolvedWorkingFolder();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return AiSettings.DefaultWorkingFolder;
        }
    }

    /// <summary>The place the path leads to when a part of it is a link, each link followed to its end; null when no part is one or the path cannot be read.</summary>
    private static string? Followed(string path)
    {
        try
        {
            var full = Path.GetFullPath(path);
            var root = Path.GetPathRoot(full) ?? string.Empty;
            var now = root;
            var changed = false;
            foreach (var part in full[root.Length..].Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
            {
                now = Path.Combine(now, part);
                FileSystemInfo info = Directory.Exists(now) ? new DirectoryInfo(now) : new FileInfo(now);
                if (info.Exists && info.LinkTarget is not null && info.ResolveLinkTarget(returnFinalTarget: true) is { } target)
                {
                    now = target.FullName;
                    changed = true;
                }
            }

            return changed ? now : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return null;
        }
    }
}
