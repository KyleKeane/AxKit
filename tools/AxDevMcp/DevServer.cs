using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using AxKit.Core;
using AxKit.Core.Mcp;

namespace AxDevMcp;

/// <summary>The unit a contributor took (docs/axKit/dev-mcp.md DM-5.1), as tools/assign.ps1's line named it, with the unit file's item.</summary>
public sealed record Assignment(string Unit, string Brief, string UnitFile, string Report, string TakenAt, string? Item);

/// <summary>
/// One of the two servers of the development MCP (docs/axKit/dev-mcp.md): the table's tools for its kind, each call
/// held to the server's place (DM-3) and to the table's arguments (DM-4.2), then run as its script (DM-4.1), or the
/// brief read or the report written (DM-5.2, DM-5.9). The protocol is AxKit.Core's <see cref="McpProtocol"/>; only
/// <c>initialize</c> is answered here, with this server's own name and words in place of axKit Tools'.
/// </summary>
public sealed class DevServer
{
    /// <summary>The kind of the development server, its one argument.</summary>
    public const string Dev = "dev";

    /// <summary>The kind of the coordinator server, its one argument.</summary>
    public const string Coordinator = "coordinator";

    /// <summary>The variable of the server's start that holds the contributor's id (DM-5.1), written by tools/contributor.ps1.</summary>
    public const string AgentVariable = "AXDEV_AGENT";

    /// <summary>The variable of the server's start that holds the contributor's role, builder when it is not set.</summary>
    public const string RoleVariable = "AXDEV_ROLE";

    /// <summary>What a tool that needs the unit says before one is taken (DM-5.11).</summary>
    public const string NoUnit = "Take a unit first: next_assignment.";

    /// <summary>What next_assignment says when the server was started without its contributor's id.</summary>
    public const string NoAgent = "This server was started without its contributor's id (the variable AXDEV_AGENT, which tools/contributor.ps1 writes): no unit can be taken.";

    /// <summary>
    /// What a call the client cancelled gives, for the usage log and a caller in the process alone: the client is sent no
    /// answer for it (DM-4.3).
    /// </summary>
    public const string Cancelled = "The client cancelled the call: its script was stopped, and no answer is sent.";

    private readonly string _kind;
    private readonly string _folder;
    private readonly string? _agent;
    private readonly string _role;
    private readonly TableRead _table;
    private readonly McpProtocol _protocol;
    private readonly string _usageLog;
    private Assignment? _assignment;
    private int? _lastExit;
    private bool _lastStopped;

    // The calls between the reader of the requests and the one worker that answers them (Serve): the ids of the
    // requests waiting their turn, those the client cancelled before their turn, and the call being answered.
    private readonly object _gate = new();
    private readonly HashSet<string> _waitingIds = [];
    private readonly HashSet<string> _cancelledIds = [];
    private RunningCall? _running;

    /// <summary>The most time between two progress notices while a script runs (DM-4.3); the tests give a shorter one.</summary>
    public TimeSpan NoticeEvery { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>The least time between two progress notices that each say a new line of the script's output (DM-4.3).</summary>
    public TimeSpan LineNoticeAfter { get; init; } = TimeSpan.FromSeconds(5);

    /// <summary>
    /// A server of <paramref name="kind"/> in <paramref name="folder"/>, its table read at once from the main checkout
    /// of that repository (DM-3.1), each call counted in <paramref name="usageLog"/> (DM-11; <see cref="UsageLog.DefaultPath"/>
    /// is the real one).
    /// </summary>
    public DevServer(string kind, string folder, string? agent, string? role, string usageLog)
    {
        _kind = kind;
        _folder = Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar);
        _agent = agent is { Length: > 0 } ? agent : null;
        _role = role is { Length: > 0 } ? role : "builder";
        _usageLog = usageLog;
        _table = MainCheckoutOf(_folder) is { } checkout
            ? ToolTable.Load(checkout, kind)
            : new TableRead(null, $"The main checkout of {_folder} is not found (DM-3.1), so the table {ToolTable.RelativePath} is not read.");
        _protocol = new McpProtocol(Tools, Call);
    }

    /// <summary>
    /// The main checkout of a repository's top (DM-3.1): the folder itself when its .git is a folder; for a worktree,
    /// the folder that holds the git folder its .git file names ("gitdir: &lt;checkout&gt;/.git/worktrees/&lt;name&gt;");
    /// null when neither reads.
    /// </summary>
    public static string? MainCheckoutOf(string folder)
    {
        var git = Path.Combine(folder, ".git");
        if (Directory.Exists(git))
        {
            return Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar);
        }

