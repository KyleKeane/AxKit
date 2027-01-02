# axNetwork

What was decided for axNetwork, a new app of release 6: the one door to the network. Decided 2026-12-30 to 2027-01-01, not
built. A line without a name is the maintainer's decision of 2027-01-01; any other says whose it is or its day. The rules
are those of `docs/axKit/apps-of-7.md`, with its part "Two doors, held hard". Each connection is a row of
`src/AxKit.Core/Contracts/ConnectionTable.cs`. The window was walked through in words, and is heard once more on the
bench before the build.

## What it is

- **Takes the place of** what every window does today for axKit itself (the maintainer, 2026-12-31; rule 1's table): the
  update check and the download of an update, the installers of outside programs, the sending of reports, and the
  download of a model. With the list of connections, this is its first form.
- **It is no firewall**: it shuts axKit's own requests, and whether a program that reaches the network starts at all.
  What a started program then sends does not pass through it, and axKit sees, records and changes nothing of it.
- **Local or connected** (rule 1): connected.
- **Protected or ordinary** (rule 11): protected, closed to every program for good. No workflow acts in it (`axWorkflow.md`).
- **Keeps** (rule 7): the connections that were opened, encrypted. After a restart the master password is asked before a
  connection can be used (bundle AX-11.25).
- **Leaves it**: what each connection names in its row. Each connected app makes its own requests, from its own process,
  through the door; axNetwork makes those of axKit itself (the maintainer, 2026-12-30).
- **The hold** (rule 6): nothing to hold; it opens no file to edit.

## The window

- **The whole of it**: one list in five parts, Connections, Updates, Programs to install, Reports and AI models. F9
  says how far a download is. A second start goes to the window that is open, and it starts on nothing (the
  assistant's).
- **The list of connections** (the maintainer, 2026-12-30): each row is one connection, with what it reaches, which app
  asked, whether it is open and what has crossed. Each is shut until the user opens it, and closing it disconnects at
  once. An app whose connection is shut says so and names axNetwork. The door each app's request goes through asks
  before each one whether its connection is open, and writes what crossed into the record this list shows (the
  assistant's).
- **Updates**: axKit never looks for one by itself, only when the user asks (the maintainer, 2026-12-31). The rest is
  "Updates", below.
- **After an update** axNetwork alone opens, and says the new version.
- **The background process** starts by itself after an update, and after the computer starts again, so that the keys from
  any program work. Of the windows axNetwork alone opens, and only after an update. It is stopped before an update
  installs and started again, hidden, after it. What it held in memory alone ends with the stop.
- **Reports**: F4 stays in every window and writes the sealed report (the maintainer, 2026-12-31). After Send it
  leaves at once if the connection for reports is open. Otherwise it waits here, and the user is told. Opening the
  connection sends nothing: the user sends each one that waited. The rest is "Reports", below.
- **Installers**: an app that misses an outside program only names it, and the install is here (the assistant's
  recommendation, the maintainer's to change). The rest is "Programs to install", below.
- **AI models**: one small model is offered, one pinned file fetched over HTTPS at the user's press, its size and its
  licence said first (the maintainer, 2026-12-05).

## Updates

- **The question about an update** never starts on an answer that installs: installing takes a deliberate move (the
  maintainer, 2026-12-22).
- **Its answers**: install and restart, install and close, or cancel. The two that install say the acceptance in their
  own words, "I accept all terms, install and restart" and "I accept all terms, install and close", and Open release
  page stands beside them. The dialog begins with the reminder that installing means accepting that version's licence
  and NOTICE.md, which its notes link (the assistant's, but for the three ways).
- **One progress** is shown for the download and the install. Cancel counts until the download is unpacked, and the
  version in use stays; once the install runs, Cancel says that it no longer applies (the assistant's).
- **An update that fails**, at whatever step, leaves the version in use as it was. What the dialog shows is "When an
  install or an update fails", below.
- **A window that stays open over an update** goes on as the version it was started as, and says that the new one
  starts with the next start (the assistant's).
- **Every sentence about an update** names axKit and its version, never an app (the assistant's).
- **In the Store's copy** the update is the Store's: axNetwork downloads and installs none there, says where the copy
  stands and opens the Store's page. A look for the newest version only asks GitHub for its number (the assistant's).

## Programs to install

- **Which**: Claude Code and llama.cpp, each by its maker's own package, and only at the user's press. Nothing is
  installed by itself, axKit's own installer installs no outside program, and KeePassXC is not among them.
- **The question before an install** starts on the answer that installs nothing (the assistant's).
- **The yes to an install** counts for the install alone: an app's own agreement is asked at its first connection (the
  assistant's).
- **An install runs silent**: every question of the installer is answered beforehand, and no window of it opens (the
  assistant's).
- **One install runs at a time.** axKit waits fifteen minutes for the installer (NumberTable, InstallerMinutes), then
  says that it stopped waiting. It never ends the installer, and no second install starts until the first has ended
  (the assistant's).
- **Without winget**, on an older Windows, the maker's download page opens in its place (the assistant's).
- **No start at sign-in and no window of the program**: an install through axKit adds neither, since a window that
  opens at every sign-in stands between the user and the screen reader. For a program that has a window, the user's
  entries at sign-in are read before and after its install; a new one that names the program is said at the end, with
  where to turn it off, and axKit never removes it (the assistant's).
- **axKit removes no outside program**: that is Windows' Settings, Apps (the assistant's).

## When an install or an update fails

The dialog says what failed and shows the log of what happened, with a button that copies it. Personal paths are
hidden in it, so that only general facts are passed on (the maintainer, 2026-10-25). It holds axKit's version,
Windows' version and the installer's exit code and output, or the error; beside it stand Try again for an install, the
maker's download page or the release's page, and Close. Every install is logged (the assistant's).

## Reports

- **Sealed at once**: its writer sees that it was sent and when, and no readable report stays on the computer. It goes
  into a private repository, with no sign-in to GitHub (the maintainer, 2026-11-14).
- **What names the sender**: a random install id alone, no account, no name and no hardware id (the maintainer,
  2026-11-14). The form never asks who the user is or how to reach them; who wants an answer writes that in their own
  words (the assistant's).
- **The agreement before the first report**, given once, with a box to check, says all of this: the report is sealed
  on this computer, and only the maintainer's key opens it; it is kept as an issue of a private repository that the
  sending token in every copy can read and change, so that the seal is what keeps it private; the maintainer may read
  it with tools of their choice, AI assistants among them; GitHub keeps the sealed text and sees the time and the
  network address; the install id, the version, the kind and the time are not sealed (the maintainer, 2026-12-13). It
  says too that nothing names the user unless they write it or check the box for more detail, and that a report may be
  quoted or summed up in public with nothing that identifies its writer (the assistant's).
- **A blocked install or version sends nothing** (the maintainer, 2026-11-14): the public list of blocked ones is read
  before sending. An install is told so with its install id, and its dialog starts on Close and offers Copy install
  id, after which it stays, and Open the block list page, where to ask if it is a mistake: the list's own repository,
  never that of the reports, which no user can open. A blocked version is told to update axKit.
- **What is not built**: no form asks to be unblocked, and nothing limits reports but the gap between two
  (NumberTable, ReportGapSeconds); against real abuse the sending token is revoked. No report goes through GitHub's
  own form in the browser: it would be plain text, under the user's own account, into a repository no user can reach.
- **Deleting a report here** removes the file on this computer alone; what was sent stays with the maintainer, and the
  user is told so (the assistant's).

### The envelope of a report

What is sent: the sealed report and what has to stand beside it, as one object of JSON, every part a text, the
last four in base64. The rows are copies of today's judgements (docs/axKit/reports.md, RP-6.1a), and the maintainer has
not confirmed them (the maintainer, 2027-01-01). The parts stand in this order.

1. format: the words "axkit-report 1", not sealed.
2. note: "Encrypted for axKit's maintainer; only the maintainer's key opens it.", not sealed.
3. reporter: the random id of the install, not sealed.
4. version: axKit's version, not sealed.
5. kind: feedback, bug or feature, not sealed.
6. key: which of the maintainer's keys it is sealed for, not sealed: the first 16 hex digits of the SHA-256 of the public
   key's SubjectPublicKeyInfo.
7. method: the words "RSA-OAEP-SHA256+AES-256-GCM", not sealed.
8. wrappedKey: the key of this one report, made new for it and sealed for the maintainer's key.
9. nonce: 12 random bytes, made new for it.
10. tag: the 16 bytes of the check.
11. body: the report, sealed.

What holds for all of them:

12. The check covers the body and, beside it, format, reporter, version, kind, key and method: a change of any of them makes
    the report fail to open. Only note is outside it.
13. What is sealed is one text in this order: the title, the kind, an empty line, the user's own words, the app and the
    versions, where the focus was, the last actions, the log lines, and last a line with the version and the install id.
14. The title of the issue it is kept as is made of the kind and the version, never of the user's words.
15. What opens it refuses, before anything is opened and each with a sentence of its own: a text with no envelope in it, a
    format or a method it does not know, and a key that is not its own. Then it refuses a part that is not base64 or has the
    wrong length, a wrappedKey that does not open, and a check that does not hold.
16. A report that cannot be encrypted is not sent: "Not sent yet: the report could not be encrypted".

### The form Report to axKit

Opened by F4 in every window, a use of the dialog. All of it is the assistant's, from today's form, but for the lines
with a day.

1. As it opens it reads what is sent and to whom, as a warning is read.
2. "Your report": a text of several lines, empty, where the form starts.
3. The kind: Feedback, where it starts, Bug or Feature request.
4. The check box "Add detail that may name your files: the window's title, the focused item, what the window said, the
   log as it is", off at first.
5. "What is sent with your report": one text that is only read, in four labelled parts; an empty part says "none".
   What is sent of the window is exactly what it shows at Send, and it cannot be edited there.
   1. App and version: the app, axKit's version, the build of Windows, and NVDA's version from its running process, or
      "NVDA not running".
   2. Last actions: the names of the commands run, from a button or a menu too, oldest first, each with its age, and
      the title of the dialog that showed last, so that a fault of a dialog can be reported after it is closed. With
      more detail, also what the window said and the titles of its dialogs.
   3. Where the focus was: the kind of control and the place in it. With more detail, the control's name and the item's.
   4. Log lines (NumberTable, ReportLogLines).
6. Send and Cancel.
7. What was typed is never among the actions, and a protected app's commands are held back (the maintainer,
   2026-11-26). The names are held in the window's memory for a report the user sends, and are written to a file only
   while the log switch is on.

## Built-in workflows

All five:

1. Bring axKit up to date.
2. Install a program axKit works with.
3. Send a report that waits.
4. Get an AI model that runs on this computer.
5. See what axKit sends, and shut it.
