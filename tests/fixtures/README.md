# Test fixtures

What the tests read as recorded or written input. Each folder below has its own page where it has one; the files of this folder itself are console recordings and one picture.

| Folder | Holds |
| :-- | :-- |
| `streams` | Claude Code's non-interactive stream, recorded by `tools/ClaudeProbe` through its whitelist: what axChatCloud's stream model is fed (`StreamModelTests`, `StreamReplay`); its README says what a file holds. |
| `records` | Lines in the shape of Claude Code's session file, written by hand but for one recorded file (its README). |
| `chat` | What a chat server answered, byte for byte, for axChatLocal (its README). |
| `item-script` | What axKit's own code for lists answered, for `ItemScriptTests`: recorded once on 2027-01-01 from `ListConfig`, `FlatItem`, `ItemFiles`, `ItemChange`, `ItemQuery` and `Timeline`, which go, and read through. `lists` are configurations; `file-names.json`, `new-item.json`, `set-refused.json`, `query.json` and `timeline.json` are answers, `{+3}` in them the day three days from the day of the run; `axkit-list 2.options.json` is the list format, a copy of the one in `docs/axKit`. |
| `pictures` | The test pictures of axHelp's screenshots, drawn by `tools/make-test-pictures.ps1`. |

## Console recordings

Each `*.vt` file is the raw byte stream that ConPTY emitted while running a shell as axTerminal starts it (`shell-*.vt`, `PtyCapture --shell`) or a full-screen program, recorded with `tools/PtyCapture`. The files are binary (control bytes, UTF-8 text) and are marked as such in `.gitattributes`. Never edit them by hand: cursor positions inside the stream depend on the exact text lengths.

`*.expected.txt` next to a recording is the transcript the parser must produce for it, as the reader sees it: one logical line per line. Tests fail when the two disagree.

Naming: `shell-<shell><version>-<cols>x<rows>.vt` for axTerminal's (`tests/AxTerminal.Tests/ShellFixtureTests`; `docs/axterminal/SPEC.md`).

Review every recording before committing it: folder paths include the user name, and output may quote files. Re-record from a neutral scratch folder rather than redacting bytes.

| File | Recorded | Program | Script | Shows |
| :-- | :-- | :-- | :-- | :-- |
| `shell-powershell5.1-240x50.vt` | 2026-10-18 from `C:\axit-fixture` (holding `a.txt`, `b.md` and `sub`) | Windows PowerShell 5.1 under axTerminal's launcher (`--shell powershell`), with NVDA running | `shell-powershell.script` | axTerminal: the warning that PowerShell turned PSReadLine off for the screen reader, the prompt with the OSC 133 marks and the 9;9 directory, `Write-Output hello`, a failing command (`cmd /c exit 3`, `D;3`), `Get-ChildItem -Name`, `Read-Host` answered with `y`, a three-line block ended by the empty line the console host wants, `cls` (cursor home, every row erased), a bare Enter (`D` without a code), `exit`. No personal data. |
| `shell-cmd-240x50.vt` | 2026-10-18 from `C:\axit-fixture` | Command Prompt 10.0.26200 under axTerminal's launcher (`--shell cmd`) | `shell-cmd.script` | axTerminal: cmd's banner, the prompt with the marks through `PROMPT` (`D` never carries a code), `echo hello`, `cmd /c exit 3`, `dir /b`, `set /p` answered with `y`, `cls` (home, rows erased, then `ESC[3J`), a bare Enter, `exit`; cmd prints an empty row before every prompt. No personal data. |
| `shell-bash5.2-240x50.vt` | 2026-10-18 from `C:\axit-fixture`, with `HOME` set to a folder whose `.config/git/git-prompt.sh` holds `PS1='$ '` | Git Bash 5.2 (Git for Windows) under axTerminal's launcher (`--shell bash --env HOME=…`) | `shell-bash.script` | axTerminal: the prompt with the marks through `PROMPT_COMMAND` (`D` with the exit code from the second prompt on, the 9;9 directory as a Windows path), `echo hello`, `(exit 3)` (`D;3`), `ls`, `read -p` answered with `y`, a three-line `for` loop with `> ` continuation rows, `clear` (home, erase, `ESC[3J`, then every row cleared), a bare Enter (`D` with the last code again), `exit` (bash prints `logout`). No personal data: the prompt is `$ `. |
| `fullscreen-edit1.2.1-120x30.vt` | 2026-11-25 from a scratch folder holding `notes.txt` (three lines) | Windows' `edit` 1.2.1, a full-screen program, through PtyCapture (not axTerminal's launcher) | `fullscreen-edit.script` | axTerminal's screen view (SPEC.md AT-9): the alternate screen, mouse and focus reporting, the colour questions left unanswered (`edit` goes on after about four seconds), a line typed, the File menu opened (its box one background, the selected entry another) and closed, Ctrl+Q and N, exit 0. |

`*.vt.chunks.txt` next to a recording lists the chunk boundaries (`offset length elapsedMs`), so a test can replay a recording chunk by chunk with the app's timing: in AxKit.Tests `ScreenPageTests` (`fullscreen-edit`), and in AxTerminal.Tests `ScreenViewTests` (`fullscreen-edit`, through the shell's model) and the shell fixtures' tests.

## Other files

- `picture-text.png` (2026-11-09): a picture drawn with two lines of text, "Hello from axKit" and "Second line 2026", for axRead's picture renderer (`tests/AxRead.Tests/PictureTextTests`): Windows' reader must find both lines when this Windows has a recognition language.
