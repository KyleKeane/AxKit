using System.Text.Json;
using System.Text.Json.Nodes;
using AxKit.Core;

namespace AxDevMcp;

/// <summary>An argument a client gives a tool (docs/axKit/dev-mcp.md DM-2.3).</summary>
public sealed record ToolArg(string Name, string Type, bool Required, string Parameter, string Description, string? Under, string? Outside = null);

/// <summary>A value of the server's own a tool is given (DM-2.1): the parameter and where its value comes from.</summary>
public sealed record ToolFill(string Parameter, string From);

/// <summary>
/// A second script of a tool whose one argument is a list of paths (DM-2.1): the paths that end in
/// <paramref name="Extension"/> are not given to the tool's script, and this script runs with its fixed words alone
/// (lint_scripts: a tools/*.ps1 path runs tools/script-lint.ps1, which reads every script of the worktree).
/// </summary>
public sealed record ToolSplit(string Extension, string Script, IReadOnlyList<string> Fixed);

/// <summary>One tool of a server, as the table writes it (DM-2.1).</summary>
public sealed record DevTool(
    string Name,
    string Description,
    string Role,
    string Kind,
    string? Script,
    IReadOnlyList<string> Fixed,
    IReadOnlyList<ToolFill> Fills,
    IReadOnlyList<ToolArg> Args,
    int LastLines,
    ToolSplit? Split = null);

/// <summary>One server of the table: its name in a configuration, the place it runs in, its words at initialize, its tools.</summary>
public sealed record ServerTable(string Name, string Place, string Instructions, IReadOnlyList<DevTool> Tools);

/// <summary>What reading the table gave: the server's part, or why there is none (DM-2.5).</summary>
public sealed record TableRead(ServerTable? Server, string? Why);

/// <summary>
/// The table docs/axKit/dev-mcp.json read for one server (DM-2): every field checked against its closed list, so that a
/// table that breaks its form offers no tool and says why, rather than a server that runs half of it.
/// </summary>
public static class ToolTable
{
    /// <summary>The table's path from the repository's top.</summary>
    public const string RelativePath = "docs/axKit/dev-mcp.json";

    /// <summary>The kinds of tool (DM-2.2).</summary>
    public static readonly IReadOnlyList<string> Kinds = ["script", "assignment", "brief", "report"];

    /// <summary>The types of argument (DM-2.3).</summary>
    public static readonly IReadOnlyList<string> Types = ["text", "number", "switch", "list", "joined", "file", "paths"];

    /// <summary>The folders outside the working folder a file argument may name (DM-2.3, DM-4.4), each resolved from the environment.</summary>
    public static readonly IReadOnlyList<string> OutsideFolders = [@"%TEMP%\axkit-work"];

    /// <summary>The types of an argument that names a file, held inside the working folder (DM-2.3, DM-4.4).</summary>
    public static readonly IReadOnlyList<string> PathTypes = ["file", "paths"];

    /// <summary>Whether an argument's name says it names a file (a name that ends in file, path or paths), so that its type must be one of <see cref="PathTypes"/>.</summary>
    public static bool NamesAFile(string argName) =>
        argName.EndsWith("file", StringComparison.Ordinal) || argName.EndsWith("path", StringComparison.Ordinal) || argName.EndsWith("paths", StringComparison.Ordinal);

    /// <summary>The server's own values a fill can take (DM-2.1).</summary>
    public static readonly IReadOnlyList<string> Sources = ["agent", "role", "worktree", "unit", "brief", "unitFile", "report", "item"];

    /// <summary>The roles' words, as docs/axKit/roles.json names them.</summary>
    public static readonly IReadOnlyList<string> Roles = ["owner", "coordinator", "builder", "writer", "reviewer", "surveyor"];

    /// <summary>The places a server runs in (DM-3).</summary>
    public static readonly IReadOnlyList<string> Places = ["worktree", "main"];

