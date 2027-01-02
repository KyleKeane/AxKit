namespace AxKit.Core.Contracts;

/// <summary>
/// The commands of release 6: the one list of them behind the keys, the menus, the list of commands and the tools (the
/// maintainer, 2026-12-25). That the tools a program can call are rows of this same table is the assistant's plan. All are
/// copies of the judgements the program of today holds, each put into the terms of release 6, and none is confirmed: "Write all six
/// now, unconfirmed" (the maintainer, 2027-01-01). Until a row is confirmed at its step its command counts as one that
/// asks. A command has a row where a key runs it or a judgement of today's is about it; the other commands of the menus
/// get theirs as their app is built.
/// </summary>
public static class CommandTable
{
    private const string Caret = "Moves the caret and says what stands there; nothing is written.";

    private const string RowMoves = "Moves the focus in the list and says the row; nothing is written.";

    private const string Selects = "Changes what is selected and nothing else.";

    private const string Says = "Says what the window holds; nothing is written.";

    private const string TextStep = "Changes the open text as one step that Undo takes back; no file is written until the user saves.";

    private const string ListStep = "Changes the list as one step that Undo takes back.";

    private static readonly WindowId[] Every = Enum.GetValues<WindowId>();

    /// <summary>The windows with the details of what they show: all but the small form of one new item.</summary>
    private static readonly WindowId[] WithDetails = [.. Every.Except([WindowId.ListQuickAdd])];

    /// <summary>The ordinary windows with a list of rows for which no page says whether its order is the user's own.</summary>
    private static readonly WindowId[] NoOrderSaid = [WindowId.FileFolder, WindowId.UtilitiesMain];

    // What a program is asked about every time, or though its permission stands: no row with such an act is let through.
    private static readonly Act[] StillAsked =
    [
        .. PermissionTable.Rows.Where(row => row.Askers.Contains(Asker.Program)).SelectMany(row => row.StillAsks),
    ];

    // What no program does, and what the permissions of a program never cover: no row with such an act is let through.
    private static readonly Act[] NeverAPrograms =
    [
        .. PermissionTable.NoProgramDoes
            .Concat(PermissionTable.Rows.Where(row => row.Askers.Contains(Asker.Program)).SelectMany(row => row.Never))
            .Except([Act.Anything]),
    ];

