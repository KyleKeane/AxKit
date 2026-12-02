using AxAutomate.Core;

namespace AxAutomate.Tests;

/// <summary>
/// No window script that is not live starts the real Claude Code (the second look at 07535342, Part 3; the item
/// "AxAutomate: a window script that starts the real Claude Code is marked live or uses the stand-in"): every start of
/// axClaude in a script whose <c># Needs:</c> line names none of <see cref="ScriptReader.LiveNeeds"/> gives the window
/// <c>--claude</c>, the stand-in (tools/AxAutomate/StandIn.cs) or a path where nothing is. Until 2026-12-01
/// tests/scripts/axGIT/02-other-windows.txt, a script any folder's run plays, started the real program on the user's
/// account. axHelp's window is not read here: it starts Claude Code only when its conversation is opened, which its
/// live scripts do.
/// </summary>
public sealed class StandInStartTests
{
    [Fact]
    public void No_script_that_is_not_live_starts_the_real_Claude_Code()
    {
        var root = SourceTexts.RepositoryRoot();
        var starts = 0;
        var real = new List<string>();
        foreach (var file in ScriptStarts.Files(root))
        {
            if (ScriptReader.IsLive(ScriptReader.NeedsOfFile(file)))
            {
                continue;
            }

            foreach (var start in ScriptStarts.Of(Path.GetRelativePath(root, file), File.ReadAllLines(file)).Where(StartsClaude))
            {
                starts++;
                if (!HasStandIn(start))
                {
                    real.Add(start.ToString());
                }
            }
        }

        Assert.True(starts > 0, "No script that is not live starts axClaude: the check reads nothing.");
        Assert.True(real.Count == 0, "These starts of axClaude in scripts that are not live would start the real Claude Code; give the window --claude {temp}\\claude.cmd, the stand-in, or mark the script live in its # Needs: line: " + string.Join(", ", real));
    }

    [Theory]
    // The line of axGIT's script 02 before the second look at 07535342: the real Claude Code.
    [InlineData("start claude {temp}\\repo --source screen -- --model haiku --effort low", false)]
    [InlineData("start claude {temp}\\repo --claude {temp}\\claude.cmd --source screen -- --model haiku", true)]
    [InlineData("iffound  launch claude {temp}\\a --source stream", false)]
    // A --claude after the bare -- is Claude Code's argument, not the window's.
    [InlineData("start claude {temp}\\a --source screen -- --claude x.cmd", false)]
    // The second look at 1efae85d, L4: the line as Run.Step reads it. Escapes filled in as ScriptLines.Filled fills them.
    [InlineData("start claude {temp}\\a --source stream --claude\\u0020{temp}\\claude.cmd", true)]
    [InlineData("start\\u0020claude {temp}\\a --source stream", false)]
    // Every iffound in front taken away.
    [InlineData("iffound iffound start claude {temp}\\a --source stream", false)]
    [InlineData("iffound iffound start claude {temp}\\a --claude {temp}\\claude.cmd --source stream", true)]
    // No verb: a folder, an option such as --project, or the bare -- is axClaude, as Dispatch decides.
    [InlineData("start {temp}\\a --source stream", false)]
    [InlineData("start {temp}\\a --claude {temp}\\claude.cmd --source stream", true)]
    [InlineData("start --project {temp}\\a --source stream", false)]
    [InlineData("launch -- --model haiku", false)]
    [InlineData("start CLAUDE {temp}\\a --source stream", false)]
    // Quotes taken away, and a --claude with nothing in it is no stand-in.
    [InlineData("start claude \"{temp}\\a b\" --claude \"{temp}\\claude.cmd\" --source stream", true)]
    [InlineData("start claude {temp}\\a --claude \"\" --source stream", false)]
    [InlineData("start claude {temp}\\a --claude \"  \" --source stream", false)]
    [InlineData("start claude {temp}\\a --source stream --claude", false)]
    public void A_start_has_the_stand_in_only_by_the_windows_own_option(string line, bool standIn)
    {
        var start = ScriptStarts.Read(line)!;
        Assert.True(StartsClaude(start));
        Assert.Equal(standIn, HasStandIn(start));
    }

    /// <summary>A path the script made with a <c>file</c> step is a file's editor, not axClaude; any other path is taken for a folder, so that the check fails closed.</summary>
    [Fact]
    public void A_start_of_a_file_the_script_made_is_no_start_of_axClaude()
    {
        string[] lines = ["file notes.md # Notes", "start {temp}\\notes.md", "start {temp}\\folder"];
        var starts = ScriptStarts.Of("x.txt", lines).ToList();
        Assert.Equal(["editor", "claude"], starts.Select(start => start.App));
    }

    /// <summary>The second look at 1efae85d, L4: a <c>run</c> step of a script that is not live never starts Claude Code or axKit itself.</summary>
    [Fact]
    public void No_script_that_is_not_live_runs_Claude_Code_or_axKit_itself()
    {
        var root = SourceTexts.RepositoryRoot();
        var runs = new List<string>();
        foreach (var file in ScriptStarts.Files(root))
        {
            if (ScriptReader.IsLive(ScriptReader.NeedsOfFile(file)))
            {
                continue;
            }

            runs.AddRange(ScriptStarts.RefusedRuns(File.ReadAllLines(file)).Select(line => $"{Path.GetRelativePath(root, file)}:{line}"));
        }

        Assert.True(runs.Count == 0, "These run steps of scripts that are not live start Claude Code or axKit itself; use a window start with the stand-in, or mark the script live: " + string.Join(", ", runs));
    }

