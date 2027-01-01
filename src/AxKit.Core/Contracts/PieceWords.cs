namespace AxKit.Core.Contracts;

/// <summary>Each thing docs/axKit/pieces.md has axKit say or show in a piece in fixed words, in the order of the page.</summary>
public enum PieceWordId
{
    /// <summary>Why a button that cannot be used does nothing.</summary>
    ButtonWhyNot,

    RowSelected,
    RowDeselected,
    RowChecked,
    RowNotChecked,

    /// <summary>Why a row cannot be selected.</summary>
    RowWhyNot,

    /// <summary>The one row of an empty list.</summary>
    ListEmpty,

    TextNoNextHeading,

    /// <summary>Nothing further of any other kind, and nothing before of any kind.</summary>
    TextNoOther,

    TextCopied,

    /// <summary>The one line of an empty text.</summary>
    TextEmpty,

    /// <summary>A pasted text of several lines went in as one.</summary>
    FieldPastedAsOne,

    /// <summary>What is wrong with a field.</summary>
    FieldWrong,

    LinesNewLine,
    MenuUnavailable,

    /// <summary>Why a command that was chosen cannot be used.</summary>
    MenuWhyNot,

    /// <summary>The one line of an empty submenu.</summary>
    MenuEmptySubmenu,

    ScreenName,
    ScreenReading,
    ScreenKeysToProgram,

    /// <summary>Where the user is, and when the window's other places come back.</summary>
    ScreenOtherPlaces,

    /// <summary>Something is missing in a form.</summary>
    DialogMissing,

    /// <summary>Long work was cancelled.</summary>
    DialogCancelled,

    /// <summary>The one short line of what arrived, and the key that opens it.</summary>
    QueueArrived,

    /// <summary>Nothing waits, and the key of the list of notifications.</summary>
    QueueNothingWaits,

    /// <summary>What an action that is held up waits for, and the key that opens it.</summary>
    QueueHeldUp,

    /// <summary>How many questions are left.</summary>
    QueueLeft,

    QueueTakenBack,

    /// <summary>A window closed with this many questions waiting.</summary>
    QueueClosed,

    // The state of a row in the list of notifications, one at a time.

    /// <summary>It still needs an answer, read or not.</summary>
    NotificationWaiting,

    NotificationUnread,
    NotificationRead,

    /// <summary>Answered or done.</summary>
    NotificationResolved,

    /// <summary>It no longer applies: taken back, or its program is gone.</summary>
    NotificationOutdated,

    /// <summary>How many were found, with the best match.</summary>
    FinderFound,

    FinderNothingFound,
}

/// <summary>
/// Fixed words of a piece. <paramref name="Text"/> is as pieces.md gives it, letter for letter, with a hole by its name
/// (<see cref="TextHoles"/>); null is not decided: the page has it said and gives no words. <paramref name="Holes"/>
/// names all that is filled in. One that is not in the text is said after it; how the two are joined is not decided.
/// The hole "key" is filled from <see cref="KeyTable"/>, so that a key the user changed is said as changed.
/// </summary>
public sealed record PieceWordRow(PieceWordId Id, PieceId Piece, string? Text, IReadOnlyList<string> Holes);

/// <summary>
/// The fixed words of the pieces (src/AxKit.Core/notes/contracts.md), each once. The words every app shares and an app's
/// own are not here. A row changes only at the maintainer's yes.
/// </summary>
public static class PieceWords
{
    /// <summary>Every one once, in the order of <see cref="PieceWordId"/>.</summary>
    public static IReadOnlyList<PieceWordRow> Rows { get; } =
    [
        new(PieceWordId.ButtonWhyNot, PieceId.Button, null, []),
        new(PieceWordId.RowSelected, PieceId.Row, null, []),
        new(PieceWordId.RowDeselected, PieceId.Row, null, []),
        new(PieceWordId.RowChecked, PieceId.Row, "checked", []),
        new(PieceWordId.RowNotChecked, PieceId.Row, "not checked", []),
        new(PieceWordId.RowWhyNot, PieceId.Row, null, []),
        new(PieceWordId.ListEmpty, PieceId.List, null, []),
        new(PieceWordId.TextNoNextHeading, PieceId.ReadOnlyText, "No next heading", []),
        new(PieceWordId.TextNoOther, PieceId.ReadOnlyText, null, []),
        new(PieceWordId.TextCopied, PieceId.ReadOnlyText, "Copied", ["beginning"]),
        new(PieceWordId.TextEmpty, PieceId.ReadOnlyText, null, []),
        new(PieceWordId.FieldPastedAsOne, PieceId.OneLineField, null, []),
        new(PieceWordId.FieldWrong, PieceId.OneLineField, null, []),
        new(PieceWordId.LinesNewLine, PieceId.SeveralLines, "new line", []),
        new(PieceWordId.MenuUnavailable, PieceId.Menu, "unavailable", []),
        new(PieceWordId.MenuWhyNot, PieceId.Menu, null, []),
        new(PieceWordId.MenuEmptySubmenu, PieceId.Menu, null, []),
        new(PieceWordId.ScreenName, PieceId.TerminalScreen, "Screen of {program}", ["program"]),
        new(PieceWordId.ScreenReading, PieceId.TerminalScreen, "Reading the screen", []),
        new(PieceWordId.ScreenKeysToProgram, PieceId.TerminalScreen, "Keys to {program}", ["program"]),
        new(PieceWordId.ScreenOtherPlaces, PieceId.TerminalScreen, null, []),
        new(PieceWordId.DialogMissing, PieceId.Dialog, null, []),
        new(PieceWordId.DialogCancelled, PieceId.Dialog, null, []),
        new(PieceWordId.QueueArrived, PieceId.Queue, null, ["what", "key"]),
        new(PieceWordId.QueueNothingWaits, PieceId.Queue, "Nothing waits. {key} opens the past notifications", ["key"]),
        new(PieceWordId.QueueHeldUp, PieceId.Queue, null, ["what", "key"]),
        new(PieceWordId.QueueLeft, PieceId.Queue, null, []),
        new(PieceWordId.QueueTakenBack, PieceId.Queue, null, []),
        new(PieceWordId.QueueClosed, PieceId.Queue, null, []),
        new(PieceWordId.NotificationWaiting, PieceId.Queue, "waiting", []),
        new(PieceWordId.NotificationUnread, PieceId.Queue, "unread", []),
        new(PieceWordId.NotificationRead, PieceId.Queue, "read", []),
        new(PieceWordId.NotificationResolved, PieceId.Queue, "resolved", []),
        new(PieceWordId.NotificationOutdated, PieceId.Queue, "outdated", []),
        new(PieceWordId.FinderFound, PieceId.FieldWithList, null, []),
        new(PieceWordId.FinderNothingFound, PieceId.FieldWithList, "No commands match", ["typed"]),
    ];

    /// <summary>The row of one.</summary>
    public static PieceWordRow Of(PieceWordId id) => Rows[(int)id];

    /// <summary>The table as a page of Markdown.</summary>
    public static string Page() => TablePage.Of(
        "The fixed words of the pieces of release 6",
        ["Words", "Piece", "Text", "Filled in"],
        Rows.Select(row => (IReadOnlyList<string>)
        [
            TablePage.Words(row.Id),
            PieceTable.Of(row.Piece).Name,
            row.Text ?? "not decided",
            row.Holes.Count == 0 ? "-" : string.Join(", ", row.Holes),
        ]));
}
