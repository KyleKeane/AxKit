namespace AxKit.Core.Contracts;

/// <summary>
/// The contract table of the pieces (src/AxKit.Core/notes/contracts.md): the closed list of docs/axKit/pieces.md, with
/// what each holds. What a piece does is said there; a row has only what is plain data. A piece is added, and a row
/// changed, only at the maintainer's yes.
/// </summary>
public static class PieceTable
{
    /// <summary>Every piece once, in the order of <see cref="PieceId"/>.</summary>
    public static IReadOnlyList<PieceRow> Rows { get; } =
    [
        // ---- Primitives ----
        new(PieceId.Button, "Button", PieceLayer.Primitive, [], TabLands.Yes, FocusStart.OnItself, FocusReturn.WithItsHolder,
            PieceKey.Presses, PieceKey.TheHolders, PieceKey.TheHolders, EventId.ButtonEntered),
        new(PieceId.Row, "Row", PieceLayer.Primitive, [], TabLands.No, FocusStart.Never, FocusReturn.WithItsHolder,
            PieceKey.TakesNone, PieceKey.TakesNone, PieceKey.TakesNone),
        new(PieceId.List, "List", PieceLayer.Primitive, [], TabLands.Yes, FocusStart.WhereItWasLeft, FocusReturn.WithItsHolder,
            PieceKey.TheHolders, PieceKey.TheHolders, PieceKey.DeselectsFirst, EventId.ListEntered),
        new(PieceId.ListWithSettings, "List with settings", PieceLayer.Primitive, [], TabLands.Yes, FocusStart.WhereItWasLeft, FocusReturn.WithItsHolder,
            PieceKey.TheHolders, PieceKey.TheHolders, PieceKey.TheHolders, EventId.ListWithSettingsEntered),
        new(PieceId.ReadOnlyText, "Read-only text", PieceLayer.Primitive, [], TabLands.Yes, FocusStart.WhereItWasLeft, FocusReturn.WithItsHolder,
            PieceKey.NothingButTheBonk, PieceKey.TheHolders, PieceKey.TheHolders, EventId.TextEntered),
        new(PieceId.OneLineField, "Field of one line", PieceLayer.Primitive, [], TabLands.Yes, FocusStart.AllSelected, FocusReturn.WithItsHolder,
            PieceKey.TheHolders, PieceKey.TheHolders, PieceKey.TheHolders, EventId.FieldEntered),
        // Reached again by Tab, the caret is where the user left it, and the text is never selected whole (the maintainer, 2026-12-02).
        new(PieceId.SeveralLines, "Text of several lines", PieceLayer.Primitive, [], TabLands.Yes, FocusStart.WhereItWasLeft, FocusReturn.WithItsHolder,
            PieceKey.NewLine, PieceKey.TheHolders, PieceKey.LeavesTheFullEditor, EventId.LongTextEntered),
        new(PieceId.Menu, "Menu", PieceLayer.Primitive, [], TabLands.No, FocusStart.OnItself, FocusReturn.WhereTheUserWas,
            PieceKey.ChoosesTheCommand, PieceKey.NotDecided, PieceKey.BackOneLevel),
        new(PieceId.StatusBar, "Status bar", PieceLayer.Primitive, [], TabLands.No, FocusStart.Never, FocusReturn.WithItsHolder,
            PieceKey.TakesNone, PieceKey.TakesNone, PieceKey.TakesNone),

        // The focus comes as the program takes the whole screen, and Tab is the program's.
        new(PieceId.TerminalScreen, "The terminal's screen", PieceLayer.Primitive, [], TabLands.No, FocusStart.AtTheProgramsCursor, FocusReturn.WhereTheUserWas,
            PieceKey.ToTheProgram, PieceKey.ToTheProgram, PieceKey.ToTheProgram),

        // ---- Components ----
        new(PieceId.Dialog, "The dialog", PieceLayer.Component,
            [new(PieceId.ReadOnlyText), new(PieceId.List), new(PieceId.ListWithSettings), new(PieceId.OneLineField), new(PieceId.SeveralLines), new(PieceId.Button)],
            TabLands.OnItsPieces, FocusStart.AfterItsText, FocusReturn.WhereTheUserWas,
            PieceKey.ActsOnTheFocus, PieceKey.ActsOnTheWhole, PieceKey.GoesBack),
        new(PieceId.SmallBox, "The small box", PieceLayer.Component, [new(PieceId.OneLineField, Starts: true)],
            TabLands.OnItsPieces, FocusStart.InAPieceItHolds, FocusReturn.WhereTheUserWas,
            PieceKey.DoesItsOneThing, PieceKey.NotDecided, PieceKey.Closes),
        new(PieceId.Queue, "The queue", PieceLayer.Component, [],
            TabLands.OnItsPieces, FocusStart.OnTheFirstThatWaits, FocusReturn.WhereTheUserWas,
            PieceKey.TheDialogs, PieceKey.TheDialogs, PieceKey.LeavesTheQueue, Shows: PieceId.Dialog),
        new(PieceId.FieldWithList, "The field with a list under it", PieceLayer.Component,
            [new(PieceId.OneLineField, Starts: true), new(PieceId.List, TabStop: false)],
            TabLands.OnItsPieces, FocusStart.InAPieceItHolds, FocusReturn.WhereTheUserWas,
            PieceKey.TakesTheRow, PieceKey.PlaysTheEdge, PieceKey.Closes),

        // ---- Windows: a menu bar, one part or two, a status bar ----
        // What Control+Enter does in a conversation waits for the maintainer's answer. That it plays the edge over a list under a field is the assistant's.
        new(PieceId.ConversationWindow, "Conversation", PieceLayer.Window,
            [new(PieceId.Menu), new(PieceId.ReadOnlyText), new(PieceId.SeveralLines, Starts: true), new(PieceId.StatusBar)],
            TabLands.OnItsPieces, FocusStart.InAPieceItHolds, FocusReturn.WhereItWasLeft,
            PieceKey.Sends, PieceKey.NotDecided, PieceKey.GoesToTheField, Window: WindowType.Conversation),
        new(PieceId.EditorWindow, "Editor", PieceLayer.Window,
            [new(PieceId.Menu), new(PieceId.SeveralLines, Starts: true, In: StandsIn.WhatWrites), new(PieceId.ReadOnlyText, Starts: true, In: StandsIn.WhatOnlyReads), new(PieceId.StatusBar)],
            TabLands.OnItsPieces, FocusStart.InAPieceItHolds, FocusReturn.WhereItWasLeft,
            PieceKey.ItsPieces, PieceKey.TheApps, PieceKey.NotDecided, Window: WindowType.Editor),
        // In axFile the focus starts in the address field where the user set it so (SettingId.FileStartIn).
        new(PieceId.NavigatorWindow, "Navigator", PieceLayer.Window,
            [new(PieceId.Menu), new(PieceId.OneLineField, In: StandsIn.WithAnAddress), new(PieceId.List, Starts: true), new(PieceId.StatusBar)],
            TabLands.OnItsPieces, FocusStart.InAPieceItHolds, FocusReturn.WhereItWasLeft,
            PieceKey.OpensTheRow, PieceKey.TheApps, PieceKey.NotDecided, Window: WindowType.Navigator),
        new(PieceId.HotkeyWindow, "Hotkey window", PieceLayer.Window,
            [new(PieceId.Menu), new(PieceId.FieldWithList, Starts: true), new(PieceId.StatusBar)],
            TabLands.OnItsPieces, FocusStart.InAPieceItHolds, FocusReturn.TheProgramBefore,
            PieceKey.ItsPieces, PieceKey.ItsPieces, PieceKey.Hides, Window: WindowType.Hotkey),

        // Not in pieces.md: its one part is the dialog, by the words of WindowType.Form.
        new(PieceId.FormWindow, "Form", PieceLayer.Window,
            [new(PieceId.Menu), new(PieceId.Dialog, Starts: true), new(PieceId.StatusBar)],
            TabLands.OnItsPieces, FocusStart.InAPieceItHolds, FocusReturn.NotDecided,
            PieceKey.ItsPieces, PieceKey.ItsPieces, PieceKey.ItsPieces, Window: WindowType.Form),
    ];

