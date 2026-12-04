namespace AxKit.Tests;

/// <summary>
/// The marks of the windows' commands (docs/axKit/app-kit.md AK-2, docs/axKit/mcp.md MC-3.1, MC-7.3, MC-D7): an AI tool
/// runs a command on its own word unless it is marked act, when the user is asked first. A forgotten mark would let a
/// command run unasked, so every command made in <c>src</c> states its mark, and the commands that start a program,
/// change what lies outside the window or bring in what the AI tools could not read are pinned as act. Read off the
/// sources, as <see cref="ListTests"/> does.
/// </summary>
public sealed partial class CommandMarkTests
{
    /// <summary>Commands that must stay act, by file and label as written, each with why (the review of 2026-11-11).</summary>
    private static readonly (string File, string Label, string Why)[] PinnedAct =
    [
        (Path.Combine("src", "AxFile", "FileForm.cs"), "&Open", "a file opens in its program, which may be the file itself run"),
        (Path.Combine("src", "AxFile", "FileForm.cs"), "&Delete", "deletes"),
        (Path.Combine("src", "AxFile", "FileForm.cs"), "&Paste", "copies or moves files"),
        (Path.Combine("src", "AxFile", "FileForm.cs"), "Windows men&u...", "the shell's menu runs anything"),
        (Path.Combine("src", "AxHelp", "HelpForm.cs"), "&Open the conversation", "starts Claude Code in an axClaude window (Dispatch's RunsAProgram)"),
        (Path.Combine("src", "AxHelp", "HelpForm.cs"), "Put a picture &file into the conversation...", "starts Claude Code in an axClaude window"),
        (Path.Combine("src", "AxKit.Forms", "TextEditorForm.Viewer.cs"), "Read the clipboard's &picture", "brings in the clipboard, which the AI tools could not read (MC-7.6)"),
        (Path.Combine("src", "AxGit", "GitForm.cs"), "&Stage", "changes the repository"),
        (Path.Combine("src", "AxGit", "GitForm.cs"), "&Unstage", "changes the repository"),
        (Path.Combine("src", "AxGit", "GitForm.cs"), "Stage &all", "changes the repository"),
        (Path.Combine("src", "AxGit", "GitForm.cs"), "U&nstage all", "changes the repository"),
        (Path.Combine("src", "AxGit", "GitForm.cs"), "&Commit...", "makes a commit"),
        (Path.Combine("src", "AxStart", "StartForm.cs"), "&Start", "starts a program"),
        (Path.Combine("src", "AxStart", "StartForm.cs"), "Start as &administrator", "starts a program"),
        (Path.Combine("src", "AxClaude", "MainForm.Ui.cs"), "&New session...", "starts Claude Code"),
        (Path.Combine("src", "AxClaude", "MainForm.Ui.cs"), "Force Claude to res&tart", "starts Claude Code"),
        (Path.Combine("src", "AxTerminal", "TerminalForm.Ui.cs"), "&New session...", "starts a shell"),
        (Path.Combine("src", "AxTerminal", "TerminalForm.Ui.cs"), "Res&tart shell", "starts a shell"),
        (Path.Combine("src", "AxMCP", "MCPForm.cs"), "&Call, or fetch the prompt", "runs a server's tool"),
        (Path.Combine("src", "AxCalc", "CalcForm.cs"), "&Copy answer", "writes the user's clipboard"),
        (Path.Combine("src", "AxFile", "FileForm.cs"), "Copy pat&h", "writes the user's clipboard"),
        (Path.Combine("src", "AxProcess", "ProcessForm.cs"), "&Copy line", "writes the user's clipboard"),
        (Path.Combine("src", "AxProcess", "ProcessForm.cs"), "Turn &off", "changes what starts with Windows"),
        (Path.Combine("src", "AxProcess", "ProcessForm.cs"), "Turn o&n", "changes what starts with Windows"),
    ];

