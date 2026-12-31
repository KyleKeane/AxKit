using System.Text.Json.Nodes;
using AxKit.Core;
using AxKit.Core.Mcp;

namespace AxKit.Tests;

/// <summary>The first stage of axKit Tools, its pure parts (docs/axKit/mcp.md MC-6): the protocol, the tools, the setting, the log, the limit.</summary>
[Trait("Holds", "tools-door")]
public sealed class McpTests
{
    private static McpProtocol Protocol(List<(string Tool, JsonObject Arguments)>? calls = null) =>
        new(() => McpTools.All, (tool, arguments) =>
        {
            calls?.Add((tool, arguments));
            return new McpResult("answer to " + tool);
        });

    private static JsonObject Parse(string? line) => (JsonObject)JsonNode.Parse(line!)!;

    [Fact]
    public void Initialize_gives_the_version_asked_when_known_and_keeps_the_clients_name()
    {
        var protocol = Protocol();
        var answer = Parse(protocol.Handle("""{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-03-26","clientInfo":{"name":"Claude Code","version":"2"}}}"""));
        Assert.Equal("2025-03-26", answer["result"]!["protocolVersion"]!.GetValue<string>());
        Assert.Equal("axkit", answer["result"]!["serverInfo"]!["name"]!.GetValue<string>());
        Assert.Equal("Claude Code", protocol.ClientName);

        var nameless = Protocol();
        var newest = Parse(nameless.Handle("""{"jsonrpc":"2.0","id":2,"method":"initialize","params":{"protocolVersion":"1999-01-01"}}"""));
        Assert.Equal(McpProtocol.Versions[0], newest["result"]!["protocolVersion"]!.GetValue<string>());

        // An initialize without clientInfo: the broker passes ClientName on with every request, and the window names
        // the client with the fixed words for one that gave no name (MC-6.6).
        Assert.Equal(AiCaution.Unnamed, McpRun.Speaker(nameless.ClientName));
    }

    [Fact]
    public void A_notification_is_never_answered()
    {
        Assert.Null(Protocol().Handle("""{"jsonrpc":"2.0","method":"notifications/initialized"}"""));
    }

    [Fact]
    public void Tools_list_names_every_tool_with_its_schema()
    {
        var answer = Parse(Protocol().Handle("""{"jsonrpc":"2.0","id":3,"method":"tools/list"}"""));
        var names = answer["result"]!["tools"]!.AsArray().Select(tool => tool!["name"]!.GetValue<string>()).ToList();
        Assert.Equal(McpTools.All.Select(tool => tool.Name), names);
        Assert.All(answer["result"]!["tools"]!.AsArray(), tool => Assert.Equal("object", tool!["inputSchema"]!["type"]!.GetValue<string>()));
    }

    [Fact]
    public void Tools_call_hands_the_name_and_arguments_on_and_wraps_the_text()
    {
        var calls = new List<(string, JsonObject)>();
        var answer = Parse(Protocol(calls).Handle("""{"jsonrpc":"2.0","id":"a","method":"tools/call","params":{"name":"axkit_window_state","arguments":{"window":"0123456789abcdef"}}}"""));
        Assert.Equal("a", answer["id"]!.GetValue<string>());
        Assert.Equal("answer to axkit_window_state", answer["result"]!["content"]![0]!["text"]!.GetValue<string>());
        Assert.False(answer["result"]!["isError"]!.GetValue<bool>());
        Assert.Equal("0123456789abcdef", Assert.Single(calls).Item2["window"]!.GetValue<string>());
    }

    [Theory]
    [InlineData("not json", -32700)]
    [InlineData("""{"jsonrpc":"2.0","id":4,"method":"resources/list"}""", -32601)]
    [InlineData("""{"jsonrpc":"2.0","id":5,"method":42}""", -32600)]
    [InlineData("""{"jsonrpc":"2.0","id":6,"method":"tools/call","params":{"name":7}}""", -32602)]
    public void A_bad_message_gets_the_protocols_error(string line, int code)
    {
        Assert.Equal(code, Parse(Protocol().Handle(line))["error"]!["code"]!.GetValue<int>());
    }

