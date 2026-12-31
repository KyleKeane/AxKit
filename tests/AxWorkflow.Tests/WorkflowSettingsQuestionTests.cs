using System.Text.RegularExpressions;
using AxWorkflow.Core;

namespace AxWorkflow.Tests;

/// <summary>
/// A run from axWorkflow's window names, before it starts, what a window of the run would trust, run or write with
/// no <c>run</c> step to ask about (docs/axWorkflow/SPEC.md AU-D11, AU-6b.8; security rule SR-68): what its steps
/// write under the home of the run's windows, where a window reads its settings and its agreements as it starts;
/// each <c>start</c> or <c>launch</c> line that names the program its window starts, or opens a window on that home;
/// each file a started window is told to write outside the run's folder; and a <c># Needs:</c> line that makes the
/// run live. The question's words and their order (axKit's own summary first, then each list), each name on a line
/// of its own with nothing in it unseen, what raises it and what does not, the window asking it before the engine
/// plays with Cancel the default, the wait on its answer, every option the apps take judged, and the command line's
/// run, which seeds the home of its windows unasked as the repository's own scripts do.
/// </summary>
[Trait("Holds", "trust")]
public sealed class WorkflowSettingsQuestionTests
{
    private const string SettingsWhy = "Such settings can settle beforehand what a window would ask, or name a program the window starts. What a window of the run asks, it asks on the run's desktop, where you do not hear it and the workflow's keys answer it.";
    private const string StartsWhy = "Such a window runs that program on your computer, or can change those settings.";
    private const string WritesWhy = "A window told so makes the file, and an index beside it, new as it opens, over what is there.";
    private const string LiveWhy = "A live run is asked for by a Needs line: its windows may start the real Claude Code, not only the stand-in, and may install a program or an update.";
    private const string Commands = "command", Places = "place written", StartLines = "start line", WrittenFiles = "file a started window writes";

    /// <summary>The line before a list of one: what follows, whose text it is, and how long the line is as it is shown.</summary>
    private static string One(string what, string shown, bool folder = false) =>
        $"The {what}, in the workflow{(folder ? "s'" : "'s")} own text, on the next line, {shown.Length} characters long:";

    /// <summary>The line before a list of several (<paramref name="what"/> in the plural): how many lines follow and how long each is as it is shown.</summary>
    private static string Several(string what, bool folder, params string[] shown) =>
        $"The {shown.Length} {what}, in the workflow{(folder ? "s'" : "'s")} own text, on the next {shown.Length} lines, of {string.Join(", ", shown[..^1].Select(line => line.Length))} and {shown[^1].Length} characters:";

    private static IReadOnlyList<ScriptLine> Lines(params string[] lines) => ScriptLines.FromScript(lines, null);

    /// <summary>The question's lines as the notice shows them, one a line.</summary>
    private static string Text(params string[] lines) => string.Join("\r\n", lines);

    [Fact]
    public void A_workflow_that_writes_the_settings_its_windows_start_with_is_asked_about_first()
    {
        // No run step: the write alone raises the question, by the file's path under the home, never by its text.
        var question = RunSentences.Question([Lines("file home\\AxKit\\consent.json {\"agreed\": true}", "start down", "close")], one: true);
        Assert.Equal(
            Text("This workflow writes settings its windows start with, in 1 place.", "The place written, in the workflow's own text, on the next line, 18 characters long:", "AxKit\\consent.json", SettingsWhy, "Run it?"),
            question);
        Assert.DoesNotContain("agreed", question, StringComparison.Ordinal);

        // With a run step, the commands first; for a folder, every workflow's, each once.
        Assert.Equal(
            Text(
                "This workflow runs 1 command on your computer. It writes settings its windows start with, in 1 place.",
                "The command, in the workflow's own text, on the next line, 8 characters long:",
                "git init",
                "The place written, in the workflow's own text, on the next line, 17 characters long:",
                "AxKit\\axDown.json",
                SettingsWhy,
                "Run it?"),
            RunSentences.Question([Lines("run git init", "file home\\AxKit\\axDown.json {}")], one: true));
        Assert.Equal(
            Text(
                "These workflows run 1 command on your computer. They write settings their windows start with, in 2 places.",
                "The command, in the workflows' own text, on the next line, 8 characters long:",
                "git init",
                "The 2 places written, in the workflows' own text, on the next 2 lines, of 18 and 17 characters:",
                "AxKit\\consent.json",
                "AxKit\\axDown.json",
                SettingsWhy,
                "Run them?"),
            RunSentences.Question([Lines("file home\\AxKit\\consent.json {}"), Lines("run git init", "file home\\AxKit\\axDown.json {}", "file HOME\\axkit\\CONSENT.json {}")], one: false));
        Assert.Equal(
            Text("These workflows write settings their windows start with, in 1 place.", One(Places, "AxKit\\consent.json", folder: true), "AxKit\\consent.json", SettingsWhy, "Run them?"),
            RunSentences.Question([Lines("start down"), Lines("file home\\AxKit\\consent.json {}")], one: false));

        // A workflow file, through the lines the window makes of it.
        var file = WorkflowFile.Parse("""{"format": "axkit-workflow 1", "steps": [{"do": "file", "text": "{}", "path": "home\\AxKit\\consent.json"}, {"do": "start", "app": "down"}]}""", "w", @"C:\w.workflow.json");
        var (lines, refusal) = ScriptLines.Prepare(file, nvda: false, confined: true);
        Assert.Null(refusal);
        Assert.Equal(Text("This workflow writes settings its windows start with, in 1 place.", One(Places, "AxKit\\consent.json"), "AxKit\\consent.json", SettingsWhy, "Run it?"), RunSentences.Question([lines], one: true));
    }

