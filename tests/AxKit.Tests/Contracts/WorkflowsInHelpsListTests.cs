using AxKit.Core.Contracts;

namespace AxKit.Tests.Contracts;

/// <summary>
/// The databases of axVault and axWorkflow, the switches of a database of workflows and the list axHelp's key opens, by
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
    /// What stands for a locked workflow is the run in windows of its own, and the door of a window, which lets a request in
    /// and no act through. Nothing else it uses goes without its question.
    /// </summary>
    [Fact]
    public void A_database_that_runs_without_asking_opens_no_window_of_the_users()
    {
        Assert.Equal([PermissionId.AskOff, PermissionId.FlowOwnWindowsLocked, PermissionId.FlowOwnWindowsAi], StandsForAWorkflow(PermissionTable.Rows));
        Assert.Equal(Verdict.Asked, PermissionTable.Read(PermissionTable.Of(PermissionId.AskOff), Act.Anything, new PermissionNow(Stands: true)));
        Assert.All(new[] { PermissionId.FlowOwnWindowsLocked, PermissionId.FlowOwnWindowsAi }, id => Assert.Equal([Act.ActInItsOwnWindows], PermissionTable.Of(id).Asks));

        // A row of its own, one it shares with the unlocked ones, and a box.
        Assert.Single(StandsForAWorkflow([PermissionTable.Of(PermissionId.FlowOpenWindows) with { Stands = [YesLasts.UntilTakenBack] }]));
        Assert.Single(StandsForAWorkflow([PermissionTable.Of(PermissionId.FlowCommand) with { Stands = [YesLasts.UntilTakenBack] }]));
        Assert.Single(StandsForAWorkflow([PermissionTable.Of(PermissionId.FlowCommand) with { Box = PermissionTable.Of(PermissionId.Run).Box }]));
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
