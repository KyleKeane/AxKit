# Licence and reminders

axKit, copyright (C) 2026 Dr. Kyle Keane (www.kylekeane.com).

## What this is

axKit is the set of tools I use every day as a blind scientist, working with a screen reader. I share them in case
they help someone else. They are not a product or a service: nothing is sold, nobody is a customer, and there is no
support, no promise of updates and no warranty. If you use them, you use them as I do, at your own risk, and you keep
your own backups.

- You may use, study, change and share axKit under the GNU Affero General Public License, version 3 only
  (AGPL-3.0-only), in `LICENSE`. A changed version you share, or let people use over a network, offers its full
  source under the same licence, says it is changed, and has a name of its own.
- Most of the tools need only Windows. The access layers, axChatCloud, axTerminal and axPass among them, only show and
  pass on the work of a program you install yourself, under that program's own terms. The reminders below say, tool
  by tool, what axKit does, what the other program does, and what is yours.
- My copies are the ones on <https://github.com/KyleKeane/AxKit/releases>.
- I build axKit in my own time and with my own resources. No grant or other funder pays for it, no employer gives time
  or resources to it, and it is not affiliated with, sponsored or endorsed by any university or employer, mine
  included. `GOVERNANCE.md`, Independence and funding, is where any future support would be stated, with its scope
  and purpose.

The licence and its additional terms come next, because the licence needs them in full words; the reminders after
them are notes to myself, as the main user, and to anyone who uses these tools too.

## Licence

This program is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General
Public License as published by the Free Software Foundation, version 3 of the License only.

This program is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied
warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more
details. You should have received a copy of it along with this program, in the file `LICENSE`; if not, see
<https://www.gnu.org/licenses/>.

The source code of every release is at <https://github.com/KyleKeane/AxKit>, under the release's tag.

The copyright holder may also offer axKit, in whole or in part, under other terms. Nothing in these terms limits what
the copyright holder may do with his own work.

## Additional terms (section 7 of the licence)

These terms apply to axKit and to every copy and modified version of it, and are part of its licence.

### a. Disclaimer of warranty

axKit is provided "as is" and "as available", without warranty of any kind, express or implied, including but not
limited to the implied warranties of merchantability, fitness for a particular purpose, accuracy, title,
non-infringement, and any warranty that it will work without interruption or error, keep your data safe, or work with
any screen reader, program, device or version of Windows. The author has no obligation to provide support,
maintenance, updates, corrections or security fixes.

### b. Limitation of liability

To the fullest extent permitted by applicable law, in no event shall the author, the copyright holder or any
contributor be liable to you or to anyone else for any claim, damages or other liability, whether direct, indirect,
incidental, special, consequential, exemplary or punitive, whether in contract, tort (including negligence), strict
liability or otherwise, arising from or in connection with axKit, its installation, its updates, its use or inability
to use it, or these terms, including but not limited to loss of data, files, passwords, work, time, income or
business, damage to any computer or device, costs of substitute software, and anything done, said, sent or charged by
another program or service that axKit starts or connects to, even if advised of the possibility of such damages.

Where applicable law does not allow a limitation or exclusion of liability, the liability of the author, the copyright
holder and every contributor is limited to the smallest extent that law allows. axKit is given away without charge;
the total liability of each of them, if any remains, shall not exceed zero US dollars or, where law requires an
amount, the smallest amount it allows.

### c. Attribution kept

Every copy and modified version of axKit must keep, in its source, in the `LICENSE` and `NOTICE.md` files it is shipped
with, and in its About notices or wherever it shows its legal notices to the user, the line "Based on axKit by
Dr. Kyle Keane (www.kylekeane.com)" and a link to <https://github.com/KyleKeane/AxKit>.

### d. Modified versions are marked and not passed off as the original

A modified version must say plainly, in its name, its About notices and its download page, that it is a modified
version and not the original axKit, and who changed it. No one may present a modified version, or any copy obtained
somewhere other than the official releases page, as the official axKit, or as made, approved, signed or supported by
the author.

### e. No rights to the names and icons

