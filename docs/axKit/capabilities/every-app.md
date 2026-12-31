# The commands every app has, under the seven permissions

A proposal: how the commands will be sorted when the gate of phase 3 is built. Nothing here is built into a window,
and it changes nothing an app does today.

Written by `tools/capabilities.ps1`, never by hand: a part of [the capabilities of axKit](../capabilities.md),
which holds what stands before every row (Ask, the askers, the class never, the rules of the security record),
the decisions, what each word here means, the rules by their ids and the undecided questions.

Every app of axKit has these 67 commands alike, so they stand here once and on no app's page. In a protected app (axClipboard, axHelp, axPass, axWorkflow) none of them answers a program, and in an item window (axList, axTemplate) a program's change goes to the inbox: each line says so where it holds.

## Read: what "Programs may read" lets a program do, 0 commands

None.

## Edit here: what "Programs may edit here" lets a program do, 1 command

- Copy diagnostics, in the Help, Diagnostics menu. Reach: another-program. Asks each time: clipboard. Needs as well: Read. Askers: a program, a proved axHelp and a locked workflow's run, under Edit here and Read. In axList, axTemplate: a program's change goes to the inbox, and a proved axHelp writes past the inbox, a kept command line apart (AE-1) and a locked workflow's run writes past the inbox, a kept command line apart (AE-3). In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). CR-65.

## Move my focus: what "Programs may move my focus" lets a program do, 11 commands

- Keyboard shortcuts, in the Help menu. Reach: moves-him. Askers: a program, a proved axHelp and a locked workflow's run, under Move my focus. In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). CR-41.
- Send a report, in the Help menu. Reach: moves-him. Askers: a program, a proved axHelp and a locked workflow's run, under Move my focus. In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). CR-53.
- Sounds, in the Help menu. Reach: moves-him. Askers: a program, a proved axHelp and a locked workflow's run, under Move my focus. In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). CR-41.
- User guide, in the Help menu. Reach: moves-him. Askers: a program, a proved axHelp and a locked workflow's run, under Move my focus. In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). CR-41.
- Attribution, in the Help, About menu. Reach: moves-him. Askers: a program, a proved axHelp and a locked workflow's run, under Move my focus. In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). CR-41.
- axKit guide, in the Help, About menu. Reach: moves-him. Askers: a program, a proved axHelp and a locked workflow's run, under Move my focus. In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). CR-41.
- Licence, in the Help, About menu. Reach: moves-him. Askers: a program, a proved axHelp and a locked workflow's run, under Move my focus. In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). Open question: U-3. CR-76.
- Privacy, in the Help, About menu. Reach: moves-him. Askers: a program, a proved axHelp and a locked workflow's run, under Move my focus. In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). CR-41.
- Third-party notices, in the Help, About menu. Reach: moves-him. Askers: a program, a proved axHelp and a locked workflow's run, under Move my focus. In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). CR-41.
- Version, in the Help, About menu. Reach: moves-him. Askers: a program, a proved axHelp and a locked workflow's run, under Move my focus. In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). CR-41.
- Test a key, in the Help, Diagnostics menu. Reach: moves-him. Askers: a program, a proved axHelp and a locked workflow's run, under Move my focus. In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). X-3.

## Send to my apps: what "Programs may send to my apps" lets a program do, 15 commands

