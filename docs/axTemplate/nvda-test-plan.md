# axTemplate NVDA test plan

Run with NVDA before a release, after `.\run.ps1 -App template`, with axDown open on a scratch file. Every step says what NVDA should read; a step that reads differently is a defect. The specification is `docs/axTemplate/SPEC.md` (TP-n.m). Sections 1 to 6 are the browser, 7 to 9 the launcher; `tests/scripts/axTemplate` runs them too, but for the paste into another window (8.1), which `tests/nvda-scripts/axTemplate-put-in.txt` runs with NVDA.

The steps change your own templates' folder: use a template made for the test, and delete it at the end.

## 1. Start (TP-1.1, TP-8.1, TP-8.2)

1. Start axTemplate: NVDA reads the title "Templates, axTemplate, <the templates folder> (axKit Tools: none) window", then "Templates, N templates, list" and the first template's name; with no template, the line "No templates yet: Ctrl+N makes one". Nothing else is spoken.
2. Help, Keyboard shortcuts: the keyboard shortcuts as a notice; Escape closes it and the list has the focus again.
   F1: the command palette, Down reads the rules of the keys; Escape.
3. Alt+F4 closes the window without a question.

## 2. A new template (TP-8.4)

1. Ctrl+N: the form's sound, "New template, form", then "Type the title, edit": the template's whole form, empty. Type `Thanks`, Enter: "Added Thanks", and the list is on Thanks. Again Ctrl+N: Tab to the Text, type a line, Ctrl+Space: "Navigation mode"; T: the focus on the title; 2: on the Text; Enter: "Edit mode"; Escape leaves, nothing added.
2. Ctrl+N, type `thanks`, Enter: "There is a template called thanks already", the notice still open. Escape: the list, on Thanks.

## 3. The fields (TP-8.3, TP-2.2, TP-2.3)

1. Enter on Thanks: the form of all its fields, "Fields of Thanks, form", the focus on "Type the title, edit". Tab: "Type Text; Enter makes a new line", a field of several lines. Type `Thank you, {clipboard}.{caret}`, Ctrl+Enter: "Saved", and the form closes.
2. Tab: the pane, "Title, text, Thanks". Down: "Text, long text, Thank you, {clipboard}.{caret}". Enter: the form again, the focus in the Text. Ctrl+Up: "Type the title"; Ctrl+Up again: the edge sound, the focus still there. Ctrl+Down twice: "Check the ones that apply". Ctrl+Space: "Navigation mode"; A: "axJSON, not checked"; Space: "checked"; 1: "Type the title"; Down, Enter: "Edit mode", the focus in the Text.
3. Ctrl+Down, Shift+Tab: "Uncheck all, button"; Space: "None checked"; Shift+Tab: "Check all, button"; Space: "All 8 checked". Escape: the form closes with nothing saved, the pane on Text. Down: "axDown, check, not done"; Down: "axJSON, check, not done"; Space: "axJSON, check, done".
4. Escape: the list, on Thanks. Ctrl+Enter: "Copied"; pasting in axDown gives `Thank you, .`

## 4. Rename, delete, undo (TP-8.4)

1. F2, type `Thank you note`, Enter: "Renamed Thank you note", the list on it.
2. Delete: the notice "Archive Thank you note?" with "It moves to the Archive folder beside your templates, where axFile finds it; Ctrl+Z brings it back while this window is open." Enter: "Archived Thank you note"; the file is in the Archive folder.
3. Ctrl+Z: "Undone: Archived Thank you note", the list on it. Ctrl+Z again: "Undone: Renamed Thank you note", the list on Thanks, its Text as it was.
4. Tab: the pane, "Title, text, Thanks". Enter: the form, "Fields of Thanks, form", the focus on "Type the title". Ctrl+A, type `Greeting`, Ctrl+Enter: "Saved", and the form closes; the file is renamed with it. Escape: the list on Greeting.

## 5. Several at once, and reading again (TP-8.2, TP-8.5)

1. With three templates: Space on two of them, each "…, selected". Delete: "Archive 2 templates?"; Enter: "Archived 2 templates". Ctrl+Z: "Undone: Archived 2 templates", both back.
2. F5: "Refreshed: Templates, 3 templates".
3. Ctrl+J on a template: axJSON opens its file. Change its Text there, save, and come back to axTemplate: the pane shows the new text without a key.

## 6. A file that is no template (TP-2.4)

1. Put a file `broken.json` holding `[1, 2]` into the templates' folder, F5: the list has "broken, not a template".
2. F2 on it: "Not a template: Ctrl+J opens the file in axJSON to mend". Tab: its details say the same.
3. A template whose file holds a value no field names: its pane ends with "1 more field kept: …".

