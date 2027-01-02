# Every app of axKit, built or planned

Written by `tools/Core/core-graph.ps1` from the contract tables (`src/AxKit.Core/Contracts`) and from the walk in
`tools/Core/break-ins.json`. Do not edit.

An app is a row of `AppTable`. One of release 6 is in `AppTable.Rows`. A planned one is in `AppTable.Planned`: it is in
no menu, no list, no Store entry and no start, and it has no project. Each app has a section here, with a line for each
contract table that speaks of apps: its rows there, or none with the decision that says so, or not decided with the
decision that leaves it open. Asked are the tables in which a row names an app or a window of one by its id, and those a
planned app or `AppAnswerTable` names; a table that names an app only in words is not asked. "Nothing said" is a gap, which waits by name in `tools/Core/waiting.json`.

What is not decided of a planned app is never filled in. Until the maintainer says otherwise it counts as protected.

## axAI

An app of release 6.

- Letter in the list of the apps: A.
- Network: connected.
- Its places: `src/all-apps/AxAI`, `src/all-apps/AxAI/AxAI_frontend`, `src/all-apps/AxAI/AxAI_backend`, `tests/all-apps_tests/AxAI_tests`, `spec/all-apps_spec/AxAI_spec`, `docs/all-apps_docs/AxAI_docs`.
- CommandTable: AiPickOpen, ConvInterrupt, ConvNew, ConvRestart, BundleLoopingSounds, AiModeNext, DbLock, AiPickPassOn, AiPickNew.
- ConnectionTable: Chat, Claude, ClaudeAuth, ClaudeAdd, McpServer, Llama, Firewall, HelpToAi, KeyToAi, AiToFlow, AiToUtility, NetworkState, Selection.
- DatabaseTable: nothing said.
- DeleteMarkTable: Conversation.
- EventTable: nothing said.
- FileTable: AiStore, AiCloudConversations, AiModelPreset.
- KeyTable: AiPickOpen, ProgramInterrupt, ProgramNew, ProgramRestart, ProgramMusic, ProgramFieldMovesNothing, WindowDetails, AiNextMode, DatabaseLock, SearchNothingNewInTheRound, AiPickPassOn, AiPickNew.
- NumberTable: ChordThings, ChordTones, ChordPeakFirst, ChordPeakLast, ChordSeconds, ChordKinds, ChordPauseSeconds, ServerStopSeconds, ClaudeQuestionHours, ModelRoomForReply.
- PermissionTable: nothing said.
- SettingTable: UnlockChoice, AppKeys, WorkingMusic, BehindCall, AiSpeakReplies, AiSpeakToolCalls, AiSpeakWhileReading, AiSilentWords, AiAllowedUnaskedWords, AiBackgroundSound, AiBackgroundChords, AiSayBackground, AiShowThinking, AiKeepConversations, AiKeepFor, AiDefaultChat, AiTimeStamps, AiModelFirewall.
- UtilityTable: OfferedToAi.
- WindowTable: AiChat, AiPick.

## axBrowse

Planned. The web, read as text.

- Letter in the list of the apps: B.
- Network: connected.
- Whether it is protected, the ending of its files, what it opens and its key from any program: not decided (D-719).
- Its places: `src/all-apps/AxBrowse`, `src/all-apps/AxBrowse/AxBrowse_frontend`, `src/all-apps/AxBrowse/AxBrowse_backend`, `tests/all-apps_tests/AxBrowse_tests`, `spec/all-apps_spec/AxBrowse_spec`, `docs/all-apps_docs/AxBrowse_docs`.
- CommandTable: nothing said.
- ConnectionTable: planned, BrowsePages.
- DatabaseTable: not decided (D-719).
- DeleteMarkTable: not decided (D-719).
- EventTable: not decided (D-719).
- FileTable: not decided (D-719).
- KeyTable: not decided (D-719).
- NumberTable: not decided (D-719).
- PermissionTable: not decided (D-719).
- SettingTable: not decided (D-719).
- UtilityTable: not decided (D-719).
- WindowTable: not decided (D-719).

## axClipboard

An app of release 6.

