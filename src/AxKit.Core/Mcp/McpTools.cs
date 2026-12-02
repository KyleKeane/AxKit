using System.Text.Json.Nodes;

namespace AxKit.Core.Mcp;

/// <summary>
/// An app whose windows are never read (<see cref="McpTools.NeverReadApps"/>) and its words: <paramref name="Holds"/>,
/// what its window holds, said after a colon in a refusal ("axPass's commands are never run by AI tools: its windows
/// hold passwords"); <paramref name="NoAiHelp"/>, AI help's refusal where AI help is not offered in the app's windows
/// (null where it is: what AI help gets of such a window is its commands alone); <paramref name="Report"/>, the
/// sentence the report form adds in its windows (null for none).
/// </summary>
public sealed record NeverReadApp(string Verb, string Holds, string? NoAiHelp = null, string? Report = null);

/// <summary>
/// The tools of the first stage (docs/axKit/mcp.md MC-6.5): what they are called, what they say of themselves, and the
/// check of <c>axkit_open</c>'s arguments, which is pure and tested. Reading a window is the window's own work
/// (<c>AxKit.Forms/McpChannel</c>); listing and opening are the broker's (<c>AxKit.Forms/McpBroker</c>).
/// </summary>
public static class McpTools
{
    public const string Apps = "axkit_apps";
    public const string Windows = "axkit_windows";
    public const string State = "axkit_window_state";
    public const string List = "axkit_window_list";
    public const string Text = "axkit_window_text";
    public const string Commands = "axkit_window_commands";
    public const string Said = "axkit_window_said";
    public const string Open = "axkit_open";
    public const string Run = "axkit_window_run";
    public const string TaskLists = "axkit_task_lists";
    public const string TaskItems = "axkit_task_items";
    public const string TaskAdd = "axkit_task_add";
    public const string Offer = "axkit_offer_command";
    public const string Field = "axkit_window_field";
    public const string DraftReport = "axkit_draft_report";

    /// <summary>
    /// The apps whose windows hold what never leaves them by axKit's own means (MC-4.1, MC-4.2; docs/axKit/reports.md
    /// RP-4.2; docs/axChatLocal/local-system.md D1, D2), one row each with its words, the one table of them: the password
    /// database, the clipboard's history, and a conversation with a language model on this computer or the local
    /// network. From these rows alone come <see cref="NeverRead"/> (no pipe, no AI tool, no announcement in the
    /// recent actions), <see cref="McpRun.AppRefusal"/>, AI help's refusal and the report's sentence. A new app whose
    /// window shows a secret or a model's words that must stay on the computer gets its row here (PrivateWindowsTests).
    /// </summary>
    public static readonly IReadOnlyList<NeverReadApp> NeverReadApps =
    [
        new(Dispatch.AxPass, "its windows hold passwords"),
        new(Dispatch.AxClip, "its window holds the clipboard's history"),
        new(Dispatch.AxChatLocal, "what its window holds stays on this computer",
            NoAiHelp: "AI help is not offered in axChatLocal: what this window holds stays on this computer",
            Report: "Nothing of the conversation is in this report: axChatLocal adds its commands and the titles of its notices alone."),
    ];

    /// <summary>The apps that serve no pipe and so cannot be read (MC-4.1, MC-4.2): the verbs of <see cref="NeverReadApps"/>.</summary>
    public static readonly IReadOnlyList<string> NeverRead = [.. NeverReadApps.Select(app => app.Verb)];

    /// <summary>The row of an app that is never read, by its verb in any case; null for every other app.</summary>
    public static NeverReadApp? NeverReadOf(string appVerb) =>
        NeverReadApps.FirstOrDefault(app => app.Verb.Equals(appVerb, StringComparison.OrdinalIgnoreCase));

    /// <summary>The names of the apps that are never read, for a sentence: "axPass, axClip and axChatLocal" with <paramref name="last"/> "and".</summary>
    public static string NeverReadNames(string last)
    {
        var names = NeverRead.Select(verb => Dispatch.Of(verb).Name).ToList();
        return names.Count == 1 ? names[0] : string.Join(", ", names.Take(names.Count - 1)) + $" {last} " + names[^1];
    }

