namespace AxKit.Core.Contracts;

/// <summary>What the user can switch on for one database of workflows, and so for every workflow in it.</summary>
public enum WorkflowSwitchId
{
    /// <summary>Each is a row of the list axHelp's key opens (<see cref="HelpRow.ShownWorkflows"/>), which the user chooses.</summary>
    ShownInHelpsList,

    /// <summary>axHelp names one that fits the question asked in words, and runs it by its name.</summary>
    SuggestedByHelp,

    /// <summary>
    /// A run the user starts, from any search or axHelp, begins without the question while the database is unlocked. It is
    /// a run in windows of its own: what another row of <see cref="PermissionTable"/> asks is asked as before, a command line
    /// and a web address among it.
    /// </summary>
    UsersRunsUnasked,

    /// <summary>Each is a row of axWorkflow's MCP, which axAI can give to an AI. The user is asked about each run.</summary>
    SeenByAi,

    /// <summary>A run an AI starts begins without the question, as far as <see cref="UsersRunsUnasked"/> does for the user's.</summary>
    AisRunsUnasked,
}

/// <summary>Who started a run of a workflow. The switches stand in these two groups, and none of one counts in the other.</summary>
public enum RunStartedBy
{
    /// <summary>The user, by their own hands or by what they asked axHelp (the maintainer, 2027-01-01).</summary>
    TheUser,

    /// <summary>An AI, through axWorkflow's MCP.</summary>
    AnAi,
}

/// <summary>
/// One switch. <paramref name="Group"/> is whose runs it is about, and <paramref name="Label"/> its words in the form.
/// <paramref name="AtFirst"/> is how it stands for a new database, <paramref name="BuiltInAtFirst"/> for axKit's own
/// workflows, which are in none. <paramref name="Permission"/> is the row of <see cref="PermissionTable"/> that stands while
/// it is on, null where it gives none. <paramref name="Shows"/> is how the database must show, and
/// <paramref name="Under"/> the switch that must be on, for it to be on, null where that is no matter.
/// <paramref name="Caution"/> says whether the caution of <see cref="AiCaution"/> is heard before it goes on.
/// </summary>
public sealed record WorkflowSwitchRow(
    WorkflowSwitchId Id,
    RunStartedBy Group,
    string Label,
    bool AtFirst,
    bool BuiltInAtFirst,
    PermissionId? Permission,
    DatabaseShows? Shows = null,
    WorkflowSwitchId? Under = null,
    bool Caution = false);

/// <summary>
/// The switches of a database of workflows (src/AxKit.Core/notes/contracts.md). Each grants something, so they are kept
/// where the permissions are, by database, on this computer alone (<see cref="KeptIn"/>): one copied to another computer, or
/// brought back from a backup, starts with every one off. No workflow has a switch of its own: it is moved to another
/// database to change what it may do. What is one workflow's own is its signature (<see cref="WorkflowStepTable"/>). Every
/// workflow of the user's is in such a database: a plain file is a draft, and no switch covers it. A key of its own for a workflow is not in release 6. A row changes only at the maintainer's yes.
/// </summary>
public static class WorkflowSwitchTable
{
    /// <summary>The record they are kept in, never the database itself.</summary>
    public const FileId KeptIn = FileId.Permissions;

    public static readonly IReadOnlyList<WorkflowSwitchRow> Rows =
    [
        // As the database is hidden again, this goes off, and does not come back with the titles.
        new(WorkflowSwitchId.ShownInHelpsList, RunStartedBy.TheUser, "Show these workflows in axHelp's list",
            false, false, null, Shows: DatabaseShows.Discoverable),
        new(WorkflowSwitchId.SuggestedByHelp, RunStartedBy.TheUser, "Let axHelp suggest these workflows when they fit your question",
            false, true, PermissionId.HelpFlow),
        new(WorkflowSwitchId.UsersRunsUnasked, RunStartedBy.TheUser, "When you start one, from any search or axHelp, run it without asking",
            false, false, PermissionId.FlowOwnWindowsLocked),
        new(WorkflowSwitchId.SeenByAi, RunStartedBy.AnAi, "Let an AI see these workflows and ask you to run them",
            false, false, PermissionId.AiFlow),
        new(WorkflowSwitchId.AisRunsUnasked, RunStartedBy.AnAi, "Let an AI run these workflows without asking you",
            false, false, PermissionId.FlowOwnWindowsAi, Under: WorkflowSwitchId.SeenByAi, Caution: true),
    ];

    /// <summary>The row of a switch.</summary>
    public static WorkflowSwitchRow Of(WorkflowSwitchId id) => Rows[(int)id];

    /// <summary>The words over a group in the form.</summary>
    public static string Label(RunStartedBy group) => group switch
    {
        RunStartedBy.TheUser => "When you run them yourself",
        RunStartedBy.AnAi => "When an AI runs them",
        _ => throw new ArgumentOutOfRangeException(nameof(group)),
    };

    /// <summary>
    /// The switches that are on once what each needs is looked at: one that misses its need is off, and is kept as off. It
    /// is asked as a switch is turned and as the database is hidden or made discoverable.
    /// </summary>
    public static IReadOnlyList<WorkflowSwitchId> StayOn(IReadOnlyCollection<WorkflowSwitchId> on, DatabaseShows shows) => StayOn(Rows, on, shows);

    /// <summary>The same over the rows given.</summary>
    public static IReadOnlyList<WorkflowSwitchId> StayOn(IEnumerable<WorkflowSwitchRow> rows, IReadOnlyCollection<WorkflowSwitchId> on, DatabaseShows shows) =>
        [.. rows.Where(row => on.Contains(row.Id)
            && (row.Shows is null || row.Shows == shows)
            && (row.Under is not { } under || on.Contains(under))).Select(row => row.Id)];

    /// <summary>The table as a page of Markdown.</summary>
    public static string Page() => TablePage.Of(
        "The switches of a database of workflows",
        ["Group", "Words", "At first", "axKit's own at first", "The permission that stands", "Only while the database is", "Only while this is on", "A caution first"],
        Rows.Select(row => (IReadOnlyList<string>)
        [
            Label(row.Group),
            row.Label,
            row.AtFirst ? "on" : "off",
            row.BuiltInAtFirst ? "on" : "off",
            row.Permission is { } permission ? PermissionTable.Of(permission).Name : "none",
            row.Shows is { } shows ? TablePage.Words(shows) : "-",
            row.Under is { } under ? Of(under).Label : "-",
            row.Caution ? "yes" : "no",
        ]));
}
