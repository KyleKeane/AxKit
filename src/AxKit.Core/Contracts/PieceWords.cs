namespace AxKit.Core.Contracts;

/// <summary>
/// Each thing docs/axKit/pieces.md has axKit say or show in a piece in fixed words, in the order of the page, and the
/// fixed words every window shares, last.
/// </summary>
public enum PieceWordId
{
    /// <summary>Why a button that cannot be used does nothing.</summary>
    ButtonWhyNot,

    RowSelected,
    RowDeselected,

    /// <summary>How many are selected: after either of the two, where it is more than the one row, and alone after Select all.</summary>
    RowCountSelected,

    /// <summary>After Deselect all, and after the Escape that deselects.</summary>
    RowNoneSelected,

    RowChecked,
    RowNotChecked,

    /// <summary>Every row of a list with settings was turned on.</summary>
    ListAllChecked,

    /// <summary>Every row of one was turned off.</summary>
    ListNoneChecked,

    /// <summary>Why a row cannot be selected, where the app gives no words of its own.</summary>
    RowWhyNot,

    /// <summary>A command on no row, in every window with a list.</summary>
    RowNothingSelected,

    /// <summary>The one row of an empty list.</summary>
    ListEmpty,

    /// <summary>Why no row moves: the app may give a reason of its own in place of this one and the next.</summary>
    ListSorted,

    ListKeepsItsOrder,

    /// <summary>A row was to be moved, and the list is on a heading.</summary>
    ListHeadingMovesWithShift,

    /// <summary>A section was to be moved, and there is none.</summary>
    ListNoSections,

    TextNoNextHeading,

    /// <summary>Nothing further of any other kind, and nothing before of any kind.</summary>
    TextNoOther,

    TextCopied,

    /// <summary>The one line of an empty text.</summary>
    TextEmpty,

    /// <summary>Why <see cref="KeyId.LinesNewLineAfter"/> makes no line in a read-only text.</summary>
    TextNoNewLine,

    /// <summary>A pasted text of several lines went in as one, in the place of the selection; it is never sent.</summary>
    FieldPastedAsOne,

    /// <summary>The same as <see cref="TextNoNewLine"/>, in a field of one line.</summary>
    FieldNoNewLine,

    /// <summary>What is wrong with a field.</summary>
    FieldWrong,

    /// <summary>A line break was typed. One that came with a paste is not said so: the paste has its own words.</summary>
    LinesNewLine,

    /// <summary>A paste went in. The text is never said, since it can be a password.</summary>
    LinesPasted,

    LinesPastedSeveral,

    /// <summary>The clipboard holds no text.</summary>
    LinesNothingToPaste,

    /// <summary>The line of <see cref="KeyId.LinesNewLineAfter"/> went in; one Undo takes it out.</summary>
    LinesLineAdded,

    /// <summary>An empty line was there already, and the caret is on it.</summary>
    LinesLineReady,

    /// <summary>After either, for the line at the end of the text.</summary>
    LinesAtTheEnd,

    /// <summary>The mode of a text that fills its window was changed to this one; it cuts off what is being said.</summary>
    LinesNavigationMode,

    LinesEditMode,

    /// <summary>A key that would change the text in navigation mode.</summary>
    LinesNavigationRefuses,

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

    /// <summary>Something is missing in a form, which stays open with the focus in that field; the caller may give words of its own.</summary>
    DialogMissing,

    /// <summary>The confirming answer does nothing yet: the box that has to be checked first is not.</summary>
    DialogBoxNotChecked,

    /// <summary>Long work was cancelled.</summary>
    DialogCancelled,

    /// <summary>Escape closed a form the user had opened.</summary>
    DialogFormCancelled,

    /// <summary>A first Enter charged the answer the list is on.</summary>
    DialogAnswerCharged,

    /// <summary>After a question one very short hint says the keys that answer it.</summary>
    DialogKeysHint,

    /// <summary>
    /// The one short line of what arrived: the user's own word (<see cref="SettingId.QuestionWord"/>, gone with its stop
    /// where the user emptied it), the kind, who asks, and the key that opens it.
    /// </summary>
    QueueArrived,

