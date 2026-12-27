using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json.Nodes;
using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// axKit's guard (docs/axKit/working-process.md, "The hard blocks"): <c>tools/hooks/claude-guard.ps1</c>, the
/// PreToolUse hook of Claude Code that refuses, or asks the maintainer about, the calls its table
/// <c>tools/hooks/claude-guard.json</c> names. Run here as Claude Code runs it, Windows PowerShell with the call as JSON
/// on its input: every row's refused examples must be refused by that row (asked, for an asking row in the main
/// session), every passed example must pass, a row without both fails; thirty and more everyday commands of
/// docs/axKit/commands.md must pass; what cannot be read must pass with exit code 0, since any code but 0 and 2
/// refuses the call under the entry's "onFailure": "block". The entry itself is data
/// (<c>tools/hooks/claude-guard-settings.json</c>): its shape is held here, each of its deny rules is a command the guard
/// refuses too, and once <c>.claude/settings.json</c> names the guard it must carry that entry and those rules unchanged.
/// </summary>
[Trait("Speed", "Slow")]
public sealed class GuardTests
{
    /// <summary>The tools the guard looks at: Monitor runs a shell command as Bash does, NotebookEdit writes a file as Edit does; WebFetch and WebSearch reach the web.</summary>
    private static readonly string[] Tools = ["Bash", "Monitor", "PowerShell", "Read", "Edit", "NotebookEdit", "Write", "Grep", "Glob", "Agent", "WebFetch", "WebSearch"];

    /// <summary>The start of axKit Tools' names as Claude Code gives them (mcp__&lt;server&gt;__&lt;tool&gt;): the entry's matcher takes them all by this start, a row names each tool.</summary>
    private const string AxKitTools = "mcp__axkit__";
    private const string DevMcpTools = "mcp__axdev__";
    private const string CoordinatorMcpTools = "mcp__axcoord__";

    private static string Root => SourceTexts.RepositoryRoot();

    private static string Hooks => Path.Combine(Root, "tools", "hooks");

    private static JsonObject Table() => JsonText.Parse(File.ReadAllText(Path.Combine(Hooks, "claude-guard.json")))!.AsObject();

    private static JsonObject Entry() => JsonText.Parse(File.ReadAllText(Path.Combine(Hooks, "claude-guard-settings.json")))!.AsObject();

    private static IEnumerable<JsonObject> Rows() => Table()["rows"]!.AsArray().Select(row => row!.AsObject());

    /// <summary>One run of the guard on one call: its exit code, what it printed and what it wrote as errors.</summary>
    private sealed record Verdict(int Code, string Output, string Error);

    /// <summary>
    /// One run of the guard; <paramref name="contributor"/>, when given, is a contributor's mark AXKIT_CONTRIBUTOR
    /// (tools/contributor.ps1). Without it the marks are taken out of the guard's environment, so that a run of these
    /// tests inside a contributor's session judges every other call as the main session's.
    /// </summary>
    private static Verdict Guard(string call, string? script = null, string? contributor = null)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", script ?? Path.Combine(Hooks, "claude-guard.ps1") })
        {
            start.ArgumentList.Add(argument);
        }

