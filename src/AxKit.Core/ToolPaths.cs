using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace AxKit.Core;

/// <summary>
/// The paths axKit Tools never reach, whoever answers (docs/axKit/mcp.md MC-7.0): a path a
/// run through axKit Tools opens, lists, reads or writes is refused, with no question, when it is in axKit's own folders
/// (the settings folder, with mcp.json and consent.json, the local folder, with the logs, and the folder of the files
/// Claude Code reads at its start, which name the programs it starts), inside any folder named
/// <c>.claude</c> or <c>.git</c> at any depth or in Git's second folder of user settings (<c>.config\git</c>), a file
/// named <c>.mcp.json</c>, <c>.claude.json</c>, <c>.gitconfig</c> or <c>.gitmodules</c>, a rule file of Claude Code
/// (CLAUDE.md, CLAUDE.local.md) anywhere, a file with a second name (a hard link), or on the network. One function
/// judges a place (<see cref="Judge"/>): the path's shape first, fail closed (a drive's
/// path, <c>C:\...</c>, or a share's, which is the network; every other shape a device path), then the rules on the
/// path as given, on the place every link in it leads to (each link read from its own data, one step at a time, so that
/// a link to a share is refused before anything is asked of it), and on the place Windows itself names when the path
/// or its nearest existing parent is opened (its final path: an 8.3 name, a junction, a junction through a junction,
/// Windows' own <c>Application Data</c>); a place whose final path cannot be had is refused.
/// Every door asks it: the reads and opens (<see cref="ToolDoor.PathCheck"/>, an app's start), the writes
/// (<see cref="ToolDoor.WriteCheck"/>), <c>axkit_open</c> and the commands that take a path. The rules are the closed
/// list <see cref="Rules"/>, pure in <see cref="RuleIn"/> and tested over a table in <c>ToolPathsTests</c>. A file the
/// user opened himself is no tool's path, and stays readable as it was.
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
        "a rule file of Claude Code, which it reads as standing instructions in its folder and the folders below and above it",
        "a .claude.json file, where Claude Code keeps the tools it may start and the folders it trusts",
        "a .gitconfig file, Git's settings, which can name programs Git runs",
        "a .gitmodules file, which names the addresses Git fetches a repository's parts from",
        "a file's alternate data stream, a second content hidden behind the file's name",
        "a device path, which names no file or folder on a drive",
        "a network path, which axKit Tools never open; open it yourself",
        "inside a .config\\git folder, Git's second place of user settings, which can name programs Git runs",
        "a place whose true path Windows does not give, so axKit Tools cannot judge it",
        "a file with a second name, a hard link, which can be a file axKit Tools never reach under another name",
    ];

    /// <summary>The rule of a place whose final path cannot be had: refused, fail closed.</summary>
    public const int Unjudged = 12;

    /// <summary>The rule of a file with more than one name.</summary>
    public const int HardLink = 13;

    /// <summary>The rule of the network.</summary>
    public const int Network = 10;

    /// <summary>The words of a refusal: the path and the rule.</summary>
    public static string Words(string path, int rule) => $"Not done: axKit Tools never reach {path}: it is {Rules[rule]}.";

    /// <summary>
    /// The places the rules ask about: axKit's settings folder, its local folder, and the folder of the files Claude
    /// Code reads at its start (<see cref="AppPaths.ClaudeCodeFilesFolder"/>), which name the programs Claude Code starts.
    /// </summary>
    public sealed record Places(string SettingsFolder, string LocalFolder, string ClaudeCodeFolder);

    /// <summary>
    /// The places as they are for this process: the user's (or a test run's, <see cref="AppPaths"/>). Settable for the
    /// unit tests alone, which give folders of their own, so that no test reads or reaches the user's files.
    /// </summary>
    public static Places Folders { get; set; } = new(AppPaths.SettingsFolder, AppPaths.LocalFolder, AppPaths.ClaudeCodeFilesFolder);

    /// <summary>axKit's own folders, the settings folder, the local folder and Claude Code's files' folder, as <see cref="Folders"/> gives them.</summary>
    public static IReadOnlyList<string> AxKitFolders => [Folders.SettingsFolder, Folders.LocalFolder, Folders.ClaudeCodeFolder];

    /// <summary>The refusal of <see cref="RuleIn"/>'s rule in its words, or null when no rule refuses the path as written.</summary>
    public static string? RefusalIn(string path, IReadOnlyList<string> axKitFolders) =>
        RuleIn(path, axKitFolders) is var rule && rule >= 0 ? Words(path, rule) : null;

    /// <summary>
    /// Which rule of <see cref="Rules"/> refuses the path as written, -1 when none does; nothing on the disk is asked.
    /// <paramref name="axKitFolders"/> are axKit's own folders. The known prefixes are read first (<see cref="Plain"/>),
    /// then the path is made full, so that a relative path or one with <c>..</c> in it is judged where it leads; then its
    /// shape, fail closed: a drive's path (<c>C:\...</c>) is judged by the rules, a share's (<c>\\host\share\...</c>) is
    /// the network, and every other shape (<c>\??\</c>, a volume, a device, a prefix nobody named yet) is a device path.
    /// </summary>
    public static int RuleIn(string path, IReadOnlyList<string> axKitFolders)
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

        // Security rule SR-27: A network path, a device path.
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
        // Security rule SR-24: axKit's own folders (its settings, its consent file, its logs) are never reached through axKit Tools.
        if (axKitFolders.Any(folder => IsUnder(trimmed, folder)))
        {
            return 0;
        }

        var parts = trimmed.Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries);
        // Every part but the drive: a folder named .claude or .git, or the path itself one (the folder is the place).
        // Security rule SR-25: The files Claude Code obeys (a .claude folder, .mcp.json, .claude.json, a CLAUDE.md or CLAUDE.local.md anywhere) are never reached through axKit Tools.
        if (parts.Skip(1).Any(part => Named(part, ".claude")))
        {
            return 1;
        }

        // Security rule SR-26: Git's settings and history (a .git folder, .gitconfig, .gitmodules, a .config\git folder) are never reached through axKit Tools.
        if (parts.Skip(1).Any(part => Named(part, ".git")))
        {
            return 2;
        }

        // Git for Windows reads <home>\.config\git\config as well as .gitconfig.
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
        // folder above it; which folders it works in is a list that changes, so a rule file is refused anywhere (a
        // capped list of recent folders would miss some).
        if (Named(name, "CLAUDE.md") || Named(name, "CLAUDE.local.md"))
        {
            return 4;
        }

        return -1;
    }

    /// <summary>
    /// The one judgement of a place a run through axKit Tools reaches: the refusal, or null when the run may reach it.
    /// Asked by every door, the reads and the writes alike, over axKit's own folders (<see cref="JudgeIn"/>).
    /// </summary>
    public static string? Judge(string path) => Judgement(path)?.Words;

    /// <summary><see cref="Judge"/> with the rule that refused, for the door that tells axKit's own folders from the rest.</summary>
    public static (int Rule, string Words)? Judgement(string path) => JudgementIn(path, AxKitFolders);

    /// <summary><see cref="Judge"/> over the folders handed in, so that a test gives its own.</summary>
    public static string? JudgeIn(string path, IReadOnlyList<string> axKitFolders) =>
        JudgementIn(path, axKitFolders)?.Words;

    /// <summary>
    /// The judgement, in order: the rules on the path as written (<see cref="RuleIn"/>, its shape first, fail closed);
    /// a drive that is the network refused; then the place every link in it leads to, each link read from its own data
    /// one step at a time (<see cref="Followed"/>: a link to a share refused there, before anything is asked of it); then
    /// the place Windows names when it opens what the links lead to, or its nearest existing parent with the rest after
    /// it (<see cref="FinalPath"/>), refused when it cannot be had or names a file with a second name. A refusal by a
    /// place reached names both, "X, which leads to Y".
    /// </summary>
    public static (int Rule, string Words)? JudgementIn(string path, IReadOnlyList<string> axKitFolders)
    {
        var rule = RuleIn(path, axKitFolders);
        if (rule >= 0)
        {
            return (rule, Words(path, rule));
        }

        // RuleIn has made it full and found a drive's path.
        var full = Path.GetFullPath(Plain(path).Plain);
        if (IsNetworkDrive(full))
        {
            return (Network, Words(path, Network));
        }

        var (led, linkRule) = Followed(full);
        if (linkRule >= 0)
        {
            return (linkRule, Words(led is null ? path : path + ", which leads to " + led, linkRule));
        }

        if (led is not null && RuleIn(led, axKitFolders) is var there && there >= 0)
        {
            return (there, Words(path + ", which leads to " + led, there));
        }

        var (final, finalRule) = FinalPath(led ?? full);
        // Security rule SR-27: A network path, a device path.
        if (finalRule >= 0)
        {
            return (finalRule, Words(path, finalRule));
        }

        if (final is not null && RuleIn(final, axKitFolders) is var named && named >= 0)
        {
            return (named, Words(path + ", which leads to " + final, named));
        }

        return null;
    }

    /// <summary>
    /// Where a link's own text leads, read without opening anything it names: the place, made
    /// full against the link's folder when the text is relative, and the rule that refuses it at once: the network for a
    /// share however it is spelt (<c>\\host\share</c>, <c>\??\UNC\</c>, <c>\\?\UNC\</c>, <c>UNC\</c>) or a mapped network
    /// drive, a device path for anything that is no drive's path (a volume's name, a device). -1 for a drive's path.
    /// </summary>
    public static (string Place, int Rule) LinkLeadsTo(string target, string linkFolder)
    {
        var text = target.StartsWith(@"\??\", StringComparison.Ordinal) ? @"\\?\" + target[4..] : target;
        if (text.StartsWith(@"UNC\", StringComparison.OrdinalIgnoreCase))
        {
            return (@"\\" + text[4..], Network);
        }

        var (plain, spelling) = Plain(text);
        if (spelling >= 0)
        {
            return (text, spelling);
        }

        if (plain.StartsWith(@"\\", StringComparison.Ordinal) || plain.StartsWith("//", StringComparison.Ordinal))
        {
            return (plain, Network);
        }

        string full;
        try
        {
            full = Path.IsPathFullyQualified(plain) ? Path.GetFullPath(plain) : Path.GetFullPath(plain, linkFolder);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return (text, 9);
        }

        return !IsDrivePath(full) ? (full, 9)
            : IsNetworkDrive(full) ? (full, Network)
            : (full, -1);
    }

    /// <summary>
    /// The path a command that takes a path makes of a tool's text: quotes and spaces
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

    /// <summary>The most links one judgement follows, Windows' own limit for a path; past it the place is not judged, and refused.</summary>
    private const int MostLinks = 63;

    /// <summary>
    /// The place a drive's path leads to when a part of it is a link, with the rule that
    /// refuses it on the way, -1 when none does. Each part is asked whether it is a link without following it (its
    /// attributes and its own reparse data, nothing behind it opened); a link's text is judged by
    /// <see cref="LinkLeadsTo"/> before the walk goes on in the place it names, so a link to a share, a mapped network
    /// drive or a device is refused without a word sent to it, and a link inside the place a link leads to is followed
    /// in turn. The place is null when no part is a link. A part that cannot be read, or more than
    /// <see cref="MostLinks"/> links, is refused as a place that cannot be judged.
    /// </summary>
    private static (string? Led, int Rule) Followed(string full)
    {
        try
        {
            var root = Path.GetPathRoot(full) ?? string.Empty;
            var parts = new List<string>(full[root.Length..].Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries));
            var now = root;
            var links = 0;
            var at = 0;
            while (at < parts.Count)
            {
                var next = Path.Combine(now, parts[at]);
                at++;
                FileSystemInfo info = Directory.Exists(next) ? new DirectoryInfo(next) : new FileInfo(next);
                if (!info.Exists || info.LinkTarget is not { } target)
                {
                    now = next;
                    continue;
                }

                if (++links > MostLinks)
                {
                    return (null, Unjudged);
                }

                var (place, rule) = LinkLeadsTo(target, now);
                if (rule >= 0)
                {
                    return (place, rule);
                }

                // The walk starts again at the root of the place named, its parts before the rest of the path.
                var placeRoot = Path.GetPathRoot(place) ?? string.Empty;
                parts = [.. place[placeRoot.Length..].Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries), .. parts.Skip(at)];
                at = 0;
                now = placeRoot;
            }

            return (links > 0 ? now : null, -1);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return (null, Unjudged);
        }
    }

    /// <summary>
    /// The place Windows names for a drive's path: the path, or for a place that does not
    /// exist yet its nearest existing parent, opened for its attributes alone (a folder with backup semantics, through
    /// <c>\\?\</c> so that a path longer than Windows' old limit opens too) and asked for its final path, the rest of
    /// the path put after it; <c>\\?\</c> taken off, <c>\\?\UNC\</c> made a share's path. So an 8.3 name, a junction,
    /// a junction through a junction, a symbolic link and Windows' own legacy junctions are judged as the place they
    /// reach. Fail closed: <see cref="Unjudged"/> when a place that is there cannot be
    /// opened or has no final path Windows gives (a volume with no drive letter, refused for any reason but "not
    /// found"), and <see cref="HardLink"/> for a file with more than one name.
    /// </summary>
    private static (string? Final, int Rule) FinalPath(string full)
    {
        var rest = new Stack<string>();
        var now = Path.TrimEndingDirectorySeparator(full);
        while (true)
        {
            var (final, missing, links) = FinalOf(now);
            if (final is not null)
            {
                return links > 1 ? (final, HardLink) : (rest.Aggregate(final, Path.Combine), -1);
            }

            if (!missing || Path.GetDirectoryName(now) is not { } parent)
            {
                return (null, Unjudged);
            }

            rest.Push(Path.GetFileName(now));
            now = parent;
        }
    }

    /// <summary>
    /// The final path of one place as a drive's or a share's path, with how many names a file has (a folder counts one);
    /// <c>Missing</c> when Windows says it is not there, the one failure after which the parent is asked.
    /// </summary>
    private static (string? Final, bool Missing, uint Links) FinalOf(string place)
    {
        using var handle = CreateFileW(@"\\?\" + place, FileReadAttributes, FileShareAll, 0, OpenExisting, FileFlagBackupSemantics, 0);
        if (handle.IsInvalid)
        {
            return (null, Marshal.GetLastPInvokeError() is ErrorFileNotFound or ErrorPathNotFound, 0);
        }

        var buffer = new char[1024];
        var length = GetFinalPathNameByHandleW(handle, buffer, buffer.Length, 0);
        if (length >= buffer.Length)
        {
            // The length asked for, with its ending null.
            buffer = new char[length + 1];
            length = GetFinalPathNameByHandleW(handle, buffer, buffer.Length, 0);
        }

        if (length == 0 || length >= buffer.Length || !GetFileInformationByHandle(handle, out var information))
        {
            return (null, false, 0);
        }

        var final = new string(buffer, 0, length);
        final = final.StartsWith(@"\\?\UNC\", StringComparison.OrdinalIgnoreCase) ? @"\\" + final[8..]
            : final.StartsWith(@"\\?\", StringComparison.Ordinal) ? final[4..]
            : final;
        return (final, false, (information.FileAttributes & FileAttributeDirectory) != 0 ? 1 : information.NumberOfLinks);
    }

    private const uint FileReadAttributes = 0x80;
    private const uint FileShareAll = 0x7;
    private const uint OpenExisting = 3;
    private const uint FileFlagBackupSemantics = 0x02000000;
    private const uint FileAttributeDirectory = 0x10;
    private const int ErrorFileNotFound = 2;
    private const int ErrorPathNotFound = 3;

    /// <summary>BY_HANDLE_FILE_INFORMATION; its FILETIMEs are two DWORDs each, so the layout is packed at four.</summary>
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct ByHandleFileInformation
    {
        public uint FileAttributes;
        public long CreationTime;
        public long LastAccessTime;
        public long LastWriteTime;
        public uint VolumeSerialNumber;
        public uint FileSizeHigh;
        public uint FileSizeLow;
        public uint NumberOfLinks;
        public uint FileIndexHigh;
        public uint FileIndexLow;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFileW(string name, uint access, uint share, nint security, uint disposition, uint flags, nint template);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int GetFinalPathNameByHandleW(SafeFileHandle handle, [Out] char[] path, int length, uint flags);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetFileInformationByHandle(SafeFileHandle handle, out ByHandleFileInformation information);
}