        try
        {
            var line = File.Exists(git) ? File.ReadLines(git).FirstOrDefault() ?? "" : "";
            if (!line.StartsWith("gitdir:", StringComparison.Ordinal))
            {
                return null;
            }

            var gitDir = Path.GetFullPath(Path.Combine(folder, line["gitdir:".Length..].Trim()));
            for (var at = new DirectoryInfo(gitDir); at is not null; at = at.Parent)
            {
                if (at.Name.Equals(".git", StringComparison.OrdinalIgnoreCase))
                {
                    return at.Parent?.FullName;
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return null;
        }

        return null;
    }

    /// <summary>The unit taken, or null.</summary>
    public Assignment? Taken => _assignment;

    /// <summary>The words of the development server in the main checkout (DM-3.3).</summary>
    public static string NotInWorktree(string folder) => $"The development server works in a builder's worktree, and {folder} is the main checkout: no call runs here.";

    /// <summary>The words of the coordinator server outside the main checkout (DM-3.3).</summary>
    public static string NotInMain(string folder) => $"The coordinator server works in the main checkout alone, and {folder} is not it: no call runs here.";

    /// <summary>The words of a server in a folder that is no repository's top (DM-3.2).</summary>
    public static string NoRepository(string folder) => $"{folder} is not the top of a repository (it has no .git): no call runs here.";

    /// <summary>
    /// The place of a folder (DM-3.2): "main" when its .git is a folder, "worktree" when it is a file (git's mark of a
    /// linked worktree), "none" when there is no .git.
    /// </summary>
    public static string PlaceOf(string folder)
    {
        var git = Path.Combine(folder, ".git");
        return Directory.Exists(git) ? "main" : File.Exists(git) ? "worktree" : "none";
    }

    /// <summary>
    /// Reads requests from <paramref name="input"/> line by line and writes each answer on a line of
    /// <paramref name="output"/>, until the input ends and every request read is answered (DM-4.3). The requests are
    /// answered one at a time, in order, by one worker, while this thread goes on reading: a
    /// <c>notifications/cancelled</c> is acted on at once (the running call's script stopped, or a waiting request
    /// dropped), and a <c>ping</c> is answered at once. Answers and progress notices go out through one writer, under
    /// one lock, each a whole line.
    /// </summary>
    public void Serve(TextReader input, TextWriter output)
    {
        var writing = new object();
        void Send(string line)
        {
            lock (writing)
            {
                output.Write(line + "\n");
                output.Flush();
            }
        }

        using var waiting = new BlockingCollection<string>();
        var worker = new Thread(() =>
        {
            foreach (var line in waiting.GetConsumingEnumerable())
            {
                Work(line, Send);
            }
        })
        {
            IsBackground = true,
            Name = "AxDevMcp calls",
        };
        worker.Start();
        while (input.ReadLine() is { } line)
        {
            if (line.Trim().Length == 0)
            {
                continue;
            }

            if (!AtOnce(line, Send))
            {
                waiting.Add(line);
            }
        }

        waiting.CompleteAdding();
        worker.Join();
    }

    /// <summary>
    /// What the reader does with a line itself, true when it did: a cancel acted on, a ping answered. Any other request
    /// is noted as waiting (so that a cancel can drop it before its turn) and handed to the worker.
    /// </summary>
    private bool AtOnce(string line, Action<string> send)
    {
        var request = Parsed(line);
        var method = request is null ? null : McpProtocol.Text(request["method"]);
        if (method == "notifications/cancelled")
        {
            Cancel((request!["params"] as JsonObject)?["requestId"]);
            return true;
        }

        if (method == "ping" && request!["id"] is not null)
        {
            if (_protocol.Handle(line) is { } answer)
            {
                send(answer);
            }

            return true;
        }

        if (request?["id"] is { } id)
        {
            lock (_gate)
            {
                _waitingIds.Add(id.ToJsonString());
            }
        }

        return false;
    }

    /// <summary>
    /// The client's cancel of a request (MCP's <c>notifications/cancelled</c>): the running call is sent no answer and no
    /// more notices, and on the development server its script is stopped with its process tree (<see cref="RunTool"/>);
    /// a request still waiting its turn is dropped unanswered; any other id (a call already answered, one never made)
    /// changes nothing.
    /// </summary>
    private void Cancel(JsonNode? requestId)
    {
        if (requestId is null)
        {
            return;
        }

        var key = requestId.ToJsonString();
        lock (_gate)
        {
            if (_running is { } running && running.Id == key)
            {
                running.Stop.Cancel();
            }
            else if (_waitingIds.Remove(key))
            {
                _cancelledIds.Add(key);
            }
        }
    }

    /// <summary>
    /// The worker's turn for one request: answered and sent, unless the client cancelled it before or while it ran. A
    /// tool's call cancelled before its turn is dropped unanswered, and its usage line says so (DM-11.1).
    /// </summary>
    private void Work(string line, Action<string> send)
    {
        var request = Parsed(line);
        var key = request?["id"]?.ToJsonString();
        using var call = new RunningCall(key, ProgressToken(request), send);
        var dropped = false;
        lock (_gate)
        {
            if (key is not null)
            {
                _waitingIds.Remove(key);
                dropped = _cancelledIds.Remove(key);
            }

            if (!dropped)
            {
                _running = call;
            }
        }

        if (dropped)
        {
            if (McpProtocol.Text(request!["method"]) == "tools/call")
            {
                var tool = McpProtocol.Text((request["params"] as JsonObject)?["name"]) ?? "";
                UsageLog.Write(_usageLog, _kind, tool, _agent, _assignment?.Unit, 0, null, false, cancelled: false, dropped: true);
            }

            return;
        }

        string? answer;
        try
        {
            answer = Handle(line);
        }
        finally
        {
            lock (_gate)
            {
                _running = null;
            }
        }

        if (answer is not null && !call.Stop.IsCancellationRequested)
        {
            send(answer);
        }
    }

    /// <summary>
    /// The progress token of a <c>tools/call</c> request (<c>params._meta.progressToken</c>, a text or a whole number as
    /// MCP gives it), or null: a request without one is sent no notice (DM-4.3).
    /// </summary>
    public static JsonNode? ProgressToken(JsonObject? request)
    {
        if (request is null || McpProtocol.Text(request["method"]) != "tools/call")
        {
            return null;
        }

        var token = ((request["params"] as JsonObject)?["_meta"] as JsonObject)?["progressToken"];
        return token is JsonValue value && (value.TryGetValue<string>(out _) || value.TryGetValue<long>(out _)) ? value.DeepClone() : null;
    }

    private static JsonObject? Parsed(string line)
    {
        try
        {
            return JsonNode.Parse(line) as JsonObject;
        }
        catch (JsonException)
        {
            // The protocol answers a line that does not read.
            return null;
        }
    }

    /// <summary>The request the worker is answering: its id as JSON, its progress token, the writer and the cancel that stops its script.</summary>
    private sealed class RunningCall(string? id, JsonNode? token, Action<string> send) : IDisposable
    {
        public string? Id { get; } = id;

        public JsonNode? Token { get; } = token;

        public Action<string> Send { get; } = send;

        public CancellationTokenSource Stop { get; } = new();

        public void Dispose() => Stop.Dispose();
    }

    /// <summary>One request's line, its answer's line, or null for a notification.</summary>
    public string? Handle(string line)
    {
        JsonObject? request = null;
        try
        {
            request = JsonNode.Parse(line) as JsonObject;
        }
        catch (JsonException)
        {
            // The protocol answers a line that does not read.
        }

        if (request is not null && request["id"] is { } id && McpProtocol.Text(request["method"]) == "initialize")
        {
            return Initialize(id.DeepClone(), request["params"] as JsonObject ?? []);
        }

        return _protocol.Handle(line);
    }

    private string Initialize(JsonNode id, JsonObject parameters)
    {
        var asked = McpProtocol.Text(parameters["protocolVersion"]);
        var result = new JsonObject
        {
            ["protocolVersion"] = asked is not null && McpProtocol.Versions.Contains(asked) ? asked : McpProtocol.Versions[0],
            ["capabilities"] = new JsonObject { ["tools"] = new JsonObject { ["listChanged"] = false } },
            ["serverInfo"] = new JsonObject { ["name"] = _table.Server?.Name ?? "axdev-" + _kind, ["version"] = BundleInfo.Version },
            ["instructions"] = _table.Server?.Instructions ?? _table.Why,
        };
        return new JsonObject { ["jsonrpc"] = "2.0", ["id"] = id, ["result"] = result }.ToJsonString();
    }

    private IReadOnlyList<McpTool> Tools() =>
        _table.Server is { } server ? [.. server.Tools.Select(tool => new McpTool(tool.Name, tool.Description, Schema(tool)))] : [];

    /// <summary>A tool's arguments as the JSON schema a client reads (DM-2.3).</summary>
    public static JsonObject Schema(DevTool tool)
    {
        var properties = new JsonObject();
        foreach (var arg in tool.Args)
        {
            JsonObject property = arg.Type switch
            {
                "number" => new JsonObject { ["type"] = "integer", ["minimum"] = 0 },
                "switch" => new JsonObject { ["type"] = "boolean" },
                "list" or "joined" or "paths" => new JsonObject { ["type"] = "array", ["items"] = new JsonObject { ["type"] = "string" } },
                _ => new JsonObject { ["type"] = "string" },
            };
            property["description"] = arg.Description;
            properties[arg.Name] = property;
        }

        return new JsonObject
        {
            ["type"] = "object",
            ["properties"] = properties,
            ["required"] = new JsonArray([.. tool.Args.Where(arg => arg.Required).Select(arg => (JsonNode)JsonValue.Create(arg.Name))]),
            ["additionalProperties"] = false,
        };
    }

    /// <summary>One tool's call, counted in the usage log whatever it answers, a script the client's cancel stopped marked so (DM-11.1).</summary>
    public McpResult Call(string name, JsonObject arguments)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        _lastExit = null;
        _lastStopped = false;
        var result = CallTool(name, arguments);
        UsageLog.Write(_usageLog, _kind, name, _agent, _assignment?.Unit, watch.ElapsedMilliseconds, _lastExit, result.IsError, cancelled: _lastStopped, dropped: false);
        return result;
    }

