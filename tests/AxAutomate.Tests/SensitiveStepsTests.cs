using System.Text.RegularExpressions;
using AxAutomate.Core;
using AxKit.Core;

namespace AxAutomate.Tests;

/// <summary>
/// No step of a workflow run from axAutomate's window reaches a sensitive app's window (docs/axAutomate/SPEC.md
/// AU-6b.10; <see cref="SensitiveSteps"/>): the reading of the lines before a run, the refusal's words, the window's
/// refusal before a run (<see cref="ScriptLines.CannotRun"/> with <c>confined</c>), the engine's own before its first
/// step, the run-time decision of a window's app, and the one place of <c>Run</c> that makes a window the run's, which
/// asks that decision.
/// </summary>
[Trait("Holds", "tools-door")]
public sealed class SensitiveStepsTests
{
    /// <summary>The sensitive apps a script's lines open, by name, as the reading finds them with the bundle's apps.</summary>
    private static string Opened(params string[] lines) =>
        string.Join(",", SensitiveSteps.Opened(lines, Dispatch.Apps, Dispatch.Former).Select(found => found.App.Name));

    /// <summary>A made-up sensitive app, with a made-up verb and name it had before, and a made-up name a standard app (axDown) had before, so that the list given and the former table given are what the rule reads.</summary>
    private static readonly App Safe = new("axSafe", "safe", "AxSafe", AppGroup.Tools, Opens.Files) { Types = [".safe"], Holds = "This window holds a safe." };

    private static readonly IReadOnlyList<App> WithSafe = [.. Dispatch.Apps, Safe];

    private static readonly IReadOnlyList<FormerApp> FormersWithSafe = [.. Dispatch.Former, new FormerApp("vault", "axVault", "safe"), new FormerApp("mark", "axMark", "down")];

    [Theory]
    // A start or a launch by a sensitive app's verb, in any case, or of a file of its kind; after any iffound.
    [InlineData("start pass", "axPass")]
    [InlineData("start clip --hidden", "axClip")]
    [InlineData("start ChatLocal", "axChatLocal")]
    [InlineData("launch pass {temp}\\made.kdbx", "axPass")]
    [InlineData("start {temp}\\made.kdbx", "axPass")]
    [InlineData("start \"{temp}\\my base.kdbx\"", "axPass")]
    [InlineData("iffound iffound start pass", "axPass")]
    [InlineData("start\\u0020pass", "axPass")]
    // A standard app, a folder, an option and no arguments open none.
    [InlineData("start down {temp}\\a.md", "")]
    [InlineData("start {temp}\\folder", "")]
    [InlineData("start --project {temp}\\a", "")]
    [InlineData("start", "")]
    [InlineData("launch media {temp}\\a.wav", "")]
    // A run step's command line: this program with a sensitive app's verb or file, or a sensitive app's console command,
    // quoted, escaped with carets, inside a shell's command or PowerShell's call, or with quotes inside a word.
    [InlineData("run AxKit.exe pass", "axPass")]
    [InlineData("run \"C:\\Program Files\\axKit\\AxKit.exe\" clip --hidden", "axClip")]
    [InlineData("run axkit {temp}\\made.kdbx", "axPass")]
    [InlineData("run axpass", "axPass")]
    [InlineData("run cmd /c \"axClip.exe\"", "axClip")]
    [InlineData("run start \"\" /b axkit chatlocal", "axChatLocal")]
    [InlineData("run powershell -NoProfile -Command \"& 'AxKit.exe' chatlocal\"", "axChatLocal")]
    [InlineData("run a^xkit p^ass", "axPass")]
    [InlineData("run echo one & axpass", "axPass")]
    [InlineData("run AxKit.exe p\"a\"ss", "axPass")]
    [InlineData("run AxK\"i\"t.exe pass", "axPass")]
    [InlineData("run axp\"\"ass", "axPass")]
    // What names no sensitive app's program: a log file of axClip's, a standard app, a word alone.
    [InlineData("run findstr ERROR home\\AxKit\\logs\\axClip.log", "")]
    [InlineData("run AxKit.exe down {temp}\\a.md", "")]
    [InlineData("run git init", "")]
    [InlineData("run echo pass", "")]
    // axkit_open refuses a sensitive app itself (docs/axKit/mcp.md MC-4.6).
    [InlineData("mcp call axkit_open {\"app\":\"pass\"}", "")]
    public void A_line_opens_a_sensitive_app_by_its_verb_its_file_or_its_program(string line, string apps)
    {
        Assert.Equal(apps, Opened(line));
    }

