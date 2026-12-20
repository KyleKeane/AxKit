using AxAutomate.Core;

namespace AxAutomate.Tests;

/// <summary>The engine's pure parts (docs/axAutomate/SPEC.md AU-5.1, AU-5.2): a workflow as the lines the runner plays, and an expectation's marks.</summary>
[Trait("Holds", "workflows")]
public sealed class EngineTests
{
    private static readonly string[] Script =
    [
        "# axDown: the palette.",
        "",
        "start down",
        "keys ctrl+shift+p",
        "# The trust question may come.",
        "try said trust",
        "iffound keys enter",
        "  close  ",
    ];

    [Fact]
    public void A_script_plays_its_own_lines_numbered_by_their_line_each_with_its_step()
    {
        var workflow = ScriptReader.Parse(Script, "02-palette", @"C:\scripts\02-palette.txt");
        var lines = ScriptLines.FromScript(Script, workflow);
        Assert.Equal(["start down", "keys ctrl+shift+p", "try said trust", "iffound keys enter", "close"], lines.Select(line => line.Text));
        Assert.Equal([3, 4, 6, 7, 8], lines.Select(line => line.Number));
        Assert.True(workflow.Steps[2].IsNote);
        Assert.Same(workflow.Steps[3], lines[2].Step);
        Assert.Same(workflow.Steps[3].Then[0], lines[3].Step);
        Assert.Equal("keys", lines[3].Step!.Do);
    }

    [Fact]
    public void A_workflow_file_is_written_as_the_same_lines()
    {
        var workflow = WorkflowFile.Parse("""
            {"format": "axkit-workflow 1", "title": "Palette", "steps": [
              {"do": "file", "path": "my notes.md", "text": "# Notes\nOne line"},
              {"note": "Then the window."},
              {"do": "start", "app": "down", "path": "{temp}\\my notes.md"},
              {"do": "wait", "ms": 1500},
              {"do": "expect said", "text": "trust", "on failure": "continue", "then": [{"do": "keys", "keys": "enter"}]},
              {"do": "menu", "name": "Close all windows", "report": "Not closed", "then": [{"do": "expect closed"}]}
            ]}
            """, "palette", @"C:\flows\palette.workflow.json");
        var (lines, refusal) = ScriptLines.FromWorkflow(workflow);
        Assert.Null(refusal);
        Assert.Equal(
        [
            "file \"my notes.md\" # Notes\\nOne line",
            "start down {temp}\\my notes.md",
            "wait 1500",
            "try said trust",
            "iffound keys enter",
            "menu Close all windows",
            "expect closed",
        ], lines.Select(line => line.Text));
        Assert.Equal([1, 2, 3, 4, 5, 6, 7], lines.Select(line => line.Number));
        Assert.Same(workflow.Steps[5], lines[5].Step);
    }

    [Fact]
    public void What_this_version_cannot_play_makes_the_workflow_unrunnable_with_the_step_said()
    {
        static string? Refusal(string steps) =>
            ScriptLines.Prepare(WorkflowFile.Parse($$"""{"format": "axkit-workflow 1", "steps": [{{steps}}]}""", "w", @"C:\w.workflow.json"), nvda: false).Refusal;

        Assert.Null(Refusal("""{"do": "keys", "keys": "f1"}"""));
        Assert.Contains("otherwise", Refusal("""{"do": "keys", "keys": "f1"}, {"do": "expect said", "text": "x", "otherwise": [{"do": "close"}]}"""));
        Assert.Contains("step 1 goes on when it fails", Refusal("""{"do": "keys", "keys": "f1", "on failure": "continue"}"""));
        Assert.Contains("fly is not one the runner knows", Refusal("""{"do": "fly"}"""));
        Assert.Contains("needs NVDA", Refusal("""{"do": "expect spoken", "text": "x"}"""));
        Assert.Contains("not all understood", ScriptLines.Prepare(WorkflowFile.Parse("{}", "w", @"C:\w.workflow.json"), nvda: false).Refusal);
    }

