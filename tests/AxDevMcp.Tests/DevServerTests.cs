using System.Text.Json.Nodes;
using AxDevMcp;
using AxKit.Core.Mcp;

namespace AxDevMcp.Tests;

/// <summary>
/// The development server (docs/axKit/dev-mcp.md DM-5, DM-9.1): a contributor given its tools alone does a stand-in
/// unit from next_assignment to hand_back, over the built program's standard input as a client would; each tool gives
/// its script exactly the words the table says (DM-4.1); the values powershell.exe -File would misread are refused
/// before anything runs (DM-4.2). The scripts are stand-ins (<see cref="StandIn"/>) that write back what they were given.
/// </summary>
[Trait("Holds", "shared-tool")]
public sealed class DevServerTests
{
    private const string Agent = "agent-standin";
    private const string Item = "the stand-in unit's item";

    /// <summary>A stand-in unit: its brief, its unit file with its item, its report's path, and tools/assign.ps1 answering with them.</summary>
    private static (string Brief, string UnitFile, string Report) TakeableUnit(StandIn standIn)
    {
        var brief = standIn.File("units/brief-standin.md", "# Brief: standin\n\nBuild the stand-in.\n");
        var unitFile = standIn.File("units/standin.json", new JsonObject { ["unit"] = "standin", ["item"] = Item }.ToJsonString());
        var report = Path.Combine(standIn.Path, "reports", "standin.md");
        var line = new JsonObject { ["unit"] = "standin", ["brief"] = brief, ["unitFile"] = unitFile, ["report"] = report, ["takenAt"] = "2026-12-26T12:00:00Z" }.ToJsonString();
        standIn.Answer("tools/assign.ps1", 0, line);
        return (brief, unitFile, report);
    }

