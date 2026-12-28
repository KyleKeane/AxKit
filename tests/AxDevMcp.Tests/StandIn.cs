using System.Diagnostics;
using System.Text.Json.Nodes;
using AxDevMcp;
using AxKit.Core.Mcp;

namespace AxDevMcp.Tests;

/// <summary>
/// A stand-in repository for the servers' tests (docs/axKit/dev-mcp.md DM-9), made with git in a temporary folder:
/// for "main" a repository whose top is the working folder; for "worktree" a main checkout and a linked worktree of
/// it, the working folder; for "none" a folder with no repository. The main checkout's commit holds the repository's
/// real table and, at every path a tool of the table names, a stand-in script that writes the words it was given to a
/// file beside it and prints them back, or prints the answer and ends with the exit code a test wrote for it.
/// </summary>
internal sealed class StandIn : IDisposable
{
    /// <summary>The stand-in script: one for every script the table names, told apart by its own name.</summary>
    public const string Script = """
        $name = [IO.Path]::GetFileNameWithoutExtension($PSCommandPath)
        $folder = Split-Path -Parent $PSCommandPath
        [IO.File]::WriteAllLines((Join-Path $folder "$name.words.txt"), [string[]]@($args))
        $answer = Join-Path $folder "$name.answer.txt"
        $code = Join-Path $folder "$name.exit.txt"
        if (Test-Path -LiteralPath $answer) { foreach ($line in [IO.File]::ReadAllLines($answer)) { Write-Output $line } }
        else { Write-Output "script: $name"; foreach ($word in $args) { Write-Output "word: $word" } }
        if (Test-Path -LiteralPath $code) { exit ([int]([IO.File]::ReadAllText($code).Trim())) }
        exit 0
        """;

    private readonly TempFolder _folder;