        start.StandardOutputEncoding = System.Text.Encoding.UTF8;
        start.Environment.Remove("AXKIT_CONTRIBUTOR");
        start.Environment.Remove("AXDEV_ROLE");
        if (contributor is not null)
        {
            start.Environment["AXKIT_CONTRIBUTOR"] = contributor;
        }
        // Outside call, program, powershell: the guard of this repository, run on a call written here.
        var result = ProcessRun.Run(start, [call], AxKit.TestShared.ScriptLimit.ForOneStart);
        Assert.False(result.Stopped, "the guard did not end within the limit of a script's start");
        return new Verdict(result.ExitCode, result.Output.Trim(), result.Error.Trim());
    }

    /// <summary>The places an example names, filled in from this computer: the repository and the folders the guard knows, and two repositories made for the test with main and another branch checked out.</summary>
    private sealed class Places : IDisposable
    {
        private readonly TempFolder folder = new("axkit-guard");

        public Places()
        {
            folder.File(Path.Combine("main", ".git", "HEAD"), "ref: refs/heads/main\n");
            folder.File(Path.Combine("branch", ".git", "HEAD"), "ref: refs/heads/work\n");
            Values = new Dictionary<string, string>
            {
                ["repo"] = Root,
                ["beside"] = Path.GetDirectoryName(Root)!,
                ["temp"] = Path.GetFullPath(Path.GetTempPath()).TrimEnd('\\'),
                ["appdata"] = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                ["localappdata"] = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                ["documents"] = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                ["profile"] = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                ["mainrepo"] = Path.Combine(folder.Path, "main"),
                ["branchrepo"] = Path.Combine(folder.Path, "branch"),
            };
        }

        public Dictionary<string, string> Values { get; }

        public string Fill(string text)
        {
            foreach (var (name, value) in Values)
            {
                text = text.Replace("{" + name + "}", value, StringComparison.Ordinal);
            }

            return text;
        }

        public void Dispose() => folder.Dispose();
    }

    /// <summary>An example as the JSON Claude Code gives the hook: the tool's input, the folder, and for a subagent its id and type.</summary>
    private static string Call(JsonObject example, Places places)
    {
        var input = new JsonObject();
        foreach (var name in new[] { "command", "file_path", "notebook_path", "new_source", "path", "pattern", "glob", "subagent_type", "prompt", "url", "query" })
        {
            if (example[name] is JsonValue value)
            {
                var text = places.Fill(value.GetValue<string>());
                input[name] = name is "file_path" or "notebook_path" or "path" ? text.Replace('/', '\\') : text;
            }
        }

        // A tool of the development MCP takes the arguments of its table (docs/axKit/dev-mcp.json): its example gives them whole.
        if (example["input"] is JsonObject given)
        {
            foreach (var (key, value) in given)
            {
                input[key] = value?.DeepClone();
            }
        }

        var call = new JsonObject
        {
            ["session_id"] = "guard-test",
            ["hook_event_name"] = "PreToolUse",
            ["permission_mode"] = "default",
            ["cwd"] = example["cwd"] is JsonValue cwd ? places.Fill(cwd.GetValue<string>()) : Root,
            ["tool_name"] = example["tool"]!.GetValue<string>(),
            ["tool_input"] = input,
            ["tool_use_id"] = "toolu_guard_test",
        };
        if (example["agent_type"] is JsonValue type)
        {
            call["agent_id"] = "agent-guard-test";
            call["agent_type"] = type.GetValue<string>();
        }

        return call.ToJsonString();
    }

    private static string Describe(JsonObject example) => example.ToJsonString();

    /// <summary>Every case on its own process, six at a time; the failures as lines.</summary>
    private static List<string> RunAll(IEnumerable<(string Name, string Call, Func<Verdict, bool> Holds)> cases)
    {
        var failures = new ConcurrentBag<string>();
        Parallel.ForEach(cases, new ParallelOptions { MaxDegreeOfParallelism = 6 }, item =>
        {
            var verdict = Guard(item.Call);
            if (!item.Holds(verdict))
            {
                failures.Add($"{item.Name}: exit {verdict.Code}, output [{verdict.Output}], error [{verdict.Error}]");
            }
        });
        return [.. failures.OrderBy(line => line, StringComparer.Ordinal)];
    }

    [Fact]
    public void Every_row_has_its_fields_and_both_kinds_of_example()
    {
        var problems = new List<string>();
        var ids = new List<string>();
        foreach (var row in Rows())
        {
            var id = row["id"]?.GetValue<string>() ?? "(no id)";
            ids.Add(id);
            var tools = row["tools"]?.AsArray().Select(tool => tool!.GetValue<string>()).ToList() ?? [];
            if (tools.Count == 0 || tools.Any(tool => !Tools.Contains(tool) && !tool.StartsWith(AxKitTools, StringComparison.Ordinal)))
            {
                problems.Add($"{id}: tools must be some of {string.Join(", ", Tools)} or a tool of axKit Tools ({AxKitTools}...)");
            }

            // A tool read as another is named wherever that one is, so that no row is open through it (the look at caa14c2f, M2).
            if (tools.Contains("Bash") != tools.Contains("Monitor") || tools.Contains("Edit") != tools.Contains("NotebookEdit"))
            {
                problems.Add($"{id}: a row that names Bash names Monitor, and one that names Edit names NotebookEdit, and the other way round");
            }

            if (row["decision"]?.GetValue<string>() is not ("deny" or "ask"))
            {
                problems.Add($"{id}: decision is deny or ask");
            }

            if (string.IsNullOrWhiteSpace(row["who"]?.GetValue<string>()))
            {
                problems.Add($"{id}: who is missing");
            }

            var sentence = row["sentence"]?.GetValue<string>() ?? string.Empty;
            if (!(sentence.StartsWith("Refused", StringComparison.Ordinal) || sentence.StartsWith("Asked", StringComparison.Ordinal)) || !sentence.EndsWith('.'))
            {
                problems.Add($"{id}: the sentence says what was refused or asked, why and the right way, as one sentence");
            }

            if (string.IsNullOrWhiteSpace(row["source"]?.GetValue<string>()))
            {
                problems.Add($"{id}: the rule's source is missing");
            }

            if (row["commands"] is null && row["paths"] is null && row["anyCall"] is null)
            {
                problems.Add($"{id}: a row needs commands, paths or anyCall");
            }

            foreach (var kind in new[] { "refused", "passed" })
            {
                var examples = row[kind] as JsonArray;
                if (examples is null || examples.Count == 0)
                {
                    problems.Add($"{id}: no {kind} example");
                    continue;
                }

                foreach (var example in examples)
                {
                    var tool = example?["tool"]?.GetValue<string>();
                    // A call of the development MCP is judged as the PowerShell line it stands for (dev-mcp.md DM-8.1).
                    if (tool is not null && (tool.StartsWith(DevMcpTools, StringComparison.Ordinal) || tool.StartsWith(CoordinatorMcpTools, StringComparison.Ordinal)))
                    {
                        tool = "PowerShell";
                    }

                    if (tool is null || !tools.Contains(tool))
                    {
                        problems.Add($"{id}: the {kind} example {example?.ToJsonString()} names a tool the row does not look at");
                    }
                }
            }
        }

        Assert.Equal(Enumerable.Range(1, ids.Count).Select(number => "G" + number), ids);
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    [Fact]
    public void Every_rows_refused_examples_are_refused_by_it_and_its_passed_examples_pass()
    {
        using var places = new Places();
        var cases = new List<(string, string, Func<Verdict, bool>)>();
        foreach (var row in Rows())
        {
            var id = row["id"]!.GetValue<string>();
            var asks = row["decision"]!.GetValue<string>() == "ask";
            var mark = $"({id})";
            foreach (var example in row["refused"]!.AsArray().Select(node => node!.AsObject()))
            {
                var subagent = example["agent_type"] is not null;
                Func<Verdict, bool> holds = asks && !subagent
                    ? verdict => verdict.Code == 0 && verdict.Output.Contains("\"permissionDecision\":\"ask\"", StringComparison.Ordinal) && verdict.Output.Contains(mark, StringComparison.Ordinal)
                    : verdict => verdict.Code == 2 && verdict.Error.Contains(mark, StringComparison.Ordinal);
                cases.Add(($"{id} must refuse {Describe(example)}", Call(example, places), holds));
            }

            foreach (var example in row["passed"]!.AsArray().Select(node => node!.AsObject()))
            {
                cases.Add(($"{id} must pass {Describe(example)}", Call(example, places), verdict => verdict.Code == 0 && verdict.Output.Length == 0));
            }
        }

        var failures = RunAll(cases);
        Assert.True(failures.Count == 0, string.Join("\n", failures));
    }

    /// <summary>
    /// A call of the development MCP is judged by the main checkout's table (docs/axKit/dev-mcp.md DM-3.1, DM-8.1): in a
    /// worktree whose own copy of the table points touches at tools/commit.ps1, a builder's touches is still the
    /// command line of tools/touches.ps1 and passes; the same copy made the main checkout's is refused by G11.
    /// </summary>
    [Fact]
    public void A_worktrees_changed_table_does_not_change_what_a_call_of_the_development_server_stands_for()
    {
        using var folder = new TempFolder("axkit-guard-mcp");
        var main = Path.Combine(folder.Path, "main");
        foreach (var file in Directory.GetFiles(Hooks))
        {
            folder.File(Path.Combine("main", "tools", "hooks", Path.GetFileName(file)), File.ReadAllText(file));
        }

        var table = File.ReadAllText(Path.Combine(Root, "docs", "axKit", "dev-mcp.json"));
        folder.File(Path.Combine("main", "docs", "axKit", "dev-mcp.json"), table);
        GitIn(main, "init", "-q");
        GitIn(main, "config", "user.name", "test");
        GitIn(main, "config", "user.email", "test");
        GitIn(main, "add", "-A");
        GitIn(main, "commit", "-q", "-m", "The stand-in");
        var worktree = Path.Combine(folder.Path, "agent-guard");
        GitIn(main, "worktree", "add", "-q", "--detach", worktree);
        var changed = table.Replace("\"script\": \"tools/touches.ps1\"", "\"script\": \"tools/commit.ps1\"", StringComparison.Ordinal);
        Assert.NotEqual(table, changed);
        File.WriteAllText(Path.Combine(worktree, "docs", "axKit", "dev-mcp.json"), changed);

        var call = new JsonObject
        {
            ["session_id"] = "guard-test",
            ["hook_event_name"] = "PreToolUse",
            ["permission_mode"] = "default",
            ["cwd"] = worktree,
            ["tool_name"] = "mcp__axdev__touches",
            ["tool_input"] = new JsonObject { ["changed"] = true },
            ["tool_use_id"] = "toolu_guard_test",
            ["agent_id"] = "agent-guard-test",
            ["agent_type"] = "builder",
        }.ToJsonString();
        var guard = Path.Combine(worktree, "tools", "hooks", "claude-guard.ps1");
        var passed = Guard(call, guard);
        Assert.True(passed.Code == 0 && passed.Output.Length == 0, $"exit {passed.Code}, output [{passed.Output}], error [{passed.Error}]");

        File.WriteAllText(Path.Combine(main, "docs", "axKit", "dev-mcp.json"), changed);
        var refused = Guard(call, guard);
        Assert.True(refused.Code == 2 && refused.Error.Contains("(G11)", StringComparison.Ordinal), $"exit {refused.Code}, output [{refused.Output}], error [{refused.Error}]");
    }

    /// <summary>
    /// A contributor (docs/axKit/working-process.md section 3; the maintainer's decision of 2026-12-27) is a session of
    /// its own in its worktree, marked by AXKIT_CONTRIBUTOR: its file tools write inside that worktree alone, never its
    /// .git, and read it and the plan's priorities and builds alone; it is judged as a builder, so that a row that asks
    /// the main session refuses it and a row for subagents holds it; and every builder tool of the development server
    /// still passes for it. Without the mark the same calls are the main session's: the mark only adds limits.
    /// </summary>
    [Fact]
    public void A_contributor_writes_in_its_worktree_alone_reads_it_and_the_plan_alone_and_is_judged_as_a_builder()
    {
        using var folder = new TempFolder("axkit-guard-contributor");
        var main = Path.Combine(folder.Path, "axkit");
        foreach (var file in Directory.GetFiles(Hooks))
        {
            folder.File(Path.Combine("axkit", "tools", "hooks", Path.GetFileName(file)), File.ReadAllText(file));
        }

        var devTable = File.ReadAllText(Path.Combine(Root, "docs", "axKit", "dev-mcp.json"));
        folder.File(Path.Combine("axkit", "docs", "axKit", "dev-mcp.json"), devTable);
        GitIn(main, "init", "-q");
        GitIn(main, "config", "user.name", "test");
        GitIn(main, "config", "user.email", "test");
        GitIn(main, "add", "-A");
        GitIn(main, "commit", "-q", "-m", "The stand-in");
        var worktree = Path.Combine(main, ".claude", "worktrees", "agent-c");
        GitIn(main, "worktree", "add", "-q", "--detach", worktree);
        var plan = Path.Combine(folder.Path, "axkit-management");
        var guard = Path.Combine(worktree, "tools", "hooks", "claude-guard.ps1");
        string Call(string tool, params (string Name, string Value)[] given)
        {
            var input = new JsonObject();
            foreach (var (name, value) in given)
            {
                input[name] = value;
            }

            return new JsonObject
            {
                ["session_id"] = "guard-test",
                ["hook_event_name"] = "PreToolUse",
                ["permission_mode"] = "default",
                ["cwd"] = worktree,
                ["tool_name"] = tool,
                ["tool_input"] = input,
                ["tool_use_id"] = "toolu_guard_test",
            }.ToJsonString();
        }

        string[] passing =
        [
            Call("Read", ("file_path", Path.Combine(worktree, "src", "a.cs"))),
            Call("Edit", ("file_path", Path.Combine(worktree, "src", "a.cs"))),
            Call("Write", ("file_path", "notes.md")),
            Call("Read", ("file_path", Path.Combine(plan, "priorities", "item.json"))),
            Call("Glob", ("path", Path.Combine(plan, "builds")), ("pattern", "*.json")),
            Call("Grep", ("pattern", "word"), ("glob", "*.cs")),
        ];
        string[] refused =
        [
            Call("Write", ("file_path", Path.Combine(plan, "priorities", "item.json"))),
            Call("Read", ("file_path", Path.Combine(plan, ".process", "notes.md"))),
            Call("Read", ("file_path", Path.Combine(main, "src", "a.cs"))),
            Call("Edit", ("file_path", Path.Combine(main, ".claude", "worktrees", "agent-other", "src", "a.cs"))),
            Call("Read", ("file_path", Path.Combine(worktree, "..", "agent-other", "report.md"))),
            Call("Edit", ("file_path", Path.Combine(worktree, ".git"))),
            Call("Grep", ("pattern", "word"), ("path", folder.Path)),
            Call("Glob", ("pattern", Path.Combine(main, "**", "*.cs"))),
        ];
        foreach (var call in passing)
        {
            var verdict = Guard(call, guard, "agent-c");
            Assert.True(verdict.Code == 0 && verdict.Output.Length == 0, $"must pass {call}: exit {verdict.Code}, output [{verdict.Output}], error [{verdict.Error}]");
        }

        foreach (var call in refused)
        {
            var verdict = Guard(call, guard, "agent-c");
            Assert.True(verdict.Code == 2 && verdict.Error.Contains("(contributor)", StringComparison.Ordinal), $"must be refused {call}: exit {verdict.Code}, error [{verdict.Error}]");
            var unmarked = Guard(call, guard);
            Assert.False(unmarked.Error.Contains("(contributor)", StringComparison.Ordinal), $"refused without the mark {call}: [{unmarked.Error}]");
        }

        // Every builder tool of the development server passes for a marked contributor, read_item (tools/item.ps1 find,
        // which G11 lets every subagent run) among them.
        var builderTools = JsonText.Parse(devTable)!["servers"]!["dev"]!["tools"]!.AsArray().Select(node => node!.AsObject())
            .Where(tool => tool["role"]?.GetValue<string>() == "builder").ToList();
        Assert.Contains(builderTools, tool => tool["name"]!.GetValue<string>() == "read_item");
        foreach (var tool in builderTools)
        {
            var input = new JsonObject();
            foreach (var arg in (tool["args"] as JsonArray ?? []).Select(node => node!.AsObject()).Where(arg => arg["required"]?.GetValue<bool>() == true))
            {
                input[arg["name"]!.GetValue<string>()] = arg["type"]!.GetValue<string>() switch
                {
                    "list" or "joined" or "paths" => new JsonArray("word"),
                    "number" => 1,
                    "switch" => true,
                    "file" => "docs/axKit/dev-mcp.json",
                    _ => "word",
                };
            }

            var call = new JsonObject
            {
                ["session_id"] = "guard-test",
                ["hook_event_name"] = "PreToolUse",
                ["permission_mode"] = "default",
                ["cwd"] = worktree,
                ["tool_name"] = DevMcpTools + tool["name"]!.GetValue<string>(),
                ["tool_input"] = input,
                ["tool_use_id"] = "toolu_guard_test",
            }.ToJsonString();
            var verdict = Guard(call, guard, "agent-c");
            Assert.True(verdict.Code == 0 && verdict.Output.Length == 0, $"must pass {call}: exit {verdict.Code}, output [{verdict.Output}], error [{verdict.Error}]");
        }

        // Judged as a builder: the asking row G10 refuses it, the subagents' row G11 holds it; unmarked, the main session
        // is asked, and its edit of the changelog passes.
        var hooksTable = Call("Edit", ("file_path", Path.Combine(worktree, "tools", "hooks", "claude-guard.json")));
        var changelog = Call("Edit", ("file_path", Path.Combine(worktree, "CHANGELOG.md")));
        var tableAsContributor = Guard(hooksTable, guard, "agent-c");
        var changelogAsContributor = Guard(changelog, guard, "agent-c");
        var tableUnmarked = Guard(hooksTable, guard);
        var changelogUnmarked = Guard(changelog, guard);
        Assert.True(tableAsContributor.Code == 2 && tableAsContributor.Error.Contains("(G10)", StringComparison.Ordinal) && tableAsContributor.Error.Contains("A subagent cannot be asked", StringComparison.Ordinal), $"exit {tableAsContributor.Code}, error [{tableAsContributor.Error}]");
        Assert.True(changelogAsContributor.Code == 2 && changelogAsContributor.Error.Contains("(G11)", StringComparison.Ordinal), $"exit {changelogAsContributor.Code}, error [{changelogAsContributor.Error}]");
        Assert.True(tableUnmarked.Code == 0 && tableUnmarked.Output.Contains("\"ask\"", StringComparison.Ordinal), $"exit {tableUnmarked.Code}, output [{tableUnmarked.Output}]");
        Assert.True(changelogUnmarked.Code == 0 && changelogUnmarked.Output.Length == 0, $"exit {changelogUnmarked.Code}, output [{changelogUnmarked.Output}], error [{changelogUnmarked.Error}]");
    }

    private static void GitIn(string folder, params string[] words)
    {
        var start = new ProcessStartInfo("git") { WorkingDirectory = folder };
        foreach (var word in words)
        {
            start.ArgumentList.Add(word);
        }

        // Outside call, program, git: a stand-in repository of this test, in its temporary folder.
        var result = ProcessRun.Run(start, [], AxKit.TestShared.ScriptLimit.ForOneStart);
        Assert.True(result.ExitCode == 0, $"git {string.Join(' ', words)}: {result.Error}");
    }

    [Fact]
    public void The_everyday_commands_of_the_commands_page_all_pass()
    {
        using var places = new Places();
        var everyday = Table()["everyday"]!.AsArray().Select(node => node!.AsObject()).ToList();
        Assert.True(everyday.Count >= 30, $"the table names {everyday.Count} everyday commands; thirty at least");
        var failures = RunAll(everyday.Select(example => ($"must pass {Describe(example)}", Call(example, places), (Func<Verdict, bool>)(verdict => verdict.Code == 0 && verdict.Output.Length == 0))));
        Assert.True(failures.Count == 0, string.Join("\n", failures));
    }

    [Fact]
    public void What_the_guard_cannot_read_passes_with_exit_code_0()
    {
        // Any exit code but 0 and 2 is a failure of the hook, which "onFailure": "block" turns into a refusal of the
        // call: a guard that throws would stop all work. So whatever it cannot read passes.
        string[] unreadable =
        [
            string.Empty,
            "not json",
            "{}",
            "[1, 2]",
            """{ "tool_name": "Read" }""",
            """{ "tool_name": "Read", "tool_input": { "file_path": 12 } }""",
            """{ "tool_name": "PowerShell", "tool_input": { "command": "Write-Host \"unterminated" } }""",
            """{ "tool_name": "Bash", "tool_input": { "command": "echo 'open" }, "cwd": "" }""",
            """{ "tool_name": "NotebookEdit", "tool_input": { "notebook_path": "x.ipynb" } }""",
        ];
        var failures = RunAll(unreadable.Select(call => ($"must pass [{call}]", call, (Func<Verdict, bool>)(verdict => verdict.Code == 0 && verdict.Output.Length == 0))));
        Assert.True(failures.Count == 0, string.Join("\n", failures));
    }

    [Fact]
    public void A_table_that_does_not_read_lets_every_call_pass_and_says_so_on_the_error_output()
    {
        // A damaged table must never lock a session out (the same "onFailure": "block" as above), so the call passes; but
        // not silently (the look at caa14c2f, M1): one line on the error output, and session-start.ps1 names it.
        using var folder = new TempFolder("axkit-guard-table");
        string[] tables = [string.Empty, "not json", "{}", """{ "rows": 3 }"""];
        var call = new JsonObject { ["tool_name"] = "PowerShell", ["tool_input"] = new JsonObject { ["command"] = "git push origin main" }, ["cwd"] = folder.Path }.ToJsonString();
        for (var index = 0; index <= tables.Length; index++)
        {
            var hooks = Path.Combine(folder.Path, "copy" + index, "tools", "hooks");
            Directory.CreateDirectory(hooks);
            File.Copy(Path.Combine(Hooks, "claude-guard.ps1"), Path.Combine(hooks, "claude-guard.ps1"));
            var told = index < tables.Length ? $"the table [{tables[index]}]" : "no table";
            if (index < tables.Length)
            {
                File.WriteAllText(Path.Combine(hooks, "claude-guard.json"), tables[index]);
            }

            var verdict = Guard(call, Path.Combine(hooks, "claude-guard.ps1"));
            Assert.True(verdict.Code == 0 && verdict.Output.Length == 0, $"{told}: exit {verdict.Code}, output [{verdict.Output}]");
            Assert.Equal("axKit's guard: the table tools\\hooks\\claude-guard.json does not read: this call passes unchecked.", verdict.Error);
        }
    }

    [Fact]
    public void A_command_longer_than_the_tables_number_is_refused_with_the_number_and_one_of_that_length_is_read()
    {
        // The look at caa14c2f, M10: a long command took longer to read than the hook's 15 seconds, and a hook that runs
        // out of time refuses with no reason. So the length the guard reads is a plain number in its table.
        var longest = Table()["longestCommand"]!.GetValue<int>();
        Assert.InRange(longest, 1000, 100000);
        var line = new System.Text.StringBuilder();
        for (var number = 0; line.Length < longest; number++)
        {
            line.Append($"Get-Item src\\x{number}.cs | Select-Object Name; ");
        }

        static string CommandCall(string command) => new JsonObject { ["tool_name"] = "PowerShell", ["tool_input"] = new JsonObject { ["command"] = command }, ["cwd"] = Root }.ToJsonString();
        var read = Guard(CommandCall(line.ToString(0, longest)));
        Assert.True(read.Code == 0 && read.Output.Length == 0 && read.Error.Length == 0, $"a command of {longest} characters: exit {read.Code}, output [{read.Output}], error [{read.Error}]");
        var refused = Guard(CommandCall(line.ToString(0, longest) + " "));
        Assert.Equal(2, refused.Code);
        Assert.Equal($"axKit's guard: a command longer than {longest} characters is not read: put it in a script file under %TEMP%\\axkit-work and run the file.", refused.Error);

        // A here-string's body is read as one word at once, so it is not counted: a commit's long message passes.
        var body = string.Concat(Enumerable.Repeat("A line of the message that says what changed and why.\n", (longest / 50) + 2));
        var commit = Guard(CommandCall(".\\tools\\commit.ps1 -Subject 'Say the length' -Body @'\n" + body + "'@ -ItemNone 'upkeep' -All"));
        Assert.True(commit.Code == 0 && commit.Output.Length == 0 && commit.Error.Length == 0, $"a commit with a body of {body.Length} characters: exit {commit.Code}, output [{commit.Output}], error [{commit.Error}]");
    }

    [Fact]
    public void The_settings_entry_kept_as_data_runs_the_guard_for_every_tool_and_fails_closed()
    {
        var entry = Entry();
        var hook = entry["hook"]!.AsObject();
        // Any character but a letter, a digit, _ , - and | makes Claude Code read a matcher as a regular expression,
        // unanchored (code.claude.com/docs/en/hooks): axKit Tools' .* does, so the whole is anchored, or Read would
        // also run the guard for every tool whose name holds Read.
        var matcher = hook["matcher"]!.GetValue<string>();
        Assert.True(matcher.StartsWith("^(", StringComparison.Ordinal) && matcher.EndsWith(")$", StringComparison.Ordinal), "the matcher is a regular expression anchored at both ends, ^(...)$: " + matcher);
        var matched = matcher[2..^2].Split('|').ToHashSet(StringComparer.Ordinal);
        Assert.True(matched.SetEquals(Tools.Append(AxKitTools + ".*").Append(DevMcpTools + ".*").Append(CoordinatorMcpTools + ".*")), "the matcher names exactly the tools " + string.Join(", ", Tools) + ", " + AxKitTools + ".*, " + DevMcpTools + ".* and " + CoordinatorMcpTools + ".*");
        var handler = Assert.Single(hook["hooks"]!.AsArray())!.AsObject();
        Assert.Equal("command", handler["type"]!.GetValue<string>());
        Assert.Equal("powershell.exe", handler["command"]!.GetValue<string>());
        Assert.Equal(
            new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", "${CLAUDE_PROJECT_DIR}/tools/hooks/claude-guard.ps1" },
            handler["args"]!.AsArray().Select(argument => argument!.GetValue<string>()));
        Assert.Equal("block", handler["onFailure"]!.GetValue<string>());
        Assert.Equal(30, handler["timeout"]!.GetValue<int>());

        var deny = entry["deny"]!.AsArray().Select(rule => rule!.GetValue<string>()).ToList();
        foreach (var rule in new[] { "Read(/.claude/settings.local.json)", "Read(**/*.pfx)", "Read(**/*.snk)", "Read(**/.env)" })
        {
            Assert.Contains(rule, deny);
        }

        foreach (var rule in deny.Where(rule => rule.StartsWith("Bash(", StringComparison.Ordinal)))
        {
            Assert.Contains("PowerShell(" + rule["Bash(".Length..], deny);
        }

        Assert.All(deny, rule => Assert.Matches(@"^(Bash|PowerShell|Read)\(.+\)$", rule));
    }

    [Fact]
    public void Every_shell_deny_rule_of_the_entry_is_a_command_the_guard_refuses_too()
    {
        // The deny rules are the second lock; the guard is the one that is tested. A rule's command, its trailing * (with
        // the space before it) taken off and every other * written as x, must be refused by the guard as well.
        var deny = Entry()["deny"]!.AsArray().Select(rule => rule!.GetValue<string>()).Where(rule => rule.StartsWith("PowerShell(", StringComparison.Ordinal));
        var cases = deny.Select(rule =>
        {
            var command = rule["PowerShell(".Length..^1];
            if (command.EndsWith('*'))
            {
                command = command[..^1].TrimEnd();
            }

            command = command.Replace("*", "x", StringComparison.Ordinal);
            var call = new JsonObject { ["tool_name"] = "PowerShell", ["tool_input"] = new JsonObject { ["command"] = command }, ["cwd"] = Root }.ToJsonString();
            return ($"{rule} as [{command}] must be refused", call, (Func<Verdict, bool>)(verdict => verdict.Code == 2));
        });
        var failures = RunAll(cases);
        Assert.True(failures.Count == 0, string.Join("\n", failures));
    }

    [Fact]
    public void Once_the_settings_name_the_guard_they_carry_the_whole_entry_and_its_deny_rules()
    {
        // Two states, each held honestly: until the maintainer installs the proposed settings file, .claude/settings.json
        // does not name the guard and this passes (session-start.ps1 says "guard: NOT installed" every session); once it
        // names the guard at all, the entry must be the data file's, unchanged, and every deny rule must be there.
        var settingsFile = Path.Combine(Root, ".claude", "settings.json");
        var text = File.Exists(settingsFile) ? File.ReadAllText(settingsFile) : string.Empty;
        if (!text.Contains("claude-guard.ps1", StringComparison.Ordinal))
        {
            return;
        }

        var settings = JsonText.Parse(text)!.AsObject();
        var entry = Entry();
        var installed = settings["hooks"]?["PreToolUse"]?.AsArray()
            .Select(node => node!.AsObject())
            .Where(node => node.ToJsonString().Contains("claude-guard.ps1", StringComparison.Ordinal))
            .ToList() ?? [];
        var one = Assert.Single(installed);
        Assert.True(JsonNode.DeepEquals(one, entry["hook"]), "the guard's PreToolUse entry in .claude/settings.json is not tools/hooks/claude-guard-settings.json's hook:\n" + one.ToJsonString());
        var denied = settings["permissions"]?["deny"]?.AsArray().Select(rule => rule!.GetValue<string>()).ToHashSet(StringComparer.Ordinal) ?? [];
        var missing = entry["deny"]!.AsArray().Select(rule => rule!.GetValue<string>()).Where(rule => !denied.Contains(rule)).ToList();
        Assert.True(missing.Count == 0, "permissions.deny in .claude/settings.json lacks: " + string.Join(", ", missing));
    }

    [Fact]
    public void The_hand_back_entry_kept_as_data_runs_for_builders_and_writers_within_its_limit()
    {
        // The SubagentStop hook (tools/hooks/claude-hand-back.ps1) keeps a builder or a writer working until its
        // hand-back record is ok. onFailure has no effect on that event, so the entry has none: the script itself lets
        // the agent stop on any fault of its own.
        var hook = Entry()["handBack"]!.AsObject();
        Assert.Equal("builder|writer", hook["matcher"]!.GetValue<string>());
        var handler = Assert.Single(hook["hooks"]!.AsArray())!.AsObject();
        Assert.Equal("command", handler["type"]!.GetValue<string>());
        Assert.Equal("powershell.exe", handler["command"]!.GetValue<string>());
        Assert.Equal(
            new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", "${CLAUDE_PROJECT_DIR}/tools/hooks/claude-hand-back.ps1" },
            handler["args"]!.AsArray().Select(argument => argument!.GetValue<string>()));
        Assert.Equal(30, handler["timeout"]!.GetValue<int>());
        Assert.Null(handler["onFailure"]);
        Assert.True(File.Exists(Path.Combine(Hooks, "claude-hand-back.ps1")), "the entry names tools/hooks/claude-hand-back.ps1, which is not there");
    }

    [Fact]
    public void Once_the_settings_name_the_hand_back_hook_they_carry_its_entry()
    {
        // As for the guard: until the maintainer installs it, .claude/settings.json does not name the hook and this
        // passes; once it names it, the SubagentStop entry is the data file's, unchanged.
        var settingsFile = Path.Combine(Root, ".claude", "settings.json");
        var text = File.Exists(settingsFile) ? File.ReadAllText(settingsFile) : string.Empty;
        if (!text.Contains("claude-hand-back.ps1", StringComparison.Ordinal))
        {
            return;
        }

        var installed = JsonText.Parse(text)!.AsObject()["hooks"]?["SubagentStop"]?.AsArray()
            .Select(node => node!.AsObject())
            .Where(node => node.ToJsonString().Contains("claude-hand-back.ps1", StringComparison.Ordinal))
            .ToList() ?? [];
        var one = Assert.Single(installed);
        Assert.True(JsonNode.DeepEquals(one, Entry()["handBack"]), "the hand-back's SubagentStop entry in .claude/settings.json is not tools/hooks/claude-guard-settings.json's handBack:\n" + one.ToJsonString());
    }

    [Fact]
    public void A_row_that_names_axKit_Tools_names_every_tool_of_the_server()
    {
        // The entry's matcher takes every tool of axKit Tools by its start, but a row names its tools one by one: a tool
        // added to the server would reach every agent until the row named it. So each such row is held to the names
        // McpTools declares, read from its source.
        var source = File.ReadAllText(Path.Combine(Root, "src", "AxKit.Core", "Mcp", "McpTools.cs"));
        var names = System.Text.RegularExpressions.Regex.Matches(source, "public const string \\w+ = \"(axkit_[a-z_]+)\";")
            .Select(found => AxKitTools + found.Groups[1].Value)
            .ToHashSet(StringComparer.Ordinal);
        Assert.True(names.Count >= 10, $"McpTools.cs declares {names.Count} tools; the pattern no longer reads it");
        static HashSet<string> Named(JsonNode? list) => list?.AsArray().Select(tool => tool!.GetValue<string>()).Where(tool => tool.StartsWith(AxKitTools, StringComparison.Ordinal)).ToHashSet(StringComparer.Ordinal) ?? [];
        var rows = Rows().Where(row => Named(row["tools"]).Count > 0).ToList();
        Assert.NotEmpty(rows);
        foreach (var row in rows)
        {
            var id = row["id"]!.GetValue<string>();
            Assert.True(Named(row["tools"]).SetEquals(names), $"{id}'s tools name axKit Tools other than McpTools' {names.Count}: " + string.Join(", ", names.Except(Named(row["tools"]))));
            Assert.True(Named(row["anyCall"]).SetEquals(names), $"{id}'s anyCall names axKit Tools other than McpTools' {names.Count}: " + string.Join(", ", names.Except(Named(row["anyCall"]))));
        }
    }
}