    /// <summary>Every command once, in the order of <see cref="CommandId"/>.</summary>
    public static readonly IReadOnlyList<CommandRow> Rows =
    [
        // Keys of any program: each opens the window named.
        new(CommandId.OpenShow, "open.show", [WindowId.OpenSearch], Reach.Open, Act.OpenAnApp, NoSelection: true, HandsAlone: HandsAlone.OfNoWindow),
        new(CommandId.WorkflowSearchShow, "workflow.search-show", [WindowId.WorkflowSearch], Reach.Open, Act.OpenAnApp, NoSelection: true, HandsAlone: HandsAlone.OfNoWindow),
        new(CommandId.ListPickShow, "list.pick-show", [WindowId.ListPick], Reach.Open, Act.OpenAnApp, NoSelection: true, HandsAlone: HandsAlone.OfNoWindow),
        new(CommandId.VaultPutShow, "vault.put-show", [WindowId.VaultPut], Reach.Open, Act.OpenAnApp, NoSelection: true, HandsAlone: HandsAlone.OfNoWindow),
        new(CommandId.HelpShow, "help.show", [WindowId.HelpPick], Reach.Open, Act.OpenAnApp, NoSelection: true, HandsAlone: HandsAlone.OfNoWindow),
        new(CommandId.AiPickOpen, "ai.pick-open", [WindowId.AiPick], Reach.Open, Act.OpenAnApp, NoSelection: true, HandsAlone: HandsAlone.OfNoWindow),
        new(CommandId.InboxShow, "inbox.show", [WindowId.InboxList], Reach.Open, Act.OpenAnApp, NoSelection: true, HandsAlone: HandsAlone.OfNoWindow),
        new(CommandId.ClipboardShow, "clipboard.show", [WindowId.ClipboardSearch], Reach.Open, Act.OpenAnApp, NoSelection: true, HandsAlone: HandsAlone.OfNoWindow),

        // Every window.
        new(CommandId.AllCommandsList, "all.commands-list", Every, Reach.Open, Act.MoveTheUser, NoSelection: true, HandsAlone: HandsAlone.ListOfCommands),
        new(CommandId.AllOwnHelp, "all.own-help", Every, Reach.Open, Act.ReadTheWindow, NoSelection: true,
            Why: "It opens the window's own axHelp, whose permission (p.whelp) is not decided."),
        new(CommandId.AllSendReport, "all.send-report", Every, Reach.Act, Act.SendAReport, NoSelection: true, HandsAlone: HandsAlone.SendsAReport,
            Why: "A program hands over a draft by its own tool, and the user alone sends it."),
        new(CommandId.AllGoWaiting, "all.go-waiting", Every, Reach.Open, Act.AnswerAQuestion, NoSelection: true,
            Why: "It opens what waits for the user's answer."),
        new(CommandId.AllNotifications, "all.notifications", Every, Reach.Open, Act.AnswerAQuestion, NoSelection: true,
            Why: "Its rows open what waits for the user's answer."),
        new(CommandId.AllReadFull, "all.read-full", Every, Reach.Read, Act.ReadTheWindow, Unasked.View,
            Why: "Says the whole of what the user is on; nothing is written."),
        new(CommandId.AllStatus, "all.status", Every, Reach.Read, Act.ReadTheWindow, Unasked.View, NoSelection: true, Why: Says),
        new(CommandId.AllAskToggle, "all.ask-toggle", Every, Reach.Act, Act.AnswerAQuestion, NoSelection: true, HandsAlone: HandsAlone.Permission),
        new(CommandId.AllEndPermissions, "all.end-permissions", Every, Reach.Act, Act.AnswerAQuestion, NoSelection: true, HandsAlone: HandsAlone.Permission),
        new(CommandId.AllApps, "all.apps", Every, Reach.Open, Act.OpenAnApp, NoSelection: true, HandsAlone: HandsAlone.AxKitMenu),
        new(CommandId.AllExit, "all.exit", Every, Reach.Act, Act.CloseAWindowItOpened, NoSelection: true, HandsAlone: HandsAlone.ClosesWindows,
            Why: "A window that was opened for a program is closed by its token, never by this command."),
        new(CommandId.AllContextMenu, "all.context-menu", Every, Reach.Open, Act.MoveTheUser, HandsAlone: HandsAlone.OpensAMenu),
        new(CommandId.AllFind, "all.find", Every, Reach.Read, Act.MoveTheUser, Unasked.View, Takes: TextKind.Free, NoSelection: true, Why: Caret),
        new(CommandId.AllFindNext, "all.find-next", Every, Reach.Read, Act.MoveTheUser, Unasked.View, NoSelection: true, Why: Caret),
        new(CommandId.AllFindPrev, "all.find-prev", Every, Reach.Read, Act.MoveTheUser, Unasked.View, NoSelection: true, Why: Caret),
        new(CommandId.AllTextLarger, "all.text-larger", Every, Reach.Change, Act.ChangeASetting, NoSelection: true, HandsAlone: HandsAlone.OptionsMenu),
        new(CommandId.AllTextSmaller, "all.text-smaller", Every, Reach.Change, Act.ChangeASetting, NoSelection: true, HandsAlone: HandsAlone.OptionsMenu),

        // A list, in whatever window it stands.
        new(CommandId.NavSelect, "nav.select", Every, Reach.Change, Act.MoveTheUser, Unasked.View, Why: Selects),
        new(CommandId.NavSelectTo, "nav.select-to", Every, Reach.Change, Act.MoveTheUser, Unasked.View, Why: Selects),
        new(CommandId.NavSelectAll, "nav.select-all", Every, Reach.Change, Act.MoveTheUser, Unasked.View, NoSelection: true, Why: Selects),
        new(CommandId.NavDeselectAll, "nav.deselect-all", Every, Reach.Change, Act.MoveTheUser, Unasked.View, NoSelection: true, Why: Selects),

        // A text, in whatever window it stands. In a conversation the one text that can be changed is the message field.
        new(CommandId.TextSectionStart, "text.section-start", Every, Reach.Read, Act.MoveTheUser, Unasked.View, Why: Caret),
        new(CommandId.TextSectionEnd, "text.section-end", Every, Reach.Read, Act.MoveTheUser, Unasked.View, Why: Caret),
        new(CommandId.TextSelectAll, "text.select-all", Every, Reach.Change, Act.MoveTheUser, Unasked.View, NoSelection: true, Why: Selects),
        new(CommandId.TextCopy, "text.copy", Every, Reach.Act, Act.CopyToTheClipboard),
        new(CommandId.TextSayLine, "text.say-line", Every, Reach.Read, Act.ReadTheWindow, Unasked.View, Why: Says),
        new(CommandId.TextGoLine, "text.go-line", Every, Reach.Read, Act.MoveTheUser, Unasked.View, Takes: TextKind.Free, NoSelection: true, Why: Caret),
        new(CommandId.TextJumpHeading, "text.jump-heading", Every, Reach.Read, Act.MoveTheUser, Unasked.View, Why: Caret),
        new(CommandId.TextJumpLevel, "text.jump-level", Every, Reach.Read, Act.MoveTheUser, Unasked.View, Why: Caret),
        new(CommandId.TextJumpLink, "text.jump-link", Every, Reach.Read, Act.MoveTheUser, Unasked.View, Why: Caret),
        new(CommandId.TextJumpList, "text.jump-list", Every, Reach.Read, Act.MoveTheUser, Unasked.View, Why: Caret),
        new(CommandId.TextJumpItem, "text.jump-item", Every, Reach.Read, Act.MoveTheUser, Unasked.View, Why: Caret),
        new(CommandId.TextJumpTable, "text.jump-table", Every, Reach.Read, Act.MoveTheUser, Unasked.View, Why: Caret),
        new(CommandId.TextJumpQuote, "text.jump-quote", Every, Reach.Read, Act.MoveTheUser, Unasked.View, Why: Caret),
        new(CommandId.TextJumpParagraph, "text.jump-paragraph", Every, Reach.Read, Act.MoveTheUser, Unasked.View, Why: Caret),
        new(CommandId.TextNewLineAfter, "text.new-line-after", Every, Reach.Change, Act.ChangeWhatTheWindowHolds, TakenBack: TakenBack.InTheText,
            Further: new(OfType(WindowType.Conversation), Act.ComposeWhereEnterSends)),
        new(CommandId.TextNewLineEnd, "text.new-line-end", Every, Reach.Change, Act.ChangeWhatTheWindowHolds, TakenBack: TakenBack.InTheText,
            Further: new(OfType(WindowType.Conversation), Act.ComposeWhereEnterSends)),
        new(CommandId.TextCut, "text.cut", Every, Reach.Act, Act.CutOrPaste, TakenBack: TakenBack.InTheText,
            Further: new(OfType(WindowType.Conversation), Act.ComposeWhereEnterSends)),
        new(CommandId.TextPaste, "text.paste", Every, Reach.Act, Act.CutOrPaste, TakenBack: TakenBack.InTheText,
            Further: new(OfType(WindowType.Conversation), Act.ComposeWhereEnterSends)),
        new(CommandId.TextUndo, "text.undo", Every, Reach.Act, Act.UndoAChange, NoSelection: true,
            Why: "The next change empties what Redo holds, and what Undo took back is gone."),
        new(CommandId.TextRedo, "text.redo", Every, Reach.Act, Act.UndoAChange, NoSelection: true,
            Why: "What a program changed, the user takes back and puts again."),
        new(CommandId.TextNavMode, "text.nav-mode", Every, Reach.Change, Act.MoveTheUser, NoSelection: true),
        new(CommandId.TextFullEditor, "text.full-editor", Every, Reach.Open, Act.MoveTheUser, NoSelection: true),
        new(CommandId.TerminalScreenRead, "terminal.screen-read", [WindowId.TerminalMain], Reach.Change, Act.MoveTheUser, NoSelection: true),

        // The windows with one list in levels.
        new(CommandId.NavArchive, "nav.archive", [.. OfType(WindowType.Navigator), .. OfType(WindowType.Hotkey)], Reach.Act, Act.ChangeWhatTheWindowHolds, TakenBack: TakenBack.UntilTheWindowCloses),
        new(CommandId.NavOpen, "nav.open", OfType(WindowType.Navigator), Reach.Open, Act.MoveTheUser,
            Why: "In axFile a file opens in its program, which may be the file itself, run.",
            Further: new([WindowId.FileFolder], Act.StartAProgram)),
        new(CommandId.NavInto, "nav.into", OfType(WindowType.Navigator), Reach.Read, Act.MoveTheUser, Unasked.View,
            Why: "Moves the focus to the level below and says it; in axFile the row may be a link that leads out of the folder.",
            Further: new([WindowId.FileFolder], Act.ShowAPathOutsideItsFolder)),
        new(CommandId.NavUp, "nav.up", OfType(WindowType.Navigator), Reach.Read, Act.MoveTheUser, Unasked.View,
            Why: "Moves the focus to the level above and says it; in axFile that is a path outside the folder.",
            Further: new([WindowId.FileFolder], Act.ShowAPathOutsideItsFolder)),
        new(CommandId.NavNextSection, "nav.next-section", OfType(WindowType.Navigator), Reach.Read, Act.MoveTheUser, Unasked.View, Why: RowMoves),
        new(CommandId.NavPrevSection, "nav.prev-section", OfType(WindowType.Navigator), Reach.Read, Act.MoveTheUser, Unasked.View, Why: RowMoves),
        new(CommandId.NavSectionStart, "nav.section-start", OfType(WindowType.Navigator), Reach.Read, Act.MoveTheUser, Unasked.View, Why: RowMoves),
        new(CommandId.NavSectionEnd, "nav.section-end", OfType(WindowType.Navigator), Reach.Read, Act.MoveTheUser, Unasked.View, Why: RowMoves),
        new(CommandId.NavMoveUp, "nav.move-up", [.. OfType(WindowType.Navigator), WindowId.FilePick], Reach.Change, Act.ChangeWhatTheWindowHolds, Unasked.Undo, TakenBack: TakenBack.UntilTheWindowCloses, Why: ListStep,
            Further: new([WindowId.FilePick], Act.WriteAnotherFile), NotSaidIn: NoOrderSaid),
        new(CommandId.NavMoveDown, "nav.move-down", [.. OfType(WindowType.Navigator), WindowId.FilePick], Reach.Change, Act.ChangeWhatTheWindowHolds, Unasked.Undo, TakenBack: TakenBack.UntilTheWindowCloses, Why: ListStep,
            Further: new([WindowId.FilePick], Act.WriteAnotherFile), NotSaidIn: NoOrderSaid),
        new(CommandId.NavMoveTop, "nav.move-top", OfType(WindowType.Navigator), Reach.Change, Act.ChangeWhatTheWindowHolds, Unasked.Undo, TakenBack: TakenBack.UntilTheWindowCloses, Why: ListStep, NotSaidIn: NoOrderSaid),
        new(CommandId.NavMoveBottom, "nav.move-bottom", OfType(WindowType.Navigator), Reach.Change, Act.ChangeWhatTheWindowHolds, Unasked.Undo, TakenBack: TakenBack.UntilTheWindowCloses, Why: ListStep, NotSaidIn: NoOrderSaid),
        new(CommandId.NavSectionUp, "nav.section-up", OfType(WindowType.Navigator), Reach.Change, Act.ChangeWhatTheWindowHolds, TakenBack: TakenBack.UntilTheWindowCloses),
        new(CommandId.NavSectionDown, "nav.section-down", OfType(WindowType.Navigator), Reach.Change, Act.ChangeWhatTheWindowHolds, TakenBack: TakenBack.UntilTheWindowCloses),
        new(CommandId.NavSectionFirst, "nav.section-first", OfType(WindowType.Navigator), Reach.Change, Act.ChangeWhatTheWindowHolds, TakenBack: TakenBack.UntilTheWindowCloses),
        new(CommandId.NavSectionLast, "nav.section-last", OfType(WindowType.Navigator), Reach.Change, Act.ChangeWhatTheWindowHolds, TakenBack: TakenBack.UntilTheWindowCloses),
        new(CommandId.NavRename, "nav.rename", OfType(WindowType.Navigator), Reach.Change, Act.ChangeWhatTheWindowHolds, Unasked.Undo, Takes: TextKind.Name, TakenBack: TakenBack.UntilTheWindowCloses,
            Why: "Gives the row another name as one step that Undo takes back; in axFile it renames a file, which other programs may rely on.",
            Further: new([WindowId.FileFolder], Act.WriteAnotherFile)),
        new(CommandId.NavRefresh, "nav.refresh", OfType(WindowType.Navigator), Reach.Read, Act.ReadTheWindow, Unasked.View, NoSelection: true,
            Why: "Reads again what the window shows; nothing is written and nothing is started."),
        new(CommandId.NavUndo, "nav.undo", [.. OfType(WindowType.Navigator), WindowId.ClipboardSearch], Reach.Act, Act.UndoAChange, NoSelection: true,
            Why: "A list has no Redo, so a step taken back is gone."),
        new(CommandId.AllDetails, "all.details", WithDetails, Reach.Read, Act.ReadTheWindow, Unasked.View, Why: Says),
        new(CommandId.HotHide, "hot.hide", [.. OfType(WindowType.Hotkey), WindowId.HelpAsk], Reach.Change, Act.MoveTheUser, Unasked.Harmless, NoSelection: true,
            Why: "Hides the window; what it holds stays, and its key brings it back."),

        // The conversation windows.
        new(CommandId.ConvSend, "conv.send", OfType(WindowType.Conversation), Reach.Act, Act.SendTextToTheWindowsProgram, Takes: TextKind.Free, NoSelection: true,
            Why: "The question shows the whole text, and axKit does not judge it."),
        new(CommandId.ConvNewLine, "conv.new-line", OfType(WindowType.Conversation), Reach.Change, Act.ComposeWhereEnterSends, TakenBack: TakenBack.InTheText),
        new(CommandId.ConvGoField, "conv.go-field", OfType(WindowType.Conversation), Reach.Read, Act.MoveTheUser, NoSelection: true),
        new(CommandId.ConvMark, "conv.mark", OfType(WindowType.Conversation), Reach.Change, Act.ChangeWhatTheWindowHolds, Unasked.View,
            Why: "Puts a bookmark on the line or takes it away, by the same command; the text stays as it is."),
        new(CommandId.ConvExport, "conv.export", OfType(WindowType.Conversation), Reach.Act, Act.WriteAnotherFile, Takes: TextKind.Path, NoSelection: true),
        new(CommandId.ConvJumpOwn, "conv.jump-own", OfType(WindowType.Conversation), Reach.Read, Act.MoveTheUser, Unasked.View, Why: Caret),
        new(CommandId.ConvJumpReply, "conv.jump-reply", OfType(WindowType.Conversation), Reach.Read, Act.MoveTheUser, Unasked.View, Why: Caret),
        new(CommandId.ConvJumpPiece, "conv.jump-piece", OfType(WindowType.Conversation), Reach.Read, Act.MoveTheUser, Unasked.View, Why: Caret),
        new(CommandId.ConvJumpError, "conv.jump-error", OfType(WindowType.Conversation), Reach.Read, Act.MoveTheUser, Unasked.View, Why: Caret),
        new(CommandId.ConvJumpTool, "conv.jump-tool", OfType(WindowType.Conversation), Reach.Read, Act.MoveTheUser, Unasked.View, Why: Caret),
        new(CommandId.ConvJumpQuestion, "conv.jump-question", OfType(WindowType.Conversation), Reach.Read, Act.MoveTheUser, Unasked.View, Why: Caret),
        new(CommandId.ConvJumpBookmark, "conv.jump-bookmark", OfType(WindowType.Conversation), Reach.Read, Act.MoveTheUser, Unasked.View, Why: Caret),
        new(CommandId.ConvJumpSystem, "conv.jump-system", OfType(WindowType.Conversation), Reach.Read, Act.MoveTheUser, Unasked.View, Why: Caret),
        new(CommandId.ConvJumpBack, "conv.jump-back", OfType(WindowType.Conversation), Reach.Read, Act.MoveTheUser, Unasked.View, NoSelection: true, Why: Caret),
        new(CommandId.ConvQuote, "conv.quote", OfType(WindowType.Conversation), Reach.Act, Act.ComposeWhereEnterSends, TakenBack: TakenBack.InTheText),
        new(CommandId.ConvReadKind, "conv.read-kind", OfType(WindowType.Conversation), Reach.Read, Act.ReadTheWindow, Unasked.View, Why: Says),
        new(CommandId.ConvInterrupt, "conv.interrupt", [WindowId.AiChat, WindowId.TerminalMain], Reach.Act, Act.SendTextToTheWindowsProgram, Unasked.OwnProgram, NoSelection: true,
            Why: "Stops what the window's own program does now. It acts by its reach, and is let through by name."),
        new(CommandId.ConvNew, "conv.new", [WindowId.AiChat, WindowId.TerminalMain], Reach.Act, Act.StartAProgram, NoSelection: true),
        new(CommandId.ConvRestart, "conv.restart", [WindowId.AiChat, WindowId.TerminalMain], Reach.Act, Act.StartAProgram, NoSelection: true),
        new(CommandId.BundleLoopingSounds, "bundle.looping-sounds", [WindowId.AiChat, WindowId.TerminalMain], Reach.Change, Act.ChangeASetting, NoSelection: true, HandsAlone: HandsAlone.OptionsMenu),
        new(CommandId.AiModeNext, "ai.mode-next", [WindowId.AiChat], Reach.Act, Act.ChangeAPermission, NoSelection: true),
        new(CommandId.TerminalRecent, "terminal.recent", [WindowId.TerminalMain], Reach.Open, Act.ReadATypedCommandLine, NoSelection: true),
        new(CommandId.TerminalOlder, "terminal.older", [WindowId.TerminalMain], Reach.Change, Act.ReadATypedCommandLine, NoSelection: true),
        new(CommandId.TerminalNewer, "terminal.newer", [WindowId.TerminalMain], Reach.Change, Act.ReadATypedCommandLine, NoSelection: true),
        new(CommandId.TerminalSendEscape, "terminal.send-escape", [WindowId.TerminalMain], Reach.Act, Act.SendTextToTheWindowsProgram, Unasked.OwnProgram, NoSelection: true,
            Why: "Sends one key to the window's own program, to leave or stop something. It acts by its reach, and is let through by name."),
        new(CommandId.TerminalClear, "terminal.clear", [WindowId.TerminalMain], Reach.Change, Act.ChangeWhatTheWindowHolds, NoSelection: true, TakenBack: TakenBack.UntilTheWindowCloses,
            Why: "Empties the user's record of what ran."),
        new(CommandId.HelpOpenPage, "help.open-page", [WindowId.HelpAsk], Reach.Act, Act.OpenAnAddress),

        // axEdit and axRead.
        new(CommandId.EditJumpObject, "edit.jump-object", [WindowId.EditEditor], Reach.Read, Act.MoveTheUser, Unasked.View, Why: Caret),
        new(CommandId.EditJumpError, "edit.jump-error", [WindowId.EditEditor], Reach.Read, Act.MoveTheUser, Unasked.View, Why: Caret),
        new(CommandId.EditAdd, "edit.add", [WindowId.EditEditor], Reach.Change, Act.ChangeWhatTheWindowHolds, Unasked.Undo, TakenBack: TakenBack.InTheText, Why: TextStep),
        new(CommandId.EditValues, "edit.values", [WindowId.EditEditor], Reach.Change, Act.ChangeWhatTheWindowHolds, Unasked.Undo, TakenBack: TakenBack.InTheText, Why: TextStep),
        new(CommandId.EditMoveUp, "edit.move-up", [WindowId.EditEditor], Reach.Change, Act.ChangeWhatTheWindowHolds, Unasked.Undo, TakenBack: TakenBack.InTheText, Why: TextStep),
        new(CommandId.EditMoveDown, "edit.move-down", [WindowId.EditEditor], Reach.Change, Act.ChangeWhatTheWindowHolds, Unasked.Undo, TakenBack: TakenBack.InTheText, Why: TextStep),
        new(CommandId.EditMoveTop, "edit.move-top", [WindowId.EditEditor], Reach.Change, Act.ChangeWhatTheWindowHolds, Unasked.Undo, TakenBack: TakenBack.InTheText, Why: TextStep),
        new(CommandId.EditMoveBottom, "edit.move-bottom", [WindowId.EditEditor], Reach.Change, Act.ChangeWhatTheWindowHolds, Unasked.Undo, TakenBack: TakenBack.InTheText, Why: TextStep),
        new(CommandId.EditMoveIn, "edit.move-in", [WindowId.EditEditor], Reach.Change, Act.ChangeWhatTheWindowHolds, Unasked.Undo, TakenBack: TakenBack.InTheText, Why: TextStep),
        new(CommandId.EditMoveOut, "edit.move-out", [WindowId.EditEditor], Reach.Change, Act.ChangeWhatTheWindowHolds, Unasked.Undo, TakenBack: TakenBack.InTheText, Why: TextStep),
        new(CommandId.EditParentUp, "edit.parent-up", [WindowId.EditEditor], Reach.Change, Act.ChangeWhatTheWindowHolds, Unasked.Undo, TakenBack: TakenBack.InTheText, Why: TextStep),
        new(CommandId.EditParentDown, "edit.parent-down", [WindowId.EditEditor], Reach.Change, Act.ChangeWhatTheWindowHolds, Unasked.Undo, TakenBack: TakenBack.InTheText, Why: TextStep),
        new(CommandId.EditParentIn, "edit.parent-in", [WindowId.EditEditor], Reach.Change, Act.ChangeWhatTheWindowHolds, Unasked.Undo, TakenBack: TakenBack.InTheText, Why: TextStep),
        new(CommandId.EditParentOut, "edit.parent-out", [WindowId.EditEditor], Reach.Change, Act.ChangeWhatTheWindowHolds, Unasked.Undo, TakenBack: TakenBack.InTheText, Why: TextStep),
        new(CommandId.EditParentFirst, "edit.parent-first", [WindowId.EditEditor], Reach.Change, Act.ChangeWhatTheWindowHolds, Unasked.Undo, TakenBack: TakenBack.InTheText, Why: TextStep),
        new(CommandId.EditParentLast, "edit.parent-last", [WindowId.EditEditor], Reach.Change, Act.ChangeWhatTheWindowHolds, Unasked.Undo, TakenBack: TakenBack.InTheText, Why: TextStep),
        new(CommandId.EditSave, "edit.save", [WindowId.EditEditor], Reach.Act, Act.SaveTheWindowsFile, NoSelection: true),
        new(CommandId.EditSaveAs, "edit.save-as", [WindowId.EditEditor], Reach.Act, Act.WriteAnotherFile, Takes: TextKind.Path, NoSelection: true),
        new(CommandId.EditNew, "edit.new", [WindowId.EditEditor], Reach.Act, Act.ChangeWhatTheWindowHolds, NoSelection: true,
            Why: "With changes that are not saved it opens a question whose answers save or drop them."),
        new(CommandId.EditOpen, "edit.open", [WindowId.EditEditor], Reach.Open, Act.ShowAPathOutsideItsFolder, Takes: TextKind.Path, NoSelection: true),
        new(CommandId.EditBold, "edit.bold", [WindowId.EditEditor], Reach.Change, Act.ChangeWhatTheWindowHolds, Unasked.Undo, TakenBack: TakenBack.InTheText, Why: TextStep),
        new(CommandId.EditFormatJson, "edit.format-json", [WindowId.EditEditor], Reach.Act, Act.ChangeWhatTheWindowHolds, NoSelection: true, TakenBack: TakenBack.InTheText,
            Why: "It may open a question: what must go to make the file valid is deleted only after the user said yes."),
        new(CommandId.TextWhenSaved, "text.when-saved", [WindowId.EditEditor, WindowId.ReadViewer], Reach.Read, Act.ReadTheWindow, Unasked.View, NoSelection: true, Why: Says),
        new(CommandId.TextWhenOpened, "text.when-opened", [WindowId.EditEditor, WindowId.ReadViewer], Reach.Read, Act.ReadTheWindow, Unasked.View, NoSelection: true, Why: Says),
        new(CommandId.ReadEdit, "read.edit", [WindowId.ReadViewer], Reach.Act, Act.HandToAnotherWindow, NoSelection: true),
        new(CommandId.ReadOpen, "read.open", [WindowId.ReadViewer], Reach.Open, Act.ShowAPathOutsideItsFolder, Takes: TextKind.Path, NoSelection: true),
        new(CommandId.ReadReload, "read.reload", [WindowId.ReadViewer], Reach.Act, Act.StartAProgram, NoSelection: true,
            Why: "For a picture it starts Windows' reader of text in pictures."),
        new(CommandId.ReadClipboardPicture, "read.clipboard-picture", [WindowId.ReadViewer], Reach.Act, Act.CutOrPaste, NoSelection: true,
            Why: "Brings in the clipboard, which a program could not read."),

        // axFile.
        new(CommandId.FileRead, "file.read", [WindowId.FileFolder], Reach.Act, Act.HandToAnotherWindow),
        new(CommandId.FileProperties, "file.properties", [WindowId.FileFolder], Reach.Act, Act.StartAProgram,
            Why: "Windows' own window, with the pages other makers put into it."),
        new(CommandId.FileCopy, "file.copy", [WindowId.FileFolder], Reach.Act, Act.CopyToTheClipboard),
        new(CommandId.FileCut, "file.cut", [WindowId.FileFolder], Reach.Act, Act.CutOrPaste),
        new(CommandId.FilePaste, "file.paste", [WindowId.FileFolder], Reach.Act, Act.CutOrPaste, NoSelection: true, TakenBack: TakenBack.UntilTheWindowCloses,
            Why: "Copies or moves files."),
        new(CommandId.FileCopyPath, "file.copy-path", [WindowId.FileFolder], Reach.Act, Act.CopyToTheClipboard),
        new(CommandId.FileNewFolder, "file.new-folder", [WindowId.FileFolder], Reach.Act, Act.WriteAnotherFile, Takes: TextKind.Name, NoSelection: true, TakenBack: TakenBack.UntilTheWindowCloses),
        new(CommandId.FileNewMarkdown, "file.new-markdown", [WindowId.FileFolder], Reach.Act, Act.WriteAnotherFile, Takes: TextKind.Name, NoSelection: true, TakenBack: TakenBack.UntilTheWindowCloses),
        new(CommandId.FileNewWindow, "file.new-window", [WindowId.FileFolder], Reach.Act, Act.OpenAnApp, NoSelection: true),
        new(CommandId.FileGoTo, "file.go-to", [WindowId.FileFolder], Reach.Open, Act.ShowAPathOutsideItsFolder, Takes: TextKind.Path, NoSelection: true),
        new(CommandId.FileBookmarks, "file.bookmarks", [WindowId.FileFolder], Reach.Open, Act.MoveTheUser, NoSelection: true),
        new(CommandId.FileBookmark, "file.bookmark", [WindowId.FileFolder], Reach.Act, Act.WriteAnotherFile),
        new(CommandId.FileBookmarkAddress, "file.bookmark-address", [WindowId.FileFolder], Reach.Act, Act.WriteAnotherFile, NoSelection: true),
        new(CommandId.FileDelete, "file.delete", [WindowId.FileFolder], Reach.Act, Act.WriteAnotherFile, TakenBack: TakenBack.UntilTheWindowCloses,
            Why: "Where a place has no Recycle Bin it is a delete for good, and is judged as one."),
        new(CommandId.FilePlayPause, "file.play-pause", [WindowId.FileFolder], Reach.Change, Act.ChangeWhatTheWindowHolds),
        new(CommandId.FilePlayForward, "file.play-forward", [WindowId.FileFolder], Reach.Change, Act.ChangeWhatTheWindowHolds),
        new(CommandId.FilePlayBack, "file.play-back", [WindowId.FileFolder], Reach.Change, Act.ChangeWhatTheWindowHolds),
        new(CommandId.FilePlayNext, "file.play-next", [WindowId.FileFolder], Reach.Change, Act.ChangeWhatTheWindowHolds),
        new(CommandId.FilePlayPrevious, "file.play-previous", [WindowId.FileFolder], Reach.Change, Act.ChangeWhatTheWindowHolds),
        new(CommandId.FilePlayFaster, "file.play-faster", [WindowId.FileFolder], Reach.Change, Act.ChangeWhatTheWindowHolds),
        new(CommandId.FilePlaySlower, "file.play-slower", [WindowId.FileFolder], Reach.Change, Act.ChangeWhatTheWindowHolds),

        // axList, and what it shares with other apps.
        new(CommandId.NavNewContainer, "nav.new-container", [WindowId.ListLists, WindowId.VaultMain], Reach.Act, Act.WriteAnotherFile, Takes: TextKind.Name, NoSelection: true, TakenBack: TakenBack.UntilTheWindowCloses,
            Why: "A new list is a file of its own."),
        new(CommandId.DbLock, "db.lock", [WindowId.AiChat, WindowId.ListLists, WindowId.SettingsMain, WindowId.VaultMain, WindowId.WorkflowMain], Reach.Change, Act.ChangeWhatTheWindowHolds, Unasked.Harmless, NoSelection: true,
            Why: "Closes what is unlocked and takes nothing away; the user's own password opens it again."),
        new(CommandId.NavMoveTo, "nav.move-to", [WindowId.FileFolder, WindowId.ListLists, WindowId.VaultMain], Reach.Change, Act.ChangeWhatTheWindowHolds, Unasked.Undo, Takes: TextKind.Path, TakenBack: TakenBack.UntilTheWindowCloses,
            Why: "Moves the row to another section as one step that Undo takes back; in axFile it moves files.",
            Further: new([WindowId.FileFolder], Act.WriteAnotherFile)),
        new(CommandId.AllShowInAxfile, "all.show-in-axfile", [WindowId.ListLists, WindowId.OpenSearch, WindowId.SettingsMain, WindowId.VaultMain], Reach.Act, Act.HandToAnotherWindow),
        new(CommandId.NavMoveToOther, "nav.move-to-other", [WindowId.ListLists], Reach.Act, Act.WriteAnotherFile, Takes: TextKind.Name, TakenBack: TakenBack.UntilTheWindowCloses,
            Why: "Writes the file of another list."),
        new(CommandId.ListNewItem, "list.new-item", [WindowId.ListLists], Reach.Change, Act.ChangeWhatTheWindowHolds, Unasked.Undo, Takes: TextKind.Name, NoSelection: true, TakenBack: TakenBack.UntilTheWindowCloses, Why: ListStep),
        new(CommandId.DbNew, "db.new", [WindowId.ListLists], Reach.Act, Act.WriteAnotherFile, Takes: TextKind.Name, NoSelection: true,
            Why: "Writes the file of a new list."),
        new(CommandId.ListDone, "list.done", [WindowId.ListLists], Reach.Change, Act.ChangeWhatTheWindowHolds, Unasked.Undo, TakenBack: TakenBack.UntilTheWindowCloses, Why: ListStep),
        new(CommandId.ListAction, "list.action", [WindowId.ListLists], Reach.Act, Act.StartAProgram, TakenBack: TakenBack.UntilTheWindowCloses,
            Why: "An action may open an address or run a workflow; one whose form hides what is typed is the user's alone."),
        new(CommandId.ListActionReversed, "list.action-reversed", [WindowId.ListLists], Reach.Act, Act.StartAProgram, TakenBack: TakenBack.UntilTheWindowCloses,
            Why: "An action may open an address or run a workflow; one whose form hides what is typed is the user's alone."),
        new(CommandId.ListReviewDue, "list.review-due", [WindowId.ListLists], Reach.Open, Act.MoveTheUser, NoSelection: true),
        new(CommandId.ListHideDone, "list.hide-done", [WindowId.ListLists], Reach.Change, Act.MoveTheUser, NoSelection: true),
        new(CommandId.NavFindInAll, "nav.find-in-all", [WindowId.ListLists, WindowId.VaultMain], Reach.Read, Act.MoveTheUser, Unasked.View, Takes: TextKind.Free, NoSelection: true, Why: RowMoves),

        // The search windows, axOpen and axClipboard.
        new(CommandId.SearchCopy, "search.copy", WindowTable.SearchRound, Reach.Act, Act.CopyToTheClipboard),
        new(CommandId.ListPickAdd, "list.pick-add", [WindowId.ListPick], Reach.Act, Act.HandToAnotherWindow),
        new(CommandId.ListQuickAdd, "list.quick-add", [WindowId.ListPick], Reach.Open, Act.HandToAnotherWindow),
        new(CommandId.AiPickPassOn, "ai.pick-pass-on", [WindowId.AiPick], Reach.Act, Act.SendTextToTheWindowsProgram),
        new(CommandId.AiPickNew, "ai.pick-new", [WindowId.AiPick], Reach.Act, Act.StartAProgram, NoSelection: true),
        new(CommandId.OpenStart, "open.start", [WindowId.OpenSearch], Reach.Act, Act.StartAProgram),
        new(CommandId.OpenAsAdmin, "open.as-admin", [WindowId.OpenSearch], Reach.Act, Act.StartAProgram, HandsAlone: HandsAlone.Administrator),
        new(CommandId.OpenRefresh, "open.refresh", [WindowId.OpenSearch], Reach.Read, Act.ReadTheWindow, Unasked.View, NoSelection: true,
            Why: "Reads the list of programs again; nothing is written and nothing is started."),
        new(CommandId.ClipboardPaste, "clipboard.paste", [WindowId.ClipboardSearch], Reach.Act, Act.PasteAPrivateClip),
        new(CommandId.ClipboardCopy, "clipboard.copy", [WindowId.ClipboardSearch], Reach.Act, Act.CopyToTheClipboard),
        new(CommandId.ClipboardRemove, "clipboard.remove", [WindowId.ClipboardSearch], Reach.Act, Act.ChangeWhatTheWindowHolds, TakenBack: TakenBack.UntilTheWindowHides),
        new(CommandId.ClipboardClear, "clipboard.clear", [WindowId.ClipboardSearch], Reach.Act, Act.ChangeWhatTheWindowHolds, NoSelection: true, TakenBack: TakenBack.UntilTheWindowHides),
        new(CommandId.ClipboardPause, "clipboard.pause", [WindowId.ClipboardSearch], Reach.Act, Act.ChangeASetting, NoSelection: true, HandsAlone: HandsAlone.OptionsMenu),

        // axVault, and what it shares with other apps.
        new(CommandId.VaultNewEntry, "vault.new-entry", [WindowId.VaultMain], Reach.Change, Act.WriteASecret, Takes: TextKind.Name, NoSelection: true, TakenBack: TakenBack.UntilTheWindowCloses),
        new(CommandId.VaultCopy, "vault.copy", [WindowId.VaultMain], Reach.Act, Act.ReadASecret),
        new(CommandId.VaultCopyUserName, "vault.copy-user-name", [WindowId.VaultMain], Reach.Act, Act.CopyToTheClipboard),
        new(CommandId.VaultOpenUrl, "vault.open-url", [WindowId.VaultMain], Reach.Act, Act.OpenAnAddress),
        new(CommandId.DbAddElsewhere, "db.add-elsewhere", [WindowId.ListLists, WindowId.VaultMain], Reach.Open, Act.ShowAPathOutsideItsFolder, Takes: TextKind.Path, NoSelection: true),
        new(CommandId.VaultPutIn, "vault.put-in", [WindowId.VaultPut], Reach.Act, Act.WriteASecret),
        new(CommandId.VaultPutCopy, "vault.put-copy", [WindowId.VaultPut], Reach.Act, Act.ReadASecret),
        new(CommandId.VaultPutAround, "vault.put-around", [WindowId.VaultPut], Reach.Act, Act.WriteASecret),
        new(CommandId.VaultPutNew, "vault.put-new", [WindowId.VaultPut], Reach.Act, Act.WriteASecret),
        new(CommandId.VaultPutPassword, "vault.put-password", [WindowId.VaultPut], Reach.Act, Act.WriteASecret),

        // axWorkflow, axSettings, axInbox and axUtilities.
        new(CommandId.WorkflowNew, "workflow.new", [WindowId.WorkflowMain], Reach.Change, Act.ChangeAWorkflow, Takes: TextKind.Name, NoSelection: true, TakenBack: TakenBack.UntilTheWindowCloses),
        new(CommandId.WorkflowRun, "workflow.run", [WindowId.WorkflowMain, WindowId.WorkflowSearch], Reach.Act, Act.RunAWorkflow),
        new(CommandId.WorkflowRunWith, "workflow.run-with", [WindowId.WorkflowSearch], Reach.Act, Act.RunAWorkflow),
        new(CommandId.SettingsEndProcess, "settings.end-process", [WindowId.SettingsMain], Reach.Act, Act.EndAProgram),
        new(CommandId.SettingsCopyLine, "settings.copy-line", [WindowId.SettingsMain], Reach.Act, Act.CopyToTheClipboard),
        new(CommandId.InboxDeny, "inbox.deny", [WindowId.InboxList], Reach.Act, Act.AnswerAQuestion),
        new(CommandId.UtilitiesCopyAnswer, "utilities.copy-answer", [WindowId.UtilitiesMain], Reach.Act, Act.CopyToTheClipboard),

        // Commands of a menu alone, with no key: a judgement of today's is about each, and release 6 has it.
        new(CommandId.AllOptions, "all.options", Every, Reach.Open, Act.ChangeASetting, NoSelection: true, HandsAlone: HandsAlone.OptionsMenu),
        new(CommandId.AllSwitchWindow, "all.switch-window", Every, Reach.Open, Act.MoveTheUser, NoSelection: true, HandsAlone: HandsAlone.AcrossWindows),
        new(CommandId.AllCloseWindows, "all.close-windows", Every, Reach.Act, Act.CloseAWindowItOpened, NoSelection: true, HandsAlone: HandsAlone.AcrossWindows),
        new(CommandId.AllLicence, "all.licence", Every, Reach.Open, Act.AnswerAQuestion, NoSelection: true, HandsAlone: HandsAlone.Licence),
        new(CommandId.AllAbout, "all.about", Every, Reach.Open, Act.ReadTheWindow, NoSelection: true,
            Why: "Shows the version and who made axKit, texts built into the program; nothing is written."),
        new(CommandId.AllHelpPage, "all.help-page", Every, Reach.Act, Act.OpenAnAddress, NoSelection: true,
            Why: "A page of the Help menu opens in the browser."),
        new(CommandId.AllKeyTest, "all.key-test", Every, Reach.Act, Act.MoveTheUser, NoSelection: true,
            Why: "Takes the window's keys until the user ends the test."),
        new(CommandId.TextWordWrap, "text.word-wrap", OfType(WindowType.Editor), Reach.Change, Act.ChangeASetting, NoSelection: true, HandsAlone: HandsAlone.OptionsMenu),
        new(CommandId.TextOpenRecent, "text.open-recent", OfType(WindowType.Editor), Reach.Open, Act.ShowAPathOutsideItsFolder, Takes: TextKind.Path, NoSelection: true),
        new(CommandId.TextClearRecent, "text.clear-recent", OfType(WindowType.Editor), Reach.Act, Act.DeleteForGood, NoSelection: true,
            Why: "No Undo brings the list of recent files back."),
        new(CommandId.TextOpenWith, "text.open-with", OfType(WindowType.Editor), Reach.Act, Act.StartAProgram, NoSelection: true),
        new(CommandId.TextShowIn, "text.show-in", OfType(WindowType.Editor), Reach.Act, Act.HandToAnotherWindow, NoSelection: true),
        new(CommandId.EditHeadingLevel, "edit.heading-level", [WindowId.EditEditor], Reach.Change, Act.ChangeWhatTheWindowHolds, Unasked.Undo, TakenBack: TakenBack.InTheText, Why: TextStep),
        new(CommandId.EditNewJson, "edit.new-json", [WindowId.EditEditor], Reach.Act, Act.ChangeWhatTheWindowHolds, NoSelection: true,
            Why: "With changes that are not saved it opens a question whose answers save or drop them."),
        new(CommandId.FileNewJson, "file.new-json", [WindowId.FileFolder], Reach.Act, Act.WriteAnotherFile, Takes: TextKind.Name, NoSelection: true, TakenBack: TakenBack.UntilTheWindowCloses),
        new(CommandId.FileOpenWith, "file.open-with", [WindowId.FileFolder], Reach.Act, Act.StartAProgram),
        new(CommandId.FileWindowsMenu, "file.windows-menu", [WindowId.FileFolder], Reach.Act, Act.StartAProgram,
            Why: "The menu of Windows runs anything, and loads other makers' code."),
        new(CommandId.FileCompress, "file.compress", [WindowId.FileFolder], Reach.Act, Act.WriteAnotherFile, TakenBack: TakenBack.UntilTheWindowCloses),
        new(CommandId.FileExtract, "file.extract", [WindowId.FileFolder], Reach.Act, Act.WriteAnotherFile, TakenBack: TakenBack.UntilTheWindowCloses),
        new(CommandId.FileEject, "file.eject", [WindowId.FileFolder], Reach.Act, Act.StartAProgram,
            Why: "A verb of Windows' own menu, which takes a drive away from every program."),
        new(CommandId.FileGoToTime, "file.go-to-time", [WindowId.FileFolder], Reach.Change, Act.ChangeWhatTheWindowHolds, Takes: TextKind.Free),
        new(CommandId.FileNormalSpeed, "file.normal-speed", [WindowId.FileFolder], Reach.Change, Act.ChangeWhatTheWindowHolds),
        new(CommandId.NavFilter, "nav.filter", OfType(WindowType.Navigator), Reach.Read, Act.MoveTheUser, Takes: TextKind.Free, NoSelection: true),
        new(CommandId.NavClearFilter, "nav.clear-filter", OfType(WindowType.Navigator), Reach.Read, Act.MoveTheUser, NoSelection: true),
        new(CommandId.NavSort, "nav.sort", OfType(WindowType.Navigator), Reach.Read, Act.MoveTheUser, NoSelection: true),
        new(CommandId.ListQuery, "list.query", [WindowId.ListLists], Reach.Read, Act.MoveTheUser, Unasked.View, Takes: TextKind.Free, NoSelection: true,
            Why: "Shows the items the conditions name; nothing is written."),
        new(CommandId.ListSetFields, "list.set-fields", [WindowId.ListLists], Reach.Change, Act.ChangeWhatTheWindowHolds, Unasked.Undo, Takes: TextKind.Free, TakenBack: TakenBack.UntilTheWindowCloses, Why: ListStep),
        new(CommandId.ListClearFields, "list.clear-fields", [WindowId.ListLists], Reach.Change, Act.ChangeWhatTheWindowHolds, Unasked.Undo, TakenBack: TakenBack.UntilTheWindowCloses, Why: ListStep),
        new(CommandId.ListApprove, "list.approve", [WindowId.ListLists], Reach.Act, Act.AnswerAQuestion,
            Why: "It takes a passphrase of the user's own."),
        new(CommandId.ListDecline, "list.decline", [WindowId.ListLists], Reach.Act, Act.AnswerAQuestion,
            Why: "It takes a passphrase of the user's own."),
        new(CommandId.TerminalSendKey, "terminal.send-key", [WindowId.TerminalMain], Reach.Act, Act.SendTextToTheWindowsProgram, NoSelection: true,
            Why: "Types a key into the running program."),
        new(CommandId.TerminalSendUnrecorded, "terminal.send-unrecorded", [WindowId.TerminalMain], Reach.Act, Act.SendTextToTheWindowsProgram, Takes: TextKind.Free, NoSelection: true,
            Why: "The question shows the whole text, and axKit does not judge it."),
        new(CommandId.UtilitiesClearAnswers, "utilities.clear-answers", [WindowId.UtilitiesMain], Reach.Act, Act.ChangeWhatTheWindowHolds, NoSelection: true),
    ];