    /// <summary>One tool's call: held to the table, the place and the arguments, then done.</summary>
    private McpResult CallTool(string name, JsonObject arguments)
    {
        var place = PlaceOf(_folder);
        if (place == "none")
        {
            return new McpResult(NoRepository(_folder), true);
        }

        if (_table.Server is not { } server)
        {
            return new McpResult(_table.Why ?? "The table does not read.", true);
        }

        if (server.Place == "worktree" && place != "worktree")
        {
            return new McpResult(NotInWorktree(_folder), true);
        }

        if (server.Place == "main" && place != "main")
        {
            return new McpResult(NotInMain(_folder), true);
        }

        if (server.Tools.FirstOrDefault(tool => tool.Name == name) is not { } found)
        {
            return new McpResult($"There is no tool {name} on the {_kind} server: its tools are those of {ToolTable.RelativePath}.", true);
        }

        try
        {
            if (found.Script is not null && server.Place == "worktree" && Uncommitted(found) is { } changed)
            {
                return new McpResult(changed, true);
            }

            return found.Kind switch
            {
                "brief" => ReadBrief(found, arguments),
                "report" => WriteReport(found, arguments),
                "assignment" => TakeUnit(found, arguments),
                _ => RunScript(found, arguments),
            };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or Win32Exception or InvalidOperationException)
        {
            return new McpResult($"{name} did not run: {ex.Message}", true);
        }
    }

