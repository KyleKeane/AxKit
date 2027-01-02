# axHelp

What was decided for axHelp, the helper of release 6. Decided 2026-12-31 and 2027-01-01, not built. A line without a name
is the maintainer's decision of 2027-01-01; any other says whose it is or its day. The rules are those of
`docs/axKit/apps-of-7.md`, and how axHelp finds its answers is `docs/axKit/local-help.md`. The window was walked through
in words, and is heard once more on the bench before the build.

## What it is

- **Takes the place of** today's axHelp, rebuilt local with no AI in it. Its Claude Code part goes, and a conversation with
  Claude is axAI's.
- **Local or connected** (rules 1 and 4): local. The update and report requests are axNetwork's.
- **Protected or ordinary** (rules 4 and 11): protected. No axKit Tools, no MCP and no API ever reads or controls it. The
  axHelp app alone holds more than a window's permissions; a window's own axHelp, a later design, never does.
- **A window closed to it**: axHelp may raise a request there that the user can allow, a grave alert answered by its own
  gesture (bundle AX-11.20), with the usual answers (bundle AX-11.19): deny once or for this session, allow once, for
  this session, or for 5, 15 or 60 minutes. The yes lets axHelp into that one window, and everybody else stays shut out. It reaches no protected app (`docs/axKit/local-help.md`, LH-6.2).
- **A locked list**: axHelp does not read one until it answers about lists.
- **Keeps** (rule 7): nothing past its window; a log of questions is a switch, off at first.
- **Leaves it**: a request the user sends to axAI, one way, with nothing back; the name of a workflow, to axWorkflow, which
  runs it.
- **The hold** (rule 6): nothing to hold; it opens no file to edit.

## The window

- **The whole of it**: axHelp tells how to do things in axKit. Ctrl+Shift+Semicolon opens it from any program, as a field
  with a list under it. What the user types is the question, and the first row is Ask, so that Enter asks at once (the
  assistant's form of the maintainer's idea). Shift+Enter asks with the selected text, which is read in a window of
  a protected app only after a yes, asked first and starting on No. The answer comes from axKit's own
  guides, with the keys as the user has them. axHelp can also do the thing in the window the user came from, and asks
  first. Where it understood wrong, the user chooses Try another way.
- **It is a conversation** (the maintainer, 2026-12-31): a text that grows with a field under it, where it starts. Escape
  in the field hides it, and the user is back where they were. When it needs a choice it asks with a question
  (`docs/axKit/pieces.md`, "Windows"). The window that only names the two hotkeys goes.
- **Conversations**: one general conversation, and one for each app (the maintainer, 2026-12-20, and again 2027-01-01).
- **Workflows in the list**: those of a database that is set to be shown here (`axWorkflow.md`). The rows under Ask narrow
  by the words that are typed (the assistant's).
- **A template from the selected text** is made in axVault alone (`axVault.md`).
- **What it finds and does**: it finds axKit's built-in workflows, and reads them out or runs them. It changes a setting
  after one question for each. F8 says why it gave this answer, and Ctrl+O opens the page the answer comes from.
- **Where it finds nothing** it offers to put the question into axAI, and the user sends it there. The offer is left out
  until axAI is built (the assistant's).
- **Where no answer fits, or the chosen one was wrong**, it says so and offers a list of ways to try again, axAI among them
  (the maintainer, 2026-12-31).
- **Nothing from outside**: it adds no MCP server and no other outside thing for now (the maintainer, 2026-12-25).
- **It is the one that matches what the user means**: the search of workflows in axOpen goes by their words alone
  (`axOpen.md`).
- **Enter while something waits for an answer** is refused first, with the reason, and opens it next, as in every app.
  After the last answer the user is back in the field, with the text still in place.

## Screenshots

- **They are axHelp's alone.** Nothing takes one to axAI.
- **They have no key of their own**: the rows after Ask read the text in a picture of the window the user came from, or of
  the whole screen, and save the picture. The picture is taken as its row is chosen, with axHelp out of the way, so a menu
  that was open is gone from it.
- **What is done with one**: axHelp reads the text in the picture on this computer, and cannot tell what the picture shows.
  Pictures are not kept.
- **What is private**: each window of axKit covers what it holds as private before axHelp gets its picture. A protected app
  gives none. Another program's window cannot do that, so axHelp takes it as it is, and it stays on this computer (the
  assistant's reading).

## A window's own axHelp

It comes after this app: a form that acts in that window alone, under its permissions. Its key is Shift+F1.

## What goes

- The talk with Claude, general questions, and work on the user's files or computer.
- Choosing the model, keeping it ready in the background, the working folder, the guides folder, ending Claude, the working
  music and Interrupt.
- The last twenty pictures, and opening the last one in axRead.
- The Quit command; the key can be switched off in axSettings.
- Claude's answers on Shift+F1 in every window.

## Built-in workflows

All five:

1. Ask axHelp how to do something.
2. Ask about the window you are in.
3. Let axHelp do it for you.
4. Try again when axHelp got it wrong.
5. Find a workflow, read it, or have it run.
