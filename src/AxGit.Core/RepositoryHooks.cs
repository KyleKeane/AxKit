using System.Text;
using AxKit.Core;

namespace AxGit.Core;

/// <summary>Where a hook or a program of Repository hooks comes from: a file of the hooks folder, a hook of the settings, a program setting.</summary>
public enum HookSource
{
    Folder,
    Settings,
    Program,
}

/// <summary>
/// One hook or program of Repository hooks (SPEC.md AG-1.6d): where it comes from, its name ("pre-commit",
/// "lint", "filter.x.clean") and the command Open in axTerminal hands over, its program and then its arguments,
/// one each (empty where there is none to hand: a hook of the settings without a command).
/// </summary>
public sealed record HookItem(HookSource Source, string Name, IReadOnlyList<string> Command)
{
    /// <summary>The command as the text and the question show it: the parts with a space between, one with a space or nothing in it in double quotes, every unseen character written out.</summary>
    public string CommandText => DisplayText.VisibleCommand(string.Join(' ', Command.Select(part => part.Length == 0 || part.Any(char.IsWhiteSpace) ? $"\"{part}\"" : part)));
}

/// <summary>
/// Repository hooks (SPEC.md AG-1.6d): one plain text of what the repository would run and axGIT never runs, built
/// from git's own answers (the hooks folder git names, the settings git listed) and the files of that folder, read by
/// axGIT only as text to show: a line at the top that this is the repository's code (<see cref="GitTrust.ReportHead"/>),
/// then each hook of the hooks folder with its event, path and whole text (a file that is not text named with its
/// size, never shown), each hook of the settings with its events and command, and each program setting of the
/// repository's own settings with its value and the file git says it came from. <see cref="ItemAt"/> gives the hook
/// or program a line of the text belongs to, for Open in axTerminal. Pure but for the reads of the hooks folder.
/// </summary>
public sealed class RepositoryHooks
{
    /// <summary>How much of a hook's file is read and shown.</summary>
    public const int Largest = 64 * 1024;

    private readonly List<(int First, int Last, HookItem Item)> _ranges;

    private RepositoryHooks(string text, List<(int, int, HookItem)> ranges, IReadOnlyList<HookItem> items)
    {
        Text = text;
        _ranges = ranges;
        Items = items;
    }

    /// <summary>The whole text, its lines ended by line feeds.</summary>
    public string Text { get; }

    /// <summary>Every hook and program the text names, in its order.</summary>
    public IReadOnlyList<HookItem> Items { get; }

    /// <summary>The hook or program whose part of the text holds the line <paramref name="line"/> (from 0, counted by the line feeds of <see cref="Text"/>); null for a line of no item's.</summary>
    public HookItem? ItemAt(int line) => _ranges.FirstOrDefault(range => line >= range.First && line <= range.Last).Item;

    /// <summary>The part of the text that is <paramref name="item"/>'s, its lines joined by line feeds.</summary>
    public string PartOf(HookItem item) =>
        _ranges.FirstOrDefault(range => range.Item == item) is { Item: not null } range
            ? string.Join('\n', Text.Split('\n')[range.First..(range.Last + 1)])
            : string.Empty;

    /// <summary>
    /// The shell git runs a program setting with on Windows: Git for Windows' own <c>bin\sh.exe</c> beside its
    /// <c>cmd</c> folder, where <see cref="GitRunner.Program"/> is found; <c>sh</c> where there is none.
    /// </summary>
    public static string Shell
    {
        get
        {
            var folder = Path.GetDirectoryName(Path.GetDirectoryName(GitRunner.Program));
            var shell = folder is null ? null : Path.Combine(folder, "bin", "sh.exe");
            return shell is not null && File.Exists(shell) ? shell : "sh"; // Not a path of the repository's: Git for Windows' own shell.
        }
    }

    /// <summary>
    /// The events of the hooks in <paramref name="folder"/>, the hooks folder git named: each name of
    /// <see cref="GitTrust.HookNames"/> with a file of that name, or of that name and <see cref="GitTrust.HookExtension"/>.
    /// None where the folder is not there, is a link, or is a place axGIT does not read (<see cref="RepositoryFiles.Place"/>).
    /// </summary>
    public static IReadOnlyList<(string Event, string Path)> FolderHooks(string? folder, string root) =>
        FolderOf(folder, root) is { Files: var files } ? files : [];

