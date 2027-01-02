using AxKit.Core.Contracts;

namespace AxKit.Tests.Contracts;

/// <summary>
/// The databases of axVault and axWorkflow, the switches of a database of workflows, the levels of a workflow's steps with
/// what a signature covers, the cases of the selected text and the list axHelp's key opens, by
/// the maintainer's answers of 2027-01-01: a new database is hidden and closed, the titles of a discoverable one alone are
/// kept unencrypted, and none of axVault's is offered to anyone; the user's runs and an AI's each have their own switch for
/// going without the question. Each reading is tried on planted rows as well.
/// </summary>
[Trait("Holds", "tools-door")]
public sealed class WorkflowsInHelpsListTests
{
    [Fact]
    public void Every_switch_has_one_row_and_is_off_at_first_for_a_database_of_the_users()
    {
        Assert.Equal(Enum.GetValues<WorkflowSwitchId>(), WorkflowSwitchTable.Rows.Select(row => row.Id));
        Assert.Empty(OnAtFirst(WorkflowSwitchTable.Rows));
        Assert.Equal([WorkflowSwitchId.SuggestedByHelp], WorkflowSwitchTable.Rows.Where(row => row.BuiltInAtFirst).Select(row => row.Id));

        Assert.Single(OnAtFirst([WorkflowSwitchTable.Of(WorkflowSwitchId.ShownInHelpsList) with { AtFirst = true }]));
    }

    /// <summary>The two sides are told apart: each switch stands under whose runs it is about, and gives the permission of that side alone.</summary>
    [Fact]
    public void The_switches_stand_in_two_groups_and_each_gives_its_own_sides_permission()
    {
        Assert.Equal(
            [WorkflowSwitchId.ShownInHelpsList, WorkflowSwitchId.SuggestedByHelp, WorkflowSwitchId.UsersRunsUnasked],
            WorkflowSwitchTable.Rows.Where(row => row.Group == RunStartedBy.TheUser).Select(row => row.Id));
        Assert.Equal(
            [WorkflowSwitchId.SeenByAi, WorkflowSwitchId.AisRunsUnasked],
            WorkflowSwitchTable.Rows.Where(row => row.Group == RunStartedBy.AnAi).Select(row => row.Id));
        Assert.Equal(WorkflowSwitchTable.Rows.Count, WorkflowSwitchTable.Rows.Select(row => row.Label).Distinct().Count());

        Assert.Empty(OfTheOtherSide(WorkflowSwitchTable.Rows));
        Assert.Single(OfTheOtherSide([WorkflowSwitchTable.Of(WorkflowSwitchId.UsersRunsUnasked) with { Permission = PermissionId.FlowOwnWindowsAi }]));
        Assert.Single(OfTheOtherSide([WorkflowSwitchTable.Of(WorkflowSwitchId.SuggestedByHelp) with { Permission = PermissionId.AiFlow }]));
    }

    [Fact]
    public void To_show_workflows_in_axHelps_list_gives_no_permission()
    {
        Assert.Equal([WorkflowSwitchId.ShownInHelpsList], GivesNone(WorkflowSwitchTable.Rows));
        Assert.Empty(GivesNone([WorkflowSwitchTable.Of(WorkflowSwitchId.ShownInHelpsList) with { Permission = PermissionId.HelpFlow }]));

        // The row is the user's own hands, so nothing is asked of a permission there.
        var row = ConnectionTable.Of(ConnectionId.HelpRowToFlow);
        Assert.Equal((StartedBy.User, ConnectionAsks.No), (row.StartedBy, row.Asks));
        Assert.Equal([AppId.Help], row.From.Apps);
        Assert.Equal([AppId.Workflow], row.To.Apps);
    }