    /// <summary>The kinds of dialog, in the order of <see cref="DialogKind"/>.</summary>
    public static IReadOnlyList<DialogKindRow> Dialogs { get; } =
    [
        // It asks nothing, but for the one that holds a list: the list of notifications.
        new(DialogKind.Information, "A dialog of information", [PieceId.List], DialogMain.IsDoneWithIt, EventId.InformationOpened,
            ReadAtOpening.InFull, ChoiceShown.None),

        // The list is one with settings where several answers are allowed.
        new(DialogKind.Question, "A question", [PieceId.List, PieceId.ListWithSettings], DialogMain.GivesTheAnswer, EventId.QuestionOpened,
            ReadAtOpening.InFull, ChoiceShown.Answers),

        // A page of axSettings is one (the maintainer, 2027-01-01).
        new(DialogKind.Form, "A form", [PieceId.OneLineField, PieceId.SeveralLines, PieceId.List, PieceId.ListWithSettings], DialogMain.SendsTheForm, EventId.FormEntered,
            ReadAtOpening.TitleAndFirstField, ChoiceShown.CheckBoxesAndRadioButtons),
    ];

    /// <summary>The row of a piece.</summary>
    public static PieceRow Of(PieceId id) => Rows[(int)id];

    /// <summary>The piece a type of window is.</summary>
    public static PieceRow Of(WindowType type) => Rows.Single(row => row.Window == type);

