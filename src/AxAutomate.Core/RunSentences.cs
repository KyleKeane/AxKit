namespace AxAutomate.Core;

/// <summary>
/// How a workflow's run ended, for its row and its details (SPEC.md AU-4.2, AU-4.5): passed, failed at a step (its
/// row's number, empty when the failure came after the steps), stopped, or could not run; and what the runner saw.
/// </summary>
public sealed record RunOutcome(string Mark, string FailedStep, string Detail);

/// <summary>
/// The words of a run in axAutomate's window (SPEC.md AU-4.5): nothing for a step that passes; a failing step said as
/// it ends, "Step 7 failed: Expect said: Command palette. Not within 60 s; seen: ...", with the step's own report
/// first when it has one; one line at the end, "02-palette passed, 6 steps" or "02-palette failed at step 3"; and the
/// mark the rows carry after it.
/// </summary>
public static class RunSentences
{
    /// <summary>The most of what the runner saw that is said; the details hold the same, cut the same way.</summary>
    public const int DetailLength = 240;

    /// <summary>The row of the step a line stands for: the very record (a workflow may hold two equal steps), or null.</summary>
    public static StepRow? RowOf(IReadOnlyList<StepRow> rows, WorkflowStep? step) =>
        step is null ? null : rows.FirstOrDefault(row => ReferenceEquals(row.Step, step));

    /// <summary>"Step 3" by its row's number, or "Line 12" when the line stands for no step known.</summary>
    public static string StepName(StepRow? row, ScriptLine line) => row is null ? "Line " + line.Number : "Step " + row.Number;

    /// <summary>A failing step as it ends: its name, its report or its sentence, and what the runner saw.</summary>
    public static string StepFailed(StepRow? row, LineResult result)
    {
        var step = result.Line.Step;
        var what = step is null ? result.Line.Text : step.Report.Length > 0 ? step.Report : StepText.Sentence(step);
        return $"{StepName(row, result.Line)} failed: {Sentence(what)}{Saw(result.Detail)}";
    }

    /// <summary>The line at a workflow's end, and the mark its row and its failed step's row carry after it.</summary>
    public static (string Said, RunOutcome Outcome) Ended(Workflow workflow, ScriptResult result, StepRow? failedRow)
    {
        var title = workflow.Title;
        if (result.Failed is { } failed)
        {
            var number = failedRow?.Number ?? string.Empty;
            var at = failedRow is null ? "at line " + failed.Line.Number : "at step " + number;
            return ($"{title} failed {at}", new RunOutcome("failed " + at, number, Sentence(Cut(failed.Detail ?? string.Empty))));
        }

        if (!result.Ok)
        {
            var problem = Sentence(Cut(string.Join("; ", result.Problems)));
            return ($"{title} failed after its steps: {problem}", new RunOutcome("failed after its steps", string.Empty, problem));
        }

        if (result.Stopped)
        {
            return ($"{title} stopped", new RunOutcome("stopped", string.Empty, "Stopped with Escape before its end"));
        }

        var steps = StepText.Count(workflow.StepCount, "step");
        return ($"{title} passed, {steps}", new RunOutcome("passed", string.Empty, $"All {steps} passed"));
    }

    /// <summary>A workflow that cannot run (AU-3.3.2): the line said and its row's mark.</summary>
    public static (string Said, RunOutcome Outcome) CannotRun(Workflow workflow, string refusal) =>
        ($"{workflow.Title} cannot run: {refusal}", new RunOutcome("cannot run", string.Empty, refusal));

    /// <summary>The title of the notice that asks <see cref="Question"/>: the question itself, whatever the text names.</summary>
    public static string QuestionTitle(bool one) => one ? "Run this workflow?" : "Run these workflows?";

    /// <summary>
    /// The most of a written place's name that <see cref="Question"/> shows: a longer one is cut there, with its
    /// length said. A command, a start line and a file a started window writes are never cut. The line before a
    /// list says the length of every line shown, whatever it is: this number is no threshold of that.
    /// </summary>
    public const int NameLength = 120;