    [Fact]
    public void A_step_whose_number_is_not_one_makes_the_workflow_unrunnable()
    {
        static string? Script(params string[] lines) => ScriptLines.CannotRun(ScriptReader.Parse(lines, "w", @"C:\w.txt"), nvda: false);
        static string? Json(string steps) =>
            ScriptLines.CannotRun(WorkflowFile.Parse($$"""{"format": "axkit-workflow 1", "steps": [{{steps}}]}""", "w", @"C:\w.workflow.json"), nvda: false);

        Assert.Null(Script("start down", "wait 1500", "use 1", "silence a.wav 500", "expect quiet 2000", "close"));
        Assert.Contains("wait 2s", Script("start down", "wait 2s"));
        Assert.Contains("use first", Script("use first"));
        Assert.Contains("use 0", Script("use 0"));
        Assert.Contains("silence a.wav", Script("silence a.wav"));
        Assert.Contains("expect quiet soon", Script("expect quiet soon"));
        Assert.Contains("\"wait x\"", Script("try said x", "iffound wait x"));
        Assert.Null(Json("""{"do": "wait", "ms": 1500}"""));
        Assert.Contains("whole number of milliseconds", Json("""{"do": "wait"}"""));
        Assert.Contains("whole number of milliseconds", ScriptLines.Prepare(WorkflowFile.Parse("""{"format": "axkit-workflow 1", "steps": [{"do": "wait", "ms": "soon"}]}""", "w", @"C:\w.workflow.json"), nvda: false).Refusal);
        Assert.Null(ScriptLines.BadNumber("keys f5"));
    }

    [Fact]
    public void A_bad_number_in_a_played_line_is_an_error_with_the_line_said()
    {
        // The engine's own check, for a line no reader checked (the command line plays a script's lines as they are):
        // Run.Step fails the step on it, through ScriptRunner's catch, and never plays it.
        Assert.Equal(1500, Run.Number("1500", "wait 1500"));
        var error = Assert.Throws<ArgumentException>(() => Run.Number("2s", "wait 2s"));
        Assert.Contains("\"wait 2s\" needs a whole number", error.Message);
        Assert.Throws<ArgumentException>(() => Run.Number("-5", "wait -5"));
    }

    [Fact]
    public void A_commands_text_is_matched_whole_so_a_label_with_its_menus_is_one_line_and_joined_lines_hold_only_side_by_side()
    {
        // The window's answer to "commands": the palette's lines, each a label with its menus, key and checked mark.
        const string answer = """["Name, Options, Sort by","The list's own order, Options, Sort by","Due date, Options, Sort by","Open, Context, Enter"]""";

        // One command with its menus is one line of the list: found when offered, not found when not.
        Assert.True(Run.Matches(answer, "Due date, Options, Sort by"));
        Assert.False(Run.Matches(answer, "Due date, Actions"));
        // Two lines joined match only side by side in that order: a refusal of both passes while both are offered.
        Assert.True(Run.Matches(answer, "\"Name, Options, Sort by\",\"The list's own order, Options, Sort by\""));
        Assert.False(Run.Matches(answer, "\"Name, Options, Sort by\",\"Due date, Options, Sort by\""));
        Assert.False(Run.Matches(answer, "\"Due date, Options, Sort by\",\"Name, Options, Sort by\""));
    }

    [Fact]
    public void A_refusal_of_several_joined_commands_is_refused_before_a_run_and_fails_when_played()
    {
        static string? Script(params string[] lines) => ScriptLines.CannotRun(ScriptReader.Parse(lines, "w", @"C:\w.txt"), nvda: false);

        Assert.Null(Script("start task", "refuse commands Due date, Options, Sort by", "refuse commands \"Open, Context, Enter\"", "refuse commands \"Chimes: ready, sent, replying, done, Options, Sounds, checked\""));
        // An expectation may join lines: it holds their order, as a context menu's.
        Assert.Null(Script("start task", "expect commands \"Select all, Actions, Ctrl+A\",\"Deselect all, Actions, Ctrl+Shift+A\""));
        var refusal = Script("start task", "refuse commands \"Open, Context, Enter\",\"Rename, Context, F2\"");
        Assert.Contains("\"refuse commands \"Open, Context, Enter\",\"Rename, Context, F2\"\"", refusal, StringComparison.Ordinal);
        Assert.Contains("write one \"refuse commands\" line a command", refusal, StringComparison.Ordinal);
        Assert.NotNull(Script("try said x", "iffound refuse commands \"A, Context\",\"B, Context\""));
        Assert.NotNull(ScriptLines.CannotRun(WorkflowFile.Parse("""{"format": "axkit-workflow 1", "steps": [{"do": "refuse commands", "text": "\"A, Context\",\"B, Context\""}]}""", "w", @"C:\w.workflow.json"), nvda: false));
        Assert.Null(ScriptLines.JoinedRefusal("refuse said \"a\",\"b\""));
        Assert.Null(ScriptLines.JoinedRefusal("expect commands \"a\",\"b\""));
    }

