# AxClip.Core, the pure code

Everything of axClip that needs no window. Unit tested in `tests/AxClip.Tests`. The spec is `docs/axClip/SPEC.md` ("SPEC.md" below); the window is `src/AxClip`, with its own `CLAUDE.md`. The bundle rules are in the root `CLAUDE.md`.

## Commands

```
.\test.ps1 AxClip
```

## Where things are

- `ClipEntry` (SPEC.md CP-2.5): one item, its text and time; `Label` (the first line with text, its spaces run together, cut at 120 characters, ", N lines" after it) and `LineCount` (from the first line to the last, blank ends left out).
- `ClipHistory` (CP-3.2, CP-2.3): the items newest first; `Add` moves a text kept already to the top and keeps 200; `Remove`, `Clear`; `Find` through `AxKit.Core.TextMatch` (every word, case and accents folded away), newest first; `Spoken` and `Nothing` for the announcements.
- `ClipPolicy` (CP-3.1, CP-D2): `Keeps` from the text, the excluding formats, the value of `CanIncludeInClipboardHistory` and the pause; the format names are here, the reading of them is the window's.
- `ClipSettings` (CP-6.1): the settings file, on the bundle's `HotkeySettings` (the hotkey, Ctrl+Shift+Comma by default since 2026-11-24, with Windows+Alt+V, the default until 2026-11-14, Ctrl+Shift+Semicolon, until the swap with axTemplate of 2026-11-23, and Ctrl+Shift+Apostrophe, given to axAutomate's launcher on 2026-11-24, as `RetiredDefaults`, taken over on loading, CP-D1; Start with Windows, Say the first match while typing; since 2026-11-09). No history: it lives in memory only (CP-3.4, CP-D5, the maintainer's decision of 2026-12-03, which removed Keep history between runs, the encrypted items, the 8 MB limit and the sentence for a kept history not read). `Load` removes what a version up to 5.10.0 kept: `Sanitize` retires the two `RetiredMembers` (`keepHistory`, `protectedHistory`) on every read, a change's fresh read included, so they are never written again; when the file held either and the load read it (bundle AX-5.3: a load that could not read writes nothing), one `SettingsFile.Change` writes the file without them and the copy beside it (`.bad`) is deleted; `KeptHistoryRemoved` when a history was held (`protectedHistory` a text with something in it) and the change was written, and the window says `KeptHistoryRemovedText` once. A change not written is logged and comes again at the next start.
