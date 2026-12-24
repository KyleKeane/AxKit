# axHelp: its commands under the five permissions

A proposal: how the commands will be sorted when the gate of phase 3 is built. Nothing here is built into a window,
and it changes nothing an app does today.

Written by `tools/capabilities.ps1`, never by hand: a part of [the capabilities of axKit](../capabilities.md),
which holds what stands before every row (the switch of requests, the class never, the rules of the security
record), the decisions, what each word here means, the rules by their ids and the undecided questions.

axHelp has 81 commands in the inventory: the 17 of its own below, and 64 that every app has alike, which stand once in [the commands every app has](every-app.md). Where he has set nothing, its windows start allowing requests from outside: a program's request raises the alert (D20).

## Read: what it lets a program do, 2 commands

- Nothing for the focus here yet, in the Context menu. Reach: in-window. CR-1.
- Nothing to move to here yet, in the Navigation menu. Reach: in-window. CR-1.

## Control: what it lets a program do, 0 commands

None.

## Automate: what it lets a program do, 1 command

- Hide, in the Session menu. Reach: moves-him. CR-46.

## Agency: what it lets a program do, 6 commands

- Claude's working folder, in the Actions menu. Reach: new-session. Open question: U-7. CR-49.
- Open the conversation, in the Actions menu. Reach: another-program. Asks each time: program-start. Open question: U-7. CR-57.
- Open the last screenshot in axPreview, in the Actions menu. Reach: new-session. Open question: U-7. CR-49.
- Put a picture file into the conversation, in the Actions menu. Reach: another-program. Asks each time: sent-text. CR-54.
- Claude Code, in the Help, Claude resources menu. Reach: another-program, network. Asks each time: program-start. Open question: U-7. CR-61.
- Quit axHelp, in the Session menu. Reach: no-undo. CR-70.

## Admin: what no program does, 8 commands

A program that uses Admin runs the five commands of Admin and none of these: each is his own hands', where the command stands.

- axKit Tools can control this app, in the axKit, axKit Tools menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-5.
- axKit Tools can read this app, in the axKit, axKit Tools menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-5.
- Hotkey, in the Options menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-9.
- Keep the conversation ready in the background, in the Options menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-9.
- Balanced (Sonnet), in the Options, Conversation model menu. Reach: in-window. No alert, and no program runs it: by his own hands. CR-10.
- Fast (Haiku), in the Options, Conversation model menu. Reach: in-window. No alert, and no program runs it: by his own hands. CR-10.
- Strongest (Opus), in the Options, Conversation model menu. Reach: in-window. No alert, and no program runs it: by his own hands. CR-10.
- Start with Windows, in the Options, General menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-9.
