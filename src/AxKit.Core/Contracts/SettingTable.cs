namespace AxKit.Core.Contracts;

/// <summary>
/// The contract table of the settings (src/AxKit.Core/notes/contracts.md). What an app only remembers is no setting,
/// what is of one list of axList or one database of axVault is kept in it (<see cref="FieldSwitchTable"/>,
/// <see cref="DeleteMarkTable"/>), and what a program may do is <see cref="PermissionTable"/>'s. In axSettings they are
/// forms, and what was changed counts once the form is saved, all of it at once. A row changes only at the maintainer's yes.
/// </summary>
public static class SettingTable
{
    private static readonly AppId[] EveryApp = [];

    /// <summary>The two windows over a program that answers.</summary>
    private static readonly AppId[] Conversations = [AppId.Ai, AppId.Terminal];

    public static readonly IReadOnlyList<SettingRow> Rows =
    [
        // ---- All of axKit ----
        // On lets nothing through by itself: every permission and every connection starts closed under it. Where each is
        // turned off and on again: SettingRow.OffInEveryWindowsMenu. With AI off everything of an AI is off, and the user's
        // own keys, their own workflows and axHelp go on; turning it on opens the consent at once.
        new(SettingId.AiSwitch, "bundle.ai", EveryApp, Inherits.Switch, ValueKind.YesNo, StartValue.On, ProgramMay.Nothing, true),
        new(SettingId.NetworkSwitch, "bundle.network", EveryApp, Inherits.Switch, ValueKind.YesNo, StartValue.On, ProgramMay.Nothing, true),
        // The user may empty it: the line of what arrived then starts with its kind.
        new(SettingId.QuestionWord, "bundle.question-word", EveryApp, Inherits.OneForAll, ValueKind.Text, StartValue.Text("Attention"), ProgramMay.Nothing, false),
        new(SettingId.FontFamily, "bundle.font-family", EveryApp, Inherits.AppMayReplace, ValueKind.Look, StartValue.AsWindows, ProgramMay.AskToChange, false, HelpAsksUnder: PermissionId.HelpSetting),
        // In points, 6 to 72.
        new(SettingId.FontSize, "bundle.font-size", EveryApp, Inherits.AppMayReplace, ValueKind.Number, StartValue.AsWindows, ProgramMay.AskToChange, false, HelpAsksUnder: PermissionId.HelpSetting),
        new(SettingId.FontBold, "bundle.font-bold", EveryApp, Inherits.AppMayReplace, ValueKind.YesNo, StartValue.Off, ProgramMay.AskToChange, false, HelpAsksUnder: PermissionId.HelpSetting),
        // It does nothing until a theme file is there.
        new(SettingId.ThemeOn, "bundle.theme", EveryApp, Inherits.AppMayReplace, ValueKind.YesNo, StartValue.On, ProgramMay.AskToChange, false, HelpAsksUnder: PermissionId.HelpSetting),
        // The colours themselves are FileId.Theme's.
        new(SettingId.Colours, "bundle.colours", EveryApp, Inherits.OneForAll, ValueKind.Look, StartValue.AsWindows, ProgramMay.Read, false),
        new(SettingId.WordWrap, "bundle.word-wrap", [AppId.Edit, AppId.Read], Inherits.AppMayReplace, ValueKind.YesNo, StartValue.On, ProgramMay.AskToChange, false, HelpAsksUnder: PermissionId.HelpSetting),
        new(SettingId.SayNewLine, "bundle.say-new-line", EveryApp, Inherits.AppMayReplace, ValueKind.YesNo, StartValue.On, ProgramMay.AskToChange, false, HelpAsksUnder: PermissionId.HelpSetting),
        new(SettingId.HeadingSound, "bundle.heading-sound", EveryApp, Inherits.AppMayReplace, ValueKind.YesNo, StartValue.On, ProgramMay.AskToChange, false, HelpAsksUnder: PermissionId.HelpSetting),
        new(SettingId.EntrySounds, "bundle.entry-sounds", EveryApp, Inherits.AppMayReplace, ValueKind.YesNo, StartValue.On, ProgramMay.AskToChange, false, HelpAsksUnder: PermissionId.HelpSetting),
        // Heard before there is a window to have a value of its own.
        new(SettingId.WindowSound, "bundle.window-sound", EveryApp, Inherits.OneForAll, ValueKind.YesNo, StartValue.On, ProgramMay.AskToChange, false, HelpAsksUnder: PermissionId.HelpSetting),
        // The window's button on the taskbar flashes while something waits in it and it is behind another: one value for
        // every app (the maintainer, 2027-01-01).
        new(SettingId.TaskbarFlash, "bundle.taskbar-flash", EveryApp, Inherits.OneForAll, ValueKind.YesNo, StartValue.On, ProgramMay.Nothing, false),
        new(SettingId.SayWhyRefused,"bundle.say-why-refused", EveryApp, Inherits.AppMayReplace, ValueKind.YesNo, StartValue.On, ProgramMay.AskToChange, false, HelpAsksUnder: PermissionId.HelpSetting),
        new(SettingId.EventLog, "bundle.event-log", EveryApp, Inherits.AppMayReplace, ValueKind.YesNo, StartValue.Off, ProgramMay.Nothing, false),
        new(SettingId.DetailedLog, "bundle.detailed-log", EveryApp, Inherits.AppMayReplace, ValueKind.YesNo, StartValue.Off, ProgramMay.Nothing, true),
        // The histories, recent files, folders and closed windows among them. Off: nothing new is written to one, and what
        // one holds stays until it is cleared.
        new(SettingId.KeepRecent, "bundle.keep-recent", EveryApp, Inherits.AppMayReplace, ValueKind.YesNo, StartValue.Off, ProgramMay.Nothing, false),
        // Each ends as well when the computer is left (PermissionTable.Lengths).
        new(SettingId.SessionEnd, "bundle.session-end", EveryApp, Inherits.AppMayReplace, ValueKind.Choice, StartValue.Option("window-closes"), ProgramMay.Nothing, true,
            ["window-closes", "apps-last-window-closes", "sign-out", "5-minutes", "15-minutes", "60-minutes"]),
        new(SettingId.UnlockChoice, "bundle.unlock-choice", [AppId.Vault, AppId.Ai, AppId.Workflow, AppId.List], Inherits.AppMayReplace, ValueKind.Choice,
            StartValue.Option("this-once"), ProgramMay.Nothing, true, ["this-once", "5-minutes", "15-minutes", "60-minutes", "app-closes"]),
        // While its value does not read, the entry at sign-in is neither written nor taken away.
        new(SettingId.StartWithWindows, "bundle.start-with-windows", EveryApp, Inherits.OneForAll, ValueKind.YesNo, StartValue.On, ProgramMay.Nothing, false,
            HelpAsksUnder: PermissionId.HelpStartWithWindows),
        // Each key heard in any program, on or off: its options are those rows of KeyTable.
        new(SettingId.AppKeys, "bundle.app-key-on", [AppId.Ai, AppId.Clipboard, AppId.Help, AppId.Inbox, AppId.List, AppId.Open, AppId.Vault, AppId.Workflow],
            Inherits.AppsOwn, ValueKind.Choices, StartValue.All, ProgramMay.Nothing, false),
        new(SettingId.Chimes, "bundle.chimes", Conversations, Inherits.AppMayReplace, ValueKind.YesNo, StartValue.On, ProgramMay.Nothing, false),
        new(SettingId.WorkingMusic, "bundle.working-music", Conversations, Inherits.AppMayReplace, ValueKind.YesNo, StartValue.Off, ProgramMay.AskToChange, false,
            FirstIn: [new(AppId.Ai, StartValue.On)], HelpAsksUnder: PermissionId.HelpSetting),
        new(SettingId.LineTicks, "bundle.line-ticks", Conversations, Inherits.AppMayReplace, ValueKind.YesNo, StartValue.On, ProgramMay.AskToChange, false, HelpAsksUnder: PermissionId.HelpSetting),
        // The louder call, heard in place of the chime and never with it (the maintainer, 2027-01-01). The flash on the
        // taskbar is a setting of its own, TaskbarFlash, every app's.
        new(SettingId.BehindCall, "bundle.behind-call", Conversations, Inherits.AppMayReplace, ValueKind.YesNo, StartValue.Off, ProgramMay.Nothing, false,
            FirstIn: [new(AppId.Ai, StartValue.On)]),
        new(SettingId.StatusWords, "bundle.status-words", Conversations, Inherits.AppMayReplace, ValueKind.Choices, StartValue.All, ProgramMay.Nothing, false,
            ["ready", "sent", "queued", "message-taken", "responding","done", "question-closed", "programs-notes", "goes-on-by-itself"]),
        // The number signs of a conversation's headings, which are for the eye and the export: a jump never speaks them and
        // says the level in their place.
        new(SettingId.HeadingSigns, "bundle.heading-signs", Conversations, Inherits.AppMayReplace, ValueKind.YesNo, StartValue.On, ProgramMay.Nothing, false),
        // How many lines of the conversation or of the output stay in the window (the maintainer, 2027-01-01).
        new(SettingId.LinesKept, "bundle.lines-kept", Conversations, Inherits.AppMayReplace, ValueKind.Number, StartValue.Number(20000), ProgramMay.Nothing, false),
        // The lines that leave the window are saved in a log. Off at first, and axAI's log lies in its encrypted file, never
        // as plain text (both the assistant's).
        new(SettingId.LogLinesThatLeave, "bundle.log-lines-that-leave", Conversations, Inherits.AppMayReplace, ValueKind.YesNo, StartValue.Off, ProgramMay.Nothing, true),

        // ---- axAI ----
        new(SettingId.AiSpeakReplies, "ai.speak-replies", [AppId.Ai], Inherits.AppsOwn, ValueKind.Choice, StartValue.Option("all"), ProgramMay.Nothing, true,
            ["nothing", "first-line", "all"]),
        new(SettingId.AiSpeakToolCalls, "ai.speak-tool-calls", [AppId.Ai], Inherits.AppsOwn, ValueKind.YesNo, StartValue.Off, ProgramMay.Nothing, true),
        new(SettingId.AiSpeakWhileReading, "ai.speak-while-reading", [AppId.Ai], Inherits.AppsOwn, ValueKind.YesNo, StartValue.On, ProgramMay.Nothing, true),
        new(SettingId.AiSilentWords, "ai.silent-words", [AppId.Ai], Inherits.AppsOwn, ValueKind.Words, StartValue.None, ProgramMay.Nothing, true),
        new(SettingId.AiAllowedUnaskedWords, "ai.allowed-unasked-words", [AppId.Ai], Inherits.AppsOwn, ValueKind.YesNo, StartValue.On, ProgramMay.Nothing, true),
        new(SettingId.AiBackgroundSound, "ai.background-sound", [AppId.Ai], Inherits.AppsOwn, ValueKind.YesNo, StartValue.On, ProgramMay.Nothing, true),
        new(SettingId.AiBackgroundChords, "ai.background-chords", [AppId.Ai], Inherits.AppsOwn, ValueKind.YesNo, StartValue.On, ProgramMay.Nothing, true),
        new(SettingId.AiSayBackground, "ai.say-background", [AppId.Ai], Inherits.AppsOwn, ValueKind.YesNo, StartValue.Off, ProgramMay.Nothing, true),
        new(SettingId.AiShowThinking, "ai.show-thinking", [AppId.Ai], Inherits.AppsOwn, ValueKind.YesNo, StartValue.Off, ProgramMay.Nothing, true),
        new(SettingId.AiKeepConversations, "ai.keep-conversations", [AppId.Ai], Inherits.AppsOwn, ValueKind.YesNo, StartValue.Off, ProgramMay.Nothing, true),
        // No conversation is deleted for its age unless the user turns that on (the maintainer, 2027-01-01); a value that
        // does not read counts as until-deleted.
        new(SettingId.AiKeepFor, "ai.keep-for", [AppId.Ai], Inherits.AppsOwn, ValueKind.Choice, StartValue.Option("until-deleted"), ProgramMay.Nothing, true,
            ["week", "month", "three-months", "year", "until-deleted"]),
        new(SettingId.AiDefaultChat, "ai.default-chat", [AppId.Ai], Inherits.AppsOwn, ValueKind.Choice, StartValue.None, ProgramMay.Nothing, true),
        new(SettingId.AiTimeStamps, "ai.time-stamps", [AppId.Ai], Inherits.AppsOwn, ValueKind.YesNo, StartValue.Off, ProgramMay.Nothing, true),
        // The rule of ConnectionId.Firewall, on the page that sets up a model on this computer, with its disclaimer there.
        new(SettingId.AiModelFirewall, "ai.model-firewall", [AppId.Ai], Inherits.AppsOwn, ValueKind.YesNo, StartValue.Off, ProgramMay.Nothing, true),

        // ---- The other apps; axUtilities has none ----
        new(SettingId.ClipboardRecord, "clipboard.record", [AppId.Clipboard], Inherits.AppsOwn, ValueKind.YesNo, StartValue.On, ProgramMay.Nothing, true),
        // While moving with the arrows, in axEdit alone: in every other window its key says it (the maintainer, 2027-01-01).
        new(SettingId.EditSayLineNumbers, "edit.say-line-numbers", [AppId.Edit], Inherits.AppsOwn, ValueKind.YesNo, StartValue.Off, ProgramMay.AskToChange, false, HelpAsksUnder: PermissionId.HelpSetting),
        new(SettingId.FileShowHidden,"file.show-hidden", [AppId.File], Inherits.AppsOwn, ValueKind.YesNo, StartValue.Off, ProgramMay.AskToChange, false, HelpAsksUnder: PermissionId.HelpSetting),
        // Names that start with a period: a switch of its own beside the one for hidden files.
        new(SettingId.FileShowPeriodNames, "file.show-period-names", [AppId.File], Inherits.AppsOwn, ValueKind.YesNo, StartValue.Off, ProgramMay.Nothing, false),
        new(SettingId.FileSayEachFile, "file.say-each-file", [AppId.File], Inherits.AppsOwn, ValueKind.YesNo, StartValue.On, ProgramMay.AskToChange, false, HelpAsksUnder: PermissionId.HelpSetting),
        // The options are the names the text may have, with commas between them, in the order they are said; "name" always
        // stands first. What a list of axList says in its rows is kept in that list.
        new(SettingId.FileRowSays, "file.row-says", [AppId.File], Inherits.AppsOwn, ValueKind.Text, StartValue.Text("name, state, kind"), ProgramMay.Nothing, false,
            ["name", "state", "kind", "size", "date"]),
        new(SettingId.FileStartIn, "file.start-in", [AppId.File], Inherits.AppsOwn, ValueKind.Choice, StartValue.Option("list"), ProgramMay.Nothing, false,
            ["list", "address"]),
        // Kept for the next file and the next window. A speed a file does not take is refused.
        new(SettingId.FilePlayingSpeed, "file.playing-speed", [AppId.File], Inherits.AppsOwn, ValueKind.Number, StartValue.Number(1), ProgramMay.Nothing, false),
        new(SettingId.HelpQuestionLog, "help.question-log", [AppId.Help], Inherits.AppsOwn, ValueKind.YesNo, StartValue.Off, ProgramMay.Nothing, true),
        // axKit's own workflows alone, and the window still decides (PermissionId.AskOff).
        new(SettingId.HelpRunsBuiltIn, "help.run-built-in", [AppId.Help], Inherits.AppsOwn, ValueKind.YesNo, StartValue.On, ProgramMay.Nothing, true),
        new(SettingId.ListNewList, "list.new-list", [AppId.List], Inherits.AppsOwn, ValueKind.Choice, StartValue.Option("plain"), ProgramMay.Nothing, true,
            ["plain", "sealed"]),
        new(SettingId.ListFolder, "list.folder", [AppId.List], Inherits.AppsOwn, ValueKind.Path, StartValue.Folder(@"axKit\Lists"), ProgramMay.Nothing, true),
        // The list used last, kept by axList itself: the search over the lists starts on it.
        new(SettingId.ListQuickAddList, "list.quick-add-list", [AppId.List], Inherits.AppsOwn, ValueKind.Choice, StartValue.None, ProgramMay.Nothing, false),
        // How often each app was started, by which axOpen orders its rows: a history, kept only while this is on (the
        // assistant's, told to the maintainer on 2027-01-01).
        new(SettingId.OpenCountStarts, "open.count-starts", [AppId.Open], Inherits.AppsOwn, ValueKind.YesNo, StartValue.Off, ProgramMay.Nothing, false),
        // Off: no sound and no words, and the status still says that the file changed.
        new(SettingId.ReadTellChanges, "read.tell-changes", [AppId.Read], Inherits.AppsOwn, ValueKind.YesNo, StartValue.On, ProgramMay.Nothing, false),
        // As axFile's row: names with commas, in the order they are said, and "name" first.
        new(SettingId.SettingsProcessSays, "settings.process-says", [AppId.Settings], Inherits.AppsOwn, ValueKind.Text, StartValue.Text("name, memory, processor use, number"), ProgramMay.Nothing, true,
            ["name", "memory", "processor use", "number"]),
        // By the two amounts, the process that uses the most stands first.
        new(SettingId.SettingsProcessOrder, "settings.process-order", [AppId.Settings], Inherits.AppsOwn, ValueKind.Choice, StartValue.Option("memory"), ProgramMay.Nothing, true,
            ["memory", "processor use", "name"]),
        // Where PowerShell 7 is not there, Windows PowerShell.
        new(SettingId.TerminalShell, "terminal.shell", [AppId.Terminal], Inherits.AppsOwn, ValueKind.Choice, StartValue.Option("powershell-7"), ProgramMay.Nothing, true,
            ["powershell-7", "windows-powershell", "command-prompt", "git-bash", "own"]),
        new(SettingId.TerminalSpeakOutput, "terminal.speak-output", [AppId.Terminal], Inherits.AppsOwn, ValueKind.Choice, StartValue.Option("all"), ProgramMay.AskToChange, false,
            ["nothing", "all"], HelpAsksUnder: PermissionId.HelpSetting),
        new(SettingId.TerminalTimeStamps, "terminal.time-stamps", [AppId.Terminal], Inherits.AppsOwn, ValueKind.YesNo, StartValue.Off, ProgramMay.Nothing, false),
        // After a paste of a template or a user name, when the clipboard has its own text again.
        new(SettingId.VaultGiveBack, "vault.give-back", [AppId.Vault], Inherits.AppsOwn, ValueKind.Duration, StartValue.Option("0.6-seconds"), ProgramMay.Nothing, true,
            ["0.3-seconds", "0.6-seconds", "1-second", "2-seconds", "4-seconds"]),
        // What a row of the search over another program says: the title first, and a password is no name it knows. "extra" is
        // a word each database sets for itself. What a row in axVault says is kept in its database.
        new(SettingId.VaultSearchSays, "vault.search-says", [AppId.Vault], Inherits.AppsOwn, ValueKind.Text, StartValue.Text("title, database, kind"), ProgramMay.Nothing, true,
            ["title", "database", "kind", "extra"]),
        // Where a new entry goes when none is open. The options are the user's databases.
        new(SettingId.VaultDefaultDatabase, "vault.default-database", [AppId.Vault], Inherits.AppsOwn, ValueKind.Choice, StartValue.None, ProgramMay.Nothing, true),
        // Each step of a run, beside its start and its end, which are always told. That it starts on nothing is the assistant's.
        new(SettingId.WorkflowStepSays, "workflow.step-says", [AppId.Workflow], Inherits.AppsOwn, ValueKind.Choice, StartValue.Option("nothing"), ProgramMay.Nothing, true,
            ["nothing", "sound", "announcement"]),
    ];

