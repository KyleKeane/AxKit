# axInbox

What was decided for axInbox, a new app of release 6: one list of what waits for the user's answer. Decided 2026-12-25 to
2027-01-01, not built. A line without a name is the maintainer's decision of 2027-01-01; any other says whose it is or its
day. The rules are those of `docs/axKit/apps-of-7.md`, and how a request is carried and answered is bundle AX-11.24. The
window was walked through in words, and is heard once more on the bench before the build.

## What it is

- **Takes the place of** nothing of today: it is new. In release 6 it has its first form (the maintainer, 2026-12-31): one
  list of every request of a program that waits for the user in any axKit window, and of what a hidden window has to tell.
  Windows' own notifications come after release 6, in one list with axKit's, the newest first, each read, acted on or
  cleared.
- **Local or connected** (rule 1): local. It makes no network request.
- **Protected or ordinary** (rule 11): protected, closed to every program for good, since it carries answers (the
  maintainer, 2026-12-31).
- **Keeps** (rule 7): nothing is decided to be kept. The requests are those that wait in the windows.
- **Leaves it**: the answer the user's own key gave, to the window the request waits in.
- **The hold** (rule 6): nothing to hold; it opens no file.

## The window

- **Its key**: Ctrl+Shift+Left bracket opens it from any program. It can be switched off in axSettings, as every key that
  works from any program. Nothing opens axInbox by itself. A second start goes to the window that is open. It starts
  on nothing, and its part of the background process is ready from sign-in (the assistant's).
- **Going through it**: Enter opens a request, and after its answer the next one follows. Most start on Deny. Delete
  answers No at once.
- **The order**: the oldest first.
- **Who asks**: the row says the program's name and its file, both.
- **Answering** (the maintainer, 2026-12-25): a program's question is listed and answered here. A grave alert is answered
  here too, to allow and to deny, by the same special gesture as in its window. Its answers are those of every
  permission request (bundle AX-11.19), the same here as in its window. axInbox answers nothing by itself and asks
  nothing for a program.
- **The page of a request** (the maintainer, 2026-12-25) is a form over the whole window: all its details in a
  read-only Markdown text, and a button for every action, sending a report among them.
- **A request's id** is not spoken as the list is gone through (the maintainer, 2026-12-25). It is its window's id and
  a count, and stands in the log, in the alert's record and in the answer (the assistant's).
- **"Deny for this session"** stands in the list of notifications, and the user can take it back.
- **It speaks for a hidden window**: a window that is hidden makes no sound and says nothing. axInbox passes on its
  questions, its failures and Done: the sound and one short line with the app and the kind, never the window's text. They
  stay in the list until they are seen. The part of axInbox that runs in the background says them, also while axInbox's
  own window is closed (the assistant's).
- **Each request still waits in its own window**, and no window depends on axInbox (the maintainer, 2026-12-25).
- **Nothing runs out of time** (the maintainer, 2026-12-25): a request ends by the user's answer, by the command that ends
  every permission given for a session, by the session's end, or when the one who asked is gone.

## Built-in workflows

One, for reading: Answer what programs ask of you.
