using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using AxChatCloud.Core.Hooks;
using Microsoft.Win32.SafeHandles;

namespace AxChatCloud.Core.Streaming;

/// <summary>
/// The verb <c>AxKit.exe ask</c> (docs/axChatCloud/stream-mode.md SM-7.3): the program a Claude Code run over its
/// stream starts as its permission tool, and asks before a tool call that needs the user's word and for Claude's own
/// questions. It is a server of one tool over its standard input and output (MCP's JSON-RPC, one object a line),
/// and it holds no logic: each question goes, as it came, to the axChatCloud window that started this Claude Code, over
/// the window's own pipe, named in the environment the window gave (<see cref="Variable"/>) with the window's process
/// (its id and creation time), which alone it writes to (<see cref="Connect"/>), and
/// the window's answer goes back as it came. Where the window cannot be asked, or answers what is no answer, the
/// answer is no (<see cref="NoWindowWords"/>): nothing runs without the user's word because a pipe broke.
/// It waits for the user as long as the user takes; Claude Code ends it with the session.
/// <c>Program.Main</c> decides this verb before anything else runs, so that the process loads nothing of the windows.
/// Neutral towards the question: what a question and an answer hold is <see cref="ClaudeCodeStream"/>'s and the
/// window's. A window made for the stream names it at every start of Claude Code.
/// </summary>
public static class AskRelay
{
    /// <summary>The verb on the command line: <c>AxKit.exe ask</c>.</summary>
    public const string Verb = "ask";

    /// <summary>The server's name in the configuration Claude Code is given, and the one tool it has.</summary>
    public const string Server = "axask";
    public const string Tool = "approve";

    /// <summary>The tool as Claude Code names it, for <see cref="ClaudeCodeStream.PermissionToolOption"/>.</summary>
    public const string ToolName = "mcp__" + Server + "__" + Tool;

    /// <summary>The environment variable that carries the name of the window's pipe, with the process that serves it (its id and creation time); the pipe's name is written to no file.</summary>
    public const string Variable = "AXKIT_ASK_PIPE";

    /// <summary>Every pipe of the questions starts so; a name that does not is never connected to.</summary>
    public const string PipePrefix = "AxKit-ask-";

    /// <summary>How long the connection to the window's pipe may take. The answer itself has no limit: it is the user's.</summary>
    public const int ConnectMs = 2000;

    /// <summary>
    /// The time limit of one call of this server, in milliseconds, which the configuration gives Claude Code as the
    /// server's <c>timeout</c>: about 28 hours, Claude Code's own limit of a tool call when none is named. It is
    /// named so that Claude Code's idle limit does not end a question first: a call of a server over standard input
    /// and output that has said nothing for thirty minutes is ended with an error, and the user's question would end
    /// unanswered while the window still showed it; a server's own <c>timeout</c> is also the least that idle limit
    /// can be (docs/axChatCloud/stream-mode.md SM-7.3, measured).
    /// </summary>
    public const int CallTimeoutMs = 100_000_000;

    /// <summary>What Claude is told when the window could not be asked: no call runs for want of an answer.</summary>
    public const string NoWindowWords = "The window that asks the user could not be reached, so this was not allowed.";

    /// <summary>What Claude is told when the window could not read what Claude Code asked: the user was never asked, so the answer does not say that the user refused.</summary>
    public const string NotReadWords = "axKit could not read this request, so the user was not asked and it was not allowed.";

    /// <summary>What Claude is told when a call is larger than the window is ever asked about: it is not allowed, and Claude can make it smaller.</summary>
    public const string TooLargeWords = "This call is too large to be shown to the user whole, so it was not allowed. Do it in smaller parts.";

