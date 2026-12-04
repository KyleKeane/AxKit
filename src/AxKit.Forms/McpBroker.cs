using System.Diagnostics;
using System.IO.Pipes;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using AxKit.Core;
using AxKit.Core.Mcp;

namespace AxKit.Forms;

/// <summary>
/// <c>AxKit.exe mcp</c> (docs/axKit/mcp.md MC-1.1, MC-6): the broker an AI client starts as its child and speaks MCP to
/// over standard input and output. It holds no window and no state of the apps: each tool call is a connection to one
/// window's pipe (<see cref="McpChannel"/>), which this Windows account alone may open and which is answered only
/// when this account owns it (<see cref="UserPipe.Connect(string, PipeDirection, int)"/>), or the broker's own work
/// (the apps, the open windows, opening an app). Each app's door is the permission (MC-6.4, the maintainer's
/// decision of 2026-12-02): each window answers by its own app's door, which is what counts, and a window whose door
/// is closed answers nothing, so it is not among the open windows; the broker asks a door itself only for an app it
/// opens and for a typed data tool's app. A call a window answered is written to the log by that window (MC-6.6); the
/// broker writes only what no window answered.
/// </summary>
public static class McpBroker
{
    private static readonly JsonSerializerOptions Readable = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>How long a window may take to answer one request.</summary>
    private const int AnswerMs = 10_000;

    /// <summary>How long a run may take to answer (MC-7.1): the window's thread, then what it says, then its state.</summary>
    private const int RunAnswerMs = 25_000;

    /// <summary>
    /// The longest answer of a window that is read: eight times the longest text a window gives
    /// (<see cref="McpChannel.MaxText"/>), which holds that text with every character of it escaped. A longer line
    /// ends the exchange, and the call is answered as one no window answered.
    /// </summary>
    private const int MaxAnswer = 8 * McpChannel.MaxText;

    /// <summary>Whether a window answered a request of the call in hand, and so wrote its line in the log; the broker runs one call at a time.</summary>
    private static bool _windowAnswered;