    /// <summary>
    /// The tools of axKit's connector, in its order. None reaches a protected app and none answers a question. The sizes
    /// and times of a call are rows of <see cref="NumberTable"/>.
    /// </summary>
    public static readonly IReadOnlyList<ToolRow> Tools =
    [
        new(ToolId.Apps, "axkit_apps", "Gives the apps: the verb each is opened by, its name, and what it opens.", [], [], Act.ReadTheWindow),
        new(ToolId.Windows, "axkit_windows", "Gives the open windows a program may read: an id for each, its app, its title.", [], [], Act.ReadTheWindow),
        new(ToolId.WindowState, "axkit_window_state", "Gives one window's title, its state, the dialog it shows, and what has the focus with its value, a password field as protected and no more; of a message that waits to be sent, only what kind waits.", ["window"], [], Act.ReadTheWindow),
        new(ToolId.WindowList, "axkit_window_list", "Gives the rows of the window's list and which are selected.", ["window"], [], Act.ReadTheWindow),
        new(ToolId.WindowText, "axkit_window_text", "Gives the window's text, and never the text of a message field: of that its name and the line of the caret alone.", ["window"], [], Act.ReadTheWindow),
        new(ToolId.WindowCommands, "axkit_window_commands", "Gives the window's commands, each with its name, its key and its mark.", ["window"], [], Act.ReadTheWindow),
        new(ToolId.WindowSaid, "axkit_window_said", "Gives what the window said to the user since the last call.", ["window"], [], Act.ReadTheWindow),
        new(ToolId.Open, "axkit_open", "Opens an app in a new window, which the user hears open. It asks each time.", ["app"], ["path"], Act.OpenAnApp),
        new(ToolId.WindowRun, "axkit_window_run", "Runs one command of the window, and gives what the window then said or the question it now asks the user. The text it may be given is never for a password.", ["window", "command"], ["menu", "text"], null),
        new(ToolId.TaskLists, "axkit_task_lists", "Gives the lists of an open window of axList, each with its name and its number of items.", [], [], Act.ReadTheWindow),
        new(ToolId.TaskItems, "axkit_task_items", "Gives the items of one list, each with its fields.", ["list"], ["done"], Act.ReadTheWindow),
        new(ToolId.TaskAdd, "axkit_task_add", "Adds one item to a list, as one step that the user's Undo takes back.", ["list", "title"], ["fields"], Act.WriteAnotherFile),
        new(ToolId.WindowField, "axkit_window_field", "Puts the focus on one field of the form the window shows; it types nothing, checks nothing and sends nothing.", ["window", "field"], ["select"], Act.MoveTheUser),
        new(ToolId.DraftReport, "axkit_draft_report", "Opens the form of a report with a draft in it, which says that a program wrote it; the user alone sends it.", ["text"], ["kind"], Act.DraftAReport),
    ];

