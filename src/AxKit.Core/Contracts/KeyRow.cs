namespace AxKit.Core.Contracts;

/// <summary>Every meaning a key has, each one row of <see cref="KeyTable"/>, in the table's order.</summary>
public enum KeyId
{
    // Any program.
    OpenShow,
    WorkflowSearchShow,
    ListPickShow,
    VaultPutShow,
    HelpShow,
    AiPickOpen,
    InboxShow,
    ClipboardShow,

    // Every window.
    CommandsList,
    CommandsListSecond,
    OwnHelp,
    SendReport,
    GoWaiting,
    NotificationsList,
    ReadInFull,
    SayStatus,
    NoDocument,
    AskToggle,
    EndPermissions,
    AppsList,
    CloseWindow,
    CloseWindowRefused,
    NextPiece,
    PreviousPiece,
    MenuBar,
    MenuByLetter,
    ContextMenu,
    Find,
    FindNext,
    FindPrevious,
    LargerText,
    SmallerText,
    ActHere,
    MainAction,
    GoBack,

    // Button.
    ButtonPress,
    ButtonPlainLetter,
    ButtonArrows,
    ButtonRefused,

    // List.
    ListMove,
    ListAtAnEnd,
    ListAcross,
    ListFind,
    ListFindBack,
    ListSelect,
    ListSelectTo,
    ListSelectMoving,
    ListSelectAll,
    ListDeselectAll,
    ListDeselectByEscape,

    // List with settings.
    SettingOnOff,
    SettingsAllOn,
    SettingsAllOff,

    // Read-only text, and what it shares with the text of several lines.
    TextMove,
    TextAtAnEnd,
    TextByLine,
    TextByParagraph,
    TextByScreen,
    TextSectionStart,
    TextSectionEnd,
    TextSelectMoving,
    TextSelectAll,
    TextCopy,
    TextSayLine,
    TextGoToLine,
    TextEnter,
    TextOtherCharacter,
    TextNextHeading,
    TextPreviousHeading,
    TextNextLevel,
    TextPreviousLevel,
    TextNextLink,
    TextPreviousLink,
    TextNextList,
    TextPreviousList,
    TextNextItem,
    TextPreviousItem,
    TextNextTable,
    TextPreviousTable,
    TextNextQuote,
    TextPreviousQuote,
    TextNextParagraph,
    TextPreviousParagraph,

    // Field of one line.
    FieldUpDown,
    FieldEditing,

    // Text of several lines.
    LinesNewLine,
    LinesNewLineAfter,
    LinesNewLineAtEnd,
    LinesCut,
    LinesPaste,
    LinesUndo,
    LinesRedo,
    LinesNoMode,
    LinesNavigationMode,
    FullEditorOpen,
    FullEditorClose,
    FullEditorLeave,
    FullEditorNewLine,
    EditorNextHeading,
    EditorPreviousHeading,
    EditorNextLevel,
    EditorPreviousLevel,
    EditorNextLink,
    EditorPreviousLink,
    EditorNextList,
    EditorPreviousList,
    EditorNextItem,
    EditorPreviousItem,
    EditorNextTable,
    EditorPreviousTable,
    EditorNextQuote,
    EditorPreviousQuote,
    EditorNextParagraph,
    EditorPreviousParagraph,

    // Menu.
    MenuBack,
    MenuIntoSubmenu,
    MenuOutOfSubmenu,
    MenuAlongTheBar,
    MenuUnavailable,

    // The terminal's screen.
    TerminalScreenMode,

    // Dialog and small box.
    DialogButtonLetter,
    DialogChargeAnswer,
    DialogAnswer,
    DialogAnswerAtOnce,
    DialogReadAgain,
    DialogOpenWaiting,
    DialogFormValue,
    DialogSend,
    DialogValueMissing,
    DialogSendRefused,
    DialogSendOpensWaiting,
    DialogByField,
    DialogBack,
    DialogBackToAnswers,
    DialogCancelWork,
    SmallBoxDo,

    // Queue.
    QueueLeave,
    QueueGraveAnswer,
    QueueGraveOnePress,
    QueueGraveNothing,

    // Field with a list under it.
    FinderType,
    FinderMove,
    FinderEnds,
    FinderTake,
    FinderClose,
    FinderNothingFound,
    FinderDelete,