- Letter in the list of the apps: C.
- Network: local.
- Its places: `src/all-apps/AxClipboard`, `src/all-apps/AxClipboard/AxClipboard_frontend`, `src/all-apps/AxClipboard/AxClipboard_backend`, `tests/all-apps_tests/AxClipboard_tests`, `spec/all-apps_spec/AxClipboard_spec`, `docs/all-apps_docs/AxClipboard_docs`.
- CommandTable: ClipboardShow, NavUndo, ClipboardPaste, ClipboardCopy, ClipboardRemove, ClipboardClear, ClipboardPause.
- ConnectionTable: ClipboardHistory, Paste.
- DatabaseTable: nothing said.
- DeleteMarkTable: none (D-693).
- EventTable: nothing said.
- FileTable: Clipboard.
- KeyTable: ClipboardShow, WindowDetails, SearchNothingToPass, SearchNothingNew, ClipboardPaste, ClipboardCopy, ClipboardRemove, ClipboardClear, ClipboardPause, ClipboardUndo.
- NumberTable: ClipboardTextsKept.
- PermissionTable: nothing said.
- SettingTable: AppKeys, ClipboardRecord.
- UtilityTable: nothing said.
- WindowTable: ClipboardSearch.

## axData

Planned. Data as tables.

- Letter in the list of the apps: D.
- Network: local.
- Whether it is protected, the ending of its files, what it opens and its key from any program: not decided (D-719).
- Its places: `src/all-apps/AxData`, `src/all-apps/AxData/AxData_frontend`, `src/all-apps/AxData/AxData_backend`, `tests/all-apps_tests/AxData_tests`, `spec/all-apps_spec/AxData_spec`, `docs/all-apps_docs/AxData_docs`.
- CommandTable: nothing said.
- ConnectionTable: not decided (D-719).
- DatabaseTable: not decided (D-719).
- DeleteMarkTable: not decided (D-719).
- EventTable: not decided (D-719).
- FileTable: not decided (D-719).
- KeyTable: not decided (D-719).
- NumberTable: not decided (D-719).
- PermissionTable: not decided (D-719).
- SettingTable: not decided (D-719).
- UtilityTable: not decided (D-719).
- WindowTable: not decided (D-719).

## axEdit

An app of release 6.

- Letter in the list of the apps: E.
- Network: local.
- Its places: `src/all-apps/AxEdit`, `src/all-apps/AxEdit/AxEdit_frontend`, `src/all-apps/AxEdit/AxEdit_backend`, `tests/all-apps_tests/AxEdit_tests`, `spec/all-apps_spec/AxEdit_spec`, `docs/all-apps_docs/AxEdit_docs`.
- CommandTable: EditJumpObject, EditJumpError, EditAdd, EditValues, EditMoveUp, EditMoveDown, EditMoveTop, EditMoveBottom, EditMoveIn, EditMoveOut, EditParentUp, EditParentDown, EditParentIn, EditParentOut, EditParentFirst, EditParentLast, EditSave, EditSaveAs, EditNew, EditOpen, EditBold, EditFormatJson, TextWhenSaved, TextWhenOpened, EditHeadingLevel, EditNewJson.
- ConnectionTable: nothing said.
- DatabaseTable: nothing said.
- DeleteMarkTable: none (D-693).
- EventTable: nothing said.
- FileTable: nothing said.
- KeyTable: WindowDetails, EditNextObject, EditPreviousObject, EditNextError, EditPreviousError, EditAdd, EditValues, EditMoveUp, EditMoveDown, EditMoveTop, EditMoveBottom, EditMoveIn, EditMoveOut, EditParentUp, EditParentDown, EditParentIn, EditParentOut, EditParentFirst, EditParentLast, EditSave, EditSaveAs, EditNew, EditOpen, EditRedoSecond, EditBold, EditFormatJson, DocumentSaved, DocumentOpened.
- NumberTable: nothing said.
- PermissionTable: nothing said.
- SettingTable: WordWrap, EditSayLineNumbers.
- UtilityTable: nothing said.
- WindowTable: EditEditor.

## axFile

An app of release 6.

