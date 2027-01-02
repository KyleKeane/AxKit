using AxKit.Core.Contracts;

namespace AxKit.Tests.Contracts;

/// <summary>
/// The commands and the tools of release 6, copied from today's judgements and not confirmed: until the maintainer
/// confirms a row no program runs its command unasked, and to confirm one never loosens what is safety's (the maintainer,
/// 2027-01-01). Each reading is tried on planted rows as well.
/// </summary>
[Trait("Holds", "contracts")]
public sealed class CommandRowsTests
{
    /// <summary>
    /// The rows of the keys that act and run no command, each with why: what a piece does by itself, an answer, or a key
    /// that only refuses. The list is the builder's reading of the keys, which nobody has approved yet. A command made for one of
    /// them would be a new way in for programs, which is the maintainer's to decide.
    /// </summary>
    private static readonly Dictionary<KeyId, string> ActsWithoutCommand = new()
    {
        [KeyId.ActHere] = "does what the piece in focus does",
        [KeyId.MainAction] = "does what the window's main part does",
        [KeyId.ButtonPress] = "presses the button the user is on",
        [KeyId.SettingOnOff] = "a value of a form",
        [KeyId.SettingsAllOn] = "values of a form",
        [KeyId.SettingsAllOff] = "values of a form",
        [KeyId.FieldEditing] = "Windows' own editing of a field of one line",
        [KeyId.LinesNewLine] = "types",
        [KeyId.FullEditorNewLine] = "types",
        [KeyId.DialogButtonLetter] = "an answer",
        [KeyId.DialogAnswer] = "an answer",
        [KeyId.DialogAnswerAtOnce] = "an answer",
        [KeyId.DialogSend] = "an answer",
        [KeyId.DialogCancelWork] = "an answer",
        [KeyId.SmallBoxDo] = "the one act of its box",
        [KeyId.QueueGraveAnswer] = "an answer",
        [KeyId.QueueGraveDeny] = "an answer",
        [KeyId.FinderTake] = "takes the row the user is on",
        [KeyId.EditorTab] = "types",
    };

    [Fact]
    public void Every_command_has_one_row_and_one_name()
    {
        Assert.Equal(Enum.GetValues<CommandId>(), CommandTable.Rows.Select(row => row.Id));
        Assert.Equal(CommandTable.Rows.Count, CommandTable.Rows.Select(row => row.Name).Distinct(StringComparer.Ordinal).Count());
        Assert.All(CommandTable.Rows, row => Assert.Matches("^[a-z]+\\.[a-z]+(-[a-z]+)*$", row.Name));
        Assert.All(CommandTable.Rows, row => Assert.Equal(row.Id.ToString(), string.Concat(row.Name.Split('.', '-').Select(word => char.ToUpperInvariant(word[0]) + word[1..]))));
        Assert.All(CommandTable.Rows, row => Assert.NotEmpty(row.Windows));
    }

    [Fact]
    public void A_program_runs_no_command_unasked_until_its_row_is_confirmed()
    {
        Assert.DoesNotContain(CommandTable.Rows, row => row.Confirmed);
        Assert.Empty(LetThrough(CommandTable.Rows));

        // The same rows, each planted as confirmed: what the judgements would let through then.
        Assert.NotEmpty(LetThrough(CommandTable.Rows.Select(Confirmed)));
    }

    [Fact]
    public void To_confirm_a_row_loosens_nothing_of_safety()
    {
        foreach (var row in CommandTable.Rows.Select(Confirmed))
        {
            foreach (var window in row.Windows.Where(window => CommandTable.RunsUnasked(row, window)))
            {
                Assert.NotEqual(AppAccess.Protected, AppTable.Of(WindowTable.Of(window).App).Access);
                Assert.DoesNotContain(CommandTable.ReachIn(row, window), PermissionTable.NoProgramDoes);
                Assert.Null(row.HandsAlone);
            }
        }

        // A view in an ordinary window goes through once confirmed, and never in a protected app.
        var view = Confirmed(CommandTable.Of(CommandId.AllStatus));
        Assert.True(CommandTable.RunsUnasked(view, WindowId.ListLists));
        Assert.False(CommandTable.RunsUnasked(view, WindowId.VaultMain));

        // Each thing that is safety's, planted as harmless and confirmed.
        Assert.False(CommandTable.RunsUnasked(view with { Reaches = Act.UndoAChange }, WindowId.ListLists));
        Assert.False(CommandTable.RunsUnasked(view with { Reaches = Act.AnswerAQuestion }, WindowId.ListLists));
        Assert.False(CommandTable.RunsUnasked(view with { Reaches = Act.ComposeWhereEnterSends }, WindowId.TerminalMain));
        Assert.False(CommandTable.RunsUnasked(view with { HandsAlone = HandsAlone.ListOfCommands }, WindowId.ListLists));
    }