    /// <summary>
    /// The pieces that can have the focus in a window's parts. A dialog, a small box, the queue, an open menu and the
    /// terminal's screen take the place of the parts, so they are not among them.
    /// </summary>
    public static IReadOnlyList<PieceId> FocusIn(WindowRow window) =>
        FocusIn(Of(window.Type), part => part switch
        {
            StandsIn.Every => true,
            StandsIn.WhatOnlyReads => window.ReadsOnly,
            StandsIn.WhatWrites => !window.ReadsOnly,
            StandsIn.WithAnAddress => window.AddressField,
            _ => false,
        });

    /// <summary>The pieces that can have the focus in a component, those of what it shows too.</summary>
    public static IReadOnlyList<PieceId> FocusIn(PieceId piece) => FocusIn(Of(piece), _ => true);

    private static List<PieceId> FocusIn(PieceRow row, Func<StandsIn, bool> stands)
    {
        var found = new List<PieceId>();
        foreach (var held in row.Holds)
        {
            if (stands(held.In) && held.TabStop && Of(held.Piece).Tab != TabLands.No)
            {
                found.Add(held.Piece);
                found.AddRange(FocusIn(held.Piece));
            }
        }

        if (row.Shows is { } shown)
        {
            found.Add(shown);
            found.AddRange(FocusIn(shown));
        }

        return [.. found.Distinct()];
    }

    /// <summary>The table as a page of Markdown.</summary>
    public static string Page() => TablePage.Of(
        "The pieces of release 6",
        ["Piece", "Layer", "Holds", "Shows", "Tab lands on it", "The focus starts", "The focus returns", "Enter", "Control+Enter", "Escape", "Landing sound's event"],
        Rows.Select(row => (IReadOnlyList<string>)
        [
            row.Name,
            TablePage.Words(row.Layer),
            row.Holds.Count == 0 ? "-" : string.Join(", ", row.Holds.Select(HeldWords)),
            row.Shows is { } shown ? Of(shown).Name : "-",
            TablePage.Words(row.Tab),
            TablePage.Words(row.Starts),
            TablePage.Words(row.Returns),
            TablePage.Words(row.Enter),
            TablePage.Words(row.ControlEnter),
            TablePage.Words(row.Escape),
            row.Landing is { } landing ? TablePage.Words(landing) : "-",
        ]));

    /// <summary>The kinds of dialog as a page of Markdown.</summary>
    public static string DialogsPage() => TablePage.Of(
        "The kinds of dialog of release 6",
        ["Kind", "Asks", "Control+Enter", "Event as it opens", "Read as it opens", "A choice is shown as"],
        Dialogs.Select(row => (IReadOnlyList<string>)
        [
            row.Name,
            row.Asks.Count == 0 ? "-" : string.Join(", ", row.Asks.Select(piece => Of(piece).Name)),
            TablePage.Words(row.ControlEnter),
            TablePage.Words(row.Opens),
            TablePage.Words(row.Reads),
            TablePage.Words(row.Choices),
        ]));

    private static string HeldWords(HeldPiece held) => Of(held.Piece).Name
        + (held.Starts ? " (starts)" : "")
        + (held.TabStop ? "" : " (no Tab stop)")
        + (held.In == StandsIn.Every ? "" : $" (in {TablePage.Words(held.In)})");
}