    /// <summary>
    /// The question before a run from the window (AU-D11), or null when the workflows hold nothing to ask about.
    /// <paramref name="workflows"/>: the lines of each workflow that will run; <paramref name="one"/>: a single
    /// workflow, not a folder's; <paramref name="live"/>: how many of them are live runs (their <c># Needs:</c>
    /// line, <see cref="ScriptReader.IsLive"/>), which are played without the run's guard over Claude Code.
    /// <para>
    /// The first line is axKit's own and names every kind of thing the question holds, with its count, and the live
    /// runs, before any text a workflow wrote: however long a command is, what the question is about is heard
    /// first. Then each kind's list, in the same order, one thing a line: the <c>run</c> steps' command lines as
    /// they will run (<see cref="ScriptLines.Commands"/>); what the steps write under the home of the run's windows
    /// (<see cref="ScriptLines.SettingsWritten"/>), by path and never by text; the <c>start</c> and <c>launch</c>
    /// lines that name a program for their window to start or open a window on that home
    /// (<see cref="ScriptLines.Started"/>); the files a started window is told to write outside the run's folder
    /// (<see cref="ScriptLines.StartWrites"/>); each of the last three with why it matters after it. Then what a
    /// live run is, and "Run it?" ("Run them?" for a folder).
    /// </para>
    /// <code>
    /// This workflow runs 1 command on your computer. It writes settings its windows start with, in 1 place.
    /// The command, in the workflow's own text, on the next line, 8 characters long:
    /// git init
    /// The place written, in the workflow's own text, on the next line, 18 characters long:
    /// AxKit\consent.json
    /// Such settings can settle beforehand what a window would ask, or name a program the window starts. What a window of the run asks, it asks on the run's desktop, where you do not hear it and the workflow's keys answer it.
    /// Run it?
    /// </code>
    /// Every name is the workflow's own text, and is treated as such: the line before a list says how many lines of
    /// it follow, so that a name written like one of axKit's sentences is counted among the workflow's, and how
    /// many characters each has as it is shown, whatever its length (the notice wraps at the window's width, which
    /// no number here knows), so that the next line is never counted through a text that wraps: "on the next line,
    /// 8 characters long:", "on the next 3 lines, of 5005, 8 and 205 characters:"; each name stands on one line
    /// with nothing in it unseen or unheard
    /// (<see cref="AxKit.Core.DisplayText.VisibleCommand"/>, which writes a line break made by an escape as its
    /// code); a place's name longer than <see cref="NameLength"/> is cut, with its length said. A command, a start
    /// line and a written file's path are never cut: they are what would run or be written.
    /// </summary>
    public static string? Question(IReadOnlyList<IReadOnlyList<ScriptLine>> workflows, bool one, int live = 0)
    {
        var commands = Shown(workflows.SelectMany(ScriptLines.Commands), StringComparer.Ordinal);
        var settings = Shown(workflows.SelectMany(ScriptLines.SettingsWritten), StringComparer.OrdinalIgnoreCase);
        var starts = Shown(workflows.SelectMany(ScriptLines.Started), StringComparer.Ordinal);
        var writes = Shown(workflows.SelectMany(ScriptLines.StartWrites), StringComparer.OrdinalIgnoreCase);
        if (commands.Count == 0 && settings.Count == 0 && starts.Count == 0 && writes.Count == 0 && live == 0)
        {
            return null;
        }

        var its = one ? "its" : "their";
        var summary = new List<string>();
        if (commands.Count > 0)
        {
            summary.Add($"{Who()} {(one ? "runs" : "run")} {StepText.Count(commands.Count, "command")} on your computer.");
        }

        if (settings.Count > 0)
        {
            summary.Add($"{Who()} {(one ? "writes" : "write")} settings {its} windows start with, in {StepText.Count(settings.Count, "place")}.");
        }

        if (starts.Count > 0)
        {
            summary.Add($"{Who()} {(one ? "starts" : "start")} a window with a program {(one ? "the" : "a")} workflow chooses, or on the settings {its} windows start with, in {StepText.Count(starts.Count, "start line")}.");
        }

        if (writes.Count > 0)
        {
            summary.Add($"{Who()} {(one ? "starts" : "start")} a window told to write {StepText.Count(writes.Count, "file")} outside the run's folder.");
        }

        if (live > 0)
        {
            summary.Add(one ? $"{Who()} is a live run." : $"{Who()} include {StepText.Count(live, "live run")}.");
        }

        var lines = new List<string> { string.Join(' ', summary) };
        List(commands, "command", "commands", cut: false, why: null);
        List(settings, "place written", "places written", cut: true, why: "Such settings can settle beforehand what a window would ask, or name a program the window starts. What a window of the run asks, it asks on the run's desktop, where you do not hear it and the workflow's keys answer it.");
        List(starts, "start line", "start lines", cut: false, why: "Such a window runs that program on your computer, or can change those settings.");
        List(writes, "file a started window writes", "files a started window writes", cut: false, why: "A window told so makes the file, and an index beside it, new as it opens, over what is there.");
        if (live > 0)
        {
            lines.Add("A live run is asked for by a Needs line: its windows may start the real Claude Code, not only the stand-in, and may install a program or an update.");
        }

        lines.Add(one ? "Run it?" : "Run them?");
        return string.Join("\r\n", lines);

        // The first sentence names the workflow, the later ones go on from it.
        string Who() => summary.Count == 0 ? (one ? "This workflow" : "These workflows") : one ? "It" : "They";

        // One kind's list: the line that says how many lines of the workflow's text follow and how long each is as
        // it is shown, with no threshold; the names; why the kind matters.
        void List(List<string> names, string name, string plural, bool cut, string? why)
        {
            if (names.Count == 0)
            {
                return;
            }

            var own = one ? "the workflow's own text" : "the workflows' own text";
            var shown = cut ? [.. names.Select(CutName)] : names;
            lines.Add(shown.Count == 1
                ? $"The {name}, in {own}, on the next line, {StepText.Count(shown[0].Length, "character")} long:"
                : $"The {shown.Count} {plural}, in {own}, on the next {shown.Count} lines, of {string.Join(", ", shown.Take(shown.Count - 1).Select(line => line.Length))} and {shown[^1].Length} characters:");
            lines.AddRange(shown);
            if (why is not null)
            {
                lines.Add(why);
            }
        }
    }

