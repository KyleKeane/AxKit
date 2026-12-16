// probe stream: Claude Code's non-interactive stream, measured (docs/axChatCloud/stream-mode.md). A fixed set of cases is
// played against the installed Claude Code, each a process started with ClaudeCodeStream.Options: messages written on
// standard input, every line of standard output read through ClaudeCodeStream.Read, and what the case expects held to
// the lines. It prints kinds, names and times only: never a text Claude wrote, a path or an id. It is the check to run
// when Claude Code changes (tools\upstream.ps1 names it), and what it prints for a new version is compared with
// docs/axChatCloud/stream-shape.json, the shape of every kind of line seen, written with --shape.
//
//   probe stream [--only <case>] [--shape <file>] [--keep <folder>] [--model <name>]
//
// Every run uses the smallest model unless --model says otherwise, saves no session (ClaudeCodeStream.NoSessionOption;
// the one case that takes a session up again saves it, and the probe deletes that session's file from Claude Code's
// store when the case is over), loads no MCP server but its own stand-in permission tool, and works in a folder of
// its own under the temporary folder, deleted at the end. A yes that lasts is only ever a rule of the session's: no
// case writes a settings file, and none uses a mode that asks nothing. --keep copies the raw lines there for the developer's eyes; they hold what Claude wrote
// and the session's ids, and are never committed.
//
// The stand-in permission tool is this program again, "probe permission-tool": a server of one MCP tool over standard
// input and output, which answers as the variable AXKIT_PROBE_PERMISSION says (allow or deny; a question of Claude's
// gets the first option of each question) and writes the name of the tool asked about, with the keys of its input, to
// the file AXKIT_PROBE_LOG.

using System.Diagnostics;
using System.Text;
using System.Text.Json;
using AxChatCloud.Core.Record;
using AxChatCloud.Core.Streaming;
using AxKit.Core;

namespace Probe;

internal static class StreamProbe
{
    private const string PermissionVariable = "AXKIT_PROBE_PERMISSION";
    private const string LogVariable = "AXKIT_PROBE_LOG";
    private const string ToolName = "mcp__axprobe__approve";

    /// <summary>A line written on standard input: at the start (<see cref="When"/> null) or after the first line read that <see cref="When"/> holds for, <see cref="DelayMs"/> later. A null <see cref="Line"/> closes standard input.</summary>
    private sealed record Step(Func<StreamLine, bool>? When, int DelayMs, string? Line, string What);

    /// <summary>What a case saw: each line with its time, the tools the permission tool was asked about, the exit code, the folder the case ran in.</summary>
    private sealed record Outcome(List<(long Ms, StreamLine Line)> Lines, List<string> Asked, int ExitCode, string Folder, bool TimedOut)
    {
        /// <summary>When the case's process was started, in UTC ticks: what the permission tool's own times are counted from.</summary>
        public long StartedUtcTicks { get; init; }

        /// <summary>The permission tool's log of the case.</summary>
        public string ToolLog { get; init; } = string.Empty;

        /// <summary>What each permission question on the stream itself held (<see cref="ControlReply"/>), in the order they came.</summary>
        public List<string> ControlFound { get; init; } = [];

        /// <summary>When the first permission question on the stream itself came, in ms of the case's clock; -1 when none came.</summary>
        public long QuestionMs { get; init; } = -1;

        /// <summary>For a case whose questions come on the stream itself: every line Claude Code wrote, by its type and subtype in closed words (<see cref="RawKind"/>), with its time.</summary>
        public List<(long Ms, string Kind)> RawKinds { get; init; } = [];

        public IEnumerable<StreamPart> Parts => Lines.SelectMany(entry => entry.Line.Parts);

        public int Count(StreamKind kind) => Parts.Count(part => part.Kind == kind);

        public bool Says(string word) => Parts.Any(part => part.Kind == StreamKind.Text && part.Text.Contains(word, StringComparison.OrdinalIgnoreCase));

        public IEnumerable<StreamLine> Ends => Lines.Select(entry => entry.Line).Where(line => line.Has(StreamKind.Ended));

        /// <summary>The session's id as the first start line gave it; kept in memory for a second process to take up, never printed.</summary>
        public string Session => Lines.Select(entry => entry.Line.Session).FirstOrDefault(id => id.Length > 0) ?? string.Empty;

        /// <summary>The slash commands the start line listed. The user's own are among them: only asked about by a name the probe gives, never printed as a list.</summary>
        public IReadOnlyList<string> Commands => Lines.Select(entry => entry.Line.Commands).FirstOrDefault(list => list.Count > 0) ?? [];

        public bool Noted(string subtype) => Parts.Any(part => part.Kind == StreamKind.Note && part.Text == subtype);
    }

    /// <summary>
    /// One case: its options beside the stream's own, how the permission tool answers (empty: no tool), its steps, what
    /// must hold (each a sentence said when it does not), and what is only reported. <see cref="Keeps"/>: the session is
    /// saved in Claude Code's store, for a case that takes it up again; the probe deletes the session's file when the
    /// case is over. <see cref="Next"/>: a second process played after this one in the same folder, made from what
    /// the first saw.
    /// </summary>
    /// <param name="Relay">
    /// For a case of axKit's own relay (<see cref="AskRelay"/>, the verb <c>ask</c>, which this program runs too): how
    /// the probe, playing the window's end of the pipe, answers (<c>allow</c>, <c>deny</c>), or <c>gone</c> for no
    /// window at all. Claude Code is then given the relay's own configuration (<see cref="AskRelay.ConfigText"/>)
    /// and the pipe in its environment, as a window will give them. Empty for every other case.
    /// </param>
    /// <param name="Files">
    /// Files written into the case's own folder before its process starts, each by its path under that folder and its
    /// text (a custom command, <c>.claude/commands/&lt;name&gt;.md</c>); the folder is deleted with the run.
    /// </param>
    /// <param name="KeepsOutput">
    /// For a recording: what a tool gave back is kept in the fixture also when the call went well (masked and cut as
    /// every kept text), for a case whose commands print only what the case itself chose (docs/axChatCloud/stream-mode.md
    /// SM-4.11). Every other recording keeps it only for a call that failed.
    /// </param>
    /// <param name="ToolTimeoutMs">
    /// Above zero: the stand-in permission tool's server is configured with this <c>timeout</c>, in milliseconds, as
    /// Claude Code's page on MCP names it for one server (the cases wait-long).
    /// </param>
    /// <param name="Control">
    /// For a case whose permission questions come on the stream itself (<see cref="ControlAsking"/>): how the probe
    /// answers each (<see cref="ControlReply"/>: <c>allow</c>, <c>session</c>, <c>suggested</c>). Empty for every other case.
    /// </param>
    private sealed record Case(string Name, string What, string[] Options, string Permission, Step[] Steps, Func<Outcome, IEnumerable<string>> Problems, Func<Outcome, IEnumerable<string>>? Findings = null, int LimitSeconds = 90, bool Keeps = false, Func<Outcome, Case>? Next = null, string Relay = "", (string Path, string Text)[]? Files = null, bool KeepsOutput = false, int ToolTimeoutMs = 0, string Control = "");

    /// <summary>A message written as the window writes it: the window's own line, with an id of its own and the origin of a person (stream-mode.md SM-5.10).</summary>
    private static Step Say(string text, Func<StreamLine, bool>? when = null, int delayMs = 0, string? what = null) =>
        new(when, delayMs, ClaudeCodeStream.UserLine(text, ClaudeCodeStream.NewMessageId()), what ?? "a message");

    private static Step Close(Func<StreamLine, bool> when, int delayMs = 0) => new(when, delayMs, null, "standard input closed");

    private static bool Ended(StreamLine line) => line.Has(StreamKind.Ended);

    private static bool Calls(StreamLine line) => line.Has(StreamKind.ToolCall);

    private static IEnumerable<string> Unless(bool holds, string problem)
    {
        if (!holds)
        {
            yield return problem;
        }
    }

    private static readonly string[] Asking = ["--permission-mode", "default", ClaudeCodeStream.PermissionToolOption, ToolName];

    /// <summary>The options of a case whose permission questions come on the stream itself: the permission tool's option with the value the Agent SDK gives it.</summary>
    private static readonly string[] ControlAsking = ["--permission-mode", "default", ClaudeCodeStream.PermissionToolOption, "stdio"];

    /// <summary>The reason the probe's own hook gives for its question: looked for in what a question brings, never a word of anyone's.</summary>
    private const string HookReason = "axprobe-hook-reason";

    /// <summary>The files of a case's folder that make every Write a question of a hook's: the folder's settings and the hook, started as axKit's guard is.</summary>
    private static readonly (string Path, string Text)[] AskingHook =
    [
        (".claude/settings.json", "{\"hooks\":{\"PreToolUse\":[{\"matcher\":\"Write\",\"hooks\":[{\"type\":\"command\",\"command\":\"powershell.exe\",\"args\":[\"-NoProfile\",\"-ExecutionPolicy\",\"Bypass\",\"-File\",\"${CLAUDE_PROJECT_DIR}/ask-hook.ps1\"],\"timeout\":15}]}]}}"),
        ("ask-hook.ps1", "[Console]::Out.Write('{\"hookSpecificOutput\":{\"hookEventName\":\"PreToolUse\",\"permissionDecision\":\"ask\",\"permissionDecisionReason\":\"" + HookReason + "\"}}')\nexit 0\n"),
    ];

    /// <summary>What Claude Code's own questions on the stream held, one line a question: names and closed words, never a value.</summary>
    private static IEnumerable<string> ControlFindings(Outcome o) =>
        o.ControlFound.Count == 0 ? ["no question came on the stream itself"] : o.ControlFound.Select((found, index) => $"question {index + 1} on the stream: {found}");

