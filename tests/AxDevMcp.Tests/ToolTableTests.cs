using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AxDevMcp;
using AxKit.Core;

namespace AxDevMcp.Tests;

/// <summary>
/// The table docs/axKit/dev-mcp.json (docs/axKit/dev-mcp.md DM-2, DM-9.4, DM-9.5): held to the toolbox both ways
/// (every script whose .ROLE says For: builder is a tool of the development server or named with why; every tool's
/// script exists or is awaited), to the tools of steps 5 and 5b and nothing else (no commit, push, bring or list's
/// write on the development server), and to its form, a table that breaks it offering no tool.
/// </summary>
[Trait("Holds", "shared-tool")]
public sealed partial class ToolTableTests
{
    /// <summary>A header's .ROLE section, read as tools/toolbox.ps1 reads it, up to its blank line, its next keyword or the header's end.</summary>
    [GeneratedRegex(@"(?s)\.ROLE[ \t]*\r?\n(.*?)(?=\r?\n[ \t]*\r?\n|\r?\n[ \t]*\.[A-Z]+\b|\r?\n#>|#>)")]
    private static partial Regex RoleSection();

    [GeneratedRegex(@"(?m)^\s*For:\s*(.*?)\s*$")]
    private static partial Regex ForLine();

    private static string Root => SourceTexts.RepositoryRoot();

    private static JsonObject RealTable() => (JsonObject)JsonText.Parse(File.ReadAllText(Path.Combine(Root, "docs", "axKit", "dev-mcp.json")))!;

    private static ServerTable Server(string name) =>
        ToolTable.Read(File.ReadAllText(Path.Combine(Root, "docs", "axKit", "dev-mcp.json")), name).Server ?? throw new InvalidOperationException("The real table does not read.");

    /// <summary>The scripts of the repository's top and of tools whose .ROLE names builder among its users, from the top, with forward slashes.</summary>
    private static List<string> BuilderScripts()
    {
        var found = new List<string>();
        var files = Directory.GetFiles(Root, "*.ps1").Concat(Directory.GetFiles(Path.Combine(Root, "tools"), "*.ps1"));
        foreach (var file in files)
        {
            var role = RoleSection().Match(File.ReadAllText(file));
            if (!role.Success)
            {
                continue;
            }

            var users = ForLine().Match(role.Groups[1].Value);
            if (users.Success && users.Groups[1].Value.Split(',').Any(user => user.Trim().Equals("builder", StringComparison.OrdinalIgnoreCase)))
            {
                found.Add(Path.GetRelativePath(Root, file).Replace('\\', '/'));
            }
        }

        return found;
    }

    /// <summary>The scripts a tool runs: its own and its split's.</summary>
    private static IEnumerable<string> ScriptsOf(DevTool tool) =>
        new[] { tool.Script, tool.Split?.Script }.Where(script => script is not null).Select(script => script!);

    private static Dictionary<string, string> Named(string list) =>
        (RealTable()[list] as JsonArray ?? []).ToDictionary(entry => entry!["script"]!.GetValue<string>(), entry => entry!["why"]?.GetValue<string>() ?? "", StringComparer.Ordinal);

    [Fact]
    public void Every_builder_script_is_a_tool_of_the_development_server_or_named_with_why()
    {
        var builders = BuilderScripts();
        Assert.Contains("tools/hand-back.ps1", builders);
        Assert.Contains("test.ps1", builders);
        var served = Server(DevServer.Dev).Tools.SelectMany(ScriptsOf).ToHashSet(StringComparer.Ordinal);
        var notServed = Named("notServed");
        var faults = new List<string>();
        foreach (var script in builders.Where(script => !served.Contains(script) && !notServed.ContainsKey(script)))
        {
            faults.Add($"{script} says For: builder and is neither a tool of the development server nor in notServed with why");
        }

        foreach (var (script, why) in notServed)
        {
            if (why.Trim().Length == 0)
            {
                faults.Add($"{script} is in notServed without why");
            }

            if (served.Contains(script))
            {
                faults.Add($"{script} is in notServed and a tool of the development server runs it");
            }

            if (!builders.Contains(script))
            {
                faults.Add($"{script} is in notServed and is no script that says For: builder");
            }
        }

        Assert.True(faults.Count == 0, "docs/axKit/dev-mcp.json and the toolbox disagree (DM-9.4): " + string.Join("; ", faults));
    }