    [Fact]
    public void A_contributor_does_a_stand_in_unit_from_next_assignment_to_hand_back_over_standard_input()
    {
        using var standIn = new StandIn(SourceTexts.RepositoryRoot(), "worktree");
        var (brief, unitFile, report) = TakeableUnit(standIn);
        var windowScript = standIn.File("tests/scripts/axCalc/01-basics.txt", "# goal: a stand-in\n");
        const string ReportText = "# Report\n\n## Changed files\n\nnone\n";
        var lines = new List<string>
        {
            """{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","clientInfo":{"name":"stand-in client"}}}""",
            """{"jsonrpc":"2.0","method":"notifications/initialized"}""",
            """{"jsonrpc":"2.0","id":2,"method":"tools/list"}""",
            StandIn.CallLine(3, "next_assignment"),
            StandIn.CallLine(4, "read_brief"),
            StandIn.CallLine(5, "show", new JsonObject { ["spec"] = "AX-7.2" }),
            StandIn.CallLine(6, "read_item"),
            StandIn.CallLine(7, "touches", new JsonObject { ["changed"] = true }),
            StandIn.CallLine(8, "changes", new JsonObject { ["diff"] = "tests/scripts/axCalc/01-basics.txt" }),
            StandIn.CallLine(9, "run_tests", new JsonObject { ["project"] = "AxKit", ["classes"] = new JsonArray("GuardTests", "StackTests") }),
            StandIn.CallLine(10, "lint_scripts", new JsonObject { ["paths"] = new JsonArray("tests/scripts/axCalc/01-basics.txt") }),
            StandIn.CallLine(11, "run_scripts", new JsonObject { ["script"] = "tests/scripts/axCalc/01-basics.txt" }),
            StandIn.CallLine(12, "write_pages"),
            StandIn.CallLine(13, "write_report", new JsonObject { ["text"] = ReportText }),
            StandIn.CallLine(14, "hand_back"),
        };

        var answers = StandIn.OverStandardInput(standIn.Path, standIn.LogFile, DevServer.Dev, Agent, lines);

        Assert.Equal(14, answers.Count);
        var initialized = JsonNode.Parse(answers[0])!["result"]!;
        Assert.Equal("axdev", McpProtocol.Text(initialized["serverInfo"]!["name"]));
        Assert.Equal("2025-06-18", McpProtocol.Text(initialized["protocolVersion"]));
        var listed = JsonNode.Parse(answers[1])!["result"]!["tools"]!.AsArray().Select(tool => McpProtocol.Text(tool!["name"])).ToList();
        Assert.Equal(["next_assignment", "read_brief", "show", "read_item", "touches", "changes", "run_tests", "lint_scripts", "run_scripts", "write_pages", "write_report", "hand_back", "flag_friction"], listed);
        for (var i = 2; i < answers.Count; i++)
        {
            var (text, isError) = StandIn.Read(answers[i]);
            Assert.False(isError, $"The answer to request {i + 1} is an error: {text}");
        }

        Assert.Contains("Build the stand-in.", StandIn.Read(answers[3]).Text, StringComparison.Ordinal);
        Assert.Equal(["-Next", "-Role", "builder", "-Agent", Agent, "-Worktree", standIn.Path], standIn.Words("tools/assign.ps1"));
        Assert.Equal(["-Spec", "AX-7.2"], standIn.Words("tools/show.ps1"));
        Assert.Equal(["find", "-Words", Item], standIn.Words("tools/item.ps1"));
        Assert.Equal(["-Changed"], standIn.Words("tools/touches.ps1"));
        Assert.Equal(["-Unit", unitFile, "-Diff", Path.GetRelativePath(standIn.Path, windowScript)], standIn.Words("tools/changes.ps1"));
        Assert.True(File.Exists(Path.Combine(standIn.Path, "tools", "pages.words.txt")), "write_pages did not reach tools/pages.ps1");
        Assert.Empty(standIn.Words("tools/pages.ps1"));
        Assert.Equal(["-Only", "AxKit", "-Class", "GuardTests,StackTests"], standIn.Words("test.ps1"));
        Assert.Equal(["tests/scripts/axCalc/01-basics.txt"], standIn.Words("tools/lint-scripts.ps1"));
        Assert.Equal([Path.GetRelativePath(standIn.Path, windowScript)], standIn.Words("tools/run-scripts.ps1"));
        Assert.Equal(["-Unit", unitFile, "-Report", report], standIn.Words("tools/hand-back.ps1"));
        Assert.Equal(ReportText, File.ReadAllText(report));
        Assert.Contains(brief, StandIn.Read(answers[3]).Text, StringComparison.Ordinal);

        // The built program counted each of the twelve calls in the log its variable named (DM-11), and no value of theirs.
        var logged = File.ReadAllLines(standIn.LogFile);
        Assert.Equal(12, logged.Length);
        Assert.DoesNotContain("Changed files", string.Join("\n", logged), StringComparison.Ordinal);
        Assert.DoesNotContain("GuardTests", string.Join("\n", logged), StringComparison.Ordinal);
    }

