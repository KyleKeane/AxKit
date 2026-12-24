namespace AxAutomate.Core;

/// <summary>
/// A workflow as the lines the engine plays (SPEC.md AU-5.2, AU-D7): the script interpreter of the runner is the
/// engine, so a <c>.txt</c> script runs its own lines exactly as the runner always read them, each tied to the step
/// <see cref="ScriptReader"/> made of it, and a <c>.workflow.json</c> file is written as the same lines, step by step:
/// an <c>expect said</c> that goes on when it fails is <c>try said</c>, its <c>then</c> steps <c>iffound</c> lines; the
/// <c>then</c> steps of a step that stops follow it as they are. What this version cannot play (an <c>otherwise</c>
/// block, another step that goes on when it fails, a block in a block, an operation the engine does not know, AU-3.3.2)
/// makes the workflow unrunnable, with the step said.
/// </summary>
public static class ScriptLines
{
    /// <summary>The operations the engine knows (the header of <c>tools/AxAutomate/Program.cs</c>), as <see cref="ScriptReader"/> names them.</summary>
    public static readonly IReadOnlySet<string> Known = new HashSet<string>(StringComparer.Ordinal)
    {
        "mkdir", "file", "silence", "run", "start", "launch", "adopt", "use", "away", "keys", "burst", "quick", "walk", "held", "type", "template", "menu", "do", "close", "wait",
        "hold", "said", "text", "list", "commands", "state", "focus", "check commands", "allow error", "mcp start", "mcp call",
        "expect said", "expect focus", "expect state", "expect list", "expect text", "expect commands", "expect closed", "expect last",
        "expect quiet", "expect mcp", "refuse said", "refuse focus", "refuse state", "refuse list", "refuse text",
        "refuse commands", "refuse mcp", "spoken", "expect spoken", "refuse spoken",
    };

    /// <summary>
    /// How each operation of <see cref="Known"/> travels with NVDA listening (docs/axKit/automation.md section 3, "How
    /// each step travels with NVDA", whose table <c>NvdaPathTests</c> holds to this one): what it sends, and what it
    /// reads. A new operation gets its entry here, or the test fails. On the run's own desktop every key and character
    /// is posted through the window's channel, and nothing reads NVDA.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, NvdaPath> WithNvda = new Dictionary<string, NvdaPath>(StringComparer.Ordinal)
    {
        ["mkdir"] = new(NvdaPath.Nothing, NvdaPath.ReadsNothing),
        ["file"] = new(NvdaPath.Nothing, NvdaPath.ReadsNothing),
        ["silence"] = new(NvdaPath.Nothing, NvdaPath.ReadsNothing),
        ["run"] = new(NvdaPath.Nothing, NvdaPath.CommandOutput),
        ["start"] = new(NvdaPath.WindowMade, NvdaPath.ReadsNothing),
        ["launch"] = new(NvdaPath.WindowMade, NvdaPath.ReadsNothing),
        ["adopt"] = new(NvdaPath.WindowMade, NvdaPath.ReadsNothing),
        ["use"] = new(NvdaPath.WindowMade, NvdaPath.ReadsNothing),
        ["away"] = new(NvdaPath.WindowLeft, NvdaPath.ReadsNothing),
        ["keys"] = new(NvdaPath.RealKey, NvdaPath.ReadsNothing),
        ["burst"] = new(NvdaPath.ChannelKeys, NvdaPath.ReadsNothing),
        ["quick"] = new(NvdaPath.RealKeyAtPace, NvdaPath.ReadsNothing),
        ["walk"] = new(NvdaPath.RealKeyAtPace, NvdaPath.WindowRecord),
        ["held"] = new(NvdaPath.RealKeyHeld, NvdaPath.ReadsNothing),
        ["type"] = new(NvdaPath.RealText, NvdaPath.ReadsNothing),
        ["template"] = new(NvdaPath.RealTextAndKeys, NvdaPath.ReadsNothing),
        ["menu"] = new(NvdaPath.ChannelCommand, NvdaPath.ReadsNothing),
        ["do"] = new(NvdaPath.KeyOrChoose, NvdaPath.WindowRecord),
        ["close"] = new(NvdaPath.ChannelCommand, NvdaPath.ReadsNothing),
        ["wait"] = new(NvdaPath.Nothing, NvdaPath.ReadsNothing),
        ["hold"] = new(NvdaPath.ThreadHeld, NvdaPath.ReadsNothing),
        ["said"] = new(NvdaPath.Nothing, NvdaPath.WindowRecord),
        ["text"] = new(NvdaPath.Nothing, NvdaPath.WindowRecord),
        ["list"] = new(NvdaPath.Nothing, NvdaPath.WindowRecord),
        ["commands"] = new(NvdaPath.Nothing, NvdaPath.WindowRecord),
        ["state"] = new(NvdaPath.Nothing, NvdaPath.WindowRecord),
        ["focus"] = new(NvdaPath.Nothing, NvdaPath.WindowRecord),
        ["check commands"] = new(NvdaPath.Nothing, NvdaPath.WindowRecord),
        ["allow error"] = new(NvdaPath.Nothing, NvdaPath.ReadsNothing),
        ["mcp start"] = new(NvdaPath.Mcp, NvdaPath.ReadsNothing),
        ["mcp call"] = new(NvdaPath.Mcp, NvdaPath.ReadsNothing),
        ["expect said"] = new(NvdaPath.Nothing, NvdaPath.WindowThenNvda),
        ["expect focus"] = new(NvdaPath.Nothing, NvdaPath.WindowRecord),
        ["expect state"] = new(NvdaPath.Nothing, NvdaPath.WindowRecord),
        ["expect list"] = new(NvdaPath.Nothing, NvdaPath.WindowRecord),
        ["expect text"] = new(NvdaPath.Nothing, NvdaPath.WindowRecord),
        ["expect commands"] = new(NvdaPath.Nothing, NvdaPath.WindowRecord),
        ["expect closed"] = new(NvdaPath.Nothing, NvdaPath.ProcessEnd),
        ["expect last"] = new(NvdaPath.Nothing, NvdaPath.WindowThenNvda),
        ["expect quiet"] = new(NvdaPath.Nothing, NvdaPath.WindowRecord),
        ["expect mcp"] = new(NvdaPath.Nothing, NvdaPath.McpAnswers),
        ["refuse said"] = new(NvdaPath.Nothing, NvdaPath.WindowRecord),
        ["refuse focus"] = new(NvdaPath.Nothing, NvdaPath.WindowRecord),
        ["refuse state"] = new(NvdaPath.Nothing, NvdaPath.WindowRecord),
        ["refuse list"] = new(NvdaPath.Nothing, NvdaPath.WindowRecord),
        ["refuse text"] = new(NvdaPath.Nothing, NvdaPath.WindowRecord),
        ["refuse commands"] = new(NvdaPath.Nothing, NvdaPath.WindowRecord),
        ["refuse mcp"] = new(NvdaPath.Nothing, NvdaPath.McpAnswers),
        ["spoken"] = new(NvdaPath.Nothing, NvdaPath.CaptureLog),
        ["expect spoken"] = new(NvdaPath.Nothing, NvdaPath.CaptureLog),
        ["refuse spoken"] = new(NvdaPath.Nothing, NvdaPath.CaptureLog),
    };