    [Fact]
    public void Every_tools_script_exists_under_tools_or_the_top_or_is_awaited_until_it_arrives()
    {
        var awaited = Named("awaited");
        var faults = new List<string>();
        foreach (var server in new[] { DevServer.Dev, DevServer.Coordinator })
        {
            foreach (var (tool, script) in Server(server).Tools.SelectMany(tool => ScriptsOf(tool).Select(script => (tool, script))))
            {
                if (!Regex.IsMatch(script, @"^(tools/)?[a-z0-9-]+\.ps1$"))
                {
                    faults.Add($"{server}/{tool.Name}: {script} is not a script of tools or of the repository's top");
                }
                else if (!File.Exists(Path.Combine(Root, script.Replace('/', '\\'))) && !awaited.ContainsKey(script))
                {
                    faults.Add($"{server}/{tool.Name}: {script} is not in the repository");
                }
            }
        }

        foreach (var (script, why) in awaited)
        {
            if (File.Exists(Path.Combine(Root, script.Replace('/', '\\'))))
            {
                faults.Add($"{script} has arrived: take its entry off awaited");
            }

            if (why.Trim().Length == 0)
            {
                faults.Add($"{script} is awaited without why");
            }
        }

        Assert.True(faults.Count == 0, "docs/axKit/dev-mcp.json names scripts that are not there (DM-9.4): " + string.Join("; ", faults));
    }

    [Fact]
    public void The_servers_offer_the_tools_of_steps_5_and_5b_and_the_development_server_no_privileged_one()
    {
        var development = Server(DevServer.Dev);
        var coordinator = Server(DevServer.Coordinator);
        Assert.Equal(new[] { "next_assignment", "read_brief", "show", "read_item", "touches", "changes", "run_tests", "lint_scripts", "run_scripts", "write_pages", "try_proofs", "write_report", "hand_back", "flag_friction" }, development.Tools.Select(tool => tool.Name));
        Assert.Equal(new[] { "bring", "commit", "push", "item_new", "item_note", "item_done", "ask", "assign_status", "assign_release", "assign_expire", "assign_refuse", "proposals" }, coordinator.Tools.Select(tool => tool.Name));
        Assert.Equal(("axdev", "worktree"), (development.Name, development.Place));
        Assert.Equal(("axcoord", "main"), (coordinator.Name, coordinator.Place));
        Assert.All(development.Tools, tool => Assert.Equal("builder", tool.Role));
        Assert.All(coordinator.Tools, tool => Assert.Equal("coordinator", tool.Role));
        Assert.Equal(ToolTable.Roles, RealTable()["roles"]!.AsArray().Select(role => role!.GetValue<string>()));

        // No commit, push, bring, list's write, unit's administration or proposal on the development server: its one
        // tool over item.ps1 is the read-only find, and no script of the coordinator's is among its scripts.
        string[] privileged = ["tools/bring.ps1", "tools/commit.ps1", "tools/push-and-watch.ps1", "tools/sync-repos.ps1", "tools/proposals.ps1", "tools/brief.ps1", "tools/wave.ps1"];
        foreach (var tool in development.Tools)
        {
            Assert.DoesNotContain(tool.Script ?? "", privileged);
            if (tool.Script == "tools/item.ps1")
            {
                Assert.Equal(new[] { "find" }, tool.Fixed);
                Assert.Empty(tool.Args);
            }

            if (tool.Script == "tools/assign.ps1")
            {
                Assert.Equal(new[] { "-Next" }, tool.Fixed);
                Assert.Empty(tool.Args);
            }

            // test-proofs.ps1 only tries the work's own proofs: no -Record of another table, no -Random, no argument.
            if (tool.Script == "tools/test-proofs.ps1")
            {
                Assert.Equal(new[] { "-TryNew" }, tool.Fixed);
                Assert.Empty(tool.Fills);
                Assert.Empty(tool.Args);
            }

            // A split runs a script that reads alone: lint_scripts' tools/script-lint.ps1 -Check, and no other.
            if (tool.Split is { } split)
            {
                Assert.Equal(("lint_scripts", ".ps1", "tools/script-lint.ps1"), (tool.Name, split.Extension, split.Script));
                Assert.Equal(new[] { "-Check" }, split.Fixed);
            }
        }

        Assert.Single(development.Tools, tool => tool.Split is not null);
        Assert.DoesNotContain(coordinator.Tools, tool => tool.Split is not null);
    }

