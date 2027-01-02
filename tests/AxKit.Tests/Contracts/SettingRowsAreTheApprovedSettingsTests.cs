using AxKit.Core.Contracts;

namespace AxKit.Tests.Contracts;

/// <summary>
/// The table of the settings: every approved one once, each of an app or of all of axKit, with a kind of value and a
/// start value of that kind; the two switches alone stand over every value; what grants something is the user's hands'
/// alone. Each reading is tried on planted rows as well.
/// </summary>
[Trait("Holds", "settings")]
public sealed class SettingRowsAreTheApprovedSettingsTests
{
    private const string Approved =
        "bundle.ai bundle.network bundle.question-word bundle.font-family bundle.font-size bundle.font-bold bundle.theme "
        + "bundle.colours bundle.word-wrap bundle.say-new-line bundle.heading-sound bundle.entry-sounds "
        + "bundle.window-sound bundle.taskbar-flash bundle.say-why-refused bundle.event-log bundle.detailed-log bundle.keep-recent bundle.session-end "
        + "bundle.unlock-choice bundle.start-with-windows bundle.app-key-on bundle.chimes bundle.working-music bundle.line-ticks "
        + "bundle.behind-call bundle.status-words bundle.heading-signs bundle.lines-kept bundle.log-lines-that-leave ai.speak-replies ai.speak-tool-calls ai.speak-while-reading ai.silent-words "
        + "ai.allowed-unasked-words ai.background-sound ai.background-chords ai.say-background ai.show-thinking "
        + "ai.keep-conversations ai.keep-for ai.default-chat ai.time-stamps ai.model-firewall clipboard.record edit.say-line-numbers file.show-hidden file.show-period-names file.say-each-file file.row-says file.start-in "
        + "file.playing-speed help.question-log help.run-built-in list.new-list list.folder list.quick-add-list open.count-starts read.tell-changes "
        + "settings.process-says settings.process-order terminal.shell terminal.speak-output terminal.time-stamps vault.give-back vault.search-says "
        + "vault.default-database workflow.step-says";

    private static readonly SettingId[] Switches = [SettingId.AiSwitch, SettingId.NetworkSwitch];

    /// <summary>What lets a yes or an unlock last, or keeps more of what the user did, with the most closed value it has.</summary>
    private static readonly Dictionary<SettingId, StartValue> Closed = new()
    {
        [SettingId.EventLog] = StartValue.Off,
        [SettingId.DetailedLog] = StartValue.Off,
        [SettingId.KeepRecent] = StartValue.Off,
        [SettingId.SessionEnd] = StartValue.Option("window-closes"),
        [SettingId.UnlockChoice] = StartValue.Option("this-once"),
        [SettingId.LogLinesThatLeave] = StartValue.Off,
        [SettingId.AiKeepConversations] = StartValue.Off,
        [SettingId.HelpQuestionLog] = StartValue.Off,
        [SettingId.OpenCountStarts] = StartValue.Off,
    };

    /// <summary>What tells the user of a program, or keeps what it did, a file it changed too: none of it is a program's to change.</summary>
    private static readonly SettingId[] TellsOfAProgram =
    [
        SettingId.QuestionWord, SettingId.EventLog, SettingId.Chimes, SettingId.BehindCall, SettingId.TaskbarFlash, SettingId.StatusWords,
        SettingId.ReadTellChanges, SettingId.LinesKept, SettingId.LogLinesThatLeave, SettingId.WorkflowStepSays,
    ];

    [Fact]
    public void Every_approved_setting_has_one_row()
    {
        Assert.Equal(Enum.GetValues<SettingId>(), SettingTable.Rows.Select(row => row.Id));
        Assert.Equal(Approved.Split(' '), SettingTable.Rows.Select(row => row.Name));
        Assert.Equal(68, SettingTable.Rows.Select(row => row.Name).Distinct().Count());
        Assert.Empty(SettingTable.LaterNames.Intersect(SettingTable.Rows.Select(row => row.Name)));
    }

