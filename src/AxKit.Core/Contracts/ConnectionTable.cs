using static AxKit.Core.Contracts.ConnectionEnd;

namespace AxKit.Core.Contracts;

/// <summary>
/// The contract table of the connections (src/AxKit.Core/notes/contracts.md): every request, program start, pipe and
/// message of release 6. What is not here is not made. A row changes only at the maintainer's yes.
/// </summary>
public static class ConnectionTable
{
    private const string Nothing = "nothing";

    public static readonly IReadOnlyList<ConnectionRow> Rows =
    [
        // ---- Network: axKit's own requests. axKit never looks for a new version by itself. ----
        new(ConnectionId.UpdateCheck, "net.update-check", ConnectionKind.Network, In(WindowId.NetworkMain), Outside("GitHub, the releases"),
            Reaches.Internet, AtStart.Shut, StartedBy.User, StoppedBy.Network, ConnectionAsks.No,
            "the version, the network address", "the newest release", Over.Https),
        new(ConnectionId.UpdateGet, "net.update-get", ConnectionKind.Network, In(WindowId.NetworkMain), Outside("GitHub, the releases"),
            Reaches.Internet, AtStart.Shut, StartedBy.User, StoppedBy.Network, ConnectionAsks.EachTime,
            "the request for the file", "the zip and its signature", Over.Https),
        new(ConnectionId.Blocklist, "net.blocklist", ConnectionKind.Network, In(WindowId.NetworkMain), Outside("GitHub, the public block list"),
            Reaches.Internet, AtStart.Shut, StartedBy.PartOfAnother, StoppedBy.Network, ConnectionAsks.No,
            "the request alone, once a day at most", "install ids and versions", Over.Https),
        new(ConnectionId.Report, "net.report", ConnectionKind.Network, In(WindowId.NetworkMain), Outside("GitHub, the private reports repository"),
            Reaches.Internet, AtStart.Shut, StartedBy.User, StoppedBy.Network, ConnectionAsks.EachTime,
            "the sealed report, the install id, the version, the kind", "that it was taken", Over.Https),
        new(ConnectionId.ModelGet, "net.model-get", ConnectionKind.Network, In(WindowId.NetworkMain), Outside("Hugging Face"),
            Reaches.Internet, AtStart.ShutEachTime, StartedBy.User, StoppedBy.Network, ConnectionAsks.EachTime,
            "the request for the file", "the model, checked by its length and SHA-256", Over.Https),
        new(ConnectionId.Chat, "net.chat", ConnectionKind.Network, In(WindowId.AiChat), Outside("a chat server the user names"),
            Reaches.Anywhere, AtStart.Shut, StartedBy.User, StoppedBy.AiAndNetworkBeyondThisComputer, ConnectionAsks.No,
            "the conversation, the system prompt, the server's key", "the replies, the models there", Over.HttpsBeyondThisComputer),

        // ---- Programs started. One that reaches the network itself has its entry in axNetwork opened first. ----
        new(ConnectionId.Claude, "prog.claude", ConnectionKind.Program, In(WindowId.AiChat), Outside("Claude Code"),
            Reaches.Anywhere, AtStart.Shut, StartedBy.User, StoppedBy.Either, ConnectionAsks.Once,
            "the messages, the answers to its questions", "the replies, its questions"),
        new(ConnectionId.ClaudeAuth, "prog.claude-auth", ConnectionKind.Program, In(WindowId.AiChat), Outside("Claude Code, its sign-in"),
            Reaches.Anywhere, AtStart.Shut, StartedBy.User, StoppedBy.Either, ConnectionAsks.No,
            Nothing, "whether it is signed in"),
        new(ConnectionId.ClaudeAdd, "prog.claude-add", ConnectionKind.Program, In(WindowId.AiChat), Outside("Claude Code, its list of MCP servers"),
            Reaches.Anywhere, AtStart.Shut, StartedBy.User, StoppedBy.Either, ConnectionAsks.Once,
            "the entry of axKit Tools", "what the program says"),
        new(ConnectionId.McpServer, "prog.mcp-server", ConnectionKind.Program, In(WindowId.AiChat), Outside("an MCP server made by others"),
            Reaches.Anywhere, AtStart.Shut, StartedBy.User, StoppedBy.Either, ConnectionAsks.OnceForEachLine,
            "the calls with their values", "the results"),
        new(ConnectionId.Llama, "prog.llama", ConnectionKind.Program, In(WindowId.AiChat), Outside("llama-server, on this computer"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Ai, ConnectionAsks.EachTime,
            "its options, a fresh key", "whether it is ready"),
        new(ConnectionId.Firewall, "prog.firewall", ConnectionKind.Program, In(WindowId.AiChat), Outside("Windows PowerShell, as administrator"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.EachTime,
            "one rule that blocks the model's server from the network", Nothing),
        new(ConnectionId.Installer, "prog.installer", ConnectionKind.Program, In(WindowId.NetworkMain), Outside("winget, or Claude Code's install script"),
            Reaches.Internet, AtStart.ShutEachTime, StartedBy.User, StoppedBy.Network, ConnectionAsks.EachTime,
            "the name of the package", "the installed program"),
        new(ConnectionId.UpdateRun, "prog.update-run", ConnectionKind.Program, In(WindowId.NetworkMain), Outside("the release's install script, then the new AxKit.exe"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.EachTime,
            "the release that was downloaded and checked", "whether it ended well"),
        // The switch for the network does not stop it, and axKit says so as the switch is turned off.
        new(ConnectionId.Shell, "prog.shell", ConnectionKind.Program, In(WindowId.TerminalMain), Outside("the user's shell"),
            Reaches.Anywhere, AtStart.Shut, StartedBy.User, StoppedBy.Neither, ConnectionAsks.OnceForEachLine,
            "the keys and the lines", "its output"),
        new(ConnectionId.Keepass, "prog.keepass", ConnectionKind.Program, In(WindowId.VaultMain), Outside("KeePassXC's command line tool"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.Once,
            "the master password on a pipe, the command", "the entries"),
        // An address goes to the browser: Windows' request, never the app's.
        new(ConnectionId.WindowsOpens, "prog.windows", ConnectionKind.Program, EveryWindow,
            Outside("Windows: the browser, a file's program, Explorer, Open with, Properties, the shell menu, the Store, Windows' settings"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.No,
            "a path or an address", Nothing),
        new(ConnectionId.UsersProgram, "prog.user-program", ConnectionKind.Program, In(WindowId.FileFolder, WindowId.OpenSearch), Outside("a program the user picked"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.No,
            "the paths", Nothing),
        // The background process starts it for a picture axHelp took: axHelp itself starts no program.
        new(ConnectionId.TextReader, "prog.ocr", ConnectionKind.Program, InAndBackground(WindowId.ReadViewer), Outside("Windows' text reader, through Windows PowerShell"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.No,
            "a picture's path", "the text in it"),
        new(ConnectionId.Service, "prog.service", ConnectionKind.Program, In(WindowId.SettingsMain), Outside("a service of Windows"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.No,
            "the start", "whether it runs"),
        new(ConnectionId.AxKit, "prog.axkit", ConnectionKind.Program, EveryWindow, Outside("AxKit.exe: another window, or a hidden app"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.UserOrSignIn, StoppedBy.Neither, ConnectionAsks.No,
            "the app and a path", Nothing),

        // ---- Pipes and calls ----
        new(ConnectionId.Tools, "conn.tools", ConnectionKind.Pipe, AskingProgram, EveryWindow,
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.AskingProgram, StoppedBy.Ai, ConnectionAsks.ByPermission,
            "a call of axKit Tools", "text, a state, an outcome"),
        new(ConnectionId.Api, "conn.api", ConnectionKind.Pipe, AskingProgram, EveryWindow,
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.AskingProgram, StoppedBy.Ai, ConnectionAsks.ByPermission,
            "a command by its name", "an outcome"),
        // Never opened on a window the user opened. The test door is in the Test build alone.
        new(ConnectionId.Automation, "conn.auto", ConnectionKind.Pipe, Run, Outside("the windows that run started"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.WorkflowRun, StoppedBy.Neither, ConnectionAsks.No,
            "keys and commands", "a state, what was said"),
        new(ConnectionId.FlowBroker, "conn.broker-flow", ConnectionKind.Pipe, In(WindowId.WorkflowMain), Outside("the AxKit.exe mcp of its own run"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.WorkflowRun, StoppedBy.Neither, ConnectionAsks.No,
            "the run's own secret, the calls", "the answers"),
        new(ConnectionId.HelpToWindow, "conn.axhelp-window", ConnectionKind.Pipe, In(WindowId.HelpAsk), EveryWindow,
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.ByPermission,
            "a command, the answers to its own question, the request to be let in", "an outcome"),
        // One way.
        new(ConnectionId.HelpToAi, "conn.axhelp-ai", ConnectionKind.Pipe, In(WindowId.HelpAsk), In(WindowId.AiChat),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Ai, ConnectionAsks.EachTime,
            "the request, the selection, a screenshot", Nothing),
        new(ConnectionId.KeyToAi, "conn.key-ai", ConnectionKind.Pipe, Background, In(WindowId.AiPick, WindowId.AiChat),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Ai, ConnectionAsks.EachTime,
            "the selection or a screenshot", Nothing),
        new(ConnectionId.FlowToWindow, "conn.flow-window", ConnectionKind.Pipe, In(WindowId.WorkflowMain), Outside("an ordinary window the user has open"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.WorkflowRun, StoppedBy.AiWhereAnAiStartedIt, ConnectionAsks.ByPermission,
            "commands by their names", "an outcome; what that window said only where every permission of it is on"),
        // Asked once for the whole run, each command named whole; a script kept elsewhere at every run.
        new(ConnectionId.FlowToTerminal, "conn.flow-terminal", ConnectionKind.Pipe, In(WindowId.WorkflowMain), In(WindowId.TerminalMain),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.WorkflowRun, StoppedBy.NetworkAndAiWhereAnAiStartedIt, ConnectionAsks.ByPermission,
            "a command line, by one function", "its output"),
        // A built-in one is run by the shared runner, never through axWorkflow's window.
        new(ConnectionId.HelpToFlow, "conn.axhelp-flow", ConnectionKind.Pipe, In(WindowId.HelpAsk), In(WindowId.WorkflowMain),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.ByPermission,
            "the name of a workflow offered to axHelp", "an outcome"),
        new(ConnectionId.AiToFlow, "conn.ai-flow", ConnectionKind.Pipe, In(WindowId.AiChat), In(WindowId.WorkflowMain),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.AskingProgram, StoppedBy.Ai, ConnectionAsks.ByPermission,
            "the name of a workflow offered to AI, its values", "an outcome, never its steps"),
        new(ConnectionId.AiToUtility, "conn.ai-util", ConnectionKind.Pipe, In(WindowId.AiChat), In(WindowId.UtilitiesMain),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.AskingProgram, StoppedBy.Ai, ConnectionAsks.ByPermission,
            "a value", "a value"),
        // No door: the AI leaves an ordinary file, and the user's own hands open it in axWorkflow.
        new(ConnectionId.AiDraft, "conn.ai-draft", ConnectionKind.Pipe, Outside("an ordinary file an AI wrote"), In(WindowId.WorkflowMain),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Ai, ConnectionAsks.EachTime,
            "one workflow, which waits as a draft", Nothing),
        new(ConnectionId.Inbox, "conn.inbox", ConnectionKind.Pipe, In(WindowId.InboxList), EveryWindow,
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.EachTime,
            "the answer the user's own key gave", "the requests that wait there, an outcome"),
        new(ConnectionId.ApprovedLine, "conn.approved-line", ConnectionKind.Pipe, In(WindowId.FileFolder, WindowId.TerminalMain), In(WindowId.SettingsMain),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.PartOfAnother, StoppedBy.Neither, ConnectionAsks.No,
            "whether this exact command line is approved", "yes or no; while the record is locked the window asks the user"),
        new(ConnectionId.NetworkState, "conn.net-state", ConnectionKind.Pipe, In(WindowId.AiChat, WindowId.TerminalMain), In(WindowId.NetworkMain),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.PartOfAnother, StoppedBy.Network, ConnectionAsks.No,
            "the connection asked for, what crossed", "open or shut"),
        // It works with the network off: the report then waits in axNetwork.
        new(ConnectionId.ReportHand, "conn.report-hand", ConnectionKind.Pipe, EveryWindow, In(WindowId.NetworkMain),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.EachTime,
            "the sealed report", "sent, or why it waits"),
        new(ConnectionId.Background, "conn.background", ConnectionKind.Pipe, ConnectionEnd.Background, EveryWindow,
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.UserOrSignIn, StoppedBy.Neither, ConnectionAsks.No,
            "the key pressed; the run key, to what it starts", Nothing),
        // A call inside one window: no message between programs.
        new(ConnectionId.SharedRunner, "conn.flow-shared", ConnectionKind.Pipe, Run, EveryWindow,
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.AiWhereAnAiStartedIt, ConnectionAsks.ByPermission,
            "the commands of a built-in workflow, by their names", "how each step ended"),
        new(ConnectionId.ToolsToFlow, "conn.tools-flow", ConnectionKind.Pipe, AskingProgram, In(WindowId.WorkflowMain),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.AskingProgram, StoppedBy.Ai, ConnectionAsks.ByPermission,
            "the name of an offered built-in workflow, its values", "an outcome, never its steps"),

        // ---- Window messages. None carries who asks, and nothing is allowed on one's word. ----
        new(ConnectionId.HandOver, "msg.hand-over", ConnectionKind.Message, Outside("a second start of an app"), EveryWindow,
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.No,
            "open, play, add or show, with paths or the name of a row", "taken or not"),
        new(ConnectionId.SaidInFront, "msg.said", ConnectionKind.Message, EveryWindow, EveryWindow,
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.AskingProgram, StoppedBy.Neither, ConnectionAsks.No,
            "one line for the window in front to say", Nothing),
        new(ConnectionId.ReadAgain, "msg.door", ConnectionKind.Message, EveryWindow, EveryWindow,
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.No,
            "read your permissions again, or your settings", Nothing),

        // ---- The clipboard ----
        new(ConnectionId.ClipboardHistory, "clip.history", ConnectionKind.Clipboard, In(WindowId.ClipboardSearch), Outside("Windows' clipboard"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.Itself, StoppedBy.Neither, ConnectionAsks.No,
            Nothing, "every copied text, kept in memory alone"),
        new(ConnectionId.ClipboardCopy, "clip.copy", ConnectionKind.Clipboard, EveryWindow, Outside("Windows' clipboard"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.No,
            "text or files", Nothing),
        new(ConnectionId.ClipboardSecret, "clip.secret", ConnectionKind.Clipboard, In(WindowId.VaultMain, WindowId.VaultPut), Outside("Windows' clipboard, marked private and cleared again"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.No,
            "a password or a template", Nothing),
        new(ConnectionId.ClipboardProgram, "clip.program", ConnectionKind.Clipboard, AskingProgram, Outside("Windows' clipboard"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.AskingProgram, StoppedBy.Ai, ConnectionAsks.ByPermission,
            "the program's text", "the clipboard's text, for a paste"),

        // ---- Other programs' windows, and Windows ----
        new(ConnectionId.Paste, "win.paste", ConnectionKind.Windows, In(WindowId.ClipboardSearch, WindowId.VaultPut), Outside("the program the user came from"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.No,
            "the keys of a paste", Nothing),
        new(ConnectionId.Selection, "win.selection", ConnectionKind.Windows,
            In(WindowId.HelpAsk, WindowId.OpenSearch, WindowId.VaultPut, WindowId.AiPick, WindowId.ListQuickAdd), Outside("the program in front"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.No,
            "a question to its window, or the keys of a copy", "the selected text"),
        new(ConnectionId.Screenshot, "win.screenshot", ConnectionKind.Windows, In(WindowId.HelpAsk), Outside("the screen"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.No,
            Nothing, "a picture"),
        // Which keys: the rows of KeyTable heard in any program.
        new(ConnectionId.GlobalKeys, "win.hotkeys", ConnectionKind.Windows, ConnectionEnd.Background, Outside("Windows: the keys it holds"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.UserOrSignIn, StoppedBy.Neither, ConnectionAsks.No,
            "the keys to hold", "that one was pressed"),
        new(ConnectionId.SignIn, "win.signin", ConnectionKind.Windows, In(WindowId.SettingsMain), Outside("Windows' list of what starts at sign-in, one entry"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.No,
            "axKit's entry", Nothing),

        // ---- The screen reader, and what is kept from being read ----
        new(ConnectionId.ScreenReaderSay, "nvda.say", ConnectionKind.ScreenReader, EveryWindow, Outside("the screen reader"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.Itself, StoppedBy.Neither, ConnectionAsks.No,
            "the words", Nothing),
        new(ConnectionId.ScreenReaderRead, "nvda.read", ConnectionKind.ScreenReader, Outside("the screen reader, and any program that reads windows"), EveryWindow,
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.Itself, StoppedBy.Neither, ConnectionAsks.No,
            Nothing, "the controls, the text, the title"),
        new(ConnectionId.ScreenReaderEnd, "nvda.end", ConnectionKind.ScreenReader, Run, Outside("the screen reader, or a process of axKit"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.WorkflowRun, StoppedBy.Neither, ConnectionAsks.ByPermission,
            "the end or a new start", Nothing),
        new(ConnectionId.HiddenInPictures, "win.hidden", ConnectionKind.Windows, Outside("every window of a protected app"), Outside("Windows"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.Itself, StoppedBy.Neither, ConnectionAsks.No,
            "that the window stays out of pictures of the screen", "whether Windows does it"),
        new(ConnectionId.CrashMemory, "win.crash", ConnectionKind.Windows, Outside("every app that holds secrets"), Outside("Windows' error reports"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.Itself, StoppedBy.Neither, ConnectionAsks.No,
            "that the memory stays out of a report", Nothing),
    ];

    /// <summary>The connections approved for after release 6, by name alone.</summary>
    public static readonly IReadOnlyList<string> LaterNames = ["net.events", "net.later", "conn.event-rules", "nvda.quiet"];

    /// <summary>The row of a connection.</summary>
    public static ConnectionRow Of(ConnectionId id) => Rows[(int)id];

    /// <summary>The table as a page of Markdown.</summary>
    public static string Page() => TablePage.Of(
        "The connections of release 6",
        ["Connection", "Kind", "From", "To", "Reaches", "At the start", "Started by", "Stopped by", "Asks", "Sent", "Comes back", "Over"],
        Rows.Select(row => (IReadOnlyList<string>)
        [
            row.Name,
            TablePage.Words(row.Kind),
            row.From.Words,
            row.To.Words,
            TablePage.Words(row.Reaches),
            TablePage.Words(row.AtStart),
            TablePage.Words(row.StartedBy),
            TablePage.Words(row.StoppedBy),
            TablePage.Words(row.Asks),
            row.Sent,
            row.ComesBack,
            TablePage.Words(row.Over),
        ])) + "\nAfter release 6, by name alone: " + string.Join(", ", LaterNames) + ".\n";
}
