namespace AxKit.Core.Contracts;

/// <summary>Whether two states can hold at the same moment.</summary>
public enum AtOnce
{
    /// <summary>They can, and the key has the meaning of the first.</summary>
    FirstWins,

    /// <summary>They never do.</summary>
    Never,
}

/// <summary>Two states in which one chord has two meanings in one place.</summary>
public sealed record StatePair(KeyState First, KeyState Second, AtOnce AtOnce);

/// <summary>
/// What one chord means where two states meet (src/AxKit.Core/notes/contracts.md). A pair that shares a chord in one place
/// and has no row here is a collision (<see cref="KeyCollisions"/>), so that a new state is weighed against the others.
/// <see cref="KeyState.Any"/> and <see cref="KeyState.WhereNothingElse"/> give way to every state and are in no row. Which
/// one wins is the assistant's. Something is a state only where it changes what a key does, and a window has few: a window
/// with many is a sign of keys that mean too many things.
/// </summary>
public static class KeyStateTable
{
    public static readonly IReadOnlyList<StatePair> Rows =
    [
        // A question that waits is told first, in every field something is sent from, and the next press opens it.
        new(KeyState.AnAnswerWaits, KeyState.ValueMissing, AtOnce.FirstWins),
        new(KeyState.SendWasRefused, KeyState.ValueMissing, AtOnce.FirstWins),
        new(KeyState.AnAnswerWaits, KeyState.SendWasRefused, AtOnce.Never),

        // A grave alert has its own gesture, never the two Enters of another question, and no field. It is no long work, and
        // no row of it is selected.
        new(KeyState.GraveAlert, KeyState.OnAnswer, AtOnce.FirstWins),
        new(KeyState.GraveAlert, KeyState.AnswerCharged, AtOnce.Never),
        new(KeyState.GraveAlert, KeyState.OnFormValue, AtOnce.Never),
        new(KeyState.GraveAlert, KeyState.ValueMissing, AtOnce.Never),
        new(KeyState.GraveAlert, KeyState.OnWaitingRow, AtOnce.Never),
        new(KeyState.GraveAlert, KeyState.OwnWords, AtOnce.Never),
        new(KeyState.GraveAlert, KeyState.LongWork, AtOnce.Never),
        new(KeyState.GraveAlert, KeyState.SomethingSelected, AtOnce.Never),

        // On an answer that cannot be used now the reason is said, and nothing is charged or given. The focus is on one
        // thing at a time.
        new(KeyState.CannotBeUsed, KeyState.GraveAlert, AtOnce.FirstWins),
        new(KeyState.CannotBeUsed, KeyState.OnAnswer, AtOnce.FirstWins),
        new(KeyState.CannotBeUsed, KeyState.AnswerCharged, AtOnce.FirstWins),
        new(KeyState.CannotBeUsed, KeyState.OnWaitingRow, AtOnce.Never),
        new(KeyState.CannotBeUsed, KeyState.OnFormValue, AtOnce.Never),
        new(KeyState.AnswerCharged, KeyState.OnAnswer, AtOnce.FirstWins),
        new(KeyState.AnswerCharged, KeyState.OnWaitingRow, AtOnce.Never),
        new(KeyState.AnswerCharged, KeyState.OnFormValue, AtOnce.Never),
        new(KeyState.OnAnswer, KeyState.OnWaitingRow, AtOnce.Never),
        new(KeyState.OnAnswer, KeyState.OnFormValue, AtOnce.Never),
        new(KeyState.OnWaitingRow, KeyState.OnFormValue, AtOnce.Never),

        // The full editor stands over the field and sends nothing: Enter is a line there, and Escape leaves it first.
        new(KeyState.FullEditor, KeyState.AnAnswerWaits, AtOnce.FirstWins),
        new(KeyState.FullEditor, KeyState.SendWasRefused, AtOnce.FirstWins),
        new(KeyState.FullEditor, KeyState.OwnWords, AtOnce.FirstWins),
        new(KeyState.FullEditor, KeyState.OnAnswer, AtOnce.Never),
        new(KeyState.FullEditor, KeyState.AnswerCharged, AtOnce.Never),
        new(KeyState.FullEditor, KeyState.OnWaitingRow, AtOnce.Never),
        new(KeyState.FullEditor, KeyState.GraveAlert, AtOnce.Never),
        new(KeyState.FullEditor, KeyState.OnFormValue, AtOnce.Never),
        new(KeyState.FullEditor, KeyState.LongWork, AtOnce.Never),

        // While something long runs Escape stops it; the user writes nothing in that dialog.
        new(KeyState.LongWork, KeyState.SomethingSelected, AtOnce.FirstWins),
        new(KeyState.LongWork, KeyState.OwnWords, AtOnce.Never),
        new(KeyState.OwnWords, KeyState.SomethingSelected, AtOnce.Never),

        // On one workflow at a time, which uses the selected text or does not; and on none where nothing was found.
        new(KeyState.NothingFound, KeyState.SelectionTheWorkflowUses, AtOnce.Never),
        new(KeyState.NothingSelectedToPass, KeyState.WorkflowTakesNoText, AtOnce.Never),
    ];

    /// <summary>The row of two states, whichever is named first, null where there is none.</summary>
    public static StatePair? Of(IEnumerable<StatePair> rows, KeyState one, KeyState other) =>
        rows.SingleOrDefault(row => (row.First == one && row.Second == other) || (row.First == other && row.Second == one));

    /// <summary>The table as a page of Markdown.</summary>
    public static string Page() => TablePage.Of(
        "The states of a key that meet",
        ["State", "Other state", "Where both hold"],
        Rows.Select(row => (IReadOnlyList<string>)
            [TablePage.Words(row.First), TablePage.Words(row.Second), row.AtOnce == AtOnce.Never ? "they never do" : "the first wins"]));
}
