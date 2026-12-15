# Privacy

axKit collects nothing. It has no telemetry, no analytics, no crash reporting, no accounts and no advertising. The
developer receives no data from it, and has no server it could send data to. Everything below is checked against the
code; a change to what axKit sends anywhere changes this page in the same commit. `docs/axKit/outside-calls.md` in the
repository is the exhaustive list behind this page, written from the sources: everything axKit reaches outside its own
process, every network request, program start and pipe in the code, by what it reaches, with each call's file, line and
purpose.

## What axKit sends over the network on its own

axKit's own code makes network requests in four places: the updater (`src/AxKit.Core/Updates`) and the report sender
(`src/AxKit.Core/Reports`), over HTTPS, to GitHub only; axChatLocal (`src/AxChatLocal.Core/ChatRun.cs`), to the chat server
whose address you typed, or that axChatLocal started on your computer, and nowhere else, only when you press Connect on
a connection's page, open a saved connection, use a command of its Session menu that asks the server, or send a message;
and axChatLocal's download of the model (`src/AxChatLocal.Core/ModelDownload.cs`), only when you press Download the model
and say yes: over HTTPS to huggingface.co and the Hugging Face download host it sends on to (under hf.co), a request
without sign-in, cookie or anything of yours. No
other code in axKit makes a network request or listens for one; the other addresses in the code are the Help menus'
links and the installers' addresses below. The updater's two requests, the first a setting; the report sender's only
when you send a report; axChatLocal's two last below:

- **The update check.** When an axKit window starts, it asks GitHub for the latest release of this repository: one GET
  of `https://api.github.com/repos/KyleKeane/AxKit/releases/latest` with the headers `User-Agent: AxKit/<version>` and
  `Accept: application/vnd.github+json`. It carries the version you have and, as every web request does, your network
  address; nothing else. GitHub's privacy statement applies to it:
  <https://docs.github.com/site-policy/privacy-policies/github-general-privacy-statement>. Turn it off in any window,
  for every app at once: Options, Check for updates at start. You can still check by hand (Help, Check for updates). When
  the file that holds this setting (`%APPDATA%\AxKit\bundle.json`) is there and cannot be read at all, or this setting
  in it cannot be read, no window checks at start: a damaged file never turns back on a check you turned off. A copy
  installed from the Microsoft Store makes no check at start and has no such setting; Check for updates by hand makes
  the same one request, and its notice opens axKit's page in the Store app, which is Microsoft's and runs under
  Microsoft's privacy statement, <https://privacy.microsoft.com/privacystatement>, as the Store's own updating of the
  package does. That copy downloads nothing itself.
- **The update you choose.** axKit asks for the release's zip and its signature at
  `https://github.com/KyleKeane/AxKit/releases/download/`, the only address the updater asks for a download at (a
  release whose files are elsewhere is reported as having no Windows zip); GitHub sends the request on to its file
  host, which axKit follows. It installs the zip only if the signature made with axKit's release key (ECDSA P-256)
  checks, which is the check that counts, and, when GitHub gives a SHA-256 digest of the file, only if the zip's
  matches it; and only for your Windows account, without administrator rights.
