using static AxKit.Core.Contracts.Chord;
using static AxKit.Core.Contracts.KeyName;

namespace AxKit.Core.Contracts;

/// <summary>
/// The contract table of the keys (src/AxKit.Core/notes/contracts.md): every key of release 6, once. It is the default;
/// the user's own file may give a command another key. A row changes only at the maintainer's yes.
/// </summary>
public static class KeyTable
{
    public static readonly IReadOnlyList<KeyRow> Rows =
    [
        // ---- Any program: eight (the maintainer, 2027-01-01). Backslash, Minus, Equals and the grave accent have no use. ----
        new(KeyId.OpenShow, [ControlShift(Space)], KeyScope.AnyProgram(WindowId.OpenSearch), KeyEffect.Acts, "open.show", true),
        // The user's own workflows, and axKit's in the same list. Of a locked database it shows what DatabaseShows says, as
        // axVault's search does, and to run one asks for the master password.
        new(KeyId.WorkflowSearchShow, [ControlShift(Comma)], KeyScope.AnyProgram(WindowId.WorkflowSearch), KeyEffect.Acts, "workflow.search-show", true),
        // It starts on the list used last, which is named as it opens.
        new(KeyId.ListPickShow, [ControlShift(Period)], KeyScope.AnyProgram(WindowId.ListPick), KeyEffect.Acts, "list.pick-show", true),
        new(KeyId.VaultPutShow, [ControlShift(Slash)], KeyScope.AnyProgram(WindowId.VaultPut), KeyEffect.Acts, "vault.put-show", true),
        // A picture is a row of the list it opens (WindowTable.HelpRows), and has no key.
        new(KeyId.HelpShow, [ControlShift(Semicolon)], KeyScope.AnyProgram(WindowId.HelpPick), KeyEffect.Acts, "help.show", true),
        new(KeyId.AiPickOpen, [ControlShift(Apostrophe)], KeyScope.AnyProgram(WindowId.AiPick), KeyEffect.Acts, "ai.pick-open", true),
        new(KeyId.InboxShow, [ControlShift(LeftBracket)], KeyScope.AnyProgram(WindowId.InboxList), KeyEffect.Acts, "inbox.show", true),
        new(KeyId.ClipboardShow, [ControlShift(RightBracket)], KeyScope.AnyProgram(WindowId.ClipboardSearch), KeyEffect.Acts, "clipboard.show", true),

        // ---- Every window ----
        new(KeyId.CommandsList, [Plain(F1)], KeyScope.EveryWindow, KeyEffect.Acts, "all.commands-list"),
        new(KeyId.CommandsListSecond, [Control(Comma)], KeyScope.EveryWindow, KeyEffect.Acts, "all.commands-list", true),
        // The window's own axHelp, once that is built (docs/axKit/plan.md, step 7); until then the key has no use.
        new(KeyId.OwnHelp, [Shift(F1)], KeyScope.EveryWindow, KeyEffect.Acts, "all.own-help", true),
        new(KeyId.SendReport, [Plain(F4)], KeyScope.EveryWindow, KeyEffect.Acts, "all.send-report", true),
        new(KeyId.GoWaiting, [Plain(F12)], KeyScope.EveryWindow, KeyEffect.Moves, "all.go-waiting"),
        // What waits is reached without it, so the user may change it.
        new(KeyId.NotificationsList, [Shift(F12)], KeyScope.EveryWindow, KeyEffect.Acts, "all.notifications", true),
        new(KeyId.ReadInFull, [Plain(F7)], KeyScope.EveryWindow, KeyEffect.Reads, "all.read-full", true),
        new(KeyId.SayStatus, [Plain(F9)], KeyScope.EveryWindow, KeyEffect.Reads, "all.status", true),
        // The times of a file, in a window that has none.
        new(KeyId.NoDocument, [Plain(F6), Shift(F6)], KeyScope.EveryWindow, KeyEffect.Nothing),
        // Heard while a dialog is open as well. In the window of a protected app it plays the edge sound and says that programs
        // cannot ask it (PieceWordId.AskNotHere).
        new(KeyId.AskToggle, [Alt(F1)], KeyScope.EveryWindow, KeyEffect.Acts, "all.ask-toggle"),
        new(KeyId.EndPermissions, [AltShift(F1)], KeyScope.EveryWindow, KeyEffect.Acts, "all.end-permissions"),
        new(KeyId.AppsList, [Control(F1)], KeyScope.EveryWindow, KeyEffect.Acts, "all.apps", true),
        new(KeyId.CloseWindow, [Alt(F4)], KeyScope.EveryWindow, KeyEffect.Acts, "all.exit"),
        // It says how many questions wait and the key that goes to them, and the window stays. Windows ending the session
        // is no key: it closes the window, and the questions are answered no.
        new(KeyId.CloseWindowRefused, [Alt(F4)], KeyScope.EveryWindow, KeyEffect.Reads, State: KeyState.QuestionsWait),
        // These two alone go between the parts of a window (the maintainer, 2027-01-01): Control+Tab has no use, and Alt with
        // a number or a symbol is kept free (TakenKeys). In a window of one part they play the edge sound, but in an
        // editor's text, where Tab is EditorTab's (the assistant's).
        new(KeyId.NextPiece, [Plain(Tab)], KeyScope.EveryWindow, KeyEffect.Moves),
        new(KeyId.PreviousPiece, [Shift(Tab)], KeyScope.EveryWindow, KeyEffect.Moves),
        new(KeyId.MenuBar, [Plain(AltAlone), Plain(F10)], KeyScope.EveryWindow, KeyEffect.Moves),
        new(KeyId.MenuByLetter, [Alt(ItsLetter)], KeyScope.EveryWindow, KeyEffect.Moves),
        new(KeyId.ContextMenu, [Control(Period), Shift(F10), Plain(Applications)], KeyScope.EveryWindow, KeyEffect.Acts, "all.context-menu", true),
        new(KeyId.Find, [Control(F)], KeyScope.EveryWindow, KeyEffect.Moves, "all.find", true),
        new(KeyId.FindNext, [Plain(F3)], KeyScope.EveryWindow, KeyEffect.Moves, "all.find-next", true),
        new(KeyId.FindPrevious, [Shift(F3)], KeyScope.EveryWindow, KeyEffect.Moves, "all.find-prev", true),
        new(KeyId.LargerText, [Control(Plus), Control(NumberPadPlus)], KeyScope.EveryWindow, KeyEffect.Acts, "all.text-larger", true),
        new(KeyId.SmallerText, [Control(Minus), Control(NumberPadMinus)], KeyScope.EveryWindow, KeyEffect.Acts, "all.text-smaller", true),
        new(KeyId.ActHere, [Plain(Enter)], KeyScope.EveryWindow, KeyEffect.Acts, State: KeyState.WhereNothingElse),
        new(KeyId.MainAction, [Control(Enter)], KeyScope.EveryWindow, KeyEffect.Acts, State: KeyState.WhereNothingElse),
        new(KeyId.GoBack, [Plain(Escape)], KeyScope.EveryWindow, KeyEffect.Moves, State: KeyState.WhereNothingElse),

        // ---- Button ----
        new(KeyId.ButtonPress, [Plain(Enter), Plain(Space)], KeyScope.Of(PieceId.Button), KeyEffect.Acts),
        new(KeyId.ButtonPlainLetter, [Plain(AnyLetter)], KeyScope.Of(PieceId.Button), KeyEffect.Nothing),
        new(KeyId.ButtonArrows, [Plain(Up), Plain(Down), Plain(Left), Plain(Right)], KeyScope.Of(PieceId.Button), KeyEffect.Nothing),
        new(KeyId.ButtonRefused, [Plain(Enter), Plain(Space)], KeyScope.Of(PieceId.Button), KeyEffect.Reads, State: KeyState.CannotBeUsed),

        // ---- List ----
        new(KeyId.ListMove, [Plain(Up), Plain(Down), Plain(Home), Plain(End), Plain(PageUp), Plain(PageDown)], KeyScope.Of(PieceId.List), KeyEffect.Moves),
        new(KeyId.ListAtAnEnd, [Plain(Up), Plain(Down), Plain(Home), Plain(End), Plain(PageUp), Plain(PageDown)], KeyScope.Of(PieceId.List), KeyEffect.Reads, State: KeyState.AtAnEnd),
        new(KeyId.ListAcross, [Plain(Left), Plain(Right)], KeyScope.Of(PieceId.List), KeyEffect.Nothing),
        new(KeyId.ListFind, [Plain(AnyLetter)], KeyScope.Of(PieceId.List), KeyEffect.Moves),
        new(KeyId.ListFindBack, [Shift(AnyLetter)], KeyScope.Of(PieceId.List), KeyEffect.Moves),
        new(KeyId.ListSelect, [Plain(Space)], KeyScope.Of(PieceId.List), KeyEffect.Moves, "nav.select", true, KeyState.SeveralSelectable),
        new(KeyId.ListSelectTo, [Shift(Space)], KeyScope.Of(PieceId.List), KeyEffect.Moves, "nav.select-to", true, KeyState.SeveralSelectable),
        new(KeyId.ListSelectMoving, [Shift(Up), Shift(Down), Shift(Home), Shift(End)], KeyScope.Of(PieceId.List), KeyEffect.Moves, State: KeyState.SeveralSelectable),
        new(KeyId.ListSelectAll, [Control(A)], KeyScope.Of(PieceId.List), KeyEffect.Moves, "nav.select-all", true, KeyState.SeveralSelectable),
        new(KeyId.ListDeselectAll, [ControlShift(A)], KeyScope.Of(PieceId.List), KeyEffect.Moves, "nav.deselect-all", true, KeyState.SeveralSelectable),
        new(KeyId.ListDeselectByEscape, [Plain(Escape)], KeyScope.Of(PieceId.List), KeyEffect.Moves, "nav.deselect-all", State: KeyState.SomethingSelected),

        // ---- List with settings ----
        new(KeyId.SettingOnOff, [Plain(Space)], KeyScope.Of(PieceId.ListWithSettings), KeyEffect.Acts),
        new(KeyId.SettingsAllOn, [Control(A)], KeyScope.Of(PieceId.ListWithSettings), KeyEffect.Acts),
        new(KeyId.SettingsAllOff, [ControlShift(A)], KeyScope.Of(PieceId.ListWithSettings), KeyEffect.Acts),

        // ---- Read-only text, and what it shares with the text of several lines ----
        new(KeyId.TextMove, [Plain(Up), Plain(Down), Plain(Left), Plain(Right), Plain(Home), Plain(End)], KeyScope.Of(PieceId.ReadOnlyText, PieceId.SeveralLines), KeyEffect.Moves),
        new(KeyId.TextAtAnEnd, [Plain(Up), Plain(Down)], KeyScope.Of(PieceId.ReadOnlyText, PieceId.SeveralLines), KeyEffect.Nothing, State: KeyState.AtAnEnd),
        new(KeyId.TextByLine, [Control(Up), Control(Down)], KeyScope.Of(PieceId.ReadOnlyText, PieceId.SeveralLines), KeyEffect.Moves),
        new(KeyId.TextByParagraph, [ControlShift(Up), ControlShift(Down)], KeyScope.Of(PieceId.ReadOnlyText, PieceId.SeveralLines), KeyEffect.Moves),
        new(KeyId.TextByScreen, [Plain(PageUp), Plain(PageDown)], KeyScope.Of(PieceId.ReadOnlyText, PieceId.SeveralLines), KeyEffect.Moves),
        new(KeyId.TextSectionStart, [Control(PageUp)], KeyScope.Of(PieceId.ReadOnlyText, PieceId.SeveralLines), KeyEffect.Moves, "text.section-start", true),
        new(KeyId.TextSectionEnd, [Control(PageDown)], KeyScope.Of(PieceId.ReadOnlyText, PieceId.SeveralLines), KeyEffect.Moves, "text.section-end", true),
        new(KeyId.TextSelectMoving, [Shift(Up), Shift(Down), Shift(Left), Shift(Right), Shift(Home), Shift(End), Shift(PageUp), Shift(PageDown)], KeyScope.Of(PieceId.ReadOnlyText, PieceId.SeveralLines), KeyEffect.Moves),
        new(KeyId.TextSelectAll, [Control(A)], KeyScope.Of(PieceId.ReadOnlyText, PieceId.SeveralLines), KeyEffect.Moves, "text.select-all", true),
        new(KeyId.TextCopy, [Control(C)], KeyScope.Of(PieceId.ReadOnlyText, PieceId.SeveralLines), KeyEffect.Acts, "text.copy", true),
        new(KeyId.TextSayLine, [ControlShift(G)], KeyScope.Of(PieceId.ReadOnlyText, PieceId.SeveralLines), KeyEffect.Reads, "text.say-line", true),
        new(KeyId.TextGoToLine, [Control(G)], KeyScope.Of(PieceId.ReadOnlyText, PieceId.SeveralLines), KeyEffect.Moves, "text.go-line", true),
        new(KeyId.TextEnter, [Plain(Enter)], KeyScope.Of(PieceId.ReadOnlyText), KeyEffect.Nothing),
        new(KeyId.TextOtherCharacter, [Plain(AnyCharacter)], KeyScope.Of(PieceId.ReadOnlyText), KeyEffect.Nothing),
        new(KeyId.TextNextHeading, [Plain(H)], KeyScope.Of(PieceId.ReadOnlyText), KeyEffect.Moves, "text.jump-heading", true),
        new(KeyId.TextPreviousHeading, [Shift(H)], KeyScope.Of(PieceId.ReadOnlyText), KeyEffect.Moves, "text.jump-heading", true),
        new(KeyId.TextNextLevel, [Plain(Digit1), Plain(Digit2), Plain(Digit3), Plain(Digit4), Plain(Digit5), Plain(Digit6)], KeyScope.Of(PieceId.ReadOnlyText), KeyEffect.Moves, "text.jump-level", true),
        new(KeyId.TextPreviousLevel, [Shift(Digit1), Shift(Digit2), Shift(Digit3), Shift(Digit4), Shift(Digit5), Shift(Digit6)], KeyScope.Of(PieceId.ReadOnlyText), KeyEffect.Moves, "text.jump-level", true),
        new(KeyId.TextNextLink, [Plain(K)], KeyScope.Of(PieceId.ReadOnlyText), KeyEffect.Moves, "text.jump-link", true),
        new(KeyId.TextPreviousLink, [Shift(K)], KeyScope.Of(PieceId.ReadOnlyText), KeyEffect.Moves, "text.jump-link", true),
        new(KeyId.TextNextList, [Plain(L)], KeyScope.Of(PieceId.ReadOnlyText), KeyEffect.Moves, "text.jump-list", true),
        new(KeyId.TextPreviousList, [Shift(L)], KeyScope.Of(PieceId.ReadOnlyText), KeyEffect.Moves, "text.jump-list", true),
        new(KeyId.TextNextItem, [Plain(I)], KeyScope.Of(PieceId.ReadOnlyText), KeyEffect.Moves, "text.jump-item", true),
        new(KeyId.TextPreviousItem, [Shift(I)], KeyScope.Of(PieceId.ReadOnlyText), KeyEffect.Moves, "text.jump-item", true),
        new(KeyId.TextNextTable, [Plain(T)], KeyScope.Of(PieceId.ReadOnlyText), KeyEffect.Moves, "text.jump-table", true),
        new(KeyId.TextPreviousTable, [Shift(T)], KeyScope.Of(PieceId.ReadOnlyText), KeyEffect.Moves, "text.jump-table", true),
        new(KeyId.TextNextQuote, [Plain(Q)], KeyScope.Of(PieceId.ReadOnlyText), KeyEffect.Moves, "text.jump-quote", true),
        new(KeyId.TextPreviousQuote, [Shift(Q)], KeyScope.Of(PieceId.ReadOnlyText), KeyEffect.Moves, "text.jump-quote", true),
        new(KeyId.TextNextParagraph, [Plain(P)], KeyScope.Of(PieceId.ReadOnlyText), KeyEffect.Moves, "text.jump-paragraph", true),
        new(KeyId.TextPreviousParagraph, [Shift(P)], KeyScope.Of(PieceId.ReadOnlyText), KeyEffect.Moves, "text.jump-paragraph", true),

        // The keys of the line after and of the one at the end say why no line is made here.
        new(KeyId.TextNoNewLine, [Alt(Enter), AltShift(Enter)], KeyScope.Of(PieceId.ReadOnlyText), KeyEffect.Reads),

        // ---- Field of one line; the editing keys are Windows' own ----
        new(KeyId.FieldUpDown, [Plain(Up), Plain(Down)], KeyScope.Of(PieceId.OneLineField), KeyEffect.Nothing),
        new(KeyId.FieldNoNewLine, [Alt(Enter), AltShift(Enter)], KeyScope.Of(PieceId.OneLineField), KeyEffect.Reads),
        new(KeyId.FieldEditing, [Control(Z), Control(Y), Control(X), Control(C), Control(V), Control(A)], KeyScope.Of(PieceId.OneLineField), KeyEffect.Acts),

        // ---- Text of several lines; in navigation mode it has the letters of the read-only text ----
        new(KeyId.LinesNewLine, [Plain(Enter)], KeyScope.Of(PieceId.SeveralLines), KeyEffect.Acts),
        // The line goes in at the end of the paragraph's last line. Where an empty line is there already, after the paragraph
        // or at the end, the caret goes to it and no second one is made; navigation mode refuses both keys.
        new(KeyId.LinesNewLineAfter, [Alt(Enter)], KeyScope.Of(PieceId.SeveralLines), KeyEffect.Acts, "text.new-line-after", true),
        new(KeyId.LinesNewLineAtEnd, [AltShift(Enter)], KeyScope.Of(PieceId.SeveralLines), KeyEffect.Acts, "text.new-line-end", true),
        new(KeyId.LinesCut, [Control(X)], KeyScope.Of(PieceId.SeveralLines), KeyEffect.Acts, "text.cut", true),
        new(KeyId.LinesPaste, [Control(V)], KeyScope.Of(PieceId.SeveralLines), KeyEffect.Acts, "text.paste", true),
        new(KeyId.LinesUndo, [Control(Z)], KeyScope.Of(PieceId.SeveralLines), KeyEffect.Acts, "text.undo", true),
        new(KeyId.LinesRedo, [Control(Y)], KeyScope.Of(PieceId.SeveralLines), KeyEffect.Acts, "text.redo", true),
        new(KeyId.LinesNoMode, [Control(Space)], KeyScope.Of(PieceId.SeveralLines), KeyEffect.Nothing),
        new(KeyId.LinesNavigationMode, [Control(Space)], KeyScope.Of(PieceId.SeveralLines), KeyEffect.Acts, "text.nav-mode", true, KeyState.EditorText, KeyId.LinesNoMode),
        new(KeyId.FullEditorOpen, [Plain(F11)], KeyScope.Of(PieceId.SeveralLines), KeyEffect.Acts, "text.full-editor", true),
        new(KeyId.FullEditorClose, [Plain(F11)], KeyScope.Of(PieceId.SeveralLines), KeyEffect.Acts, "text.full-editor", true, KeyState.FullEditor),
        new(KeyId.FullEditorLeave, [Plain(Escape)], KeyScope.Of(PieceId.SeveralLines), KeyEffect.Acts, "text.full-editor", State: KeyState.FullEditor),
        new(KeyId.FullEditorNewLine, [Plain(Enter)], KeyScope.Of(PieceId.SeveralLines), KeyEffect.Acts, State: KeyState.FullEditor),
        new(KeyId.EditorNextHeading, [Control(H)], KeyScope.Of(PieceId.SeveralLines), KeyEffect.Moves, "text.jump-heading", true, KeyState.EditorText),
        new(KeyId.EditorPreviousHeading, [ControlShift(H)], KeyScope.Of(PieceId.SeveralLines), KeyEffect.Moves, "text.jump-heading", true, KeyState.EditorText),
        new(KeyId.EditorNextLevel, [Control(Digit1), Control(Digit2), Control(Digit3), Control(Digit4), Control(Digit5), Control(Digit6)], KeyScope.Of(PieceId.SeveralLines), KeyEffect.Moves, "text.jump-level", true, KeyState.EditorText),
        new(KeyId.EditorPreviousLevel, [ControlShift(Digit1), ControlShift(Digit2), ControlShift(Digit3), ControlShift(Digit4), ControlShift(Digit5), ControlShift(Digit6)], KeyScope.Of(PieceId.SeveralLines), KeyEffect.Moves, "text.jump-level", true, KeyState.EditorText),
        new(KeyId.EditorNextLink, [Control(K)], KeyScope.Of(PieceId.SeveralLines), KeyEffect.Moves, "text.jump-link", true, KeyState.EditorText),
        new(KeyId.EditorPreviousLink, [ControlShift(K)], KeyScope.Of(PieceId.SeveralLines), KeyEffect.Moves, "text.jump-link", true, KeyState.EditorText),
        new(KeyId.EditorNextList, [Control(L)], KeyScope.Of(PieceId.SeveralLines), KeyEffect.Moves, "text.jump-list", true, KeyState.EditorText),
        new(KeyId.EditorPreviousList, [ControlShift(L)], KeyScope.Of(PieceId.SeveralLines), KeyEffect.Moves, "text.jump-list", true, KeyState.EditorText),
        new(KeyId.EditorNextItem, [Control(I)], KeyScope.Of(PieceId.SeveralLines), KeyEffect.Moves, "text.jump-item", true, KeyState.EditorText),
        new(KeyId.EditorPreviousItem, [ControlShift(I)], KeyScope.Of(PieceId.SeveralLines), KeyEffect.Moves, "text.jump-item", true, KeyState.EditorText),
        new(KeyId.EditorNextTable, [Control(T)], KeyScope.Of(PieceId.SeveralLines), KeyEffect.Moves, "text.jump-table", true, KeyState.EditorText),
        new(KeyId.EditorPreviousTable, [ControlShift(T)], KeyScope.Of(PieceId.SeveralLines), KeyEffect.Moves, "text.jump-table", true, KeyState.EditorText),
        new(KeyId.EditorNextQuote, [Control(Q)], KeyScope.Of(PieceId.SeveralLines), KeyEffect.Moves, "text.jump-quote", true, KeyState.EditorText),
        new(KeyId.EditorPreviousQuote, [ControlShift(Q)], KeyScope.Of(PieceId.SeveralLines), KeyEffect.Moves, "text.jump-quote", true, KeyState.EditorText),
        new(KeyId.EditorNextParagraph, [Control(P)], KeyScope.Of(PieceId.SeveralLines), KeyEffect.Moves, "text.jump-paragraph", true, KeyState.EditorText),
        new(KeyId.EditorPreviousParagraph, [ControlShift(P)], KeyScope.Of(PieceId.SeveralLines), KeyEffect.Moves, "text.jump-paragraph", true, KeyState.EditorText),

        // ---- Menu ----
        new(KeyId.MenuBack, [Plain(Escape)], KeyScope.Of(PieceId.Menu), KeyEffect.Moves),
        new(KeyId.MenuIntoSubmenu, [Plain(Right)], KeyScope.Of(PieceId.Menu), KeyEffect.Moves),
        new(KeyId.MenuOutOfSubmenu, [Plain(Left)], KeyScope.Of(PieceId.Menu), KeyEffect.Moves),
        new(KeyId.MenuAlongTheBar, [Plain(Left), Plain(Right)], KeyScope.Of(PieceId.Menu), KeyEffect.Moves, State: KeyState.NoMenuOpen),
        new(KeyId.MenuUnavailable, [Plain(Enter)], KeyScope.Of(PieceId.Menu), KeyEffect.Reads, State: KeyState.CannotBeUsed),

        // ---- The terminal's screen; every other key but F1, F12, Shift+F12 and Alt+F4 is the program's ----
        new(KeyId.TerminalScreenMode, [Control(Space)], KeyScope.Of(PieceId.TerminalScreen), KeyEffect.Acts, "terminal.screen-read", true),

        // ---- Dialog and small box ----
        new(KeyId.DialogButtonLetter, [Alt(ItsLetter)], KeyScope.Of(PieceId.Dialog), KeyEffect.Acts, InPlaceOf: KeyId.MenuByLetter),
        // Every list of answers, whether it arrived or the user opened it (the maintainer, 2027-01-01): the first Enter
        // charges the answer and says it, the second, a new press, gives it, however long after. No setting changes that.
        new(KeyId.DialogChargeAnswer, [Plain(Enter)], KeyScope.Of(PieceId.Dialog), KeyEffect.Reads, State: KeyState.OnAnswer),
        new(KeyId.DialogAnswer, [Plain(Enter)], KeyScope.Of(PieceId.Dialog), KeyEffect.Acts, State: KeyState.AnswerCharged),
        // In one press; Control+Enter below does it too (the assistant's reading).
        new(KeyId.DialogAnswerAtOnce, [Shift(Enter)], KeyScope.Of(PieceId.Dialog), KeyEffect.Acts, State: KeyState.OnAnswer),
        // The refusal's sound and the question again; the focus stays. Where several may be ticked Space ticks instead.
        new(KeyId.DialogReadAgain, [Plain(AnyLetter), Shift(AnyLetter), Plain(AnyCharacter)], KeyScope.Of(PieceId.Dialog), KeyEffect.Reads, State: KeyState.OnAnswer),
        // In the list of notifications, which is no question: one Enter.
        new(KeyId.DialogOpenWaiting, [Plain(Enter)], KeyScope.Of(PieceId.Dialog), KeyEffect.Moves, State: KeyState.OnWaitingRow),
        new(KeyId.DialogFormValue, [Plain(Enter)], KeyScope.Of(PieceId.Dialog), KeyEffect.Nothing, State: KeyState.OnFormValue),
        new(KeyId.DialogSend, [Control(Enter)], KeyScope.Of(PieceId.Dialog), KeyEffect.Acts),
        new(KeyId.DialogValueMissing, [Control(Enter)], KeyScope.Of(PieceId.Dialog), KeyEffect.Moves, State: KeyState.ValueMissing),
        // Refused with the reason, then what waits opens. The dialog the queue brings up is what waits, so it sends.
        new(KeyId.DialogSendRefused, [Control(Enter)], KeyScope.OfBut(PieceId.Dialog, PieceId.Queue), KeyEffect.Reads, State: KeyState.AnAnswerWaits),
        new(KeyId.DialogSendOpensWaiting, [Control(Enter)], KeyScope.OfBut(PieceId.Dialog, PieceId.Queue), KeyEffect.Moves, "all.go-waiting", State: KeyState.SendWasRefused),
        new(KeyId.DialogByField, [Control(Up), Control(Down)], KeyScope.Of(PieceId.Dialog), KeyEffect.Moves, State: KeyState.InAForm),
        new(KeyId.DialogBack, [Plain(Escape)], KeyScope.Of(PieceId.Dialog), KeyEffect.Moves),
        new(KeyId.DialogBackToAnswers, [Plain(Escape)], KeyScope.Of(PieceId.Dialog), KeyEffect.Moves, State: KeyState.OwnWords),
        new(KeyId.DialogCancelWork, [Plain(Escape)], KeyScope.Of(PieceId.Dialog), KeyEffect.Acts, State: KeyState.LongWork),
        new(KeyId.SmallBoxDo, [Plain(Enter)], KeyScope.Of(PieceId.SmallBox), KeyEffect.Acts),

        // ---- Queue ----
        new(KeyId.QueueLeave, [Plain(Escape)], KeyScope.Of(PieceId.Queue), KeyEffect.Moves, InPlaceOf: KeyId.DialogBack),
        // Shift held and Enter twice, or Enter four times, on any answer (the maintainer, 2026-12-31).
        new(KeyId.QueueGraveAnswer, [Shift(Enter).Pressed(2), Plain(Enter).Pressed(4)], KeyScope.Of(PieceId.Queue), KeyEffect.Acts, State: KeyState.GraveAlert),
        // One press alone is a step of the gesture at most: what gives any other answer never gives this one, and one Escape
        // denies nothing and leaves nothing (of the one Escape the assistant's, since two deny).
        new(KeyId.QueueGraveOnePress, [Plain(Enter), Shift(Enter), Plain(Escape)], KeyScope.Of(PieceId.Queue), KeyEffect.Reads, State: KeyState.GraveAlert),
        // Neither yes nor no (the maintainer, 2026-12-24).
        new(KeyId.QueueGraveNothing, [Control(Enter)], KeyScope.Of(PieceId.Queue), KeyEffect.Nothing, State: KeyState.GraveAlert),
        // Escape twice, or Shift+Escape once (the maintainer, 2027-01-01). No quiet minute follows.
        new(KeyId.QueueGraveDeny, [Plain(Escape).Pressed(2), Shift(Escape)], KeyScope.Of(PieceId.Queue), KeyEffect.Acts, State: KeyState.GraveAlert),

        // ---- Field with a list under it ----
        new(KeyId.FinderType, [Plain(AnyCharacter)], KeyScope.Of(PieceId.FieldWithList), KeyEffect.Moves),
        new(KeyId.FinderMove, [Plain(Up), Plain(Down), Plain(PageUp), Plain(PageDown)], KeyScope.Of(PieceId.FieldWithList), KeyEffect.Moves, InPlaceOf: KeyId.FieldUpDown),
        new(KeyId.FinderEnds, [Control(Home), Control(End)], KeyScope.Of(PieceId.FieldWithList), KeyEffect.Moves),
        new(KeyId.FinderTake, [Plain(Enter)], KeyScope.Of(PieceId.FieldWithList), KeyEffect.Acts),
        new(KeyId.FinderClose, [Plain(Escape)], KeyScope.Of(PieceId.FieldWithList), KeyEffect.Moves),
        new(KeyId.FinderNothingFound, [Plain(Enter)], KeyScope.Of(PieceId.FieldWithList), KeyEffect.Reads, State: KeyState.NothingFound),
        // The row the list is on, where it can be deleted at all, a bookmark in axFile's list of them too; Delete alone deletes
        // a letter in the field.
        new(KeyId.FinderDelete, [Control(Delete)], KeyScope.Of(PieceId.FieldWithList), KeyEffect.Acts, "nav.archive", true),

        // ---- Navigators; what acts on a row is heard in the list, never in axFile's address field ----
        // Opening a file of sound or video in axFile plays it, then the rest of its folder: no key of its own.
        new(KeyId.NavigatorOpen, [Plain(Enter)], KeyScope.Of(WindowType.Navigator, PieceId.List), KeyEffect.Acts, "nav.open"),
        new(KeyId.NavigatorInto, [Plain(Right)], KeyScope.Of(WindowType.Navigator, PieceId.List), KeyEffect.Moves, "nav.into", true, InPlaceOf: KeyId.ListAcross),
        new(KeyId.NavigatorUp, [Plain(Left), Plain(Backspace)], KeyScope.Of(WindowType.Navigator, PieceId.List), KeyEffect.Moves, "nav.up", true, InPlaceOf: KeyId.ListAcross),
        new(KeyId.NavigatorNextSection, [ControlShift(Down)], KeyScope.Of(WindowType.Navigator, PieceId.List), KeyEffect.Moves, "nav.next-section", true),
        new(KeyId.NavigatorPreviousSection, [ControlShift(Up)], KeyScope.Of(WindowType.Navigator, PieceId.List), KeyEffect.Moves, "nav.prev-section", true),
        new(KeyId.NavigatorSectionStart, [Control(PageUp)], KeyScope.Of(WindowType.Navigator, PieceId.List), KeyEffect.Moves, "nav.section-start", true),
        new(KeyId.NavigatorSectionEnd, [Control(PageDown)], KeyScope.Of(WindowType.Navigator, PieceId.List), KeyEffect.Moves, "nav.section-end", true),
        new(KeyId.NavigatorMoveUp, [Alt(Up)], KeyScope.Of(WindowType.Navigator, PieceId.List), KeyEffect.Acts, "nav.move-up", true),
        new(KeyId.NavigatorMoveDown, [Alt(Down)], KeyScope.Of(WindowType.Navigator, PieceId.List), KeyEffect.Acts, "nav.move-down", true),
        new(KeyId.NavigatorMoveTop, [Alt(PageUp)], KeyScope.Of(WindowType.Navigator, PieceId.List), KeyEffect.Acts, "nav.move-top", true),
        new(KeyId.NavigatorMoveBottom, [Alt(PageDown)], KeyScope.Of(WindowType.Navigator, PieceId.List), KeyEffect.Acts, "nav.move-bottom", true),
        new(KeyId.NavigatorSectionUp, [AltShift(Up)], KeyScope.Of(WindowType.Navigator, PieceId.List), KeyEffect.Acts, "nav.section-up", true),
        new(KeyId.NavigatorSectionDown, [AltShift(Down)], KeyScope.Of(WindowType.Navigator, PieceId.List), KeyEffect.Acts, "nav.section-down", true),
        new(KeyId.NavigatorSectionFirst, [AltShift(PageUp)], KeyScope.Of(WindowType.Navigator, PieceId.List), KeyEffect.Acts, "nav.section-first", true),
        new(KeyId.NavigatorSectionLast, [AltShift(PageDown)], KeyScope.Of(WindowType.Navigator, PieceId.List), KeyEffect.Acts, "nav.section-last", true),
        new(KeyId.NavigatorRename, [Plain(F2)], KeyScope.Of(WindowType.Navigator, PieceId.List), KeyEffect.Acts, "nav.rename", true),
        new(KeyId.NavigatorRefresh, [Plain(F5)], KeyScope.Of(WindowType.Navigator), KeyEffect.Reads, "nav.refresh", true),
        new(KeyId.NavigatorDelete, [Plain(Delete), Control(Delete)], KeyScope.Of(WindowType.Navigator, PieceId.List), KeyEffect.Acts, "nav.archive", true),
        new(KeyId.NavigatorUndo, [Control(Z)], KeyScope.Of(WindowType.Navigator, PieceId.List), KeyEffect.Acts, "nav.undo", true),
        new(KeyId.NavigatorDetails, [Plain(F8)], KeyScope.Of(WindowType.Navigator), KeyEffect.Reads, "all.details", true),

        // ---- Hotkey windows and editors ----
        new(KeyId.HotkeyHide, [Plain(Escape)], KeyScope.Of(WindowType.Hotkey), KeyEffect.Acts, "hot.hide", InPlaceOf: KeyId.FinderClose),
        new(KeyId.EditorTab, [Plain(Tab)], KeyScope.Of(WindowType.Editor, PieceId.SeveralLines), KeyEffect.Acts, InPlaceOf: KeyId.NextPiece),
        new(KeyId.EditorFullAlready, [Plain(F11)], KeyScope.Of(WindowType.Editor), KeyEffect.Nothing, InPlaceOf: KeyId.FullEditorOpen),

        // ---- Conversations ----
        new(KeyId.ConversationSend, [Plain(Enter)], KeyScope.Of(WindowType.Conversation, PieceId.SeveralLines), KeyEffect.Acts, "conv.send", InPlaceOf: KeyId.LinesNewLine),
        // Refused with the reason, then what waits opens; after the last answer the text stands as it was, and nothing is sent.
        new(KeyId.ConversationSendRefused, [Plain(Enter)], KeyScope.Of(WindowType.Conversation, PieceId.SeveralLines), KeyEffect.Reads, State: KeyState.AnAnswerWaits),
        new(KeyId.ConversationSendOpensWaiting, [Plain(Enter)], KeyScope.Of(WindowType.Conversation, PieceId.SeveralLines), KeyEffect.Moves, "all.go-waiting", State: KeyState.SendWasRefused),
        new(KeyId.ConversationNewLine, [Shift(Enter)], KeyScope.Of(WindowType.Conversation, PieceId.SeveralLines), KeyEffect.Acts, "conv.new-line", true),
        // It says which key interrupts, and never interrupts or empties the field (the maintainer, 2027-01-01).
        new(KeyId.ConversationFieldEscape, [Plain(Escape)], KeyScope.Of(WindowType.Conversation, PieceId.SeveralLines), KeyEffect.Reads),
        new(KeyId.ConversationToField, [Plain(Escape)], KeyScope.Of(WindowType.Conversation, PieceId.ReadOnlyText), KeyEffect.Moves, "conv.go-field"),
        new(KeyId.ConversationMarkAnywhere, [Control(K)], KeyScope.Of(WindowType.Conversation), KeyEffect.Acts, "conv.mark", true),
        new(KeyId.ConversationMark, [Plain(M)], KeyScope.Of(WindowType.Conversation, PieceId.ReadOnlyText), KeyEffect.Acts, "conv.mark", true),
        new(KeyId.ConversationExport, [Control(S)], KeyScope.Of(WindowType.Conversation), KeyEffect.Acts, "conv.export", true),
        new(KeyId.ConversationNextOwn, [Plain(Y)], KeyScope.Of(WindowType.Conversation, PieceId.ReadOnlyText), KeyEffect.Moves, "conv.jump-own", true),
        new(KeyId.ConversationPreviousOwn, [Shift(Y)], KeyScope.Of(WindowType.Conversation, PieceId.ReadOnlyText), KeyEffect.Moves, "conv.jump-own", true),
        new(KeyId.ConversationNextReply, [Plain(R)], KeyScope.Of(WindowType.Conversation, PieceId.ReadOnlyText), KeyEffect.Moves, "conv.jump-reply", true),
        new(KeyId.ConversationPreviousReply, [Shift(R)], KeyScope.Of(WindowType.Conversation, PieceId.ReadOnlyText), KeyEffect.Moves, "conv.jump-reply", true),
        new(KeyId.ConversationNextPiece, [Plain(C)], KeyScope.Of(WindowType.Conversation, PieceId.ReadOnlyText), KeyEffect.Moves, "conv.jump-piece", true),
        new(KeyId.ConversationPreviousPiece, [Shift(C)], KeyScope.Of(WindowType.Conversation, PieceId.ReadOnlyText), KeyEffect.Moves, "conv.jump-piece", true),
        new(KeyId.ConversationNextError, [Plain(E)], KeyScope.Of(WindowType.Conversation, PieceId.ReadOnlyText), KeyEffect.Moves, "conv.jump-error", true),
        new(KeyId.ConversationPreviousError, [Shift(E)], KeyScope.Of(WindowType.Conversation, PieceId.ReadOnlyText), KeyEffect.Moves, "conv.jump-error", true),
        new(KeyId.ConversationNextTool, [Plain(W)], KeyScope.Of(WindowType.Conversation, PieceId.ReadOnlyText), KeyEffect.Moves, "conv.jump-tool", true),
        new(KeyId.ConversationPreviousTool, [Shift(W)], KeyScope.Of(WindowType.Conversation, PieceId.ReadOnlyText), KeyEffect.Moves, "conv.jump-tool", true),
        new(KeyId.ConversationNextQuestion, [Plain(A)], KeyScope.Of(WindowType.Conversation, PieceId.ReadOnlyText), KeyEffect.Moves, "conv.jump-question", true),
        new(KeyId.ConversationPreviousQuestion, [Shift(A)], KeyScope.Of(WindowType.Conversation, PieceId.ReadOnlyText), KeyEffect.Moves, "conv.jump-question", true),
        new(KeyId.ConversationNextMark, [Plain(B)], KeyScope.Of(WindowType.Conversation, PieceId.ReadOnlyText), KeyEffect.Moves, "conv.jump-bookmark", true),
        new(KeyId.ConversationPreviousMark, [Shift(B)], KeyScope.Of(WindowType.Conversation, PieceId.ReadOnlyText), KeyEffect.Moves, "conv.jump-bookmark", true),
        new(KeyId.ConversationNextSystemLine, [Plain(S)], KeyScope.Of(WindowType.Conversation, PieceId.ReadOnlyText), KeyEffect.Moves, "conv.jump-system", true),
        new(KeyId.ConversationPreviousSystemLine, [Shift(S)], KeyScope.Of(WindowType.Conversation, PieceId.ReadOnlyText), KeyEffect.Moves, "conv.jump-system", true),
        new(KeyId.ConversationJumpBack, [Plain(Backspace)], KeyScope.Of(WindowType.Conversation, PieceId.ReadOnlyText), KeyEffect.Moves, "conv.jump-back", true),
        // The line, or what is selected, into the message as a quote.
        new(KeyId.ConversationQuote, [Plain(V)], KeyScope.Of(WindowType.Conversation, PieceId.ReadOnlyText), KeyEffect.Acts, "conv.quote", true),
        // Then the letter of a kind: all of that kind is read to the end, and the place in the text stays.
        new(KeyId.ConversationReadKind, [Plain(U)], KeyScope.Of(WindowType.Conversation, PieceId.ReadOnlyText), KeyEffect.Reads, "conv.read-kind", true),

        // ---- axAI, axTerminal and axHelp ----
        new(KeyId.ProgramInterrupt, [Control(I)], KeyScope.OfWindows(WindowId.AiChat, WindowId.TerminalMain), KeyEffect.Acts, "conv.interrupt", true),
        // In axAI a new conversation: the AI and the folder are chosen.
        new(KeyId.ProgramNew, [Control(N)], KeyScope.OfWindows(WindowId.AiChat, WindowId.TerminalMain), KeyEffect.Acts, "conv.new", true),
        // The heavier act has the heavier key, as the heavier reload of a web browser has.
        new(KeyId.ProgramRestart, [ControlShift(R)], KeyScope.OfWindows(WindowId.AiChat, WindowId.TerminalMain), KeyEffect.Acts, "conv.restart", true),
        // Every looping sound, the working music and the chords of background work alike, from anywhere in the window; the new
        // state is said. Control+M is Move in every window (the maintainer, 2027-01-01).
        new(KeyId.ProgramMusic, [Control(U)], KeyScope.OfWindows(WindowId.AiChat, WindowId.TerminalMain), KeyEffect.Acts, "bundle.looping-sounds", true),
        // Refused, since there is nothing to move: let through, Windows' edit control would make a line break of it. Every field
        // of several lines takes the key so, where its window has no command on it (the assistant's).
        new(KeyId.ProgramFieldMovesNothing, [Control(M)], KeyScope.OfWindows([WindowId.AiChat, WindowId.TerminalMain], PieceId.SeveralLines), KeyEffect.Nothing),
        // Every window but the navigators, which have it above, and the form.
        new(KeyId.WindowDetails, [Plain(F8)],
            KeyScope.OfWindows(
                WindowId.AiChat, WindowId.TerminalMain, WindowId.HelpAsk, WindowId.EditEditor, WindowId.ReadViewer,
                WindowId.AiPick, WindowId.ClipboardSearch, WindowId.FilePick, WindowId.HelpPick, WindowId.ListPick, WindowId.OpenSearch, WindowId.OpenWindows, WindowId.VaultPut, WindowId.WorkflowSearch),
            KeyEffect.Reads, "all.details", true),
        new(KeyId.AiNextMode, [Control(P)], KeyScope.Of(WindowId.AiChat), KeyEffect.Acts, "ai.mode-next", true),

        // While a command runs Enter sends the line to its program, as any line is sent: there is no key of that state.
        new(KeyId.TerminalRecent, [Alt(Down)], KeyScope.Of(WindowId.TerminalMain, PieceId.SeveralLines), KeyEffect.Acts, "terminal.recent", true),
        // The history, in the field alone: in the full editor the two keys go by line, since the history would replace the text.
        new(KeyId.TerminalOlder, [Control(Up)], KeyScope.Of(WindowId.TerminalMain, PieceId.SeveralLines), KeyEffect.Acts, "terminal.older", true, InPlaceOf: KeyId.TextByLine),
        new(KeyId.TerminalNewer, [Control(Down)], KeyScope.Of(WindowId.TerminalMain, PieceId.SeveralLines), KeyEffect.Acts, "terminal.newer", true, InPlaceOf: KeyId.TextByLine),
        // In the field and the conversation alone, so never in a dialog over them: in a grave alert the same chord denies, and
        // the user changes it nowhere.
        new(KeyId.TerminalSendEscape, [Shift(Escape)], KeyScope.Of(WindowId.TerminalMain, PieceId.SeveralLines, PieceId.ReadOnlyText), KeyEffect.Acts, "terminal.send-escape"),
        new(KeyId.TerminalClear, [ControlShift(Delete)], KeyScope.Of(WindowId.TerminalMain), KeyEffect.Acts, "terminal.clear", true),
        new(KeyId.HelpHide, [Plain(Escape)], KeyScope.Of(WindowId.HelpAsk, PieceId.SeveralLines), KeyEffect.Acts, "hot.hide", InPlaceOf: KeyId.ConversationFieldEscape),
        // The page of axKit's guides the answer comes from.
        new(KeyId.HelpOpenPage, [Control(O)], KeyScope.Of(WindowId.HelpAsk), KeyEffect.Acts, "help.open-page", true),

        // ---- axEdit and axRead ----
        new(KeyId.EditNextObject, [Control(J)], KeyScope.Of(WindowId.EditEditor), KeyEffect.Moves, "edit.jump-object", true),
        new(KeyId.EditPreviousObject, [ControlShift(J)], KeyScope.Of(WindowId.EditEditor), KeyEffect.Moves, "edit.jump-object", true),
        new(KeyId.EditNextError, [Control(E)], KeyScope.Of(WindowId.EditEditor), KeyEffect.Moves, "edit.jump-error", true),
        new(KeyId.EditPreviousError, [ControlShift(E)], KeyScope.Of(WindowId.EditEditor), KeyEffect.Moves, "edit.jump-error", true),
        new(KeyId.EditAdd, [Control(Enter)], KeyScope.Of(WindowId.EditEditor), KeyEffect.Acts, "edit.add"),
        new(KeyId.EditValues, [Control(D)], KeyScope.Of(WindowId.EditEditor), KeyEffect.Acts, "edit.values", true),
        new(KeyId.EditMoveUp, [Alt(Up)], KeyScope.Of(WindowId.EditEditor), KeyEffect.Acts, "edit.move-up", true),
        new(KeyId.EditMoveDown, [Alt(Down)], KeyScope.Of(WindowId.EditEditor), KeyEffect.Acts, "edit.move-down", true),
        new(KeyId.EditMoveTop, [Alt(PageUp)], KeyScope.Of(WindowId.EditEditor), KeyEffect.Acts, "edit.move-top", true),
        new(KeyId.EditMoveBottom, [Alt(PageDown)], KeyScope.Of(WindowId.EditEditor), KeyEffect.Acts, "edit.move-bottom", true),
        new(KeyId.EditMoveIn, [Alt(Right)], KeyScope.Of(WindowId.EditEditor), KeyEffect.Acts, "edit.move-in", true),
        new(KeyId.EditMoveOut, [Alt(Left)], KeyScope.Of(WindowId.EditEditor), KeyEffect.Acts, "edit.move-out", true),
        new(KeyId.EditParentUp, [AltShift(Up)], KeyScope.Of(WindowId.EditEditor), KeyEffect.Acts, "edit.parent-up", true),
        new(KeyId.EditParentDown, [AltShift(Down)], KeyScope.Of(WindowId.EditEditor), KeyEffect.Acts, "edit.parent-down", true),
        new(KeyId.EditParentIn, [AltShift(Right)], KeyScope.Of(WindowId.EditEditor), KeyEffect.Acts, "edit.parent-in", true),
        new(KeyId.EditParentOut, [AltShift(Left)], KeyScope.Of(WindowId.EditEditor), KeyEffect.Acts, "edit.parent-out", true),
        new(KeyId.EditParentFirst, [AltShift(PageUp)], KeyScope.Of(WindowId.EditEditor), KeyEffect.Acts, "edit.parent-first", true),
        new(KeyId.EditParentLast, [AltShift(PageDown)], KeyScope.Of(WindowId.EditEditor), KeyEffect.Acts, "edit.parent-last", true),
        new(KeyId.EditSave, [Control(S)], KeyScope.Of(WindowId.EditEditor), KeyEffect.Acts, "edit.save", true),
        new(KeyId.EditSaveAs, [ControlShift(S)], KeyScope.Of(WindowId.EditEditor), KeyEffect.Acts, "edit.save-as", true),
        // A file of the type in hand; with a text file, or none, Markdown.
        new(KeyId.EditNew, [Control(N)], KeyScope.Of(WindowId.EditEditor), KeyEffect.Acts, "edit.new", true),
        new(KeyId.EditOpen, [Control(O)], KeyScope.Of(WindowId.EditEditor), KeyEffect.Acts, "edit.open", true),
        new(KeyId.EditRedoSecond, [ControlShift(Z)], KeyScope.Of(WindowId.EditEditor), KeyEffect.Acts, "text.redo", true),
        new(KeyId.EditBold, [Control(B)], KeyScope.Of(WindowId.EditEditor), KeyEffect.Acts, "edit.bold", true),
        new(KeyId.EditFormatJson, [Control(R)], KeyScope.Of(WindowId.EditEditor), KeyEffect.Acts, "edit.format-json", true),
        // When the file was last saved, and when it was opened; in axRead, when this copy of it was read.
        new(KeyId.DocumentSaved, [Plain(F6)], KeyScope.OfWindows(WindowId.EditEditor, WindowId.ReadViewer), KeyEffect.Reads, "text.when-saved", true, InPlaceOf: KeyId.NoDocument),
        new(KeyId.DocumentOpened, [Shift(F6)], KeyScope.OfWindows(WindowId.EditEditor, WindowId.ReadViewer), KeyEffect.Reads, "text.when-opened", true, InPlaceOf: KeyId.NoDocument),
        new(KeyId.ReadEdit, [Control(E)], KeyScope.Of(WindowId.ReadViewer), KeyEffect.Acts, "read.edit", true),
        new(KeyId.ReadOpen, [Control(O)], KeyScope.Of(WindowId.ReadViewer), KeyEffect.Acts, "read.open", true),
        new(KeyId.ReadReload, [Plain(F5)], KeyScope.Of(WindowId.ReadViewer), KeyEffect.Reads, "read.reload", true),
        new(KeyId.ReadClipboardPicture, [ControlShift(V)], KeyScope.Of(WindowId.ReadViewer), KeyEffect.Acts, "read.clipboard-picture", true),

        // ---- axFile; the keys of a row and of what plays are the list's, and the address field keeps Windows' own ----
        new(KeyId.FileRead, [Shift(Enter)], KeyScope.Of(WindowId.FileFolder, PieceId.List), KeyEffect.Acts, "file.read", true),
        new(KeyId.FileReadSecond, [Control(Enter)], KeyScope.Of(WindowId.FileFolder, PieceId.List), KeyEffect.Acts, "file.read"),
        new(KeyId.FileProperties, [Alt(Enter)], KeyScope.Of(WindowId.FileFolder, PieceId.List), KeyEffect.Acts, "file.properties", true),
        new(KeyId.FileCopy, [Control(C)], KeyScope.Of(WindowId.FileFolder, PieceId.List), KeyEffect.Acts, "file.copy", true),
        new(KeyId.FileCut, [Control(X)], KeyScope.Of(WindowId.FileFolder, PieceId.List), KeyEffect.Acts, "file.cut", true),
        new(KeyId.FilePaste, [Control(V)], KeyScope.Of(WindowId.FileFolder, PieceId.List), KeyEffect.Acts, "file.paste", true),
        new(KeyId.FileCopyPath, [ControlShift(C)], KeyScope.Of(WindowId.FileFolder, PieceId.List), KeyEffect.Acts, "file.copy-path", true),
        // File Explorer's own key for it, and so no reverse of Control+N.
        new(KeyId.FileNewFolder, [ControlShift(N)], KeyScope.Of(WindowId.FileFolder), KeyEffect.Acts, "file.new-folder", true),
        // No command makes a text file, and the one that makes a JSON file has no key.
        new(KeyId.FileNewMarkdown, [Control(T)], KeyScope.Of(WindowId.FileFolder), KeyEffect.Acts, "file.new-markdown", true),
        new(KeyId.FileNewWindow, [Control(N)], KeyScope.Of(WindowId.FileFolder), KeyEffect.Acts, "file.new-window", true),
        // Alt+D is Windows' key for an address field. It holds only while no menu of the bar has D for its letter.
        new(KeyId.FileGoTo, [Alt(D), Control(O)], KeyScope.Of(WindowId.FileFolder), KeyEffect.Moves, "file.go-to", true),
        // Into the folder of the path in it, on its first item, as Enter on that folder in the list. In a small box over
        // the window, Find or a new name, the box's own Enter is heard and this one is not (KeyScope.IsHeardAt).
        new(KeyId.FileAddressOpen, [Plain(Enter)], KeyScope.Of(WindowId.FileFolder, PieceId.OneLineField), KeyEffect.Acts, "nav.open"),
        new(KeyId.FileBookmarks, [Control(B)], KeyScope.Of(WindowId.FileFolder), KeyEffect.Moves, "file.bookmarks", true),
        new(KeyId.FileBookmark, [Control(Space)], KeyScope.Of(WindowId.FileFolder, PieceId.List), KeyEffect.Acts, "file.bookmark", true),
        // The bookmark of the place the field's text names, never of the row the list is on.
        new(KeyId.FileAddressBookmark, [Control(Space)], KeyScope.Of(WindowId.FileFolder, PieceId.OneLineField), KeyEffect.Acts, "file.bookmark-address", true),
        // In the list of bookmarks, the keys every list moves a row with (these two rows the assistant's).
        new(KeyId.FileBookmarkUp, [Alt(Up)], KeyScope.Of(WindowId.FilePick), KeyEffect.Acts, "nav.move-up", true),
        new(KeyId.FileBookmarkDown, [Alt(Down)], KeyScope.Of(WindowId.FilePick), KeyEffect.Acts, "nav.move-down", true),
        new(KeyId.FileDelete, [Plain(Delete), Control(Delete)], KeyScope.Of(WindowId.FileFolder, PieceId.List), KeyEffect.Acts, "file.delete", true, InPlaceOf: KeyId.NavigatorDelete),
        new(KeyId.FilePlayPause, [Control(P)], KeyScope.Of(WindowId.FileFolder, PieceId.List), KeyEffect.Acts, "file.play-pause", true),
        // Forward and back by fifteen seconds.
        new(KeyId.FilePlayForward, [Control(Right)], KeyScope.Of(WindowId.FileFolder, PieceId.List), KeyEffect.Acts, "file.play-forward", true),
        new(KeyId.FilePlayBack, [Control(Left)], KeyScope.Of(WindowId.FileFolder, PieceId.List), KeyEffect.Acts, "file.play-back", true),
        new(KeyId.FilePlayNext, [ControlShift(Right)], KeyScope.Of(WindowId.FileFolder, PieceId.List), KeyEffect.Acts, "file.play-next", true),
        new(KeyId.FilePlayPrevious, [ControlShift(Left)], KeyScope.Of(WindowId.FileFolder, PieceId.List), KeyEffect.Acts, "file.play-previous", true),
        new(KeyId.FilePlayFaster, [Control(U)], KeyScope.Of(WindowId.FileFolder, PieceId.List), KeyEffect.Acts, "file.play-faster", true),
        new(KeyId.FilePlaySlower, [ControlShift(U)], KeyScope.Of(WindowId.FileFolder, PieceId.List), KeyEffect.Acts, "file.play-slower", true),

        // ---- axList, and what it shares with other apps ----
        // Where the user is: a list among the lists, a section in a list; a database among the databases, a group in one.
        // axFile's folder has the same key.
        new(KeyId.ContainerNew, [ControlShift(N)], KeyScope.OfWindows(WindowId.ListLists, WindowId.VaultMain), KeyEffect.Acts, "nav.new-container", true),

        // axVault's is the maintainer's; the same key in the other four is the assistant's. It wins over the jump to a
        // list, in the full editor too.
        new(KeyId.DatabaseLock, [Control(L)], KeyScope.OfWindows(WindowId.AiChat, WindowId.ListLists, WindowId.SettingsMain, WindowId.VaultMain, WindowId.WorkflowMain), KeyEffect.Acts, "db.lock", true, InPlaceOf: KeyId.EditorNextList),
        // To another section; in axFile to a folder, chosen in the folder picker. Control+M means this and nothing else, in
        // every window (the maintainer, 2027-01-01).
        new(KeyId.RowsMoveTo, [Control(M)], KeyScope.OfWindows([WindowId.FileFolder, WindowId.ListLists, WindowId.VaultMain], PieceId.List), KeyEffect.Acts, "nav.move-to", true),
        new(KeyId.RowShowInAxFile, [Control(E)], KeyScope.OfWindows(WindowId.ListLists, WindowId.OpenSearch, WindowId.SettingsMain, WindowId.VaultMain), KeyEffect.Acts, "all.show-in-axfile", true),
        new(KeyId.ListMoveToOther, [ControlShift(M)], KeyScope.Of(WindowId.ListLists), KeyEffect.Acts, "nav.move-to-other", true),
        new(KeyId.ListNewItem, [Control(N)], KeyScope.Of(WindowId.ListLists), KeyEffect.Acts, "list.new-item", true),
        new(KeyId.ListNewFromTemplate, [ControlShift(T)], KeyScope.Of(WindowId.ListLists), KeyEffect.Acts, "db.new", true),
        new(KeyId.ListDone, [Control(Enter)], KeyScope.Of(WindowId.ListLists), KeyEffect.Acts, "list.done"),
        // A list has nine actions of its own; with Shift the same number runs the reverse of that action, and never a tenth
        // (the maintainer, 2027-01-01).
        new(KeyId.ListActions,
            [Control(Digit1), Control(Digit2), Control(Digit3), Control(Digit4), Control(Digit5), Control(Digit6), Control(Digit7), Control(Digit8), Control(Digit9)],
            KeyScope.Of(WindowId.ListLists), KeyEffect.Acts, "list.action", true),
        new(KeyId.ListActionsReversed,
            [
                ControlShift(Digit1), ControlShift(Digit2), ControlShift(Digit3), ControlShift(Digit4), ControlShift(Digit5), ControlShift(Digit6), ControlShift(Digit7), ControlShift(Digit8), ControlShift(Digit9),
            ],
            KeyScope.Of(WindowId.ListLists), KeyEffect.Acts, "list.action-reversed", true),
        new(KeyId.ListReviewDue, [Control(D)], KeyScope.Of(WindowId.ListLists), KeyEffect.Acts, "list.review-due", true),
        new(KeyId.ListHideDone, [Control(H)], KeyScope.Of(WindowId.ListLists), KeyEffect.Acts, "list.hide-done", true),
        new(KeyId.FindInAll, [ControlShift(F)], KeyScope.OfWindows(WindowId.ListLists, WindowId.VaultMain), KeyEffect.Moves, "nav.find-in-all", true),

        // ---- The search windows, axOpen and axClipboard. In each of them Enter does the normal thing, Shift+Enter the
        // special one with the selected text, Control+N makes something new from it and Control+C only copies; where
        // nothing fits, the window says so. ----
        new(KeyId.SearchNextPlace, [Plain(Tab)], KeyScope.OfWindows([.. WindowTable.SearchRound]), KeyEffect.Moves, InPlaceOf: KeyId.NextPiece),
        new(KeyId.SearchPreviousPlace, [Shift(Tab)], KeyScope.OfWindows([.. WindowTable.SearchRound]), KeyEffect.Moves, InPlaceOf: KeyId.PreviousPiece),
        // What the row the list is on says; axVault's and axClipboard's have their own.
        new(KeyId.SearchCopy, [Control(C)], KeyScope.OfWindows([.. WindowTable.SearchRound]), KeyEffect.Acts, "search.copy", true, InPlaceOf: KeyId.FieldEditing),
        new(KeyId.SearchNothingToPass, [Shift(Enter)], KeyScope.OfWindows(WindowId.OpenSearch, WindowId.FilePick, WindowId.OpenWindows, WindowId.ClipboardSearch), KeyEffect.Reads),
        new(KeyId.SearchNothingNew, [Control(N)], KeyScope.OfWindows(WindowId.OpenSearch, WindowId.FilePick, WindowId.OpenWindows, WindowId.ClipboardSearch, WindowId.WorkflowSearch), KeyEffect.Reads),
        // By Tab from axOpen nothing new is made in the three either, and that is said.
        new(KeyId.SearchNothingNewInTheRound, [Control(N)], KeyScope.OfWindows(WindowId.ListPick, WindowId.AiPick, WindowId.WorkflowSearch), KeyEffect.Reads, State: KeyState.InTheRound),
        // The selected text becomes an item of the list.
        new(KeyId.ListPickAdd, [Shift(Enter)], KeyScope.Of(WindowId.ListPick), KeyEffect.Acts, "list.pick-add", true),
        // The form of a new item, the selected text in it (WindowId.ListQuickAdd).
        new(KeyId.ListPickNew, [Control(N)], KeyScope.Of(WindowId.ListPick), KeyEffect.Acts, "list.quick-add", true),
        // Opens the conversation with the selected text quoted in its message field; nothing is sent.
        new(KeyId.AiPickPassOn, [Shift(Enter)], KeyScope.Of(WindowId.AiPick), KeyEffect.Acts, "ai.pick-pass-on", true),
        // A new conversation, the selected text in its message field; nothing is sent.
        new(KeyId.AiPickNew, [Control(N)], KeyScope.Of(WindowId.AiPick), KeyEffect.Acts, "ai.pick-new", true),
        new(KeyId.OpenStart, [Plain(Enter)], KeyScope.Of(WindowId.OpenSearch), KeyEffect.Acts, "open.start", InPlaceOf: KeyId.FinderTake),
        new(KeyId.OpenAsAdministrator, [ControlShift(Enter)], KeyScope.Of(WindowId.OpenSearch), KeyEffect.Acts, "open.as-admin", true),
        new(KeyId.OpenRefresh, [Plain(F5)], KeyScope.Of(WindowId.OpenSearch), KeyEffect.Reads, "open.refresh", true),
        new(KeyId.ClipboardPaste, [Plain(Enter)], KeyScope.Of(WindowId.ClipboardSearch), KeyEffect.Acts, "clipboard.paste", InPlaceOf: KeyId.FinderTake),
        new(KeyId.ClipboardCopy, [Control(C)], KeyScope.Of(WindowId.ClipboardSearch), KeyEffect.Acts, "clipboard.copy", true, InPlaceOf: KeyId.FieldEditing),
        new(KeyId.ClipboardRemove, [Control(Delete)], KeyScope.Of(WindowId.ClipboardSearch), KeyEffect.Acts, "clipboard.remove", true, InPlaceOf: KeyId.FinderDelete),
        new(KeyId.ClipboardClear, [ControlShift(Delete)], KeyScope.Of(WindowId.ClipboardSearch), KeyEffect.Acts, "clipboard.clear", true),
        new(KeyId.ClipboardPause, [Control(P)], KeyScope.Of(WindowId.ClipboardSearch), KeyEffect.Acts, "clipboard.pause", true),
        new(KeyId.ClipboardUndo, [Control(Z)], KeyScope.Of(WindowId.ClipboardSearch), KeyEffect.Acts, "nav.undo", true, InPlaceOf: KeyId.FieldEditing),

        // ---- axVault; no key and no command of it puts a password on the clipboard ----
        new(KeyId.VaultNewEntry, [Control(N)], KeyScope.Of(WindowId.VaultMain), KeyEffect.Acts, "vault.new-entry", true),
        // A template's text, or an entry's user name.
        new(KeyId.VaultCopy, [Control(C)], KeyScope.Of(WindowId.VaultMain), KeyEffect.Acts, "vault.copy", true),
        new(KeyId.VaultCopyUserName, [Control(B)], KeyScope.Of(WindowId.VaultMain), KeyEffect.Acts, "vault.copy-user-name", true),
        new(KeyId.VaultOpenAddress, [Control(U)], KeyScope.Of(WindowId.VaultMain), KeyEffect.Acts, "vault.open-url", true),
        new(KeyId.VaultOpenDatabase, [Control(O)], KeyScope.Of(WindowId.VaultMain), KeyEffect.Acts, "db.add-elsewhere", true),
        new(KeyId.VaultPutIn, [Plain(Enter)], KeyScope.Of(WindowId.VaultPut), KeyEffect.Acts, "vault.put-in", InPlaceOf: KeyId.FinderTake),
        // A template or a user name; on a login it is never the password.
        new(KeyId.VaultPutCopy, [Control(C)], KeyScope.Of(WindowId.VaultPut), KeyEffect.Acts, "vault.put-copy", true, InPlaceOf: KeyId.FieldEditing),
        // The template around the selected text, which is passed on to it.
        new(KeyId.VaultPutAround, [Shift(Enter)], KeyScope.Of(WindowId.VaultPut), KeyEffect.Acts, "vault.put-around", true),
        // A new template from the selected text, made here alone: axHelp's list has no row for it.
        new(KeyId.VaultPutNew, [Control(N)], KeyScope.Of(WindowId.VaultPut), KeyEffect.Acts, "vault.put-new", true),
        // Set straight into the password field the user came from; where that fails it is said, and nothing else is tried.
        new(KeyId.VaultPutPassword, [ControlShift(Enter)], KeyScope.Of(WindowId.VaultPut), KeyEffect.Acts, "vault.put-password", true),

        // ---- axWorkflow, axSettings, axInbox and axUtilities ----
        new(KeyId.WorkflowNew, [Control(N)], KeyScope.Of(WindowId.WorkflowMain), KeyEffect.Acts, "workflow.new", true),
        new(KeyId.WorkflowRun, [Control(R)], KeyScope.Of(WindowId.WorkflowMain), KeyEffect.Acts, "workflow.run", true),
        new(KeyId.WorkflowRunSecond, [Control(Enter)], KeyScope.Of(WindowId.WorkflowMain), KeyEffect.Acts, "workflow.run"),
        // It says what the workflow does, then runs it. The rows here and by Tab from axOpen are the same window's, so the
        // cases of WorkflowTextTable (the maintainer, 2027-01-01) hold in both.
        new(KeyId.WorkflowSearchRun, [Plain(Enter)], KeyScope.Of(WindowId.WorkflowSearch), KeyEffect.Acts, "workflow.run", InPlaceOf: KeyId.FinderTake),
        // Nothing runs: it says that the workflow uses the selected text, and names the key below as it stands in this table.
        new(KeyId.WorkflowSearchSaysToPassOn, [Plain(Enter)], KeyScope.Of(WindowId.WorkflowSearch), KeyEffect.Reads, State: KeyState.SelectionTheWorkflowUses),
        new(KeyId.WorkflowSearchRunWith, [Shift(Enter)], KeyScope.Of(WindowId.WorkflowSearch), KeyEffect.Acts, "workflow.run-with", true),
        // A field for the text opens, and the workflow runs with what the user typed.
        new(KeyId.WorkflowSearchAsksForTheText, [Shift(Enter)], KeyScope.Of(WindowId.WorkflowSearch), KeyEffect.Acts, "workflow.run-with", true, KeyState.NothingSelectedToPass),
        new(KeyId.WorkflowSearchTakesNoText, [Shift(Enter)], KeyScope.Of(WindowId.WorkflowSearch), KeyEffect.Reads, State: KeyState.WorkflowTakesNoText),
        new(KeyId.SettingsEndProcess, [Plain(Delete), Control(Delete)], KeyScope.Of(WindowId.SettingsMain), KeyEffect.Acts, "settings.end-process", true, InPlaceOf: KeyId.NavigatorDelete),
        new(KeyId.SettingsEndProcessSecond, [Control(Enter)], KeyScope.Of(WindowId.SettingsMain), KeyEffect.Acts, "settings.end-process"),
        new(KeyId.SettingsCopyLine, [Control(C)], KeyScope.Of(WindowId.SettingsMain), KeyEffect.Acts, "settings.copy-line", true),
        // No at once, and the row says so.
        new(KeyId.InboxDeny, [Plain(Delete), Control(Delete)], KeyScope.Of(WindowId.InboxList, PieceId.List), KeyEffect.Acts, "inbox.deny", true, InPlaceOf: KeyId.NavigatorDelete),
        new(KeyId.UtilitiesCopyAnswer, [Control(C)], KeyScope.Of(WindowId.UtilitiesMain, PieceId.List), KeyEffect.Acts, "utilities.copy-answer", true),
    ];