    /// <summary>The operations of the NVDA tier alone, which need NVDA listening: never run from the window.</summary>
    public static readonly IReadOnlySet<string> NvdaOnly = new HashSet<string>(StringComparer.Ordinal) { "spoken", "expect spoken", "refuse spoken" };

    /// <summary>
    /// The values each operation of <see cref="Known"/> takes, by their keys, in the order the engine reads them on a
    /// line (SPEC.md AU-3.3; <see cref="ScriptReader"/> names a script's values by the same keys). A step is played by
    /// these and by no other value (<see cref="Line"/>), in this order whatever the file's, and a step that holds
    /// another key cannot run (<see cref="CannotRun"/>): what the row says, what the checks read and what the run
    /// plays are then one text. A new operation gets its entry here, or the test fails.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> Takes = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal)
    {
        ["mkdir"] = ["path"],
        ["file"] = ["path", "text"],
        ["silence"] = ["path", "ms"],
        ["run"] = ["command"],
        ["start"] = ["app", "path", "arguments"],
        ["launch"] = ["app", "path", "arguments"],
        ["adopt"] = [],
        ["use"] = ["window"],
        ["away"] = [],
        ["keys"] = ["keys"],
        ["burst"] = ["keys"],
        ["quick"] = ["ms", "keys"],
        ["walk"] = ["ms", "presses", "keys"],
        ["held"] = [HeldPlan.ResentWord, "ms", "repeats", "key", "keys"],
        ["type"] = ["text"],
        ["template"] = ["text"],
        ["menu"] = ["name"],
        ["do"] = ["command"],
        ["close"] = [],
        ["wait"] = ["ms"],
        ["hold"] = ["after", "ms"],
        ["said"] = [],
        ["text"] = [],
        ["list"] = [],
        ["commands"] = [],
        ["state"] = [],
        ["focus"] = [],
        ["check commands"] = [],
        ["allow error"] = ["text"],
        ["mcp start"] = [],
        ["mcp call"] = ["tool", "arguments"],
        ["expect said"] = ["text"],
        ["expect focus"] = ["text"],
        ["expect state"] = ["text"],
        ["expect list"] = ["text"],
        ["expect text"] = ["text"],
        ["expect commands"] = ["text"],
        ["expect closed"] = [],
        ["expect last"] = [],
        ["expect quiet"] = ["ms"],
        ["expect mcp"] = ["text"],
        ["refuse said"] = ["text"],
        ["refuse focus"] = ["text"],
        ["refuse state"] = ["text"],
        ["refuse list"] = ["text"],
        ["refuse text"] = ["text"],
        ["refuse commands"] = ["text"],
        ["refuse mcp"] = ["text"],
        ["spoken"] = [],
        ["expect spoken"] = ["text"],
        ["refuse spoken"] = ["text"],
    };

    /// <summary>
    /// The lines of the workflow, or why it cannot run (the lines then empty). <paramref name="nvda"/>: the NVDA
    /// tier's steps may run (the command line's <c>--nvda</c>). A script's steps are matched by their line, so the
    /// steps of the lines are the very records of <paramref name="workflow"/>. <paramref name="confined"/>: a run from
    /// axAutomate's window, whose file steps must stay in the run's folder (<see cref="CannotRun"/>).
    /// </summary>
    public static (IReadOnlyList<ScriptLine> Lines, string? Refusal) Prepare(Workflow workflow, bool nvda, bool confined = false)
    {
        if (CannotRun(workflow, nvda, confined) is { } refusal)
        {
            return ([], refusal);
        }

        if (workflow.Path.EndsWith(ScriptReader.Extension, StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                return (FromScript(File.ReadAllLines(workflow.Path), workflow), null);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return ([], "the file could not be read");
            }
        }

        return FromWorkflow(workflow);
    }