    /// <summary>
    /// A note of related work of the plan (the maintainer's words of 2026-12-27: contributors flag related work and add
    /// notes on its items; the API is not ballooned, what exists is improved first): one tool, flag_friction, takes the
    /// kind related with an optional item, the words of a plan item's title; its description says when to use it and
    /// that the plan is read and never edited; no second tool runs tools/flag-friction.ps1.
    /// </summary>
    [Fact]
    public void Flag_friction_takes_the_kind_related_with_an_optional_item_and_no_second_tool_runs_its_script()
    {
        var tools = Server(DevServer.Dev).Tools;
        var flag = Assert.Single(tools, tool => tool.Script == "tools/flag-friction.ps1");
        Assert.Equal("flag_friction", flag.Name);
        Assert.Empty(flag.Fixed);
        Assert.Equal(new[] { "-Unit", "-Agent", "-Report" }, flag.Fills.Select(fill => fill.Parameter));
        Assert.Equal(
            new[] { ("kind", "text", true, "-Kind"), ("words", "text", true, "-Words"), ("steps", "text", false, "-Steps"), ("item", "text", false, "-Item") },
            flag.Args.Select(arg => (arg.Name, arg.Type, arg.Required, arg.Parameter)));
        Assert.Equal("One of awkward, repeated, brittle, missing-tool, related.", flag.Args.Single(arg => arg.Name == "kind").Description);
        Assert.Contains("The kind related, with item, notes a relation between your unit and an item of the plan", flag.Description, StringComparison.Ordinal);
        Assert.Contains(@"..\axkit-management\priorities, read-only", flag.Description, StringComparison.Ordinal);
        Assert.Contains("never edit the plan", flag.Description, StringComparison.Ordinal);
        Assert.DoesNotContain(tools, tool => tool.Name == "note_related");
    }

    /// <summary>DM-2.3 over the real table: every argument that names a file or a path is held inside the working folder (DM-4.4).</summary>
    [Fact]
    public void Every_argument_that_names_a_file_is_of_a_type_held_inside_the_working_folder()
    {
        foreach (var server in new[] { DevServer.Dev, DevServer.Coordinator })
        {
            foreach (var tool in Server(server).Tools)
            {
                foreach (var arg in tool.Args.Where(arg => ToolTable.NamesAFile(arg.Name) || arg.Name == "targets"))
                {
                    Assert.True(ToolTable.PathTypes.Contains(arg.Type), $"{server}/{tool.Name}: {arg.Name} names a file and is of the type {arg.Type}");
                }
            }
        }

        var show = Server(DevServer.Dev).Tools.Single(tool => tool.Name == "show");
        Assert.All(new[] { "heading_file", "lines_file", "entry_file" }, name => Assert.Equal("file", show.Args.Single(arg => arg.Name == name).Type));
    }