    [Fact]
    public void A_friction_is_flagged_in_one_line_beside_the_report_and_nothing_else_is_written()
    {
        var root = SourceTexts.RepositoryRoot();
        using var standIn = new StandIn(root, "worktree", new Dictionary<string, string> { ["tools/flag-friction.ps1"] = File.ReadAllText(Path.Combine(root, "tools", "flag-friction.ps1")) });
        var server = new DevServer(DevServer.Dev, standIn.Path, Agent, null, standIn.LogFile);
        var flag = new JsonObject { ["kind"] = "repeated", ["words"] = "Three calls of show to find one heading", ["steps"] = "show, show, show" };
        Assert.Equal((DevServer.NoUnit, true), StandIn.Call(server, "flag_friction", flag.DeepClone().AsObject()));

        var (_, _, report) = TakeableUnit(standIn);
        Assert.False(StandIn.Call(server, "next_assignment").IsError);
        var (said, isError) = StandIn.Call(server, "flag_friction", flag.DeepClone().AsObject());
        Assert.False(isError, said);
        var frictions = report[..^".md".Length] + ".frictions.jsonl";
        Assert.Contains("Go on with the work.", said, StringComparison.Ordinal);

        var line = JsonNode.Parse(Assert.Single(File.ReadAllLines(frictions)))!.AsObject();
        Assert.Equal(["time", "unit", "agent", "kind", "words", "steps"], line.Select(pair => pair.Key));
        Assert.Matches(@"^\d{4}-\d\d-\d\dT\d\d:\d\d:\d\dZ$", McpProtocol.Text(line["time"]));
        Assert.Equal("standin", McpProtocol.Text(line["unit"]));
        Assert.Equal(Agent, McpProtocol.Text(line["agent"]));
        Assert.Equal("repeated", McpProtocol.Text(line["kind"]));
        Assert.Equal("Three calls of show to find one heading", McpProtocol.Text(line["words"]));
        Assert.Equal("show, show, show", McpProtocol.Text(line["steps"]));

        // A kind off the list is the script's refusal, a second line never reaches it, and neither writes a line.
        var (offList, offListError) = StandIn.Call(server, "flag_friction", new JsonObject { ["kind"] = "slow", ["words"] = "It was slow" });
        Assert.True(offListError);
        Assert.Contains("the kind is one of awkward, repeated, brittle, missing-tool", offList, StringComparison.Ordinal);
        Assert.EndsWith("Exit code: 2.", offList, StringComparison.Ordinal);
        Assert.True(StandIn.Call(server, "flag_friction", new JsonObject { ["kind"] = "brittle", ["words"] = "one\ntwo" }).IsError);
        Assert.Single(File.ReadAllLines(frictions));

        // The frictions file is the one file written: not the report, and nothing of the list.
        Assert.Equal([frictions], Directory.GetFiles(Path.GetDirectoryName(report)!));
    }

    [Fact]
    public void Every_call_writes_one_usage_line_with_no_arguments_value_and_a_log_that_cannot_be_written_fails_none()
    {
        using var standIn = new StandIn(SourceTexts.RepositoryRoot(), "worktree");
        TakeableUnit(standIn);
        var server = new DevServer(DevServer.Dev, standIn.Path, Agent, null, standIn.LogFile);
        const string Secret = "a value never logged";
        Assert.False(StandIn.Call(server, "show", new JsonObject { ["words"] = new JsonArray(Secret) }).IsError);
        Assert.True(StandIn.Call(server, "shell", new JsonObject { ["command"] = Secret }).IsError);
        Assert.False(StandIn.Call(server, "next_assignment").IsError);
        standIn.Answer("tools/touches.ps1", 4, "touches: refused.");
        Assert.True(StandIn.Call(server, "touches", new JsonObject { ["changed"] = true }).IsError);

        var text = File.ReadAllText(standIn.LogFile);
        Assert.DoesNotContain(Secret, text, StringComparison.Ordinal);
        var lines = File.ReadAllLines(standIn.LogFile).Select(line => JsonNode.Parse(line)!.AsObject()).ToList();
        Assert.Equal(4, lines.Count);
        Assert.All(lines, line => Assert.Equal(["time", "server", "tool", "agent", "unit", "ms", "exit", "error"], line.Select(pair => pair.Key)));
        Assert.All(lines, line => Assert.Equal(DevServer.Dev, McpProtocol.Text(line["server"])));
        Assert.All(lines, line => Assert.Equal(Agent, McpProtocol.Text(line["agent"])));
        Assert.All(lines, line => Assert.True(line["ms"]!.GetValue<long>() >= 0));
        Assert.Equal(["show", "shell", "next_assignment", "touches"], lines.Select(line => McpProtocol.Text(line["tool"])));
        Assert.Equal(new int?[] { 0, null, 0, 4 }, lines.Select(line => line["exit"]?.GetValue<int>()));
        Assert.Equal([false, true, false, true], lines.Select(line => line["error"]!.GetValue<bool>()));
        Assert.Equal(new string?[] { null, null, "standin", "standin" }, lines.Select(line => line["unit"] is null ? null : McpProtocol.Text(line["unit"])));

        // A log path that is a folder cannot be written: the call answers as before.
        var folder = Path.Combine(standIn.Path, "a-folder");
        Directory.CreateDirectory(folder);
        var unlogged = new DevServer(DevServer.Dev, standIn.Path, Agent, null, folder);
        Assert.False(StandIn.Call(unlogged, "show", new JsonObject { ["spec"] = "AX-7.2" }).IsError);
        Assert.Empty(Directory.GetFileSystemEntries(folder));
    }