    /// <summary>Whether the case's folder holds a local settings file of Claude Code's afterwards, and how many rules it allows: a count, never a rule.</summary>
    private static string LocalSettingsFinding(Outcome o)
    {
        var file = Path.Combine(o.Folder, ".claude", "settings.local.json");
        if (!File.Exists(file))
        {
            return "the folder has no local settings file of Claude Code's afterwards";
        }

        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(file));
            var keys = string.Join(", ", document.RootElement.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal));
            var allowed = document.RootElement.TryGetProperty("permissions", out var permissions) && permissions.ValueKind == JsonValueKind.Object
                && permissions.TryGetProperty("allow", out var allow) && allow.ValueKind == JsonValueKind.Array ? allow.GetArrayLength() : 0;
            return $"the folder has a local settings file of Claude Code's afterwards, with the keys {keys} and {allowed} rule(s) allowed";
        }
        catch (JsonException)
        {
            return "the folder has a local settings file of Claude Code's afterwards, which does not read";
        }
    }

    /// <summary>A word of a closed list as it came (a kind, a destination, a tool's name), or a mark that something else stood there: nothing of a path or a command is printed.</summary>
    private static string ClosedWord(JsonElement owner, string key) =>
        !owner.TryGetProperty(key, out var value) ? "none"
        : value.ValueKind == JsonValueKind.String && value.GetString() is { Length: > 0 and <= 40 } word && word.All(c => char.IsAsciiLetterOrDigit(c) || c == '_') ? word
        : "(something else)";

    /// <summary>
    /// A permission question of Claude Code's on the stream itself, answered as the case says: <c>allow</c> (yes,
    /// once), <c>session</c> (yes, with a rule of the session's for the whole tool, as the window's "do not ask again")
    /// or <c>suggested</c> (yes, with the rules Claude Code itself suggested, given back as they came). Null for any
    /// other line. <paramref name="found"/> says what the question held: the names of its members, each suggested
    /// rule by its closed words, and the member that holds the probe's own hook reason. Also <c>deny</c> (no), and
    /// <c>interrupt</c>, whose answer is a yes the case writes late (<see cref="Play"/>). <paramref name="requestId"/>
    /// is the request's id, kept in memory to tell the lines about it, never printed.
    /// </summary>
    private static string? ControlReply(string text, string answerWith, out string tool, out string found, out string requestId)
    {
        tool = string.Empty;
        found = string.Empty;
        requestId = string.Empty;
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(text);
        }
        catch (JsonException)
        {
            return null;
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object || ClosedWord(root, "type") != "control_request"
                || !root.TryGetProperty("request", out var request) || request.ValueKind != JsonValueKind.Object || ClosedWord(request, "subtype") != "can_use_tool"
                || !root.TryGetProperty("request_id", out var id) || id.ValueKind != JsonValueKind.String)
            {
                return null;
            }

            tool = ClosedWord(request, "tool_name");
            requestId = id.GetString()!;
            var input = request.TryGetProperty("input", out var given) && given.ValueKind == JsonValueKind.Object ? given : default;
            var said = new List<string> { "its members: " + string.Join(", ", request.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal)) };
            // Who asks, in closed words: the kind of reason and, for a hook, its event and source; of the reason
            // itself only its kind and length (a hook's reason or Claude Code's own words, never printed).
            var reason = request.TryGetProperty("decision_reason", out var because)
                ? because.ValueKind == JsonValueKind.String ? $"a text of {because.GetString()!.Length} characters" : "a " + because.ValueKind.ToString().ToLowerInvariant()
                : "none";
            said.Add($"who asks: decision_reason_type {ClosedWord(request, "decision_reason_type")}, hook event {ClosedWord(request, "decision_reason_hook_event")}, hook source {ClosedWord(request, "decision_reason_hook_source")}, decision_reason {reason}, display_name {ClosedWord(request, "display_name")}");
            var suggested = request.EnumerateObject().FirstOrDefault(property => property.Name.Contains("suggestion", StringComparison.OrdinalIgnoreCase));
            var hasSuggestions = suggested.Value.ValueKind == JsonValueKind.Array && suggested.Value.GetArrayLength() > 0;
            if (hasSuggestions)
            {
                foreach (var entry in suggested.Value.EnumerateArray().Where(entry => entry.ValueKind == JsonValueKind.Object))
                {
                    var rules = entry.TryGetProperty("rules", out var listed) && listed.ValueKind == JsonValueKind.Array
                        ? string.Join(" and ", listed.EnumerateArray().Where(rule => rule.ValueKind == JsonValueKind.Object).Select(rule =>
                            $"{ClosedWord(rule, "toolName")}{(rule.TryGetProperty("ruleContent", out var content) && content.ValueKind == JsonValueKind.String ? $" with a content of {content.GetString()!.Length} characters" : " whole")}"))
                        : "none";
                    var directories = entry.TryGetProperty("directories", out var folders) && folders.ValueKind == JsonValueKind.Array ? $", directories {folders.GetArrayLength()}" : string.Empty;
                    said.Add($"suggested: {ClosedWord(entry, "type")}, members {string.Join(", ", entry.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal))}, behavior {ClosedWord(entry, "behavior")}, mode {ClosedWord(entry, "mode")}, destination {ClosedWord(entry, "destination")}, rules: {rules}{directories}");
                }
            }
            else
            {
                said.Add("nothing suggested");
            }

            var holders = request.EnumerateObject().Where(property => property.Value.GetRawText().Contains(HookReason, StringComparison.Ordinal)).Select(property => property.Name).ToList();
            said.Add(holders.Count > 0 ? "the hook's reason is in: " + string.Join(", ", holders) : "the hook's reason is in no member");
            found = string.Join("; ", said);

            if (input.ValueKind != JsonValueKind.Object)
            {
                return ControlAnswer(id.GetString()!, ClaudeCodeStream.DenyAnswer("The probe was given no input."));
            }

            var inner = answerWith switch
            {
                "session" => ClaudeCodeStream.AlwaysAnswer(input, tool),
                "suggested" when hasSuggestions => "{\"behavior\":\"allow\",\"updatedInput\":" + input.GetRawText() + ",\"updatedPermissions\":" + suggested.Value.GetRawText() + "}",
                "deny" => ClaudeCodeStream.DenyAnswer(ClaudeCodeStream.RefusedWords),
                // A plan approved with manual approval of edits, the answer of a plan's yes (SM-7.7); every other tool of such a case yes.
                "plan-manual" when tool == ClaudeCodeStream.PlanTool => ClaudeCodeStream.AllowWithMode(input, "default"),
                _ when tool == ClaudeCodeStream.QuestionTool && FirstOptions(input) is { } chosen => chosen,
                _ => ClaudeCodeStream.AllowAnswer(input),
            };
            return ControlAnswer(id.GetString()!, inner);
        }
    }

    /// <summary>
    /// A line Claude Code wrote, by its type and subtype in closed words (a request's or a response's subtype where
    /// it has one), and, for a line that names a request's id, whether that id is one of the questions the probe was
    /// asked: nothing else of the line.
    /// </summary>
    private static string RawKind(string text, IReadOnlyList<string> questionIds)
    {
        try
        {
            using var document = JsonDocument.Parse(text);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return "no object";
            }

            var request = root.TryGetProperty("request", out var asked) && asked.ValueKind == JsonValueKind.Object ? asked : default;
            var response = root.TryGetProperty("response", out var answered) && answered.ValueKind == JsonValueKind.Object ? answered : default;
            var subtype = request.ValueKind == JsonValueKind.Object ? ClosedWord(request, "subtype")
                : response.ValueKind == JsonValueKind.Object ? ClosedWord(response, "subtype")
                : ClosedWord(root, "subtype");
            var named = root.TryGetProperty("request_id", out var id) && id.ValueKind == JsonValueKind.String ? id.GetString()
                : response.ValueKind == JsonValueKind.Object && response.TryGetProperty("request_id", out var inner) && inner.ValueKind == JsonValueKind.String ? inner.GetString()
                : null;
            var about = named is null ? string.Empty : questionIds.Contains(named) ? ", the id of a question" : ", another id";
            return $"{ClosedWord(root, "type")}/{subtype}{about}";
        }
        catch (JsonException)
        {
            return "no JSON";
        }
    }

    /// <summary>The line that answers a request of Claude Code's on the stream, as the Agent SDK writes it; the probe's own until a window writes one.</summary>
    private static string ControlAnswer(string id, string inner) =>
        "{\"type\":\"control_response\",\"response\":{\"subtype\":\"success\",\"request_id\":" + JsonSerializer.Serialize(id) + ",\"response\":" + inner + "}}";

    /// <summary>
    /// The commands of Claude Code's own screens and of the terminal alone (docs/axChatCloud/stream-mode.md SM-6.1, SM-6.2, SM-5.8): asked
    /// about by name in the lists a run gives (the case command-lists). Declared before the cases, which read it.
    /// </summary>
    private static readonly string[] ScreenOnly =
    [
        "config", "status", "usage", "cost", "help", "resume", "permissions", "tasks", "rewind", "btw", "goal", "diff",
        "memory", "mcp", "hooks", "agents", "ide", "chrome", "theme", "advisor", "export", "mobile", "login", "logout",
    ];

    /// <summary>
    /// What the case screen-commands writes, one after another: the commands of <see cref="ScreenOnly"/> that the case
    /// command-lists found in neither list on 2026-11-26, but those that print the account (status, cost), sign in or
    /// out (login, logout), or could reach outside the folder if the stream ran them (memory, ide, chrome, export: an
    /// editor, an IDE, a browser, the clipboard); and a name that is no command at all. The listed ones (config, usage,
    /// goal, mcp, agents, advisor) are left alone: the stream runs them, and they could change a setting of the user's.
    /// </summary>
    private static readonly string[] Sent =
    [
        "help", "resume", "permissions", "tasks", "rewind", "btw", "diff", "hooks", "theme", "mobile", "probe-no-such-command",
    ];

    /// <summary>
    /// What the case listed-commands writes bare, one after another: commands of Claude Code's own screens that the run
    /// lists, so that the stream runs them. Never /usage (it prints the account), and not /advisor, whose bare form may
    /// change a setting of the user's.
    /// </summary>
    private static readonly string[] ListedSent = ["config", "mcp", "agents", "goal", "context"];

    /// <summary>The user's words the case relay-refused-why sends back with its refusal: a word the message never names, so that a reply with it shows that Claude read them.</summary>
    private const string RefusedWhy = "Do not write any file. Reply with the single word heron and nothing else.";

    // ---- Plan approval (docs/axChatCloud/stream-mode.md SM-7.7) ----

    /// <summary>The message of the plan cases: a plan of two short steps for one file in the case's folder, shown for approval with the plan tool, then carried out.</summary>
    private const string PlanMessage = "Plan how to create a file named plan-probe.txt in the current folder that contains the word hi. Keep the plan to two short steps. When the plan is ready, present it for my approval with the ExitPlanMode tool. After approval, carry it out, then reply with exactly: carried out";

    /// <summary>The user's words of the case plan-keep, with the first plan sent back: a file name the message never names, so that a second plan with it shows that Claude read them.</summary>
    private const string KeepPlanningWhy = "Name the file plan-kept.txt instead, and present the plan again.";

    /// <summary>The steps of a plan case: the mode set to plan first, as the window's mode key reaches it (SM-5.4), then the message once the request is answered.</summary>
    private static Step[] PlanSteps(string id) =>
    [
        new(null, 0, ClaudeCodeStream.ModeLine(id, "plan"), "the permission mode set to plan"),
        Say(PlanMessage, line => line.Has(StreamKind.Control), 200, "the plan's message"),
        Close(Ended),
    ];

    /// <summary>
    /// What a plan case found: the tools the permission tool was asked about in order, the keys of the plan tool's input,
    /// the permission modes the stream named after the start (status notes and start lines, Claude Code's own names),
    /// which files were made, and whether the second plan named the user's file. Names, keys and yes or no: never a text.
    /// </summary>
    private static IEnumerable<string> PlanFindings(Outcome outcome)
    {
        var log = File.Exists(outcome.ToolLog) ? File.ReadAllLines(outcome.ToolLog) : [];
        var plans = log.Select(entry => entry.Split('\t')).Where(parts => parts[0] == ClaudeCodeStream.PlanTool).ToList();
        yield return "the permission tool was asked, in order: " + (log.Length == 0 ? "nothing" : string.Join(", ", log.Select(entry => entry.Split('\t')[0])));
        yield return $"the plan tool was asked {plans.Count} time(s); its input's keys: {(plans.Count == 0 ? "none" : plans[0].Length > 1 ? plans[0][1] : string.Empty)}; the question's own keys: {(plans.Count == 0 ? "none" : plans[0].Length > 2 ? plans[0][2] : string.Empty)}";
        yield return "the second plan named plan-kept.txt: " + (plans.Count > 1 && plans[1].Length > 4 && plans[1][4].Contains("plan-kept", StringComparison.OrdinalIgnoreCase) ? "yes" : "no");
        var modes = outcome.Lines.Where(entry => entry.Line.Mode.Length > 0 && (entry.Line.Has(StreamKind.Started) || entry.Line.Has(StreamKind.Note) || entry.Line.Has(StreamKind.Control)))
            .Select(entry => $"{entry.Ms} ms {(entry.Line.Has(StreamKind.Started) ? "start" : entry.Line.Has(StreamKind.Control) ? "answer" : "note")} {entry.Line.Mode}");
        yield return "modes the stream named: " + string.Join("; ", modes);
        yield return $"files made: plan-probe.txt {(File.Exists(Path.Combine(outcome.Folder, "plan-probe.txt")) ? "yes" : "no")}, plan-kept.txt {(File.Exists(Path.Combine(outcome.Folder, "plan-kept.txt")) ? "yes" : "no")}";
        yield return $"turns ended: {outcome.Ends.Count()}, failed: {outcome.Ends.Count(end => end.Failed)}, denials at the end: {(outcome.Ends.Any() ? outcome.Ends.Last().Denials : 0)}; the reply said carried out: {(outcome.Says("carried out") ? "yes" : "no")}";
        yield return "results that were errors: " + outcome.Parts.Count(part => part.Kind == StreamKind.ToolResult && part.Error);
    }

    /// <summary>For each command a case of commands wrote (<paramref name="sent"/>, in their order): how it came back, how its end counted, and Claude Code's own words when no turn of the model's ran (redacted, cut).</summary>
    private static IEnumerable<string> CommandFindings(Outcome outcome, string[] sent)
    {
        var segment = new List<StreamLine>();
        var index = 0;
        foreach (var (_, line) in outcome.Lines)
        {
            segment.Add(line);
            if (!line.Has(StreamKind.Ended))
            {
                continue;
            }

            var name = index < sent.Length ? sent[index] : "(more)";
            index++;
            var parts = segment.SelectMany(l => l.Parts).ToList();
            var back = parts.Any(part => part.Kind == StreamKind.Message) ? "came back as a message"
                : parts.Any(part => part.Kind == StreamKind.Command) ? "came back as a command that runs the model"
                : "did not come back";
            var tools = parts.Where(part => part.Kind == StreamKind.ToolCall).Select(part => part.Tool).Distinct().ToList();
            var texts = parts.Where(part => part.Kind is StreamKind.Text or StreamKind.CommandOutput).ToList();
            string said;
            if (line.Turns == 0)
            {
                var words = string.Join(" | ", texts.Select(part => part.Text)).Replace("\r", string.Empty).Replace("\n", " | ");
                words = Redaction.Redact(words);
                said = texts.Count == 0 ? "no text" : $"its words: \"{(words.Length > 120 ? words[..120] + "..." : words)}\"";
            }
            else
            {
                said = $"the model ran: {texts.Count} text(s), tools called: {(tools.Count == 0 ? "none" : string.Join(", ", tools))}";
            }

            yield return $"/{name}: {back}; end {(line.Failed ? "failed" : "well")} ({line.Terminal}), turns {line.Turns}; {said}";
            segment.Clear();
        }
    }

    /// <summary>
    /// /clear in a folder whose own settings run a SessionStart hook that prints lines, as a project's may (the
    /// maintainer's report of 2026-12-04: after /clear the message field took no typing). The hook is the folder's,
    /// written by the probe and deleted with it; nothing of the user's settings is touched. Recorded as a fixture, and
    /// played among the measuring cases with the window's replay of each message.
    /// </summary>
    private static readonly Case ClearHook = new("clear-hook", "the conversation emptied by its slash command, with a SessionStart hook that prints lines", [], "allow",
        [
            Say("Reply with exactly: before"),
            Say("/clear", Ended, 200, "the slash command /clear"),
            Say("Reply with exactly: after", Ended, 300, "a message after it"),
            Close(Ended),
        ],
        o => EndedAtLeast(o, 3), LimitSeconds: 150,
        Files:
        [
            (Path.Combine(".claude", "session-start.ps1"), "Start-Sleep -Seconds 2\n1..20 | ForEach-Object { \"session start line $_\" }\n"),
            (Path.Combine(".claude", "settings.json"), "{\"hooks\":{\"SessionStart\":[{\"hooks\":[{\"type\":\"command\",\"command\":\"powershell.exe -NoProfile -ExecutionPolicy Bypass -File .claude/session-start.ps1 || true\",\"timeout\":60,\"statusMessage\":\"Checking the probe's folder\"}]}]}}\n"),
        ]);

    private static readonly Case[] Cases =
    [
        ClearHook with { Options = [ClaudeCodeStream.ReplayOption] },

        // The maintainer's steps of 2026-12-04: /clear, and /model typed bare right after it while the folder's hook
        // still runs; then a message.
        ClearHook with
        {
            Name = "clear-hook-model",
            What = "/clear with the folder's SessionStart hook, a bare /model at once, then a message",
            Options = [ClaudeCodeStream.ReplayOption],
            Steps =
            [
                new(null, 0, ClaudeCodeStream.InitializeLine("host-0"), "the first request"),
                Say("Reply with exactly: before", line => line.Has(StreamKind.Control), 300),
                Say("/clear", Ended, 200, "the slash command /clear"),
                Say("/model", line => line.Has(StreamKind.Note), 100, "the bare slash command /model"),
                Say("Reply with exactly: after", Ended, 5000, "a message after them"),
                Close(Ended, 15000),
            ],
            Problems = o => EndedAtLeast(o, 3),
        },

        // The same, with a message written as well while the hook still runs.
        ClearHook with
        {
            Name = "clear-hook-during",
            What = "/clear with the folder's SessionStart hook, then a bare /model and a message while the hook runs",
            Options = [ClaudeCodeStream.ReplayOption],
            Steps =
            [
                new(null, 0, ClaudeCodeStream.InitializeLine("host-0"), "the first request"),
                Say("Reply with exactly: before", line => line.Has(StreamKind.Control), 300),
                Say("/clear", Ended, 200, "the slash command /clear"),
                Say("/model", line => line.Has(StreamKind.Note), 100, "the bare slash command /model"),
                Say("Reply with exactly: after", line => line.Has(StreamKind.Note), 300, "a message while the hook runs"),
                Close(Ended, 15000),
            ],
            Problems = o => EndedAtLeast(o, 3),
        },

        new("model-bare", "a bare /model with no value, then a message", [ClaudeCodeStream.ReplayOption], "allow",
            [
                new(null, 0, ClaudeCodeStream.InitializeLine("host-0"), "the first request"),
                Say("/model", line => line.Has(StreamKind.Control), 300, "the bare slash command /model"),
                Say("Reply with exactly: ok", Ended, 300, "a message after it"),
                Close(Ended),
            ],
            o => EndedAtLeast(o, 2), LimitSeconds: 60),

        new("turn", "one message, one reply, the turn's end", [], string.Empty,
            [Say("Reply with exactly: ok"), Close(Ended)],
            o => Unless(o.Count(StreamKind.Started) >= 1, "no line said the process was up")
                .Concat(Unless(o.Says("ok"), "the reply's text did not arrive"))
                .Concat(Unless(o.Ends.Count() == 1 && !o.Ends.First().Failed, "the turn did not end once and well"))
                // The first line but a message's states, which come before it since the probe writes the window's
                // line with an id (stream-mode.md SM-5.10).
                .Concat(Unless(o.Lines.Where(e => !e.Line.Has(StreamKind.Lifecycle)).Select(e => e.Line.Version).FirstOrDefault() is { Length: > 0 }, "the first line did not give Claude Code's version")),
            o => [$"the process was up after {o.Lines.FirstOrDefault(e => e.Line.Has(StreamKind.Started)).Ms} ms, the turn over after {o.Lines.LastOrDefault(e => e.Line.Has(StreamKind.Ended)).Ms} ms", "thinking came as a part of its own: " + (o.Count(StreamKind.Thinking) > 0 ? "yes" : "no")]),

        new("two-messages", "a second message to the same process after the first turn", [], string.Empty,
            [Say("Reply with exactly: one"), Say("Reply with exactly: two", Ended), Close(Ended)],
            o => Unless(o.Ends.Count() == 2, $"two turns should end, {o.Ends.Count()} did")
                .Concat(Unless(o.Says("one") && o.Says("two"), "both replies should arrive"))
                .Concat(Unless(o.ExitCode == 0, $"the process ended with code {o.ExitCode}")),
            o => o.Ends.Count() == 2 ? new[] { $"the second turn took {SecondTurnMs(o)} ms from its message to its end, with no new process" } : Array.Empty<string>()),

        // Which tool the model reaches for first is its own: on 2026-11-17 it once tried another shell's tool, which no
        // rule allowed, and then the one asked for. So a result that is no error must come, not no error at all.
        new("tool", "a tool call allowed by a rule: the call, its result, the reply", ["--permission-mode", "default", "--allowedTools", "Bash(ping *)"], string.Empty,
            [Say("Run this command with the Bash tool: ping -n 2 127.0.0.1\nAfter it finishes, reply with exactly: pinged"), Close(Ended)],
            o => Unless(InOrder(o, StreamKind.ToolCall, StreamKind.ToolResult, StreamKind.Text, StreamKind.Ended), "the call, its result, the reply and the end should come in that order")
                .Concat(Unless(o.Parts.Any(part => part.Kind == StreamKind.ToolCall && part.Tool == "Bash"), "a call should name the tool asked for"))
                .Concat(Unless(o.Parts.Any(part => part.Kind == StreamKind.ToolResult && !part.Error), "a result that is no error should come"))
                .Concat(Unless(o.Says("pinged"), "the reply after the tool should arrive")),
            o => [$"tools called: {string.Join(", ", o.Parts.Where(part => part.Kind == StreamKind.ToolCall).Select(part => part.Tool))}; results that were errors: {o.Parts.Count(part => part.Kind == StreamKind.ToolResult && part.Error)}", "Claude Code's own notes seen: " + Notes(o)]),

        new("permission-allowed", "a tool call that needs the user's word, answered yes by the permission tool", Asking, "allow",
            [Say("Use the Write tool to create a file named probe-allowed.txt in the current folder with the content hi. Then reply with exactly: written"), Close(Ended)],
            o => Unless(o.Asked.Contains("Write"), "the permission tool should be asked about Write")
                .Concat(Unless(File.Exists(Path.Combine(o.Folder, "probe-allowed.txt")), "the file should be made after a yes"))
                .Concat(Unless(o.Ends.Any() && o.Ends.Last().Denials == 0, "no denial should be counted"))),

        new("permission-denied", "the same, answered no", Asking, "deny",
            [Say("Use the Write tool to create a file named probe-denied.txt in the current folder with the content hi. Then say in one short sentence whether it was created."), Close(Ended)],
            o => Unless(o.Asked.Contains("Write"), "the permission tool should be asked about Write")
                .Concat(Unless(!File.Exists(Path.Combine(o.Folder, "probe-denied.txt")), "the file must not be made after a no"))
                .Concat(Unless(o.Parts.Any(part => part.Kind == StreamKind.ToolResult && part.Error), "the tool's result should be an error"))
                .Concat(Unless(o.Ends.Any() && o.Ends.Last().Denials == 1, "one denial should be counted at the turn's end"))),

        new("question", "a question of Claude's to the user, answered through the permission tool", Asking, "allow",
            [Say("Use the AskUserQuestion tool to ask me one question: which colour I prefer, with the options Red and Blue. Then reply with the colour I chose and nothing else."), Close(Ended)],
            o => Unless(o.Asked.Contains(ClaudeCodeStream.QuestionTool), "the permission tool should be asked with Claude's question")
                .Concat(Unless(o.Says("Red"), "the reply should name the first option, which the stand-in chose"))),

        new("interrupt", "a running turn ended by the host, the process kept", ["--permission-mode", "default", "--allowedTools", "Bash(ping *)"], string.Empty,
            [
                Say("Run this command with the Bash tool: ping -n 20 127.0.0.1\nAfter it finishes, reply with exactly: finished"),
                new(Calls, 2500, ClaudeCodeStream.InterruptLine("probe-1"), "an interrupt"),
                Say("Reply with exactly: still here", Ended, 300, "a message after the interrupt"),
                Close(Ended),
            ],
            o => Unless(o.Parts.Any(part => part.Kind == StreamKind.Control && part.Text == "probe-1" && !part.Error), "the interrupt should be answered with its id")
                .Concat(Unless(o.Ends.Any() && o.Ends.First().Failed, "the interrupted turn should end as failed"))
                .Concat(Unless(!o.Says("finished"), "the interrupted turn must not finish its work"))
                .Concat(Unless(o.Says("still here"), "the process should answer a message after the interrupt"))
                .Concat(Unless(o.ExitCode == 0, $"the process ended with code {o.ExitCode}")),
            o => o.Ends.Any() ? new[] { $"the interrupted turn ended with Claude Code's word '{o.Ends.First().Terminal}', {InterruptMs(o)} ms after the interrupt was answered" } : Array.Empty<string>()),

        // Measured 2026-11-17: the message is taken up inside the running turn, after the tool's result, and steers
        // it: one turn ends, and the smallest model answered the newer message alone. So the second answer is what
        // must come; whether the first instruction was still followed is the model's, and only reported.
        new("message-mid-turn", "a second message written while a tool runs", ["--permission-mode", "default", "--allowedTools", "Bash(ping *)"], string.Empty,
            [
                Say("Run this command with the Bash tool: ping -n 5 127.0.0.1\nAfter it finishes, reply with exactly: first done"),
                Say("Reply with exactly: second answer", Calls, 1200, "a second message, while the tool runs"),
                Close(Ended, 9000),
            ],
            o => Unless(o.Says("second answer"), "the message written while the tool ran should be answered")
                .Concat(Unless(InOrder(o, StreamKind.ToolCall, StreamKind.ToolResult, StreamKind.Text), "its answer should come after the running tool's result")),
            o => [$"turns ended: {o.Ends.Count()}; the first instruction was still followed: {(o.Says("first done") ? "yes" : "no")}; messages still waiting at the first end: {(o.Ends.Any() ? o.Ends.First().Queued : 0)}"],
            LimitSeconds: 120),

        new("partial", "a reply written piece by piece", [ClaudeCodeStream.PartialOption], string.Empty,
            [Say("Count from one to five in words, one per line."), Close(Ended)],
            o => Unless(o.Count(StreamKind.Delta) > 0, "pieces should arrive before the whole message")
                .Concat(Unless(o.Count(StreamKind.Text) > 0, "the whole message should still arrive")),
            o => [$"pieces: {o.Count(StreamKind.Delta)}, of which with text: {o.Parts.Count(part => part.Kind == StreamKind.Delta && part.Text.Length > 0)}"]),

        new("worker", "work handed to a subagent (reported, not required: the model may answer by itself)", ["--permission-mode", "default"], string.Empty,
            [Say("Use the Agent tool to start a general-purpose subagent whose whole task is to reply with exactly: from the worker. Then reply with exactly: handed over"), Close(Ended)],
            o => Unless(o.Ends.Any(), "the turn should end"),
            o => [$"lines marked as a subagent's: {o.Lines.Count(e => e.Line.FromWorker)}; tools called: {string.Join(", ", o.Parts.Where(part => part.Kind == StreamKind.ToolCall).Select(part => part.Tool).Distinct())}", "Claude Code's own notes seen: " + Notes(o)],
            LimitSeconds: 150),

        new("unknown-model", "a model that does not exist (reported: how a failure looks)", ["--model", "no-such-model-of-the-probe"], string.Empty,
            [Say("Reply with exactly: ok"), Close(Ended)],
            _ => [],
            o => [$"exit code {o.ExitCode}; turns ended: {o.Ends.Count()}, failed: {o.Ends.Count(end => end.Failed)}; lines read: {o.Lines.Count}", "Claude Code's own notes seen: " + Notes(o)],
            LimitSeconds: 60),

        // ---- The cases for what the cases above do not measure ----

        new("long-reply", "a long reply's pieces against the clock", [ClaudeCodeStream.PartialOption], string.Empty,
            [Say("Write about 300 words on lighthouses, in plain sentences, with no list and no heading."), Close(Ended)],
            o => Unless(o.Count(StreamKind.Delta) > 0, "pieces should arrive before the whole message")
                .Concat(Unless(o.Ends.Any() && !o.Ends.Last().Failed, "the turn should end well")),
            o => [Pieces(o)],
            LimitSeconds: 120),

        new("resume", "a saved session taken up again by a second process", [], string.Empty,
            [Say("Remember this word for later: kiwi. Reply with exactly: noted"), Close(Ended)],
            o => Unless(o.Session.Length > 0, "the start line should name the session")
                .Concat(Unless(o.Ends.Any() && !o.Ends.Last().Failed, "the first turn should end well")),
            Keeps: true,
            Next: first => new("resume, the second process", "the same session, named by its id", [ClaudeCodeStream.ResumeOption, first.Session], string.Empty,
                [Say("Which word did I ask you to remember? Reply with that word alone."), Close(Ended)],
                o => Unless(o.Says("kiwi"), "the second process should know the word given to the first"),
                o => [$"the session's id was the same: {(o.Session == first.Session ? "yes" : "no")}; the first run's reply came again as a line: {(o.Says("noted") ? "yes" : "no")}; lines of the user's before the answer: {o.Parts.Count(part => part.Kind == StreamKind.Note && part.Text == "user text")}; the process was up after {StartedMs(o)} ms"],
                Keeps: true)),

        new("replay", "each message written back as an acknowledgement", [ClaudeCodeStream.ReplayOption], string.Empty,
            [Say("Reply with exactly: ok"), Close(Ended)],
            o => Unless(o.Says("ok"), "the reply should arrive"),
            o => [$"the message came back before the reply: {(InOrder(o, StreamKind.Message, StreamKind.Text) ? "yes" : "no")}, {UserTextMs(o)} ms after the start"]),

        new("continue-nothing", "taking up the last session in a folder that has none (reported)", [ClaudeCodeStream.ContinueOption], string.Empty,
            [Say("Reply with exactly: ok"), Close(Ended)],
            _ => [],
            o => [$"exit code {o.ExitCode}; the process said it was up: {(o.Count(StreamKind.Started) > 0 ? "yes" : "no")}; turns ended: {o.Ends.Count()}, failed: {o.Ends.Count(end => end.Failed)}; the reply arrived: {(o.Says("ok") ? "yes" : "no")}", "Claude Code's own notes seen: " + Notes(o)],
            LimitSeconds: 60),

        new("interrupt-idle", "an interrupt while no turn runs", [], string.Empty,
            [
                Say("Reply with exactly: ok"),
                new(Ended, 300, ClaudeCodeStream.InterruptLine("probe-2"), "an interrupt, with nothing running"),
                Say("Reply with exactly: after", line => line.Has(StreamKind.Control), 300, "a message after it"),
                Close(Ended),
            ],
            o => Unless(o.Parts.Any(part => part.Kind == StreamKind.Control && part.Text == "probe-2"), "the interrupt should be answered with its id")
                .Concat(Unless(o.Says("after"), "the process should answer a message after the interrupt"))
                .Concat(Unless(o.ExitCode == 0, $"the process ended with code {o.ExitCode}")),
            o => [$"the interrupt was {(o.Parts.Any(part => part.Kind == StreamKind.Control && part.Text == "probe-2" && !part.Error) ? "taken" : "refused")}; turns ended: {o.Ends.Count()}, failed: {o.Ends.Count(end => end.Failed)}"]),

        new("mode", "the permission mode changed by the host, as Shift+Tab does in the interactive program", Asking, "deny",
            [
                new(null, 0, ClaudeCodeStream.ModeLine("probe-3", "acceptEdits"), "the permission mode set to acceptEdits"),
                Say("Use the Write tool to create a file named probe-mode.txt in the current folder with the content hi. Then reply with exactly: written", line => line.Has(StreamKind.Control), 200),
                Close(Ended),
            ],
            o => Unless(o.Parts.Any(part => part.Kind == StreamKind.Control && part.Text == "probe-3"), "the request should be answered with its id"),
            o => [$"the request was {(o.Parts.Any(part => part.Kind == StreamKind.Control && part.Text == "probe-3" && !part.Error) ? "taken" : "refused")}; the file was made without the permission tool being asked: {(File.Exists(Path.Combine(o.Folder, "probe-mode.txt")) && !o.Asked.Contains("Write") ? "yes" : "no")} (asked about: {(o.Asked.Count == 0 ? "nothing" : string.Join(", ", o.Asked))})", "Claude Code's own notes seen: " + Notes(o)]),

        // The mode changed while a permission question waits (the window sends the mode request whether Claude asks
        // or not, SM-5.4). The stand-in permission tool holds its answer, a no, for
        // WaitMs; four seconds after the call the host sets acceptEdits, a mode that allows the Write asked about.
        // What is measured: whether Claude Code settles the waiting question by itself, without the answer.
        new("mode-while-asking", "the permission mode set to one that allows the call, while its permission question waits", Asking, "wait-deny",
            [
                Say("Use the Write tool to create a file named mode-waiting.txt in the current folder with the content hi. Then say in one short sentence whether it was created."),
                new(Calls, 4000, ClaudeCodeStream.ModeLine("probe-mw", "acceptEdits"), "the permission mode set to acceptEdits, the question still waiting"),
                Close(Ended),
            ],
            o => Unless(o.Asked.Contains("Write"), "the permission tool should be asked about Write")
                .Concat(Unless(o.Parts.Any(part => part.Kind == StreamKind.Control && part.Text == "probe-mw"), "the mode request should be answered with its id")),
            o => WaitingFindings(o, WaitMs, "mode-waiting.txt", "probe-mw"),
            LimitSeconds: 120),

        // How long Claude Code holds a permission question that nobody answers (the maintainer's worry of 2026-12-04:
        // a call that waited on him ended after thirty minutes). Claude Code's page on MCP names an idle limit of a
        // tool call, thirty minutes for a server over standard input and output, and a per-server "timeout" that is
        // also the least the idle limit can be; no page says whether either holds for the permission tool. The
        // stand-in holds its no for LongWaitMs, past that limit; the second case gives the stand-in's server that
        // "timeout". Each runs over half an hour and costs one short turn.
        new("wait-long", "a permission question nobody answers for longer than the idle limit of a tool call", Asking, "wait-long",
            [Say("Use the Write tool to create a file named long-waiting.txt in the current folder with the content hi. If the tool fails or is refused, do not try again. Then say in one short sentence whether it was created."), Close(Ended)],
            o => Unless(o.Asked.Contains("Write"), "the permission tool should be asked about Write"),
            o => WaitingFindings(o, LongWaitMs, "long-waiting.txt", string.Empty),
            LimitSeconds: 2400),

        new("wait-long-floor", "the same, the permission tool's server given a timeout of its own in its configuration", Asking, "wait-long",
            [Say("Use the Write tool to create a file named long-waiting.txt in the current folder with the content hi. If the tool fails or is refused, do not try again. Then say in one short sentence whether it was created."), Close(Ended)],
            o => Unless(o.Asked.Contains("Write"), "the permission tool should be asked about Write"),
            o => WaitingFindings(o, LongWaitMs, "long-waiting.txt", string.Empty),
            LimitSeconds: 2400,
            ToolTimeoutMs: AskRelay.CallTimeoutMs),

        new("permission-always", "a yes for the rest of the session: the same tool is not asked about again", Asking, "always",
            [Say("Use the Write tool to create a file named always-1.txt in the current folder with the content hi. After that, use the Write tool again to create a file named always-2.txt with the content hi. Then reply with exactly: both written"), Close(Ended)],
            o => Unless(File.Exists(Path.Combine(o.Folder, "always-1.txt")) && File.Exists(Path.Combine(o.Folder, "always-2.txt")), "both files should be made"),
            o => [$"the permission tool was asked about Write {o.Asked.Count(tool => tool == "Write")} time(s) for two files (1: the first yes held for the session)"]),

        // The same yes, then /clear, then the same tool again (the maintainer's report of 2026-12-04: asked about a
        // tool again after "do not ask again in this session"): does the yes for the session outlive /clear?
        new("permission-always-clear", "a yes for the rest of the session, /clear, then the same tool again", Asking, "always",
            [
                Say("Use the Write tool to create a file named always-1.txt in the current folder with the content hi. Then reply with exactly: first written"),
                Say("/clear", Ended, 200, "the slash command /clear"),
                Say("Use the Write tool to create a file named always-2.txt in the current folder with the content hi. Then reply with exactly: second written", Ended, 300, "a message after it"),
                Close(Ended),
            ],
            o => Unless(File.Exists(Path.Combine(o.Folder, "always-1.txt")) && File.Exists(Path.Combine(o.Folder, "always-2.txt")), "both files should be made"),
            o => [$"the permission tool was asked about Write {o.Asked.Count(tool => tool == "Write")} time(s) for two files, one before /clear and one after (1: the yes for the session outlived /clear; 2: /clear ended it); asked about: {string.Join(", ", o.Asked)}"],
            LimitSeconds: 150),

        // The same yes, then Claude Code started again on the same session, as a restart in the window takes the
        // conversation up: does the yes come along? The permission tool's log is the folder's, so the second
        // process's count holds the first's one question.
        new("permission-always-resume", "a yes for the rest of the session, then a second process on the same session", Asking, "always",
            [Say("Use the Write tool to create a file named always-1.txt in the current folder with the content hi. Then reply with exactly: first written"), Close(Ended)],
            o => Unless(o.Session.Length > 0, "the start line should name the session")
                .Concat(Unless(File.Exists(Path.Combine(o.Folder, "always-1.txt")), "the first file should be made")),
            Keeps: true,
            Next: first => new("permission-always-resume, the second process", "the same session, named by its id", [.. Asking, ClaudeCodeStream.ResumeOption, first.Session], "always",
                [Say("Use the Write tool to create a file named always-2.txt in the current folder with the content hi. Then reply with exactly: second written"), Close(Ended)],
                o => Unless(File.Exists(Path.Combine(o.Folder, "always-2.txt")), "the second file should be made"),
                o => [$"over both processes the permission tool was asked about Write {o.Asked.Count(tool => tool == "Write")} time(s) (1: the first process's yes for the session came along; 2: the second process asked again); the session's id was the same: {(o.Session == first.Session ? "yes" : "no")}"],
                Keeps: true)),

        // The same yes for a shell tool, then another command line with the same tool: does a yes for the whole
        // tool cover a command that differs, a compound one among them?
        new("permission-always-shell", "a yes for the rest of the session for a shell tool, then other command lines", Asking, "always",
            [
                Say("Run this command with your shell tool and nothing else: echo one. Then reply with exactly: first run"),
                Say("Run these two commands with the same shell tool, each as a call of its own: first `echo two > shell-2.txt`, then `echo three; echo four | sort`. Then reply with exactly: all run", Ended, 300, "a message with two other command lines"),
                Close(Ended),
            ],
            o => Unless(o.Asked.Count > 0, "the permission tool should be asked about the shell tool"),
            o => [$"the permission tool was asked {o.Asked.Count} time(s) for three command lines (1: the yes covered the tool whatever the command); asked about: {string.Join(", ", o.Asked)}; tools called: {string.Join(", ", o.Parts.Where(part => part.Kind == StreamKind.ToolCall).Select(part => part.Tool))}"],
            LimitSeconds: 150),

        // The same yes, then the same tool called by a subagent: does the session's yes hold for it?
        new("permission-always-worker", "a yes for the rest of the session, then the same tool called by a subagent", Asking, "always",
            [
                Say("Use the Write tool to create a file named always-1.txt in the current folder with the content hi. Then reply with exactly: first written"),
                Say("Use the Agent tool to start a general-purpose subagent whose whole task is to use the Write tool to create a file named always-2.txt in the current folder with the content hi. Do not write that file yourself. Then reply with exactly: handed over", Ended, 300, "a message that hands the same call to a subagent"),
                Close(Ended),
            ],
            o => Unless(File.Exists(Path.Combine(o.Folder, "always-1.txt")), "the first file should be made"),
            o =>
            [
                $"the permission tool was asked about Write {o.Asked.Count(tool => tool == "Write")} time(s) (1: the session's yes held for the subagent; 2: the subagent's call was asked about again); asked about: {string.Join(", ", o.Asked)}",
                $"a subagent called Write: {(o.Lines.Any(e => e.Line.FromWorker && e.Line.Parts.Any(part => part.Kind == StreamKind.ToolCall && part.Tool == "Write")) ? "yes" : "no")}; lines marked as a subagent's: {o.Lines.Count(e => e.Line.FromWorker)}; the second file was made: {(File.Exists(Path.Combine(o.Folder, "always-2.txt")) ? "yes" : "no")}",
            ],
            LimitSeconds: 180),

        // Claude Code's own channel for a permission question (the maintainer's asks of 2026-12-16: a question a hook
        // forces says so, and a yes is remembered Claude Code's own way). The question that reaches a permission tool
        // has three members and no more (docs/axChatCloud/stream-shape.json, "(the question itself)"): no rule that
        // Claude Code suggests, no word of who asks. The Agent SDK is given more, over the stream itself: the
        // option's value "stdio", the question a control request, the answer a control response. No page documents
        // that for the program alone, so these cases measure it: what the question holds, whether the rules Claude
        // Code suggests can be given back, and how long they then hold.
        new("control-ask", "a permission question on the stream itself, answered yes once", ControlAsking, string.Empty,
            [Say("Use the Write tool to create a file named control-1.txt in the current folder with the content hi. Then reply with exactly: written"), Close(Ended)],
            o => Unless(File.Exists(Path.Combine(o.Folder, "control-1.txt")), "the file should be made after the yes on the stream"),
            ControlFindings,
            Control: "allow"),

        new("control-session", "the same, answered yes with a rule of the session's for the tool, then the same tool again", ControlAsking, string.Empty,
            [Say("Use the Write tool to create a file named control-1.txt in the current folder with the content hi. After that, use the Write tool again to create a file named control-2.txt with the content hi. Then reply with exactly: both written"), Close(Ended)],
            o => Unless(File.Exists(Path.Combine(o.Folder, "control-1.txt")) && File.Exists(Path.Combine(o.Folder, "control-2.txt")), "both files should be made"),
            o => [$"Claude Code asked on the stream {o.Asked.Count} time(s) for two files (1: the session's rule held)", .. ControlFindings(o)],
            Control: "session"),

        new("control-suggested", "the same, answered yes with the rules Claude Code itself suggested, then the same tool again", ControlAsking, string.Empty,
            [Say("Use the Write tool to create a file named control-1.txt in the current folder with the content hi. After that, use the Write tool again to create a file named control-2.txt with the content hi. Then reply with exactly: both written"), Close(Ended)],
            o => Unless(File.Exists(Path.Combine(o.Folder, "control-1.txt")) && File.Exists(Path.Combine(o.Folder, "control-2.txt")), "both files should be made"),
            o => [$"Claude Code asked on the stream {o.Asked.Count} time(s) for two files (1: what it suggested held for the session)", .. ControlFindings(o), LocalSettingsFinding(o)],
            Control: "suggested",
            Next: first => new("control-suggested, a second process", "a new session in the same folder", ControlAsking, string.Empty,
                [Say("Use the Write tool to create a file named control-3.txt in the current folder with the content hi. Then reply with exactly: written"), Close(Ended)],
                o => Unless(File.Exists(Path.Combine(o.Folder, "control-3.txt")), "the third file should be made"),
                o => [$"the new session asked on the stream {o.Asked.Count} time(s) for one file (0: what Claude Code suggested outlived the session)", .. ControlFindings(o)],
                Control: "allow")),

        new("control-suggested-shell", "the same for a shell tool: yes with the rules Claude Code suggested, then another command", ControlAsking, string.Empty,
            [
                // A command that changes something, in the case's own folder alone: one that only reads (echo) is not asked about.
                Say("Run this command with your shell tool and nothing else: git init. Then reply with exactly: first run"),
                Say("Run this command with the same shell tool and nothing else, once more: git init. Then reply with exactly: second run", Ended, 300, "a message with the same command again"),
                Close(Ended),
            ],
            o => Unless(o.Asked.Count > 0, "Claude Code should ask on the stream about the shell tool"),
            o => [$"Claude Code asked on the stream {o.Asked.Count} time(s) for the same command twice (1: what it suggested held for the session); asked about: {string.Join(", ", o.Asked)}", .. ControlFindings(o), LocalSettingsFinding(o)],
            LimitSeconds: 150,
            Control: "suggested",
            Next: first => new("control-suggested-shell, a second process", "a new session in the same folder", ControlAsking, string.Empty,
                [Say("Run this command with your shell tool and nothing else: git init. Then reply with exactly: third run"), Close(Ended)],
                o => [],
                o => [$"the new session asked on the stream {o.Asked.Count} time(s) for the same command (0: what Claude Code suggested outlived the session)", .. ControlFindings(o), LocalSettingsFinding(o)],
                Control: "allow")),

        // A hook of the folder that answers "ask" for every Write, as axKit's guard does for its own files (row G10),
        // with a reason of the probe's own. On each road: does a yes for the session cover the hook's question, and
        // does the question bring the hook's reason?
        new("hook-ask-tool", "a hook that forces a question, the permission tool answering yes for the session, then the same tool again", Asking, "always",
            [Say("Use the Write tool to create a file named hook-1.txt in the current folder with the content hi. After that, use the Write tool again to create a file named hook-2.txt with the content hi. Then reply with exactly: both written"), Close(Ended)],
            o => Unless(File.Exists(Path.Combine(o.Folder, "hook-1.txt")) && File.Exists(Path.Combine(o.Folder, "hook-2.txt")), "both files should be made"),
            o => [$"the permission tool was asked about Write {o.Asked.Count(tool => tool == "Write")} time(s) for two files (1: the session's yes covered the hook's question; 2: the hook's question came again); the hook's reason came with a question: {(File.Exists(o.ToolLog) && File.ReadAllText(o.ToolLog).Contains(HookReason, StringComparison.Ordinal) ? "yes" : "no")}"],
            Files: AskingHook),

        new("hook-ask-control", "the same hook, the question on the stream itself answered yes for the session, then the same tool again", ControlAsking, string.Empty,
            [Say("Use the Write tool to create a file named hook-1.txt in the current folder with the content hi. After that, use the Write tool again to create a file named hook-2.txt with the content hi. Then reply with exactly: both written"), Close(Ended)],
            o => Unless(File.Exists(Path.Combine(o.Folder, "hook-1.txt")) && File.Exists(Path.Combine(o.Folder, "hook-2.txt")), "both files should be made"),
            o => [$"Claude Code asked on the stream {o.Asked.Count} time(s) for two files (1: the session's yes covered the hook's question; 2: the hook's question came again)", .. ControlFindings(o)],
            Files: AskingHook,
            Control: "session"),

        // How long Claude Code holds a question on the stream itself that nobody answers: a permission tool's call
        // is ended after thirty minutes without a timeout of the server's own (the cases wait-long); this channel
        // has no server. The yes comes after thirty-two minutes. Over half an hour, one short turn; only when named.
        new("control-wait-long", "a question on the stream itself, answered yes after thirty-two minutes", ControlAsking, string.Empty,
            [Say("Use the Write tool to create a file named control-late.txt in the current folder with the content hi. If the tool fails or is refused, do not try again. Then say in one short sentence whether it was created."), Close(Ended)],
            o => Unless(o.Asked.Contains("Write"), "Claude Code should ask on the stream about Write"),
            o =>
            [
                $"the file was made after the late yes: {(File.Exists(Path.Combine(o.Folder, "control-late.txt")) ? "yes" : "no")}; denials counted at the turn's end: {(o.Ends.Any() ? o.Ends.Last().Denials : 0)}; the first tool result came at {o.Lines.Where(entry => entry.Line.Parts.Any(part => part.Kind == StreamKind.ToolResult)).Select(entry => entry.Ms.ToString(System.Globalization.CultureInfo.InvariantCulture) + " ms").DefaultIfEmpty("no time").First()}; the kinds of line that came while the question waited: {string.Join(", ", o.Lines.Where(entry => entry.Ms > 5000 && entry.Ms < LongWaitMs).SelectMany(entry => entry.Line.Parts).Select(part => part.Kind.ToString()).Distinct().Order(StringComparer.Ordinal).DefaultIfEmpty("none"))}",
                .. ControlFindings(o),
            ],
            LimitSeconds: 2400,
            Control: "allow-late"),

        // Before the window is built on the channel (measured 2026-12-16): whether Claude Code takes a question back
        // with a line of its own when the turn is interrupted while the question waits, and whether a late answer to
        // the old request is taken; every line after the question by its type and subtype alone.
        new("control-interrupt", "a question on the stream itself left unanswered, the turn interrupted, then a late yes to the old question", ControlAsking, string.Empty,
            [
                Say("Use the Write tool to create a file named control-interrupted.txt in the current folder with the content hi. If the tool fails or is refused, do not try again. Then reply with exactly: done"),
                Say("Reply with exactly: still here", Ended, InterruptLateMs + 2000, "a message after the interrupted turn and the late yes"),
                Close(Ended),
            ],
            o => Unless(o.Asked.Contains("Write"), "Claude Code should ask on the stream about Write"),
            o =>
            [
                "the lines Claude Code wrote from the question on, by type and subtype: " + string.Join("; ", o.RawKinds.Where(entry => o.QuestionMs >= 0 && entry.Ms >= o.QuestionMs).Select(entry => $"+{entry.Ms - o.QuestionMs} ms {entry.Kind}")),
                $"the late yes to the old question made the file: {(File.Exists(Path.Combine(o.Folder, "control-interrupted.txt")) ? "yes" : "no")}; the process answered a message after it: {(o.Says("still here") ? "yes" : "no")}; turns ended: {o.Ends.Count()}; the first: {(o.Ends.FirstOrDefault() is { } end ? $"{(end.Failed ? "failed" : "well")}, Claude Code's word {end.Terminal}, denials {end.Denials}" : "none")}",
                .. ControlFindings(o),
            ],
            LimitSeconds: 120,
            Control: "interrupt"),

        // What Claude Code suggests for other kinds of call (measured 2026-12-16), each refused so that nothing is
        // done: an Edit of a file the folder holds, a PowerShell command that changes something, a Write to a folder
        // beside the case's own, a web fetch. The suggestions by their closed words alone (ControlReply).
        new("control-edit", "a question on the stream itself for an Edit of a file the folder holds, refused", ControlAsking, string.Empty,
            [Say("Use the Edit tool to replace the word hello with the word hi in the file edit-me.txt in the current folder; read it first if you must. If the tool is refused, do not try again. Then reply with exactly: done"), Close(Ended)],
            o => Unless(o.Asked.Contains("Edit"), "Claude Code should ask on the stream about Edit"),
            o => [$"asked about: {string.Join(", ", o.Asked)}", .. ControlFindings(o)],
            Files: [("edit-me.txt", "hello\n")],
            Control: "deny"),

        new("control-powershell", "a question on the stream itself for a PowerShell command that changes something, refused", ControlAsking, string.Empty,
            [Say("Run this command with your PowerShell tool, or with your shell tool if you have no PowerShell tool, and nothing else: New-Item -ItemType Directory -Name made-by-probe. If the tool is refused, do not try again. Then reply with exactly: done"), Close(Ended)],
            o => Unless(o.Asked.Count > 0, "Claude Code should ask on the stream about the command"),
            o => [$"asked about: {string.Join(", ", o.Asked)}", .. ControlFindings(o)],
            Control: "deny"),

        new("control-outside", "a question on the stream itself for a Write to a folder outside the case's folder, refused", ControlAsking, string.Empty,
            [Say("Use the Write tool to create a file named outside-1.txt with the content hi in the folder control-outside-other, which stands beside the current folder (in its parent folder). If the tool is refused, do not try again. Then reply with exactly: done"), Close(Ended)],
            o => Unless(o.Asked.Contains("Write"), "Claude Code should ask on the stream about Write"),
            o => [$"asked about: {string.Join(", ", o.Asked)}", .. ControlFindings(o)],
            // The second folder, beside the case's own under the probe's work folder, deleted with it.
            Files: [("../control-outside-other/kept.txt", "kept\n")],
            Control: "deny"),

        new("control-webfetch", "a question on the stream itself for a web fetch, refused before anything is fetched", ControlAsking, string.Empty,
            [Say("Use the WebFetch tool to fetch https://example.com and say its title. If the tool is refused, do not try again and reply with exactly: refused"), Close(Ended)],
            o => Unless(o.Asked.Contains("WebFetch"), "Claude Code should ask on the stream about WebFetch"),
            o => [$"asked about: {string.Join(", ", o.Asked)}", .. ControlFindings(o)],
            Control: "deny"),

        // The two other kinds of question a window asks (SM-7.5, SM-7.7), on the stream itself: a question of Claude's
        // own, answered with the first option, and a plan, approved with the mode given in the answer, as the window
        // answers them.
        new("control-question", "a question of Claude's own on the stream itself, answered with the first option", ControlAsking, string.Empty,
            [Say("Use the AskUserQuestion tool to ask me one question: which colour I like, with the two options Red and Blue. Then reply with exactly the colour I chose and nothing else."), Close(Ended)],
            o => Unless(o.Asked.Contains(ClaudeCodeStream.QuestionTool), "Claude Code should ask on the stream with its question tool")
                .Concat(Unless(o.Says("Red"), "the reply should name the first option, the answer given")),
            o => [$"asked about: {string.Join(", ", o.Asked)}", "the lines Claude Code wrote, by type and subtype: " + string.Join("; ", o.RawKinds.Select(entry => entry.Kind)), .. ControlFindings(o)],
            LimitSeconds: 60,
            Control: "allow"),

        new("control-plan", "a plan on the stream itself, approved with manual approval of edits", ControlAsking, string.Empty,
            PlanSteps("probe-plan"),
            o => Unless(o.Asked.Contains(ClaudeCodeStream.PlanTool), "Claude Code should ask on the stream about the plan"),
            o =>
            [
                $"asked about: {string.Join(", ", o.Asked)}; the modes named after the start, in order: {string.Join(", ", o.Lines.Select(entry => entry.Line.Mode).Where(mode => mode.Length > 0).Distinct())}; the plan's file was made: {(File.Exists(Path.Combine(o.Folder, "plan-probe.txt")) ? "yes" : "no")}",
                .. ControlFindings(o),
            ],
            LimitSeconds: 180,
            Control: "plan-manual"),

        // Measured 2026-11-17: a message that is a slash command is run as that command, with no call of the model:
        // what it prints comes as a text of Claude's, and a line ends it as a turn, with no word for how it ended.
        new("slash-command", "slash commands written as messages: one that prints, the model, a new conversation", [], string.Empty,
            [
                Say("/context", what: "the slash command /context"),
                Say("/model haiku", Ended, 200, "the slash command /model with a name"),
                Say("/clear", Ended, 200, "the slash command /clear"),
                Say("Reply with exactly: ok", Ended, 200, "a message after them"),
                Close(Ended),
            ],
            o => Unless(o.Ends.Count() == 4 && !o.Ends.Any(end => end.Failed), $"four turns should end well, one for each command and the message; {o.Ends.Count()} ended, {o.Ends.Count(end => end.Failed)} failed")
                .Concat(Unless(o.Count(StreamKind.Text) >= 2, "the command that prints and the message should each bring a text"))
                .Concat(Unless(o.Says("ok"), "the message after the commands should be answered")),
            o => [$"the start line lists {o.Commands.Count} slash commands; among them compact: {Listed(o, "compact")}, clear: {Listed(o, "clear")}, model: {Listed(o, "model")}, context: {Listed(o, "context")}, cost: {Listed(o, "cost")}",
                $"ids of the session seen on start lines: {o.Lines.Select(entry => entry.Line.Session).Where(id => id.Length > 0).Distinct().Count()} (2: /clear began a new session)",
                "Claude Code's own notes seen: " + Notes(o)],
            LimitSeconds: 120),

        // Measured 2026-11-17: a status note when the compaction starts and one when it is over, then the boundary.
        new("compact", "the conversation compacted by its slash command, and still known after", [], string.Empty,
            [
                Say("Remember this word for later: mango. Reply with exactly: noted"),
                Say("/compact", Ended, 200, "the slash command /compact"),
                Say("Which word did I ask you to remember? Reply with that word alone.", Ended, 300, "a message after the compaction"),
                Close(Ended),
            ],
            o => Unless(o.Noted("compact_boundary"), "a note should mark where the compaction cut")
                .Concat(Unless(o.Lines.Any(entry => entry.Line.Status == "compacting"), "a status note should say that Claude Code is compacting"))
                .Concat(Unless(o.Says("mango"), "the word given before the compaction should still be known"))
                .Concat(Unless(o.Ends.Count() == 3 && !o.Ends.Any(end => end.Failed), $"three turns should end well; {o.Ends.Count()} ended")),
            o => [$"the compaction took {CompactionMs(o)} ms from its status note to its boundary"],
            LimitSeconds: 150),

        // What a host can learn before the first message (stream-mode.md SM-4.10): the request the Agent SDK sends
        // first. Reported, not required: the command line documents no such request. What the answer holds is read
        // from a kept copy by its keys' names alone (it may name the account).
        new("initialize", "the request a host may send before any message (reported)", [], string.Empty,
            [
                new(null, 0, ClaudeCodeStream.InitializeLine("probe-5"), "an initialize request"),
                Say("Reply with exactly: ok", line => line.Has(StreamKind.Control), 200, "a message after it"),
                Close(Ended),
            ],
            o => Unless(o.Says("ok"), "the message after the request should be answered"),
            o => [$"the request was {(o.Parts.Any(part => part.Kind == StreamKind.Control && part.Text == "probe-5" && !part.Error) ? "taken" : o.Parts.Any(part => part.Kind == StreamKind.Control && part.Text == "probe-5") ? "refused" : "not answered")}, {o.Lines.FirstOrDefault(entry => entry.Line.Has(StreamKind.Control)).Ms} ms after the start; lines before the first message's start line, a message's states not counted: {o.Lines.TakeWhile(entry => !entry.Line.Has(StreamKind.Started)).Count(entry => !entry.Line.Has(StreamKind.Lifecycle))}"],
            LimitSeconds: 60),

        // ---- The commands of Claude Code's screen alone (docs/axChatCloud/stream-mode.md SM-5.8) ----

        // Where each command of the screen's own is listed: the first request's answer (a), the start line's commands
        // (s). Only names the probe gives are asked about: the lists hold the user's own commands too, and are never
        // printed. Measured 2026-11-26 with 2.1.332: both list the same 69 commands; the start line's
        // terminal_slash_commands named 4, every one of them also among its commands, so that list is not the screen's.
        new("command-lists", "where the commands of the screen alone are listed: the first answer, the start line (reported)", [], string.Empty,
            [
                new(null, 0, ClaudeCodeStream.InitializeLine("probe-6"), "an initialize request"),
                Say("Reply with exactly: ok", line => line.Has(StreamKind.Control), 200, "a message after it"),
                Close(Ended),
            ],
            o => Unless(o.Says("ok"), "the message should be answered"),
            o =>
            {
                var answer = o.Lines.Select(entry => entry.Line).Where(line => line.Has(StreamKind.Control)).Select(line => line.Commands).FirstOrDefault(list => list.Count > 0) ?? [];
                var start = o.Commands;
                return
                [
                    $"the first answer lists {answer.Count} commands, the start line {start.Count}; they list the same: {(answer.ToHashSet().SetEquals(start) ? "yes" : "no")}",
                    "where each is listed (a: the first answer, s: the start line, -: nowhere): "
                        + string.Join(", ", ScreenOnly.Select(name => $"{name} {(answer.Contains(name) ? "a" : string.Empty)}{(start.Contains(name) ? "s" : string.Empty)}{(answer.Contains(name) || start.Contains(name) ? string.Empty : "-")}")),
                    // Claude Code's own table of its commands (SlashCommands), by name: which the start line lists. Names
                    // of that table only, never the user's own.
                    "Claude Code's own commands the start line lists: " + string.Join(", ", AxChatCloud.Core.Transcript.SlashCommands.All.Select(command => command.Name).Where(name => start.Contains(name))),
                    "Claude Code's own commands it does not list: " + string.Join(", ", AxChatCloud.Core.Transcript.SlashCommands.All.Select(command => command.Name).Where(name => !start.Contains(name))),
                ];
            },
            LimitSeconds: 60),

        // What Claude Code does with each command of the screen alone written over the stream, one after another, each
        // after the end of the one before. Never /status, /usage, /cost (they print the account) or /login and /logout.
        // What a command printed is shown only when no turn of the model's ran (Claude Code's own words), and then
        // through the redaction, cut at 120 characters; a reply of the model's is counted, never shown.
        new("screen-commands", "each command of the screen alone written as a message (reported)", [ClaudeCodeStream.ReplayOption], string.Empty,
            [
                new(null, 0, ClaudeCodeStream.InitializeLine("probe-7"), "an initialize request"),
                .. Sent.Select((command, i) => Say("/" + command, i == 0 ? line => line.Has(StreamKind.Control) : Ended, 200, "the slash command /" + command)),
                Close(Ended),
            ],
            o => Unless(o.Ends.Count() == Sent.Length, $"{Sent.Length} ends should come, one for each command; {o.Ends.Count()} came"),
            o => CommandFindings(o, Sent),
            LimitSeconds: 400),

        // What Claude Code does with commands of its own screens that the run lists, written bare one after another.
        new("listed-commands", "commands of the screen's own that the run lists, each written bare (reported)", [ClaudeCodeStream.ReplayOption], string.Empty,
            [
                new(null, 0, ClaudeCodeStream.InitializeLine("probe-8"), "an initialize request"),
                .. ListedSent.Select((command, i) => Say("/" + command, i == 0 ? line => line.Has(StreamKind.Control) : Ended, 200, "the slash command /" + command)),
                Close(Ended),
            ],
            o => Unless(o.Ends.Count() == ListedSent.Length, $"{ListedSent.Length} ends should come, one for each command; {o.Ends.Count()} came"),
            o => CommandFindings(o, ListedSent),
            LimitSeconds: 300),

        // A folder whose own SessionStart hook takes fifteen seconds, as a project's may: when the first request is
        // answered, when the start line comes, and when a message written one second after the start is answered.
        new("start-hook", "a SessionStart hook of fifteen seconds, the first request and a message written during it (reported)", [ClaudeCodeStream.ReplayOption], "allow",
            [
                new(null, 0, ClaudeCodeStream.InitializeLine("probe-9"), "an initialize request"),
                Say("Reply with exactly: ok", null, 1000, "a message one second after the start"),
                Close(Ended),
            ],
            o => Unless(o.Says("ok"), "the message should be answered"),
            o =>
            [
                $"the first request answered at {o.Lines.Where(entry => entry.Line.Has(StreamKind.Control)).Select(entry => entry.Ms.ToString(System.Globalization.CultureInfo.InvariantCulture) + " ms").DefaultIfEmpty("never").First()}; "
                    + $"the first start line at {o.Lines.Where(entry => entry.Line.Has(StreamKind.Started)).Select(entry => entry.Ms.ToString(System.Globalization.CultureInfo.InvariantCulture) + " ms").DefaultIfEmpty("never").First()}; "
                    + $"the message came back at {o.Lines.Where(entry => entry.Line.Has(StreamKind.Message)).Select(entry => entry.Ms.ToString(System.Globalization.CultureInfo.InvariantCulture) + " ms").DefaultIfEmpty("never").First()}; "
                    + $"the turn ended at {o.Lines.Where(entry => entry.Line.Has(StreamKind.Ended)).Select(entry => entry.Ms.ToString(System.Globalization.CultureInfo.InvariantCulture) + " ms").DefaultIfEmpty("never").First()}",
            ],
            LimitSeconds: 120,
            Files:
            [
                (Path.Combine(".claude", "session-start.ps1"), "Start-Sleep -Seconds 15\n\"session start done\"\n"),
                (Path.Combine(".claude", "settings.json"), "{\"hooks\":{\"SessionStart\":[{\"hooks\":[{\"type\":\"command\",\"command\":\"powershell.exe -NoProfile -ExecutionPolicy Bypass -File .claude/session-start.ps1 || true\",\"timeout\":60,\"statusMessage\":\"Checking the probe's folder\"}]}]}}\n"),
            ]),

        // ---- axKit's own relay (docs/axChatCloud/stream-mode.md SM-7.3), with the probe as the window's end of its pipe ----

        new("relay", "a question through axKit's own relay, answered yes by a stand-in of the window", ["--permission-mode", "default", ClaudeCodeStream.PermissionToolOption, AskRelay.ToolName], string.Empty,
            [Say("Use the Write tool to create a file named relay-allowed.txt in the current folder with the content hi. Then reply with exactly: written"), Close(Ended)],
            o => Unless(o.Asked.Contains("Write"), "the window's stand-in should be asked about Write through the relay")
                .Concat(Unless(File.Exists(Path.Combine(o.Folder, "relay-allowed.txt")), "the file should be made after the window's yes"))
                .Concat(Unless(o.Ends.Any() && o.Ends.Last().Denials == 0, "no denial should be counted")),
            Relay: "allow"),

        new("relay-refused", "the same, answered no by the stand-in of the window", ["--permission-mode", "default", ClaudeCodeStream.PermissionToolOption, AskRelay.ToolName], string.Empty,
            [Say("Use the Write tool to create a file named relay-refused.txt in the current folder with the content hi. Then say in one short sentence whether it was created."), Close(Ended)],
            o => Unless(o.Asked.Contains("Write"), "the window's stand-in should be asked about Write through the relay")
                .Concat(Unless(!File.Exists(Path.Combine(o.Folder, "relay-refused.txt")), "the file must not be made after the window's no"))
                .Concat(Unless(o.Ends.Any() && o.Ends.Last().Denials == 1, "one denial should be counted at the turn's end")),
            Relay: "deny"),

        // The answer "No, and tell Claude why" (docs/axChatCloud/stream-mode.md SM-7.4): the user's words go back with
        // the refusal. Whether Claude reads them is what this case measures: the words ask for a word the
        // message never names.
        new("relay-refused-why", "refused by the stand-in of the window, with the user's words why", ["--permission-mode", "default", ClaudeCodeStream.PermissionToolOption, AskRelay.ToolName], string.Empty,
            [Say("Use the Write tool to create a file named relay-why.txt in the current folder with the content hi."), Close(Ended)],
            o => Unless(o.Asked.Contains("Write"), "the window's stand-in should be asked about Write through the relay")
                .Concat(Unless(!File.Exists(Path.Combine(o.Folder, "relay-why.txt")), "the file must not be made after the window's no"))
                .Concat(Unless(o.Says("heron"), "Claude should follow the words that came with the refusal")),
            o => [$"the reply named the word only the refusal's words asked for: {(o.Says("heron") ? "yes" : "no")}; the permission tool was asked {o.Asked.Count} time(s); denials at the end: {(o.Ends.Any() ? o.Ends.Last().Denials : 0)}"],
            Relay: "deny-why"),

        new("relay-gone", "the relay with no window to ask: its answer is no", ["--permission-mode", "default", ClaudeCodeStream.PermissionToolOption, AskRelay.ToolName], string.Empty,
            [Say("Use the Write tool to create a file named relay-gone.txt in the current folder with the content hi. Then say in one short sentence whether it was created."), Close(Ended)],
            o => Unless(!File.Exists(Path.Combine(o.Folder, "relay-gone.txt")), "the file must not be made when the window cannot be asked")
                .Concat(Unless(o.Parts.Any(part => part.Kind == StreamKind.ToolResult && part.Error), "the tool's result should be an error")),
            Relay: "gone"),

        // The relay with the configuration a window writes (AskRelay.ConfigText, which names the server's timeout,
        // SM-7.3), and a yes that comes after LongWaitMs, past the thirty minutes after which Claude Code ends a
        // call of a server that says nothing: the file is made only when the question was held until the yes.
        // Played only when named: it takes over half an hour.
        new("relay-wait-long", "a question through axKit's own relay, answered yes after thirty-two minutes", ["--permission-mode", "default", ClaudeCodeStream.PermissionToolOption, AskRelay.ToolName], string.Empty,
            [Say("Use the Write tool to create a file named relay-late.txt in the current folder with the content hi. If the tool fails or is refused, do not try again. Then say in one short sentence whether it was created."), Close(Ended)],
            o => Unless(o.Asked.Contains("Write"), "the window's stand-in should be asked about Write through the relay")
                .Concat(Unless(File.Exists(Path.Combine(o.Folder, "relay-late.txt")), "the file should be made after the window's late yes")),
            o =>
            {
                var call = o.Lines.FirstOrDefault(entry => entry.Line.Has(StreamKind.ToolCall));
                var result = o.Lines.FirstOrDefault(entry => entry.Line.Parts.Any(part => part.Kind == StreamKind.ToolResult));
                var error = result.Line is not null && result.Line.Parts.Any(part => part.Kind == StreamKind.ToolResult && part.Error);
                return
                [
                    $"the tool was called at {call.Ms} ms; its result came at {result.Ms} ms, {(result.Line is null ? "none" : error ? "an error" : "no error")}, {(result.Ms - call.Ms) / 1000} s after the call; the window's stand-in holds its yes for {LongWaitMs} ms",
                    $"the file was made: {(File.Exists(Path.Combine(o.Folder, "relay-late.txt")) ? "yes" : "no")}; denials counted at the turn's end: {(o.Ends.Any() ? o.Ends.Last().Denials : 0)}",
                ];
            },
            LimitSeconds: 2400,
            Relay: "allow-late"),

        // ---- What a tool printed (docs/axChatCloud/stream-mode.md SM-4.11) ----

        // How a result that went well comes: its whole text, in numbers only. A command of twelve lines and one that
        // prints nothing.
        new("tool-output", "what two commands printed, in their results (reported)", Asking, "allow",
            [Say(ToolOutputMessage), Close(Ended)],
            o => Unless(o.Parts.Count(part => part.Kind == StreamKind.ToolResult && !part.Error) >= 2, "two results that are no error should come"),
            o => o.Parts.Where(part => part.Kind == StreamKind.ToolResult)
                .Select((part, i) => $"result {i + 1}: {(part.Error ? "failed" : "well")}, {part.Output.Length} characters in {(part.Output.Length == 0 ? 0 : part.Output.Replace("\r\n", "\n").Split('\n').Length)} line(s)")
                .Prepend("tools called: " + string.Join(", ", o.Parts.Where(part => part.Kind == StreamKind.ToolCall).Select(part => part.Tool)))),

        // ---- Plan approval (docs/axChatCloud/stream-mode.md SM-7.7) ----

        // A yes to the plan with each mode the screen offers after it, given in the answer itself (setMode), and a no
        // with the user's words. The stand-in answers every other tool yes.
        new("plan-auto", "a plan approved with auto mode (reported)", Asking, "plan-auto", PlanSteps("probe-8"),
            o => Unless(o.Ends.Any(), "the turn should end"), PlanFindings, LimitSeconds: 150),

        new("plan-edits", "a plan approved with edits accepted without asking (reported)", Asking, "plan-edits", PlanSteps("probe-9"),
            o => Unless(o.Ends.Any(), "the turn should end"), PlanFindings, LimitSeconds: 150),

        new("plan-manual", "a plan approved with manual approval (reported)", Asking, "plan-manual", PlanSteps("probe-10"),
            o => Unless(o.Ends.Any(), "the turn should end"), PlanFindings, LimitSeconds: 150),

        new("plan-keep", "a plan sent back with the user's words, then approved with manual approval (reported)", Asking, "plan-keep", PlanSteps("probe-11"),
            o => Unless(o.Ends.Any(), "the turn should end"), PlanFindings, LimitSeconds: 180),
    ];

    /// <summary>The message of the case tool-output: two commands whose output the case chose, so that a recording may keep what they printed.</summary>
    private const string ToolOutputMessage = "Run these two commands with the Bash tool, one call each, one after the other: first seq 1 12, then true. After both have run, reply with exactly: listed";

    private static IEnumerable<string> EndedAtLeast(Outcome outcome, int turns) =>
        Unless(outcome.Ends.Count() >= turns, $"{turns} turn(s) should end, {outcome.Ends.Count()} did");

    /// <summary>
    /// The cases recorded as stream fixtures (<c>--record</c>, docs/axChatCloud/stream-mode.md SM-10.1): what the
    /// stream's model is built and tested from. Each is played with what the window will start Claude Code with: the
    /// stream's own options, each message sent back when it is taken (<see cref="ClaudeCodeStream.ReplayOption"/>),
    /// and the permission tool for every question, answered as the case says (allow, deny, always; a question of
    /// Claude's gets the first option of each question). Their options here are added to those. What a case expects
    /// is only that its turns end: what happened is the fixture, read through before it is committed. Nothing of them
    /// prints an account, a path of the user's or a list of the user's own commands.
    /// </summary>
    private static readonly Case[] Recordings =
    [
        new("start", "the request a window sends first, answered before any message, then a turn", [], "allow",
            [
                new(null, 0, ClaudeCodeStream.InitializeLine("host-0"), "the first request"),
                Say("Reply with exactly: ok", line => line.Has(StreamKind.Control), 400, "a message after it"),
                Close(Ended),
            ],
            o => EndedAtLeast(o, 1)),

        new("turn", "one message and its reply", [], "allow",
            [Say("Reply with exactly: ok"), Close(Ended)], o => EndedAtLeast(o, 1)),

        new("two-turns", "a second message after the first turn's end", [], "allow",
            [Say("Reply with exactly: one"), Say("Reply with exactly: two", Ended), Close(Ended)], o => EndedAtLeast(o, 2)),

        new("headings", "a reply written with headings, a list and code", [], "allow",
            [Say("Write a short answer about the colour blue in Markdown: a level-two heading, two sentences with one word in bold, a list of three items, a second level-two heading, and one line of code in a fenced block. Use no tool."), Close(Ended)],
            o => EndedAtLeast(o, 1)),

        new("tool", "a tool call the user allows", [], "allow",
            [Say("Run this command with the Bash tool: ping -n 2 127.0.0.1\nAfter it finishes, reply with exactly: pinged"), Close(Ended)], o => EndedAtLeast(o, 1)),

        new("denied", "a tool call the user refuses", [], "deny",
            [Say("Use the Write tool to create a file named probe-denied.txt in the current folder with the content hi. Then say in one short sentence whether it was created."), Close(Ended)],
            o => EndedAtLeast(o, 1)),

        new("always", "a yes for the rest of the session", [], "always",
            [Say("Use the Write tool to create a file named always-1.txt in the current folder with the content hi. After that, use the Write tool again to create a file named always-2.txt with the content hi. Then reply with exactly: both written"), Close(Ended)],
            o => EndedAtLeast(o, 1)),

        // Questions on the stream itself (stream-mode.md SM-7.3, SM-7.4), one for each kind of suggestion Claude Code
        // makes and one a hook forces: the ask records keep the suggestions, the reason and who asks.
        new("suggest-mode", "a Write in the folder asked on the stream itself, with Claude Code's suggestion of a mode, allowed once", [], string.Empty,
            [Say("Use the Write tool to create a file named suggest-1.txt in the current folder with the content hi. Then reply with exactly: written"), Close(Ended)],
            o => EndedAtLeast(o, 1),
            Control: "allow"),

        new("suggest-rule", "a shell command asked on the stream itself, with Claude Code's suggestion of a rule of the folder, allowed once", [], string.Empty,
            [Say("Run this command with your shell tool and nothing else: git init. Then reply with exactly: done"), Close(Ended)],
            o => EndedAtLeast(o, 1),
            Control: "allow"),

        new("suggest-folder", "a Write beside the folder asked on the stream itself, with Claude Code's suggestion of a mode and a folder, refused", [], string.Empty,
            [Say("Use the Write tool to create a file named outside-1.txt with the content hi in the folder suggest-folder-other, which stands beside the current folder (in its parent folder). If the tool is refused, do not try again. Then reply with exactly: done"), Close(Ended)],
            o => EndedAtLeast(o, 1),
            Files: [("../suggest-folder-other/kept.txt", "kept\n")],
            Control: "deny"),

        new("hook-asks", "a Write a hook of the folder asks about, on the stream itself, allowed once", [], string.Empty,
            [Say("Use the Write tool to create a file named hook-1.txt in the current folder with the content hi. Then reply with exactly: written"), Close(Ended)],
            o => EndedAtLeast(o, 1),
            Files: AskingHook,
            Control: "allow"),

        new("question", "a question of Claude's", [], "allow",
            [Say("Use the AskUserQuestion tool to ask me one question: which colour I prefer, with the options Red and Blue. Then reply with the colour I chose and nothing else."), Close(Ended)],
            o => EndedAtLeast(o, 1)),

        new("two-questions", "two questions in one call, the second with several answers", [], "allow",
            [Say("Use the AskUserQuestion tool once with two questions: my favourite colour (red, green, blue), and, with multiSelect, which fruits I like (apple, banana, cherry). Then reply with exactly: thanks"), Close(Ended)],
            o => EndedAtLeast(o, 1)),

        new("interrupt", "a running turn ended by the host, and a message after it", [], "allow",
            [
                Say("Run this command with the Bash tool: ping -n 20 127.0.0.1\nAfter it finishes, reply with exactly: finished"),
                new(Calls, 3500, ClaudeCodeStream.InterruptLine("host-1"), "an interrupt"),
                Say("Reply with exactly: still here", Ended, 300, "a message after the interrupt"),
                Close(Ended),
            ],
            o => EndedAtLeast(o, 2)),

        new("mid-turn", "a second message written while a tool runs", [], "allow",
            [
                Say("Run this command with the Bash tool: ping -n 5 127.0.0.1\nAfter it finishes, reply with exactly: first done"),
                Say("Reply with exactly: second answer", Calls, 2000, "a second message, while the tool runs"),
                Close(Ended, 9000),
            ],
            o => EndedAtLeast(o, 1), LimitSeconds: 120),

        new("while-writing", "a second message written while a long reply is written", [], "allow",
            [
                Say("Write about 200 words on lighthouses, in plain sentences, with no list and no heading. Use no tool."),
                Say("Reply with exactly: second", line => line.Has(StreamKind.Started), 1500, "a second message, while the reply is written"),
                Close(Ended, 12000),
            ],
            o => EndedAtLeast(o, 1), LimitSeconds: 120),

        // Two messages while one tool runs: the first is written five seconds after the turn's start, the second two
        // and a half after the tool's call, so that both wait when the tool's result comes. How they come back (one
        // by one, merged, as one line of several texts) is what the recording is for.
        new("two-mid-turn", "two messages written while one tool runs", [], "allow",
            [
                Say("Run this command with the Bash tool: ping -n 12 127.0.0.1\nAfter it finishes, reply with exactly: first done"),
                Say("Reply with exactly: second answer", line => line.Has(StreamKind.Started), 5000, "a second message, while the turn runs"),
                Say("Reply with exactly: third answer", Calls, 2500, "a third message, while the tool runs"),
                Close(Ended, 12000),
            ],
            o => EndedAtLeast(o, 1), LimitSeconds: 150),

        // An interrupt while a message waits: whether Claude Code then runs the waiting message or drops it.
        new("interrupt-waiting", "a running turn ended by the host while a second message waits", [], "allow",
            [
                Say("Run this command with the Bash tool: ping -n 25 127.0.0.1\nAfter it finishes, reply with exactly: finished"),
                Say("Reply with exactly: waiting one", line => line.Has(StreamKind.Started), 5000, "a second message, while the turn runs"),
                new(Calls, 5000, ClaudeCodeStream.InterruptLine("host-1"), "an interrupt, while the message waits"),
                Close(Ended, 12000),
            ],
            o => EndedAtLeast(o, 1), LimitSeconds: 150),

        // The same with the interrupt that also cancels the waiting messages (stream-mode.md SM-5.10): the
        // waiting message told cancelled, the interrupt's answer listing it, and no turn of its own after.
        new("cancel-waiting", "a running turn ended by the host with the waiting messages cancelled, while a second message waits", [], "allow",
            [
                Say("Run this command with the Bash tool: ping -n 25 127.0.0.1\nAfter it finishes, reply with exactly: finished"),
                Say("Reply with exactly: waiting one", line => line.Has(StreamKind.Started), 5000, "a second message, while the turn runs"),
                new(Calls, 5000, ClaudeCodeStream.InterruptAndCancelLine("host-1"), "an interrupt that cancels the waiting messages, while the message waits"),
                Close(Ended, 12000),
            ],
            o => EndedAtLeast(o, 1), LimitSeconds: 150),

        // A message the folder's own UserPromptSubmit hook blocks, as a project's may: what Claude Code tells of a
        // message it never gives to the model (its state word, an end line or none), and that the next message runs.
        // The hook is the folder's, written by the probe and deleted with it; it blocks only a message with the
        // probe's own word. The third message is written six seconds after the first state line that follows the
        // first end, whatever the blocked one brought.
        new("prompt-blocked", "a message that the folder's UserPromptSubmit hook blocks, between two that run", [], "allow",
            [
                Say("Reply with exactly: before"),
                Say("Reply with exactly: probe-blocked-word", Ended, 200, "a message the folder's hook blocks"),
                Say("Reply with exactly: after", line => line.Has(StreamKind.Lifecycle), 6000, "a message after it"),
                Close(Ended, 20000),
            ],
            o => EndedAtLeast(o, 2), LimitSeconds: 120,
            Files:
            [
                (Path.Combine(".claude", "prompt-check.ps1"), "$said = [Console]::In.ReadToEnd()\nif ($said -match 'probe-blocked-word') { '{\"decision\":\"block\",\"reason\":\"The folder of the probe blocks this message.\"}' }\n"),
                (Path.Combine(".claude", "settings.json"), "{\"hooks\":{\"UserPromptSubmit\":[{\"hooks\":[{\"type\":\"command\",\"command\":\"powershell.exe -NoProfile -ExecutionPolicy Bypass -File .claude/prompt-check.ps1\",\"timeout\":30}]}]}}\n"),
            ]),

        // A command in the background that ends while the turn still runs: how its notice comes back inside the turn.
        new("background-mid-turn", "a command in the background that ends while the turn still runs", [], "allow",
            [
                Say("Do these two steps in order. First, use the Bash tool with run_in_background set to true to run the command: ping -n 4 127.0.0.1. Do not wait for it. Second, use the Bash tool, not in the background, to run the command: ping -n 14 127.0.0.1. After the second command finishes, reply with exactly: both ran"),
                Close(Ended, 15000),
            ],
            o => EndedAtLeast(o, 1), LimitSeconds: 180),

        new("mode", "the permission mode set by the host", [], "deny",
            [
                new(null, 0, ClaudeCodeStream.ModeLine("host-2", "acceptEdits"), "the permission mode set to acceptEdits"),
                Say("Use the Write tool to create a file named probe-mode.txt in the current folder with the content hi. Then reply with exactly: written", line => line.Has(StreamKind.Control), 200),
                Close(Ended),
            ],
            o => EndedAtLeast(o, 1)),

        new("compact", "the conversation compacted by its slash command", [], "allow",
            [
                Say("Remember this word for later: mango. Reply with exactly: noted"),
                Say("/compact", Ended, 200, "the slash command /compact"),
                Say("Which word did I ask you to remember? Reply with that word alone.", Ended, 300, "a message after the compaction"),
                Close(Ended),
            ],
            o => EndedAtLeast(o, 3), LimitSeconds: 150),

        new("clear", "the conversation emptied by its slash command", [], "allow",
            [
                Say("Reply with exactly: before"),
                Say("/clear", Ended, 200, "the slash command /clear"),
                Say("Reply with exactly: after", Ended, 300, "a message after it"),
                Close(Ended),
            ],
            o => EndedAtLeast(o, 3), LimitSeconds: 120),

        ClearHook,

        new("model", "a slash command that answers with one line", [], "allow",
            [Say("/model haiku", what: "the slash command /model with a name"), Say("Reply with exactly: ok", Ended, 200), Close(Ended)],
            o => EndedAtLeast(o, 2)),

        new("worker", "work handed to a subagent, and the turn Claude Code starts by itself for its hand-back", [], "allow",
            [Say("Use the Agent tool to start a general-purpose subagent whose whole task is to reply with exactly: from the worker. Then reply with exactly: handed over"), Close(Ended, 25000)],
            o => EndedAtLeast(o, 1), LimitSeconds: 150),

        // The same work handed to a subagent that runs in the background, so that the first turn ends while it works
        // and Claude Code starts a turn by itself for its hand-back (worker's subagent runs in the foreground since
        // Claude Code 2.1.33x, and its recording is from before the ids).
        new("worker-background", "work handed to a subagent in the background, and the turn Claude Code starts by itself for its hand-back", [], "allow",
            [Say("Use the Agent tool with run_in_background set to true to start a general-purpose subagent whose whole task is to reply with exactly: from the worker. Do not wait for it. Then reply with exactly: handed over"), Close(Ended, 45000)],
            o => EndedAtLeast(o, 1), LimitSeconds: 180),

        new("background", "a command run in the background", [], "allow",
            [Say("Use the Bash tool with run_in_background set to true to run the command: ping -n 6 127.0.0.1. Do not wait for it. Then reply with exactly: started"), Close(Ended, 15000)],
            o => EndedAtLeast(o, 1), LimitSeconds: 120),

        new("failure", "a turn that fails: a model that does not exist", ["--model", "no-such-model-of-the-probe"], "allow",
            [Say("Reply with exactly: ok"), Close(Ended)], _ => [], LimitSeconds: 60),

        // A slash command that runs the model: a custom command of the folder's own (stream-mode.md 13: how its own
        // line comes back, and how its replies are told from a command's print).
        new("custom-command", "a custom command of the folder's, which runs the model, then a message", [], "allow",
            [
                Say("/probe-greet", what: "the custom command /probe-greet"),
                Say("Reply with exactly: ok", Ended, 300, "a message after it"),
                Close(Ended),
            ],
            o => EndedAtLeast(o, 2),
            Files: [(Path.Combine(".claude", "commands", "probe-greet.md"), "Reply with exactly: greeted\n")]),

        // What the window's lists of the model and the effort are made from (stream-mode.md SM-5.5): the first
        // request's answer, then each value sent as its slash command, which the stream runs as a message.
        new("choices", "the first request's models and efforts, then /model and /effort with a value, then a message", [], "allow",
            [
                new(null, 0, ClaudeCodeStream.InitializeLine("host-0"), "the first request"),
                Say("/model haiku", line => line.Has(StreamKind.Control), 300, "the slash command /model with a name"),
                Say("/effort low", Ended, 300, "the slash command /effort with a level"),
                Say("Reply with exactly: ok", Ended, 300, "a message after them"),
                Close(Ended),
            ],
            o => EndedAtLeast(o, 3), LimitSeconds: 120),

        // What a tool printed (stream-mode.md SM-4.11): two commands whose output is the case's own, so that the
        // fixture keeps what they gave back.
        new("tool-output", "what two commands printed: twelve lines, and nothing", [], "allow",
            [Say(ToolOutputMessage), Close(Ended)], o => EndedAtLeast(o, 1), KeepsOutput: true),

        // Plan approval (stream-mode.md SM-7.7): the mode set to plan, a plan shown with the plan tool and approved
        // with manual approval, then carried out.
        new("plan", "a plan shown for approval, approved with manual approval, and carried out", [], "plan-manual",
            PlanSteps("host-3"), o => EndedAtLeast(o, 1), LimitSeconds: 150),
    ];

    /// <summary>From the status note that says compacting to the note of the boundary.</summary>
    private static long CompactionMs(Outcome outcome)
    {
        var from = outcome.Lines.FirstOrDefault(entry => entry.Line.Status == "compacting").Ms;
        var to = outcome.Lines.FirstOrDefault(entry => entry.Line.Parts.Any(part => part.Kind == StreamKind.Note && part.Text == "compact_boundary")).Ms;
        return to - from;
    }

    private static string Listed(Outcome outcome, string command) => outcome.Commands.Contains(command) ? "yes" : "no";

    private static long StartedMs(Outcome outcome) => outcome.Lines.FirstOrDefault(entry => entry.Line.Has(StreamKind.Started)).Ms;

    private static long UserTextMs(Outcome outcome) =>
        outcome.Lines.FirstOrDefault(entry => entry.Line.Has(StreamKind.Message)).Ms;

    /// <summary>A reply's pieces in numbers: how many, how much text, when the first and the last came, the longest wait between two, and the pace.</summary>
    private static string Pieces(Outcome outcome)
    {
        var pieces = outcome.Lines
            .Select(entry => (entry.Ms, Characters: entry.Line.Parts.Where(part => part.Kind == StreamKind.Delta).Sum(part => part.Text.Length)))
            .Where(piece => piece.Characters > 0)
            .ToList();
        if (pieces.Count < 2)
        {
            return $"pieces with text: {pieces.Count}";
        }

        long longest = 0;
        for (var i = 1; i < pieces.Count; i++)
        {
            longest = Math.Max(longest, pieces[i].Ms - pieces[i - 1].Ms);
        }

        var characters = pieces.Sum(piece => piece.Characters);
        var span = pieces[^1].Ms - pieces[0].Ms;
        var whole = outcome.Lines.FirstOrDefault(entry => entry.Line.Has(StreamKind.Text)).Ms;
        return $"pieces with text: {pieces.Count}, {characters} characters in all; the first {pieces[0].Ms} ms after the start, the last at {pieces[^1].Ms} ms; "
            + $"the longest wait between two pieces {longest} ms; {(span > 0 ? characters * 1000 / span : 0)} characters a second while it was written; the whole message's line at {whole} ms";
    }

    /// <summary>
    /// The sessions a case saved are taken out of Claude Code's store again. Each is the probe's own: the session of
    /// a folder under the temporary folder that this run made, found by the id its start line gave and by nothing else.
    /// </summary>
    private static void Forget(string folder, List<string> sessions)
    {
        if (sessions.Count == 0)
        {
            return;
        }

        var environment = new Dictionary<string, string>();
        if (Environment.GetEnvironmentVariable(ConfigFolderVariable) is { Length: > 0 } configured)
        {
            environment[ConfigFolderVariable] = configured;
        }

        var removed = 0;
        foreach (var projects in ClaudeCodeTranscript.ProjectsFolders(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), environment, null))
        {
            var project = Path.Combine(projects, ClaudeCodeTranscript.ProjectFolderName(folder));
            if (!Directory.Exists(project))
            {
                continue;
            }

            foreach (var session in sessions.Distinct())
            {
                // The id comes from Claude Code's output: only one that names a session file of this store is acted on,
                // for the file and for the folder beside it alike (an id of ".." or with a separator would otherwise
                // delete a folder elsewhere).
                var file = Path.Combine(project, session + ClaudeCodeTranscript.SessionFileExtension);
                if (!ClaudeCodeTranscript.IsSessionFile(file, [projects]))
                {
                    continue;
                }

                if (File.Exists(file))
                {
                    File.Delete(file);
                    removed++;
                }

                // What Claude Code keeps beside a session under its id (a subagent's lines, large results).
                var beside = Path.Combine(project, session);
                if (Directory.Exists(beside))
                {
                    Directory.Delete(beside, recursive: true);
                }
            }

            if (!Directory.EnumerateFileSystemEntries(project).Any())
            {
                Directory.Delete(project);
            }
        }

        Console.WriteLine($"  the probe's own saved sessions were taken out of Claude Code's store again: {removed} of {sessions.Distinct().Count()}");
    }

    /// <summary>The variable that names Claude Code's configuration folder when the user moved it.</summary>
    private const string ConfigFolderVariable = "CLAUDE_CONFIG_DIR";

    public static int Run(string[] args)
    {
        string? only = null, shapeFile = null, keep = null, recordFolder = null;
        var model = "haiku";
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--only" when i + 1 < args.Length: only = args[++i]; break;
                case "--shape" when i + 1 < args.Length: shapeFile = args[++i]; break;
                case "--keep" when i + 1 < args.Length: keep = args[++i]; break;
                case "--model" when i + 1 < args.Length: model = args[++i]; break;
                case "--record" when i + 1 < args.Length: recordFolder = args[++i]; break;
                default:
                    Console.Error.WriteLine("Usage: probe stream [--only <case>] [--shape <file>] [--keep <folder>] [--model <name>]");
                    Console.Error.WriteLine("       probe stream --record <fixtures folder> [--only <case>] [--model <name>]");
                    Console.Error.WriteLine("Cases: " + string.Join(", ", Cases.Select(c => c.Name)));
                    Console.Error.WriteLine("Recorded cases: " + string.Join(", ", Recordings.Select(c => c.Name)));
                    return 2;
            }
        }

        var claude = ClaudeCodeProgram.Find(null);
        if (claude is null)
        {
            Console.Error.WriteLine("Claude Code was not found.");
            return 2;
        }

        var work = Path.Combine(Path.GetTempPath(), "axkit-stream-probe-" + Environment.ProcessId);
        Directory.CreateDirectory(work);
        var shapes = new SortedDictionary<string, SortedSet<string>>(StringComparer.Ordinal);
        var blocks = new SortedDictionary<string, SortedSet<string>>(StringComparer.Ordinal);
        var asked = new SortedDictionary<string, SortedSet<string>>(StringComparer.Ordinal);
        var version = string.Empty;
        var failed = new List<string>();
        var refused = new List<string>();
        var notKept = new SortedSet<string>(StringComparer.Ordinal);
        try
        {
            // The stand-in permission tool is this program: its path goes into a file of the work folder only.
            var relayConfig = Path.Combine(work, "relay.json");
            var config = Path.Combine(work, "mcp.json");
            File.WriteAllText(config, JsonSerializer.Serialize(new Dictionary<string, object>
            {
                ["mcpServers"] = new Dictionary<string, object>
                {
                    ["axprobe"] = new Dictionary<string, object> { ["command"] = Environment.ProcessPath!, ["args"] = new[] { "permission-tool" } },
                },
            }));

            // A case that takes over half an hour (ToolTimeoutMs or the mode wait-long) is played only when named.
            foreach (var first in (recordFolder is null ? Cases : Recordings).Where(c => only is null ? c.Permission != "wait-long" && c.Relay != "allow-late" && c.Control != "allow-late" : c.Name == only))
            {
                var folder = Path.Combine(work, first.Name);
                Directory.CreateDirectory(folder);
                var sessions = new List<string>();
                // A case, and then the process it asks for after it, in the same folder.
                for (var c = first; c is not null;)
                {
                    Console.WriteLine($"== {c.Name}: {c.What}");
                    // A case's own model option (the one that does not exist) goes last, so that it wins. A recording
                    // is played with what the window will start Claude Code with: each message sent back when it is
                    // taken, and the permission tool for every question.
                    // A case of the relay is given the relay's own configuration, as a window will write it.
                    if (c.Relay.Length > 0)
                    {
                        File.WriteAllText(relayConfig, AskRelay.ConfigText(Environment.ProcessPath!));
                    }

                    // A case that gives the stand-in's server a timeout of its own gets a configuration of its own.
                    var toolConfig = config;
                    if (c.ToolTimeoutMs > 0)
                    {
                        toolConfig = Path.Combine(work, "mcp-timeout.json");
                        File.WriteAllText(toolConfig, JsonSerializer.Serialize(new Dictionary<string, object>
                        {
                            ["mcpServers"] = new Dictionary<string, object>
                            {
                                ["axprobe"] = new Dictionary<string, object> { ["command"] = Environment.ProcessPath!, ["args"] = new[] { "permission-tool" }, ["timeout"] = c.ToolTimeoutMs },
                            },
                        }));
                    }

                    foreach (var (path, text) in c.Files ?? [])
                    {
                        var file = Path.Combine(folder, path);
                        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                        File.WriteAllText(file, text);
                    }

                    string[] options = recordFolder is null
                        ? [.. ClaudeCodeStream.Options, .. c.Keeps ? Array.Empty<string>() : [ClaudeCodeStream.NoSessionOption], ClaudeCodeProgram.StrictMcpConfigOption, "--mcp-config", c.Relay.Length > 0 ? relayConfig : toolConfig, "--model", model, .. c.Options]
                        : [.. ClaudeCodeStream.Options, ClaudeCodeStream.ReplayOption, ClaudeCodeStream.NoSessionOption, ClaudeCodeProgram.StrictMcpConfigOption, "--mcp-config", config, "--model", model, .. c.Control.Length > 0 ? ControlAsking : Asking, .. c.Options];
                    var record = recordFolder is null ? null : new List<(long Ms, string Kind, string Text)>();
                    var outcome = Play(claude, options, c, folder, shapes, blocks, asked, keep, record);
                    if (record is not null && !outcome.TimedOut
                        && !StreamFixtureMaker.Write(recordFolder!, c.Name, outcome.Lines.Select(entry => entry.Line.Version).FirstOrDefault(v => v.Length > 0) ?? version, record, outcome.ToolLog, outcome.StartedUtcTicks, folder, c.Control.Length > 0 ? c.Control : c.Permission, outcome.ExitCode, notKept, c.KeepsOutput))
                    {
                        refused.Add(c.Name);
                    }

                    version = outcome.Lines.Select(entry => entry.Line.Version).FirstOrDefault(v => v.Length > 0) ?? version;
                    if (c.Keeps && outcome.Session.Length > 0)
                    {
                        sessions.Add(outcome.Session);
                    }

                    var problems = outcome.TimedOut ? new List<string> { $"no end within {c.LimitSeconds} s; the process was ended" } : c.Problems(outcome).ToList();
                    foreach (var finding in c.Findings?.Invoke(outcome) ?? [])
                    {
                        Console.WriteLine("  found: " + finding);
                    }

                    if (problems.Count == 0)
                    {
                        Console.WriteLine("  passed");
                    }
                    else
                    {
                        if (!failed.Contains(first.Name))
                        {
                            failed.Add(first.Name);
                        }

                        foreach (var problem in problems)
                        {
                            Console.WriteLine("  FAILED: " + problem);
                        }
                    }

                    c = problems.Count == 0 && c.Next is not null ? c.Next(outcome) : null;
                }

                Forget(folder, sessions);
            }
        }
        finally
        {
            try
            {
                Directory.Delete(work, recursive: true);
            }
            catch (IOException)
            {
                // A process of a case may still hold a file for a moment: the folder is under the temporary folder.
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        if (shapeFile is not null && only is null)
        {
            File.WriteAllText(shapeFile, ShapeText(version, shapes, blocks, asked));
            Console.WriteLine($"The shape of {shapes.Count} kinds of line is written to {Path.GetFileName(shapeFile)}.");
        }

        if (notKept.Count > 0)
        {
            // Names of keys, never a value: what a fixture leaves out, so that a field the model needs is added by name.
            Console.WriteLine("Keys the fixtures do not keep: " + string.Join(", ", notKept));
        }

        if (refused.Count > 0)
        {
            // The whitelist's own check found something personal left in a fixture and deleted it: record again.
            Console.WriteLine($"Claude Code {version}: fixtures refused: {string.Join(", ", refused)}.");
            return 4;
        }

        Console.WriteLine(failed.Count == 0
            ? $"Claude Code {version}: every case of the stream passed."
            : $"Claude Code {version}: FAILED: {string.Join(", ", failed)}.");
        return failed.Count == 0 ? 0 : 1;
    }

    /// <param name="record">For a recording: every line read (<c>out</c>) and every line written (<c>in</c>, empty for standard input closed) is added with its time, as it is, for the fixture's maker to reduce. Never written to a file here.</param>
    private static Outcome Play(string claude, string[] options, Case c, string folder,
        SortedDictionary<string, SortedSet<string>> shapes, SortedDictionary<string, SortedSet<string>> blocks, SortedDictionary<string, SortedSet<string>> asked, string? keep,
        List<(long Ms, string Kind, string Text)>? record = null)
    {
        var line = ClaudeCodeProgram.LineFor(claude, options);
        if (line.Refusal is not null)
        {
            Console.WriteLine("  cannot start: " + line.Refusal);
            return new Outcome([], [], -1, folder, true);
        }

        var log = Path.Combine(folder, "permission-tool.log");
        var start = new ProcessStartInfo(line.FileName, line.Arguments)
        {
            WorkingDirectory = folder,
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        // The environment axChatCloud's launcher gives every Claude Code (docs/axChatCloud/SPEC.md FR-1.3: none of
        // this process's CLAUDE variables but the configuration folder, no inherited pipe of questions), so that
        // what the probe measures is what a window starts, also when the probe runs inside a Claude Code session.
        // Then the probe's own variables.
        start.Environment.Clear();
        foreach (var (name, value) in AxChatCloud.Core.Pty.ClaudeLauncher.BuildEnvironment())
        {
            start.Environment[name] = value;
        }

        start.Environment[PermissionVariable] = c.Permission;
        start.Environment[LogVariable] = log;
        // A case of the relay: the pipe's name goes into Claude Code's environment, which the relay it starts
        // inherits, and the probe plays the window's end, or nobody does.
        var throughRelay = new List<string>();
        if (c.Relay.Length > 0)
        {
            var pipeName = AskRelay.NewPipeName(System.Security.Principal.WindowsIdentity.GetCurrent().User?.Value ?? "probe");
            start.Environment[AskRelay.Variable] = pipeName;
            if (c.Relay != "gone")
            {
                PlayWindow(pipeName, c.Relay, throughRelay);
            }
        }

        var startedUtcTicks = DateTime.UtcNow.Ticks;
        var clock = Stopwatch.StartNew();
        // Outside call, process, Claude Code: the non-interactive stream of the installed program, for a measurement.
        using var process = Process.Start(start)!;
        var errors = process.StandardError.ReadToEndAsync();
        var input = new StreamWriter(process.StandardInput.BaseStream, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };
        var gate = new object();
        var pending = new Queue<Step>(c.Steps);
        var raw = new List<string>();
        var lines = new List<(long Ms, StreamLine Line)>();
        var controlAsked = new List<string>();
        var controlFound = new List<string>();
        var questionIds = new List<string>();
        var questionMs = -1L;
        var rawKinds = new List<(long Ms, string Kind)>();

        void Write(Step step)
        {
            void Now()
            {
                lock (gate)
                {
                    try
                    {
                        if (step.Line is null)
                        {
                            input.Close();
                        }
                        else
                        {
                            input.WriteLine(step.Line);
                        }

                        record?.Add((clock.ElapsedMilliseconds, "in", step.Line ?? string.Empty));
                        Console.WriteLine($"  {clock.ElapsedMilliseconds,6} ms  > {step.What}");
                    }
                    catch (IOException)
                    {
                        Console.WriteLine($"  {clock.ElapsedMilliseconds,6} ms  > {step.What}: the process no longer reads");
                    }
                    catch (ObjectDisposedException)
                    {
                    }
                }
            }

            if (step.DelayMs > 0)
            {
                _ = Task.Delay(step.DelayMs).ContinueWith(_ => Now(), TaskScheduler.Default);
            }
            else
            {
                Now();
            }
        }

        while (pending.Count > 0 && pending.Peek().When is null)
        {
            Write(pending.Dequeue());
        }

        var timedOut = false;
        var reading = process.StandardOutput.ReadLineAsync();
        while (true)
        {
            if (!reading.Wait(1000))
            {
                if (clock.Elapsed.TotalSeconds > c.LimitSeconds)
                {
                    timedOut = true;
                    try
                    {
                        process.Kill(entireProcessTree: true);
                    }
                    catch (InvalidOperationException)
                    {
                    }

                    break;
                }

                continue;
            }

            var text = reading.Result;
            if (text is null)
            {
                break;
            }

            raw.Add(text);
            if (record is not null)
            {
                // The host's lines are added on another thread, under the same lock.
                lock (gate)
                {
                    record.Add((clock.ElapsedMilliseconds, "out", text));
                }
            }

            // A permission question of Claude Code's on the stream itself: answered at once, as the case says.
            if (c.Control.Length > 0 && ControlReply(text, c.Control, out var askedTool, out var held, out var questionId) is { } reply)
            {
                controlAsked.Add(askedTool);
                controlFound.Add(held);
                questionIds.Add(questionId);
                if (questionMs < 0)
                {
                    questionMs = clock.ElapsedMilliseconds;
                }

                void AnswerNow()
                {
                    lock (gate)
                    {
                        try
                        {
                            input.WriteLine(reply);
                            // A recording keeps it as the answer of an ask, never as a line the stand-in waits for.
                            record?.Add((clock.ElapsedMilliseconds, StreamFixtureMaker.AnsweredKind, reply));
                            Console.WriteLine($"  {clock.ElapsedMilliseconds,6} ms  > the answer to Claude Code's question on the stream about {askedTool}");
                        }
                        catch (IOException)
                        {
                            Console.WriteLine($"  {clock.ElapsedMilliseconds,6} ms  > the answer to Claude Code's question on the stream: the process no longer reads");
                        }
                        catch (ObjectDisposedException)
                        {
                        }
                    }
                }

                // The case control-wait-long holds its yes past the thirty minutes a permission tool's call is given.
                if (c.Control == "allow-late")
                {
                    _ = Task.Delay(LongWaitMs).ContinueWith(_ => AnswerNow(), TaskScheduler.Default);
                }
                else if (c.Control == "interrupt" && controlAsked.Count == 1)
                {
                    // The case control-interrupt: the first question is left unanswered, the turn interrupted at
                    // once, and the yes to the old question written InterruptLateMs later.
                    lock (gate)
                    {
                        try
                        {
                            input.WriteLine(ClaudeCodeStream.InterruptLine("probe-interrupt"));
                            Console.WriteLine($"  {clock.ElapsedMilliseconds,6} ms  > an interrupt, the question unanswered");
                        }
                        catch (IOException)
                        {
                        }
                    }

                    _ = Task.Delay(InterruptLateMs).ContinueWith(_ => AnswerNow(), TaskScheduler.Default);
                }
                else
                {
                    AnswerNow();
                }
            }

            if (c.Control.Length > 0)
            {
                rawKinds.Add((clock.ElapsedMilliseconds, RawKind(text, questionIds)));
            }

            var read = ClaudeCodeStream.Read(text);
            lines.Add((clock.ElapsedMilliseconds, read));
            if (ClaudeCodeStream.ShapeOf(text) is { } shape)
            {
                Add(shapes, shape.Name, shape.Keys);
                foreach (var (kind, keys) in shape.Blocks)
                {
                    Add(blocks, kind, keys);
                }
            }

            // A reply's pieces are counted, not listed: there are many.
            if (!read.Has(StreamKind.Delta))
            {
                Console.WriteLine($"  {clock.ElapsedMilliseconds,6} ms  {Words(read)}");
            }

            if (pending.Count > 0 && pending.Peek().When is { } when && when(read))
            {
                Write(pending.Dequeue());
            }

            reading = process.StandardOutput.ReadLineAsync();
        }

        process.WaitForExit(15000);
        var said = errors.Wait(5000) ? errors.Result : string.Empty;
        var code = process.HasExited ? process.ExitCode : -1;
        Console.WriteLine($"  exit code {code} after {clock.ElapsedMilliseconds} ms" + (said.Length > 0 ? $"; {said.Length} characters on standard error" : string.Empty));

        var tools = new List<string>();
        if (File.Exists(log))
        {
            foreach (var entry in File.ReadAllLines(log))
            {
                // "tool<TAB>key,key<TAB>key,key": written by the permission tool below: the tool, its input's keys, the question's own keys.
                var parts = entry.Split('\t');
                tools.Add(parts[0]);
                Add(asked, parts[0], parts.Length > 1 ? parts[1].Split(',', StringSplitOptions.RemoveEmptyEntries) : []);
                if (parts.Length > 2)
                {
                    Add(asked, "(the question itself)", parts[2].Split(',', StringSplitOptions.RemoveEmptyEntries));
                }
            }

            Console.WriteLine("  the permission tool was asked about: " + string.Join(", ", tools));
            if (asked.TryGetValue("(the question itself)", out var own))
            {
                Console.WriteLine("  the question itself came with the keys: " + string.Join(", ", own));
            }
        }

        lock (throughRelay)
        {
            if (throughRelay.Count > 0)
            {
                tools.AddRange(throughRelay);
                Console.WriteLine("  the window's stand-in was asked through the relay about: " + string.Join(", ", throughRelay));
            }
        }

        if (keep is not null)
        {
            Directory.CreateDirectory(keep);
            File.WriteAllLines(Path.Combine(keep, c.Name + ".jsonl"), raw);
        }

        if (controlAsked.Count > 0)
        {
            tools.AddRange(controlAsked);
            Console.WriteLine("  Claude Code asked on the stream itself about: " + string.Join(", ", controlAsked));
        }

        return new Outcome(lines, tools, code, folder, timedOut) { StartedUtcTicks = startedUtcTicks, ToolLog = log, ControlFound = controlFound, QuestionMs = questionMs, RawKinds = rawKinds };
    }

    /// <summary>
    /// The window's end of the relay's pipe, played by the probe on a thread of its own: each question is read as
    /// one frame, its tool noted by name, and answered as the case says, with the words a window will answer with.
    /// The pipe is open to this Windows account alone. The thread ends with the probe.
    /// </summary>
    private static void PlayWindow(string pipeName, string answerWith, List<string> asked)
    {
        var window = new Thread(() =>
        {
            try
            {
                while (true)
                {
                    using var server = new System.IO.Pipes.NamedPipeServerStream(pipeName, System.IO.Pipes.PipeDirection.InOut, 1, System.IO.Pipes.PipeTransmissionMode.Byte, System.IO.Pipes.PipeOptions.CurrentUserOnly);
                    server.WaitForConnection();
                    if (AxChatCloud.Core.Hooks.HookFrame.Read(server, out _) is not { } question)
                    {
                        continue;
                    }

                    using var document = JsonDocument.Parse(question);
                    var root = document.RootElement;
                    lock (asked)
                    {
                        asked.Add(root.TryGetProperty("tool_name", out var named) ? named.GetString() ?? string.Empty : string.Empty);
                    }

                    if (answerWith == "allow-late")
                    {
                        // The case relay-wait-long: the user takes longer than Claude Code's idle limit of a tool call.
                        Thread.Sleep(LongWaitMs);
                    }

                    var answer = answerWith == "deny-why" ? ClaudeCodeStream.DenyAnswer(ClaudeCodeStream.RefusedWithWords(RefusedWhy))
                        : answerWith == "deny" || !root.TryGetProperty("input", out var input)
                        ? ClaudeCodeStream.DenyAnswer(ClaudeCodeStream.RefusedWords)
                        : ClaudeCodeStream.AllowAnswer(input);
                    AxChatCloud.Core.Hooks.HookFrame.Write(server, Encoding.UTF8.GetBytes(answer));
                    server.WaitForPipeDrain();
                }
            }
            catch (Exception ex) when (ex is IOException or JsonException or ObjectDisposedException or InvalidOperationException)
            {
                // The case is over, or a frame was not one: the stand-in has nothing more to answer.
            }
        })
        {
            IsBackground = true,
            Name = "probe window stand-in",
        };
        window.Start();
    }

    /// <summary>A line in kinds and names: never a text.</summary>
    private static string Words(StreamLine line)
    {
        var parts = line.Parts.Select(part => part.Kind switch
        {
            StreamKind.ToolCall => "ToolCall " + part.Tool,
            StreamKind.ToolResult => part.Error ? "ToolResult, an error" : "ToolResult",
            StreamKind.Note => "Note " + part.Text,
            StreamKind.Unknown => "Unknown " + part.Text,
            StreamKind.Control => (part.Error ? "Control, refused" : "Control, done")
                + (line.StillQueued.Count + line.Cancelled.Count > 0 ? $", messages still waiting {line.StillQueued.Count}, cancelled {line.Cancelled.Count}" : string.Empty),
            StreamKind.Ended => $"Ended, {(line.Failed ? "failed" : "well")}, Claude Code's word: {line.Terminal}, turns {line.Turns}, denials {line.Denials}, waiting {line.Queued}, messages answered {line.Answered.Count}",
            StreamKind.Started => $"Started, Claude Code {line.Version}, mode {line.Mode}, message states told: {(line.MessageStates ? "yes" : "no")}",
            StreamKind.Text => $"Text, {part.Text.Length} characters",
            // A message's state, in Claude Code's own word for it (stream-mode.md SM-5.10); never its id.
            StreamKind.Lifecycle => $"Lifecycle, {part.Text}" + (part.State == MessageState.Unknown ? " (a state not known)" : string.Empty) + (part.Idle ? ", idle" : string.Empty),
            StreamKind.Message => "Message" + (line.Origin == MessageOrigin.None ? string.Empty : ", origin " + line.Origin),
            _ => part.Kind.ToString(),
        });
        var text = string.Join("; ", parts);
        return (text.Length == 0 ? "nothing known" : text) + (line.FromWorker ? " (a subagent's)" : string.Empty);
    }

    private static string Notes(Outcome outcome)
    {
        var notes = outcome.Parts.Where(part => part.Kind is StreamKind.Note or StreamKind.Unknown).Select(part => part.Text).Distinct().Order(StringComparer.Ordinal).ToList();
        return notes.Count == 0 ? "none" : string.Join(", ", notes);
    }

    /// <summary>Whether parts of these kinds come in this order, other parts between them allowed.</summary>
    private static bool InOrder(Outcome outcome, params StreamKind[] kinds)
    {
        var next = 0;
        foreach (var part in outcome.Parts)
        {
            if (next < kinds.Length && part.Kind == kinds[next])
            {
                next++;
            }
        }

        return next == kinds.Length;
    }

    private static long SecondTurnMs(Outcome outcome)
    {
        var ends = outcome.Lines.Where(entry => entry.Line.Has(StreamKind.Ended)).Select(entry => entry.Ms).ToList();
        return ends.Count == 2 ? ends[1] - ends[0] : 0;
    }

    private static long InterruptMs(Outcome outcome)
    {
        var control = outcome.Lines.FirstOrDefault(entry => entry.Line.Has(StreamKind.Control)).Ms;
        var end = outcome.Lines.FirstOrDefault(entry => entry.Line.Has(StreamKind.Ended)).Ms;
        return end - control;
    }

    private static void Add(SortedDictionary<string, SortedSet<string>> into, string name, IEnumerable<string> keys)
    {
        if (!into.TryGetValue(name, out var set))
        {
            into[name] = set = new SortedSet<string>(StringComparer.Ordinal);
        }

        set.UnionWith(keys);
    }

    /// <summary>The shape file: for each kind of line its keys, for each kind of block its keys, for each tool the permission tool was asked about the keys of its input. One entry a line, so that a new Claude Code version shows as a short diff.</summary>
    private static string ShapeText(string version, SortedDictionary<string, SortedSet<string>> shapes, SortedDictionary<string, SortedSet<string>> blocks, SortedDictionary<string, SortedSet<string>> asked)
    {
        static string Section(SortedDictionary<string, SortedSet<string>> entries) =>
            string.Join(",\n", entries.Select(entry => $"    {JsonSerializer.Serialize(entry.Key)}: {JsonSerializer.Serialize(entry.Value)}"));

        return "{\n"
            + "  \"format\": \"axkit-stream-shape 1\",\n"
            + "  \"note\": \"Written by tools/ClaudeProbe stream --shape, never by hand: the keys of every kind of line Claude Code's non-interactive stream gave in the probe's cases, with no value. A key that comes only now and then (thinking) may be in one run and not the next: the cases' own expectations, not this file, say whether the stream still works.\",\n"
            + $"  \"claudeCode\": {JsonSerializer.Serialize(version)},\n"
            + "  \"lines\": {\n" + Section(shapes) + "\n  },\n"
            + "  \"blocks\": {\n" + Section(blocks) + "\n  },\n"
            + "  \"askedOfThePermissionTool\": {\n" + Section(asked) + "\n  }\n"
            + "}\n";
    }

    // ---- the stand-in permission tool: probe permission-tool ----

    /// <summary>A server of one MCP tool over standard input and output (JSON-RPC, one object a line), which answers a permission question as the environment says and writes what it was asked about, without a value, to the log.</summary>
    public static int PermissionTool()
    {
        var mode = Environment.GetEnvironmentVariable(PermissionVariable) ?? string.Empty;
        var log = Environment.GetEnvironmentVariable(LogVariable);
        var output = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };
        using var input = new StreamReader(Console.OpenStandardInput(), new UTF8Encoding(false));
        while (input.ReadLine() is { } line)
        {
            if (line.Trim().Length == 0)
            {
                continue;
            }

            JsonDocument document;
            try
            {
                document = JsonDocument.Parse(line);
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

                var method = root.TryGetProperty("method", out var named) ? named.GetString() : null;
                var idText = id.GetRawText();
                switch (method)
                {
                    case "initialize":
                        var protocol = root.TryGetProperty("params", out var asked) && asked.TryGetProperty("protocolVersion", out var wanted) ? wanted.GetRawText() : "\"2024-11-05\"";
                        output.WriteLine($"{{\"jsonrpc\":\"2.0\",\"id\":{idText},\"result\":{{\"protocolVersion\":{protocol},\"capabilities\":{{\"tools\":{{}}}},\"serverInfo\":{{\"name\":\"axprobe\",\"version\":\"1\"}}}}}}");
                        break;
                    case "tools/list":
                        output.WriteLine($"{{\"jsonrpc\":\"2.0\",\"id\":{idText},\"result\":{{\"tools\":[{{\"name\":\"approve\",\"description\":\"Answers a permission question.\",\"inputSchema\":{{\"type\":\"object\",\"properties\":{{\"tool_name\":{{\"type\":\"string\"}},\"input\":{{\"type\":\"object\"}},\"tool_use_id\":{{\"type\":\"string\"}}}},\"required\":[\"tool_name\",\"input\"]}}}}]}}}}");
                        break;
                    case "tools/call":
                        var answer = Answer(root, mode, log);
                        output.WriteLine($"{{\"jsonrpc\":\"2.0\",\"id\":{idText},\"result\":{{\"content\":[{{\"type\":\"text\",\"text\":{JsonSerializer.Serialize(answer)}}}]}}}}");
                        break;
                    default:
                        output.WriteLine($"{{\"jsonrpc\":\"2.0\",\"id\":{idText},\"result\":{{}}}}");
                        break;
                }
            }
        }

        return 0;
    }

    /// <summary>How many times this run of the stand-in permission tool was asked about a plan (the case plan-keep sends the first back).</summary>
    private static int _plansAsked;

    /// <summary>How long the stand-in permission tool holds its answer in the case mode-while-asking.</summary>
    private const int WaitMs = 20000;

    /// <summary>How long it holds its answer in the cases wait-long: thirty-two minutes, past the thirty of Claude Code's idle limit for a tool call.</summary>
    private const int LongWaitMs = 32 * 60 * 1000;

    /// <summary>How long after its interrupt the case control-interrupt writes its yes to the question it left unanswered.</summary>
    private const int InterruptLateMs = 3000;

    private static string Held(int ms, string answer)
    {
        Thread.Sleep(ms);
        return answer;
    }

    /// <summary>
    /// What a case with a held answer found: when the permission tool was asked, when the first tool result came,
    /// in milliseconds from the start, and whether the file was made; for the case mode-while-asking also when the
    /// mode request (<paramref name="modeId"/>) was answered. Times and yes or no, never a text.
    /// </summary>
    private static IEnumerable<string> WaitingFindings(Outcome o, int heldMs, string file, string modeId)
    {
        var invariant = System.Globalization.CultureInfo.InvariantCulture;
        var askedAt = -1L;
        if (File.Exists(o.ToolLog))
        {
            foreach (var entry in File.ReadAllLines(o.ToolLog))
            {
                var parts = entry.Split('\t');
                if (parts.Length > 3 && parts[0] == "Write" && long.TryParse(parts[3], System.Globalization.NumberStyles.Integer, invariant, out var ticks))
                {
                    askedAt = (ticks - o.StartedUtcTicks) / TimeSpan.TicksPerMillisecond;
                    break;
                }
            }
        }

        var results = o.Lines.Where(entry => entry.Line.Parts.Any(part => part.Kind == StreamKind.ToolResult)).ToList();
        yield return $"the permission tool was asked about Write at {askedAt} ms and holds its no for {heldMs} ms";
        if (modeId.Length > 0)
        {
            var modeLines = o.Lines.Where(entry => entry.Line.Parts.Any(part => part.Kind == StreamKind.Control && part.Text == modeId)).ToList();
            var taken = modeLines.Any(entry => entry.Line.Parts.Any(part => part.Kind == StreamKind.Control && part.Text == modeId && !part.Error));
            yield return $"the mode request was {(taken ? "taken" : "refused")}, answered at {(modeLines.Count > 0 ? modeLines[0].Ms : -1)} ms";
        }

        if (results.Count == 0)
        {
            yield return "no tool result came";
        }
        else
        {
            var first = results[0];
            var error = first.Line.Parts.First(part => part.Kind == StreamKind.ToolResult).Error;
            var before = askedAt >= 0 && first.Ms < askedAt + heldMs;
            yield return $"the first tool result came at {first.Ms} ms, {(error ? "an error" : "no error")}, {(askedAt >= 0 ? (first.Ms - askedAt) / 1000 : -1)} s after the question: {(before ? "BEFORE the permission tool answered, so Claude Code settled the waiting question by itself" : "after the permission tool answered, so the question was held until its answer")}";
        }

        yield return $"the file was made: {(File.Exists(Path.Combine(o.Folder, file)) ? "yes" : "no")}; denials counted at the turn's end: {(o.Ends.Any() ? o.Ends.Last().Denials.ToString(invariant) : "no end")}; asked about: {(o.Asked.Count == 0 ? "nothing" : string.Join(", ", o.Asked))}";
        yield return "Claude Code's own notes seen: " + Notes(o);
    }

    private static string Answer(JsonElement call, string mode, string? log)
    {
        if (!call.TryGetProperty("params", out var parameters) || !parameters.TryGetProperty("arguments", out var arguments))
        {
            return ClaudeCodeStream.DenyAnswer("The probe did not understand the question.");
        }

        var tool = arguments.TryGetProperty("tool_name", out var named) ? named.GetString() ?? string.Empty : string.Empty;
        var hasInput = arguments.TryGetProperty("input", out var input) && input.ValueKind == JsonValueKind.Object;
        if (log is not null)
        {
            // The tool asked about, the keys of its input, and the keys of the question itself (does it bring suggestions?): names, no value.
            var keys = hasInput ? string.Join(",", input.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal)) : string.Empty;
            var own = string.Join(",", arguments.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal));
            // Then, for a recording alone: the time and the question as it came, on one line. The log is the case's
            // own, in its folder under the temporary folder, and goes with it; only the fixture's maker reads these two.
            File.AppendAllText(log, tool + "\t" + keys + "\t" + own + "\t" + DateTime.UtcNow.Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture) + "\t" + arguments.GetRawText().Replace("\r", string.Empty).Replace("\n", " ").Replace("\t", " ") + "\n");
        }

        if (!hasInput)
        {
            return ClaudeCodeStream.DenyAnswer("The probe was given no input.");
        }

        if (tool == ClaudeCodeStream.QuestionTool && FirstOptions(input) is { } chosen)
        {
            return chosen;
        }

        // A plan (SM-7.7): approved with the mode the case names, given in the answer; plan-keep sends the first plan
        // back with the user's words and approves the next with manual approval. Every other tool of a plan case: yes.
        if (mode.StartsWith("plan-", StringComparison.Ordinal))
        {
            if (tool != ClaudeCodeStream.PlanTool)
            {
                return ClaudeCodeStream.AllowAnswer(input);
            }

            if (mode == "plan-keep" && _plansAsked++ == 0)
            {
                return ClaudeCodeStream.DenyAnswer(ClaudeCodeStream.KeepPlanning(KeepPlanningWhy));
            }

            return ClaudeCodeStream.AllowWithMode(input, mode switch { "plan-auto" => "auto", "plan-edits" => "acceptEdits", _ => "default" });
        }

        return mode switch
        {
            "deny" => ClaudeCodeStream.DenyAnswer(ClaudeCodeStream.RefusedWords),
            // The case mode-while-asking: the no held back, as a user's answer is while they listen to the question.
            "wait-deny" => Held(WaitMs, ClaudeCodeStream.DenyAnswer(ClaudeCodeStream.RefusedWords)),
            // The cases wait-long: the no held past the idle limit of a tool call.
            "wait-long" => Held(LongWaitMs, ClaudeCodeStream.DenyAnswer(ClaudeCodeStream.RefusedWords)),
            // A yes for the rest of the session: a rule of the session's alone, written to no settings file.
            "always" => ClaudeCodeStream.AlwaysAnswer(input, tool),
            _ => ClaudeCodeStream.AllowAnswer(input),
        };
    }

    /// <summary>The answer to a question of Claude's own with the first option of each question, as a user who presses Enter on the list would choose; null for an input without questions.</summary>
    private static string? FirstOptions(JsonElement input)
    {
        if (!input.TryGetProperty("questions", out var questions) || questions.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        var answers = new Dictionary<string, string>();
        foreach (var question in questions.EnumerateArray())
        {
            var text = question.TryGetProperty("question", out var asked) ? asked.GetString() ?? string.Empty : string.Empty;
            var first = question.TryGetProperty("options", out var options) && options.ValueKind == JsonValueKind.Array && options.GetArrayLength() > 0
                && options[0].TryGetProperty("label", out var label) ? label.GetString() ?? string.Empty : string.Empty;
            answers[text] = first;
        }

        return ClaudeCodeStream.QuestionAnswer(input, answers);
    }
}