    [Fact]
    public void Every_command_states_its_mark()
    {
        var root = SourceTexts.RepositoryRoot();
        var offenders = new List<string>();
        foreach (var file in Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, file);
            if (relative.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            {
                continue;
            }

            var text = File.ReadAllText(file);
            foreach (var (at, span) in Commands(text))
            {
                if (!span.Contains("Mark = CommandMark.", StringComparison.Ordinal))
                {
                    offenders.Add($"{relative}:{LineOf(text, at)}: {span.Split('\n')[0].Trim()}");
                }
            }
        }

        Assert.True(offenders.Count == 0, "A command without its Mark (an AI tool would run it unasked, MC-7.3): " + string.Join("; ", offenders));
    }

    [Fact]
    public void Commands_that_act_outside_their_window_stay_marked_act()
    {
        var root = SourceTexts.RepositoryRoot();
        foreach (var (file, label, why) in PinnedAct)
        {
            var text = File.ReadAllText(Path.Combine(root, file));
            var spans = Commands(text).Where(command => command.Span.Contains($"new Command(\"{label}\"", StringComparison.Ordinal)).ToList();
            Assert.True(spans.Count > 0, $"{file}: no command {label}");
            Assert.All(spans, command => Assert.True(command.Span.Contains("Mark = CommandMark.Act", StringComparison.Ordinal), $"{file}: {label} must be marked act: {why}"));
        }
    }

