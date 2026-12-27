using System.Text.Json.Nodes;
using AxDevMcp;

namespace AxDevMcp.Tests;

/// <summary>
/// The coordinator server (docs/axKit/dev-mcp.md DM-6, DM-9.2): a bring, a commit and a push go through the very
/// scripts, their parameters as named arguments, and a script's refusal comes back word for word as an error, so that
/// no check of the scripts (the bring's hand-back record, the commit's item line, the push check) is passed by a tool.
/// The scripts are stand-ins (<see cref="StandIn"/>) in a stand-in main checkout.
/// </summary>
[Trait("Holds", "git")]
public sealed class CoordinatorServerTests
{
    [Fact]
    public void A_bring_a_commit_and_a_push_run_their_scripts_with_the_named_arguments()
    {
        using var standIn = new StandIn(SourceTexts.RepositoryRoot(), "main");
        standIn.File("body.txt", "The body.\n");
        var server = new DevServer(DevServer.Coordinator, standIn.Path, null, null, standIn.LogFile);

        Assert.False(StandIn.Call(server, "bring", new JsonObject { ["worktree"] = "agent-x", ["item"] = "the page of what a change touches" }).IsError);
        Assert.Equal(["-Worktree", "agent-x", "-Item", "the page of what a change touches"], standIn.Words("tools/bring.ps1"));

        var commit = new JsonObject
        {
            ["subject"] = "Say the length",
            ["body_file"] = "body.txt",
            ["test"] = new JsonArray("AxCalc", "AxKit"),
            ["pages"] = true,
            ["item"] = "history says its length",
        };
        Assert.False(StandIn.Call(server, "commit", commit).IsError);
        Assert.Equal(["-Subject", "Say the length", "-BodyFile", "body.txt", "-Test", "AxCalc,AxKit", "-Pages", "-Item", "history says its length"], standIn.Words("tools/commit.ps1"));

        Assert.False(StandIn.Call(server, "push", new JsonObject { ["minutes"] = 30 }).IsError);
        Assert.Equal(["-Minutes", "30"], standIn.Words("tools/push-and-watch.ps1"));
    }

    /// <summary>DM-2.3, DM-4.4: a commit's body file may be under the outputs folder %TEMP%\axkit-work, where body files live, and nowhere else outside the checkout.</summary>
    [Fact]
    public void A_commits_body_file_may_be_under_the_outputs_folder_and_nowhere_else_outside()
    {
        using var standIn = new StandIn(SourceTexts.RepositoryRoot(), "main");
        var server = new DevServer(DevServer.Coordinator, standIn.Path, null, null, standIn.LogFile);
        var outputs = Path.GetFullPath(Environment.ExpandEnvironmentVariables(@"%TEMP%\axkit-work"));
        Directory.CreateDirectory(outputs);
        var body = Path.Combine(outputs, "axdevmcp-test-body-" + Guid.NewGuid().ToString("N") + ".txt");
        File.WriteAllText(body, "The body.\n");
        try
        {
            Assert.False(StandIn.Call(server, "commit", new JsonObject { ["subject"] = "Say the length", ["body_file"] = body }).IsError);
            Assert.Equal(["-Subject", "Say the length", "-BodyFile", body], standIn.Words("tools/commit.ps1"));

            var beside = Path.Combine(Path.GetDirectoryName(standIn.Path)!, "body-beside.txt");
            File.WriteAllText(beside, "Elsewhere.\n");
            var climbing = Path.Combine(outputs, "..", Path.GetFileName(Path.GetDirectoryName(standIn.Path)!), "body-beside.txt");
            foreach (var path in new[] { beside, climbing })
            {
                var (text, isError) = StandIn.Call(server, "commit", new JsonObject { ["subject"] = "x", ["body_file"] = path });
                Assert.True(isError, text);
                Assert.Contains("is outside the working folder", text, StringComparison.Ordinal);
            }

            // The outside folder is a closed list: a table that names another offers nothing.
            var table = (JsonObject)JsonNode.Parse(File.ReadAllText(Path.Combine(standIn.Main, "docs", "axKit", "dev-mcp.json")))!;
            var commit = table["servers"]!["coordinator"]!["tools"]!.AsArray().First(tool => tool!["name"]!.GetValue<string>() == "commit")!;
            ((JsonObject)commit["args"]!.AsArray().First(arg => arg!["name"]!.GetValue<string>() == "body_file")!)["outside"] = "%USERPROFILE%";
            var read = ToolTable.Read(table.ToJsonString(), DevServer.Coordinator);
            Assert.Null(read.Server);
            Assert.Contains("names the outside folder \"%USERPROFILE%\"", read.Why, StringComparison.Ordinal);
        }
        finally
        {
            File.Delete(body);
        }
    }