    private McpResult RunScript(DevTool tool, JsonObject arguments)
    {
        var words = new List<string>();
        if (Words(tool, arguments, words) is { } refused)
        {
            return new McpResult(refused, true);
        }

        if (tool.Split is { } split)
        {
            return RunSplit(tool, split, arguments);
        }

        var script = Path.Combine(_folder, tool.Script!.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(script))
        {
            return new McpResult($"The script {tool.Script} is not in {_folder}.", true);
        }

        var result = RunTool(tool.Script!, script, words);
        _lastExit = result.ExitCode;
        if (result.Stopped)
        {
            _lastStopped = true;
            return new McpResult(Cancelled, true);
        }

        return new McpResult(Answer(result, tool.LastLines), result.ExitCode != 0);
    }

    /// <summary>
    /// A tool with a split (DM-2.1; lint_scripts): its paths already held to the worktree by <see cref="Words"/>, those
    /// that end in the split's extension must each be a file, and run the split's script with its fixed words alone; the
    /// rest go to the tool's own script as its words. One answer each, headed by its script when both ran; the exit code
    /// is the first that is not 0.
    /// </summary>
    private McpResult RunSplit(DevTool tool, ToolSplit split, JsonObject arguments)
    {
        var arg = tool.Args[0];
        var values = arguments[arg.Name] is JsonArray array ? [.. array.Select(McpProtocol.Text)] : new List<string?> { McpProtocol.Text(arguments[arg.Name]) };
        var chosen = values.Where(value => value!.EndsWith(split.Extension, StringComparison.OrdinalIgnoreCase)).Select(value => value!).ToList();
        var rest = values.Where(value => !value!.EndsWith(split.Extension, StringComparison.OrdinalIgnoreCase)).Select(value => value!).ToList();
        foreach (var path in chosen)
        {
            if (!File.Exists(Path.GetFullPath(Path.Combine(_folder, path))))
            {
                return new McpResult($"The tool {tool.Name} refuses its argument {arg.Name}: there is no file {path}: name a file that is there, from the worktree's top.", true);
            }
        }

        var runs = new List<(string Name, List<string> Words)>();
        if (rest.Count > 0)
        {
            var restWords = new List<string>();
            var restArguments = new JsonObject { [arg.Name] = new JsonArray([.. rest.Select(value => (JsonNode?)JsonValue.Create(value))]) };
            if (Words(tool, restArguments, restWords) is { } refused)
            {
                return new McpResult(refused, true);
            }

            runs.Add((tool.Script!, restWords));
        }

        if (chosen.Count > 0)
        {
            runs.Add((split.Script, [.. split.Fixed]));
        }

        foreach (var (name, _) in runs)
        {
            if (!File.Exists(Path.Combine(_folder, name.Replace('/', Path.DirectorySeparatorChar))))
            {
                return new McpResult($"The script {name} is not in {_folder}.", true);
            }
        }

        var answers = new List<string>();
        foreach (var (name, words) in runs)
        {
            var result = RunTool(name, Path.Combine(_folder, name.Replace('/', Path.DirectorySeparatorChar)), words);
            if (result.Stopped)
            {
                _lastExit = result.ExitCode;
                _lastStopped = true;
                return new McpResult(Cancelled, true);
            }

            if (_lastExit is null or 0)
            {
                _lastExit = result.ExitCode;
            }

            var answer = Answer(result, tool.LastLines);
            answers.Add(runs.Count > 1 ? $"{name}:\n{answer}" : answer);
        }

        return new McpResult(string.Join("\n\n", answers), _lastExit != 0);
    }

    /// <summary>
    /// A tool's script run for the call being answered: with its progress notices when the request asked for them, and
    /// stopped when the client cancels it (DM-4.3); a call made in the process (<see cref="Handle"/> alone) has neither.
    /// <paramref name="shownAs"/> is the script as the table names it, for the notices.
    /// </summary>
    private ScriptResult RunTool(string shownAs, string script, List<string> words)
    {
        RunningCall? call;
        lock (_gate)
        {
            call = _running;
        }

        var notices = call?.Token is { } token ? new ProgressNotices(token, shownAs, call.Send, NoticeEvery, LineNoticeAfter, call.Stop.Token) : null;
        // A cancel stops the script on the development server alone: a coordinator server's script (a bring, a commit,
        // a push) stopped halfway would leave the main checkout half written, so there it runs to its end unanswered.
        var stop = _kind == Dev ? call?.Stop.Token ?? CancellationToken.None : CancellationToken.None;
        return ScriptRun.Run(_folder, script, words, notices, stop);
    }

