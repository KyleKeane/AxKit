namespace AxKit.Core.Contracts;

/// <summary>The closed list of the pieces (docs/axKit/pieces.md), in its order: the primitives, the components, the windows.</summary>
public enum PieceId
{
    Button,
    Row,
    List,

    /// <summary>It has the keys of the list that only move, and its own in place of selecting.</summary>
    ListWithSettings,

    ReadOnlyText,
    OneLineField,
    SeveralLines,
    Menu,

    /// <summary>It takes no key of its own: F9 says it from anywhere.</summary>
    StatusBar,

    TerminalScreen,

    /// <summary>A component: information, a question or a form (<see cref="DialogKind"/>).</summary>
    Dialog,

    /// <summary>A component: one field of one line over the text or on the row.</summary>
    SmallBox,

    /// <summary>A component: the dialogs that arrived and wait.</summary>
    Queue,

    /// <summary>A component: the cursor stays in the field, and the list follows it.</summary>
    FieldWithList,

    ConversationWindow,
    EditorWindow,
    NavigatorWindow,
    HotkeyWindow,

    /// <summary>A form alone. The approved table of the windows has the type; pieces.md does not describe it.</summary>
    FormWindow,
}

/// <summary>The three layers. A piece holds only pieces of a lower one.</summary>
public enum PieceLayer
{
    Primitive,
    Component,
    Window,
}

/// <summary>Whether Tab lands on a piece.</summary>
public enum TabLands
{
    Yes,
    No,

    /// <summary>On what it holds, never on itself.</summary>
    OnItsPieces,
}

/// <summary>In which windows of its type a part stands.</summary>
public enum StandsIn
{
    Every,

    /// <summary>Where the window changes what it holds.</summary>
    WhatWrites,

    /// <summary>Where the window only reads (<see cref="WindowRow.ReadsOnly"/>).</summary>
    WhatOnlyReads,

    /// <summary>Where the window has an address field (<see cref="WindowRow.AddressField"/>).</summary>
    WithAnAddress,
}

/// <summary>Where the focus is as a piece is entered or opens.</summary>
public enum FocusStart
{
    NotDecided,

    /// <summary>It never has the focus.</summary>
    Never,

    /// <summary>On the piece itself, which has no places in it, or of which none is named.</summary>
    OnItself,

    /// <summary>On the row or the line it was left on.</summary>
    WhereItWasLeft,

    /// <summary>In it, with all its text selected when Tab brought the user.</summary>
    AllSelected,

    AtTheProgramsCursor,

    /// <summary>On the piece it holds that is marked so (<see cref="HeldPiece.Starts"/>).</summary>
    InAPieceItHolds,

    /// <summary>On the first thing after the dialog's text, and in the text where nothing is asked.</summary>
    AfterItsText,

    OnTheFirstThatWaits,
}

/// <summary>Where the focus is once a piece has closed or hidden, or as a window is come back to.</summary>
public enum FocusReturn
{
    NotDecided,

    /// <summary>It does not close by itself: it goes with what holds it.</summary>
    WithItsHolder,

    WhereTheUserWas,

    /// <summary>A window that stays: the user comes back to the place they left in it.</summary>
    WhereItWasLeft,

    TheProgramBefore,
}

/// <summary>What Enter, Control+Enter or Escape does in a piece. The chords and their states are in <see cref="KeyTable"/>.</summary>
public enum PieceKey
{
    NotDecided,

    /// <summary>The piece takes no key.</summary>
    TakesNone,

    /// <summary>What the component or the window that holds the piece says.</summary>
    TheHolders,

    /// <summary>What the piece with the focus, among those it holds, says.</summary>
    ItsPieces,

    /// <summary>It differs from app to app; <see cref="KeyTable"/> has it by the window's name.</summary>
    TheApps,

    ToTheProgram,
    Presses,
    NothingButTheBonk,
    NewLine,
    ChoosesTheCommand,
    TakesTheRow,
    OpensTheRow,
    DoesItsOneThing,
    Sends,