    [Fact]
    public void Every_spelling_of_the_home_is_found_as_the_run_reads_it()
    {
        Assert.Equal(
            [
                "AxKit\\a.json", "AxKit\\b.json", "AxKit\\c.json", "AxKit\\sounds", "AxKit\\sounds\\d.wav", "AxKit\\e.json",
                "AxKit\\f.json", "AxKit\\my list.json", "AxKit\\g.json", "AxKit\\h.json",
            ],
            ScriptLines.SettingsWritten(Lines(
                "file HOME\\AxKit\\a.json x",
                "file {temp}\\home\\AxKit\\b.json x",
                "file x\\..\\home\\.\\AxKit\\c.json x",
                "mkdir home\\AxKit\\sounds",
                "silence home\\AxKit\\sounds\\d.wav 100",
                // A line under an iffound is named whether or not what it waits for ever comes: naming more is the
                // safe side.
                "try said x",
                "iffound file home\\AxKit\\e.json y",
                "file h\\u006fme\\AxKit\\f.json x",
                "file \"home\\AxKit\\my list.json\" x",
                "file home.\\AxKit\\g.json x",
                "file home/AxKit/h.json x",
                // Each once; the home itself is none of them.
                "file home\\AxKit\\a.json again",
                "mkdir home\\")));
    }

    /// <summary>
    /// A window of the run starts the program its own start line names (<c>--claude</c>), and the run's guard over
    /// Claude Code accepts any program in the run's folder, where a <c>file</c> step writes unasked: such a line is
    /// named, and so is one that opens a window on the home of the run's windows, where the window's own keys write.
    /// </summary>
    [Fact]
    public void A_window_started_with_a_program_or_on_the_settings_is_asked_about_first()
    {
        // What makes it a way to run a program with no run step: the guard takes the stand-in by its folder alone.
        var run = Path.Combine(Path.GetTempPath(), "axkit-automate", "a-run");
        Assert.True(AxKit.Core.ClaudeCodeProgram.IsStandIn(Path.Combine(run, "claude.cmd"), run));

        var program = Lines("file claude.cmd @echo off", "mkdir proj", "start chatcloud {temp}\\proj --claude {temp}\\claude.cmd", "close");
        Assert.Equal(["start chatcloud the run's folder\\proj --claude the run's folder\\claude.cmd"], ScriptLines.Started(program));
        Assert.Equal(
            Text(
                "This workflow starts a window with a program the workflow chooses, or on the settings its windows start with, in 1 start line.",
                One(StartLines, "start chatcloud the run's folder\\proj --claude the run's folder\\claude.cmd"),
                "start chatcloud the run's folder\\proj --claude the run's folder\\claude.cmd",
                StartsWhy,
                "Run it?"),
            RunSentences.Question([program], one: true));

        // Every spelling: a launch, under an iffound, the option in quotes or capitals, a program anywhere; and the
        // home in another case, through a folder and back, in quotes, the home itself, a path whose place cannot be
        // read (out of the run's folder, where the next workflow's home is; a stream's or a type's name after a colon).
        Assert.Equal(
            [
                "launch chatcloud --claude C:\\other\\claude.exe",
                "start chatcloud \"--claude\" the run's folder\\a.cmd",
                "start chatcloud --CLAUDE the run's folder\\b.cmd",
                "start down the run's folder\\home\\AxKit\\consent.json",
                "start file the run's folder\\HOME",
                "start down \"the run's folder\\x\\..\\home\\AxKit\\my list.json\"",
                "start down the run's folder\\..\\1\\home\\AxKit\\consent.json",
                "start down the run's folder\\home::$INDEX_ALLOCATION\\AxKit\\consent.json",
            ],
            ScriptLines.Started(Lines(
                "launch chatcloud --claude C:\\other\\claude.exe",
                "try said x",
                "iffound start chatcloud \"--claude\" {temp}\\a.cmd",
                "start chatcloud --CLAUDE {temp}\\b.cmd",
                "start down {temp}\\home\\AxKit\\consent.json",
                "start file {temp}\\HOME",
                "start down \"{temp}\\x\\..\\home\\AxKit\\my list.json\"",
                "start down {temp}\\..\\1\\home\\AxKit\\consent.json",
                "start down {temp}\\home::$INDEX_ALLOCATION\\AxKit\\consent.json",
                // Each once.
                "start down {temp}\\home\\AxKit\\consent.json")));

        // A workflow file's step, through the line the window makes of it.
        var file = WorkflowFile.Parse("""{"format": "axkit-workflow 1", "steps": [{"do": "start", "arguments": "--claude {temp}\\c.cmd", "path": "{temp}\\p", "app": "chatcloud"}]}""", "w", @"C:\w.workflow.json");
        Assert.Equal(["start chatcloud the run's folder\\p --claude the run's folder\\c.cmd"], ScriptLines.Started(ScriptLines.Prepare(file, nvda: false, confined: true).Lines));

        // For a folder, in the plural.
        Assert.Equal(
            Text(
                "These workflows start a window with a program a workflow chooses, or on the settings their windows start with, in 1 start line.",
                "The start line, in the workflows' own text, on the next line, 47 characters long:",
                "start chatcloud --claude the run's folder\\a.cmd",
                StartsWhy,
                "Run them?"),
            RunSentences.Question([Lines("start down"), Lines("start chatcloud --claude {temp}\\a.cmd")], one: false));
    }

