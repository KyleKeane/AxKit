// The stand-in of Claude Code's stream for window scripts (docs/axChatCloud/stream-mode.md SM-10.2; docs/axKit/automation.md
// section 2, "The stand-in of Claude Code"). A mode of this runner, since the runner's own program is the one thing every
// run has: Program.Main puts its path into AXKIT_STANDIN before the first script, and the windows of the run inherit it.
// It is a process of lines, as Claude Code is with -p --input-format stream-json --output-format stream-json. (The
// option --stream told it from a first mode, which is gone; the verb and the option a script's claude.cmd names
// stayed.) A script's claude.cmd is one line:
//
//   @"%AXKIT_STANDIN%" standin --stream <case> %*
//
// It plays a recording of the real stream, one of tests/fixtures/streams (their page says what a file holds): the
// lines Claude Code wrote are written to standard output in their order, and where the recording has something the
// host wrote, the stand-in waits until the window has written that kind of thing to its standard input. So a script
// follows a real turn of Claude Code 2.1.327 without Claude Code, the network or a model, and the window's own
// writing is what moves the play on. It needs nothing of the user's and writes only stream-standin.log in the working
// folder (kinds and numbers, never a text) and, with --session, a session file inside the run's folder.
//
// Usage:
//   AxAutomate standin --stream <case | file.jsonl> [--session <record>] [--signed-out] <Claude Code's arguments>
//       auth status and auth login as Claude Code's arguments are its sign-in (docs/axChatCloud/stream-mode.md SM-6.2):
//       status ends with 0, signed in; with --signed-out it ends with 1 until auth login has run in the working
//       folder, which leaves the file stand-in-signed-in there. Nothing is played and nothing printed.
//       --session writes tests/fixtures/records/<record>.jsonl as the session file of the stand-in's conversation,
//       where Claude Code keeps it, before the play: under CLAUDE_CONFIG_DIR, which must lie in the run's folder
//       (the script's claude.cmd sets it), so that a window started there after it takes that conversation up
//       (docs/axChatCloud/stream-mode.md SM-8.2; script 51). Several records separated by commas are several earlier
//       conversations, the last named the newest (SM-8.5; script 58).
//       <case> is a file's name without its ending under tests/fixtures/streams of the run's repository: the one the
//       runner works in, which it hands to everything it starts in AXKIT_STANDIN_REPOSITORY (--repository, or the
//       folder above the runner that holds AxKit.sln), else the one above this program. A runner built outside the
//       repository, as nvda-pass.ps1 builds it into %TEMP%, has none above itself: were that place alone looked
//       in, every stream script of an NVDA pass would end at once, with code 2. A path that ends in .jsonl is taken
//       as it is. --version as the first of Claude Code's arguments prints the recording's version and ends.
//   Exit code: the recording's own (0, or what Claude Code ended with), or 2 with one line on standard error
//   ("stand-in: ...") for a recording it cannot play or a window that wrote something else than the recording has;
//   the window shows that line when the process ends (SM-9.3), where a script's expectations meet it.
//
// What it does with each record of a recording, in order:
//   meta                  the version, for --version and for its own answer to the first request
//   in, message           waits for a message of the window's. Its text need not be the recording's: where Claude
//                         Code's line that sends the message back holds the recorded text, the window's text is put
//                         in its place, so that the window sees its own message come back; and where a line holds
//                         the recording's id of the message (message-N: its states, its line come back, the end
//                         line's list, an interrupt's answer), the id the window wrote it with, so that the window
//                         follows its messages by Claude Code's states as it does with the real one (SM-5.10)
//   in, initialize | interrupt | mode
//                         waits for that request of the window's; the answer the recording holds for it is written
//                         with the name the window gave its request
//   in, closed            waits until the window closes the input, which is how it tells Claude Code to end; but when
//                         the recording ends with a code that is not 0, Claude Code ended by itself there, and so
//                         does the stand-in
//   out                   the line, after the pause the recording has before it, 150 ms at most
//   ask                   Claude Code asked a question here. The stand-in asks it as Claude Code does on its stream
//                         (docs/axChatCloud/stream-mode.md SM-7.3): a control request of the subtype can_use_tool with
//                         the recorded tool, call and input, and, when the record has them, Claude Code's suggestions
//                         (suggestions), its reason (reason), who asks (reasonType) and a hook's event (hookEvent); then
//                         it waits for the window's answer with the request's id as long as the window takes. Meanwhile
//                         a request of the window's is answered as below, a message is kept for the next record that
//                         waits for one, and an interrupt takes the question back (control_cancel_request, as Claude
//                         Code does) before it is answered. Only an answer of the subtype success answers it; the log
//                         names its behaviour and counts the permission updates it gave back, never a value, and says
//                         in fixed words whether those are the suggestions asked with, unchanged, and whether the
//                         input came back as asked (AxAutomate.Core GivenBack; axChatCloud's script 111). A
//                         hand-written record with withdrawAfterMs has Claude Code take the question back by itself
//                         when no answer came in that many milliseconds. Without --permission-prompt-tool stdio among
//                         the arguments nothing is asked
//   answer                what the recording's own answer was, for the log: the lines that follow in the recording are
//                         what Claude Code wrote after that answer, whatever the window answered
//   exit                  ends with the code
//   repeat                a hand-written record (no recording has it): the lines of its "lines" (each a line of
//                         Claude Code's, as an out record's "line") written "times" times, a round every "every" ms
//                         from the first, which comes at once, and "gap" ms between two lines of a round (0 when
//                         absent). In every string of a line {n} is the round's number from 1, and {n-K} that number
//                         less K (call-{n-10}: the call of ten rounds before, none in the first ten). The output at a
//                         fixed rhythm for the scripts that read the conversation while it arrives (tests/scripts/
//                         axChatCloud, the scripts named "-while-output-arrives"); the window's lines meanwhile wait
//                         for the next record that reads them
// A request of the window's that the recording does not have where it comes (the first request of every start, which
// only one recording holds) is answered by the stand-in itself as Claude Code answers it: the first request with the
// permission mode "default" and the recording's version, any other with success. A message where the recording has
// none ends the play with the line on standard error.

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using AxAutomate.Core;

