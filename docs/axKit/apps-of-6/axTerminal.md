# axTerminal

What was decided for axTerminal, the command line of release 6. Decided 2026-12-31 and 2027-01-01, not built. A line
without a name is the maintainer's decision of 2027-01-01; any other says whose it is or its day. "(As today's axTerminal
does)" marks what stays as it is, written out here. The rules are those of `docs/axKit/apps-of-7.md`. The window was
walked through in words, and is heard once more on the bench before the build.

## What it is

- **Takes the place of** today's axTerminal. It is the one place where a command runs, from release 6 on (the maintainer,
  2026-12-31). Every command of a workflow comes here through one function, where it is flagged, asked and stopped by the
  switches (`axWorkflow.md`).
- **Local or connected** (rules 1, 2 and 8): connected, since the shell's commands reach what they reach, on their own
  terms. With the network switch off, a command from a workflow is refused; a program the user runs here can still reach
  the network, and axKit says so as the switch is turned off. The update and report requests are axNetwork's.
- **Protected or ordinary** (rule 11): ordinary.
- **Keeps** (rule 7): no database; its settings alone. The commands the user sent are not kept after the window
  closes: the last 50 are held in memory, each once and the newest first (NumberTable, SentCommandsKept), and go with
  the window.
- **Leaves it**: the command, to the shell; what the command sends is that program's own. A secret a command prints
  stands in the text like any line, and a program with Read on this window can read it.
- **The hold** (rule 6): nothing to hold; it opens no file.

## The window

- **The whole of it**: the window opens in the command field, in the folder used last. Enter sends the command. In the text,
  Y goes to the commands and R to their output, and Escape goes back to the field. Ctrl+Up brings back the command before,
  and Alt+Down lists them all. Ctrl+I interrupts, and "Interrupt sent" is said. A program that fills the screen gets
  the keys; Ctrl+Space lets the user
  read it, and the same key gives the keys back. F8 tells the folder, the shell and what runs. Ctrl+Shift+Delete clears,
  and Ctrl+Z brings back what was cleared.