## 7. The launcher and its hotkey (TP-1, TP-3)

1. With axTemplate's browser started once, and closed again: in axDown, nothing selected, Ctrl+Shift+Right bracket: "axTemplate (axKit Tools: none) window, Search templates, edit", the field empty, nothing more said. Escape: the launcher hides and NVDA reads axDown; typing goes there.
2. Ctrl+Shift+Right bracket, Down: the second template, "…, 2 of N". At the last one, Down plays the low edge sound and reads it again. Ctrl+Home, Ctrl+End: the first and the last.
3. Type a word that only one template's text holds: after a moment that template, "…, 1 of 1". Type a word nothing holds, Down: "No template matches …".
4. Ctrl+Shift+Right bracket while the launcher shows: it hides. Alt+F4 in the launcher: it hides, it does not end; the hotkey brings it back.
5. Listen for how long the launcher takes to come up in Notepad, in Word and in a web page with a selection, and with none, against how it came up before (the log line "A text in hand taken through UI Automation in N ms" gives each read's time).

## 8. Using a template (TP-4)

1. In axDown, put the caret on an empty line. Ctrl+Shift+Right bracket, type the start of a template's name, Enter: the launcher hides, NVDA reads axDown, and the template's text is pasted at the caret.
2. Copy a word in axDown, then use a template whose text holds `{clipboard}`: the word stands in its place. Ctrl+V afterwards pastes the word again: the clipboard was given back.
2a. Use a template whose text holds `{caret}` in its middle, then type a letter: it lands where the mark was.
2b. Select a word in axDown, Ctrl+Shift+Right bracket: the word is in the field, selected. Type `link` (it replaces the word), a template whose text is `[{selection}]({caret})`, Enter: the word is now in square brackets, and what you type goes between the round ones. Again with Ctrl+Enter in place of Enter: the same, and no copy key is pressed. In a program that shows screen readers no text, select a word, Ctrl+Shift+Right bracket: the field is empty; Ctrl+Enter copies the selection there first, as before.
2c. With axClipboard running: after any of these, Ctrl+Shift+Comma: the template's text is not among axClipboard's items.
2d. A new template, with no text yet: Enter says "… has no text yet: Ctrl+B opens the browser, where it is written", and the launcher stays.
3. Ctrl+Shift+Right bracket, a template, Shift+Enter: the launcher hides and NVDA reads the window you were in; nothing is said by the launcher and nothing is pasted; Ctrl+V in axDown pastes it.
4. F7 on a template: the notice titled with its name and "1 line" or its count, the text with its marks; Escape.
5. Ctrl+Shift+Right bracket with nothing selected and nothing typed: the template used last is first.

## 9. The browser, settings and the rest (TP-4.6, TP-7)

1. Ctrl+B in the launcher: it hides and the browser opens, "Templates, axTemplate, <the templates folder> (axKit Tools: none) window".
2. Options, Hotkeys, Search in the launcher: the notice that takes the next key; press Ctrl+Alt+Shift+T, Enter: "Hotkey Ctrl+Alt+Shift+T", and the new key shows the launcher. Set it back to Ctrl+Shift+Right bracket.
2a. Options, Hotkeys, Replace at once: "Press the key for Replace at once, with Ctrl, Alt or the Windows key, then Enter. Now: Ctrl+Shift+Left bracket." Press Ctrl+Shift+Backslash, Enter: "Ctrl+Shift+Backslash is the key of New template from the selected text or word already", and nothing changed. Again, Turn it off: "Replace at once: no key", and Ctrl+Shift+Left bracket in axDown does nothing. Set it back. Options, Hotkeys holds three items: Search, Replace at once, New template from the selected text or word.
3. F1 in the launcher: the command palette with its own keys, Ctrl+B among them; the shortcuts name the launcher's key with the selection and the two keys of section 10; Escape.
4. Session, Quit axTemplate: the launcher ends, and the hotkey does nothing until axTemplate is started again.

## 10. The three keys that start from the selected text (TP-4.9 to TP-4.11): Right bracket, Left bracket, Backslash

Templates for these steps: "Sprint notes" (text "Sprint notes for this week"), "Thanks" (text "Thank you very much"), "Thank you all" (text "Thank you all for coming"), "Link" (text "[{selection}]({caret})"). Each step is done in Notepad, in a field of a web page in the browser, in Word when it is installed, and in an axKit field (axDown's text, axList's form), and once in a terminal. Before each, copy a word of your own: the clipboard must hold it afterwards, since these keys never write it.

1. The search with the selection: type "sprint" in Notepad and select it. Ctrl+Shift+Right bracket: the launcher comes up with "sprint" in its field, selected, and Sprint notes first. Enter: "sprint" is replaced by "Sprint notes for this week", with the sound of success (the short swoop down and the small bell, TP-4.1) and no words. Again, Backspace (the field empty, every template listed), Thanks, Enter: the selection is replaced by "Thank you very much". Again, then Escape: the text is as it was, nothing selected anew. With the caret at the end of "sprint" and nothing selected: the launcher comes up empty, and Enter puts the template in at the caret, "sprint" left as it was. Select a long text in Word and press Ctrl+Shift+Right bracket twice quickly: if the second press comes while the first still reads, the refused sound alone, no words, and the launcher comes up once (TP-4.9); listen for whether the sound is right there.
2. Select two words, Ctrl+Shift+Right bracket: both words in the field. Select two lines: "2 lines taken: the template you choose goes in in their place", the field empty; a template replaces both lines.
3. Replace at once: type "sprint", Ctrl+Shift+Left bracket: no window, "sprint" becomes "Sprint notes for this week", NVDA reads the program you are in. You hear the sound of success, a short swoop down and a small bell, and no words (Enter in the launcher plays the same sound once its paste went out, TP-4.1, 2026-12-21: hear it with the search's Enter in step 1). Type "zzz": the sound of nothing found, then NVDA reads a Windows notification, "No matching template", after whatever Windows and NVDA say before it (note it: the app's name, the program's): no launcher, NVDA still in the program, its text unchanged and nothing selected (a letter typed next goes after "zzz"). Type "week" (only Sprint notes' text holds it) and "in" (inside "Link"): the same. Type "thank": Thanks and Thank you all both fit, so nothing is replaced: the same sound, then "Several templates match", no launcher. On an empty line: the same sound, then "No text taken". Windows+N: the notification centre holds those sentences under axTemplate's notifications, and never a word you typed; they stay until you clear them. Win+B, then the hidden icons: axTemplate's icon is there, and pressing it does nothing. Turn on Do not disturb and press the key on "zzz" again: the sound alone, the notification only in the centre. Listen for whether the sound and then the words tell you enough, and whether what is said before the words is too long.
3a. The check before the paste, where a field moves its selection as it comes to the front (a dialog's edit field, which selects all of its text): type two words there and select the second, Ctrl+Shift+Right bracket, a template, Enter. Either the second word is replaced, or "Not put in: the place of the text changed" is said and the field is as it was; never the whole field replaced. The same with Ctrl+Shift+Left bracket on a word a template is named by: the word replaced, or the sound of nothing found and the notification "Not put in: the place of the text changed", no launcher, and the field as it was.
4. New template: select a sentence, Ctrl+Shift+Backslash: the window comes up already in its form: its title "Template from your text, axTemplate", then "Type the title", then the form's sound and "New template, form", and nothing of the list, no row, no "Reading the templates"; the Text holds the sentence. With nothing selected in a field without text: the same, the Text empty, nothing more said. Type a name, Enter: back in the program, the caret where it was, nothing of the list heard as the window closes, and the template is in the launcher. Again, Alt+S: the list is read ("Templates", the count, the new template's row), then "Added" and its name; NVDA's title key says "Templates, axTemplate". Again, Escape: back in the program and nothing added. Listen for whether the title is the right words, and for the chime of a notice that came by itself, which the form has since it comes after the folder's read.
5. In a terminal, each of the three keys: nothing taken (the search: the launcher empty, no words of it; Replace at once: the sound of nothing found and the notification "No text taken", no launcher; New template: its form with an empty Text, no words of it), and the running command goes on (no key was pressed in it).
6. In a program with no text for screen readers, with or without a selection: the same, and Ctrl+V pastes the word you copied. In a password field (a web page's, Windows' own): the same, whatever is typed there.
7. In axPass on an entry's row, and in axClipboard and axChatLocal: the same; in axPass no password is copied (Ctrl+V pastes the word you copied). "No text taken" comes only from Replace at once, by its notification.
8. The take is the bundle's one take since 2026-12-22 (bundle AX-8.11a, the launch sequence, docs/axKit/framework.md FW-6.5): steps 1 to 7 hear the same as before. The automated part, the launcher brought up with words and with none, is `tests/scripts/axTemplate/07-the-selection-searched.txt` and `08-no-selection-field-empty.txt`; what NVDA says once the words are in the field is `tests/nvda-scripts/axTemplate-selection-searched.txt`.

By ear, and the maintainer's: how the launcher comes up over other programs, whether the paste lands every time, the keys Ctrl+Shift+Left bracket, Right bracket and Backslash side by side under the fingers.