    [Fact]
    public void No_script_of_the_repository_refuses_several_joined_commands_in_one_line()
    {
        var root = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(root, "AxKit.sln")))
        {
            root = Path.GetDirectoryName(root) ?? throw new InvalidOperationException("No repository above the tests.");
        }

        // tests/nvda-scripts too, which the window test above does not read.
        var joined = new[] { "scripts", "nvda-scripts" }
            .Select(folder => Path.Combine(root, "tests", folder))
            .Where(Directory.Exists)
            .SelectMany(folder => Directory.GetFiles(folder, "*.txt", SearchOption.AllDirectories))
            .SelectMany(script => File.ReadAllLines(script).Select((line, index) => (script, index, ScriptLines.JoinedRefusal(line.Trim()))))
            .Where(found => found.Item3 is not null)
            .Select(found => $"{found.script}:{found.index + 1}: {found.Item3}");
        Assert.Empty(joined);
    }

    [Fact]
    public void From_the_window_a_file_step_must_stay_in_the_runs_folder()
    {
        static string? Script(params string[] lines) => ScriptLines.CannotRun(ScriptReader.Parse(lines, "w", @"C:\w.txt"), nvda: false, confined: true);

        Assert.Null(Script("mkdir flows", "file flows\\a.md text", "file {temp}\\b.md text", "silence s.wav 500", "file \"my notes.md\" x", "file a\\..\\b.md x"));
        Assert.Equal("step 2 writes outside the run's folder: D:\\docs\\x.md", Script("start down", "file D:\\docs\\x.md text"));
        Assert.Contains("step 1 writes outside", Script("file ..\\x.md text"));
        Assert.Contains("step 1 writes outside", Script("mkdir {temp}\\..\\elsewhere"));
        Assert.Contains("step 1 writes outside", Script("silence \\x.wav 500"));
        Assert.Contains("step 1 writes outside", Script("file \\u002e\\u002e\\x.md text"));
        Assert.Contains("step 1.1 writes outside", Script("try said x", "iffound file ..\\x.md y"));
        // A quote made by an escape would let the engine split another path than the one checked.
        Assert.Contains("step 1 writes outside", Script("file \\u0022..\\x.md\\u0022 text"));
        Assert.Contains("step 1 writes outside", ScriptLines.Prepare(WorkflowFile.Parse("""{"format": "axkit-workflow 1", "steps": [{"do": "mkdir", "path": "D:\\x"}]}""", "w", @"C:\w.workflow.json"), nvda: false, confined: true).Refusal);

        // The command line runs its scripts as they are.
        Assert.Null(ScriptLines.CannotRun(ScriptReader.Parse(["file C:\\x.md y"], "w", @"C:\w.txt"), nvda: false));
    }

    [Fact]
    public void The_run_steps_command_lines_are_named_each_once()
    {
        var lines = ScriptLines.FromScript(["run git init", "keys f5", "try said x", "iffound run git add .", "run git init"], null);
        Assert.Equal(["git init", "git add ."], ScriptLines.Commands(lines));
        Assert.Empty(ScriptLines.Commands(ScriptLines.FromScript(["start down", "close"], null)));
    }

    [Fact]
    public void The_command_lines_are_named_as_they_will_run()
    {
        // The escapes filled in as the engine fills them, and the run's own folder named, which only the run knows.
        var lines = ScriptLines.FromScript(["run echo one \\u003e {temp}\\out.txt", "run echo \\u0022two\\u0022"], null);
        Assert.Equal(["echo one > the run's folder\\out.txt", "echo \"two\""], ScriptLines.Commands(lines));
        Assert.Equal("type D:\\run\\a.txt \u00b7", ScriptLines.Filled("type {temp}\\a.txt \\u00b7", "D:\\run"));
    }
    /// <summary>
    /// Every script of the repository can run from the window, but the sensitive apps' own scripts (SPEC.md AU-6b.10),
    /// which the command line plays: such a script is excused only when its refusal is the sensitive one, it starts or
    /// launches a sensitive app by its first word, it writes nothing outside the run's folder, and it can run from the
    /// command line; so that a <c>run</c> line refused by mistake, or a script refused for anything else, fails here.
    /// </summary>
    [Fact]
    public void Every_script_of_the_repository_can_run_from_the_window_but_the_sensitive_apps_own()
    {
        var root = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(root, "AxKit.sln")))
        {
            root = Path.GetDirectoryName(root) ?? throw new InvalidOperationException("No repository above the tests.");
        }

        var scripts = Directory.GetFiles(Path.Combine(root, "tests", "scripts"), "*.txt", SearchOption.AllDirectories);
        Assert.NotEmpty(scripts);
        var refused = scripts.Select(ScriptReader.Read)
            .Select(workflow => (Workflow: workflow, ScriptLines.Prepare(workflow, nvda: false, confined: true).Refusal))
            .Where(pair => pair.Refusal is not null && !SensitiveAppsOwn(pair.Workflow, pair.Refusal))
            .Select(pair => $"{pair.Workflow.Path}: {pair.Refusal}");
        Assert.Empty(refused);
    }

    /// <summary>A script of the sensitive apps' own, refused from the window for that alone (<see cref="Every_script_of_the_repository_can_run_from_the_window_but_the_sensitive_apps_own"/>).</summary>
    private static bool SensitiveAppsOwn(Workflow workflow, string refusal) =>
        refusal == ScriptLines.Sensitive(workflow)
        && ScriptLines.Prepare(workflow, nvda: false).Lines.Any(line => StartsASensitiveApp(line.Text))
        && ScriptLines.Outside(workflow) is null
        && ScriptLines.CannotRun(workflow, nvda: false) is null;

    /// <summary>A <c>start</c> or <c>launch</c> line, after any <c>iffound</c>, whose first word opens a sensitive app.</summary>
    private static bool StartsASensitiveApp(string text)
    {
        var line = ScriptLines.Filled(text, "{temp}").Trim();
        while (line.StartsWith("iffound ", StringComparison.Ordinal))
        {
            line = line[8..].TrimStart();
        }

        var rest = line.StartsWith("start ", StringComparison.Ordinal) ? line[6..]
            : line.StartsWith("launch ", StringComparison.Ordinal) ? line[7..]
            : null;
        return rest is not null && SensitiveSteps.OfArguments(rest, AxKit.Core.Dispatch.Apps, AxKit.Core.Dispatch.Former) is not null;
    }

    [Fact]
    public void A_run_is_said_as_a_failing_step_and_one_line_at_its_end()
    {
        var workflow = ScriptReader.Parse(Script, "02-palette", @"C:\scripts\02-palette.txt");
        var rows = StepText.Rows(workflow);
        var lines = ScriptLines.FromScript(Script, workflow);

        var enter = new LineResult(lines[3], false, "not within 10 s; seen: nothing");
        var row = RunSentences.RowOf(rows, enter.Line.Step);
        Assert.Equal("3.1", row!.Number);
        Assert.Equal("Step 3.1 failed: Press Enter. Not within 10 s; seen: nothing.", RunSentences.StepFailed(row, enter));

        var (said, outcome) = RunSentences.Ended(workflow, new ScriptResult(false, string.Empty, enter, [], false), row);
        Assert.Equal("02-palette failed at step 3.1", said);
        Assert.Equal(new RunOutcome("failed at step 3.1", "3.1", "Not within 10 s; seen: nothing."), outcome);

        Assert.Equal("02-palette passed, 5 steps", RunSentences.Ended(workflow, new ScriptResult(true, string.Empty, null, [], false), null).Said);
        Assert.Equal("02-palette stopped", RunSentences.Ended(workflow, new ScriptResult(true, string.Empty, null, [], true), null).Said);
        Assert.Equal("02-palette failed after its steps: AxDown.log: ERROR x.", RunSentences.Ended(workflow, new ScriptResult(false, string.Empty, null, ["AxDown.log: ERROR x"], false), null).Said);
        Assert.Equal("Run finished: 3 of 5 workflows passed, 1 failed, 1 could not run", RunSentences.FolderEnded(3, 1, 1, stopped: false));
        Assert.Equal("Run stopped at 02-x: 1 passed, 3 not run", RunSentences.FolderEnded(1, 0, 0, stopped: true, stoppedAt: "02-x", notRun: 3));
        Assert.Equal("Run stopped: 2 passed, 1 failed, 2 not run", RunSentences.FolderEnded(2, 1, 0, stopped: true, stoppedAt: null, notRun: 2));
        Assert.Equal("Run stopped at 05-x: 4 passed", RunSentences.FolderEnded(4, 0, 0, stopped: true, stoppedAt: "05-x", notRun: 0));

        // The report of Ctrl+R (AU-4.5): the end as said, a blank line, the log with Windows' line ends.
        Assert.Equal("02-palette failed at step 3.\r\n\r\nok  1: start down\r\nFAIL 3: expect said x  -> seen: y\r\nThe timeline so far:\r\n0.1 s said: Ready",
            RunSentences.Report("02-palette failed at step 3", "ok  1: start down\nFAIL 3: expect said x  -> seen: y\r\nThe timeline so far:\n0.1 s said: Ready\r\n"));
    }

    [Fact]
    public void A_step_with_its_own_report_says_it_and_a_long_detail_is_cut()
    {
        var step = new WorkflowStep("menu", [new StepValue("name", "Close all windows")], WorkflowStep.Stop, "The palette did not close the windows", string.Empty, [], [], 0);
        var line = new ScriptLine(4, "menu Close all windows", step);
        var said = RunSentences.StepFailed(null, new LineResult(line, false, new string('x', 400)));
        Assert.StartsWith("Line 4 failed: The palette did not close the windows. Xxx", said);
        Assert.EndsWith("...", said);
    }

    [Fact]
    public void An_expectations_mark_names_the_kind_of_event_it_takes()
    {
        var sound = new Event(0, "sound", "Edge", false);
        var said = new Event(0, "say", "Sent. Background music on", true);
        var focus = new Event(0, "focus", "Conversation (List)", false);
        Assert.Equal("♪ Edge", sound.Spoken);
        Assert.Equal("! Sent. Background music on", said.Spoken);
        Assert.Equal("→ Conversation (List)", focus.Spoken);

        var (fitsSound, soundWords) = Window.Wanted("♪ Edge");
        Assert.True(fitsSound(sound));
        Assert.False(fitsSound(said));
        Assert.Equal("Edge", soundWords);

        var (fitsInterrupt, words) = Window.Wanted("! Background music on");
        Assert.True(fitsInterrupt(said));
        Assert.Equal("Background music on", words);

        var (fitsAny, _) = Window.Wanted("Conversation");
        Assert.True(fitsAny(focus));
        Assert.False(fitsAny(sound));
    }

    /// <summary>
    /// A <c>launch</c> of a background app started hidden waits for nothing (docs/axKit/automation.md, "Scripts"):
    /// <c>--hidden</c> as a word of its own; a hand-over that ends, and a word that only holds it, are waited for.
    /// </summary>
    [Theory]
    [InlineData("start --hidden", true)]
    [InlineData("template --hidden", true)]
    [InlineData("claude \"{temp}\\home\" --hide-on-close --hidden", true)]
    [InlineData("start", false)]
    [InlineData("template --launcher --search sprint", false)]
    [InlineData("down {temp}\\--hidden-notes.md", false)]
    public void A_launch_with_hidden_waits_for_nothing(string arguments, bool hidden)
    {
        Assert.Equal(hidden, Window.LaunchesHidden(arguments));
    }
}
