namespace AxKit.Core.Contracts;

/// <summary>The utilities of axUtilities in release 6.</summary>
public enum UtilityId
{
    Calculate,
}

/// <summary>What a utility can be marked as, beside its place in axUtilities.</summary>
public enum UtilityMark
{
    /// <summary>It has a key of its own.</summary>
    Key,

    /// <summary>A workflow can use it as a step.</summary>
    WorkflowStep,

    /// <summary>It is offered to an AI as a function.</summary>
    OfferedToAi,

    /// <summary>Another program can use it through axKit's own API. Not built in release 6 (the row is the assistant's).</summary>
    ProgramApi,
}

/// <summary>One utility. <paramref name="Does"/> is the whole of what it works out.</summary>
public sealed record UtilityRow(UtilityId Id, string Name, IReadOnlyList<string> Does);

/// <summary>
/// One mark, for every utility alike. A utility that carries it is listed by itself in <paramref name="ManagedIn"/>, and
/// the user turns it on and off there. <paramref name="OnAtFirst"/> is how a new utility has it.
/// </summary>
public sealed record UtilityMarkRow(UtilityMark Id, AppId ManagedIn, bool OnAtFirst);

/// <summary>
/// The utilities of release 6 and their marks (src/AxKit.Core/notes/contracts.md). A utility works a value out of a
/// value: it reaches no file, no network and no other app. A row changes only at the maintainer's yes.
/// </summary>
public static class UtilityTable
{
    public static readonly IReadOnlyList<UtilityRow> Rows =
    [
        // Percent is always the hundredth part: 200 + 10% is 200.1, and 50% alone is 0.5 (the maintainer, 2027-01-01).
        new(UtilityId.Calculate, "Calculate", ["plus", "minus", "times", "divided", "brackets", "percent"]),
    ];

    /// <summary>The marks. An AI gets a utility only once the user turned its mark on, and the AI's own entry as well (<see cref="PermissionId.AiUtility"/>).</summary>
    public static readonly IReadOnlyList<UtilityMarkRow> Marks =
    [
        new(UtilityMark.Key, AppId.Settings, false),
        new(UtilityMark.WorkflowStep, AppId.Workflow, true),
        new(UtilityMark.OfferedToAi, AppId.Ai, false),
        new(UtilityMark.ProgramApi, AppId.Settings, false),
    ];

    /// <summary>The row of a utility.</summary>
    public static UtilityRow Of(UtilityId id) => Rows[(int)id];

    /// <summary>The row of a mark.</summary>
    public static UtilityMarkRow Of(UtilityMark id) => Marks[(int)id];

    /// <summary>The utilities as a page of Markdown.</summary>
    public static string Page() => TablePage.Of(
        "The utilities of release 6",
        ["Utility", "What it works out"],
        Rows.Select(row => (IReadOnlyList<string>)[row.Name, string.Join(", ", row.Does)]));

    /// <summary>The marks as a page of Markdown.</summary>
    public static string MarksPage() => TablePage.Of(
        "The marks of a utility",
        ["Mark", "Managed in", "At first"],
        Marks.Select(row => (IReadOnlyList<string>)[TablePage.Words(row.Id), AppTable.Of(row.ManagedIn).Name, row.OnAtFirst ? "on" : "off"]));
}
