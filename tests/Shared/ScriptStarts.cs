using System.Text.RegularExpressions;

namespace AxKit.TestShared;

/// <summary>
/// The window starts of the window scripts under tests/scripts and tests/nvda-scripts, for the check that holds what a
/// start of an app must say: <c>StandInStartTests</c> (no script that is not live starts the real Claude Code). A line
/// is read as the runner's <c>Run.Step</c> reads it (src/AxAutomate.Core/Run.cs; the second look at 07535342, L4, and
/// at 1efae85d, L4): its <c>\uXXXX</c> escapes filled in as <c>ScriptLines.Filled</c> fills them, every "iffound" in
/// front taken away, then a step "start" or "launch", its words split as Windows splits a command line (white space
/// outside quotes, the quotes taken away). The app is resolved as <c>Dispatch.Decide</c> resolves it: a first word that
/// is an app's verb, its present one or one it had before (<see cref="AxKit.Core.Dispatch.OfVerb"/>, which reads
/// <see cref="AxKit.Core.Dispatch.Former"/>: <c>claude</c> and <c>chatcloud</c> alike), is that app, given by its present
/// verb; one that starts with "--" (an option such as --project, or the bare --) or names a folder is axChatCloud
/// (<see cref="AxKit.Core.Dispatch.AxChatCloud"/>); one the script made with a <c>file</c> step is a file's editor
/// ("editor"). A path is taken for a folder unless the script made it a file, so that the check fails closed (the
/// rename of axClaude, step 2: a start by either verb is Claude Code's window). Compiled into every test project
/// through tests/Directory.Build.props.
/// </summary>
internal static class ScriptStarts
{
    /// <summary>One start: the script's path, the line's number, the app's verb and the window's own options (the words before a bare "--"; what follows it is the program's).</summary>
    public sealed record Start(string File, int Line, string App, IReadOnlyList<string> Own)
    {
        public override string ToString() => $"{File}:{Line}";
    }

    /// <summary>
    /// The names of the programs a <c>run</c> step of a script that is not live must not start, compared with a word's
    /// file name without its extension: Claude Code (its program, npm's package <c>@anthropic-ai/claude-code</c>) and
    /// axKit itself (which would start a window outside the run).
    /// </summary>
    public static readonly IReadOnlyList<string> RefusedPrograms = ["claude", "claude-code", "AxKit"];

    /// <summary>The programs that start another program named among their own words (a shell, a start, npm's runners, a for loop's do): every word after one of them, to the next operator, is read as a program.</summary>
    private static readonly IReadOnlyList<string> Starters = ["cmd", "powershell", "pwsh", "start", "call", "npx", "npm", "node", "wsl", "bash", "do", "runas", "conhost", "wt"];

    /// <summary>Every script file of the two folders.</summary>
    public static IEnumerable<string> Files(string root) =>
        new[] { Path.Combine(root, "tests", "scripts"), Path.Combine(root, "tests", "nvda-scripts") }
            .SelectMany(folder => Directory.GetFiles(folder, "*.txt", SearchOption.AllDirectories));