namespace AxAutomate;

/// <summary>
/// The stand-in of Claude Code's stream: a recording of the real stream played to a window as Claude Code would
/// write it, moved on by what the window writes (the file's header has the usage and the records).
/// </summary>
internal static partial class StreamStandIn
{
    /// <summary>The runner's first argument for the stand-in (Program.Main).</summary>
    public const string Verb = "standin";

    /// <summary>The variable the runner puts its own program's path into for the windows of a run and their claude.cmd.</summary>
    public const string Variable = "AXKIT_STANDIN";

    /// <summary>The stand-in's first argument after <see cref="Verb"/>: the stream, the one mode.</summary>
    public const string Option = "--stream";

    /// <summary>
    /// The variable the runner hands the run's repository on in (Program.Main), for the recordings a script names by
    /// their case: every window, cmd.exe and stand-in of the run inherits it, wherever the runner was built.
    /// </summary>
    public const string RepositoryVariable = "AXKIT_STANDIN_REPOSITORY";

    private const string VersionOption = "--version";

    /// <summary>The stand-in's own option, right after the case: a file of tests/fixtures/records written as the session file of the stand-in's conversation (<see cref="WriteSession"/>).</summary>
    private const string SessionOption = "--session";

    /// <summary>The stand-in's own option, after the case and its --session: Claude Code is not signed in until its <c>auth login</c> has run (<see cref="Auth"/>).</summary>
    private const string SignedOutOption = "--signed-out";

    /// <summary>The file in the working folder (the run's home, where the window runs the sign-in) that <c>auth login</c> leaves, by which <c>auth status</c> knows it ran.</summary>
    private const string SignedInMark = "stand-in-signed-in";

    /// <summary>The id of the session the stand-in writes: a session's id in Claude Code's form, which no real session has.</summary>
    private const string StandInSession = "70000000-0000-4000-8000-000000000001";

    /// <summary>The variable that names Claude Code's configuration folder.</summary>
    private const string ConfigFolderVariable = "CLAUDE_CONFIG_DIR";
    private const string PermissionToolOption = "--permission-prompt-tool";

    /// <summary>The value of <see cref="PermissionToolOption"/> by which Claude Code asks on its stream itself.</summary>
    private const string PermissionToolStdio = "stdio";
    private const string Usage = "Usage: AxAutomate standin --stream <case | file.jsonl> <Claude Code's arguments>. See tools/AxAutomate/StreamStandIn.cs.";
    private const int CannotPlay = 2;