    [Fact]
    public void Every_setting_starts_on_a_value_of_its_kind()
    {
        Assert.Empty(ValueProblems(SettingTable.Rows));

        Assert.Single(ValueProblems([Row(SettingId.FontBold) with { First = StartValue.Number(1) }]));
        Assert.Single(ValueProblems([Row(SettingId.FontBold) with { Kind = ValueKind.Date }]));
        Assert.Single(ValueProblems([Row(SettingId.SessionEnd) with { First = StartValue.Option("never") }]));
        Assert.Single(ValueProblems([Row(SettingId.SessionEnd) with { Options = [] }]));
        Assert.Single(ValueProblems([Row(SettingId.ListNewList) with { Options = ["plain", "plain"] }]));
        Assert.Single(ValueProblems([Row(SettingId.WorkingMusic) with { FirstIn = [new(AppId.Ai, StartValue.None)] }]));
        Assert.Single(ValueProblems([Row(SettingId.WorkingMusic) with { FirstIn = [new(AppId.File, StartValue.On)] }]));
    }

    [Fact]
    public void A_start_value_in_one_app_stands_over_the_general_one()
    {
        Assert.Equal(StartValue.On, SettingTable.FirstIn(SettingId.WorkingMusic, AppId.Ai));
        Assert.Equal(StartValue.Off, SettingTable.FirstIn(SettingId.WorkingMusic, AppId.Terminal));
    }

    /// <summary>The maintainer, 2027-01-01: the line number while moving is a setting of axEdit's alone, off at first; elsewhere the key says it.</summary>
    [Fact]
    public void Line_numbers_are_said_while_moving_in_the_editor_alone_and_off_at_first()
    {
        var row = Row(SettingId.EditSayLineNumbers);
        Assert.Equal([AppId.Edit], row.Apps);
        Assert.Equal(StartValue.Off, row.First);
    }

    /// <summary>The maintainer, 2027-01-01: the flash on the taskbar is one value for every app, on at first.</summary>
    [Fact]
    public void The_flash_on_the_taskbar_is_one_setting_for_every_app()
    {
        var row = Row(SettingId.TaskbarFlash);
        Assert.Empty(row.Apps);
        Assert.Equal((Inherits.OneForAll, StartValue.On), (row.Inherits, row.First));
    }

    [Fact]
    public void Every_setting_is_of_the_app_its_name_says()
    {
        Assert.Empty(AppProblems(SettingTable.Rows));

        Assert.Single(AppProblems([Row(SettingId.FileShowHidden) with { Apps = [AppId.Edit] }]));
        Assert.Single(AppProblems([Row(SettingId.FileShowHidden) with { Apps = [] }]));
        Assert.Single(AppProblems([Row(SettingId.FileShowHidden) with { Inherits = Inherits.AppMayReplace }]));
        Assert.Single(AppProblems([Row(SettingId.WordWrap) with { Apps = [(AppId)99] }]));
    }

    [Fact]
    public void The_two_switches_alone_stand_over_every_value()
    {
        Assert.Empty(SwitchProblems(SettingTable.Rows));

        Assert.Single(SwitchProblems(Planted(SettingId.NetworkSwitch, row => row with { Inherits = Inherits.AppMayReplace })));
        Assert.Single(SwitchProblems(Planted(SettingId.Chimes, row => row with { Inherits = Inherits.Switch })));
        Assert.Single(SwitchProblems(Planted(SettingId.AiSwitch, row => row with { Apps = [AppId.Ai] })));
        Assert.Single(SwitchProblems(Planted(SettingId.AiSwitch, row => row with { HandsAlone = false })));
    }

    /// <summary>The maintainer, 2026-12-31: every window's menu turns them off, and axSettings alone turns one on again.</summary>
    [Fact]
    public void The_two_switches_alone_are_turned_off_in_every_windows_menu()
    {
        Assert.Equal(Switches, SettingTable.Rows.Where(row => row.OffInEveryWindowsMenu).Select(row => row.Id));
    }

