# axHelp user guide

**axHelp, access layer for Claude Code.** axHelp only brings the conversation up and passes your words and pictures to
Claude Code; Claude Code, Anthropic's program, answers and works under your own Anthropic account and Anthropic's
terms, which are yours to follow.

axHelp is your conversation with Claude from anywhere on your computer: one hotkey brings it up, another drops a
picture of the screen into it. It is part of axKit, made for screen reader users.

## The conversation

axHelp runs in the background from sign-in (Options, General, Start with Windows). From any program, press
Ctrl+Shift+Semicolon, the semicolon key beside L: an axChatCloud window titled axHelp comes up with the focus in its message field. Type and press Enter;
the reply comes as in axChatCloud, and every key of axChatCloud reads it: h for headings, the reply keys, Ctrl+Home. Whether
replies are spoken as they arrive is axChatCloud's setting, Options, Speech, Speak replies.

It is one conversation that goes on: press Ctrl+Shift+Semicolon tomorrow and it is there, the earlier answers with it. To
start afresh, Session, New session in that window. Claude Code's own `/resume` lists the earlier conversations of
axHelp's folder.

Alt+F4 in the conversation hides it; it does not end it. Claude Code keeps running, and Ctrl+Shift+Semicolon brings the
same window back at once, as you left it: nothing is loaded or read again. Ctrl+Shift+Semicolon always puts the caret in
the message field, ready to type, also when the window is already open and you were reading in the conversation.
Coming back with Alt+Tab changes nothing: you are where you were. While it is hidden the conversation says nothing
and plays no sound, and it is not in Alt+Tab or the Window menu; a reply that came meanwhile is in the conversation
when you bring it up ("Done" is said then), and a question of Claude's waits and is asked then. To end it for real,
in the conversation: Session, End Claude and close this window. Quit axHelp ends it too; if Claude is still working, or you typed a
message you have not sent, the conversation comes up and asks first, and stays open if you keep it. The cost of all this: Claude
Code stays in your computer's memory while the conversation is hidden.

Claude Code starts at your first press of the key, never before you act; that first press takes a few seconds, and
every press after it is at once. If you want the first press at once too, turn on Options, Keep the conversation
ready in the background, in axHelp's window; it is off unless you turn it on. axHelp then starts the conversation
hidden when axHelp itself starts in the background, as at sign-in, so that Claude Code is loaded before you press
anything. It does so only after you have agreed to Claude Code in axChatCloud's reminder, and only when Claude Code is
installed. What it costs: Claude Code starts at every sign-in and may contact Anthropic then, to check your sign-in
and for its own updates (your words and files go only with a message you send), and it stays in memory from
sign-in on.

When text is selected in the program you press Ctrl+Shift+Semicolon in, the conversation comes up with that text in
its message field, on a line of its own, selected, and says "Text added to your message from another window, not
sent". Nothing is sent until you press Enter: type your question to replace the text, or press End and type after it
to ask about it. Enter sends it to Claude, through Anthropic, as anything you type there. Only the first line is
taken, at most 200 characters. Nothing is taken from a password field, a console or a private axKit window, and the
clipboard is not read for it.

The first time, axChatCloud's reminder says what goes to Anthropic, and Claude Code asks whether to trust its folder:
answer yes. Claude Code must be installed and logged in.

## Doing things on your computer

Claude Code in the conversation can read files, change them and run commands, as in axChatCloud. It asks before each
change: answer from the list that comes up. For work of several steps it hands over to its agent, which runs on a
stronger model, and tells you so.

## Pictures of the screen

Press Ctrl+Shift+Apostrophe, the quote key right of the semicolon, in any program: axHelp takes a picture of the window in front, the conversation comes up with
"Screenshot of" and the picture's path in its message field, and the path is on the clipboard too. Type your question
after it ("which button is the default?") and press Enter; with no question, Claude says what the window shows.