    /// <summary>The apps that start a program as they open (Claude Code, a shell, llama.cpp's server on axChatLocal's kept connection), which is an act (MC-3.1): <c>axkit_open</c> asks the user first (MC-6.5a).</summary>
    public static readonly IReadOnlyList<string> StartsAProgram = [Dispatch.AxClaude, Dispatch.AxTerminal, Dispatch.AxChatLocal];

    /// <summary>
    /// Whether <c>axkit_open</c> asks the user in a window before the app opens (MC-6.5a; the maintainer's choice of
    /// 2026-11-24, "Yes, asked each time"): an app that starts a program, and axTask on a folder, which makes that
    /// folder the one it works in (MC-D12). <paramref name="verb"/> is the app's own verb, as <see cref="OpenArguments"/> gives it.
    /// </summary>
    public static bool AsksFirst(string verb, string? path) =>
        StartsAProgram.Contains(verb) || (verb == Dispatch.AxTask && !string.IsNullOrWhiteSpace(path));

    /// <summary>
    /// Where the app would open, for the question and its answer (MC-6.5a): " on C:\work\lists", empty for no path.
    /// The path is a client's word, shown with its hidden and reordering characters made visible
    /// (<see cref="DisplayText"/>; review, 2026-11-27), so that the folder the user allows is the folder they read.
    /// </summary>
    public static string OpenWhere(string? path) => path is null ? string.Empty : $" on {DisplayText.Visible(path)}";

    /// <summary>What became of an app a window was asked to start for <c>axkit_open</c> (<see cref="StartOutcomeOf"/>).</summary>
    public enum StartOutcome
    {
        /// <summary>The window started it.</summary>
        Opened,

        /// <summary>The window did not start it and will not: the broker may start it itself.</summary>
        NotStarted,

        /// <summary>The window took the request up, or may have, and whether the app started is not known: nobody starts it again.</summary>
        NotKnown,
    }

    /// <summary>What the client is told when it is not known whether the app opened: how to find out, before asking again.</summary>
    public const string OpenNotKnown = "The window that was asked to open the app did not finish in time, and whether the app opened is not known: look at axkit_windows before you ask again.";

    /// <summary>
    /// What a window's answer to the broker's request to start an app says (MC-6.5; the second review of 2026-11-27).
    /// <paramref name="answer"/> is the line the window wrote, null when none came in the broker's time;
    /// <paramref name="sent"/> is whether the request reached the window's pipe at all. The broker starts the app
    /// itself only on <see cref="StartOutcome.NotStarted"/>: the request never went, or the window says it did not
    /// start the app (it refused, or gave the request up before its thread took it). Where the window took the
    /// request up and has not said how it ended (<c>notKnown</c>), where no answer came to a request that went, or
    /// where the answer cannot be read, the app may be starting: until that day the broker took every such case for
    /// a refusal and started the app as well, and a window that was busy for ten seconds opened it twice.
    /// </summary>
    public static StartOutcome StartOutcomeOf(string? answer, bool sent)
    {
        if (answer is null)
        {
            return sent ? StartOutcome.NotKnown : StartOutcome.NotStarted;
        }

        try
        {
            // Through JsonText: an answer that names a member twice is no answer, and so not known.
            if (JsonText.Parse(answer) is not JsonObject said)
            {
                return StartOutcome.NotKnown;
            }

            if (said["opened"] is JsonValue opened && opened.TryGetValue<bool>(out var yes) && yes)
            {
                return StartOutcome.Opened;
            }

            if (said["notKnown"] is JsonValue unknown && unknown.TryGetValue<bool>(out var not) && not)
            {
                return StartOutcome.NotKnown;
            }

            return said["error"] is not null ? StartOutcome.NotStarted : StartOutcome.NotKnown;
        }
        catch (System.Text.Json.JsonException)
        {
            return StartOutcome.NotKnown;
        }
    }

    /// <summary>
    /// Whether a window's answer to an <c>axkit_open</c> says that the user is asked first (MC-6.5a: the window's
    /// <c>asked</c> member), and nothing has opened: what the AI tools' log then writes (<see cref="McpAudit.Result"/>).
    /// </summary>
    public static bool OpenWasAsked(string answer)
    {
        try
        {
            return JsonText.Parse(answer) is JsonObject said && said["asked"] is not null;
        }
        catch (System.Text.Json.JsonException)
        {
            return false;
        }
    }