    public static CommandRow Of(CommandId id) => Rows[(int)id];

    public static ToolRow Of(ToolId id) => Tools[(int)id];

    /// <summary>The act a command does in a window: in some it reaches further.</summary>
    public static Act ReachIn(CommandRow row, WindowId window) => IsFurther(row, window) ? row.Further!.Reaches : row.Reaches;

    /// <summary>The mark of a command in a window: <see cref="Reach.Act"/> wherever it reaches further.</summary>
    public static Reach MarkIn(CommandRow row, WindowId window) => IsFurther(row, window) ? Reach.Act : row.Mark;

    /// <summary>
    /// Whether safety keeps a command in a window from every program, whoever confirmed the row: the window's app is
    /// protected, the act is one no program does, or the command is the user's hands' alone.
    /// </summary>
    public static bool SafetysOwn(CommandRow row, WindowId window) =>
        AppTable.Of(WindowTable.Of(window).App).Access == AppAccess.Protected
        || row.HandsAlone is not null
        || NeverAPrograms.Contains(ReachIn(row, window));

    /// <summary>
    /// The one place that says whether a program may run a command in a window with no question for the command itself. A
    /// row that is not confirmed says no, whatever its columns hold, and to confirm one never loosens what is safety's, nor
    /// what the permissions ask every time: from that the one key to the window's own program is excepted, and nothing else.
    /// The window's own permissions are judged besides: a yes here opens no window whose permission is off.
    /// </summary>
    public static bool RunsUnasked(CommandRow row, WindowId window) =>
        row.Confirmed
        && row.Unasked != Unasked.Asks
        && row.Windows.Contains(window)
        && !IsFurther(row, window)
        && row.NotSaidIn?.Contains(window) != true
        && (!IsAlwaysAsked(ReachIn(row, window)) || IsAKeyToItsOwnProgram(row))
        && !SafetysOwn(row, window);