    // The windows of one type.
    NavigatorOpen,
    NavigatorInto,
    NavigatorUp,
    NavigatorNextSection,
    NavigatorPreviousSection,
    NavigatorSectionStart,
    NavigatorSectionEnd,
    NavigatorMoveUp,
    NavigatorMoveDown,
    NavigatorMoveTop,
    NavigatorMoveBottom,
    NavigatorSectionUp,
    NavigatorSectionDown,
    NavigatorSectionFirst,
    NavigatorSectionLast,
    NavigatorRename,
    NavigatorRefresh,
    NavigatorDelete,
    NavigatorUndo,
    NavigatorDetails,
    HotkeyHide,
    EditorTab,
    EditorFullAlready,
    ConversationSend,
    ConversationSendRefused,
    ConversationSendOpensWaiting,
    ConversationNewLine,
    ConversationFieldEscape,
    ConversationToField,
    ConversationMarkAnywhere,
    ConversationMark,
    ConversationExport,
    ConversationNextOwn,
    ConversationPreviousOwn,
    ConversationNextReply,
    ConversationPreviousReply,
    ConversationNextPiece,
    ConversationPreviousPiece,
    ConversationNextError,
    ConversationPreviousError,
    ConversationNextTool,
    ConversationPreviousTool,
    ConversationNextQuestion,
    ConversationPreviousQuestion,
    ConversationNextMark,
    ConversationPreviousMark,
    ConversationNextSystemLine,
    ConversationPreviousSystemLine,
    ConversationJumpBack,
    ConversationQuote,
    ConversationReadKind,

    // axAI, axTerminal and axHelp.
    ProgramInterrupt,
    ProgramNew,
    ProgramRestart,
    ProgramMusic,
    ProgramFieldMovesNothing,
    WindowDetails,
    AiNextMode,
    TerminalStillRunning,
    TerminalRecent,
    TerminalOlder,
    TerminalNewer,
    TerminalSendEscape,
    TerminalClear,
    HelpHide,
    HelpOpenPage,

    // axEdit and axRead.
    EditNextObject,
    EditPreviousObject,
    EditNextError,
    EditPreviousError,
    EditAdd,
    EditValues,
    EditMoveUp,
    EditMoveDown,
    EditMoveTop,
    EditMoveBottom,
    EditMoveIn,
    EditMoveOut,
    EditParentUp,
    EditParentDown,
    EditParentIn,
    EditParentOut,
    EditParentFirst,
    EditParentLast,
    EditSave,
    EditSaveAs,
    EditNew,
    EditOpen,
    EditRedoSecond,
    EditBold,
    EditFormatJson,
    DocumentSaved,
    DocumentOpened,
    ReadEdit,
    ReadOpen,
    ReadReload,
    ReadClipboardPicture,

    // axFile.
    FileRead,
    FileReadSecond,
    FileProperties,
    FileCopy,
    FileCut,
    FilePaste,
    FileCopyPath,
    FileNewFolder,
    FileNewMarkdown,
    FileNewWindow,
    FileGoTo,
    FileAddressOpen,
    FileBookmarks,
    FileBookmark,
    FileAddressBookmark,
    FileBookmarkUp,
    FileBookmarkDown,
    FileDelete,
    FilePlayPause,
    FilePlayForward,
    FilePlayBack,
    FilePlayNext,
    FilePlayPrevious,
    FilePlayFaster,
    FilePlaySlower,

    // axList, and what it shares with other apps.
    ContainerNew,
    DatabaseLock,
    RowsMoveTo,
    RowShowInAxFile,
    ListMoveToOther,
    ListNewItem,
    ListNewFromTemplate,
    ListDone,
    ListActions,
    ListActionsReversed,
    ListReviewDue,
    ListHideDone,
    FindInAll,

    // The search windows, axOpen and axClipboard.
    SearchNextPlace,
    SearchPreviousPlace,
    SearchCopy,
    SearchNothingToPass,
    SearchNothingNew,
    SearchNothingNewInTheRound,
    ListPickAdd,
    ListPickNew,
    AiPickPassOn,
    AiPickNew,
    OpenStart,
    OpenAsAdministrator,
    OpenRefresh,
    ClipboardPaste,
    ClipboardCopy,
    ClipboardRemove,
    ClipboardClear,
    ClipboardPause,
    ClipboardUndo,

    // axVault.
    VaultNewEntry,
    VaultCopy,
    VaultCopyUserName,
    VaultOpenAddress,
    VaultOpenDatabase,
    VaultPutIn,
    VaultPutCopy,
    VaultPutAround,
    VaultPutNew,
    VaultPutPassword,

