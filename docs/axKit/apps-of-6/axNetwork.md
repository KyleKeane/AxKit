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
- **It is no firewall.**
- **Local or connected** (rule 1): connected.
- **Protected or ordinary** (rule 11): protected, closed to every program for good. No workflow acts in it (`axWorkflow.md`).
- **Keeps** (rule 7): the connections that were opened, encrypted. After a restart the master password is asked before a
  connection can be used (bundle AX-11.25).
- **Leaves it**: what each connection names in its row. Each connected app makes its own requests, from its own process,
  through the door; axNetwork makes those of axKit itself (the maintainer, 2026-12-30).
- **The hold** (rule 6): nothing to hold; it opens no file to edit.

## The window

- **The list of connections** (the maintainer, 2026-12-30): each row is one connection, with what it reaches, which app
  asked, whether it is open and what has crossed. Each is shut until the user opens it, and closing it disconnects at
  once. An app whose connection is shut says so and names axNetwork.
- **Updates**: axKit never looks for one by itself, only when the user asks (the maintainer, 2026-12-31).
- **After an update** axNetwork alone opens, and says the new version.
- **The background process** starts by itself after an update, and after the computer starts again, so that the keys from
  any program work. Of the windows axNetwork alone opens, and only after an update.
- **Reports**: F4 stays in every window and writes the sealed report (the maintainer, 2026-12-31). Each one that waited, as
  while the network was off, is sent by the user.
- **Installers**: an app that misses an outside program only names it, and the install is here (the assistant's
  recommendation, the maintainer's to change).

## Built-in workflows

All five.

## Not settled

- The names of the five built-in workflows are not given in the walk.
- What axNetwork starts on, and what a second start does.
- Whether an outside program is also held by a rule of Windows' firewall for that program.