    [Fact]
    public async Task The_usage_log_goes_to_the_outputs_folder_and_a_line_waits_for_a_writer_that_holds_the_file()
    {
        Assert.Equal(Path.Combine(Path.GetTempPath(), "axkit-work", UsageLog.FileName), UsageLog.DefaultPath);
        Assert.DoesNotContain("axkit-management", UsageLog.DefaultPath, StringComparison.OrdinalIgnoreCase);

        // A neighbour server holds the file for a moment (DM-11.3): the line is written once it lets go, not dropped.
        using var standIn = new StandIn(SourceTexts.RepositoryRoot(), "worktree");
        var server = new DevServer(DevServer.Dev, standIn.Path, Agent, null, standIn.LogFile);
        Directory.CreateDirectory(Path.GetDirectoryName(standIn.LogFile)!);
        var held = new FileStream(standIn.LogFile, FileMode.Create, FileAccess.Write, FileShare.None);
        var letGo = Task.Run(async () =>
        {
            await Task.Delay(400);
            held.Dispose();
        });
        Assert.True(StandIn.Call(server, "shell").IsError);
        await letGo;
        var line = JsonNode.Parse(Assert.Single(File.ReadAllLines(standIn.LogFile)))!;
        Assert.Equal("shell", McpProtocol.Text(line["tool"]));
    }

    /// <summary>DM-4.5: git is found by its full path on the PATH, never in the working folder nor by an entry that is not a full path.</summary>
    [Fact]
    public void Git_is_found_on_the_path_outside_the_working_folder_or_not_at_all()
    {
        using var folders = new TempFolder("axdevmcp-git");
        var worktree = Path.Combine(folders.Path, "worktree");
        var tools = Path.Combine(folders.Path, "git", "cmd");
        folders.File(@"worktree\git.exe", "");
        folders.File(@"worktree\bin\git.exe", "");
        folders.File(@"git\cmd\git.exe", "");
        var separator = Path.PathSeparator;

        Assert.Equal(Path.Combine(tools, "git.exe"), ScriptRun.FindGit($"{worktree}{separator}.{separator}bin{separator}{Path.Combine(worktree, "bin")}{separator}{tools}", worktree));
        Assert.Null(ScriptRun.FindGit($"{worktree}{separator}{Path.Combine(worktree, "bin")}{separator}.", worktree));
        Assert.Null(ScriptRun.FindGit("", worktree));
        Assert.NotNull(ScriptRun.GitPath);
        Assert.True(Path.IsPathFullyQualified(ScriptRun.GitPath!), ScriptRun.GitPath);
    }