    /// <summary>The same where nobody asks, as of a failure: what arrived in place of the kind and who asks (the assistant's).</summary>
    QueueArrivedUnasked,

    // The kinds of what arrived, as the line names them.
    QueueKindQuestion,
    QueueKindPermission,

    /// <summary>A plan an AI asks the user to approve.</summary>
    QueueKindApproval,

    /// <summary>What offers to run something for the user.</summary>
    QueueKindAutomation,

    /// <summary>
    /// The same of a hidden window, said by axInbox: the app and the kind, never a word of the window's. Which kinds:
    /// <see cref="EventTable.PassedOnWhenHidden"/>.
    /// </summary>
    QueueArrivedHidden,

    /// <summary>Nothing waits, and the key of the list of notifications.</summary>
    QueueNothingWaits,

    /// <summary>What an action that is held up waits for, and the key that opens it.</summary>
    QueueHeldUp,

    /// <summary>How many questions are left.</summary>
    QueueLeft,

    QueueTakenBack,

    /// <summary>The window does not close: this many questions wait, and the key that goes to them.</summary>
    QueueHoldsWindow,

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

    /// <summary>What was typed is not said again.</summary>
    FinderNothingFound,

    // ---- Every window ----

    /// <summary>The window has no status bar, or no text in it.</summary>
    StatusNone,

    /// <summary>The key test started; it cuts off what is being said.</summary>
    KeyTestStarted,

    /// <summary>The key that saves, in a window that saves nothing.</summary>
    WindowNothingToSave,

    /// <summary>A command was refused while a piece of work runs.</summary>
    WindowWorking,

    /// <summary>A path that is gone: nothing is started, File Explorer neither.</summary>
    WindowFolderMissing,

    WindowFileMissing,

    /// <summary>Said once as the window shows, and nothing is asked.</summary>
    WindowNotOpenedFromTheNetwork,

    SettingsFileReadInPart,
    SettingsFileNotRead,

    /// <summary>A value is axKit's and not the app's own.</summary>
    SettingInherited,

    /// <summary>A yes could not be written down. That a yes taken back could not is said as not done.</summary>
    ConsentNotKept,

    /// <summary>A program that connected without a name; said once in a text.</summary>
    AssistantWithNoName,

    AskOn,
    AskOff,

    /// <summary>The key of Ask, in a protected app.</summary>
    AskNotHere,

    /// <summary>A database was unlocked in this window.</summary>
    DatabaseUnlocked,

    // The form about Ask at a first start, approved by the maintainer on 2026-12-31; the no stands first.
    FirstStartAsk,
    FirstStartAskNo,
    FirstStartAskYes,
    FirstStartAskLater,

    // The parts of a window, as the user hears them.
    PartMenuBar,
    PartContextMenu,
    PartListOfCommands,
    PartStatusBar,
}

/// <summary>
/// Fixed words of a piece; <paramref name="Piece"/> is null for those of every window. <paramref name="Text"/> is as pieces.md gives it, letter for letter, with a hole by its name
/// (<see cref="TextHoles"/>); null is not decided: the page has it said and gives no words. <paramref name="Holes"/>
/// names all that is filled in. One that is not in the text is said after it; how the two are joined is not decided.
/// The hole "key" is filled from <see cref="KeyTable"/>, so that a key the user changed is said as changed.
/// <paramref name="BareWhereProtected"/>: in a window of a protected app the text is said alone, and no hole is filled.
/// <paramref name="SaidWith"/>: the event the words are of, whose sound is heard with them; null where none is named.
/// <paramref name="NotOnThePage"/>: the words stand here alone, and pieces.md does not quote them.
/// </summary>
public sealed record PieceWordRow(
    PieceWordId Id, PieceId? Piece, string? Text, IReadOnlyList<string> Holes, bool BareWhereProtected = false, EventId? SaidWith = null, bool NotOnThePage = false);

