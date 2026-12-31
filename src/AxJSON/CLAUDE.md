# axJSON, the window

The window side of axJSON: an `EditorApp` record for the bundle's text editor shell (`src/AxKit.Forms/TextEditorForm`), the key table and the texts. The pure code (the JSON outline, the formatter, the options, the moves and their words) is `src/AxJSON.Core`, with its own `CLAUDE.md`. The spec is `docs/axJSON/SPEC.md` ("SPEC.md" below); the guide `docs/axJSON/user-guide.md` is embedded by `AxJSON.csproj`; the manual test plan is `docs/axJSON/nvda-test-plan.md`. The bundle rules are in the root `CLAUDE.md`.

## Commands

```
.\run.ps1 -App json C:\path\to\settings.json   # build AxKit and start axJSON on the file (close a running AxKit first)
.\run.ps1 -App json                            # axJSON with an empty document
dotnet build AxKit.sln
.\test.ps1 AxJSON
```

## Where things are

- `AxJSONApp`: the entry point `Run` that axKit's `Program` calls (bundle AX-1.7), one call into `AxKit.Forms.EditorHost.Run` with `App`, axJSON's `EditorApp` record: name, verb, settings file (`axJSON.json`), file filter (`.json`, `.jsonc`), F1 text, guide, the JSON key pairs, the JSON resources pages, and the Format command (`AxJSON.Core.JsonFormat.Apply` as an `EditorCommand`).
- `AxJSONKeys`: the window's keys (SPEC.md AJ-2.2, AJ-2.3): the shell's through `EditorKeys.All`, then Ctrl+K key, Ctrl+J object, Ctrl+L array, Ctrl+I item, Ctrl+E error (Ctrl+Shift for the previous one), Ctrl+R format; `Jumps` pairs each kind with `JsonOutline`'s next and previous functions, for the editor and every notice text. `All`, for the collision test, is made from `App` (the shell's keys, the jump pairs, every command with a key by its label), so a key is added to a command and nowhere else.
- The options (SPEC.md AJ-5): `App.Offers` holds four `EditorOffer`s on Ctrl with a letter (AJ-5.1b; Alt with an arrow is axJSON's own moves, AJ-6): Choose a value (`AxJSONKeys.ChooseValue`, Ctrl+P), Next value and Previous value (`NextValue`, `PreviousValue`, Ctrl+D and Ctrl+Shift+D, the value changed in line), Add a member (`AxJSONKeys.AddMember`, Ctrl+M), each `AxJSON.Core.JsonOffers` as the shell shows it (`Shown`, `Stepped`); `ReadLinked` reads the file an item's `"schema"` names: `JsonOffers.ReadLinked` with `LocalPaths.IsLocal`, beside the document, on a drive of this computer only and at most 1 MB, tested in the Core. The list, the edit as one undo step and the words are the shell's (`TextEditorForm.RunOffer`).
- The moves and jumps by value (SPEC.md AJ-6): `App.Moves` (`MoveCommands`, Actions, Move) holds twelve `EditorChange`s, Alt with Up, Down, Page Up, Page Down, Right and Left on the value the caret is in and Alt+Shift with them on its parent (`AxJSONKeys.ValueUp` to `ParentOut`), each a function of `AxJSON.Core.JsonMove` made a `TextEdit` with its edge flag (`Edit`), each `AtCaret` (given the caret, whichever end of a selection it stands at); `App.Places` (`SiblingPlaces`, Navigate) holds six `EditorPlace`s on the bundle's line and paragraph keys (`AxJSONKeys.PreviousSibling` to `LastSibling`, written out as key values: a key table names no `BundleKeys` text key, `TextBoxTests`), and `App.StructuredFile` is `JsonOutline.IsJsonFile`, so that the shell gives them the text's place in a JSON file alone. Add a member's mnemonic is A, M being the Move submenu's.
- `HelpText`: the F1 text and the embedded guide; About is the bundle's (`AxKit.Core.BundleAbout`).
- The window, the menus, the files, find, go to line, the notices and the update flow are the shell's: see `src/AxKit.Forms/CLAUDE.md` and `src/AxDown/CLAUDE.md`; axJSON adds nothing to them but data.

Structured mode (SPEC.md AJ-3, a form of real fields from templates) is not built; raw mode is version one (AJ-D3).