- Letter in the list of the apps: F.
- Network: local.
- Its places: `src/all-apps/AxFile`, `src/all-apps/AxFile/AxFile_frontend`, `src/all-apps/AxFile/AxFile_backend`, `tests/all-apps_tests/AxFile_tests`, `spec/all-apps_spec/AxFile_spec`, `docs/all-apps_docs/AxFile_docs`.
- CommandTable: NavOpen, NavInto, NavUp, NavMoveUp, NavMoveDown, NavRename, FileRead, FileProperties, FileCopy, FileCut, FilePaste, FileCopyPath, FileNewFolder, FileNewMarkdown, FileNewWindow, FileGoTo, FileBookmarks, FileBookmark, FileBookmarkAddress, FileDelete, FilePlayPause, FilePlayForward, FilePlayBack, FilePlayNext, FilePlayPrevious, FilePlayFaster, FilePlaySlower, NavMoveTo, FileNewJson, FileOpenWith, FileWindowsMenu, FileCompress, FileExtract, FileEject, FileGoToTime, FileNormalSpeed.
- ConnectionTable: UsersProgram, ApprovedLine.
- DatabaseTable: nothing said.
- DeleteMarkTable: none (D-693).
- EventTable: nothing said.
- FileTable: FilePlaces.
- KeyTable: WindowDetails, FileRead, FileReadSecond, FileProperties, FileCopy, FileCut, FilePaste, FileCopyPath, FileNewFolder, FileNewMarkdown, FileNewWindow, FileGoTo, FileAddressOpen, FileBookmarks, FileBookmark, FileAddressBookmark, FileBookmarkUp, FileBookmarkDown, FileDelete, FilePlayPause, FilePlayForward, FilePlayBack, FilePlayNext, FilePlayPrevious, FilePlayFaster, FilePlaySlower, RowsMoveTo, SearchNothingToPass, SearchNothingNew.
- NumberTable: nothing said.
- PermissionTable: nothing said.
- SettingTable: FileShowHidden, FileShowPeriodNames, FileSayEachFile, FileRowSays, FileStartIn, FilePlayingSpeed.
- UtilityTable: nothing said.
- WindowTable: FileFolder, FilePick.

## axGraph

Planned. Mind maps: things and the links between them.

- Letter in the list of the apps: G.
- Network: local.
- Whether it is protected, the ending of its files, what it opens and its key from any program: not decided (D-719).
- Its places: `src/all-apps/AxGraph`, `src/all-apps/AxGraph/AxGraph_frontend`, `src/all-apps/AxGraph/AxGraph_backend`, `tests/all-apps_tests/AxGraph_tests`, `spec/all-apps_spec/AxGraph_spec`, `docs/all-apps_docs/AxGraph_docs`.
- CommandTable: nothing said.
- ConnectionTable: not decided (D-719).
- DatabaseTable: not decided (D-719).
- DeleteMarkTable: not decided (D-719).
- EventTable: not decided (D-719).
- FileTable: not decided (D-719).
- KeyTable: not decided (D-719).
- NumberTable: not decided (D-719).
- PermissionTable: not decided (D-719).
- SettingTable: not decided (D-719).
- UtilityTable: not decided (D-719).
- WindowTable: not decided (D-719).

## axHelp

An app of release 6.

- Letter in the list of the apps: H.
- Network: local.
- Its places: `src/all-apps/AxHelp`, `src/all-apps/AxHelp/AxHelp_frontend`, `src/all-apps/AxHelp/AxHelp_backend`, `tests/all-apps_tests/AxHelp_tests`, `spec/all-apps_spec/AxHelp_spec`, `docs/all-apps_docs/AxHelp_docs`.
- CommandTable: HelpShow, HotHide, HelpOpenPage.
- ConnectionTable: HelpToWindow, OwnPicture, HelpToAi, HelpToFlow, HelpRowToFlow, PickToHelp, PictureToReader, Selection, Screenshot.
- DatabaseTable: nothing said.
- DeleteMarkTable: none (D-693).
- EventTable: nothing said.
- FileTable: HelpQuestionLog.
- KeyTable: HelpShow, WindowDetails, HelpHide, HelpOpenPage.
- NumberTable: nothing said.
- PermissionTable: nothing said.
- SettingTable: AppKeys, HelpQuestionLog, HelpRunsBuiltIn.
- UtilityTable: nothing said.
- WindowTable: HelpAsk, HelpPick.

## axInbox

An app of release 6.

- Letter in the list of the apps: I.
- Network: local.
- Its places: `src/all-apps/AxInbox`, `src/all-apps/AxInbox/AxInbox_frontend`, `src/all-apps/AxInbox/AxInbox_backend`, `tests/all-apps_tests/AxInbox_tests`, `spec/all-apps_spec/AxInbox_spec`, `docs/all-apps_docs/AxInbox_docs`.
- CommandTable: InboxShow, InboxDeny.
- ConnectionTable: Inbox.
- DatabaseTable: nothing said.
- DeleteMarkTable: none (D-693).
- EventTable: nothing said.
- FileTable: nothing said.
- KeyTable: InboxShow, InboxDeny.
- NumberTable: nothing said.
- PermissionTable: nothing said.
- SettingTable: AppKeys.
- UtilityTable: nothing said.
- WindowTable: InboxList.

