using AxAutomate.Core;

namespace AxAutomate.Tests;

/// <summary>
/// A step of a workflow run from axAutomate's window never writes outside its run's folder (security rule SR-68,
/// docs/axAutomate/SPEC.md AU-6b.8), held on the text the run plays: the check before a run reads the path as the
/// engine reads it from the played line, <c>{temp}</c> and the escapes filled; a step of a workflow file plays the
/// values its operation takes and no other, and one that holds another cannot run; the row's sentence is made of what
/// is played; and the engine itself, hosted, refuses the write whose path leaves the folder it was given.
/// </summary>
[Trait("Holds", "trust")]
public sealed class WorkflowConfinementTests
{
    private static Workflow File(string steps) =>
        WorkflowFile.Parse($$"""{"format": "axkit-workflow 1", "steps": [{{steps}}]}""", "w", @"C:\w.workflow.json");

    private static string? Confined(Workflow workflow) => ScriptLines.CannotRun(workflow, nvda: false, confined: true);

    private static string? Script(params string[] lines) => Confined(ScriptReader.Parse(lines, "w", @"C:\w.txt"));

    [Fact]
    public void The_check_reads_the_path_the_run_plays()
    {
        // The engine fills the escapes into the whole line and then takes a file's path up to the first space: an
        // escape that makes a space ends the path there, whatever follows it.
        Assert.Equal("step 1 writes outside the run's folder: ..\\x", Script("file ..\\x\\u0020y\\..\\axkit-automate-confined\\z text"));
        // No path leaves the folder and comes back in by a name the check itself uses.
        Assert.Contains("step 1 writes outside", Script("mkdir ..\\x\\..\\axkit-automate-confined\\z"));
        Assert.Contains("step 2 writes outside", Script("start down", "silence ..\\x\\..\\axkit-automate-confined\\z.wav 500"));
        // A workflow file's values are played in the operation's own order, whatever the file's: the length of a
        // silence written first is never played as its path.
        Assert.Contains("needs a file name and a length", Confined(File("""{"do": "silence", "ms": "..\\x.wav", "path": "500"}""")));
        Assert.Equal("step 1 writes outside the run's folder: ..\\my notes.md", Confined(File("""{"do": "file", "path": "..\\my notes.md", "text": "x"}""")));
        Assert.Equal("step 1 writes outside the run's folder: ..\\elsewhere", Script("mkdir {temp}\\..\\elsewhere"));
        Assert.Equal("step 1 writes outside the run's folder: a\\the run's folder\\b.md", Script("file a\\{temp}\\b.md x"));

        // What stays inside still runs.
        Assert.Null(Script("mkdir a b", "file {temp}\\b.md text", "file \"my notes.md\" x", "silence s.wav 500", "file a\\u0020b.md x"));
        Assert.Null(Confined(File("""{"do": "file", "path": "my notes.md", "text": "x"}, {"do": "silence", "ms": 500, "path": "s.wav"}, {"do": "mkdir", "path": "flows"}""")));
    }

