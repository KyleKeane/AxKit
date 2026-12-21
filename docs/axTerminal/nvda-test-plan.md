# axTerminal NVDA test plan

The files for this plan are in `manual_tests/axTerminal`, made and reset by `.\manual_tests\prepare.ps1 axterminal`; its `_main.md` says which folder or file each section uses.

Manual checks with NVDA running, before a release that changes axTerminal (`docs/axTerminal/SPEC.md`). Each line is what to do and what must be heard.

## 1. Start (AT-1, AT-2)

- `axterminal C:\src\myproject` (or Start menu, axKit axTerminal): NVDA says the window ("myproject, axTerminal, C:\src\myproject, PowerShell (axKit Tools: none) window"), then "Command, edit, multi line". After a moment: the ping and "Ready".
- Alt+2: "Terminal". The first lines: a system line "Shell started: Windows PowerShell in …" and, with NVDA running, PowerShell's line that it turned PSReadLine off. No prompt row anywhere. Alt+1: "Command". No menu opens and Windows makes no sound for Alt and the number, in the field as in the view; the menu bar stays closed when Alt is let go.
- NVDA+End (the status bar): "Idle" and the prompt text "PS C:\src\myproject>".
- F7: "Idle, PS C:\src\myproject>".
- A command handed over (AT-1.5a): `axterminal C:\src\myproject --command Write-Output "It's two words"`: NVDA says the window, then the field under its caution, "Command, put here by another program and not sent. axKit checked nothing of it: read it, and press Enter only if you want to run it, edit, multi line", with the line `Write-Output 'It''s two words'` after it; the caution is spoken once, as the field's name, and not a second time as an announcement. Alt+2 shows the system line "A command is in the command field, not sent. ..."; nothing was sent: Alt+3 says "No output yet". Alt+1: the field under its caution again. Type a letter, Alt+2, Alt+1: "Command, edit"; Backspace, Alt+2, Alt+1: the caution again. Enter: "Sent", then "Done"; the output is "It's two words"; Alt+1: "Command, edit". The runner's scripts are `tests/scripts/axTerminal/13-handed-command.txt` and, for NVDA's own words, `tests/nvda-scripts/axTerminal-handed-command.txt`.

## 2. Commands (AT-3, AT-5)

- Type `Write-Output hello`, Enter: "Sent" with its note; a tick; the chime and "Done". Alt+3: "Output 1 heading level 1"; Down: "hello". Shift+I: "Input 1 heading level 1"; Down: "## Folder"; Down: the folder; Down: "## Command"; Down: "Write-Output hello". `2`: "Folder heading level 2"; `2`: "Command heading level 2". Options → Text → Markers in the text off: Up and Down read "Input 1" and "Folder" without the hashes, `h` still says "heading level 1"; on again.
- `cmd /c exit 3`, Enter: "Failed, exit code 3". `Get-ChildItem`, Enter: ticks, "Done"; Alt+3 and read down: the listing, no prompt rows.
- `Read-Host "Continue? (y/n)"`, Enter: after two seconds of quiet, the question chime and "Asks: Continue? (y/n):". Type `y`, Enter: "Sent", then "Done"; the terminal shows the question row with the answer, then `# Input 2` with y.
- Type `if ($true) {`, Shift+Enter, `"yes"`, Shift+Enter, `}`, Enter: "Done"; Alt+3, Down: "yes"; no `>>` rows.
- Type `echo secret`, then Alt+A, W (Actions, Send without recording): "Sent, not recorded"; no Input line for it; Alt+Down does not list it. The same with `Start-Sleep 5`, then NVDA+End: "Running: a command sent without recording"; F7 says the same, not the command. The menu item shows no key.
- Type `echo main`, Ctrl+Enter: "Sent", as Enter; an Input line for it, and Alt+Down lists it. Alt+2, Ctrl+Enter in the terminal: the edge sound, nothing sent.
- Alt+Down: "Recent commands, list" with the newest first; Down, Enter: the command is in the field ("Command" with the text); Alt+Down, Escape: back in the field.
- In the terminal, on a command line, Enter: "Line copied", the focus in the field with the line.
- `Get-Content forged-marks.txt; Start-Sleep 5`, Enter (security rule SR-73): the file's line is read, no "Done"
  and no question chime at once; NVDA+End: "Running: …" and the folder still `start-here`; "Done" only after the five
  seconds.
- `Start-Sleep 30`, Enter; NVDA+End: "Running: Start-Sleep 30"; F7: "Running: Start-Sleep 30, n seconds, …"; Ctrl+I: "Interrupt sent", then "Done" or "Failed". Shift+Escape: "Escape sent".
- Options, Speech, Speak output: all lines; `Write-Output hello`, Enter: "Done. hello" as one utterance, with the chime; `Get-ChildItem`, Enter: "Done", then the whole listing, none of its rows before the word. Options, When a command is done, Announce "Done": "Announce Done, not checked"; `Write-Output again`, Enter: the chime and "again", no "Done"; `cmd /c exit 3`: "Failed, exit code 3" all the same. The switch on again: "Done. …". Speak output back to none. The runner's script is `02b-speak-output.txt`.
- Options, Sounds, Background music while a command runs on; `Start-Sleep 5`: the music plays until "Done". Ctrl+M: "Background music off" (Ctrl+Space until 2026-11-15).
- The mode key (bundle AX-8.13): type `echo one`, then Ctrl+Space: "Navigation mode", and F9 ends in "field in navigation mode". A letter that is no jump: a wooden bonk, nothing typed; Enter: the edge sound, nothing sent; h with no heading in the field: a low buzz, then "No next heading"; Ctrl+Up: the caret to the start of the line, no command from the history. Alt+2, Ctrl+Space: "Read only: there is no edit mode here". Alt+1, Ctrl+Space: "Edit mode"; typing types again.