    [Fact]
    public void The_table_is_the_main_checkouts_and_a_tool_runs_only_the_scripts_and_table_of_the_commit()
    {
        const string Helper = "tools/standin-helper.ps1";
        var files = new Dictionary<string, string>
        {
            ["tools/show.ps1"] = ". (Join-Path $PSScriptRoot 'standin-helper.ps1')\r\n" + StandIn.Script,
            [Helper] = "$helped = 1\r\n",
        };
        using var standIn = new StandIn(SourceTexts.RepositoryRoot(), "worktree", files);
        Assert.Equal(standIn.Main, DevServer.MainCheckoutOf(standIn.Path));
        Assert.Equal(standIn.Main, DevServer.MainCheckoutOf(standIn.Main));
        var server = new DevServer(DevServer.Dev, standIn.Path, Agent, null, standIn.LogFile);
        string Refusal(string tool, string paths) =>
            $"The tool {tool} runs the scripts of the commit this worktree stands on, and {paths} differ from it: no call runs until they are as committed.";

        // As committed, the tools run.
        Assert.False(StandIn.Call(server, "show", new JsonObject { ["spec"] = "AX-7.2" }).IsError);
        Assert.False(StandIn.Call(server, "touches", new JsonObject { ["changed"] = true }).IsError);

        // A changed script, and a changed script it dot-sources, each refuse its tool alone, before it runs.
        var show = File.ReadAllText(Path.Combine(standIn.Path, "tools", "show.ps1"));
        standIn.File("tools/show.ps1", show + "# changed\r\n");
        File.Delete(Path.Combine(standIn.Path, "tools", "show.words.txt"));
        Assert.Equal((Refusal("show", "tools/show.ps1"), true), StandIn.Call(server, "show", new JsonObject { ["spec"] = "AX-7.2" }));
        Assert.Empty(standIn.Words("tools/show.ps1"));
        standIn.File("tools/show.ps1", show);
        standIn.File(Helper, "$helped = 2\r\n");
        Assert.Equal((Refusal("show", Helper), true), StandIn.Call(server, "show", new JsonObject { ["spec"] = "AX-7.2" }));
        Assert.False(StandIn.Call(server, "touches", new JsonObject { ["changed"] = true }).IsError);
        standIn.File(Helper, "$helped = 1\r\n");

        // A worktree's table with a tool of its own: the tool does not exist, since the table is the main checkout's,
        // and the changed table refuses every tool that runs a script.
        var table = (JsonObject)JsonNode.Parse(File.ReadAllText(Path.Combine(standIn.Path, "docs", "axKit", "dev-mcp.json")))!;
        var commit = table["servers"]!["coordinator"]!["tools"]!.AsArray().First(tool => tool!["name"]!.GetValue<string>() == "commit")!.DeepClone();
        commit["role"] = "builder";
        table["servers"]!["dev"]!["tools"]!.AsArray().Add(commit);
        standIn.File("docs/axKit/dev-mcp.json", table.ToJsonString());
        var changed = new DevServer(DevServer.Dev, standIn.Path, Agent, null, standIn.LogFile);
        var listed = JsonNode.Parse(changed.Handle("""{"jsonrpc":"2.0","id":1,"method":"tools/list"}""")!)!["result"]!["tools"]!.AsArray();
        Assert.DoesNotContain(listed, tool => McpProtocol.Text(tool!["name"]) == "commit");
        Assert.Equal(($"There is no tool commit on the dev server: its tools are those of {ToolTable.RelativePath}.", true), StandIn.Call(changed, "commit", new JsonObject { ["subject"] = "x", ["all"] = true }));
        Assert.Equal((Refusal("touches", ToolTable.RelativePath), true), StandIn.Call(changed, "touches", new JsonObject { ["changed"] = true }));
        Assert.Empty(standIn.Words("tools/commit.ps1"));
    }

    [Fact]
    public void Next_assignment_answers_no_unit_with_its_why_and_a_failure_word_for_word()
    {
        using var standIn = new StandIn(SourceTexts.RepositoryRoot(), "worktree");
        standIn.Answer("tools/assign.ps1", 3, """{"unit":null,"why":"No unit waits for a builder."}""");
        var server = new DevServer(DevServer.Dev, standIn.Path, Agent, null, standIn.LogFile);
        Assert.Equal(("No unit waits for a builder.", false), StandIn.Call(server, "next_assignment"));
        Assert.Null(server.Taken);

        standIn.Answer("tools/assign.ps1", 1, "assign: the queue file does not read.");
        Assert.Equal(("assign: the queue file does not read.\nExit code: 1.", true), StandIn.Call(server, "next_assignment"));
        Assert.Null(server.Taken);

        standIn.Answer("tools/assign.ps1", 0, "not a unit");
        var (text, isError) = StandIn.Call(server, "next_assignment");
        Assert.True(isError);
        Assert.Contains("is not a unit", text, StringComparison.Ordinal);
        Assert.Null(server.Taken);

        var withoutId = new DevServer(DevServer.Dev, standIn.Path, null, null, standIn.LogFile);
        Assert.Equal((DevServer.NoAgent, true), StandIn.Call(withoutId, "next_assignment"));
    }

