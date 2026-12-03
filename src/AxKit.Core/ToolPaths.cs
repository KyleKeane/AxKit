using System.Text.Json;
using AxKit.Core.Ai;

namespace AxKit.Core;

/// <summary>
/// The paths axKit Tools never reach, whoever answers (docs/axKit/mcp.md MC-7.0, the lock-down of 2026-12-03): a path
/// an AI tool gives (<c>axkit_open</c>'s, or the text of a command that names a path, Go to folder) is refused, with no
/// question, when it is in axKit's own folders (the settings folder, with mcp.json and consent.json, and the local
/// folder, with the logs), inside any folder named <c>.claude</c> or <c>.git</c> at any depth, a file named
/// <c>.mcp.json</c>, <c>.claude.json</c>, <c>.gitconfig</c> or <c>.gitmodules</c>, or a rule file (CLAUDE.md,
/// CLAUDE.local.md) of a folder Claude Code works in or of a folder above one (<see cref="ClaudeFolders"/>). The path
/// is judged as Windows will open it, whatever its spelling (the second look at c48220bd, M1): an alternate data stream
/// is refused, the <c>\\?\</c> and <c>\\.\</c> prefixes are judged by what follows them (a device that is not a drive
/// is refused), and a share of this computer is judged as the drive it stands for, or refused. The rules are the closed
/// list <see cref="Rules"/>, pure in <see cref="RefusalIn"/> and tested over a table in <c>ToolPathsTests</c>. A link (a
/// junction or a symbolic link) is followed: a path refuses when the place it leads to does (<see cref="Refusal"/>). A
/// file the user opened himself is no tool's path, and stays readable as it was.
/// </summary>
public static class ToolPaths
{
    /// <summary>Every rule, as its refusal says it after "it is ".</summary>
    public static readonly IReadOnlyList<string> Rules =
    [
        "in axKit's own folders, where its settings, its consent and its logs are",
        "inside a .claude folder, where Claude Code keeps its settings and memory",
        "inside a .git folder, where Git keeps a repository's history and settings",
        "a .mcp.json file, a list of the tools Claude Code may start",
        "a rule file of a folder Claude Code works in, or of a folder above one, which Claude Code reads as standing instructions",
        "a .claude.json file, where Claude Code keeps the tools it may start and the folders it trusts",
        "a .gitconfig file, Git's settings, which can name programs Git runs",
        "a .gitmodules file, which names the addresses Git fetches a repository's parts from",
        "a file's alternate data stream, a second content hidden behind the file's name",
        "a device path, which names no file or folder on a drive",
        "a share of this computer or a drive's administrative share, which axKit Tools never take for the folder it stands for",
    ];

    /// <summary>The words of a refusal: the path and the rule.</summary>
    public static string Words(string path, int rule) => $"Not done: axKit Tools never reach {path}: it is {Rules[rule]}.";

    /// <summary>
    /// The places the rules ask about: axKit's settings folder (where AI help's and axClaude's files are read for the
    /// folders Claude Code works in) and its local folder, and AI help's working folder when its file names none.
    /// </summary>
    public sealed record Places(string SettingsFolder, string LocalFolder, Func<string> DefaultClaudeFolder);

    /// <summary>
    /// The places as they are for this process: the user's (or a test run's, <see cref="AppPaths"/>). Settable for the
    /// unit tests alone, which give folders of their own, so that no test reads or reaches the user's files (the second
    /// look at c48220bd, M1 point 5: a probe read the real ai-help.json through <see cref="Refusal"/>).
    /// </summary>
    public static Places Folders { get; set; } = new(AppPaths.SettingsFolder, AppPaths.LocalFolder, () => AiSettings.DefaultWorkingFolder);

    /// <summary>axKit's own folders, the settings folder and the local folder, as <see cref="Folders"/> gives them.</summary>
    public static IReadOnlyList<string> AxKitFolders => [Folders.SettingsFolder, Folders.LocalFolder];

    /// <summary>The refusal of <see cref="RuleIn"/>'s rule in its words, or null when no rule refuses the path.</summary>
    public static string? RefusalIn(string path, IReadOnlyList<string> axKitFolders, IReadOnlyList<string> claudeFolders) =>
        RuleIn(path, axKitFolders, claudeFolders) is var rule && rule >= 0 ? Words(path, rule) : null;

