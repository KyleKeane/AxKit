using System.Security.Cryptography;
using System.Text;

namespace AxKit.Core.Mcp;

/// <summary>
/// The record of every call through axKit Tools (docs/axKit/mcp.md MC-5.2, MC-6.6): one line in <see cref="AppPaths.McpAuditFile"/>
/// per call, with the time, the client, the tool, a short hash of the arguments (never the arguments themselves, which
/// may name the user's files) and the result. A line that cannot be written is logged and the call goes on.
/// </summary>
public static class McpAudit
{
    /// <summary>One line of the words as given: "2026-10-24 21:05:03  Claude Code (a .exe program, its name 10 characters)  axkit_open  args 3f2a…  done" when the caller was named by <see cref="LogNames"/> first (<see cref="Write"/> does).</summary>
    public static string Line(DateTime time, string client, string program, string tool, string arguments, string result) =>
        $"{time:yyyy-MM-dd HH:mm:ss}  {Clean(client)} ({Clean(program)})  {Clean(tool)}  args {Hash(arguments)}  {Clean(result)}";

    /// <summary>
    /// The line as the file holds it (docs/axKit/mcp.md MC-6.6, SPEC AX-5.1a): the program by its kind and the length of
    /// its name, and a path in the client's own word or in the result written as <see cref="LogNames.File(string?, bool)"/>
    /// writes it; the full names only when <paramref name="detailed"/> (Options, Developer, Detailed log).
    /// </summary>
    public static string Line(DateTime time, string client, string program, string tool, string arguments, string result, bool detailed) =>
        Line(time, LogNames.WithoutPaths(client, detailed), LogNames.Program(program, detailed), tool, arguments, LogNames.WithoutPaths(result, detailed));

    /// <summary>Writes the call's line, its caller named through <see cref="LogNames"/> as the switch now stands.</summary>
    public static void Write(string client, string program, string tool, string arguments, string result) =>
        Append(AppPaths.McpAuditFile, Line(DateTime.Now, client, program, tool, arguments, result, LogNames.Detailed));

    /// <summary>
    /// How long a line waits for another window's line to the same file (docs/axKit/mcp.md MC-6.6): a holder keeps the
    /// file's mutex for one append and at most one roll, each well under a millisecond, so half a second is hundreds of
    /// such lines one after another, and still nothing a tool call would be held up by.
    /// </summary>
    public const int MutexWaitMilliseconds = 500;

    /// <summary>The name of the log's mutex: the same for every window of this user that writes <paramref name="path"/>, whatever the case of its path (<see cref="FileMutex"/>).</summary>
    public static string MutexName(string path) => FileMutex.Name("AxKit.ToolsLog.", path);