    /// <summary>The words of a start are split where Windows splits them, at a space or a tab: a no-break space is part of a file's name.</summary>
    [Theory]
    [InlineData("start")]
    [InlineData("launch")]
    public void A_file_of_a_sensitive_kind_whose_name_holds_a_no_break_space_is_found(string verb)
    {
        Assert.Equal("axPass", Opened("file {temp}\\my\\u00A0base.kdbx made", $"{verb} {{temp}}\\my\\u00A0base.kdbx"));
    }

    [Fact]
    public void Every_line_that_opens_one_is_found_with_its_index()
    {
        var opened = SensitiveSteps.Opened(["mkdir flows", "start down", "start pass", "keys f1", "run axclip"], Dispatch.Apps, Dispatch.Former);
        Assert.Equal([(2, "axPass"), (4, "axClip")], opened.Select(found => (found.Line, found.App.Name)));
    }

    /// <summary>A program the workflow wrote with a file step is read when the command line, or a text read for it, names it.</summary>
    [Fact]
    public void A_file_the_workflow_wrote_is_read_when_a_run_step_names_it()
    {
        Assert.Equal("axPass", Opened("file go.cmd AxKit.exe pass", "run go.cmd"));
        Assert.Equal("axClip", Opened("file \"sub dir\\deep.cmd\" @echo off\\naxclip", "run {temp}\\sub dir\\deep.cmd"));
        Assert.Equal("axChatLocal", Opened("file a.cmd call b.cmd", "file b.cmd axkit chatlocal", "run a.cmd"));
        Assert.Equal(string.Empty, Opened("file safe.cmd echo hello", "run safe.cmd"));
        // A file nobody runs opens nothing.
        Assert.Equal(string.Empty, Opened("file notes.md axpass", "start down {temp}\\notes.md"));
    }

    /// <summary>Files that name each other are each read once: thirty files that each name all the others take thirty-one readings, the command line's and one each.</summary>
    [Fact]
    public void The_written_files_are_each_read_once()
    {
        var names = Enumerable.Range(1, 30).Select(i => $"f{i}.cmd").ToList();
        var files = names.ToDictionary(name => name, name => "call " + string.Join(" & call ", names), StringComparer.OrdinalIgnoreCase);
        var reading = SensitiveSteps.ReadCommandLine("f1.cmd", Dispatch.Apps, Dispatch.Former, files);
        Assert.Empty(reading.Apps);
        Assert.True(reading.Texts <= 31, $"{reading.Texts} readings");
        Assert.Equal(31, reading.Texts);
    }

    /// <summary>
    /// The sensitive apps are the list's, never a list of the rule's own, and the names they had before the former
    /// table's: a made-up app marked sensitive is found by its verb, its file type, its console command, and its former
    /// verb and name; an app the list does not mark is not.
    /// </summary>
    [Fact]
    public void The_sensitive_apps_come_from_the_list_given()
    {
        string Of(params string[] lines) => string.Join(",", SensitiveSteps.Opened(lines, WithSafe, FormersWithSafe).Select(found => found.App.Name));

        Assert.Equal("axSafe", Of("start safe"));
        Assert.Equal("axSafe", Of("start {temp}\\box.safe"));
        Assert.Equal("axSafe", Of("run axsafe.exe"));
        Assert.Equal("axSafe", Of("run AxKit.exe SAFE"));
        Assert.Equal("axSafe", Of("start vault"));
        Assert.Equal("axSafe", Of("run axVault"));
        Assert.Equal(string.Empty, string.Join(",", SensitiveSteps.Opened(["start vault", "run axVault"], WithSafe, Dispatch.Former).Select(found => found.App.Name)));

        // Not marked sensitive in the list given, by neither of its two signs: axPass is a standard app there.
        IReadOnlyList<App> unmarked = [.. Dispatch.Apps.Select(app => app.Verb == Dispatch.AxPass ? app with { Holds = null, Data = new AppData(DataClass.Personal, "entries") } : app)];
        Assert.Empty(SensitiveSteps.Opened(["start pass", "run axpass"], unmarked, Dispatch.Former));
        // One sign alone keeps it sensitive: the words without the class, and the class without the words.
        IReadOnlyList<App> wordsAlone = [.. Dispatch.Apps.Select(app => app.Verb == Dispatch.AxPass ? app with { Data = null } : app)];
        Assert.NotEmpty(SensitiveSteps.Opened(["start pass"], wordsAlone, Dispatch.Former));
        IReadOnlyList<App> classAlone = [.. Dispatch.Apps.Select(app => app.Verb == Dispatch.AxPass ? app with { Holds = null } : app)];
        Assert.NotEmpty(SensitiveSteps.Opened(["start pass"], classAlone, Dispatch.Former));
        Assert.Equal(["axClip", "axPass", "axChatLocal"], Dispatch.Apps.Where(app => app.Sensitive).Select(app => app.Name));
    }