No picture is taken of a window of axClipboard, axPass or axChatLocal, the sensitive apps: with one in front, or one lying
over the window in front inside the picture, you hear the sound of a refusal and then a Windows notification, "No
screenshot: a sensitive app's window is in the picture"; nothing is saved or sent. The notification names no app,
since Windows keeps it with its time in the notification centre; axHelp's log names the app. What is looked at is the window in front and axKit's windows
over it. A window of another program is not looked at: if it shows something of a sensitive app, the picture shows it
too; nor is a picture of your own (below).

A picture of your own goes the same way: in axHelp's window, Ctrl+D chooses it in the Windows file picker, or from a
terminal, `axHelp C:\Pictures\garden.jpg`. Three test pictures come with axKit's source, in `tests\fixtures\pictures`.

The screenshots are kept in axHelp's folder, the twenty newest; Ctrl+O in axHelp's window opens the newest in
axRead, which reads the text in it without Claude.

## axHelp's folder and model

Claude works in its own folder, Documents, axKit, Claude (Actions, Claude's working folder opens it in axFile). Its
conversations, the permissions you give with "always" and its instructions stay there, apart from your projects.
Until November 2026 the folder was Documents, axKit Claude. axHelp does not read or move that one: it stays where it
is, and you can copy your own instructions from its CLAUDE.md into the new folder's. The
file CLAUDE.md there holds Claude's standing instructions for axHelp, short spoken replies among them; change it as you
like. The folder `.claude\agents` holds the agent.

Some files in that folder can make Claude Code run commands by itself: a hook in a settings file, a file of servers,
a skill, a command, an agent or a rule. When axHelp finds one there that axKit did not write, it asks before it
starts the conversation, in the notice "Claude's working folder holds files that can run commands", which names the
files. Open the folder shows them in axFile; Start anyway and remember these files starts the conversation and does
not ask again until one of them changes or goes, or a new one comes. When it asks again, it says what changed since
the last yes axKit kept: the new files under "New among them:", the changed ones under "Changed:" and those no longer
among them under "No longer among them:", and how many others are as you accepted them. When it cannot tell, because
this is the first time or its record of your last yes is missing, it names every file and says so in one sentence.
The settings files and `.mcp.json` always come first and are always named; of the other files it names twenty and
counts the rest. Cancel, which Enter and Escape choose, starts nothing. The files may well be your own. Your yes to them is
kept as one agreement in axKit's consent file with your other yeses, and Help, About, Licence lists it as "AI help,
the files of Claude's working folder" with the folder's path; beside it, the file `ai-folder-files.json` in axKit's
settings folder keeps the names and fingerprints of the files your yes covered, only so that the next question can
say what changed: it decides nothing. Files remembered before this version are asked about once more.

You can ask about axKit itself: "how do I select several files in axFile?" The folder `documentation` there holds
axKit's own guides, one file per app and an index, and Claude reads the fitting one before it answers, and says when
the guides do not cover your question. Beside the guides are axKit's workflow pages, plain files that open in axDown,
from which Claude can say what an app can do and give the steps of a task with their keys as they are in your
version: `workflows.md` lists what you can do in each app, `workflows-axFile.md` and its like hold the steps, and
`window-commands.md` every window's commands. Claude can also say what a sound means (`families.md`), how each
sound is heard, when, and the switch that turns it off (`sounds.md`), what axKit
does when something goes wrong, such as a settings file it cannot read (`cases.md`), what axKit contacts and runs
outside itself (`privacy.md` and `outside-calls.md`), and what changed in a version (`changelog.md`). axKit writes these guides again with each new version, and puts back any of them that was changed or deleted the next time you use Claude, so do not keep your own
changes in them; a file of your own that you add beside them stays. Nothing is sent anywhere for this: Claude Code
reads the files on your computer as it reads any file for an answer. The screenshots have their own folder there too,
`screenshots`, so the top of the folder stays short: CLAUDE.md, `documentation` and `screenshots`.

Claude can also work with your axKit windows, app by app, as you open each to axKit Tools: axKit menu, axKit Tools,
axKit Tools can read this app, in that app's window, or Read on for all apps. The conversation then gets the tools
by itself at its next start, and you can say "what is in my axDown window", "what did it just say", "open my
Downloads folder in axFile" or "remind me on Friday to call the dentist". While every app is closed to them, nothing
changes: Claude has none of them, and tells you where to open an app if you ask for something that needs one.
Running a window's commands and adding tasks need that app's second switch too, axKit Tools can control this app.
axClipboard, axPass and axChatLocal are sensitive apps: no tool opens one, and Claude reads one only while you have opened
its window to axKit Tools from that window (Session, Open this window to axKit Tools), until the window closes or
hides. Claude never runs the command palette, the Options menu, the axKit menu or the Window menu: those are yours,
and it never changes a setting. Without asking you, it does only what views a window, hides or locks it, and what
Ctrl+Z undoes in it:
saving, exporting, the clipboard, starting a program and opening an app on a file or folder are asked of you first,
with the full path, or not done, in words that start "Not done:"; so is what no Ctrl+Z brings back, such as clearing
axTerminal's transcript, an Undo (in axList, axPass and axFile the question says which step it takes back) or stopping axChatLocal's reply, and a
command that opens a question of its own about dropping your work, such as an editor's New. A command that sends
something on (a message, a key, a line or a template into a field, an expression in axCalc) is asked with what it
sends, "It sends: ..." in the question, and that question is yours
alone: Claude does not read it. A change Claude runs in a window behind the one you are in is said in the axKit
window in front of you, such as "axTerminal, work: Bookmark this line, run by Claude"; while no axKit window is in
front, it is not done. Drafting a report needs that app's control switch too.
After Claude has given you the steps of a task, it may offer once
to carry them out for you in the open window, saying that it is an AI, that it can be wrong, and that you hear each
command as it runs; nothing runs unless you say yes, and a step that is a key for you to press stays yours. Say
"report this to axKit" and Claude fills the Send a report form in an axKit window with its draft: you read it,
change it and send it yourself, or cancel. Claude never sends a report. The first time Claude uses a tool, Claude Code asks whether it
may, as it asks before any tool. What Claude
reads from a window becomes part of the conversation, as a file it reads does. axKit also keeps a file of
instructions for Claude about these tools, `.claude\rules\axkit-tools.md` in the folder; it is axKit's, written
again with each version, like the guides.

The conversation runs on the fast model by default. Options, Conversation model chooses Fast, Balanced or Strongest; it
counts from the conversation's next start, so end the conversation (its Session, End Claude and close this window) and press Ctrl+Shift+Semicolon. Choose the
model here rather than with `/model` in the conversation: Claude Code saves `/model` as its default for every new
session, axChatCloud's too.

## axHelp's window

Start menu, axKit axHelp, or the command `axHelp`, shows axHelp's own small window: one text that says what the two
hotkeys do. Enter or Ctrl+Enter opens the conversation; Escape hides the window. Session, Quit axHelp ends axHelp.

Options, Hotkey changes Ctrl+Shift+Semicolon. The screenshot's key is `screenshotHotkey` in the settings file
(`%APPDATA%\AxKit\axHelp.json`, Options, Developer, Open settings file); start axHelp again after changing it.

Up to version 5.8.0 the two keys were Windows+Alt+H and Windows+Alt+S. If you never changed them, axHelp moves you to the new
keys by itself; a key you chose stays yours. While axHelp runs, its two keys are taken from every program: Word and
Outlook use them for a smaller and a larger font. Choose other keys if you need those.

## Menus

Each menu with its commands and their keys, as the window lists them:

<!-- menus: written by tools/guide-menus.ps1 from docs/axKit/window-commands.json; never edit by hand -->
- **Session**: Hide (Escape); Quit axHelp.
- **Actions**: Claude's working folder; Open the conversation (Enter); Open the last screenshot in axRead (Ctrl+O); Put a picture file into the conversation (Ctrl+D).
- **Navigation**: Nothing to move to here yet.
- **Context**: Nothing for the focus here yet.
- **Options**: Check for updates at start; Clear recent files and folders; Edit app keys file; Hotkey; Keep a log of events; Keep recent files and folders; Keep the conversation ready in the background; Open the sounds folder; Say why a command is refused; Word said before a question; Conversation model (Balanced (Sonnet), Fast (Haiku), Strongest (Opus)); Developer (Detailed log, Open settings file); General (Start with Windows); Text (Entry sounds, Font, Larger text (Ctrl+Plus), Say new line, Smaller text (Ctrl+Minus), Sound on headings, Sound on opening a window, Windows text size); Theme (Edit theme file, Reload theme, Theme on).
- **Window**, **axKit** and **Help**: the menus of the bundle, the same in every axKit window; the axKit guide describes them, and F1, the command palette, lists every key and command. Options ends with the settings of all of axKit.
<!-- end of the menus -->

## If something goes wrong

"The screenshot could not be taken", after the sound of a failure: the picture could not be copied or saved (the
working folder's screenshots folder cannot be made, or the disk refused the file); axHelp's log says why. Pressed in
another program, it comes as a Windows notification, which NVDA reads where you are; the notification stays in
Windows' notification centre until you clear it. The other things that go wrong while you are in another program come
the same way, the sound first: "No screenshot: a sensitive app's window is in the picture" (after the sound of a
refusal), "Claude's working folder could not be made; the log says why" (the folder Claude works in, Claude in your
Documents\axKit folder, cannot be made) and "axChatCloud did not start" (Windows refused to start the conversation's window;
the log has Windows' error number). "No
screenshot: axHelp cannot tell which app of axKit this window belongs to": the window in front, or one of axKit's over
it in the picture, is axKit's, but neither its title, nor the title of the window it belongs to, nor its process says
which app it is, so it is kept from Claude as a sensitive app's would be. "x is not a
picture axHelp can pass to Claude": only .png, .jpg, .jpeg, .gif and .webp files are read. Claude Code not found, or
not logged in: the conversation says so, as axChatCloud does, with Install Claude Code now. Options, Developer, Copy
diagnostics copies what helps a bug report; F4 sends one.

If the hotkeys do nothing, start axHelp again from the Start menu. When the running axHelp has stopped answering, the
new start asks "axHelp is running but does not answer. End it and start again?". No is the default and changes
nothing; Yes ends that axHelp alone and starts it again; the conversation's window is not ended.

If Claude's working folder is deleted (Documents, axKit, Claude), nothing breaks. axHelp makes the folder again the
next time you use it, and axKit's own files in it, the guides and the two rule files, are written back; CLAUDE.md and
the agent come back as axHelp first wrote them. What is lost is what was not axKit's: the answers you gave Claude
Code with "always allow", so it asks again, and every file of your own there, your changes to CLAUDE.md and the
screenshots among them.

A mistyped value in a settings file, axHelp's or any app's, costs that value alone. The app starts with that one
setting at its default and every other setting as you had it, and it names the value as it starts: "these settings
were not understood and are at their defaults", then the names. A copy of the file as it was is kept beside it, once,
with .bad at the end of its name. What you wrote stays in the file as you wrote it when the app saves other settings,
so you can mend it there; the app names it again at each start until you mend it, or change that setting in the app
to a value other than its default.

A settings file is plain data: what it says is used, whoever wrote it. A setting you change in the file by hand, or
a file you put back from a backup, counts as it stands: the place of Claude Code, the switch Use Claude in axKit, the
folders Claude may read and Claude's working folder, and in the other apps a shell, a server, a program or a
repository you answered for. Starting a program a settings file names still asks the first time, where the app asks
before it starts one.

## About axHelp

axHelp is one app of axKit, by Dr. Kyle Keane (www.kylekeane.com), free software under the GNU AGPL 3. Help, About names the version, and its Licence has the terms (`NOTICE.md`).

## Disclaimer

axHelp comes with no warranty of any kind, and you use it at your own risk; the full disclaimer is in `NOTICE.md` (Help, About, Licence). What you type and the pictures you send go to Anthropic
under your account and Anthropic's terms, and a screenshot shows whatever was on your screen: check what is in front
before you press the key.