    /// <summary>What opening the app does, for the question (MC-6.5a): the words after "This".</summary>
    public static string OpenMeans(string verb) => verb switch
    {
        Dispatch.AxTask => "makes it the folder axTask works in: axTask shows its lists from now on, and the AI tools can read them and add to them.",
        Dispatch.AxClaude => "starts Claude Code there, which can read and change the files of that folder as you allow it.",
        Dispatch.AxTerminal => "starts a shell there, which runs whatever is typed into it.",
        Dispatch.AxChatLocal => "may start your llama.cpp server on this computer, when the connection used last is the server axChatLocal starts.",
        _ => "opens the app.",
    };

    /// <summary>The window tools, which take the window's id from <c>axkit_windows</c>, and the request each sends to the window.</summary>
    public static readonly IReadOnlyDictionary<string, string> WindowRequests = new Dictionary<string, string>
    {
        [State] = "state",
        [List] = "list",
        [Text] = "text",
        [Commands] = "commands",
        [Said] = "said",
    };

    /// <summary>
    /// The typed data tools of one app (MC-8.1): each answered by an open window of that app (its verb here), never by the
    /// broker itself, and whether it changes something, which needs Let AI tools run commands as a run does (MC-8.3).
    /// The window's own code answers them (<c>AxKitForm.McpAppRequest</c>); the shared code holds no app's rules.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, (string App, bool Changes)> AppTools = new Dictionary<string, (string App, bool Changes)>
    {
        [TaskLists] = (Dispatch.AxTask, false),
        [TaskItems] = (Dispatch.AxTask, false),
        [TaskAdd] = (Dispatch.AxTask, true),
        // MC-9: not a change of the window's: the user is asked every time, whatever the switch, and alone runs it.
        [Offer] = (Dispatch.AxClaude, false),
    };

    public static IReadOnlyList<McpTool> All { get; } =
    [
        new(Apps, "The axKit apps: each one's verb for axkit_open, its name, and whether it opens files, folders or nothing.", Schema()),
        new(Windows, "The open axKit windows that can be read: an id for the window tools, the app, the title. " + NeverReadNames("and") + " are never listed.", Schema()),
        new(State, "One window's state: its title, its status bar, the notice it shows with its text, and the focused control with its value. A password field reads as protected.", Schema(("window", "The window's id from axkit_windows."))),
        new(List, "The items of the window's focused list, or of its first list, with the selected one.", Schema(("window", "The window's id from axkit_windows."))),
        new(Text, "The lines of the window's main text, at most 1 MB: an editor's file, a viewer's, the text field the focus is in, and in axClaude and axTerminal the conversation or the terminal wherever the focus is. When the focus is in another text field (axClaude's message field), its name and caret line are given beside it, never its text.", Schema(("window", "The window's id from axkit_windows."))),
        new(Commands, "The window's commands as the user's command palette lists them, every menu item: the commands, the settings with whether each is checked, the recent files and windows; each with its label, the menus that hold it, the key, and the mark (read, open, change, act). axkit_window_run runs one by its label.", Schema(("window", "The window's id from axkit_windows."))),
        new(Said, "What the window announced to the user since the last call, the last 50 announcements.", Schema(("window", "The window's id from axkit_windows."))),
        new(Run, "Runs one command of a window, as its menu item would, by its label from axkit_window_commands, and gives what the window then said, or the question it now asks the user. Only while the user allows AI tools to run commands; never in axPass; never an answer to the window's question, which the user gives; a command that acts outside the window (marked act) asks the user first. The window says who ran it.", Require(Schema(("window", "The window's id from axkit_windows."), ("command", "The command's label as axkit_window_commands lists it, such as Word wrap."), ("menu", "Optional: the menus that hold it as axkit_window_commands lists them, such as Navigate, Next, when two commands share a label."), ("text", "Optional: for a command that asks for a text (Find, Go to line, a filter, a name), the text, one line: typed into the field it asks for and its main button pressed, as the user would. Never for a password.")), "window", "command")),
        new(Field, "Puts the focus on one field of the form a window shows (axkit_window_state lists its fields under form, with their numbers, names, kinds and values), so that the user goes on there: by its number, its name or its key, its text selected when select is true. It never types, checks or presses anything: the user fills and sends the form. Only while the user allows AI tools to run commands; never in axPass. The window says who moved the focus.", FieldSchema()),
        new(DraftReport, "Opens axKit's report form (Send a report, F4) in the newest axKit window with your draft in it, for the user to read, change and send to axKit's maintainer, or cancel. You never send it: only the user's own Send does, and the form says that an AI drafted it. For a bug, a feature request or feedback about axKit that the user asked you to report.", Require(Schema(("text", "The report in plain words, at most 4000 characters: what happened, what was expected, the steps. No names, paths or account details of the user's unless the user asked for them."), ("kind", "Optional: bug, feature or feedback.")), "text")),
        new(TaskLists, "The user's axTask lists as the open axTask window reaches them: the lists of its top folder and of the project folders it found, each with its name for axkit_task_items and axkit_task_add, its place, its number of items and of tasks not done. Needs an open axTask window: axkit_open with the app task opens one.", Schema()),
        new(TaskItems, "The items of one axTask list, each with its fields (title, type, value). Done items are left out unless done is true.", TaskItemsSchema()),
        new(TaskAdd, "Adds an item to one axTask list, made from the list's template as the window's New item makes it: a Title and optional field values, a date as 2026-11-18, today, tomorrow, +7 or a weekday such as Monday, a choice as one of its options (Priority: High), anything else as text (Notes). Only while the user allows AI tools to run commands; the window says who added it, and Ctrl+Z there takes it back. It never changes or deletes an item.", TaskAddSchema()),
        new(Offer, "Offers the user one shell command to run themselves, for when you cannot or should not run it: a sign-in that asks questions, a command your permissions refuse, something the user asked to run by hand. Only when you run inside an axClaude window. The user hears the command whole there after your turn ends and decides; on Run it is sent as a ! line and what it prints joins the conversation. Call it, say what the command is for, and end your turn. Never for a command you may run yourself.", OfferSchema()),
        new(Open, "Opens an axKit app in a new window, on a file or folder of this computer or on nothing. The user sees and hears it open.", Schema(("app", "The app's verb from axkit_apps: down, file, git ..."), ("path", "Optional: the full path of a file or folder on this computer."))),
    ];