    /// <summary>The table of the repository at <paramref name="folder"/>, its part for <paramref name="server"/> ("dev" or "coordinator").</summary>
    public static TableRead Load(string folder, string server)
    {
        var path = Path.Combine(folder, RelativePath.Replace('/', Path.DirectorySeparatorChar));
        string text;
        try
        {
            text = File.ReadAllText(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new TableRead(null, $"The table {RelativePath} is not in {folder}: {ex.Message}");
        }

        return Read(text, server);
    }

    /// <summary>The table's text read for one server; every fault named, the first one said.</summary>
    public static TableRead Read(string text, string server)
    {
        JsonNode? root;
        try
        {
            root = JsonText.Parse(text);
        }
        catch (JsonException ex)
        {
            return new TableRead(null, $"The table {RelativePath} does not read as JSON: {JsonText.Why(text, ex)}");
        }

        if (root?["servers"]?[server] is not JsonObject part)
        {
            return new TableRead(null, $"The table {RelativePath} has no server {server}.");
        }

        var faults = new List<string>();
        var name = Text(part["name"]);
        var place = Text(part["place"]);
        var instructions = Text(part["instructions"]);
        if (name is null || instructions is null)
        {
            faults.Add($"the server {server} lacks its name or its instructions");
        }

        if (place is null || !Places.Contains(place))
        {
            faults.Add($"the server {server}'s place is not one of {string.Join(", ", Places)}");
        }

        var tools = new List<DevTool>();
        foreach (var node in part["tools"] as JsonArray ?? [])
        {
            if (node is JsonObject tool && ReadTool(tool, faults) is { } read)
            {
                if (tools.Any(other => other.Name == read.Name))
                {
                    faults.Add($"the tool {read.Name} is written twice");
                }

                tools.Add(read);
            }
            else if (node is not JsonObject)
            {
                faults.Add("a tool is not an object");
            }
        }

        if (tools.Count == 0)
        {
            faults.Add($"the server {server} has no tool");
        }

        return faults.Count > 0
            ? new TableRead(null, $"The table {RelativePath} breaks its form (docs/axKit/dev-mcp.md DM-2): {string.Join("; ", faults)}.")
            : new TableRead(new ServerTable(name!, place!, instructions!, tools), null);
    }

    private static DevTool? ReadTool(JsonObject tool, List<string> faults)
    {
        var name = Text(tool["name"]);
        if (name is null || name.Length == 0 || !name.All(c => c is (>= 'a' and <= 'z') or '_'))
        {
            faults.Add($"a tool's name \"{name}\" is not lower-case words with underscores");
            return null;
        }

        var start = faults.Count;
        var description = Text(tool["description"]);
        var role = Text(tool["role"]);
        var kind = Text(tool["kind"]);
        var script = Text(tool["script"]);
        if (description is null || description.Length == 0)
        {
            faults.Add($"{name} has no description");
        }

        if (role is null || !Roles.Contains(role))
        {
            faults.Add($"{name}'s role \"{role}\" is not one of the roles");
        }

        if (kind is null || !Kinds.Contains(kind))
        {
            faults.Add($"{name}'s kind \"{kind}\" is not one of {string.Join(", ", Kinds)}");
        }
        else if ((kind is "script" or "assignment") != (script is { Length: > 0 }))
        {
            faults.Add($"{name}: a tool of the kind {kind} {(script is null ? "names no script" : "runs no script")}");
        }

        var fixedWords = new List<string>();
        foreach (var word in tool["fixed"] as JsonArray ?? [])
        {
            fixedWords.Add(Text(word) ?? "");
        }

        var fills = new List<ToolFill>();
        foreach (var node in tool["fills"] as JsonArray ?? [])
        {
            var parameter = Text(node?["parameter"]);
            var from = Text(node?["from"]);
            if (parameter is not { Length: > 0 } || from is null || !Sources.Contains(from))
            {
                faults.Add($"{name}: a fill's parameter or source \"{from}\" is off the list");
                continue;
            }

            fills.Add(new ToolFill(parameter, from));
        }

        var args = new List<ToolArg>();
        foreach (var node in tool["args"] as JsonArray ?? [])
        {
            var argName = Text(node?["name"]);
            var type = Text(node?["type"]);
            var parameter = Text(node?["parameter"]);
            if (argName is not { Length: > 0 } || type is null || !Types.Contains(type) || parameter is null || node?["required"] is not JsonValue required || !required.TryGetValue<bool>(out var isRequired))
            {
                faults.Add($"{name}: the argument \"{argName}\" lacks its name, its parameter, whether it is required, or a type of {string.Join(", ", Types)}");
                continue;
            }

            if (args.Any(other => other.Name == argName))
            {
                faults.Add($"{name}: the argument {argName} is written twice");
            }

            if (type == "switch" && parameter.Length == 0)
            {
                faults.Add($"{name}: the switch {argName} has no parameter");
            }

            if (NamesAFile(argName) && !PathTypes.Contains(type))
            {
                faults.Add($"{name}: the argument {argName} names a file and is of the type {type}, not file or paths (DM-2.3)");
            }

            var outside = Text(node?["outside"]);
            if (outside is not null && (type != "file" || !OutsideFolders.Contains(outside)))
            {
                faults.Add($"{name}: the argument {argName} names the outside folder \"{outside}\", which is not a file's or not one of {string.Join(", ", OutsideFolders)} (DM-2.3)");
            }

            args.Add(new ToolArg(argName, type, isRequired, parameter, Text(node?["description"]) ?? "", Text(node?["under"]), outside));
        }

        ToolSplit? split = null;
        if (tool["split"] is JsonObject splitNode)
        {
            var extension = Text(splitNode["extension"]);
            var splitScript = Text(splitNode["script"]);
            var splitFixed = new List<string>();
            foreach (var word in splitNode["fixed"] as JsonArray ?? [])
            {
                splitFixed.Add(Text(word) ?? "");
            }

            if (kind != "script" || args.Count != 1 || args[0].Type != "paths")
            {
                faults.Add($"{name}: a split is for a tool of the kind script whose one argument is of the type paths");
            }
            else if (extension is not { Length: > 1 } || extension[0] != '.' || splitScript is not { Length: > 0 } || splitScript == script)
            {
                faults.Add($"{name}: a split names its extension (a full stop and letters) and a script of its own");
            }
            else
            {
                split = new ToolSplit(extension, splitScript, splitFixed);
            }
        }
        else if (tool["split"] is not null)
        {
            faults.Add($"{name}: its split is not an object");
        }

        var output = Text(tool["output"]);
        var lastLines = 0;
        if (output == "last")
        {
            if (tool["lines"] is not JsonValue lines || !lines.TryGetValue<int>(out lastLines) || lastLines < 1)
            {
                faults.Add($"{name}: an output of its last lines says how many (lines)");
            }
        }
        else if (output != "whole")
        {
            faults.Add($"{name}'s output \"{output}\" is not whole or last");
        }

        return faults.Count > start ? null : new DevTool(name, description!, role!, kind!, script, fixedWords, fills, args, lastLines, split);
    }

    private static string? Text(JsonNode? node) => node is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;
}
