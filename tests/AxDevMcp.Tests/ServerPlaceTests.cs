using System.Text.Json.Nodes;
using AxDevMcp;
using AxKit.Core;

namespace AxDevMcp.Tests;

/// <summary>
/// Where each server answers (docs/axKit/dev-mcp.md DM-3, DM-6.2, DM-7, DM-9.3): the development server refuses every
/// call in the main checkout and the coordinator server every call outside it, before any script runs; and no
/// configuration tools/contributor.ps1 writes, nor the repository's own, names the coordinator server, so that an agent
/// never reaches the bring, the commit, the push or the list.
/// </summary>
[Trait("Holds", "assistant")]
public sealed class ServerPlaceTests
{
    private static ServerTable Table(string server) =>
        ToolTable.Load(SourceTexts.RepositoryRoot(), server).Server ?? throw new InvalidOperationException("The real table does not read.");

    /// <summary>Arguments that pass each tool's own checks, so that only the place can refuse the call.</summary>
    private static JsonObject Passing(DevTool tool)
    {
        var arguments = new JsonObject();
        foreach (var arg in tool.Args.Where(arg => arg.Required))
        {
            arguments[arg.Name] = arg.Type switch
            {
                "list" or "joined" or "paths" => new JsonArray("word"),
                "number" => 1,
                "switch" => true,
                "file" => "docs/axKit/dev-mcp.json",
                _ => "word",
            };
        }

        return arguments;
    }

    [Fact]
    public void The_development_server_refuses_every_call_in_the_main_checkout()
    {
        using var standIn = new StandIn(SourceTexts.RepositoryRoot(), "main");
        var server = new DevServer(DevServer.Dev, standIn.Path, "agent-standin", null, standIn.LogFile);
        foreach (var tool in Table(DevServer.Dev).Tools)
        {
            Assert.Equal((DevServer.NotInWorktree(standIn.Path), true), StandIn.Call(server, tool.Name, Passing(tool)));
        }

        foreach (var script in StandIn.Scripts(SourceTexts.RepositoryRoot()))
        {
            Assert.Empty(standIn.Words(script));
        }

        var answers = StandIn.OverStandardInput(standIn.Path, standIn.LogFile, DevServer.Dev, "agent-standin", [StandIn.CallLine(1, "touches", new JsonObject { ["changed"] = true })]);
        Assert.Equal((DevServer.NotInWorktree(standIn.Path), true), StandIn.Read(Assert.Single(answers)));
        Assert.Empty(standIn.Words("tools/touches.ps1"));
    }

    [Fact]
    public void The_coordinator_server_refuses_every_call_outside_the_main_checkout()
    {
        foreach (var place in new[] { "worktree", "none" })
        {
            using var standIn = new StandIn(SourceTexts.RepositoryRoot(), place);
            var server = new DevServer(DevServer.Coordinator, standIn.Path, null, null, standIn.LogFile);
            var expected = place == "none" ? DevServer.NoRepository(standIn.Path) : DevServer.NotInMain(standIn.Path);
            foreach (var tool in Table(DevServer.Coordinator).Tools)
            {
                Assert.Equal((expected, true), StandIn.Call(server, tool.Name, Passing(tool)));
            }

            var development = new DevServer(DevServer.Dev, standIn.Path, "agent-standin", null, standIn.LogFile);
            if (place == "none")
            {
                Assert.Equal((DevServer.NoRepository(standIn.Path), true), StandIn.Call(development, "touches", new JsonObject { ["changed"] = true }));
            }

            foreach (var script in StandIn.Scripts(SourceTexts.RepositoryRoot()))
            {
                Assert.Empty(standIn.Words(script));
            }
        }
    }