    [Fact]
    public void A_scripts_refusal_comes_back_word_for_word_as_an_error()
    {
        using var standIn = new StandIn(SourceTexts.RepositoryRoot(), "main");
        var server = new DevServer(DevServer.Coordinator, standIn.Path, null, null, standIn.LogFile);
        var refusals = new (string Tool, string Script, JsonObject Arguments, string Line)[]
        {
            ("bring", "tools/bring.ps1", new JsonObject { ["worktree"] = "agent-x" }, "bring: refused: the hand-back record of agent-x is not ok (tools\\hand-back.ps1 first)."),
            ("commit", "tools/commit.ps1", new JsonObject { ["subject"] = "Say the length" }, "commit: refused: the message names no item (Item:, Item done: or Item: none)."),
            ("push", "tools/push-and-watch.ps1", new JsonObject(), "push-and-watch: the push check refused the push: 2 quick checks failed."),
        };
        foreach (var (tool, script, arguments, line) in refusals)
        {
            standIn.Answer(script, 1, line, "  second line, kept as it is");
            Assert.Equal((line + "\n  second line, kept as it is\nExit code: 1.", true), StandIn.Call(server, tool, arguments));
        }
    }

    [Fact]
    public void The_list_the_units_and_the_proposals_are_written_through_their_scripts_forms()
    {
        using var standIn = new StandIn(SourceTexts.RepositoryRoot(), "main");
        var server = new DevServer(DevServer.Coordinator, standIn.Path, null, null, standIn.LogFile);
        var calls = new (string Tool, string Script, JsonObject Arguments, string[] Words)[]
        {
            ("item_new", "tools/item.ps1", new JsonObject { ["title"] = "axCalc: the history says its length", ["app"] = "axCalc", ["priority"] = "Low", ["where"] = "docs/axCalc/SPEC.md AC-5", ["notes"] = "Small." },
                ["new", "-Title", "axCalc: the history says its length", "-App", "axCalc", "-Priority", "Low", "-Where", "docs/axCalc/SPEC.md AC-5", "-Notes", "Small."]),
            ("item_note", "tools/item.ps1", new JsonObject { ["name"] = "history says its length", ["text"] = "Decided." }, ["note", "-Name", "history says its length", "-Text", "Decided."]),
            ("item_done", "tools/item.ps1", new JsonObject { ["name"] = "history says its length", ["outcome"] = "Built" }, ["done", "-Name", "history says its length", "-Outcome", "Built"]),
            ("ask", "tools/item.ps1", new JsonObject { ["text"] = "Copy the proposed settings." }, ["ask", "-Text", "Copy the proposed settings."]),
            ("assign_status", "tools/assign.ps1", new JsonObject(), ["-Status"]),
            ("assign_release", "tools/assign.ps1", new JsonObject { ["unit"] = "u22" }, ["-Release", "-Unit", "u22"]),
            ("assign_expire", "tools/assign.ps1", new JsonObject(), ["-Expire"]),
            ("assign_refuse", "tools/assign.ps1", new JsonObject { ["unit"] = "u22", ["why"] = "its tests do not run" }, ["-Refuse", "-Unit", "u22", "-Why", "its tests do not run"]),
            ("proposals", "tools/proposals.ps1", new JsonObject { ["apply"] = "dev-mcp" }, ["apply", "dev-mcp"]),
        };
        foreach (var (tool, script, arguments, words) in calls)
        {
            var (text, isError) = StandIn.Call(server, tool, arguments);
            Assert.False(isError, $"{tool}: {text}");
            Assert.Equal(words, standIn.Words(script));
        }
    }
}