    [Fact]
    public void The_tools_of_the_unit_refuse_until_one_is_taken_and_a_unit_taken_is_given_again()
    {
        using var standIn = new StandIn(SourceTexts.RepositoryRoot(), "worktree");
        var server = new DevServer(DevServer.Dev, standIn.Path, Agent, null, standIn.LogFile);
        foreach (var tool in new[] { "read_brief", "read_item", "hand_back" })
        {
            Assert.Equal((DevServer.NoUnit, true), StandIn.Call(server, tool));
        }

        Assert.Equal((DevServer.NoUnit, true), StandIn.Call(server, "write_report", new JsonObject { ["text"] = "x" }));
        Assert.Empty(standIn.Words("tools/item.ps1"));
        Assert.Empty(standIn.Words("tools/hand-back.ps1"));

        // DM-5.1, by tools/assign.ps1's contract: asked again from the same worktree, it gives the same unit, the same
        // line; the server asks it every time and keeps what it answers.
        TakeableUnit(standIn);
        Assert.False(StandIn.Call(server, "next_assignment").IsError);
        File.Delete(Path.Combine(standIn.Path, "tools", "assign.words.txt"));
        var (again, isError) = StandIn.Call(server, "next_assignment");
        Assert.False(isError, again);
        Assert.Equal(["-Next", "-Role", "builder", "-Agent", Agent, "-Worktree", standIn.Path], standIn.Words("tools/assign.ps1"));
        Assert.Equal("standin", server.Taken?.Unit);

        // Given back, it answers none: the kept unit is forgotten, and the unit's tools refuse again.
        standIn.Answer("tools/assign.ps1", 3, """{"unit":null,"why":"None ready: no unit of the role builder waits to be taken."}""");
        Assert.Equal(("None ready: no unit of the role builder waits to be taken.", false), StandIn.Call(server, "next_assignment"));
        Assert.Null(server.Taken);
        Assert.Equal((DevServer.NoUnit, true), StandIn.Call(server, "read_brief"));

        // Another unit replaces the one kept; a failure changes nothing kept.
        TakeableUnit(standIn);
        Assert.False(StandIn.Call(server, "next_assignment").IsError);
        var other = new JsonObject { ["unit"] = "u2-other", ["brief"] = Path.Combine(standIn.Path, "units", "brief-standin.md"), ["unitFile"] = Path.Combine(standIn.Path, "units", "standin.json"), ["report"] = Path.Combine(standIn.Path, "reports", "u2-other.md"), ["takenAt"] = "2026-12-26T13:00:00Z" };
        standIn.Answer("tools/assign.ps1", 0, other.ToJsonString());
        Assert.False(StandIn.Call(server, "next_assignment").IsError);
        Assert.Equal("u2-other", server.Taken?.Unit);
        standIn.Answer("tools/assign.ps1", 1, "assign: the queue could not be read.");
        Assert.True(StandIn.Call(server, "next_assignment").IsError);
        Assert.Equal("u2-other", server.Taken?.Unit);
    }

    [Fact]
    public void Write_report_writes_the_report_the_unit_named_and_nowhere_else()
    {
        using var standIn = new StandIn(SourceTexts.RepositoryRoot(), "worktree");
        var (_, _, report) = TakeableUnit(standIn);
        var server = new DevServer(DevServer.Dev, standIn.Path, Agent, null, standIn.LogFile);
        Assert.False(StandIn.Call(server, "next_assignment").IsError);

        var elsewhere = Path.Combine(standIn.Path, "elsewhere.md");
        var (refused, isError) = StandIn.Call(server, "write_report", new JsonObject { ["text"] = "x", ["path"] = elsewhere });
        Assert.True(isError);
        Assert.Equal("The tool write_report takes no argument path: its arguments are text.", refused);
        Assert.False(File.Exists(elsewhere));
        Assert.False(File.Exists(report));

        Assert.False(StandIn.Call(server, "write_report", new JsonObject { ["text"] = "the report" }).IsError);
        Assert.Equal("the report", File.ReadAllText(report));
    }