    [Fact]
    public void No_configuration_the_contributor_script_writes_names_the_coordinator_server()
    {
        var root = SourceTexts.RepositoryRoot();
        var development = Table(DevServer.Dev).Name;
        var coordinator = Table(DevServer.Coordinator).Name;
        Assert.NotEqual(development, coordinator);
        using var standIn = new StandIn(SourceTexts.RepositoryRoot(), "worktree");
        var prompt = standIn.File("prompt.md", "Take your unit.\n");
        foreach (var (model, role) in new[] { ("sonnet", "builder"), ("opus", "writer") })
        {
            var configFolder = Path.Combine(standIn.Path, "config-" + model);
            var result = ScriptRun.Run(root, Path.Combine(root, "tools", "contributor.ps1"),
                ["-Worktree", standIn.Path, "-Model", model, "-Agent", "agent-" + model, "-Role", role, "-Prompt", prompt, "-Out", Path.Combine(standIn.Path, "out.txt"), "-ConfigFolder", configFolder, "-Print"]);
            var said = string.Join("\n", result.Output.Concat(result.Errors));
            Assert.True(result.ExitCode == 0, said);

            var files = Directory.GetFiles(configFolder);
            var text = File.ReadAllText(Assert.Single(files));
            Assert.DoesNotContain(coordinator, text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(DevServer.Coordinator, text, StringComparison.OrdinalIgnoreCase);
            var servers = JsonText.Parse(text)!["mcpServers"]!.AsObject();
            var (name, entry) = Assert.Single(servers);
            Assert.Equal(development, name);
            Assert.Equal([DevServer.Dev], entry!["args"]!.AsArray().Select(word => word!.GetValue<string>()));
            Assert.EndsWith(Path.Combine("axkit-scratch", "axdevmcp-agent-" + model, "AxDevMcp.exe"), entry["command"]!.GetValue<string>(), StringComparison.Ordinal);
            Assert.Equal("agent-" + model, entry["env"]![DevServer.AgentVariable]!.GetValue<string>());
            Assert.Equal(role, entry["env"]![DevServer.RoleVariable]!.GetValue<string>());

            var command = Assert.Single(result.Output, line => line.StartsWith("command: claude ", StringComparison.Ordinal));
            Assert.Contains($" --model {model} ", command, StringComparison.Ordinal);
            Assert.Contains(" --strict-mcp-config ", command, StringComparison.Ordinal);
            Assert.Contains($" --allowedTools Read Edit Write Grep Glob mcp__{development}__* ", command, StringComparison.Ordinal);
            Assert.EndsWith(" --disallowedTools Bash PowerShell", command, StringComparison.Ordinal);
            Assert.DoesNotContain(coordinator, command, StringComparison.OrdinalIgnoreCase);
        }

        // The main checkout is refused, and nothing is written for it.
        using var main = new StandIn(SourceTexts.RepositoryRoot(), "main");
        var refusedFolder = Path.Combine(main.Path, "config");
        var refused = ScriptRun.Run(root, Path.Combine(root, "tools", "contributor.ps1"),
            ["-Worktree", main.Path, "-Model", "sonnet", "-Agent", "agent-main", "-Prompt", prompt, "-Out", Path.Combine(main.Path, "out.txt"), "-ConfigFolder", refusedFolder, "-Print"]);
        Assert.Equal(1, refused.ExitCode);
        Assert.False(Directory.Exists(refusedFolder));
    }

    [Fact]
    public void The_repositorys_own_configuration_names_no_coordinator_server()
    {
        var root = SourceTexts.RepositoryRoot();
        var coordinator = Table(DevServer.Coordinator).Name;
        var settings = Path.Combine(root, ".claude", "settings.json");
        Assert.True(File.Exists(settings), $"{settings} is not there, so nothing of the repository's configuration was read.");
        foreach (var path in new[] { settings, Path.Combine(root, ".mcp.json") })
        {
            if (File.Exists(path))
            {
                Assert.DoesNotContain(coordinator, ConfiguredServers(File.ReadAllText(path)), StringComparer.OrdinalIgnoreCase);
            }
        }

        // The guard's matcher may name the coordinator server's tools (mcp__axcoord__.*) without configuring it.
        var withMatcher = """{"hooks":{"PreToolUse":[{"matcher":"^(mcp__axcoord__.*)$"}]},"enabledMcpjsonServers":["axkit"]}""";
        Assert.DoesNotContain(coordinator, ConfiguredServers(withMatcher), StringComparer.OrdinalIgnoreCase);
        Assert.Contains(coordinator, ConfiguredServers("""{"mcpServers":{"axcoord":{"command":"x"}}}"""), StringComparer.OrdinalIgnoreCase);
        Assert.Contains(coordinator, ConfiguredServers("""{"enabledMcpjsonServers":["axcoord"]}"""), StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>The servers a configuration configures: the names under mcpServers and those of enabledMcpjsonServers.</summary>
    private static List<string> ConfiguredServers(string text)
    {
        var configuration = JsonText.Parse(text) as JsonObject ?? throw new InvalidOperationException("The configuration is not a JSON object.");
        var names = (configuration["mcpServers"] as JsonObject ?? []).Select(pair => pair.Key).ToList();
        names.AddRange((configuration["enabledMcpjsonServers"] as JsonArray ?? []).Select(name => name?.GetValue<string>() ?? ""));
        return names;
    }
}