## axJournal

Planned. A dated journal.

- Letter in the list of the apps: J.
- Network: local.
- Whether it is protected, the ending of its files, what it opens and its key from any program: not decided (D-719).
- Its places: `src/all-apps/AxJournal`, `src/all-apps/AxJournal/AxJournal_frontend`, `src/all-apps/AxJournal/AxJournal_backend`, `tests/all-apps_tests/AxJournal_tests`, `spec/all-apps_spec/AxJournal_spec`, `docs/all-apps_docs/AxJournal_docs`.
- CommandTable: nothing said.
- ConnectionTable: not decided (D-719).
- DatabaseTable: not decided (D-719).
- DeleteMarkTable: not decided (D-719).
- EventTable: not decided (D-719).
- FileTable: not decided (D-719).
- KeyTable: not decided (D-719).
- NumberTable: not decided (D-719).
- PermissionTable: not decided (D-719).
- SettingTable: not decided (D-719).
- UtilityTable: not decided (D-719).
- WindowTable: not decided (D-719).

## axKeep

Planned. Quick capture: a short note kept from anywhere.

- Letter in the list of the apps: K.
- Network: local.
- Whether it is protected, the ending of its files, what it opens and its key from any program: not decided (D-719).
- Its places: `src/all-apps/AxKeep`, `src/all-apps/AxKeep/AxKeep_frontend`, `src/all-apps/AxKeep/AxKeep_backend`, `tests/all-apps_tests/AxKeep_tests`, `spec/all-apps_spec/AxKeep_spec`, `docs/all-apps_docs/AxKeep_docs`.
- CommandTable: nothing said.
- ConnectionTable: not decided (D-719).
- DatabaseTable: not decided (D-719).
- DeleteMarkTable: not decided (D-719).
- EventTable: not decided (D-719).
- FileTable: not decided (D-719).
- KeyTable: not decided (D-719).
- NumberTable: not decided (D-719).
- PermissionTable: not decided (D-719).
- SettingTable: not decided (D-719).
- UtilityTable: not decided (D-719).
- WindowTable: not decided (D-719).

## axList

An app of release 6.

- Letter in the list of the apps: L.
- Network: local.
- Its places: `src/all-apps/AxList`, `src/all-apps/AxList/AxList_frontend`, `src/all-apps/AxList/AxList_backend`, `tests/all-apps_tests/AxList_tests`, `spec/all-apps_spec/AxList_spec`, `docs/all-apps_docs/AxList_docs`.
- CommandTable: ListPickShow, NavNewContainer, DbLock, NavMoveTo, AllShowInAxfile, NavMoveToOther, ListNewItem, DbNew, ListDone, ListAction, ListActionReversed, ListReviewDue, ListHideDone, NavFindInAll, ListPickAdd, ListQuickAdd, DbAddElsewhere, ListQuery, ListSetFields, ListClearFields, ListApprove, ListDecline.
- ConnectionTable: PickToList, Selection.
- DatabaseTable: nothing said.
- DeleteMarkTable: List.
- EventTable: nothing said.
- FileTable: Lists, ListPlaces, ListApprovalKey.
- KeyTable: ListPickShow, WindowDetails, ContainerNew, DatabaseLock, RowsMoveTo, RowShowInAxFile, ListMoveToOther, ListNewItem, ListNewFromTemplate, ListDone, ListActions, ListActionsReversed, ListReviewDue, ListHideDone, FindInAll, SearchNothingNewInTheRound, ListPickAdd, ListPickNew.
- NumberTable: ApprovalPassphraseCharacters, ApprovalKeyBits, ApprovalKeyRounds, ApprovalSaltBytes, ApprovalFingerprintDigits.
- PermissionTable: nothing said.
- SettingTable: UnlockChoice, AppKeys, ListNewList, ListFolder, ListQuickAddList.
- UtilityTable: nothing said.
- WindowTable: ListLists, ListPick, ListQuickAdd.

## axMail

Planned. Mail and messages from people.

