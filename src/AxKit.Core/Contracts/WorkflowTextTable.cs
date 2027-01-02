namespace AxKit.Core.Contracts;

/// <summary>What one press does with the selected text, in the search of the workflows.</summary>
public enum WorkflowText
{
    /// <summary>It runs, and the variable is an empty text.</summary>
    RunsWithNothing,

    /// <summary>A field for the text opens, then it runs with what was typed.</summary>
    AsksForTheText,

    /// <summary>Nothing runs: it says that the workflow uses the selected text, and names the key that passes it on.</summary>
    SaysToPassItOn,

    /// <summary>It runs with the selected text.</summary>
    RunsWithTheSelection,

    /// <summary>It runs, whatever is selected, and nothing of that goes along.</summary>
    Runs,

    /// <summary>Nothing runs: it says that the workflow takes no text.</summary>
    SaysItTakesNone,
}

/// <summary>
/// One case. <paramref name="Uses"/>: a step of the workflow names the selected text, its variable;
/// <paramref name="Selected"/>: something is selected, null where that is no matter; <paramref name="Key"/> is the row of
/// <see cref="KeyTable"/> that does it, which says the press and the state.
/// </summary>
public sealed record WorkflowTextRow(bool Uses, bool? Selected, KeyId Key, WorkflowText Does);

/// <summary>
/// The selected text is a variable of a workflow, and passing it on is a press of its own (the maintainer, 2027-01-01):
/// Enter never sends it, and Shift+Enter always does. The same in axWorkflow's search and in axOpen's place of the
/// workflows (<see cref="WindowTable.SearchRound"/>). What a step then does with it is asked at that step
/// (<see cref="WorkflowStepTable"/>). A row changes only at the maintainer's yes.
/// </summary>
public static class WorkflowTextTable
{
    public static readonly IReadOnlyList<WorkflowTextRow> Rows =
    [
        new(Uses: true, Selected: false, KeyId.WorkflowSearchRun, WorkflowText.RunsWithNothing),
        new(Uses: true, Selected: false, KeyId.WorkflowSearchAsksForTheText, WorkflowText.AsksForTheText),
        new(Uses: true, Selected: true, KeyId.WorkflowSearchSaysToPassOn, WorkflowText.SaysToPassItOn),
        new(Uses: true, Selected: true, KeyId.WorkflowSearchRunWith, WorkflowText.RunsWithTheSelection),
        new(Uses: false, Selected: null, KeyId.WorkflowSearchRun, WorkflowText.Runs),
        new(Uses: false, Selected: null, KeyId.WorkflowSearchTakesNoText, WorkflowText.SaysItTakesNone),
    ];

    /// <summary>The table as a page of Markdown.</summary>
    public static string Page() => TablePage.Of(
        "The selected text and a workflow",
        ["The workflow uses it", "Something is selected", "Key", "What happens"],
        Rows.Select(row => (IReadOnlyList<string>)
        [
            row.Uses ? "yes" : "no",
            row.Selected is { } selected ? selected ? "yes" : "no" : "either",
            string.Join(", ", KeyTable.Of(row.Key).Chords.Select(chord => chord.Words)),
            TablePage.Words(row.Does),
        ]));
}