    /// <summary>
    /// Appends one line to the file, which first becomes <c>mcp-audit.old.log</c> once it has passed a megabyte, as every
    /// log does (<see cref="LogRoll"/>); a roll that cannot be made leaves the line written to the file as it is. The roll
    /// and the append are made together under the file's mutex (<see cref="MutexName"/>), so that two windows that answer
    /// a call at the same instant neither lose a line to a sharing violation nor both roll the file, the second replacing
    /// the old file with a short one. The wait has an end (<paramref name="waitMilliseconds"/>, by default
    /// <see cref="MutexWaitMilliseconds"/>): when it ends without the mutex, the line is not written and the app's own log
    /// says so, with the audit line's own parts and nothing more of the call, and the call goes on. A mutex whose holder
    /// ended is taken (<see cref="FileMutex.Held"/>).
    /// </summary>
    public static void Append(string path, string line, int waitMilliseconds = MutexWaitMilliseconds)
    {
        try
        {
            // Security rule SR-32: The log of axKit Tools writes a line for every call.
            using var mutex = new Mutex(false, MutexName(path));
            if (!FileMutex.Held(mutex, waitMilliseconds))
            {
                Log.Error($"The log of axKit Tools was not written: another window held it for {waitMilliseconds} ms. The line: {line}");
                return;
            }

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!); // Data written, tools-log: the log of axKit Tools.
                LogRoll.IfFull(path);
                File.AppendAllText(path, line + Environment.NewLine); // Data written, tools-log: the log of axKit Tools.
            }
            finally
            {
                mutex.ReleaseMutex();
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or WaitHandleCannotBeOpenedException)
        {
            Log.Error("The log of axKit Tools was not written", ex);
        }
    }

    /// <summary>
    /// The result as the line holds it. A command run is named, so that the user can
    /// read what an AI assistant ran: "done: ran Word wrap", the name cut before a recent file's path ("1. notes.md"). A
    /// refusal's first line goes through <see cref="Redaction"/>, since it may quote a path the client gave.
    /// <paramref name="text"/> is the tool's answer; for <c>axkit_window_run</c> the window's own (<see cref="RunResult"/>).
    /// An <c>axkit_open</c> has two results of its own: "not known" when the window that was asked to start the app
    /// did not say how it ended (<see cref="McpTools.OpenNotKnown"/>), not "refused or failed", since the app may have
    /// opened; and "asked the user" for an app that is asked first, not "done", since nothing opens before the user's
    /// yes. Any request the window took up and did not finish in time (<see cref="McpTools.RequestNotKnown"/>) is
    /// "not known" too, since it may have been done. A sensitive window's answer (<paramref name="sensitive"/>, MC-4.6) is written without its words: a refusal
    /// as "refused or failed" with the gate's own name for it when it has one (<see cref="McpRun.RefusalKind"/>), since
    /// the sentence can quote the title of the notice the window shows; a command run as <see cref="RunResult"/> names it.
    /// </summary>
    public static string Result(string tool, bool failed, string text, bool sensitive)
    {
        var first = text.Split('\n')[0].Trim();
        if (failed && (first == McpTools.RequestNotKnown || (tool == McpTools.Open && first == McpTools.OpenNotKnown)))
        {
            return "not known";
        }

        if (failed)
        {
            return !sensitive ? "refused or failed: " + Redaction.Redact(first)
                : McpRun.RefusalKind(first) is { } kind ? $"refused or failed ({kind})"
                : "refused or failed";
        }

        if (tool == McpTools.Open && McpTools.OpenWasAsked(text))
        {
            return "asked the user";
        }

        return tool == McpTools.Run ? RunResult(text, sensitive) : "done";
    }

    /// <summary>
    /// What became of an <c>axkit_window_run</c>, from the window's answer (MC-7.1) and with the label the window
    /// matched, never the client's own argument: "done: ran Word wrap" only for a command the window ran; "asked the
    /// user: Delete" for an act command, which runs only if the user says so in the window; "not run: Find" when a
    /// notice, a dialog, the switch or a disabled item stopped it in between; "not known" when the window had not
    /// taken it up or closed. In a sensitive window (<paramref name="sensitive"/>) a command that is an entry of a list of
    /// the user's own things is named by its number (<see cref="RecentActions.LabelOrEntryNumber"/>), "done: ran entry 1".
    /// </summary>
    public static string RunResult(string answer, bool sensitive)
    {
        try
        {
            if (System.Text.Json.Nodes.JsonNode.Parse(answer) is System.Text.Json.Nodes.JsonObject window
                && (McpProtocol.Text(window["command"]) ?? McpProtocol.Text(window["ran"])) is { } label
                && (sensitive ? RecentActions.LabelOrEntryNumber(label, string.Empty) : NameOnly(label)) is { Length: > 0 } name)
            {
                return window["ran"] is not null ? "done: ran " + name
                    : window["asked"] is not null ? "asked the user: " + name
                    : window["notRun"] is not null ? "not run: " + name
                    : "not known";
            }
        }
        catch (System.Text.Json.JsonException)
        {
            // An answer that is no JSON says nothing of what ran.
        }

        return "not known";
    }

    /// <summary>A command's name without the path a recent file's entry carries in brackets: "1. notes.md (C:\…\notes.md)" is "1. notes.md".</summary>
    private static string NameOnly(string command)
    {
        var bracket = command.IndexOf(" (", StringComparison.Ordinal);
        return (bracket > 0 ? command[..bracket] : command).Trim();
    }

    /// <summary>The first 16 hex digits of the arguments' SHA-256: the same arguments give the same digits, and nothing of them can be read back.</summary>
    public static string Hash(string arguments) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(arguments)))[..16];

    // Security rule SR-33: No client's name or other text in the log of axKit Tools can break its line.
    /// <summary>A text on one line: a client's name is its own to choose and may hold line breaks that would forge a line.</summary>
    private static string Clean(string text) =>
        new(text.Select(c => char.IsControl(c) ? ' ' : c).Take(200).ToArray());

    /// <summary>The requests a window's pipe answers (docs/axKit/mcp.md MC-6.2): the first word of a request's line.</summary>
    public static readonly IReadOnlyList<string> Requests = ["hello", "state", "list", "text", "commands", "said", "run", "field", "report", "open", "start", "app"];

    /// <summary>
    /// A request as the app's log names it: "the request run" for a request the window knows, and "an unknown
    /// request" for any other first word, which is whatever the connected program wrote and never goes into the app's
    /// log.
    /// </summary>
    public static string LogName(string verb) => Requests.Contains(verb) ? "the request " + verb : "an unknown request";

    /// <summary>What a request names its client with when it names none (a program that connected to the window's pipe itself): <see cref="AiCaution.Unnamed"/>, "An AI assistant that gave no name", in the log line and in every word the user hears of it.</summary>
    public const string UnnamedClient = AiCaution.Unnamed;

    /// <summary>
    /// The line's parts for a request a window answered (MC-6.6): the client as the
    /// request names it (its own word, never proof), the tool the request is of, and the result read off the
    /// window's own answer, an <c>error</c> member being a refusal. <paramref name="verb"/> and
    /// <paramref name="argument"/> are the request's line as the window split it; <paramref name="sensitive"/> for a
    /// sensitive app's window, whose refusals are written by their kind alone (<see cref="Result"/>).
    /// </summary>
    public static (string Client, string Tool, string Result) OfRequest(string verb, string argument, string answer, bool sensitive)
    {
        System.Text.Json.Nodes.JsonObject? asked = null;
        System.Text.Json.Nodes.JsonObject? said = null;
        try
        {
            asked = argument.Length > 0 ? System.Text.Json.Nodes.JsonNode.Parse(argument) as System.Text.Json.Nodes.JsonObject : null;
        }
        catch (System.Text.Json.JsonException)
        {
            // An argument that is no JSON names no client and no tool.
        }

        try
        {
            said = System.Text.Json.Nodes.JsonNode.Parse(answer) as System.Text.Json.Nodes.JsonObject;
        }
        catch (System.Text.Json.JsonException)
        {
            // An answer that is no JSON is no refusal.
        }

        var tool = verb switch
        {
            "run" => McpTools.Run,
            "field" => McpTools.Field,
            "report" => McpTools.DraftReport,
            "open" or "start" => McpTools.Open,
            "app" => McpProtocol.Text(asked?["tool"]) ?? verb,
            _ => McpTools.WindowRequests.FirstOrDefault(request => request.Value == verb).Key ?? verb,
        };
        var error = McpProtocol.Text(said?["error"]);
        return (McpProtocol.Text(asked?["client"]) ?? UnnamedClient, tool, Result(tool, error is not null, error ?? answer, sensitive));
    }

    /// <summary>
    /// The program that asked, for the line: the program file of the process at the other end of the window's pipe,
    /// as Windows names it; when that is axKit's own broker (this very program file), the program that started the
    /// broker, which is the AI client. A record of who asked and never a gate: any program of this Windows account
    /// may ask while the switches are on, and one of them can start the broker itself.
    /// </summary>
    public static string Asker(uint? pipeClient)
    {
        if (pipeClient is not { } id)
        {
            return UnknownProgram;
        }

        var program = ThisProgram.ImageOf(id);
        return string.Equals(program, Environment.ProcessPath, StringComparison.OrdinalIgnoreCase) && ThisProgram.ParentOf(id) is { } starter && ThisProgram.ImageOf(starter) is { } client
            ? client
            : program ?? UnknownProgram;
    }

    /// <summary>What the line names when Windows cannot say which program asked.</summary>
    public const string UnknownProgram = "unknown program";
}
