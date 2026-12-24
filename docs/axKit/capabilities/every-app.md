# The commands every app has, under the five permissions

A proposal: how the commands will be sorted when the gate of phase 3 is built. Nothing here is built into a window,
and it changes nothing an app does today.

Written by `tools/capabilities.ps1`, never by hand: a part of [the capabilities of axKit](../capabilities.md),
which holds what stands before every row (the switch of requests, the class never, the rules of the security
record), the decisions, what each word here means, the rules by their ids and the undecided questions.

Every app of axKit has these 64 commands alike, so they stand here once and on no app's page. In a sensitive app (axChatLocal, axClip, axPass) nothing of this page is reached by a program until he has opened the window to requests himself. In axChatLocal, axClip, axPass: A sensitive app's form has no Admin row: no program and no step of a workflow does any of these, and none of the commands of Admin exists there. Each is his own hands', where the command or the setting stands (D8, D10, D21).

## Read: what it lets a program do, 0 commands

None.

## Control: what it lets a program do, 0 commands

None.

## Automate: what it lets a program do, 11 commands

- Keyboard shortcuts, in the Help menu. Reach: moves-him. CR-41.
- Send a report, in the Help menu. Reach: moves-him. CR-53.
- Sounds, in the Help menu. Reach: moves-him. CR-41.
- User guide, in the Help menu. Reach: moves-him. CR-41.
- Attribution, in the Help, About menu. Reach: moves-him. CR-41.
- axKit guide, in the Help, About menu. Reach: moves-him. CR-41.
- Licence, in the Help, About menu. Reach: moves-him. Open question: U-3. CR-76.
- Privacy, in the Help, About menu. Reach: moves-him. CR-41.
- Third-party notices, in the Help, About menu. Reach: moves-him. CR-41.
- Version, in the Help, About menu. Reach: moves-him. CR-41.
- Test a key, in the Help, Diagnostics menu. Reach: moves-him. X-3.

## Agency: what it lets a program do, 21 commands

- axChatCloud, access layer for Claude Code, in the axKit, Access layers menu. Reach: new-session, another-program. Asks each time: program-start. Open question: U-3, U-7. CR-14.
- axHelp, access layer for Claude Code, in the axKit, Access layers menu. Reach: new-session, another-program. Asks each time: program-start. Open question: U-3, U-7. CR-14.
- axMCP, access layer for MCP servers, in the axKit, Access layers menu. Reach: new-session, another-program. Asks each time: program-start. Open question: U-3, U-7. CR-14.
- axTerminal, access layer for your shell, in the axKit, Access layers menu. Reach: new-session, another-program. Asks each time: program-start. Open question: U-3, U-7. CR-14.
- axAutomate, in the axKit, Apps menu. Reach: new-session. Open question: U-3. CR-15.
- axCalc, in the axKit, Apps menu. Reach: new-session. Open question: U-3. CR-15.
- axDown, in the axKit, Apps menu. Reach: new-session. Open question: U-3. CR-15.
- axFile, in the axKit, Apps menu. Reach: new-session. Open question: U-3. CR-15.
- axJSON, in the axKit, Apps menu. Reach: new-session. Open question: U-3. CR-15.
- axMedia, in the axKit, Apps menu. Reach: new-session. Open question: U-3. CR-15.
- axPreview, in the axKit, Apps menu. Reach: new-session. Open question: U-3. CR-15.
- axProcess, in the axKit, Apps menu. Reach: new-session. Open question: U-3. CR-15.
- axStart, in the axKit, Apps menu. Reach: new-session. Open question: U-3. CR-15.
- axTask, in the axKit, Apps menu. Reach: new-session. Open question: U-3. CR-15.
- axTemplate, in the axKit, Apps menu. Reach: new-session. Open question: U-3. CR-15.
- Read the log, in the axKit, axKit Tools menu. Reach: new-session. Open question: U-3. CR-4.
- Ask about this window, in the axKit, Claude menu. Reach: new-session, another-program, network. Asks each time: program-start. Its alert says as well: What this window shows leaves this computer: it is handed to Claude Code, which sends it on. Open question: U-7. CR-16.
- Claude's working folder, in the axKit, Claude menu. Reach: new-session. Open question: U-3. CR-17.
- Command palette, in the Help menu. Reach: moves-him, his-next-key. CR-18.
- axKit on GitHub, in the Help, About menu. Reach: another-program, network. Asks each time: program-start. Open question: U-7. CR-62.
- Copy diagnostics, in the Help, Diagnostics menu. Reach: another-program. Needs as well: Read. Open question: U-7, U-11. CR-65.