- Letter in the list of the apps: M.
- Network: connected.
- Whether it is protected, the ending of its files, what it opens and its key from any program: not decided (D-719).
- Its places: `src/all-apps/AxMail`, `src/all-apps/AxMail/AxMail_frontend`, `src/all-apps/AxMail/AxMail_backend`, `tests/all-apps_tests/AxMail_tests`, `spec/all-apps_spec/AxMail_spec`, `docs/all-apps_docs/AxMail_docs`.
- CommandTable: nothing said.
- ConnectionTable: planned, MailAndMessages.
- DatabaseTable: not decided (D-719).
- DeleteMarkTable: not decided (D-719).
- EventTable: not decided (D-719).
- FileTable: not decided (D-719).
- KeyTable: not decided (D-719).
- NumberTable: not decided (D-719).
- PermissionTable: not decided (D-719).
- SettingTable: not decided (D-719).
- UtilityTable: not decided (D-719).
- WindowTable: not decided (D-719).

## axNetwork

An app of release 6.

- Letter in the list of the apps: N.
- Network: connected.
- Its places: `src/all-apps/AxNetwork`, `src/all-apps/AxNetwork/AxNetwork_frontend`, `src/all-apps/AxNetwork/AxNetwork_backend`, `tests/all-apps_tests/AxNetwork_tests`, `spec/all-apps_spec/AxNetwork_spec`, `docs/all-apps_docs/AxNetwork_docs`.
- CommandTable: nothing said.
- ConnectionTable: UpdateCheck, UpdateGet, Blocklist, Report, ModelGet, Installer, UpdateRun, NetworkState, ReportHand.
- DatabaseTable: nothing said.
- DeleteMarkTable: none (D-693).
- EventTable: nothing said.
- FileTable: Reports, NetworkConnections, NetworkDownloads.
- KeyTable: nothing said.
- NumberTable: InstallerMinutes, UpdateMinutes, UpdateCheckAgainSeconds, ReportLogLines, ReportTitleCharacters, ReportActionsKept, ReportGapSeconds, ReportSendSeconds.
- PermissionTable: nothing said.
- SettingTable: nothing said.
- UtilityTable: nothing said.
- WindowTable: NetworkMain.

## axOpen

An app of release 6.

- Letter in the list of the apps: O.
- Network: local.
- Its places: `src/all-apps/AxOpen`, `src/all-apps/AxOpen/AxOpen_frontend`, `src/all-apps/AxOpen/AxOpen_backend`, `tests/all-apps_tests/AxOpen_tests`, `spec/all-apps_spec/AxOpen_spec`, `docs/all-apps_docs/AxOpen_docs`.
- CommandTable: OpenShow, AllShowInAxfile, OpenStart, OpenAsAdmin, OpenRefresh.
- ConnectionTable: UsersProgram, AxKitAsAdministrator, Selection, OpenWindows.
- DatabaseTable: nothing said.
- DeleteMarkTable: none (D-693).
- EventTable: nothing said.
- FileTable: nothing said.
- KeyTable: OpenShow, WindowDetails, RowShowInAxFile, SearchNothingToPass, SearchNothingNew, OpenStart, OpenAsAdministrator, OpenRefresh.
- NumberTable: nothing said.
- PermissionTable: nothing said.
- SettingTable: AppKeys, OpenCountStarts.
- UtilityTable: nothing said.
- WindowTable: OpenSearch, OpenWindows.

## axPlan

Planned. The calendar and the plan of the day.

- Letter in the list of the apps: P.
- Network: local.
- Whether it is protected, the ending of its files, what it opens and its key from any program: not decided (D-719).
- Its places: `src/all-apps/AxPlan`, `src/all-apps/AxPlan/AxPlan_frontend`, `src/all-apps/AxPlan/AxPlan_backend`, `tests/all-apps_tests/AxPlan_tests`, `spec/all-apps_spec/AxPlan_spec`, `docs/all-apps_docs/AxPlan_docs`.
- CommandTable: nothing said.
- ConnectionTable: not decided (D-719).
- DatabaseTable: not decided (D-719).
- DeleteMarkTable: not decided (D-719).
- EventTable: not decided (D-719).
- FileTable: not decided (D-719).
- KeyTable: not decided (D-719).
- NumberTable: not decided (D-719).
- PermissionTable: not decided (D-719).
- SettingTable: not decided (D-719).
- UtilityTable: not decided (D-719).
- WindowTable: not decided (D-719).

## axQuiz

Planned. Interval practice.

