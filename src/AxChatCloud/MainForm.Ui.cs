using AxChatCloud.Core;
using AxChatCloud.Core.Pty;
using AxChatCloud.Core.Streaming;
using AxChatCloud.Core.Transcript;
using AxKit.Core;
using AxKit.Core.Transcript;
using AxKit.Forms;

namespace AxChatCloud;

internal sealed partial class MainForm
{
    // ---- the menus (FR-10): the controls are the console window's ----

    private void BuildMenus()
    {
        // The menus (FR-10): short, grouped by what the items are about, every mnemonic unique within its menu; each
        // item with a key is a command of the window's one list (docs/axKit/app-kit.md AK-2), its key from the table.
        // Session is the thing worked on, as axDown's File is: the session, where Claude runs, what the window holds.
        var session = new ToolStripMenuItem("&Session");
        Add(session, new Command("&New session...", AxChatCloudKeys.NewSession, NewSession) { Mark = CommandMark.Act });
        session.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("&Open folder...", null, (_, _) => OpenFolder()), CommandMark.Act));
        // FR-8.3, FR-8.5: Open replaces this window's session; in new window leaves it running.
        session.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("Open folder in new &window...", null, (_, _) => OpenFolderInNewWindow()), CommandMark.Act));
        session.DropDownItems.Add(RecentFoldersItem);
        session.DropDownItems.Add(RecentFoldersInNewWindowItem);
        // The standard order of a File menu (bundle AX-6): the editors have Save and Save as here; axChatCloud has none.
        session.DropDownItems.Add(new ToolStripSeparator());
        // FR-8.2: Show current folder in ▸ File Explorer and the other apps' windows on the project folder.
        var explorer = new Command("File &Explorer", Keys.None, ShowInExplorer) { Mark = CommandMark.Open };
        session.DropDownItems.Add(CreateShowInMenu("Show current folder &in", Add(explorer), FolderOrSay, FolderMissing));
        session.DropDownItems.Add(new ToolStripSeparator());
        // Not a save: the conversation is Claude's own record, and this writes a text copy of it. At the bottom, where
        // the editors have Save and Save as, so that the first menu of every window keeps the same order (bundle AX-6).
        session.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("&Export conversation...", null, (_, _) => ExportConversation()) { ShortcutKeyDisplayString = BundleKeys.Text(BundleKeys.Save) }, CommandMark.Act)); // Writes a file: asked first for axKit Tools (mcp.md MC-7).
        session.DropDownItems.Add(new ToolStripSeparator());
        if (_options.HideOnClose)
        {
            // FR-9.6: Alt+F4 puts this window away and Claude runs on; ending it is a command of its own.
            session.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("&Hide this window", null, (_, _) => Close()) { ShortcutKeyDisplayString = "Alt+F4" }, CommandMark.Change));
            session.DropDownItems.Add(CommandPalette.Marked(new ToolStripMenuItem("En&d Claude and close this window", null, (_, _) => EndForGood()), CommandMark.Act));
        }
        else
        {
            session.DropDownItems.Add(CreateExitItem());
        }

        // What the window does with the conversation (FR-11): each a line of Claude Code's stream (stream-mode.md
        // section 5). What it has only because the program is Claude Code is the Claude Code menu (CreateClaudeCodeMenu).
        var actions = new ToolStripMenuItem();
        // What it sends, as the question for a run through axKit Tools says it (docs/axKit/mcp.md MC-7.3a): the field's text as SendInput takes it.
        actions.DropDownItems.Add(CommandPalette.Carrying(CommandPalette.Marked(new ToolStripMenuItem("Send &message", null, (_, _) => SendInput()) { ShortcutKeyDisplayString = "Enter in the message field" }, CommandMark.Act), () => AxKit.Core.Mcp.McpRun.SentOrNothing(Input.Text.Replace("\r\n", "\n").Trim())));
        // Ctrl+Enter, the bundle's main action (AX-8.10 rule 3), sends the message from the field as Enter does: the
        // console window's command, named by SendFieldName.
        // The interrupt key (FR-2.3). Ctrl+Escape opens the Start menu and never reaches the app.
        Add(actions, new Command("&Interrupt", AxChatCloudKeys.Interrupt, Interrupt) { Mark = CommandMark.Act, Payload = () => AxKit.Core.Mcp.RunPayload.Of("the interrupt, which stops what Claude Code is doing") });
        // FR-14.3: Choose the model, from ClaudeCodeSettings; a conversation window over another program has it too
        // (axChatLocal's Choose the model), so it stays here, and Choose the effort is in the Claude Code menu.
        AddClaudeCodeCommand(actions, ClaudeCodeSettings.Find("model"));
        // FR-2.13: Claude Code's /clear as the window's command, here with what else is sent to Claude Code (a line of
        // the stream, as Send message is), so that the palette and axKit Tools name it; a conversation window over another
        // program would have it in the same words. Act: no Ctrl+Z brings the conversation back, so a run through axKit
        // Tools asks the user first (mcp.md MC-7.0, MC-7.3), the question naming the line it sends (MC-7.3a). No key.
        Add(actions, new Command("&Clear the conversation", Keys.None, ClearConversation) { Mark = CommandMark.Act, Payload = () => AxKit.Core.Mcp.McpRun.SentText(ConversationClear.Command) });

        var navigate = new ToolStripMenuItem();
        // The places on Alt+1, 2 and 3 (bundle AX-8.14): the console window's, under axChatCloud's names for them.
        AddPlaceItems(navigate, "&Message field", "&Conversation", "&Latest response");
        Add(navigate, new Command("Claude's &question again", AxChatCloudKeys.ReadQuestion, ReadQuestionAgain) { Mark = CommandMark.Read });
        // The same command on a second key, Q for question (D33; the maintainer's decision of 2026-12-19): in the
        // question's list and in the field for the user's own words, where typing cannot read the question.
        AddKey(KeyKind.Reads, new Command("Claude's question again", AxChatCloudKeys.ReadQuestionHere, ReadQuestionAgain) { Mark = CommandMark.Read });
        navigate.DropDownItems.Add(new ToolStripSeparator());
        AddFindItems(navigate);
        navigate.DropDownItems.Add(new ToolStripSeparator());
        AddBookmarkItems(navigate);

        // The settings: a submenu for each kind. Each check item is saved as it is toggled.
        var options = new ToolStripMenuItem();
        // Sounds, the console window's menu under axChatCloud's words. FR-7.9: the music starts or stops at once when
        // toggled during a turn; Ctrl+M anywhere flips the same item.
        options.DropDownItems.Add(CreateSoundsMenu("&Chimes: ready, sent, replying, done, question", "&Ticks for new lines and tool calls", "&Background music while Claude works", AxChatCloudKeys.ToggleMusic));

        // FR-7.4: the reply choices are one of three, shown checked like a radio group; the choice is announced, since
        // the menu closes on it. The tool: row of each call is spoken whatever the reply mode; it starts with what arrives next.
        var speech = new ToolStripMenuItem("S&peech");
        _replySpeechItems = new ChoiceItems<ReplySpeechMode>(speech, ReplySpeechChoices, _settings.ReplySpeech, SetReplySpeech);

        speech.DropDownItems.Add(Toggle("Speak each &tool call", _settings.SpeakToolCalls, v =>
        {
            ChangeSettings<AppSettings>(s => s.SpeakToolCalls = v);
            _arrivals.Skip(_model.Lines);
        }));
        // FR-7.4d: off, reply lines are not spoken while the conversation has the focus; a plain switch.
        speech.DropDownItems.Add(Toggle("Speak reply lines while I &read the conversation", _settings.SpeakRepliesWhileReading, v => ChangeSettings<AppSettings>(s => s.SpeakRepliesWhileReading = v)));
        // FR-7.4a: the user's words that keep a reply line silent, one field, semicolons between them.
        speech.DropDownItems.Add(CommandPalette.TakingText(CommandPalette.Marked(new ToolStripMenuItem("Words that keep a reply line &silent...", null, (_, _) => EditSilentWords()), CommandMark.Change), TextTaken.Free));
        options.DropDownItems.Add(speech);

        // FR-7.3a: each of the window's own status words on or off; those of what only Claude Code has are the Claude
        // Code menu's Announcements.
        var announcements = new ToolStripMenuItem("&Announcements");
        announcements.DropDownItems.Add(Toggle("\"&Ready\" when Claude starts", _settings.AnnounceReady, v => ChangeSettings<AppSettings>(s => s.AnnounceReady = v)));
        announcements.DropDownItems.Add(Toggle("\"&Sent\" and \"Queued\" after a message", _settings.AnnounceSent, v => ChangeSettings<AppSettings>(s => s.AnnounceSent = v)));
        announcements.DropDownItems.Add(Toggle("\"Res&ponding\" and \"Responding to background work\" when a reply starts", _settings.AnnounceResponding, v => ChangeSettings<AppSettings>(s => s.AnnounceResponding = v)));
        options.DropDownItems.Add(announcements);

        options.DropDownItems.Add(CreateTextMenu(TranscriptTextItems()));
        // General: the conversation window's switch of where a question that arrives takes the focus (D33, Arrival), then
        // what only this window has.
        options.DropDownItems.Add(CreateGeneralMenu(CreateQuestionFocusItem(), Toggle("&Keep recordings and exported conversations out of git", _settings.KeepFilesOutOfGit, v =>
        {
            ChangeSettings<AppSettings>(s => s.KeepFilesOutOfGit = v);
            KeepFilesOutOfGit();
        }, CommandMark.Act))); // Writes into the project repository's exclude file: act for axKit Tools.
        // What only a developer or a bug report needs (FR-12.3, FR-13.3, FR-9.2), in one place, with the numbers of the
        // stream on demand (SM-9.4).
        options.DropDownItems.Add(CreateDeveloperMenu(
            RecordItem,
            new ToolStripSeparator(),
            CommandPalette.Marked(new ToolStripMenuItem("Say the &event sources", null, (_, _) => SayEventSources()), CommandMark.Read)));

        var help = CreateHelpMenu(HelpText.UserGuide, "Claude Code &resources",
        [
            ("&Documentation", "https://code.claude.com/docs/en/overview"),
            ("Slash &commands", "https://code.claude.com/docs/en/commands"),
            ("&Keys", "https://code.claude.com/docs/en/interactive-mode"),
            ("Command &line", "https://code.claude.com/docs/en/cli-reference"),
            ("&Install or update Claude Code", ClaudeLauncher.InstallUrl),
        ]);

        // The bundle's menus (AX-9.1), Window, axKit and Help, end the bar in every window; Help ends with the update
        // items and About (AX-3.1, FR-1.10): Check for updates names the version in use and asks GitHub every time; Update
        // to axKit n stands below it while a newer release is known; About is the bundle's sections, as this window's notices.
        // The bundle's eight (AX-9.1): Context is the line of the conversation and the selection (AX-9.11).
        // The Claude Code menu stands between Context and Options (AX-9.1, the maintainer's decision of 2026-12-14).
        PlaceMenuBar(MenuBar, session, actions, navigate, CreateTranscriptContext("&Quote this line in the message"), options, help, CreateClaudeCodeMenu());
    }

    /// <summary>The name of the menu of the program behind the window, the program's own name; L, the letter no menu of the bar has (AX-9.1).</summary>
    internal const string ClaudeCodeMenuName = "C&laude Code";

    /// <summary>
    /// The Claude Code menu (FR-10; root CLAUDE.md rule 12; the maintainer, 2026-12-14: "the claude code specific things
    /// need a home of their own that can change if i use a different backend"): the one place of every command and
    /// setting the window has only because the program behind it is Claude Code, its name first and its entries in their
    /// order. What a conversation window over another program would have in the same words (Send message, Interrupt,
    /// Choose the model, the conversation's speech and its Ready, Sent and Responding) stays in the window's own menus. A
    /// second agent's window gives its own menu here, under its own name. No key changes with it: the commands' keys are
    /// <see cref="AxChatCloudKeys"/>'.
    /// </summary>
    private ToolStripMenuItem CreateClaudeCodeMenu()
    {
        var menu = new ToolStripMenuItem(ClaudeCodeMenuName);
        // The process first (FR-1.8), then the turn.
        Add(menu, new Command("Force Claude to res&tart", AxChatCloudKeys.RestartClaude, RestartProgram) { Mark = CommandMark.Act });
        menu.DropDownItems.Add(new ToolStripSeparator());
        Add(menu, new Command("Next &permission mode", AxChatCloudKeys.NextPermissionMode, NextPermissionMode) { Mark = CommandMark.Act, Payload = NextModePayload });
        // FR-14.3: Claude Code's own effort, from ClaudeCodeSettings.
        AddClaudeCodeCommand(menu, ClaudeCodeSettings.Find("effort"));
        // FR-7.10: on demand, the number of things running in the background, each shell by its description and each agent by type and description.
        Add(menu, new Command("What runs in the &background", AxChatCloudKeys.BackgroundWork, SayBackgroundWork) { Mark = CommandMark.Read });
        menu.DropDownItems.Add(new ToolStripSeparator());
        // CC-D5: the stream's yes to a folder is remembered; this takes it back for the window's folder. Change: it only
        // makes the window ask again, it starts nothing. Never for axKit Tools: it writes the consent file, a kept
        // setting, which no tool's run writes (mcp.md MC-7.0).
        menu.DropDownItems.Add(CommandPalette.NeverForAxKitTools(CommandPalette.Marked(new ToolStripMenuItem("Forget this folder's tr&ust", null, (_, _) => ForgetFolderTrust()), CommandMark.Change), WithheldReason.Setting));
        // Security rule SR-103: The window answers a permission question of Claude Code's yes by itself only for what the user said yes to.
        // FR-14.6, FR-14.7: what the window answers yes by itself. Never for axKit Tools: neither is ever set or answered
        // through them. Forgetting only makes the window ask again: change. Full permission takes away a check the user
        // relies on: act. Its check follows the window's knowledge (SetFullPermission), never a click alone.
        menu.DropDownItems.Add(CommandPalette.NeverForAxKitTools(CommandPalette.Marked(new ToolStripMenuItem("Forget this session's &remembered answers", null, (_, _) => ForgetSessionAnswers()), CommandMark.Change), WithheldReason.Permission));
        _fullPermissionItem = CommandPalette.AsChoice(CommandPalette.NeverForAxKitTools(CommandPalette.Marked(new ToolStripMenuItem("Full permission in t&his folder", null, (_, _) => ToggleFullPermission()) { CheckOnClick = false, Checked = FullPermissionOn }, CommandMark.Act), WithheldReason.Permission));
        menu.DropDownItems.Add(_fullPermissionItem);
        menu.DropDownItems.Add(new ToolStripSeparator());
        // The settings of what only Claude Code has, each submenu saved as it is toggled. Never for axKit Tools, as the
        // whole Options menu is not (docs/axKit/mcp.md MC-7): settings are changed by the user.
        // When Claude is done: the conversation window's menu under axChatCloud's words; the word's switch is axChatCloud's own setting.
        menu.DropDownItems.Add(CommandPalette.NeverForAxKitTools(CreateDoneMenu("When Claude is &done", _settings.AnnounceBell, v => ChangeSettings<AppSettings>(s => s.AnnounceBell = v)), WithheldReason.Setting));
        // D33: every question of Claude's is answered from a list in the control area; this says whether the focus goes
        // to it at once.
        var questions = new ToolStripMenuItem("&Questions");
        questions.DropDownItems.Add(Toggle("&Go to them at once, interrupting speech", _settings.InterruptForQuestions, v => ChangeSettings<AppSettings>(s => s.InterruptForQuestions = v)));
        // D33, Arrival (the maintainer's word of 2026-12-19): a question Claude asks while a message is typed waits
        // behind it, and the Enter that shows it sends the message after the answer; on in a new install. A first
        // draft of its words for his ear. Never for axKit Tools, with the whole submenu.
        questions.DropDownItems.Add(Toggle("Questions &wait while I type", _settings.QuestionsWaitWhileTyping, v => ChangeSettings<AppSettings>(s => s.QuestionsWaitWhileTyping = v)));
        menu.DropDownItems.Add(CommandPalette.NeverForAxKitTools(questions, WithheldReason.Setting));
        // FR-7.10: the sounds and the words of work in the background, and the pause between the recurring chords.
        menu.DropDownItems.Add(CommandPalette.NeverForAxKitTools(CreateBackgroundMenu(), WithheldReason.Setting));
        // FR-7.3a, FR-7.3b: the words of what only Claude Code does, on or off: a turn it begins by itself when work in
        // the background ends, a question it closes, and its bracketed notices.
        var announcements = new ToolStripMenuItem("&Announcements");
        announcements.DropDownItems.Add(Toggle("\"Claude goes on by &itself\" when a turn starts that you did not send", _settings.AnnounceSelfStarted, v => ChangeSettings<AppSettings>(s => s.AnnounceSelfStarted = v)));
        announcements.DropDownItems.Add(Toggle("\"Question &closed\" when Claude closes one", _settings.AnnounceQuestionClosed, v => ChangeSettings<AppSettings>(s => s.AnnounceQuestionClosed = v)));
        announcements.DropDownItems.Add(Toggle("Claude's own &notices, such as \"accept edits on\"", _settings.AnnounceClaudeNotices, v => ChangeSettings<AppSettings>(s => s.AnnounceClaudeNotices = v)));
        // FR-14.6, FR-14.7: off, the line is still written into the conversation.
        announcements.DropDownItems.Add(Toggle("\"Allowed &without asking\" when the window answers a permission question yes by itself", _settings.AnnounceAllowedUnasked, v => ChangeSettings<AppSettings>(s => s.AnnounceAllowedUnasked = v)));
        menu.DropDownItems.Add(CommandPalette.NeverForAxKitTools(announcements, WithheldReason.Setting));
        return menu;
    }

    /// <summary>Options → Speech → Words that keep a reply line silent (FR-7.4a): one field, the words between semicolons; empty speaks every line again.</summary>
    private void EditSilentWords() =>
        AskText("Words that keep a reply line silent",
            "A reply line holding one of these words is shown in the conversation and not spoken. Case does not matter. Put a semicolon between them; leave the field empty to speak every line.",
            "&Words, separated by semicolons", "Words that keep a reply line silent", SpeechFilter.Text(_settings.SilentWords), "&Save", text =>
            {
                var words = SpeechFilter.Words(text);
                ChangeSettings<AppSettings>(s => s.SilentWords = [.. words]);
                Announce(_settings.SilentWords.Count switch
                {
                    0 => "Every reply line is spoken",
                    1 => "1 word keeps a line silent",
                    var count => $"{count} words keep a line silent",
                }, false);
            }, required: false, byUser: true);

    /// <summary>Options → Speech → Speak replies: a mode (FR-7.4): speech starts with what arrives next.</summary>
    private void SetReplySpeech(ReplySpeechMode mode)
    {
        ChangeSettings<AppSettings>(s => s.ReplySpeech = mode);
        _replySpeechItems?.Check(mode);
        _arrivals.Skip(_model.Lines);
        Announce(MenuText.Plain(ReplySpeechChoices.First(c => c.Mode == mode).Text), true);
    }
}
