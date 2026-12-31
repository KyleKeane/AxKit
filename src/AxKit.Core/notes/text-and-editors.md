# AxKit.Core notes: Text and the editors

- `TypedLineBreak` (AX-7.8): whether a key put a line break into a field, from the text and selection as
  the key went down and the text and caret after it (the selection replaced by a line break, an indent after it
  allowed, the caret after that), and `Said`, "new line"; `AxKit.Forms/AxKitTextBox` asks it. The setting is the theme
  file's `display.sayNewLine` (`Theme.SayNewLine`, `SetSayNewLine`, TH-6.5); the heading sound's switch beside it is `display.headingSound` (`Theme.HeadingSound`, `SetHeadingSound`, TH-6.6), and the switch of the sounds of what opens `display.openingSounds` (`Theme.OpeningSounds`, `SetOpeningSounds`, TH-6.7, bundle AX-7.11), and the switch of the sound of a window opening `display.windowSound` (`Theme.WindowSound`, `SetWindowSound`, `WindowSoundOn` for a start before any window, TH-6.8, bundle AX-7.11a). Tested in `TypedLineBreakTests`.
- `TextModes` (AX-8.13): the words of the mode key ("Edit mode", "Navigation mode", "Read only: there is no edit mode here", the menu refusal "Navigation mode: press Ctrl+Space to edit", the status part and the key test's words) and the rule of navigation mode by virtual key code and modifiers (`InNavigation`: `Refused` for what types or deletes, pastes, cuts, undoes or sends; `Passes` for moves, copy and every other command), with `CharacterAllowed` for the control's own guard. `AxKit.Forms/AxKitTextBox` and the window base apply it. Tested in `TextModesTests`.
- `TextEdge` (AX-8.6, 2026-12-22): whether a key meets the edge of a text of several lines, by virtual key code, modifiers, selection, the caret's row and the row count (`Meets`: plain Up on the first row, plain Down on the last, nothing selected); `AxKit.Forms/AxKitTextBox` asks it and plays the edge sound when the control then moved nothing. Tested in `TextEdgeTests`.
- `RowCaret` with `CaretPut` (AX-8.9, axChatCloud FR-3.3, 2026-12-22): what last put a text's caret where it is (the control's own key, the same at a wrapped row's end, or a selection message) and what follows: `AfterOwnMove` after a key, a character or a click (unchanged when nothing moved), `SettlesBefore` (Up, Down, Home or End, no Ctrl or Alt, nothing selected, a selection message's caret on a wrapped row's first position: to its row's start first), `KeepsRowEnd` (an update keeps the end of the row above only where the user's key left the caret) and `Placed` (after `PlaceCaret`). Pure, by virtual key code, no time; `AxKit.Forms/AxKitTextBox` keeps the value. Tested in `RowCaretTests`.
- `CopySaid` (AX-7.3d; the maintainer's choice of 2026-12-17): the line said after the user's own Copy or Cut of
  selected text, `Line(word, text, sensitive)`: the word (`Copied`, `Cut`), the first `FirstWords` (four) words of the
  text, the runs between white space, joined by single spaces and at most `MostCharacters` (60) characters together,
  cut there when longer, then ", and n more words" for the words after the first four, then a full stop; "Copied: no
  words." (`NoWords`) for a text of white space alone, and the bare "Copied." in a sensitive app. The sensitive
  argument has no default. `AxKit.Forms/AxKitTextBox`, `TranscriptView` and the viewer's Details list ask it; the
  line is never recorded with its words (the window base records the word alone). Tested in `CopySaidTests`.
- `TextUnits` (AX-8.19): the two units of a text field,
  defined once. The logical line is everything between two line breaks (`\r\n` or a lone `\n`; a last line without
  one is a line); the paragraph is a run of lines with text up to a blank line, empty or of spaces only, and in a text
  with no blank line between two lines with text (`HasBlankLineBetween`; blank lines before the first text or after
  the last part nothing) each line is one. Where each key goes: `NextLine`, `PreviousLine` (Ctrl+Down, Ctrl+Up),
  `NextParagraph`, `PreviousParagraph` (Ctrl+Shift+Down, Ctrl+Shift+Up), `ParagraphStart`, `ParagraphEnd` (Ctrl+Page
  Up, Ctrl+Page Down, null on a blank line with no text that way), `NewLine` with `NewLinePlace` (Alt+Enter,
  Alt+Shift+Enter: the place and whether a line break goes in), and their words (`NewLineWords`, `LineWords`,
  `OneLineField`, `ReadOnlyText`). For `AxKit.Forms.EditKeys`. Tested in `TextUnitsTests`.
- `NoWrapView` (AX-8.9): the view of a text with word wrap off, one character at a time: `Scroll`, the
  steps to scroll from where the edit control left the view to where the caret stands just inside the edge it
  passed, or the view as it was, and past the left edge near the line's start the view from the start;
  `Unit`, the EDIT control's own step as Windows works it out from the font (`(cx/26+1)/2` over `Letters`, a to z and
  A to Z, for a proportional font; the average width for a fixed one; Segoe UI 9 is 7 there and 6 by
  `tmAveCharWidth`, which would leave the caret out of sight); `Outside`, where the caret
  stands to the view; `Room`, for the window checks, -1 for a caret outside. For `AxKit.Forms.EditKeys.KeepView`,
  which measures the view again after its scroll and steps once more while the caret is outside. Tested in
  `NoWrapViewTests`; the reviewer's probe confirmed the formula on eleven fonts (2026-11-30).
- `TextLines` (docs/axDown/SPEC.md AD-6.4, AD-3.6): the caret's line and column in an edit control's text,
  and the index of a line and column put back, clamped to the line and never between a CR and its LF.
- `MarkdownBlocks` with `BlockLine` and `LineCode` (docs/axDown/SPEC.md AD-12.7 and section 9):
  the one reading of a Markdown text's block structure by columns that the outline and the moves share, so that a
  tab or a fence is read one way everywhere. `Read` gives each
  logical line the list items it is inside (`Items`, a tab to the next multiple of 4, an item's content column after
  one to four blanks, or the marker and one when five or more follow), the item it opens, whether it is a fence line,
  a fenced line or indented code with the column where its code starts (`Code`, `CodeStart`; a fence up to three
  columns past its item's words or on the item's own line, closed by as long a run of its character, an unclosed one
  ending with its item; indented code four columns past the words, never inside a paragraph), the front matter and
  comments (`Hidden`, and `FrontMatter` for the front matter's lines; a comment under an item ends with it; an item
  with no words and a blank line after it holds nothing more), and the block numbers the line moves
  keep together (`Fenced` for a line move's fence rule, `Block` and `BlockName` for Alt+Page's; the blank lines after
  an indented code block's last line are not of it, CommonMark's rule); a
  paragraph continues lazily, a block start only less than four columns past the words of the last item it reaches
  ending it. A thematic break is no item and ends a paragraph; a setext heading's
  underline carries `Setext` (its level) and `SetextFrom` (its first line of words); in a paragraph of its own
  container only a bullet or "1." with words starts an item. `SiblingAbove` is the level rule of the moves and
  the lists. Not read: block quotes as containers and other HTML blocks. Tested in `MarkdownBlocksTests`, and
  through the outline's and the moves' tests.
- `MarkdownOutline` (docs/axDown/SPEC.md §9): the elements of a Markdown text for navigation keys,
  outside code, a leading front matter block and HTML comments (`BlockLine.Raw` of `MarkdownBlocks`): headings with a level filter (a # line inside a list item is the item's; setext headings
  are headings, at their first line of words, `Heading.Underline` where the underline starts), links, list items and lists (a list: the first level's items of one marker kind with nothing of the
  text's own between them), block quotes and tables,
  each with `Next…` and `Previous…` from a caret position returning an `Element` with `Start` and `Spoken`; block
  kinds by line, links by position; `HeadingLineAt`, the caret's line when it is a heading, for the heading sound (AX-7.9);
  the paragraph as a kind (`NextParagraph`, `PreviousParagraph`, `TextUnits`' paragraph, for Ctrl+P).
  `ListItem.Content` is CommonMark's content column; `Headings` also takes a text already read (`BlockLine`s), so that a move reads its text once; `Extensions` and `IsMarkdownFile`, the
  Markdown file kinds, decide where the editors give the heading keys their meaning and axDown's file types.
- `MarkdownSections` with `TextPlace` (docs/axDown/SPEC.md AD-2.3b): a heading's section, the
  heading and everything under it up to the next heading of the same or a higher level (headings `MarkdownOutline`'s,
  so none in a fence, a front matter block or a comment); `Lines`, the text's logical lines with their line breaks, which stay in place when lines move;
  `SectionStart` and `SectionEnd`, the places of Ctrl+Page Up and Down (`SectionEnd` never goes back). Tested in `MarkdownSectionsTests`.
- `MarkdownMove` (AD-12.7): axDown's moves, each a pure function to one `MarkdownChange`: `LineUp`,
  `LineDown` (the line or the selection's lines, the selection kept through `MarkdownChange.Selected`; never out of a
  fenced block, `LeavesCode`), `LineToEdge` (the top or bottom of the part under its heading, or of the code block),
  `Section` and `SectionToEdge` (among the sections of its level under the same parent; each section's trailing blank
  lines stay put), `ListDepth` (the item and the lines `MarkdownBlocks` puts inside it, to the item above's content
  column or the parent's indent, its levels, its items and its code the outline's own reading; a
  renumbered first child; `Shift` writes the structural blanks as spaces, the leading ones and on an item's line
  those after its marker, so that every content column moves by the move's columns; a code
  line, a whitespace-only one too, keeps every character from where its code starts; a tab across the code's start
  kept after a move of a multiple of 4; a number that gets shorter takes spaces after it, and Alt+Left numbers the
  ordered sibling it takes under it 1; Alt+Left moves the lines after it under its old parent by its marker's width
  less the parent's, so that they read under it); the line moves carry a setext heading's underline with its words, and
  a line passes a setext heading with the blank line above it where alone it would join the heading's words.
  `Depth`: Alt+Right and Left by the line (AD-D11), its own check for a section.
  Each move reads its text once with `MarkdownBlocks.Read` and hands that reading to the check.
  Tested in `MarkdownMoveTests`, with generated nested lists that put a tab in every place one can take and numbers
  of one to three digits, every Alt+Left among them (the lines after the item under its old parent checked
  to come under it, by the columns of the two markers' difference).
- `MarkdownMoveCheck` with `MovedItem` (AD-12.7): the one check every move
  asks before its change. `Refusal` reads the result again with `MarkdownBlocks.Read` and names, in the words said
  before "nothing moved" or "nothing changed", the first thing that would read otherwise: a line outside the move's
  own lines whose item, kind of code, setext underline or hiding changed, a heading changed or new, or a list move's
  item not at its level and parent with its lines under it (`MovedItem`), and the lines after the moved item's own
  keeping their items. A line move's own lines are exempt, a section's and a list move's are not; a line
  blank before and after is compared for code only where it enters or leaves a fence; an underlined
  heading's refusal names the remedy, number signs, and `HeadingName` says "an empty heading" for one with no words.
  `Refusal` takes the move's own reading of the text before. A new kind of move passes its result
  through it. `MarkdownMoveCheckTests`.
- `MarkdownPlain` (docs/axChatLocal/SPEC.md CH-4.2; axChatCloud's `ClaudeCodeMarkdown` and axChatLocal's
  `ChatTranscript` read through it): a model's Markdown made plain to read and to hear: bold, italics and code spans
  lose their marks, never inside a code span; a fence line goes and its code stays; a table row is "Column: cell."; a
  link "text (address)" or the address alone; a quote loses its mark; a heading keeps its marks. Every pattern has a
  limit for one match, and a line it does not get through is left as it came: a new pattern gets the limit too.
  axChatCloud's `ClaudeCodeMarkdown` calls it and is where a rule of Claude Code's own screen would differ. `MarkdownPlainTests`.
- `MarkdownEdit` with `MarkdownChange` (docs/axDown/SPEC.md AD-12): the format commands of a Markdown
  text, each a pure function from the text and the caret or the selection to one change (what replaces which
  characters, the caret after, the sentence, and whether nothing could change, for the edge sound), and each a
  toggle: `Heading` (a level set, changed, or taken away), `HeadingDeeper` and `HeadingShallower` (a number sign
  more or fewer; on a setext heading, known through `MarkdownBlocks.Read` in a list item too, `SetSetext` writes it
  with number signs after the item's marker and takes its underline away; `SetHeading` reads
  the result again and refuses, with the edge sound, one that would not come out as said, and `Escaped` keeps a
  trailing number sign a word; on an item's own line the marks go after its marker and on a quote's line
  after its signs, `PastQuotes`, and the re-read also holds that an item's line stays an item), `Bold`, `Italic` and `Code` (around the selection, or the caret's word, or empty marks to type
  into; two or three asterisks are bold, one or three italic), `ListItem` and `BlockQuote` (on every line the
  selection touches; empty lines carried along and not counted). A line's ending is never touched.
- `TextTemplate` with `TemplateText` (docs/axDown/SPEC.md AD-13): an editor's template, plain text with three marks: `{caret}` where the caret lands (the first one; after the text without one), `{selection}` the text selected when the template was chosen, `{clipboard}` the clipboard's text. `Expand` fills them and gives the text and the caret's offset; what comes in through a mark is never read for marks, other braces are the template's own, line endings become CR LF. `NameOf` names a template file by its file name. Placeholders and forms are paused, the maintainer's word.
- `TextHoles` (the maintainer, 2026-12-30): a sentence of axKit's own with named holes, "{app}'s guide", and the one way a name goes into it. `TextHoles.Fill` fills in one pass: a value is never read for holes, and a hole without its value throws, so its piece's test fails. The sentence stays a constant of its table (first `BundleHelp`'s and `BundleAbout`'s that take a name); a new sentence that takes a name is written so. `TextHolesTests`.
- `TextDocument` (docs/axDown/SPEC.md AD-3): a text file as an editor window holds it, with
  the encoding, the byte order mark and the line ending it came with, so that `ToBytes` writes it back as it was,
  every line ending of the text the file's (a lone LF pasted from a Unix clipboard included); `FromBytes` and
  `ToBytes` are the pure core, `Read` and `Write` add the file and the 32 MB limit.
- `EditorSettings` (AD-8): what an editor window remembers between runs (font, word wrap,
  recent files, window, the update check), read and written through `SettingsFile` into the app's own file.
- `EditHistory` and `EditStep` (AD-2.5): the editor shell's undo and redo history: `Diff` finds the one
  step between the text before and after a change by the common prefix and suffix, the caret settling an ambiguous
  place ("a" typed next to an "a"); `Record` merges a change into the open run when its key was typed at `RunCaret`
  (more typing, a Backspace at the run's end, a Delete at its caret) and makes any other change (`typedAt` -1: a
  paste, a cut, a command, a reload) a step of its own that closes the run; `Break` is the window's second of silence;
  `Undo` and `Redo` hand the step back for the window to apply through the selection; four million characters of
  deltas at most, the oldest dropped.
- `ItemDocument`, `ItemField`, `FieldTypes` and `Parsed` (docs/axKit/item-apps.md IA-4): what the item window shows and changes, an item as a list of fields of a title, a type and a value,
  the types read out and typed (dates as tomorrow or +3). In memory only (`Of`, `NewItem`; no
  file shape of its own): axPass makes it from an entry, axMCP from a tool's arguments, axTask from an item's
  values read through its list's configuration. `FieldTypes.OfKind` (a value's type by JSON's own kind), `Holds`
  (whether a type holds a value; one it does not is read "..., kept as text: the field is now a date", AF-11.6) and
  `PlainText`.
- `ListOptions` with `OptionsTable`, `OptionKind` and `OptionMember` (docs/axTask/forms-framework.md section 12,
  docs/axJSON/SPEC.md AJ-5): the options of a list's configuration as one table: every kind of object
  it holds, each member with what it is, its first value and, where the value is one of a few, its values
  (`Table`; `ActionKeys`, `ActionKinds`, `FormFieldTypes`); `ForItem` makes an item's table from its list's
  configuration; `KindAt` finds the kind of an object by the way to it; `ToJson` writes the file
  `docs/axKit/axkit-list 2.options.json`, which a test holds current (run it once with `AXKIT_UPDATE_OPTIONS=1`
  after a change of the table). It is here, and not in axTask, because axJSON reads it and an
  app never references another; axTask's `ListActionsTests` holds the actions' side to its reader. A new member of
  the configuration or of an action joins the table in the same commit. `ListOptionsTests`.
- The lists' files (docs/axTask/forms-framework.md sections 11 and 13): `ListConfig`, a list's
  `list.json` as `axkit-list 2` (`details`, `item fields`, `actions`; `Parse` with an `InvalidDataException` that
  names the line, `Problems` for a member passed over, `FormatOf`, `New`, `WithDetail`, `WithItemFields`, which
  keeps the object of a field that stays and every entry of `item fields` passed over, as it was read, after the
  field it followed, a second entry of a title going with its field, and writes over an `item fields` that is no
  list, so that a window and the conversion refuse the change while `ItemFieldsNotAList` holds, in the words of
  `ItemFieldsNotAListWords`, `WithExtra`, `IndexOf`); `FlatItem`, an item as its names and values with
  its link `"schema"` (`Parse`, `New`, `With`, placing a first value in the configuration's order, `Has`, `Text`);
  `ItemView` with `ShownItem` and `KeptValue`: an item read through a configuration (`Of`: hide, keep, restore, with
  `KeptLine`), as plain text when its configuration is not there (`Plain`), as the window's `Document`, and
  `Changed`, the file after a change in the window, which writes only what changed. Used by axTask and by the
  reports list.
- `ItemChange` with `ItemChanged` and `ValueChange` (docs/axTask/forms-framework.md section 15, axTask's TK-4.0b;
  the maintainer's ask of 2026-12-03): the one way a value of an item is changed by name. `Set` (one key, or a map as
  one change) checks each value against its field's type and returns the item with what changed, old and new per
  key, or the refusal's sentence; `mayAdd` lets a caller (a list's set action) add a field the item lacks. A key is
  a title, case aside; `Levels` reads a key's levels (`Details.Link`; a full stop in a title written twice), `Key`
  makes a key of a title, `Titled` a map of titles into keys. `SetFile` does the same to an item's file through its
  list's configuration and `ItemView.Changed`. It writes nothing. `ItemDocument.WithValue`, `WithField` and
  `WithTitle` are called by it alone, and `FlatItem.With` only by the writer and the places
  `ItemChangeTests.Every_value_set_into_an_item_goes_through_ItemChange` names with their reasons;
  `tools/item.ps1 set` keeps the same rules and words in PowerShell, held by `ItemScriptTests`. Tested in
  `ItemChangeTests`.
- `Conversion/` (AF-13.6, a namespace apart): `EarlierFormat`, the only place that reads the shape before
  (`axkit-list 1`, `axkit-item 1`: `IsEarlierList`, `IsEarlierItem`, `Convert`, texts in and texts out, nothing
  dropped, what it has to say in `Notes`; a `list.json` of the shape now whose `item fields` is no list is refused
  with an `InvalidDataException` of `ListConfig.ItemFieldsNotAListWords`, since the fields the earlier items bring
  would be written over it), and `ListConversion`, the folder's side (`IsEarlier`, `Plan`, `KeepCopy`, `Apply`).
  axTask asks before it converts, and refuses such a list in its own words first; the report form's own list is
  converted when it is met, and a refusal is logged.
- `FieldStep` (AX-8.10 rule 4, IA-5.6): Right and Left on a field: a choice's next or previous value, a check
  checked or unchecked, null (the edge sound) otherwise, never a `Protected` type.
- `Changes`, `Step`, `FileChange` and `StepHistory`, the stack Ctrl+Z takes from, with a cap or with `NoCap` (IA-5.4; used by axTask, which keeps every step until the window closes, and by axTemplate's browser, which keeps 50): a change on disk as parts, writes and moves, `Apply`, `CheckUndo` (every path as the step left it, so that an edit made since is never lost), `Undo` (last part first; a new list's folder goes with its `list.json`), `ReadOrNull`. `Apply` and `Undo` ask `ToolDoor.ItemEdit` first with every path of the step, so that a run through axKit Tools never writes, moves or undoes at a place the tools never reach (axKit's own folders among them, MC-7.0a). Tested in `tests/AxTask.Tests` (`FolderTests`, `LinksTests`).
- `ItemFormRules` with `FormControl` and `FormValue` (docs/axTask/forms-framework.md AF-14.1, axTask's TK-4.0a; axTask's form and axTemplate's): an item's form, pure:
  `Controls` (one control per field of the item's document: its kind, text, check, lines or list, its name as an
  instruction, what it starts with; a choice that holds none of its options starts on `NotChosen`; a value its type
  does not hold is a text box), `Apply` (what the controls' values make of the item: only a control that was changed
  gives its field a value, taken as `FieldTypes.Parse` takes it, a link's title through the caller, and set through
  `ItemChange`; the first value refused, with its control), `Said` ("Saved", or "Nothing changed"; the list reads the item and its changes after). Tested in
  `ItemFormRulesTests`.
- `TemplateStore` (docs/axTemplate/SPEC.md TP-2): the templates' folder, `AppPaths.TemplatesRoot`, as a list of the item format. `Fields` and `AppsWithField` are a template's fields (its Text, then a check for every axKit app and one per app with a field); `ConfigurationToWrite` makes the folder's `list.json` or adds the fields a newer version brings, never taking one away; `Open` makes the folder ready and reads it; `Files` gives every item file for axTemplate's browser, `Read` the templates for its launcher and the editors; `Parse` one file; `After` the files after a change of the browser's own or its undo, without the disk (a move out of the folder leaves the list); `ArchiveFolder`, where Delete moves a template (TP-D9), and `MovesAcrossFolders`, a step whose undo reads the folder again; `NameRefused`, `NoTextYet`, `LeftKeys`. `Template.ShowsInApp` says whether a template shows in an app's palette. Disk reads: call them off the UI thread. Tested in `tests/AxKit.Tests` (`TemplateStoreTests`).
- `ItemFiles` (IA-4.5): `FileStem`,
  the file name a Title gives, and `FreePath`, a free name beside the taken ones ("name - 2.json").
- `Reports/` (docs/axKit/reports.md): `Report` with `ReportKind`, `ReportKinds` (the names, the GitHub
  labels, `Parse`) and `ReportStatus` (Draft, Not sent yet with its reason, Sent, `AwaitsSending`); `ReportFiles`, the
  Reports list as an axTask folder in the lists' one shape (`ListConfiguration` and `ListText` with the fields of a
  report and the three actions of its kinds, `ToItem`, `FromItem`, `Save`, `Write`, `WithStatus`, `WithSent`,
  `Unsent`; `EnsureList` converts a list an earlier version made, a copy kept beside it, so that a report waiting
  in it is still sent, and replaces the Notes of a list an earlier version made, each of `ListNotesBefore`, by
  `ListNotes`); `ReportBody`: `Markdown`, the plain report with the reporter line
  last; `Plain` (the title and the kind, then `Markdown`), which is what is sealed;
  `IssueTitle` (the kind and the version, never the user's words) and `Sealed`, the issue's body, the envelope alone
  in a `json` code fence. Tested in `ReportsTests`. `ReportSeal` with `ReportEnvelope` and `ReportSealException`
  (RP-6.1a): a report encrypted on the user's computer for the maintainer's key, since the reporter token
  in every copy can read the reports repository: `Seal` (a fresh AES-256-GCM key and nonce, the key wrapped with
  RSA-OAEP-SHA256) gives the JSON envelope, in the clear `format`, `note`, `reporter`, `version`, `kind`, `key` (the
  `Fingerprint` of the public key, sixteen hexadecimal characters) and `method`, sealed `wrappedKey`, `nonce`, `tag`
  and `body`; `Read` gives the envelope of a text without any key, null where there is none; `Open` refuses an
  unknown format or method and another key's fingerprint before it decrypts, and a changed member after;
  `PublicKey` is the maintainer's public half, whose private half is on his computer alone (`tools/ReportKey`,
  docs/axKit/reports-setup.md section 5). Tested in `ReportSealTests` with pairs made in memory. `ReportPrivacy` with `ReportContext` (RP-4.2a): what a
  report carries by itself, nothing that can name the user's files: `AppLine` without the window's title, `Commands`
  (the commands alone of `RecentActions.Entries`), `Errors` (the log's errors of the last day, masked) and `Mask`
  (every path and quoted text, on top of `Redaction`); `NamesFocus`, whether the focus line names the control (the fuller form, never in a sensitive window); `LogLinesOf`, the log's lines a report or Copy diagnostics takes (none in a sensitive window, MC-4.6); `Diagnostics`, the one text Copy diagnostics puts on the clipboard, its lines through `Redaction` (security rule SR-94); the fuller form is the user's check box, `DetailBox`; `Shown`, either form as the lines the report form shows. Tested
  in `ReportPrivacyTests`. `GitHubIssues` (RP-6), GitHub's REST API as the report sender uses
  it, the client handed in: `CreateAsync` (an issue with the reporter token), `ReadBlocklistAsync` (the list at
  `BlocklistUrl`, the one place that names its address: `blocklist.json` of the public repository
  `ReportSender.BlocklistRepository`, KyleKeane/AxKit-blocklist, which holds only the list, RP-D12;
  read without a token, 404 is an empty list; the listing of issues and every write
  but the report went with axTask's GitHub lists, RP-7, and the browser's form with them, RP-6.5),
  `ReasonOf` (an exception as a few words for the Status field); `GitHubException` with its `Reason`;
  `Blocklist` (`Parse`, `Blocks`, `BlocksReporter`, `BlocksVersion`, `ToJson`, the copy the sender keeps a day); `IssueCreated`. Tested in
  `GitHubIssuesTests` against canned answers. `ReportSender` (RP-6.3 to RP-6.7): `ReporterId` (made once, kept in
  `AppPaths.ReportsFile` as `ReportSettings`), `SendUnsentAsync` (no token: every item says so; the blocklist read
  before a send and kept a day, a listed install or version posting nothing, `BlockedInstallReason` or
  `BlockedVersionReason`, and asked again after the day; `BlocklistIssuesUrl`, where a blocked install asks; the
  half-minute gap; each item sealed for the public key handed in, then posted
  under `ReportBody.IssueTitle` and marked Sent with its issue, or marked with the reason, `SealReason` for one that
  could not be sealed, which is never sent plain; the first failure stops the run; its settings written member by
  member by `Keep`, never after a load that could not read the file, and never over a reporter id the file has),
  `SendOutcome`; `ReporterToken` (RP-6.2): the token the release build
  embeds from `Reports/reporter.token`, `Encode` and `Decode` (the mixing `tools/reporter-token.ps1` repeats), null in
  a build without it. Tested in `ReportSenderTests`.
- `AxKitHttp` (AX-11.11): the one place of axKit's own HTTP clients, with the User-Agent `AxKit/<version>`, every
  request of each passing `ToolDoor.Network` as it is sent. `Client`, the updater's and the report sender's, to GitHub over HTTPS;
  `ForModelDownload`, axChatLocal's download of the model over HTTPS from Hugging Face, whose redirects the
  download follows by hand to Hugging Face's hosts alone (CH-10.4a: no redirect of its own, no cookie, no
  credentials, no proxy, no header of a trace, no time limit of its own); `ForChat`, axChatLocal's requests to its
  server (docs/axChatLocal/SPEC.md CH-7.2; a new client for each window: no proxy, no redirect, no cookie, nothing fetched for an https
  server's certificate, `AxKitHttpTests`; and each connection
  made by its `ConnectCallback` only to the addresses the caller's rule gives for the host and the request's scheme
  at that moment, axChatLocal's `AddressRule.AddressesFor`: plain http to this computer alone, https to the local network,
  by Windows' own verdict). A
  new place that makes a request is a decision of root rule 8 with its documents, and `LocalFirstTests` lists it.
- `MediaFiles` (docs/axMedia/SPEC.md AM-4): the rules of sound and video files
  that need no engine, the extension sets with `IsMedia`, the time format and the typed time, the speed steps.
- What waits in the reports folder is sent (reports.md RP-6.9, the maintainer's decision of 2026-12-02): `ReportFiles.Unsent` is what `ReportSender.SendUnsentAsync` sends, whoever wrote the file. The list of the files the report form wrote (a file of names and ids, an id in each report's file, a count and a sentence for the others) is gone; do not bring it back, since the folder is the user's own and a program of this account is not defended against (bundle AX-11.13). Tested in `ReportSenderTests`.

- More on the pieces above (each tested where its piece is):
  - `JsonText`: the one reader of JSON a person may have written by hand. `Parse(text, lenient)` refuses a name written twice in one object, anywhere in the text, as a `JsonException`; `Why` gives the words a list shows, "it names a member twice" (`Twice`) or "it is not JSON at line 12". .NET's `JsonNode.Parse` lets such a file through and the object throws an `ArgumentException` at the first member asked for, which no reader of a file catches. `FlatItem.Parse`, `ListConfig.Parse` and `FormatOf`, `EarlierFormat` and AxTask.Core's readers go through it; `JsonTextTests` holds every file of `src` to it or to its list of those not looked at yet.
  - `Changes.Apply` is whole or not at all: a part that fails takes the parts before it back and the failure is thrown on. `CheckUndo` knows a move that changed capitals only (one place under two spellings). A write into a file found in a Windows code page that cannot hold the new text is written as UTF-8.
  - `TextDocument.Holds`, `FirstNotHeld` and `AsUtf8` (AD-3.3a): whether the file's encoding can hold a text, the first character it cannot with its line, and the document as UTF-8 with its line ending kept; the editor asks before a save with them.
  - `ItemFiles.FileStem`: an underscore also before a full stop at the start (such a file is not shown) and before "list" (the configuration's name); never cut inside a character of two units (`MaxStem`).
  - `ListConfig.WithItemFields` compares a field with its entry as it was read, so an entry written by hand without a value keeps its object. `TemplateStore.ConfigurationToWrite` writes nothing while the configuration has problems; `TemplateStore.Files` lists a file that is no text as no template, and `Open` leaves a configuration that is no text alone; `LeftKeys` counts text elements.
  - `ListConversion.IsEarlier` catches per file; `Prepare` plans every folder before the first copy and removes the copies when one fails (`RemoveCopies`).
  - `FieldTypes.ParseDate`: a day and a month without a year is the next such day, today included (IA-4.2).
  - `ReadFailureTests`: a file of `src` that reads through `TextDocument.Read` names `InvalidOperationException`, and no task is started and dropped.
