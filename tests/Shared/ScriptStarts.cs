using System.Text.RegularExpressions;

namespace AxKit.TestShared;

/// <summary>
/// The window starts of the window scripts under tests/scripts and tests/nvda-scripts, for the checks that hold what a
/// start of an app must say: <c>ScriptSourceTests</c> (axClaude's source named) and <c>StandInStartTests</c> (no script
/// that is not live starts the real Claude Code). A line is read as the runner's <c>Run.Step</c> reads it
/// (src/AxAutomate.Core/Run.cs; the second look at 07535342, L4, and at 1efae85d, L4): its <c>\uXXXX</c> escapes filled
/// in as <c>ScriptLines.Filled</c> fills them, every "iffound" in front taken away, then a step "start" or "launch", its
/// words split as Windows splits a command line (white space outside quotes, the quotes taken away). The app is
/// resolved as <c>Dispatch.Decide</c> resolves it: a first word that is an app's verb is that app; one that starts with
/// "--" (an option such as --project, or the bare --) or names a folder is axClaude ("claude"); one the script made with
/// a <c>file</c> step is a file's editor ("editor"). A path is taken for a folder unless the script made it a file, so that
/// the check fails closed. Compiled into every test project through tests/Directory.Build.props.
/// </summary>
internal static class ScriptStarts
{
    /// <summary>One start: the script's path, the line's number, the app's verb and the window's own options (the words before a bare "--"; what follows it is the program's).</summary>
    public sealed record Start(string File, int Line, string App, IReadOnlyList<string> Own)
    {
        public override string ToString() => $"{File}:{Line}";
    }

    /// <summary>The names of the programs a <c>run</c> step of a script that is not live must not start: Claude Code and axKit itself (which would start a window outside the run).</summary>
    public static readonly IReadOnlyList<string> RefusedPrograms = ["claude", "claude.exe", "claude.cmd", "claude.ps1", "AxKit", "AxKit.exe"];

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
        if (space < 0 || step[..space] is not ("start" or "launch"))
        {
            return null;
        }

        var words = Words(step[(space + 1)..]);
        if (words.Count == 0)
        {
            return null;
        }

        var first = words[0];
        var app = first.StartsWith("--", StringComparison.Ordinal) ? (first is "--help" or "--version" ? "bundle" : "claude")
            : IsPath(first) ? (files is not null && files.Contains(first) ? "editor" : "claude")
            : first.ToLowerInvariant();
        var own = app == "claude" && (IsPath(first) || first.StartsWith("--", StringComparison.Ordinal)) ? words : words.Skip(1);
        return new Start(string.Empty, 0, app, [.. own.TakeWhile(word => word != "--")]);
    }

    /// <summary>
    /// Whether a line is a <c>run</c> step that starts Claude Code or axKit itself: any of its words, split as Windows
    /// splits a command line and then on the shell's <c>&amp; | ( ) &lt; &gt;</c>, that names one of <see cref="RefusedPrograms"/>.
    /// </summary>
    public static bool RunsRefusedProgram(string line)
    {
        var step = Step(line);
        if (!step.StartsWith("run ", StringComparison.Ordinal))
        {
            return false;
        }

        // Words as Windows splits them, a quoted text one word (findstr's "for Claude Code's version" names no program).
        return Words(step[4..])
            .SelectMany(word => word.Split(['&', '|', '(', ')', '<', '>'], StringSplitOptions.RemoveEmptyEntries))
            .Any(word => word.Length > 0 && Refused(word));
    }

    /// <summary>A word that names a refused program: a bare name as the shell finds it on the path ("claude", "AxKit.exe"), or a path whose file has a program's extension ("C:\x\claude.exe"); a folder named Claude is none.</summary>
    private static bool Refused(string word)
    {
        var name = Path.GetFileName(word);
        return name == word
            ? RefusedPrograms.Contains(word, StringComparer.OrdinalIgnoreCase)
            : Path.HasExtension(name) && RefusedPrograms.Contains(name, StringComparer.OrdinalIgnoreCase);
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
