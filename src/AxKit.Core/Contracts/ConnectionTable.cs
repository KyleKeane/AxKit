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
        // A title of the kind and the version, and one JSON object: in the clear the format, the install id, the version, the
        // kind, a fingerprint of the key and the method, and sealed the report. The maintainer's tools read exactly that form. Its
        // size tells about how long the report is.
        new(ConnectionId.Report, "net.report", ConnectionKind.Network, In(WindowId.NetworkMain), Outside("GitHub, the private reports repository"),
            Reaches.Internet, AtStart.Shut, StartedBy.User, StoppedBy.Network, ConnectionAsks.EachTime,
            "the sealed report, the install id, the version, the kind", "that it was taken", Over.Https),
        // One small model, one pinned file, its size and its licence said first. Which model is open.
        new(ConnectionId.ModelGet, "net.model-get", ConnectionKind.Network, In(WindowId.NetworkMain), Outside("Hugging Face"),
            Reaches.Internet, AtStart.ShutEachTime, StartedBy.User, StoppedBy.Network, ConnectionAsks.EachTime,
            "the request for the file", "the model, checked by its length and SHA-256", Over.Https),
        // The server's key goes to that server alone and to no log, and rests in axAI's encrypted file. No proxy is used, no
        // redirect followed and no cookie kept, and nothing is sent while the window is idle.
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
        // Its own command takes the entry of the user's account away first, since one of another build would stay, then adds this
        // program file. Only a new session of Claude Code sees it, and its error is said as it is.
        new(ConnectionId.ClaudeAdd, "prog.claude-add", ConnectionKind.Program, In(WindowId.AiChat), Outside("Claude Code, its list of MCP servers"),
            Reaches.Anywhere, AtStart.Shut, StartedBy.User, StoppedBy.Either, ConnectionAsks.Once,
            "the entry of axKit Tools", "what the program says"),
        new(ConnectionId.McpServer, "prog.mcp-server", ConnectionKind.Program, In(WindowId.AiChat), Outside("an MCP server made by others"),
            Reaches.Anywhere, AtStart.Shut, StartedBy.User, StoppedBy.Either, ConnectionAsks.OnceForEachLine,
            "the calls with their values", "the results"),
        // Its key is made for the one start and handed in its environment, never on its command line, and kept nowhere. It
        // listens on this computer alone; where it listens anywhere else, or that cannot be told, it is stopped (the assistant's).
        new(ConnectionId.Llama, "prog.llama", ConnectionKind.Program, In(WindowId.AiChat), Outside("llama-server, on this computer"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Ai, ConnectionAsks.EachTime,
            "its options, a fresh key, a free port chosen at each start, downloads off", "whether it is ready"),
        // A switch on the page of axAI that sets up a model on this computer, off at first, with its disclaimer: a
        // convenience and a best attempt to stop obvious leaks of this one program, and no promise (the maintainer,
        // 2027-01-01). Turned off, it takes the rule away, asked the same way.
        new(ConnectionId.Firewall, "prog.firewall",ConnectionKind.Program, In(WindowId.AiChat), Outside("Windows PowerShell, as administrator"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.EachTime,
            "one rule that blocks the model's server from the network", Nothing),
        // KeePassXC is not among the programs it installs: release 6 opens no KeePass file. The package of the model's server is
        // ggml.llamacpp, in winget's own source.
        new(ConnectionId.Installer, "prog.installer", ConnectionKind.Program, In(WindowId.NetworkMain), Outside("winget, or Claude Code's install script"),
            Reaches.Internet, AtStart.ShutEachTime, StartedBy.User, StoppedBy.Network, ConnectionAsks.EachTime,
            "the name of the package", "the installed program"),
        // Afterwards the background process starts by itself, and of the windows axNetwork alone opens, with the new version.
        // Windows PowerShell runs the script with the execution policy bypassed, and only after the signature held.
        new(ConnectionId.UpdateRun, "prog.update-run", ConnectionKind.Program, In(WindowId.NetworkMain), Outside("the release's install script, then the new AxKit.exe"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.EachTime,
            "the release that was downloaded and checked", "whether it ended well"),
        // The switch for the network does not stop it, and axKit says so as the switch is turned off.
        new(ConnectionId.Shell, "prog.shell", ConnectionKind.Program, In(WindowId.TerminalMain), Outside("the user's shell"),
            Reaches.Anywhere, AtStart.Shut, StartedBy.User, StoppedBy.Neither, ConnectionAsks.OnceForEachLine,
            "the user's whole environment with three variables of axKit's, the keys and the lines", "its output"),
        // An address goes to the browser: Windows' request, never the app's.
        new(ConnectionId.WindowsOpens, "prog.windows", ConnectionKind.Program, EveryWindow,
            Outside("Windows: the browser, a file's program, Explorer, Open with, Properties, the shell menu, the Store, Windows' settings"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.No,
            "a path or an address", Nothing),
        // Asked each time, the whole address in the question, starting on a deny (the maintainer, 2027-01-01).
        new(ConnectionId.ProgramToAddress, "prog.address", ConnectionKind.Program, AskingProgram, Outside("Windows: the browser, with one address"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.AskingProgram, StoppedBy.Either, ConnectionAsks.ByPermission,
            "the address, shown whole in the question", "whether it was opened"),
        // The only request to the network a workflow makes. With a text filled in it is asked every time, in its last form
        // (WorkflowStepTable). It is the one start that may carry the selected text, and its question shows it.
        new(ConnectionId.FlowToAddress, "prog.flow-address", ConnectionKind.Program, In(WindowId.WorkflowMain), Outside("Windows: the browser, with one address"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.WorkflowRun, StoppedBy.NetworkAndAiWhereAnAiStartedIt, ConnectionAsks.ByPermission,
            "the address, shown whole in the question with the selected text in it", "whether it was opened", Carries: Carried.Selection),
        new(ConnectionId.UsersProgram, "prog.user-program", ConnectionKind.Program, In(WindowId.FileFolder, WindowId.OpenSearch), Outside("a program the user picked"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.No,
            "the paths", Nothing),
        // The background process starts it for a picture axHelp took: axHelp itself starts no program. Such a picture is to
        // stay in memory. The reader takes a path today, and the way without a file is not tried.
        new(ConnectionId.TextReader, "prog.ocr", ConnectionKind.Program, InAndBackground(WindowId.ReadViewer), Outside("Windows' text reader, through Windows PowerShell"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.No,
            "axHelp's picture, from memory and never as a path (untried); of a picture that is a file in axRead, its path", "the text in it", Carries: Carried.Picture),
        new(ConnectionId.Service, "prog.service", ConnectionKind.Program, In(WindowId.SettingsMain), Outside("a service of Windows"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.No,
            "the start", "whether it runs"),
        // The selected text never goes on the command line by which axKit starts a program, here or in any other start:
        // every program of the user can read one. An address of a workflow is the one exception (FlowToAddress); what a run
        // of a workflow types into axTerminal is a command of the user's own (FlowToTerminal).
        new(ConnectionId.AxKit, "prog.axkit", ConnectionKind.Program, EveryWindow, Outside("AxKit.exe: another window, or a hidden app"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.UserOrSignIn, StoppedBy.Neither, ConnectionAsks.No,
            "the app and a path", Nothing),
        // By the user's own key alone, and after a grave alert (AlertKind.EveryTime), which says that everything the app
        // starts gets the same rights (the maintainer, 2027-01-01). Windows asks after it.
        new(ConnectionId.AxKitAsAdministrator, "prog.axkit-admin", ConnectionKind.Program, In(WindowId.OpenSearch), Outside("AxKit.exe, as administrator: an app of axKit"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.EachTime,
            "the app", Nothing),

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
        // AxKit.exe started with the word mcp is the connector, the program behind axKit Tools: it has no window and is no app.
        new(ConnectionId.FlowBroker, "conn.broker-flow", ConnectionKind.Pipe, In(WindowId.WorkflowMain), Outside("the AxKit.exe mcp of its own run"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.WorkflowRun, StoppedBy.Neither, ConnectionAsks.No,
            "the run's own secret, the calls", "the answers"),
        new(ConnectionId.HelpToWindow, "conn.axhelp-window", ConnectionKind.Pipe, In(WindowId.HelpAsk), EveryWindow,
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.ByPermission,
            "a command, the answers to its own question, the request to be let in", "an outcome"),
        // A window of axKit's makes its own picture for axHelp; one of a protected app makes none.
        new(ConnectionId.OwnPicture, "conn.own-picture", ConnectionKind.Pipe, In(WindowId.HelpPick), EveryWindow,
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.PartOfAnother, StoppedBy.Neither, ConnectionAsks.No,
            "that a picture of it is wanted", "its picture, with what it holds as private covered; of a protected app's window, none", Carries: Carried.Picture),
        // One way, and it stands in the message field: the user sends it. A picture never goes.
        new(ConnectionId.HelpToAi, "conn.axhelp-ai", ConnectionKind.Pipe, In(WindowId.HelpAsk), In(WindowId.AiChat),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Ai, ConnectionAsks.EachTime,
            "the request, the selected text", Nothing, Carries: Carried.Selection),
        // At Shift+Enter, as a quote in the message field, or at Control+N in that of a new one: the user sends it. No key sends from another program.
        new(ConnectionId.KeyToAi, "conn.key-ai", ConnectionKind.Pipe, In(WindowId.AiPick), In(WindowId.AiChat),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Ai, ConnectionAsks.EachTime,
            "the selected text", Nothing, Carries: Carried.Selection),
        new(ConnectionId.FlowToWindow, "conn.flow-window", ConnectionKind.Pipe, In(WindowId.WorkflowMain), Outside("an ordinary window the user has open"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.WorkflowRun, StoppedBy.AiWhereAnAiStartedIt, ConnectionAsks.ByPermission,
            "commands by their names", "an outcome; what that window said only where every permission of it is on"),
        // Asked at the step itself, by its level (WorkflowStepTable): a line that never changes once, and then remembered; a
        // line with a text filled in every time, in its last form, and what was shown is what runs, letter for letter.
        new(ConnectionId.FlowToTerminal, "conn.flow-terminal", ConnectionKind.Pipe, In(WindowId.WorkflowMain), In(WindowId.TerminalMain),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.WorkflowRun, StoppedBy.NetworkAndAiWhereAnAiStartedIt, ConnectionAsks.ByPermission,
            "a command line, by one function, shown whole in the question with the selected text in it", "its output", Carries: Carried.Selection),
        // A built-in one is run by the shared runner, never through axWorkflow's window.
        new(ConnectionId.HelpToFlow, "conn.axhelp-flow", ConnectionKind.Pipe, In(WindowId.HelpAsk), In(WindowId.WorkflowMain),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.ByPermission,
            "the name of a workflow offered to axHelp", "an outcome"),
        // The user's own hands on a row of axHelp's list; while its database is locked, the master password is asked first.
        new(ConnectionId.HelpRowToFlow, "conn.axhelp-row", ConnectionKind.Pipe, In(WindowId.HelpPick), In(WindowId.WorkflowMain),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.No,
            "the name of a workflow shown in axHelp's list", "an outcome"),
        new(ConnectionId.AiToFlow, "conn.ai-flow", ConnectionKind.Pipe, In(WindowId.AiChat), In(WindowId.WorkflowMain),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.AskingProgram, StoppedBy.Ai, ConnectionAsks.ByPermission,
            "the name of a workflow offered to AI, its values", "an outcome, never its steps"),
        // Only a utility whose mark for AI the user turned on (UtilityTable).
        new(ConnectionId.AiToUtility, "conn.ai-util", ConnectionKind.Pipe, In(WindowId.AiChat), In(WindowId.UtilitiesMain),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.AskingProgram, StoppedBy.Ai, ConnectionAsks.ByPermission,
            "a value", "a value"),
        // No door: the AI leaves an ordinary file, and the user's own hands open it in axWorkflow.
        new(ConnectionId.AiDraft, "conn.ai-draft", ConnectionKind.Pipe, Outside("an ordinary file an AI wrote"), In(WindowId.WorkflowMain),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Ai, ConnectionAsks.EachTime,
            "one workflow, which waits as a draft", Nothing),
        new(ConnectionId.Inbox, "conn.inbox", ConnectionKind.Pipe, In(WindowId.InboxList), EveryWindow,
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.EachTime,
            "the answer the user's own key gave", "the requests that wait there, an outcome; of a hidden window the app and the kind of what arrived"),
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
        // The process starts by itself after an update and after the computer starts, so that the keys work.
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
        // Tab from one search window to the next (WindowTable.SearchRound). No row of one is ever shown in another.
        new(ConnectionId.SearchRound, "conn.search-round", ConnectionKind.Pipe, In([.. WindowTable.SearchRound]), In([.. WindowTable.SearchRound]),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.No,
            "the words in the field, and the selected text taken as the first search opened", Nothing, Carries: Carried.Selection),
        // At Shift+Enter the selected text is the variable of a workflow that uses it; at Enter nothing of it goes
        // (WorkflowTextTable).
        new(ConnectionId.SearchToFlow, "conn.search-flow", ConnectionKind.Pipe, In(WindowId.WorkflowSearch), In(WindowId.WorkflowMain),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.ByPermission,
            "the name of a workflow, the selected text as its variable", "an outcome", Carries: Carried.Selection),
        // At Shift+Enter an item of the list, at Control+N the form of a new one, which the user sends.
        new(ConnectionId.PickToList, "conn.pick-list", ConnectionKind.Pipe, In(WindowId.ListPick), In(WindowId.ListLists, WindowId.ListQuickAdd),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.No,
            "the list, the selected text", "whether it was added", Carries: Carried.Selection),
        // At the row Ask alone (WindowTable.HelpRowsWithTheSelection); at any other the selected text is forgotten.
        new(ConnectionId.PickToHelp, "conn.pick-axhelp", ConnectionKind.Pipe, In(WindowId.HelpPick), In(WindowId.HelpAsk),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.No,
            "what was typed, the selected text; at the other rows, the text that was read", Nothing, Carries: Carried.Selection),
        // To the background process, which starts the reader (TextReader). Whether the reader takes it from memory is untried.
        new(ConnectionId.PictureToReader, "conn.axhelp-reader", ConnectionKind.Pipe, In(WindowId.HelpPick), ConnectionEnd.Background,
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.PartOfAnother, StoppedBy.Neither, ConnectionAsks.No,
            "axHelp's picture, in memory and never as a path on the disk", "the text in it", Carries: Carried.Picture),

        // ---- Window messages. None carries who asks, and nothing is allowed on one's word. ----
        new(ConnectionId.HandOver, "msg.hand-over", ConnectionKind.Message, Outside("a second start of an app"), EveryWindow,
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.No,
            "open, play, add or show, with paths or the name of a row", "taken or not"),
        // The window that says the line puts "axKit Tools" before it itself, never the sender: any program of the account can send
        // the message, and it must not be heard as the window's own words.
        new(ConnectionId.SaidInFront, "msg.said", ConnectionKind.Message, EveryWindow, EveryWindow,
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.AskingProgram, StoppedBy.Neither, ConnectionAsks.No,
            "one line for the window in front to say", Nothing),
        new(ConnectionId.ReadAgain, "msg.door", ConnectionKind.Message, EveryWindow, EveryWindow,
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.No,
            "read your permissions again, or your settings", Nothing),

        // ---- The clipboard; no password is ever put on it ----
        // A copy of which it cannot be told whether it is private counts as private.
        new(ConnectionId.ClipboardHistory, "clip.history", ConnectionKind.Clipboard, In(WindowId.ClipboardSearch), Outside("Windows' clipboard"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.Itself, StoppedBy.Neither, ConnectionAsks.No,
            Nothing, "every copied text but a private one, kept in memory alone"),
        new(ConnectionId.ClipboardCopy, "clip.copy", ConnectionKind.Clipboard, EveryWindow, Outside("Windows' clipboard"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.No,
            "text or files", Nothing),
        new(ConnectionId.ClipboardSecret, "clip.secret", ConnectionKind.Clipboard, In(WindowId.VaultMain, WindowId.VaultPut), Outside("Windows' clipboard, marked private and cleared again"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.No,
            "a template or a user name", Nothing),
        new(ConnectionId.ClipboardProgram, "clip.program", ConnectionKind.Clipboard, AskingProgram, Outside("Windows' clipboard"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.AskingProgram, StoppedBy.Ai, ConnectionAsks.ByPermission,
            "the program's text", "the clipboard's text, for a paste"),

        // ---- Other programs' windows, and Windows ----
        new(ConnectionId.Paste, "win.paste", ConnectionKind.Windows, In(WindowId.ClipboardSearch, WindowId.VaultPut), Outside("the program the user came from"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.No,
            "the keys of a paste; from axVault's search, of a user name, or of a template with the selected text in it", Nothing, Carries: Carried.Selection),
        // Where it fails, that is said, and nothing else is tried.
        new(ConnectionId.PasswordSet, "win.password", ConnectionKind.Windows, In(WindowId.VaultPut), Outside("the password field the user came from"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.No,
            "one password, set straight into the field", "whether it was set", Carries: Carried.Password),
        // One rule for every key that takes it (the maintainer, 2027-01-01). None from a password field, whatever the answer.
        // The window says what it brought. Where the program gives none, axKit says that it found no selected text: it never
        // presses the keys of a copy in another program, and the clipboard is left alone (the maintainer, 2027-01-01).
        new(ConnectionId.Selection, "win.selection", ConnectionKind.Windows,
            In(WindowId.HelpPick, WindowId.OpenSearch, WindowId.VaultPut, WindowId.AiPick, WindowId.ListPick, WindowId.WorkflowSearch), Outside("the program in front"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.FirstInAProtectedApp,
            "a question to its window, and never a key", "the selected text, or that none was found; of a hidden field nothing", Carries: Carried.Selection),
        // What a window of another program shows is not judged, and is in the picture as it is.
        // As the user chooses its row in axHelp's list. A window of axKit's gives its own (OwnPicture), and of the whole
        // screen every one on it covers what it would cover there.
        new(ConnectionId.Screenshot, "win.screenshot", ConnectionKind.Windows, In(WindowId.HelpPick), Outside("the screen"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.No,
            Nothing,
            "a picture of the window the user came from, or of the whole screen where the user chose it, in memory alone; on the whole screen every axKit window has what it holds as private covered, as in its own picture, and a protected one is left out",
            Carries: Carried.Picture),
        // The place Open windows of axOpen's round. That the list is of axKit's own windows is the assistant's reading.
        new(ConnectionId.OpenWindows, "win.open-windows", ConnectionKind.Windows, In(WindowId.OpenWindows), Outside("Windows: axKit's windows that are open"),
            Reaches.ThisComputer, AtStart.NoEntry, StartedBy.User, StoppedBy.Neither, ConnectionAsks.No,
            "that the window chosen comes to the front", "the title of each; of a protected app's, and of one in which something encrypted is unlocked, the app's name alone"),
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

    /// <summary>The connections approved for after release 6, by name alone. net.events is the sending of events to a receiver, whose rule stands in <see cref="WorkflowStepId.EventToAReceiver"/>.</summary>
    public static readonly IReadOnlyList<string> LaterNames = ["net.events", "net.later", "conn.event-rules", "nvda.quiet"];

    /// <summary>
    /// What is decided of the connections of the planned apps, and nothing more: what each reaches, through axNetwork, shut
    /// until the user opens it. None of them is made.
    /// </summary>
    public static readonly IReadOnlyList<PlannedConnectionRow> Planned =
    [
        new(PlannedConnectionId.BrowsePages, PlannedAppId.Browse, "pages of the web", AtStart.Shut, "D-926"),
        new(PlannedConnectionId.MailAndMessages, PlannedAppId.Mail, "services of mail and of messages", AtStart.Shut, "D-926"),
    ];

    /// <summary>The row of a connection.</summary>
    public static ConnectionRow Of(ConnectionId id) => Rows[(int)id];

    /// <summary>The table as a page of Markdown.</summary>
    public static string Page() => TablePage.Of(
        "The connections of release 6",
        ["Connection", "Kind", "From", "To", "Reaches", "At the start", "Started by", "Stopped by", "Asks", "Sent", "Comes back", "Over", "Carries"],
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
            TablePage.Words(row.Carries),
        ])) + "\nAfter release 6, by name alone: " + string.Join(", ", LaterNames) + ".\n";

    /// <summary>The connections of the planned apps as a page of Markdown.</summary>
    public static string PlannedPage() => TablePage.Of(
        "The connections of the planned apps",
        ["App", "To", "At the start"],
        Planned.Select(row => (IReadOnlyList<string>)[AppTable.Planned.Single(app => app.Id == row.App).Name, row.To, TablePage.Words(row.AtStart)]));
}