- axChatCloud, access layer for Claude Code, in the axKit, Access layers menu. Reach: new-session, another-program. Asks each time: program-start. Needs as well: Run commands. Askers: a program, a proved axHelp and a locked workflow's run, under Send to my apps and Run commands. In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). Open question: U-3. CR-14.
- axChatLocal, access layer for language model servers, in the axKit, Access layers menu. Reach: new-session, another-program. Asks each time: program-start. Needs as well: Run commands. Askers: a program, a proved axHelp and a locked workflow's run, under Send to my apps and Run commands. In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). Open question: U-3. CR-94.
- axMCP, access layer for MCP servers, in the axKit, Access layers menu. Reach: new-session, another-program. Asks each time: program-start. Needs as well: Run commands. Askers: a program, a proved axHelp and a locked workflow's run, under Send to my apps and Run commands. In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). Open question: U-3. CR-14.
- axTerminal, access layer for your shell, in the axKit, Access layers menu. Reach: new-session, another-program. Asks each time: program-start. Needs as well: Run commands. Askers: a program, a proved axHelp and a locked workflow's run, under Send to my apps and Run commands. In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). Open question: U-3. CR-14.
- axCalc, in the axKit, Apps menu. Reach: new-session. Askers: a program, a proved axHelp and a locked workflow's run, under Send to my apps. In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). Open question: U-3. CR-15.
- axDown, in the axKit, Apps menu. Reach: new-session. Askers: a program, a proved axHelp and a locked workflow's run, under Send to my apps. In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). Open question: U-3. CR-15.
- axFile, in the axKit, Apps menu. Reach: new-session. Askers: a program, a proved axHelp and a locked workflow's run, under Send to my apps. In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). Open question: U-3. CR-15.
- axJSON, in the axKit, Apps menu. Reach: new-session. Askers: a program, a proved axHelp and a locked workflow's run, under Send to my apps. In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). Open question: U-3. CR-15.
- axList, in the axKit, Apps menu. Reach: new-session. Askers: a program, a proved axHelp and a locked workflow's run, under Send to my apps. In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). Open question: U-3. CR-15.
- axMedia, in the axKit, Apps menu. Reach: new-session. Askers: a program, a proved axHelp and a locked workflow's run, under Send to my apps. In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). Open question: U-3. CR-15.
- axOpen, in the axKit, Apps menu. Reach: new-session. Askers: a program, a proved axHelp and a locked workflow's run, under Send to my apps. In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). Open question: U-3. CR-15.
- axProcess, in the axKit, Apps menu. Reach: new-session. Askers: a program, a proved axHelp and a locked workflow's run, under Send to my apps. In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). Open question: U-3. CR-15.
- axRead, in the axKit, Apps menu. Reach: new-session. Askers: a program, a proved axHelp and a locked workflow's run, under Send to my apps. In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). Open question: U-3. CR-15.
- axTemplate, in the axKit, Apps menu. Reach: new-session. Askers: a program, a proved axHelp and a locked workflow's run, under Send to my apps. In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). Open question: U-3. CR-15.
- Claude's working folder, in the axKit, Claude menu. Reach: new-session. Askers: a program, a proved axHelp and a locked workflow's run, under Send to my apps. In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). Open question: U-3. CR-17.

## Run commands: what "Programs may run commands" lets a program do, 1 command

- axKit on GitHub, in the Help, About menu. Reach: another-program, network. Asks each time: address. Askers: a program, a proved axHelp and a locked workflow's run, under Run commands. In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). CR-62.

## Change settings: what "Programs may change settings" lets a program do, 6 commands

- Font, in the Options, Text menu. Reach: in-window. Asks each time: setting-change. Askers: a program, a proved axHelp and a locked workflow's run, under Change settings. In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). CR-10.
- Larger text, in the Options, Text menu. Reach: in-window. Asks each time: setting-change. Askers: a program, a proved axHelp and a locked workflow's run, under Change settings. In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). CR-10.
- Smaller text, in the Options, Text menu. Reach: in-window. Asks each time: setting-change. Askers: a program, a proved axHelp and a locked workflow's run, under Change settings. In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). CR-10.
- Windows text size, in the Options, Text menu. Reach: in-window. Asks each time: setting-change. Askers: a program, a proved axHelp and a locked workflow's run, under Change settings. In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). CR-10.
- Reload theme, in the Options, Theme menu. Reach: in-window. Asks each time: setting-change. Askers: a program, a proved axHelp and a locked workflow's run, under Change settings. In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). CR-10.
- Theme on, in the Options, Theme menu. Reach: in-window. Asks each time: setting-change. Askers: a program, a proved axHelp and a locked workflow's run, under Change settings. In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). CR-10.

## What no program does, 31 commands

No program runs these and no alert names them, whatever is on; each names its entry of the class never, and where a proved asker's exception covers that entry, its line says so.