- **A report you send** (F4 in any window, or Help, Send a report; `docs/axKit/reports.md`). Your report is
  saved on your computer first, as you wrote it, as an item of the axTask list under Help, Your reports. Then it is
  encrypted on your computer, with the public half of a key whose private half is on axKit's maintainer's computer,
  with a backup encrypted with a passphrase, beside that passphrase, in a private repository of his on GitHub that
  his GitHub sign-in protects (a fresh AES-256-GCM key for each report, wrapped with RSA 3072 OAEP-SHA256), and the encrypted text
  is posted as an issue of the reports repository `KyleKeane/AxKit-reports`, which is private, and only his key can read a report.
  The maintainer may use tools of his choice to process reports, such as AI assistants, which then receive what a
  report holds; today a report opened on his computer is read by him and by an AI assistant there. The repository itself is not
  closed to everyone else: the sending token inside every copy of axKit that posts reports can read and change its issues, so whoever takes that
  token out of the program sees what the issue holds in the clear (below), never a report; that is why the report is
  encrypted. The report sender contacts two addresses of GitHub. First the
  block list: one `GET` of `https://raw.githubusercontent.com/KyleKeane/AxKit-blocklist/main/blocklist.json`, a file
  of a public repository that holds nothing but the list of random install ids and axKit versions whose reports are
  not accepted; a read without a token that sends nothing of yours but the request itself (the version you have in
  the User-Agent header and, as every web request does, your network address), made at most once a day. If the
  list names your install or your version, nothing is posted, and a notice says so, with your install id and, for a
  blocked install, the page where to ask if it is a mistake, `https://github.com/KyleKeane/AxKit-blocklist/issues`,
  which opens in your browser only if you choose it. Then the report: one `POST` to
  `https://api.github.com/repos/KyleKeane/AxKit-reports/issues`. GitHub, a Microsoft company, stores the encrypted
  text and sees when and from which network address it was sent. In the clear, beside the encrypted text, the issue holds
  only: a random id of this install, axKit's version, the report's kind, a short fingerprint of the maintainer's
  public key and the name of the encryption method; its title is the kind and the version, never your words. The
  maintainer may quote or summarise a report in axKit's public repository when fixing what it reports, without
  anything that identifies you. Copies of axKit up to 5.8.0 send their reports unencrypted into the same repository,
  which was public until 2026-11-14, and their own texts still say "public"; they ask for the block list at its old
  address in that repository, which now answers that nothing is there, so their own check finds an empty list. The encrypted report holds what the report notice showed you, your words as you edited them (the rest is shown and not edited): your words, the kind, the
  app and version with Windows' build and NVDA's version, the commands you last ran in the window, each by its name and key and never with what you typed (a recent file or a window chosen from a list is written by its menu and its number, "Open recent file, entry 2"), the kind of control the focus was in and its
  place (never its name, an item's name or its text), the log's errors of the last day with every path and every quoted text masked, and a title.
  None of this is meant to name your files, folders, lists or items, and paths and quoted texts are masked; what cannot be ruled out is a name that stands in an error's words without quotes and is no full path, which you can read in the notice before you send. Only if you check the box "Add detail that may name your files" does the report also
  carry the window's title, the focused control's and item's names, what the window announced and the notices it showed (never in axChatCloud,
  axTerminal, axPass, axClip and axChatLocal, which record no announcements), and the log's last lines as they are;
  paths of your account read `<user>` before you see them. It is posted with the maintainer's reporter token, never with an account of yours, and
  carries a random id of this install (`%APPDATA%\AxKit\reports.json`; delete the file for a new one), which names
  the install and nothing else; it carries no name, e-mail address or account of yours unless you write one into the
  report. The first report asks your agreement once. A report that cannot be sent (no network, a blocked install, a
  build without the sending token) stays in Your reports as "Not sent yet" with the reason, and goes with the next
  one, as you left it there. What waits in the reports folder is sent: every item of that folder that holds a report
  and awaits sending goes with your next report, whoever put it there, so keep nothing there that is not a report of
  yours;
  where this copy cannot send at all, the notice offers to copy the report, not encrypted, to your own
  clipboard. GitHub's privacy statement applies to what is posted: <https://docs.github.com/site-policy/privacy-policies/github-general-privacy-statement>.
- **axChatLocal, your conversation with a language model** (`docs/axChatLocal/SPEC.md` CH-7). axChatLocal talks to the chat server
  you name on a connection's page, on your computer or your local network alone: llama.cpp's server on your computer
  (`http://127.0.0.1:9931` at first) or any server of the OpenAI-compatible API at a local address, and to no other
  address. Nothing is sent before you press Connect or open a saved
  connection (at the start, the one you used last, or from Session, Saved connections), and nothing while the window is
  idle but the once-a-second look at a model you asked the server to load or unload. Connecting sends one `GET <your address>/v1/models`, the server's list of models; each message you send
  is one `POST <your address>/v1/chat/completions` that carries the whole conversation of that window so far (the
  servers remember nothing between requests), and the reply is read as the server writes it. The requests carry
  `User-Agent: AxKit/<version>` and, when you typed one, your key as `Authorization: Bearer <key>`. **axChatLocal
  reaches this computer and your local network alone** (since 2026-12-02): an address is taken only when it is
  `localhost` or in 127.0.0.0/8, ::1, 10.0.0.0/8, 172.16.0.0/12, 192.168.0.0/16, 169.254.0.0/16, fc00::/7
  or 100.64.0.0/10 (the range Tailscale gives the computers of a tailnet); a name is asked of Windows' resolver at Go
  and again each time axChatLocal connects, and is taken only while every address it resolves to is in those ranges;
  every other address is refused before anything is sent. Plain `http://` goes to this computer alone (127.0.0.0/8,
  ::1, `localhost`, or a name whose every address is one of those), a path that never leaves it, to whichever
  program listens on that port of your computer, one of another Windows account included; a server on your
  network needs `https://` with a certificate Windows itself trusts, so that nothing of a conversation crosses the
  network unencrypted, and plain http to it is refused before anything is sent, by the same check at each
  connection. An https server's certificate is Windows' own to verify, and axChatLocal asks nothing about it and keeps
  none. For that verdict Windows fetches nothing from an address the certificate names: a missing issuer's
  certificate is not downloaded and revocation is not asked; a root certificate this computer does not
  have yet is not fetched either. The server is reached directly, never through a proxy, no redirect is followed, and
  no cookie a server sets is kept. What a server does with
  your words is its own: a server on your computer keeps them on your computer; one on your local network is a
  computer of that network's. axChatLocal keeps no conversation until you turn on Options, Keep
  conversations (off at first): until then a conversation lives in the window until you close it, and is written to a
  file only when you choose Session, Save conversation as text. While it is on, each conversation is one file in
  `Documents\axKit\axChatLocal\conversations`, written after each reply, encrypted for your Windows account alone (DPAPI),
  so that it holds no readable text and opens for no other account or computer; its name is the date and time it
  started and a number, never a word of it; inside the encrypted file are the messages and replies and the names of
  the connection, the kind of server and the model; never a key or an address. A conversation you open again goes on
  with the connection you are using. It is removed at axChatLocal's
  start once it was last written longer ago than Options, Conversations, Keep conversations for (a week, a month, a year or until
  removed; a month at first), or when you remove it (Delete in Session, Open a conversation), and turning the option
  off writes nothing more. The
  key is kept, once the server accepted it, for your Windows account alone (DPAPI) in
  `%LOCALAPPDATA%\AxKit\axChatLocal-keys`, one file per server address named by a hash of it, never in a settings file;
  Session, Forget the kept key removes it. Your settings file `%APPDATA%\AxKit\axChatLocal.json` holds the connections kept
  by name (each a kind of server, an address, a model and the system prompt you wrote for it, encrypted for your
  Windows account alone, DPAPI, so that the file holds no readable text of it) and the one used last, which opens at the next start and is asked for its models then, whether
  conversations are kept and for how long, and the program and model folder of the server axChatLocal starts; never a key
  or a word of the conversation. **What "encrypted for your Windows account" keeps out**: other Windows accounts, and
  someone who has the disk without your sign-in. It does not keep out a program running as you, an AI assistant with a
  shell included: such a program can ask Windows to decrypt a kept conversation, a kept key and a system prompt, as
  axChatLocal does. Nothing in axChatLocal is locked by a secret you type. axChatLocal's log holds numbers and fixed words (an answer's code, how long it took, a count of
  tokens), never a message, a reply, an address or a key.
