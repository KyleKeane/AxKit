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
public sealed class GuardTests
{
    private static readonly string[] Tools = ["Bash", "PowerShell", "Read", "Edit", "Write", "Grep", "Glob", "Agent"];

    private static string Root => SourceTexts.RepositoryRoot();

    private static string Hooks => Path.Combine(Root, "tools", "hooks");

    private static JsonObject Table() => JsonText.Parse(File.ReadAllText(Path.Combine(Hooks, "claude-guard.json")))!.AsObject();

    private static JsonObject Entry() => JsonText.Parse(File.ReadAllText(Path.Combine(Hooks, "claude-guard-settings.json")))!.AsObject();

    private static IEnumerable<JsonObject> Rows() => Table()["rows"]!.AsArray().Select(row => row!.AsObject());

    /// <summary>One run of the guard on one call: its exit code, what it printed and what it wrote as errors.</summary>
    private sealed record Verdict(int Code, string Output, string Error);

    private static Verdict Guard(string call)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(Hooks, "claude-guard.ps1") })
        {
            start.ArgumentList.Add(argument);
        }

        start.StandardOutputEncoding = System.Text.Encoding.UTF8;
        // Outside call, program, powershell: the guard of this repository, run on a call written here.
        var result = ProcessRun.Run(start, [call], TimeSpan.FromSeconds(60));
        Assert.False(result.Stopped, "the guard did not end within a minute");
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
        foreach (var name in new[] { "command", "file_path", "path", "pattern", "glob", "subagent_type", "prompt" })
        {
            if (example[name] is JsonValue value)
            {
                var text = places.Fill(value.GetValue<string>());
                input[name] = name is "file_path" or "path" ? text.Replace('/', '\\') : text;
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
            if (tools.Count == 0 || tools.Any(tool => !Tools.Contains(tool)))
            {
                problems.Add($"{id}: tools must be some of {string.Join(", ", Tools)}");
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
    public void The_settings_entry_kept_as_data_runs_the_guard_for_every_tool_and_fails_closed()
    {
        var entry = Entry();
        var hook = entry["hook"]!.AsObject();
        var matched = hook["matcher"]!.GetValue<string>().Split('|').ToHashSet(StringComparer.Ordinal);
        Assert.True(matched.SetEquals(Tools), "the matcher names exactly the tools " + string.Join(", ", Tools));
        var handler = Assert.Single(hook["hooks"]!.AsArray())!.AsObject();
        Assert.Equal("command", handler["type"]!.GetValue<string>());
        Assert.Equal("powershell.exe", handler["command"]!.GetValue<string>());
        Assert.Equal(
            new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", "${CLAUDE_PROJECT_DIR}/tools/hooks/claude-guard.ps1" },
            handler["args"]!.AsArray().Select(argument => argument!.GetValue<string>()));
        Assert.Equal("block", handler["onFailure"]!.GetValue<string>());
        Assert.Equal(15, handler["timeout"]!.GetValue<int>());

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
}