    // axWorkflow, axSettings, axInbox and axUtilities.
    WorkflowNew,
    WorkflowRun,
    WorkflowRunSecond,
    WorkflowSearchRun,
    WorkflowSearchSaysToPassOn,
    WorkflowSearchRunWith,
    WorkflowSearchAsksForTheText,
    WorkflowSearchTakesNoText,
    SettingsEndProcess,
    SettingsEndProcessSecond,
    SettingsCopyLine,
    InboxDeny,
    UtilitiesCopyAnswer,
}

/// <summary>What a key does.</summary>
public enum KeyEffect
{
    /// <summary>Moves the focus, the caret or the selection, and changes nothing.</summary>
    Moves,

    /// <summary>Says something, and changes nothing.</summary>
    Reads,

    /// <summary>Changes, opens, sends or closes something.</summary>
    Acts,

    /// <summary>The edge sound or the bonk alone.</summary>
    Nothing,
}

/// <summary>The state of a piece in which a key has its meaning.</summary>
public enum KeyState
{
    /// <summary>Always.</summary>
    Any,

    /// <summary>Wherever no other row gives the key a meaning.</summary>
    WhereNothingElse,

    /// <summary>A button or a menu line that cannot be used now.</summary>
    CannotBeUsed,

    /// <summary>At the first or last row or line, and the key goes further that way.</summary>
    AtAnEnd,

    /// <summary>A list of which several rows may be selected.</summary>
    SeveralSelectable,

    /// <summary>A list with something selected.</summary>
    SomethingSelected,

    /// <summary>A text that fills its window: axEdit's, and the full editor over any other.</summary>
    EditorText,

    /// <summary>The full editor alone.</summary>
    FullEditor,

    /// <summary>The menu bar, with no menu open.</summary>
    NoMenuOpen,

    /// <summary>A dialog, on one of its answers.</summary>
    OnAnswer,

    /// <summary>The same, once a first Enter charged that answer: any other key loses the charge, and no time is measured.</summary>
    AnswerCharged,

    /// <summary>The list of notifications, on a row that still waits for an answer.</summary>
    OnWaitingRow,

    /// <summary>A dialog, in a field of one line or in a list that is one of the form's values.</summary>
    OnFormValue,

    /// <summary>A form in which something needed is missing.</summary>
    ValueMissing,

    /// <summary>A dialog, where the user writes an answer of their own.</summary>
    OwnWords,

    /// <summary>A dialog, while something long runs.</summary>
    LongWork,

    /// <summary>A grave alert.</summary>
    GraveAlert,

    /// <summary>A field with a list, of which nothing was found.</summary>
    NothingFound,

    /// <summary>A dialog that is a form: its fields come before the lines of the text in one of them.</summary>
    InAForm,

    /// <summary>A question holds something up, and the user has not been told of it at a send yet.</summary>
    AnAnswerWaits,

    /// <summary>The same, once a send was refused for it.</summary>
    SendWasRefused,

    /// <summary>At least one question waits in the window's queue.</summary>
    QuestionsWait,

    /// <summary>A command runs in the terminal, and its program asks nothing.</summary>
    CommandRuns,

    /// <summary>A search window reached by Tab from axOpen's (<see cref="WindowTable.SearchPlaces"/>), not by its own key.</summary>
    InTheRound,

    /// <summary>On a workflow that uses the selected text, with something selected.</summary>
    SelectionTheWorkflowUses,

    /// <summary>On a workflow that uses the selected text, with nothing selected.</summary>
    NothingSelectedToPass,

    /// <summary>On a workflow that does not use the selected text, whatever is selected.</summary>
    WorkflowTakesNoText,
}

/// <summary>
/// One meaning of a key. <paramref name="Chords"/> are the presses that have it, <see cref="Chord.NotDecided"/> alone
/// where none is chosen yet; <paramref name="Scope"/> and <paramref name="State"/> say where; <paramref name="Command"/>
/// is the id of the command it runs, null where the piece itself does it; <paramref name="UserMayChange"/> whether the
/// user's own file of keys may give it another chord. <paramref name="InPlaceOf"/> names the row whose meaning this one
/// takes over where both would be heard: without it the two collide (<see cref="KeyCollisions"/>).
/// </summary>
public sealed record KeyRow(
    KeyId Id,
    IReadOnlyList<Chord> Chords,
    KeyScope Scope,
    KeyEffect Effect,
    string? Command = null,
    bool UserMayChange = false,
    KeyState State = KeyState.Any,
    KeyId? InPlaceOf = null);