    /// <summary>The unencrypted names have one cause: a hidden database is not shown in axHelp's list, and one that is hidden again is shown there no more.</summary>
    [Fact]
    public void As_a_database_is_hidden_again_it_leaves_axHelps_list_and_keeps_its_other_switches()
    {
        var all = Enum.GetValues<WorkflowSwitchId>();
        Assert.Equal(all, WorkflowSwitchTable.StayOn(all, DatabaseShows.Discoverable));
        var hidden = WorkflowSwitchTable.StayOn(all, DatabaseShows.Hidden);
        Assert.Equal(all.Where(id => id != WorkflowSwitchId.ShownInHelpsList), hidden);

        // Made discoverable once more, it stays off.
        Assert.DoesNotContain(WorkflowSwitchId.ShownInHelpsList, WorkflowSwitchTable.StayOn(hidden, DatabaseShows.Discoverable));

        var planted = WorkflowSwitchTable.Of(WorkflowSwitchId.ShownInHelpsList) with { Shows = null };
        Assert.Single(WorkflowSwitchTable.StayOn([planted], all, DatabaseShows.Hidden));
    }

    [Fact]
    public void An_AI_runs_without_asking_only_where_it_may_see_the_workflows_and_after_a_caution()
    {
        Assert.Empty(WorkflowSwitchTable.StayOn([WorkflowSwitchId.AisRunsUnasked], DatabaseShows.Hidden));
        Assert.Equal(
            [WorkflowSwitchId.SeenByAi, WorkflowSwitchId.AisRunsUnasked],
            WorkflowSwitchTable.StayOn([WorkflowSwitchId.SeenByAi, WorkflowSwitchId.AisRunsUnasked], DatabaseShows.Hidden));
        Assert.Equal([WorkflowSwitchId.AisRunsUnasked], WorkflowSwitchTable.Rows.Where(row => row.Caution).Select(row => row.Id));

        var planted = WorkflowSwitchTable.Of(WorkflowSwitchId.AisRunsUnasked) with { Under = null };
        Assert.Single(WorkflowSwitchTable.StayOn([planted], [WorkflowSwitchId.AisRunsUnasked], DatabaseShows.Hidden));
    }

    [Fact]
    public void A_run_goes_without_the_question_only_by_the_switch_of_who_started_it()
    {
        var users = WorkflowSwitchId.UsersRunsUnasked;
        var sees = WorkflowSwitchId.SeenByAi;
        var ais = WorkflowSwitchId.AisRunsUnasked;

        Assert.Equal(Verdict.Goes, ARun(RunStartedBy.TheUser, users));
        Assert.Equal(Verdict.Goes, ARun(RunStartedBy.AnAi, sees, ais));

        Assert.Equal(Verdict.Asked, ARun(RunStartedBy.AnAi, users, sees));
        Assert.Equal(Verdict.Asked, ARun(RunStartedBy.TheUser, sees, ais));
        Assert.Equal(Verdict.Asked, ARun(RunStartedBy.AnAi, users, ais));
        Assert.Equal(Verdict.Asked, ARun(RunStartedBy.TheUser));
    }

    /// <summary>
    /// What stands for a locked workflow is the run in windows of its own, the door of a window, which lets a request in
    /// and no act through, and the hearing of a window while that window has the whole role Delegate, which acts on nothing.
    /// Nothing else it uses goes without its question.
    /// </summary>
    [Fact]
    public void A_database_that_runs_without_asking_opens_no_window_of_the_users()
    {
        Assert.Equal([PermissionId.AskOff, PermissionId.FlowOwnWindowsLocked, PermissionId.FlowOwnWindowsAi, PermissionId.FlowHears], StandsForAWorkflow(PermissionTable.Rows));
        Assert.Equal([Act.HearTheUsersWindow], PermissionTable.Of(PermissionId.FlowHears).Asks);
        Assert.Equal(Verdict.Asked, PermissionTable.Read(PermissionTable.Of(PermissionId.AskOff), Act.Anything, new PermissionNow(Stands: true)));
        Assert.All(new[] { PermissionId.FlowOwnWindowsLocked, PermissionId.FlowOwnWindowsAi }, id => Assert.Equal([Act.ActInItsOwnWindows], PermissionTable.Of(id).Asks));

        // A row of its own, its command lines, and a box.
        Assert.Single(StandsForAWorkflow([PermissionTable.Of(PermissionId.FlowOpenWindows) with { Stands = [YesLasts.UntilTakenBack] }]));
        Assert.Single(StandsForAWorkflow([PermissionTable.Of(PermissionId.FlowCommand) with { Stands = [YesLasts.UntilTakenBack] }]));
        Assert.Single(StandsForAWorkflow([PermissionTable.Of(PermissionId.FlowCommand) with { Box = PermissionTable.Of(PermissionId.Run).Box }]));
    }