    /// <summary>
    /// The settings approved for after release 6, by name alone. Of their values this is known: bundle.how-axkit-speaks has
    /// three, a screen reader (at first), the user's speech program with axKit's voice for the protected apps, and axKit's
    /// voice for all, so that a protected app is never read twice (the assistant's reading); network.route-ends ends a
    /// route at sign-out at first.
    /// </summary>
    public static readonly IReadOnlyList<string> LaterNames = ["bundle.how-axkit-speaks", "bundle.protected-text-kept", "network.route-ends"];

    /// <summary>The row of a setting.</summary>
    public static SettingRow Of(SettingId id) => Rows[(int)id];

    /// <summary>The value a setting starts on in an app.</summary>
    public static StartValue FirstIn(SettingId id, AppId app) =>
        Of(id).FirstIn.SingleOrDefault(one => one.App == app)?.First ?? Of(id).First;

    /// <summary>The table as a page of Markdown.</summary>
    public static string Page() => TablePage.Of(
        "The settings of release 6",
        ["Setting", "Of", "Whose value", "Kind", "Starts on", "Options", "A program may", "The user's hands alone", "axHelp asks under", "Off in every window's menu"],
        Rows.Select(row => (IReadOnlyList<string>)
        [
            row.Name,
            row.Apps.Count == 0 ? "all of axKit" : string.Join(", ", row.Apps.Select(app => AppTable.Of(app).Name)),
            TablePage.Words(row.Inherits),
            TablePage.Words(row.Kind),
            string.Join("; ", row.FirstIn.Select(one => $"{one.First.Words} in {AppTable.Of(one.App).Name}").Prepend(row.First.Words)),
            row.Options.Count == 0 ? "-" : string.Join(", ", row.Options),
            TablePage.Words(row.Program),
            row.HandsAlone ? "yes" : "no",
            row.HelpAsksUnder is { } under ? PermissionTable.Of(under).Name : "never",
            row.OffInEveryWindowsMenu ? "yes" : "no",
        ])) + "\nAfter release 6, by name alone: " + string.Join(", ", LaterNames) + ".\n";
}