    /// <summary>
    /// Menu items outside the command list whose effect reaches past the window, by file and the text that makes them
    /// act (docs/axKit/repairs.json R-01, R-04, R-05; the review of 2026-11-13): each must keep stating act, so that an
    /// AI tool asks the user before it runs one.
    /// </summary>
    private static readonly (string File, string Text, string Why)[] PinnedActItems =
    [
        // axProcess as a navigator (2026-11-22): Delete is the item window's command, itself marked act (the next
        // line), and the two menu items that show the key state act as well.
        (Path.Combine("src", "AxKit.Forms", "ItemForm.cs"), "Shared(new Command(\"Delete\", ItemKeys.Delete, () => WithRow(DeleteRow)) { When = InNavigator, Mark = CommandMark.Act });", "a navigator's Delete archives, removes, ends a process or deletes a startup entry"),
        // axGIT as a navigator (2026-11-22): Enter on a branch switches to it and Delete discards changes, each the
        // item window's key; the menu items that show the keys state act.
        (Path.Combine("src", "AxGit", "GitForm.cs"), "Item(\"&Switch to branch\", OpenSelected, ItemKeys.Open, CommandMark.Act)", "switches the repository to another branch"),
        (Path.Combine("src", "AxGit", "GitForm.cs"), "Item(\"Disca&rd changes...\", () => WithRow(DeleteRow), ItemKeys.Delete, CommandMark.Act)", "discards changes for good"),
        (Path.Combine("src", "AxProcess", "ProcessForm.cs"), "Item(\"&End process...\", () => WithRow(DeleteRow), ItemKeys.Delete, CommandMark.Act)", "ends a process"),
        (Path.Combine("src", "AxProcess", "ProcessForm.cs"), "Item(\"&Remove...\", () => WithRow(DeleteRow), ItemKeys.Delete, CommandMark.Act)", "deletes an entry of what starts with Windows"),
        (Path.Combine("src", "AxKit.Forms", "ConsoleForm.cs"), "CommandMark.Act, SwitchFolder", "a console's recent folder starts Claude Code or a shell again"),
        (Path.Combine("src", "AxKit.Forms", "ConsoleForm.cs"), "CommandMark.Act, OpenInNewWindow", "starts Claude Code or a shell in a new window"),
        (Path.Combine("src", "AxKit.Forms", "AxKitForm.cs"), "ToggleBundleUpdateCheck()), CommandMark.Act", "turns a network contact on"),
        (Path.Combine("src", "AxKit.Forms", "AxKitForm.cs"), "OpenReports()), CommandMark.Act", "sends the unsent reports to GitHub"),
        (Path.Combine("src", "AxKit.Forms", "HotkeyForm.cs"), "}, CommandMark.Act); // Writes the user's Run key", "writes the user's Run key"),
        (Path.Combine("src", "AxKit.Forms", "WindowMenu.cs"), "app.RunsAProgram ? CommandMark.Act", "a new window of an access layer starts its program"),
        (Path.Combine("src", "AxClaude", "MainForm.Ui.cs"), "SayScreenSwitch(\"&Review answers before they go to Claude\", v);\n        }, CommandMark.Act", "the review is the user's own check of what goes to Claude"),
        (Path.Combine("src", "AxClaude", "MainForm.Ui.cs"), "}, CommandMark.Act))); // Writes into the project repository", "writes into the user's repository"),
        // The two sources of the events (docs/axClaude/events-and-grounding.md EG-9, pinned 2026-11-17).
        (Path.Combine("src", "AxClaude", "MainForm.Ui.cs"), "_settings.ClaudeHooks, SetClaudeHooks, CommandMark.Act)", "changes what Claude Code is started with"),
        (Path.Combine("src", "AxClaude", "MainForm.Ui.cs"), "_settings.GroundInSessionFile, SetGroundInSessionFile, CommandMark.Act)", "decides whether the user's conversation file is read"),
        // The source of the next window (docs/axClaude/stream-mode.md SM-9.1, pinned 2026-11-17; in Options since G0, 2026-12-01).
        (Path.Combine("src", "AxClaude", "MainForm.Ui.cs"), "!AppSettings.IsStream(_settings.ClaudeSource), SetScreenSource, CommandMark.Act)", "changes how Claude Code is started, and what it starts for its questions"),
        // The items given their marks on 2026-11-13 (R-11) whose act must never be lost.
        // axClaude FR-14: Claude Code's own settings, written into its file or sent as a command.
        (Path.Combine("src", "AxClaude", "MainForm.ClaudeCodeSettings.cs"), "CommandMark.Act); // Writes Claude Code's user settings file", "writes Claude Code's user settings file"),
        (Path.Combine("src", "AxClaude", "MainForm.ClaudeCodeSettings.cs"), "CommandMark.Act), () => AxKit.Core.Mcp.McpRun.SentText(setting.Target))); // Types a command into Claude Code", "types a slash command into Claude Code"),
        (Path.Combine("src", "AxClaude", "MainForm.Ui.cs"), "(_, _) => SendInput()) { ShortcutKeyDisplayString = \"Enter in the message field\" }, CommandMark.Act)", "sends the message field to Claude Code"),
        (Path.Combine("src", "AxClaude", "MainForm.Ui.cs"), "(_, _) => SendKey(ClaudeCodeKeys.CtrlD)), CommandMark.Act)", "types a key into Claude Code"),
        (Path.Combine("src", "AxClaude", "MainForm.Ui.cs"), "(_, _) => SendKey(ClaudeCodeKeys.ShiftUp)), CommandMark.Act)", "types a key into Claude Code"),
        (Path.Combine("src", "AxClaude", "MainForm.Ui.cs"), "(_, _) => SendKey(ClaudeCodeKeys.ShiftDown)), CommandMark.Act)", "types a key into Claude Code"),
        (Path.Combine("src", "AxTerminal", "TerminalForm.Ui.cs"), "(_, _) => SendKey(ShellTexts.EndOfInput, \"Ctrl+D sent\")), CommandMark.Act)", "types a key into the shell"),
        (Path.Combine("src", "AxKit.Forms", "AxKitForm.cs"), "(_, _) => CopyDiagnostics()), CommandMark.Act)", "writes the user's clipboard"),
        (Path.Combine("src", "AxKit.Forms", "AxKitForm.cs"), "(_, _) => StartKeyTest()), CommandMark.Act)", "takes the window's keys until the user ends the key test"),
        (Path.Combine("src", "AxKit.Forms", "AxKitForm.cs"), "(_, _) => OpenUrl(url)), CommandMark.Act)", "opens the browser"),
        (Path.Combine("src", "AxKit.Forms", "AxKitForm.cs"), "(_, _) => Close()) { ShortcutKeyDisplayString = \"Alt+F4\" }, CommandMark.Act)", "ends the window and what it runs"),
        (Path.Combine("src", "AxKit.Forms", "AxKitForm.cs"), "CommandPalette.Marked(_checkItem, CommandMark.Act)", "reaches GitHub"),
        (Path.Combine("src", "AxKit.Forms", "TextEditorForm.cs"), "_editor.Copy();\n            }\n        }) { ShortcutKeyDisplayString = \"Ctrl+C\" }, CommandMark.Act)", "writes the user's clipboard"),
        (Path.Combine("src", "AxTask", "TaskForm.Actions.cs"), "(_, _) => RunActionNamed(named)), CommandMark.Act)", "an action of a list may open the browser, start an app or run a program"),
        // axChatLocal's server (docs/axChatLocal/SPEC.md CH-10, 2026-11-30): the user's llama-server started as a program.
        (Path.Combine("src", "AxChatLocal", "ChatForm.cs"), "(_, _) => StartServer(null)), CommandMark.Act)", "starts the user's llama-server, a program"),
        (Path.Combine("src", "AxTask", "TaskForm.Actions.cs"), "() => RunActionKey(k)) { When = NotRenaming, Mark = CommandMark.Act }", "an action key may open the browser, start an app or run a program"),
        (Path.Combine("src", "AxFile", "FileForm.cs"), "Item(\"De&lete\", () => OnMarks(Delete), AxFileKeys.Delete, CommandMark.Act)", "deletes the marked entries"),
        (Path.Combine("src", "AxFile", "FileForm.Programs.cs"), "(_, _) => RunProgram(program)), CommandMark.Act)", "starts a program"),
        (Path.Combine("src", "AxMCP", "MCPForm.cs"), "Item(\"&Start, or open\", OpenSelected, ItemKeys.Open, CommandMark.Act)", "starts a server's program"),
        // The lock-down of 2026-12-03, point 6 (mcp.md MC-7): what writes the window's document or exports it is act,
        // asked first with the full path; an AI tool never writes a file without the user's yes.
        (Path.Combine("src", "AxKit.Forms", "TextEditorForm.cs"), "Item(\"&Save\", () => Save(), BundleKeys.Save, CommandMark.Act)", "writes the document's file"),
        (Path.Combine("src", "AxKit.Forms", "TextEditorForm.cs"), "new Command(\"Save\", BundleKeys.MainAction, () => Save()) { Mark = CommandMark.Act }", "writes the document's file"),
        (Path.Combine("src", "AxKit.Forms", "TextEditorForm.cs"), "new Command(\"Save &as...\", EditorKeys.SaveAs, () => SaveAs()) { Mark = CommandMark.Act }", "writes a file"),
        (Path.Combine("src", "AxCalc", "CalcForm.cs"), "Item(\"&Save history...\", SaveHistory, BundleKeys.Save, CommandMark.Act)", "writes a file"),
        (Path.Combine("src", "AxChatLocal", "ChatForm.cs"), "Item(\"&Save conversation as text...\", SaveConversation, BundleKeys.Save, CommandMark.Act)", "writes a file"),
        (Path.Combine("src", "AxClaude", "MainForm.Ui.cs"), "ExportConversation()) { ShortcutKeyDisplayString = BundleKeys.Text(BundleKeys.Save) }, CommandMark.Act)", "writes a file"),
        (Path.Combine("src", "AxTerminal", "TerminalForm.Ui.cs"), "ExportTranscript()) { ShortcutKeyDisplayString = BundleKeys.Text(BundleKeys.Save) }, CommandMark.Act)", "writes a file"),
        (Path.Combine("src", "AxGit", "GitForm.cs"), "new Command(\"Sa&ve repository hooks as text\", Keys.None, () => Do(SaveHooksAsync)) { Mark = CommandMark.Act }", "writes a file"),
    ];