This licence grants no right under trademark law, or any other right, to use the name "axKit", the names of its apps
(axChatCloud, axDown, axJSON, axGIT, axTerminal, axFile, axMedia, axRead, axOpen, axProcess, axList, axPass, axCalc,
axClipboard and the names of any later app), their icons, or any name or icon confusingly similar to them, other than to
say truthfully where a modified version comes from. A modified version that is distributed, or offered to users over
a network, must use a different name and different icons.

### f. No use of the author's name for publicity

The name of the author and copyright holder, Dr. Kyle Keane, may not be used to endorse or promote any product,
service or modified version without his prior written permission.

### g. Indemnification

Anyone who conveys axKit or a modified version of it with contractual assumptions of liability to the recipient (a
warranty, a support agreement, a service level, or any other promise of their own) shall indemnify and hold harmless
the author, the copyright holder and every contributor from and against any liability, claim, damages, cost and
expense, including reasonable lawyers' fees, that those contractual assumptions directly impose on them.

## Reminders: who does what

These tools work on my own computer, files, programs and accounts, and on yours if you use them:

- **axKit** shows things and passes on the commands given to it. It does nothing on its own except the update check
  (below).
- **The other programs and services** some tools work through (Claude Code and Anthropic, Git and the servers of a
  repository, the shells, KeePassXC) do the real work. Each has its own maker and its own licence, terms and privacy
  policy, which are between the person using it and that maker. axKit has no say in what they do, keep, send or
  charge.
- **Whoever uses the tools** decides what to do, installs the other programs, holds the accounts, checks the results
  and keeps backups.

The tools come in two kinds: standalone tools, which need nothing but Windows and work with the network off, and
access layers, which work through another program or service.

## What is AI here, and what is not

- axKit's own code holds no neural network and runs no AI model.
- One standalone tool asks a part of Windows: axRead's text in a picture is Windows' own text recognition, which
  runs on the computer and which Microsoft makes.
- AI reaches axKit only through optional access layers, each over a program you install and run yourself: axChatCloud,
  axHelp and AI help through Claude Code, Anthropic's program, under your own Anthropic account; axChatLocal through a
  chat server you run or name, such as llama.cpp's server, which runs the model you give it. axChatLocal downloads one
  model file only when you press Download the model and say yes.
- Those programs are yours to install, manage and allow. Where an AI's words reach you, or something an AI asked for
  could happen, axKit says so and that it checked none of it.

## Standalone apps: axKit and Windows only

These apps use only Windows' own parts. Nothing they do leaves your computer, except a link you choose to open in your
browser, or a file you choose to hand to another program.

- **axDown, axJSON and axRead** open, show and (axDown and axJSON) save text files. Saving replaces the file on
  disk; undo works only while the window is open. Reminder: keep copies of files you cannot lose.
- **axFile** deletes, moves, renames, copies, compresses and extracts files and folders, network shares among them
  when you open one. Deleting sends to the Recycle Bin, but Windows may delete for good what its Recycle Bin cannot
  hold, such as a very large file or one on a network drive, and Undo cannot bring back everything. Open with,
  Properties and the Windows menu hand a file to Windows and to the program you choose, which then acts on its own.
  Reminder: check what is selected before a change, and keep backups.
- **axMedia** plays sound and video files through Windows' own media player parts. It changes no file.
- **axOpen** starts the programs of your Start menu that you choose. The programs it starts act on their own.
- **axProcess** ends processes, and stops, starts and changes services and startup programs, with your rights.
  Ending a process can lose its unsaved work; stopping a service or a startup program can make Windows or a program
  stop working. Reminder: know what a process or service is before you end or change it.
- **axList** keeps tasks and lists as files in a folder you choose. Reminder: keep backups of that folder.
- **axCalc** calculates the expressions you type. Its results come with no warranty: check any result that matters
  before relying on it.
- **axClipboard** keeps a history of the text you copy, which can include passwords and other private text that a program
  did not mark to be kept out of clipboard histories. It keeps the history in memory only, never on disk, until axClipboard
  ends. Reminder: pause recording (Options) before copying something
  private, and clear the history when you need to.
- **axOpen** and **axClipboard** start with Windows and wait for their hotkeys until you turn them off or uninstall axKit.

## Access layers: through another program or service