- Letter in the list of the apps: Q.
- Network: local.
- Whether it is protected, the ending of its files, what it opens and its key from any program: not decided (D-719).
- Its places: `src/all-apps/AxQuiz`, `src/all-apps/AxQuiz/AxQuiz_frontend`, `src/all-apps/AxQuiz/AxQuiz_backend`, `tests/all-apps_tests/AxQuiz_tests`, `spec/all-apps_spec/AxQuiz_spec`, `docs/all-apps_docs/AxQuiz_docs`.
- CommandTable: nothing said.
- ConnectionTable: not decided (D-719).
- DatabaseTable: not decided (D-719).
- DeleteMarkTable: not decided (D-719).
- EventTable: not decided (D-719).
- FileTable: not decided (D-719).
- KeyTable: not decided (D-719).
- NumberTable: not decided (D-719).
- PermissionTable: not decided (D-719).
- SettingTable: not decided (D-719).
- UtilityTable: not decided (D-719).
- WindowTable: not decided (D-719).

## axRead

An app of release 6.

- Letter in the list of the apps: R.
- Network: local.
- Its places: `src/all-apps/AxRead`, `src/all-apps/AxRead/AxRead_frontend`, `src/all-apps/AxRead/AxRead_backend`, `tests/all-apps_tests/AxRead_tests`, `spec/all-apps_spec/AxRead_spec`, `docs/all-apps_docs/AxRead_docs`.
- CommandTable: TextWhenSaved, TextWhenOpened, ReadEdit, ReadOpen, ReadReload, ReadClipboardPicture.
- ConnectionTable: TextReader.
- DatabaseTable: nothing said.
- DeleteMarkTable: none (D-693).
- EventTable: nothing said.
- FileTable: nothing said.
- KeyTable: WindowDetails, DocumentSaved, DocumentOpened, ReadEdit, ReadOpen, ReadReload, ReadClipboardPicture.
- NumberTable: TextSampleKilobytes, ReadableRunsMegabytes, PictureTextSeconds, ZipEntriesListed.
- PermissionTable: nothing said.
- SettingTable: WordWrap, ReadTellChanges.
- UtilityTable: nothing said.
- WindowTable: ReadViewer.

## axSettings

An app of release 6.

- Letter in the list of the apps: S.
- Network: local.
- Its places: `src/all-apps/AxSettings`, `src/all-apps/AxSettings/AxSettings_frontend`, `src/all-apps/AxSettings/AxSettings_backend`, `tests/all-apps_tests/AxSettings_tests`, `spec/all-apps_spec/AxSettings_spec`, `docs/all-apps_docs/AxSettings_docs`.
- CommandTable: DbLock, AllShowInAxfile, SettingsEndProcess, SettingsCopyLine.
- ConnectionTable: Service, ApprovedLine, SignIn.
- DatabaseTable: nothing said.
- DeleteMarkTable: none (D-693).
- EventTable: nothing said.
- FileTable: Permissions.
- KeyTable: DatabaseLock, RowShowInAxFile, SettingsEndProcess, SettingsEndProcessSecond, SettingsCopyLine.
- NumberTable: nothing said.
- PermissionTable: nothing said.
- SettingTable: SettingsProcessSays, SettingsProcessOrder.
- UtilityTable: Key, ProgramApi.
- WindowTable: SettingsMain.

## axTerminal

An app of release 6.

- Letter in the list of the apps: T.
- Network: connected.
- Its places: `src/all-apps/AxTerminal`, `src/all-apps/AxTerminal/AxTerminal_frontend`, `src/all-apps/AxTerminal/AxTerminal_backend`, `tests/all-apps_tests/AxTerminal_tests`, `spec/all-apps_spec/AxTerminal_spec`, `docs/all-apps_docs/AxTerminal_docs`.
- CommandTable: TerminalScreenRead, ConvInterrupt, ConvNew, ConvRestart, BundleLoopingSounds, TerminalRecent, TerminalOlder, TerminalNewer, TerminalSendEscape, TerminalClear, TerminalSendKey, TerminalSendUnrecorded.
- ConnectionTable: Shell, FlowToTerminal, ApprovedLine, NetworkState.
- DatabaseTable: nothing said.
- DeleteMarkTable: none (D-693).
- EventTable: nothing said.
- FileTable: nothing said.
- KeyTable: ProgramInterrupt, ProgramNew, ProgramRestart, ProgramMusic, ProgramFieldMovesNothing, WindowDetails, TerminalRecent, TerminalOlder, TerminalNewer, TerminalSendEscape, TerminalClear.
- NumberTable: SentCommandsKept, ShellSecretBits.
- PermissionTable: nothing said.
- SettingTable: TerminalShell, TerminalSpeakOutput, TerminalTimeStamps.
- UtilityTable: nothing said.
- WindowTable: TerminalMain.