    /// <summary>
    /// axChatCloud's window, started with <c>--record</c> and a path, makes that file new as it opens, over what is
    /// there, with no key and no question (<c>StreamRecorder</c>): a record path outside the run's folder is named
    /// as a file the started window writes; one inside it needs no line, and one under the home is a start line on
    /// the settings.
    /// </summary>
    [Fact]
    public void A_file_a_started_window_is_told_to_write_outside_the_runs_folder_is_asked_about_first()
    {
        Assert.Equal(["--record"], ScriptLines.WrittenFileOptions);
        var outside = Lines("start chatcloud {temp}\\proj --record C:\\work\\notes.md", "close");
        Assert.Equal(["C:\\work\\notes.md"], ScriptLines.StartWrites(outside));
        Assert.Empty(ScriptLines.Started(outside));
        Assert.Equal(
            Text("This workflow starts a window told to write 1 file outside the run's folder.", "The file a started window writes, in the workflow's own text, on the next line, 16 characters long:", "C:\\work\\notes.md", WritesWhy, "Run it?"),
            RunSentences.Question([outside], one: true));

        // Every spelling: a path of the window's own folder, a quoted one with a space, out of the run's folder by
        // two dots, a colon after the drive's, the option in capitals, under an iffound, in a launch; each once.
        Assert.Equal(
            ["notes.jsonl", "C:\\my work\\notes.md", "the run's folder\\..\\notes.md", "the run's folder\\a.md:b", "D:\\a.md", "E:\\a.md"],
            ScriptLines.StartWrites(Lines(
                "start chatcloud --record notes.jsonl",
                "start chatcloud --record \"C:\\my work\\notes.md\"",
                "start chatcloud --record {temp}\\..\\notes.md",
                "start chatcloud --record {temp}\\a.md:b",
                "try said x",
                "iffound start chatcloud --RECORD D:\\a.md",
                "launch chatcloud \"--record\" E:\\a.md",
                "start chatcloud {temp}\\p --record notes.jsonl")));

        // Inside the run's folder it needs no line (the repository's script 37 of axChatCloud records there); under
        // the home it is a start line on the settings; with no path the window starts on nothing.
        var inside = Lines("start chatcloud {temp}\\st --record {temp}\\stream.jsonl", "start chatcloud --record \"{temp}\\my st\\x\\..\\stream.jsonl\"", "start chatcloud --record", "type --record C:\\a.md");
        Assert.Empty(ScriptLines.StartWrites(inside));
        Assert.Null(RunSentences.Question([inside], one: true));
        var home = Lines("start chatcloud --record {temp}\\home\\AxKit\\consent.json");
        Assert.Empty(ScriptLines.StartWrites(home));
        Assert.Equal(["start chatcloud --record the run's folder\\home\\AxKit\\consent.json"], ScriptLines.Started(home));

        Assert.Equal(
            Text(
                "These workflows start a window told to write 2 files outside the run's folder.",
                "The 2 files a started window writes, in the workflows' own text, on the next 2 lines, of 7 and 7 characters:",
                "C:\\a.md",
                "C:\\b.md",
                WritesWhy,
                "Run them?"),
            RunSentences.Question([Lines("start chatcloud --record C:\\a.md"), Lines("start chatcloud --record C:\\b.md", "start chatcloud --record C:\\a.md")], one: false));
    }