    /// <summary>The hooks folder's files, or why none are listed.</summary>
    private static (string? Note, IReadOnlyList<(string Event, string Path)> Files) FolderOf(string? folder, string root)
    {
        if (folder is null)
        {
            return ("git named no hooks folder.", []);
        }

        if (RepositoryFiles.Place(folder, root) is not { } full)
        {
            return ($"It is {RepositoryFiles.NotRead}, so its hooks are not listed here.", []);
        }

        if (RepositoryFiles.Attributes(full) is not { } kind || !kind.HasFlag(FileAttributes.Directory))
        {
            return ("It is not there, so there are no hooks in it.", []);
        }

        if (kind.HasFlag(FileAttributes.ReparsePoint))
        {
            return ("It is a link, which axGIT does not follow, so its hooks are not listed here.", []);
        }

        HashSet<string> names;
        try
        {
            names = new HashSet<string>(RepositoryFiles.FileNames(full), StringComparer.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return ($"It cannot be listed ({ex.Message}).", []);
        }

        var files = new List<(string, string)>();
        foreach (var hook in GitTrust.HookNames)
        {
            var name = names.Contains(hook) ? hook : names.Contains(hook + GitTrust.HookExtension) ? hook + GitTrust.HookExtension : null;
            if (name is not null)
            {
                files.Add((hook, Path.Combine(full, name)));
            }
        }

        return (null, files);
    }

    /// <summary>
    /// The text of Repository hooks for the repository at <paramref name="root"/>: <paramref name="folder"/> the hooks
    /// folder git named (null where it named none), <paramref name="listed"/> the settings git listed, and
    /// <paramref name="shell"/> the shell a program setting is handed to axTerminal with (<see cref="Shell"/>).
    /// </summary>
    public static RepositoryHooks Make(string root, string? folder, IReadOnlyList<ListedSetting> listed, string shell)
    {
        var lines = new List<string> { $"Repository hooks of {root}", GitTrust.ReportHead, string.Empty };
        var ranges = new List<(int, int, HookItem)>();
        var items = new List<HookItem>();

        void Add(HookItem item, IEnumerable<string> part)
        {
            var first = lines.Count;
            lines.AddRange(part);
            ranges.Add((first, lines.Count - 1, item));
            items.Add(item);
            lines.Add(string.Empty);
        }

        var (note, files) = FolderOf(folder, root);
        lines.Add($"The hooks folder, as git names it: {folder ?? "none"}");
        if (note is not null)
        {
            lines.Add(note);
        }

        lines.Add(string.Empty);
        foreach (var (hook, path) in files)
        {
            var item = new HookItem(HookSource.Folder, hook, ["git", "hook", "run", hook]);
            Add(item, [$"Hook {hook}, a file of the hooks folder", $"Event: {hook}", $"Path: {path}", $"Open in axTerminal types: {item.CommandText}", .. FileLines(path), $"End of the hook {hook}."]);
        }

        foreach (var name in GitTrust.SettingsHookNames(listed))
        {
            var own = listed.Where(setting => !setting.Scope.Equals("command", StringComparison.OrdinalIgnoreCase)
                && setting.Name.StartsWith($"hook.{name}.", StringComparison.OrdinalIgnoreCase) && setting.Name.Length > name.Length + 6
                && !setting.Name[(name.Length + 6)..].Contains('.')).ToList();
            var command = own.LastOrDefault(setting => setting.Name.EndsWith(".command", StringComparison.OrdinalIgnoreCase))?.Value;
            var events = own.Where(setting => setting.Name.EndsWith(".event", StringComparison.OrdinalIgnoreCase) && setting.Value.Length > 0).Select(setting => setting.Value).Distinct(StringComparer.Ordinal).ToList();
            var item = new HookItem(HookSource.Settings, name, command is null ? [] : [shell, "-c", command]);
            Add(item, [
                $"Hook {name}, of the settings",
                $"Events: {(events.Count == 0 ? "none" : string.Join(", ", events))}",
                $"Command: {(command is null ? "none" : DisplayText.VisibleCommand(command))}",
                .. own.Select(setting => setting.Origin).Distinct(StringComparer.Ordinal).Select(origin => $"From: {Origin(origin)}"),
                command is null ? "Open in axTerminal has no command to type for it." : $"Open in axTerminal types: {item.CommandText}",
            ]);
        }

        foreach (var setting in GitTrust.RepositoryPrograms(listed).Where(setting => !setting.Name.Equals("core.hookspath", StringComparison.OrdinalIgnoreCase) && !setting.Name.StartsWith("hook.", StringComparison.OrdinalIgnoreCase)))
        {
            var item = new HookItem(HookSource.Program, setting.Name, setting.Value.Length == 0 ? [] : [shell, "-c", setting.Value]);
            Add(item, [
                $"Program {setting.Name}, of the repository's settings",
                $"Value: {(setting.Value.Length == 0 ? "empty" : DisplayText.VisibleCommand(setting.Value))}",
                $"From: {Origin(setting.Origin)}",
                setting.Value.Length == 0 ? "Open in axTerminal has no command to type for it." : $"Open in axTerminal types: {item.CommandText}",
            ]);
        }

        if (items.Count == 0)
        {
            lines.Add(GitTrust.ReportEmpty);
        }

        return new RepositoryHooks(string.Join('\n', lines).TrimEnd('\n'), ranges, items);
    }

    /// <summary>
    /// Save repository hooks as text: the text written as a .txt file of its own in <paramref name="folder"/> (axGIT's
    /// folder of the user's Documents\axKit, bundle AX-5.11), named by the repository's folder and the time
    /// <paramref name="now"/>, with Windows' line ends; its path. Throws as a file's write does.
    /// </summary>
    public string Save(string root, string folder, DateTime now)
    {
        var file = Path.Combine(folder, $"{PathName.Of(root)} repository hooks {now:yyyy-MM-dd HHmmss}.txt");
        Directory.CreateDirectory(folder); // Not a path of the repository's: axGIT's folder of the user's Documents\axKit.
        File.WriteAllText(file, Text.Replace("\n", "\r\n") + "\r\n"); // Not a path of the repository's: a file of axGIT's folder of the user's Documents\axKit.
        return file;
    }

    /// <summary>The option of axTerminal's command line after which every argument is a part of the command (axTerminal's SPEC AT-1.5a), which puts the command into its field and never sends it.</summary>
    public const string TerminalCommandOption = "--command";

    /// <summary>The arguments of the axTerminal window Open in axTerminal starts for <paramref name="item"/>: the repository's folder, then <see cref="TerminalCommandOption"/> and each part of its command as an argument of its own.</summary>
    public static IReadOnlyList<string> TerminalArguments(string root, HookItem item) => [root, TerminalCommandOption, .. item.Command];

    /// <summary>Where git says a setting came from, "file:.git/config", as the text says it: the file alone.</summary>
    private static string Origin(string origin) =>
        DisplayText.Visible(origin.StartsWith("file:", StringComparison.Ordinal) ? origin["file:".Length..] : origin.Length == 0 ? "not said" : origin);

    /// <summary>A hook's file as lines of the text: its whole text up to <see cref="Largest"/>, every unseen character written out; a link, a file that is not text, or one that cannot be read named, never shown.</summary>
    private static IReadOnlyList<string> FileLines(string path)
    {
        if (RepositoryFiles.Attributes(path) is { } kind && kind.HasFlag(FileAttributes.ReparsePoint))
        {
            return ["Its text: not shown, since the file is a link, which axGIT does not read through."];
        }

        byte[] bytes;
        long size;
        try
        {
            (bytes, size) = RepositoryFiles.Start(path, Largest);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return [$"Its text: not shown, since it cannot be read ({ex.Message})."];
        }

        if (Array.IndexOf(bytes, (byte)0, 0, Math.Min(bytes.Length, 8000)) >= 0)
        {
            return [$"Its text: not shown, since the file is not text, {FileSize.Text(size)}."];
        }

        var text = new UTF8Encoding(false).GetString(bytes).Replace("\r\n", "\n").TrimEnd('\n');
        var lines = new List<string> { $"Its text, {FileSize.Text(size)}:" };
        lines.AddRange(text.Split('\n').Select(DisplayText.VisibleLine));
        if (size > Largest)
        {
            lines.Add($"(cut after {FileSize.Text(Largest)})");
        }

        return lines;
    }
}