    [Fact]
    public void A_step_with_a_value_its_operation_does_not_take_cannot_run()
    {
        // A second value with a rooted path, with a path out of the folder, and with one made by escapes: each was
        // joined into the line the run played, while the row and the check read path alone.
        Assert.Equal("step 1 has a value its step does not take: to", Confined(File("""{"do": "mkdir", "to": "D:\\x", "path": "ok"}""")));
        Assert.Equal("step 2 has a value its step does not take: to", Confined(File("""{"do": "start", "arguments": "down"}, {"do": "silence", "to": "..\\x.wav", "path": "500"}""")));
        Assert.Equal("step 1 has a value its step does not take: to", Confined(File("""{"do": "mkdir", "to": "\\u002e\\u002e\\x", "path": "ok"}""")));
        // In a block, by its row's number; a key in another case is another key; the command line refuses it too.
        Assert.Equal("step 1.1 has a value its step does not take: path", Confined(File("""{"do": "expect said", "text": "x", "on failure": "continue", "then": [{"do": "keys", "keys": "enter", "path": "q"}]}""")));
        Assert.Equal("step 1 has a value its step does not take: Path", Confined(File("""{"do": "mkdir", "Path": "ok"}""")));
        Assert.Equal("step 1 has a value its step does not take: to", ScriptLines.CannotRun(File("""{"do": "mkdir", "to": "D:\\x", "path": "ok"}"""), nvda: false));

        // Every operation the engine knows says which values it takes, and no other operation does; a script's line is
        // read into those same keys, and its step is written back as the line it was.
        Assert.Equal(ScriptLines.Known.Order(StringComparer.Ordinal), ScriptLines.Takes.Keys.Order(StringComparer.Ordinal));
        foreach (var (operation, keys) in ScriptLines.Takes.Where(takes => takes.Value.Count > 0))
        {
            var line = operation + (operation == "held" ? " resent 100 2 f1 escape enter" : " 100 2 f1 escape enter");
            var step = ScriptReader.Step(line, 1);
            Assert.Equal(operation, step.Do);
            Assert.All(step.Values, value => Assert.Contains(value.Key, keys));
            Assert.Equal(line, ScriptLines.Line(step));
        }

        Assert.Equal("step 1 has a value its step does not take: text", Script("close the window"));

        // The keys the specification's table names all run (SPEC.md AU-3.3).
        Assert.Null(Confined(File("""
            {"do": "file", "path": "notes.md", "text": "# Notes\nOne line"},
            {"do": "start", "app": "down", "path": "{temp}\\notes.md"},
            {"do": "keys", "keys": "ctrl+shift+p"},
            {"do": "expect said", "text": "trust", "on failure": "continue", "then": [{"do": "wait", "ms": 1500}, {"do": "keys", "keys": "enter"}]},
            {"do": "menu", "name": "Close all windows", "on failure": "stop", "report": "Not closed", "note": "The last one."},
            {"do": "do", "command": "Find"},
            {"do": "mcp call", "tool": "axkit_windows", "arguments": {}},
            {"do": "expect quiet", "ms": 500},
            {"do": "close"}
            """)));
    }

    [Fact]
    public void A_row_says_the_values_the_run_plays()
    {
        static WorkflowStep Step(string step) => File(step).Steps[0];

        // The values by the operation's keys, in its order, whatever the file's.
        var start = Step("""{"do": "start", "path": "notes.md", "app": "down"}""");
        Assert.Equal("start down notes.md", ScriptLines.Line(start));
        Assert.Equal("Start down notes.md", StepText.Sentence(start));
        var silence = Step("""{"do": "silence", "ms": 500, "path": "s.wav"}""");
        Assert.Equal("silence s.wav 500", ScriptLines.Line(silence));
        Assert.Equal("Make a silent sound s.wav, 0.5 seconds", StepText.Sentence(silence));

        // A value the operation does not take is neither played nor said (and the workflow cannot run).
        var folder = Step("""{"do": "mkdir", "to": "D:\\x", "path": "ok"}""");
        Assert.Equal("mkdir ok", ScriptLines.Line(folder));
        Assert.Equal("Make the folder ok", StepText.Sentence(folder));

        // The escapes filled as the run fills them, and a path as the run reads it from the line.
        Assert.Equal("Type a\u00b7b", StepText.Sentence(ScriptReader.Step("type a\\u00b7b", 1)));
        Assert.Equal("Make the file a", StepText.Sentence(ScriptReader.Step("file a\\u0020b.md text", 1)));
        Assert.Equal("Make the folder ..\\x", StepText.Sentence(Step("""{"do": "mkdir", "path": "\\u002e\\u002e\\x"}""")));
        Assert.Equal("Run echo one > {temp}\\out.txt", StepText.Sentence(ScriptReader.Step("run echo one \\u003e {temp}\\out.txt", 1)));
        Assert.Equal("1. Make the file my notes.md", StepText.Rows(File("""{"do": "file", "path": "my notes.md", "text": "x"}"""))[0].Label);
    }

