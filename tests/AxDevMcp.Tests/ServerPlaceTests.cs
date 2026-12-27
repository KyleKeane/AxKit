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

            var files = Directory.GetFiles(configFolder, "*.mcp.json");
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
            // The server and its scripts (hand-back.ps1's add-only check) see the contributor's mark.
            Assert.Equal("agent-" + model, entry["env"]!["AXKIT_CONTRIBUTOR"]!.GetValue<string>());

            var command = Assert.Single(result.Output, line => line.StartsWith("command: claude ", StringComparison.Ordinal));
            Assert.Contains($" --model {model} ", command, StringComparison.Ordinal);
            Assert.Contains(" --strict-mcp-config ", command, StringComparison.Ordinal);
            Assert.EndsWith($" --allowedTools mcp__{development}__*", command, StringComparison.Ordinal);
            Assert.Contains(" --tools Read,Edit,Write,Grep,Glob,ToolSearch ", command, StringComparison.Ordinal);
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

    /// <summary>
    /// A contributor's bounds (DM-7; the maintainer's decision of 2026-12-27): Claude Code starts in the mode that
    /// refuses what no rule allows, restricted (no settings of the user or the project, no tool that runs code), with a
    /// settings file beside the configuration that lets its own tools edit the worktree alone (never its .git or
    /// .claude) and read the worktree and the plan's priorities and builds alone, never a bare tool name, which would
    /// let it read or write anywhere, and the guard's hook from the main checkout; its built-in tools are an allow-list,
    /// the file tools and ToolSearch, so that no tool that runs a program, reaches the web, starts an agent or sends a
    /// notification is there, today's or one Claude Code adds later, and no deny list stands beside it; its environment holds Claude Code's tool time limit, past the
    /// longest hand-back, and the mark by which the guard tells a contributor.
    /// </summary>
    [Fact]
    public void A_contributor_writes_in_its_worktree_alone_and_reads_it_and_the_plan_alone()
    {
        var root = SourceTexts.RepositoryRoot();
        var development = Table(DevServer.Dev).Name;
        using var standIn = new StandIn(root, "worktree");
        var prompt = standIn.File("prompt.md", "Take your unit.\n");
        var plan = Path.Combine(standIn.Main, "management");
        var configFolder = Path.Combine(standIn.Path, "config");
        string[] Arguments(string folder, params string[] more) =>
            ["-Worktree", standIn.Path, "-Model", "sonnet", "-Agent", "agent-bounds", "-Prompt", prompt, "-Out", Path.Combine(standIn.Path, "out.txt"), "-ConfigFolder", folder, .. more, "-Print"];
        static string Rule(string path) => "//" + char.ToLowerInvariant(path[0]) + "/" + path[3..].TrimEnd('\\').Replace('\\', '/');

        var result = ScriptRun.Run(root, Path.Combine(root, "tools", "contributor.ps1"), Arguments(configFolder, "-Plan", plan));
        var byDefault = ScriptRun.Run(root, Path.Combine(root, "tools", "contributor.ps1"), Arguments(Path.Combine(standIn.Path, "config-default")));

        Assert.True(result.ExitCode == 0, string.Join("\n", result.Output.Concat(result.Errors)));
        var settingsPath = Assert.Single(Directory.GetFiles(configFolder, "*.settings.json"));
        Assert.Equal(Path.Combine(configFolder, "agent-bounds.settings.json"), settingsPath);
        var permissions = JsonText.Parse(File.ReadAllText(settingsPath))!["permissions"]!;
        var allow = permissions["allow"]!.AsArray().Select(rule => rule!.GetValue<string>()).ToList();
        var deny = permissions["deny"]!.AsArray().Select(rule => rule!.GetValue<string>()).ToList();
        var worktree = Rule(standIn.Path);
        var management = Rule(plan);
        Assert.Equal([$"Read({worktree}/**)", $"Edit({worktree}/**)", $"Read({management}/priorities/**)", $"Read({management}/builds/**)", $"mcp__{development}__*"], allow);
        var common = Assert.Single(ScriptRun.Git(root, ["rev-parse", "--path-format=absolute", "--git-common-dir"]).Output);
        var mainCheckout = Path.GetDirectoryName(Path.GetFullPath(common))!;
        var keys = Rule(Path.Combine(Path.GetDirectoryName(mainCheckout)!, "axkit-keys"));
        Assert.Equal([$"Edit({worktree}/.git)", $"Edit({worktree}/.git/**)", $"Edit({worktree}/.claude/**)", $"Edit({management}/**)", $"Read({management}/.process/**)", $"Read({keys}/**)"], deny);
        Assert.DoesNotContain(allow, rule => rule.StartsWith("Edit(", StringComparison.Ordinal) && !rule.StartsWith($"Edit({worktree}/", StringComparison.Ordinal));
        Assert.DoesNotContain(allow, rule => !rule.Contains('(', StringComparison.Ordinal) && !rule.StartsWith("mcp__", StringComparison.Ordinal));

        // The guard's one hook, the entry the maintainer installs, its script the main checkout's by its full path.
        var settings = JsonText.Parse(File.ReadAllText(settingsPath))!;
        var entry = JsonText.Parse(File.ReadAllText(Path.Combine(mainCheckout, "tools", "hooks", "claude-guard-settings.json")))!["hook"]!;
        var hook = Assert.Single(settings["hooks"]!["PreToolUse"]!.AsArray())!;
        Assert.Equal(entry["matcher"]!.GetValue<string>(), hook["matcher"]!.GetValue<string>());
        var hookCommand = Assert.Single(hook["hooks"]!.AsArray())!;
        Assert.Equal(Path.Combine(mainCheckout, "tools", "hooks", "claude-guard.ps1"), hookCommand["args"]!.AsArray()[^1]!.GetValue<string>());
        Assert.Equal("block", hookCommand["onFailure"]!.GetValue<string>());
        Assert.DoesNotContain("CLAUDE_PROJECT_DIR", settings.ToJsonString(), StringComparison.Ordinal);

        var command = Assert.Single(result.Output, line => line.StartsWith("command: claude ", StringComparison.Ordinal));
        Assert.Contains(" --permission-mode dontAsk --restricted ", command, StringComparison.Ordinal);
        Assert.Contains(" --settings ", command, StringComparison.Ordinal);
        Assert.Contains(settingsPath, command, StringComparison.Ordinal);
        Assert.Contains($" --add-dir {Path.Combine(plan, "priorities")} {Path.Combine(plan, "builds")} --tools ", command, StringComparison.Ordinal);
        Assert.DoesNotContain("--permission-mode auto", command, StringComparison.Ordinal);
        Assert.DoesNotContain("--setting-sources", command, StringComparison.Ordinal);
        Assert.DoesNotContain("--disallowedTools", command, StringComparison.Ordinal);
        var toolsAt = command.IndexOf(" --tools ", StringComparison.Ordinal) + " --tools ".Length;
        Assert.Equal("Read,Edit,Write,Grep,Glob,ToolSearch", command[toolsAt..command.IndexOf(" --mcp-config ", StringComparison.Ordinal)]);
        Assert.Single(command.Split(' '), word => word == "--tools");
        Assert.EndsWith($" --strict-mcp-config --allowedTools mcp__{development}__*", command, StringComparison.Ordinal);
        Assert.Equal("environment: MCP_TOOL_TIMEOUT=10800000 AXKIT_CONTRIBUTOR=agent-bounds AXDEV_ROLE=builder",
            Assert.Single(result.Output, line => line.StartsWith("environment: ", StringComparison.Ordinal)));

        // Without -Plan, the plan is the management repository beside the main checkout.
        Assert.True(byDefault.ExitCode == 0, string.Join("\n", byDefault.Output.Concat(byDefault.Errors)));
        Assert.Single(byDefault.Output, line => line.StartsWith("plan: ", StringComparison.Ordinal) && line.EndsWith(Path.DirectorySeparatorChar + "axkit-management", StringComparison.Ordinal));
    }

    /// <summary>
    /// The start itself (DM-7.1), with stand-ins for dotnet and claude first on the PATH and a temporary folder of the
    /// test's own: Claude Code is given the contributor's environment (the tool time limit, the mark, the role) and its
    /// words, and the environment of the shell that ran the script is as it was before.
    /// </summary>
    [Fact]
    public async Task The_start_gives_claude_its_environment_and_its_words_and_puts_the_environment_back()
    {
        var root = SourceTexts.RepositoryRoot();
        using var standIn = new StandIn(root, "worktree");
        var place = Path.GetDirectoryName(standIn.Path)!;
        var bin = Path.Combine(place, "stand-in-bin");
        var temp = Path.Combine(place, "stand-in-temp");
        Directory.CreateDirectory(bin);
        File.WriteAllText(Path.Combine(bin, "claude.cmd"), "@echo off\r\nset > \"%~dp0env.txt\"\r\necho %* > \"%~dp0words.txt\"\r\n");
        File.WriteAllText(Path.Combine(bin, "dotnet.cmd"), "@echo off\r\nexit /b 0\r\n");
        var server = Path.Combine(temp, "axkit-scratch", "axdevmcp-agent-start", "AxDevMcp.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(server)!);
        File.WriteAllText(server, "a stand-in");
        var prompt = standIn.File("prompt.md", "Take your unit.\n");
        var config = Path.Combine(place, "config");
        var script = Path.Combine(root, "tools", "contributor.ps1");
        var command = "$env:AXKIT_CONTRIBUTOR = 'before'; $env:MCP_TOOL_TIMEOUT = $null; "
            + $"& '{script}' -Worktree '{standIn.Path}' -Model sonnet -Agent agent-start -Prompt '{prompt}' -Out '{Path.Combine(place, "out.txt")}' -ConfigFolder '{config}' -Plan '{Path.Combine(place, "management")}'; "
            + "'after: [' + $env:AXKIT_CONTRIBUTOR + '] [' + $env:MCP_TOOL_TIMEOUT + '] [' + $env:AXDEV_ROLE + '] exit ' + $LASTEXITCODE";
        var start = new System.Diagnostics.ProcessStartInfo(ScriptRun.PowerShell)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            WorkingDirectory = root,
        };
        foreach (var word in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-Command", command })
        {
            start.ArgumentList.Add(word);
        }

        start.Environment["PATH"] = bin + Path.PathSeparator + Environment.GetEnvironmentVariable("PATH");
        start.Environment["TEMP"] = temp;
        start.Environment["TMP"] = temp;
        start.Environment.Remove("AXDEV_ROLE");

        // Outside call, program, Windows PowerShell: tools/contributor.ps1 with stand-ins for dotnet and claude, in the test's folders.
        using var process = System.Diagnostics.Process.Start(start)!;
        var said = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        Assert.True(process.WaitForExit(120_000), "tools/contributor.ps1 did not end");
        var output = await said + await errors;
        var environmentFile = Path.Combine(bin, "env.txt");
        var wordsFile = Path.Combine(bin, "words.txt");
        for (var wait = 0; wait < 600 && !(File.Exists(environmentFile) && File.Exists(wordsFile)); wait++)
        {
            await Task.Delay(100);
        }

        Assert.Contains("started: process ", output, StringComparison.Ordinal);
        Assert.Contains("after: [before] [] [] exit 0", output, StringComparison.Ordinal);
        var environment = File.ReadAllLines(environmentFile);
        Assert.Contains("MCP_TOOL_TIMEOUT=10800000", environment);
        Assert.Contains("AXKIT_CONTRIBUTOR=agent-start", environment);
        Assert.Contains("AXDEV_ROLE=builder", environment);
        Assert.DoesNotContain("AXKIT_CONTRIBUTOR=before", environment);
        var words = File.ReadAllText(wordsFile);
        Assert.Contains("--permission-mode dontAsk --restricted --settings ", words, StringComparison.Ordinal);
        Assert.Contains(Path.Combine(config, "agent-start.settings.json"), words, StringComparison.Ordinal);
        Assert.Contains(" --tools Read,Edit,Write,Grep,Glob,ToolSearch ", words, StringComparison.Ordinal);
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