    /// <summary>At run time, a window's app as its channel names it: a sensitive app stops the run, a standard one does not, and a name of no app of the list, the empty one among them, stops it too.</summary>
    [Theory]
    [InlineData("axPass", "This workflow stops here: this step uses axPass, a sensitive app. Workflows cannot use sensitive apps yet.")]
    [InlineData("axpass", "This workflow stops here: this step uses axPass, a sensitive app. Workflows cannot use sensitive apps yet.")]
    [InlineData("axDown", null)]
    [InlineData("axMark", null)]
    [InlineData("", "This workflow stops here: this step reaches a window that does not say which app it is.")]
    [InlineData("axNowhere", "This workflow stops here: this step reaches a window that does not say which app it is.")]
    [InlineData("axSafe", "This workflow stops here: this step uses axSafe, a sensitive app. Workflows cannot use sensitive apps yet.")]
    [InlineData("axVault", "This workflow stops here: this step uses axSafe, a sensitive app. Workflows cannot use sensitive apps yet.")]
    public void A_windows_app_decides_whether_it_may_be_the_runs(string app, string? refusal)
    {
        Assert.Equal(refusal, SensitiveSteps.OfWindow(app, WithSafe, FormersWithSafe));
    }

    [Fact]
    public void A_start_of_a_sensitive_app_stops_the_run_before_its_process()
    {
        Assert.Equal("This workflow stops here: this step uses axClip, a sensitive app. Workflows cannot use sensitive apps yet.", SensitiveSteps.OfStart("clip --hidden", Dispatch.Apps, Dispatch.Former));
        Assert.Equal("This workflow stops here: this step uses axPass, a sensitive app. Workflows cannot use sensitive apps yet.", SensitiveSteps.OfStart("\"D:\\my base.kdbx\"", Dispatch.Apps, Dispatch.Former));
        Assert.Null(SensitiveSteps.OfStart("down D:\\a.md", Dispatch.Apps, Dispatch.Former));
        Assert.Null(SensitiveSteps.OfStart(string.Empty, Dispatch.Apps, Dispatch.Former));
    }

    [Fact]
    public void The_refusal_names_each_app_once_in_a_sentence_of_its_own()
    {
        Assert.Equal("it opens axPass, a sensitive app. Workflows cannot use sensitive apps yet.", SensitiveSteps.Why(["axPass"]));
        Assert.Equal(
            "it opens axPass, a sensitive app. It also opens axClip, a sensitive app. Workflows cannot use sensitive apps yet.",
            SensitiveSteps.Why(["axPass", "axClip", "axPass"]));
        Assert.Equal(
            "This workflow cannot run: it opens axPass, a sensitive app. Workflows cannot use sensitive apps yet.",
            SensitiveSteps.Refusal(["axPass"]));
        Assert.Equal(
            "This workflow stops here: this step uses axPass, a sensitive app. Workflows cannot use sensitive apps yet.",
            SensitiveSteps.Stops("axPass"));
        Assert.StartsWith(SensitiveSteps.StopsHere, SensitiveSteps.UnnamedWindow, StringComparison.Ordinal);
    }

