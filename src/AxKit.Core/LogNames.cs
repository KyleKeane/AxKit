using System.Text.RegularExpressions;

namespace AxKit.Core;

/// <summary>
/// What a line of an app's log may hold of a file, a folder, a program and a starting line (docs/axKit/SPEC.md AX-5.1a;
/// the maintainer's answers of 2026-12-25 to the data audit, questions 3 and 11): the one place that decides it, so that
/// no caller writes a name of its own. A normal log names no path and no program: a file is its kind and the length of
/// its name ("a .md file, its name 9 characters"), a folder and a program the same. Options, Developer, Detailed log
/// (<see cref="BundleSettings.DetailedLog"/>, off at first) turns the full names on, for chasing a fault. A starting line
/// (a shell's, a server's, Claude Code's) is never logged beyond its program's name, whatever the switch: it can hold a
/// token. <see cref="Log"/> also puts every line through <see cref="WithoutPaths(string, bool)"/>, so that a full path
/// in an exception's text or a failure sentence is written the same way. Tested in <c>tests/AxKit.Tests/LogNamesTests</c>.
/// </summary>
public static partial class LogNames
{
    private static readonly object SettingsGate = new();

    /// <summary>The time the bundle's file was last written when this process last read the switch; null before the first read.</summary>
    private static DateTime? _settingsStamp;

    private static bool _detailed;

    /// <summary>The bundle's settings file the switch is read from: the user's, or a test's own.</summary>
    public static string SettingsPath { get; set; } = BundleSettings.DefaultPath;

    /// <summary>
    /// Whether the log names files, folders and programs in full: the bundle's switch, read again whenever its file
    /// changed since the last read, so that a switch turned in one window holds in every other from its next line.
    /// Without the file, or with one that cannot be read, it is off.
    /// </summary>
    public static bool Detailed
    {
        get
        {
            lock (SettingsGate)
            {
                try
                {
                    var path = SettingsPath;
                    var stamp = System.IO.File.Exists(path) ? System.IO.File.GetLastWriteTimeUtc(path) : DateTime.MinValue;
                    if (stamp != _settingsStamp)
                    {
                        // The stamp first: reading the file may write a line of the log, which asks again.
                        _settingsStamp = stamp;
                        _detailed = stamp != DateTime.MinValue && SettingsFile.Load<BundleSettings>(path, out _).DetailedLog;
                    }
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    // The settings could not be read this time: the switch stays as it was.
                }

                return _detailed;
            }
        }
    }

    /// <summary>A file as the log names it now (<see cref="Detailed"/>).</summary>
    public static string File(string? path) => File(path, Detailed);

    /// <summary>A file: its full path when <paramref name="detailed"/>, else "a .md file, its name 9 characters"; "no file" for none.</summary>
    public static string File(string? path, bool detailed) => Shown(NameKind.File, path, detailed);

    /// <summary>A folder as the log names it now (<see cref="Detailed"/>).</summary>
    public static string Folder(string? path) => Folder(path, Detailed);

    /// <summary>A folder: its full path when <paramref name="detailed"/>, else "a folder, its name 9 characters"; "no folder" for none.</summary>
    public static string Folder(string? path, bool detailed) => Shown(NameKind.Folder, path, detailed);

    /// <summary>A program as the log names it now (<see cref="Detailed"/>).</summary>
    public static string Program(string? name) => Program(name, Detailed);

    /// <summary>
    /// A program, by a process's name or a path to it: the name as given when <paramref name="detailed"/>, else "a .exe
    /// program, its name 8 characters" or "a program, its name 7 characters"; "no program" for none.
    /// </summary>
    public static string Program(string? name, bool detailed) => Shown(NameKind.Program, name, detailed);

    /// <summary>A starting line as the log names it now (<see cref="Detailed"/>).</summary>
    public static string StartLine(string? commandLine) => StartLine(commandLine, Detailed);

    /// <summary>
    /// A command line that starts a program (axTerminal's shell, axMCP's server, Claude Code): never more than the
    /// program's name, whatever the switch, since an argument can be a token (the maintainer's answer of 2026-12-25, data
    /// audit question 11): the program's file name when <paramref name="detailed"/>, else as <see cref="Program(string?, bool)"/>.
    /// The program is the line's first word, quoted or not.
    /// </summary>
    public static string StartLine(string? commandLine, bool detailed)
    {
        // Security rule SR-125: A line of the normal log names no path and no program.
        var program = FirstWord(commandLine ?? string.Empty);
        return Shown(NameKind.Program, program.Length == 0 ? null : NameOf(program), detailed);
    }