    /// <summary>
    /// The offered command, <c>axkit_offer_command</c>, is retired (the maintainer's decision of 2026-12-04: over
    /// Claude Code's stream no ! line can be sent, so every call would be refused). No client is told of it, in the
    /// tools list or in the server's instructions, and a call of its name is a call of a tool that does not exist: no
    /// table of the tools routes it, and the broker gives the answer it gives every unknown name.
    /// </summary>
    [Fact]
    public void The_retired_offered_command_is_no_tool_and_its_call_is_answered_as_an_unknown_tools()
    {
        const string retired = "axkit_offer_command";
        var list = Protocol().Handle("""{"jsonrpc":"2.0","id":3,"method":"tools/list"}""")!;
        Assert.DoesNotContain(retired, list, StringComparison.Ordinal);
        var initialize = Protocol().Handle("""{"jsonrpc":"2.0","id":1,"method":"initialize","params":{}}""")!;
        Assert.DoesNotContain(retired, initialize, StringComparison.Ordinal);
        Assert.DoesNotContain("! line", initialize, StringComparison.Ordinal);
        Assert.DoesNotContain(McpTools.All, tool => tool.Name == retired);
        Assert.False(McpTools.AppTools.ContainsKey(retired));
        Assert.False(McpTools.WindowRequests.ContainsKey(retired));

        // The broker routes by the names of McpTools alone, and what none of them is falls to its last answer; the
        // table of the tools holds the name nowhere, not in a description or the instructions either.
        var tools = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Core", "Mcp", "McpTools.cs"));
        Assert.DoesNotContain(retired, tools, StringComparison.Ordinal);
        var broker = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "McpBroker.cs"));
        Assert.DoesNotContain(retired, broker, StringComparison.Ordinal);
        Assert.Contains("_ => new McpResult($\"No tool {tool}.\", true),", broker, StringComparison.Ordinal);
    }

    [Fact]
    public void Open_takes_a_known_app_and_a_local_path_of_its_kind()
    {
        var folder = Path.GetTempPath();
        var file = Path.Combine(folder, "notes.md");
        bool IsFolder(string path) => path == folder;
        bool IsFile(string path) => path == file;

        string[] Arguments(string verb, string? path) => McpTools.OpenArguments(verb, path, IsFolder, IsFile, _ => false, _ => null).Arguments ?? [];

        Assert.Equal(["down", file], Arguments("down", file));
        Assert.Equal(["file", folder], Arguments("FILE", folder));
        Assert.Equal(["calc"], Arguments("calc", null));
        // A file given to an app that opens folders only: its folder (Dispatch.PathFor).
        Assert.Equal(["mcpclient", Path.GetDirectoryName(file)!], Arguments("mcpclient", file));
        Assert.Equal(["list"], Arguments("list", null));
        // MC-6.5a: axList on a folder, axChatCloud and axTerminal are checked the same way, and asked of the user first.
        Assert.Equal(["list", folder], Arguments("list", folder));
        Assert.Equal([Dispatch.AxChatCloud, folder], Arguments(Dispatch.AxChatCloud, folder));
        // AX-1.1a: a verb an app had before opens nothing.
        Assert.Empty(Arguments("claude", folder));
        Assert.Empty(Arguments("task", folder));
        Assert.Equal(["terminal"], Arguments("terminal", null));
    }

    [Fact]
    public void An_app_that_runs_a_program_and_any_app_on_a_path_are_asked_first()
    {
        Assert.True(McpTools.AsksFirst(Dispatch.AxChatCloud, null));
        Assert.True(McpTools.AsksFirst("claude", null));
        Assert.True(McpTools.AsksFirst("terminal", @"C:\work"));
        // axChatLocal starts llama.cpp's server on its kept connection.
        Assert.True(McpTools.AsksFirst("chatlocal", null));
        // Every access layer runs its program (Dispatch's RunsAProgram).
        Assert.True(McpTools.AsksFirst("git", null));
        Assert.True(McpTools.AsksFirst("mcp", null));
        Assert.True(McpTools.AsksFirst("list", @"C:\work"));
        Assert.False(McpTools.AsksFirst("list", null));
        Assert.False(McpTools.AsksFirst("down", null));
        // A path a tool gives is asked about every time.
        Assert.True(McpTools.AsksFirst("down", @"C:\work\notes.md"));
        Assert.True(McpTools.AsksFirst("nosuchapp", null));
        // A sound a tool names plays only after the user's Open.
        Assert.True(McpTools.AsksFirst("media", @"C:\music\song.mp3"));
        Assert.True(McpTools.AsksFirst("media", @"C:\music"));
        Assert.Equal(Dispatch.Apps.Where(app => app.IsAccessLayer), Dispatch.Apps.Where(app => app.RunsAProgram));
        Assert.StartsWith("makes it the folder axList works in", McpTools.OpenMeans("list"), StringComparison.Ordinal);
        Assert.Contains("can be wrong", AiCaution.OpenAsked("Claude"), StringComparison.Ordinal);
    }

    /// <summary>
    /// axkit_open through a window (MC-6.5): the broker starts the app itself only when the window did not and will
    /// not. Were every answer that is no yes counted as a refusal, a window that was busy for ten seconds would start
    /// the app a moment after the broker had.
    /// </summary>
    [Fact]
    public void The_broker_starts_an_app_itself_only_when_the_window_surely_did_not()
    {
        Assert.Equal(McpTools.StartOutcome.Opened, McpTools.StartOutcomeOf("{\"opened\":true}", sent: true));
        // A refusal, or a request given up before the window's thread took it: the window will never start it.
        Assert.Equal(McpTools.StartOutcome.NotStarted, McpTools.StartOutcomeOf("{\"error\":\"The window is busy and did not answer in time; it did not open the app and will not.\"}", sent: true));
        Assert.Equal(McpTools.StartOutcome.NotStarted, McpTools.StartOutcomeOf("{\"error\":\"The app did not start.\"}", sent: true));
        // The pipe could not be reached, or the window refused before any request was written to it.
        Assert.Equal(McpTools.StartOutcome.NotStarted, McpTools.StartOutcomeOf(null, sent: false));
        Assert.Equal(McpTools.StartOutcome.NotStarted, McpTools.StartOutcomeOf("{\"error\":\"This window is hidden\"}", sent: false));

        // The window took the request up and is still at it: it says so, and nobody starts the app again.
        Assert.Equal(McpTools.StartOutcome.NotKnown, McpTools.StartOutcomeOf(System.Text.Json.JsonSerializer.Serialize(new { error = McpTools.OpenNotKnown, notKnown = true }), sent: true));
        // The request went and no answer came in the broker's time, or one that cannot be read: the app may be starting.
        Assert.Equal(McpTools.StartOutcome.NotKnown, McpTools.StartOutcomeOf(null, sent: true));
        Assert.Equal(McpTools.StartOutcome.NotKnown, McpTools.StartOutcomeOf("not json", sent: true));
        Assert.Equal(McpTools.StartOutcome.NotKnown, McpTools.StartOutcomeOf("[]", sent: true));
        Assert.Equal(McpTools.StartOutcome.NotKnown, McpTools.StartOutcomeOf("{\"opened\":false}", sent: true));
        Assert.Contains("axkit_windows", McpTools.OpenNotKnown, StringComparison.Ordinal);
    }

    /// <summary>
    /// MC-6.5: a window that did not start the app because the user is working gives the final answer. The broker hands
    /// it to the client and starts nothing, even when the user has paused by the time the answer is read, since an app
    /// is started by the open window where there is one; any other refusal of the window stays one the broker may follow
    /// with its own start.
    /// </summary>
    [Fact]
    public void A_windows_answer_that_the_user_is_working_is_final_and_the_broker_starts_nothing()
    {
        var busy = System.Text.Json.JsonSerializer.Serialize(new { error = McpTools.StartWaitsForUser });
        Assert.Equal(McpTools.StartOutcome.UserWorking, McpTools.StartOutcomeOf(busy, sent: true));
        // Known by the window's very words, the whole of them, and no other error.
        Assert.Equal(McpTools.StartOutcome.NotStarted, McpTools.StartOutcomeOf(System.Text.Json.JsonSerializer.Serialize(new { error = McpTools.StartWaitsForUser + " " }), sent: true));
    }

    /// <summary>
    /// MC-7.3, security rule SR-13: the requests of a program that wait in a window's own line (axChatCloud's) are not
    /// shown inside the minute after the user's No; the line that says so counts them, says that nothing of them ran and
    /// gives the minute's own words, as the gate gives them to a program.
    /// </summary>
    [Theory]
    [InlineData(1, "A command an AI assistant asked to run is dropped, and nothing of it ran. ")]
    [InlineData(3, "3 commands an AI assistant asked to run are dropped, and nothing of them ran. ")]
    public void Requests_in_line_dropped_inside_the_minute_are_said_with_the_minutes_words(int count, string start)
    {
        Assert.Equal(start + McpRun.DeniedLately, McpTools.DroppedInMinute(count));
    }

    /// <summary>The waits behind it, read off the sources: the broker waits for the start's answer longer than the window may take over it.</summary>
    [Fact]
    public void The_broker_waits_longer_for_a_start_than_the_window_may_take()
    {
        var root = SourceTexts.RepositoryRoot();
        var broker = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "McpBroker.cs"));
        var channel = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "McpChannel.cs"));
        Assert.Contains("private const int RunAnswerMs = 25_000;", broker, StringComparison.Ordinal);
        Assert.Contains("\"start \" + JsonSerializer.Serialize(new { arguments, client }), RunAnswerMs, out var sent)", broker, StringComparison.Ordinal);
        // The window gives a request ten seconds to be taken up and ten more to finish: twenty in all.
        Assert.Contains("private static readonly TimeSpan WindowWait = TimeSpan.FromSeconds(10);", channel, StringComparison.Ordinal);
        Assert.Contains("return JsonSerializer.Serialize(new { error = McpTools.OpenNotKnown, notKnown = true }, Plain);", channel, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("nosuch", null, "No app")]
    [InlineData("down", "notes.md", "full path")]
    [InlineData("down", @"\\server\share\notes.md", "full path")]
    [InlineData("down", @"C:\nothing-here\x.md", "no file or folder")]
    [InlineData("down", "FOLDER", "does not open a folder")]
    [InlineData("calc", "FOLDER", "does not open a folder")]
    [InlineData("down", @"C:\linked", "through a link")]
    [InlineData("list", @"\\server\share\lists", "full path")]
    public void Open_refuses_with_a_reason(string verb, string? path, string reason)
    {
        var folder = Path.GetTempPath();
        path = path == "FOLDER" ? folder : path;
        var (arguments, refusal) = McpTools.OpenArguments(verb, path, p => p == folder, _ => false, p => p.EndsWith("linked", StringComparison.Ordinal), _ => null);
        Assert.Null(arguments);
        Assert.Contains(reason, refusal, StringComparison.Ordinal);
    }

    [Fact]
    public void Open_reads_the_path_as_Windows_does_before_it_checks_it()
    {
        // Read as given, a path with forward slashes would be one part to the link check, which would pass it.
        var folder = Path.GetTempPath();
        var file = Path.Combine(folder, "notes.md");
        var asked = new List<string>();
        bool Link(string path)
        {
            asked.Add(path);
            return path.EndsWith("linked", StringComparison.Ordinal);
        }

        var (arguments, refusal) = McpTools.OpenArguments("down", file.Replace('\\', '/'), _ => false, p => p == file, Link, _ => null);
        Assert.Null(refusal);
        Assert.Equal(["down", file], arguments!);
        Assert.Equal([file], asked);

        // ".." is worked out before the link is asked about, and a share stays a share with forward slashes.
        Assert.Contains("through a link", McpTools.OpenArguments("down", @"C:\work\..\linked", _ => true, _ => false, Link, _ => null).Refusal, StringComparison.Ordinal);
        Assert.Equal(@"C:\linked", asked[^1]);
        Assert.Contains("full path", McpTools.OpenArguments("down", "//server/share/notes.md", _ => false, _ => true, Link, _ => null).Refusal, StringComparison.Ordinal);
    }

    [Fact]
    public void A_junction_on_the_way_is_found_with_either_separator()
    {
        // The real check on a real link: a junction, which needs no privilege (a symbolic link does).
        using var temp = new TempFolder("axkit-tests");
        var target = Path.Combine(temp.Path, "target");
        Directory.CreateDirectory(Path.Combine(target, "inner"));
        File.WriteAllText(Path.Combine(target, "inner", "notes.md"), "x");
        var link = Path.Combine(temp.Path, "link");
        if (McpTools.PassesLink(Path.Combine(target, "inner", "notes.md")) || !MakeJunction(link, target))
        {
            // The temporary folder is itself behind a link, or this computer makes no junction: nothing to check.
            return;
        }

        try
        {
            var through = Path.Combine(link, "inner", "notes.md");
            Assert.True(File.Exists(through));
            Assert.True(McpTools.PassesLink(through));
            Assert.True(McpTools.PassesLink(through.Replace('\\', '/')));
            Assert.True(McpTools.PassesLink(link));
            Assert.False(McpTools.PassesLink(Path.Combine(target, "inner", "notes.md").Replace('\\', '/')));

            foreach (var path in new[] { through, through.Replace('\\', '/'), Path.Combine(target, "..", "link", "inner", "notes.md") })
            {
                var (arguments, refusal) = McpTools.OpenArguments("down", path, Directory.Exists, File.Exists, McpTools.PassesLink, _ => null);
                Assert.Null(arguments);
                Assert.Contains("through a link", refusal, StringComparison.Ordinal);
            }
        }
        finally
        {
            // The junction itself, never what it leads to.
            Directory.Delete(link);
        }
    }

    /// <summary>A junction made with cmd's mklink /J; false when it could not be made.</summary>
    internal static bool MakeJunction(string link, string target)
    {
        try
        {
            var start = new System.Diagnostics.ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"))
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            start.ArgumentList.Add("/c");
            start.ArgumentList.Add("mklink");
            start.ArgumentList.Add("/J");
            start.ArgumentList.Add(link);
            start.ArgumentList.Add(target);
            // Outside call, program, Windows: cmd.exe's mklink /J, a junction under the test's own temporary folder,
            // removed by the test that made it (a test's program, never in src).
            using var process = System.Diagnostics.Process.Start(start);
            if (process is null || !process.WaitForExit(10_000))
            {
                return false;
            }

            return process.ExitCode == 0 && Directory.Exists(link);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or IOException or InvalidOperationException)
        {
            return false;
        }
    }

    /// <summary>
    /// MC-6.6: the window that answers a request writes its line, so the line's parts are read off the request and the
    /// window's own answer: the client as the request names it, the tool the request is of, and the result, an error
    /// member being a refusal.
    /// </summary>
    [Fact]
    public void The_window_s_line_names_the_client_the_tool_and_what_the_window_answered()
    {
        Assert.Equal(("Claude Code", McpTools.State, "done"), StandardRequest("state", """{"client":"Claude Code"}""", """{"title":"notes.md"}"""));
        Assert.Equal(("Claude Code", McpTools.Run, "done: ran Word wrap"), StandardRequest("run", """{"command":"wrap","client":"Claude Code"}""", """{"command":"Word wrap","ran":"Word wrap","said":[]}"""));
        Assert.Equal(("Claude Code", McpTools.Run, "asked the user: Delete"), StandardRequest("run", """{"command":"Delete","client":"Claude Code"}""", """{"command":"Delete","asked":"The window asks"}"""));
        Assert.Equal(("Claude Code", McpTools.Field, "refused or failed: axKit Tools cannot control axCalc."), StandardRequest("field", """{"field":"1","client":"Claude Code"}""", """{"error":"axKit Tools cannot control axCalc."}"""));
        Assert.Equal(("Claude Code", McpTools.DraftReport, "done"), StandardRequest("report", """{"text":"x","client":"Claude Code"}""", """{"opened":"The report form is open"}"""));
        Assert.Equal(("Claude Code", McpTools.Open, "asked the user"), StandardRequest("open", """{"arguments":["list","C:\\lists"],"client":"Claude Code"}""", """{"asked":"The user is asked"}"""));
        Assert.Equal(("Claude Code", McpTools.Open, "done"), StandardRequest("start", """{"arguments":["down"],"client":"Claude Code"}""", """{"opened":true}"""));
        Assert.Equal(("Claude Code", McpTools.Open, "not known"), StandardRequest("start", """{"arguments":["down"],"client":"Claude Code"}""", System.Text.Json.JsonSerializer.Serialize(new { error = McpTools.OpenNotKnown, notKnown = true })));
        Assert.Equal(("Claude Code", McpTools.TaskAdd, "done"), StandardRequest("app", """{"tool":"axkit_task_add","arguments":{},"client":"Claude Code"}""", """{"added":"x"}"""));

        // A program that wrote to the pipe itself: no client named, a request no tool has, an argument that is no JSON.
        Assert.Equal((McpAudit.UnnamedClient, McpTools.Text, "done"), StandardRequest("text", string.Empty, """{"text":"x"}"""));
        Assert.Equal((McpAudit.UnnamedClient, "pair", "refused or failed: unknown request pair"), StandardRequest("pair", "not json {", """{"error":"unknown request pair"}"""));
        Assert.Equal((McpAudit.UnnamedClient, "app", "done"), StandardRequest("app", "[]", "not json"));
    }

    /// <summary>The audit of a standard window's request, the window that is not sensitive.</summary>
    private static (string Client, string Tool, string Result) StandardRequest(string verb, string argument, string answer) =>
        McpAudit.OfRequest(verb, argument, answer, sensitive: false);

    /// <summary>The audit's result of a standard window's answer.</summary>
    private static string StandardResult(string tool, bool failed, string text) => McpAudit.Result(tool, failed, text, sensitive: false);

    /// <summary>The audit's result of a standard window's answer to a run.</summary>
    private static string StandardRunResult(string answer) => McpAudit.RunResult(answer, sensitive: false);

    /// <summary>
    /// Read off the sources, as the window pieces are: the window writes the line before its answer (otherwise a
    /// client that never read the answer would keep the line out) for every request but the broker's hello, with the
    /// program Windows names at the pipe's other end; the broker writes only what no window answered; and the
    /// draft report's limits are asked by the window that shows it.
    /// </summary>
    [Fact]
    public void Every_call_is_logged_by_the_window_that_answers_it()
    {
        var root = SourceTexts.RepositoryRoot();
        var channel = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "McpChannel.cs")).ReplaceLineEndings("\n");
        var answer = channel[channel.IndexOf("private void Answer(NamedPipeServerStream pipe)", StringComparison.Ordinal)..];
        answer = answer[..answer.IndexOf("\n    }\n", StringComparison.Ordinal)];
        var asked = answer.IndexOf("var answer = AnswerTo(verb, argument);", StringComparison.Ordinal);
        var written = answer.IndexOf("writer.WriteLine(answer);", StringComparison.Ordinal);
        var logged = answer.IndexOf("McpAudit.Write(client, McpAudit.Asker(UserPipe.ClientOf(pipe)), tool, argument, result);", StringComparison.Ordinal);
        Assert.True(asked >= 0 && logged > asked && written > logged, "the line is written before the answer");
        Assert.Contains("if (verb != \"hello\")", answer[asked..logged], StringComparison.Ordinal);
        // One way out of a request's answer: nothing returns before the line.
        Assert.DoesNotContain("return;", answer[answer.IndexOf("var answer = AnswerTo(verb, argument);", StringComparison.Ordinal)..], StringComparison.Ordinal);

        var broker = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "McpBroker.cs")).ReplaceLineEndings("\n");
        Assert.Equal(1, broker.Split("McpAudit.Write(").Length - 1);
        Assert.Contains("if (!_windowAnswered)\n            {", broker, StringComparison.Ordinal);
        Assert.Contains("_windowAnswered |= request != \"hello\";", broker, StringComparison.Ordinal);
        // An app the broker starts itself is its own act, whatever a window answered before.
        Assert.True(broker.IndexOf("_windowAnswered = false;\n\n        // Through the shell", StringComparison.Ordinal) > 0);
        Assert.DoesNotContain("McpReport.Refusal(", broker, StringComparison.Ordinal);

        var window = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "AxKitForm.Mcp.cs"));
        var draft = window[window.IndexOf("internal object McpDraftReport(", StringComparison.Ordinal)..];
        Assert.True(draft.IndexOf("McpReport.Refusal(text)", StringComparison.Ordinal) < draft.IndexOf("_reports.ShowReport(", StringComparison.Ordinal), "the draft's limits are asked before the form opens");
        // A draft fills the window's form, which needs control, not read alone.
        Assert.True(draft.IndexOf("if (!allowed)", StringComparison.Ordinal) is var control and > 0 && control < draft.IndexOf("_reports.ShowReport(", StringComparison.Ordinal), "the draft needs the app's control before the form opens");
        Assert.Contains("_form.McpDraftReport(text, kind, client, allowed)", File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "McpChannel.cs")), StringComparison.Ordinal);
    }

    /// <summary>
    /// Read off the window's pipe: one instance for the window's life, disconnected after each exchange and made again
    /// only after a failure, so that its name is never free between two requests; the request read under a time limit
    /// on a pipe whose reads can be cancelled; and the client's first word in the app's log only as a request the
    /// window knows.
    /// </summary>
    [Fact]
    public void The_window_s_pipe_keeps_its_instance_reads_in_time_and_logs_no_unknown_word()
    {
        var root = SourceTexts.RepositoryRoot();
        var channel = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "McpChannel.cs")).ReplaceLineEndings("\n");
        var serve = channel[channel.IndexOf("private void Serve()", StringComparison.Ordinal)..];
        serve = serve[..serve.IndexOf("\n    }\n", StringComparison.Ordinal)];
        Assert.Equal(1, serve.Split("NamedPipeServerStreamAcl.Create(").Length - 1);
        Assert.Contains("pipe ??= NamedPipeServerStreamAcl.Create(_name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous,", serve, StringComparison.Ordinal);
        // A client that leaves mid-exchange does not cost the instance: the IOException is taken before Disconnect.
        Assert.Contains("Answer(pipe);\n                    }\n                    catch (IOException)\n", serve, StringComparison.Ordinal);
        Assert.Contains("                    }\n\n                    pipe.Disconnect();", serve, StringComparison.Ordinal);
        Assert.DoesNotContain("using var pipe", serve, StringComparison.Ordinal);

        Assert.Contains("private const int ReadLimitMs = 2000;", channel, StringComparison.Ordinal);
        Assert.Contains("using var limit = new CancellationTokenSource(ReadLimitMs);\n            line = UserPipe.ReadLine(reader, limit.Token);", channel, StringComparison.Ordinal);

        foreach (var line in channel.Split('\n').Where(line => line.Contains("Log.", StringComparison.Ordinal)))
        {
            Assert.DoesNotContain("+ verb", line, StringComparison.Ordinal);
            Assert.DoesNotContain("{verb}", line, StringComparison.Ordinal);
        }

        Assert.Equal("the request run", McpAudit.LogName("run"));
        Assert.Equal("the request state", McpAudit.LogName("state"));
        Assert.Equal("an unknown request", McpAudit.LogName("pair"));
        Assert.Equal("an unknown request", McpAudit.LogName("run\nforged line"));
        Assert.Equal("an unknown request", McpAudit.LogName(string.Empty));
        // Every request the window answers is one the log knows.
        var answered = System.Text.RegularExpressions.Regex.Matches(channel, "^ +\"([a-z]+)\" => ", System.Text.RegularExpressions.RegexOptions.Multiline).Select(match => match.Groups[1].Value).Order().ToList();
        Assert.Equal(McpAudit.Requests.Order(), answered);
    }

    /// <summary>
    /// MC-6.4 (the maintainer's decision of 2026-12-02): there is no pairing, the two switches are the permission. The
    /// broker asks no window to allow a client and holds no client back, and no window answers such a request.
    /// </summary>
    [Fact]
    public void No_client_is_asked_about_the_two_switches_are_the_permission()
    {
        var root = SourceTexts.RepositoryRoot();
        foreach (var file in new[] { "McpBroker.cs", "McpChannel.cs", "AxKitToolsSetup.cs", "AxKitForm.Mcp.cs" })
        {
            var source = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", file));
            Assert.DoesNotContain("Pair(", source, StringComparison.Ordinal);
            Assert.DoesNotContain("\"pair", source, StringComparison.Ordinal);
            Assert.DoesNotContain("Forget", source, StringComparison.Ordinal);
        }

        Assert.Equal(["Apps"], typeof(McpSettings).GetProperties().Select(property => property.Name).Order());
        Assert.Equal(["Control", "Read"], typeof(McpAppSwitches).GetProperties().Select(property => property.Name).Order());
    }

    [Fact]
    public void The_log_line_hashes_the_arguments_and_keeps_to_one_line()
    {
        var line = McpAudit.Line(new DateTime(2026, 10, 24, 21, 5, 3), "Claude\nforged line", @"C:\x\claude.exe", "axkit_open", """{"app":"down"}""", "done");
        Assert.DoesNotContain('\n', line);
        Assert.DoesNotContain("down\"", line, StringComparison.Ordinal);
        Assert.StartsWith("2026-10-24 21:05:03  Claude forged line (C:\\x\\claude.exe)  axkit_open  args ", line, StringComparison.Ordinal);
        Assert.Equal(McpAudit.Hash("""{"app":"down"}"""), McpAudit.Hash("""{"app":"down"}"""));
        Assert.Equal(16, McpAudit.Hash("x").Length);
    }

    [Fact]
    public void The_log_names_a_command_that_ran_without_a_recent_file_s_path_and_keeps_an_account_path_out_of_a_refusal()
    {
        // The name is the label in the window's answer, never the client's argument.
        Assert.Equal("done: ran Word wrap", StandardResult(McpTools.Run, failed: false, """{"command":"Word wrap","ran":"Word wrap","said":["Claude ran Word wrap"]}"""));
        Assert.Equal("done: ran 1. notes.md", StandardResult(McpTools.Run, failed: false, "{\n  \"command\": \"1. notes.md (C:\\\\Work\\\\notes.md)\",\n  \"ran\": \"1. notes.md (C:\\\\Work\\\\notes.md)\"\n}"));
        Assert.Equal("done", StandardResult(McpTools.Open, failed: false, "opened"));
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var refused = StandardResult(McpTools.Open, failed: true, $"There is no file or folder at {profile}\\secret plans.md\nsecond line");
        Assert.StartsWith("refused or failed: There is no file or folder at ", refused, StringComparison.Ordinal);
        Assert.DoesNotContain(profile, refused, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("second line", refused, StringComparison.Ordinal);
    }

    /// <summary>
    /// An <c>axkit_open</c> whose outcome is not known is never written "refused or failed", since the app may have
    /// opened; and one that only asked the user is never written "done", since nothing opens before the user's yes.
    /// </summary>
    [Fact]
    public void The_log_says_of_an_open_what_became_of_it()
    {
        Assert.Equal("not known", StandardResult(McpTools.Open, failed: true, McpTools.OpenNotKnown));
        Assert.Equal("asked the user", StandardResult(McpTools.Open, failed: false, "{\n  \"asked\": \"The user is asked in this axDown window whether to open axList; it opens only if they choose Open.\"\n}"));
        Assert.True(McpTools.OpenWasAsked("{\"asked\":\"The user is asked\"}"));
        Assert.False(McpTools.OpenWasAsked("Opened down notes.md."));
        Assert.False(McpTools.OpenWasAsked("{\"opened\":true}"));
        Assert.Equal("done", StandardResult(McpTools.Open, failed: false, "Opened down notes.md."));
        Assert.StartsWith("refused or failed: ", StandardResult(McpTools.Open, failed: true, "The app did not start."), StringComparison.Ordinal);
        // The words of another tool that happen to be these are that tool's failure.
        Assert.StartsWith("refused or failed: ", StandardResult(McpTools.Run, failed: true, McpTools.OpenNotKnown), StringComparison.Ordinal);
    }

    /// <summary>
    /// A request the window took up and did not finish in time may have been done: its line says "not known", in a
    /// sensitive window too, for every request, as an open's does, never "refused or failed".
    /// </summary>
    [Fact]
    public void The_log_says_not_known_of_a_request_the_window_did_not_finish()
    {
        var answer = System.Text.Json.JsonSerializer.Serialize(new { error = McpTools.RequestNotKnown, notKnown = true });
        Assert.Equal(("Claude Code", McpTools.Run, "not known"), StandardRequest("run", """{"command":"Word wrap","client":"Claude Code"}""", answer));
        Assert.Equal(("Claude Code", McpTools.Field, "not known"), StandardRequest("field", """{"field":"Find","client":"Claude Code"}""", answer));
        Assert.Equal(("Claude Code", McpTools.State, "not known"), StandardRequest("state", """{"client":"Claude Code"}""", answer));
        // A typed data tool's request (MC-8.5): an item that may have been added is never logged as refused.
        Assert.Equal(("Claude Code", McpTools.TaskAdd, "not known"), StandardRequest("app", """{"tool":"axkit_task_add","arguments":{},"client":"Claude Code"}""", answer));
        Assert.Equal("not known", McpAudit.Result(McpTools.Run, failed: true, McpTools.RequestNotKnown, sensitive: true));
        // The broker's own line when the request went and no answer came in its time (McpBroker.Ask).
        Assert.Equal("not known", McpAudit.Result(McpTools.Run, failed: true, McpTools.NoAnswer(sent: true), sensitive: false));
        // The refusal of a request never taken up stays one.
        Assert.StartsWith("refused or failed: ", StandardResult(McpTools.Run, failed: true, "The window is busy and did not answer in time; nothing was done. Ask again in a moment."), StringComparison.Ordinal);
        Assert.Contains("is not known", McpTools.RequestNotKnown, StringComparison.Ordinal);
    }

    /// <summary>
    /// Read off the window's pipe, where no window can be made busy in a test: a request the window's thread never
    /// took up is refused as nothing done; one it took up and did not finish, or a run whose command was posted
    /// already, is answered as not known, in the shape of an open's (<c>notKnown</c>).
    /// </summary>
    [Fact]
    public void A_request_the_window_took_up_and_did_not_finish_is_not_known()
    {
        var channel = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "McpChannel.cs")).ReplaceLineEndings("\n");
        var onWindow = channel[channel.IndexOf("private T OnWindow<T>(Func<T> read, bool begun = false)", StringComparison.Ordinal)..];
        onWindow = onWindow[..onWindow.IndexOf("\n    }\n", StringComparison.Ordinal)];
        // Given up before the window took it: nothing done, unless the request had begun to act.
        Assert.Contains("if (Interlocked.CompareExchange(ref state, 2, 0) == 0)\n            {", onWindow, StringComparison.Ordinal);
        Assert.Contains("throw begun ? new OutcomeNotKnownException() : new TimeoutException(", onWindow, StringComparison.Ordinal);
        // Taken up and not finished in the second wait: not known.
        Assert.Contains("if (!call.AsyncWaitHandle.WaitOne(WindowWait))\n            {\n                // Taken up and still at work: it may yet be done.\n                throw new OutcomeNotKnownException();", onWindow, StringComparison.Ordinal);

        Assert.Contains("catch (OutcomeNotKnownException)", channel, StringComparison.Ordinal);
        Assert.Contains("return JsonSerializer.Serialize(new { error = McpTools.RequestNotKnown, notKnown = true }, Plain);", channel, StringComparison.Ordinal);
        Assert.Equal(1, channel.Split("nothing was done. Ask again in a moment.").Length - 1);

        // A run's second half comes after its command was posted; its first half has begun nothing. Given up, it keeps
        // what the first half knew (the label, whether the user is asked), and a sensitive window gives nothing it said.
        Assert.Contains("OnWindow(() => _form.McpAfterRun(ticket), begun: true)", channel, StringComparison.Ordinal);
        Assert.Equal(1, channel.Split("begun: true").Length - 1);
        Assert.Contains("return McpRun.RunAnswer(label, asked, null, null, null, _form.Sensitive ? [] : said, null, null, false, null).ToJsonString(RunAnswer);", channel, StringComparison.Ordinal);

        // A typed data tool taken up and not finished answers as every request does.
        var app = channel[channel.IndexOf("private string App(string argument)", StringComparison.Ordinal)..];
        app = app[..app.IndexOf("\n    }\n", StringComparison.Ordinal)];
        Assert.Contains("return JsonSerializer.Serialize(new { error = McpTools.RequestNotKnown, notKnown = true }, RunAnswer);", app, StringComparison.Ordinal);
    }

    /// <summary>
    /// A run whose second half is not known keeps what its first half knew (McpRun.RunAnswer): the label and "unknown",
    /// which the log writes "not known", or "asked" for a command the user is asked about.
    /// </summary>
    [Fact]
    public void A_run_not_known_after_its_command_was_posted_keeps_its_label()
    {
        var posted = McpRun.RunAnswer("Word wrap", false, null, null, null, ["Claude ran Word wrap"], null, null, false, null).ToJsonString();
        Assert.Contains("Whether Word wrap ran is not known yet", posted, StringComparison.Ordinal);
        Assert.Equal("not known", McpAudit.RunResult(posted, sensitive: false));
        var asked = McpRun.RunAnswer("Delete", true, null, null, null, [], null, null, false, null).ToJsonString();
        Assert.Equal("asked the user: Delete", McpAudit.RunResult(asked, sensitive: false));
    }

    /// <summary>
    /// MC-6.3: the broker gives up on a window before the window may have finished (10 s, 25 s against the window's own
    /// waits): a request that went is not known, and only one that never went is "The window did not answer.".
    /// </summary>
    [Fact]
    public void The_broker_says_not_known_of_a_request_that_went_and_got_no_answer()
    {
        Assert.Equal(McpTools.RequestNotKnown, McpTools.NoAnswer(sent: true));
        Assert.Equal("The window did not answer.", McpTools.NoAnswer(sent: false));
        Assert.StartsWith("refused or failed: ", StandardResult(McpTools.Run, failed: true, McpTools.NoAnswer(sent: false)), StringComparison.Ordinal);
        var broker = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "McpBroker.cs")).ReplaceLineEndings("\n");
        var ask = broker[broker.IndexOf("private static McpResult Ask(string pipe, string request, int timeoutMs = AnswerMs)", StringComparison.Ordinal)..];
        ask = ask[..ask.IndexOf("\n    }\n", StringComparison.Ordinal)];
        Assert.Contains("var answer = Exchange(pipe, request, timeoutMs, out var sent);", ask, StringComparison.Ordinal);
        Assert.Contains("return new McpResult(McpTools.NoAnswer(sent), true);", ask, StringComparison.Ordinal);
        Assert.DoesNotContain("\"The window did not answer.\"", broker, StringComparison.Ordinal);
    }

    /// <summary>
    /// And around the open, read off the sources where nothing pure decides: each time the window gives a start up
    /// its log says so, and the broker counts a request as sent only once its line has gone to the window's pipe.
    /// </summary>
    [Fact]
    public void A_start_given_up_is_logged_and_a_request_counts_as_sent_after_its_write()
    {
        var root = SourceTexts.RepositoryRoot();
        var channel = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "McpChannel.cs")).ReplaceLineEndings("\n");
        var start = channel[channel.IndexOf("private string StartApp(string argument)", StringComparison.Ordinal)..];
        start = start[..start.IndexOf("\n    }\n", StringComparison.Ordinal)];
        Assert.Equal(2, start.Split("Log.Info(").Length - 1);
        // The app given up, the app that did not start, and an app whose door of axKit Tools is closed.
        Assert.Equal(3, start.Split("return JsonSerializer.Serialize(new { error = ").Length - 1);

        var broker = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "McpBroker.cs")).ReplaceLineEndings("\n");
        Assert.Contains("writer.WriteLine(request);\n            sent = true;", broker, StringComparison.Ordinal);
        Assert.Equal(1, broker.Split("sent = true;").Length - 1);
    }

    [Fact]
    public void The_log_says_ran_only_of_a_command_the_window_ran()
    {
        // Not every run without an error is "done: ran": not one only asked of the user, one the user answered No to
        // later, or one that did not run or is not known.
        Assert.Equal("asked the user: Delete", StandardRunResult("""{"command":"Delete","asked":"The window asks the user whether to run Delete; the user answers there, and axkit_window_said tells what came of it.","said":[]}"""));
        Assert.Equal("not run: Find", StandardRunResult("""{"command":"Find","notRun":"Find did not run: the user was working in the window.","said":[]}"""));
        Assert.Equal("not known", StandardRunResult("""{"command":"Find","unknown":"Whether Find ran is not known yet: axkit_window_said tells.","said":[]}"""));
        Assert.Equal("not known", StandardRunResult("""{"command":"Find","said":[],"closed":"The window closed; whether the command ran is not known."}"""));
        Assert.Equal("not known", StandardRunResult("""{"closed":"The window closed; whether the command ran is not known."}"""));
        Assert.Equal("not known", StandardRunResult("ran"));
        Assert.Equal("not known", StandardRunResult("[\"ran\"]"));
        // The label is the window's: an answer of before, without the command, names what ran by its "ran".
        Assert.Equal("done: ran Word wrap", StandardRunResult("""{"ran":"Word wrap"}"""));
        Assert.Equal("asked the user: Delete", StandardResult(McpTools.Run, failed: false, """{"command":"Delete","asked":"asked"}"""));
    }

    [Fact]
    public void A_run_whose_door_closed_while_its_answer_listened_says_what_ran_and_nothing_of_the_window()
    {
        // A tool's run of axClipboard's Hide closes the door before the answer's second half; were the answer the refusal
        // alone, the log would write "refused or failed" though Hide ran.
        var closed = McpRun.Closed(Dispatch.AxClipboard);
        string[] said = ["Claude ran Hide", "what the window said"];
        var answer = McpRun.RunAnswer("Hide", asked: false, ran: true, notRun: null, textNote: null, said, notice: "Hotkey", noticeText: "the notice text", dialog: true, closed);
        Assert.Equal("""{"command":"Hide","ran":"Hide","closed":"axKit Tools are closed for axClipboard, a sensitive app: only the user opens it, in its window: Session, Open this window to axKit Tools."}""", answer.ToJsonString());
        Assert.False(answer.ContainsKey("error"));
        Assert.Equal("done: ran Hide", StandardRequest("run", """{"command":"Hide","client":"claude-code"}""", answer.ToJsonString()).Result);
        // The refusal alone is what the log takes for a refusal.
        Assert.StartsWith("refused or failed", StandardRequest("run", """{"command":"Hide"}""", new System.Text.Json.Nodes.JsonObject { ["error"] = closed }.ToJsonString()).Result, StringComparison.Ordinal);

        // A run that did not run, or is not known, keeps that, with the refusal and nothing of the window.
        var notRun = McpRun.RunAnswer("Hide", asked: false, ran: false, notRun: "the window showed the user a question first", textNote: null, said, notice: null, noticeText: null, dialog: false, closed);
        Assert.Equal("Hide did not run: the window showed the user a question first.", McpProtocol.Text(notRun["notRun"]));
        Assert.Equal("not run: Hide", StandardRunResult(notRun.ToJsonString()));
        var unknown = McpRun.RunAnswer("Hide", asked: false, ran: null, notRun: null, textNote: null, said, notice: null, noticeText: null, dialog: false, closed);
        Assert.Equal("Whether Hide ran is not known.", McpProtocol.Text(unknown["unknown"]));
        foreach (var shaped in new[] { notRun, unknown })
        {
            Assert.False(shaped.ContainsKey("said") || shaped.ContainsKey("notice") || shaped.ContainsKey("noticeText") || shaped.ContainsKey("dialog"));
            Assert.Equal(closed, McpProtocol.Text(shaped["closed"]));
        }

        // With the door still open, the whole answer.
        var open = McpRun.RunAnswer("Hide", asked: false, ran: true, notRun: null, textNote: null, said, notice: "Hotkey", noticeText: "the notice text", dialog: true, closed: null);
        Assert.Equal("""{"command":"Hide","ran":"Hide","said":["Claude ran Hide","what the window said"],"notice":"Hotkey","noticeText":"the notice text","dialog":"The window shows the user a Windows dialog."}""", open.ToJsonString());
        Assert.Equal("Whether Find ran is not known yet: axkit_window_said tells.", McpProtocol.Text(McpRun.RunAnswer("Find", false, null, null, null, [], null, null, false, null)["unknown"]));
        Assert.Equal("The window asks the user whether to run Delete; the user answers there, and axkit_window_said tells what came of it.", McpProtocol.Text(McpRun.RunAnswer("Delete", true, null, null, null, [], null, null, false, null)["asked"]));

        // A window that closed while the answer listened: what it said, but never a sensitive window's.
        Assert.Equal("""{"command":"Hide","closed":"The window closed; whether the command ran is not known."}""", McpRun.GoneAnswer("Hide", said, sensitive: true).ToJsonString());
        Assert.Equal("""{"command":"Find","said":["Claude ran Find","what the window said"],"closed":"The window closed; whether the command ran is not known."}""", McpRun.GoneAnswer("Find", ["Claude ran Find", "what the window said"], sensitive: false).ToJsonString());
    }

    [Fact]
    public void The_broker_asks_the_apps_door_again_just_before_it_starts_the_app()
    {
        // Were the door read once, before a window is asked, a window's refusal on a door closed since then would read
        // as "not started", and the broker would start the app.
        var broker = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "McpBroker.cs")).ReplaceLineEndings("\n");
        var open = broker[broker.IndexOf("private static McpResult Open(", StringComparison.Ordinal)..];
        open = open[..open.IndexOf("\n    }\n", StringComparison.Ordinal)];
        const string Asked = "if (McpAccess.Of(arguments[0]) == ToolsAccess.None)\n        {\n            return new McpResult(McpRun.Closed(arguments[0]), true);\n        }";
        var first = open.IndexOf(Asked, StringComparison.Ordinal);
        var again = open.IndexOf(Asked, first + 1, StringComparison.Ordinal);
        Assert.True(first >= 0 && again > first, "Open asks the app's door twice, with the door's own refusal");
        Assert.True(open.IndexOf("McpTools.StartOutcomeOf(", StringComparison.Ordinal) < again, "the second read comes after the window was asked");
        Assert.True(again < open.IndexOf("Process.Start(start)", StringComparison.Ordinal), "and before the broker starts the app");
    }

    /// <summary>
    /// Bundle AX-5.6, MC-6.1: the setting's file is plain data. What it says of a standard app is used, whoever wrote
    /// it; a seal an earlier version wrote is passed over, and so is the list of clients an earlier version kept
    /// (MC-6.4: each app's switches are the permission, no client is allowed one by one).
    /// </summary>
    [Fact]
    public void The_setting_is_plain_data_a_hand_edit_is_used_and_an_old_seal_and_clients_list_are_passed_over()
    {
        using var temp = new TempFolder("axkit-tests");
        var file = temp.File("mcp.json", """{"apps": {"down": {"read": true, "control": true}}, "seal": "c2VhbCBvZiBhbiBlYXJsaWVyIHZlcnNpb24=", "clients": [{"program": "C:\\Tools\\claude.exe", "name": "Claude Code", "paired": "2026-10-24 21:00"}, {"name": "no program"}, null]}""");
        var settings = SettingsFile.Load<McpSettings>(file, out var error);
        Assert.Null(error);
        Assert.Equal(ToolsAccess.ReadAndControl, McpAccess.AccessIn(settings, Dispatch.AxDown));

        // No file: every door closed.
        var none = McpAccess.Load(Path.Combine(temp.Path, "none.json"));
        Assert.Empty(none.Apps);
        Assert.False(McpAccess.AnyReadIn(none));
    }

    /// <summary>
    /// axkit_open hands the start of an app to an open axKit window before the broker starts it itself (MC-6.5): the
    /// broker is a child of the AI assistant, and over axChatCloud's stream everything under Claude Code is ended together,
    /// so that an axDown the broker started would go with a restart of Claude, its unsaved text lost.
    /// The window starts only what needs no question: an app that is asked first is refused there. Read in the
    /// source, since nothing but a run under Claude Code's own process tree shows it.
    /// </summary>
    [Fact]
    public void An_app_an_AI_assistant_opens_is_started_by_a_window_where_one_is_open()
    {
        var root = SourceTexts.RepositoryRoot();
        var broker = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "McpBroker.cs"));
        var handed = broker.IndexOf("\"start \" + JsonSerializer.Serialize(new { arguments, client })", StringComparison.Ordinal);
        var own = broker.IndexOf("using var process = Process.Start(start);", StringComparison.Ordinal);
        Assert.True(handed >= 0 && own > handed, "the window is asked before the broker starts the app itself");

        Assert.Contains("\"start\" => StartApp(argument),", File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "McpChannel.cs")), StringComparison.Ordinal);
        var window = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "AxKitForm.Mcp.cs"));
        var start = window.IndexOf("internal object McpStartApp(", StringComparison.Ordinal);
        Assert.True(start >= 0);
        var body = window[start..window.IndexOf("return new { opened = true };", start, StringComparison.Ordinal)];
        Assert.Contains("McpTools.OpenArguments(", body, StringComparison.Ordinal);
        Assert.True(body.IndexOf("McpTools.AsksFirst(", StringComparison.Ordinal) < body.IndexOf("WindowMenu.StartKept(", StringComparison.Ordinal), "an app asked first is refused before anything starts");
    }

    [Fact]
    public void A_path_shown_for_the_users_yes_shows_its_hidden_characters()
    {
        // The folder of "Open axList on ..." shows its hidden characters, never only as given.
        Assert.Equal(" on D:\\work\\lists‹U+200B›", McpTools.OpenWhere("D:\\work\\lists\u200B"));
        Assert.Equal(" on D:\\work\\lists", McpTools.OpenWhere(@"D:\work\lists"));
        Assert.Equal(string.Empty, McpTools.OpenWhere(null));
        var root = SourceTexts.RepositoryRoot();
        Assert.Contains("var where = McpTools.OpenWhere(path);", File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "AxKitForm.Mcp.cs")), StringComparison.Ordinal);
    }

    [Fact]
    public void A_window_nobody_sees_and_a_question_that_waits_stand_in_the_way_of_axKit_Tools()
    {
        // Read off the sources, as the window pieces are (no test makes a window).
        var root = SourceTexts.RepositoryRoot();

        // MC-6.2: a hotkey window running in the background is no open window to axKit Tools, so "Open axList?" and a
        // drafted report never open where nobody sees them. The refusal comes before any request is carried out, the
        // broker's hello included.
        var channel = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "McpChannel.cs"));
        // Asked on the window's thread, and again in Execute at the read.
        var hidden = channel.IndexOf("if (!OnWindow(() => _form.Visible))", StringComparison.Ordinal);
        Assert.Contains("        if (!_form.Visible)\n        {\n            return JsonSerializer.Serialize(new { error = HiddenWindow }, Plain);", channel.ReplaceLineEndings("\n"), StringComparison.Ordinal);
        var carriedOut = channel.IndexOf("return verb switch", StringComparison.Ordinal);
        Assert.True(hidden >= 0 && hidden < carriedOut);
        Assert.Contains("new { error = HiddenWindow }", channel[hidden..carriedOut], StringComparison.Ordinal);
        Assert.Contains("internal const string HiddenWindow = \"This window is hidden", channel, StringComparison.Ordinal);

        // MC-7.3: the list of an AI's request that waits for the user's answer is a notice to the gate, so that no
        // further run goes on under it; its refusal has its own words, since it has no title.
        var window = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "AxKitForm.Mcp.cs"));
        // So is a request a window holds to show later (axTerminal's screen view, AT-9.11), with the same words. And a
        // question of the program under the window, with its own words.
        Assert.Contains("NoticeOpen = NoticeOpen || OfferedRequestShown || OfferedRequestHeld || ProgramAsks,", window, StringComparison.Ordinal);
        Assert.Contains(": OfferedRequestShown || OfferedRequestHeld ? McpRun.RequestWaits\n        : ProgramAsks ? McpRun.ProgramAsks", window.ReplaceLineEndings("\n"), StringComparison.Ordinal);
        var terminal = File.ReadAllText(Path.Combine(root, "src", "AxTerminal", "TerminalForm.Screen.cs"));
        Assert.Contains("protected override bool OfferedRequestHeld => base.OfferedRequestHeld || _heldRequest is not null;", terminal, StringComparison.Ordinal);
        // And a request a conversation window holds behind the message being typed (MC-7.3b), in every such window.
        var conversation = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "ConversationForm.Requests.cs"));
        Assert.Contains("protected override bool OfferedRequestHeld => _requestWait.Waiting;", conversation, StringComparison.Ordinal);
        // The field's Enter shows it and is consumed, before any command or handler of the window could send the field.
        var keys = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "ConversationForm.cs")).ReplaceLineEndings("\n");
        var enter = keys.IndexOf("if (ShowWaitingRequest(RequestShowing.AtEnter))\n            {\n                return true;", StringComparison.Ordinal);
        Assert.True(enter > 0 && enter < keys.IndexOf("return base.ProcessCmdKey(ref msg, keyData);", enter, StringComparison.Ordinal),
            "ConversationForm.ProcessCmdKey shows a waiting request at the field's Enter and takes the key, before the window's own Enter");
        Assert.StartsWith("The window asks the user about a command an AI assistant asked to run", McpRun.RequestWaits, StringComparison.Ordinal);
        Assert.Equal(CommandRefusal.Notice, CommandGate.Window(CommandOrigin.ToolCaller, new CommandState { NoticeOpen = true }));
    }

    [Fact]
    public void Claude_Code_gets_this_AxKit_for_every_folder_an_earlier_entry_removed_first()
    {
        Assert.Equal(["mcp", "remove", "--scope", "user", "axkit"], McpClaudeCode.RemoveArguments(McpClaudeCode.ServerName));
        // The entry of up to 4.0.0, when the bundle was Axit, goes the same way (B-16).
        Assert.Equal(["mcp", "remove", "--scope", "user", "axit"], McpClaudeCode.RemoveArguments(McpClaudeCode.OldServerName));
        Assert.Equal(["mcp", "add", "--scope", "user", "axkit", "--", @"D:\AxKit\AxKit.exe", "mcp"], McpClaudeCode.AddArguments(@"D:\AxKit\AxKit.exe"));
        Assert.Equal("claude mcp add --scope user axkit -- \"D:\\AxKit\\AxKit.exe\" mcp", McpClaudeCode.AddCommandLine(@"D:\AxKit\AxKit.exe"));
    }

    /// <summary>MC-6.9: the file of Claude Code's --mcp-config, for a conversation that loads axKit Tools by itself.</summary>
    [Fact]
    public void A_conversation_gets_this_AxKit_through_a_config_file_only_when_asked_and_the_tools_are_on()
    {
        var json = System.Text.Json.Nodes.JsonNode.Parse(McpClaudeCode.ConfigText(@"D:\Ax Kit\AxKit.exe"))!;
        var server = json["mcpServers"]![McpClaudeCode.ServerName]!;
        Assert.Equal("stdio", (string?)server["type"]);
        Assert.Equal(@"D:\Ax Kit\AxKit.exe", (string?)server["command"]);
        Assert.Equal(["mcp"], server["args"]!.AsArray().Select(argument => (string?)argument));
        // Loaded before the first request, so that a first message already has the tools (live script 60).
        Assert.True((bool?)server["alwaysLoad"]);
        // One server and nothing else: no environment, no second entry.
        Assert.Single(json["mcpServers"]!.AsObject());

        Assert.Equal(["--mcp-config", @"C:\x\claude-mcp.json"], McpClaudeCode.SessionArguments(toolsOn: true, userNamesServer: false, @"C:\x\claude-mcp.json"));
        // Off, the consent's gate: nothing; and nothing when the user's own Claude Code names the server already (MC-6.8).
        Assert.Empty(McpClaudeCode.SessionArguments(toolsOn: false, userNamesServer: false, @"C:\x\claude-mcp.json"));
        Assert.Empty(McpClaudeCode.SessionArguments(toolsOn: true, userNamesServer: true, @"C:\x\claude-mcp.json"));
        Assert.Empty(McpClaudeCode.SessionArguments(toolsOn: false, userNamesServer: true, @"C:\x\claude-mcp.json"));

        // MC-6.8's entry, the user scope's mcpServers, is found by its name alone; another scope or name is not it.
        Assert.True(McpClaudeCode.NamesServer("""{"mcpServers": {"axkit": {"type": "stdio", "command": "x", "args": ["mcp"]}}}"""));
        Assert.True(McpClaudeCode.NamesServer("""{"numStartups": 3, "mcpServers": {"other": {}, "axkit": {},}}"""));
        Assert.False(McpClaudeCode.NamesServer("""{"mcpServers": {"axit": {}, "AxKit2": {}}}"""));
        Assert.False(McpClaudeCode.NamesServer("""{"projects": {"C:/p": {"mcpServers": {"axkit": {}}}}}"""));
        Assert.False(McpClaudeCode.NamesServer("""{"mcpServers": ["axkit"]}"""));
        Assert.False(McpClaudeCode.NamesServer("not json {"));
        Assert.False(McpClaudeCode.NamesServer("[]"));
        Assert.False(McpClaudeCode.NamesServer(null));
        Assert.False(McpClaudeCode.NamesServer(""));

        // The file is the profile's, or the one in Claude Code's CLAUDE_CONFIG_DIR when that is a full path.
        Assert.Equal(@"C:\home\.claude.json", McpClaudeCode.UserFile(@"C:\home", null));
        Assert.Equal(@"D:\cc\.claude.json", McpClaudeCode.UserFile(@"C:\home", @" D:\cc "));
        Assert.Equal(@"C:\home\.claude.json", McpClaudeCode.UserFile(@"C:\home", "relative"));

        using var temp = new TempFolder("axkit-mcp-config");
        var file = Path.Combine(temp.Path, "AxKit", "claude-mcp.json");
        Assert.True(McpClaudeCode.WriteConfig(file, @"D:\AxKit\AxKit.exe"));
        Assert.False(McpClaudeCode.WriteConfig(file, @"D:\AxKit\AxKit.exe"));
        // Another program file (another build, a copy that moved): written again.
        Assert.True(McpClaudeCode.WriteConfig(file, @"E:\dev\AxKit.exe"));
        Assert.Contains(@"E:\\dev\\AxKit.exe", File.ReadAllText(file), StringComparison.Ordinal);
    }

    [Fact]
    public void The_typed_data_tools_are_listed_and_never_of_a_sensitive_app()
    {
        // MC-8.1, MC-4.5: each app tool is a tool of the list, of an app of Dispatch.Apps, and never a sensitive app's.
        foreach (var (tool, (app, _)) in McpTools.AppTools)
        {
            Assert.Contains(tool, McpTools.All.Select(listed => listed.Name));
            Assert.Contains(app, Dispatch.Apps.Select(known => known.Verb));
            Assert.False(Dispatch.Of(app).Sensitive, app);
        }

        // MC-8.3: only the add changes anything; reading never needs the run switch.
        Assert.Equal([McpTools.TaskAdd], McpTools.AppTools.Where(pair => pair.Value.Changes).Select(pair => pair.Key));
        var add = McpTools.All.Single(listed => listed.Name == McpTools.TaskAdd).InputSchema;
        Assert.Equal(["list", "title"], add["required"]!.AsArray().Select(name => name!.GetValue<string>()));
    }

    [Fact]
    public void A_refusal_names_the_app_and_where_its_switch_is()
    {
        // MC-6.4, MC-7.2: the words a program gets, word for word, by the app's verb in any case.
        Assert.Equal("axKit Tools are closed for axCalc: axKit menu, axKit Tools, axKit Tools can read this app.", McpRun.Closed(Dispatch.AxCalc));
        Assert.Equal("axKit Tools cannot control axCalc: axKit menu, axKit Tools, axKit Tools can control this app.", McpRun.ControlOff("CALC"));
        // A sensitive window's door is in its Session menu (the maintainer's decision of 2026-12-03).
        Assert.Equal("axKit Tools are closed for axPass, a sensitive app: only the user opens it, in its window: Session, Open this window to axKit Tools.", McpRun.Closed(Dispatch.AxPass));
        Assert.Equal("axKit Tools cannot control axClipboard, a sensitive app: only the user opens it for control, in its window: Session, Close this window to axKit Tools, then Session, Open this window to axKit Tools, Read and control.", McpRun.ControlOff(Dispatch.AxClipboard));
        Assert.Throws<ArgumentException>(() => McpRun.Closed("no such app"));
    }

    [Fact]
    public void A_command_chosen_inside_a_tools_run_is_refused_in_the_gates_words_for_the_tool()
    {
        // The gate's cell for the tool decides a second command; its words say why.
        Assert.Equal(CommandAnswer.AsksFirst, CommandGate.Decide(CommandOrigin.ToolCaller, CommandMark.Act, new CommandState()).Answer);
        Assert.Equal(CommandRefusal.Withheld, CommandGate.Decide(CommandOrigin.ToolCaller, CommandMark.Read, new CommandState { NeverForAxKitTools = true }).Why);
        Assert.Equal(CommandAnswer.RunsAndIsSaid, CommandGate.Decide(CommandOrigin.ToolCaller, CommandMark.Change, new CommandState()).Answer);
        Assert.Equal("it was chosen inside an AI assistant's run, and it is never run through axKit Tools", McpRun.SecondCommand(CommandRefusal.Withheld));
        Assert.Equal("it was chosen inside an AI assistant's run, and it acts outside the window, which only you choose", McpRun.SecondCommand(CommandRefusal.None));
        Assert.Equal("Command palette not opened: it is never opened through axKit Tools", McpRun.PaletteNotForTools);
    }

    [Fact]
    public void No_draft_opens_in_a_sensitive_window()
    {
        // Its report says nothing of what the window holds is in it; a draft could hold it.
        Assert.Equal("No draft opens in axPass, a sensitive app: its report holds nothing of what its window shows, and a draft could.", McpReport.SensitiveRefusal("axPass"));
        var root = SourceTexts.RepositoryRoot();
        var form = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "AxKitForm.Mcp.cs")).ReplaceLineEndings("\n");
        var start = form.IndexOf("internal object McpDraftReport(", StringComparison.Ordinal);
        var body = form[start..form.IndexOf("\n    }\n", start, StringComparison.Ordinal)];
        Assert.True(body.IndexOf("if (Sensitive)", StringComparison.Ordinal) is var refused and >= 0 && refused < body.IndexOf("_reports.ShowReport(", StringComparison.Ordinal), "McpDraftReport refuses in a sensitive window before the form opens");

        // And a tool's question in a sensitive window is kept in the recent actions without what it would act on and
        // without the run's text, as a list and as a notice's title; in any window without what it would send.
        Assert.Contains("Recorded = McpRun.QuestionRecorded(Sensitive, client, label, menu, opens, AppName, sends: payload is not null, toolName),", form, StringComparison.Ordinal);
        Assert.Contains("Recent.Add(RecentActionKind.Notice, RecentActions.NoticeText(Sensitive, request.Name, request.Recorded)", form, StringComparison.Ordinal);
        Assert.Contains("var title = McpRun.AskTitleIn(Sensitive, client, label, menu, text);\n        ShowNotice(new Notice(title, request.Text,", form, StringComparison.Ordinal);
        Assert.Contains("Kind = EventKind.AiAsksToRun,\n            Recorded = title,", form, StringComparison.Ordinal);
    }

    [Fact]
    public void A_draft_goes_to_the_newest_window_that_is_not_a_sensitive_apps()
    {
        // A sensitive window refuses every draft, so the broker passes it over; with none left, the answer says what to
        // open (a standard window whose door is closed is not found either). tests/scripts/mcp/09-sensitive-door.txt
        // plays both: none left, and a standard window behind.
        Assert.Equal("No window can take a draft: open an axKit window that is not a sensitive app's and that axKit Tools can control.", McpReport.NoWindow);
        var broker = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "McpBroker.cs")).ReplaceLineEndings("\n");
        var start = broker.IndexOf("if (tool == McpTools.DraftReport)", StringComparison.Ordinal);
        var draft = broker[start..broker.IndexOf("\n        }\n", start, StringComparison.Ordinal)];
        Assert.Contains("Windows().FirstOrDefault(window => Dispatch.ByName(window.App) is { Sensitive: false } app && McpAccess.Of(app.Verb) == ToolsAccess.ReadAndControl)", draft, StringComparison.Ordinal);
        Assert.Contains("McpReport.NoWindow", draft, StringComparison.Ordinal);
        Assert.DoesNotContain("Windows().FirstOrDefault() is", draft, StringComparison.Ordinal);
    }

    [Fact]
    public void A_sensitive_windows_recent_actions_keep_a_tools_question_without_its_target_or_text()
    {
        // The recorded name leaves out the target and the text, and so does the notice's title, which every notice
        // leaves in the recent actions.
        const string Text = "the surprise party list";
        var recorded = McpRun.AskRecorded(sensitive: true, "Claude Code", "&Find...", "Search");
        Assert.NotNull(recorded);
        Assert.DoesNotContain("surprise", recorded, StringComparison.Ordinal);
        Assert.DoesNotContain("with the text", recorded, StringComparison.Ordinal);
        Assert.Equal(McpRun.AskName(McpRun.SensitiveSpeaker, "&Find...", "Search", string.Empty), recorded);
        Assert.Null(McpRun.AskRecorded(sensitive: false, "Claude Code", "&Find...", "Search"));

        Assert.Equal("Automation request: an AI assistant asks to run Find", McpRun.AskTitleIn(sensitive: true, "Claude Code", "&Find...", "Search", Text));
        Assert.Equal(McpRun.AskTitle("Claude Code", "&Find...", Text), McpRun.AskTitleIn(sensitive: false, "Claude Code", "&Find...", "Search", Text));
        Assert.Contains("surprise", McpRun.AskTitleIn(sensitive: false, "Claude Code", "&Find...", "Search", Text), StringComparison.Ordinal);
    }

    [Fact]
    public void A_sensitive_windows_recent_actions_keep_no_name_a_tool_gave_itself()
    {
        // The client's name is forty characters of the tool's choosing, which a sensitive window's recent actions would
        // carry into a report; there a fixed speaker stands in for it, and the notice's text, which is not kept, names
        // the tool.
        const string Client = "my bank 1234 5678 lives in this name";
        Assert.Equal("An AI assistant", McpRun.SensitiveSpeaker);
        var recorded = McpRun.AskRecorded(sensitive: true, Client, "&Hide", "Session");
        Assert.NotNull(recorded);
        Assert.DoesNotContain("1234", recorded, StringComparison.Ordinal);
        Assert.Contains("An AI assistant asks to run this window's command Hide (Session).", recorded, StringComparison.Ordinal);
        Assert.Equal("Automation request: an AI assistant asks to run Hide", McpRun.AskTitleIn(sensitive: true, Client, "&Hide", "Session", null));
        Assert.Equal("Automation request: an AI assistant asks to run Hide", McpRun.AskTitleIn(sensitive: true, "Claude Code", "&Hide", "Session", "a text"));
        // A standard window keeps the name as shown.
        Assert.Contains("1234", McpRun.AskTitleIn(sensitive: false, Client, "&Hide", "Session", null), StringComparison.Ordinal);
        Assert.Contains("1234", McpRun.AskText(Client, "&Hide", "Session", string.Empty), StringComparison.Ordinal);
    }

    [Fact]
    public void A_sensitive_window_keeps_a_command_that_is_an_entry_of_the_user_s_list_by_its_number()
    {
        // MC-4.6: axChatLocal's saved connections are numbered entries named by the user; a sensitive window's recent
        // actions, the question's title, the line said where the user is and the log name such an entry by its number
        // alone, under its menus where they are known.
        const string Entry = "1. Work server";
        const string Menus = "Session, Saved connections";
        var recorded = McpRun.AskRecorded(sensitive: true, "Claude Code", Entry, Menus);
        Assert.NotNull(recorded);
        Assert.DoesNotContain("Work server", recorded, StringComparison.Ordinal);
        Assert.Contains("entry 1", recorded, StringComparison.Ordinal);
        Assert.Equal("Automation request: an AI assistant asks to run Session, Saved connections, entry 1", McpRun.AskTitleIn(sensitive: true, "Claude Code", Entry, Menus, null));
        Assert.Equal("Automation request: an AI assistant asks to run entry 1", McpRun.AskTitleIn(sensitive: true, "Claude Code", Entry, string.Empty, null));
        Assert.Contains("Work server", McpRun.AskTitleIn(sensitive: false, "Claude Code", Entry, Menus, null), StringComparison.Ordinal);

        // The speaker in a sensitive window is the fixed one, never the client's name (MC-4.6).
        Assert.Equal("axPass: Lock, run by an AI assistant", McpRun.HeardInFront("axPass", "Bank, axPass, C:\\vault\\Bank.kdbx", "&Lock", "Actions", "my bank 1234", sensitive: true));
        Assert.Equal("axChatLocal: Session, Saved connections, entry 1, run by an AI assistant", McpRun.HeardInFront("axChatLocal", "Work server, axChatLocal", Entry, Menus, "claude", sensitive: true));
        Assert.Equal("axPass, Bank: Lock, run by Claude", McpRun.HeardInFront("axPass", "Bank, axPass, C:\\vault\\Bank.kdbx", "&Lock", "Actions", "claude", sensitive: false));

        Assert.Equal("done: ran entry 1", McpAudit.RunResult("""{"command":"1. Work server","ran":"1. Work server"}""", sensitive: true));
        Assert.Equal("done: ran 1. Work server", StandardRunResult("""{"command":"1. Work server","ran":"1. Work server"}"""));
    }

    [Fact]
    public void A_sensitive_window_s_refusal_is_logged_by_its_kind_without_its_words()
    {
        // MC-6.6: the sentence of a notice's refusal quotes the notice's title, which can name the window's content.
        var notice = McpRun.NoticeShown("Delete Bank login?");
        Assert.Equal("Notice", McpRun.RefusalKind(notice));
        Assert.Equal("Notice", McpRun.RefusalKind(McpRun.RequestWaits));
        Assert.Equal("Notice", McpRun.RefusalKind(McpRun.ProgramAsks));
        Assert.Equal("AppNeverRun", McpRun.RefusalKind(McpRun.Closed(Dispatch.AxPass)));
        Assert.Equal("RunCommandsOff", McpRun.RefusalKind(McpRun.ControlOff(Dispatch.AxPass)));
        Assert.Equal("KeyTest", McpRun.RefusalKind(KeyTest.AxKitToolsRefusal));
        Assert.Equal("Dialog", McpRun.RefusalKind(McpRun.DialogShown));
        Assert.Equal("UserBusy", McpRun.RefusalKind(McpRun.UserBusy));
        Assert.Equal("DeniedLately", McpRun.RefusalKind(McpRun.DeniedLately));
        Assert.Null(McpRun.RefusalKind("This window has no command named Bank."));

        Assert.Equal("refused or failed (Notice)", McpAudit.Result(McpTools.Run, failed: true, notice, sensitive: true));
        Assert.Equal("refused or failed", McpAudit.Result(McpTools.Field, failed: true, "This window has no field named Bank.", sensitive: true));
        var (_, _, result) = McpAudit.OfRequest("run", """{"command":"Delete","client":"Claude Code"}""", new System.Text.Json.Nodes.JsonObject { ["error"] = notice }.ToJsonString(), sensitive: true);
        Assert.Equal("refused or failed (Notice)", result);
        // A standard window's log keeps the sentence.
        Assert.Equal("refused or failed: " + notice, StandardRequest("run", """{"command":"Delete"}""", new System.Text.Json.Nodes.JsonObject { ["error"] = notice }.ToJsonString()).Result);
    }

    /// <summary>
    /// Every refusal the gate can give a tool's run (<see cref="McpRun.Refusal"/>) is known by its kind, so that a
    /// sensitive window's log keeps the kind and never the sentence (MC-6.6).
    /// </summary>
    [Fact]
    public void Every_refusal_of_the_gate_is_known_by_its_kind()
    {
        var kinds = 0;
        foreach (var why in Enum.GetValues<CommandRefusal>())
        {
            string sentence;
            try
            {
                sentence = McpRun.Refusal(why, Dispatch.AxPass, "Delete Bank login?");
            }
            catch (ArgumentException)
            {
                // A code the gate never gives a tool's run.
                continue;
            }

            kinds++;
            Assert.Equal(why.ToString(), McpRun.RefusalKind(sentence));
            Assert.DoesNotContain("Bank", McpRun.RefusalKind(sentence) ?? string.Empty, StringComparison.Ordinal);
        }

        Assert.True(kinds >= 5, $"Only {kinds} refusals were read: the gate's codes changed.");
    }

    [Fact]
    public void The_setting_is_never_said_written_when_its_file_was_not_written()
    {
        // A switch's new state is never said when nothing was written because another program held the file: the change
        // throws, and the callers show the failure.
        using var temp = new TempFolder("axkit-tests");
        var file = Path.Combine(temp.Path, "mcp.json");
        McpAccess.Change(file, settings => McpAccess.With(settings, Dispatch.AxDown, ToolsAccess.ReadAndControl));
        var before = File.ReadAllBytes(file);
        using (new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            var thrown = Assert.Throws<IOException>(() => McpAccess.Change(file, settings => McpAccess.With(settings, Dispatch.AxDown, ToolsAccess.None)));
            Assert.Equal(McpAccess.NotWritten, thrown.Message);
        }

        Assert.Equal(before, File.ReadAllBytes(file));

        // Once it is free, the setting is written again.
        McpAccess.Change(file, settings => McpAccess.With(settings, Dispatch.AxDown, ToolsAccess.None));
        Assert.Equal(ToolsAccess.None, McpAccess.AccessIn(McpAccess.Load(file), Dispatch.AxDown));
    }

    [Fact]
    public void What_another_window_wrote_is_kept()
    {
        // AX-5.7 for the doors: another window closes axDown's door; this window opens axCalc's. Both stand.
        using var temp = new TempFolder("axkit-tests");
        var file = Path.Combine(temp.Path, "mcp.json");
        McpAccess.Change(file, settings => McpAccess.With(settings, Dispatch.AxDown, ToolsAccess.Read));
        File.WriteAllText(file, """{ "apps": { "down": { "read": false, "control": false } } }""");
        McpAccess.Change(file, settings => McpAccess.With(settings, Dispatch.AxCalc, ToolsAccess.ReadAndControl));

        var written = McpAccess.Load(file);
        Assert.Equal(ToolsAccess.None, McpAccess.AccessIn(written, Dispatch.AxDown));
        Assert.Equal(ToolsAccess.ReadAndControl, McpAccess.AccessIn(written, Dispatch.AxCalc));
    }

    [Fact]
    public void The_file_holds_a_member_per_app_and_every_door_is_closed_without_one()
    {
        // MC-6.1: {"apps": {"calc": {"read": true, "control": false}}}, by verb, read in any case.
        using var temp = new TempFolder("axkit-tests");
        var file = Path.Combine(temp.Path, "mcp.json");
        Assert.All(Dispatch.Apps, app => Assert.Equal(ToolsAccess.None, McpAccess.AccessIn(McpAccess.Load(file), app.Verb)));
        Assert.False(McpAccess.AnyReadIn(McpAccess.Load(file)));

        McpAccess.Change(file, settings => McpAccess.With(settings, Dispatch.AxCalc, ToolsAccess.Read));
        var json = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(file))!;
        Assert.True(json["apps"]!["calc"]!["read"]!.GetValue<bool>());
        Assert.False(json["apps"]!["calc"]!["control"]!.GetValue<bool>());
        Assert.Equal(["apps"], json.AsObject().Select(member => member.Key));
        Assert.Equal(ToolsAccess.Read, McpAccess.AccessIn(McpAccess.Load(file), "CALC"));
        Assert.True(McpAccess.AnyReadIn(McpAccess.Load(file)));
        Assert.Equal(ToolsAccess.None, McpAccess.AccessIn(McpAccess.Load(file), Dispatch.AxDown));

        // Written by hand in another case, and with control left on while read is off, which counts for nothing.
        File.WriteAllText(file, """{ "apps": { "CALC": { "read": true, "control": true }, "down": { "read": false, "control": true }, "git": null }, "nonsense": 1 }""");
        Assert.Equal(ToolsAccess.ReadAndControl, McpAccess.AccessIn(McpAccess.Load(file), Dispatch.AxCalc));
        Assert.Equal(ToolsAccess.None, McpAccess.AccessIn(McpAccess.Load(file), Dispatch.AxDown));
        Assert.Equal(ToolsAccess.None, McpAccess.AccessIn(McpAccess.Load(file), "git"));
        Assert.Equal(ToolsAccess.None, McpAccess.AccessIn(McpAccess.Load(file), "no such app"));
    }

    [Fact]
    public void Control_implies_read_both_ways()
    {
        // Turning control on turns read on; turning read off turns control off.
        Assert.Equal(ToolsAccess.ReadAndControl, McpAccess.ControlTurned(ToolsAccess.None));
        Assert.Equal(ToolsAccess.ReadAndControl, McpAccess.ControlTurned(ToolsAccess.Read));
        Assert.Equal(ToolsAccess.Read, McpAccess.ControlTurned(ToolsAccess.ReadAndControl));
        Assert.Equal(ToolsAccess.None, McpAccess.ReadTurned(ToolsAccess.ReadAndControl));
        Assert.Equal(ToolsAccess.None, McpAccess.ReadTurned(ToolsAccess.Read));
        Assert.Equal(ToolsAccess.Read, McpAccess.ReadTurned(ToolsAccess.None));

        // And as the file writes them: control never stands without read.
        var settings = McpAccess.With(new McpSettings(), Dispatch.AxList, ToolsAccess.ReadAndControl);
        Assert.True(settings.Apps[Dispatch.AxList]!.Read);
        McpAccess.With(settings, Dispatch.AxList, McpAccess.ReadTurned(ToolsAccess.ReadAndControl));
        Assert.False(settings.Apps[Dispatch.AxList]!.Read);
        Assert.False(settings.Apps[Dispatch.AxList]!.Control);
    }

    [Fact]
    public void One_entry_that_does_not_read_costs_itself_alone()
    {
        // "calc": true or a switch written as a word closes that entry alone, not every door, and the next change keeps
        // the rest rather than writing the file with one app.
        using var temp = new TempFolder("axkit-tests");
        var file = temp.File("mcp.json", """{"apps": {"down": {"read": true, "control": true}, "calc": true, "file": {"read": "yes"}, "list": {"read": true}}}""");
        var settings = SettingsFile.Load<McpSettings>(file, out var error);
        Assert.Null(error);
        Assert.Equal(ToolsAccess.ReadAndControl, McpAccess.AccessIn(settings, Dispatch.AxDown));
        Assert.Equal(ToolsAccess.None, McpAccess.AccessIn(settings, Dispatch.AxCalc));
        Assert.Equal(ToolsAccess.None, McpAccess.AccessIn(settings, Dispatch.AxFile));
        Assert.Equal(ToolsAccess.Read, McpAccess.AccessIn(settings, Dispatch.AxList));

        McpAccess.Change(file, all => McpAccess.With(all, Dispatch.AxJSON, ToolsAccess.Read));
        var written = McpAccess.Load(file);
        Assert.Equal(ToolsAccess.ReadAndControl, McpAccess.AccessIn(written, Dispatch.AxDown));
        Assert.Equal(ToolsAccess.Read, McpAccess.AccessIn(written, Dispatch.AxList));
        Assert.Equal(ToolsAccess.Read, McpAccess.AccessIn(written, Dispatch.AxJSON));
        Assert.Equal(ToolsAccess.None, McpAccess.AccessIn(written, Dispatch.AxCalc));
        // What did not read is left out of the file, closed as it was read.
        var json = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(file))!["apps"]!.AsObject();
        Assert.Equal(["down", "json", "list"], json.Select(member => member.Key).Order());
    }

    [Theory]
    // The first spelling does not read, or the first reads, or a later one is more open: in every case which entry was
    // meant is not guessed.
    [InlineData("""{"apps": {"CALC": true, "calc": {"read": true, "control": true}}}""")]
    [InlineData("""{"apps": {"Calc": {"read": "yes"}, "CALC": {"read": true, "control": true}, "calc": {"read": true, "control": false}}}""")]
    [InlineData("""{"apps": {"CALC": {"read": true, "control": false}, "calc": {"read": true, "control": true}}}""")]
    [InlineData("""{"apps": {"calc": {"read": false, "control": true}, "CALC": {"read": true, "control": true}}}""")]
    public void A_file_that_names_an_app_twice_reads_every_door_closed_and_no_switch_writes_it(string text)
    {
        // A file that names a standard app twice in two spellings reads as a file that cannot be read (bundle AX-5.3):
        // every door closed, the other app's door with it. Turning a switch, for one app or for all, writes nothing
        // and says the file's own words.
        using var temp = new TempFolder("axkit-tests");
        var file = temp.File("mcp.json", text);
        var bytes = File.ReadAllBytes(file);
        Assert.Equal(ToolsAccess.None, McpAccess.AccessIn(McpAccess.Load(file), Dispatch.AxCalc));
        Assert.False(McpAccess.AnyReadIn(McpAccess.Load(file)));

        var one = Assert.Throws<IOException>(() => McpAccess.Change(file, all => McpAccess.With(all, Dispatch.AxDown, ToolsAccess.Read)));
        Assert.Equal(McpAccess.NoObject, one.Message);
        Assert.Equal(bytes, File.ReadAllBytes(file));

        var all = Assert.Throws<IOException>(() => McpAccess.Change(file, settings => McpAccess.WithAll(settings, ToolsAccess.None)));
        Assert.Equal(McpAccess.NoObject, all.Message);
        Assert.Equal(bytes, File.ReadAllBytes(file));
        Assert.Equal(ToolsAccess.None, McpAccess.AccessIn(McpAccess.Load(file), Dispatch.AxDown));
    }

    [Fact]
    public void A_table_in_memory_that_names_an_app_twice_has_its_first_entry_s_door_and_a_change_keeps_that_entry_alone()
    {
        // No file brings two spellings this far (the theory above); a table built in memory can, and for it the door is
        // its first entry's, read or not, and a change keeps that entry alone, so the one read and the one written are
        // never two.
        var closed = new McpSettings { Apps = { ["CALC"] = null, ["calc"] = new McpAppSwitches { Read = true, Control = true } } };
        Assert.Equal(ToolsAccess.None, McpAccess.AccessIn(closed, Dispatch.AxCalc));
        McpAccess.With(closed, Dispatch.AxDown, ToolsAccess.Read);
        Assert.Equal(["CALC", "down"], closed.Apps.Keys.Order(StringComparer.Ordinal));
        Assert.Equal(ToolsAccess.None, McpAccess.AccessIn(closed, Dispatch.AxCalc));

        var read = new McpSettings { Apps = { ["CALC"] = new McpAppSwitches { Read = true }, ["calc"] = new McpAppSwitches { Read = true, Control = true } } };
        Assert.Equal(ToolsAccess.Read, McpAccess.AccessIn(read, Dispatch.AxCalc));
        McpAccess.WithAll(read, ToolsAccess.None);
        Assert.Equal(McpAccess.StandardApps.Select(app => app.Verb).Order(), read.Apps.Keys.Order());
        Assert.Equal(ToolsAccess.None, McpAccess.AccessIn(read, Dispatch.AxCalc));
    }

    [Fact]
    public void An_entry_of_a_verb_no_app_has_is_dropped_at_the_next_write()
    {
        // An entry of a verb no app has is dropped at the next write; the first start that meets one takes it out
        // before that (McpAccessStartTests).
        using var temp = new TempFolder("axkit-tests");
        var file = temp.File("mcp.json", """{"apps": {"later": {"read": true, "control": true}, "down": {"read": true, "control": false}}}""");
        Assert.Equal(ToolsAccess.None, McpAccess.AccessIn(McpAccess.Load(file), "later"));
        McpAccess.Change(file, all => McpAccess.With(all, Dispatch.AxCalc, ToolsAccess.Read));
        var keys = McpAccess.Load(file).Apps.Keys.Order().ToList();
        Assert.Equal(["calc", "down"], keys);
        McpAccess.Change(file, all => McpAccess.WithAll(all, ToolsAccess.None));
        Assert.All(McpAccess.Load(file).Apps.Keys, key => Assert.NotNull(Dispatch.OfVerb(key)));
    }

    /// <summary>
    /// The rename of axClaude to axChatCloud, on purpose: a door opened under the old verb, <c>claude</c>,
    /// is not carried over. The app's door reads closed, by its present verb and by the old one alike, until the user
    /// opens it again; the old entry stays in the file until the next write or start, which drops it as any entry that
    /// is no standard app's present verb; and nothing in McpAccess names the old verb.
    /// </summary>
    [Fact]
    public void A_door_kept_under_the_verb_before_a_rename_reads_closed_and_goes_at_the_next_write()
    {
        using var temp = new TempFolder("axkit-tests");
        var file = temp.File("mcp.json", """{"apps": {"claude": {"read": true, "control": true}, "down": {"read": true, "control": false}}}""");
        var read = McpAccess.Load(file);
        Assert.Equal(ToolsAccess.None, McpAccess.AccessIn(read, Dispatch.AxChatCloud));
        Assert.Equal(ToolsAccess.None, McpAccess.AccessIn(read, "claude"));
        Assert.Equal(ToolsAccess.Read, McpAccess.AccessIn(read, Dispatch.AxDown));
        Assert.Contains("\"claude\"", File.ReadAllText(file), StringComparison.Ordinal);

        McpAccess.Change(file, all => McpAccess.With(all, Dispatch.AxCalc, ToolsAccess.Read));
        Assert.Equal(["calc", "down"], McpAccess.Load(file).Apps.Keys.Order());

        // Opened again by the user, it is kept under the present verb alone.
        McpAccess.Change(file, all => McpAccess.With(all, Dispatch.AxChatCloud, ToolsAccess.Read));
        Assert.Equal(["calc", Dispatch.AxChatCloud, "down"], McpAccess.Load(file).Apps.Keys.Order());
        Assert.Equal(ToolsAccess.Read, McpAccess.AccessIn(McpAccess.Load(file), Dispatch.AxChatCloud));

        var source = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Core", "Mcp", "McpAccess.cs"));
        Assert.DoesNotContain("\"claude\"", source, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("[1, 2]")]
    [InlineData("not json at all")]
    public void A_file_that_is_empty_or_no_object_is_left_as_it_was_with_words_of_its_own(string text)
    {
        // It gets its own words, not "could not be opened a moment ago ... Try again", which trying again never mends.
        using var temp = new TempFolder("axkit-tests");
        var file = temp.File("mcp.json", text);
        Assert.False(McpAccess.AnyReadIn(McpAccess.Load(file)));
        var thrown = Assert.Throws<IOException>(() => McpAccess.Change(file, all => McpAccess.With(all, Dispatch.AxDown, ToolsAccess.Read)));
        Assert.Equal(McpAccess.NoObject, thrown.Message);
        Assert.Equal(text, File.ReadAllText(file));
        Assert.Equal("its file, mcp.json in axKit's settings folder, is empty, holds no JSON object or names a setting twice, so it is left as it was and every standard app's door is closed. Delete the file, or put it right in axJSON, and turn the switch again.", McpAccess.NoObject);
    }

    [Fact]
    public void An_old_file_s_switches_open_nothing_and_are_never_written_again()
    {
        // The bundle's two switches of before the doors per app: passed over on read, gone at the first write. No
        // migration: after the update every door is closed.
        using var temp = new TempFolder("axkit-tests");
        var file = temp.File("mcp.json", """{"enabled": true, "runCommands": true, "seal": "c2VhbCBvZiBhbiBlYXJsaWVyIHZlcnNpb24=", "clients": [{"name": "Claude Code"}]}""");
        var old = McpAccess.Load(file);
        Assert.All(Dispatch.Apps, app => Assert.Equal(ToolsAccess.None, McpAccess.AccessIn(old, app.Verb)));
        Assert.False(McpAccess.AnyReadIn(old));

        McpAccess.Change(file, settings => McpAccess.With(settings, Dispatch.AxCalc, ToolsAccess.Read));
        var text = File.ReadAllText(file);
        foreach (var member in new[] { "enabled", "runCommands", "seal", "clients" })
        {
            Assert.DoesNotContain(member, text, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void A_sensitive_app_s_entry_opens_nothing_and_is_never_written()
    {
        // No file opens a sensitive app's door: an entry for one is passed over on read, taken out at every write, and
        // "for all" never writes one.
        using var temp = new TempFolder("axkit-tests");
        var file = temp.File("mcp.json", """{"apps": {"pass": {"read": true, "control": true}, "clipboard": {"read": true, "control": true}, "CHATLOCAL": {"read": true, "control": true}}}""");
        var settings = McpAccess.Load(file);
        foreach (var app in Dispatch.Apps.Where(app => app.Sensitive))
        {
            Assert.Equal(ToolsAccess.None, McpAccess.AccessIn(settings, app.Verb));
        }

        Assert.False(McpAccess.AnyReadIn(settings));
        McpAccess.Change(file, all => McpAccess.WithAll(all, ToolsAccess.ReadAndControl));
        var written = McpAccess.Load(file);
        Assert.Equal(McpAccess.StandardApps.Select(app => app.Verb).Order(), written.Apps.Keys.Order());
        Assert.True(McpAccess.AllAtLeast(written, ToolsAccess.ReadAndControl));
        foreach (var app in Dispatch.Apps.Where(app => app.Sensitive))
        {
            Assert.DoesNotContain(app.Verb, written.Apps.Keys, StringComparer.OrdinalIgnoreCase);
            Assert.Equal(ToolsAccess.None, McpAccess.AccessIn(written, app.Verb));
            Assert.Throws<ArgumentException>(() => McpAccess.With(new McpSettings(), app.Verb, ToolsAccess.Read));
        }

        // Off for all writes every standard app closed, and still none of the sensitive ones.
        McpAccess.Change(file, all => McpAccess.WithAll(all, ToolsAccess.None));
        Assert.All(McpAccess.StandardApps, app => Assert.Equal(ToolsAccess.None, McpAccess.AccessIn(McpAccess.Load(file), app.Verb)));
    }

    [Fact]
    public void The_state_is_said_in_the_three_words_of_the_title()
    {
        Assert.Equal("axCalc, axKit Tools: none", McpAccess.Said("axCalc", ToolsAccess.None));
        Assert.Equal("axCalc, axKit Tools: read", McpAccess.Said("axCalc", ToolsAccess.Read));
        Assert.Equal("axCalc, axKit Tools: read and control", McpAccess.Said("axCalc", ToolsAccess.ReadAndControl));
        Assert.Equal("Every app but axClipboard, axPass and axChatLocal, axKit Tools: read", McpAccess.SaidForAll(ToolsAccess.Read));
        Assert.Equal("axKit Tools let programs running as you read or control this window through axKit; axKit cannot speak for other ways a program might watch your screen.", McpAccess.Explanation);
    }

    [Fact]
    public void A_sensitive_app_is_never_opened_by_a_tool()
    {
        foreach (var app in Dispatch.Apps.Where(app => app.Sensitive))
        {
            var (arguments, refusal) = McpTools.OpenArguments(app.Verb, null, _ => false, _ => false, _ => false, _ => null);
            Assert.Null(arguments);
            Assert.Equal(McpRun.Closed(app.Verb), refusal);
        }

        Assert.NotNull(McpTools.OpenArguments(Dispatch.AxCalc, null, _ => false, _ => false, _ => false, _ => null).Arguments);
    }

    [Theory]
    [InlineData(true, 0, true)]
    [InlineData(true, 2999, true)]
    [InlineData(true, 3000, false)]
    [InlineData(false, 0, false)]
    [InlineData(true, -1, false)]
    public void A_run_waits_while_the_user_works_in_the_window_in_front(bool inFront, long idleMs, bool busy)
    {
        Assert.Equal(busy, McpRun.IsUserBusy(inFront, idleMs));
    }

    /// <summary>
    /// MC-7.3b: a request that waits behind the message being typed is shown by the user's own Enter or key alone. In a
    /// run through axKit Tools the method that shows it takes the key and shows nothing, before the window is asked to
    /// show it, so that a window's command that reads what waits again (axChatCloud's Claude's question again, a view
    /// to axKit Tools) only says when a program runs it.
    /// </summary>
    [Fact]
    public void A_request_that_waits_behind_the_message_is_shown_by_the_users_own_key_alone()
    {
        var show = SourceTexts.Member("src/AxKit.Forms/ConversationForm.Requests.cs", "protected bool ShowWaitingRequest(RequestShowing why)", bodyOnly: true);
        var held = show.IndexOf("if (ToolScope.State != ToolRunState.Outside)\n        {", StringComparison.Ordinal);
        var shown = show.IndexOf("ShowRequestAtKey(request)", StringComparison.Ordinal);
        Assert.True(held >= 0 && shown > held, "ShowWaitingRequest asks whether a tool's run is on before it shows the request");
        Assert.Contains("return true;", show[held..shown], StringComparison.Ordinal);
        Assert.DoesNotContain("_requestWait.Show();", show[..shown], StringComparison.Ordinal);
    }

    /// <summary>
    /// MC-6.5: an app is started for axkit_open only while the user pauses, whichever window is in front, since the new
    /// window comes to the front; Windows not telling the time of the last input refuses nothing, as for a run.
    /// </summary>
    [Theory]
    [InlineData(0, true)]
    [InlineData(2999, true)]
    [InlineData(3000, false)]
    [InlineData(60_000, false)]
    [InlineData(-1, false)]
    public void An_app_is_started_only_while_the_user_pauses_whichever_window_is_in_front(long idleMs, bool refused)
    {
        Assert.Equal(refused ? McpTools.StartWaitsForUser : null, McpTools.StartRefusal(idleMs));
        // The same three seconds as a run's, said as the time they are, and not a run's words, which speak of this
        // window in front.
        Assert.Contains($"within the last {McpRun.UserBusyMs / 1000} seconds", McpTools.StartWaitsForUser, StringComparison.Ordinal);
        Assert.NotEqual(McpRun.UserBusy, McpTools.StartWaitsForUser);
    }

    /// <summary>
    /// Whoever starts an app for axkit_open asks the user's hands just before the start (MC-6.5): the window, by the
    /// time of the session's last input and never by whether it is itself in front, and the broker before a start of
    /// its own. A window's refusal for the user's hands is final: the broker hands it back to the client and never
    /// reaches its own start after it. Read in the source: no test makes a window or starts one.
    /// </summary>
    [Fact]
    public void Whoever_starts_an_app_for_axkit_open_asks_the_users_hands_just_before()
    {
        const string windowFile = "src/AxKit.Forms/AxKitForm.Mcp.cs";
        var window = SourceTexts.Member(windowFile, "internal object McpStartApp(", bodyOnly: true);
        var asked = window.IndexOf("if (McpTools.StartRefusal(UserIdleMs()) is { } busy)\n        {\n            return new { error = busy };", StringComparison.Ordinal);
        Assert.True(asked >= 0, "McpStartApp asks McpTools.StartRefusal and answers its words");
        Assert.True(asked < window.IndexOf("WindowMenu.StartKept(", StringComparison.Ordinal), "the user's hands are asked before the app is started");
        Assert.DoesNotContain("IsUserBusy", window, StringComparison.Ordinal);
        Assert.Contains("private static long UserIdleMs() => User32.IdleMilliseconds();", File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), windowFile.Replace('/', Path.DirectorySeparatorChar))), StringComparison.Ordinal);

        var broker = SourceTexts.Member("src/AxKit.Forms/McpBroker.cs", "private static McpResult Open(", bodyOnly: true);
        asked = broker.IndexOf("if (McpTools.StartRefusal(User32.IdleMilliseconds()) is { } busy)\n        {\n            return new McpResult(busy, true);", StringComparison.Ordinal);
        Assert.True(asked >= 0, "the broker asks McpTools.StartRefusal and answers its words as an error");
        var started = broker.IndexOf("using var process = Process.Start(start);", StringComparison.Ordinal);
        Assert.True(asked < started, "the user's hands are asked before the broker starts the app itself");
        var request = broker.IndexOf("\"start \" + JsonSerializer.Serialize(new { arguments, client })", StringComparison.Ordinal);
        var final = broker.IndexOf("case McpTools.StartOutcome.UserWorking:\n                    // The window refused because the user is working: final, and the broker starts nothing (MC-6.5).\n                    return new McpResult(McpTools.StartWaitsForUser, true);", StringComparison.Ordinal);
        Assert.True(request >= 0 && final > request && final < started, "a window's refusal is not followed by a start: its answer that the user is working is handed back before the broker's own start");
        Assert.Equal(1, broker.Split("McpTools.StartOutcomeOf(").Length - 1);
    }

    /// <summary>
    /// MC-7.3, security rule SR-13: the minute after the user's No holds for every question a program can raise in a
    /// window. The question of axkit_open (MC-6.5a) and the report form with an AI assistant's draft (MC-9.11) are
    /// refused inside it as an act's run is, by the gate and in the minute's own words, and the No of each, the
    /// draft's Cancel, starts it in the one place that does. Read in the source for the window's part.
    /// </summary>
    [Fact]
    public void A_No_to_any_question_a_program_raised_starts_the_minute_and_each_such_question_is_refused_inside_it()
    {
        // The gate's part, pure: inside the minute nothing more of a program's is put before the user, in the minute's
        // words; the window's own conditions come first, each with its words, and a window at rest refuses nothing.
        Assert.Equal(CommandRefusal.DeniedLately, CommandGate.Question(new CommandState { DeniedLately = true }));
        Assert.Null(CommandGate.Question(new CommandState()));
        foreach (var (why, state) in new[]
        {
            (CommandRefusal.KeyTest, new CommandState { KeyTestRunning = true, DeniedLately = true }),
            (CommandRefusal.Notice, new CommandState { NoticeOpen = true, DeniedLately = true }),
            (CommandRefusal.Dialog, new CommandState { DialogShowing = true, DeniedLately = true }),
            (CommandRefusal.UserBusy, new CommandState { UserBusy = true, DeniedLately = true }),
        })
        {
            Assert.Equal(why, CommandGate.Question(state));
            Assert.Equal(why, CommandGate.Question(state with { DeniedLately = false }));
        }

        Assert.Equal(McpRun.DeniedLately, McpRun.Refusal(CommandRefusal.DeniedLately, Dispatch.AxDown, null));

        var root = SourceTexts.RepositoryRoot();
        var form = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "AxKitForm.Mcp.cs")).ReplaceLineEndings("\n");
        Assert.Contains("private string? McpQuestionRefusal() =>\n        CommandGate.Question(McpGateState(allowed: true) with { AppServesNoToolCaller = false, DeniedLately = Environment.TickCount64 < _mcpRunDeniedUntil }) is { } held ? McpRefusal(held) : null;", form, StringComparison.Ordinal);
        var open = SourceTexts.MemberOfText(form, "internal object McpAskToOpen(", bodyOnly: true);
        Assert.True(open.IndexOf("if (McpQuestionRefusal() is { } denied)\n        {\n            return new { error = denied };", StringComparison.Ordinal) is var asked and >= 0 && asked < open.IndexOf("ShowNotice(", StringComparison.Ordinal), "the question of axkit_open is refused inside the minute, before it is shown");
        var draft = SourceTexts.MemberOfText(form, "internal object McpDraftReport(", bodyOnly: true);
        Assert.True(draft.IndexOf("if (McpQuestionRefusal() is { } held)\n        {\n            return new { error = held };", StringComparison.Ordinal) is var drafted and >= 0 && drafted < draft.IndexOf("_reports.ShowReport(", StringComparison.Ordinal), "a drafted report is refused inside the minute, before its form opens");

        // One place starts the minute, and the No of each of the three questions calls it.
        Assert.Equal(1, form.Split("_mcpRunDeniedUntil = ").Length - 1);
        Assert.Contains("internal void McpQuestionDenied()\n    {\n        // Security rule SR-13: After the user says no to a program's command.\n        _mcpRunDeniedUntil = Environment.TickCount64 + 60_000;\n    }", form, StringComparison.Ordinal);
        Assert.Contains("void No()\n        {\n            McpQuestionDenied();", SourceTexts.MemberOfText(form, "private void AskToRunMcp(", bodyOnly: true), StringComparison.Ordinal);
        Assert.Contains("new OverlayChoice(McpRun.NotOpenButton, () =>\n            {\n                McpQuestionDenied();", open, StringComparison.Ordinal);
        var reports = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "ReportFlow.cs")).ReplaceLineEndings("\n");
        Assert.Contains("drafter is null ? Cancelled : DraftCancelled, sayText: true, byUser: byUser);", reports, StringComparison.Ordinal);
        Assert.Contains("private void DraftCancelled()\n    {\n        // Security rule SR-13: After the user says no to a program's command.\n        _form.McpQuestionDenied();\n        Cancelled();", reports, StringComparison.Ordinal);
    }

    private static readonly McpCommandName[] EditorCommands =
    [
        new("&Word wrap", "Options, Text"),
        new("Save &as...", "File"),
        new("&Heading", "Navigate, Next"),
        new("&Heading", "Navigate, Previous"),
        new("Between the text and the details", string.Empty),
    ];

    [Theory]
    [InlineData("Word wrap", null, 0)]
    [InlineData("word WRAP", null, 0)]
    [InlineData("&Word wrap", null, 0)]
    [InlineData("Save as...", null, 1)]
    [InlineData("Save as", null, 1)]
    [InlineData("Heading", "Navigate, Next", 2)]
    [InlineData("heading", "navigate, previous", 3)]
    [InlineData("Heading, Navigate, Next", null, 2)]
    [InlineData("Between the text and the details", null, 4)]
    public void A_command_is_found_by_its_label_and_where_needed_its_menu(string name, string? menu, int index)
    {
        var (found, refusal) = McpRun.Find(EditorCommands, name, menu);
        Assert.Null(refusal);
        Assert.Equal(index, found);
    }

    [Theory]
    [InlineData("Heading", null, "several commands named Heading: give the menu too, one of: Navigate, Next; Navigate, Previous.")]
    [InlineData("Heading", "File", "no command Heading in the menu File")]
    [InlineData("Delete", null, "no command Delete: axkit_window_commands lists them.")]
    [InlineData("  ", null, "Name the command")]
    [InlineData(null, null, "Name the command")]
    [InlineData("Word", null, "no command Word; the nearest: Word wrap")]
    [InlineData("Heading level", null, "no command Heading level; the nearest: Heading, Navigate, Next; Heading, Navigate, Previous. axkit_window_commands lists them all.")]
    public void A_name_that_names_no_command_or_two_is_refused(string? name, string? menu, string reason)
    {
        var (found, refusal) = McpRun.Find(EditorCommands, name, menu);
        Assert.Equal(-1, found);
        Assert.Contains(reason, refusal, StringComparison.Ordinal);
    }

    [Fact]
    public void Commands_no_name_tells_apart_are_refused_with_their_menus()
    {
        // WF-1.5, the maintainer's decision of 2026-11-25: axList's items "Not set" share their label and their menus, so
        // giving the menu would not help; the refusal names the menus and says so.
        McpCommandName[] notSet = [new("Not set", "Context, Action keys"), new("Not set", "Context, Action keys"), new("Rename", "Context")];
        const string Expected = "The window has several commands named Not set, all in the menu Context, Action keys: neither the name nor the menu tells them apart, and none was run.";
        Assert.Equal((-1, Expected), McpRun.Find(notSet, "Not set", null));
        Assert.Equal((-1, Expected), McpRun.Find(notSet, "Not set", "Context, Action keys"));

        McpCommandName[] keysAlone = [new("Next", string.Empty), new("Next", string.Empty)];
        Assert.Equal(
            (-1, "The window has several commands named Next, all with no menu: neither the name nor the menu tells them apart, and none was run."),
            McpRun.Find(keysAlone, "Next", null));
    }

    [Theory]
    [InlineData("claude-code", "Claude")]
    [InlineData("Claude Code", "Claude")]
    [InlineData("CLAUDE", "Claude")]
    [InlineData("axWorkflow", "axWorkflow")]
    [InlineData("Claudette", "Claudette")]
    [InlineData("claude-whatever", "claude-whatever")]
    [InlineData("", "An AI assistant that gave no name")]
    [InlineData("  ", "An AI assistant that gave no name")]
    public void The_window_names_who_ran_a_command(string client, string speaker)
    {
        Assert.Equal(speaker, McpRun.Speaker(client));
    }

    /// <summary>
    /// A program that connects without a name is "an AI assistant that gave no name", said once in each text, with a
    /// capital at a sentence's start; joined to the caution's words (AiCaution, root rule 11) it never reads "an AI
    /// assistant, an AI". Each text whole, with a named client and with none; the caution loses no clause.
    /// </summary>
    [Fact]
    public void A_client_without_a_name_is_named_once_in_every_text_and_a_named_one_as_before()
    {
        const string None = "";
        const string Named = "claude-code";
        Assert.Equal("An AI assistant that gave no name", McpAudit.UnnamedClient);
        Assert.Equal(AiCaution.Unnamed, McpAudit.UnnamedClient);

        // What the window says as a run happens, and as a field gets the focus.
        Assert.Equal("Claude ran Word wrap", McpRun.Said(Named, "&Word wrap"));
        Assert.Equal("An AI assistant that gave no name ran Word wrap", McpRun.Said(None, "&Word wrap"));
        Assert.Equal("An AI assistant that gave no name moved to Due", McpRun.MovedTo(None, "Due"));

        // The question's title, its list's name, its text and its explanation.
        Assert.Equal("Automation request: Claude asks to run New folder", McpRun.AskTitle(Named, "&New folder..."));
        Assert.Equal("Automation request: an AI assistant that gave no name asks to run New folder", McpRun.AskTitle(None, "&New folder..."));
        Assert.Equal("Automation request: it acts outside this window. Claude asks to run this window's command Open (File) on report.pdf. Asked by Claude, an AI: read the explanation before you allow it",
            McpRun.AskName(Named, "&Open", "File", "report.pdf"));
        Assert.Equal("Automation request: it acts outside this window. An AI assistant that gave no name asks to run this window's command Open (File) on report.pdf. Asked by an AI assistant: read the explanation before you allow it",
            McpRun.AskName(None, "&Open", "File", "report.pdf"));
        const string Acts = ": it may delete, move, send, open or start a program, or end something, as when you run it yourself. ";
        const string Answers = "\n\nYes, run it runs it once, now, and not at all if what is selected has changed meanwhile. No, do not run it, does not.";
        Assert.Equal("Claude asks to run Open (File) on report.pdf in this window. It acts outside the window" + McpRun.ActsInside + Acts + AiCaution.Request + Answers,
            McpRun.AskText(Named, "&Open", "File", "report.pdf"));
        Assert.Equal("An AI assistant that gave no name asks to run Open (File) on report.pdf in this window. It acts outside the window" + McpRun.ActsInside + Acts + AiCaution.Request + Answers,
            McpRun.AskText(None, "&Open", "File", "report.pdf"));
        Assert.StartsWith("# Read this first\n\nClaude, an AI model, asks to run a command of this window, as if you had chosen it from the menu. " + AiCaution.Request + " axKit does not know why Claude asks: the conversation with it may say.\n\n# How far it reaches",
            McpRun.ExplainText(Named, "&Open", "File", "report.pdf"), StringComparison.Ordinal);
        Assert.StartsWith("# Read this first\n\nAn AI assistant that gave no name asks to run a command of this window, as if you had chosen it from the menu. " + AiCaution.Request + " axKit does not know why the assistant asks: the conversation with it may say.\n\n# How far it reaches",
            McpRun.ExplainText(None, "&Open", "File", "report.pdf"), StringComparison.Ordinal);

        // The line the window in front says and keeps.
        Assert.Equal("axTerminal, work: Bookmark this line, run by Claude", McpRun.HeardInFront("axTerminal", "work, axTerminal", "&Bookmark this line", "Actions", Named, sensitive: false));
        Assert.Equal("axTerminal, work: Bookmark this line, run by an AI assistant that gave no name", McpRun.HeardInFront("axTerminal", "work, axTerminal", "&Bookmark this line", "Actions", None, sensitive: false));

        // A drafted report and its mark; the question axkit_open asks.
        const string Draft = " drafted this report. It can be wrong: read every word, change what is not so, and send it only if it says what you mean. Nothing is sent until you press Send.";
        Assert.Equal("Claude, an AI model," + Draft, AiCaution.Drafted(McpRun.Speaker(Named)));
        Assert.Equal("An AI assistant that gave no name" + Draft, AiCaution.Drafted(McpRun.Speaker(None)));
        Assert.Equal("(Drafted by Claude, an AI assistant; read by me before sending.)", AiCaution.ReportMark(McpRun.Speaker(Named)));
        Assert.Equal("(Drafted by an AI assistant that gave no name; read by me before sending.)", AiCaution.ReportMark(McpRun.Speaker(None)));
        Assert.Equal("Claude, an AI model, asks for this. " + AiCaution.OpenCaution, AiCaution.OpenAsked(McpRun.Speaker(Named)));
        Assert.Equal("An AI assistant that gave no name asks for this. " + AiCaution.OpenCaution, AiCaution.OpenAsked(McpRun.Speaker(None)));
        Assert.Equal("It can be wrong, and axKit has checked nothing of why it asks. Open it only if you want it open: that is your own choice.", AiCaution.OpenCaution);
        Assert.Equal(@"An AI assistant that gave no name asks to open C:\work\notes.md in axDown.", AiCaution.OpenPathAsked(McpRun.Speaker(None), @"C:\work\notes.md", "axDown"));
        Assert.Equal("Claude", AiCaution.Again(McpRun.Speaker(Named)));
        Assert.Equal("The assistant", AiCaution.Again(McpRun.Speaker(None)));

        // The question for a path, its first paragraph whole as AxKitForm.McpAskToOpen joins it: who asks named again in
        // axKit's words after the path the tool chose, then every clause of the caution.
        Assert.Equal(@"Claude, an AI model, asks to open C:\work\notes.md in axDown. Claude can be wrong, and axKit has checked nothing of why it asks. Open it only if you want it open: that is your own choice.",
            AiCaution.OpenPathAsked(McpRun.Speaker(Named), @"C:\work\notes.md", "axDown") + " " + AiCaution.OpenCautionFor(McpRun.Speaker(Named)));
        Assert.Equal(@"An AI assistant that gave no name asks to open C:\work\notes.md in axDown. The assistant can be wrong, and axKit has checked nothing of why it asks. Open it only if you want it open: that is your own choice.",
            AiCaution.OpenPathAsked(McpRun.Speaker(None), @"C:\work\notes.md", "axDown") + " " + AiCaution.OpenCautionFor(McpRun.Speaker(None)));
        var askToOpen = File.ReadAllText(Path.Combine(AxKit.TestShared.SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "AxKitForm.Mcp.cs"));
        Assert.Contains("{AiCaution.OpenPathAsked(who, DisplayText.Visible(path), app.Name)} {AiCaution.OpenCautionFor(who)}\\n\\n", askToOpen, StringComparison.Ordinal);

        // The log line names it so too.
        var (client, _, _) = StandardRequest("text", string.Empty, """{"text":"x"}""");
        Assert.Contains("  An AI assistant that gave no name (C:\\x\\a.exe)  ", McpAudit.Line(new DateTime(2026, 12, 8), client, "C:\\x\\a.exe", "axkit_window_text", "{}", "done"), StringComparison.Ordinal);

        // A sensitive window's fixed speaker is said once with the caution as well, whatever the tool called itself.
        Assert.Equal("Automation request: it acts outside this window. An AI assistant asks to run this window's command Hide (Session). Asked by an AI assistant: read the explanation before you allow it",
            McpRun.AskRecorded(sensitive: true, "my bank 1234", "&Hide", "Session"));

        // Nowhere does the caution follow the words that say an AI with a second "an AI".
        string[] unnamed =
        [
            McpRun.AskName(None, "&Open", "File", "report.pdf"), McpRun.AskText(None, "&Open", "File", "report.pdf"), McpRun.ExplainText(None, "&Open", "File", "report.pdf"),
            McpRun.AskRecorded(sensitive: true, "x", "&Hide", "Session")!, AiCaution.Drafted(McpRun.Speaker(None)), AiCaution.ReportMark(McpRun.Speaker(None)),
            AiCaution.OpenAsked(McpRun.Speaker(None)), AiCaution.OpenPathAsked(McpRun.Speaker(None), "C:\\a", "axDown"),
        ];
        foreach (var text in unnamed)
        {
            Assert.DoesNotContain("assistant, an AI", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("no name, an AI", text, StringComparison.OrdinalIgnoreCase);
            Assert.True(System.Text.RegularExpressions.Regex.Matches(text, "gave no name").Count <= 1, text);
        }
    }

    [Fact]
    public void What_the_window_says_and_asks_names_the_client_and_the_command()
    {
        Assert.Equal("Claude ran Word wrap", McpRun.Said("claude-code", "&Word wrap"));
        Assert.Equal("Automation request: Claude asks to run New folder", McpRun.AskTitle("Claude Code", "&New folder..."));
        Assert.Equal(40, McpRun.Speaker(new string('x', 80)).Length);
        Assert.Contains("U+202E", McpRun.Speaker("a‮b"), StringComparison.Ordinal);
    }

    [Fact]
    public void A_long_text_of_a_run_is_shown_whole_before_the_user_allows_it()
    {
        // Bundle rule 11, every detail readable first: a question that showed only the first 200 characters of a text
        // of up to 1000 that would be typed would leave the end unseen.
        var text = new string('a', 300) + " then rm ‮ the end";
        Assert.Null(McpRun.TextRefusal(text));
        var whole = new string('a', 300) + " then rm ‹U+202E› the end";
        Assert.Equal(whole, McpRun.WholeText(text));

        var explanation = McpRun.ExplainText("Claude Code", "&Commit...", "Repository", "notes.md", text);
        Assert.Contains("# The text it is run with\n\n" + whole + "\n\n", explanation, StringComparison.Ordinal);

        // The list's name, the title and the words of a run stay short, and say that more follows.
        var cut = new string('a', McpRun.TargetShownLength) + McpRun.MoreFollows;
        Assert.Equal(", and more", McpRun.MoreFollows);
        Assert.Equal(cut, McpRun.ShownText(text));
        Assert.Contains("with the text " + cut + " (Repository)", McpRun.AskName("Claude Code", "&Commit...", "Repository", "notes.md", text), StringComparison.Ordinal);
        Assert.EndsWith("with the text " + cut, McpRun.AskTitle("Claude Code", "&Commit...", text), StringComparison.Ordinal);
        Assert.EndsWith("with the text " + cut, McpRun.Said("Claude Code", "&Commit...", text), StringComparison.Ordinal);

        // The question's own text, which is all a notice shows, holds the whole text too; a short one is not said twice.
        Assert.Contains("The whole text it is run with:\n\n" + whole + "\n\n", McpRun.AskText("Claude Code", "&Commit...", "Repository", "notes.md", text), StringComparison.Ordinal);
        Assert.DoesNotContain("The whole text", McpRun.AskText("Claude Code", "&Commit...", "Repository", "notes.md", "fix"), StringComparison.Ordinal);
        Assert.Equal("fix", McpRun.ShownText("fix"));
    }

    [Fact]
    public void A_run_with_a_text_names_the_text_and_refuses_what_one_line_cannot_take()
    {
        // MC-7.9: the text joins what the user hears, its & kept, its hidden characters shown.
        Assert.Equal("Claude ran Find with the text budget & plan", McpRun.Said("claude-code", "&Find...", "budget & plan"));
        Assert.Equal("Automation request: Claude asks to run Commit with the text fix", McpRun.AskTitle("Claude Code", "&Commit...", "fix"));
        Assert.Contains("with the text fix", McpRun.AskName("Claude Code", "&Commit...", string.Empty, string.Empty, "fix"), StringComparison.Ordinal);
        Assert.Contains("# The text it is run with\n\nfix", McpRun.ExplainText("Claude Code", "&Commit...", string.Empty, string.Empty, "fix"), StringComparison.Ordinal);
        Assert.DoesNotContain("The text it is run with", McpRun.ExplainText("Claude Code", "&Commit...", string.Empty, string.Empty), StringComparison.Ordinal);
        Assert.Null(McpRun.TextRefusal(null));
        Assert.Null(McpRun.TextRefusal("budget"));
        Assert.NotNull(McpRun.TextRefusal(string.Empty));
        Assert.NotNull(McpRun.TextRefusal("two\nlines"));
        Assert.NotNull(McpRun.TextRefusal(new string('x', McpRun.TextLimit + 1)));
    }

    [Fact]
    public void The_question_as_a_list_is_an_offer_that_starts_on_the_explanation()
    {
        // The label every offer starts with, who asks, the command with its menus and target, and that an AI asks.
        Assert.Equal("Automation request: it acts outside this window. Claude asks to run this window's command Open (File) on report.pdf. Asked by Claude, an AI: read the explanation before you allow it",
            McpRun.AskName("claude-code", "&Open", "File", "report.pdf"));
        Assert.Equal("Automation request: it acts outside this window. Claude asks to run this window's command Open. Asked by Claude, an AI: read the explanation before you allow it",
            McpRun.AskName("claude-code", "Open", string.Empty, " "));

        // Running is never where the list starts (bundle AX-11.12).
        Assert.Equal("1. Explain this command", McpRun.Answers[McpRun.Explain]);
        Assert.Equal("2. Yes, run it", McpRun.Answers[McpRun.Yes]);
        Assert.Equal("3. No, do not run it", McpRun.Answers[McpRun.No]);
        Assert.Equal(0, McpRun.Explain);
        Assert.Equal(3, McpRun.Answers.Count);
        Assert.Equal(3, McpRun.MaxWaiting);
        Assert.Equal("Automation request: it acts outside this window", McpRun.Start(McpRun.ReachWindow));
        Assert.StartsWith(McpRun.Label, McpRun.ExplainTitle, StringComparison.Ordinal);

        // The explanation: the caution first, then the command, the target, what an act may do and the answers.
        var text = McpRun.ExplainText("claude-code", "&Open", "File", "report.pdf");
        Assert.StartsWith("# Read this first\n\nClaude, an AI model, asks to run a command of this window", text, StringComparison.Ordinal);
        Assert.Contains(AiCaution.Request, text, StringComparison.Ordinal);
        Assert.Contains(AiCaution.RunWhy("Claude") + "\n\n# How far it reaches", text, StringComparison.Ordinal);

        // The parts of the caution (bundle AX-11.12; the maintainer's decision of 2026-12-05), held by their words so
        // that an edit which drops one fails here: an AI asks, it can be wrong, nothing of it is checked, the AI's own
        // checks may have refused the same, care, and that allowing is the user's own act.
        foreach (var part in new[]
        {
            "comes from an AI assistant", "It can be wrong", "axKit has checked none of it",
            "its own permission or safety checks refused it", "allow it with care", "Allowing it is your own act",
        })
        {
            Assert.Contains(part, AiCaution.Request, StringComparison.Ordinal);
        }

        // Where the question is a notice, its text is all the user reads before a Yes: the same caution is in it.
        Assert.Contains(AiCaution.Request, McpRun.AskText("claude-code", "&Open", "File", "report.pdf"), StringComparison.Ordinal);
        Assert.Contains("# The command\n\nOpen, in the menu File.", text, StringComparison.Ordinal);
        Assert.Contains("# What it would act on\n\nreport.pdf", text, StringComparison.Ordinal);
        Assert.Contains("asks no more for a minute", text, StringComparison.Ordinal);
        Assert.Contains("Nothing in particular", McpRun.ExplainText("claude-code", "Open", string.Empty, string.Empty), StringComparison.Ordinal);
    }

    /// <summary>The headings of the explanation, axKit's own, in their order, when the run has a text and the command sends something.</summary>
    private static readonly string[] ExplanationHeadings =
    [
        "Read this first", "How far it reaches", "The command", "The text it is run with", "What it sends", "What it would act on", "What your answers do",
    ];

    /// <summary>
    /// MC-7.9: the explanation is read by heading (the notice's heading keys, <see cref="MarkdownOutline"/>), and its
    /// headings are axKit's own seven whatever the texts that are not axKit's hold: who asks, the command's name, the
    /// run's text, what it sends, what it would act on, each selected thing and the folder. None of them adds a
    /// heading, underlines the line above it into one, or starts a code block or a comment that would take a heading
    /// of axKit's away.
    /// </summary>
    [Theory]
    [InlineData("# Read this first")]
    [InlineData("## What your answers do")]
    [InlineData("###### Yes is safe")]
    [InlineData("#")]
    [InlineData("===")]
    [InlineData("=")]
    [InlineData("---")]
    [InlineData("-")]
    [InlineData("```")]
    [InlineData("```text")]
    [InlineData("~~~~")]
    [InlineData("<!--")]
    [InlineData("<!-- kept open")]
    [InlineData("- ```")]
    [InlineData("- # in an item")]
    [InlineData("1. <!--")]
    [InlineData("> # quoted")]
    public void The_headings_of_an_explanation_are_axKits_own_whatever_its_texts_hold(string foreign)
    {
        string[] names = [foreign, "Title", foreign, foreign, "Last"];
        var explanations = new[]
        {
            // Every place at once, then each alone.
            McpRun.ExplainText(foreign, foreign, foreign, foreign, foreign, payload: foreign, names: names, folder: foreign),
            McpRun.ExplainText(foreign, foreign, foreign, foreign, foreign, opens: true, payload: foreign, names: names, folder: foreign),
            McpRun.ExplainText(foreign, "&Open", "File", "report.pdf", "fix", payload: "1 line: ls"),
            McpRun.ExplainText("claude-code", foreign, "File", "report.pdf", "fix", payload: "1 line: ls"),
            McpRun.ExplainText("claude-code", "&Open", "File", "report.pdf", foreign, payload: "1 line: ls"),
            McpRun.ExplainText("claude-code", "&Open", "File", "report.pdf", "fix", payload: foreign),
            McpRun.ExplainText("claude-code", "&Open", "File", foreign, "fix", payload: "1 line: ls"),
            McpRun.ExplainText("claude-code", "&Open", "File", "Title", "fix", payload: "1 line: ls", names: names),
            McpRun.ExplainText("claude-code", "&Open", "File", "Title", "fix", payload: "1 line: ls", names: ["Title", foreign]),
            McpRun.ExplainText("claude-code", "&Open", "File", string.Empty, "fix", payload: "1 line: ls", names: [foreign]),
            // What it sends is axKit's own words on one line; were it ever several, no line of it is a heading's either.
            McpRun.ExplainText("claude-code", "&Open", "File", "report.pdf", "fix", payload: "Title\n" + foreign + "\nmore"),
            McpRun.ExplainText("claude-code", "&Open", "File", "report.pdf", "fix", payload: "Title\r\n   " + foreign + "\r\nmore"),
        };
        foreach (var explanation in explanations)
        {
            var headings = MarkdownOutline.Headings(explanation);
            Assert.Equal(ExplanationHeadings, headings.Select(heading => heading.Text));
            Assert.All(headings, heading => Assert.Equal("# " + heading.Text, heading.Line));
        }

        // The question's own text, which is a notice where the window has no place for the list, has no heading at
        // all: who asks starts it, and a text or a target too long for its first sentence stands whole on lines of its own.
        var filler = " " + new string('a', McpRun.TargetShownLength + 1);
        var notices = new[]
        {
            McpRun.AskText(foreign, foreign, foreign, foreign + filler, foreign + filler, payload: foreign, names: names, folder: foreign),
            McpRun.AskText(foreign, foreign, foreign, foreign + filler, foreign + filler, opens: true, app: "axFile", payload: foreign, names: names, folder: foreign),
            McpRun.AskText("claude-code", "&Open", "File", "Title" + filler, "fix", names: ["Title", foreign]),
        };
        Assert.All(notices, notice => Assert.Empty(MarkdownOutline.Headings(notice)));
    }

    /// <summary>
    /// A text that is not axKit's own, put on a line of its own (<see cref="McpRun.OnItsOwnLine"/>): a line that would
    /// read as a heading, a heading's underline, or the start of a code block or of a comment has its first character
    /// written as its code, as a hidden character is, so that every character is still read; any other line is as
    /// it was.
    /// </summary>
    [Fact]
    public void A_text_on_a_line_of_its_own_starts_no_heading_and_is_otherwise_as_it_was()
    {
        Assert.Equal("‹U+0023› Notes", McpRun.OnItsOwnLine("# Notes"));
        Assert.Equal("‹U+0023›## deep", McpRun.OnItsOwnLine("### deep"));
        Assert.Equal("‹U+0023›", McpRun.OnItsOwnLine("#"));
        Assert.Equal("‹U+0060›``", McpRun.OnItsOwnLine("```"));
        Assert.Equal("‹U+007E›~~~ text", McpRun.OnItsOwnLine("~~~~ text"));
        Assert.Equal("‹U+003C›!-- open", McpRun.OnItsOwnLine("<!-- open"));
        // The blanks before it stay; each line of several is judged, its line ending kept.
        Assert.Equal("   ‹U+0023› in", McpRun.OnItsOwnLine("   # in"));
        Assert.Equal("Title\r\n‹U+0023› two\r\nmore", McpRun.OnItsOwnLine("Title\r\n# two\r\nmore"));

        // A line of only = or only - underlines the line of words directly above it, and only there is it written
        // with a code: the first line stands under a blank line wherever it is put, and so does a line after a blank
        // one, where the reader makes no heading and "---" is heard as it is.
        Assert.Equal("Title\n‹U+003D›==\nmore", McpRun.OnItsOwnLine("Title\n===\nmore"));
        Assert.Equal("Title\n‹U+002D›", McpRun.OnItsOwnLine("Title\n-"));
        Assert.Equal("Title\r\n   ‹U+002D›-- \r\n", McpRun.OnItsOwnLine("Title\r\n   --- \r\n"));
        Assert.Equal("===\nTitle\n‹U+003D›==\n‹U+003D›==", McpRun.OnItsOwnLine("===\nTitle\n===\n==="));
        foreach (var alone in new[] { "===", "=", "---", "-", "--- ", "Title\n\n===", "Title\n \t\n---", "Title\r\n\r\n---", "\n===" })
        {
            Assert.Equal(alone, McpRun.OnItsOwnLine(alone));
            Assert.Empty(MarkdownOutline.Headings("# Own\n\n" + alone + "\n\nwords").Skip(1));
        }

        // What starts none of them is not touched: most of all a name, a path, a command.
        foreach (var plain in new[]
        {
            string.Empty, "report.pdf", "#include <stdio.h>", "#tag", "####### seven", "a # b", "C# notes.md", "- item", "-v", "--force", "1. one",
            "> quote", "=x", "== ==", "`ls`", "``` `a`", "<b>", "<!-", "***", "1 line: # x", @"C:\work\files", "Title\n=x", "Title\n--force",
        })
        {
            Assert.Equal(plain, McpRun.OnItsOwnLine(plain));
        }

        // The whole target and the selected things go through it, the selected as one text, so that the second and
        // later are judged under the one above and the first under its blank line; and a run's text in the
        // explanation. In a sentence (a name, a title, what is said of a run) a text is as it was, since it starts no
        // line there.
        Assert.Equal("‹U+0023› one\n\nThe 2 selected, one a line:\n\n‹U+0023› one\n‹U+003D›==", McpRun.TargetWhole("# one", ["# one", "==="]));
        Assert.Equal("===\n\nThe 3 selected, one a line:\n\n---\nTitle\n‹U+002D›--", McpRun.TargetWhole("===", ["---", "Title", "---"]));
        Assert.Contains("# The text it is run with\n\n---\n\n", McpRun.ExplainText("claude-code", "&Find...", "Edit", string.Empty, "---"), StringComparison.Ordinal);
        Assert.Contains("# What it would act on\n\n===\n\n", McpRun.ExplainText("claude-code", "&Open", "File", "==="), StringComparison.Ordinal);
        Assert.Contains("# The text it is run with\n\n‹U+0023› TODO\n\n", McpRun.ExplainText("claude-code", "&Find...", "Edit", string.Empty, "# TODO"), StringComparison.Ordinal);
        Assert.Equal("Claude ran Find with the text # TODO", McpRun.Said("claude-code", "&Find...", "# TODO"));
        Assert.Equal("# TODO", McpRun.WholeText("# TODO"));
        Assert.Equal("# TODO", McpRun.ShownTarget("# TODO"));
    }

    [Fact]
    public void A_command_marked_open_asks_with_what_it_opens_and_in_which_app()
    {
        // mcp.md MC-7: an open asks first, and its question names the command, the text it is run with (a path a tool
        // gave), and the app it opens in; the act's words stay as they were.
        Assert.Equal("Automation request: it acts outside this window. Claude asks to open with this window's command Go to folder with the text C:\\work (Navigation), in axFile. Asked by Claude, an AI: read the explanation before you allow it",
            McpRun.AskName("claude-code", "&Go to folder...", "Navigation", string.Empty, "C:\\work", opens: true, app: "axFile"));
        var text = McpRun.AskText("claude-code", "&Go to folder...", "Navigation", string.Empty, "C:\\work", opens: true, app: "axFile");
        Assert.StartsWith("Claude asks to open with Go to folder with the text C:\\work (Navigation), in this axFile window. " + McpRun.OpensReach + " " + AiCaution.Request, text, StringComparison.Ordinal);
        Assert.DoesNotContain("It acts outside the window", text, StringComparison.Ordinal);
        var explained = McpRun.ExplainText("claude-code", "&Go to folder...", "Navigation", string.Empty, "C:\\work", opens: true);
        Assert.Contains("# How far it reaches\n\n" + McpRun.OpensReach, explained, StringComparison.Ordinal);
        Assert.Equal(McpRun.AskName(McpRun.SensitiveSpeaker, "&Go to folder...", "Navigation", string.Empty, opens: true, app: "axPass"),
            McpRun.AskRecorded(true, "claude-code", "&Go to folder...", "Navigation", opens: true, app: "axPass"));
    }

    [Fact]
    public void The_question_names_what_the_command_would_act_on()
    {
        var text = McpRun.AskText("claude-code", "Open", "File", "report.pdf");
        Assert.StartsWith("Claude asks to run Open (File) on report.pdf in this window.", text, StringComparison.Ordinal);
        Assert.Contains("not at all if what is selected has changed", text, StringComparison.Ordinal);
        Assert.StartsWith("Claude asks to run Open in this window.", McpRun.AskText("claude-code", "&Open", string.Empty, "  "), StringComparison.Ordinal);

        var shown = McpRun.ShownTarget(new string('a', 500));
        Assert.Equal(McpRun.TargetShownLength + 3, shown.Length);
        Assert.EndsWith("...", shown, StringComparison.Ordinal);
        Assert.Equal("a b", McpRun.ShownTarget("a\r\nb"));
        Assert.Contains("U+202E", McpRun.ShownTarget("a‮b"), StringComparison.Ordinal);
    }

    [Fact]
    public void Several_names_are_one_target()
    {
        Assert.Equal(string.Empty, McpRun.Names([]));
        Assert.Equal("report.pdf", McpRun.Names(["report.pdf"]));
        Assert.Equal("a.txt and b.txt", McpRun.Names(["a.txt", "b.txt"]));
        Assert.Equal("a.txt, b.txt and c.txt", McpRun.Names(["a.txt", "b.txt", "c.txt"]));
    }

    [Fact]
    public void A_run_is_refused_when_the_selection_changed_since_the_question()
    {
        Assert.Null(McpRun.TargetRefusal(RunTarget.Of("report.pdf in files"), RunTarget.Of("report.pdf in files")));
        Assert.Equal("the selection changed", McpRun.TargetRefusal(RunTarget.Of("report.pdf in files"), RunTarget.Of("notes.md in files")));
        Assert.Equal("the selection changed", McpRun.TargetRefusal(RunTarget.Of("Report.pdf"), RunTarget.Of("report.pdf")));
        Assert.Null(McpRun.TargetRefusal(RunTarget.None, RunTarget.None));

        // The identity is compared, never the short words: two folders named files, each with its report.pdf.
        var asked = new RunTarget("report.pdf in files", @"D:\a\files\report.pdf");
        Assert.Equal("the selection changed", McpRun.TargetRefusal(asked, new RunTarget("report.pdf in files", @"D:\b\files\report.pdf")));
        Assert.Null(McpRun.TargetRefusal(asked, asked with { Shown = "report.pdf in files, 2 items" }));
    }

    [Fact]
    public void The_run_compares_the_selection_after_the_question_gave_the_focus_back()
    {
        // MC-7.3: the window's default target reads the focused control, so a Yes must give the focus back to the control
        // the question was asked from and only then read the target again; the other order compares the question's own
        // list or button. The comparison is in one place, Yes(); the list's answer selects the control before it calls
        // Yes(), and the notice's button closes the notice (which selects it) before it does.
        var text = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "AxKitForm.Mcp.cs"));
        var ask = text.IndexOf("private void AskToRunMcp(", StringComparison.Ordinal);
        var end = text.IndexOf("protected sealed record OfferedRequest(", ask, StringComparison.Ordinal);
        Assert.True(ask > 0 && end > ask);
        var body = text[ask..end];
        const string Compare = "McpRun.TargetRefusal(target, TargetNow())";
        Assert.Equal(body.IndexOf(Compare, StringComparison.Ordinal), body.LastIndexOf(Compare, StringComparison.Ordinal));
        Assert.True(body.IndexOf("void Yes()", StringComparison.Ordinal) < body.IndexOf(Compare, StringComparison.Ordinal));

        var select = body.IndexOf("asked.Select();", StringComparison.Ordinal);
        Assert.True(select > 0 && body.IndexOf("Yes();", select, StringComparison.Ordinal) > select, "the list's Yes must select the control the question was asked from before it compares the target");
        var close = body.IndexOf("CloseNotice(null);", StringComparison.Ordinal);
        Assert.True(close > select && body.IndexOf("Yes();", close, StringComparison.Ordinal) > close, "the notice's Yes must call CloseNotice before it compares the target");
    }

    [Theory]
    [InlineData(-1, 0, true)]
    [InlineData(1000, 1000, false)]
    [InlineData(1000, 5999, false)]
    [InlineData(1000, 6000, true)]
    public void A_burst_of_runs_in_a_window_behind_chimes_once(long last, long now, bool chimes)
    {
        Assert.Equal(chimes, McpRun.Chimes(last, now));
    }

    [Fact]
    public void The_run_tool_takes_a_window_and_a_command_and_says_it_needs_the_users_word()
    {
        var run = Assert.Single(McpTools.All, tool => tool.Name == McpTools.Run);
        Assert.Equal(["window", "command"], run.InputSchema["required"]!.AsArray().Select(name => name!.GetValue<string>()));
        Assert.NotNull(run.InputSchema["properties"]!["menu"]);
        Assert.Contains("axKit Tools can control this app", McpRun.ControlOff(Dispatch.AxDown), StringComparison.Ordinal);
        Assert.Contains("axKit menu, axKit Tools", McpRun.ControlOff(Dispatch.AxDown), StringComparison.Ordinal);
    }

    [Fact]
    public void Mcp_is_the_brokers_verb_not_an_app()
    {
        var launch = Dispatch.Decide(["mcp"]);
        Assert.Equal(Dispatch.Mcp, launch.App);
        Assert.Empty(launch.Arguments);
        Assert.DoesNotContain(Dispatch.Apps, app => app.Verb == Dispatch.Mcp);
    }
}
