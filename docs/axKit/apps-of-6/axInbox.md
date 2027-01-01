# axInbox

What was decided for axInbox, a new app of release 6: one list of what waits for the user's answer. Decided 2026-12-25 to
2027-01-01, not built. A line without a name is the maintainer's decision of 2027-01-01; any other says whose it is or its
day. The rules are those of `docs/axKit/apps-of-7.md`, and how a request is carried and answered is bundle AX-11.24. The
window was walked through in words, and is heard once more on the bench before the build.

## What it is

- **Takes the place of** nothing of today: it is new. In release 6 it has its first form (the maintainer, 2026-12-31): one
  list of every request of a program that waits for the user in any axKit window. Windows' own notifications come after
  release 6.
- **Local or connected** (rule 1): local. It makes no network request.
- **Protected or ordinary** (rule 11): protected, closed to every program for good, since it carries answers (the
  maintainer, 2026-12-31).
- **Keeps** (rule 7): nothing is decided to be kept. The requests are those that wait in the windows.
- **Leaves it**: the answer the user's own key gave, to the window the request waits in.
- **The hold** (rule 6): nothing to hold; it opens no file.

## The window

- **Its key**: Ctrl+Shift+Left bracket opens it from any program. It can be switched off in axSettings, as every key that
  works from any program.
- **The order**: the oldest first.
- **Who asks**: the row says the program's name and its file, both.
- **Answering** (the maintainer, 2026-12-25): a program's question is listed and answered here. A grave alert is answered
  here too, to allow and to deny, by the same special gesture as in its window. Every request has a page with all its
  details.
- **Each request still waits in its own window**, and no window depends on axInbox (the maintainer, 2026-12-25).
- **Nothing runs out of time** (the maintainer, 2026-12-25): a request ends by the user's answer, by the command that ends
  every permission given for a session, by the session's end, or when the one who asked is gone.

## Built-in workflows

One, for reading.

## Not settled

- The name of the built-in workflow is not given in the walk.
- What axInbox starts on, what a second start does, and what of it is ready from sign-in on.