    /// <summary>The table as a page of Markdown.</summary>
    public static string Page() => TablePage.Of(
        "The commands of release 6",
        ["Command", "Windows", "Mark", "Act", "Unasked, once confirmed", "Text it takes", "Acts on no selection", "Taken back", "The user's hands alone", "Reaches further in", "Why", "Confirmed"],
        Rows.Select(row => (IReadOnlyList<string>)
        [
            row.Name,
            row.Windows.Count == Every.Length ? "every window" : Names(row.Windows),
            TablePage.Words(row.Mark),
            TablePage.Words(row.Reaches),
            row.Windows.All(window => SafetysOwn(row, window)) ? "never, by safety" : TablePage.Words(row.Unasked) + (row.NotSaidIn is { } notSaid ? ", but asks in " + Names(notSaid) : ""),
            TablePage.Words(row.Takes),
            row.NoSelection ? "yes" : "no",
            TablePage.Words(row.TakenBack),
            row.HandsAlone is { } alone ? TablePage.Words(alone) : "-",
            row.Further is { } further ? Names(further.Windows) + ": " + TablePage.Words(further.Reaches) : "-",
            row.Why ?? "-",
            row.Confirmed ? "yes" : "no",
        ]));

    /// <summary>The tools as a page of Markdown.</summary>
    public static string ToolsPage() => TablePage.Of(
        "The tools of axKit's connector",
        ["Tool", "What it does", "It needs", "It may have", "Act", "Confirmed"],
        Tools.Select(row => (IReadOnlyList<string>)
        [
            row.Name,
            row.Does,
            row.Needs.Count == 0 ? "nothing" : string.Join(", ", row.Needs),
            row.MayHave.Count == 0 ? "-" : string.Join(", ", row.MayHave),
            row.Reaches is { } act ? TablePage.Words(act) : "the command's own",
            row.Confirmed ? "yes" : "no",
        ]));

    private static bool IsAlwaysAsked(Act act) => StillAsked.Contains(act) || PermissionTable.AskedEveryTime(act);

    private static bool IsAKeyToItsOwnProgram(CommandRow row) =>
        row is { Unasked: Unasked.OwnProgram, Reaches: Act.SendTextToTheWindowsProgram, Takes: TextKind.Nothing };

    private static bool IsFurther(CommandRow row, WindowId window) => row.Further?.Windows.Contains(window) == true;

    private static WindowId[] OfType(WindowType type) => [.. WindowTable.Rows.Where(row => row.Type == type).Select(row => row.Id)];

    private static string Names(IEnumerable<WindowId> windows) => string.Join(", ", windows.Select(id => WindowTable.Of(id).Name));
}