    /// <summary>
    /// Windows reads a quote after a backslash as a character of the word, and the words of the line from there on
    /// may be cut elsewhere than this code cuts them: a path with a space that leaves the run's folder, or lies
    /// under the home, would be read as its first part, inside the folder. Such a line is not judged by its words:
    /// one that names the run's folder is a start line of the question, and one with a written-file option is named
    /// by all its arguments.
    /// </summary>
    [Fact]
    public void A_start_line_whose_words_Windows_may_cut_otherwise_is_not_judged_by_its_words()
    {
        var home = Lines("start down x\\\" \"{temp}\\a b\\..\\home\\AxKit\\consent.json\"");
        Assert.Equal(["start down x\\\" \"the run's folder\\a b\\..\\home\\AxKit\\consent.json\""], ScriptLines.Started(home));

        var record = Lines("start chatcloud x\\\" --record \"{temp}\\a b\\..\\..\\elsewhere.md\"");
        Assert.Equal(["chatcloud x\\\" --record \"the run's folder\\a b\\..\\..\\elsewhere.md\""], ScriptLines.StartWrites(record));
        Assert.Equal(["chatcloud \"--record\" C:\\a\\\"b.md"], ScriptLines.StartWrites(Lines("start chatcloud \"--record\" C:\\a\\\"b.md")));

        // Two quotes side by side inside a quoted word: Windows keeps one of them as a character of the word, and
        // this code drops both. A segment then reads as two dots here and as a name for the window: here the path
        // is a file beside the home, for the window the file under it.
        var doubled = Lines("start down \"{temp}\\home\\AxKit\\.\"\".\\..\\consent.json\"");
        Assert.Equal(["start down \"the run's folder\\home\\AxKit\\.\"\".\\..\\consent.json\""], ScriptLines.Started(doubled));
        var doubledRecord = Lines("start chatcloud --record \"{temp}\\home\\AxKit\\.\"\".\\..\\consent.json\"");
        Assert.Equal(["chatcloud --record \"the run's folder\\home\\AxKit\\.\"\".\\..\\consent.json\""], ScriptLines.StartWrites(doubledRecord));
        Assert.Equal(["start chatcloud --record \"the run's folder\\home\\AxKit\\.\"\".\\..\\consent.json\""], ScriptLines.Started(doubledRecord));

        // Without the option, or without the run's folder, such a line is as any other.
        var plain = Lines("start down \"C:\\my notes\\\"", "start chatcloud \"C:\\my project\\\" --model x", "start template --new \"\"");
        Assert.Empty(ScriptLines.Started(plain));
        Assert.Empty(ScriptLines.StartWrites(plain));
        Assert.Null(RunSentences.Question([plain], one: true));

        // The repository's own scripts: every start line that holds a backslash before a quote, or two quotes
        // together, raises no question by it (today one, axTemplate's `start template --new ""`).
        var scripts = Path.Combine(SourceTexts.RepositoryRoot(), "tests", "scripts");
        var uncertain = Directory.GetFiles(scripts, "*.txt", SearchOption.AllDirectories)
            .SelectMany(System.IO.File.ReadAllLines)
            .Where(line => Regex.IsMatch(line, "^(iffound )*(start|launch) ") && (line.Contains("\\\"", StringComparison.Ordinal) || line.Contains("\"\"", StringComparison.Ordinal)))
            .Distinct(StringComparer.Ordinal)
            .ToList();
        Assert.Contains("start template --new \"\"", uncertain);
        Assert.All(uncertain, line =>
        {
            Assert.Empty(ScriptLines.Started(Lines(line)));
            Assert.Empty(ScriptLines.StartWrites(Lines(line)));
        });
    }

    /// <summary>
    /// A workflow whose <c># Needs:</c> line names Claude Code signed in, the network or GitHub is played without the
    /// run's guard over Claude Code (SPEC.md AU-6b.9): the question says so, whatever else the workflow holds.
    /// </summary>
    [Fact]
    public void A_live_run_is_asked_about_first()
    {
        Assert.Equal(Text("This workflow is a live run.", LiveWhy, "Run it?"), RunSentences.Question([Lines("start chatcloud", "close")], one: true, live: 1));
        Assert.Equal(
            Text("This workflow runs 1 command on your computer. It is a live run.", One(Commands, "git init"), "git init", LiveWhy, "Run it?"),
            RunSentences.Question([Lines("run git init")], one: true, live: 1));
        Assert.Equal(
            Text("These workflows include 2 live runs.", LiveWhy, "Run them?"),
            RunSentences.Question([Lines("start chatcloud"), Lines("start chatcloud"), Lines("start down")], one: false, live: 2));
        Assert.Equal(
            Text("These workflows run 1 command on your computer. They include 1 live run.", One(Commands, "git init", folder: true), "git init", LiveWhy, "Run them?"),
            RunSentences.Question([Lines("run git init"), Lines("start chatcloud")], one: false, live: 1));

        // The window counts the workflows that will run by the very reading that lifts the guard for each.
        var window = System.IO.File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxWorkflow", "AutomateForm.Run.cs"));
        Assert.Contains("live: jobs.Count(job => job.Refusal is null && ScriptReader.IsLive(job.Workflow.Needs)));", window, StringComparison.Ordinal);
        Assert.Contains("options: new PlayOptions(Live: ScriptReader.IsLive(job.Workflow.Needs)));", window, StringComparison.Ordinal);
        Assert.True(ScriptReader.IsLive(ScriptReader.Parse(["# Workflow: Ask Claude", "# Needs: Claude Code signed in.", "", "start chatcloud"], "w", @"C:\w.txt").Needs));
        Assert.False(ScriptReader.IsLive(ScriptReader.Parse(["# Workflow: Ask the stand-in", "# Needs: Git installed.", "", "start chatcloud"], "w", @"C:\w.txt").Needs));
    }

