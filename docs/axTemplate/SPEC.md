# axTemplate — Specification

axTemplate is an app of the axKit bundle (`docs/axKit/SPEC.md`): the user's templates, put in wherever the caret
is, in any program. It has two windows: a launcher behind a system-wide hotkey, as axClipboard is one, and a browser
where the templates are made and changed, as axList is one. Asked by the maintainer on 2026-11-23, with his answers
to its questions quoted where they decide a rule; section 9 says what is built. Requirements are numbered `TP-n.m`
and decisions `TP-Dn`; the bundle's rules are cited
by number and not repeated; axClipboard's specification (`docs/axClipboard/SPEC.md`, CP-n.m) and the item apps' page
(`docs/axKit/item-apps.md`, IA-n) are cited for what axTemplate shares with them. In axTemplate's code and
documents, "SPEC.md" means this file.

## 1. Summary

A template is a small item the user wrote once: a name, a text, and where it shows. The hotkey brings up one search
field over all of them. Typing narrows the list by the words of a template's name or of its text; Down and Up move
through it with the caret kept in the field, as in axOpen and axClipboard; Enter puts the template into the program
that was in front, at its caret. That is the launcher. The browser is the app's other window: the templates as a
list, the fields of the one you are on beside it, and the commands that make, rename, change and delete them. The
same templates show in the command palette of the axKit apps the user checks for them. Nothing is spoken but the
answer to a key.

## In 7

Decided 2026-12-31 and 2027-01-01, not built. The rules are those of `docs/axKit/apps-of-7.md`.

- **Becomes**: axVault, joined with axPass at layer e of phase 3, in release 6 (section 9). The whole window, as the
  maintainer walked through it on 2027-01-01, is in `docs/axPass/SPEC.md`, "In 7"; here is what is the templates' alone.
- **Local or connected** (rule 1): local. Its update and report requests move to axNetwork (rule 1's table).
- **Protected or ordinary** (rule 11): ordinary until it joins; then protected, closed to every program for good.
- **Keeps** (rule 7): the templates, in databases of one file each, plain or encrypted, in place of today's folder of
  items.
- **Leaves it**: the template the user puts in, to the program that was in front.
- **The hold** (rule 6): the open database is held by its window from opening to closing.
- **From any program** (the maintainer, 2027-01-01): Ctrl+Shift+Slash opens the search, which shows templates and
  passwords in one list, and Enter puts the template in. Shift+Enter puts the template around the text that was selected,
  Ctrl+C copies the template, and Ctrl+Enter does nothing. Ctrl+N makes a new template from the selected text.
  Replacing a short name at once goes, and with it the use of the two brackets and Backslash for templates.
- **No Insert template in other windows** (the maintainer, 2027-01-01): Ctrl+Shift+Slash alone takes the
  command's place, in axKit's own windows too. No other window has an Insert template command in its menus.
- **A template is an entry in a database** (the maintainer, 2027-01-01), and nothing stands beside the databases. The
  database that is the default takes a new one when none is open.
- **Template is a ready-made kind** of the switches that every field in axVault has (the maintainer, 2027-01-01). It differs
  from a password in what is allowed: a template may be copied.
- **What a row says** is set in each database (the maintainer, 2027-01-01). As planned at first, a template says its title
  and how many lines it has.
- **In axEdit** the commands that insert a link, a table, a code block or a template go; axVault's templates take their
  place (the maintainer, 2027-01-01).
- **The title** says "Permissions: <mode>", as every window's does (the maintainer, 2026-12-31; bundle AX-9.6).
- **Built-in workflows** that are the templates', three of axVault's nine (the maintainer, 2027-01-01): Write a template
  with a place for the caret. Put a template into what you are writing. Have a short name replaced by a whole text.

## 2. Goals and non-goals

- **G1 Any program.** A template reaches every program that takes a paste: a browser's form, a mail, a terminal, an
  axKit window.
- **G2 The bundle's two shapes, nothing of its own.** The launcher is the hotkey window (`HotkeyForm`), with the
  field and the keys of axOpen and axClipboard. The browser is the item window (`ItemForm`), with the list, the fields
  and the keys of axList and axPass.
- **G3 The item format, reused.** A template is a JSON item of the bundle's one item format (IA-4,
  `docs/axList/forms-framework.md` sections 11 and 13): a file of names and values, read through its folder's
  `list.json`. The browser changes it in the item window's own ways; axJSON opens it for whoever wants the file;
  axList could open the folder as a list.
- **G4 One store for the bundle.** The editors' templates of `docs/axDown/SPEC.md` AD-13 are these items.
- **Non-goals, for now** (the maintainer paused them on 2026-11-23): placeholders to fill and a key that finds the
  next one; a form behind a template; a text expander that watches what is typed (turned down for good on 2026-12-19,
  TP-D11: the keys of TP-4.9 to TP-4.11 do its work when asked). Also: formatted text, pictures,
  typing a template key by key, sync between computers.

## 3. Scenarios

1. In a browser's comment field, Ctrl+Shift+Right bracket: "axTemplate (axKit Tools: none) window, Search templates, edit". Type
   `thanks`: after the pause, "Thanks for the report, 1 of 2". Enter: axTemplate hides, the browser is in front
   again, and the text stands in the field.
2. In a mail, select a name, then the hotkey, `intro`, Ctrl+Enter: axTemplate copies the selected name from the
   mail, and the template "Introduction", which holds `{selection}` where the name goes and `{caret}` where the
   first sentence starts, replaces it; the caret waits there.
3. The hotkey, type `sprint`: no template is named so, and one holds the word in its text: "Weekly notes, 1 of 1".
   F7 reads the whole template in a notice before it is used.
4. Window menu, New window, axTemplate: the browser, "Templates, 12". Ctrl+N, a name, Enter: the new template is
   in the list. Tab to its fields, Enter on Text: write it. Space on "axDown": the template is in axDown's command
   palette from now on.

## 4. Functional requirements

### TP-1 Launch, the background, the hotkey

- TP-1.1 **A plain start** (`axKit template`, axKit, Apps, axTemplate, or its key) shows the browser (TP-8), and
  starts the launcher in the background when it does not run yet, so that the hotkey works from then on (his
  answer: "The browser").
- TP-1.2 **The launcher** is as axClipboard (CP-1): a background process with one hidden window, one copy at a time,
  brought up by its hotkey, hidden by Escape, Alt+F4 and the focus going to another program; only Quit ends it.
  `axKit template --launcher` shows its field (a second start hands "show" to the running one);
  `axKit template --hidden` runs it hidden, which is what a sign-in start and the browser's start of it are.
  In a test run alone (`AxTemplateApp.Requests`, compiled into the Test build alone, `docs/axKit/test-build.json`,
  and the condition under which the hotkey window registers no default
  key, TP-1.3), `--search <words>` shows the launcher with the words in its field, selected, as the search key does
  with a selection it took (TP-4.9), and `--replace <words>` does what Replace at once does with them
  (TP-4.10); the words are the start's own, never a text taken from a program, and a running launcher gets them with
  the second start's "show". Taken from no program, they have no place there, so a template they name is never
  pasted (the check of TP-4.10 fails: the sound of nothing found and "Not put in", and a hidden launcher stays hidden). The window scripts reach those two keys through this door; in a test run the three keys themselves take only from a window of the run's own (its process carries the run's mark and runs the run's program file: an axDown the run started, as `tests/nvda-scripts/axTemplate-put-in.txt` plays it with NVDA), never from any other window, and Put in reads and pastes into no other window either (TP-4.9);
  and `--new <words>` makes the window of TP-4.11 with the words as its Text, as a start of its own (the folder read
  before the window is made, as the launcher reads it; no launcher started with it; no program to go back to),
  since a script reaches a process through its first window alone and the launcher's process answers through the
  launcher. Any other start refuses all three as unknown arguments, and a running launcher outside a test run ignores them in a
  hand-over, so that no program of the user's session can make the launcher act on words of its choosing. The
  usage text and the user's documents do not name them.
