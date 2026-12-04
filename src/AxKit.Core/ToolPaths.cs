using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using AxKit.Core.Ai;
using Microsoft.Win32.SafeHandles;

namespace AxKit.Core;

/// <summary>
/// The paths axKit Tools never reach, whoever answers (docs/axKit/mcp.md MC-7.0, the lock-down of 2026-12-03): a path a
/// run through axKit Tools opens, lists, reads or writes is refused, with no question, when it is in axKit's own folders
/// (the settings folder, with mcp.json and consent.json, and the local folder, with the logs), inside any folder named
/// <c>.claude</c> or <c>.git</c> at any depth or in Git's second folder of user settings (<c>.config\git</c>), a file
/// named <c>.mcp.json</c>, <c>.claude.json</c>, <c>.gitconfig</c> or <c>.gitmodules</c>, a rule file (CLAUDE.md,
/// CLAUDE.local.md) of a folder Claude Code works in or of a folder above one (<see cref="ClaudeFolders"/>), or on the
/// network. One function judges a place (<see cref="Judge"/>; the look at 6da8155d, H1, M4): the path's shape first,
/// fail closed (a drive's path, <c>C:\...</c>, or a share's, which is the network; every other shape a device path),
/// then the rules on the path as given, on the place every link in it leads to, and on the place Windows itself names
/// when the path or its nearest existing parent is opened (its final path: an 8.3 name, a junction, a junction through
/// a junction, Windows' own <c>Application Data</c>). Every door asks it: the reads and opens (<see cref="ToolDoor.PathCheck"/>,
/// an app's start), the writes (<see cref="ToolDoor.WriteCheck"/>), <c>axkit_open</c> and the commands that take a path.
/// The rules are the closed list <see cref="Rules"/>, pure in <see cref="RuleIn"/> and tested over a table in
/// <c>ToolPathsTests</c>. A file the user opened himself is no tool's path, and stays readable as it was.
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
        "a network path, which axKit Tools never open; open it yourself",
        "inside a .config\\git folder, Git's second place of user settings, which can name programs Git runs",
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
    /// look at c48220bd, M1 point 5: a probe read the real ai-help.json through the judgement).
    /// </summary>
    public static Places Folders { get; set; } = new(AppPaths.SettingsFolder, AppPaths.LocalFolder, () => AiSettings.DefaultWorkingFolder);

    /// <summary>axKit's own folders, the settings folder and the local folder, as <see cref="Folders"/> gives them.</summary>
    public static IReadOnlyList<string> AxKitFolders => [Folders.SettingsFolder, Folders.LocalFolder];

    /// <summary>The refusal of <see cref="RuleIn"/>'s rule in its words, or null when no rule refuses the path as written.</summary>
    public static string? RefusalIn(string path, IReadOnlyList<string> axKitFolders, IReadOnlyList<string> claudeFolders) =>
        RuleIn(path, axKitFolders, claudeFolders) is var rule && rule >= 0 ? Words(path, rule) : null;

    /// <summary>
    /// Which rule of <see cref="Rules"/> refuses the path as written, -1 when none does; nothing on the disk is asked.
    /// <paramref name="axKitFolders"/> are axKit's own folders and <paramref name="claudeFolders"/> the folders Claude
    /// Code works in. The known prefixes are read first (<see cref="Plain"/>), then the path is made full, so that a
    /// relative path or one with <c>..</c> in it is judged where it leads; then its shape, fail closed: a drive's path
    /// (<c>C:\...</c>) is judged by the rules, a share's (<c>\\host\share\...</c>) is the network, and every other shape
    /// (<c>\??\</c>, a volume, a device, a prefix nobody named yet) is a device path.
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
            // A path Windows cannot make full has no shape the rules know: refused, never passed.
            return 9;
        }

        if (full.StartsWith(@"\\", StringComparison.Ordinal) && full.Length > 2 && full[2] is not ('?' or '.'))
        {
            return 10;
        }

        if (!IsDrivePath(full))
        {
            return 9;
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

        var parts = trimmed.Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries);
        // Every part but the drive: a folder named .claude or .git, or the path itself one (the folder is the place).
        if (parts.Skip(1).Any(part => Named(part, ".claude")))
        {
            return 1;
        }

        if (parts.Skip(1).Any(part => Named(part, ".git")))
        {
            return 2;
        }

        // Git for Windows reads <home>\.config\git\config as well as .gitconfig (the look at 6da8155d, L3).
        for (var i = 1; i + 1 < parts.Length; i++)
        {
            if (Named(parts[i], ".config") && Named(parts[i + 1], "git"))
            {
                return 11;
            }
        }

        var name = Path.GetFileName(trimmed);
        var byName = new[] { (".mcp.json", 3), (".claude.json", 5), (".gitconfig", 6), (".gitmodules", 7) };
        foreach (var (file, rule) in byName)
        {
            if (Named(name, file))
            {
                return rule;
            }
        }

        // Claude Code reads the rule files of its folder, of the folders below it as it works there, and of every
        // folder above it.
        if ((Named(name, "CLAUDE.md") || Named(name, "CLAUDE.local.md"))
            && Path.GetDirectoryName(trimmed) is { } fileFolder
            && claudeFolders.Any(folder => IsUnder(trimmed, folder) || IsUnder(Full(folder), fileFolder)))
        {
            return 4;
        }

        return -1;
    }

    /// <summary>
    /// The one judgement of a place a run through axKit Tools reaches (the look at 6da8155d, H1, M4): the refusal, or
    /// null when the run may reach it. Asked by every door, the reads and the writes alike, over axKit's own folders and
    /// the folders Claude Code works in as they are now (<see cref="JudgeIn"/>).
    /// </summary>
    public static string? Judge(string path) => Judgement(path)?.Words;

    /// <summary><see cref="Judge"/> with the rule that refused, for the door that tells axKit's own folders from the rest.</summary>
    public static (int Rule, string Words)? Judgement(string path) => JudgementIn(path, AxKitFolders, ClaudeFolders());

    /// <summary><see cref="Judge"/> over the folders handed in, so that a test gives its own.</summary>
    public static string? JudgeIn(string path, IReadOnlyList<string> axKitFolders, IReadOnlyList<string> claudeFolders) =>
        JudgementIn(path, axKitFolders, claudeFolders)?.Words;

    /// <summary>
    /// The judgement, in order: the rules on the path as written (<see cref="RuleIn"/>, its shape first, fail closed);
    /// a drive that is the network refused; then the rules on the place every link in it leads to, each followed to its
    /// end; then on the place Windows names when it opens the path, or its nearest existing parent with the rest after
    /// it (<see cref="FinalPath"/>). A refusal by a place reached names both, "X, which leads to Y".
    /// </summary>
    public static (int Rule, string Words)? JudgementIn(string path, IReadOnlyList<string> axKitFolders, IReadOnlyList<string> claudeFolders)
    {
        var rule = RuleIn(path, axKitFolders, claudeFolders);
        if (rule >= 0)
        {
            return (rule, Words(path, rule));
        }

        // RuleIn has made it full and found a drive's path.
        var full = Path.GetFullPath(Plain(path).Plain);
        if (IsNetworkDrive(full))
        {
            return (10, Words(path, 10));
        }

        foreach (var led in new[] { Followed(full), FinalPath(full) })
        {
            if (led is not null && RuleIn(led, axKitFolders, claudeFolders) is var there && there >= 0)
            {
                return (there, Words(path + ", which leads to " + led, there));
            }
        }

        return null;
    }

    /// <summary>
    /// The path a command that takes a path makes of a tool's text (the second look at c48220bd, M1): quotes and spaces
    /// trimmed, environment variables expanded, a leading <c>~</c> the profile folder, a drive letter alone that drive's
    /// root, and a relative or drive-relative text made full against <paramref name="folder"/> (the folder the window
    /// resolves such texts against, axFile's folder shown) or, without one, the process's current folder. Null for an
    /// empty text and one no path can be. The commands that take a path resolve it here too, so that what is judged is
    /// what opens.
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

    /// <summary>The refusal of a command's text that is a path, judged where the command resolves it (<see cref="Resolve"/>, <see cref="Judge"/>); null for one no rule refuses. A text that is no path at all is refused as such.</summary>
    public static string? RefusalOfText(string text, string? folder) =>
        Resolve(text, folder) is { } path ? Judge(path) : Words(text.Trim(), 9);

    /// <summary>
    /// The folders Claude Code works in: AI help's working folder (its file, or its default) and every folder an
    /// axClaude window has run Claude Code in (axClaude's last folder and its recent folders), from
    /// <see cref="Folders"/>. The two files are read once and kept until their write time changes (they are asked at
    /// every judgement, on the window's thread too); a file that does not read gives none of its folders.
    /// </summary>
    public static IReadOnlyList<string> ClaudeFolders()
    {
        var aiFile = Path.Combine(Folders.SettingsFolder, "ai-help.json");
        var claudeFile = Path.Combine(Folders.SettingsFolder, "axClaude.json");
        var key = (aiFile, WriteTime(aiFile), claudeFile, WriteTime(claudeFile));
        lock (KeptLock)
        {
            if (_kept is { } kept && kept.Key == key)
            {
                return kept.Folders;
            }
        }

        var folders = new List<string>();
        try
        {
            var ai = AiSettings.Load(aiFile, out _);
            folders.Add(ai.WorkingFolder is null ? Folders.DefaultClaudeFolder() : ai.ResolvedWorkingFolder());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            folders.Add(Folders.DefaultClaudeFolder());
        }

        folders.AddRange(AxClaudeFolders(claudeFile));
        lock (KeptLock)
        {
            _kept = (key, folders);
        }

        return folders;
    }

    private static readonly object KeptLock = new();

    /// <summary>The folders of Claude Code as last read, with the two files and their write times then.</summary>
    private static ((string, DateTime, string, DateTime) Key, IReadOnlyList<string> Folders)? _kept;

    private static DateTime WriteTime(string file)
    {
        try
        {
            return File.GetLastWriteTimeUtc(file);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return DateTime.MinValue;
        }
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
    /// The known prefixes, read as Windows reads them, either separator: <c>\\?\UNC\</c> and <c>\\.\UNC\</c> as the
    /// share they name (the network); <c>\\?\</c> and <c>\\.\</c> before a drive as that drive's path, before anything
    /// else (a volume, GLOBALROOT, a pipe, a device) refused as a device path, with that reason. Any other shape is
    /// judged by <see cref="RuleIn"/> after the path is made full. -1 for no rule.
    /// </summary>
    private static (string Plain, int Rule) Plain(string path)
    {
        var plain = path.Trim();
        if (plain.Length >= 4 && (plain[0] is '\\' or '/') && (plain[1] is '\\' or '/') && (plain[2] is '?' or '.') && (plain[3] is '\\' or '/'))
        {
            var rest = plain[4..];
            if (rest.Length >= 4 && rest[..3].Equals("UNC", StringComparison.OrdinalIgnoreCase) && (rest[3] is '\\' or '/'))
            {
                return (@"\\" + rest[4..], -1);
            }

            if (rest.Length >= 2 && char.IsAsciiLetter(rest[0]) && rest[1] == ':' && (rest.Length == 2 || rest[2] is '\\' or '/'))
            {
                return (rest.Length == 2 ? rest + @"\" : rest, -1);
            }

            return (plain, 9);
        }

        return (plain, -1);
    }

    /// <summary>A drive's full path, <c>C:\</c> and below: the one shape the rules judge.</summary>
    private static bool IsDrivePath(string full) =>
        full.Length >= 3 && char.IsAsciiLetter(full[0]) && full[1] == ':' && full[2] == '\\';

    /// <summary>Whether the drive of a drive's path is a mapped network drive: asking the drive's kind touches no network.</summary>
    private static bool IsNetworkDrive(string full)
    {
        try
        {
            return new DriveInfo(full[..3]).DriveType == DriveType.Network;
        }
        catch (ArgumentException)
        {
            return true;
        }
    }

    private static bool Named(string part, string name) => string.Equals(part, name, StringComparison.OrdinalIgnoreCase);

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

    /// <summary>
    /// The place Windows names for a drive's path (the look at 6da8155d, H1): the path, or for a place that does not
    /// exist yet its nearest existing parent, opened for its attributes alone (a folder with backup semantics) and asked
    /// for its final path, the rest of the path put after it; <c>\\?\</c> taken off, <c>\\?\UNC\</c> made a share's path.
    /// So an 8.3 name, a junction, a junction through a junction, a symbolic link and Windows' own legacy junctions are
    /// judged as the place they reach. Null when not even the drive's root opens.
    /// </summary>
    private static string? FinalPath(string full)
    {
        var rest = new Stack<string>();
        var now = Path.TrimEndingDirectorySeparator(full);
        while (true)
        {
            if (FinalOf(now) is { } final)
            {
                return rest.Aggregate(final, Path.Combine);
            }

            if (Path.GetDirectoryName(now) is not { } parent)
            {
                return null;
            }

            rest.Push(Path.GetFileName(now));
            now = parent;
        }
    }

    /// <summary>The final path of one place that exists, as a drive's or a share's path; null when it cannot be opened.</summary>
    private static string? FinalOf(string place)
    {
        using var handle = CreateFileW(place, FileReadAttributes, FileShareAll, 0, OpenExisting, FileFlagBackupSemantics, 0);
        if (handle.IsInvalid)
        {
            return null;
        }

        var buffer = new StringBuilder(1024);
        var length = GetFinalPathNameByHandleW(handle, buffer, buffer.Capacity, 0);
        if (length == 0 || length >= buffer.Capacity)
        {
            return null;
        }

        var final = buffer.ToString();
        return final.StartsWith(@"\\?\UNC\", StringComparison.OrdinalIgnoreCase) ? @"\\" + final[8..]
            : final.StartsWith(@"\\?\", StringComparison.Ordinal) ? final[4..]
            : final;
    }

    private const uint FileReadAttributes = 0x80;
    private const uint FileShareAll = 0x7;
    private const uint OpenExisting = 3;
    private const uint FileFlagBackupSemantics = 0x02000000;

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFileW(string name, uint access, uint share, nint security, uint disposition, uint flags, nint template);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int GetFinalPathNameByHandleW(SafeFileHandle handle, StringBuilder path, int length, uint flags);
}