    /// <summary>The maintainer, 2027-01-01: the settings that joined after the walks, each on the value that was told; and axTerminal says of no program that it seems to ask.</summary>
    [Fact]
    public void The_settings_that_joined_after_the_walks_start_as_they_were_told()
    {
        (SettingId Id, StartValue First)[] joined =
        [
            (SettingId.HeadingSigns, StartValue.On), (SettingId.LinesKept, StartValue.Number(20000)), (SettingId.LogLinesThatLeave, StartValue.Off),
            (SettingId.FileShowPeriodNames, StartValue.Off), (SettingId.FilePlayingSpeed, StartValue.Number(1)),
            (SettingId.SettingsProcessOrder, StartValue.Option("memory")), (SettingId.WorkflowStepSays, StartValue.Option("nothing")),
        ];
        Assert.All(joined, one => Assert.Equal(one.First, Row(one.Id).First));
        Assert.All(new[] { SettingId.HeadingSigns, SettingId.LinesKept, SettingId.LogLinesThatLeave }, id => Assert.Equal([AppId.Ai, AppId.Terminal], Row(id).Apps));
        Assert.DoesNotContain(SettingTable.Rows, row => row.Name.Contains("asks", StringComparison.Ordinal));
    }

    [Fact]
    public void A_setting_that_lets_a_yes_last_or_keeps_more_starts_closed()
    {
        Assert.All(Closed, one => Assert.Equal(one.Value, Row(one.Key).First));
    }

    /// <summary>The maintainer, 2027-01-01: the rule that keeps the model's server off the network is a switch of axAI's, off until the user turns it on, and no part of axNetwork.</summary>
    [Fact]
    public void The_firewall_rule_is_axAIs_switch_and_off_at_first()
    {
        var row = Row(SettingId.AiModelFirewall);
        Assert.Equal((StartValue.Off, true, ProgramMay.Nothing), (row.First, row.HandsAlone, row.Program));
        Assert.Equal([AppId.Ai], row.Apps);
        Assert.Equal([AppId.Ai], ConnectionTable.Of(ConnectionId.Firewall).From.Apps);
        Assert.Equal((StartedBy.User, ConnectionAsks.EachTime), (ConnectionTable.Of(ConnectionId.Firewall).StartedBy, ConnectionTable.Of(ConnectionId.Firewall).Asks));
    }

    /// <summary>The maintainer's answer of 2027-01-01: a file that changes is told from the start, and the setting turns the words off.</summary>
    [Fact]
    public void A_file_that_changes_is_told_until_the_user_turns_it_off()
    {
        Assert.Equal(StartValue.On, Row(SettingId.ReadTellChanges).First);
        Assert.Equal(Spoken.BySetting, EventTable.Of(EventId.ChangedOnDisk).Spoken);
    }

    /// <summary>The maintainer's walk of axFile, 2027-01-01: names with commas, the row's name always first; and the list is where it starts.</summary>
    [Fact]
    public void A_row_of_axFile_starts_with_its_name_and_axFile_in_its_list()
    {
        var says = Row(SettingId.FileRowSays);
        Assert.Equal(StartValue.Text("name, state, kind"), says.First);
        Assert.True(SaysItsNameFirst(says));
        Assert.False(SaysItsNameFirst(says with { First = StartValue.Text("state, name") }));
        Assert.False(SaysItsNameFirst(says with { First = StartValue.Text("name, owner") }));
        Assert.False(SaysItsNameFirst(says with { First = StartValue.Text("name, name") }));

        Assert.Equal(StartValue.Option("list"), Row(SettingId.FileStartIn).First);
        Assert.Equal((ProgramMay.Nothing, ProgramMay.Nothing), (says.Program, Row(SettingId.FileStartIn).Program));
    }

    /// <summary>The maintainer's walks of axSettings and axVault, 2027-01-01: what a row says starts with what names it, and no row of axVault's search says a password.</summary>
    [Fact]
    public void A_process_starts_with_its_name_and_an_entry_with_its_title_and_never_with_a_password()
    {
        var process = Row(SettingId.SettingsProcessSays);
        Assert.Equal(StartValue.Text("name, memory, processor use, number"), process.First);
        Assert.True(SaysItsNameFirst(process));

        var entry = Row(SettingId.VaultSearchSays);
        Assert.Equal(StartValue.Text("title, database, kind"), entry.First);
        Assert.True(SaysItsNameFirst(entry, "title"));
        Assert.False(SaysItsNameFirst(entry with { First = StartValue.Text("database, title") }, "title"));
        Assert.Empty(SaysAPassword(SettingTable.Rows));
        Assert.Single(SaysAPassword([entry with { Options = ["title", "password"] }]));
    }