    [Fact]
    public void A_table_that_breaks_its_form_offers_no_tool_and_says_why()
    {
        var breaks = new (Action<JsonObject> Break, string Says)[]
        {
            (table => Tool(table, "dev", "show")["kind"] = "shell", "kind \"shell\""),
            (table => Tool(table, "dev", "show")["role"] = "agent", "role \"agent\""),
            (table => ((JsonObject)Tool(table, "dev", "show")["args"]![0]!)["type"] = "path", "the argument \"spec\""),
            (table => Tool(table, "dev", "show")["script"] = null, "names no script"),
            (table => Tool(table, "dev", "read_brief")["script"] = "tools/show.ps1", "runs no script"),
            (table => Tool(table, "dev", "touches")["name"] = "show", "the tool show is written twice"),
            (table => ((JsonObject)Tool(table, "dev", "read_item")["fills"]![0]!)["from"] = "anything", "source \"anything\""),
            (table => Tool(table, "dev", "run_tests")["lines"] = 0, "says how many"),
            (table => table["servers"]!["dev"]!["place"] = "anywhere", "place is not one of"),
            (table => ((JsonObject)Tool(table, "dev", "show")["args"]![2]!)["type"] = "text", "the argument lines_file names a file"),
            (table => Tool(table, "dev", "touches")["split"] = Tool(table, "dev", "lint_scripts")["split"]!.DeepClone(), "touches: a split is for a tool of the kind script whose one argument is of the type paths"),
            (table => Tool(table, "dev", "lint_scripts")["split"]!["extension"] = "ps1", "lint_scripts: a split names its extension"),
            (table => Tool(table, "dev", "lint_scripts")["split"]!["script"] = "tools/lint-scripts.ps1", "lint_scripts: a split names its extension (a full stop and letters) and a script of its own"),
            (table => Tool(table, "dev", "lint_scripts")["split"] = "tools/script-lint.ps1", "lint_scripts: its split is not an object"),
        };
        foreach (var (breakIt, says) in breaks)
        {
            var table = RealTable();
            breakIt(table);
            var read = ToolTable.Read(table.ToJsonString(), DevServer.Dev);
            Assert.Null(read.Server);
            Assert.Contains(says, read.Why, StringComparison.Ordinal);
        }

        var twice = ToolTable.Read("""{"servers":{"dev":{"name":"axdev","name":"again"}}}""", DevServer.Dev);
        Assert.Null(twice.Server);
        Assert.Contains("does not read as JSON", twice.Why, StringComparison.Ordinal);

        // A server on such a table lists nothing and answers every call with why.
        using var standIn = new StandIn(Root, "worktree");
        var broken = RealTable();
        Tool(broken, "dev", "show")["kind"] = "shell";
        standIn.MainFile("docs/axKit/dev-mcp.json", broken.ToJsonString());
        var server = new DevServer(DevServer.Dev, standIn.Path, "agent-standin", null, standIn.LogFile);
        var listed = JsonNode.Parse(server.Handle("""{"jsonrpc":"2.0","id":1,"method":"tools/list"}""")!)!["result"]!["tools"]!.AsArray();
        Assert.Empty(listed);
        var (text, isError) = StandIn.Call(server, "touches", new JsonObject { ["changed"] = true });
        Assert.True(isError);
        Assert.Contains("kind \"shell\"", text, StringComparison.Ordinal);
        Assert.Empty(standIn.Words("tools/touches.ps1"));
    }

    [Fact]
    public void A_tool_that_is_not_in_the_table_does_not_exist()
    {
        using var standIn = new StandIn(Root, "worktree");
        var server = new DevServer(DevServer.Dev, standIn.Path, "agent-standin", null, standIn.LogFile);
        foreach (var name in new[] { "commit", "push", "bring", "shell", "item_new" })
        {
            Assert.Equal(($"There is no tool {name} on the dev server: its tools are those of {ToolTable.RelativePath}.", true), StandIn.Call(server, name));
        }

        foreach (var script in StandIn.Scripts(Root))
        {
            Assert.Empty(standIn.Words(script));
        }
    }

    private static JsonObject Tool(JsonObject table, string server, string name) =>
        (JsonObject)table["servers"]![server]!["tools"]!.AsArray().First(tool => tool!["name"]!.GetValue<string>() == name)!;
}
