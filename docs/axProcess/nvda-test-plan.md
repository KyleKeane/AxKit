# axProcess NVDA test plan

Run with NVDA before a release, after `.\run.ps1 -App process`. Start Notepad first, to have a process to end. Every step says what NVDA should read; a step that reads differently is a defect. The specification is `docs/axProcess/SPEC.md` (PR-n.m).

## 1. Start (PR-1, PR-2)

1. Start axProcess: NVDA reads "This computer, axProcess (axKit Tools: none) window", then the list; about a second later "Processes, N. <first item>", not interrupting. Nothing else is spoken.
2. Down Arrow: the next item alone, "<name>, <memory>, <n>% CPU, process <id>". The list is largest memory first.
3. NVDA+End (NVDA+Shift+End in NVDA's laptop layout): the status bar: "Processes, N" and "Memory N% in use".
4. F7: "N processes. Memory x of y GB in use, z%. Processor n%".
5. Wait ten seconds without a key: nothing is spoken and the item under the cursor stays the same.
6. F5: "Refreshed: Processes, N"; the selection is on the same process.
7. Home, then Up: the low edge sound, nothing spoken. End, then Down: the same.
8. The levels (PR-2.2, since 2026-11-22; Tab went round three views until then): in Processes, Left: "This computer, 3 lists, Processes, N"; Left again: the edge sound. Down, Right: "Services, N. <service>". Backspace: "This computer, 3 lists, Services, N". End, Enter: "Startup, N. <entry>". Right on a row of a list: the edge sound. Tab: the focus stays in the list.
9. On a process, Shift+F10: Context opens with the process commands and NVDA reads "Details Enter". Escape. Alt+2, Shift+F10: Context with the service commands; Alt+3, Shift+F10: the startup commands. The Applications key does the same.
9a. Alt, then Right along the bar: Session, Actions, Navigation, Context, Options, Window, axKit, Help, the same in every list; Context holds the commands of the row you are on, by its kind.
9b. Type `svc`: the first process starting with svc; `s` again after a pause: the next name starting with s; Shift+S: back to the one before.
10. With Options, Keep recent files and folders checked (bundle AX-5.12; off at first on a fresh computer), close axProcess, then in another axKit window Alt+W, R: "1. axProcess" is in Recently closed; Enter starts it.
7. Alt+F4 closes the window without a question.

## 2. Processes (PR-3)

1. Options, Sort by, Name: "Sorted by name"; the list is in the alphabet's order on the item it had. Sort by Processor: "Sorted by processor". Back to Memory.
2. Ctrl+F, type `notepad`, Enter: the Notepad item selected and read.
3. Enter: a notice titled "Notepad" with "Process ID …", "Memory …", "Program C:\Windows\…\notepad.exe", "Started …", "Threads …"; the buttons End process, Show program in axFile, Close; Escape closes it.
4. Ctrl+E on Notepad: axFile opens on its folder with notepad.exe selected.
5. Delete on Notepad: the notice "End Notepad (process N)?" with "Anything unsaved in it is lost."; Escape: nothing happens. Delete, Enter: "Ended Notepad"; the list no longer holds it.
6. Delete on a system process (System, or svchost): the question, then Enter: "Could not end …: access is denied. It may need administrator rights".
7. Find axProcess's own item (Ctrl+F, `AxKit`; the one whose ID is this window's), Delete: "That is this window: close it with Alt+F4" if it is this process, otherwise the question (another axKit window).
8. Ctrl+C: "Copied"; paste in axDown: the line.
9. Down to nvda, Delete: the question begins "This is the screen reader: speech stops when it ends." before "Anything unsaved in it is lost."; Escape (never End process).

## 3. Services (PR-4)

1. Alt+2: "Services, N. <first service>" after a moment. Down: "<display name> (<name>), running, automatic" and the like.
2. Enter on a running service: its details with Stop, Restart, Close. Stop: "Could not stop …: access is denied. Services need administrator rights to start and stop" (unless axProcess runs elevated).
3. Delete on a service: "A service is not ended: Enter shows it, with Stop where it can be stopped". Ctrl+E: "Show program is for a process or a startup program". Space: the refused sound, "Services are not selected: nothing here acts on several of them". Shift+Down: the refused sound and those words again, the focus staying on the service.
4. Alt+2 again: "Services, N. <item>"; Alt+1: back on the process you had. No menu opens and Windows makes no sound for Alt and the number; the menu bar stays closed when Alt is let go.

## 4. Startup (PR-5)

1. Alt+3: "Startup, N. <first entry>". Down: "<name>, enabled, current user's Run key" and the like.
2. Enter: the details, "Command …", "Set in …", "Enabled", "Program …"; Show program in axFile opens axFile on it.
3. An entry turned off in Task Manager's Startup apps reads "disabled".

Steps 4 to 9 change what starts with Windows. By ear, run them on an entry of your own that you can lose: make one first, for example a shortcut to Notepad in your Startup folder (Windows+R, `shell:startup`), which reads "<name>, enabled, your Startup folder". The automated check (`tests/scripts/axProcess/04-startup-turn-off-remove.txt`) runs the same steps on a stand-in of its own and never on this computer's start-up places (SPEC PR-5.8).