    /// <summary>
    /// Whether a part of the path, from its root down, is a link (a reparse point): each part's attributes are read
    /// without following it, and a part that does not exist ends the walk, since nothing below it is reached. The
    /// parts are split at both separators: a path written with forward slashes was one part until 2026-11-27, whose
    /// attributes are those of what the links lead to, so the check passed it.
    /// </summary>
    public static bool PassesLink(string path)
    {
        var root = Path.GetPathRoot(path) ?? string.Empty;
        var current = root;
        foreach (var part in path[root.Length..].Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries))
        {
            current = Path.Combine(current, part);
            try
            {
                if (File.GetAttributes(current).HasFlag(FileAttributes.ReparsePoint))
                {
                    return true;
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return false;
            }
        }

        return false;
    }

    /// <summary>A schema of string arguments; the first is required when the tool takes the window's id or an app.</summary>
    private static JsonObject Schema(params (string Name, string Description)[] arguments)
    {
        var properties = new JsonObject();
        foreach (var (name, description) in arguments)
        {
            properties[name] = new JsonObject { ["type"] = "string", ["description"] = description };
        }

        var schema = new JsonObject { ["type"] = "object", ["properties"] = properties, ["additionalProperties"] = false };
        if (arguments.Length > 0)
        {
            schema["required"] = new JsonArray(arguments[0].Name);
        }

        return schema;
    }

    private static JsonObject TaskItemsSchema()
    {
        var schema = Schema(("list", "The list's name as axkit_task_lists gives it, such as Personal, or a project's list such as Work / Tasks."));
        schema["properties"]!["done"] = new JsonObject { ["type"] = "boolean", ["description"] = "Optional: true to include the items already done." };
        return schema;
    }

    private static JsonObject TaskAddSchema()
    {
        var schema = Require(Schema(
            ("list", "The list's name as axkit_task_lists gives it, such as Personal."),
            ("title", "The new item's Title, one line, such as Call the dentist.")), "list", "title");
        schema["properties"]!["fields"] = new JsonObject
        {
            ["type"] = "object",
            ["description"] = "Optional: other fields by their title, each a text as the user would type it, such as {\"Due\": \"2026-11-18\", \"Priority\": \"High\", \"Notes\": \"Ask about Tuesday\"}.",
            ["additionalProperties"] = new JsonObject { ["type"] = "string" },
        };
        return schema;
    }