    /// <summary>The maintainer's four levels (2027-01-01): every kind of step once, each on its level and with a reason.</summary>
    [Fact]
    public void Every_kind_of_step_has_one_row_on_one_of_four_levels()
    {
        Assert.Equal(Enum.GetValues<WorkflowStepId>(), WorkflowStepTable.Rows.Select(row => row.Id));
        Assert.Empty(StepProblems(WorkflowStepTable.Rows));
        Assert.Equal([WorkflowStepId.EventToAReceiver], WorkflowStepTable.Rows.Where(row => !row.Built).Select(row => row.Id));
        Assert.Equal([WorkflowStepId.CommandLine, WorkflowStepId.WebAddress, WorkflowStepId.EventToAReceiver], OnLevel(StepLevel.AsksOnce));
        Assert.Equal([WorkflowStepId.FilledCommandLine, WorkflowStepId.FilledWebAddress, WorkflowStepId.ScriptKeptElsewhere], OnLevel(StepLevel.AsksEveryTime));
        Assert.Equal(
            [WorkflowStepId.StartTheScreenReaderAgain, WorkflowStepId.EndTheScreenReader, WorkflowStepId.EndAProcessOfAxKit, WorkflowStepId.DeleteForGood],
            OnLevel(StepLevel.AsksGravely));

        var filled = WorkflowStepTable.Of(WorkflowStepId.FilledCommandLine);
        var end = WorkflowStepTable.Of(WorkflowStepId.EndTheScreenReader);
        Assert.Single(StepProblems([filled with { Level = StepLevel.AsksOnce, Signing = Signing.Covers, Permission = PermissionId.FlowCommand }]));
        Assert.Single(StepProblems([filled with { Signing = Signing.Covers }]));
        Assert.Single(StepProblems([filled with { Permission = PermissionId.FlowCommand }]));
        Assert.Single(StepProblems([end with { Level = StepLevel.AsksEveryTime }]));
        Assert.Single(StepProblems([end with { Signing = Signing.ByItsOwnAgreement }]));
        Assert.Single(StepProblems([end with { Reason = "" }]));
        Assert.Single(StepProblems([WorkflowStepTable.Of(WorkflowStepId.CommandLine) with { Permission = null }]));
        Assert.Single(StepProblems([WorkflowStepTable.Of(WorkflowStepId.Wait) with { Signing = Signing.Covers }]));
        Assert.Single(StepProblems([WorkflowStepTable.Of(WorkflowStepId.CopyToTheClipboard) with { UsersRunAlone = false }]));
    }