    /// <summary>The same walks: the times of messages and of output are not said until the user turns them on, and no database is the default until one is chosen.</summary>
    [Fact]
    public void The_time_stamps_start_off_and_no_database_is_the_default_at_first()
    {
        Assert.Equal(StartValue.Off, Row(SettingId.AiTimeStamps).First);
        Assert.Equal(StartValue.Off, Row(SettingId.TerminalTimeStamps).First);
        Assert.Equal(StartValue.None, Row(SettingId.VaultDefaultDatabase).First);
    }

    /// <summary>
    /// The settings that let something happen or be kept and start on it, as approved, each with the value it starts on.
    /// The two switches grant nothing by themselves; help.run-built-in lets axHelp run axKit's own workflows; Start with
    /// Windows starts axKit at sign-in; clipboard.record keeps what is copied, in memory alone; ai.keep-for counts only
    /// once conversations are kept, and deletes none for its age until the user chooses a length (the maintainer, 2027-01-01). No program reads or changes one, and the user's hands alone do, Start with Windows
    /// apart, which axHelp may ask for.
    /// </summary>
    [Fact]
    public void The_settings_that_grant_or_keep_something_from_the_start_are_these_and_no_programs()
    {
        var open = new Dictionary<SettingId, StartValue>
        {
            [SettingId.AiSwitch] = StartValue.On,
            [SettingId.NetworkSwitch] = StartValue.On,
            [SettingId.StartWithWindows] = StartValue.On,
            [SettingId.AiKeepFor] = StartValue.Option("until-deleted"),
            [SettingId.ClipboardRecord] = StartValue.On,
            [SettingId.HelpRunsBuiltIn] = StartValue.On,
        };
        Assert.DoesNotContain(open.Keys, Closed.ContainsKey);
        Assert.All(open, one =>
        {
            Assert.Equal(one.Value, Row(one.Key).First);
            Assert.Equal(ProgramMay.Nothing, Row(one.Key).Program);
            Assert.Equal(one.Key != SettingId.StartWithWindows, Row(one.Key).HandsAlone);
        });
    }

    /// <summary>The settings beside the permissions: axHelp asks for what a program may ask for, and beside that for Start with Windows alone.</summary>
    [Fact]
    public void AxHelp_asks_for_no_setting_a_program_may_not_ask_for_but_Start_with_Windows()
    {
        Assert.Empty(HelpProblems(SettingTable.Rows));

        // Opened where a program may not ask, each such row; and shut, or under another row, where it may.
        Assert.All(SettingTable.Rows.Where(row => row.Program != ProgramMay.AskToChange), row =>
            Assert.Single(HelpProblems([row with { HelpAsksUnder = PermissionId.HelpSetting }])));
        Assert.All(SettingTable.Rows.Where(row => row.Id != SettingId.StartWithWindows), row =>
            Assert.Single(HelpProblems([row with { HelpAsksUnder = PermissionId.HelpStartWithWindows }])));
        Assert.Single(HelpProblems([Row(SettingId.FontBold) with { HelpAsksUnder = null }]));
        Assert.Single(HelpProblems([Row(SettingId.FontBold) with { Program = ProgramMay.Read }]));
        Assert.Single(HelpProblems([Row(SettingId.StartWithWindows) with { HelpAsksUnder = null }]));
        Assert.Single(HelpProblems([Row(SettingId.StartWithWindows) with { HandsAlone = true }]));

        // Start with Windows: the master password, and no alert that one Enter answers.
        var start = PermissionTable.Of(Row(SettingId.StartWithWindows).HelpAsksUnder!.Value);
        Assert.Equal([Act.ChangeStartWithWindows], start.Asks);
        Assert.True(start.MasterPassword);
        Assert.Empty(start.Alerts);
        Assert.Contains(Act.ChangeStartWithWindows, PermissionTable.Of(PermissionId.HelpSetting).Never);
        Assert.Contains(Act.ChangeStartWithWindows, PermissionTable.Of(PermissionId.Setting).Never);
    }