These apps are access layers: axKit shows what the other program does and passes your commands to it. The other program
does the work, under its maker's terms, and reaches the network itself, as it would without axKit; axKit starts it on
your computer and talks to it there, never over the network. Each needs that program installed by you; axKit does not
include it.

- **axChatCloud, access layer for Claude Code** works through **Claude Code**, Anthropic's program, and through it **Anthropic's service**, under your
  own Anthropic account.
  - axKit: starts Claude Code in your folder, shows what it prints, and passes on what you type and answer. It keeps
    no copy of your conversation, except a recording you turn on yourself (Options, Developer).
  - Claude Code and Anthropic: everything you type goes to them, under Anthropic's terms and privacy policy. Claude
    Code can create, change and delete files, run commands, and use your account's usage or money; its answers can
    be wrong.
  - Reminder: what Claude Code may do (its permission questions are yours to answer), checking its changes, its costs, and
    your agreement with Anthropic. axKit is not affiliated with Anthropic, and its author sees nothing you send.
- **axTerminal, access layer for your shell** works through **your own shell** (PowerShell, Command Prompt or Git Bash).
  - axKit: shows what the shell prints and passes on what you type.
  - The shell and the commands you run: do whatever those commands do, with your rights, on your computer and on
    any network they reach.
  - Reminder: every command you type.
- **axPass, access layer for KeePassXC** works through **KeePassXC's command-line tool**, which does all the encryption.
  - axKit: shows entries and passes your changes and your master password to the tool, on a pipe; it never stores a
    password, and a password it copies is cleared from the clipboard after 30 seconds. Before the first change after
    each unlock it backs up the database file beside it.
  - KeePassXC: reads and writes your database, under its own licence.
  - Reminder: your master password, which no one can recover for you, and backups of the database. A wrong change, a full
    disk, or another program writing the same file at the same time can damage a database.

## Services of the whole bundle

- **The update check** asks GitHub for the latest release when a window starts; turn it off in the axKit menu, Check for updates at start. An
  update you choose downloads the release from this repository's releases page, checks its signature, and replaces
  the program for your Windows account only.
- **Install it now**, in a missing program's notice, installs Git, KeePassXC, PowerShell 7 or Claude Code only when
  you choose it, through Windows' package manager or the maker's own installer. The program you install, and its
  installer, are under the maker's terms.
- **axKit Tools** (axKit menu, axKit Tools) are closed for every app until you open one. While an app is open to them, any
  program that runs under your Windows account, an AI assistant such as Claude Code among them, can read what that app's
  windows show and open the app; a window of axPass, axClipboard or axChatLocal is read only after you open that window to
  axKit Tools in it. What the assistant then does with what it read is under its maker's terms.
- **Links** in help menus, notices and files open in your browser only when you choose them.

`PRIVACY.md` says in full what axKit contacts and when.

## For every app

- **Back up what matters.** Keep your own backups of your files, repositories, task lists and password databases.
  axKit can make mistakes, and so can the programs it works through.
- **Not for critical use.** axKit is not designed, tested or certified for medical, safety-critical, legal, financial
  or emergency use, nor as an assistive technology on which access to anything essential depends; have another way
  to reach anything you cannot do without.
- **Your use is yours.** You are responsible for using axKit in line with the law, your employer's rules and the terms
  of every program and service you reach with it. The program under an access layer is yours to manage: what you let
  Claude Code, a shell, a chat server, an MCP server or KeePassXC read, change or run is your decision, and what it does
  with that is between you and its maker.

## Other programs and names

The programs and services named above are not part of axKit and are not included in it; what the program file itself
carries from others (the .NET runtime and Windows Forms) is in `THIRD-PARTY-NOTICES.md`. axKit is an independent
project, not affiliated with, sponsored or endorsed by Anthropic, NV Access, Microsoft, GitHub, KeePassXC or any other
company or project it names; their names and marks belong to them and are used only to say what axKit works with.

## Contributions

Contributions are accepted only under the terms in `CONTRIBUTING.md`, which include a licence to the copyright holder
to publish the contribution under these and other terms.

## Governing terms

If any part of these terms is held unenforceable, the rest stays in force, and that part is read as the closest
enforceable term. Nothing in these terms limits a right that applicable consumer law gives you and that cannot be
limited by agreement.