- **axChatLocal's download of the model** (`docs/axChatLocal/SPEC.md` CH-10.4a). The page of llama.cpp has the button
  Download the model Ministral 3 3B. Nothing is sent until you press it and say yes to its question, which comes every
  time and starts on Not now. Then axChatLocal downloads one file, the model Ministral 3 3B by Mistral AI (2 GB,
  licence Apache 2.0), of one commit of its maker's page on Hugging Face: one `GET` of
  `https://huggingface.co/mistralai/Ministral-3-3B-Instruct-2512-GGUF/resolve/eb599d408350ea2bb60452cb86be7c7b2fc28227/Ministral-3-3B-Instruct-2512-Q4_K_M.gguf`,
  which sends the download on to Hugging Face's download host, a name under `hf.co`, asked in turn. Each request carries
  the one header `User-Agent: AxKit/<version>`, and `Range: bytes=<n>-` when it goes on from the `<n>` bytes that came
  before; no sign-in, no cookie, no key and no header of authorisation, nothing read from your environment, never
  through a proxy. Hugging Face sees the request and, as every web request does, your network address; its privacy
  policy applies to it: <https://huggingface.co/privacy>. A redirect is followed only to `https` on a host that is
  `huggingface.co`, `hf.co` or a name under one of them, five at most; any other ends the download. The file goes into
  the page's model folder, or `Documents\axKit\Models` when the page names none, as `<file>.partial` while it comes;
  it takes its name only when its length and its SHA-256 are the ones written into axKit, and never over a file of
  yours; one that does not match is deleted. Cancel stops it and keeps what came, and the next press goes on from
  there. The log holds fixed words, and the host of a redirect it refused; never a path or an address.
- **llama.cpp's server, started by axChatLocal** (`docs/axChatLocal/SPEC.md` CH-10). On Session, Start the server, or when the
  connection to it is the one axChatLocal opens (after a question at a plain start), axChatLocal starts the `llama-server.exe`
  you chose, from your installation of llama.cpp, as
  a program of its own, in its own folder: first with `--help` alone, to check that it knows every option below, then
  as the server of your model folder with exactly `--host 127.0.0.1` (your computer alone), a free port,
  `--cors-origins localhost` (web pages cannot call it), `--no-ui` (its own web page is off), `--offline`, your model
  folder, axChatLocal's preset of models (`%APPDATA%\AxKit\axChatLocal-models.ini`, written by axChatLocal) and how many models it may
  load; never an option that downloads, opens a tunnel, or runs tools or an agent. Its environment holds a short list of
  Windows' own settings and its key alone: a new random key for each start, kept in axChatLocal's memory and never on disk,
  in `LLAMA_API_KEY`, which it hands to the processes it starts for its models, so that neither it nor they answer
  anything but their health without the key (a program of your own Windows account can read a process's environment,
  so the key keeps out other accounts, not your own programs); its search path for libraries is its own folder and
  Windows' own folders alone, never a folder of your `PATH`. axChatLocal does not check the program's files against a
  fingerprint and does not watch the server while it runs: it does not defend against a program already running on
  your computer as you, which reads what you read; Windows holds that line (its firewall, BitLocker, your account's
  boundary; `docs/axKit/SPEC.md` AX-11.13). Session, Block the server's traffic offers a Windows Firewall rule that
  blocks the server's program from anything but your computer's loopback: Add the rule now starts Windows PowerShell
  with administrator rights for that one command, Windows asking you first as its own settings have it (it asks
  nothing where User Account Control is turned off or axKit already runs as administrator), or you copy the command
  and run it as administrator yourself; the same offer comes once after Install llama.cpp now. It adds the rule only
  for a program named llama-server.exe that is there on a drive of your computer. axChatLocal never adds a rule
  unless you choose it, and never removes or changes one. The rule is Windows Firewall's, for the whole computer:
  Windows keeps it with the server program's whole path (which, for a llama.cpp that winget installed, holds your
  Windows account's name), where every account of the computer can read it, until you remove it. Session, Safety (F7) says whether such a rule is there, read
  from Windows' registry, which axChatLocal only reads. axChatLocal then talks to the server on 127.0.0.1, over plain http, a path
  that never leaves your computer, as to any chat server: its health while it starts; then, before its key goes to
  it, a look at Windows' table of listening ports (no request), which must show its port listening on your computer
  alone, and once its models without the key, which it must refuse (it is stopped, and that is said, if either
  fails); its models, a load and an unload on Session, Models, and your conversation; never its request that
  downloads a model or the one that removes one. Its output is not read or kept (`docs/axChatLocal/SPEC.md` CH-10.1,
  CH-10.6; every part and what it touches, `docs/axChatLocal/data-flow.md`). It and the processes it starts for its models end when the window closes, at Session,
  Stop the server, and when axKit ends.