## axUtilities

An app of release 6.

- Letter in the list of the apps: U.
- Network: local.
- Its places: `src/all-apps/AxUtilities`, `src/all-apps/AxUtilities/AxUtilities_frontend`, `src/all-apps/AxUtilities/AxUtilities_backend`, `tests/all-apps_tests/AxUtilities_tests`, `spec/all-apps_spec/AxUtilities_spec`, `docs/all-apps_docs/AxUtilities_docs`.
- CommandTable: UtilitiesCopyAnswer, UtilitiesClearAnswers.
- ConnectionTable: AiToUtility.
- DatabaseTable: nothing said.
- DeleteMarkTable: none (D-693).
- EventTable: nothing said.
- FileTable: SharedUtility.
- KeyTable: UtilitiesCopyAnswer.
- NumberTable: nothing said.
- PermissionTable: nothing said.
- SettingTable: nothing said.
- UtilityTable: nothing said.
- WindowTable: UtilitiesMain.

## axVault

An app of release 6.

- Letter in the list of the apps: V.
- Network: local.
- Its places: `src/all-apps/AxVault`, `src/all-apps/AxVault/AxVault_frontend`, `src/all-apps/AxVault/AxVault_backend`, `tests/all-apps_tests/AxVault_tests`, `spec/all-apps_spec/AxVault_spec`, `docs/all-apps_docs/AxVault_docs`.
- CommandTable: VaultPutShow, NavNewContainer, DbLock, NavMoveTo, AllShowInAxfile, NavFindInAll, VaultNewEntry, VaultCopy, VaultCopyUserName, VaultOpenUrl, DbAddElsewhere, VaultPutIn, VaultPutCopy, VaultPutAround, VaultPutNew, VaultPutPassword.
- ConnectionTable: ClipboardSecret, Paste, PasswordSet, Selection.
- DatabaseTable: Vault.
- DeleteMarkTable: Database, Entry, OldMasterPasswords.
- EventTable: nothing said.
- FileTable: VaultDatabases, VaultPlaces, VaultTitles.
- KeyTable: VaultPutShow, WindowDetails, ContainerNew, DatabaseLock, RowsMoveTo, RowShowInAxFile, FindInAll, VaultNewEntry, VaultCopy, VaultCopyUserName, VaultOpenAddress, VaultOpenDatabase, VaultPutIn, VaultPutCopy, VaultPutAround, VaultPutNew, VaultPutPassword.
- NumberTable: nothing said.
- PermissionTable: nothing said.
- SettingTable: UnlockChoice, AppKeys, VaultGiveBack, VaultSearchSays, VaultDefaultDatabase.
- UtilityTable: nothing said.
- WindowTable: VaultMain, VaultPut.

## axWorkflow

An app of release 6.

- Letter in the list of the apps: W.
- Network: local.
- Its places: `src/all-apps/AxWorkflow`, `src/all-apps/AxWorkflow/AxWorkflow_frontend`, `src/all-apps/AxWorkflow/AxWorkflow_backend`, `tests/all-apps_tests/AxWorkflow_tests`, `spec/all-apps_spec/AxWorkflow_spec`, `docs/all-apps_docs/AxWorkflow_docs`.
- CommandTable: WorkflowSearchShow, DbLock, WorkflowNew, WorkflowRun, WorkflowRunWith.
- ConnectionTable: FlowToAddress, FlowBroker, FlowToWindow, FlowToTerminal, HelpToFlow, HelpRowToFlow, AiToFlow, AiDraft, ToolsToFlow, SearchToFlow, Selection.
- DatabaseTable: Workflow.
- DeleteMarkTable: WorkflowDatabase, Workflow.
- EventTable: nothing said.
- FileTable: Workflows, WorkflowTitles, SharedWorkflow.
- KeyTable: WorkflowSearchShow, WindowDetails, DatabaseLock, SearchNothingNew, SearchNothingNewInTheRound, WorkflowNew, WorkflowRun, WorkflowRunSecond, WorkflowSearchRun, WorkflowSearchSaysToPassOn, WorkflowSearchRunWith, WorkflowSearchAsksForTheText, WorkflowSearchTakesNoText.
- NumberTable: nothing said.
- PermissionTable: nothing said.
- SettingTable: UnlockChoice, AppKeys, WorkflowStepSays.
- UtilityTable: WorkflowStep.
- WindowTable: WorkflowMain, WorkflowSearch.

