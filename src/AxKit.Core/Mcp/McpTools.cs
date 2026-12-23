using System.Text.Json.Nodes;

namespace AxKit.Core.Mcp;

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
    public const string Field = "axkit_window_field";
    public const string DraftReport = "axkit_draft_report";

    // Security rule SR-6: A program that comes through axKit Tools opens an app that runs a program.
    /// <summary>
    /// Whether <c>axkit_open</c> asks the user in a window before the app opens (MC-6.5a; the maintainer's choice of
    /// 2026-11-24, "Yes, asked each time"): an app that runs a program (<see cref="App.RunsAProgram"/>), and any app
    /// on a path a tool gave, asked every time with the full path (axTask on a folder makes that folder the one it
    /// works in, MC-D12). A sensitive app is never opened by a tool at all
    /// (<see cref="OpenArguments"/>). <paramref name="verb"/> is the app's own verb, as <see cref="OpenArguments"/> gives it.
    /// </summary>
    public static bool AsksFirst(string verb, string? path) =>
        Dispatch.OfVerb(verb) is not { } app || app.RunsAProgram || !string.IsNullOrWhiteSpace(path);

    // Security rule SR-114: What a program puts before the user to decide on.
    /// <summary>
    /// Where the app would open, for the question and its answer (MC-6.5a): " on C:\work\lists", empty for no path.
    /// The path is a client's word, shown with its hidden and reordering characters made visible
    /// (<see cref="DisplayText"/>), so that the folder the user allows is the folder they read.
    /// </summary>
    public static string OpenWhere(string? path) => path is null ? string.Empty : $" on {DisplayText.Visible(path)}";

    // Security rule SR-122: An app is started for a program's request to open it only when the user has pressed no key and moved no mouse for three seconds.
    /// <summary>
    /// MC-6.5: why an app is not started for <c>axkit_open</c> now, or null: the user pressed a key or moved the mouse
    /// within the last <see cref="McpRun.UserBusyMs"/> milliseconds, whichever window is in front
    /// (<paramref name="idleMs"/>: the time since the user's last input in this session, <c>GetLastInputInfo</c>; -1
    /// when Windows cannot tell, which refuses nothing, as for a run). A new window comes to the front, so it never
    /// opens under the user's hands. A run in a window asks only about that window in front
    /// (<see cref="McpRun.IsUserBusy"/>), which says nothing of a window that is not there yet. Asked by whoever
    /// starts the app: the window (<c>AxKitForm.McpStartApp</c>) and the broker before a start of its own.
    /// </summary>
    public static string? StartRefusal(long idleMs) => idleMs >= 0 && idleMs < McpRun.UserBusyMs ? StartWaitsForUser : null;

    /// <summary>What the client is told when an app is not started because the user is at the keyboard or the mouse (<see cref="StartRefusal"/>).</summary>
    public const string StartWaitsForUser = "The user is working right now (a key or the mouse within the last 3 seconds): a new window opens only while the user pauses. Try again in a moment.";

    /// <summary>
    /// MC-7.3: the line a window that keeps a program's requests in a line of its own (axChatCloud's) writes in its
    /// conversation when it drops them unasked inside the minute after the user's No: how many, that nothing of them
    /// ran, and the minute's own words (<see cref="McpRun.DeniedLately"/>), which the gate gives a program then.
    /// </summary>
    public static string DroppedInMinute(int count) => (count == 1
        ? "A command an AI assistant asked to run is dropped, and nothing of it ran. "
        : $"{count} commands an AI assistant asked to run are dropped, and nothing of them ran. ") + McpRun.DeniedLately;

    /// <summary>What became of an app a window was asked to start for <c>axkit_open</c> (<see cref="StartOutcomeOf"/>).</summary>
    public enum StartOutcome
    {
        /// <summary>The window started it.</summary>
        Opened,

        /// <summary>The window did not start it and will not: the broker may start it itself.</summary>
        NotStarted,

        /// <summary>The window took the request up, or may have, and whether the app started is not known: nobody starts it again.</summary>
        NotKnown,

        /// <summary>
        /// The window did not start it because the user is working (<see cref="StartWaitsForUser"/>): the answer is final,
        /// the client is told it, and nobody starts the app.
        /// </summary>
        UserWorking,
    }

    /// <summary>What the client is told when it is not known whether the app opened: how to find out, before asking again.</summary>
    public const string OpenNotKnown = "The window that was asked to open the app did not finish in time, and whether the app opened is not known: look at axkit_windows before you ask again.";

    /// <summary>
    /// What the client is told of any other request whose outcome is not known: the window took it up and had not
    /// finished within its wait, a run's command had been posted already, or the broker sent it and no answer came in
    /// its time (<see cref="NoAnswer"/>); how to find out, before asking again. From a window with <c>notKnown</c>, the
    /// shape of <see cref="OpenNotKnown"/>'s answer; "nothing was done" only for a request the window never took up.
    /// </summary>
    public const string RequestNotKnown = "The window did not finish the request in time, and whether it was done is not known: read the window (axkit_window_state, axkit_window_said) or its app's data before you ask again.";

    /// <summary>What the broker says when it reached no window's pipe, or wrote no whole request to it: nothing went, so nothing was done.</summary>
    public const string NotAnswered = "The window did not answer.";

    /// <summary>
    /// The broker's answer when no answer of the window came in its time (MC-6.3): <see cref="RequestNotKnown"/> when the
    /// request was written to the window's pipe (<paramref name="sent"/>), which may be acting on it still, since the
    /// window may take longer than the broker waits; <see cref="NotAnswered"/> when it was never sent.
    /// </summary>
    public static string NoAnswer(bool sent) => sent ? RequestNotKnown : NotAnswered;

    /// <summary>
    /// What a window's answer to the broker's request to start an app says (MC-6.5).
    /// <paramref name="answer"/> is the line the window wrote, null when none came in the broker's time;
    /// <paramref name="sent"/> is whether the request reached the window's pipe at all. The broker starts the app
    /// itself only on <see cref="StartOutcome.NotStarted"/>: the request never went, or the window says it did not
    /// start the app (it refused, or gave the request up before its thread took it); a refusal because the user is
    /// working (<see cref="StartWaitsForUser"/>) is <see cref="StartOutcome.UserWorking"/>, final, so that an app is
    /// never started by the broker where a window is open and refused it. Where the window took the
    /// request up and has not said how it ended (<c>notKnown</c>), where no answer came to a request that went, or
    /// where the answer cannot be read, the app may be starting: a broker that took every such case for a refusal and
    /// started the app as well would open it twice from a window that was busy for ten seconds.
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

            // The user's hands: the window's answer is final, and the broker starts nothing after it.
            if (said["error"] is JsonValue error && error.TryGetValue<string>(out var words) && words == StartWaitsForUser)
            {
                return StartOutcome.UserWorking;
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
    /// <c>asked</c> member), and nothing has opened: what the log of axKit Tools then writes (<see cref="McpAudit.Result"/>).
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
        Dispatch.AxTask => "makes it the folder axTask works in: axTask shows its lists from now on, and axKit Tools can read them and add to them.",
        Dispatch.AxChatCloud => "starts Claude Code there, which can read and change the files of that folder as you allow it.",
        Dispatch.AxTerminal => "starts a shell there, which runs whatever is typed into it.",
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

    // Security rule SR-36: axKit Tools' typed tools over axTask's lists add an item only while axTask's control is on.
    /// <summary>
    /// The typed data tools of one app (MC-8.1): each answered by an open window of that app (its verb here), never by the
    /// broker itself, and whether it changes something, which needs the app's control as a run does (MC-8.3).
    /// The window's own code answers them (<c>AxKitForm.McpAppRequest</c>); the shared code holds no app's rules.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, (string App, bool Changes)> AppTools = new Dictionary<string, (string App, bool Changes)>
    {
        [TaskLists] = (Dispatch.AxTask, false),
        [TaskItems] = (Dispatch.AxTask, false),
        [TaskAdd] = (Dispatch.AxTask, true),
    };

    public static IReadOnlyList<McpTool> All { get; } =
    [
        new(Apps, "The axKit apps: each one's verb for axkit_open, its name, whether it opens files, folders or nothing, and its access by axKit Tools as the user set it: none, read, or read and control; a sensitive app's is set in each of its windows by the user alone.", Schema()),
        new(Windows, "The open axKit windows that can be read: an id for the window tools, the app, the title. A window is listed only while the user lets axKit Tools read its app; a window of a sensitive app (" + Dispatch.SensitiveNames("or") + ") only while the user has opened it, in that window.", Schema()),
        new(State, "One window's state: its title, its status bar, the notice it shows with its text, and the focused control with its value. A password field reads as protected. In axChatCloud and axTerminal, messageWaits says whether a message of the user's waits to be sent, by its kind alone and never its text: nothing waits, text in the message field, messages queued with their count, a message owed a send behind a question.", Schema(("window", "The window's id from axkit_windows."))),
        new(List, "The items of the window's focused list, or of its first list, with the selected one.", Schema(("window", "The window's id from axkit_windows."))),
        new(Text, "The lines of the window's main text, at most 1 MB: an editor's file, a viewer's, the text field the focus is in, and in axChatCloud and axTerminal the conversation or the terminal wherever the focus is. When the focus is in another text field (axChatCloud's message field), its name and caret line are given beside it, never its text.", Schema(("window", "The window's id from axkit_windows."))),
        new(Commands, "The window's commands as the user's command palette lists them, every menu item of the window's own menus: the commands, the settings with whether each is checked, the recent files; each with its label, the menus that hold it, the key, and the mark (read, open, change, act). axkit_window_run runs one by its label. The command palette itself, the axKit menu and the Window menu are the user's and never listed: axkit_windows and axkit_open reach the other apps.", Schema(("window", "The window's id from axkit_windows."))),
        new(Said, "What the window announced to the user since the last call, the last 50 announcements.", Schema(("window", "The window's id from axkit_windows."))),
        new(Run, "Runs one command of a window, as its menu item would, by its label from axkit_window_commands, and gives what the window then said, or the question it now asks the user. Only while the user lets axKit Tools control the window's app; never an answer to the window's question, which the user gives; a command that acts outside the window (marked act) asks the user first. The window says who ran it.", Require(Schema(("window", "The window's id from axkit_windows."), ("command", "The command's label as axkit_window_commands lists it, such as Word wrap."), ("menu", "Optional: the menus that hold it as axkit_window_commands lists them, such as Navigate, Next, when two commands share a label."), ("text", "Optional: for a command that asks for a text (Find, Go to line, a filter, a name), the text, one line: typed into the field it asks for and its main button pressed, as the user would. Never for a password.")), "window", "command")),
        new(Field, "Puts the focus on one field of the form a window shows (axkit_window_state lists its fields under form, with their numbers, names, kinds and values), so that the user goes on there: by its number, its name or its key, its text selected when select is true. It never types, checks or presses anything: the user fills and sends the form. Only while the user lets axKit Tools control the window's app. The window says who moved the focus.", FieldSchema()),
        new(DraftReport, "Opens axKit's report form (Send a report, F4) in the newest axKit window with your draft in it, for the user to read, change and send to axKit's maintainer, or cancel. You never send it: only the user's own Send does, and the form says that an AI drafted it. For a bug, a feature request or feedback about axKit that the user asked you to report.", Require(Schema(("text", "The report in plain words, at most 4000 characters: what happened, what was expected, the steps. No names, paths or account details of the user's unless the user asked for them."), ("kind", "Optional: bug, feature or feedback.")), "text")),
        new(TaskLists, "The user's axTask lists as the open axTask window reaches them: the lists of its top folder and of the project folders it found, each with its name for axkit_task_items and axkit_task_add, its place, its number of items and of tasks not done. Needs an open axTask window: axkit_open with the app task opens one.", Schema()),
        new(TaskItems, "The items of one axTask list, each with its fields (title, type, value). Done items are left out unless done is true.", TaskItemsSchema()),
        new(TaskAdd, "Adds an item to one axTask list, made from the list's template as the window's New item makes it: a Title and optional field values, a date as 2026-11-18, today, tomorrow, +7 or a weekday such as Monday, a choice as one of its options (Priority: High), anything else as text (Notes). Only while the user lets axKit Tools control axTask; the window says who added it, and Ctrl+Z there takes it back. It never changes or deletes an item.", TaskAddSchema()),
        new(Open, "Opens an axKit app in a new window, on a file or folder of this computer or on nothing. The user sees and hears it open. Only an app the user lets axKit Tools read; never a sensitive app (" + Dispatch.SensitiveNames("or") + "), which the user opens.", Schema(("app", "The app's verb from axkit_apps: down, file, git ..."), ("path", "Optional: the full path of a file or folder on this computer."))),
    ];

    /// <summary>
    /// Whether a part of the path, from its root down, is a link (a reparse point): each part's attributes are read
    /// without following it, and a part that does not exist ends the walk, since nothing below it is reached. The
    /// parts are split at both separators: split at one alone, a path written with forward slashes would be one part,
    /// whose attributes are those of what the links lead to, and the check would pass it.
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

    /// <summary>The schema with these arguments required, where more than the first is.</summary>
    private static JsonObject Require(JsonObject schema, params string[] names)
    {
        schema["required"] = new JsonArray([.. names.Select(name => (JsonNode)name)]);
        return schema;
    }

    // Security rule SR-105: axkit_open opens only an app whose door to axKit Tools is open.
    /// <summary>
    /// The command line <c>axkit_open</c> starts (MC-6.5), or the reason it does not: the app by its verb; the path, when
    /// given, fully qualified, on this computer, existing, and of a kind the app opens; the arguments as a list, never
    /// a command line a shell would read; no link on the way (a junction or a symbolic link may lead to a network
    /// share, which asking whether the path exists would reach). <paramref name="isFolder"/>,
    /// <paramref name="isFile"/> and <paramref name="passesLink"/> ask the file system, so that the test gives its own
    /// answers; the link is asked first, since the other two follow links. <paramref name="neverReached"/> is the
    /// refusal of a path axKit Tools never reach (<see cref="ToolPaths.Judge"/>),
    /// asked of the path and of the place the app opens, a table in the tests.
    /// </summary>
    public static (string[]? Arguments, string? Refusal) OpenArguments(string? verb, string? path, Func<string, bool> isFolder, Func<string, bool> isFile, Func<string, bool> passesLink, Func<string, string?> neverReached)
    {
        if (Dispatch.OfVerb(verb) is not { } app)
        {
            return (null, $"No app has the verb {verb}; axkit_apps lists them.");
        }

        // Security rule SR-5: axkit_open never opens a sensitive app.
        // A sensitive app is never opened by a tool (MC-6.5): only the user opens it, and its door, in its window.
        if (app.Sensitive)
        {
            return (null, McpRun.Closed(app.Verb));
        }

        if (string.IsNullOrWhiteSpace(path))
        {
            return ([app.Verb], null);
        }

        // MC-D12 (2026-11-11): axTask started on a folder makes that folder its top folder and saves it, and the
        // typed tools reach the top folder's lists. So it opens on a folder only after the user's yes (AsksFirst),
        // never at a client's word alone.
        //
        // The path as Windows reads it, before anything is asked of it: forward slashes become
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

        // The paths axKit Tools never reach, with no question (ToolPaths).
        if (neverReached(path) is { } never)
        {
            return (null, never);
        }

        if (passesLink(path))
        {
            return (null, "The path goes through a link (a junction or a symbolic link), which axKit Tools never follow.");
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

        // The place the app opens, where it is not the path given (axFile's folder, axTerminal's), is judged too.
        if (neverReached(target) is { } neverThere)
        {
            return (null, neverThere);
        }

        return ([app.Verb, target], null);
    }
}
