# axChatLocal: its commands under the five permissions

A proposal: how the commands will be sorted when the gate of phase 3 is built. Nothing here is built into a window,
and it changes nothing an app does today.

Written by `tools/capabilities.ps1`, never by hand: a part of [the capabilities of axKit](../capabilities.md),
which holds what stands before every row (the switch of requests, the class never, the rules of the security
record), the decisions, what each word here means, the rules by their ids and the undecided questions.

axChatLocal has 112 commands in the inventory: the 48 of its own below, and 64 that every app has alike, which stand once in [the commands every app has](every-app.md). A sensitive app: it starts every session refusing requests from outside and is opened to a program only by his own hands, for the session, through its own form, which has no Admin row; no program and no step of a workflow lifts the refusal (D8, D10, D17, D21). So nothing below is reached by a program until he has opened the window to requests himself.

## Read: what it lets a program do, 1 command

- This app is sensitive: its door to axKit Tools is in the Session menu, in the axKit, axKit Tools menu. Reach: in-window. CR-3.

## Control: what it lets a program do, 1 command

- Bookmark this line, in the Context menu. Reach: in-window. CR-47.

## Automate: what it lets a program do, 12 commands

- Switch between the view and the field, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Conversation, in the Navigation menu. Reach: moves-him. CR-53.
- Find, in the Navigation menu. Reach: moves-him. CR-40.
- Find next, in the Navigation menu. Reach: moves-him. CR-40.
- Find previous, in the Navigation menu. Reach: moves-him. CR-40.
- Latest response, in the Navigation menu. Reach: moves-him. CR-53.
- Message field, in the Navigation menu. Reach: moves-him. CR-53.
- Next bookmark, in the Navigation menu. Reach: moves-him. CR-53.
- Previous bookmark, in the Navigation menu. Reach: moves-him. CR-53.
- Choose the model, in the Session menu. Reach: moves-him. CR-53.
- Models, in the Session menu. Reach: moves-him. CR-53.
- Open a conversation, in the Session menu. Reach: moves-him. CR-53.

## Agency: what it lets a program do, 13 commands

- Remove the kept conversation: Delete in Open a conversation's list, a key with no menu item. Reach: no-undo. Open question: U-5, U-7, U-10. CR-30.
- Send: Enter in the message field, a key with no menu item. Reach: another-program. Asks each time: sent-text. Open question: U-5. CR-31.
- Send the message, in the Actions menu. Reach: another-program. Asks each time: sent-text. CR-54.
- Stop the reply, in the Actions menu. Reach: another-program. Asks each time: sent-text. CR-54.
- Copy the selection, in the Context menu. Reach: another-program. Needs as well: Read. Open question: U-7, U-11. CR-65.
- Quote this line into the message, in the Context menu. Reach: his-next-key, another-program. Asks each time: sent-text. CR-56.
- llama.cpp's server, in the Help, Chat resources menu. Reach: another-program, network. Asks each time: program-start. Open question: U-7. CR-61.
- Exit, in the Session menu. Reach: no-undo. CR-70.
- Forget the kept key, in the Session menu. Reach: no-undo. Open question: U-7, U-10. CR-24.
- New conversation, in the Session menu. Reach: no-undo. CR-70.
- Save conversation as text, in the Session menu. Reach: outside-files. Asks each time: path. Open question: U-4, U-7. CR-64.
- Start the server, in the Session menu. Reach: another-program. Asks each time: program-start. Open question: U-7. CR-57.
- Stop the server, in the Session menu. Reach: another-program. Open question: U-3, U-7. CR-25.

## Admin: what no program does, 17 commands

A sensitive app's form has no Admin row: no program and no step of a workflow does any of these, and none of the commands of Admin exists there. Each is his own hands', where the command or the setting stands (D8, D10, D21).

- Background music on or off, a key with no menu item. Reach: permissions. No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). Open question: U-5. CR-36.
- "Queued" after a message that waits its turn, in the Options, Announcements menu. Reach: permissions. No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-8.
- Keep conversations, in the Options, Conversations menu. Reach: permissions. No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-9.
- Keep conversations for, in the Options, Conversations menu. Reach: permissions. No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-9.
- Show the model's thinking, in the Options, Conversations menu. Reach: in-window. No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-10.
- Go to a question as it arrives while I read the conversation, in the Options, General menu. Reach: permissions. No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-9.
- Background music while a reply is on its way, in the Options, Sounds menu. Reach: permissions. No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-8.
- Chimes: ready, sent, replying, done, in the Options, Sounds menu. Reach: permissions. No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-8.
- Speak replies: all lines, in the Options, Speech menu. Reach: permissions. No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-8.
- Speak replies: first lines, in the Options, Speech menu. Reach: permissions. No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-8.
- Speak replies: none, in the Options, Speech menu. Reach: permissions. No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-8.
- Announce "Done", in the Options, When the reply is done menu. Reach: permissions. No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-8.
- Flash the taskbar button, in the Options, When the reply is done menu. Reach: permissions. No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-8.
- Louder alert when the window is in the background, in the Options, When the reply is done menu. Reach: permissions. No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-8.
- A new connection, in the Session menu. Reach: permissions, another-program. No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-11.
- Block the server's traffic, in the Session menu. Reach: permissions, another-program. No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-11.
- Change a saved connection, in the Session menu. Reach: permissions, another-program. No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-11.

## By his hands alone, 1 command

No program runs these, no alert names them and no step of a workflow does them, whatever is on. Each says the permission it is sorted under.

- Open this window to axKit Tools, in the Session menu. Under Admin. Reach: permissions. By his hands alone: no program and no step of a workflow. CR-74.

## Undecided, 3 commands

- The guard: Escape sends nothing, a key with no menu item. U-2.
- Say the details, in the Actions menu. U-2.
- Safety, in the Session menu. U-2.