    [Fact]
    public void What_is_asked_every_time_is_asked_though_its_row_is_confirmed()
    {
        // The maintainer, 2026-12-31: a copy is asked each time. Planted as a view and confirmed it still is.
        var view = Confirmed(CommandTable.Of(CommandId.AllStatus));
        Assert.True(CommandTable.RunsUnasked(view, WindowId.ListLists));
        foreach (var act in (Act[])[Act.CopyToTheClipboard, Act.CutOrPaste, Act.OpenAnApp, Act.OpenAnAddress, Act.ChangeASetting, Act.ShowAPathOutsideItsFolder, Act.DeleteForGood,
            Act.WriteAnotherFile, Act.SaveTheWindowsFile, Act.StartAProgram, Act.SendTextToTheWindowsProgram])
        {
            Assert.False(CommandTable.RunsUnasked(view with { Reaches = act }, WindowId.ListLists), $"{act}");
        }

        // The one exception is a key to the window's own program, and no text goes with it.
        var interrupt = Confirmed(CommandTable.Of(CommandId.ConvInterrupt));
        Assert.True(CommandTable.RunsUnasked(interrupt, WindowId.TerminalMain));
        Assert.False(CommandTable.RunsUnasked(interrupt with { Takes = TextKind.Free }, WindowId.TerminalMain));
        Assert.False(CommandTable.RunsUnasked(interrupt with { Reaches = Act.StartAProgram }, WindowId.TerminalMain));
    }

    [Fact]
    public void A_command_asks_where_no_page_says_what_it_does()
    {
        CommandId[] moves = [CommandId.NavMoveUp, CommandId.NavMoveDown, CommandId.NavMoveTop, CommandId.NavMoveBottom];
        Assert.Equal(moves, CommandTable.Rows.Where(row => row.NotSaidIn is not null).Select(row => row.Id));
        Assert.All(moves.Select(CommandTable.Of).Select(Confirmed), row =>
        {
            Assert.True(CommandTable.RunsUnasked(row, WindowId.ListLists));
            Assert.False(CommandTable.RunsUnasked(row, WindowId.FileFolder));
            Assert.False(CommandTable.RunsUnasked(row, WindowId.UtilitiesMain));
        });
    }

    [Fact]
    public void What_a_row_says_of_some_windows_is_said_of_windows_that_have_it()
    {
        Assert.Empty(Elsewhere(CommandTable.Rows));

        var rename = CommandTable.Of(CommandId.NavRename);
        Assert.NotEmpty(Elsewhere([rename with { Further = new([WindowId.TerminalMain], Act.WriteAnotherFile) }]));
        Assert.NotEmpty(Elsewhere([rename with { NotSaidIn = [WindowId.TerminalMain] }]));
    }

    [Fact]
    public void What_the_Options_menu_sets_is_withheld_as_the_menu_is()
    {
        // Each command of its own that changes a setting, and the menu itself. A new one joins them.
        Assert.Equal(
            [CommandId.AllTextLarger, CommandId.AllTextSmaller, CommandId.BundleLoopingSounds, CommandId.ClipboardPause, CommandId.AllOptions, CommandId.TextWordWrap],
            CommandTable.Rows.Where(row => row.HandsAlone == HandsAlone.OptionsMenu).Select(row => row.Id));
        Assert.DoesNotContain(CommandTable.Rows, row => row.Reaches == Act.ChangeASetting && row.HandsAlone != HandsAlone.OptionsMenu);
    }