    [Fact]
    public void Arguments_are_held_to_their_types_and_values_that_powershell_would_misread_are_refused_before_a_run()
    {
        using var standIn = new StandIn(SourceTexts.RepositoryRoot(), "worktree");
        standIn.File("tests/scripts/axCalc/01-basics.txt", "# goal\n");
        var server = new DevServer(DevServer.Dev, standIn.Path, Agent, null, standIn.LogFile);
        // changes names the unit file, so a unit is taken first (the others refuse alike with or without one).
        TakeableUnit(standIn);
        Assert.False(StandIn.Call(server, "next_assignment").IsError);
        var refusals = new (string Tool, JsonObject Arguments, string Says)[]
        {
            ("show", new JsonObject { ["spec"] = "-Record" }, "starts with a hyphen"),
            ("show", new JsonObject { ["spec"] = "AX-7.2\" -Record \"" }, "double quote"),
            ("show", new JsonObject { ["spec"] = "AX-7.2\n-Record" }, "line break"),
            ("show", new JsonObject { ["words"] = new JsonArray("heading", "-Live") }, "starts with a hyphen"),
            ("show", new JsonObject { ["words"] = new JsonArray("\u2013Repository", "elsewhere") }, "starts with a hyphen or a dash"),
            ("show", new JsonObject { ["words"] = new JsonArray("heading", "\u2014Repository") }, "starts with a hyphen or a dash"),
            ("show", new JsonObject { ["spec"] = "\u2015Record" }, "starts with a hyphen or a dash"),
            ("show", new JsonObject { ["words"] = new JsonArray("heading", @"C:\Users") }, "is rooted or holds a colon"),
            ("show", new JsonObject { ["words"] = new JsonArray(@"\\server\share") }, "is rooted or holds a colon"),
            ("run_tests", new JsonObject { ["project"] = "AxKit", ["classes"] = new JsonArray("a:b") }, "is rooted or holds a colon"),
            ("run_tests", new JsonObject(), "needs its argument project"),
            ("run_tests", new JsonObject { ["project"] = "AxKit", ["all"] = true }, "takes no argument all"),
            ("run_tests", new JsonObject { ["project"] = "AxKit", ["classes"] = new JsonArray("GuardTests", "-All") }, "starts with a hyphen"),
            ("touches", new JsonObject { ["changed"] = "yes" }, "true or false"),
            ("write_pages", new JsonObject { ["check"] = true }, "takes no argument check"),
            ("changes", new JsonObject { ["diff"] = "src/NoSuchFile.cs" }, "there is no file"),
            ("run_scripts", new JsonObject { ["script"] = "tests/scripts/axCalc" }, "is a folder"),
            ("run_scripts", new JsonObject { ["script"] = "tests/scripts/axCalc/02-missing.txt" }, "there is no file"),
            ("run_scripts", new JsonObject { ["script"] = "docs/axKit/dev-mcp.json" }, "is not a file under tests/scripts"),
            ("run_scripts", new JsonObject { ["script"] = "tests/scripts/../../docs/axKit/dev-mcp.json" }, "is not a file under tests/scripts"),
        };
        foreach (var (tool, arguments, says) in refusals)
        {
            var (text, isError) = StandIn.Call(server, tool, arguments);
            Assert.True(isError, $"{tool} {arguments.ToJsonString()} ran: {text}");
            Assert.Contains(says, text, StringComparison.Ordinal);
        }

        foreach (var script in new[] { "tools/show.ps1", "test.ps1", "tools/touches.ps1", "tools/run-scripts.ps1", "tools/changes.ps1", "tools/pages.ps1" })
        {
            Assert.Empty(standIn.Words(script));
        }

        // DM-4.4: no argument that names a file reaches outside the working folder, by a full path or by ..\..\, and
        // nothing runs; the file outside is a real one, so that only the place refuses it.
        var outside = Path.Combine(Path.GetDirectoryName(standIn.Path)!, "outside.json");
        File.WriteAllText(outside, "{\"secret\": \"x\"}\n");
        var climbing = @"..\..\" + Path.GetFileName(Path.GetDirectoryName(standIn.Path)!) + @"\outside.json";
        foreach (var path in new[] { outside, climbing, @"..\outside.json", "C:outside.json" })
        {
            var calls = new (string Tool, JsonObject Arguments, string Name)[]
            {
                ("show", new JsonObject { ["heading_file"] = path, ["words"] = new JsonArray("secret") }, "heading_file"),
                ("show", new JsonObject { ["lines_file"] = path, ["words"] = new JsonArray("1") }, "lines_file"),
                ("show", new JsonObject { ["entry_file"] = path, ["words"] = new JsonArray("secret") }, "entry_file"),
                ("touches", new JsonObject { ["targets"] = new JsonArray("src/AxCalc", path) }, "targets"),
                ("lint_scripts", new JsonObject { ["paths"] = new JsonArray(path) }, "paths"),
                ("changes", new JsonObject { ["diff"] = path }, "diff"),
            };
            foreach (var (tool, arguments, name) in calls)
            {
                var (text, isError) = StandIn.Call(server, tool, arguments);
                Assert.True(isError, $"{tool} {arguments.ToJsonString()} ran: {text}");
                Assert.Equal($"The tool {tool} refuses its argument {name}: the value of {name}, {path}, is outside the working folder: a tool reads only the files of the repository it serves. Name the file from the worktree's top, with no drive and no .. above it, as tools/show.ps1 is named.", text);
            }
        }

        foreach (var script in new[] { "tools/show.ps1", "tools/touches.ps1", "tools/lint-scripts.ps1", "tools/changes.ps1" })
        {
            Assert.Empty(standIn.Words(script));
        }

        Assert.False(StandIn.Call(server, "touches", new JsonObject { ["changed"] = false, ["targets"] = new JsonArray("src/AxCalc", "tools/show.ps1") }).IsError);
        Assert.Equal(["src/AxCalc", "tools/show.ps1"], standIn.Words("tools/touches.ps1"));
    }