    /// <summary>Runs until the client closes standard input.</summary>
    public static void Run()
    {
        McpProtocol? protocol = null;
        protocol = new McpProtocol(() => McpTools.All, (tool, arguments) =>
        {
            var name = protocol!.ClientName;
            McpResult result;
            _windowAnswered = false;
            try
            {
                result = Call(tool, arguments, name);
            }
            catch (Exception ex)
            {
                // Whatever went wrong is the call's answer; the client keeps its server.
                Log.Error($"The AI tool {tool} failed", ex);
                result = new McpResult("axKit could not do it: " + ex.Message, true);
            }

            if (!_windowAnswered)
            {
                // MC-6.6: the broker's own work and what no window answered (the access off, no such window, an app
                // the broker started itself); the program is the one that started this broker, as a record.
                var program = ThisProgram.ParentId() is { } parent ? ThisProgram.ImageOf(parent) : null;
                McpAudit.Write(name, program ?? McpAudit.UnknownProgram, tool, arguments.ToJsonString(), McpAudit.Result(tool, result.IsError, result.Text));
            }

            return result;
        });

        // Outside call, pipe, AI tools: the standard input of the MCP server process ("AxKit.exe mcp"), on which the
        // AI tool that started it, Claude Code, sends its requests; the answers go back on standard output; on this
        // computer, never over the network.
        using var input = new StreamReader(Console.OpenStandardInput(), new UTF8Encoding(false));
        using var output = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };
        while (input.ReadLine() is { } line)
        {
            if (line.Length > 0 && protocol.Handle(line) is { } answer)
            {
                output.WriteLine(answer);
            }
        }
    }

    private static McpResult Call(string tool, JsonObject arguments, string client)
    {
        // MC-6.4: each window answers by its own app's door, which is what counts; the broker asks a door itself only
        // where no window answers (an app to open, a typed data tool's app with no window open to the tools).
        if (tool == McpTools.Run)
        {
            // MC-7: the window refuses while its app's control is off, in words that name the app.
            if (McpProtocol.Text(arguments["window"]) is not { } window || PipeOf(window) is not { } target)
            {
                return new McpResult("No such window: axkit_windows lists the ids.", true);
            }

            var run = "run " + JsonSerializer.Serialize(new { command = McpProtocol.Text(arguments["command"]), menu = McpProtocol.Text(arguments["menu"]), text = McpProtocol.Text(arguments["text"]), client });
            return Ask(target, run, RunAnswerMs);
        }

        if (tool == McpTools.Field)
        {
            // MC-7.10: as a run, the window refuses while its app's control is off.
            if (McpProtocol.Text(arguments["window"]) is not { } window || PipeOf(window) is not { } target)
            {
                return new McpResult("No such window: axkit_windows lists the ids.", true);
            }

            var select = arguments["select"] is System.Text.Json.Nodes.JsonValue value && value.TryGetValue<bool>(out var yes) && yes;
            return Ask(target, "field " + JsonSerializer.Serialize(new { field = McpProtocol.Text(arguments["field"]), select, client }));
        }

        if (tool == McpTools.DraftReport)
        {
            // MC-9.11: the newest axKit window that is not a sensitive app's opens its report form with the draft, and
            // refuses one that is empty or too long (McpReport.Refusal, the window's since 2026-12-02); nothing is sent
            // by the tool. A sensitive window refuses every draft (McpReport.SensitiveRefusal), so it is passed over
            // here (the closing look at 54fc94be, L6): until then an open axClip in front took every draft and refused it.
            // Since the lock-down, round 2 (point 4): a draft fills the window's form, which needs control, so the window is
            // the newest whose app's control is on; the window asks it again itself.
            if (Windows().FirstOrDefault(window => Dispatch.ByName(window.App) is { Sensitive: false } app && McpAccess.Of(app.Verb) == ToolsAccess.ReadAndControl) is not { } newest)
            {
                return new McpResult(McpReport.NoWindow, true);
            }

            return Ask(newest.Pipe, "report " + JsonSerializer.Serialize(new { text = McpProtocol.Text(arguments["text"]), kind = McpProtocol.Text(arguments["kind"]), client }));
        }

        if (tool == McpTools.Offer)
        {
            return Offer(arguments, client);
        }

        if (McpTools.AppTools.TryGetValue(tool, out var appTool))
        {
            return AppTool(tool, appTool.App, appTool.Changes, arguments, client);
        }

        if (McpTools.WindowRequests.TryGetValue(tool, out var request))
        {
            // The client's name rides with a read too, for the line the window writes in the log (MC-6.6).
            return McpProtocol.Text(arguments["window"]) is { } id && PipeOf(id) is { } pipe
                ? Ask(pipe, request + " " + JsonSerializer.Serialize(new { client }))
                : new McpResult("No such window: axkit_windows lists the ids.", true);
        }

        return tool switch
        {
            McpTools.Apps => Apps(),
            McpTools.Windows => new McpResult(JsonSerializer.Serialize(Windows().Select(w => new { window = w.Id, app = w.App, title = w.Title }), Readable)),
            McpTools.Open => Open(McpProtocol.Text(arguments["app"]), McpProtocol.Text(arguments["path"]), client),
            _ => new McpResult($"No tool {tool}.", true),
        };
    }

    /// <summary>
    /// MC-6.5: the apps, each with its verb, its name, what it opens, its access by axKit Tools as the file holds it
    /// (none, read, read and control) or, for a sensitive app, that only the user opens it in its window, and whether
    /// <c>axkit_open</c> asks the user first.
    /// </summary>
    private static McpResult Apps()
    {
        var settings = McpAccess.Load();
        return new McpResult(JsonSerializer.Serialize(Dispatch.Apps.Select(app => new
        {
            verb = app.Verb,
            name = app.Name,
            opens = app.Opens.ToString().ToLowerInvariant(),
            tools = app.Sensitive ? $"sensitive: only the user opens it, in its window ({McpRun.SessionOpen})" : McpAccess.Words(McpAccess.AccessIn(settings, app.Verb)),
            asksFirst = !app.Sensitive && app.RunsAProgram,
        }), Readable));
    }

    /// <summary>
    /// MC-8: a typed data tool, answered by the newest open window of its app (MC-D10), never by the broker itself. The
    /// app's door is asked here for the answer's words (read, and control for a tool that changes something) and again
    /// by the window, whose check counts. With no window of the app open nothing happens, and the answer says how to open one.
    /// </summary>
    private static McpResult AppTool(string tool, string verb, bool changes, JsonObject arguments, string client)
    {
        var access = McpAccess.Of(verb);
        if (access == ToolsAccess.None)
        {
            return new McpResult(McpRun.Closed(verb), true);
        }

        if (changes && access != ToolsAccess.ReadAndControl)
        {
            return new McpResult(McpRun.ControlOff(verb), true);
        }

        var app = Dispatch.Of(verb);
        if (Windows().FirstOrDefault(window => string.Equals(window.App, app.Name, StringComparison.OrdinalIgnoreCase)) is not { } target)
        {
            return new McpResult($"No {app.Name} window is open, and the tool works through one: axkit_open with the app {app.Verb} opens it on the user's own lists; then call {tool} again.", true);
        }

        var request = "app " + JsonSerializer.Serialize(new { tool, arguments, client });
        return Ask(target.Pipe, request, RunAnswerMs);
    }

    /// <summary>
    /// MC-9: a command offered to the user, in the axClaude window this session runs in: the window whose process is
    /// an ancestor of this broker (the window started Claude Code, which started the broker), or the axClaude window
    /// the client names. Never the newest one by default: the ! line runs in that window's session and folder. The
    /// window's own code checks the command and asks the user (<c>AxClaude.MainForm.McpAppRequest</c>).
    /// </summary>
    private static McpResult Offer(JsonObject arguments, string client)
    {
        if (McpOffer.Refusal(McpProtocol.Text(arguments["command"])) is { } refusal)
        {
            return new McpResult(refusal, true);
        }

        // The axClaude window answers by axClaude's door; closed, it is listed nowhere, so the answer says why here.
        if (McpAccess.Of(Dispatch.AxClaude) == ToolsAccess.None)
        {
            return new McpResult(McpRun.Closed(Dispatch.AxClaude), true);
        }

        var claude = Dispatch.Of(Dispatch.AxClaude).Name;
        var windows = Windows().Where(window => string.Equals(window.App, claude, StringComparison.OrdinalIgnoreCase)).ToList();
        OpenWindow? target;
        if (McpProtocol.Text(arguments["window"]) is { } id)
        {
            target = windows.FirstOrDefault(window => window.Id == id);
            if (target is null)
            {
                return new McpResult("No axClaude window has that id: axkit_windows lists the ids.", true);
            }
        }
        else
        {
            var ancestors = Ancestors();
            target = windows.FirstOrDefault(window => ancestors.Contains(window.ProcessId));
            if (target is null)
            {
                return new McpResult(McpOffer.NoWindow, true);
            }
        }

        var request = "app " + JsonSerializer.Serialize(new { tool = McpTools.Offer, arguments, client });
        return Ask(target.Pipe, request, RunAnswerMs);
    }

    /// <summary>The processes above this one, nearest first, eight at most: Claude Code, perhaps a shell or node between, then the window that started it.</summary>
    private static List<uint> Ancestors()
    {
        var ancestors = new List<uint>();
        var current = ThisProgram.ParentId();
        while (current is { } id && id != 0 && ancestors.Count < 8 && !ancestors.Contains(id))
        {
            ancestors.Add(id);
            current = ThisProgram.ParentOf(id);
        }

        return ancestors;
    }

    /// <summary>A window's answer to one request, as the tool's text.</summary>
    private static McpResult Ask(string pipe, string request, int timeoutMs = AnswerMs)
    {
        var answer = Exchange(pipe, request, timeoutMs);
        if (answer is null)
        {
            return new McpResult("The window did not answer.", true);
        }

        try
        {
            var node = JsonNode.Parse(answer);
            if (node is JsonObject { } error && McpProtocol.Text(error["error"]) is { } text)
            {
                return new McpResult(text, true);
            }

            return new McpResult(node?.ToJsonString(Readable) ?? answer);
        }
        catch (JsonException)
        {
            return new McpResult("The window's answer could not be read.", true);
        }
    }

    private sealed record OpenWindow(string Id, string Pipe, string App, string Title, long Handle, uint ProcessId);

    /// <summary>The windows that serve a pipe, the most recently used first (the Window menu's order).</summary>
    private static List<OpenWindow> Windows()
    {
        var windows = new List<OpenWindow>();
        foreach (var pipe in Pipes())
        {
            if (Exchange(pipe, "hello", AnswerMs) is not { } answer)
            {
                continue;
            }

            try
            {
                var hello = JsonNode.Parse(answer) as JsonObject;
                if (hello is not null && McpProtocol.Text(hello["app"]) is { } app)
                {
                    // The id is the pipe's sixteen random digits, after a run's mark when there is one (McpPipeName).
                    windows.Add(new OpenWindow(pipe[^16..], pipe, app, McpProtocol.Text(hello["title"]) ?? string.Empty, hello["handle"]?.GetValue<long>() ?? 0, (uint)(hello["process"]?.GetValue<long>() ?? 0)));
                }
            }
            catch (Exception ex) when (ex is JsonException or InvalidOperationException or FormatException)
            {
            }
        }

        var order = WindowMenu.OpenWindows().Select(window => (long)window.Handle).ToList();
        return [.. windows.OrderBy(window => order.IndexOf(window.Handle) is var i and >= 0 ? i : int.MaxValue)];
    }

    /// <summary>The names of this user's axKit windows' pipes, of this broker's kind: the user's own, or its test run's (<see cref="McpPipeName"/>).</summary>
    private static IEnumerable<string> Pipes()
    {
        var prefix = McpChannel.Prefix;
        var mark = AppPaths.RunMark;
        try
        {
            return Directory.GetFiles(@"\\.\pipe\").Select(Path.GetFileName).OfType<string>()
                .Where(name => name.StartsWith(prefix, StringComparison.Ordinal) && McpPipeName.SameKind(name[prefix.Length..], mark)).ToList();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    /// <summary>The pipe of a window id from <c>axkit_windows</c>: its name's random part, sixteen hex digits, nothing else.</summary>
    private static string? PipeOf(string id) =>
        id.Length == 16 && id.All(Uri.IsHexDigit) ? Pipes().FirstOrDefault(pipe => pipe.EndsWith(id, StringComparison.Ordinal)) : null;

    /// <summary>
    /// One request to one window (MC-6.3): connect, send the request, read the one answer. Null when any of it fails.
    /// </summary>
    private static string? Exchange(string pipeName, string request, int timeoutMs) => Exchange(pipeName, request, timeoutMs, out _);

    /// <summary>
    /// As above; <paramref name="sent"/> says whether the request was written to the window's pipe, for a caller that
    /// must know whether the window may be acting on it though no answer came. Nothing is written to a pipe of the
    /// right name that this user does not own (the second look at d439333f, M1): it is no window. The answer is one
    /// line of at most <see cref="MaxAnswer"/> characters; a longer one ends the exchange.
    /// </summary>
    private static string? Exchange(string pipeName, string request, int timeoutMs, out bool sent)
    {
        sent = false;
        try
        {
            // Outside call, pipe, AI tools: connects to one axKit window's pipe to ask it what it shows, for the AI
            // tool's request (docs/axKit/mcp.md MC-6.3).
            using var pipe = UserPipe.Connect(pipeName, PipeDirection.InOut, 2000);
            if (pipe is null)
            {
                Log.Info("A pipe named as an axKit window's is not this user's own; nothing was sent to it");
                return null;
            }

            using var reader = new StreamReader(pipe, new UTF8Encoding(false));
            using var writer = new StreamWriter(pipe, new UTF8Encoding(false)) { AutoFlush = true };

            // Once the line has gone the window may act on the request, whatever becomes of its answer; a write
            // that failed sent no whole line, and the window acts on none (until the third review of 2026-11-27
            // the flag went up before the write, and a pipe that broke there read as "may be starting").
            writer.WriteLine(request);
            sent = true;
            var answer = Task.Run(() => UserPipe.ReadLine(reader, MaxAnswer));
            if (!answer.Wait(timeoutMs) || answer.Result is not { } line)
            {
                return null;
            }

            // A window that answered wrote the call's line in the log (MC-6.6); a hello is no call.
            _windowAnswered |= request != "hello";
            return line;
        }
        catch (Exception ex) when (ex is IOException or TimeoutException or UnauthorizedAccessException or JsonException or InvalidOperationException or AggregateException)
        {
            return null;
        }
    }

    /// <summary>
    /// MC-6.5: an app on a path or none, as its own process; the arguments as a list, never through a shell. An app that
    /// starts a program, and axTask on a folder, are asked of the user first (MC-6.5a): in the window that started
    /// this session's Claude Code (axClaude, axHelp), or the newest axKit window; that window opens the app on a yes.
    /// Every other app is started by that same window too, where one is open (since 2026-11-27): the broker is a
    /// child of the AI tool, and what it starts belongs to that tool's processes. Over axClaude's stream Claude Code
    /// and everything under it are ended together when Claude Code is restarted or its window closes
    /// (<c>AxKit.Core.ChildJob</c>, which lets nothing leave), and an axDown opened here went with them, its unsaved
    /// text lost. A window's process is the user's own. With no window open, or one that says it did not start the
    /// app and will not, the broker starts the app itself, as before. Where the window may be starting it
    /// (<see cref="McpTools.StartOutcomeOf"/>: it took the request up and has not finished, or no answer came to a
    /// request that went), nobody starts it again and the client is told that it is not known
    /// (<see cref="McpTools.OpenNotKnown"/>); and the broker waits for that answer longer than the window may take
    /// over it (<see cref="RunAnswerMs"/> against the window's twenty seconds). Until the second review of 2026-11-27
    /// both waited ten seconds and every answer that was no yes counted as a refusal, so a window that was busy for
    /// ten seconds and the broker each started the app.
    /// </summary>
    private static McpResult Open(string? verb, string? path, string client)
    {
        var (arguments, refusal) = McpTools.OpenArguments(verb, path, Directory.Exists, File.Exists, McpTools.PassesLink, ToolPaths.Judge);
        if (arguments is null)
        {
            return new McpResult(refusal!, true);
        }

        // MC-6.5: only an app the user lets axKit Tools read is opened through them (a sensitive one never, above).
        if (McpAccess.Of(arguments[0]) == ToolsAccess.None)
        {
            return new McpResult(McpRun.Closed(arguments[0]), true);
        }

        var windows = Windows();
        var ancestors = Ancestors();
        var window = windows.FirstOrDefault(open => ancestors.Contains(open.ProcessId)) ?? windows.FirstOrDefault();
        if (McpTools.AsksFirst(arguments[0], arguments.Length > 1 ? arguments[1] : null))
        {
            if (window is null)
            {
                return new McpResult("No axKit window is open to axKit Tools: the user is asked in one before this app opens, a window of an app the user lets axKit Tools read.", true);
            }

            return Ask(window.Pipe, "open " + JsonSerializer.Serialize(new { arguments, client }));
        }

        if (window is not null)
        {
            var answer = Exchange(window.Pipe, "start " + JsonSerializer.Serialize(new { arguments, client }), RunAnswerMs, out var sent);
            switch (McpTools.StartOutcomeOf(answer, sent))
            {
                case McpTools.StartOutcome.Opened:
                    return new McpResult($"Opened {string.Join(" ", arguments)}.");
                case McpTools.StartOutcome.NotKnown:
                    return new McpResult(McpTools.OpenNotKnown, true);
                default:
                    // The window did not start it and will not: the broker does, below.
                    break;
            }
        }

        // The broker's own act from here on, whatever a window answered before it: the broker writes its line (MC-6.6).
        _windowAnswered = false;

        // Through the shell, which hands the new process none of this one's handles: a window holding the client's
        // output pipe would keep the client waiting for its end after the broker is gone.
        var start = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = true, WorkingDirectory = AppContext.BaseDirectory };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        // The app's door asked again just before the start (the closing look at 322f76d5, L4): a door closed since the
        // first read, which a window's refusal above may be, is honoured, in the door's own refusal.
        if (McpAccess.Of(arguments[0]) == ToolsAccess.None)
        {
            return new McpResult(McpRun.Closed(arguments[0]), true);
        }

        // Outside call, program, axKit: starts an axKit app for the AI tool axkit_open, this very program file with a
        // checked verb and path, through the shell so that the new window inherits none of the broker's pipes
        // (docs/axKit/mcp.md MC-6).
        using var process = Process.Start(start);
        return new McpResult(process is null ? "The app did not start." : $"Opened {string.Join(" ", arguments)}.", process is null);
    }
}