- **The keys kept back from a full-screen program**: F12 opens what waits for an answer, in every window, and here over such
  a program too, which no longer gets it (the maintainer, 2026-12-31; the key, 2027-01-01). Shift+F12, the list of
  notifications, is kept back with it (the assistant's). F6 goes to the full-screen program again (the assistant's
  reading). A request that arrives while such a program runs is said once and waits; its question, opened later, says
  when it was asked (the assistant's).
- **Earlier commands**: Ctrl+Up and Ctrl+Down go through them, each with its sound, and the plain arrows stay in the
  field. An earlier command that was edited becomes the newest. Past the newest stands the text the user was typing,
  so that Ctrl+Down to the end always gives it back (the maintainer, 2026-10-23).
- **A line sent while a program runs** goes straight to it as its next line. The field is named after the program,
  such as "input for git". Nothing is refused, and no dialog is made from a guess. The known edge: a program that ends
  without reading the line leaves it to the shell, which takes it as a command.
- **The interrupt** first drops the lines that were sent and still wait to be written, then sends Ctrl+C (the
  assistant's). **The menu Send key** stays: it sends Up, Down, Ctrl+D and Escape to the running program, and
  Shift+Escape sends Escape too, since without it a program that waits for the end of its input cannot be answered
  (the assistant's).
- **An empty field that a program sends to the shell** is named in the question as what it is: Enter alone, which runs
  or answers whatever the program's line holds now (the assistant's).
- **Done or Failed** comes before the output (the maintainer, 2026-11-22; kept). A switch turns off the word Done. Failed,
  with its code, is always said, and the sound stays (as today's axTerminal does).
- **A program that asks** is not told apart: the user reads the program's lines and answers in the field.
- **The first start of each shell** is asked about (kept). A shell of the user's own is agreed to by its exact command line,
  and a changed line asks again (as today's axTerminal does). What the agreement says is "The shells", below.
- **The line that starts a shell** is a kept command line: only the user's own hands change it (the maintainer, 2026-12-25;
  bundle AX-11.21).
- **A text a program sends to the shell** raises the alert of Run commands. Every yes that outlasts the one text is a grave
  answer: "Allow every text a program sends here until this session ends" (the maintainer, 2026-12-25), and the yes for 5,
  15 or 60 minutes.
- **Send without recording** sends the line of the field and keeps it nowhere: not in the text, not among the commands to
  bring back, not in the log (as today's axTerminal does). It is a menu command with no key (the maintainer,
  2026-11-14).
- **A command that ends while the user is elsewhere** stands in the list of notifications, every one, with the command, Done
  or Failed, and the time. A line sent without being recorded, and an answer typed into a program, never stand there: the
  row then says "A command", with its end and its time (the assistant's).
- **The time of a command**: Time stamps stays as an option, off at first; it puts the time beside each command and its
  output (as today's axTerminal does). F8 says when the last command began and how long it took.
- **The looping sound** while a command runs is turned on and off by Ctrl+U, as in axAI: Ctrl+M is Move in every window,
  and in the field, where there is nothing to move, it is refused and makes no line break.
- **Lines**: Ctrl+G goes to a line and Ctrl+Shift+G says the line number, in the text and in the field. While a program fills
  the screen these keys are the program's (the assistant's).
- **F9** says, in this order: the folder's short name; whether the shell is ready or works, with the command; the last
  exit code when it is not 0; how many wait; the shell; whether programs may ask this window; and the folder's full path
  last (the assistant's).
- **The title** ends in the current folder's full path, with only the shell's name after it (the maintainer, 2026-11-26). It
  also says "Permissions: <mode>", as every window's does (the maintainer, 2026-12-31; bundle AX-9.6). In the text the
  folder stands on a line of its own before each command (the maintainer, 2026-11-26).
- **How much stays in the window**, and the log of what leaves it, are the two settings of `axAI.md`, "Messages and
  replies".
- **A recording** of everything a program writes is offered axKit's own folder in the local profile, never Documents
  and never the project's folder. A write that fails stops the recording with a line in the text and "Recording
  stopped", and the reading goes on (the assistant's).
- **The menus** keep the strict order of the groups, in Shell too, with Exit always last. The shell's own commands are
  in the Shell menu, which stands between Context and Options (the maintainer, 2026-12-24).

## The shells

- **Which ones**: the user chooses the shell and may add shells of their own. Only the shells that are installed are
  listed (the maintainer, 2026-10-24).
- **Where a shell is looked for** (the maintainer, 2026-11-09): Command Prompt in System32 by its full path, never by
  the ComSpec variable, which any program can point elsewhere; Git Bash in its install folders or beside the git.exe
  of the PATH, never a bash.exe of the PATH, since the one in System32 starts WSL.
- **Its agreement** names the program, never its path, and no path is said in the question or as the shell starts.
  That of a shell of the user's own shows its line, and says that axKit knows no address for its terms. After a no the
  window stays open and not connected, and one line says so and names the command that connects (the assistant's).
- **Restarting the shell and switching to another** keep the text, with a line that says so. Starting the shell anew
  with Ctrl+N, a change of folder included, empties it.
- **Restart asks first** only while a command is in the middle of something, and the question starts on a refusal. An
  ended or idle shell restarts at once, and "Restarting" is said (the assistant's).
- **When the shell itself ends**, that is said, a line stands in the text, and the text stays. Nothing starts again by
  itself, and Enter says which key starts the shell (the assistant's).
- **Closing the window while a command runs** asks first: the question says which command still runs and that closing
  ends it with the shell, and Keep running is the answer that loses nothing. At a prompt the window closes at once. A
  shell of the user's own never asks, since it tells no state.
- **A program that cannot be started** (the assistant's): a dialog names the program and the reason; on a Windows
  without a pseudo console it says that Windows 10 version 1809 or later is needed. Every kind of failure is caught,
  and none ends the window.
- **Programs are made readable** (the assistant's): the output of git and of GitHub's tool is never held page by page,
  and PowerShell's progress bar is off. The user's own PowerShell profile still runs.

## A command handed over by another window

- **Only PowerShell and Command Prompt**: each part is quoted by that shell's own rule. For any other shell there is
  no rule, and the command is refused with that reason (the assistant's).
- **Three arguments cannot be handed on through Windows PowerShell 5.1**, whatever the quotes: one with a double
  quote, an empty one, and one with a space that ends in a backslash. PowerShell 7.3 hands them on whole. A line made
  for both refuses them and says why (measured 2026-11-27).
- **A program's bare name may be one of PowerShell's own words**: `sc query` ran Set-Content, quotes and the call
  operator changed nothing, and `exit` ended the shell. The file's name is written with its ending, `sc.exe`. An
  argument `--%` switches quoting off for the rest of the line, and curly single quotes count as quotes (measured
  2026-11-27).
- **A batch file** has the limits of cmd.exe: `axAI.md`, "Claude Code, the program under the window".

## How the shells behave

What the code that reads a shell must know (found in today's program).

- **How a command of PowerShell ended**: `$?` is read before anything else in the prompt. True is 0. Otherwise an
  error that belongs to this very command is PowerShell's own and has no code; else the code is `$LASTEXITCODE`. A
  shell with no error yet has an empty `$Error`: a program failed, and it does not mean that there is no code.
- **axKit's marks in PowerShell** are set by a script handed over as -EncodedCommand, Base64 of UTF-16, so that no
  quote is misread. It writes `[char]27`, since the escape `` `e `` does not exist in Windows PowerShell 5.1, and it
  wraps the user's own prompt function instead of taking its place.
- **Command Prompt** tells its prompt but never how a command ended: Done is said of it, never that it went well. It
  writes an empty row before every prompt, which is no output.
- **Git Bash**: a prompt set from outside is overwritten by Git's own profile, so the marks go into PROMPT_COMMAND,
  which that profile leaves alone. Folders come as /c/name and are turned into Windows paths, others by cygpath.
- **Clearing the screen**: PowerShell moves the cursor home and erases row by row; Command Prompt does that and then
  sends ESC[3J, which asks to erase what has scrolled away. Both are recorded and played before the terminal's text is
  built.
- **A program that dies while it has the whole screen** leaves that screen, its scroll region and its colours in
  force. The shell's next mark proves that it is gone: the whole screen is left then, and what the program set is let
  go.

## What goes

- Enter on a line of the text no longer puts it into the command field, and Ctrl+Space does nothing in the command
  field.
- The refusal "Still running", and the menu command that sent a line past it.
- The word "Asks", and the switch Say when a program asks.
- Any way to start axTerminal with a line put into its command field (the assistant's).

## Built-in workflows

All five:

1. Run a command and read what it said.
2. Use an earlier command again.
3. Answer a program, stop it, or keep a line out of the record.
4. Work in another shell.
5. Use a program that fills the screen.