    /// <summary>
    /// Pilot round one (2026-12-27): a contributor's flag_friction was refused before its script ran, and its next try
    /// passed. A refused argument answers with the argument's name, the rule it broke and how to say it instead (DM-4.2).
    /// </summary>
    [Fact]
    public void A_refused_argument_says_its_name_the_rule_it_broke_and_how_to_say_it_instead()
    {
        using var standIn = new StandIn(SourceTexts.RepositoryRoot(), "worktree");
        TakeableUnit(standIn);
        var server = new DevServer(DevServer.Dev, standIn.Path, Agent, null, standIn.LogFile);
        Assert.False(StandIn.Call(server, "next_assignment").IsError);

        var (quoted, isError) = StandIn.Call(server, "flag_friction", new JsonObject { ["kind"] = "brittle", ["words"] = "The \"hand_back\" call ended with no result" });
        Assert.True(isError);
        Assert.Equal("The tool flag_friction refuses its argument words: the value of words holds a double quote, which powershell.exe -File does not pass as it is (DM-4.2): use single quotes or none.", quoted);
        Assert.Empty(standIn.Words("tools/flag-friction.ps1"));

        var (missing, _) = StandIn.Call(server, "flag_friction", new JsonObject { ["words"] = "It was slow" });
        Assert.Equal("The tool flag_friction needs its argument kind: One of awkward, repeated, brittle, missing-tool, related.", missing);
        var (unknown, _) = StandIn.Call(server, "flag_friction", new JsonObject { ["kind"] = "brittle", ["words"] = "x", ["word"] = "x" });
        Assert.Equal("The tool flag_friction takes no argument word: its arguments are kind, words, steps, item.", unknown);
        Assert.Empty(standIn.Words("tools/flag-friction.ps1"));

        // Said as the refusal says, the same flag runs.
        Assert.False(StandIn.Call(server, "flag_friction", new JsonObject { ["kind"] = "brittle", ["words"] = "The 'hand_back' call ended with no result" }).IsError);
        Assert.Contains("The 'hand_back' call ended with no result", standIn.Words("tools/flag-friction.ps1"));
    }
}