    /// <summary>
    /// The engine's own hold: hosted, a step whose path leaves the folder the run was given fails and writes nothing,
    /// whatever read the workflow before; a file that is there outside the folder is never written over.
    /// </summary>
    [Fact]
    public void A_hosted_run_writes_nothing_outside_the_folder_it_was_given()
    {
        using var folder = new TempFolder("axautomate-confined");
        var kept = folder.File("keep.wav", "kept");
        // A folder with a space in its name: {temp} inside a file step's path then ends the path at that space.
        var temp = Path.Combine(folder.Path, "the run");
        Directory.CreateDirectory(temp);

        foreach (var line in new[] { "silence ..\\keep.wav 100", "file ..\\x.md y", "mkdir ..\\made", "file inside\\..\\{temp}\\b.md text" })
        {
            var result = ScriptRunner.Play(ScriptLines.FromScript(["mkdir inside", line], null), @"C:\nowhere\AxKit.exe", temp, _ => { }, hosted: true);

            Assert.False(result.Ok, line);
            Assert.Equal(2, result.Failed!.Line.Number);
            Assert.StartsWith("this step writes outside the run's folder: ", result.Failed.Detail, StringComparison.Ordinal);
        }

        Assert.Equal("kept", System.IO.File.ReadAllText(kept));
        Assert.Equal(["keep.wav", "the run"], Directory.GetFileSystemEntries(folder.Path).Select(Path.GetFileName).Order(StringComparer.Ordinal));
        Assert.True(Directory.Exists(Path.Combine(temp, "inside")));

        // The command line's run is given no such hold: its scripts are the repository's own.
        var free = ScriptRunner.Play(ScriptLines.FromScript(["file ..\\x.md y"], null), @"C:\nowhere\AxKit.exe", temp, _ => { });
        Assert.True(free.Ok);
        Assert.True(System.IO.File.Exists(Path.Combine(folder.Path, "x.md")));
    }

    /// <summary>
    /// A colon after the drive's names a stream of a file or the type of one, and Windows reads a folder's name with
    /// such an end as the folder itself: <c>home::$INDEX_ALLOCATION\AxKit\consent.json</c> is the file under the home
    /// while its text is not under it. No step writes at a path that holds one: the check before a run refuses it,
    /// and the engine, hosted, writes nothing.
    /// </summary>
    [Fact]
    public void A_path_with_a_colon_after_the_drives_is_no_path_of_the_run()
    {
        using var folder = new TempFolder("axautomate-colon");
        var temp = Path.Combine(folder.Path, "run");
        Directory.CreateDirectory(Path.Combine(temp, ScriptLines.HomeFolder, "AxKit"));

        foreach (var line in new[] { "file home::$INDEX_ALLOCATION\\AxKit\\consent.json {}", "file home\\AxKit\\consent.json::$DATA {}", "mkdir home::$INDEX_ALLOCATION\\AxKit\\made", "silence home\\AxKit:s.wav 100", "file {temp}\\home:x y" })
        {
            var result = ScriptRunner.Play(ScriptLines.FromScript([line], null), @"C:\nowhere\AxKit.exe", temp, _ => { }, hosted: true);

            Assert.False(result.Ok, line);
            Assert.StartsWith("this step writes outside the run's folder: ", result.Failed!.Detail, StringComparison.Ordinal);
            Assert.Contains("step 1 writes outside the run's folder: ", Script(line), StringComparison.Ordinal);
        }

        Assert.Empty(Directory.GetFileSystemEntries(Path.Combine(temp, ScriptLines.HomeFolder, "AxKit")));
        Assert.Null(ScriptLines.Inside(temp, "home::$INDEX_ALLOCATION\\AxKit\\consent.json"));
        Assert.Null(ScriptLines.Inside(temp, "a.md:stream"));
        Assert.Null(ScriptLines.Inside(temp, temp + ":stream"));

        // The drive's own colon is a path's: a full path in the run's folder stays one.
        Assert.Equal(Path.Combine(temp, "a.md"), ScriptLines.Inside(temp, Path.Combine(temp, "a.md")));
    }