    [Fact]
    public void Undo_and_an_answer_are_never_a_programs()
    {
        foreach (var id in (CommandId[])[CommandId.TextUndo, CommandId.TextRedo, CommandId.NavUndo, CommandId.InboxDeny, CommandId.ListApprove, CommandId.ListDecline, CommandId.AllAskToggle, CommandId.AllEndPermissions])
        {
            var row = CommandTable.Of(id);
            Assert.All(row.Windows, window => Assert.True(CommandTable.SafetysOwn(row, window), $"{row.Name} in {window}"));
        }
    }

    [Fact]
    public void What_a_row_lets_through_has_its_reason_and_fits_its_act()
    {
        Assert.Empty(Problems(CommandTable.Rows));

        var add = CommandTable.Of(CommandId.EditAdd);
        Assert.NotEmpty(Problems([add with { Why = null }]));
        Assert.NotEmpty(Problems([add with { TakenBack = TakenBack.Never }]));
        Assert.NotEmpty(Problems([add with { Reaches = Act.WriteAnotherFile }]));
        Assert.NotEmpty(Problems([add with { Unasked = Unasked.OwnProgram }]));
        Assert.NotEmpty(Problems([CommandTable.Of(CommandId.AllStatus) with { Mark = Reach.Open }]));
    }

    [Fact]
    public void Every_command_of_a_key_has_its_row_in_every_window_that_hears_the_key()
    {
        Assert.Empty(Unheard(KeyTable.Rows));

        var find = KeyTable.Of(KeyId.EditSave);
        Assert.NotEmpty(Unheard([find with { Command = "edit.planted" }]));
        Assert.NotEmpty(Unheard([find with { Scope = KeyScope.Of(WindowId.ListLists) }]));
    }

    [Fact]
    public void A_key_that_acts_has_a_command_or_its_reason()
    {
        Assert.Equal(ActsWithoutCommand.Keys.Order(), WithoutCommand(KeyTable.Rows));
        Assert.Contains(KeyId.EditSave, WithoutCommand([KeyTable.Of(KeyId.EditSave) with { Command = null }]));
    }

    [Fact]
    public void The_commands_that_reach_further_in_one_app_are_these()
    {
        // One name has one meaning (the maintainer, 2026-11-25). Where a command reaches further in one app it says so here.
        Assert.Equal(
            [
                "text.new-line-after", "text.new-line-end", "text.cut", "text.paste", "nav.open", "nav.into", "nav.up", "nav.move-up", "nav.move-down", "nav.rename", "nav.move-to",
            ],
            CommandTable.Rows.Where(row => row.Further is not null).Select(row => row.Name));
        Assert.Equal(Reach.Change, CommandTable.MarkIn(CommandTable.Of(CommandId.NavRename), WindowId.ListLists));
        Assert.Equal(Reach.Act, CommandTable.MarkIn(CommandTable.Of(CommandId.NavRename), WindowId.FileFolder));
        Assert.False(CommandTable.RunsUnasked(Confirmed(CommandTable.Of(CommandId.NavRename)), WindowId.FileFolder));
        Assert.True(CommandTable.RunsUnasked(Confirmed(CommandTable.Of(CommandId.NavRename)), WindowId.ListLists));
    }

    [Fact]
    public void Each_tool_has_one_row_and_no_tool_does_what_no_program_does()
    {
        Assert.Equal(Enum.GetValues<ToolId>(), CommandTable.Tools.Select(row => row.Id));
        Assert.Equal(CommandTable.Tools.Count, CommandTable.Tools.Select(row => row.Name).Distinct(StringComparer.Ordinal).Count());
        Assert.DoesNotContain(CommandTable.Tools, row => row.Confirmed);
        Assert.Equal([ToolId.WindowRun], CommandTable.Tools.Where(row => row.Reaches is null).Select(row => row.Id));
        Assert.Empty(Forbidden(CommandTable.Tools));

        // The item may go to any list, whichever the window shows, so it is asked as the writing of another file is.
        Assert.Equal(Act.WriteAnotherFile, CommandTable.Of(ToolId.TaskAdd).Reaches);
        Assert.NotEmpty(Forbidden([CommandTable.Of(ToolId.DraftReport) with { Reaches = Act.SendAReport }]));
    }