    [Fact]
    public void From_the_window_a_workflow_that_opens_a_sensitive_app_cannot_run()
    {
        static string? Script(params string[] lines) => ScriptLines.CannotRun(ScriptReader.Parse(lines, "w", @"C:\w.txt"), nvda: false, confined: true);

        Assert.Equal("it opens axPass, a sensitive app. Workflows cannot use sensitive apps yet.", Script("file a.md x", "start down {temp}\\a.md", "close", "start pass"));
        Assert.Equal("it opens axClip, a sensitive app. Workflows cannot use sensitive apps yet.", Script("start down", "try said x", "iffound start clip"));
        Assert.Null(Script("start down", "keys f1", "close"));
        // Before a file step that leaves the run's folder.
        Assert.StartsWith("it opens axPass", Script("file ..\\x.md y", "start pass"));
        Assert.StartsWith(
            "it opens axChatLocal",
            ScriptLines.Prepare(WorkflowFile.Parse("""{"format": "axkit-workflow 1", "steps": [{"do": "start", "arguments": "chatlocal"}]}""", "w", @"C:\w.workflow.json"), nvda: false, confined: true).Refusal);

        // The command line plays the sensitive apps' own scripts as they are.
        Assert.Null(ScriptLines.CannotRun(ScriptReader.Parse(["start pass", "close"], "w", @"C:\w.txt"), nvda: false));
    }

    /// <summary>The engine's own hold: hosted, nothing of the lines runs, not the steps before the one that opens the app, and the run fails at that line.</summary>
    [Fact]
    public void A_hosted_run_plays_nothing_of_a_workflow_that_opens_a_sensitive_app()
    {
        var temp = Path.Combine(Path.GetTempPath(), "axAutomate-tests-" + TempFolder.Run + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        try
        {
            var lines = ScriptLines.FromScript(["mkdir made", "file made.txt x", "start pass", "close"], null);
            var ended = new List<LineResult>();
            var result = ScriptRunner.Play(lines, @"C:\nowhere\AxKit.exe", temp, _ => { }, ended.Add, hosted: true);

            Assert.False(result.Ok);
            Assert.Equal(3, result.Failed!.Line.Number);
            Assert.Equal("This workflow cannot run: it opens axPass, a sensitive app. Workflows cannot use sensitive apps yet.", result.Failed.Detail);
            Assert.Equal([3], ended.Select(line => line.Line.Number));
            Assert.False(Directory.Exists(Path.Combine(temp, "made")));
            Assert.False(File.Exists(Path.Combine(temp, "made.txt")));
        }
        finally
        {
            Directory.Delete(temp, recursive: true);
        }
    }

    /// <summary>
    /// At run time the one place that makes a window the run's asks the rule, so that a new step cannot go around it:
    /// every assignment of the current window but its clearing (<c>=</c> or <c>??=</c>), and every window added to the
    /// run, is in <c>Run.Bind</c>; Bind asks <c>Refused</c> first; <c>Window.Start</c> and <c>Window.Attach</c>, the two
    /// that make a window, are called once each, in Run.cs alone, their result going straight into Bind; adopt asks
    /// whose program a process is before it attaches; start and launch ask the rule of their arguments before a process
    /// starts.
    /// </summary>
    [Fact]
    public void The_one_place_that_makes_a_window_the_runs_asks_the_rule()
    {
        var folder = Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxAutomate.Core");
        var source = File.ReadAllText(Path.Combine(folder, "Run.cs")).Replace("\r\n", "\n");
        var start = source.IndexOf("private (bool Ok, string? Detail) Bind(Window window, bool added)", StringComparison.Ordinal);
        Assert.True(start > 0, "Run.Bind is gone.");
        var end = source.IndexOf("\n    }\n", start, StringComparison.Ordinal);
        var bind = source[start..end];
        var outside = source[..start] + source[end..];

        Assert.True(bind.IndexOf("Refused(window)", StringComparison.Ordinal) is var asked && asked > 0 && asked < bind.IndexOf("_current = window", StringComparison.Ordinal));
        Assert.Contains("_windows.Add(window)", bind, StringComparison.Ordinal);
        Assert.DoesNotMatch(@"_current\s*(\?\?)?=(?!=)(?!\s*null\b)", outside);
        Assert.DoesNotContain("_windows.Add(", outside, StringComparison.Ordinal);
        Assert.DoesNotContain("_windows.Insert(", source, StringComparison.Ordinal);
        Assert.Contains("return Bind(number >= 1", source, StringComparison.Ordinal);
        Assert.Equal(2, source.Split("if (RefusedStart(rest) is { }").Length - 1);

        // The two calls that make a window: once each, in Run.cs alone, each result going straight into Bind (Attach's by
        // the pattern variable of its own condition, which Bind is given next, its process first asked whose program it is).
        Assert.Single(Regex.Matches(source, @"Window\.Start\("));
        Assert.Single(Regex.Matches(source, @"Window\.Attach\("));
        Assert.Contains("return Bind(Window.Start(", source, StringComparison.Ordinal);
        var attach = Regex.Match(source, @"\|\| !IsRunProgram\(process\) \|\| Window\.Attach\(process, _secret\) is not \{ \} (\w+)\)\n\s*\{\n\s*continue;\n\s*\}\n\n\s*return Bind\((\w+), added: true\);");
        Assert.True(attach.Success, "Adopt asks IsRunProgram, then Window.Attach, and gives its window straight to Bind.");
        Assert.Equal(attach.Groups[1].Value, attach.Groups[2].Value);
        foreach (var other in Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories).Where(path => Path.GetFileName(path) is not ("Run.cs" or "Window.cs")))
        {
            var text = File.ReadAllText(other);
            Assert.False(text.Contains("Window.Start(", StringComparison.Ordinal) || text.Contains("Window.Attach(", StringComparison.Ordinal), $"{Path.GetFileName(other)} makes a window outside Run.cs.");
        }
    }