    [Theory]
    [InlineData("run claude --version", true)]
    [InlineData("iffound run \"C:\\Program Files\\x\\claude.exe\" -p hi", true)]
    [InlineData("run cmd /c {temp}\\claude.cmd&exit", true)]
    [InlineData("run AxKit.exe claude {temp}\\a", true)]
    [InlineData("run\\u0020claude", true)]
    [InlineData("run findstr theme home\\.claude\\settings.json", false)]
    [InlineData("run findstr /r \"maximized.:.true\" home\\AxKit\\axClaude.json", false)]
    [InlineData("run mkdir \"home\\Documents\\axKit\\Claude\"", false)]
    [InlineData("run findstr /c:\"for Claude Code's version, which has not answered\" home\\AxKit\\logs\\axClaude.log", false)]
    [InlineData("run cmd /c if exist \"home\\AxKit\\reports\\The list.json\" (exit 0) else (exit 1)", false)]
    [InlineData("run for /r home\\.claude\\projects %f in (*.jsonl) do @(echo not json>>\"%f\")", false)]
    [InlineData("start claude {temp}\\a", false)]
    // The second look at 3f36a19a, H3: the lines that passed the check before. A shell's quoted command, a caret, a
    // path without an extension, npm's package.
    [InlineData("run cmd /c \"claude --version\"", true)]
    [InlineData("run powershell -NoProfile -Command \"claude -p hi\"", true)]
    [InlineData("run c^laude --version", true)]
    [InlineData("run D:\\tools\\bin\\claude --version", true)]
    [InlineData("run npx @anthropic-ai/claude-code --version", true)]
    [InlineData("run npx @anthropic-ai/claude-code@latest --version", true)]
    [InlineData("run echo hi & \"claude\" -p hi", true)]
    [InlineData("run start \"\" /b claude", true)]
    public void A_run_step_names_Claude_Code_or_axKit_by_a_programs_name(string line, bool refused)
    {
        Assert.Equal(refused, ScriptStarts.RunsRefusedProgram(line));
    }

    /// <summary>The second look at 3f36a19a, H3: a program the script wrote with a <c>file</c> step is read, its text's every word a program.</summary>
    [Fact]
    public void A_run_of_a_file_the_script_wrote_is_read()
    {
        string[] lines =
        [
            "file go.cmd claude --version",
            "file safe.cmd echo hello",
            "file \"sub dir\\deep.cmd\" call {temp}\\go.cmd",
            "run go.cmd",
            "run safe.cmd",
            "run {temp}\\sub dir\\deep.cmd",
            "run \"sub dir\\deep.cmd\"",
            "run other.cmd",
        ];
        Assert.Equal([4, 7], ScriptStarts.RefusedRuns(lines));
    }

    /// <summary>The second look at 3f36a19a, H3: a bare start or launch is AxKit.exe with no arguments, axClaude over the real program.</summary>
    [Theory]
    [InlineData("start")]
    [InlineData("start ")]
    [InlineData("launch")]
    [InlineData("iffound launch")]
    public void A_bare_start_is_a_start_of_axClaude_without_the_stand_in(string line)
    {
        var start = ScriptStarts.Read(line)!;
        Assert.True(StartsClaude(start));
        Assert.False(HasStandIn(start));
    }

    /// <summary>
    /// H3 of the second look at 3f36a19a, the guard at run time: a run that is not live gives every process it starts
    /// its folder as AXKIT_NO_REAL_CLAUDE, which Claude Code's launcher holds to (ClaudeCodeGuardTests); a live run
    /// gives none, and a guard the runner inherited is never lifted or moved.
    /// </summary>
    [Fact]
    public void A_run_that_is_not_live_guards_every_process_it_starts()
    {
        var name = AxKit.Core.AutomationEnvironment.NoRealClaudeVariable;
        var variables = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase) { ["PATH"] = @"C:\x" };
        Window.GuardClaude(variables, @"C:\runs\1");
        Assert.Equal(@"C:\runs\1", variables[name]);

        var live = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        Window.GuardClaude(live, null);
        Assert.False(live.ContainsKey(name));

        var inherited = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase) { [name] = @"C:\outer" };
        Window.GuardClaude(inherited, null);
        Window.GuardClaude(inherited, @"C:\outer\inner");
        Assert.Equal(@"C:\outer", inherited[name]);
    }

    /// <summary>The runner and axAutomate's window decide by the script's needs alone: only a live one's run starts the real program.</summary>
    [Fact]
    public void Only_a_live_scripts_run_may_start_the_real_Claude_Code()
    {
        var root = SourceTexts.RepositoryRoot();
        var runner = File.ReadAllText(Path.Combine(root, "tools", "AxAutomate", "Program.cs"));
        Assert.Contains("ScriptReader.IsLive(workflow.Needs)", runner, StringComparison.Ordinal);
        var window = File.ReadAllText(Path.Combine(root, "src", "AxAutomate", "AutomateForm.Run.cs"));
        Assert.Contains("Live: ScriptReader.IsLive(job.Workflow.Needs)", window, StringComparison.Ordinal);
        Assert.False(new PlayOptions().Live);
    }

    private static bool StartsClaude(ScriptStarts.Start start) => start.App == "claude";

    private static bool HasStandIn(ScriptStarts.Start start) => ScriptStarts.Option(start, "--claude") is { } program && !string.IsNullOrWhiteSpace(program);
}