    [Fact]
    public void The_pages_have_a_line_for_every_row()
    {
        Assert.Equal(CommandTable.Rows.Count + 2, Lines(CommandTable.Page()));
        Assert.Equal(CommandTable.Tools.Count + 2, Lines(CommandTable.ToolsPage()));
    }

    private static CommandRow Confirmed(CommandRow row) => row with { Confirmed = true };

    private static List<string> LetThrough(IEnumerable<CommandRow> rows) =>
        [.. rows.SelectMany(row => Enum.GetValues<WindowId>().Where(window => CommandTable.RunsUnasked(row, window)).Select(window => $"{row.Name} in {window}"))];

    private static List<string> Problems(IEnumerable<CommandRow> rows)
    {
        var problems = new List<string>();
        foreach (var row in rows)
        {
            if (row.Unasked != Unasked.Asks && string.IsNullOrWhiteSpace(row.Why))
            {
                problems.Add($"{row.Name} is let through with no reason");
            }

            var fits = row.Unasked switch
            {
                Unasked.View => row.Reaches is Act.ReadTheWindow or Act.MoveTheUser || row.Id == CommandId.ConvMark,
                Unasked.Undo => row.Reaches == Act.ChangeWhatTheWindowHolds && row.TakenBack != TakenBack.Never,
                Unasked.Harmless => row.Reaches is Act.MoveTheUser or Act.ChangeWhatTheWindowHolds,
                Unasked.OwnProgram => row.Reaches == Act.SendTextToTheWindowsProgram && row.Takes == TextKind.Nothing,
                _ => true,
            };
            if (!fits || (row.Mark == Reach.Act && row.Unasked is not (Unasked.Asks or Unasked.OwnProgram)))
            {
                problems.Add($"{row.Name} is let through as {row.Unasked}, which its act or its mark is not");
            }

            if (row.Mark == Reach.Open && row.Unasked != Unasked.Asks)
            {
                problems.Add($"{row.Name} opens something with no question");
            }

            if (row.Mark is Reach.Read && row.Reaches is not (Act.ReadTheWindow or Act.MoveTheUser))
            {
                problems.Add($"{row.Name} is marked as reading and does more");
            }
        }

        return problems;
    }

    private static List<string> Elsewhere(IEnumerable<CommandRow> rows) =>
    [
        .. from row in rows
           from window in (row.Further?.Windows ?? []).Concat(row.NotSaidIn ?? [])
           where !row.Windows.Contains(window)
           select $"{row.Name} says something of {window}, which does not have it",
    ];

    private static List<string> Unheard(IEnumerable<KeyRow> keys)
    {
        var rows = CommandTable.Rows.ToDictionary(row => row.Name, StringComparer.Ordinal);
        var unheard = new List<string>();
        foreach (var key in keys.Where(key => key.Command is not null))
        {
            if (!rows.TryGetValue(key.Command!, out var row))
            {
                unheard.Add($"{key.Command} has no row");
                continue;
            }

            var heardIn = WindowTable.Rows.Where(window => key.Scope.IsHeardIn(window)).Select(window => window.Id)
                .Concat(key.Scope.Reach == KeyReach.AnyProgram ? key.Scope.Windows : []);
            unheard.AddRange(heardIn.Except(row.Windows).Select(window => $"{key.Command} is heard in {window}"));
        }

        return unheard;
    }

    private static List<KeyId> WithoutCommand(IEnumerable<KeyRow> keys) =>
        [.. keys.Where(key => key.Effect == KeyEffect.Acts && key.Command is null).Select(key => key.Id).Distinct().Order()];

    private static List<string> Forbidden(IEnumerable<ToolRow> tools) =>
        [.. tools.Where(tool => tool.Reaches is { } act && PermissionTable.NoProgramDoes.Contains(act)).Select(tool => tool.Name)];

    private static int Lines(string page) => page.Split('\n').Count(line => line.StartsWith("| ", StringComparison.Ordinal));
}
