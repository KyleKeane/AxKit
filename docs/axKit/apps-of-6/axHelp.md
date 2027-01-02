# axHelp

What was decided for axHelp, the helper of release 6. Decided 2026-12-31 and 2027-01-01, not built. A line without a name
is the maintainer's decision of 2027-01-01; any other says whose it is or its day. The rules are those of
`docs/axKit/apps-of-7.md`, and how axHelp finds its answers is `docs/axKit/local-help.md`. The window was walked through
in words, and is heard once more on the bench before the build.

## What it is

- **Takes the place of** today's axHelp, rebuilt local with no AI in it. Its Claude Code part goes, and a conversation with
  Claude is axAI's. It needs no consent and its answers carry no caution of an AI, since no AI writes them: the words
  are axKit's own guides, and an action is the user's own command, found by their own words (the assistant's).
- **Local or connected** (rules 1 and 4): local. The update and report requests are axNetwork's.
- **Protected or ordinary** (rules 4 and 11): protected. No axKit Tools, no MCP and no API ever reads or controls it. The
  axHelp app alone holds more than a window's permissions; a window's own axHelp, a later design, never does.
- **A window closed to it**: axHelp may ask there to be let in, and the user answers on the spot, with the answers of
  every permission request (bundle AX-11.19), starting on a deny. So it is an ordinary request, answered with Enter
  twice, and no grave alert (the assistant's reading). The yes lets axHelp into that one window, and everybody else
  stays shut out. It reaches no protected app (`docs/axKit/local-help.md`, LH-6.2).
- **A locked list**: axHelp does not read one. Asked about one, it says that the list is locked and can be opened in
  axList, until it answers about lists.
- **Keeps** (rule 7): nothing past its window; a log of questions is a switch, off at first.
- **Leaves it**: a request the user sends to axAI, one way, with nothing back; the name of a workflow, to axWorkflow, which
  runs it.
- **The hold** (rule 6): nothing to hold; it opens no file to edit.

## The window

- **The whole of it**: axHelp tells how to do things in axKit. Ctrl+Shift+Semicolon opens it from any program, as a field
  with a list under it. What the user types is the question, and the first row is Ask, so that Enter asks at once (the
  assistant's form of the maintainer's idea). Shift+Enter asks with the selected text, which is read in a window of
  a protected app only after a yes, asked first and starting on No. The answer comes from axKit's own
  guides, with the keys as the user has them. axHelp can also do the thing in the window the user came from, and
  always asks first, also where it is sure. Where it understood wrong, the user chooses Try another way.
- **It is a conversation** (the maintainer, 2026-12-31): a text that grows with a field under it, where it starts. Escape
  in the field hides it, and the user is back where they were. When it needs a choice it asks with a question
  (`docs/axKit/pieces.md`, "Windows"). The window that only names the two hotkeys goes. Text left unsent in the field
  is kept when the window hides, and a short word and a sound say so when it comes back (the assistant's reading).
- **Conversations**: one general conversation, and one for each app (the maintainer, 2026-12-20, and again
  2027-01-01). axHelp opens on that of the app whose window the user came from (the assistant's).
- **Workflows in the list**: those of a database that is set to be shown here (`axWorkflow.md`). The rows under Ask narrow
  by the words that are typed (the assistant's).
- **A template from the selected text** is made in axVault alone (`axVault.md`).
- **What it finds and does**: it finds axKit's built-in workflows, and reads them out or runs them. It changes a
  setting after one question for each. Beyond these it can tell the steps of a goal, say what a key does here, open an
  app, on a path or without, run a command of a window by its name, read a window's state, list and commands, add an
  item to a list and draft a report, and nothing else (the assistant's). F8 says why it gave this answer, and Ctrl+O
  opens the page the answer comes from.
- **Where it finds nothing** it offers to put the question into axAI, and the user sends it there. The offer is left out
  until axAI is built (the assistant's). The request and the selected text go, never the passages axHelp found.
- **Where no answer fits, or the chosen one was wrong**, it says so and offers a list of ways to try again, axAI among them
  (the maintainer, 2026-12-31). The way to axAI shows the list of conversations. One of them may be made the default:
  the last row of the list, taken by Enter on an empty field (the maintainer, 2026-12-31). What more the hand-over
  does is designed with axAI (the assistant's).
- **Nothing from outside**: it adds no MCP server and no other outside thing for now (the maintainer, 2026-12-25).
- **It is the one that matches what the user means**: the search of workflows in axOpen goes by their words alone
  (`axOpen.md`).
- **Enter while something waits for an answer** is refused first, with the reason, and opens it next, as in every app.
  After the last answer the user is back in the field, with the text still in place.

## How it finds its answers

The assistant's where no name stands. The rest of the design is in `docs/axKit/local-help.md`.

- **What is searched**: axKit's own guides and tables alone, never a file of the user's, a web page or what a window
  shows. The guides are brought into the built program with every piece of work (the maintainer, 2027-01-01). The same
  question gives the same answer on every computer.
- **An answer is the guide's own words**, with its source named, such as "axFile's guide, Bookmarks". axHelp rewords
  nothing, so it can make nothing up.
- **A key or a menu it names** comes from the tables of keys and commands; where a guide's prose differs, the table is
  right. Where nothing covers a question, it says so.
- **A workflow it reads out or runs** is changed in nothing, not a key, not a menu, not the order. Where a step types
  a name or a word, that is an example, and it is said to be one.
- **Six kinds of request**, told apart by rules alone: how to do something, what a key does, what a thing is, what is
  here, do it, and what is beyond axHelp.
- **The order of the rules**: fold the text, cut it into words, mend a word against the closed vocabulary or leave it,
  leave out the words of no weight, strip the endings of a short list, match against the tables.
- **A word it mended** is said with the word it took it for, and a mended request is shown before it runs.
- **Each request is read alone**; only the subject of the one before is carried over, so that "how do I undo that" is
  understood.
- **Its tables** of names, labels, titles and keys are written from the contract tables. One table of other words is
  written by hand, and each entry names the request that showed the need.
- **A thing it can do that takes a value** has a handful of fixed patterns, written with it and tested in the exam.
- **The index** is built in memory at the first request, over passages cut at the guides' headings, and is written to
  no file.

## Screenshots

- **They are axHelp's alone.** Nothing takes one to axAI.
- **They have no key of their own**: the rows after Ask read the text in a picture of the window the user came from, or of
  the whole screen, and save the picture. The picture is taken as its row is chosen, with axHelp out of the way, so a menu
  that was open is gone from it.
- **What is done with one**: axHelp reads the text in the picture on this computer, and cannot tell what the picture shows.
  Pictures are not kept: one is handled in memory and never written to the disk, unless the user chooses the row that
  saves it. Whether Windows' reader of text takes a picture so is measured first (the assistant's).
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