    /// <summary>
    /// axKit's own words come first: one line that names every kind of thing the question holds, with its count, and
    /// the live run, so that no text of the workflow's, however long, stands between the user and what the question
    /// is about. Then each list, in one order, each after a line that says how many lines of the workflow's text
    /// follow and how many characters each has as it is shown, whatever its length (no threshold: the notice
    /// wraps at the window's width, which no number here knows), so that "the next line" is never counted through
    /// a text that wraps.
    /// </summary>
    [Fact]
    public void The_question_names_every_kind_and_count_before_any_text_of_the_workflow()
    {
        var lengthy = "echo " + new string('a', 5000);
        var question = RunSentences.Question(
            [Lines("run " + lengthy, "file home\\AxKit\\consent.json {}", "start chatcloud --claude {temp}\\a.cmd", "start chatcloud --record C:\\work\\notes.md")],
            one: true,
            live: 1)!;

        Assert.Equal(
            Text(
                "This workflow runs 1 command on your computer. It writes settings its windows start with, in 1 place. It starts a window with a program the workflow chooses, or on the settings its windows start with, in 1 start line. It starts a window told to write 1 file outside the run's folder. It is a live run.",
                "The command, in the workflow's own text, on the next line, 5005 characters long:",
                lengthy,
                "The place written, in the workflow's own text, on the next line, 18 characters long:",
                "AxKit\\consent.json",
                SettingsWhy,
                "The start line, in the workflow's own text, on the next line, 47 characters long:",
                "start chatcloud --claude the run's folder\\a.cmd",
                StartsWhy,
                "The file a started window writes, in the workflow's own text, on the next line, 16 characters long:",
                "C:\\work\\notes.md",
                WritesWhy,
                LiveWhy,
                "Run it?"),
            question);

        // The first line is whole before the first character a workflow wrote.
        Assert.True(question.IndexOf("It is a live run.", StringComparison.Ordinal) < question.IndexOf("echo ", StringComparison.Ordinal));

        // Several lines: the length of each, in the list's order, the short ones too.
        var second = "echo " + new string('b', 200);
        var start = "start chatcloud --claude {temp}\\" + new string('c', 150) + ".cmd";
        Assert.Equal(
            Text(
                "These workflows run 3 commands on your computer. They start a window with a program a workflow chooses, or on the settings their windows start with, in 2 start lines.",
                "The 3 commands, in the workflows' own text, on the next 3 lines, of 5005, 8 and 205 characters:",
                lengthy,
                "git init",
                second,
                "The 2 start lines, in the workflows' own text, on the next 2 lines, of 47 and 196 characters:",
                "start chatcloud --claude the run's folder\\a.cmd",
                "start chatcloud --claude the run's folder\\" + new string('c', 150) + ".cmd",
                StartsWhy,
                "Run them?"),
            RunSentences.Question([Lines("run " + lengthy, "run git init", "start chatcloud --claude {temp}\\a.cmd"), Lines("run " + second, start)], one: false));

        // No length is too small to be said: one character, and the length at which a place's name is cut.
        Assert.Equal(
            Text("This workflow runs 1 command on your computer.", "The command, in the workflow's own text, on the next line, 1 character long:", "x", "Run it?"),
            RunSentences.Question([Lines("run x")], one: true));
        var edge = "echo " + new string('d', RunSentences.NameLength - 5);
        Assert.Equal(
            Text("This workflow runs 1 command on your computer.", "The command, in the workflow's own text, on the next line, 120 characters long:", edge, "Run it?"),
            RunSentences.Question([Lines("run " + edge)], one: true));
    }

    /// <summary>
    /// A name is the workflow's own text: each stands on one line, after a line that says how many such lines
    /// follow; nothing in it is unseen (a line break made by an escape is written as its code, by
    /// <c>AxKit.Core.DisplayText</c>); and a long name of a place is cut, with its length said.
    /// </summary>
    [Fact]
    public void A_name_stands_on_one_line_with_nothing_unseen_and_a_long_one_is_cut()
    {
        var sentence = "AxKit\\a; b. Run it? Press Tab then Space.json";
        var broken = "AxKit\\x‹U+000A›Run it?";
        var lengthy = "AxKit\\" + new string('a', 300) + ".json";
        var question = RunSentences.Question(
            [Lines($"file \"home\\{sentence}\" x", "mkdir home\\AxKit\\x\\u000aRun it?", $"file home\\{lengthy} x", "run echo a\\u000aecho b\\u202e", "start chatcloud --claude {temp}\\a\\u0009b.cmd", "start chatcloud --record C:\\a\\u000ab.md")],
            one: true)!;

        Assert.Equal(
            Text(
                "This workflow runs 1 command on your computer. It writes settings its windows start with, in 3 places. It starts a window with a program the workflow chooses, or on the settings its windows start with, in 1 start line. It starts a window told to write 1 file outside the run's folder.",
                One(Commands, "echo a‹U+000A›echo b‹U+202E›"),
                "echo a‹U+000A›echo b‹U+202E›",
                // The length said of a cut name is that of the line as it is shown, its own "cut here" words included.
                Several("places written", false, sentence, broken, lengthy[..RunSentences.NameLength] + "... (cut here; 311 characters in all)"),
                sentence,
                broken,
                lengthy[..RunSentences.NameLength] + "... (cut here; 311 characters in all)",
                SettingsWhy,
                One(StartLines, "start chatcloud --claude the run's folder\\a‹U+0009›b.cmd"),
                "start chatcloud --claude the run's folder\\a‹U+0009›b.cmd",
                StartsWhy,
                One(WrittenFiles, "C:\\a‹U+000A›b.md"),
                "C:\\a‹U+000A›b.md",
                WritesWhy,
                "Run it?"),
            question);
        Assert.All(question, character => Assert.False(char.IsControl(character) && character is not ('\r' or '\n'), "A control character reached the question."));
    }