## 3. Shells and folders (AT-1.2, AT-1.6)

- New line (bundle AX-7.8): Shift+Enter in the command field says "new line", Enter, which runs the command, does not; axDown's plan, step 2.5a.

- Ctrl+N: the notice "New session", its text, "Folder: …", Choose folder button, the Shell group with the radio buttons and Custom, Start session and Cancel. Choose Command Prompt, Enter: "New session in …"; the window empties; "Ready"; the title ends ", Command Prompt"; `echo hello`, Enter: "Done" (no code). Alt+S, W: the Switch shell submenu, Command Prompt checked; choose Windows PowerShell: "Windows PowerShell", a system line, "Ready", the transcript kept.
- Alt+S, W, G: "Git Bash", the status bar shows the prompt, ending in `$` (Git Bash's prompt is its whole PS1, "user@host MINGW64 /path $"), the title names the folder and Git Bash, nothing of the prompt in the terminal. `ls`, Enter: the listing, then "Done". `(exit 3)`, Enter: "Failed, exit code 3". `cd ..`, Enter: the title follows. F7: "Idle, Git Bash, $". Alt+S, W: back to the shell you had.
- `cd ..`, Enter: the title and the status bar name the parent folder. F8: its full path. Alt+S, I, File Explorer (no key; Ctrl+W until 2026-11-26): File Explorer opens on it. Alt+S, I, C: axChatCloud opens on it; Alt+W, O, 1: back.
- Ctrl+Shift+R while idle: "Restarting", a system line, "Ready", the transcript kept. While `Start-Sleep 30` runs: the notice "Restart the shell?"; Escape keeps it; again, Enter: restarts.
- Session, Open recent folder: the folders as "1. name (path)"; Enter on one: a new session there.
- `exit`, Enter: "The shell ended"; the system line; Enter in the field: "The shell ended. Ctrl+Shift+R starts it again"; Ctrl+Shift+R: "Ready".
- Shells of your own (AT-1.6a; script `08-user-shells`): Alt+S, A: the form "Add a shell", the focus in the field "Type the shell's name", then the form's sound and "Add a shell, form" (its explanation on F7); Enter on it empty: the edge sound and "Type a name"; `Command Prompt`, Enter: "A shell named Command Prompt is already there"; Ctrl+A, `Test cmd`, Enter: "Type the command line", the focus now in the field "Type the command line that starts it", the form still open; `cmd.exe /k`; Tab: Add; Tab: Cancel; Shift+Tab twice, Ctrl+Enter: "Added Test cmd". Alt+S, W: "1. Test cmd (cmd.exe /k)" after Git Bash; Enter on it: "Test cmd", the title ends ", Test cmd"; `echo hi`, Enter: "hi" in the terminal. Ctrl+N: the Shell group has Test cmd selected, before Custom; Escape. Close and start axTerminal again: Test cmd starts. Alt+S, W, R: "1. Remove Test cmd"; Enter: "Removed Test cmd", then the default shell's name; the title ends ", PowerShell 7" or ", Windows PowerShell"; Alt+S, W, R: "No shells of your own yet"; Ctrl+N, Tab to Custom: its command line is what it was. A name with an ampersand (`R&D`, line `cmd.exe /k`): Switch shell shows "R&D", the New session radio button reads "R&D".

## 4. Text, notices, the Window, axKit and Help menus (AT-4, AT-6)

- `cls`, Enter: "Done"; the lines before stay; `echo after`, Enter: "after" at the end. Ctrl+Shift+Delete (Ctrl+L until 2026-11-26): "Cleared"; the terminal is empty; the next command's lines come as the first.
- m on a line: "Bookmark 1 added"; k from the top: "Bookmark 1, …". Ctrl+F, text, Enter: the line; F3: the next; "Not found" otherwise.
- Ctrl+S: the file picker with a name `axterminal-<date>.md` in the current folder; save: "Exported"; the file holds the Input and Output lines as Markdown headings.
- Help, Keyboard shortcuts: the shortcuts as a notice; h moves by its headings; Escape closes it. Help, User guide
  likewise. F1: the command palette, Down reads the rules of the keys; Escape.
- Alt+F4 while `Start-Sleep 30` runs: the notice "A command is still running"; Escape keeps it; Alt+F4, Enter: closes.
- After I accept all terms, install and restart (Help, Check for updates) while a command runs: the notice says the updated axTerminal starts again; Escape (Keep running): "Update installed. It starts with the next axTerminal", the command keeps running; the window closed later does not restart by itself.
- Alt+W: the Window menu as in every window; Access layers lists axTerminal; Open windows lists the other axKit windows.

## 5. A full-screen program, the screen view (AT-9)

In a folder with a short `notes.txt` (the runner's script is `tests/scripts/axTerminal/14-screen-view.txt`):

- `edit notes.txt`, Enter: "Sent", then the text's sound and "Screen of edit" with NVDA's words for a read-only text ("edit, read only"), and the line the cursor is on, "1 │ First line …" (NVDA names the vertical line). Nothing is said of the menu bar, the scroll bar or the status line by itself. NVDA+End: "Keys to edit". edit takes keys at once: axTerminal answers its colour questions (AT-9.10).
- End, then type ` More`: each letter echoed by NVDA as typed; Down and Up: NVDA reads the line the cursor lands on, the program's own line, and not the one before it (the caret follows the cursor after edit redraws; whether NVDA reads too early is the point of this step).
- Ctrl+Space: "Reading the screen", NVDA+End says it too. Ctrl+Home: the menu bar's row; Down through the screen: the rows as drawn; edit's cursor did not move (Ctrl+Space again: "Keys to edit", and Up or Down read edit's line, not where you read).
- In reading the screen, Alt+1: "Screen of edit. The terminal and the command field come back when edit leaves the whole screen", the focus where it was. Ctrl+F, type `More`, Enter: the match selected on its row, as NVDA reads a selection; F3: the same match again ("wrapping once"); Ctrl+F with a word not there: "Not found".
- Alt+F: the File menu opens; "New File, Ctrl+N" said once by itself, after NVDA's line. Down: the next entry said, once. Hold still: nothing more, also while edit redraws. Escape: the menu closes, nothing said. Alt+F again: "New File, Ctrl+N" again.
- Alt alone: axTerminal's menu bar, Session; Escape: back in the screen, keys to edit. F1: the command palette, axTerminal's keys with the section "A full-screen program" among its lines; Escape: back in the screen.
- Ctrl+Q: edit's dialog; its button in focus, "[Save]", said once; N: edit ends, the field comes back, "Command, edit", then "Done". Alt+2: the terminal as it was before edit, with `# Input` of `edit notes.txt` and nothing of edit's screen.
- A notice over the screen: Ctrl+Space, F1, Escape: the screen again, "Reading the screen" still in the status bar; Ctrl+Space: "Keys to edit".
- A program that ends on the whole screen: in the field, `[Console]::Write([char]27 + '[?1049h')`, Enter: the screen view opens for the switch and gives way at the prompt, the focus back in the field with "Done"; `echo after`, Enter: "Done. after".
- In reading the screen (2026-11-27): Alt+Down, Recent commands, and Actions, Send without recording, each say "Screen of edit. The terminal and the command field come back when edit leaves the whole screen" and the focus stays in the screen. Shift+Right a few times on a row of a program that redraws by itself: the selection is still there after the redraw, and NVDA reads what Shift+Right adds.
- An AI assistant's request while the screen shows (AT-9.11, 2026-12-14): with axTerminal's read and control on, `edit` running, keys to edit, an assistant asks to run Clear transcript: NVDA says once, without a sound and without cutting off what it was saying, "Automation request: it acts outside this window. Claude asks to run this window's command Clear transcript (Session) on Command. Asked by Claude, an AI: read the explanation before you allow it. The question shows when edit leaves the whole screen"; edit keeps its keys and its page. Ctrl+Q (and N): the field comes back; about 3 seconds later (the pause of MC-7.8, heard only here: no run on the hidden desktop holds it, since the window is not Windows' foreground window there) the offer's sound and the question in the field's place, "Automation request ... read the explanation before you allow it. Asked while edit held the screen ... 1. Explain this command"; Escape: "Clear transcript not run", the focus in the field. Again with axTerminal behind axChatCloud when the assistant asks: only the taskbar's flash; Alt+Tab to axTerminal: "Screen of edit", then the same line once; Alt+Tab away and back: not again. `Start-Sleep 8; edit`, Enter, and the assistant asks within those seconds: the question in the field's place; when edit takes the screen, the same line; Ctrl+Q: the question again, its keys held for a moment (the runner's script is `tests/scripts/axTerminal/16-ai-request-behind-the-screen.txt`).
- A handed command and another shell (`tests/scripts/axTerminal/15-handed-command-other-shell.txt`, 2026-11-27): started with `--command findstr /c:x "C:\work\Fix it.json"`, the field holds the line in single quotes; Session, Switch shell, Command Prompt: "Written again for Command Prompt. A command is in the command field, not sent. …", and the field, still under its warning, holds the line in double quotes.

## The menu bar and Context (bundle AX-9.1, AX-9.11, 2026-11-11)

1. In the terminal on a line, Shift+F10: Context opens on "Copy this line into the command field" and NVDA reads it; Escape: back on the line. Alt, then Right along the bar: Session, Actions, Navigation, Context, Options, Window, axKit, Help.