axTask is local only and makes no network request. A list can keep a history of its changes, off until you turn it
on in Options for that list: a file beside the list, on your computer, that nothing sends anywhere. A list's own actions can start a program: an action written in
the list's configuration file (`list.json`) may name a program on your computer, which axTask runs when you choose
the action, with what the selected item holds as its arguments. axTask asks you before such an action's first run and
after every change to it, shows the program and every argument, and does not know what the program does or reaches:
a program that contacts a server does so by itself, as it would from a terminal (`docs/axTask/forms-framework.md`
section 7). An action can also put a command into axTerminal's command field: axTerminal opens with it there and
never sends it; you read it and press Enter yourself, and what the command then reaches is its own doing. Versions 5.1.0 to 5.8.0 had GitHub lists in axTask, which read a
repository's issues and could change one with a token of your own GitHub account; they were removed
(`docs/axKit/reports.md` RP-7). A token such a version kept is no longer read or sent; its file,
`%LOCALAPPDATA%\AxKit\github.token`, protected for your Windows account, is yours to delete, and so is the token
itself on GitHub.

## What axKit does on the network only when you ask

The access layers (axChatCloud, axGIT, axTerminal, axPass, axMCP) are the other way axKit meets the network. An access layer
starts a program you installed as a child process of its window and talks to it through a pseudo console or pipes on
your computer, never over the network; that program uses the network as it would without axKit, under its maker's
terms, and axKit neither sees nor changes that traffic: it reads what the program prints and passes on what you type.

- **Help pages.** Each app's Help menu has links to documentation (Microsoft, GitHub, CommonMark, JSON, git, KeePassXC,
  Claude Code). Choosing one opens it in your browser; axKit itself fetches nothing.