    /// <summary>
    /// The refusal of DM-4.5 when the tool's script, its split's script, a tools/*.ps1 either dot-sources (and theirs) or
    /// the table differ from the commit the worktree stands on or are not in it, as git's status says; null when all are
    /// as committed.
    /// </summary>
    private string? Uncommitted(DevTool tool)
    {
        var paths = new List<string>();
        var waiting = new Queue<string>(tool.Split is { } split ? [tool.Script!, split.Script] : [tool.Script!]);
        while (waiting.Count > 0)
        {
            var script = waiting.Dequeue();
            if (paths.Contains(script, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            paths.Add(script);
            foreach (var sourced in DotSourced(script))
            {
                waiting.Enqueue(sourced);
            }
        }

        paths.Add(ToolTable.RelativePath);
        var status = ScriptRun.Git(_folder, ["status", "--porcelain", "--untracked-files=all", "--", .. paths]);
        var lead = $"The tool {tool.Name} runs the scripts of the commit this worktree stands on, and";
        if (status.ExitCode != 0)
        {
            return $"{lead} git did not say whether {string.Join(", ", paths)} differ from it (exit code {status.ExitCode}): no call runs until it does.";
        }

        var changed = status.Output.Where(line => line.Length > 3).Select(line => line[3..].Trim().Trim('"')).ToList();
        return changed.Count > 0 ? $"{lead} {string.Join(", ", changed)} differ from it: no call runs until they are as committed." : null;
    }

    /// <summary>The scripts of tools a script dot-sources by name (a line that starts with a dot and a space and names tools' x.ps1), from the repository's top.</summary>
    private List<string> DotSourced(string script)
    {
        var found = new List<string>();
        var path = Path.Combine(_folder, script.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(path))
        {
            return found;
        }

        foreach (var line in File.ReadLines(path))
        {
            if (!System.Text.RegularExpressions.Regex.IsMatch(line, @"^\s*\.\s+\S"))
            {
                continue;
            }

            foreach (System.Text.RegularExpressions.Match name in System.Text.RegularExpressions.Regex.Matches(line, @"[A-Za-z0-9_-]+\.ps1"))
            {
                var sourced = "tools/" + name.Value;
                if (File.Exists(Path.Combine(_folder, "tools", name.Value)) && !found.Contains(sourced))
                {
                    found.Add(sourced);
                }
            }
        }

        return found;
    }

    /// <summary>
    /// next_assignment (DM-5.1): tools/assign.ps1 -Next runs at every call, a unit kept included, since its contract
    /// gives the same unit back to the same worktree and writes nothing; what it answers is what the server keeps
    /// (another unit replaces the kept one, none forgets it), and a failure changes nothing kept.
    /// </summary>
    private McpResult TakeUnit(DevTool tool, JsonObject arguments)
    {
        if (_agent is null)
        {
            return new McpResult(NoAgent, true);
        }

        var words = new List<string>();
        if (Words(tool, arguments, words) is { } refused)
        {
            return new McpResult(refused, true);
        }

        var script = Path.Combine(_folder, tool.Script!.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(script))
        {
            return new McpResult($"The script {tool.Script} is not in {_folder}.", true);
        }

        var result = RunTool(tool.Script!, script, words);
        _lastExit = result.ExitCode;
        if (result.Stopped)
        {
            _lastStopped = true;
            return new McpResult(Cancelled, true);
        }

        var answer = Answer(result, tool.LastLines);
        var line = result.Output.LastOrDefault(text => text.Trim().Length > 0)?.Trim() ?? "";
        JsonObject? taken = null;
        try
        {
            taken = JsonNode.Parse(line) as JsonObject;
        }
        catch (JsonException)
        {
            taken = null;
        }

        if (result.ExitCode == 3)
        {
            _assignment = null;
            return new McpResult(McpProtocol.Text(taken?["why"]) ?? answer, false);
        }

        if (result.ExitCode != 0)
        {
            return new McpResult(answer, true);
        }

        var unit = McpProtocol.Text(taken?["unit"]);
        var brief = McpProtocol.Text(taken?["brief"]);
        var unitFile = McpProtocol.Text(taken?["unitFile"]);
        var report = McpProtocol.Text(taken?["report"]);
        if (unit is not { Length: > 0 } || brief is not { Length: > 0 } || unitFile is not { Length: > 0 } || report is not { Length: > 0 } || !Path.IsPathFullyQualified(report))
        {
            return new McpResult($"{tool.Script} ended with 0 and its last line is not a unit with its brief, its unit file and a full path for its report (docs/axKit/dev-mcp.md DM-5.1):\n{answer}", true);
        }

        _assignment = new Assignment(unit, brief, unitFile, report, McpProtocol.Text(taken?["takenAt"]) ?? "", ItemOf(unitFile));
        return new McpResult(answer, false);
    }

    /// <summary>The item's words of a unit file, or null when it does not read or names none.</summary>
    private static string? ItemOf(string unitFile)
    {
        try
        {
            return McpProtocol.Text(JsonText.Parse(File.ReadAllText(unitFile))?["item"]) is { Length: > 0 } item ? item : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    private McpResult ReadBrief(DevTool tool, JsonObject arguments)
    {
        if (Unknown(tool, arguments) is { } refused)
        {
            return new McpResult(refused, true);
        }

        if (_assignment is not { } held)
        {
            return new McpResult(NoUnit, true);
        }

        var text = new StringBuilder();
        text.Append($"The brief, {held.Brief}:\n").Append(File.ReadAllText(held.Brief).ReplaceLineEndings("\n").TrimEnd()).Append("\n\n");
        text.Append($"The unit file, {held.UnitFile}:\n").Append(File.ReadAllText(held.UnitFile).ReplaceLineEndings("\n").TrimEnd());
        // The report as it stands, for a contributor that carries a unit on (DM-5.2): the path is the unit's, from
        // tools/assign.ps1's line, never one a caller gives (read_brief takes no argument).
        if (File.Exists(held.Report))
        {
            text.Append("\n\n").Append(ReportSoFar(held.Report)).Append('\n').Append(File.ReadAllText(held.Report).ReplaceLineEndings("\n").TrimEnd());
        }

        return new McpResult(text.ToString());
    }

    /// <summary>The heading read_brief puts above the unit's report when one is written (DM-5.2).</summary>
    public static string ReportSoFar(string report) => $"The report written so far, {report}:";

    private McpResult WriteReport(DevTool tool, JsonObject arguments)
    {
        if (Unknown(tool, arguments) is { } refused)
        {
            return new McpResult(refused, true);
        }

        if (_assignment is not { } held)
        {
            return new McpResult(NoUnit, true);
        }

        var argName = tool.Args.Count == 1 ? tool.Args[0].Name : "text";
        if (McpProtocol.Text(arguments[argName]) is not { Length: > 0 } text)
        {
            return new McpResult($"{tool.Name} needs its argument {argName}, the report's whole text.", true);
        }

        Directory.CreateDirectory(Path.GetDirectoryName(held.Report)!);
        File.WriteAllText(held.Report, text, new UTF8Encoding(false));
        return new McpResult($"The report is written to {held.Report}, {text.Length} characters.");
    }

    /// <summary>The refusal of an argument the tool does not take, with the arguments it does take (DM-4.2), or null.</summary>
    private static string? Unknown(DevTool tool, JsonObject arguments) =>
        arguments.Select(pair => pair.Key).FirstOrDefault(key => tool.Args.All(arg => arg.Name != key)) is { } unknown
            ? $"The tool {tool.Name} takes no argument {unknown}: " + (tool.Args.Count == 0 ? "it takes none." : $"its arguments are {string.Join(", ", tool.Args.Select(arg => arg.Name))}.")
            : null;

    /// <summary>A server's own value for a fill, or null with the refusal.</summary>
    private (string? Value, string? Refused) FillValue(string from) => from switch
    {
        "agent" => _agent is null ? (null, NoAgent) : (_agent, null),
        "role" => (_role, null),
        "worktree" => (_folder, null),
        "item" when _assignment is { Item: null } => (null, $"The unit file of {_assignment.Unit} names no item."),
        _ when _assignment is null => (null, NoUnit),
        "unit" => (_assignment!.Unit, null),
        "brief" => (_assignment!.Brief, null),
        "unitFile" => (_assignment!.UnitFile, null),
        "report" => (_assignment!.Report, null),
        "item" => (_assignment!.Item, null),
        _ => (null, $"No value of the server is called {from}."),
    };

    /// <summary>
    /// The words a script is given (DM-4.1): fixed, fills, then the client's arguments in the table's order, each held
    /// to its type and to DM-4.2; the refusal, or null when <paramref name="words"/> holds them.
    /// </summary>
    private string? Words(DevTool tool, JsonObject arguments, List<string> words)
    {
        if (Unknown(tool, arguments) is { } unknown)
        {
            return unknown;
        }

        words.AddRange(tool.Fixed);
        foreach (var fill in tool.Fills)
        {
            var (value, refused) = FillValue(fill.From);
            if (refused is not null)
            {
                return refused;
            }

            if (Unsafe(value, fill.From) is { } bad)
            {
                return bad;
            }

            words.Add(fill.Parameter);
            words.Add(value!);
        }

        foreach (var arg in tool.Args)
        {
            var node = arguments[arg.Name];
            if (node is null)
            {
                if (arg.Required)
                {
                    return $"The tool {tool.Name} needs its argument {arg.Name}: {arg.Description}";
                }

                continue;
            }

            if (Argument(arg, node, words) is { } refused)
            {
                return $"The tool {tool.Name} refuses its argument {arg.Name}: {refused}";
            }
        }

        return null;
    }

    private string? Argument(ToolArg arg, JsonNode node, List<string> words)
    {
        switch (arg.Type)
        {
            case "switch":
                if (node is not JsonValue flag || !flag.TryGetValue<bool>(out var on))
                {
                    return "it is true or false.";
                }

                if (on)
                {
                    words.Add(arg.Parameter);
                }

                return null;
            case "number":
                if (node is not JsonValue number || !number.TryGetValue<int>(out var count) || count < 0)
                {
                    return "it is a whole number of zero or more.";
                }

                Put(arg, count.ToString(CultureInfo.InvariantCulture), words);
                return null;
            case "list":
            case "joined":
            case "paths":
                var values = new List<string>();
                if (node is JsonArray array)
                {
                    foreach (var item in array)
                    {
                        if (McpProtocol.Text(item) is not { } value)
                        {
                            return "its values are texts.";
                        }

                        values.Add(value);
                    }
                }
                else if (McpProtocol.Text(node) is { } one)
                {
                    values.Add(one);
                }
                else
                {
                    return "it is a list of texts.";
                }

                if (values.Count == 0)
                {
                    return arg.Required ? "it names nothing." : null;
                }

                foreach (var value in values)
                {
                    if (Unsafe(value, arg.Name) is { } bad)
                    {
                        return bad;
                    }

                    if (arg.Type == "paths" && Outside(value, arg) is { } outside)
                    {
                        return outside;
                    }

                    if (arg.Type != "paths" && (Path.IsPathRooted(value) || value.Contains(':')))
                    {
                        return $"the value of {arg.Name}, {value}, is rooted or holds a colon, and no word of a list names a path (DM-4.2): give the word without a drive, a colon or a leading backslash.";
                    }
                }

                if (arg.Type == "joined")
                {
                    Put(arg, string.Join(",", values), words);
                }
                else
                {
                    if (arg.Parameter.Length > 0)
                    {
                        words.Add(arg.Parameter);
                    }

                    words.AddRange(values);
                }

                return null;
            case "file":
                if (McpProtocol.Text(node) is not { } path)
                {
                    return "it is a file's path.";
                }

                if ((Unsafe(path, arg.Name) ?? Outside(path, arg)) is { } unsafePath)
                {
                    return unsafePath;
                }

                var full = Path.GetFullPath(Path.Combine(_folder, path));
                if (Directory.Exists(full))
                {
                    return $"{path} is a folder, and it takes one file: name one file of it.";
                }

                if (!File.Exists(full))
                {
                    return $"there is no file {path}: name a file that is there, from the worktree's top.";
                }

                if (arg.Under is { Length: > 0 } under)
                {
                    var folder = Path.GetFullPath(Path.Combine(_folder, under.Replace('/', Path.DirectorySeparatorChar))).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                    if (!full.StartsWith(folder, StringComparison.OrdinalIgnoreCase))
                    {
                        return $"{path} is not a file under {under}: name a file of that folder.";
                    }
                }

                var inside = full.StartsWith(_folder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
                Put(arg, inside ? Path.GetRelativePath(_folder, full) : full, words);
                return null;
            default:
                if (McpProtocol.Text(node) is not { } text)
                {
                    return "it is a text.";
                }

                if (Unsafe(text, arg.Name) is { } unsafeText)
                {
                    return unsafeText;
                }

                Put(arg, text, words);
                return null;
        }
    }

    /// <summary>
    /// The refusal of DM-4.4 for a path that is rooted, holds a drive or a colon, or resolves outside the working
    /// folder, unless it resolves under the argument's outside folder (DM-2.3); null for a path it may name.
    /// </summary>
    private string? Outside(string path, ToolArg arg)
    {
        var refusal = $"the value of {arg.Name}, {path}, is outside the working folder: a tool reads only the files of the repository it serves. Name the file from the worktree's top, with no drive and no .. above it, as tools/show.ps1 is named.";
        string full;
        try
        {
            full = Path.GetFullPath(Path.Combine(_folder, path)).TrimEnd(Path.DirectorySeparatorChar);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return refusal;
        }

        if (arg.Outside is { } outside && Under(full, Path.GetFullPath(Environment.ExpandEnvironmentVariables(outside))))
        {
            return null;
        }

        return !Path.IsPathRooted(path) && !path.Contains(':') && Under(full, _folder) ? null : refusal;
    }

    /// <summary>Whether a full path is the folder or inside it.</summary>
    private static bool Under(string full, string folder)
    {
        folder = folder.TrimEnd(Path.DirectorySeparatorChar);
        return full.Equals(folder, StringComparison.OrdinalIgnoreCase) || full.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }

    private static void Put(ToolArg arg, string value, List<string> words)
    {
        if (arg.Parameter.Length > 0)
        {
            words.Add(arg.Parameter);
        }

        words.Add(value);
    }

    /// <summary>
    /// The refusal of a value powershell.exe -File would not pass as it is (DM-4.2): empty, starting with a hyphen (read
    /// as a parameter), or holding a double quote, a line break or a null character (not kept); each names the value's
    /// argument, the rule it broke and how to say it instead; null for a value that passes.
    /// </summary>
    public static string? Unsafe(string? value, string what)
    {
        if (value is null || value.Trim().Length == 0)
        {
            return $"the value of {what} is empty: give a value, or leave the argument out.";
        }

        if (value.TrimStart()[0] is '-' or '–' or '—' or '―')
        {
            return $"the value of {what} starts with a hyphen or a dash, which powershell.exe -File would read as a parameter (DM-4.2): start it with another character; a switch of the script is an argument of the tool's own.";
        }

        if (value.Contains('"'))
        {
            return $"the value of {what} holds a double quote, which powershell.exe -File does not pass as it is (DM-4.2): use single quotes or none.";
        }

        if (value.IndexOfAny(['\r', '\n']) >= 0)
        {
            return $"the value of {what} holds a line break, which powershell.exe -File does not pass as it is (DM-4.2): write it on one line.";
        }

        if (value.Contains('\0'))
        {
            return $"the value of {what} holds a null character, which powershell.exe -File does not pass (DM-4.2): leave it out.";
        }

        return null;
    }

    /// <summary>A script's answer (DM-4.3): its output as written, all or its last lines, its errors, its exit code.</summary>
    public static string Answer(ScriptResult result, int lastLines)
    {
        var text = new StringBuilder();
        var lines = result.Output;
        if (lastLines > 0 && lines.Count > lastLines)
        {
            text.Append($"(The last {lastLines} of {lines.Count} lines.)\n");
            lines = [.. lines.Skip(lines.Count - lastLines)];
        }

        foreach (var line in lines)
        {
            text.Append(line).Append('\n');
        }

        if (result.Errors.Count > 0)
        {
            text.Append("Standard error:\n");
            foreach (var line in result.Errors)
            {
                text.Append(line).Append('\n');
            }
        }

        text.Append($"Exit code: {result.ExitCode}.");
        return text.ToString();
    }
}

/// <summary>
/// The progress notices of one call whose request asked for them (docs/axKit/dev-mcp.md DM-4.3): while its script
/// runs, MCP's <c>notifications/progress</c> with the request's token, a number that grows by one with each notice and
/// the script's newest line of output; one for a new line no sooner than <c>lineAfter</c> after the last, and one at
/// least every <c>every</c> whatever the script writes, so that a client's idle limit never ends a call whose script
/// is still working. <see cref="Line"/> is called from the thread that reads the output, <see cref="Tick()"/> from the
/// one that waits for the script.
/// </summary>
public sealed class ProgressNotices
{
    /// <summary>The longest message a notice carries, in characters.</summary>
    public const int Length = 200;

    // As McpProtocol writes its answers: a text stays readable on the wire, and is still valid JSON.
    private static readonly JsonSerializerOptions Compact = new() { WriteIndented = false, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private readonly JsonNode _token;
    private readonly string _script;
    private readonly Action<string> _send;
    private readonly TimeSpan _every;
    private readonly TimeSpan _lineAfter;
    private readonly CancellationToken _cancelled;
    private readonly Stopwatch _watch = Stopwatch.StartNew();
    private readonly object _gate = new();
    private string? _newest;
    private bool _fresh;
    private TimeSpan _sent;
    private int _progress;

    /// <summary>
    /// The notices of the request whose token is <paramref name="token"/>, for the script named <paramref name="script"/>,
    /// each line given to <paramref name="send"/>; none once <paramref name="cancelled"/> is, the client's cancel of the request.
    /// </summary>
    public ProgressNotices(JsonNode token, string script, Action<string> send, TimeSpan every, TimeSpan lineAfter, CancellationToken cancelled = default)
    {
        _token = token;
        _script = script;
        _send = send;
        _every = every;
        _lineAfter = lineAfter;
        _cancelled = cancelled;
    }

    /// <summary>A line the script wrote on its standard output; a blank one is not said.</summary>
    public void Line(string line)
    {
        if (line.Trim().Length == 0)
        {
            return;
        }

        lock (_gate)
        {
            _newest = line;
            _fresh = true;
        }
    }

    /// <summary>The wait's step, at the time the call has run.</summary>
    public void Tick() => Tick(_watch.Elapsed);

    /// <summary>The wait's step at <paramref name="now"/>, the time since the script started: a notice when one is due.</summary>
    public void Tick(TimeSpan now)
    {
        string? newest;
        lock (_gate)
        {
            if (_cancelled.IsCancellationRequested || !((_fresh && now - _sent >= _lineAfter) || now - _sent >= _every))
            {
                return;
            }

            newest = _newest;
            _fresh = false;
        }

        _sent = now;
        _progress++;
        var parameters = new JsonObject
        {
            ["progressToken"] = _token.DeepClone(),
            ["progress"] = _progress,
            ["message"] = newest is null ? NoLineYet(_script) : Clean(newest),
        };
        _send(new JsonObject { ["jsonrpc"] = "2.0", ["method"] = "notifications/progress", ["params"] = parameters }.ToJsonString(Compact));
    }

    /// <summary>What a notice says while the script has written no line.</summary>
    public static string NoLineYet(string script) => $"{script} runs, and has written no line yet.";

    /// <summary>A line of output as a notice says it: trimmed, a tab a space, other control characters left out, cut to <see cref="Length"/> characters at a whole character.</summary>
    public static string Clean(string line)
    {
        var text = new StringBuilder();
        foreach (var character in line.Trim())
        {
            if (character == '\t')
            {
                text.Append(' ');
            }
            else if (!char.IsControl(character))
            {
                text.Append(character);
            }
        }

        if (text.Length <= Length)
        {
            return text.ToString();
        }

        var cut = char.IsHighSurrogate(text[Length - 1]) ? Length - 1 : Length;
        return text.ToString(0, cut);
    }
}