    /// <summary>The kinds the page of axWorkflow lists are the rows, by name and in order; what has no row never runs.</summary>
    [Fact]
    public void The_kinds_of_step_on_axWorkflows_page_are_the_rows()
    {
        var page = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "docs", "axKit", "apps-of-6", "axWorkflow.md")).ReplaceLineEndings("\n");
        Assert.Equal(KindsOnThePage(page), WorkflowStepTable.Rows.Select(row => row.Name));
        Assert.NotEqual(KindsOnThePage(page.Replace("Play a sound.", "Play a sound. Press a key.", StringComparison.Ordinal)), WorkflowStepTable.Rows.Select(row => row.Name));

        Assert.Equal(Verdict.Goes, WorkflowStepTable.Read(WorkflowStepId.PlayASound, Signed()));
        Assert.Equal(Verdict.Refused, WorkflowStepTable.Read((WorkflowStepId)WorkflowStepTable.Rows.Count, Signed(filledInToo: true) with { Remembered = true }));
    }

    private static List<string> KindsOnThePage(string page)
    {
        const string before = "**The kinds of step**";
        var from = page.IndexOf(before, StringComparison.Ordinal);
        from = page.IndexOf(": ", from + before.Length, StringComparison.Ordinal) + 2;
        var said = page[from..page.IndexOf("\n- ", from, StringComparison.Ordinal)].Replace("\n  ", " ", StringComparison.Ordinal);
        return [.. said.Split('.', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)];
    }

    /// <summary>
    /// The maintainer's two groups, 2027-01-01: the yes to a line is the user's, for the user's own runs. In a run an AI starts it counts only
    /// while the switch for its runs is on; without that the question has the denies and the one run.
    /// </summary>
    [Fact]
    public void A_yes_that_is_remembered_counts_in_an_AIs_run_only_by_the_switch_for_its_runs()
    {
        var line = WorkflowStepTable.Of(WorkflowStepId.CommandLine);
        StepNow By(SignedStart who, bool on = false) => new("steps", who, true, Remembered: true, AisRunsUnasked: on);

        Assert.Equal(Verdict.Goes, WorkflowStepTable.Read(line, By(SignedStart.UsersHands)));
        Assert.Equal(Verdict.Goes, WorkflowStepTable.Read(line, By(SignedStart.Help)));
        Assert.Equal(Verdict.Asked, WorkflowStepTable.Read(line, By(SignedStart.AnAi)));
        Assert.Equal(Verdict.Goes, WorkflowStepTable.Read(line, By(SignedStart.AnAi, on: true)));
        Assert.Equal(Verdict.Asked, WorkflowStepTable.Read(line, By(SignedStart.AProgram, on: true)));

        RequestAnswer[] once = [RequestAnswer.DenyOnce, RequestAnswer.DenyForTheSession, RequestAnswer.AllowOnce];
        Assert.Equal(once, WorkflowStepTable.AnswersTo(line, By(SignedStart.AnAi)));
        Assert.Equal(once, WorkflowStepTable.AnswersTo(line, By(SignedStart.AProgram)));
        Assert.Contains(RequestAnswer.AllowAlways, WorkflowStepTable.AnswersTo(line, By(SignedStart.UsersHands) with { Remembered = false }));
        Assert.Contains(RequestAnswer.AllowAlways, WorkflowStepTable.AnswersTo(line, By(SignedStart.AnAi, on: true) with { Remembered = false }));
        Assert.Empty(WorkflowStepTable.AnswersTo(line, By(SignedStart.UsersHands)));
    }

    /// <summary>The user's own run copies without asking; in an AI's the clipboard is asked every time, its switch on or not.</summary>
    [Fact]
    public void A_step_that_copies_is_asked_every_time_in_a_run_that_is_not_the_users()
    {
        var copy = WorkflowStepTable.Of(WorkflowStepId.CopyToTheClipboard);
        StepNow By(SignedStart who) => new("steps", who, true, Remembered: true, AisRunsUnasked: true);
        Assert.Equal(
            [SignedStart.UsersHands, SignedStart.Help],
            Enum.GetValues<SignedStart>().Where(who => WorkflowStepTable.Read(copy, By(who)) == Verdict.Goes));
        Assert.Equal([RequestAnswer.DenyOnce, RequestAnswer.DenyForTheSession, RequestAnswer.AllowOnce], WorkflowStepTable.AnswersTo(copy, By(SignedStart.AnAi)));
    }

    /// <summary>A command line or a web address with a text filled in: whatever was remembered or switched on, and in every run but one the user signed for that.</summary>
    [Fact]
    public void No_step_with_a_text_filled_in_runs_without_its_question()
    {
        var filled = WorkflowStepTable.Rows.Where(row => row.FilledIn).ToList();
        Assert.Equal([WorkflowStepId.FilledCommandLine, WorkflowStepId.FilledWebAddress], filled.Select(row => row.Id));
        Assert.Empty(UnaskedUnsigned(filled));
        Assert.Single(UnaskedUnsigned([filled[0] with { Level = StepLevel.AsksOnce }]));

        // Signed, it is still asked until its own agreement was given.
        Assert.All(filled, row => Assert.Equal(Verdict.Asked, WorkflowStepTable.Read(row, Signed())));
        Assert.All(filled, row => Assert.Equal(Verdict.Goes, WorkflowStepTable.Read(row, Signed(filledInToo: true))));
        Assert.Equal(Verdict.Asked, PermissionTable.Read(PermissionTable.Of(PermissionId.FlowFilledIn), Act.RunALineThatCanChange, new PermissionNow(true, true, true)));
    }

    [Fact]
    public void A_signature_covers_what_was_signed_and_never_the_fourth_level()
    {
        var line = WorkflowStepTable.Of(WorkflowStepId.CommandLine);
        Assert.Equal(Verdict.Asked, WorkflowStepTable.Read(line, Signed() with { Signature = null }));
        Assert.Equal(Verdict.Goes, WorkflowStepTable.Read(line, Signed()));
        Assert.Equal(Verdict.Goes, WorkflowStepTable.Read(line, Signed() with { Signature = null, Remembered = true }));

        Assert.Equal(
            [WorkflowStepId.ScriptKeptElsewhere, WorkflowStepId.StartTheScreenReaderAgain, WorkflowStepId.EndTheScreenReader, WorkflowStepId.EndAProcessOfAxKit, WorkflowStepId.DeleteForGood],
            WorkflowStepTable.Rows.Where(row => WorkflowStepTable.Read(row, Signed(filledInToo: true) with { Remembered = true }) == Verdict.Asked).Select(row => row.Id));

        // What is not built is no step of release 6, signed or not.
        Assert.Equal(Verdict.Refused, WorkflowStepTable.Read(WorkflowStepTable.Of(WorkflowStepId.EventToAReceiver), Signed(filledInToo: true)));
    }

    /// <summary>It counts for the user's own hands, for the workflow exactly as it was, in the very file it was signed in.</summary>
    [Fact]
    public void A_signature_counts_for_no_AI_no_program_and_no_changed_workflow()
    {
        Assert.Equal(Enum.GetValues<SignedStart>(), WorkflowStepTable.Starts.Select(row => row.Id));
        Assert.True(WorkflowStepTable.IsSigned(Signed()));
        Assert.Equal([SignedStart.UsersHands], Enum.GetValues<SignedStart>().Where(start => WorkflowStepTable.IsSigned(Signed() with { StartedBy = start })));
        Assert.False(WorkflowStepTable.IsSigned(Signed() with { Steps = "changed" }));
        Assert.False(WorkflowStepTable.IsSigned(Signed() with { InItsPlace = false }));
        Assert.False(WorkflowStepTable.IsSigned(Signed() with { Signature = null }));

        // One workflow's own, in its database, and no switch of that database.
        Assert.Contains("its signature", FileTable.Of(FileId.Workflows).Holds, StringComparison.Ordinal);
        Assert.DoesNotContain(Enum.GetNames<WorkflowSwitchId>(), name => name.Contains("Sign", StringComparison.Ordinal));
    }

    /// <summary>The maintainer's four cases (2027-01-01) and the two of a workflow that takes no text, each with the key that does it.</summary>
    [Fact]
    public void The_four_cases_of_the_selected_text_are_all_there()
    {
        Assert.Empty(CaseProblems(WorkflowTextTable.Rows));
        Assert.Equal(6, WorkflowTextTable.Rows.Count);

        foreach (var row in WorkflowTextTable.Rows)
        {
            Assert.Single(CaseProblems([.. WorkflowTextTable.Rows.Where(one => one != row)]));
        }

        // Enter that sends the selection, and a key that runs where it only says something.
        Assert.Equal(2, CaseProblems(ChangedCase(WorkflowText.SaysToPassItOn, row => row with { Does = WorkflowText.RunsWithTheSelection })).Count);
        Assert.NotEmpty(CaseProblems(ChangedCase(WorkflowText.SaysItTakesNone, row => row with { Key = KeyId.WorkflowSearchRunWith })));
        Assert.Equal([WindowId.WorkflowSearch], KeyTable.Of(KeyId.WorkflowSearchSaysToPassOn).Scope.Windows);
        Assert.Contains(WindowId.WorkflowSearch, WindowTable.SearchRound);
    }

    [Fact]
    public void A_new_database_is_hidden_and_the_titles_alone_are_kept_unencrypted()
    {
        Assert.Equal([AppId.Vault, AppId.Workflow], DatabaseTable.Rows.Select(row => row.App));
        Assert.Empty(DatabaseProblems(DatabaseTable.Rows));

        var vault = DatabaseTable.Rows[0];
        Assert.Single(DatabaseProblems([vault with { First = DatabaseShows.Discoverable }]));
        Assert.Single(DatabaseProblems([vault with { Titles = FileId.WorkflowTitles }]));
        Assert.Single(DatabaseProblems([vault with { Titles = FileId.VaultDatabases }]));
        Assert.Single(DatabaseProblems([vault with { Store = FileId.VaultPlaces }]));
    }

    [Fact]
    public void AxHelps_list_starts_with_Ask_and_has_no_row_for_a_template()
    {
        Assert.Equal([HelpRow.Ask, HelpRow.PictureOfTheWindow, HelpRow.PictureOfTheScreen, HelpRow.ShownWorkflows], WindowTable.HelpRows);
        Assert.Equal(WindowTable.HelpRows, Enum.GetValues<HelpRow>());
        Assert.Equal([HelpRow.Ask], WindowTable.HelpRowsWithTheSelection);
        Assert.Equal([WindowId.VaultPut], KeyTable.Of(KeyId.VaultPutNew).Scope.Windows);
    }

    private static List<WorkflowStepId> OnLevel(StepLevel level) => [.. WorkflowStepTable.Rows.Where(row => row.Level == level).Select(row => row.Id)];

    /// <summary>A run the user started by hand of a workflow they signed, unchanged and where it was signed.</summary>
    private static StepNow Signed(bool filledInToo = false) => new("as signed", SignedStart.UsersHands, true, Signature: new WorkflowSignature("as signed", filledInToo));

    /// <summary>
    /// A row without a reason; on a level that does not fit what it does; or asked under a permission, or covered by a
    /// signature, that does not fit the level.
    /// </summary>
    private static List<WorkflowStepId> StepProblems(IEnumerable<WorkflowStepRow> rows) =>
        [.. rows.Where(row => string.IsNullOrWhiteSpace(row.Reason)
            || (row.FilledIn && row.Level < StepLevel.AsksEveryTime)
            || (row.UsersRunAlone != (row.Id == WorkflowStepId.CopyToTheClipboard))
            || (row.Id is WorkflowStepId.StartTheScreenReaderAgain or WorkflowStepId.EndTheScreenReader or WorkflowStepId.EndAProcessOfAxKit or WorkflowStepId.DeleteForGood && row.Level != StepLevel.AsksGravely)
            || (row.Built && row.Permission != row.Level switch
            {
                StepLevel.NeverAsks => row.UsersRunAlone ? PermissionId.Clipboard : (PermissionId?)null,
                StepLevel.AsksOnce => PermissionId.FlowCommand,
                StepLevel.AsksEveryTime => PermissionId.FlowFilledIn,
                _ => PermissionId.FlowEndsReader,
            })
            || row.Signing != row.Level switch
            {
                StepLevel.NeverAsks => Signing.NothingToSign,
                StepLevel.AsksOnce => Signing.Covers,
                StepLevel.AsksEveryTime when row.Id != WorkflowStepId.ScriptKeptElsewhere => Signing.ByItsOwnAgreement,
                _ => Signing.Never,
            }).Select(row => row.Id)];

    /// <summary>The steps that some run without a signature that counts lets go unasked.</summary>
    private static List<WorkflowStepId> UnaskedUnsigned(IEnumerable<WorkflowStepRow> rows) =>
        [.. rows.Where(row => Enum.GetValues<SignedStart>().Any(start => new[] { true, false }.Any(remembered =>
            WorkflowStepTable.Read(row, new StepNow("steps", start, true, remembered)) != Verdict.Asked))).Select(row => row.Id)];

    /// <summary>Each of the cases that is not there as the maintainer said it, with its press, its state and whether it runs.</summary>
    private static List<WorkflowText> CaseProblems(IReadOnlyList<WorkflowTextRow> rows)
    {
        (bool Uses, bool? Selected, KeyName Key, HeldKeys Held, KeyState State, KeyEffect Effect, WorkflowText Does)[] cases =
        [
            (true, false, KeyName.Enter, HeldKeys.None, KeyState.Any, KeyEffect.Acts, WorkflowText.RunsWithNothing),
            (true, false, KeyName.Enter, HeldKeys.Shift, KeyState.NothingSelectedToPass, KeyEffect.Acts, WorkflowText.AsksForTheText),
            (true, true, KeyName.Enter, HeldKeys.None, KeyState.SelectionTheWorkflowUses, KeyEffect.Reads, WorkflowText.SaysToPassItOn),
            (true, true, KeyName.Enter, HeldKeys.Shift, KeyState.Any, KeyEffect.Acts, WorkflowText.RunsWithTheSelection),
            (false, null, KeyName.Enter, HeldKeys.None, KeyState.Any, KeyEffect.Acts, WorkflowText.Runs),
            (false, null, KeyName.Enter, HeldKeys.Shift, KeyState.WorkflowTakesNoText, KeyEffect.Reads, WorkflowText.SaysItTakesNone),
        ];
        bool Is(WorkflowTextRow row, (bool Uses, bool? Selected, KeyName Key, HeldKeys Held, KeyState State, KeyEffect Effect, WorkflowText Does) wanted)
        {
            var key = KeyTable.Of(row.Key);
            return row.Does == wanted.Does && row.Uses == wanted.Uses && row.Selected == wanted.Selected && key.State == wanted.State && key.Effect == wanted.Effect
                && key.Chords.Count == 1 && key.Chords[0].Key == wanted.Key && key.Chords[0].Held == wanted.Held;
        }

        return [.. cases.Where(wanted => rows.Count(row => row.Does == wanted.Does) != 1 || !rows.Any(row => Is(row, wanted))).Select(wanted => wanted.Does)];
    }

    private static List<WorkflowTextRow> ChangedCase(WorkflowText does, Func<WorkflowTextRow, WorkflowTextRow> change) =>
        [.. WorkflowTextTable.Rows.Select(row => row.Does == does ? change(row) : row)];

    private static List<WorkflowSwitchId> OnAtFirst(IEnumerable<WorkflowSwitchRow> rows) => [.. rows.Where(row => row.AtFirst).Select(row => row.Id)];

    private static List<WorkflowSwitchId> GivesNone(IEnumerable<WorkflowSwitchRow> rows) => [.. rows.Where(row => row.Permission is null).Select(row => row.Id)];

    /// <summary>A switch of the user's side that gives a permission an AI asks under, or the other way round.</summary>
    private static List<WorkflowSwitchId> OfTheOtherSide(IEnumerable<WorkflowSwitchRow> rows) =>
        [.. rows.Where(row => row.Permission is { } id
            && (PermissionTable.Of(id).RunsOf ?? (PermissionTable.Of(id).Askers.Contains(Asker.Ai) ? RunStartedBy.AnAi : RunStartedBy.TheUser)) != row.Group).Select(row => row.Id)];

    /// <summary>What a run in windows of its own is told, of an unlocked database with these switches turned on.</summary>
    private static Verdict ARun(RunStartedBy by, params WorkflowSwitchId[] turnedOn)
    {
        var on = WorkflowSwitchTable.StayOn(turnedOn, DatabaseShows.Hidden);
        var row = PermissionTable.Rows.Single(row => row.RunsOf == by && row.Asks.Contains(Act.ActInItsOwnWindows));
        return PermissionTable.Read(row, Act.ActInItsOwnWindows, new PermissionNow(Stands: on.Any(id => WorkflowSwitchTable.Of(id).Permission == row.Id), Run: by));
    }

    private static List<PermissionId> StandsForAWorkflow(IEnumerable<PermissionRow> rows) =>
        [.. rows.Where(row => row.Askers.Contains(Asker.LockedWorkflow) && (row.Stands.Count > 0 || row.Box is not null)).Select(row => row.Id)];

    /// <summary>The store sealed, the titles in a file of their own of the same app, which no program is led to.</summary>
    private static List<AppId> DatabaseProblems(IEnumerable<DatabaseRow> rows) =>
        [.. rows.Where(row => row.First != DatabaseShows.Hidden
            || FileTable.Of(row.Store) is not { KeptAs: KeptAs.SealedZip or KeptAs.ZipPlainOrSealed }
            || FileTable.Of(row.Store).Owner != row.App
            || FileTable.Of(row.Titles) is not { KeptAs: KeptAs.PlainJson, Place: FilePlace.ThisComputer, Program: ProgramWay.None }
            || FileTable.Of(row.Titles).Owner != row.App).Select(row => row.App)];
}