    private static JsonObject FieldSchema()
    {
        var schema = Require(Schema(
            ("window", "The window's id from axkit_windows."),
            ("field", "The field's number from 1, its name or its key, as axkit_window_state lists them under form; a line of a check list by its name.")), "window", "field");
        schema["properties"]!["select"] = new JsonObject { ["type"] = "boolean", ["description"] = "Optional: true to select the field's text, so that what the user types replaces it." };
        return schema;
    }

    private static JsonObject OfferSchema() => Schema(
        ("command", "The command, one line, as the user would type it after the ! mark; it runs in Claude Code's shell, which is Bash on Windows too unless the user set another."),
        ("reason", "Optional: one sentence the user hears, why they should run it themselves."),
        ("details", "Optional, and wanted for anything but the plainest command: what the user reads on Explain. What each part of the command does, one part a line, what it changes and whether that can be undone, and the addresses of the official documentation pages for the program."),
        ("window", "Optional: an axClaude window's id from axkit_windows; left out, the window this session runs in."));

    /// <summary>The schema with these arguments required, where more than the first is.</summary>
    private static JsonObject Require(JsonObject schema, params string[] names)
    {
        schema["required"] = new JsonArray([.. names.Select(name => (JsonNode)name)]);
        return schema;
    }

    /// <summary>
    /// The command line <c>axkit_open</c> starts (MC-6.5), or the reason it does not: the app by its verb; the path, when
    /// given, fully qualified, on this computer, existing, and of a kind the app opens; the arguments as a list, never
    /// a command line a shell would read; no link on the way (a junction or a symbolic link may lead to a network
    /// share, which asking whether the path exists would reach). <paramref name="isFolder"/>,
    /// <paramref name="isFile"/> and <paramref name="passesLink"/> ask the file system, so that the test gives its own
    /// answers; the link is asked first, since the other two follow links.
    /// </summary>
    public static (string[]? Arguments, string? Refusal) OpenArguments(string? verb, string? path, Func<string, bool> isFolder, Func<string, bool> isFile, Func<string, bool> passesLink)
    {
        if (Dispatch.Apps.FirstOrDefault(app => string.Equals(app.Verb, verb, StringComparison.OrdinalIgnoreCase)) is not { } app)
        {
            return (null, $"No app has the verb {verb}; axkit_apps lists them.");
        }

        if (string.IsNullOrWhiteSpace(path))
        {
            return ([app.Verb], null);
        }

        // MC-D12 (2026-11-11): axTask started on a folder makes that folder its top folder and saves it, and the
        // typed tools reach the top folder's lists. So it opens on a folder only after the user's yes (AsksFirst),
        // never at a client's word alone.
        //
        // The path as Windows reads it, before anything is asked of it (review, 2026-11-27): forward slashes become
        // backslashes and "." and ".." are worked out, so that the checks below, the refusals and the argument the
        // app is started with are all of one spelling. A share written //server/share is a share here too.
        const string notFull = "The path must be a full path on this computer, such as C:\\work\\notes.md.";
        if (!Path.IsPathFullyQualified(path))
        {
            return (null, notFull);
        }

        try
        {
            path = Path.GetFullPath(path);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return (null, notFull);
        }

        if (path.StartsWith(@"\\", StringComparison.Ordinal))
        {
            return (null, notFull);
        }

        if (!LocalPaths.IsLocal(path))
        {
            return (null, "The path is not on a drive of this computer: a network share or a mapped drive is never opened.");
        }

        if (passesLink(path))
        {
            return (null, "The path goes through a link (a junction or a symbolic link), which AI tools never follow.");
        }

        var folder = isFolder(path);
        if (!folder && !isFile(path))
        {
            return (null, $"There is no file or folder at {path}.");
        }

        if (Dispatch.PathFor(app, path, folder) is not { } target)
        {
            return (null, $"{app.Name} does not open {(folder ? "a folder" : "a file")}.");
        }

        return ([app.Verb, target], null);
    }
}