    [Fact]
    public void A_workflow_with_nothing_of_the_kind_is_not_asked_about()
    {
        // The run's folder beside the home, a name that only starts like it, the home's folder itself, a step that
        // writes nothing; a window on a file of the run's folder, on a folder that only starts like the home, on a
        // path of the window's own folder; a command handed to axTerminal's field, which axKit never sends; the
        // options as a typed text.
        var lines = Lines(
            "mkdir flows", "file flows\\a.md text", "file home.md x", "file homely\\AxKit\\consent.json x", "mkdir home", "silence s.wav 100",
            "start down {temp}\\flows\\a.md", "start file {temp}\\homely", "start down home\\AxKit\\consent.json", "start terminal {temp}\\flows --command echo one",
            "type --claude {temp}\\a.cmd", "type --record C:\\a.md", "type file home\\AxKit\\consent.json x", "close");
        Assert.Empty(ScriptLines.SettingsWritten(lines));
        Assert.Empty(ScriptLines.Started(lines));
        Assert.Empty(ScriptLines.StartWrites(lines));
        Assert.Null(RunSentences.Question([lines], one: true));
        Assert.Null(RunSentences.Question([], one: false));

        // A run step's question names each command on its line.
        Assert.Equal(Text("This workflow runs 1 command on your computer.", One(Commands, "git init"), "git init", "Run it?"), RunSentences.Question([Lines("run git init", "file a.md x")], one: true));
        Assert.Equal(
            Text("These workflows run 2 commands on your computer.", "The 2 commands, in the workflows' own text, on the next 2 lines, of 8 and 10 characters:", "git init", "git status", "Run them?"),
            RunSentences.Question([Lines("run git init"), Lines("run git status", "run git init")], one: false));
    }

    /// <summary>What every option of the sources is judged to be, for <see cref="Every_option_the_apps_take_is_judged_a_program_a_written_file_or_neither"/>.</summary>
    private const string Program = "a program the window starts", Written = "a file the window writes", Neither = "neither", Others = "another program's option", Words = "words, no option";

    /// <summary>
    /// Every text written like an option in the sources of the apps ("--name", read from every C# file of
    /// <c>src</c> but <c>ScriptLines.cs</c>, which holds the two lists), judged by reading what takes it. An app's
    /// own option is a program its window starts by itself, a file its window writes by itself, or neither (a
    /// folder or a file to open, a text for a field, a way to show the window, a door of the test runs); an option
    /// axKit hands to another program (Claude Code, winget, the chat server, KeePassXC's tool) or that the command
    /// line of the window scripts takes is none of a window's.
    /// </summary>
    private static readonly Dictionary<string, string> Judged = new(StringComparer.Ordinal)
    {
        // axChatCloud's window (StartupOptions): the program it starts, and the recording it makes new as it opens.
        ["--claude"] = Program,
        ["--record"] = Written,
        // axChatCloud's other options: the folder, texts, how the window shows; four accepted that change nothing.
        ["--project"] = Neither, ["--message"] = Neither, ["--title"] = Neither, ["--model"] = Neither, ["--hide-on-close"] = Neither,
        ["--hidden"] = Neither, ["--ai-tools"] = Neither, ["--cols"] = Neither, ["--rows"] = Neither, ["--source"] = Neither, ["--no-ax"] = Neither,
        // axTerminal: a command put into its field, never sent by axKit.
        ["--command"] = Neither,
        // axMedia, axRead, axTemplate, axList, axOpen, axClipboard, axHelp: how a start is taken, and the test runs' doors.
        ["--add"] = Neither, ["--new"] = Neither, ["--launcher"] = Neither, ["--search"] = Neither, ["--replace"] = Neither, ["--quick-add"] = Neither,
        ["--selection"] = Neither, ["--search-key"] = Neither, ["--task-key"] = Neither, ["--automation-key"] = Neither,
        // Every app.
        ["--help"] = Neither, ["--version"] = Neither,
        // Handed to Claude Code.
        ["--continue"] = Others, ["--resume"] = Others, ["--permission-mode"] = Others, ["--add-dir"] = Others, ["--setting-sources"] = Others,
        ["--include-partial-messages"] = Others, ["--input-format"] = Others, ["--output-format"] = Others, ["--no-session-persistence"] = Others,
        ["--permission-prompt-tool"] = Others, ["--replay-user-messages"] = Others, ["--verbose"] = Others, ["--mcp-config"] = Others, ["--scope"] = Others,
        ["--settings"] = Others, ["--strict-mcp-config"] = Others,
        // Handed to winget, to the chat server and to KeePassXC's tool (the window scripts' own command line, --no-replay
        // among its options, is tools/AxAutomate, whose sources are not read here).
        ["--accept-package-agreements"] = Others, ["--accept-source-agreements"] = Others, ["--custom"] = Others, ["--disable-interactivity"] = Others,
        ["--exact"] = Others, ["--id"] = Others, ["--silent"] = Others,
        ["--cors-origins"] = Others, ["--host"] = Others, ["--models-dir"] = Others, ["--models-max"] = Others, ["--models-preset"] = Others,
        ["--no-ui"] = Others, ["--offline"] = Others, ["--port"] = Others,
        ["--notes"] = Others, ["--url"] = Others,
        // An example in a comment of what a path is not.
        ["--secret"] = Words,
    };