    /// <summary>
    /// Why the workflow cannot run, from what was read alone (no file is read, so the window may ask it on its own
    /// thread for every row): not all understood, an operation the engine does not know, a value its step does not
    /// take (<see cref="Untaken"/>), a number that is not one, a
    /// <c>refuse commands</c> line that joins several lines (<see cref="JoinedRefusal"/>), a block the lines cannot
    /// say; null when it can run. <paramref name="confined"/> (a run from axAutomate's window,
    /// SPEC.md AU-6b.8, AU-6b.10): a workflow that opens a sensitive app is refused too (<see cref="Sensitive"/>), and
    /// so is a <c>file</c>, <c>mkdir</c> or <c>silence</c> step whose path leaves the run's folder
    /// (<see cref="Outside"/>); the command line runs its scripts as they are.
    /// </summary>
    public static string? CannotRun(Workflow workflow, bool nvda, bool confined = false)
    {
        if (workflow.Problem is { } problem)
        {
            return "not all understood: " + problem;
        }

        if (Unknown(workflow.Steps, nvda) is { } unknown)
        {
            return unknown;
        }

        if (Untaken(workflow) is { } untaken)
        {
            return untaken;
        }

        if (Flattened(workflow.Steps).Select(step => BadNumber(Line(step))).FirstOrDefault(bad => bad is not null) is { } bad)
        {
            return bad;
        }

        if (Flattened(workflow.Steps).Select(step => JoinedRefusal(Line(step))).FirstOrDefault(joined => joined is not null) is { } joinedRefusal)
        {
            return joinedRefusal;
        }

        // Security rule SR-67: A workflow of axAutomate that names a sensitive app cannot run.
        if (confined && Sensitive(workflow) is { } sensitive)
        {
            return sensitive;
        }

        if (confined && Outside(workflow) is { } outside)
        {
            return outside;
        }

        return workflow.Path.EndsWith(ScriptReader.Extension, StringComparison.OrdinalIgnoreCase) ? null : FromWorkflow(workflow).Refusal;
    }

    /// <summary>
    /// Why a workflow that opens a sensitive app cannot run from axAutomate's window (SPEC.md AU-6b.10,
    /// <see cref="SensitiveSteps"/>), every step read as its line, its blocks' included: "it opens axPass, a sensitive
    /// app. Workflows cannot use sensitive apps yet."; null when it opens none.
    /// </summary>
    public static string? Sensitive(Workflow workflow)
    {
        var opened = SensitiveSteps.Opened([.. Flattened(workflow.Steps).Select(Line)], AxKit.Core.Dispatch.Apps, AxKit.Core.Dispatch.Former);
        return opened.Count == 0 ? null : SensitiveSteps.Why([.. opened.Select(found => found.App.Name)]);
    }

    /// <summary>
    /// The longest a step <c>hold</c> may hold a window's thread, in milliseconds: Windows calls a window that has not
    /// taken a message for about 5 s "not responding", which is another test than this one.
    /// </summary>
    public const int MaxHoldMs = 2000;

    /// <summary>
    /// A line whose operation takes a number (<c>wait</c>, <c>expect quiet</c>, <c>use</c>, <c>silence</c>'s length,
    /// <c>quick</c>'s pace, which its keys must follow, <c>held</c>'s pace and repeats with its one key
    /// (<see cref="HeldPlan.Parse"/>), <c>hold</c>'s moment and length, the length from 1 to
    /// <see cref="MaxHoldMs"/>, <c>walk</c>'s pace and presses, which its keys must follow, <see cref="WalkPlan.Parse"/>)
    /// and does not hold one, said; null for every other line. The engine would otherwise fail on it mid-run.
    /// </summary>
    public static string? BadNumber(string line)
    {
        while (line.StartsWith("iffound ", StringComparison.Ordinal))
        {
            line = line[8..];
        }

        var space = line.IndexOf(' ');
        var verb = space < 0 ? line : line[..space];
        var rest = space < 0 ? string.Empty : line[(space + 1)..];
        return verb switch
        {
            "wait" when !Whole(rest) => $"the step \"{line}\" needs a whole number of milliseconds",
            "expect" when rest.StartsWith("quiet", StringComparison.Ordinal) && !Whole(rest.Length > 6 ? rest[6..] : string.Empty) => $"the step \"{line}\" needs a whole number of milliseconds",
            "use" when !(Whole(rest) && int.Parse(rest, System.Globalization.CultureInfo.InvariantCulture) > 0) => $"the step \"{line}\" needs the window's number, 1 for the first",
            "silence" when !(rest.Split(' ', 2) is [_, var ms] && Whole(ms)) => $"the step \"{line}\" needs a file name and a length in milliseconds",
            "quick" when !(rest.Split(' ', 2) is [var pace, var keys] && Whole(pace) && int.Parse(pace, System.Globalization.CultureInfo.InvariantCulture) > 0 && keys.Trim().Length > 0)
                => $"the step \"{line}\" needs the milliseconds from one key to the next and then its keys, as in \"quick 120 down down down\"",
            "walk" when WalkPlan.Parse(rest) is null
                => $"the step \"{line}\" needs the milliseconds from one press to the next, how many presses ({WalkPlan.MaxPresses} at most), and its keys (Up, Down, Page Up, Page Down, a letter with or without Shift), then for the letters | and the start of the line each lands on, as in \"walk 330 100 down\" or \"walk 400 20 c shift+c | claude:\"",
            "held" when HeldPlan.Parse(rest) is null
                => $"the step \"{line}\" needs the milliseconds from one key-down to the next, 1 to {HeldPlan.MaxPace}, how many times the key repeats, 0 to {HeldPlan.MaxRepeats}, and the one key held, with no modifier; then any keys pressed while it is down, each a key the scripts know; the key held {HeldPlan.MaxLengthMs} milliseconds at most from its first key-down to its key-up (the pace times the key-downs and presses), as in \"held 50 4 down\" or \"held 100 2 enter escape\"; after the word {HeldPlan.ResentWord}, a pace over {HeldPlan.ResentUpMs}, as in \"held {HeldPlan.ResentWord} 100 2 enter escape\"",
            "hold" when !(rest.Split(' ', StringSplitOptions.RemoveEmptyEntries) is [var after, var length] && Whole(after) && Whole(length)
                    && int.Parse(after, System.Globalization.CultureInfo.InvariantCulture) <= MaxHoldMs
                    && int.Parse(length, System.Globalization.CultureInfo.InvariantCulture) is > 0 and <= MaxHoldMs)
                => $"the step \"{line}\" needs the milliseconds after the next key step's first key, {MaxHoldMs} at most, and then how long to hold the window, from 1 to {MaxHoldMs}, as in \"hold 0 300\"",
            _ => null,
        };

        static bool Whole(string text) => int.TryParse(text, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out _);
    }