4. On your entry, Shift+F10: Context reads "Details Enter", then Turn off, Turn on, Remove... Delete, Show program in axFile, Copy line. Turn off: "<name> turned off: it no longer starts with Windows", once; the selection is on the same entry, which now reads "<name>, disabled, your Startup folder". Task Manager's Startup apps tab shows it Disabled. Turn off again: "<name> is already turned off".
5. Context, Turn on: "<name> turned on: it starts with Windows again"; the line reads "enabled"; Task Manager shows it Enabled. Turn on again: "<name> is already turned on".
6. Delete: a notice, "Remove <name> from the programs that start with Windows?", with "Command ...", "Set in your Startup folder", "The file in the Startup folder is deleted for good, not sent to the Recycle Bin. The program itself stays on the computer." and "Turn off is the gentler way: it keeps the entry, and Turn on brings it back."; the buttons Remove and Cancel, Cancel the default. Enter: the notice closes, nothing is said about a removal, the entry is still there. Delete, Escape: the same.
7. Delete, Alt+R: "<name> removed from the programs that start with Windows", once; the list has one entry fewer and the selection is on the entry that followed it (the one before it when it was the last); the shortcut is gone from the Startup folder.
8. On an entry that reads "computer's Run key" or "all users' Startup folder" (if the computer has one), Context, Turn off: "<name> is set for every user of this computer: turning it off needs administrator rights. Use Task Manager's Startup apps tab, or Settings, Apps, Startup"; no Windows prompt appears and the line still reads as before. Delete: "<name> is set for every user of this computer: removing it needs administrator rights. Task Manager's Startup apps tab, or Settings, Apps, Startup, turns it off", with no question.
9. Enter on an enabled entry: the details' buttons are Turn off, Remove, Show program in axFile, Close; on a disabled one the first is Turn on. Delete on a service says that a service is not ended; Delete on a process still asks to end it.
10. Several at once (PR-3.3a, PR-5.6a; `tests/scripts/axProcess/06-select-several.txt` on processes the script started itself and on the stand-in's startup entries, never by hand on the computer's own): Space on a process: "Selected", the row reads ", selected", the status bar counts; Shift+Down takes the next. Delete: "End 2 processes?" naming both; Escape keeps them; Delete, Enter: "Ended 2 processes". In Startup the same with "Remove 2 startup programs from the programs that start with Windows?", where Enter is Cancel and Alt+R removes: "Removed 2 startup programs".
11. Store apps (PR-5.9; `tests/scripts/axProcess/07-store-app-startup.txt` runs 12 to 14 on the run's stand-in): Alt+3 lists each Store app's startup entry by the name Windows' Settings, Apps, Startup gives it, "<name>, enabled, Store app" or "disabled", sorted among the others; with axKit installed from the Store, "axKit axOpen, enabled, Store app" and axClipboard's and axHelp's. Enter: "Package …", "Task …", "Set by its Store app", the state; the buttons Turn off (or Turn on) and Close alone.
12. On a Store app's entry you can do without until the next step (one of axKit's own, turned on again at once), Context, Turn off: "<name> turned off: it no longer starts with Windows"; the line reads "disabled"; Settings, Apps, Startup shows it off. Turn on: "<name> turned on: it starts with Windows again"; Settings shows it on.
13. Delete on a Store app's entry: the refused sound, then "<name> is its Store app's own entry, which goes when the app is uninstalled: Turn off keeps it from starting with Windows"; no question, the entry stays.
14. On an entry that reads "enabled by a policy" or "disabled by a policy" (if the computer has one), Turn off or Turn on: the refused sound, then "<name> is set by a policy of this computer, which axProcess does not change. Nothing changed".

## 5. Text, notices, the Window, axKit and Help menus (PR-6)

1. Ctrl+S: "Nothing to save here. F5 refreshes, Delete ends a process".
2. Ctrl+Plus: "Text size 13" (or the next size); Ctrl+Minus back.
3. Help, Keyboard shortcuts: the notice; Escape. Help, User guide: this guide; Escape.
4. Alt+H, About, Version names axProcess among the apps.
5. F1, type `summary`, Enter: the summary is said. F1 with nothing typed: Down reads the rules of the keys; Escape.

## 6. The review of 2026-11-27 (PR-3.3, PR-3.3a, PR-5.1)

The runner's script for 1 is `tests/scripts/axProcess/06-select-several.txt`, on processes it started itself.

1. Space on a process you started yourself (a second Notepad), Down to another row, Delete: the question names the selected process, not the row you are on; Escape.
2. axProcess started from axTerminal: on the terminal's shell in Processes, Context, End process tree: "<name> started this window, so ending it with the processes it started would end axProcess too. End process ends <name> alone", and no question.
3. Enter on a process, then in the details Show program in axFile: axFile opens on that process's program.
4. Two files of one name in your Startup folder, `sync.lnk` and `sync.bat`: Alt+3 lists "sync.bat, enabled, your Startup folder" and "sync.lnk, enabled, your Startup folder"; with one of them removed the other reads "sync" again.
5. Space on nvda and on a second process, Delete: the question begins "One of these is the screen reader: speech stops when it ends." before "Anything unsaved in them is lost."; Escape (never End process).
