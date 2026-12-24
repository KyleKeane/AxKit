namespace AxKit.Tests;

/// <summary>
/// The marks of the windows' commands (docs/axKit/app-kit.md AK-2, docs/axKit/mcp.md MC-3.1, MC-7.3, MC-D7): a program
/// runs a command through axKit Tools on its own word unless it is marked act, when the user is asked first. A forgotten mark would let a
/// command run unasked, so every command made in <c>src</c> states its mark, and the commands that start a program,
/// change what lies outside the window or bring in what axKit Tools could not read are pinned as act. Read off the
/// sources, as <see cref="ListTests"/> does.
/// </summary>
[Trait("Holds", "tools-door")]
public sealed partial class CommandMarkTests
{
    /// <summary>Commands that must stay act, by file and label as written, each with why.</summary>
    private static readonly (string File, string Label, string Why)[] PinnedAct =
    [
        (Path.Combine("src", "AxFile", "FileForm.cs"), "&Open", "a file opens in its program, which may be the file itself run"),
        (Path.Combine("src", "AxFile", "FileForm.cs"), "&Delete", "deletes"),
        (Path.Combine("src", "AxFile", "FileForm.cs"), "&Paste", "copies or moves files"),
        // The stricter of the two marks it had until 2026-12-19 (open in Context, act in Context, Selection): it starts
        // axMedia on the entries, or hands them to the axMedia that runs.
        (Path.Combine("src", "AxFile", "FileForm.cs"), "Add to axMedia's &queue", "starts axMedia, a window of its own, with the entries"),
        (Path.Combine("src", "AxFile", "FileForm.cs"), "Windows men&u...", "the shell's menu runs anything"),
        (Path.Combine("src", "AxHelp", "HelpForm.cs"), "&Open the conversation", "starts Claude Code in an axChatCloud window (Dispatch's RunsAProgram)"),
        (Path.Combine("src", "AxHelp", "HelpForm.cs"), "Put a picture &file into the conversation...", "starts Claude Code in an axChatCloud window"),
        (Path.Combine("src", "AxKit.Forms", "TextEditorForm.Viewer.cs"), "Read the clipboard's &picture", "brings in the clipboard, which axKit Tools could not read (MC-7.6)"),
        (Path.Combine("src", "AxPass", "PassForm.cs"), "&Refresh", "runs KeePassXC's tool, a program, with the master password on its input"),
        (Path.Combine("src", "AxPass", "PassForm.cs"), "Unlock", "a key alone: its notice's master password goes to KeePassXC's tool, a program"),
        (Path.Combine("src", "AxKit.Forms", "TextEditorForm.Viewer.cs"), "Re&load", "for a picture starts Windows PowerShell to read its text"),
        (Path.Combine("src", "AxStart", "StartForm.cs"), "&Start", "starts a program"),
        (Path.Combine("src", "AxStart", "StartForm.cs"), "Start as &administrator", "starts a program"),
        (Path.Combine("src", "AxChatCloud", "MainForm.Ui.cs"), "&New session...", "starts Claude Code"),
        (Path.Combine("src", "AxChatCloud", "MainForm.Ui.cs"), "Force Claude to res&tart", "starts Claude Code"),
        (Path.Combine("src", "AxTerminal", "TerminalForm.Ui.cs"), "&New session...", "starts a shell"),
        (Path.Combine("src", "AxTerminal", "TerminalForm.Ui.cs"), "Res&tart shell", "starts a shell"),
        (Path.Combine("src", "AxMCP", "MCPForm.cs"), "&Call, or fetch the prompt", "runs a server's tool"),
        (Path.Combine("src", "AxCalc", "CalcForm.cs"), "&Copy answer", "writes the user's clipboard"),
        (Path.Combine("src", "AxFile", "FileForm.cs"), "Copy &path", "writes the user's clipboard"),
        (Path.Combine("src", "AxProcess", "ProcessForm.cs"), "&Copy line", "writes the user's clipboard"),
        (Path.Combine("src", "AxProcess", "ProcessForm.cs"), "Turn &off", "changes what starts with Windows"),
        (Path.Combine("src", "AxProcess", "ProcessForm.cs"), "Turn o&n", "changes what starts with Windows"),
        // Without a question a tool runs only what views the window and what Ctrl+Z undoes in it (mcp.md MC-7): these
        // take away what no Ctrl+Z brings back.
        (Path.Combine("src", "AxTerminal", "TerminalForm.Ui.cs"), "&Clear transcript", "empties the transcript, the user's record of what ran, with no undo"),
        (Path.Combine("src", "AxChatCloud", "MainForm.Ui.cs"), "&Clear the conversation", "takes away the conversation with Claude, which no Ctrl+Z brings back: the window's own question is the user's yes (FR-2.13)"),
        (Path.Combine("src", "AxChatLocal", "ChatForm.cs"), "S&top the reply", "cancels the user's request, as axChatCloud's Interrupt does"),
        (Path.Combine("src", "AxKit.Forms", "TextEditorForm.cs"), "&Undo", "the next change empties the redo side, and what Undo took back is gone"),
        (Path.Combine("src", "AxKit.Forms", "ItemForm.cs"), "Undo", "an item window has no redo"),
        (Path.Combine("src", "AxCalc", "CalcForm.cs"), "&Answer", "may set a variable, which no Ctrl+Z takes back"),
        // Commands that open the window's own question, whose answers drop or write what the user has: the tool's
        // question comes first.
        (Path.Combine("src", "AxKit.Forms", "TextEditorForm.cs"), "&New", "on unsaved changes asks Save or Don't save"),
        (Path.Combine("src", "AxChatLocal", "ChatForm.cs"), "&New conversation...", "on a conversation kept nowhere asks to drop it for good"),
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

        Assert.True(offenders.Count == 0, "A command without its Mark (a program would run it through axKit Tools unasked, MC-7.3): " + string.Join("; ", offenders));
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
    /// act: each must keep stating act, so that a run through axKit Tools asks the user before it runs one.
    /// </summary>
    private static readonly (string File, string Text, string Why)[] PinnedActItems =
    [
        // axProcess as a navigator: Delete is the item window's command, itself marked act (the next line), and the two
        // menu items that show the key state act as well.
        (Path.Combine("src", "AxKit.Forms", "ItemForm.cs"), "Shared(KeyKind.Acts, new Command(\"Delete\", ItemKeys.Delete, () => WithRow(DeleteRow)) { When = InNavigator, Mark = CommandMark.Act });", "a navigator's Delete archives, removes, ends a process or deletes a startup entry"),
        (Path.Combine("src", "AxProcess", "ProcessForm.cs"), "Item(\"&End process...\", () => WithRow(DeleteRow), ItemKeys.Delete, CommandMark.Act)", "ends a process"),
        (Path.Combine("src", "AxProcess", "ProcessForm.cs"), "Item(\"&Remove...\", () => WithRow(DeleteRow), ItemKeys.Delete, CommandMark.Act)", "deletes an entry of what starts with Windows"),
        // mcp.md MC-7.0, the gate: a command that opens a notice whose answers drop or write what the user has is act.
        // Each Details notice offers what ends a process, starts or stops a service, or changes what starts with Windows.
        (Path.Combine("src", "AxProcess", "ProcessForm.cs"), "_processMenu.DropDownItems.Add(CommandPalette.ForOneRow(Item(\"&Details\", OpenSelected, ItemKeys.Open, CommandMark.Act)));", "its notice offers End process"),
        (Path.Combine("src", "AxProcess", "ProcessForm.cs"), "_serviceMenu.DropDownItems.Add(Item(\"&Details\", OpenSelected, ItemKeys.Open, CommandMark.Act));", "its notice offers Start, Stop and Restart"),
        (Path.Combine("src", "AxProcess", "ProcessForm.cs"), "_startupMenu.DropDownItems.Add(CommandPalette.ForOneRow(Item(\"&Details\", OpenSelected, ItemKeys.Open, CommandMark.Act)));", "its notice offers Turn off or Turn on, and Remove"),
        // mcp.md MC-3.1 and MC-D7: on a running server's level it sends the server requests for its lists.
        (Path.Combine("src", "AxMCP", "MCPForm.cs"), "Item(\"&Refresh\", () => Refresh(announce: true), ItemKeys.Refresh, CommandMark.Act)", "sends a running server requests for its lists"),
        (Path.Combine("src", "AxKit.Forms", "ConsoleForm.cs"), "CommandMark.Act, SwitchFolder", "a console's recent folder starts Claude Code or a shell again"),
        (Path.Combine("src", "AxKit.Forms", "ConsoleForm.cs"), "CommandMark.Act, OpenInNewWindow", "starts Claude Code or a shell in a new window"),
        (Path.Combine("src", "AxKit.Forms", "AxKitForm.cs"), "ToggleBundleUpdateCheck()), CommandMark.Act", "turns a network contact on"),
        (Path.Combine("src", "AxKit.Forms", "AxKitForm.cs"), "OpenReports()), CommandMark.Act", "sends the unsent reports to GitHub"),
        (Path.Combine("src", "AxKit.Forms", "HotkeyForm.cs"), "}, CommandMark.Act); // Writes the user's Run key", "writes the user's Run key"),
        (Path.Combine("src", "AxKit.Forms", "WindowMenu.cs"), "app.RunsAProgram ? CommandMark.Act", "a new window of an access layer starts its program"),
        (Path.Combine("src", "AxChatCloud", "MainForm.Ui.cs"), "}, CommandMark.Act))); // Writes into the project repository", "writes into the user's repository"),
        // Items whose act must never be lost.
        // axChatCloud FR-14: Claude Code's own settings, sent as a command.
        (Path.Combine("src", "AxChatCloud", "MainForm.ClaudeCodeSettings.cs"), "CommandMark.Act), () => AxKit.Core.Mcp.McpRun.SentText(setting.Target))); // Types a command into Claude Code", "types a slash command into Claude Code"),
        (Path.Combine("src", "AxChatCloud", "MainForm.Ui.cs"), "(_, _) => SendInput()) { ShortcutKeyDisplayString = \"Enter in the message field\" }, CommandMark.Act)", "sends the message field to Claude Code"),
        (Path.Combine("src", "AxTerminal", "TerminalForm.Ui.cs"), "(_, _) => SendKey(ShellTexts.EndOfInput, \"Ctrl+D sent\")), CommandMark.Act)", "types a key into the shell"),
        (Path.Combine("src", "AxKit.Forms", "AxKitForm.cs"), "(_, _) => CopyDiagnostics()), CommandMark.Act)", "writes the user's clipboard"),
        (Path.Combine("src", "AxKit.Forms", "AxKitForm.cs"), "(_, _) => StartKeyTest()), CommandMark.Act)", "takes the window's keys until the user ends the key test"),
        (Path.Combine("src", "AxKit.Forms", "AxKitForm.cs"), "(_, _) => OpenUrl(url)), CommandMark.Act)", "opens the browser"),
        (Path.Combine("src", "AxKit.Forms", "AxKitForm.cs"), "(_, _) => Close()) { ShortcutKeyDisplayString = \"Alt+F4\" }, CommandMark.Act)", "ends the window and what it runs"),
        (Path.Combine("src", "AxKit.Forms", "AxKitForm.cs"), "CommandPalette.Marked(_checkItem, CommandMark.Act)", "reaches GitHub"),
        (Path.Combine("src", "AxKit.Forms", "TextEditorForm.cs"), "_editor.Copy();\n            }\n        }) { ShortcutKeyDisplayString = \"Ctrl+C\" }, CommandMark.Act)", "writes the user's clipboard"),
        (Path.Combine("src", "AxTask", "TaskForm.Actions.cs"), "(_, _) => RunActionNamed(named)), CommandMark.Act)", "an action of a list may open the browser, start an app or run a program"),
        // axChatLocal's server (docs/axChatLocal/SPEC.md CH-10): the user's llama-server started as a program.
        (Path.Combine("src", "AxChatLocal", "ChatForm.cs"), "(_, _) => StartTheServer()), CommandMark.Act)", "starts the user's llama-server, a program"),
        // Session, Saved connections (CH-2.1): an item starts the user's llama-server or reaches a server; a program's
        // word through axKit Tools to choose one asks the user first, which this mark alone gives.
        (Path.Combine("src", "AxChatLocal", "ChatForm.Connections.cs"), "\"&No saved connections\", CommandMark.Act, OpenSaved)", "a saved connection starts the user's llama-server or reaches a server"),
        (Path.Combine("src", "AxTask", "TaskForm.Actions.cs"), "() => RunActionKey(k)) { When = NotRenaming, Mark = CommandMark.Act }", "an action key may open the browser, start an app or run a program"),
        (Path.Combine("src", "AxFile", "FileForm.Programs.cs"), "(_, _) => RunProgram(program)), CommandMark.Act)", "starts a program"),
        (Path.Combine("src", "AxMCP", "MCPForm.cs"), "Item(\"&Start, or open\", OpenSelected, ItemKeys.Open, CommandMark.Act)", "starts a server's program"),
        (Path.Combine("src", "AxMCP", "MCPForm.cs"), "Item(\"&Add server...\", NewItem, ItemKeys.New, CommandMark.Act)", "its form adds a server kept in the settings, which no tool's Ctrl+Z takes back"),
        // mcp.md MC-7: what writes the window's document or exports it is act, asked first with the full path; a run
        // through axKit Tools never writes a file without the user's yes.
        (Path.Combine("src", "AxKit.Forms", "TextEditorForm.cs"), "Item(\"&Save\", () => Save(), BundleKeys.Save, CommandMark.Act)", "writes the document's file"),
        (Path.Combine("src", "AxKit.Forms", "TextEditorForm.cs"), "new Command(\"Save\", BundleKeys.MainAction, () => Save()) { Mark = CommandMark.Act }", "writes the document's file"),
        (Path.Combine("src", "AxKit.Forms", "TextEditorForm.cs"), "new Command(\"Save &as...\", EditorKeys.SaveAs, () => SaveAs()) { Mark = CommandMark.Act }", "writes a file"),
        (Path.Combine("src", "AxCalc", "CalcForm.cs"), "Item(\"&Save history...\", SaveHistory, BundleKeys.Save, CommandMark.Act)", "writes a file"),
        (Path.Combine("src", "AxChatLocal", "ChatForm.cs"), "Item(\"&Save conversation as text...\", SaveConversation, BundleKeys.Save, CommandMark.Act)", "writes a file"),
        (Path.Combine("src", "AxChatCloud", "MainForm.Ui.cs"), "ExportConversation()) { ShortcutKeyDisplayString = BundleKeys.Text(BundleKeys.Save) }, CommandMark.Act)", "writes a file"),
        (Path.Combine("src", "AxTerminal", "TerminalForm.Ui.cs"), "ExportTranscript()) { ShortcutKeyDisplayString = BundleKeys.Text(BundleKeys.Save) }, CommandMark.Act)", "writes a file"),
        // mcp.md MC-7: without a question a tool runs only what views the window and what Ctrl+Z undoes in it. An item
        // window has no redo, so its Undo takes a step away for good; axMedia has no undo at all.
        (Path.Combine("src", "AxTask", "TaskForm.cs"), "CommandPalette.ActsOnNoSelection(Item(\"&Undo\", Undo, ItemKeys.Undo, CommandMark.Act))", "a step taken back is gone: no redo"),
        (Path.Combine("src", "AxMedia", "MediaForm.cs"), "new ToolStripMenuItem(\"&Clear queue\", null, (_, _) => ClearQueue()), CommandMark.Act)", "stops playback and empties the queue, with no undo"),
        (Path.Combine("src", "AxCalc", "CalcForm.cs"), "new ToolStripMenuItem(\"Clear va&riables...\", null, (_, _) => ClearVariables()), CommandMark.Act)", "opens the question whose Clear takes the variables away for good"),
        // axMCP: an argument a tool sets is sent by the user's own Call, and no Ctrl+Z takes it back.
        (Path.Combine("src", "AxMCP", "MCPForm.cs"), "CommandPalette.Carrying(Item(\"&Change...\", ChangeField, ItemKeys.Open, CommandMark.Act), ArgumentPayload)", "sets an argument the user's Call sends"),
        (Path.Combine("src", "AxMedia", "MediaForm.cs"), "Item(\"R&emove\", () => WithRow(DeleteRow), ItemKeys.Delete, CommandMark.Act)", "takes files out of the queue, the one playing stopped, with no undo"),
        // mcp.md MC-7.3a: a template put into the field the user sends next is asked first, with the field as it would be.
        (Path.Combine("src", "AxKit.Forms", "AxKitForm.Templates.cs"), ": new Command(template.Label, Keys.None, Put) { Mark = CommandMark.Act, Payload = () => sentNext(template.Text) });", "puts a template into the field the user sends next"),
        (Path.Combine("src", "AxKit.Forms", "AxKitForm.Templates.cs"), ": CommandPalette.Carrying(CommandPalette.Marked(new ToolStripMenuItem(label, null, (_, _) => InsertSentNext(template, insert)), CommandMark.Act), () => sentNext(template.Text)));", "puts a template into the field the user sends next"),
        (Path.Combine("src", "AxKit.Forms", "AxKitForm.cs"), "actions.DropDownItems.Add(CreateInsertTemplateMenu([], InsertIntoTemplateField, TemplatePayload));", "a conversation window's templates go into the field the user sends next"),
    ];

    [Fact]
    public void Menu_items_that_act_outside_their_window_stay_marked_act()
    {
        var root = SourceTexts.RepositoryRoot();
        // Compared with every white space taken out of both: a line broken or indented anew still matches, while a
        // renamed label or call fails, which is when its mark is looked at again.
        static string Squeezed(string s) => string.Concat(s.Where(c => !char.IsWhiteSpace(c)));
        foreach (var (file, text, why) in PinnedActItems)
        {
            Assert.True(Squeezed(File.ReadAllText(Path.Combine(root, file))).Contains(Squeezed(text), StringComparison.Ordinal), $"{file}: must still state act ({why}); looked for: {text}. See docs/axKit/app-kit.md AK-2.5.");
        }
    }

    /// <summary>
    /// No menu item that does something on a click is made without its mark (docs/axKit/app-kit.md AK-2.5): a bare
    /// <c>new ToolStripMenuItem</c> with a click is wrapped in <c>CommandPalette.Marked</c> on its own line. The base's
    /// <c>Item(...)</c> takes the mark as a required argument, which the compiler holds. This test reads the source's
    /// lines and is lint: an item made another way (a click attached later) is found by the built window's own
    /// check, <c>AxKitForm.CommandProblems</c>, which every app's first script asks with <c>check commands</c>.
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
                var marked = line.Contains("CommandPalette.Marked(", StringComparison.Ordinal) || line.Contains("NeverForAxKitTools(", StringComparison.Ordinal) || line.Contains("OpensApp(", StringComparison.Ordinal);
                var made = line.Contains("new ToolStripMenuItem(", StringComparison.Ordinal) || line.Contains("ToolStripMenuItem", StringComparison.Ordinal) && line.Contains("=> new(", StringComparison.Ordinal);
                if (made && line.Contains("(_, _) =>", StringComparison.Ordinal) && !marked)
                {
                    unmarked.Add($"{relative}:{i + 1}");
                }
            }
        }

        Assert.True(unmarked.Count == 0, "A menu item without a mark (AK-2.5): make it a command (Add) or wrap it in CommandPalette.Marked with what it does: read, open, change, or act when it reaches outside the window. " + string.Join("; ", unmarked));
    }
    /// <summary>
    /// A command whose label starts with Copy or Cut writes the user's clipboard, which no Ctrl+Z of a window brings
    /// back, so it is act and asks first for axKit Tools (docs/axKit/mcp.md MC-7.0). Held by the label, in every source,
    /// shared pieces included: axTemplate's Copy its text and the viewer's Copy the detail's value were marked read
    /// until 2026-12-16, the first of them a menu item a tool could run without a question.
    /// </summary>
    [Fact]
    public void A_command_that_copies_or_cuts_is_act()
    {
        var root = SourceTexts.RepositoryRoot();
        var offenders = new List<string>();
        var seen = 0;
        foreach (var file in Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, file);
            if (relative.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            {
                continue;
            }

            foreach (var (label, mark, _) in MarksWritten(File.ReadAllText(file)))
            {
                if (!System.Text.RegularExpressions.Regex.IsMatch(AxKit.Core.MenuText.Plain(label), @"^(Copy|Cut)\b"))
                {
                    continue;
                }

                seen++;
                if (mark != nameof(AxKit.Core.CommandMark.Act))
                {
                    offenders.Add($"{relative}: {label} is marked {mark.ToLowerInvariant()}");
                }
            }
        }

        Assert.True(offenders.Count == 0, "A command that copies or cuts writes the user's clipboard and is marked act (docs/axKit/mcp.md MC-7.0): " + string.Join("; ", offenders));
        Assert.True(seen >= 10, $"Only {seen} commands that copy or cut were found in the sources: the test has gone blind to how they are written.");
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