    /// <summary>What a workflow wrote, as the question shows it: each once, on one line, nothing in it unseen, none empty.</summary>
    private static List<string> Shown(IEnumerable<string> names, StringComparer same) =>
        [.. names.Select(AxKit.Core.DisplayText.VisibleCommand).Where(name => name.Length > 0).Distinct(same)];

    /// <summary>A place's name, cut at <see cref="NameLength"/> with its length said, never through a character written as a pair.</summary>
    private static string CutName(string name)
    {
        if (name.Length <= NameLength)
        {
            return name;
        }

        var kept = char.IsHighSurrogate(name[NameLength - 1]) ? NameLength - 1 : NameLength;
        return $"{name[..kept]}... (cut here; {name.Length} characters in all)";
    }

    /// <summary>
    /// The line after a folder's run: how many passed of how many, and the rest by kind, "Run finished: 3 of 5
    /// workflows passed, 1 failed, 1 could not run". A stopped run names the workflow it stopped in, when one was
    /// going on, and counts the workflows it never reached: "Run stopped at 02-x: 1 passed, 3 not run".
    /// </summary>
    public static string FolderEnded(int passed, int failed, int cannotRun, bool stopped, string? stoppedAt = null, int notRun = 0)
    {
        var total = passed + failed + cannotRun;
        var parts = new List<string> { stopped ? $"{passed} passed" : $"{passed} of {StepText.Count(total, "workflow")} passed" };
        if (failed > 0)
        {
            parts.Add($"{failed} failed");
        }

        if (cannotRun > 0)
        {
            parts.Add($"{cannotRun} could not run");
        }

        if (stopped && notRun > 0)
        {
            parts.Add($"{notRun} not run");
        }

        var head = !stopped ? "Run finished" : stoppedAt is null ? "Run stopped" : "Run stopped at " + stoppedAt;
        return head + ": " + string.Join(", ", parts);
    }

    /// <summary>
    /// The report of one workflow's run (AU-4.5), the text Ctrl+R shows: its end as said, a blank line, then the
    /// runner's log as it is, every line played ("ok  3: keys ctrl+f", "FAIL 7: expect said ...  -> ...") and the
    /// timeline of what was said and focused, with Windows' line ends so that the notice's text shows one per line.
    /// </summary>
    public static string Report(string ended, string log) =>
        (Sentence(ended) + "\n\n" + log.TrimEnd()).Replace("\r\n", "\n").Replace("\n", "\r\n");

    /// <summary>Text cut to <see cref="DetailLength"/>, with "..." where it was cut.</summary>
    public static string Cut(string text)
    {
        var flat = text.Replace("\r", string.Empty).Replace('\n', ' ').Trim();
        return flat.Length <= DetailLength ? flat : flat[..DetailLength].TrimEnd() + "...";
    }

    private static string Saw(string? detail) => string.IsNullOrWhiteSpace(detail) ? string.Empty : " " + Sentence(Cut(detail));

    /// <summary>A part said as a sentence: a capital first, a full stop after it unless it ends in one already.</summary>
    private static string Sentence(string text)
    {
        var trimmed = text.Trim();
        if (trimmed.Length == 0)
        {
            return trimmed;
        }

        trimmed = char.ToUpperInvariant(trimmed[0]) + trimmed[1..];
        return trimmed.EndsWith('.') || trimmed.EndsWith("...", StringComparison.Ordinal) ? trimmed : trimmed + ".";
    }
}
