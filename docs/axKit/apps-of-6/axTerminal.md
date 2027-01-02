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
- **Keeps** (rule 7): no database; its settings alone.
- **Leaves it**: the command, to the shell; what the command sends is that program's own.
- **The hold** (rule 6): nothing to hold; it opens no file.

## The window

- **The whole of it**: the window opens in the command field, in the folder used last. Enter sends the command. In the text,
  Y goes to the commands and R to their output, and Escape goes back to the field. Ctrl+Up brings back the command before,
  and Alt+Down lists them all. Ctrl+I interrupts. A program that fills the screen gets the keys; Ctrl+Space lets the user
  read it, and the same key gives the keys back. F8 tells the folder, the shell and what runs. Ctrl+Shift+Delete clears,
  and Ctrl+Z brings back what was cleared.
- **The keys kept back from a full-screen program**: F12 opens what waits for an answer, in every window, and here over such
  a program too, which no longer gets it (the maintainer, 2026-12-31; the key, 2027-01-01). Shift+F12, the list of
  notifications, is kept back with it (the assistant's). F6 goes to the full-screen program again (the assistant's
  reading).
- **A line sent while a command runs** is refused: "Still running" is said, and the text stays in the field. An answer to a
  program that asks goes through. A menu command sends the line to the running program, for one that wants input without
  asking (the assistant's).
- **Done or Failed** comes before the output (the maintainer, 2026-11-22; kept). A switch turns off the word Done. Failed,
  with its code, is always said, and the sound stays (as today's axTerminal does).
- **A program that asks** is told with its question, and the switch Say when a program asks turns that off (kept): "Asks"
  and the program's line are said once when it stops at a line that looks like a question (as today's axTerminal does).
- **The first start of each shell** is asked about (kept). A shell of the user's own is agreed to by its exact command line,
  and a changed line asks again (as today's axTerminal does).
- **The line that starts a shell** is a kept command line: only the user's own hands change it (the maintainer, 2026-12-25;
  bundle AX-11.21).
- **A text a program sends to the shell** raises the alert of Run commands. Every yes that outlasts the one text is a grave
  answer: "Allow every text a program sends here until this session ends" (the maintainer, 2026-12-25), and the yes for 5,
  15 or 60 minutes.
- **Send without recording** sends the line of the field and keeps it nowhere: not in the text, not among the commands to
  bring back, not in the log (as today's axTerminal does).
- **A command that ends while the user is elsewhere** stands in the list of notifications, every one, with the command, Done
  or Failed, and the time. A line sent without being recorded, and an answer typed into a program, never stand there: the
  row then says "A command", with its end and its time (the assistant's).
- **The time of a command**: Time stamps stays as an option, off at first; it puts the time beside each command and its
  output (as today's axTerminal does). F8 says when the last command began and how long it took.
- **The looping sound** while a command runs is turned on and off by Ctrl+U, as in axAI: Ctrl+M is Move in every window,
  and in the field, where there is nothing to move, it is refused and makes no line break.
- **Lines**: Ctrl+G goes to a line and Ctrl+Shift+G says the line number, in the text and in the field. While a program fills
  the screen these keys are the program's (the assistant's).
- **F9** says, in this order: the folder's short name; whether the shell is ready, works or asks, with the command; the last
  exit code when it is not 0; how many wait; the shell; whether programs may ask this window; and the folder's full path
  last (the assistant's).
- **The title** ends in the current folder's full path, with only the shell's name after it (the maintainer, 2026-11-26). It
  also says "Permissions: <mode>", as every window's does (the maintainer, 2026-12-31; bundle AX-9.6).
- **The menus** keep the strict order of the groups, in Shell too, with Exit always last.

## What goes

Enter on a line of the text no longer puts it into the command field, and Ctrl+Space does nothing in the command field.

## Built-in workflows

All five:

1. Run a command and read what it said.
2. Use an earlier command again.
3. Answer a program, stop it, or keep a line out of the record.
4. Work in another shell.
5. Use a program that fills the screen.