    /// <summary>
    /// The chords the user's own file never changes, since safety or finding the way out rests on them
    /// (docs/axKit/pieces.md, "The keys can be changed by the user"). The gestures of a grave alert are the last of them,
    /// <see cref="KeyId.QueueGraveAnswer"/> and <see cref="KeyId.QueueGraveDeny"/>.
    /// </summary>
    public static readonly IReadOnlyList<Chord> NeverTheUsers =
    [
        Plain(Enter), Control(Enter), Plain(Escape), Plain(Tab), Plain(F1), Plain(F12), Alt(F1), AltShift(F1), Alt(F4),
        Shift(Enter).Pressed(2), Plain(Enter).Pressed(4), Plain(Escape).Pressed(2), Shift(Escape),
    ];

    /// <summary>The row of a key.</summary>
    public static KeyRow Of(KeyId id) => Rows.Single(row => row.Id == id);

    /// <summary>The table as a page of Markdown.</summary>
    public static string Page() => TablePage.Of(
        "The keys of release 6",
        ["Key", "Heard in", "State", "Meaning", "Command", "Effect", "The user may change it", "In place of"],
        Rows.Select(row => (IReadOnlyList<string>)
        [
            string.Join(", ", row.Chords.Select(chord => chord.Words)),
            row.Scope.Words,
            TablePage.Words(row.State),
            TablePage.Words(row.Id),
            row.Command ?? "the piece's own",
            TablePage.Words(row.Effect),
            row.UserMayChange ? "yes" : "no",
            row.InPlaceOf is { } other ? TablePage.Words(other) : "-",
        ]));
}