    /// <summary>The longest pause before a line: a recording's seconds of a model's thinking are not waited out.</summary>
    private const int LongestPauseMs = 150;

    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false);

    /// <summary>What the window wrote and the stand-in has not taken yet, in order; null marks the end of the input.</summary>
    private static readonly BlockingCollection<string?> Written = [];

    /// <summary>What the window wrote while a question waited and the stand-in has put aside for the records after it, taken before <see cref="Written"/>.</summary>
    private static readonly Queue<string?> Held = new();

    /// <summary>The stand-in's arguments after <see cref="Verb"/>: <see cref="Option"/>, then a case and Claude Code's arguments.</summary>
    public static int Start(string[] args) =>
        args.Length > 0 && args[0] == Option ? Run(args[1..]) : Refuse(Usage);

    private static int Run(string[] args)
    {
        if (args.Length == 0 || args[0].StartsWith("--", StringComparison.Ordinal))
        {
            return Refuse(Usage);
        }

        try
        {
            var records = Records(FixturePath(args[0]));
            var claude = args[1..];
            string? session = null;
            if (claude.Length >= 2 && claude[0] == SessionOption)
            {
                session = claude[1];
                claude = claude[2..];
            }

            var signedOut = claude.Length >= 1 && claude[0] == SignedOutOption;
            if (signedOut)
            {
                claude = claude[1..];
            }

            if (claude.Length >= 2 && claude[0] == "auth")
            {
                return Auth(claude[1], signedOut);
            }

            var version = records.Select(record => StringOf(record, "claudeCode")).FirstOrDefault(text => text is not null) ?? "0.0.0";
            if (claude.Length > 0 && claude[0] == VersionOption)
            {
                Console.Out.WriteLine(version + " (stand-in)");
                return 0;
            }

            if (session is not null)
            {
                WriteSession(session);
            }

            return Play(records, claude, version);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidDataException
            or InvalidOperationException or ArgumentException or NotSupportedException or KeyNotFoundException)
        {
            return Refuse(ex.Message);
        }
    }

    /// <summary>
    /// The session file Claude Code keeps of a conversation, as the stand-in's own (docs/axChatCloud/stream-mode.md
    /// SM-8.2): a hand-written file of tests/fixtures/records copied as it is to
    /// <c>&lt;CLAUDE_CONFIG_DIR&gt;\projects\&lt;the working folder's project folder&gt;\&lt;StandInSession&gt;.jsonl</c>, where
    /// Claude Code would have written it, so that a window started in the same folder after it takes that
    /// conversation up. Only into a configuration folder inside the run's own folder (the one the working folder is
    /// in): a script's claude.cmd names it, and the user's own is never written. The project folder's name is Claude
    /// Code's rule, which axChatCloud keeps in <c>ClaudeCodeTranscript.ProjectFolderName</c>: every character that is not
    /// an ASCII letter or digit a hyphen.
    /// </summary>
    private static void WriteSession(string named)
    {
        var config = Environment.GetEnvironmentVariable(ConfigFolderVariable);
        var run = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(Environment.CurrentDirectory));
        if (string.IsNullOrEmpty(config) || run is null
            || !Path.GetFullPath(config).StartsWith(Path.TrimEndingDirectorySeparator(run) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException($"{SessionOption} writes a session file only into a configuration folder inside the run's own folder, named by {ConfigFolderVariable}.");
        }

        var project = new StringBuilder();
        foreach (var c in Path.TrimEndingDirectorySeparator(Environment.CurrentDirectory))
        {
            project.Append(char.IsAsciiLetterOrDigit(c) ? c : '-');
        }

        var folder = Path.Combine(Path.GetFullPath(config), "projects", project.ToString());
        Directory.CreateDirectory(folder);
        // Several records, separated by commas (docs/axChatCloud/stream-mode.md SM-8.5; script 58), are several earlier
        // conversations of the folder: each its own session, the first named the stand-in's own and the oldest, each
        // next a minute newer, so that a window lists them newest first.
        var records = named.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var now = DateTime.UtcNow;
        for (var i = 0; i < records.Length; i++)
        {
            var file = Path.Combine(folder, (i == 0 ? StandInSession : StandInSession[..^1] + (i + 1).ToString(CultureInfo.InvariantCulture)) + ".jsonl");
            File.Copy(FixturePath(records[i], "records"), file, overwrite: true);
            File.SetLastWriteTimeUtc(file, now.AddMinutes(i - records.Length));
        }
    }

    /// <summary>
    /// Claude Code's sign-in, as its subcommands answer (docs/axChatCloud/stream-mode.md SM-6.2): <c>auth status</c> ends
    /// with 0, signed in, unless the script's claude.cmd named <see cref="SignedOutOption"/> and no <c>auth login</c>
    /// has run in this working folder, then with 1; <c>auth login</c> marks the folder signed in after a moment and ends
    /// with 0. Nothing is printed: the window reads the exit code alone.
    /// </summary>
    private static int Auth(string command, bool signedOut)
    {
        var mark = Path.Combine(Environment.CurrentDirectory, SignedInMark);
        switch (command)
        {
            case "status":
                return !signedOut || File.Exists(mark) ? 0 : 1;
            case "login":
                Thread.Sleep(500);
                File.WriteAllText(mark, string.Empty);
                return 0;
            default:
                return Refuse("auth " + command + " is no subcommand the stand-in answers");
        }
    }

    private static int Refuse(string message)
    {
        Console.Error.WriteLine("stand-in: " + message);
        return CannotPlay;
    }

    /// <summary>
    /// A case's file under the stream fixtures of the run's repository, or the path given. The repository is the one
    /// the runner names (<see cref="RepositoryVariable"/>), else the one above this program; the message names no
    /// folder, since the window shows it.
    /// </summary>
    private static string FixturePath(string named, string fixtures = "streams")
    {
        if (named.EndsWith(".jsonl", StringComparison.OrdinalIgnoreCase))
        {
            return Path.GetFullPath(named);
        }

        var given = Environment.GetEnvironmentVariable(RepositoryVariable);
        var repository = !string.IsNullOrEmpty(given) && File.Exists(Path.Combine(given, "AxKit.sln")) ? given : RunOptions.FindRepository();
        if (repository is null)
        {
            throw new InvalidDataException($"No repository to find the recording {named} in: the runner named none and none is above this program; give the path of a .jsonl file.");
        }

        return Path.Combine(repository, "tests", "fixtures", fixtures, named + ".jsonl");
    }

    private static List<JsonElement> Records(string path)
    {
        var records = new List<JsonElement>();
        foreach (var line in File.ReadLines(path, Utf8))
        {
            if (line.Trim().Length == 0)
            {
                continue;
            }

            using var document = JsonDocument.Parse(line);
            if (document.RootElement.ValueKind != JsonValueKind.Object || StringOf(document.RootElement, "k") is null)
            {
                throw new InvalidDataException($"{Path.GetFileName(path)} holds a line that is no record of a recording.");
            }

            records.Add(document.RootElement.Clone());
        }

        return records;
    }

    private static int Play(List<JsonElement> records, string[] claude, string version)
    {
        var asks = Argument(claude, PermissionToolOption) == PermissionToolStdio;
        var questions = 0;
        var log = new Log(Path.Combine(Environment.CurrentDirectory, "stream-standin.log"));
        log.Line($"started, process {Environment.ProcessId}: {records.Count} records");
        var exitCode = records.Where(record => StringOf(record, "k") == "exit").Select(record => Number(record, "code")).LastOrDefault();
        using var output = Console.OpenStandardOutput();
        var reader = new Thread(ReadInput) { IsBackground = true, Name = "stand-in input" };
        reader.Start();

        // The names the window gave its requests, the texts of its messages and their ids, by what the recording has in
        // their place.
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        var texts = new Dictionary<string, string>(StringComparer.Ordinal);
        var ids = new Dictionary<string, string>(StringComparer.Ordinal);
        string? asked = null;
        long before = 0;
        for (var i = 0; i < records.Count; i++)
        {
            var record = records[i];
            var at = record.TryGetProperty("t", out var time) && time.TryGetInt64(out var ms) ? ms : before;
            var pause = (int)Math.Clamp(at - before, 0, LongestPauseMs);
            before = at;
            var kind = StringOf(record, "k");
            switch (kind)
            {
                case "meta":
                case "answer":
                    if (kind == "answer")
                    {
                        var recorded = StringOf(record, "behavior") ?? string.Empty;
                        log.Line($"record {i + 1}: the recording's answer was {recorded}{(asked is null ? string.Empty : asked == recorded || (asked == "allow" && recorded is "always" or "answered") ? ", as the window's" : ", the window's was " + asked)}");
                        asked = null;
                    }

                    break;

                case "in":
                    var what = StringOf(record, "what") ?? string.Empty;
                    log.Line($"record {i + 1}: waits for the window's {what}");
                    if (what == "closed")
                    {
                        if (exitCode != 0)
                        {
                            // Claude Code ended by itself here.
                            break;
                        }

                        if (!AwaitEnd(output, version, log))
                        {
                            return Refuse("the window wrote a message after the recording's last turn");
                        }

                        break;
                    }

                    switch (Await(what, output, version, log, out var written))
                    {
                        case Awaited.Ended:
                            log.Line("ended: the window closed the input");
                            return 0;
                        case Awaited.Other:
                            return Refuse($"the window wrote a message where the recording has its {what}");
                    }

                    if (what == "message")
                    {
                        texts[StringOf(record, "text") ?? string.Empty] = MessageText(written!);
                        // The recording's message-N is the id the window wrote its Nth message with, in the order written.
                        if (StringOf(record, "uuid") is { } recordedId && StringOf(written!.RootElement, "uuid") is { } givenId)
                        {
                            ids[recordedId] = givenId;
                        }
                    }
                    else if (StringOf(record, "id") is { } id)
                    {
                        names[id] = StringOf(written!.RootElement, "request_id") ?? id;
                    }

                    written!.Dispose();
                    break;

                case "out":
                    Thread.Sleep(pause);
                    Write(output, Substituted(record.GetProperty("line"), names, texts, ids));
                    break;

                case "ask":
                    Thread.Sleep(pause);
                    if (!asks)
                    {
                        log.Line($"record {i + 1}: ask: the window named no {PermissionToolOption} {PermissionToolStdio}, nothing asked");
                        break;
                    }

                    questions++;
                    asked = Ask(record, "ask-" + questions.ToString(CultureInfo.InvariantCulture), output, version, log);
                    break;

                case "exit":
                    Thread.Sleep(pause);
                    log.Line($"ended: the recording's end, code {exitCode}");
                    return exitCode;

                case "repeat":
                    Repeat(record, i + 1, output, log);
                    break;

                default:
                    throw new InvalidDataException($"record {i + 1} is of a kind the stand-in does not know: {kind}");
            }
        }

        log.Line("ended: every record played");
        return exitCode;
    }

    // --- What the window writes -------------------------------------------------------------------------------------

    private enum Awaited
    {
        Came,
        Ended,
        Other,
    }

    private static void ReadInput()
    {
        try
        {
            using var input = new StreamReader(Console.OpenStandardInput(), Utf8);
            while (input.ReadLine() is { } line)
            {
                Written.Add(line);
            }
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException)
        {
            // The pipe broke with the window: the input has ended.
        }

        Written.Add(null);
    }

    /// <summary>The window's next line: one put aside while a question waited first, then what it wrote since; null at the end of the input.</summary>
    private static string? Next() => Held.Count > 0 ? Held.Dequeue() : Written.Take();

    /// <summary>As <see cref="Next"/>, waiting <paramref name="ms"/> at most; false when nothing came in that time.</summary>
    private static bool TryNext(int ms, out string? line)
    {
        if (Held.Count > 0)
        {
            line = Held.Dequeue();
            return true;
        }

        return Written.TryTake(out line, ms);
    }

    /// <summary>
    /// Waits for the window to write what the recording has here. A request of another kind that comes first is
    /// answered by the stand-in itself and the wait goes on; a message where a request is awaited is
    /// <see cref="Awaited.Other"/>; the end of the input is <see cref="Awaited.Ended"/>.
    /// </summary>
    private static Awaited Await(string what, Stream output, string version, Log log, out JsonDocument? written)
    {
        written = null;
        while (true)
        {
            var line = Next();
            if (line is null)
            {
                return Awaited.Ended;
            }

            JsonDocument document;
            try
            {
                document = JsonDocument.Parse(line);
            }
            catch (JsonException)
            {
                log.Line("a line of the window's that is no JSON: passed over");
                continue;
            }

            var kind = KindOf(document.RootElement);
            if (kind == what)
            {
                log.Line($"the window wrote its {what}");
                written = document;
                return Awaited.Came;
            }

            if (kind == "message")
            {
                document.Dispose();
                return Awaited.Other;
            }

            AnswerItself(kind, document.RootElement, output, version, log);
            document.Dispose();
        }
    }

    /// <summary>After the recording's last turn: requests are still answered, until the window closes the input. False for a message, which nothing would answer.</summary>
    private static bool AwaitEnd(Stream output, string version, Log log)
    {
        while (Next() is { } line)
        {
            try
            {
                using var document = JsonDocument.Parse(line);
                var kind = KindOf(document.RootElement);
                if (kind == "message")
                {
                    return false;
                }

                AnswerItself(kind, document.RootElement, output, version, log);
            }
            catch (JsonException)
            {
                log.Line("a line of the window's that is no JSON: passed over");
            }
        }

        log.Line("the window closed the input");
        return true;
    }

    /// <summary>What a line of the window's is, in the recordings' words: message, initialize, interrupt, mode, request for any other request, or answer for an answer to a question.</summary>
    private static string KindOf(JsonElement line) => StringOf(line, "type") switch
    {
        "user" => "message",
        "control_response" => "answer",
        "control_request" => (line.TryGetProperty("request", out var request) ? StringOf(request, "subtype") : null) switch
        {
            "initialize" => "initialize",
            "interrupt" => "interrupt",
            "set_permission_mode" => "mode",
            _ => "request",
        },
        _ => "unknown",
    };

    /// <summary>
    /// The slash commands the stand-in's own answer to the first request lists: some of those Claude Code 2.1.332
    /// listed (the probe's case command-lists, 2026-11-26), none of a user's own. A command of Claude Code's screen
    /// alone (/help) is not among them, as it was not there (docs/axChatCloud/stream-mode.md SM-5.8).
    /// </summary>
    private static readonly string[] Commands = ["compact", "clear", "model", "effort", "context", "config", "usage", "goal", "mcp", "agents", "advisor"];

    /// <summary>The stand-in's own answer to a request the recording does not have here, as Claude Code 2.1.327 answers it: the first request with the mode, the version and (as 2.1.332 does) the commands, a change of the mode with success and the note that names the new mode, any other with success.</summary>
    private static void AnswerItself(string kind, JsonElement line, Stream output, string version, Log log)
    {
        if (StringOf(line, "request_id") is not { } id)
        {
            log.Line($"a line of the window's of the kind {kind}: nothing to answer");
            return;
        }

        var response = new JsonObject { ["subtype"] = "success", ["request_id"] = id };
        if (kind == "initialize")
        {
            var commands = new JsonArray();
            foreach (var name in Commands)
            {
                commands.Add(new JsonObject { ["name"] = name, ["description"] = string.Empty });
            }

            response["response"] = new JsonObject { ["current_permission_mode"] = "default", ["claude_code_version"] = version, ["commands"] = commands };
        }

        Write(output, new JsonObject { ["type"] = "control_response", ["response"] = response }.ToJsonString());
        if (kind == "mode" && line.TryGetProperty("request", out var request) && StringOf(request, "mode") is { } mode)
        {
            Write(output, new JsonObject { ["type"] = "system", ["subtype"] = "status", ["permissionMode"] = mode }.ToJsonString());
        }

        log.Line($"answered the window's {kind} itself");
    }

    private static string MessageText(JsonDocument written) =>
        written.RootElement.TryGetProperty("message", out var message) ? StringOf(message, "content") ?? string.Empty : string.Empty;

    // --- What Claude Code wrote -------------------------------------------------------------------------------------

    /// <summary>
    /// A recorded line as one line of JSON, with the window's own names, texts and ids where the recording has the
    /// probe's. The ids (docs/axChatCloud/stream-mode.md SM-5.10): a message's state line (<c>command_uuid</c>), its line
    /// come back (<c>uuid</c>), the end line's <c>user_message_uuids</c>, and an interrupt's answer's
    /// <c>still_queued</c> and <c>cancelled</c>; an id the window did not write (<c>other-N</c>) stays as it is.
    /// </summary>
    private static string Substituted(JsonElement line, Dictionary<string, string> names, Dictionary<string, string> texts, Dictionary<string, string> ids)
    {
        var node = JsonNode.Parse(line.GetRawText())!;
        if (node is JsonObject root)
        {
            var type = root["type"] is JsonValue typed && typed.TryGetValue<string>(out var word) ? word : null;
            if (type == "control_response" && root["response"] is JsonObject response)
            {
                if (response["request_id"] is JsonValue name && name.TryGetValue<string>(out var recorded) && names.TryGetValue(recorded, out var given))
                {
                    response["request_id"] = given;
                }

                if (response["response"] is JsonObject told)
                {
                    SwapIds(told, "still_queued", ids);
                    SwapIds(told, "cancelled", ids);
                }
            }

            if (type == "user" && root["isReplay"] is JsonValue replay && replay.TryGetValue<bool>(out var isReplay) && isReplay
                && root["message"] is JsonObject message && message["content"] is JsonValue content && content.TryGetValue<string>(out var text) && texts.TryGetValue(text, out var sent))
            {
                message["content"] = sent;
            }

            SwapIds(root, type == "command_lifecycle" ? "command_uuid" : "uuid", ids);
            SwapIds(root, "user_message_uuids", ids);
        }

        return node.ToJsonString();
    }

    /// <summary>The value of <paramref name="key"/>, an id or a list of ids, with each id the window wrote in place of the recording's.</summary>
    private static void SwapIds(JsonObject holder, string key, Dictionary<string, string> ids)
    {
        switch (holder[key])
        {
            case JsonValue value when value.TryGetValue<string>(out var recorded) && ids.TryGetValue(recorded, out var given):
                holder[key] = given;
                break;
            case JsonArray list:
                for (var i = 0; i < list.Count; i++)
                {
                    if (list[i] is JsonValue item && item.TryGetValue<string>(out var listed) && ids.TryGetValue(listed, out var written))
                    {
                        list[i] = written;
                    }
                }

                break;
        }
    }

    private static void Write(Stream output, string line)
    {
        output.Write(Utf8.GetBytes(line + "\n"));
        output.Flush();
    }

    /// <summary>
    /// A hand-written <c>repeat</c> record (the header): its lines written <c>times</c> times, a round every
    /// <c>every</c> ms from the first by one clock, so that the rhythm does not drift with the writing, and <c>gap</c> ms
    /// between two lines of a round; <c>{n}</c> and <c>{n-K}</c> in the lines the round's number and that number less K.
    /// </summary>
    private static void Repeat(JsonElement record, int number, Stream output, Log log)
    {
        var times = Number(record, "times");
        var every = Number(record, "every");
        var gap = Number(record, "gap");
        if (!record.TryGetProperty("lines", out var given) || given.ValueKind != JsonValueKind.Array || times < 1 || every < 0 || gap < 0)
        {
            throw new InvalidDataException($"record {number} is a repeat without its lines, or with a number below what it takes");
        }

        var lines = given.EnumerateArray().Select(line => line.GetRawText()).ToList();
        log.Line($"record {number}: {lines.Count} lines {times} times, {every} ms apart");
        var clock = Stopwatch.StartNew();
        for (var round = 1; round <= times; round++)
        {
            var wait = (long)(round - 1) * every - clock.ElapsedMilliseconds;
            if (wait > 0)
            {
                Thread.Sleep((int)wait);
            }

            for (var k = 0; k < lines.Count; k++)
            {
                if (k > 0 && gap > 0)
                {
                    Thread.Sleep(gap);
                }

                Write(output, RoundNumber().Replace(lines[k], match => (round - (match.Groups[1].Success ? int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) : 0)).ToString(CultureInfo.InvariantCulture)));
            }
        }

        log.Line($"record {number}: the repeat ended after {clock.ElapsedMilliseconds} ms");
    }

    /// <summary>{n} or {n-K} in a line of a <c>repeat</c> record.</summary>
    [System.Text.RegularExpressions.GeneratedRegex(@"\{n(?:-(\d+))?\}")]
    private static partial System.Text.RegularExpressions.Regex RoundNumber();

    // --- Claude Code's questions ------------------------------------------------------------------------------------

    /// <summary>The members of a recorded <c>ask</c> that the question carries when the record has them, by the name Claude Code gives each.</summary>
    private static readonly (string Record, string Request)[] AskExtras =
    [
        ("suggestions", "permission_suggestions"),
        ("reason", "decision_reason"),
        ("reasonType", "decision_reason_type"),
        ("hookEvent", "decision_reason_hook_event"),
    ];

    /// <summary>The input a question carries when its record has none (<see cref="Ask"/>), for <see cref="GivenBack"/>.</summary>
    private static readonly JsonElement EmptyInput = JsonDocument.Parse("{}").RootElement.Clone();

    /// <summary>
    /// Asks the window what the recording's Claude Code asked, as Claude Code asks it on its stream
    /// (docs/axChatCloud/stream-mode.md SM-7.3): a control request of the subtype <c>can_use_tool</c> with the id
    /// <paramref name="id"/>, then the wait for the window's answer with that id, however long it takes. Meanwhile a
    /// message is put aside for the records after this one, any other request is answered as Claude Code answers it,
    /// and an interrupt takes the question back first, with <c>control_cancel_request</c>, as Claude Code does
    /// (measured 2026-12-16). Gives the answer's <c>behavior</c>, <c>withdrawn</c> for a question taken back, or null
    /// when the input ended or no answer could be read.
    /// </summary>
    private static string? Ask(JsonElement record, string id, Stream output, string version, Log log)
    {
        var request = new JsonObject
        {
            ["subtype"] = "can_use_tool",
            ["tool_name"] = StringOf(record, "tool") ?? string.Empty,
            ["input"] = record.TryGetProperty("input", out var input) ? JsonNode.Parse(input.GetRawText()) : new JsonObject(),
            ["tool_use_id"] = StringOf(record, "call") ?? string.Empty,
        };
        foreach (var (recorded, named) in AskExtras)
        {
            if (record.TryGetProperty(recorded, out var value))
            {
                request[named] = JsonNode.Parse(value.GetRawText());
            }
        }

        Write(output, new JsonObject { ["type"] = "control_request", ["request_id"] = id, ["request"] = request }.ToJsonString());
        var since = Stopwatch.StartNew();
        var kept = new List<string?>();
        // A hand-written record may have Claude Code take the question back by itself after so many milliseconds
        // without an answer (withdrawAfterMs), as it does when its turn ends while the question waits.
        var withdrawAfter = record.TryGetProperty("withdrawAfterMs", out var after) && after.TryGetInt32(out var afterMs) ? afterMs : -1;
        while (true)
        {
            string? line;
            if (withdrawAfter < 0)
            {
                line = Next();
            }
            else if (!TryNext((int)Math.Max(0, withdrawAfter - since.ElapsedMilliseconds), out line))
            {
                Write(output, new JsonObject { ["type"] = "control_cancel_request", ["request_id"] = id }.ToJsonString());
                log.Line($"ask: the question was taken back unanswered, as the record has it, after {since.ElapsedMilliseconds} ms");
                PutBack(kept);
                return "withdrawn";
            }

            if (line is null)
            {
                break;
            }

            JsonDocument document;
            try
            {
                document = JsonDocument.Parse(line);
            }
            catch (JsonException)
            {
                log.Line("a line of the window's that is no JSON: passed over");
                continue;
            }

            using (document)
            {
                var kind = KindOf(document.RootElement);
                if (kind == "answer" && document.RootElement.TryGetProperty("response", out var response)
                    && StringOf(response, "request_id") == id)
                {
                    // Only an answer of the subtype success answers the question, as for Claude Code; the log names the
                    // behaviour and counts the permission updates that went back, never a value of them, and says in fixed
                    // words whether they are the question's suggestions unchanged and the input the one asked (GivenBack).
                    if (StringOf(response, "subtype") != "success")
                    {
                        log.Line("ask: the window answered the question with a response that is no success: passed over");
                        continue;
                    }

                    var answer = response.TryGetProperty("response", out var inner) ? inner : default;
                    var behavior = StringOf(answer, "behavior");
                    var updates = answer.ValueKind == JsonValueKind.Object && answer.TryGetProperty("updatedPermissions", out var given) && given.ValueKind == JsonValueKind.Array
                        ? given.GetArrayLength()
                        : 0;
                    var judged = GivenBack.Words(
                        record.TryGetProperty("suggestions", out var suggested) ? suggested : null,
                        record.TryGetProperty("input", out var asked) ? asked : EmptyInput,
                        answer);
                    log.Line($"ask: the window's answer was {behavior ?? "not read"}, with {updates} permission updates{(judged is null ? string.Empty : ", " + judged)}, after {since.ElapsedMilliseconds} ms");
                    PutBack(kept);
                    return behavior;
                }

                if (kind == "message")
                {
                    kept.Add(line);
                    log.Line("ask: a message of the window's while the question waits, kept for the next record");
                    continue;
                }

                if (kind == "interrupt")
                {
                    Write(output, new JsonObject { ["type"] = "control_cancel_request", ["request_id"] = id }.ToJsonString());
                    AnswerItself(kind, document.RootElement, output, version, log);
                    log.Line($"ask: the question was taken back at the window's interrupt, after {since.ElapsedMilliseconds} ms");
                    PutBack(kept);
                    return "withdrawn";
                }

                AnswerItself(kind, document.RootElement, output, version, log);
            }
        }

        // The input ended: the records after this one meet its end too.
        kept.Add(null);
        PutBack(kept);
        log.Line("ask: the window closed the input while the question waited");
        return null;
    }

    /// <summary>Puts what was kept while a question waited in front of what is still held, in the order the window wrote it.</summary>
    private static void PutBack(List<string?> kept)
    {
        var later = Held.ToList();
        Held.Clear();
        foreach (var line in kept.Concat(later))
        {
            Held.Enqueue(line);
        }
    }

    // --- Values -----------------------------------------------------------------------------------------------------

    /// <summary>The value after an option among Claude Code's arguments, or after its equals sign; null when it is not there.</summary>
    private static string? Argument(string[] claude, string option)
    {
        for (var i = 0; i < claude.Length; i++)
        {
            if (claude[i] == option && i + 1 < claude.Length)
            {
                return claude[i + 1];
            }

            if (claude[i].StartsWith(option + "=", StringComparison.Ordinal))
            {
                return claude[i][(option.Length + 1)..];
            }
        }

        return null;
    }

    private static string? StringOf(JsonElement element, string key) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static int Number(JsonElement element, string key) =>
        element.TryGetProperty(key, out var value) && value.TryGetInt32(out var number) ? number : 0;

    /// <summary>stream-standin.log in the working folder: what the stand-in did, for a script's author reading a kept run (--keep). Kinds and numbers, never a text.</summary>
    private sealed class Log(string path)
    {
        private readonly Stopwatch _clock = Stopwatch.StartNew();

        public void Line(string text)
        {
            try
            {
                File.AppendAllText(path, string.Create(CultureInfo.InvariantCulture, $"{_clock.ElapsedMilliseconds,7} {text}\r\n"), Utf8);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // The line is lost, the play goes on.
            }
        }
    }
}