    /// <summary>
    /// axAutomate's window runs every workflow hosted and confined: each call of its window's files that reads whether a
    /// workflow can run says <c>confined: true</c>, and its call of the engine says <c>hosted: true</c>.
    /// </summary>
    [Fact]
    public void The_window_runs_every_workflow_hosted_and_confined()
    {
        var root = SourceTexts.RepositoryRoot();
        var calls = 0;
        foreach (var name in new[] { "AutomateForm.cs", "AutomateForm.Run.cs" })
        {
            var source = File.ReadAllText(Path.Combine(root, "src", "AxAutomate", name)).Replace("\r\n", "\n");
            foreach (var line in source.Split('\n').Where(line => line.Contains("ScriptLines.CannotRun(", StringComparison.Ordinal) || line.Contains("ScriptLines.Prepare(", StringComparison.Ordinal)))
            {
                calls++;
                Assert.Contains("confined: true", line, StringComparison.Ordinal);
            }

            foreach (Match play in Regex.Matches(source, @"ScriptRunner\.Play\("))
            {
                calls++;
                Assert.Contains("hosted: true", Arguments(source, play.Index + play.Length - 1), StringComparison.Ordinal);
            }
        }

        Assert.True(calls >= 5, $"{calls} calls found");
    }

    /// <summary>The text between the parenthesis at <paramref name="open"/> and the one that closes it.</summary>
    private static string Arguments(string source, int open)
    {
        var depth = 0;
        for (var i = open; i < source.Length; i++)
        {
            depth += source[i] == '(' ? 1 : source[i] == ')' ? -1 : 0;
            if (depth == 0)
            {
                return source[open..i];
            }
        }

        return source[open..];
    }

    /// <summary>The window's app is read from the channel's first answer, which every window gives with its name (AxKit.Forms/AutomationChannel).</summary>
    [Fact]
    public void A_window_says_its_app_in_its_first_answer()
    {
        Assert.Equal("axPass", Window.AppOf("{\"ok\":true,\"app\":\"axPass\"}"));
        Assert.Equal(string.Empty, Window.AppOf("{\"ok\":true}"));
        Assert.Equal(string.Empty, Window.AppOf("not json"));
        var channel = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "AutomationChannel.cs"));
        Assert.Contains("new { ok = true, app = _form.AppName }", channel, StringComparison.Ordinal);
    }
}