## axXray

Planned. A look inside a window NVDA cannot read.

- Letter in the list of the apps: X.
- Network: local.
- Whether it is protected, the ending of its files, what it opens and its key from any program: not decided (D-719).
- Its places: `src/all-apps/AxXray`, `src/all-apps/AxXray/AxXray_frontend`, `src/all-apps/AxXray/AxXray_backend`, `tests/all-apps_tests/AxXray_tests`, `spec/all-apps_spec/AxXray_spec`, `docs/all-apps_docs/AxXray_docs`.
- CommandTable: nothing said.
- ConnectionTable: not decided (D-719).
- DatabaseTable: not decided (D-719).
- DeleteMarkTable: not decided (D-719).
- EventTable: not decided (D-719).
- FileTable: not decided (D-719).
- KeyTable: not decided (D-719).
- NumberTable: not decided (D-719).
- PermissionTable: not decided (D-719).
- SettingTable: not decided (D-719).
- UtilityTable: not decided (D-719).
- WindowTable: not decided (D-719).

## axZip

Planned. Archives: zip a folder, take a zip apart, read what is inside.

- Letter in the list of the apps: Z.
- Network: local.
- Whether it is protected, the ending of its files, what it opens and its key from any program: not decided (D-719).
- Its places: `src/all-apps/AxZip`, `src/all-apps/AxZip/AxZip_frontend`, `src/all-apps/AxZip/AxZip_backend`, `tests/all-apps_tests/AxZip_tests`, `spec/all-apps_spec/AxZip_spec`, `docs/all-apps_docs/AxZip_docs`.
- CommandTable: nothing said.
- ConnectionTable: not decided (D-719).
- DatabaseTable: not decided (D-719).
- DeleteMarkTable: not decided (D-719).
- EventTable: not decided (D-719).
- FileTable: not decided (D-719).
- KeyTable: not decided (D-719).
- NumberTable: not decided (D-719).
- PermissionTable: not decided (D-719).
- SettingTable: not decided (D-719).
- UtilityTable: not decided (D-719).
- WindowTable: not decided (D-719).

## From planned to being built

The steps that turn a planned app into one that is being built, in any order but the first and the last. The checker of the core makes them for axZip on a copy at each run of its tests: with all of them every law holds, and with any one left out a law names what is missing.

1. The maintainer says yes, and the yes is a decision of the register (`tools\decisions.ps1 -Add`, the coordinator alone), linked with the row of the app and with every row the steps below write.
2. Its row goes from `AppTable.Planned` to `AppTable.Rows`, and its id from `PlannedAppId` to `AppId`. The compiler then asks for every field of an app. What was not decided stays protected, unless the decision says otherwise, in the words "axZip is ordinary".
3. Its windows are rows of `WindowTable`. An app without a window is none.
4. `KeyTable` answers: a row for a key of the app, or its name in `AppAnswerTable` with the decision that it has none.
5. `FileTable` answers: a row for a file of the app, or its name in `AppAnswerTable` with the decision that it has none.
6. `ConnectionTable` answers: a row for a connection of the app, or its name in `AppAnswerTable` with the decision that it has none.
7. `PermissionTable` answers: a row for a permission of the app, or its name in `AppAnswerTable` with the decision that it has none.
8. `SettingTable` answers: a row for a setting of the app, or its name in `AppAnswerTable` with the decision that it has none.
9. `DatabaseTable` answers: a row for a database of the app, or its name in `AppAnswerTable` with the decision that it has none.
10. `EventTable` answers: a row for an event of the app, or its name in `AppAnswerTable` with the decision that it has none.
11. `DeleteMarkTable` answers: a row for a thing that can carry the mark of the app, or its name in `AppAnswerTable` with the decision that it has none.
12. `NumberTable` answers: a row for a number of the app, or its name in `AppAnswerTable` with the decision that it has none.
13. `UtilityTable` answers: a row for a utility of the app, or its name in `AppAnswerTable` with the decision that it has none.
14. The project of its frontend, what the user hears and uses, is made in the folder its section here names.
15. The project of its backend, everything behind the frontend, is made beside it.
16. The project of its tests is made.
17. Its page is written, before its code, in its spec folder and named as the app (`axZip.md`): what the app is, its window, its keys.
18. Its guide is written, in its docs folder and named as the app, for whoever uses it.
19. `tools\Core\core-graph.ps1` writes the rows of the map and this page again, and with `-Check` names what is still missing.
