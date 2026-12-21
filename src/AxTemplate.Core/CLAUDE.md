# AxTemplate.Core, the pure code

Everything of axTemplate that needs no window. Unit tested in `tests/AxTemplate.Tests`. The spec is `docs/axTemplate/SPEC.md` ("SPEC.md" below); the windows are `src/AxTemplate`, with their own `CLAUDE.md`. The bundle rules are in the root `CLAUDE.md`.

## Commands

```
.\test.ps1 AxTemplate
```

## Where things are

- The store of templates is `AxKit.Core`'s, shared on its second use, the editors' Insert template (TP-5): `TemplateStore` with `Template`, `TemplateFile`, `TemplateList`, `TemplateFolder`, described in `src/AxKit.Core/notes/text-and-editors.md`. Its tests stay here, in `tests/AxTemplate.Tests`.
- `TemplateMatch` (TP-3.2, TP-3.3): the finding by words in the name or the text, names first; the order of an empty field, the ones used last first; what is said of a match and of none. `Fitting` and `Best` (TP-4.10) are Replace at once's choice: the name equal to the text, capitals aside, alone; else every name that has, for each word of the text, a word starting with it (a name's words are its runs of letters and digits); `Best` is the one when there is exactly one; with none or several nothing is replaced and the launcher plays the sound of nothing found, with no words (no sentence of no match is kept here since 2026-12-20). A word inside a word of a name fits nothing, a template's text is never looked at, and a text of several lines has none.
- `TextInHand` (TP-4.9; in `AxKit.Core` since 2026-12-21, shared with axTask, tested here): the text the three keys take from the program in front, with the blanks at its ends kept apart (`Lead`, `Trail`) and put back around the template (`Around`), `Whole` what its place must read back as before a paste; `FieldText` is what the search field gets (nothing for several lines) and `SaidAsShown` what is said then ("3 lines taken: ..." for several, nothing for one); `Taking` says whether a key takes the word at the caret where nothing is selected (`LooksForWord`: Replace at once and New template do, the search never); `TakeLine` is the log's line of a take with its milliseconds; `WordAt` finds the word at a caret in the text around it (letters, digits, marks, underscore; a hyphen or an apostrophe only inside a word). No sentence of nothing taken is kept since 2026-12-20. Tested in `TextInHandTests`.
- `TemplateSettings` (TP-1.3, TP-7.2): one settings file for both windows, on `AxKit.Core/HotkeySettings`: the hotkey, the search (Ctrl+Shift+Right bracket at first, `DefaultSearchHotkey`; its former defaults Semicolon and Apostrophe, axHelp's since 2026-12-20, taken over in `RetiredDefaults`), the two other keys that start from the text (`replaceAtOnceHotkey`, `newTemplateHotkey`, Ctrl+Shift+Left bracket and Backslash at first; New template's former Right bracket taken over to Backslash, `RetiredNewTemplateHotkey`; an empty text is a key turned off and stays off, a text that is no key the default, `HotkeySettings.KeyOf`), `searchWithTextHotkey` dropped on read and never written back (`Retire`), the hotkey windows' settings, the names used last, the browser's place. `TextInHandTests` and `TemplateTests` hold the reading of a file of before 2026-12-20, and `KeyTests` that no two background apps then ask for one key.
- `PasteTarget` (in `AxKit.Core` since 2026-12-21, tested here) with `LineBreaks` (TP-4.8): what the window in front does with a paste's line breaks, from its class names and style, and the question before several lines go into a terminal; and `GivesBack` (TP-4.3): whether the clipboard's text of before is put back after the paste, never a text that was copied as private. Tested in `PasteTargetTests`.
- The marks of a template's text are not here: `AxKit.Core/TextTemplate`, which the editors use too.

## Gotchas

- An item names its configuration under the key `schema` (`FlatItem.SchemaKey`), and a file without it is no item, so no template.
- A new app with a field to write in is added to `AppsWithField`, in the bundle's order of apps (a test holds the order); every folder gains its check the next time it is opened.
- A configuration that does not read is left as it is on disk, and the templates are read through the fields for no app, so the Title and the Text still show.
- `PasteTarget` (`AxKit.Core`)`.MadeOneLine`, `CopiedAsPrivate` and `MarksIn`: whether the filled text is made one line (a terminal without an answer included), whether it is copied as private, and how many caret marks a text holds. Tested in `PasteTargetTests`.