    /// <summary>
    /// A leading <c>{temp}\</c> on a writing step's path is read as nothing before the line is filled, since the path
    /// is joined to the run's folder anyway: a run's folder with a space in its name (a user's name with one) then
    /// neither ends a <c>file</c> step's path at that space nor fails the step, and the check before the run and the
    /// run read one path.
    /// </summary>
    [Fact]
    public void A_leading_temp_on_a_writing_steps_path_is_the_runs_folder_whatever_its_name()
    {
        Assert.Equal("file b.md text", ScriptLines.Played("file {temp}\\b.md text", @"C:\the run"));
        Assert.Equal("file \"my b.md\" text", ScriptLines.Played("file \"{temp}\\my b.md\" text", @"C:\the run"));
        Assert.Equal("iffound silence s.wav 100", ScriptLines.Played("iffound silence {temp}/s.wav 100", @"C:\the run"));
        Assert.Equal("mkdir made here", ScriptLines.Played("mkdir {temp}\\made here", @"C:\the run"));
        // Elsewhere {temp} is filled as it was: in a path's middle, in a text, in a step that writes nothing.
        Assert.Equal(@"file a\C:\the run\b.md C:\the run", ScriptLines.Played("file a\\{temp}\\b.md {temp}", @"C:\the run"));
        Assert.Equal(@"start down C:\the run\b.md", ScriptLines.Played("start down {temp}\\b.md", @"C:\the run"));
        Assert.Equal("mkdir C:\\the run", ScriptLines.Played("mkdir {temp}", @"C:\the run"));

        using var folder = new TempFolder("axautomate-spaced");
        var temp = Path.Combine(folder.Path, "the run");
        Directory.CreateDirectory(temp);
        string[] script = ["file {temp}\\b.md text", "mkdir {temp}\\made here", "silence {temp}\\s.wav 100", "file \"{temp}\\my b.md\" more"];
        Assert.Null(Script(script));
        foreach (var hosted in new[] { true, false })
        {
            var result = ScriptRunner.Play(ScriptLines.FromScript(script, null), @"C:\nowhere\AxKit.exe", temp, _ => { }, hosted: hosted);

            Assert.True(result.Ok, result.Log);
            Assert.Equal("text", System.IO.File.ReadAllText(Path.Combine(temp, "b.md")));
            Assert.Equal("more", System.IO.File.ReadAllText(Path.Combine(temp, "my b.md")));
            Assert.Equal(["b.md", "made here", "my b.md", "s.wav"], Directory.GetFileSystemEntries(temp).Select(Path.GetFileName).Order(StringComparer.Ordinal));
        }

        Assert.Equal(["the run"], Directory.GetFileSystemEntries(folder.Path).Select(Path.GetFileName));
    }