    /// <summary>
    /// Which rule of <see cref="Rules"/> refuses the path, -1 when none does. Pure but for this computer's name:
    /// <paramref name="axKitFolders"/> are axKit's own folders and <paramref name="claudeFolders"/> the folders Claude
    /// Code works in. The spelling is judged first (<see cref="Plain"/>), then the path is made full, so that a relative
    /// path or one with <c>..</c> in it is judged where it leads.
    /// </summary>
    public static int RuleIn(string path, IReadOnlyList<string> axKitFolders, IReadOnlyList<string> claudeFolders)
    {
        var (plain, spelling) = Plain(path);
        if (spelling >= 0)
        {
            return spelling;
        }

        string full;
        try
        {
            full = Path.GetFullPath(plain);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return -1;
        }

        // A colon after the drive's names a stream of the file (notes.md::$DATA, .git::$INDEX_ALLOCATION), which
        // Windows opens as the file itself: never a name the rules below would see.
        if (full.IndexOf(':', 2) >= 0)
        {
            return 8;
        }

        var trimmed = Path.TrimEndingDirectorySeparator(full);
        if (axKitFolders.Any(folder => IsUnder(trimmed, folder)))
        {
            return 0;
        }

        var parts = trimmed.Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries);
        // Every part but the drive: a folder named .claude or .git, or the path itself one (the folder is the place).
        if (parts.Skip(1).Any(part => string.Equals(part, ".claude", StringComparison.OrdinalIgnoreCase)))
        {
            return 1;
        }

        if (parts.Skip(1).Any(part => string.Equals(part, ".git", StringComparison.OrdinalIgnoreCase)))
        {
            return 2;
        }

        var name = Path.GetFileName(trimmed);
        var byName = new[] { (".mcp.json", 3), (".claude.json", 5), (".gitconfig", 6), (".gitmodules", 7) };
        foreach (var (file, rule) in byName)
        {
            if (string.Equals(name, file, StringComparison.OrdinalIgnoreCase))
            {
                return rule;
            }
        }

        // Claude Code reads the rule files of its folder, of the folders below it as it works there, and of every
        // folder above it.
        if ((string.Equals(name, "CLAUDE.md", StringComparison.OrdinalIgnoreCase) || string.Equals(name, "CLAUDE.local.md", StringComparison.OrdinalIgnoreCase))
            && Path.GetDirectoryName(trimmed) is { } fileFolder
            && claudeFolders.Any(folder => IsUnder(trimmed, folder) || IsUnder(Full(folder), fileFolder)))
        {
            return 4;
        }