    [Fact]
    public void Menu_items_that_act_outside_their_window_stay_marked_act()
    {
        var root = SourceTexts.RepositoryRoot();
        // Compared with every white space taken out of both (docs/axKit/repairs.json R-99, 2026-11-25): a line broken or
        // indented anew still matches, while a renamed label or call fails, which is when its mark is looked at again.
        static string Squeezed(string s) => string.Concat(s.Where(c => !char.IsWhiteSpace(c)));
        foreach (var (file, text, why) in PinnedActItems)
        {
            Assert.True(Squeezed(File.ReadAllText(Path.Combine(root, file))).Contains(Squeezed(text), StringComparison.Ordinal), $"{file}: must still state act ({why}); looked for: {text}. See docs/axKit/app-kit.md AK-2.5.");
        }
    }

    /// <summary>
    /// No menu item that does something on a click is made without its mark (docs/axKit/app-kit.md AK-2.5;
    /// docs/axKit/repairs.json R-11, settled 2026-11-13, when the last 160 were given theirs): a bare
    /// <c>new ToolStripMenuItem</c> with a click is wrapped in <c>CommandPalette.Marked</c> on its own line. The base's
    /// <c>Item(...)</c> takes the mark as a required argument, which the compiler holds. This test reads the source's
    /// lines and is lint: an item made another way (a click attached later) is found by the built window's own
    /// check, <c>AxKitForm.CommandProblems</c>, which every app's first script asks with <c>check commands</c> (R-37).
    /// </summary>
    [Fact]
    public void Every_menu_item_made_with_a_click_states_its_mark()
    {
        var root = SourceTexts.RepositoryRoot();
        var unmarked = new List<string>();
        foreach (var file in Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, file);
            if (relative.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            {
                continue;
            }

            var lines = File.ReadAllLines(file);
            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i];
                // WindowMenu.OpensApp marks an item that opens an app by WindowMenu.OpenMark (open, or act for an app that starts a program).
                var marked = line.Contains("CommandPalette.Marked(", StringComparison.Ordinal) || line.Contains("NeverForAiTools(", StringComparison.Ordinal) || line.Contains("OpensApp(", StringComparison.Ordinal);
                var made = line.Contains("new ToolStripMenuItem(", StringComparison.Ordinal) || line.Contains("ToolStripMenuItem", StringComparison.Ordinal) && line.Contains("=> new(", StringComparison.Ordinal);
                if (made && line.Contains("(_, _) =>", StringComparison.Ordinal) && !marked)
                {
                    unmarked.Add($"{relative}:{i + 1}");
                }
            }
        }

        Assert.True(unmarked.Count == 0, "A menu item without a mark (AK-2.5): make it a command (Add) or wrap it in CommandPalette.Marked with what it does: read, open, change, or act when it reaches outside the window. " + string.Join("; ", unmarked));
    }
    /// <summary>Every <c>new Command(…)</c> of a source with its object initializer, if it has one, and where it starts.</summary>
    private static IEnumerable<(int At, string Span)> Commands(string text)
    {
        const string Start = "new Command(";
        for (var at = text.IndexOf(Start, StringComparison.Ordinal); at >= 0; at = text.IndexOf(Start, at + 1, StringComparison.Ordinal))
        {
            var end = Closing(text, at + Start.Length - 1, '(', ')');
            var next = end + 1;
            while (next < text.Length && char.IsWhiteSpace(text[next]))
            {
                next++;
            }

            if (next < text.Length && text[next] == '{')
            {
                end = Closing(text, next, '{', '}');
            }

            yield return (at, text[at..(end + 1)]);
        }
    }

    /// <summary>The index of the bracket that closes the one at <paramref name="open"/>, string and character literals skipped.</summary>
    private static int Closing(string text, int open, char opening, char closing)
    {
        var depth = 0;
        for (var i = open; i < text.Length; i++)
        {
            var c = text[i];
            if (c is '"' or '\'')
            {
                i++;
                while (i < text.Length && text[i] != c)
                {
                    if (text[i] == '\\')
                    {
                        i++;
                    }

                    i++;
                }

                continue;
            }

            if (c == opening)
            {
                depth++;
            }
            else if (c == closing && --depth == 0)
            {
                return i;
            }
        }

        throw new InvalidOperationException($"No closing {closing} after index {open}");
    }

    private static int LineOf(string text, int index) => text.AsSpan(0, index).Count('\n') + 1;
}