## Admin: what no program does, 26 commands

A program that uses Admin runs the five commands of Admin and none of these: each is his own hands', where the command stands. In axChatLocal, axClip, axPass: A sensitive app's form has no Admin row: no program and no step of a workflow does any of these, and none of the commands of Admin exists there. Each is his own hands', where the command or the setting stands (D8, D10, D21).

- Add axKit to Claude Code, in the axKit, axKit Tools menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-5.
- Control on for all apps, in the axKit, axKit Tools menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-5.
- Off for all apps, in the axKit, axKit Tools menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-5.
- Read on for all apps, in the axKit, axKit Tools menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-5.
- Choose Claude Code's program, in the axKit, Claude menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-5.
- Choose Claude's working folder, in the axKit, Claude menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-5.
- Folders Claude may read, in the axKit, Claude menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-5.
- Use Claude in axKit, in the axKit, Claude menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-5.
- Check for updates at start, in the Options menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-9.
- Edit app keys file, in the Options menu. Reach: permissions, new-session. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-77.
- Keep a log of events, in the Options menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-9.
- Open the sounds folder, in the Options menu. Reach: permissions, new-session. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-77.
- Say why a command is refused, in the Options menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-9.
- Word said before a question, in the Options menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-9.
- Open settings file, in the Options, Developer menu. Reach: permissions, new-session. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-77.
- Entry sounds, in the Options, Text menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-9.
- Font, in the Options, Text menu. Reach: in-window. No alert, and no program runs it: by his own hands. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-10.
- Larger text, in the Options, Text menu. Reach: in-window. No alert, and no program runs it: by his own hands. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-10.
- Say new line, in the Options, Text menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-9.
- Smaller text, in the Options, Text menu. Reach: in-window. No alert, and no program runs it: by his own hands. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-10.
- Sound on headings, in the Options, Text menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-9.
- Sound on opening a window, in the Options, Text menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-9.
- Windows text size, in the Options, Text menu. Reach: in-window. No alert, and no program runs it: by his own hands. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-10.
- Edit theme file, in the Options, Theme menu. Reach: permissions, new-session. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-77.
- Reload theme, in the Options, Theme menu. Reach: in-window. No alert, and no program runs it: by his own hands. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-10.
- Theme on, in the Options, Theme menu. Reach: in-window. No alert, and no program runs it: by his own hands. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-10.

## By his hands alone, 4 commands

No program runs these, no alert names them and no step of a workflow does them, whatever is on. Each says the permission it is sorted under.

- axChatLocal, access layer for language model servers, in the axKit, Access layers menu. Under Agency. Reach: new-session, another-program. By his hands alone: no program and no step of a workflow. CR-2.
- axPass, access layer for KeePassXC, in the axKit, Access layers menu. Under Agency. Reach: new-session, another-program. By his hands alone: no program and no step of a workflow. CR-2.
- axClip, in the axKit, Apps menu. Under Agency. Reach: new-session, another-program. By his hands alone: no program and no step of a workflow. CR-2.
- Your reports, in the Help menu. Under Agency. Reach: network. By his hands alone: no program and no step of a workflow. CR-19.

## Undecided, 2 commands

- Close all windows, in the Window menu. U-1.
- Say the status, in the Window menu. U-2.