    /// <summary>
    /// A stand-in repository of <paramref name="place"/> ("main", "worktree", "none"), with the table of the repository
    /// at <paramref name="root"/> (each test class gives its own, so that what reads the repository is a class that
    /// says what it holds) and <paramref name="files"/> committed over the stand-ins (a real script, a helper).
    /// </summary>
    public StandIn(string root, string place, IReadOnlyDictionary<string, string>? files = null)
    {
        _folder = new TempFolder("axdevmcp");
        var layout = place == "none" ? "none" : "main";
        Main = System.IO.Path.Combine(_folder.Path, layout);
        Directory.CreateDirectory(Main);
        var table = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "docs", "axKit", "dev-mcp.json"));
        _folder.File(layout + "/docs/axKit/dev-mcp.json", table);
        foreach (var script in Scripts(root))
        {
            _folder.File(layout + "/" + script, Script);
        }

        foreach (var (name, text) in files ?? new Dictionary<string, string>())
        {
            _folder.File(layout + "/" + name, text);
        }

        Path = Main;
        if (place == "none")
        {
            return;
        }

        Git(Main, "init", "-q");
        Git(Main, "config", "user.name", "test");
        Git(Main, "config", "user.email", "test");
        Git(Main, "config", "core.autocrlf", "false");
        Git(Main, "add", "-A");
        Git(Main, "commit", "-q", "-m", "The stand-in");
        if (place == "worktree")
        {
            Path = System.IO.Path.Combine(_folder.Path, "agent-standin");
            Git(Main, "worktree", "add", "-q", "--detach", Path);
        }
    }

    /// <summary>The folder's full path, the servers' working folder.</summary>
    public string Path { get; }

    /// <summary>The main checkout's full path (the working folder itself for "main"), whose table the servers read.</summary>
    public string Main { get; }

    /// <summary>Writes a file of the main checkout and gives its full path.</summary>
    public string MainFile(string name, string text) => _folder.File(System.IO.Path.Combine(System.IO.Path.GetFileName(Main), name), text);

    /// <summary>git in <paramref name="folder"/>, which must end with 0.</summary>
    public static void Git(string folder, params string[] words)
    {
        var result = ScriptRun.Git(folder, words);
        Assert.True(result.ExitCode == 0, $"git {string.Join(' ', words)} ended with {result.ExitCode}: {string.Join("\n", result.Output.Concat(result.Errors))}");
    }

    /// <summary>The scratch usage log the servers of a test write (DM-11), inside the stand-in, never the real one.</summary>
    public string LogFile => System.IO.Path.Combine(_folder.Path, "scratch", "usage-dev-mcp.jsonl");

    /// <summary>Every script a tool of either server of the table of the repository at <paramref name="root"/> names, from the repository's top.</summary>
    public static List<string> Scripts(string root)
    {
        var scripts = new List<string>();
        foreach (var server in new[] { DevServer.Dev, DevServer.Coordinator })
        {
            var read = ToolTable.Read(System.IO.File.ReadAllText(System.IO.Path.Combine(root, "docs", "axKit", "dev-mcp.json")), server);
            Assert.True(read.Server is not null, read.Why);
            scripts.AddRange(read.Server!.Tools.Where(tool => tool.Script is not null).Select(tool => tool.Script!));
        }

        return [.. scripts.Distinct()];
    }

    /// <summary>Writes a file of the working folder and gives its full path.</summary>
    public string File(string name, string text)
    {
        var path = System.IO.Path.Combine(Path, name.Replace('/', '\\'));
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        System.IO.File.WriteAllText(path, text);
        return path;
    }

    /// <summary>The words the stand-in script <paramref name="script"/> ("tools/show.ps1") was last given, one a line.</summary>
    public string[] Words(string script)
    {
        var path = System.IO.Path.Combine(Path, script.Replace('/', '\\')[..^".ps1".Length] + ".words.txt");
        return System.IO.File.Exists(path) ? System.IO.File.ReadAllLines(path) : [];
    }

    /// <summary>Makes the stand-in script <paramref name="script"/> print <paramref name="lines"/> and end with <paramref name="exit"/>.</summary>
    public void Answer(string script, int exit, params string[] lines)
    {
        var stem = script.Replace('/', '\\')[..^".ps1".Length];
        File(stem + ".answer.txt", string.Join("\r\n", lines) + "\r\n");
        File(stem + ".exit.txt", exit.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <summary>The bound on a script's start, which only a hang reaches.</summary>
    public static readonly TimeSpan Starting = TimeSpan.FromMinutes(3);

    /// <summary>
    /// The first wait of a call, the one shared wait for a script's start (a powershell on a script new to the computer,
    /// behind a loaded runner's other work: GitHub's build of e99ef4c2 waited 30 seconds in vain): <paramref name="arrived"/>
    /// asked a second at a time, each asking waiting up to the second it is given, until it says the event came (true),
    /// <paramref name="ended"/> says nothing more can come, or <see cref="Starting"/> has passed (false).
    /// </summary>
    public static bool UntilStarted(Func<TimeSpan, bool> arrived, Func<bool> ended)
    {
        var clock = Stopwatch.StartNew();
        while (true)
        {
            if (arrived(TimeSpan.FromSeconds(1)))
            {
                return true;
            }

            if (ended() || clock.Elapsed > Starting)
            {
                return false;
            }
        }
    }

    /// <summary>A tool's call as a client writes it on the server's input.</summary>
    public static string CallLine(int id, string tool, JsonObject? arguments = null) =>
        new JsonObject
        {
            ["jsonrpc"] = "2.0",
            ["id"] = id,
            ["method"] = "tools/call",
            ["params"] = new JsonObject { ["name"] = tool, ["arguments"] = arguments ?? [] },
        }.ToJsonString();

    /// <summary>A call made on the server in the process, answered as the client reads it: the text and whether it is an error.</summary>
    public static (string Text, bool IsError) Call(DevServer server, string tool, JsonObject? arguments = null) =>
        Read(server.Handle(CallLine(1, tool, arguments)));

    /// <summary>A tools/call answer's text and error flag.</summary>
    public static (string Text, bool IsError) Read(string? answer)
    {
        var result = JsonNode.Parse(answer!)!["result"]!;
        return (McpProtocol.Text(result["content"]![0]!["text"]) ?? "", result["isError"]!.GetValue<bool>());
    }

    /// <summary>
    /// The built program over its standard input, as a client starts it: in <paramref name="folder"/>, with the agent's
    /// id, every line written and the input closed; the answer lines it wrote, in order.
    /// </summary>
    public static List<string> OverStandardInput(string folder, string log, string server, string agent, IEnumerable<string> lines)
    {
        var exe = System.IO.Path.Combine(AppContext.BaseDirectory, "AxDevMcp.exe");
        var dll = System.IO.Path.Combine(AppContext.BaseDirectory, "AxDevMcp.dll");
        var start = System.IO.File.Exists(exe) ? new ProcessStartInfo(exe) : new ProcessStartInfo("dotnet") { ArgumentList = { dll } };
        start.ArgumentList.Add(server);
        start.WorkingDirectory = folder;
        start.UseShellExecute = false;
        start.CreateNoWindow = true;
        start.RedirectStandardInput = true;
        start.RedirectStandardOutput = true;
        start.RedirectStandardError = true;
        start.Environment[DevServer.AgentVariable] = agent;
        start.Environment.Remove(DevServer.RoleVariable);
        start.Environment[UsageLog.Variable] = log;
        using var process = Process.Start(start)!;
        var errors = process.StandardError.ReadToEndAsync();
        foreach (var line in lines)
        {
            process.StandardInput.Write(line + "\n");
        }

        process.StandardInput.Close();
        var answers = new List<string>();
        while (process.StandardOutput.ReadLine() is { } answer)
        {
            answers.Add(answer);
        }

        Assert.True(process.WaitForExit(60_000), "The server did not end when its input ended.");
        Assert.True(process.ExitCode == 0, "The server ended with " + process.ExitCode + ": " + errors.Result);
        return answers;
    }

    public void Dispose() => _folder.Dispose();
}