    /// <summary>
    /// A <c>refuse commands</c> line that joins several of the palette's lines (<c>"Open, Context","Rename, Context"</c>),
    /// said; null for every other line. The text is matched whole against the window's list (<see cref="Run.Matches"/>),
    /// so such a line fails only when those lines stand side by side in that order, and passes when every command it
    /// refuses is offered: a check that cannot fail. One command with its menus and key ("Due date, Options, Sort by",
    /// "Open, Context, Enter") is one line of the palette and stays: the commas of a single line cannot be told from
    /// the commas of a label ("Chimes: ready, sent, replying, done"), so only the join of two quoted lines is refused.
    /// An <c>expect commands</c> line may join lines: it holds that they stand in that order, as a context menu's do.
    /// </summary>
    public static string? JoinedRefusal(string line)
    {
        while (line.StartsWith("iffound ", StringComparison.Ordinal))
        {
            line = line[8..];
        }

        return line.StartsWith("refuse commands ", StringComparison.Ordinal) && line.Contains("\",\"", StringComparison.Ordinal)
            ? $"the step \"{line}\" refuses several commands in one line, which passes whenever they are not listed side by side in that order: write one \"refuse commands\" line a command"
            : null;
    }

    /// <summary>
    /// The folder a path is checked against before a run (<see cref="Outside"/>, <see cref="SettingsWritten"/>): a
    /// stand-in for the run's own <c>{temp}</c>, which only the run knows. It is never made. Its name has no space,
    /// so that a path with <c>{temp}</c> in it is read as written, and is new in every process, so that no path can
    /// leave the folder and come back in by the stand-in's own name.
    /// </summary>
    private static readonly string StandIn = Path.Combine(Path.GetPathRoot(Path.GetFullPath(Path.GetTempPath())) ?? @"C:\", "axkit-run-" + Guid.NewGuid().ToString("N"));

    /// <summary>
    /// The first step that writes (<see cref="Written"/>) whose path resolves outside the run's folder (a full path
    /// elsewhere, a path from the drive's root, <c>..</c> out of it, a colon after the drive's), said with its row's
    /// number; null when every one stays inside. The path is read from the line the run plays (<see cref="Line"/>),
    /// <c>{temp}</c> and <c>\uXXXX</c> filled in as the engine fills them (<see cref="Played"/>), the way the engine
    /// reads it: never from a value by its name.
    /// </summary>
    public static string? Outside(Workflow workflow)
    {
        foreach (var step in Flattened(workflow.Steps))
        {
            // Security rule SR-68: A step of a workflow run from axAutomate's window never writes outside its run's folder.
            if (Written(Played(Line(step), StandIn)) is { } path && Inside(StandIn, path) is null)
            {
                return $"step {NumberOf(workflow, step)} writes outside the run's folder: {path.Replace(StandIn, RunFolderWords, StringComparison.OrdinalIgnoreCase)}";
            }
        }

        return null;
    }

    /// <summary>
    /// The path a played line writes at, as the engine reads it from the line once <c>{temp}</c> and the escapes are
    /// filled: a <c>mkdir</c>'s whole rest, a <c>file</c>'s first word or its quoted start, a <c>silence</c>'s first
    /// word, after any <c>iffound</c>; null for a line that writes no file. <c>Run.Step</c> reads the path here and
    /// nowhere else, so the check before a run and the run itself cannot read two paths from one line.
    /// </summary>
    public static string? Written(string line)
    {
        var space = line.IndexOf(' ');
        var rest = space < 0 ? string.Empty : line[(space + 1)..];
        return (space < 0 ? line : line[..space]) switch
        {
            "iffound" => Written(rest),
            "mkdir" => rest,
            "file" => FileParts(rest).Path,
            "silence" => rest.Split(' ', 2)[0],
            _ => null,
        };
    }

    /// <summary>
    /// A <c>file</c> line's rest as the engine reads it: the path ends at the first space, or, in quotes, at the
    /// closing quote (axTask's items are named after their titles, "Fix the tap.json"); the text is what follows.
    /// </summary>
    public static (string Path, string Text) FileParts(string rest)
    {
        var quoted = rest.StartsWith('"') && rest.IndexOf('"', 1) > 0;
        var at = quoted ? rest.IndexOf('"', 1) + 1 : rest.IndexOf(' ');
        var path = quoted ? rest[1..(at - 1)] : at < 0 ? rest : rest[..at];
        return (path, at < 0 || at >= rest.Length ? string.Empty : rest[(at + 1)..]);
    }

    /// <summary>
    /// The full path of a step's path joined to the run's folder as the engine joins it (a rooted path wins), when it
    /// stays in that folder; null when it leaves it, is no path, holds a quote, which no file's name holds, or holds
    /// a colon after the drive's. Such a colon names a stream of a file or the type of one, and Windows reads a
    /// folder's name that ends so as the folder itself (<c>home::$INDEX_ALLOCATION\AxKit\consent.json</c> is the
    /// file under <c>home</c>, tried 2026-12-23): the path would be in the folder and its text not under the folder
    /// it is in, and every judgement here compares text.
    /// </summary>
    public static string? Inside(string folder, string path)
    {
        // Security rule SR-68: A step of a workflow run from axAutomate's window never writes outside its run's folder.
        if (path.Contains('"') || path.IndexOf(':', path.Length > 1 && path[1] == ':' && char.IsAsciiLetter(path[0]) ? 2 : 0) >= 0)
        {
            return null;
        }

        try
        {
            var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
            var full = Path.GetFullPath(Path.Combine(root, path));
            return full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || string.Equals(full, root, StringComparison.OrdinalIgnoreCase)
                ? full
                : null;
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }
    }

    /// <summary>
    /// The first step that holds a value its operation does not take (<see cref="Takes"/>), said with its row's
    /// number and the value's key, "step 3 has a value its step does not take: to"; null when every step holds only
    /// its own. Such a value was once joined into the line the run played while the row and the checks read the
    /// operation's own values: a workflow file could play a path that nothing had said or judged.
    /// </summary>
    public static string? Untaken(Workflow workflow)
    {
        foreach (var step in Flattened(workflow.Steps))
        {
            // Security rule SR-68: A step of a workflow run from axAutomate's window never writes outside its run's folder.
            if (Takes.TryGetValue(step.Do, out var keys) && step.Values.FirstOrDefault(value => !keys.Contains(value.Key)) is { } other)
            {
                return $"step {NumberOf(workflow, step)} has a value its step does not take: {other.Key}";
            }
        }

        return null;
    }

    /// <summary>A step's number as its row says it ("3", "5.1"), or its line when it has no row.</summary>
    private static string NumberOf(Workflow workflow, WorkflowStep step) =>
        StepText.Rows(workflow).FirstOrDefault(row => ReferenceEquals(row.Step, step))?.Number ?? step.Line.ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>
    /// A line as the engine plays it: <c>{temp}</c> replaced by <paramref name="temp"/>, then each <c>\uXXXX</c> escape
    /// by its character, which a script may use for a character it cannot type (· + > ").
    /// </summary>
    public static string Filled(string text, string temp) =>
        System.Text.RegularExpressions.Regex.Replace(
            text.Replace("{temp}", temp),
            @"\\u([0-9A-Fa-f]{4})",
            match => ((char)Convert.ToInt32(match.Groups[1].Value, 16)).ToString());

    /// <summary>
    /// A line as the run plays it: <see cref="Filled"/>, after a leading <c>{temp}\</c> on the path of a step that
    /// writes (<c>mkdir</c>, <c>file</c>, <c>silence</c>, after any <c>iffound</c>; inside a <c>file</c>'s opening
    /// quote too) is taken away. The engine joins such a path to the run's folder anyway, so it names the same file;
    /// filled in, the folder's own name would be part of the line, and a <c>file</c> or <c>silence</c> step ends its
    /// path at the first space: under a folder with a space in its name (a user's name with one) the step would
    /// write at a path cut there. Every separator written after that <c>{temp}</c> goes with it: a second one left
    /// behind would begin a path at the drive's root. A backslash that begins a <c>\uXXXX</c> escape is the
    /// escape's and stays: taken for a separator, it would leave the escape's letters and digits as the file's name,
    /// while the row's sentence says the character (AU-3.3.4); and where such an escape stands right after
    /// <c>{temp}</c>, with no separator between, nothing is taken away: the line is filled as it stands, the
    /// folder's name joined to the character, which the row says and the check refuses. Where what is left is rooted all the same once filled
    /// (a drive's letter, or a separator that such an escape makes), the line is filled as it stands, so that taking
    /// <c>{temp}</c> away never turns a path under the run's folder into one elsewhere. The check before a run reads
    /// the line here too (<see cref="Outside"/>, <see cref="SettingsWritten"/>), so that it and the run read one path.
    /// </summary>
    public static string Played(string text, string temp)
    {
        var step = WithoutIffound(text);
        var before = text[..(text.Length - step.Length)];
        foreach (var verb in new[] { "mkdir ", "file \"", "file ", "silence " })
        {
            // A backslash right after {temp} that begins an escape is no separator: such a line has no leading {temp}\.
            if ((step.StartsWith(verb + "{temp}\\", StringComparison.Ordinal) && !EscapeAt(step, verb.Length + 6)) || step.StartsWith(verb + "{temp}/", StringComparison.Ordinal))
            {
                var from = verb.Length + 6;
                while (from < step.Length && (step[from] == '/' || (step[from] == '\\' && !EscapeAt(step, from))))
                {
                    from++;
                }

                var rest = step[from..];
                var filled = Filled(rest, temp);
                var rooted = filled.Length > 0 && (filled[0] is '\\' or '/' || (filled.Length > 1 && filled[1] == ':'));
                return rooted ? Filled(text, temp) : Filled(before + verb + rest, temp);
            }
        }

        return Filled(text, temp);
    }

    /// <summary>Whether a <c>\uXXXX</c> escape, as <see cref="Filled"/> reads one, begins at this place of a line.</summary>
    private static bool EscapeAt(string text, int at) =>
        text.Length >= at + 6 && text[at] == '\\' && text[at + 1] == 'u' && text.AsSpan(at + 2, 4).IndexOfAnyExcept("0123456789ABCDEFabcdef") < 0;

    /// <summary>
    /// The options by which a <c>start</c> or <c>launch</c> line names the program its window starts by itself:
    /// axChatCloud's <c>--claude</c> (<c>StartupOptions</c>). <c>WorkflowSettingsQuestionTests</c> reads every option
    /// of the apps' sources and fails on one not judged, so a new one of this kind is entered here.
    /// </summary>
    public static readonly IReadOnlyList<string> ProgramOptions = ["--claude"];

    /// <summary>
    /// The options by which a <c>start</c> or <c>launch</c> line names a file its window writes by itself, with no
    /// key and no question: axChatCloud's <c>--record</c>, whose window makes the file new as it opens, over what
    /// is there, and an index beside it (<c>AxKit.Core.Pty.StreamRecorder</c>). Held to the apps as
    /// <see cref="ProgramOptions"/> is.
    /// </summary>
    public static readonly IReadOnlyList<string> WrittenFileOptions = ["--record"];

    /// <summary>
    /// The <c>start</c> and <c>launch</c> lines, in order, each once, as they will play (the escapes filled in,
    /// <c>{temp}</c> named as "the run's folder", after any <c>iffound</c>), that give a window something of the
    /// workflow's own to run or to trust: what a run from the window names before it starts (AU-D11).
    /// <list type="bullet">
    /// <item>A line that holds one of <see cref="ProgramOptions"/> names the program its window starts by itself. In
    /// a run that is not live the guard over Claude Code lets a program in the run's folder start (security rule
    /// SR-69), and a <c>file</c> step writes there unasked; in a live run any program starts.</item>
    /// <item>A line one of whose words names the home of the run's windows, or a path under it
    /// (<see cref="HomeFolder"/>), opens a window where the run's windows keep what they trust, and the window's own
    /// keys write there. A word that holds the run's folder and whose place cannot be read (it leaves the run's
    /// folder, where the next workflow's home may be, or holds a colon after the drive's) is taken for one.</item>
    /// <item>A line that names the run's folder and whose words cannot be read for certain
    /// (<see cref="SplitUncertain"/>).</item>
    /// </list>
    /// The words are read as Windows splits them, with the quotes as they are and with them taken away. A window on
    /// a file of the run's folder beside the home is none of them (most workflows start one).
    /// </summary>
    public static IReadOnlyList<string> Started(IEnumerable<ScriptLine> lines)
    {
        var home = Path.Combine(StandIn, HomeFolder);
        var started = new List<string>();
        foreach (var line in lines)
        {
            if (StartArguments(Filled(line.Text, StandIn)) is not { } arguments)
            {
                continue;
            }

            var words = AxKit.Core.Dispatch.CommandLineWords(arguments).Concat(AxKit.Core.Dispatch.CommandLineWords(arguments.Replace("\"", string.Empty))).ToList();
            // Security rule SR-68: A step of a workflow run from axAutomate's window never writes outside its run's folder.
            if (words.Any(word => ProgramOptions.Contains(word, StringComparer.OrdinalIgnoreCase) || ReachesHome(word, home))
                || (SplitUncertain(arguments) && arguments.Contains(StandIn, StringComparison.OrdinalIgnoreCase)))
            {
                var said = WithoutIffound(Filled(line.Text, RunFolderWords));
                if (!started.Contains(said))
                {
                    started.Add(said);
                }
            }
        }

        return started;
    }

    /// <summary>
    /// The files that the windows of the lines' <c>start</c> and <c>launch</c> steps are told to write by
    /// themselves as they open (the path after one of <see cref="WrittenFileOptions"/>), outside the run's folder,
    /// in order, each once, as the line names them (the escapes filled in, <c>{temp}</c> named as "the run's
    /// folder"): what a run from the window names before it starts (AU-D11). No step writes such a file, so the
    /// hold on the steps (<see cref="Outside"/>) never sees it: the window does, with no key pressed and no question
    /// asked. A path that is a full path in the run's folder needs no line (one under the home of the run's windows
    /// is a line of <see cref="Started"/>); every other is named: a full path elsewhere, a path out of the run's
    /// folder or with a colon after the drive's, and a path that is not full, which the window reads from the folder
    /// it was started in, never the run's. A line whose words cannot be read for certain
    /// (<see cref="SplitUncertain"/>) and that holds such an option, read with its quotes or without, is named by
    /// all its arguments.
    /// </summary>
    public static IReadOnlyList<string> StartWrites(IEnumerable<ScriptLine> lines)
    {
        var writes = new List<string>();
        foreach (var line in lines)
        {
            if (StartArguments(Filled(line.Text, StandIn)) is not { } arguments)
            {
                continue;
            }

            var words = AxKit.Core.Dispatch.CommandLineWords(arguments);
            // Security rule SR-68: A step of a workflow run from axAutomate's window never writes outside its run's folder.
            if (SplitUncertain(arguments))
            {
                if (words.Concat(AxKit.Core.Dispatch.CommandLineWords(arguments.Replace("\"", string.Empty))).Any(word => WrittenFileOptions.Contains(word, StringComparer.OrdinalIgnoreCase)))
                {
                    Add(arguments.Trim());
                }

                continue;
            }

            for (var i = 0; i + 1 < words.Count; i++)
            {
                var path = words[i + 1];
                if (WrittenFileOptions.Contains(words[i], StringComparer.OrdinalIgnoreCase) && !(path.StartsWith(StandIn, StringComparison.OrdinalIgnoreCase) && Inside(StandIn, path) is not null))
                {
                    Add(path);
                }
            }
        }

        return writes;

        void Add(string name)
        {
            var said = name.Replace(StandIn, RunFolderWords, StringComparison.OrdinalIgnoreCase);
            if (!writes.Contains(said, StringComparer.OrdinalIgnoreCase))
            {
                writes.Add(said);
            }
        }
    }

    /// <summary>
    /// Whether Windows may split a start line's arguments into other words than this code reads
    /// (<c>Dispatch.CommandLineWords</c>, for which every quote opens or closes a quoted part and is no character
    /// of a word). Two things make a quote a character of the word for Windows: a backslash before it, after which
    /// every word may be cut elsewhere (a path with a space read here as its first part); and a second quote right
    /// after it inside a quoted part, where Windows keeps one quote and this code drops both, so that a segment
    /// reads as two dots here and as a name for the window (<c>home\AxKit\."".\..\consent.json</c> is a file beside
    /// the home here and the file under it there). Any other quote reads the same both ways. Such a line is never
    /// judged by its words alone.
    /// </summary>
    private static bool SplitUncertain(string arguments) =>
        arguments.Contains("\\\"", StringComparison.Ordinal) || arguments.Contains("\"\"", StringComparison.Ordinal);

    /// <summary>The arguments of a filled <c>start</c> or <c>launch</c> line, after any <c>iffound</c>; null for another line.</summary>
    private static string? StartArguments(string line)
    {
        line = WithoutIffound(line);
        return line.StartsWith("start ", StringComparison.Ordinal) ? line[6..] : line.StartsWith("launch ", StringComparison.Ordinal) ? line[7..] : null;
    }

    /// <summary>A line without the <c>iffound</c> words before its step.</summary>
    private static string WithoutIffound(string line)
    {
        while (line.StartsWith("iffound ", StringComparison.Ordinal))
        {
            line = line[8..];
        }

        return line;
    }

    /// <summary>
    /// Whether a word of a start line, the stand-in filled in for <c>{temp}</c>, names the home of the run's windows
    /// or a path under it, or holds the run's folder in a path whose place cannot be read (<see cref="Inside"/>).
    /// </summary>
    private static bool ReachesHome(string word, string home)
    {
        var at = word.IndexOf(StandIn, StringComparison.OrdinalIgnoreCase);
        return at >= 0
            && (Inside(StandIn, word[at..]) is not { } full
                || full.Equals(home, StringComparison.OrdinalIgnoreCase)
                || full.StartsWith(home + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>How <see cref="Commands"/> names the run's own folder, which only the run knows.</summary>
    public const string RunFolderWords = "the run's folder";

    /// <summary>
    /// The command lines of the lines' <c>run</c> steps, in order, each once, as they will run: the escapes filled in
    /// and <c>{temp}</c> named as "the run's folder"; what a run from the window names before it starts (AU-D11).
    /// </summary>
    public static IReadOnlyList<string> Commands(IEnumerable<ScriptLine> lines)
    {
        var commands = new List<string>();
        foreach (var line in lines)
        {
            var text = Filled(line.Text, RunFolderWords);
            while (text.StartsWith("iffound ", StringComparison.Ordinal))
            {
                text = text[8..];
            }

            if (text.StartsWith("run ", StringComparison.Ordinal) && !commands.Contains(text[4..].Trim()))
            {
                commands.Add(text[4..].Trim());
            }
        }

        return commands;
    }

    /// <summary>
    /// The folder of the run's folder that is the home of the run's windows (<c>Run</c> hands it to them as
    /// <c>AXKIT_HOME</c>): their settings, their agreements and their logs are under it, never the user's.
    /// </summary>
    public const string HomeFolder = "home";

    /// <summary>
    /// The files and folders the lines' steps write under the home of the run's windows (<see cref="HomeFolder"/>),
    /// each by its path under that home ("AxKit\consent.json"), in order, each once, never a file's text: what a run
    /// from the window names before it starts (AU-D11). A window of the run reads its settings and its agreements
    /// there as it starts, so a step that writes them can settle beforehand what a window would ask, or name a
    /// program the window starts. The path is read as the engine reads it (<see cref="Written"/>, after
    /// <c>{temp}</c> and the escapes are filled, <see cref="Played"/>) and resolved as the engine joins it, so every
    /// spelling of the home is found: another case, <c>{temp}\home</c>, <c>x\..\home</c>, an escape. The home itself
    /// is none of them. A line under an <c>iffound</c> is named whether or not what it waits for ever comes: naming
    /// more is the safe side.
    /// </summary>
    public static IReadOnlyList<string> SettingsWritten(IEnumerable<ScriptLine> lines)
    {
        var home = Path.Combine(StandIn, HomeFolder) + Path.DirectorySeparatorChar;
        var written = new List<string>();
        foreach (var line in lines)
        {
            // Security rule SR-68: A step of a workflow run from axAutomate's window never writes outside its run's folder.
            if (Written(Played(line.Text, StandIn)) is { } path
                && Inside(StandIn, path) is { } full
                && full.Length > home.Length
                && full.StartsWith(home, StringComparison.OrdinalIgnoreCase)
                && !written.Contains(full[home.Length..], StringComparer.OrdinalIgnoreCase))
            {
                written.Add(full[home.Length..]);
            }
        }

        return written;
    }

    /// <summary>A script's lines as the runner reads them: every line but the blank ones and the comments, trimmed, numbered by its line.</summary>
    public static IReadOnlyList<ScriptLine> FromScript(IReadOnlyList<string> fileLines, Workflow? workflow)
    {
        var steps = workflow is null ? [] : Flattened(workflow.Steps);
        var lines = new List<ScriptLine>();
        for (var i = 0; i < fileLines.Count; i++)
        {
            var line = fileLines[i].Trim();
            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }

            lines.Add(new ScriptLine(i + 1, line, steps.FirstOrDefault(step => step.Line == i + 1)));
        }

        return lines;
    }

    /// <summary>A workflow file's steps as lines (the class's summary), or why they cannot be.</summary>
    public static (IReadOnlyList<ScriptLine> Lines, string? Refusal) FromWorkflow(Workflow workflow)
    {
        var lines = new List<ScriptLine>();
        var number = 0;
        foreach (var step in workflow.Steps)
        {
            if (step.IsNote)
            {
                continue;
            }

            number++;
            if (step.Otherwise.Count > 0)
            {
                return ([], $"step {number} has otherwise steps, which a later version runs");
            }

            var then = step.Then.Where(inner => !inner.IsNote).ToList();
            if (then.Any(inner => inner.Then.Count > 0 || inner.Otherwise.Count > 0 || inner.OnFailure == WorkflowStep.Continue))
            {
                return ([], $"a step of step {number}'s then block has its own blocks or goes on when it fails, which a later version runs");
            }

            if (step.OnFailure == WorkflowStep.Continue)
            {
                if (step.Do != "expect said")
                {
                    return ([], $"step {number} goes on when it fails; in this version only an expect said may");
                }

                lines.Add(new ScriptLine(lines.Count + 1, "try said " + step.Value("text"), step));
                lines.AddRange(then.Select(inner => new ScriptLine(lines.Count + 1, "iffound " + Line(inner), inner)));
                continue;
            }

            lines.Add(new ScriptLine(lines.Count + 1, Line(step), step));
            foreach (var inner in then)
            {
                // A step that stops when it fails: its then steps run only after it passed, which is the next line.
                lines.Add(new ScriptLine(lines.Count + 1, Line(inner), inner));
            }
        }

        return (lines, null);
    }

    /// <summary>
    /// A step as the runner's line: its operation and the values it takes, in the operation's own order
    /// (<see cref="Takes"/>), whatever the order of the file; a file's text with its line breaks as <c>\n</c>, and its
    /// path in quotes when it holds a space, as a script writes them. A value the operation does not take is never
    /// part of the line (and the workflow cannot run, <see cref="Untaken"/>); an operation the engine does not know
    /// is written with every value it holds, for its row alone.
    /// </summary>
    public static string Line(WorkflowStep step)
    {
        switch (step.Do)
        {
            case "file":
                var path = step.Value("path");
                var text = step.Value("text").Replace("\r\n", "\n").Replace("\n", "\\n");
                var quoted = path.Contains(' ') ? $"\"{path}\"" : path;
                return text.Length == 0 ? "file " + quoted : $"file {quoted} {text}";
            default:
                var values = Takes.TryGetValue(step.Do, out var keys) ? keys.Select(step.Value) : step.Values.Select(value => value.Value);
                return (step.Do + " " + string.Join(" ", values.Where(value => value.Length > 0))).Trim();
        }
    }

    /// <summary>The first step whose operation the engine does not know (or, without NVDA, needs it), said; null when every one is known.</summary>
    private static string? Unknown(IReadOnlyList<WorkflowStep> steps, bool nvda)
    {
        foreach (var step in Flattened(steps))
        {
            if (!Known.Contains(step.Do))
            {
                return $"the operation {step.Do} is not one the runner knows";
            }

            if (!nvda && NvdaOnly.Contains(step.Do))
            {
                return $"the operation {step.Do} needs NVDA listening, which only the NVDA pass has";
            }
        }

        return null;
    }

    /// <summary>Every step that runs, its blocks' included, in the order of the file; notes left out.</summary>
    private static List<WorkflowStep> Flattened(IReadOnlyList<WorkflowStep> steps)
    {
        var all = new List<WorkflowStep>();
        foreach (var step in steps.Where(step => !step.IsNote))
        {
            all.Add(step);
            all.AddRange(Flattened(step.Then));
            all.AddRange(Flattened(step.Otherwise));
        }

        return all;
    }
}