    /// <summary>The starts of one script's lines; a path a <c>file</c> step of the script made is a file, not a folder.</summary>
    public static IEnumerable<Start> Of(string file, IReadOnlyList<string> lines)
    {
        var files = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < lines.Count; i++)
        {
            var step = Step(lines[i]);
            if (step.StartsWith("file ", StringComparison.Ordinal) && Words(step[5..]) is [var made, ..])
            {
                files.Add("{temp}\\" + made);
            }

            if (Read(lines[i], files) is { } start)
            {
                yield return start with { File = file, Line = i + 1 };
            }
        }
    }

    /// <summary>A line read as a start, null when it is none; <paramref name="files"/>, the paths the script made files.</summary>
    public static Start? Read(string line, IReadOnlySet<string>? files = null)
    {
        // Any white space after the verb, though the runner splits on a space alone: the check fails closed.
        var step = Step(line);
        var space = step.IndexOfAny([' ', '\t']);
        if ((space < 0 ? step : step[..space]) is not ("start" or "launch"))
        {
            return null;
        }

        var words = space < 0 ? [] : Words(step[(space + 1)..]);
        if (words.Count == 0)
        {
            // A bare start or launch: AxKit.exe with no arguments is axChatCloud over the real program (the second look
            // at 3f36a19a, H3).
            return new Start(string.Empty, 0, AxKit.Core.Dispatch.AxChatCloud, []);
        }

        var first = words[0];
        var app = first.StartsWith("--", StringComparison.Ordinal) ? (first is "--help" or "--version" ? "bundle" : AxKit.Core.Dispatch.AxChatCloud)
            : IsPath(first) ? (files is not null && files.Contains(first) ? "editor" : AxKit.Core.Dispatch.AxChatCloud)
            : AppOfVerb(first);
        var own = app == AxKit.Core.Dispatch.AxChatCloud && (IsPath(first) || first.StartsWith("--", StringComparison.Ordinal)) ? words : words.Skip(1);
        return new Start(string.Empty, 0, app, [.. own.TakeWhile(word => word != "--")]);
    }

    /// <summary>
    /// The app a start's first word names, by its present verb: an app's present verb or a verb it had before
    /// (<see cref="AxKit.Core.Dispatch.OfVerb"/>), in any case, as <c>Dispatch.Decide</c> takes it; any other word in
    /// lower case, as it stands.
    /// </summary>
    private static string AppOfVerb(string word) => AxKit.Core.Dispatch.OfVerb(word)?.Verb ?? word.ToLowerInvariant();

    /// <summary>
    /// Whether a line is a <c>run</c> step that starts Claude Code or axKit itself (the second looks at 1efae85d, L4, and
    /// at 3f36a19a, H3). The command is read as cmd.exe runs it, failing closed: the carets taken away, the quotes taken
    /// away and every word split on white space (a shell's quoted command, <c>cmd /c "claude --version"</c>, is words of
    /// its own), the operators <c>&amp; | ( )</c> splitting commands. A program is the first word of each command, and
    /// every word after a program that starts others (<see cref="Starters"/>: <c>cmd</c>, <c>powershell -Command</c>,
    /// <c>npx</c>, <c>start</c>, a for loop's <c>do</c>); it is refused when its file name without its extension is one
    /// of <see cref="RefusedPrograms"/> (<c>C:\x\.local\bin\claude</c>, <c>@anthropic-ai/claude-code</c>). A program that is a file the
    /// script wrote (<paramref name="files"/>: its path under the run's folder and its text) is read too, every word of
    /// its text a program. A folder named Claude given to mkdir is no program; findstr's search text is none.
    /// </summary>
    public static bool RunsRefusedProgram(string line, IReadOnlyDictionary<string, string>? files = null)
    {
        var step = Step(line);
        return step.StartsWith("run ", StringComparison.Ordinal) && Programs(step[4..], everyWord: false).Any(word => Refused(word, files, 0));
    }

    /// <summary>The lines of a script whose <c>run</c> steps start Claude Code or axKit itself (<see cref="RunsRefusedProgram"/>), by number from 1, with the files the script's <c>file</c> steps wrote before each.</summary>
    public static IEnumerable<int> RefusedRuns(IReadOnlyList<string> lines)
    {
        var files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < lines.Count; i++)
        {
            var step = Step(lines[i]);
            if (step.StartsWith("file ", StringComparison.Ordinal) && FileStep(step[5..]) is var (name, text))
            {
                files[name] = text;
            }

            if (RunsRefusedProgram(lines[i], files))
            {
                yield return i + 1;
            }
        }
    }

    /// <summary>A <c>file</c> step's path and text as the runner reads them (<c>Run.Step</c>): the path to the first space, or in quotes; the text after it, its <c>\n</c> a line end.</summary>
    private static (string Name, string Text)? FileStep(string rest)
    {
        var quoted = rest.StartsWith('"') && rest.IndexOf('"', 1) > 0;
        var at = quoted ? rest.IndexOf('"', 1) + 1 : rest.IndexOf(' ');
        var name = quoted ? rest[1..(at - 1)] : at < 0 ? rest : rest[..at];
        var text = at < 0 || at >= rest.Length ? string.Empty : rest[(at + 1)..];
        return name.Length == 0 ? null : (Path.GetFullPath(Path.Combine(@"C:\run", name)), text.Replace("\\n", "\n"));
    }

    /// <summary>
    /// The words of a command text that are programs: each command's first word, and every word after a starter; with
    /// <paramref name="everyWord"/>, every word. A quoted text is a word as it stands (a path with a blank) and is read
    /// again as a command of its own (a shell's quoted command); the operators split commands outside quotes.
    /// </summary>
    private static IEnumerable<string> Programs(string text, bool everyWord)
    {
        var first = true;
        var started = false;
        foreach (var word in Words(text.Replace("^", string.Empty)))
        {
            var quoted = word.Any(char.IsWhiteSpace);
            foreach (var part in quoted ? [word] : Regex.Split(word, @"([&|()])"))
            {
                if (part is "&" or "|" or "(" or ")")
                {
                    first = true;
                    started = false;
                    continue;
                }

                var bare = part.Trim('@', '\'', ';', ',', ' ');
                if (bare.Length == 0)
                {
                    continue;
                }

                if (everyWord || first || started)
                {
                    yield return bare;
                    started |= Starters.Contains(Path.GetFileNameWithoutExtension(bare), StringComparer.OrdinalIgnoreCase);
                }

                first = false;
                if (quoted)
                {
                    foreach (var inner in Programs(bare, everyWord))
                    {
                        yield return inner;
                    }
                }
            }
        }
    }

    /// <summary>A program word that names a refused program, or a file the script wrote whose text does (read to a depth of three).</summary>
    private static bool Refused(string word, IReadOnlyDictionary<string, string>? files, int depth)
    {
        string name;
        try
        {
            name = Path.GetFileNameWithoutExtension(word);
        }
        catch (ArgumentException)
        {
            return true;
        }

        // npm's package with its version: claude-code@latest.
        var version = name.Length > 1 ? name.IndexOf('@', 1) : -1;
        name = version > 0 ? name[..version] : name;

        if (RefusedPrograms.Contains(name, StringComparer.OrdinalIgnoreCase))
        {
            return true;
        }

        if (files is null || depth >= 3)
        {
            return false;
        }

        string path;
        try
        {
            path = Path.GetFullPath(Path.Combine(@"C:\run", word.Replace("{temp}", @"C:\run", StringComparison.Ordinal)));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return false;
        }

        return files.TryGetValue(path, out var text) && Programs(text, everyWord: true).Any(inner => Refused(inner, files, depth + 1));
    }

    /// <summary>The value after an option of the window's own, null without it.</summary>
    public static string? Option(Start start, string name)
    {
        var at = start.Own.ToList().IndexOf(name);
        return at >= 0 && at + 1 < start.Own.Count ? start.Own[at + 1] : null;
    }

    /// <summary>The step as the runner takes it: escapes filled in, every "iffound" in front taken away (with any white space after it), white space at the start taken away.</summary>
    private static string Step(string line)
    {
        var text = Regex.Replace(line, @"\\u([0-9A-Fa-f]{4})", match => ((char)Convert.ToInt32(match.Groups[1].Value, 16)).ToString()).TrimStart();
        while (text.StartsWith("iffound", StringComparison.Ordinal) && (text.Length == 7 || char.IsWhiteSpace(text[7])))
        {
            text = text[7..].TrimStart();
        }

        return text;
    }

    /// <summary>A command line's words as Windows splits them: white space outside quotes separates, quotes are taken away.</summary>
    private static List<string> Words(string text)
    {
        var words = new List<string>();
        var word = new System.Text.StringBuilder();
        var quoted = false;
        var any = false;
        foreach (var c in text)
        {
            if (c == '"')
            {
                quoted = !quoted;
                any = true;
            }
            else if (char.IsWhiteSpace(c) && !quoted)
            {
                if (any)
                {
                    words.Add(word.ToString());
                }

                word.Clear();
                any = false;
            }
            else
            {
                word.Append(c);
                any = true;
            }
        }

        if (any)
        {
            words.Add(word.ToString());
        }

        return words;
    }

    /// <summary>A word that names a place, not an app's verb: one with a separator, a drive's colon, the run's folder or a dot.</summary>
    private static bool IsPath(string word) =>
        word.IndexOfAny(['\\', '/', ':', '.']) >= 0 || word.StartsWith("{temp}", StringComparison.Ordinal);
}
