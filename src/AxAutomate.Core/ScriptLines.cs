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
        "mkdir", "file", "silence", "run", "start", "launch", "adopt", "use", "keys", "burst", "quick", "walk", "held", "type", "template", "menu", "do", "close", "wait",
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
    /// thread for every row): not all understood, an operation the engine does not know, a number that is not one, a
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

    /// <summary>The folder a path is checked against in <see cref="Outside"/>: a stand-in for the run's own <c>{temp}</c>.</summary>
    private static readonly string StandIn = Path.Combine(Path.GetTempPath(), "axkit-automate-confined");

    /// <summary>
    /// The first <c>file</c>, <c>mkdir</c> or <c>silence</c> step whose path, <c>{temp}</c> and <c>\uXXXX</c> filled
    /// in as the engine fills them, resolves outside the run's folder (a full path elsewhere, a path from the drive's
    /// root, <c>..</c> out of it), said with its row's number; null when every one stays inside.
    /// </summary>
    public static string? Outside(Workflow workflow)
    {
        var rows = StepText.Rows(workflow);
        foreach (var step in Flattened(workflow.Steps).Where(step => step.Do is "file" or "mkdir" or "silence"))
        {
            // Security rule SR-68: A step of a workflow run from axAutomate's window never writes outside its run's folder.
            if (!InsideRunFolder(step.Value("path")))
            {
                var number = rows.FirstOrDefault(row => ReferenceEquals(row.Step, step))?.Number ?? step.Line.ToString(System.Globalization.CultureInfo.InvariantCulture);
                return $"step {number} writes outside the run's folder: {step.Value("path")}";
            }
        }

        return null;
    }

    /// <summary>Whether a step's path stays in the run's folder, as <c>Run.Step</c> resolves it against that folder.</summary>
    public static bool InsideRunFolder(string path)
    {
        var filled = Filled(path, StandIn);
        // The engine fills the escapes into the whole line before it splits a quoted path, so a quote that appears
        // only now (") would make it split another path than the one checked here: refused.
        if (filled.Contains('"'))
        {
            return false;
        }

        try
        {
            var full = Path.GetFullPath(Path.Combine(StandIn, filled));
            return full.StartsWith(StandIn + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                || string.Equals(full, StandIn, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return false;
        }
    }

    /// <summary>
    /// A line as the engine plays it: <c>{temp}</c> replaced by <paramref name="temp"/>, then each <c>\uXXXX</c> escape
    /// by its character, which a script may use for a character it cannot type (· + > ").
    /// </summary>
    public static string Filled(string text, string temp) =>
        System.Text.RegularExpressions.Regex.Replace(
            text.Replace("{temp}", temp),
            @"\\u([0-9A-Fa-f]{4})",
            match => ((char)Convert.ToInt32(match.Groups[1].Value, 16)).ToString());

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
    /// A step as the runner's line: its operation and its values in order; a file's text with its line breaks as
    /// <c>\n</c>, and its path in quotes when it holds a space, as a script writes them.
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
                return (step.Do + " " + string.Join(" ", step.Values.Select(value => value.Value))).Trim();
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