- axHelp, access layer for Claude Code, in the axKit, Access layers menu. No program: N-11. Reach: new-session, another-program. Askers: his hands alone (N-11). CR-2.
- axPass, access layer for KeePassXC, in the axKit, Access layers menu. No program: N-11. Reach: new-session, another-program. Askers: his hands alone (N-11). CR-2.
- axClipboard, in the axKit, Apps menu. No program: N-11. Reach: new-session, another-program. Askers: his hands alone (N-11). CR-2.
- axWorkflow, in the axKit, Apps menu. No program: N-11. Reach: new-session, another-program. Askers: his hands alone (N-11). CR-2.
- Add axKit to Claude Code, in the axKit, axKit Tools menu. No program: N-6. Reach: permissions. Askers: no program; a proved axHelp only requests each change of him, a grave alert in the window whose permission changes, which names who asks, and may request that he turn Ask on; its design is his to review, and its row is not written in code before (AE-2); a locked workflow's run never makes the change itself: it requests of him each change its second consent listed, the request that he turn Ask on among them, each a grave alert at the run (AE-4). In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). CR-5.
- Control on for all apps, in the axKit, axKit Tools menu. No program: N-6. Reach: permissions. Askers: no program; a proved axHelp only requests each change of him, a grave alert in the window whose permission changes, which names who asks, and may request that he turn Ask on; its design is his to review, and its row is not written in code before (AE-2); a locked workflow's run never makes the change itself: it requests of him each change its second consent listed, the request that he turn Ask on among them, each a grave alert at the run (AE-4). In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). CR-5.
- Off for all apps, in the axKit, axKit Tools menu. No program: N-6. Reach: permissions. Askers: no program; a proved axHelp only requests each change of him, a grave alert in the window whose permission changes, which names who asks, and may request that he turn Ask on; its design is his to review, and its row is not written in code before (AE-2); a locked workflow's run never makes the change itself: it requests of him each change its second consent listed, the request that he turn Ask on among them, each a grave alert at the run (AE-4). In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). CR-5.
- Read on for all apps, in the axKit, axKit Tools menu. No program: N-6. Reach: permissions. Askers: no program; a proved axHelp only requests each change of him, a grave alert in the window whose permission changes, which names who asks, and may request that he turn Ask on; its design is his to review, and its row is not written in code before (AE-2); a locked workflow's run never makes the change itself: it requests of him each change its second consent listed, the request that he turn Ask on among them, each a grave alert at the run (AE-4). In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). CR-5.
- Read the log, in the axKit, axKit Tools menu. No program: N-1. Reach: new-session. Askers: his hands alone (N-1). CR-4.
- Ask about this window, in the axKit, Claude menu. No program: N-11. Reach: new-session, another-program, network. Askers: his hands alone (N-11). CR-16.
- Choose Claude Code's program, in the axKit, Claude menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-96.
- Choose Claude's working folder, in the axKit, Claude menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-96.
- Folders Claude may read, in the axKit, Claude menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-96.
- Use Claude in axKit, in the axKit, Claude menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-96.
- Command palette, in the Help menu. No program: N-18. Reach: moves-him, his-next-key. Askers: his hands alone (N-18). CR-18.
- Your reports, in the Help menu. No program: N-8. Reach: network. Askers: his hands alone (N-8). CR-19.
- Check for updates at start, in the Options menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-9.
- Clear recent files and folders, in the Options menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-9.
- Edit app keys file, in the Options menu. No program: N-1. Reach: permissions, new-session. Askers: his hands alone (N-1). CR-77.
- Keep a log of events, in the Options menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-9.
- Keep recent files and folders, in the Options menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-9.
- Open the sounds folder, in the Options menu. No program: N-1. Reach: permissions, new-session. Askers: his hands alone (N-1). CR-77.
- Say why a command is refused, in the Options menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-9.
- Word said before a question, in the Options menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-9.
- Detailed log, in the Options, Developer menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-8.
- Open settings file, in the Options, Developer menu. No program: N-1. Reach: permissions, new-session. Askers: his hands alone (N-1). CR-77.
- Entry sounds, in the Options, Text menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-9.
- Say new line, in the Options, Text menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-9.
- Sound on headings, in the Options, Text menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-9.
- Sound on opening a window, in the Options, Text menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-9.
- Edit theme file, in the Options, Theme menu. No program: N-1. Reach: permissions, new-session. Askers: his hands alone (N-1). CR-77.

## Undecided, 2 commands

- Close all windows, in the Window menu. U-1.
- Say the status, in the Window menu. U-2.