    /// <summary>
    /// Nothing else holds the question's two lists of options to the apps: a new option of any app fails here until
    /// it is judged, and one judged a program or a written file must stand in the list the question reads.
    /// </summary>
    [Fact]
    public void Every_option_the_apps_take_is_judged_a_program_a_written_file_or_neither()
    {
        var source = Path.Combine(SourceTexts.RepositoryRoot(), "src");
        var found = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var file in Directory.GetFiles(source, "*.cs", SearchOption.AllDirectories))
        {
            var inside = Path.GetRelativePath(source, file).Split(Path.DirectorySeparatorChar);
            if (inside.Contains("bin") || inside.Contains("obj") || file.EndsWith(Path.Combine("AxWorkflow.Core", "ScriptLines.cs"), StringComparison.Ordinal))
            {
                continue;
            }

            found.UnionWith(Regex.Matches(System.IO.File.ReadAllText(file), "\"(--[A-Za-z][A-Za-z0-9-]*)\"").Select(match => match.Groups[1].Value));
        }

        Assert.True(found.Count > 40, "The options were not read from the sources.");
        var unjudged = found.Except(Judged.Keys).ToList();
        Assert.True(
            unjudged.Count == 0,
            $"Not judged: {string.Join(", ", unjudged)}. Read what takes each: a program a window starts by itself joins ScriptLines.ProgramOptions, a file a window writes by itself joins ScriptLines.WrittenFileOptions, and each is entered here with what it is.");
        Assert.Empty(Judged.Keys.Except(found));
        Assert.Equal(Judged.Where(judged => judged.Value == Program).Select(judged => judged.Key).Order(StringComparer.Ordinal), ScriptLines.ProgramOptions.Order(StringComparer.Ordinal));
        Assert.Equal(Judged.Where(judged => judged.Value == Written).Select(judged => judged.Key).Order(StringComparer.Ordinal), ScriptLines.WrittenFileOptions.Order(StringComparer.Ordinal));
    }

    /// <summary>
    /// The wait on the question's answer, without a window: only an answer of Run lets a run start; Cancel, which is
    /// the notice's default (Enter and Escape), is false; and a stop asked or a window closed while the notice waits
    /// ends the wait as a Cancel. That Enter and Escape reach Cancel in the notice itself, that "Not run" is then
    /// said and nothing of the run starts, and that Run starts it, are held by the window script
    /// <c>tests/scripts/axWorkflow/02-run.txt</c> alone.
    /// </summary>
    [Fact]
    public void Only_an_answer_of_Run_starts_a_run_and_a_stop_or_a_closed_window_is_a_Cancel()
    {
        Assert.True(QuestionWait.Answered(Task.FromResult(true), () => false, lookMs: 10));
        Assert.False(QuestionWait.Answered(Task.FromResult(false), () => false, lookMs: 10));

        // No answer, and the window gone or a stop asked: a Cancel, at the first look.
        var never = new TaskCompletionSource<bool>();
        var looks = 0;
        Assert.False(QuestionWait.Answered(never.Task, () => ++looks == 1, lookMs: 10));
        Assert.Equal(1, looks);

        // Gone after a while: the wait ends then, and not before.
        looks = 0;
        Assert.False(QuestionWait.Answered(never.Task, () => ++looks == 4, lookMs: 10));
        Assert.Equal(4, looks);

        // An answer that comes while it waits is the answer.
        foreach (var chosen in new[] { true, false })
        {
            var later = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            looks = 0;
            Assert.Equal(chosen, QuestionWait.Answered(later.Task, () => { if (++looks == 3) { later.SetResult(chosen); } return false; }, lookMs: 10));
        }
    }

    /// <summary>
    /// The window asks the question of the workflows that will run, in one notice whose default is Cancel, and no
    /// file of the window plays a workflow but behind that question's answer; the command line asks nothing and
    /// writes the home of its windows as a script says, which about a hundred scripts of the repository do before
    /// their window starts.
    /// </summary>
    [Fact]
    public void The_window_asks_before_it_plays_with_Cancel_the_default_and_the_command_line_seeds_unasked()
    {
        const string asking = "var question = RunSentences.Question(\n                [.. jobs.Where(job => job.Refusal is null).Select(job => job.Lines)],\n                workflowPath is not null,\n                live: jobs.Count(job => job.Refusal is null && ScriptReader.IsLive(job.Workflow.Needs)));";
        const string gate = "if (question is not null && !CommandsAllowed(question, workflowPath is not null))\n            {\n                cancelled = true;\n                return;\n            }";
        var root = SourceTexts.RepositoryRoot();

        // Every place of the window's own folder that plays a workflow: in a member that first makes the question of
        // every workflow that will run and ends, with nothing played, when it is not answered with Run.
        var plays = 0;
        foreach (var file in Directory.GetFiles(Path.Combine(root, "src", "AxWorkflow"), "*.cs", SearchOption.AllDirectories))
        {
            var inside = Path.GetRelativePath(root, file).Split(Path.DirectorySeparatorChar);
            if (inside.Contains("bin") || inside.Contains("obj"))
            {
                continue;
            }

            var text = System.IO.File.ReadAllText(file).Replace("\r\n", "\n");
            for (var play = text.IndexOf("ScriptRunner.Play(", StringComparison.Ordinal); play >= 0; play = text.IndexOf("ScriptRunner.Play(", play + 1, StringComparison.Ordinal))
            {
                if (text[(text.LastIndexOf('\n', play) + 1)..play].TrimStart().StartsWith("//", StringComparison.Ordinal))
                {
                    continue;
                }

                plays++;
                var member = Regex.Matches(text[..play], @"^    (private|public|protected|internal) ", RegexOptions.Multiline).LastOrDefault()?.Index ?? 0;
                var asked = text.IndexOf(asking, member, StringComparison.Ordinal);
                Assert.True(asked >= 0 && asked < play, $"{Path.GetFileName(file)} plays a workflow in a member that does not make the question of every workflow that will run.");
                var gated = text.IndexOf(gate, asked, StringComparison.Ordinal);
                Assert.True(gated > asked && gated < play, $"{Path.GetFileName(file)} plays a workflow that its question's answer does not stand before.");
            }
        }

        Assert.True(plays > 0, "No file of the window plays a workflow: the reading found nothing.");

        // One notice asks it, titled for every kind of thing it names, and Enter and Escape both decline; the wait
        // on its answer is the one the test above holds.
        var window = System.IO.File.ReadAllText(Path.Combine(root, "src", "AxWorkflow", "AutomateForm.Run.cs")).Replace("\r\n", "\n");
        Assert.Equal("Run this workflow?", RunSentences.QuestionTitle(one: true));
        Assert.Equal("Run these workflows?", RunSentences.QuestionTitle(one: false));
        var notice = window.IndexOf("Notice.Ask(", StringComparison.Ordinal);
        Assert.Equal(notice, window.LastIndexOf("Notice.Ask(", StringComparison.Ordinal));
        Assert.StartsWith(
            "Notice.Ask(RunSentences.QuestionTitle(one), text, \"&Run\", () => answer.TrySetResult(true), cancelled: () => answer.TrySetResult(false), cancelIsDefault: true)",
            window[notice..],
            StringComparison.Ordinal);
        Assert.Contains("return QuestionWait.Answered(answer.Task, () => _stopAsked || IsDisposed);", SourceTexts.MemberOfText(window, "private bool CommandsAllowed(string text, bool one)"), StringComparison.Ordinal);

        foreach (var file in Directory.GetFiles(Path.Combine(root, "tools", "AxAutomate"), "*.cs", SearchOption.AllDirectories))
        {
            Assert.DoesNotContain("RunSentences.Question(", System.IO.File.ReadAllText(file), StringComparison.Ordinal);
        }

        // The command line reads such a script as one that runs, and its run writes the file; so does a run that the
        // window started after its question.
        string[] script = ["file home\\AxKit\\consent.json {}"];
        Assert.Null(ScriptLines.CannotRun(ScriptReader.Parse(script, "w", @"C:\w.txt"), nvda: false));
        Assert.Null(ScriptLines.CannotRun(ScriptReader.Parse(script, "w", @"C:\w.txt"), nvda: false, confined: true));
        using var folder = new TempFolder("axworkflow-seeded");
        foreach (var hosted in new[] { false, true })
        {
            var temp = Path.Combine(folder.Path, hosted ? "window" : "command-line");
            Directory.CreateDirectory(temp);
            Assert.True(ScriptRunner.Play(ScriptLines.FromScript(script, null), @"C:\nowhere\AxKit.exe", temp, _ => { }, hosted: hosted).Ok);
            Assert.Equal("{}", System.IO.File.ReadAllText(Path.Combine(temp, ScriptLines.HomeFolder, "AxKit", "consent.json")));
        }
    }
}