    /// <summary>The verb's whole run: Claude Code's requests on standard input, the answers on standard output, until the input ends.</summary>
    public static void Run()
    {
        try
        {
            // Outside call, pipe, Claude Code questions: the standard input of "AxKit.exe ask", on which the Claude
            // Code that started it as its permission tool writes each question (MCP's JSON-RPC); the answers go to
            // its standard output.
            using var input = new StreamReader(Console.OpenStandardInput(), new UTF8Encoding(false));
            var output = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };
            var variable = Environment.GetEnvironmentVariable(Variable);
            Serve(input, output, question => Ask(question, variable, Connect));
        }
        catch (Exception)
        {
            // Nothing is printed beside the protocol's own lines: Claude Code reads this process's output as answers.
        }
    }

    /// <summary>
    /// The server's loop: one request a line, one answer a line for every request that has an id. A question
    /// (<c>tools/call</c>) is handed to <paramref name="ask"/> as the bytes of its arguments, and what comes back is
    /// the tool's result when it is an answer (<see cref="IsAnswer"/>); null, or anything else, is answered with no.
    /// A line that is no request is passed over. Ends when the input ends.
    /// </summary>
    internal static void Serve(TextReader input, TextWriter output, Func<byte[], byte[]?> ask)
    {
        while (input.ReadLine() is { } line)
        {
            if (line.Trim().Length == 0)
            {
                continue;
            }

            JsonDocument document;
            try
            {
                // Deeper than the parser's own 64 levels: a call's input may nest further, and a request that is not
                // read gets no answer at all, on which Claude Code would wait. The one depth of
                // every place that reads a question or its answer.
                document = JsonDocument.Parse(line, new JsonDocumentOptions { MaxDepth = ClaudeCodeStream.AskDepth });
            }
            catch (JsonException)
            {
                continue;
            }

            using (document)
            {
                var root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("id", out var id))
                {
                    // A notification: nothing to answer.
                    continue;
                }

                var method = root.TryGetProperty("method", out var named) && named.ValueKind == JsonValueKind.String ? named.GetString() : null;
                var idText = id.GetRawText();
                switch (method)
                {
                    case "initialize":
                        var protocol = root.TryGetProperty("params", out var asked) && asked.ValueKind == JsonValueKind.Object && asked.TryGetProperty("protocolVersion", out var wanted) && wanted.ValueKind == JsonValueKind.String
                            ? wanted.GetRawText()
                            : "\"2024-11-05\"";
                        output.WriteLine($"{{\"jsonrpc\":\"2.0\",\"id\":{idText},\"result\":{{\"protocolVersion\":{protocol},\"capabilities\":{{\"tools\":{{}}}},\"serverInfo\":{{\"name\":\"{Server}\",\"version\":\"1\"}}}}}}");
                        break;

                    case "tools/list":
                        output.WriteLine($"{{\"jsonrpc\":\"2.0\",\"id\":{idText},\"result\":{{\"tools\":[{{\"name\":\"{Tool}\",\"description\":\"Asks the user of axChatCloud whether a tool call may run, and passes Claude's own questions on.\",\"inputSchema\":{ClaudeCodeStream.PermissionToolInputSchema}}}]}}}}");
                        break;

                    case "tools/call":
                        var answer = Answer(root, ask);
                        output.WriteLine($"{{\"jsonrpc\":\"2.0\",\"id\":{idText},\"result\":{{\"content\":[{{\"type\":\"text\",\"text\":{JsonSerializer.Serialize(answer)}}}]}}}}");
                        break;

                    default:
                        output.WriteLine($"{{\"jsonrpc\":\"2.0\",\"id\":{idText},\"result\":{{}}}}");
                        break;
                }
            }
        }
    }

    /// <summary>The answer to one question: the window's, when the question could be asked and what came back is an answer; else no.</summary>
    private static string Answer(JsonElement call, Func<byte[], byte[]?> ask)
    {
        if (!call.TryGetProperty("params", out var parameters) || parameters.ValueKind != JsonValueKind.Object
            || !parameters.TryGetProperty("arguments", out var arguments) || arguments.ValueKind != JsonValueKind.Object)
        {
            return ClaudeCodeStream.DenyAnswer(NoWindowWords);
        }

        var question = Encoding.UTF8.GetBytes(arguments.GetRawText());
        if (question.Length > HookFrame.MaxBody)
        {
            // Said as what it is: the window was there, the call was too large to be put to the user whole.
            return ClaudeCodeStream.DenyAnswer(TooLargeWords);
        }

        byte[]? answered;
        try
        {
            answered = ask(question);
        }
        catch (Exception)
        {
            answered = null;
        }

        if (answered is null)
        {
            return ClaudeCodeStream.DenyAnswer(NoWindowWords);
        }

        var text = Encoding.UTF8.GetString(answered);
        return IsAnswer(text) ? text : ClaudeCodeStream.DenyAnswer(NoWindowWords);
    }

    /// <summary>Whether a text is an answer Claude Code takes: one JSON object whose <c>behavior</c> is allow or deny.</summary>
    public static bool IsAnswer(string text)
    {
        try
        {
            using var document = JsonDocument.Parse(text, new JsonDocumentOptions { MaxDepth = ClaudeCodeStream.AskDepth });
            return document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty("behavior", out var behavior)
                && behavior.ValueKind == JsonValueKind.String
                && behavior.GetString() is "allow" or "deny";
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>
    /// One question to the window: the pipe named in the variable is connected to, held to the process the name
    /// carries, the question written as one frame, and the answer's frame read, however long the user takes. Null
    /// when the variable names no pipe of the questions or carries no process (its id and creation time), the window
    /// is not there in time, the pipe is not this user's own or not served by that very process, or it breaks; never
    /// an exception.
    /// </summary>
    internal static byte[]? Ask(byte[] question, string? variableValue, Func<string, PipeServer, int, Stream?> connect)
    {
        try
        {
            if (question.Length > HookFrame.MaxBody || !HookFrame.TryParseVariable(variableValue, PipePrefix, out var name, out var server) || server is null)
            {
                return null;
            }

            using var pipe = connect(name, server, ConnectMs);
            if (pipe is null)
            {
                return null;
            }

            HookFrame.Write(pipe, question);
            return HookFrame.Read(pipe, out _);
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// The window's pipe by its name, connected within <paramref name="timeoutMs"/>, and given only when this user owns
    /// it and it is not below Medium integrity (<see cref="AxKit.Core.UserPipe.Connect(string, PipeDirection, int)"/>)
    /// and Windows says that the very process the name carries, by its id and its creation time, serves it
    /// (<see cref="ServedBy"/>): a pipe of this name that another Windows account made is no window, and nor is one
    /// this account's other processes made, as in the pause after a fault of the window's pipe, when its name is free
    /// (SM-7.3). Such a pipe is closed with nothing written to it, null, and the answer is no. The check of the
    /// serving process is the maintainer's decision of 2026-12-13, the one exception to bundle AX-11.13's "axKit does
    /// not prove itself to itself". It throws when the pipe is not there in time.
    /// Why the creation time beside the id: Windows gives an id to another process once the process that had it has
    /// ended, and Claude Code and this relay can outlive the window (<see cref="StreamHost"/> puts Claude Code into a
    /// job that ends with the window's process, and Claude Code starts this relay inside it, but Windows may give no
    /// job, and npm's claude.cmd may start its node before cmd.exe is put into the job; a window that ends without
    /// stopping Claude Code, a crash, leaves them). A process that was given the window's old id was made later, so its
    /// creation time is another, and its pipe is refused like any other. What this does not keep out: code running as
    /// the user that acts inside the window's own process, or takes the pipe's handle out of it (AX-11.13): Windows
    /// names the process that made the pipe, and says no more than that.
    /// </summary>
    internal static Stream? Connect(string name, PipeServer server, int timeoutMs)
    {
        // Outside call, pipe, Claude Code questions: connects to the pipe of the axChatCloud window that started this
        // Claude Code, named in the environment it gave, and only when that window's own process serves it, writes the
        // question and reads the user's answer; on this computer, never over the network.
        var pipe = AxKit.Core.UserPipe.Connect(name, PipeDirection.InOut, timeoutMs);
        if (pipe is null)
        {
            return null;
        }

        var served = false;
        try
        {
            served = ServedBy(pipe, server);
        }
        finally
        {
            if (!served)
            {
                pipe.Dispose();
            }
        }

        return served ? pipe : null;
    }

    /// <summary>
    /// Whether Windows says that the process <paramref name="server"/> names serves the pipe at the other end of
    /// <paramref name="pipe"/>: the serving process's id is the name's, and the process of that id was created at the
    /// name's time exactly. False when Windows does not say either. The two steps need no lock: a process that ended
    /// between them and whose id was given again has another creation time.
    /// </summary>
    internal static bool ServedBy(PipeStream pipe, PipeServer server) =>
        GetNamedPipeServerProcessId(pipe.SafePipeHandle, out var served) && served == server.ProcessId
        && CreatedAt(served) == server.Created;

    /// <summary>
    /// When the process of this id was created (FILETIME, as Windows gives it); null when it is gone or may not be asked.
    /// The one reading of a creation time, for the name the window makes and for the relay's check, so that both
    /// compare the same value.
    /// </summary>
    internal static long? CreatedAt(uint processId)
    {
        var process = OpenProcess(ProcessQueryLimitedInformation, false, processId);
        if (process == 0)
        {
            return null;
        }

        try
        {
            return GetProcessTimes(process, out var created, out _, out _, out _) && created > 0 ? created : null;
        }
        finally
        {
            CloseHandle(process);
        }
    }

    /// <summary>
    /// A new name for a pipe of one start of Claude Code that this process serves (the window's, the probe's), which is
    /// the variable's value for that start's environment: it carries this process, its id and creation time, to which
    /// the relay holds the pipe. Throws <see cref="InvalidOperationException"/> when Windows does not give this
    /// process's creation time.
    /// </summary>
    public static string NewPipeName(string userSid)
    {
        var id = (uint)Environment.ProcessId;
        var created = CreatedAt(id) ?? throw new InvalidOperationException("No creation time for this process");
        return HookFrame.NewPipeName(PipePrefix, new PipeServer(id, created), userSid);
    }

    private const uint ProcessQueryLimitedInformation = 0x1000;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetNamedPipeServerProcessId(SafePipeHandle pipe, out uint serverProcessId);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern nint OpenProcess(uint access, bool inherit, uint processId);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetProcessTimes(nint process, out long creation, out long exit, out long kernel, out long user);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(nint handle);

    /// <summary>
    /// The configuration that names this program as the one server, for Claude Code's <c>--mcp-config</c>: the
    /// program's path and the verb, the time limit of a call (<see cref="CallTimeoutMs"/>), nothing of the pipe,
    /// whose name travels in the environment alone and is never written to a file.
    /// </summary>
    public static string ConfigText(string program)
    {
        // The text is compared whole with the file's (WriteConfig): keep it one form for one program.
        using var buffer = new MemoryStream();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            writer.WriteStartObject("mcpServers");
            writer.WriteStartObject(Server);
            writer.WriteString("command", program);
            writer.WriteStartArray("args");
            writer.WriteStringValue(Verb);
            writer.WriteEndArray();
            // The question waits for the user: no idle limit of Claude Code's ends it first (CallTimeoutMs).
            writer.WriteNumber("timeout", CallTimeoutMs);
            writer.WriteEndObject();
            writer.WriteEndObject();
            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(buffer.ToArray());
    }

    /// <summary>
    /// Writes the configuration for <paramref name="program"/> when the file is missing or holds another text
    /// (another build, a copy that moved), as the file of axKit Tools is written; true when it was written. Written whole or
    /// not at all, so that a Claude Code starting in another window never reads half a file. Throws as
    /// <see cref="File.WriteAllText(string, string)"/> does: the caller then does not start Claude Code over its
    /// stream, since without the relay nothing could be asked (SM-7.2).
    /// </summary>
    public static bool WriteConfig(string file, string program)
    {
        var text = ConfigText(program);
        if (File.Exists(file) && File.ReadAllText(file) == text)
        {
            return false;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file))!);
        AxKit.Core.SafeFile.WriteAllText(file, text);
        return true;
    }
}