- **axChatCloud, access layer for Claude Code** runs Claude Code, Anthropic's program, which you install yourself, over
  its stream (`docs/axChatCloud/stream-mode.md`): Claude Code as one process without a console, which takes your messages
  and writes what happens, line by line, over pipes on your computer. Claude Code talks to Anthropic's service with
  your account, and does whatever else it does from a terminal, its own update check included; axKit adds no network
  contact and listens on no port. What you type in axChatCloud goes to Claude Code and, through it, to Anthropic under
  Anthropic's own terms and privacy policy (<https://www.anthropic.com/legal/privacy>). axKit does not read, keep or
  send your conversation anywhere else; it shows what Claude Code writes, and records it to a file only when you turn
  recording on (Options, Developer).
  Before each start, axChatCloud runs Claude Code's own command `claude auth status`, a process without a window in
  your home folder, and reads only its exit code, to know whether Claude Code is signed in. When you choose Sign in
  to Claude Code, it runs `claude auth login`, which opens your browser. Nothing either prints is shown, logged or
  kept; Claude Code may contact Anthropic in both.
  axChatCloud starts Claude Code without the environment variables of yours whose names begin with CLAUDE, except
  `CLAUDE_CONFIG_DIR`: a choice you made for Claude Code through such a variable does not hold in axChatCloud; one in
  Claude Code's own settings file does. Variables of other names, those beginning with ANTHROPIC among them, reach
  it unchanged. A question of AI help and Add axKit to Claude Code start Claude Code by the same rule for the
  CLAUDE variables.
  axChatCloud also reads the session files Claude Code keeps for your conversations (in Claude Code's `projects`
  folder, in your profile unless you moved Claude Code's folder), in memory only: a conversation's file when Claude
  Code starts on a conversation the window does not show yet, to show its earlier messages, and the folder's files
  when you choose a conversation to resume, to list them. At every start it also looks at the names and dates of
  that folder's session files, to find the newest, the one a start that continues the last conversation takes up.
  This sends nothing anywhere either, and nothing of those files enters a log, a report or the diagnostics.
  Run over its stream, Claude Code
  does not draw its own questions, so it starts `AxKit.exe ask`, a process without a window, and asks it before a
  tool call that needs your word and for Claude's own questions: that process passes each question to the axChatCloud
  window, over a pipe on your computer that only your Windows account may open, and passes your answer back. Where
  the window cannot be asked, its answer is no. It is named for that one start of Claude Code with a file of
  axKit's own, never in a settings file of yours or of a project. Nothing of a question or an answer enters a log,
  a report or the diagnostics. Before Claude Code is started this way in a folder, axChatCloud asks whether you trust
  the folder, since Claude Code itself does not ask then.
- **axGIT, access layer for Git** runs git, your own installed program, one process per command, with its prompts
  turned off (`GIT_TERMINAL_PROMPT=0`). Every repository is asked about once: until you answer, axGIT runs no git
  in it and reaches no server, and reads only whether the folder holds a `.git`. After you say git may run there,
  git may reach a computer the repository's settings name: before each command axGIT asks git for the repository's
  settings, and git reads the files and places those settings and the repository's index name, which can be on
  another computer, a share among them (on Windows reaching one can hand that computer your sign-in hash; the
  question says so). No git command axGIT runs runs the repository's hooks, and none runs at all while the
  repository's own settings hold one axGIT does not know to be harmless (an include, a program, an address other than
  a remote's own), while the repository, its git folder or a settings file of its own lies on another computer, or
  with a git older than 2.44; your own settings, your credential helper among them, stay in force, and a fetch reaches no bundle
  server they name. Repository hooks shows the repository's hooks and those settings; a hook runs only if you open it
  in axTerminal and press Enter there.
  Three commands reach a remote (GitHub, or wherever your repository's remotes point): fetch, pull and push, each
  only when you choose it, only in a repository you said git may run in, and, the first time axKit reaches that
  server, after your consent; each goes only to a server, never to a folder or a share, and none follows a redirect
  to another server. git's credential helper may then ask you to sign in, in its own
  window, and that account is between you and the server. Every other command reaches no remote and reads or
  changes the repository's files where they lie; git is run so that it fetches no missing object of a partial clone by
  itself (`GIT_NO_LAZY_FETCH`), and Git LFS neither fetches nor sends a file through axGIT (`GIT_LFS_SKIP_SMUDGE`,
  `GIT_LFS_SKIP_PUSH`; its files stay pointer files, and `git lfs pull` and a push in a terminal fetch and send them).
- **axTerminal, access layer for your shell** runs your own shell (PowerShell, Command Prompt, Git Bash or PowerShell 7)
  in a pseudo console. What the commands you type do, on your computer and on any network they reach, is up to them.
  What you type and what the shell prints stay in the window's memory until you clear it or close the window; they
  reach a file only when you export the terminal, or turn on Options, Developer, Record raw stream, which writes
  every byte the shell prints (a secret a command prints among them) to a file you name, offered in
  `%LOCALAPPDATA%\AxKit\recordings`, until you turn it off; the file stays until you delete it.
- **axPass, access layer for KeePassXC** runs `keepassxc-cli.exe`, KeePassXC's command-line tool, on your database
  file, with your master password on a pipe. The tool has no network feature.
- **axMCP, access layer for MCP servers** starts an MCP server you choose, from Claude Code's configuration
  (`%USERPROFILE%\.claude.json`, a folder's `.mcp.json`, which axMCP reads and never writes) or from your own list, as a
  child process on this computer, and talks to it on its standard input and output; the first time, after your
  agreement. The server is its maker's program: it does whatever it was built to do, on this computer and on any
  network it reaches, with your rights, under its maker's terms. Remote servers (http, sse) are listed and not
  started; axMCP itself makes no network request.
- **AI help** (`docs/axKit/ai-help.md`; off until your first question, when a reminder asks you to turn it on; the
  switch is the axKit menu, Claude, Use Claude in axKit) runs `claude -p`,
  Claude Code in its print mode, as a child process with read-only tools, once per question, in a working folder of its
  own (`Documents\axKit\Claude` unless `ai-help.json` names another; Claude Code keeps its own notes and sessions for
  the service there and reads a `CLAUDE.md` you write there), and reads its answer from its standard output. What goes
  to Claude Code and, through it, to Anthropic under your account and Anthropic's terms:
  your question; for Shift+F1 in an axKit window, that window's name and title, the name and place of the control you
  are in and your last actions there (the title, which names the file or folder that is open with its path, the place
  and the actions with your account's name and folder, your computer's name and any e-mail address replaced, as Copy
  diagnostics replaces them), the window's keyboard shortcuts and its user guide, never the text of what you are
  working on; and the files Claude reads in its working folder (axKit's own guides are there, public texts) and in the
  folders you listed under Folders Claude may read, none by default. Such a question starts Claude Code with the
  servers a folder's `.mcp.json` names left out and with its hooks turned off for that run (`--strict-mcp-config`, and
  `--settings` on axKit's file `%TEMP%\AxKit\claude-no-hooks.json`, which holds that one switch and nothing of
  yours), so that no file in the working folder starts a program or reaches a server when you ask.
- **axHelp, access layer for Claude Code** is a conversation in axChatCloud (above) on Claude's working folder,
  `Documents\axKit\Claude`, started with a model of axHelp's own; what goes to Anthropic is what axChatCloud sends.
  Closing that conversation hides it, and Claude Code keeps running until you end it there (Session, End Claude and
  close this window) or quit axHelp. Claude Code starts for it at your first press of the key, never before you act, unless
  you turn on Options, Keep the conversation ready in the background, in axHelp's window, which is off at first. With
  it on, axHelp started in the background, as at sign-in, also starts Claude Code for that conversation, hidden, so
  that it is ready at your first key: the one case in which axKit starts Claude Code without your key press. Claude
  Code may contact Anthropic as it starts (its sign-in and its own update check; none of your words or files, which
  go only with a message you send). Even with the setting on it happens only after you have agreed to Claude Code in
  axChatCloud's reminder. Its
  screenshot key takes a picture of the window in front into that folder's `screenshots` folder (the twenty newest are
  kept) and puts its path on the clipboard and into the conversation's message field; Claude Code reads the picture
  only when you send the message. What it judges first is the window in front and axKit's own windows over it inside
  the picture: it takes no picture when one of them is a window of axClip, axPass or axChatLocal, the sensitive apps,
  or an axKit window whose app it cannot tell, and says so; when the picture is the whole screen (the window in front
  gives no rectangle, or lies off its screen), every axKit window on view is judged. It does not judge the window of another program: a
  picture of one that happens to show a sensitive app's content (a password from axPass on view in a browser, another
  program's window over part of a sensitive app's) holds that content. A picture file of yours (Ctrl+D, or `axHelp <picture>`) is passed by its path and
  read where it is. axHelp writes two files into that folder once, where they are missing: `CLAUDE.md`, Claude's
  instructions, and `.claude\agents\agent.md`, a helper on the strongest model; both are yours to change. axKit also
  keeps its own guides there, in the folder `documentation`, with a note for Claude in `.claude\rules`, and puts
  them back as axKit has them at every use, so a change you make to one of them does not stay: they are axKit's public texts, hold nothing of yours, and Claude Code reads them on
  this computer when a question is about axKit; what it reads for an answer goes to Anthropic as any file it reads.
  Before axHelp starts its conversation, axKit looks in that folder for files Claude Code would obey that axKit did not
  write (a `.mcp.json`, hooks in the folder's settings files, skills, commands, plugins, agents, rules), by their
  names and a hash, on this computer alone. Until you have accepted them as they are, and again after any of them
  changes, goes or comes, a notice names them and Claude Code starts only when you choose Start anyway and remember
  these files; nothing of this is sent anywhere.
- **Install it now.** When an app needs a program that is missing (Git, KeePassXC, Claude Code, PowerShell 7,
  llama.cpp), its notice offers to install it (axChatLocal: the button Install llama.cpp now on its page of
  llama.cpp), and does so only when you choose to. Git (`Git.Git`), KeePassXC
  (`KeePassXCTeam.KeePassXC`), PowerShell 7 (`Microsoft.PowerShell`) and llama.cpp (`ggml.llamacpp`) come through
  Windows' own package manager, winget, from its community repository alone (`--source winget`), which downloads each
  maker's installer or release. Before it installs llama.cpp, axChatLocal only looks in winget's own folder of
  packages on this computer for it. Claude Code
  comes from Anthropic's own installer (`irm https://claude.ai/install.ps1 | iex`). Each program then has its maker's
  terms.
- **Links you open**: a link in axTask's fields, in a Markdown file or in a notice opens in your browser when you press
  Enter on it.
- **axFile** works on the folders you open, network shares among them when you open one, through Windows' file system
  as File Explorer does. Its Open with, Properties and Windows menu hand the file to Windows and to the programs you
  choose.

## axKit Tools (closed for every app unless you open one)

Each app has two switches, in the axKit menu of its windows, axKit Tools: axKit Tools can read this app, and axKit Tools
can control this app (Read on, Control on and Off for all apps set every app at once). While an app's read is on, any
program that runs under your Windows account, an AI assistant such as Claude Code and any other program of yours, can read
what that app's windows show and open the app (`docs/axKit/mcp.md`): the switch is the permission, and no tool is
asked about one by one. axClip, axPass and axChatLocal are sensitive apps: no file and no action for all apps opens
them; a window of theirs is read only after you open it to axKit Tools in that window (Session, Open this window to
axKit Tools), until you close it there or the window closes or hides, no tool opens one, and no report is drafted
in one through axKit Tools. This happens through named pipes
for your Windows account alone, never over the network, and no other Windows account can open them or stand in for them; what the tool then does with what it read is under its own
terms (Claude Code: Anthropic's). While any app's read is on, every axChatCloud window, axHelp's conversation among them, starts Claude Code with them loaded: a file on your computer, `claude-mcp.json` in `%TEMP%\AxKit`, names this axKit as the program Claude Code starts for them, unless you added axKit to Claude Code yourself, which axChatCloud learns by reading Claude Code's own `.claude.json` on your computer, and then nothing more is loaded; while every app is closed, nothing is loaded. This adds no network contact of axKit's: the tools are local pipes, and what Claude reads through them becomes part of the conversation, which goes to Anthropic as every conversation with Claude Code does. An app's control, off unless you turn it on (turning it on turns read on too),
lets such a program run that app's windows' own menu commands by name through the same pipes (never the command
palette, the axKit menu or the Window menu, which are yours alone);
each is said in the window as it runs, one that acts outside the window asks you first, and none answers a question the
window asks you; with an axTask window open, axTask's control lets the tool add an item to your axTask lists, said in the window, and the tool reads those lists through that window while axTask's read is on. It adds no network contact and no program of its own: a command does what it does when you run it. Since 2026-12-03 such a program does without asking you only what views the window, hides or locks it, and what Ctrl+Z undoes in it: a command that opens something, acts outside the window or in it takes away what Ctrl+Z cannot bring back or fills what you send next, and one given a path, asks you first; until you say yes, nothing it runs writes a file, starts a program, reaches the network, reads or changes your clipboard or sends text to a program; it never changes a setting, even after your yes; and it never reaches axKit's own settings, consent and logs, a `.claude` or `.git` folder, a `.mcp.json` file or a CLAUDE.md in any folder (`docs/axKit/mcp.md` MC-7.0); a window whose title names a file or folder in axKit's own folders (for axTask its top folder or a project folder there; for axTerminal the folder its prompt tells), your saved reports in axTask (Help, Your reports) or a settings file you opened, answers no such program, says "axKit Tools: none" in its title, and keeps nothing it says there for one (MC-7.0a; a place reached through a link into those folders is refused too, while its title and what it keeps go by the path as written until the next request is refused); a place you opened yourself through a share of this computer or under a second name of a file is judged by those rules, not as axKit's own folder. The question it asks you shows what the command would send (the text of the field, the key, every argument), and that question is yours alone: the program does not read it. A change it runs in a window behind is said in the axKit window in front of you, and is not done while no axKit window is in front. axClip's door asks whether to clear its history first, a sensitive window's door closes when Windows locks, and axPass's closes when its database locks, when another database is opened or made and at every unlock. Every call but the list of windows' own hello is written to `mcp-audit.log` on your
computer by the window that answered it, before its answer goes out, with the program that asked and its arguments hashed; a refusal's reason is written too and can quote the request, except in a sensitive app's window, whose refusals are written by their kind alone, without their words.
Turning an app's read off ends access to it at the next call and turns its control off too. Whatever you open, a
sensitive app's window records nothing of its content for a report or AI help: its notices are kept in its recent actions by fixed words, never by their titles, an entry of a list of yours by its number, the place you are by its kind, and the window by the app's name alone; a report from it holds none of its content and no line of its log, nor does its Copy diagnostics; the Window menu's Recently closed keeps the app by its name alone, never the database or file it held, whatever an earlier version wrote into the list; its log's start line counts its arguments without writing them; AI help
stays refused in axChatLocal, axHelp's screenshot key takes no picture while one of its windows is in front or lies
over the window in front inside the picture (another program's window is not judged, even when it shows a sensitive
app's content, nor is a picture file you give), and a password field is never read.

## What stays on your computer

- **Settings**: `%APPDATA%\AxKit`, one file per app.
- **Two key files of earlier versions**: `%LOCALAPPDATA%\AxKit\settings-seal.key` and `mcp.key` beside it, made by
  5.9.0 to 5.10.0 for a seal on the settings. This version neither reads nor writes them; you can delete them, and
  the `.changed` copies of settings files those versions left beside the settings.
- **Your yeses inside the apps**: `%APPDATA%\AxKit\consent.json`, beside your agreements to programs and updates: the
  folders you let axChatCloud start Claude Code in, the repositories you let axGIT run git in (with an identity of the
  repository's `.git`), the actions of an axTask list you accepted (a hash alone, nothing of the list) and the files
  you accepted in Claude's working folder (the folder's path and one hash over its files, never a file's text). Help,
  About, Licence lists them all. Earlier versions kept these in the apps' settings files; this version neither reads
  nor writes them there.
- **What your yes to Claude's working folder covered**: `%APPDATA%\AxKit\ai-folder-files.json`, for each working
  folder you said yes for, the folder's full path with each accepted file's path in the folder and a hash of it, never
  a file's text, written after the yes, so that the next question can say which files are new, changed or gone. It
  decides nothing; deleting it costs only those names next time. No window takes this yes back: the agreement goes
  only when you delete it from `consent.json` or delete that file, and the folder's entry here stays until you delete
  this file. (Versions up to 5.10.0 kept their list of accepted files in a file of the same name, which counts for
  nothing now.)
- **A file of earlier versions**: `%APPDATA%\AxKit\reports-written.json`, the names of the reports the report form
  had saved. This version neither reads nor writes it: what waits in your reports folder is sent with your next
  report, so keep nothing there that is not a report of yours. You can delete the file.
- **Logs**: `%LOCALAPPDATA%\AxKit\logs`. They hold starts, errors and what an update did; never what you type, copy,
  read or say to Claude, with one thing you typed excepted: the command line of a custom shell or a shell of your
  own in axTerminal, written at each of its starts. Each rolls over at 1 MB.
- **The log of events**, off unless you turn it on (Options, Keep a log of events): `%LOCALAPPDATA%\AxKit\logs\events.log`,
  one line for each thing that reached you (a refusal, a line arriving, a turn done), its time and its kind, never a
  word of what was said, typed, shown or read, and no file name. Nothing is written while it is off: every window, an
  app running in the background too, reads the switch again before it writes, so turning it off in one window stops
  them all. Turning it off leaves what was written until you delete the file. It rolls over at 1 MB into `events.old.log`, which replaces the one
  before. It stays on your computer; nothing sends it anywhere, and a report does not carry it.
- **The questions' file**: `%TEMP%\AxKit\claude-ask.json`, which axChatCloud writes before it starts Claude Code
  over its stream (axChatCloud, above). It names this axKit as the program Claude Code asks its questions of and holds
  nothing of yours but that program's path; nothing of the window's pipe is in it.
- **A file of earlier versions**: `%TEMP%\AxKit\claude-hooks.json`, written while Events from Claude Code's hooks was
  on. This version neither reads nor writes it; it holds nothing of yours but this program's path, and you can delete
  it.
- **axClip** keeps its history in memory only and writes no clipboard text to disk: the history ends when axClip
  ends. Keep history between runs, which up to 5.10.0 kept it in axClip's settings file encrypted for your Windows
  account, is removed (2026-12-03); a kept history found in that file is deleted at axClip's first start, with the
  copy of the file beside it, except in a file left from an earlier version that axClip cannot read: that file and
  its copy (`axClip.json` and `axClip.json.bad` in `%APPDATA%\AxKit`) are left as they are until you delete them.
  axClip says the removal the first time you bring it up; a start in the background that ends before that removes it
  without a word.
- **axPass** never stores your passwords: KeePassXC's own tool reads and writes your database, and the master password
  goes to it on a pipe. A copied password is marked private for Windows' clipboard history and cleared after 30
  seconds.
- **Copy diagnostics** (Help, Diagnostics) and **Copy details** (a failed update's notice) put text on your clipboard
  only when you choose them, with your account's name and folders, your computer's name and any e-mail address
  replaced, for you to read before you share it.

## Programs axKit runs

axKit starts only Windows' own programs by their full paths (PowerShell for the installer and for axChatLocal's
firewall rule, File Explorer, cmd for batch files), the programs you installed and chose (Claude Code, git, your shells, KeePassXC's tool, llama.cpp's server, the MCP servers you start in
axMCP, the programs of Open with and of axStart, the programs that the actions of your axTask lists name, each asked
about before its first run, and the installers of Install it now), and itself. It starts a program with administrator
rights only at your own command, and Windows asks you first as its own settings have it (nothing where User Account
Control is turned off or axKit already runs as administrator): axStart's Start as administrator, and
axChatLocal's Add the rule now, which runs Windows PowerShell for the one command of its firewall rule. An installer
you choose in Install it now may ask Windows for them, and Windows asks you.

Claude Code starts axKit in two cases, both at axChatCloud's request. The first: `AxKit.exe ask`, a process without a
window that lives as long as that Claude Code does (axChatCloud, above), passes each of its questions to the axChatCloud
window over the pipe named above, and prints your answer for Claude Code to read. It starts nothing itself and
decides nothing: without an answer of yours, its answer is no. The second, only while an app's read of axKit Tools
is on and you have not added axKit to Claude Code yourself: `AxKit.exe mcp`, the server of axKit Tools
(above).

Windows PowerShell also runs axPreview's own small script when a picture opens there, which asks Windows' text reader
(`Windows.Media.Ocr`, part of Windows) for the text in the picture: the reading happens on this computer and nothing
leaves it.

When you run a workflow in axAutomate (F5), axKit starts its own windows for the run on a desktop of the run's own,
with settings and logs in a folder of the run's under your temporary folder, and runs the command lines of the
workflow's `run` steps through Windows' cmd, by its full path, in that folder. Those commands act on your own desktop
and files as any command you type would, so before a run with one, axAutomate names them and runs them only if you
choose Run. A workflow also drives axKit's own windows, which reach your files as they do when you use them (axDown
saving a file, axFile's operations, axTerminal's commands), without a question: run only workflows you wrote or
trust. Nothing of the run reaches the network unless such a command does.

## Children, changes, contact

axKit is not directed at children and collects nothing from anyone. This page changes when axKit's behaviour changes; the
history is in this repository. Questions: open an issue
(<https://github.com/KyleKeane/AxKit/issues>), or for a security matter a private advisory, as `SECURITY.md` says.