- TP-1.3 **Three system-wide keys, side by side** (TP-D11; the maintainer's keys of 2026-12-20), each the user's to
  change in Options, Hotkeys, under its plain name, and each but the first one the user may turn off there (Turn it
  off in its notice, kept as an empty text, which stays off). At first:
  - **Search**, **Ctrl+Shift+Right bracket** (TP-D1): the one key that shows the launcher, with the selection of the
    program in front taken with it (TP-3, TP-4.1 to TP-4.9).
  - **Replace at once**, **Ctrl+Shift+Left bracket**, left of it (TP-4.10).
  - **New template from the selected text or word**, **Ctrl+Shift+Backslash**, right of Right bracket on a US
    keyboard (TP-4.11): the key Windows calls VK_OEM_5 (0xDC, `Keys.OemPipe`), never the 102-key keyboard's extra key
    beside the left Shift (VK_OEM_102, 0xE2, `Keys.OemBackslash`), which has no name in `AxKit.Core/Hotkey`.
  Right bracket opens the search; Left bracket works without it and never shows it; Backslash opens the browser's
  form of a new template. Each is registered with `RegisterHotKey`, as the first one is: no keyboard hook; all three
  before the window is made, and a press while the window is made waits for it and is answered once, as axOpen's
  (docs/axOpen/SPEC.md AS-1.1). A key
  Windows refuses (another program holds it) is said as the first one's is, by its own name: "The hotkey
  Ctrl+Shift+Left bracket of Replace at once is taken by another program. Options, Hotkeys, to choose another." In a
  test run a key of the bundle's own system-wide keys (`BundleKeys.SystemWide`) is not registered at all
  (`HotkeyForm.RegisterKey`), and the window scripts give all three keys chords nobody uses, so that a run never
  takes the user's.
  - **A settings file of before 2026-12-20** is read as the keys of now at the first start of the new version, by the
    launcher's own load, before the start registers anything (`TemplateSettings.Sanitize`): a `hotkey` that still holds a
    former default, Ctrl+Shift+Semicolon or Ctrl+Shift+Apostrophe (axHelp's two keys since that day), becomes Right
    bracket (`RetiredDefaults`); a `newTemplateHotkey` that still holds Right bracket becomes Backslash
    (`RetiredNewTemplateHotkey`); `searchWithTextHotkey`, the key of the search with the text until that day, is
    dropped and never written back (`RetiredSearchWithTextMember`). A key the user chose stays, and one turned off
    stays off. axHelp moves its own the same way at its own load (docs/axHelp/SPEC.md HE-4.2), so no two background
    apps ask for one key, whichever starts first (`KeyTests`, the files of before the keys of 2026-12-20;
    `TemplateSettingsTests`).
- TP-1.4 **The three keys are on for everyone after an installation and after an update** (the maintainer's word of
  2026-11-23: "you should automentically enable the axtemplate global hotkey for all users on installation and
  update"), with nothing for the user to start first: they are the launcher's, which runs as this point says.
  Options, General, Start with Windows, in the launcher's window, is the one switch that says no; it is on at first.
  - The copy from GitHub: the installer starts the launcher, hidden, after every installation and update, as it
    starts axOpen, axClipboard and axHelp; the launcher's first run writes its value under the Run key, so Windows
    starts it at every sign-in from then on.
  - The Store's copy: axTemplate has no entry of its own (his answer: "No entry of its own": the package's eight
    are taken, bundle AX-13.2), and so no startup task. axKit starts the launcher itself there (bundle AX-13.4b):
    with the first start of any app after the installation, with the first start of any app after an update, and
    at every sign-in, when the startup task of axOpen, axClipboard or axHelp starts its app.
  - Quit ends the launcher until the next of those starts, or until axTemplate is started (TP-1.1).

### TP-2 The templates

- TP-2.1 **One folder**, `Documents\axKit\Templates` (the user's Documents; bundle AX-5.11, the maintainer's
  decision of 2026-11-23: what the user writes is where the user finds it, and where an uninstall of the Store's
  copy does not take it), a list in the item format: its `list.json` (`axkit-list 2`)
  names the fields, and every other `.json` file in it is one template, an item that names `list.json` as its
  configuration. axTemplate writes `list.json` when it is not there and adds a field to it that a newer version
  brings; it never takes one away. It writes the file again only when the file reads whole: a configuration with
  something passed over (forms-framework AF-11.7: an entry that is no field, a field named twice) or that is no
  text at all is left as it is, the user's to mend, and not written again at every start; and a field written by hand
  without a `"value"` keeps what else its object holds when a field is added.
- TP-2.2 **A template's fields**: `Title`, its name and its file's name; `Text` (a long text), what is put in;
  then one check for each place it also shows inside axKit (TP-5), one for each app
  whose window has a field or a text that Insert template puts a template into (TP-5.2), by the app's name (his
  answers: "A check per app", "Every app with a field"), and one for each app whose forms are where text is written
  (TP-5.5): axDown, axJSON, axList, axCalc, axTerminal, axPass, axChatCloud and axMCP, in the bundle's order
  (`TemplateStore.AppsWithField`). The launcher lists every template whatever its checks. A value in a template's
  file that no field names is kept as it is, and the pane says so in a line after the fields.
  The check for every axKit app is retired (the maintainer: "every axkit app should be a button that checks all
  items in the list of checkboxes"): in the form the checks are one list with Check all before it (bundle AX-8.10
  rule 19); a template whose file still has it checked shows in every app, and the folder's configuration drops
  the field (`TemplateStore.ConfigurationToWrite`).
- TP-2.3 **The marks** in a template's text are `docs/axDown/SPEC.md` AD-13.2's, filled by the same code
  (`AxKit.Core/TextTemplate`): `{caret}`, `{selection}`, `{clipboard}` (his answer: "Yes, keep all three"). In an
  axKit window all three mean what they mean in an editor. From the launcher, in another program:
  - `{clipboard}` is the clipboard's text at the moment the launcher came up.
  - `{selection}` is the text selected in that program. With Enter it is read through UI Automation, with no key sent, where the field gives its text, and is empty elsewhere; with Ctrl+Enter it is copied with the copy key first (TP-4.2), for a program that gives no text that way. Either way the paste then stands in the selection's place.
  - `{caret}`: the caret is put in its place after the paste (TP-D10). Where the field gives its text to UI
    Automation, the channel a screen reader reads by (Word, Notepad, a browser's field), the text is pasted with
    the mark `{caret}` left in, the mark nearest before the caret is searched for until the paste has put it
    there, selected, and deleted with the Delete key, which leaves the caret where it was. A mark is the pasted
    one only when more marks stand before the caret than did before the paste key was sent (counted then,
    `FocusedText.MarksBeforeCaret`): a `{caret}` the document held already, a template's own text open in an
    editor, is never selected and deleted in its place, even where the paste comes late or not at all. Elsewhere
    (a terminal,
    a program that gives no text), the caret is moved back by one Left key for every character that follows the
    mark, a line ending counting as one, and so do an emoji, a letter with its accent after it and signs joined
    into one (a text element, not a UTF-16 unit, which would send one Left too many for each emoji) (TP-D5). Before any key is sent, the launcher waits until Ctrl, Shift, Alt
    and the Windows keys are up, 1.5 seconds at most.
- TP-2.4 A file that is not an item, or cannot be read, is no template: the browser lists it with "not a
  template" after its name and the launcher leaves it out. That holds for a file that is no text too (it holds a
  NUL character, a picture renamed to `.json`) and for one over 32 MB, so that one such file never takes every
  template from the browser, the launcher and the editors' Insert template without a word. The folder's reads run
  through the window's own `Do`, so that a failure nobody foresaw is said, and `ReadFailureTests` holds the sources
  to both.
- TP-2.5 The folder is read off the UI thread, as each window comes up and on F5; the launcher reads a template's
  file again when it is used, so that a change made in the browser a moment ago is in.

### TP-3 The launcher's window

- TP-3.1 The bundle's hotkey window: the field "Search templates" with the caret always in it, and under it the
  list "Templates, N", never focused (`AxKitList` in its mode under a field, framework FW-4.12).
- TP-3.2 **Finding.** Every word typed must be found, in any order and without regard to case, in the template's
  name or in its text, accents ignored too. Templates whose name holds all the words come first, ordered as the
  command palette orders (AX-10.3): the names that start with the first word, then those with a word that starts
  with it, then the rest, each in the order of the names; then those that hold a word only in their text. An empty field lists every template, the ones used last first.
- TP-3.3 A line of the list is the template's name. What is said when the selection reaches it is the name and its
  place, "Introduction, 1 of 12". After a pause in the typing the first match is said, as in axOpen and axClipboard
  (the setting Say the first match while typing).
- TP-3.4 Down, Up, Page Down, Page Up, Ctrl+Home and Ctrl+End move through the list from the field, with the edge
  sound at an end and the sound of nothing found when nothing matches (the shared list's).

### TP-4 Using a template from the launcher

- TP-4.1 **Enter puts it in**, axClipboard's way (CP-4.1, CP-D3): the marks are filled, the text is put on the
  clipboard, the window hides and gives the front back, and when the program that was in front is in front again
  the paste key, Ctrl+V, is sent to it; then the Left keys of TP-2.3. The foreground is checked once more just before
  the paste key, against the window the paste is meant for; when it still holds and Windows took every key
  (`KeySender.SendCtrlV`'s answer, `SendInput`'s count), the sound of success plays, Replace at once's (TP-4.10, the
  kind `Succeeded`; the maintainer's decision of 2026-12-21, "Yes, the same sound"), with no words. When another
  window is in front by then, or Windows did not take the keys, the text stays on the clipboard and no sound plays;
  nor when the clipboard could not be written. A program running as administrator refuses the keys without Windows
  lowering the count, so there the sound plays though nothing was pasted: axKit cannot tell that case.
- TP-4.2 **Ctrl+Enter takes the selection first** (his answer: "A second key for it"): the window hides and gives
  the front back, the copy key, Ctrl+C, is sent to the program that was in front, what it puts on the clipboard is
  the template's `{selection}`, and then the template is put in as with Enter, in the selection's place. Not for
  a terminal, where Ctrl+C ends the running command: the choice is the user's, each time (TP-D4).
- TP-4.3 **The clipboard afterwards.** The template's text is put on the clipboard marked as not for a clipboard
  history, the mark password managers use, so that axClipboard and Windows' own history do not keep it. When the
  clipboard held plain text before, that text is put back once the paste is done (TP-D6). A text that was copied
  as private is not put back: when the launcher comes up it notes whether the clipboard carries the
  marks of a private copy (`PrivateClipboard.HoldsPrivateCopy`: `ExcludeClipboardContentFromMonitorProcessing`,
  `Clipboard Viewer Ignore`, or `CanIncludeInClipboardHistory` or `CanUploadToCloudClipboard` with the value 0; a
  clipboard that cannot be read for them counts as private), and such a text, a password copied in axPass or
  another password manager, stays what `{clipboard}` stands for and is never written to the clipboard again
  (`PasteTarget.GivesBack`); the template's text stays there, marked as it was put. Put back as plain text, it
  would go into Windows' clipboard history, the cloud clipboard and axClipboard, where axPass's clearing after 30
  seconds (PW-5.4) would not find it. The user copies it again where it came from. The same holds for the filled
  text where it is left on the clipboard for the user's own paste (Shift+Enter, TP-4.4, and the text that waits
  there when another window came in front, TP-4.1): a template that took a private copy in with `{clipboard}`
  is put there as a private copy too (`PasteTarget.CopiedAsPrivate`), so that the password inside it is not open
  to the clipboard histories. Where no mark is searched for (a field that
  gives no text to UI Automation, or a template without `{caret}`), "done" is a wait after the paste key that the user chooses: the launcher's Options, Wait
  before the clipboard comes back, 0.3, 0.6 (the default), 1, 2 or 4 seconds, saved as `giveBackMs` (the
  maintainer's answer of 2026-11-24, "a setting for it"); a choice is said, "The clipboard comes back 2 seconds
  after a template is put in".
- TP-4.4 Shift+Enter puts the filled text on the clipboard without pasting, and the window hides; nothing is
  said, as in axClipboard (CP-4.2, the maintainer's choice of 2026-11-23: a word said as the window hides is never
  heard, and coming back is the sign). For a
  program whose paste is another key.
- TP-4.5 F7, the bundle's read in full, shows the template's own text, marks and all, in a notice titled with its name and its lines, read
  with the arrows; Escape closes it.
- TP-4.6 Ctrl+B opens the browser (TP-8); the launcher hides. The launcher itself makes, changes and deletes
  nothing: it finds and puts in.
- TP-4.7 A command with no template says "No templates yet: Ctrl+B opens the browser, where one is made" or the
  no-match line.
- TP-4.8 **Line breaks where the place cannot take them** (the maintainer's question of 2026-11-24). What the place
  does with a line break is read from Windows before anything is sent, never guessed (`AxKit.Core/PasteTarget`,
  `AxKit.Forms/WindowInFront`): the class of the window it came from, and the class and style of the control with the focus in
  its thread.
  - A field of one line (an edit control without `ES_MULTILINE`, Windows' own or a WinForms one) keeps only the
    first line of a paste, so a template of several lines goes in on one line: each break, with the blanks around
    it, becomes one space, and the caret keeps its place (`TextTemplate.OneLine`).
  - A console (Windows' console host, Windows Terminal) runs each line as it is pasted. Before a template of several
    lines goes into one, the launcher asks, still in front: "Deploy has 3 lines, and a terminal runs each line as it
    is pasted. Put it in how?", with Put it in on one line (Enter), Put it in as it is, each line runs, and Cancel.
    The question is asked on the template as it reads before the selection is taken, since the selection is taken
    after the launcher hid. A text that gets its lines only from `{selection}` therefore meets no question: it
    goes in on one line, the question's own first answer, and nothing runs (`PasteTarget.MadeOneLine`, tested).
    Lines reach a terminal only by the answer "as it is".
  - Anything else keeps the template as it is: a text of several lines, and a control that says nothing of itself
    (a browser's field, which takes the breaks out of a field of one line by itself).
  - Inside axKit (TP-5) the field says it itself: Insert template into a field of one line puts it in on one line
    and says "Thanks inserted on one line". axKit's own fields where Enter sends (axTerminal's command, axChatCloud's
    message) take several lines: nothing runs until the user presses Enter.
  - Tested in `PasteTargetTests`; the launcher's question in a console is checked by ear.
- TP-4.9 **The text in hand, and the search with the selection** (Ctrl+Shift+Right bracket; TP-D11; the
  maintainer's keys of 2026-12-20, "] as template search from selection"). The text in hand is the selection in the
  program in front; for Replace at once and New template, with nothing selected, the word the caret is in or directly
  after; the search takes the selection alone, never the word (`TextInHand.Taking`: his answer "Merge, selection
  only", since a search that took the word would nearly always open filtered by the last word typed and put the
  template in in its place). The three keys take it the same way, through UI Automation alone
  (`LauncherForm.TakeInHandAsync`, over the bundle's one take since 2026-12-22, `AxKit.Forms/LaunchSelection.TakeInHandAsync` and `SelectionInFront.InHand`, the launch sequence of docs/axKit/framework.md FW-6.5 and bundle AX-8.11a, which keeps the text whole with its place for this launcher; `FocusedText.InHand`; security record SR-104): no key is sent to the program,
  nothing in it is selected, and the clipboard is only noted, for `{clipboard}`, never written. The text is read only
  from the focused element of the window that was in front as the key was pressed, never from a focus elsewhere; in a
  test run that window is taken only when its process carries the run's mark and runs the run's program file
  (FW-6.5), and in a test run Put in (TP-4.2) reads and pastes into no other window (`LaunchSelection.WindowOfRun`).
  - The selected text; with an empty selection, for Replace at once and New template, the word at the caret: the field's text read up to 64 characters
    back and forward from the caret, the word found in it (`TextInHand.WordAt`: letters, digits, the marks joined to
    them and the underscore, with a hyphen or an apostrophe between two of them, "e-mail", "don't"), the caret's
    range grown to it by characters, and its text read back; only when it reads back as the word counted is it
    taken. Its range is kept, its place (`FocusedText.Place`), and selected only right before a paste, once a
    template is known (TP-4.10's check). Blanks at the ends of the text in hand are no part of it: they stand around
    what is put in its place (`TextInHand.Around`), so that a selection that took a space with a word keeps the space.
  - Nothing is taken, and nothing is said of it (the maintainer's keys of 2026-12-20: the words "No text taken:
    select it first" are gone everywhere; the search shows the launcher as with nothing selected, Replace at once
    plays its sound of nothing found and gives "No text taken" by a Windows notification, TP-4.10, New template opens its form with an empty Text, TP-4.11), where the
    field gives no text to UI Automation;
    where it says it is a password (UI Automation's IsPassword, asked before any text is read); from a window of a
    sensitive app of axKit's (axClipboard, axPass, axChatLocal) or of one of axKit's whose app cannot be told, by the same
    judgement axHelp's screenshot makes (`AxKit.Core/SensitiveWindow`, HE-3.1a); from a console (TP-D4); and when
    the key is pressed in a window of axTemplate's own. The log says that nothing was taken, never where or why.
  - No copy key is ever sent in place of UI Automation (the second look's finding of 2026-12-19, TP-D11): on a row of
    axPass Ctrl+C is Copy password, in axFile it copies files, in a terminal that is not on the console list it ends
    the running command, and it costs the user's clipboard. The launcher's own Ctrl+Enter (TP-4.2), pressed by the
    user in the launcher, is unchanged.
  The search key then brings the launcher up with a selection of one line in its field, selected whole, so that
  typing replaces it and Backspace clears it, the matches made from it, and the first match said as the setting says
  (TP-3.3); Enter (and Ctrl+Enter, which sends no copy key then and so is Enter) puts the chosen template in in place
  of the selection, which is also its `{selection}`, after the check of TP-4.10, also when the filter was changed or
  cleared; Escape hides the launcher, and the program is exactly as it was, nothing selected. A selection of more
  than one line is the template's `{selection}` and what is replaced, and is not put into the field, which stays
  empty; the launcher says "3 lines taken: the template you choose goes in in their place"
  (`TextInHand.SaidAsShown`). With no selection, or none that can be taken, the launcher comes up as it always did,
  its field empty, nothing said beyond its own opening, and Ctrl+Enter there copies the selection as TP-4.2 says.
  The read comes before the launcher shows: UI Automation's own client timeouts are its only bound (axKit sets
  none), and the log line of each take gives the milliseconds it took (`TextInHand.TakeLine`), whether a text was
  taken, never the text (TP-7.3). A press of the key while that read still runs is passed over: one read, one
  showing; the press is heard as the refused sound alone, no words (bundle AX-7.3e, the maintainer's decision of
  2026-12-21, "minimal messages, never silence"; the kind of a press a question's hold takes, AX-6.4), since the first
  press's launcher comes up the moment its read ends and says itself; a sentence beside it would be noise, and a
  read slow enough for a sentence to help has no bound of axKit's that would say when. What the key took is kept for the showing it was taken for and no longer: as the launcher hides, by any
  way, the selection taken and the field's text go, so that a hidden launcher holds nothing of another program's text.
- TP-4.10 **Replace at once** (Ctrl+Shift+Left bracket; TP-D11). The text in hand is taken as TP-4.9 says, the
  folder read again, and the one template it names (`TemplateMatch.Fitting`, when it gives one) put in in its place by
  the paste of TP-4.1, its marks filled (`{selection}` the text in hand), the caret placed and the clipboard given back
  as TP-2.3 and TP-4.3 say. The key has two outcomes and no other (the maintainer, 2026-12-20: "make [ just fail or
  replace text, no other outcome"): the text is replaced, or nothing in the program changes, the sound of nothing
  found plays and a Windows notification says why; the launcher never shows, without exception. Only when it is unambiguous (the maintainer's word was "best match"; the rule is the assistant's, for his ear,
  `TemplateMatch.Fitting`): the template whose name is the text in hand, case aside; else, when exactly one
  template's name has, for every word of the text in hand, a word that starts with it ("intro let" names "Intro
  letter"; a name's words are its runs of letters and digits), that one. A word found inside a word of a name ("in"
  in "Link", "a" in "Thanks") fits nothing, and a template's text is never looked at: the wrong text over the user's
  word is the one thing this key must not do.
  - **Replaced**: once the paste has been sent (the window still in front just before the paste key, and Windows took every key; else, the text already selected, "Not put in: the place of the text changed" as below), the kind `Succeeded` is raised at the door, its sound a short swoop down and a small bell (the maintainer's pick by ear, 2026-12-21: "when a template is successfully replaced there should be a sound of success"), and nothing is said in words, since the program in front shows the text. Enter in the launcher (Put in, TP-4.1, TP-4.2) plays the same sound the moment its paste key went out (the maintainer's decision of 2026-12-21, "Yes, the same sound"), and never when nothing was pasted: a template that made no text, a clipboard that could not be written, another window in front (the text left on the clipboard), or the check failing. Held by `LauncherSoundsTests`.
  - **Nothing replaced**: one outcome for every reason, with nothing in the program changed, nothing selected and
    no window shown: the kind `NothingFound` raised at the door from the hidden launcher, its sound (the edge sound, as
    the launcher's own no match), then why in words. Its reasons, each with its sentence: no text in hand, "No text
    taken"; a text of several lines, which names no template, and no template fitting, "No matching template";
    several fitting (none is meant; the search, the key beside it, lists them for a selection), "Several templates
    match"; the one that fits has no text or makes none (TP-4.7), "The template makes no text", without its name,
    which is the text in hand; and the check below failing, "Not put in: the place of the text changed". Pressed in a
    window of axTemplate's own, "No text taken". The log says which, never a name, a text or a word (TP-7.3).
  - **The words by a Windows notification** (bundle AX-7.3e; the maintainer's three decisions of 2026-12-21, after
    "Sound only for now" of 2026-12-20). NVDA does not speak a UI Automation notification of a program that is not in
    front (its source read on 2026-12-20: notifications of background programs are dropped, with no setting around
    it), so the hidden launcher gives its sentence as a Windows notification, titled axTemplate, which NVDA reads as
    it appears; nothing takes the focus, the program in front keeps it, and under Do not disturb the sound alone is
    heard. The notification stays in Windows' notification centre until the user clears it; it never holds the text
    taken or a template's name or text, only the fixed sentence. The first such notification puts axTemplate's icon
    among the notification area's hidden icons until the launcher quits. A launcher on view with the focus in it
    (only a test run's door reaches it so) says the sentence itself. A replacement is its paste alone, no words. The
    words were heard before by bringing the launcher up to say them, which made one key end in two very different
    places; that is what the decision of 2026-12-20 removed.
  - **The one check before every paste over a text in hand** (this key's, and Enter's after the search with a selection):
    the window in front is the window the text was read from (its handle kept as it was taken), and the text's
    place, selected through UI Automation, reads back as the text was taken, blanks and all
    (`FocusedText.SelectAndCheck`). If either fails, nothing is pasted and no key is sent: for this key, the sound
    of nothing found and the notification "Not put in: the place of the text changed", no window shown; for Enter in the launcher after the search with a selection, where the user is in
    the launcher, it shows again with what its field held, selected whole as at the first showing, and says "Not put
    in: the place of the text changed".
    Until this check nothing in the program changes: with no match, with several, and after Escape, no word is left
    selected.
  - Pressed in a window of axTemplate's own, the key takes nothing, as TP-4.9 says, and plays the same sound with
    "No text taken"; New template there plays the sound alone (TP-4.11), and the search there shows the launcher as
    with nothing selected.
  After a replacement nothing is said (a success is its sound alone, the maintainer's second decision of 2026-12-21:
  here the paste itself); what NVDA reads of the paste is its own.
- TP-4.11 **New template from the selected text or word** (Ctrl+Shift+Backslash since the maintainer's keys of
  2026-12-20, Right bracket before; his fourth key of 2026-12-19, TP-D11). The text in hand is taken as TP-4.9 says, several lines welcome (it is the template's text),
  and nothing in the program changes: nothing is selected, sent or pasted. Then the browser's own form of a new template comes up (TP-8.4's form, the same
  code), in a window of the browser that the launcher's process opens for it (`BrowserForm` with a `QuickAdd`), so
  that the text in hand never leaves that process: no command line, no file but the template, no log. Its Text holds
  the text in hand and the focus is on the name; with nothing in hand its Text is empty and nothing more is said
  (2026-12-20). **The window comes up already in
  its form** (the maintainer, 2026-12-19: "axtemplate announcing its entire window when i used the quick add
  hotkey"): the folder is read off the launcher's thread before the window is made, and the form is opened as the
  window loads, before it is first shown, so that nothing of the browser is shown or read first: no list, no row, no
  "Reading the templates". At the key NVDA reads the window's title, "Template from your text, axTemplate" (a first
  draft for his ear; it names what the window is for Alt+Tab and NVDA's title key without saying "New template"
  twice), then the name field, "Type the title", then the form's own opening, its sound and "New template, form".
  The form comes after the read, not at the key's own moment, so it holds its keys by time with the chime of a
  notice that came by itself, as every such notice does (bundle AX-6.4). While the read runs nothing is shown and
  nothing is said; a folder that could not be read brings the window up with its error, "The templates' folder could
  not be read", in the form's place, and its close goes back as Escape does. The form has two buttons that add: **Add and go back**, its default
  (Enter in the name, Ctrl+Enter anywhere), which adds the template and gives the front back to the program the user
  was in, the window closing; and **Add and stay in Templates** (Alt+S, its mnemonic), which adds it and keeps the
  window, an ordinary browser, on the new template: its title becomes the browser's, the list takes the focus and is
  read as a window's list is at its opening ("Templates, 3 templates" and the new template's row), and "Added" with
  its name is said after it. Escape goes back, nothing added; so does the error of a folder
  that could not be read, once its notice is closed. The front goes back to the program before the form's window
  gives its focus back to the list under the form, so that nothing of the list is read as it closes. A browser the user has open is never touched: this is a window
  of its own. The form Ctrl+N opens in the browser keeps its one Add. What "Added" says as the window closes is cut
  off by the program's own reading as it comes to the front, or heard: that is for the maintainer's ear.

### TP-5 In the axKit apps

- TP-5.1 **The command palette.** In a window of an axKit app that has a field to write in, the palette lists the
  templates checked for that app or for every axKit app, each as a command "Insert template" with its name, in a
  menu (Actions, Insert template), since the palette holds commands only (bundle AX-10.5). Enter puts the template
  in at the caret of the window's field, in the place of its selection, with all three marks, as an editor does
  (AD-13.2), the focus in the field, and says "<name> inserted". The templates are read off the UI thread as the
  window comes up and each time it is active again; a template's file is read again when it is chosen. A field that
  is not there at that moment (a question of the program stands in its place) says "No field to put a template
  into now" (`AxKitForm.Templates.cs`, `TemplateField`).
- TP-5.2 **Which apps** (his answer: "Every app with a field"): the editors, axDown and axJSON, in their text;
  axChatCloud in its message field and axTerminal in its command field; axCalc in its expression field (the
  conversation windows' field at the bottom); and the forms of axList, axPass and axMCP, where text is written
  (TP-5.5). Each has its check in a template's form (`TemplateStore.AppsWithField`). The fields of other notices
  are reached by the launcher, Ctrl+Shift+Right bracket, which puts a template into whatever field had the focus,
  axKit's own too.
- TP-5.5 **In a form** (the maintainer's answer of 2026-11-24, "Insert template in forms too"). A form is a notice, where the palette does not open and no command of the bar is offered (bundle
  AX-10.1, AX-8.12), so the templates are on the field itself: in a form of an app of TP-5.2, Shift+F10, the
  Applications key or a right click in a text field opens a menu of the templates checked for that app, numbered
  as Insert template numbers them, and the one chosen is put in at the caret, the selection and the clipboard
  filled as TP-5.1 fills them, "Thanks inserted" said. With none, the one line "No templates of your own for axList
  yet: axTemplate makes them". This menu stands in the place of Windows' edit menu of the field, whose commands are
  all keys; a field only read, or one that holds a password, keeps Windows' menu and gets no templates. The folder
  is read again off the UI thread as the form opens (`AxKitForm.OfferTemplatesInForm`). Checked in the NVDA pass,
  `tests/nvda-scripts/axList-template-in-a-form.txt`, since a context menu opens only in the window in front.
  The templates are shown as Windows' own native menu (`AxKit.Forms/NativeMenu`, the first item selected, as
  axFile's shell menu does), since NVDA reads Windows' own menu in that field ("Context menu"). A menu NVDA does
  not read in place of Windows' edit menu is worse than none: `FormTemplatesOn` switches the menu off, and the
  forms keep Windows' menu, should a pass hear no menu open.
- TP-5.3 The editors keep their own templates (AD-13.3: axDown's Link, Table and Code block) before the user's.
- TP-5.4 A template is put into a field and never sent: in axTerminal's command field and axChatCloud's message
  field the user reads it and presses Enter, as for any text put there. Since that field is the one the user sends
  next, an AI assistant's run of a template there through axKit Tools (axChatCloud, axTerminal, axChatLocal, axCalc)
  asks the user first, with the field as it would be (bundle `docs/axKit/mcp.md` MC-7.3a); such a run reads no
  clipboard, so a template's place for the clipboard stays empty, and the question says so. In the editors an
  inserted template is an edit Ctrl+Z undoes, and a run of it asks nothing.

### TP-6 axWorkflow

- TP-6.1 A step of a workflow, `template <name> [| <selection> [| <clipboard>]]`: the template's name, and
  optionally the text for `{selection}` and for `{clipboard}`. The step fills the marks and types the text into the
  window the workflow drives, where its focus is, as `type` steps do with a text of their own, its lines with Enter
  between them, then the Left keys that put the caret at `{caret}`. So a workflow can put a template in and fill
  what it carries (`AxWorkflow.Core/TemplateStep`, docs/axKit/automation.md). The templates are those of the run's
  home, `home\Documents\axKit\Templates`, which a script's `file` steps write, as every file a run uses is its own.
- TP-6.2 A template named in a workflow and not found fails the step with its name ("No template is called
  Thanks"), as a missing file does, and nothing is typed.

### TP-7 Menus, keys, texts, settings, log

- TP-7.1 Each window's menu bar is the bundle's (AX-9.1). The keys are one table (`AxTemplateKeys`) beside the
  bundle's, the launcher's and the browser's in it; F1, the command palette, gives the keys of the window it is pressed in; the user
  guide is `docs/axTemplate/user-guide.md`.
- TP-7.2 Settings (`%APPDATA%\AxKit\axTemplate.json`): the hotkey, Start with Windows, Say the first match while
  typing (the hotkey windows' three), the two keys beside the hotkey (`replaceAtOnceHotkey`, `newTemplateHotkey`:
  each a key's text, the empty text for none, which stays none; a text that is no usable key is its default again,
  `HotkeySettings.KeyOf`; the former defaults taken over and `searchWithTextHotkey` dropped as TP-1.3 says), the names of the templates used last, and
  the browser's window place. A change writes only what it set (`SettingsFile.Change`).
- TP-7.3 The log holds that a template was put in, never its name or its text, nor the text in hand of TP-4.9 or a
  word of it (bundle rule 6). axTemplate makes
  no network request (rule 8). What it does outside its windows is what axClipboard does: the clipboard, and keys sent
  to the program in front (the paste key, the Left keys, and with Ctrl+Enter alone the copy key; the keys of TP-4.9
  send none while they take), through the one place that sends keys (`AxKit.Forms/KeySender`); and through UI
  Automation, the focused field's text read, and the text in hand selected in its place right before a paste over it
  (TP-4.9, TP-4.10). Its program starts are the bundle's own, of another axKit
  window (the launcher by the browser, the browser by the launcher, axJSON on a template's file), which
  `docs/axKit/outside-calls.md` lists under the Window menu's start.

### TP-8 The browser

- TP-8.1 **A window of the navigator type** (`ItemForm`; framework FW-4.6 to FW-4.10a; his answer: "Own window,
  same format"), a window like any other: it shows in the taskbar and the Window menu, and Alt+F4 closes it.
- TP-8.2 **One level**: the templates, "Templates, 12 templates", each row a template's name, in the order of the
  names; a file that is no template (TP-2.4) is among them by its file's name. An empty folder shows the one line
  "No templates yet: Ctrl+N makes one". Filter and Sort by are the navigator's (bundle AX-8.17; Ctrl+Delete clears the filter); Space selects
  (AX-8.16); type-to-find and the edge sound are the list's.
- TP-8.3 **The second pane is the template's fields** (the navigator's pane of fields, IA-2.3): Title, Text, and
  the checks of TP-2.2, for reading. Tab goes to it and back. Enter on a field opens the template's form in that
  field (TP-8.3a); a check also changes with Space, Right and Left in place.
- TP-8.3a **The template's form** (the maintainer, 2026-11-23: "axtemplate should work like axtask"): Enter on a
  template opens one form with every field, the item window's form, the same as
  axList's (bundle AX-8.10 rule 17): the name, the Text in a box of several lines, a check box for each place.
  Ctrl+Enter or Save writes every change as one step, which Ctrl+Z takes back; a new name renames the file, and a
  name another template has is refused in the form, the focus in the name. Escape leaves, nothing changed.
- TP-8.4 **On a template**: Enter opens its form (TP-8.3a). Ctrl+N opens the same form, empty (the maintainer, 2026-11-23), not a smaller naming question: Add makes the template with everything typed in it and selects it; a
  name another template has, whatever its capitals, is refused in the form, the focus in the name. F2 renames it in place (bundle AX-8.7), and so does its form's name; its file
  is renamed with it. Delete (Template, Archive) moves the template, or the selected ones, into the folder's
  `Archive` folder after a question that names it or their count (TP-D9); a name the Archive has already gets a
  number. Neither the browser nor the launcher reads the Archive; axFile reaches it, and a file moved back is a
  template again. Ctrl+Z takes back the last change, whichever it was: a field, a rename, a new template, an
  archiving; up to fifty, for as long as the window is open, and never over a file that changed on disk since
  (item-apps IA-5.4). Ctrl+Enter puts the template's text on the clipboard, marks filled with nothing, "Copied",
  for a look at what it makes; it writes the user's clipboard, so it is act and, as the other commands on a template
  (TP-D7), never run through axKit Tools (bundle `docs/axKit/mcp.md` MC-D7; marked read, and so run unasked by a
  tool, until 2026-12-16). Ctrl+J opens the template's file in axJSON, and Session, Show the templates'
  folder in, opens the folder in File Explorer or axFile.
- TP-8.5 The browser reads the folder off the UI thread (the navigator's read, framework FW-4.7 point 1), again on
  F5 and when the window is active again, where the list is shown again only when the folder changed. A change
  is made only to a file that is still as it was read: otherwise "The template changed on disk; it is read
  again", and nothing is changed (IA-5.5). For axKit Tools, reading is free; making, renaming, changing and
  deleting a template are never run through them (TP-D7): their menu items are withheld from axKit Tools.

## 5. Architecture

- `src/AxTemplate.Core` and `src/AxKit.Core`: the store (`AxKit.Core/TemplateStore`, shared with the editors: the folder as a list of the item format, its `list.json` with
  the fields of TP-2.2, a template read from and written to its item through `AxKit.Core`'s `ListConfig`,
  `FlatItem` and `ItemView`), the finding (`TemplateMatch`: words against name and text, the order), the count of
  Left keys after a paste, and the settings; all pure and unit tested. The marks stay `AxKit.Core/TextTemplate`.
- `src/AxTemplate`: two windows, each on a window type of the bundle. The launcher on `HotkeyForm`, as axClipboard's:
  the field, the list, Enter and the paste (`ForegroundBefore`, keys through `SendInput`), the notices. The browser
  on `ItemForm`, as the item apps': `ReadLevel` gives the templates, `DetailOf` an item's document, `SaveFields`
  writes it.
- The window base holds the templates of TP-5.1 (`AxKitForm.Templates.cs`, shared on their second use, rule 4): a
  window names its field (`TemplateField`), the editor shell puts a template into its text.
- axWorkflow's step is one more line of its step table.

## 6. Design decisions

- **TP-D1 Ctrl+Shift+Right bracket** (the maintainer's keys of 2026-12-20; before them Ctrl+Shift+Semicolon, his
  choice and swap of 2026-11-23: "i think templates should be ctrl+shift+; since it will be used more"). Every
  system-wide key of axKit is on Ctrl+Shift with a punctuation key or Space (bundle AX-8.11): Space, Period and Slash
  are axOpen's, Semicolon and Apostrophe axHelp's, Comma axClipboard's, and the two brackets and Backslash axTemplate's
  (TP-D11). Apostrophe was axTemplate's first default and Semicolon its second; a settings file whose `hotkey` holds
  either is taken over to Right bracket as it is read (`TemplateSettings.RetiredDefaults`, TP-1.3).
- **TP-D11 Keys the user presses, not an expander that watches the typing** (the maintainer's decision of
  2026-12-19, for release 6.1). A text expander that reads every key typed was turned down as "too invasive": a
  process that watches all typing would see passwords and everything else, which axKit's own rules keep from
  anything but the window typed in. His words: "we should use a global hotkey to allow three operations: inject at
  the cursor and replace anything that is selected and that would open to a blank template search field, take the
  selection or the word that the cursor is in contact with and open the template search with the selection or word
  filled into the template search and replace the selection with the selected template, and having a single hotkey
  that replaces the selected text or cursor adjacent word with the best match if it exists. so the third one would
  not require the launch of the axtemplate search interface at all and would simply do the replacement ... or play a
  thunk if there is no match and speak no matching template." On the keys: "we want them to be next to each other
  and meaningfully related"; "the main way to do it is to use the template search and inject or search and replace
  and then on occasion i might just replace in place with the best match using [". The fourth key came the same day:
  "let us use ctrl+shift+] to add a new template from the selection or word that the cursor is on; i am not sure if
  we could just pop open the main axtemplate window in the add new template wizard to avoid creating a different
  window for quick add", and its two ways to end by saving: "maybe the axtemplate add new could include a button with
  hotkey to save and close axtemplate window alongside a button to just save and return to the template list?".
  So: Semicolon, Apostrophe and Left bracket sit together under the right hand, the lower pair opening the search,
  the upper key working without it, and Right bracket beside it makes a template. The words of no match were first
  heard by the launcher coming up with them; the maintainer, 2026-12-20: "it is a different thing than the search from
  selection and i do not want one key to have such a different interaction outcome; so make [ just fail or replace
  text, no other outcome". So Left bracket replaces or plays the sound of nothing found, and shows nothing (TP-4.10);
  its words waited for how axKit speaks from the background, his answer "Sound only for now", until his three
  decisions of 2026-12-21: the sound, then a Windows notification of the failure (bundle AX-7.3e). A reader's findings of the same day changed the first build, at the
  maintainer's word: the text in hand is read through UI Automation alone, as `{selection}` is (TP-4.2), and no copy
  key is ever sent in its place, since Ctrl+C on a row of axPass is Copy password, in axFile it copies files, in a
  terminal that is not on the console list it ends the running command, and it costs the user's clipboard; nothing is
  taken from a password field or a sensitive app's window (SR-104); the word is selected only right before the paste,
  after the one check of TP-4.10, so that nothing in the program changes until then; and Replace at once replaces
  only when one template is meant (a name that is the text, or the one name whose words start with its words), since a
  short word inside a name ("in" in "Link") once replaced the user's word with an unrelated template. No key that
  moves the caret or selects is ever sent to find a word.
  The keys of 2026-12-20. The maintainer, first: "i might want to just have the one that filters with the selection
  and i can hit backspace if i need to", and of the field, "i can also just pop it and start typing the template i
  want to use and the selected text if it is selected in the filter when it opens would go away"; his form's answer
  on what the search takes with nothing selected, "Merge, selection only"; then the keys: "i am tempted to use [ as
  replace in place selection or adjacent word and ] as template search from selection and \ as the make template from
  selection or adjacent word. that will give ; and ' for other things that will likely be more frequently used. i am
  tempted to make ; axhelp and ' axhelp with screenshot. it is just easier erhonomics for the most frequently used
  operation. then we can use , . / for other things. let us try it that way." So the empty search and the search
  with the text, two keys that did nearly the same thing, became one, Right bracket, which
  takes the selection alone through the same UI Automation take and shows the launcher with it, its field selected
  whole, or as it always was with no selection; Search with the selected text or word, its key, its setting, its
  menu item and its words are gone, and so are the words "No text taken: select it first" everywhere; New template
  moved to Backslash, right of Right bracket, so that the three sit side by side; and Semicolon and Apostrophe went to
  axHelp, whose Slash and Period went to axOpen's two keys of things to come (docs/axOpen/SPEC.md AS-4.4).
- **TP-D2 A template is an item; where it shows is its checks.** Not plain files, with the folder a file lies in
  saying where it shows: the maintainer wanted JSON, as axList, and the most reuse. An item brings
  the browser's fields, forms, undo and file handling with it, and a check per app says where it shows, in the
  file itself, with nothing to go stale. The price: a template's text is a JSON string, with its line endings
  written as `\n`, for whoever opens the file in an editor; the browser's Text field hides that.
- **TP-D3 Paste, not typed keys.** As axClipboard (CP-D3): pasting is the program's own command and takes the whole text
  at once, whatever its length and its characters. Typing key by key is slow, breaks on a keyboard layout, and in a
  terminal runs every line as it is typed.
- **TP-D4 The copy key only on Ctrl+Enter.** Reading another program's selection means sending it Ctrl+C. In a
  terminal that ends the running command, and everywhere it replaces what was on the clipboard for a moment. So
  Enter never sends it, and Ctrl+Enter is the user's word that it is wanted here. The keys that take the text in
  hand never send it either (TP-4.9, TP-D11).
- **TP-D5 The caret by Left keys.** The one way that works in a plain field of any program. It is exact where the
  program puts in what was pasted and nothing more; a program that indents or closes brackets by itself can land
  the caret a little off, and the guide says so. A template without `{caret}` sends no Left key.
- **TP-D10 The caret found by its mark** (the maintainer, 2026-11-23: "can you instead insert the full template and
  then search for each pattern to select it ... or place the caret there by deleting the content that is there?").
  The Left keys of TP-D5 go wrong two ways: a key the user still holds (Ctrl from the hotkey or from Ctrl+Enter)
  makes every Left a Ctrl+Left, a word, and a program that pastes slowly takes the Left keys before the paste. A
  program's own Find cannot be driven
  reliably, each has its own; UI Automation's text of the focused field can be searched in every program that
  gives it, which is the one NVDA reads, so the mark is found there (`AxKit.Forms/FocusedText`, shared with axList since 2026-12-21, the client's
  interfaces declared in code, no package). The mark's arrival also tells that the paste is in, so the clipboard
  goes back then. `{clipboard}` and `{selection}` are filled before the paste; a mark in the text
  after the caret (from the clipboard) sends the Left keys instead, and a mark not found within three seconds stays
  in the text, where the user finds it, and is logged.
- **TP-D6 The clipboard is given back.** A template put in should not cost the user what they had copied, and
  should not fill a clipboard history with templates. What is given back is the text the clipboard held when the
  launcher came up, so the copy that Ctrl+Enter makes in the other program is undone with it; a clipboard that
  held a picture or files then is not given back (the launcher takes only its text), and neither is a text that
  was copied as private (TP-4.3; decided by the assistant on 2026-11-27, for the maintainer to confirm: put back
  with its marks it would stay on the clipboard past the time its owner said it would be cleared, which axPass
  says aloud with every copy, and put back as plain text it would reach the clipboard histories; so a password
  costs the user a second copy, and nothing of it outlives its owner's word). The other program is asked
  to paste and cannot say when it has, so where no mark is searched for (TP-4.3) the text goes back after a wait:
  0.3 seconds after the paste key, then the Left keys, then the user's wait, 0.6 seconds unless the user chose
  another (TP-4.3; `LauncherForm.SettleMs`, `TemplateSettings.GiveBackMs`); where the mark is searched for and not
  found within three seconds, 0.3 seconds after that search (`LauncherForm.MarkMs`): a program slower than that pastes the
  old text, and the guide names Shift+Enter for such a one. The
  wait is the same every time, not a guess at the program (the maintainer's rule of no hidden thresholds is
  about behaviour the user sees differing by a measure; this is one fixed step). Open to his ear and his use.
- **TP-D7 A template is the user's own text.** axTemplate reads no template from outside its folder, takes none
  from an AI assistant, and runs nothing: it pastes. A template of several lines pasted into a shell runs them, as any
  paste of several lines does; F7 reads a template before it is used. The launcher's Put in and Put in, with that
  program's selection, are never run through axKit Tools (`CommandPalette.NeverForAxKitTools`): what they type into the program in front is the template filled with the clipboard's text and that program's
  selection, read after the launcher hides, which a question asked before could not show. Copy without putting in
  stays an act a tool may ask for: it only puts the filled text on the clipboard.
- **TP-D8 Two windows, one app.** The launcher and the browser do two jobs: one is called in the middle of other
  work and must be gone at once, the other is sat in. The bundle has both shapes, and axTemplate is the one app
  with a window of each; every other app is one window type (framework section 5). They are no second window in the
  sense of bundle AX-7.2, which rules out dialogs of an app's own: each is a whole window of a bundle type, as
  axHelp's small window and its conversation are.
- **TP-D9 Delete archives, and Ctrl+Z brings back** (the maintainer's answer of 2026-11-24: "make an archive
  directory just like we do with axlist so old items can be recovered"). The file is moved into `Archive` beside
  the templates, one move of `AxKit.Core/Changes`, so that the same Ctrl+Z takes it
  back with the check that nothing changed on disk since, and after the window closed the file is still there to
  move back in axFile. The undo of a move out of the folder reads the folder again (`TemplateStore.MovesAcrossFolders`).

## 9. Status

Built: everything sections 4 to 6 describe. The store, the finding and the settings have their tests (the store is
`AxKit.Core/TemplateStore`); the browser is `BrowserForm`, which a plain start shows; the launcher is
`LauncherForm`, behind Ctrl+Shift+Right bracket, which takes the selection with it (TP-4.9), with its two other keys
of TP-4.10 and TP-4.11 (the text in hand is
`TextInHand` and `FocusedText.InHand`, its check before a paste `FocusedText.SelectAndCheck`, the sensitive window
`AxKit.Core/SensitiveWindow`, the one template meant `TemplateMatch.Fitting`, the keys `TemplateSettings` and the hotkey
window's `ExtraHotkeys`; the form of a new template from the text is `BrowserForm` with a `QuickAdd`). The template goes on the clipboard marked against histories
(`AxKit.Forms/PrivateClipboard`), and the clipboard's text of before is given back only when nothing else was
copied since (`PasteTarget.GivesBack`); the keys go through `AxKit.Forms/KeySender`. The editors' Insert template
(axDown, axJSON; docs/axDown/SPEC.md AD-13.4) lists the templates checked for the app or for every axKit app, and
their Options, General, Templates in axTemplate opens the browser. The conversation windows (axChatCloud,
axTerminal, axCalc) have Actions, Insert template for their field, from the window base (`AxKitForm.Templates.cs`).
axWorkflow's step `template <name> [| <selection> [| <clipboard>]]` is `AxWorkflow.Core/TemplateStep`. The marks
and their code are `AxKit.Core/TextTemplate`, shared with the editors.

The window checks are `tests/scripts/axTemplate`, and axCalc's script `05-templates.txt` checks Insert template and
axWorkflow's step; what only a real front window shows (the paste, the caret, the clipboard, the selection) is
`tests/nvda-scripts/axTemplate-put-in.txt`. What every NVDA pass found is `docs/axKit/nvda-test-record.md`; what is
owed a hearing is what `tools\owed.ps1` prints. The keys of TP-4.9 to TP-4.11 are checked on the hidden desktop
through the start's door of TP-1.2 (`03-launcher.txt`: the field filled, Replace at once's sound of nothing found
and its words, said by a launcher on view and recorded as a notification's by a hidden one, the launcher left as it
was, shown or hidden, a match never pasted where the words have no place, Options, Hotkeys), what the window's code
must never do by `TakeInHandSourceTests`, and their taking of a text in another program in the NVDA pass
(`axTemplate-put-in.txt`), with Replace at once's notifications heard there (`axTemplate-background-words.txt`).

**Decided and not built** (the maintainer, 2026-12-25 and 2026-12-31; `docs/axKit/plan.md`, the permissions'
statement 75 and "The decisions of 2026-12-25"; `docs/axKit/trust.json`). Nothing above changes until it is built.

1. axTemplate and axPass join as axVault at layer e of phase 3, inside 6 (2026-12-31), before the KeePass format,
   which is after 6: the join needs the protected store of layer d
   and is designed first, for his review. Its templates then become databases of axVault, each encrypted or not
   (his answers of the evening of 2026-12-25: the database is the one unit of stored data, bundle SPEC.md
   AX-11.25): one that is not encrypted works from sign-in with no password, his everyday texts, and an
   encrypted one he opted in gives no rows until it is unlocked. No template and no folder has a state of its
   own, and the toggle on one template that was thought of that morning is dropped: a template that needs the
   password is moved into an encrypted database. Its command, its Start menu entry, its settings file, its documents, its window scripts and its row of
   `Dispatch.Apps` go into axVault's in one change, the three keys kept as they are.
2. Until that join axTemplate is an ordinary app, and its templates stay plain files in `Documents\axKit\Templates`
   (TP-2.1): his answer "Ordinary until the merge", given twice against the recommendation, which takes back until
   the join his answer of the same morning that axTemplate be a protected app like axClipboard. Under the permissions
   of phase 3 a program's change of a template is Edit here and Run commands (`docs/axKit/capabilities.json` D20, D30),
   and no inbox holds it (rule 6 of `docs/axKit/apps-of-7.md`, 2026-12-31). Until those permissions are built it stays
   as bundle `docs/axKit/mcp.md` MC-7.0 and MC-8 say.
3. Insert template leaves the other apps' menus in layer a of phase 3 (his yes of 2026-12-25, given after
   "Ordinary until the merge"): the editors' Insert template and the conversation windows' Actions, Insert
   template go, and a template is put in only through axTemplate's own launcher and its keys (TP-4.9 to TP-4.11).
   His two other answers of that morning, given for a protected axTemplate, take effect only at the join into
   axVault, by his yes of the evening of 2026-12-25: the windows left out of pictures of the screen, and no program
   changing a template.
4. Not decided: how a secret reaches a template. A query language of axPass is proposed, never decided, and
   moved out of 6 on 2026-12-25 (the table of trust, PR-1): the join does not need it. In axVault the clipboard does not
   serve for a password in the meantime (the maintainer, 2027-01-01; `docs/axPass/SPEC.md`, "In 7"). Three questions on the one app's rules for a password he answered on the night of 2026-12-25,
   yes to each (the table of trust, axPass): Replace at once never pastes a field of the type password; a
   password goes in only by a key of its own, and only into a field that says it is a password field; and each
   database has two opt-ins, one for the search key and one for Replace at once, both off at first.
5. The put-in is named once as a contract in phase 3, in layer c with the hotkey window's start, shaped to take
   rows from more than one source, so that the join does not build it again (the assistant's plan, from the
   analysis of the join).