        return -1;
    }

    /// <summary>
    /// The refusal of a path an AI tool gave, null when none: <see cref="RefusalIn"/> over axKit's own folders and the
    /// folders Claude Code works in as they are now, for the path as given and for the place it leads to when a part of
    /// it is a link (a junction to a .git folder refuses as the folder does).
    /// </summary>
    public static string? Refusal(string path) => RefusalFollowing(path, AxKitFolders, ClaudeFolders());

    /// <summary>
    /// <see cref="RefusalIn"/> for the path as given and, when a part of it is a link on this computer's own drives,
    /// for the place it leads to, the refusal naming both; the folders handed in, so that a test gives its own.
    /// </summary>
    public static string? RefusalFollowing(string path, IReadOnlyList<string> folders, IReadOnlyList<string> claude)
    {
        if (RefusalIn(path, folders, claude) is { } refused)
        {
            return refused;
        }

        // A link is followed on this computer's own drives alone: asking a share what it holds would reach the network.
        // The path as Windows opens it: a \\?\ before a drive, or this computer's C$, is that drive's path.
        var plain = Plain(path).Plain;
        return LocalPaths.IsLocal(plain) && Followed(plain) is { } led && RefusalIn(led, folders, claude) is { } there
            ? there.Replace(led, path + ", which leads to " + led, StringComparison.Ordinal)
            : null;
    }

    /// <summary>
    /// The path a command makes of a tool's text, as the command resolves it (the second look at c48220bd, M1): quotes
    /// and spaces trimmed, environment variables expanded, a leading <c>~</c> the profile folder, a drive letter alone
    /// that drive's root, and a relative or drive-relative text made full against <paramref name="folder"/> (the folder
    /// the window resolves such texts against, axFile's folder shown) or, without one, the process's current folder.
    /// Null for an empty text and one no path can be. The commands that take a path resolve it here too, so that what
    /// is judged is what opens.
    /// </summary>
    public static string? Resolve(string text, string? folder)
    {
        var expanded = Expanded(text);
        if (expanded.Length == 0)
        {
            return null;
        }

        if (expanded.Length == 2 && expanded[1] == ':' && char.IsAsciiLetter(expanded[0]))
        {
            expanded += Path.DirectorySeparatorChar;
        }

        try
        {
            return folder is not null && Path.IsPathFullyQualified(folder) ? Path.GetFullPath(expanded, folder) : Path.GetFullPath(expanded);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }
    }

    /// <summary>
    /// Whether a command's text reads as a path: rooted (a drive, a share, a device, or a drive-relative
    /// <c>\Users</c>), with a separator in it, an environment variable, a leading <c>~</c>, or <c>.</c> or <c>..</c>
    /// alone. A command run for an AI tool with such a text is judged by <see cref="Refusal"/> and asked first,
    /// whatever its mark, with the full path (the lock-down of 2026-12-03, point 5). A plain word (a text to find, a
    /// line number, a name) is not one: the command that makes a path of it asks <see cref="ToolDoor.PathCheck"/> where it opens.
    /// </summary>
    public static bool LooksLikePath(string text)
    {
        var trimmed = Trimmed(text);
        if (trimmed.Length == 0)
        {
            return false;
        }

        var expanded = Expanded(text);
        return !string.Equals(expanded, trimmed, StringComparison.Ordinal)
            || trimmed is "." or ".."
            || trimmed.Contains(Path.DirectorySeparatorChar) || trimmed.Contains(Path.AltDirectorySeparatorChar)
            || Rooted(expanded);
    }

    /// <summary>The refusal of a command's text that reads as a path (<see cref="LooksLikePath"/>), judged where it resolves (<see cref="Resolve"/>); null for any other text and for one no rule refuses.</summary>
    public static string? RefusalOfText(string text, string? folder) =>
        LooksLikePath(text) && Resolve(text, folder) is { } path ? Refusal(path) : null;

    /// <summary>
    /// The folders Claude Code works in, read now: AI help's working folder (its file, or its default) and every folder
    /// an axClaude window has run Claude Code in (axClaude's last folder and its recent folders), from
    /// <see cref="Folders"/>. A file that does not read gives none of its folders.
    /// </summary>
    public static IReadOnlyList<string> ClaudeFolders()
    {
        var folders = new List<string>();
        try
        {
            var ai = AiSettings.Load(Path.Combine(Folders.SettingsFolder, "ai-help.json"), out _);
            folders.Add(ai.WorkingFolder is null ? Folders.DefaultClaudeFolder() : ai.ResolvedWorkingFolder());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            folders.Add(Folders.DefaultClaudeFolder());
        }

        folders.AddRange(AxClaudeFolders(Path.Combine(Folders.SettingsFolder, "axClaude.json")));
        return folders;
    }

    /// <summary>The folders axClaude's settings file names, its last project folder and its recent folders, full paths alone; none when the file is not there or does not read.</summary>
    public static IReadOnlyList<string> AxClaudeFolders(string settingsFile)
    {
        try
        {
            if (!File.Exists(settingsFile))
            {
                return [];
            }

            using var document = JsonDocument.Parse(File.ReadAllText(settingsFile), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return [];
            }

            var folders = new List<string>();
            foreach (var member in document.RootElement.EnumerateObject())
            {
                if (string.Equals(member.Name, "lastProjectFolder", StringComparison.OrdinalIgnoreCase) && member.Value.ValueKind == JsonValueKind.String)
                {
                    folders.Add(member.Value.GetString()!);
                }
                else if (string.Equals(member.Name, "recentFolders", StringComparison.OrdinalIgnoreCase) && member.Value.ValueKind == JsonValueKind.Array)
                {
                    folders.AddRange(member.Value.EnumerateArray().Where(item => item.ValueKind == JsonValueKind.String).Select(item => item.GetString()!));
                }
            }

            return [.. folders.Where(Path.IsPathFullyQualified)];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            return [];
        }
    }

    /// <summary>
    /// The path as Windows will open it, or the rule its spelling breaks: <c>\\?\UNC\</c> and <c>\\.\UNC\</c> as the
    /// share they name; <c>\\?\</c> and <c>\\.\</c> before a drive as that drive's path, before anything else (a
    /// volume, a pipe, a device) refused; a share of this computer (<c>\\localhost\C$</c>) as the drive it stands for,
    /// any other share of this computer, and an administrative share of any computer, refused. -1 for no rule.
    /// </summary>
    private static (string Plain, int Rule) Plain(string path)
    {
        var plain = path.Trim();
        // The prefixes Windows reads with either separator.
        if (plain.Length >= 4 && (plain[0] is '\\' or '/') && (plain[1] is '\\' or '/') && (plain[2] is '?' or '.') && (plain[3] is '\\' or '/'))
        {
            var rest = plain[4..];
            if (rest.Length >= 4 && rest[..3].Equals("UNC", StringComparison.OrdinalIgnoreCase) && (rest[3] is '\\' or '/'))
            {
                plain = @"\\" + rest[4..];
            }
            else if (rest.Length >= 2 && char.IsAsciiLetter(rest[0]) && rest[1] == ':' && (rest.Length == 2 || rest[2] is '\\' or '/'))
            {
                return (rest.Length == 2 ? rest + @"\" : rest, -1);
            }
            else
            {
                return (plain, 9);
            }
        }

        if (plain.Length < 2 || (plain[0] is not ('\\' or '/')) || (plain[1] is not ('\\' or '/')))
        {
            return (plain, -1);
        }

        var parts = plain[2..].Split(['\\', '/'], 3);
        var host = parts[0];
        var share = parts.Length > 1 ? parts[1] : string.Empty;
        var below = parts.Length > 2 ? parts[2] : string.Empty;
        var admin = share.Length == 2 && char.IsAsciiLetter(share[0]) && share[1] == '$';
        if (!IsThisComputer(host))
        {
            return admin ? (plain, 10) : (plain, -1);
        }

        return admin ? ($"{share[0]}:\\{below}", -1) : (plain, 10);
    }

    /// <summary>Whether a share's host is this computer: its name (alone or with a domain after it), localhost, and the loopback addresses.</summary>
    private static bool IsThisComputer(string host)
    {
        var name = host.Trim('[', ']').ToLowerInvariant();
        var machine = Environment.MachineName.ToLowerInvariant();
        return name is "localhost" or "::1" or "0--1.ipv6-literal.net" or "." or "?"
            || name.StartsWith("localhost.", StringComparison.Ordinal)
            || name.StartsWith("127.", StringComparison.Ordinal)
            || name == machine
            || name.StartsWith(machine + ".", StringComparison.Ordinal);
    }

    private static string Trimmed(string text) => text.Trim().Trim('"').Trim();

    /// <summary>The text with its quotes trimmed, its environment variables expanded and a leading <c>~</c> as the profile folder.</summary>
    private static string Expanded(string text)
    {
        var expanded = Environment.ExpandEnvironmentVariables(Trimmed(text));
        if (expanded == "~" || expanded.StartsWith(@"~\", StringComparison.Ordinal) || expanded.StartsWith("~/", StringComparison.Ordinal))
        {
            expanded = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + expanded[1..];
        }

        return expanded;
    }

    private static bool Rooted(string text)
    {
        try
        {
            return Path.IsPathRooted(text);
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private static string Full(string folder) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));

    private static bool IsUnder(string path, string folder)
    {
        var root = Full(folder);
        // A drive's root keeps its separator.
        var prefix = root.EndsWith(Path.DirectorySeparatorChar) ? root : root + Path.DirectorySeparatorChar;
        return string.Equals(path, root, StringComparison.OrdinalIgnoreCase)
            || path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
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