    [Fact]
    public void A_program_changes_nothing_that_is_the_users_hands_alone_or_a_protected_apps()
    {
        Assert.Empty(ProgramProblems(SettingTable.Rows));

        Assert.Single(ProgramProblems([Row(SettingId.SessionEnd) with { Program = ProgramMay.AskToChange }]));
        Assert.Single(ProgramProblems([Row(SettingId.AiSpeakReplies) with { Program = ProgramMay.Read, HandsAlone = false }]));
        Assert.Single(ProgramProblems([Row(SettingId.Chimes) with { Program = ProgramMay.AskToChange }]));
        Assert.Single(ProgramProblems([Row(SettingId.ReadTellChanges) with { Program = ProgramMay.AskToChange }]));
    }

    [Fact]
    public void The_page_has_a_line_for_every_setting()
    {
        var page = SettingTable.Page();
        Assert.All(SettingTable.Rows, row => Assert.Contains($"\n| {row.Name} |", page, StringComparison.Ordinal));
    }

    private static SettingRow Row(SettingId id) => SettingTable.Of(id);

    private static List<SettingRow> Planted(SettingId id, Func<SettingRow, SettingRow> change) =>
        [.. SettingTable.Rows.Select(row => row.Id == id ? change(row) : row)];

    private static List<string> ValueProblems(IEnumerable<SettingRow> rows) =>
        [.. rows.Where(row => !Starts(row, row.First)
            || row.FirstIn.Any(one => !Starts(row, one.First) || (row.Apps.Count > 0 && !row.Apps.Contains(one.App)))
            || row.Options.Distinct().Count() != row.Options.Count).Select(row => row.Name)];

    private static bool Starts(SettingRow row, StartValue first) =>
        first.Fits(row.Kind) && (first.Sort != StartsAs.Option || row.Options.Contains(first.Value!));

    private static List<string> SaysAPassword(IEnumerable<SettingRow> rows) =>
        [.. rows.Where(row => row.Options.Contains("password")).Select(row => row.Name)];

    private static bool SaysItsNameFirst(SettingRow row, string name = "name")
    {
        var names = row.First.Value!.Split(", ");
        return names[0] == name && names.Distinct().Count() == names.Length && !names.Except(row.Options).Any();
    }

    private static List<string> AppProblems(IEnumerable<SettingRow> rows) =>
        [.. rows.Where(row => row.Apps.Any(app => !Enum.IsDefined(app))
            || (!row.Name.StartsWith("bundle.", StringComparison.Ordinal)
                && (row.Apps.Count != 1
                    || row.Inherits != Inherits.AppsOwn
                    || !row.Name.StartsWith(AppTable.Of(row.Apps[0]).Word + ".", StringComparison.Ordinal)))).Select(row => row.Name)];

    private static List<string> SwitchProblems(IEnumerable<SettingRow> rows) =>
        [.. rows.Where(row => (row.Inherits == Inherits.Switch) != Switches.Contains(row.Id)
            || (Switches.Contains(row.Id) && (row.Apps.Count > 0 || row.Kind != ValueKind.YesNo || !row.HandsAlone))).Select(row => row.Name)];

    /// <summary>The rows off the rule: p.axhelp-start for Start with Windows, p.axhelp-set where a program may ask for the change, none for every other; and none that is the hands' alone.</summary>
    private static List<string> HelpProblems(IEnumerable<SettingRow> rows) =>
        [.. rows.Where(row => row.HelpAsksUnder != (row.Id == SettingId.StartWithWindows ? PermissionId.HelpStartWithWindows
                : row.Program == ProgramMay.AskToChange ? PermissionId.HelpSetting
                : null)
            || (row.HandsAlone && row.HelpAsksUnder is not null)).Select(row => row.Name)];

    private static List<string> ProgramProblems(IEnumerable<SettingRow> rows) =>
        [.. rows.Where(row => row.Program != ProgramMay.Nothing
            && (row.HandsAlone
                || TellsOfAProgram.Contains(row.Id)
                || (row.Apps.Count > 0 && row.Apps.All(app => AppTable.Of(app).Access == AppAccess.Protected)))).Select(row => row.Name)];
}