    /// <summary>A line as the log writes it now (<see cref="Detailed"/>).</summary>
    public static string WithoutPaths(string line) => WithoutPaths(line, Detailed);

    /// <summary>The line of <see cref="WithoutPaths(string, bool)"/> with this account's profile folder and Program Files folders.</summary>
    public static string WithoutPaths(string line, bool detailed) =>
        WithoutPaths(line, detailed, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ProgramFolders());

    /// <summary>
    /// A line with every full path in it (a drive's, "C:\..." or "C:/...", a network share's, "\\server\...", and either
    /// with Windows' long-path mark, "\\?\") written as <see cref="File(string?, bool)"/> writes it, unless
    /// <paramref name="detailed"/>. A path in quotes is taken to its closing quote of the same kind, so that a path with
    /// spaces, or with the other quote, in an exception's text goes whole; one without quotes ends at a space, but the
    /// <paramref name="profile"/> folder and the <paramref name="programFolders"/> (Program Files) are taken whole first,
    /// spaces and all, so that an account's folder named with two words leaves neither behind. A stack frame's file under axKit's own
    /// source ("...\src\AxKit.Core\Log.cs:line 42") keeps its name from <c>src</c> on: it is no user's.
    /// </summary>
    public static string WithoutPaths(string line, bool detailed, string? profile, IReadOnlyList<string> programFolders)
    {
        if (detailed || line.Length == 0)
        {
            return line;
        }

        // The folders with spaces become words without, which the patterns take as part of a path and Restore gives back.
        var tokens = new List<(string Token, string Name)>();
        var profileName = Path.GetFileName((profile ?? string.Empty).TrimEnd('\\', '/'));
        if (profileName.Length > 0)
        {
            line = Redaction.WithoutProfile(line, profile);
            tokens.Add((UserToken, profileName));
        }

        var number = 0;
        foreach (var folder in programFolders.Where(folder => folder.Length > 3).Distinct(StringComparer.OrdinalIgnoreCase).OrderByDescending(folder => folder.Length))
        {
            var token = $"<programs{++number}>";
            line = Regex.Replace(line, Regex.Escape(folder.TrimEnd('\\')), Path.GetPathRoot(folder) + token, RegexOptions.IgnoreCase);
            tokens.Add((token, Path.GetFileName(folder.TrimEnd('\\'))));
        }

        line = QuotedPathRegex().Replace(line, match => match.Groups["quote"].Value + File(Restore(match.Groups["path"].Value, tokens), detailed: false) + match.Groups["quote"].Value);
        var text = line;
        return PathRegex().Replace(line, match =>
        {
            // A sentence's stop or comma right after a path is the sentence's, not the path's.
            var found = match.Value.TrimEnd('.', ',', ';', ')');
            var rest = match.Value[found.Length..];
            var path = Restore(found, tokens);
            var source = path.LastIndexOf(@"\src\Ax", StringComparison.OrdinalIgnoreCase);
            if (source >= 0 && path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)
                && string.CompareOrdinal(text, match.Index + match.Length, ":line ", 0, 6) == 0)
            {
                return path[(source + 1)..] + rest;
            }

            return File(path, detailed: false) + rest;
        });
    }

    /// <summary>The word <see cref="Redaction.WithoutProfile"/> puts in place of the profile folder's own name.</summary>
    private const string UserToken = "<user>";

    /// <summary>The Program Files folders of this computer, the longest first where one holds another.</summary>
    private static IReadOnlyList<string> ProgramFolders() =>
        [Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)];

    /// <summary>A path found with the folders' words in it, given back its folders' own names.</summary>
    private static string Restore(string path, List<(string Token, string Name)> tokens)
    {
        foreach (var (token, name) in tokens)
        {
            path = path.Replace(token, name, StringComparison.Ordinal);
        }

        return path;
    }

    /// <summary>
    /// A path inside axKit's own folders (<see cref="AppPaths.SettingsFolder"/>, <see cref="AppPaths.LocalFolder"/>, the
    /// program's folder): the folder by its name, then what axKit names itself as it is, a file or folder directly in
    /// one of them or a file directly in <c>logs</c> ("axKit's settings folder, axList.json"); deeper, where a name can be
    /// the user's (a recording saved under a name typed, a report named after its title, a sound put in
    /// <c>sounds</c>), the first folder and then the last part's kind and length ("axKit's local folder, recordings, a
    /// .vt file, its name 12 characters"). Null for any other path. Read at each call, so that nothing here runs before
    /// AppPaths is made.
    /// </summary>
    private static string? InOwnFolder(string path, NameKind kind)
    {
        path = path.Replace('/', '\\');
        if (path.StartsWith(@"\\?\", StringComparison.Ordinal))
        {
            path = path[4..];
        }

        foreach (var (folder, name) in new[] { (AppPaths.SettingsFolder, "axKit's settings folder"), (AppPaths.LocalFolder, "axKit's local folder"), (Path.GetDirectoryName(AppPaths.InstalledExe), "axKit's program folder") })
        {
            if (string.IsNullOrEmpty(folder))
            {
                continue;
            }

            var top = folder.TrimEnd('\\');
            if (path.TrimEnd('\\').Equals(top, StringComparison.OrdinalIgnoreCase))
            {
                return name;
            }

            if (path.StartsWith(top + @"\", StringComparison.OrdinalIgnoreCase))
            {
                var parts = path[(top.Length + 1)..].TrimEnd('\\').Split('\\');
                if (parts.Length == 1 || (parts.Length == 2 && folder.Equals(AppPaths.LocalFolder, StringComparison.OrdinalIgnoreCase) && parts[0].Equals("logs", StringComparison.OrdinalIgnoreCase)))
                {
                    return name + ", " + string.Join(@"\", parts);
                }

                return name + ", " + parts[0] + ", " + Shown(kind, parts[^1], detailed: false);
            }
        }

        return null;
    }

    private enum NameKind
    {
        File,
        Folder,
        Program,
    }

    /// <summary>The one redaction of a name: the value as given when detailed, else its kind and the length of its name.</summary>
    private static string Shown(NameKind kind, string? value, bool detailed)
    {
        var word = kind switch { NameKind.File => "file", NameKind.Folder => "folder", _ => "program" };
        if (string.IsNullOrWhiteSpace(value))
        {
            return "no " + word;
        }

        // Security rule SR-125: A line of the normal log names no path and no program.
        if (detailed)
        {
            return value;
        }

        if (kind != NameKind.Program && InOwnFolder(value, kind) is { } own)
        {
            return own;
        }

        var name = NameOf(value);
        if (name.Length == 0)
        {
            return $"a drive's top {word}";
        }

        var extension = kind == NameKind.Folder ? string.Empty : Path.GetExtension(name).ToLowerInvariant();
        return extension.Length > 1
            ? $"a {extension} {word}, its name {name.Length} characters"
            : $"a {word}, its name {name.Length} characters";
    }

    /// <summary>The last part of a path, a trailing separator left out.</summary>
    private static string NameOf(string value) => Path.GetFileName(value.Trim().TrimEnd('\\', '/'));

    private static string FirstWord(string line)
    {
        line = line.TrimStart();
        if (line.StartsWith('"'))
        {
            var end = line.IndexOf('"', 1);
            return end < 0 ? line[1..] : line[1..end];
        }

        var space = line.IndexOfAny([' ', '\t']);
        return space < 0 ? line : line[..space];
    }

    // The start of a full path: a long path's share (\\?\UNC\server\), a drive (C:\ or C:/, with or without the long-path
    // mark \\?\; its letter stands alone, so that "https://" is no path) or a share (\\server\, never \\?\). Each run is
    // bounded (a share's name, the path's length), so that a long line costs no more than its length times a little.
    private const string PathStart = @"(?:\\\\\?\\UNC\\[^\\/\s'""<>|*?:]{1,255}\\|(?:\\\\\?\\)?(?<![A-Za-z0-9])[A-Za-z]:[\\/]|\\\\[^\\/\s'""<>|*?:]{1,255}\\)";

    // A full path in single or double quotes, taken to the closing quote of the same kind (the other quote is part of it).
    // A quote followed by a letter or a digit is the path's own ("C:\work\John's notes\plan.md" in .NET's single quotes).
    [GeneratedRegex(@"(?<quote>['""])(?<path>" + PathStart + @"(?:(?!\k<quote>(?![A-Za-z0-9]))[^\r\n]){0,1000})\k<quote>(?![A-Za-z0-9])")]
    private static partial Regex QuotedPathRegex();

    // A full path without quotes, to the first space, quote or character no path holds; the words that stand for the
    // profile folder and the Program Files folders (WithoutPaths) are part of it.
    [GeneratedRegex(PathStart + @"(?:<user>|<programs\d>|[^\s'""<>|*?:]){0,1000}")]
    private static partial Regex PathRegex();
}