    /// <summary>
    /// With the leading <c>{temp}</c> goes every separator after it: a second one left behind would begin a path at
    /// the drive's root, which the hosted run refuses and the command line's run would write. A rest that is rooted
    /// by a drive's letter leaves the line as it is, so that taking <c>{temp}</c> away never turns a path under the
    /// run's folder into one elsewhere. The pure readings come first here: no run of this test is started while one
    /// of them fails.
    /// </summary>
    [Fact]
    public void Every_separator_after_a_leading_temp_goes_with_it_and_a_rooted_rest_leaves_the_line_as_it_is()
    {
        Assert.Equal("file b.md text", ScriptLines.Played("file {temp}\\\\b.md text", @"C:\the run"));
        Assert.Equal("mkdir made here", ScriptLines.Played("mkdir {temp}\\/made here", @"C:\the run"));
        Assert.Equal("iffound silence s.wav 100", ScriptLines.Played("iffound silence {temp}//\\s.wav 100", @"C:\the run"));
        Assert.Equal("file \"my b.md\" text", ScriptLines.Played("file \"{temp}\\\\my b.md\" text", @"C:\the run"));
        // A backslash that begins an escape is the escape's, never a separator to drop: the file is named by the
        // character, as the row's sentence says it (AU-3.3.4), not by the escape's letters and digits.
        Assert.Equal("file Ab.md text", ScriptLines.Played("file {temp}\\\\u0041b.md text", @"C:\the run"));
        Assert.Equal("mkdir A", ScriptLines.Played("mkdir {temp}\\/\\\\u0041", @"C:\the run"));
        // An escape right after {temp}, with no separator between: there is no leading {temp}\ to take away. The line
        // is filled as the engine fills it, the folder's name joined to the character, as the row says it, and the
        // check refuses it.
        Assert.Equal(@"file C:\the runAb.md text", ScriptLines.Played("file {temp}\\u0041b.md text", @"C:\the run"));
        Assert.Contains("step 1 writes outside the run's folder: ", Script("file {temp}\\u0041b.md text"), StringComparison.Ordinal);
        // An escape that makes a separator there leaves a rooted rest: the line as the engine always filled it.
        Assert.Equal(@"file C:\the run\\b.md text", ScriptLines.Played("file {temp}\\\\u005cb.md text", @"C:\the run"));
        // A drive's letter after it: the line as the engine always filled it, which no run can write.
        Assert.Equal(@"file C:\the run\D:\b.md text", ScriptLines.Played("file {temp}\\D:\\b.md text", @"C:\the run"));
        Assert.Equal(@"mkdir C:\the run\\D:made", ScriptLines.Played("mkdir {temp}\\\\D:made", @"C:\the run"));
        Assert.Contains("step 1 writes outside the run's folder: ", Script("file {temp}\\D:\\b.md text"), StringComparison.Ordinal);
        Assert.Contains("step 1 writes outside the run's folder: ", Script("mkdir {temp}\\\\D:made"), StringComparison.Ordinal);

        using var folder = new TempFolder("axautomate-doubled");
        var temp = Path.Combine(folder.Path, "the run");
        Directory.CreateDirectory(temp);
        string[] script = ["file {temp}\\\\b.md text", "mkdir {temp}\\/made here", "silence {temp}//\\s.wav 100", "file \"{temp}\\\\my b.md\" more"];
        Assert.Null(Script(script));
        foreach (var hosted in new[] { true, false })
        {
            var result = ScriptRunner.Play(ScriptLines.FromScript(script, null), @"C:\nowhere\AxKit.exe", temp, _ => { }, hosted: hosted);

            Assert.True(result.Ok, result.Log);
            Assert.Equal("text", System.IO.File.ReadAllText(Path.Combine(temp, "b.md")));
            Assert.Equal("more", System.IO.File.ReadAllText(Path.Combine(temp, "my b.md")));
            Assert.Equal(["b.md", "made here", "my b.md", "s.wav"], Directory.GetFileSystemEntries(temp).Select(Path.GetFileName).Order(StringComparer.Ordinal));
        }

        Assert.Equal(["the run"], Directory.GetFileSystemEntries(folder.Path).Select(Path.GetFileName));

        // Hosted, the line with a drive's letter after {temp} writes nothing.
        var rooted = ScriptRunner.Play(ScriptLines.FromScript(["file {temp}\\D:\\b.md text"], null), @"C:\nowhere\AxKit.exe", temp, _ => { }, hosted: true);
        Assert.False(rooted.Ok);
        Assert.StartsWith("this step writes outside the run's folder: ", rooted.Failed!.Detail, StringComparison.Ordinal);
    }
}
