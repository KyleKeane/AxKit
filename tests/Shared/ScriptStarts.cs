namespace AxKit.TestShared;

/// <summary>
/// The window starts of the window scripts under tests/scripts and tests/nvda-scripts, for the checks that hold what a
/// start of an app must say: <c>ScriptSourceTests</c> (axClaude's source named) and <c>StandInStartTests</c> (no script
/// that is not live starts the real Claude Code). A start is a step "start" or "launch", after an optional "iffound",
/// its words split on any white space, as the runner reads them (src/AxAutomate.Core/Run.cs; the second look at
/// 07535342, L4: until then only "start" after a single space was read). Compiled into every test project through
/// tests/Directory.Build.props.
/// </summary>
internal static class ScriptStarts
{
    /// <summary>One start: the script's path, the line's number, the app's verb and the window's own options (the words before a bare "--"; what follows it is the program's).</summary>
    public sealed record Start(string File, int Line, string App, IReadOnlyList<string> Own)
    {
        public override string ToString() => $"{File}:{Line}";
    }

    /// <summary>Every script file of the two folders.</summary>
    public static IEnumerable<string> Files(string root) =>
        new[] { Path.Combine(root, "tests", "scripts"), Path.Combine(root, "tests", "nvda-scripts") }
            .SelectMany(folder => Directory.GetFiles(folder, "*.txt", SearchOption.AllDirectories));

    /// <summary>The starts of one script's lines.</summary>
    public static IEnumerable<Start> Of(string file, IReadOnlyList<string> lines)
    {
        for (var i = 0; i < lines.Count; i++)
        {
            if (Read(lines[i]) is { } start)
            {
                yield return start with { File = file, Line = i + 1 };
            }
        }
    }

    /// <summary>A line read as a start, null when it is none.</summary>
    public static Start? Read(string line)
    {
        var words = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var at = words.Length > 0 && words[0] == "iffound" ? 1 : 0;
        if (words.Length < at + 2 || words[at] is not ("start" or "launch"))
        {
            return null;
        }

        return new Start(string.Empty, 0, words[at + 1], [.. words.Skip(at + 2).TakeWhile(word => word != "--")]);
    }

    /// <summary>The value after an option of the window's own, null without it.</summary>
    public static string? Option(Start start, string name)
    {
        var at = start.Own.ToList().IndexOf(name);
        return at >= 0 && at + 1 < start.Own.Count ? start.Own[at + 1] : null;
    }
}
