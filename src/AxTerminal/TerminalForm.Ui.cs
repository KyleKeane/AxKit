using AxKit.Core;
using AxKit.Forms;
using AxTerminal.Core;

namespace AxTerminal;

internal sealed partial class TerminalForm
{
    // ---- the menus (AT-6.1), the title and the status bar (AT-2.3); the controls are the console window's ----

    private void BuildMenus()
    {
        // The menus (SPEC.md AT-6.1), every mnemonic unique within its menu; each item with a key is a command of the
        // window's one list (docs/axKit/app-kit.md AK-2), its key from the table. Session, the shell in its folder, is the
        // thing worked on, in the standard order of a first menu (bundle AX-6): New, the recent folders, the slot the
        // editors have Save in, Show current folder in, the export, Exit.
        var session = new ToolStripMenuItem("&Session");
        Add(session, new Command("&New session...", AxTerminalKeys.NewSession, NewSession) { Mark = CommandMark.Act });
        session.DropDownItems.Add(RecentFoldersItem);
        session.DropDownItems.Add(RecentFoldersInNewWindowItem);
        // AT-1.6: the shell changed in place, the current one checked when the submenu opens.
        var switchShell = new ToolStripMenuItem("S&witch shell");
        foreach (var (kind, text) in ShellChoices)
        {
            var item = CommandPalette.AsChoice(CommandPalette.Marked(new ToolStripMenuItem(text, null, (_, _) => SwitchShell(kind)), CommandMark.Act));
            _shellItems.Add((kind, item));
            switchShell.DropDownItems.Add(item);
        }

        // AT-1.6a: the user's own shells come here, after the built-in ones, made again as the menu opens (FillUserShells).
        // Switch shell holds the shells alone, one checked; Custom, Add a shell, Remove a shell and the installers are
        // Session's own items after it, so that no menu is three deep (AX-9.1 depth rule).
        var userShellsAt = switchShell.DropDownItems.Count;
        // Never for axKit Tools, whatever the door (mcp.md MC-7.0, settings are the user's): each entry changes a kept
        // setting, the list of the user's shells, and removing the shell in use ends it.
        var removeShell = CommandPalette.NeverForAxKitTools(new ToolStripMenuItem("Remo&ve a shell"), WithheldReason.Setting);
        // AT-1.2a: a shell Windows does not have is not offered; its installer is, from its maker, through winget.
        var installPwsh = CommandPalette.Marked(new ToolStripMenuItem("Install &PowerShell 7...", null, (_, _) => InstallShell(ProgramInstall.PowerShell7, ShellKind.PowerShell7)), CommandMark.Act);
        var installBash = CommandPalette.Marked(new ToolStripMenuItem("Install Git, for Git &Bash...", null, (_, _) => InstallShell(ProgramInstall.Git, ShellKind.GitBash)), CommandMark.Act);
        // The shell in use checked, the shells there (looked up once, ShellThere) shown and the user's shells made again
        // as Session or Switch shell opens; the palette refreshes them the same way (AX-10.2), so it lists the user's shells too.
        void RefreshShells()
        {
            foreach (var (kind, item) in _shellItems)
            {
                item.Checked = kind == _shell && _userShell is null;
                item.Visible = ShellThere(kind);
            }

            FillUserShells(switchShell, userShellsAt, removeShell);

            installPwsh.Visible = !ShellThere(ShellKind.PowerShell7);
            installBash.Visible = !ShellThere(ShellKind.GitBash);
        }

        CommandPalette.RefreshedOnOpening(switchShell, RefreshShells);
        CommandPalette.RefreshedOnOpening(session, RefreshShells);
        session.DropDownItems.Add(new ToolStripSeparator());
        session.DropDownItems.Add(switchShell);
        session.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("C&ustom shell...", null, (_, _) => NewSession()), CommandMark.Act));
        session.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("&Add a shell...", null, (_, _) => AddUserShell()), CommandMark.Act));
        session.DropDownItems.Add(removeShell);
        session.DropDownItems.Add(installPwsh);
        session.DropDownItems.Add(installBash);
        session.DropDownItems.Add(new ToolStripSeparator());
        Add(session, new Command("Res&tart shell", AxTerminalKeys.RestartShell, RestartProgram) { Mark = CommandMark.Act });
        // Act, asked first for axKit Tools (mcp.md MC-7.3): no Ctrl+Z brings the transcript back, and it is the user's
        // record of what ran.
        Add(session, new Command("&Clear transcript", AxTerminalKeys.ClearTranscript, ClearTranscript) { Mark = CommandMark.Act });
        session.DropDownItems.Add(new ToolStripSeparator());
        Add(session, new Command("Say current fol&der", AxTerminalKeys.SayFolder, SayFolder) { Mark = CommandMark.Read });
        // AT-1.5: the way to the other windows, on the shell's current directory.
        var explorer = new Command("File &Explorer", Keys.None, ShowInExplorer) { Mark = CommandMark.Open };
        session.DropDownItems.Add(CreateShowInMenu("Show current folder &in", Add(explorer), () => CurrentDirectory, FolderMissing));
        session.DropDownItems.Add(new ToolStripSeparator());
        session.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("&Export transcript...", null, (_, _) => ExportTranscript()) { ShortcutKeyDisplayString = BundleKeys.Text(BundleKeys.Save) }, CommandMark.Act)); // Writes a file: asked first for axKit Tools (mcp.md MC-7).
        session.DropDownItems.Add(new ToolStripSeparator());
        session.DropDownItems.Add(CreateExitItem());

        // What goes to the shell itself (AT-3.5), and the field's extras.
        var shell = new ToolStripMenuItem();
        Add(shell, new Command("&Interrupt", AxTerminalKeys.Interrupt, Interrupt) { Mark = CommandMark.Act, Payload = () => AxKit.Core.Mcp.McpRun.SentKey("Ctrl+C, the interrupt") });
        Add(shell, new Command("Send &Escape", AxTerminalKeys.SendEscape, SendEscape) { Mark = CommandMark.Act, Payload = () => AxKit.Core.Mcp.McpRun.SentKey("Escape") });
        var sendKey = new ToolStripMenuItem("Send &key");
        sendKey.DropDownItems.Add(CommandPalette.Carrying(CommandPalette.Marked(new ToolStripMenuItem("&Up", null, (_, _) => SendKey(ShellTexts.Up, "Up sent")), CommandMark.Act), () => AxKit.Core.Mcp.McpRun.SentKey("Up")));
        sendKey.DropDownItems.Add(CommandPalette.Carrying(CommandPalette.Marked(new ToolStripMenuItem("&Down", null, (_, _) => SendKey(ShellTexts.Down, "Down sent")), CommandMark.Act), () => AxKit.Core.Mcp.McpRun.SentKey("Down")));
        sendKey.DropDownItems.Add(CommandPalette.Carrying(CommandPalette.Marked(new ToolStripMenuItem("Ctrl+D (&end of input)", null, (_, _) => SendKey(ShellTexts.EndOfInput, "Ctrl+D sent")), CommandMark.Act), () => AxKit.Core.Mcp.McpRun.SentKey("Ctrl+D, the end of input")));
        shell.DropDownItems.Add(sendKey);
        shell.DropDownItems.Add(new ToolStripSeparator());
        Add(shell, new Command("&Recent commands...", AxTerminalKeys.RecentCommands, ShowRecentCommands) { Mark = CommandMark.Open });
        // No key of its own (AT-3.4, bundle AX-8.10 rule 3): the menu and the palette run it.
        shell.DropDownItems.Add(CommandPalette.Carrying(CommandPalette.Marked(new ToolStripMenuItem("Send &without recording", null, (_, _) => SendInput(record: false)), CommandMark.Act), () => AxKit.Core.Mcp.McpRun.SentText(Input.Text.Replace("\r\n", "\n").TrimEnd('\n', ' '))));
        // Ctrl+Enter, the bundle's main action (AX-8.10 rule 3), sends the command from the field exactly as Enter
        // does: the console window's command, named by SendFieldName.
        shell.DropDownItems.Add(new ToolStripSeparator());
        Add(shell, new Command("What is r&unning", AxTerminalKeys.WhatIsRunning, SayWhatIsRunning) { Mark = CommandMark.Read });

        var navigate = new ToolStripMenuItem();
        // The places on Alt+1, 2 and 3 (bundle AX-8.14): the console window's, under axTerminal's names for them.
        AddPlaceItems(navigate, "&Command field", "&Terminal", "&Latest output");
        navigate.DropDownItems.Add(new ToolStripSeparator());
        AddFindItems(navigate);
        navigate.DropDownItems.Add(new ToolStripSeparator());
        AddBookmarkItems(navigate);

        // The settings: a submenu for each kind, nothing outside one. Each check item is saved as it is toggled.
        var options = new ToolStripMenuItem();
        // Sounds, the console window's menu under axTerminal's words.
        options.DropDownItems.Add(CreateSoundsMenu("&Chimes: ready, sent, done, question", "&Ticks for new lines", "&Background music while a command runs", AxTerminalKeys.ToggleMusic));

        // AT-5.3: one of two, shown checked like a radio group; the choice is announced, since the menu closes on it.
        var speech = new ToolStripMenuItem("S&peech");
        _speechItems = new ChoiceItems<OutputSpeechMode>(speech, SpeechChoices, _settings.OutputSpeech, SetOutputSpeech);

        speech.DropDownItems.Add(new ToolStripSeparator());
        speech.DropDownItems.Add(Toggle("Say &when a program asks", _settings.AnnounceQuestions, v => ChangeSettings<TerminalSettings>(settings => settings.AnnounceQuestions = v)));
        options.DropDownItems.Add(speech);

        // When a command is done: the console window's menu. AT-5.1: the word, as axChatCloud's Claude Code, When Claude
        // is done, Announce "Done"; each app has its own switch for it.
        options.DropDownItems.Add(CreateDoneMenu("When a command is &done", _settings.AnnounceDone, v => ChangeSettings<TerminalSettings>(settings => settings.AnnounceDone = v)));

        options.DropDownItems.Add(CreateTextMenu(TranscriptTextItems()));
        // General: the conversation window's switch of where an AI assistant's request that arrives takes the focus.
        options.DropDownItems.Add(CreateGeneralMenu(CreateQuestionFocusItem()));
        options.DropDownItems.Add(CreateDeveloperMenu(RecordItem));

        var help = CreateHelpMenu(HelpText.UserGuide, "Shell &resources",
        [
            ("&PowerShell documentation", "https://learn.microsoft.com/powershell/"),
            ("&Windows Terminal shell integration (the marks)", "https://learn.microsoft.com/windows/terminal/tutorials/shell-integration"),
            ("&Bash manual", "https://www.gnu.org/software/bash/manual/"),
        ]);

        // The bundle's eight (AX-9.1): Context is the line of the terminal and the selection (AX-9.11).
        PlaceMenuBar(MenuBar, session, shell, navigate, CreateTranscriptContext("Copy this line into the command &field"), options, help);
    }

    /// <summary>Options → Speech → Speak output: a mode (AT-5.3): speech starts with what arrives next.</summary>
    private void SetOutputSpeech(OutputSpeechMode mode)
    {
        ChangeSettings<TerminalSettings>(settings => settings.OutputSpeech = mode);
        _speechItems?.Check(mode);
        // What is already there is not read out: the next frame's lines are the first spoken.
        _arrivals.Update(_model.Lines, _model.Running, speak: true);
        Announce(MenuText.Plain(SpeechChoices.First(c => c.Mode == mode).Text), true);
    }

    /// <summary>
    /// The title (AT-2.3), which the Window menu lists the window by: the current directory's name, the app, the
    /// directory's full path, then the shell ("work, axTerminal, C:\work, PowerShell"; bundle AX-9.6, the
    /// maintainer's word of 2026-11-26).
    /// </summary>
    private void UpdateTitle()
    {
        var text = AxKitWindows.Title(AppName, Opened.At(CurrentDirectory)) + AxKitWindows.Separator + ShellName;
        if (Title != text)
        {
            SetTitle(Opened.At(CurrentDirectory), ShellName);
        }
    }

    /// <summary>The status bar (AT-2.3): the state on the left, the shell's last prompt (or the directory before the first) on the right.</summary>
    protected override void UpdateStatus()
    {
        // AT-9.3: while a program holds the screen, which way the keys go.
        var state = ScreenShown ? ScreenModeWords
            : !ProcessRunning ? "Shell ended"
            : !_model.HasMarks ? string.Empty
            : _model.Running ? $"Running: {_model.RunningCommand}"
            : _model.Prompt is null ? "Starting"
            : "Idle";
        SetStatus(state, _model.Prompt ?? CurrentDirectory);
    }
}