    /// <summary>It acts on the thing the focus is on: an answer is charged, then given, a button pressed; on a form's value it is the edge.</summary>
    ActsOnTheFocus,

    /// <summary>It acts on the whole dialog (<see cref="DialogKindRow.ControlEnter"/>).</summary>
    ActsOnTheWhole,

    /// <summary>What the dialog it shows says; a grave alert has its own gesture (<see cref="AlertTable"/>).</summary>
    TheDialogs,

    /// <summary>With something selected, that is deselected; otherwise what the holder says.</summary>
    DeselectsFirst,

    /// <summary>In the full editor, back to the field; otherwise what the holder says.</summary>
    LeavesTheFullEditor,

    BackOneLevel,

    /// <summary>What the user opened is closed and nothing is kept; what arrived stays in the queue; long work is cancelled.</summary>
    GoesBack,

    Closes,

    /// <summary>It takes nothing out of the queue.</summary>
    LeavesTheQueue,

    GoesToTheField,
    Hides,

    /// <summary>The edge sound, but where the window's own row in <see cref="KeyTable"/> gives the key a command.</summary>
    PlaysTheEdge,
}

/// <summary>
/// A piece in another. <paramref name="Starts"/>: the focus starts there. <paramref name="TabStop"/> false: it has no
/// Tab stop here, though it has one elsewhere, and its keys are not heard.
/// </summary>
public sealed record HeldPiece(PieceId Piece, bool Starts = false, bool TabStop = true, StandsIn In = StandsIn.Every);

/// <summary>
/// One piece. <paramref name="Name"/> is what docs/axKit/pieces.md calls it, letter for letter; <paramref name="Holds"/>
/// what it is made of, in order; <paramref name="Landing"/> the event of its landing sound, null where it has none of its
/// own; <paramref name="Window"/> the type of window it is; <paramref name="Shows"/> a component of its own layer that it
/// brings up and is not made of.
/// </summary>
public sealed record PieceRow(
    PieceId Id,
    string Name,
    PieceLayer Layer,
    IReadOnlyList<HeldPiece> Holds,
    TabLands Tab,
    FocusStart Starts,
    FocusReturn Returns,
    PieceKey Enter,
    PieceKey ControlEnter,
    PieceKey Escape,
    EventId? Landing = null,
    WindowType? Window = null,
    PieceId? Shows = null);

/// <summary>The three kinds of the one dialog.</summary>
public enum DialogKind
{
    Information,
    Question,
    Form,
}

/// <summary>What Control+Enter does, from anywhere in a dialog.</summary>
public enum DialogMain
{
    IsDoneWithIt,
    GivesTheAnswer,
    SendsTheForm,
}

/// <summary>What is read as a dialog opens.</summary>
public enum ReadAtOpening
{
    /// <summary>All of its text.</summary>
    InFull,

    /// <summary>Its title and the first field, and a warning where it has one. F7 reads the explanation.</summary>
    TitleAndFirstField,
}

/// <summary>How a dialog shows a choice that is not typed.</summary>
public enum ChoiceShown
{
    /// <summary>It has none.</summary>
    None,

    /// <summary>A list of answers, each given by two Enters (<see cref="KeyId.DialogChargeAnswer"/>).</summary>
    Answers,

    /// <summary>
    /// A value that is on or off is a check box, and one of a few a list of radio buttons: Windows' own controls, for the
    /// forms alone. Several ticks of one thing stay one <see cref="PieceId.ListWithSettings"/>.
    /// </summary>
    CheckBoxesAndRadioButtons,
}

/// <summary>
/// One kind of dialog. <paramref name="Asks"/> is what can stand between its text and its buttons; the cursor starts on
/// the first of it, or in the text where there is nothing. <paramref name="Opens"/> is the event of its sound.
/// </summary>
public sealed record DialogKindRow(
    DialogKind Id, string Name, IReadOnlyList<PieceId> Asks, DialogMain ControlEnter, EventId Opens, ReadAtOpening Reads, ChoiceShown Choices);