/// <summary>
/// The fixed words of the pieces and of every window (src/AxKit.Core/notes/contracts.md), each once. An app's own words
/// are not here. A row changes only at the maintainer's yes.
/// </summary>
public static class PieceWords
{
    /// <summary>Every one once, in the order of <see cref="PieceWordId"/>.</summary>
    public static IReadOnlyList<PieceWordRow> Rows { get; } =
    [
        new(PieceWordId.ButtonWhyNot, PieceId.Button, null, []),
        new(PieceWordId.RowSelected, PieceId.Row, "Selected", [], NotOnThePage: true),
        new(PieceWordId.RowDeselected, PieceId.Row, "Deselected", [], NotOnThePage: true),
        new(PieceWordId.RowCountSelected, PieceId.Row, "{count} selected", ["count"], NotOnThePage: true),
        new(PieceWordId.RowNoneSelected, PieceId.Row, "None selected", [], NotOnThePage: true),
        new(PieceWordId.RowChecked, PieceId.Row, "checked", []),
        new(PieceWordId.RowNotChecked, PieceId.Row, "not checked", []),
        // The two for every row at once are the assistant's.
        new(PieceWordId.ListAllChecked, PieceId.ListWithSettings, "All {count} checked", ["count"], NotOnThePage: true),
        new(PieceWordId.ListNoneChecked, PieceId.ListWithSettings, "None checked", [], NotOnThePage: true),
        new(PieceWordId.RowWhyNot, PieceId.Row, "Nothing to select here", [], SaidWith: EventId.Refused, NotOnThePage: true),
        new(PieceWordId.RowNothingSelected, PieceId.Row, "Nothing selected", [], SaidWith: EventId.Refused, NotOnThePage: true),
        new(PieceWordId.ListEmpty, PieceId.List, null, []),
        new(PieceWordId.ListSorted, PieceId.List, "This list is sorted by {order}; its order cannot be changed", ["order"], SaidWith: EventId.Refused, NotOnThePage: true),
        new(PieceWordId.ListKeepsItsOrder, PieceId.List, "This list keeps the order it is given; its order cannot be changed", [], SaidWith: EventId.Refused, NotOnThePage: true),
        new(PieceWordId.ListHeadingMovesWithShift, PieceId.List, "A heading: with Shift added the keys move its section", [], SaidWith: EventId.Refused, NotOnThePage: true),
        new(PieceWordId.ListNoSections, PieceId.List, "This list has no sections", [], SaidWith: EventId.Refused, NotOnThePage: true),
        new(PieceWordId.TextNoNextHeading, PieceId.ReadOnlyText, "No next heading", []),
        new(PieceWordId.TextNoOther, PieceId.ReadOnlyText, null, []),
        new(PieceWordId.TextCopied, PieceId.ReadOnlyText, "Copied", ["beginning"], BareWhereProtected: true),
        new(PieceWordId.TextEmpty, PieceId.ReadOnlyText, null, []),
        new(PieceWordId.TextNoNewLine, PieceId.ReadOnlyText, "Read only: no new line here", [], SaidWith: EventId.Refused, NotOnThePage: true),
        new(PieceWordId.FieldPastedAsOne, PieceId.OneLineField, "{name} inserted on one line", ["name"], NotOnThePage: true),
        new(PieceWordId.FieldNoNewLine, PieceId.OneLineField, "A field of one line: no new line here", [], SaidWith: EventId.Refused, NotOnThePage: true),
        new(PieceWordId.FieldWrong, PieceId.OneLineField, null, []),
        new(PieceWordId.LinesNewLine, PieceId.SeveralLines, "new line", []),
        new(PieceWordId.LinesPasted, PieceId.SeveralLines, "Pasted", [], NotOnThePage: true),
        new(PieceWordId.LinesPastedSeveral, PieceId.SeveralLines, "Pasted, {count} lines", ["count"], NotOnThePage: true),
        new(PieceWordId.LinesNothingToPaste, PieceId.SeveralLines, "Nothing to paste as text", [], NotOnThePage: true),
        new(PieceWordId.LinesLineAdded, PieceId.SeveralLines, "New line {line}", ["line"], NotOnThePage: true),
        new(PieceWordId.LinesLineReady, PieceId.SeveralLines, "Empty line {line}", ["line"], NotOnThePage: true),
        new(PieceWordId.LinesAtTheEnd, PieceId.SeveralLines, "at the end", [], NotOnThePage: true),
        new(PieceWordId.LinesNavigationMode, PieceId.SeveralLines, "Navigation mode", [], NotOnThePage: true),
        new(PieceWordId.LinesEditMode, PieceId.SeveralLines, "Edit mode", [], NotOnThePage: true),
        new(PieceWordId.LinesNavigationRefuses, PieceId.SeveralLines, "Navigation mode: press {key} to edit", ["key"], SaidWith: EventId.Refused, NotOnThePage: true),
        new(PieceWordId.MenuUnavailable, PieceId.Menu, "unavailable", []),
        new(PieceWordId.MenuWhyNot, PieceId.Menu, null, []),
        new(PieceWordId.MenuEmptySubmenu, PieceId.Menu, null, []),
        new(PieceWordId.ScreenName, PieceId.TerminalScreen, "Screen of {program}", ["program"]),
        new(PieceWordId.ScreenReading, PieceId.TerminalScreen, "Reading the screen", []),
        new(PieceWordId.ScreenKeysToProgram, PieceId.TerminalScreen, "Keys to {program}", ["program"]),
        new(PieceWordId.ScreenOtherPlaces, PieceId.TerminalScreen, null, []),
        new(PieceWordId.DialogMissing, PieceId.Dialog, null, [], SaidWith: EventId.Refused),
        new(PieceWordId.DialogBoxNotChecked, PieceId.Dialog, null, [], SaidWith: EventId.Refused),
        new(PieceWordId.DialogCancelled, PieceId.Dialog, null, []),
        new(PieceWordId.DialogFormCancelled, PieceId.Dialog, "Cancelled", [], NotOnThePage: true),
        new(PieceWordId.DialogAnswerCharged, PieceId.Dialog, "Enter again answers:", ["answer"]),
        new(PieceWordId.DialogKeysHint, PieceId.Dialog, null, ["key"]),
        new(PieceWordId.QueueArrived, PieceId.Queue, "{word}. {kind} from {who}. {key}.", ["word", "kind", "who", "key"]),
        // The assistant's.
        new(PieceWordId.QueueArrivedUnasked, PieceId.Queue, "{word}. {what}. {key}.", ["word", "what", "key"], NotOnThePage: true),
        new(PieceWordId.QueueKindQuestion, PieceId.Queue, "Question", [], NotOnThePage: true),
        new(PieceWordId.QueueKindPermission, PieceId.Queue, "Permission request", [], NotOnThePage: true),
        new(PieceWordId.QueueKindApproval, PieceId.Queue, "Approval", [], NotOnThePage: true),
        new(PieceWordId.QueueKindAutomation, PieceId.Queue, "Automation request", [], NotOnThePage: true),
        new(PieceWordId.QueueArrivedHidden, PieceId.Queue, null, ["app", "kind"]),
        new(PieceWordId.QueueNothingWaits, PieceId.Queue, "Nothing waits. {key} opens the past notifications", ["key"]),
        new(PieceWordId.QueueHeldUp, PieceId.Queue, null, ["what", "key"]),
        new(PieceWordId.QueueLeft, PieceId.Queue, null, []),
        new(PieceWordId.QueueTakenBack, PieceId.Queue, null, []),
        new(PieceWordId.QueueHoldsWindow, PieceId.Queue, null, ["count", "key"]),
        new(PieceWordId.NotificationWaiting, PieceId.Queue, "waiting", []),
        new(PieceWordId.NotificationUnread, PieceId.Queue, "unread", []),
        new(PieceWordId.NotificationRead, PieceId.Queue, "read", []),
        new(PieceWordId.NotificationResolved, PieceId.Queue, "resolved", []),
        new(PieceWordId.NotificationOutdated, PieceId.Queue, "outdated", []),
        new(PieceWordId.FinderFound, PieceId.FieldWithList, null, []),
        new(PieceWordId.FinderNothingFound, PieceId.FieldWithList, "No commands match", []),

        // ---- Every window ----
        new(PieceWordId.StatusNone, PieceId.StatusBar, "No status", [], NotOnThePage: true),
        new(PieceWordId.KeyTestStarted, null, "Key test. Press any key to hear its name and what it does here. Press {key} to end.", ["key"], NotOnThePage: true),
        new(PieceWordId.WindowNothingToSave, null, "Nothing to save here", [], SaidWith: EventId.Refused, NotOnThePage: true),
        new(PieceWordId.WindowWorking, null, "Working", [], SaidWith: EventId.Refused, NotOnThePage: true),
        new(PieceWordId.WindowFolderMissing, null, "Folder missing", [], NotOnThePage: true),
        new(PieceWordId.WindowFileMissing, null, "File missing", [], NotOnThePage: true),
        new(PieceWordId.WindowNotOpenedFromTheNetwork, null, "{path} is on the network and was not opened at start; {command} opens it.", ["path", "command"], NotOnThePage: true),
        new(PieceWordId.SettingsFileReadInPart, null, "The settings file was read, except for the settings named here.", [], NotOnThePage: true),
        new(PieceWordId.SettingsFileNotRead, null,
            "The settings file could not be read, so the defaults are used. Nothing is saved until the app is started again.", [], NotOnThePage: true),
        // Chosen at the sitting of the settings store; the option's name "As axKit" stands.
        new(PieceWordId.SettingInherited, null, null, [], NotOnThePage: true),
        new(PieceWordId.ConsentNotKept, null, "Your yes could not be remembered. It counts this once, and you are asked again next time.", [], NotOnThePage: true),
        new(PieceWordId.AssistantWithNoName, null, "an AI assistant that gave no name", [], NotOnThePage: true),
        new(PieceWordId.AskOn, null, "Programs may ask this window: on", [], NotOnThePage: true),
        new(PieceWordId.AskOff, null, "Programs may ask this window: off", [], NotOnThePage: true),
        new(PieceWordId.AskNotHere, null, "This app is protected: programs cannot ask it", [], SaidWith: EventId.Refused, NotOnThePage: true),
        new(PieceWordId.DatabaseUnlocked, null, "{name} unlocked. Window in use: programs are refused until you lock it.", ["name"], NotOnThePage: true),
        new(PieceWordId.FirstStartAsk, null,
            "Programs may ask your axKit windows? AI assistants and your own workflows can ask a window to read or do things, and each request is asked of you.", [], NotOnThePage: true),
        new(PieceWordId.FirstStartAskNo, null, "No, programs may not ask", [], NotOnThePage: true),
        new(PieceWordId.FirstStartAskYes, null, "Yes, programs may ask", [], NotOnThePage: true),
        new(PieceWordId.FirstStartAskLater, null, "You can change this later in Permissions.", [], NotOnThePage: true),
        new(PieceWordId.PartMenuBar, PieceId.Menu, "Menu bar", [], NotOnThePage: true),
        new(PieceWordId.PartContextMenu, PieceId.Menu, "Context menu", [], NotOnThePage: true),
        new(PieceWordId.PartListOfCommands, null, "list of commands", [], NotOnThePage: true),
        new(PieceWordId.PartStatusBar, PieceId.StatusBar, "Status bar", [], NotOnThePage: true),
    ];

    /// <summary>The row of one.</summary>
    public static PieceWordRow Of(PieceWordId id) => Rows[(int)id];

    /// <summary>The table as a page of Markdown.</summary>
    public static string Page() => TablePage.Of(
        "The fixed words of the pieces of release 6",
        ["Words", "Piece", "Text", "Filled in", "Bare in a protected app", "Said with"],
        Rows.Select(row => (IReadOnlyList<string>)
        [
            TablePage.Words(row.Id),
            row.Piece is { } piece ? PieceTable.Of(piece).Name : "every window",
            row.Text ?? "not decided",
            row.Holes.Count == 0 ? "-" : string.Join(", ", row.Holes),
            row.BareWhereProtected ? "yes" : "no",
            row.SaidWith is { } said ? TablePage.Words(said) : "-",
        ]));
}
