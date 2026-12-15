# Outside calls

Everything axKit reaches outside its own process: the network requests its own code makes, the programs it starts and the pipes it opens, by what is reached. For each, what it is, where it is (the program file or the endpoint), how axKit reaches it, what it may reach in turn, its documentation, and every call under it with its app and file, the function it stands in (no line number since 2026-11-13: an edit above a call made the page stale, which failed CI four times in three days), the function it calls and what the call does for the user. The second section is the functions themselves, where each is defined and where it is used, and what is watched for.

`tools/outside-calls.ps1` writes this page from the sources, so it is a list, not a promise: each call in the code carries a comment that starts `Outside call, <kind>, <what is reached>:` on the line above it or at its end, and this page is their list, found by the functions of the second section. A call without that comment fails the script, which `build.yml` runs on every push (with the check that this page is current) and `release.ps1` before every release; `release.ps1` writes the page again and commits it with the release, so it is exact at every tag (bundle SPEC B-17). Do not edit this page by hand: change the comment in the code, or the tables in the script, and run it.

The three kinds: **network**, a request over the network from axKit's own code; **program**, another program started on this computer, Windows' own, one the user installed, or axKit itself; **pipe**, a channel on this computer that another process connects to or that axKit connects to. The access layers (axChatCloud, axGIT, axTerminal, axPass) meet the network only through the programs listed here, which use it as they would without axKit (bundle SPEC AX-11.11). `PRIVACY.md` says the same for the user in plain words; `SECURITY.md` says what matters for security. The set of apps grows as the author finds another thing worth doing by ear, and every new call enters this page the same way.

Today: 13 network requests, 39 program starts and 9 pipes, in 44 files, under the 19 headings below.

## What axKit reaches

### Network

#### GitHub

- **What**: GitHub, where this repository, its releases, the private reports repository `KyleKeane/AxKit-reports` and the public block list `KyleKeane/AxKit-blocklist` live. Two of the four places axKit's own code reaches over the network: the updater and the report sender (docs/axKit/reports.md); the other two are axChatLocal's, below: its chat server and its download of the model from Hugging Face.
- **Where**: The updater: `GET https://api.github.com/repos/KyleKeane/AxKit/releases/latest` (the latest release as JSON) and `GET https://github.com/KyleKeane/AxKit/releases/download/<tag>/<file>` (the release's zip and its `.sig`, asked for at that one address only; GitHub sends the request on to its file host, which axKit follows). The reports, two addresses: `GET https://raw.githubusercontent.com/KyleKeane/AxKit-blocklist/main/blocklist.json` (the block list, a file of a public repository that holds only random install ids and versions; read without a token, nothing of the user's sent but the request, at most once a day) and `POST https://api.github.com/repos/KyleKeane/AxKit-reports/issues` (a report as an issue of that private repository, with a token of the maintainer's own GitHub account that GitHub limits to that repository's issues).
- **How**: .NET's HttpClient over HTTPS with the headers `User-Agent: AxKit/<version>` and `Accept: application/vnd.github+json`; the request carries the version and, as every web request does, the network address, nothing else about the user. A download is installed only when the release key's ECDSA P-256 signature of the file checks and, when GitHub gives a SHA-256 digest of the file, the file's matches it (AX-3.4). A report is encrypted on the user's computer before the request is made, for a key only the maintainer has (a fresh AES-256-GCM key per report, wrapped with RSA 3072 OAEP-SHA256; reports.md RP-6.1a): the issue holds what the user read and edited in the report notice as encrypted text and, in the clear, the install's random reporter id, axKit's version and the report's kind, never a name or an account (reports.md RP-4, RP-6.3); the reporter token ships in the release build and can reach that repository's issues alone, to read them as well as to post (RP-6.2).
- **When**: the update check as a window starts (Options, Check for updates at start, a setting that can be off) or on Help, Check for updates; the two downloads when the user chooses Update. A report when the user sends one (F4, then Send or Ctrl+Enter), the unsent ones with it and when Your reports opens; never at a window's start (RP-6.7).
- **Documentation**: https://docs.github.com/en/rest/releases/releases#get-the-latest-release; https://docs.github.com/en/rest/issues/issues;GitHub's privacy statement, https://docs.github.com/site-policy/privacy-policies/github-general-privacy-statement.
- **Apps**: every window (the updater and the report).

Calls (7):

- **shared by every app**, `src/AxKit.Core/AxKitHttp.cs`, in `AxKitHttp.Create`, by `new HttpClient`: the HTTP clients of axKit, for the update check, the two downloads and the reports, for axChatLocal's requests to its server and for its download of the model; no other code makes a network request (AX-11.11).
  Code: `var client = new HttpClient(new NetworkDoor(handler)) { Timeout = timeout ?? TimeSpan.FromMinutes(10) };`
- **shared by every app**, `src/AxKit.Core/AxKitHttp.cs`, in `AxKitHttp.SendAsync`, by `HttpClient.SendAsync`: each request of the clients above, after its door, handed on to the client's own handler.
  Code: `return base.SendAsync(request, cancellationToken);`
- **shared by every app**, `src/AxKit.Core/Reports/GitHubIssues.cs`, in `GitHubIssues.CreateAsync`, by `HttpClient.SendAsync`: posts a report as an issue of the private reports repository, with the reporter token (the maintainer's own account's, limited to that repository's issues, RP-6.2): the report encrypted on this computer for the maintainer's key, its kind, axKit's version and the install's random reporter id; only when the user sends a report (docs/axKit/reports.md RP-6.1, PRIVACY.md).
  Code: `using var response = await http.SendAsync(request, cancellation).ConfigureAwait(false);`
- **shared by every app**, `src/AxKit.Core/Reports/GitHubIssues.cs`, in `GitHubIssues.ReadBlocklistAsync`, by `HttpClient.SendAsync`: reads the reports' blocklist, a file of the public repository KyleKeane/AxKit-blocklist, before a report is sent, so that a blocked install or version sends nothing; one GET without a token, with the version in the User-Agent and nothing else about the user, at most once a day (docs/axKit/reports.md RP-6.4).
  Code: `using var response = await http.SendAsync(request, cancellation).ConfigureAwait(false);`
- **shared by every app**, `src/AxKit.Core/Updates/UpdateCheck.cs`, in `UpdateCheck.FetchLatestAsync`, by `HttpClient.SendAsync`: asks GitHub for the latest release of this repository, so that the window can say when a newer axKit exists; one GET with the version in the User-Agent header and nothing else about the user; off when the user turns the update check off, run by hand from Check for updates (AX-3, PRIVACY.md).
  Code: `using var response = await http.SendAsync(request, cancellation).ConfigureAwait(false);`
- **shared by every app**, `src/AxKit.Core/Updates/Updater.cs`, in `Updater.DownloadAsync`, by `HttpClient.GetStringAsync`: downloads the release's signature file from this repository's release page, the only address the updater accepts; it is checked against the zip before anything is installed (AX-3.4).
  Code: `var signature = await http.GetStringAsync(release.SignatureUrl, cancellation).ConfigureAwait(false);`
- **shared by every app**, `src/AxKit.Core/Updates/Updater.cs`, in `Updater.DownloadAsync`, by `HttpClient.GetAsync`: downloads the release's zip from this repository's release page, hashed as it arrives; it is installed only if the hash matches GitHub's digest of the file and the release key's signature (AX-3.4).
  Code: `using (var response = await http.GetAsync(release.ZipUrl, HttpCompletionOption.ResponseHeadersRead, cancellation).ConfigureAwait(false))`

#### Chat servers

- **What**: the chat server the user names on a connection's page in axChatLocal, on this computer or the local network alone: llama.cpp's `llama-server` on this computer (`http://127.0.0.1:9931` at first, its default port in build b12810), or any server of the OpenAI-compatible chat API at a local address the user types. One of the four places axKit's own code reaches over the network (docs/axChatLocal/SPEC.md CH-7); axChatLocal's other is its download of the model, Hugging Face below.
- **Where**: `GET <address>/v1/models` (the server's models, on a page's Connect, at the opening of a saved connection and on Session, Choose the model, within ten seconds) and `POST <address>/v1/chat/completions` (the conversation of that window so far, `stream: true`, on each message the user sends); of llama.cpp's router, on Session, Models alone, `GET <address>/models`, `POST <address>/models/load` and `POST <address>/models/unload` with the model's name, never `POST /models` or `DELETE /models`; of the server axChatLocal started on 127.0.0.1, `GET /health` every half second until it answers, then once `GET /v1/models` without the key, which it must refuse before its key is sent to it. At the address the user typed or of the server axChatLocal started, and no other, and only when that address is this computer or the local network: 127.0.0.0/8, ::1, localhost, 10.0.0.0/8, 172.16.0.0/12, 192.168.0.0/16, 169.254.0.0/16, fc00::/7 and 100.64.0.0/10 (the carrier range, which Tailscale uses); a name is asked of Windows' resolver as each connection is made, and is taken only while every address it resolves to is in those ranges; every other address is refused before anything is sent. Plain `http://` only when every address of the host is this computer's loopback (127.0.0.0/8, ::1, localhost); a server on the network over `https://` alone, and plain http to it refused before anything is sent (CH-7.2).
- **How**: .NET's HttpClient through `AxKitHttp.ForChat`, one client a window, never through a proxy, following no redirect and keeping no cookie, each connection made by axKit's own code only to the addresses the rule takes for the host and the request's scheme at that moment; an https certificate taken only when Windows verifies it, and for that verdict Windows fetches nothing from an address the certificate names: a missing issuer's certificate is not downloaded and revocation is not asked, and a root certificate this computer does not have yet is not fetched either; the headers `User-Agent: AxKit/<version>` and, when the user gave one, `Authorization: Bearer <key>`; the reply read as Server-Sent Events as it is written, stopped by closing the connection. The key is kept with DPAPI for the Windows account alone, never in a settings file or the log (CH-7.3).
- **When**: only when the user presses Connect on a connection's page, opens a saved connection (at the start, the one used last, CH-1.3, or from Session, Saved connections), chooses a command of the Session menu that asks the server, or sends a message; nothing while the window is idle but the watch of a load the user asked for (CH-7.1).
- **What it reaches**: a server on this computer or the local network and nothing beyond: the words stay on the computers the user runs. What such a server does with them is its own. axChatLocal runs nothing a reply holds and no tool a model asks for (CH-6, CH-D6).
- **Documentation**: https://github.com/ggml-org/llama.cpp/tree/master/tools/server; docs/axChatLocal/SPEC.md; docs/axChatLocal/local-system.md.
- **Apps**: axChatLocal, access layer for language model servers.

Calls (7):

- **axChatLocal**, `src/AxChatLocal.Core/AddressRule.cs`, in `AddressRule.Resolve`, by `Dns.GetHostEntry, Dns.GetHostAddresses`: the addresses of the server's name, asked of Windows' resolver as each connection is made, so that a name is taken only while every address of it is local (CH-7.2).
  Code: `return Dns.GetHostAddresses(name);`
- **axChatLocal**, `src/AxChatLocal.Core/ChatRun.cs`, in `ChatRun.ModelsAsync`, by `HttpClient.SendAsync`: the model list of the server at the address the user gave, on this computer or the local network, after Go (CH-2.2).
  Code: `using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, limit.Token).ConfigureAwait(false);`
- **axChatLocal**, `src/AxChatLocal.Core/ChatRun.cs`, in `ChatRun.ReplyAsync`, by `HttpClient.SendAsync`: the conversation sent to the server at the address the user gave, on the user's Enter, the reply read as it comes (CH-4).
  Code: `using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, stop).ConfigureAwait(false);`
- **axChatLocal**, `src/AxChatLocal.Core/RouterRun.cs`, in `RouterRun.SendAsync`, by `HttpClient.SendAsync`: the model management of llama.cpp's router at the connection's address (its model list, a load, an unload, Session, Models) or the health of the server axChatLocal started, on the user's command (CH-10).
  Code: `using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, limit.Token).ConfigureAwait(false);`
- **shared by every app**, `src/AxKit.Core/AxKitHttp.cs`, in `AxKitHttp.ForChat`, by `new Socket`: axChatLocal's connection to its server, made to the addresses its rule took for the host at this moment and to no other (CH-7.2).
  Code: `var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };`
- **shared by every app**, `src/AxKit.Core/AxKitHttp.cs`, in `AxKitHttp.Create`, by `new HttpClient`: the HTTP clients of axKit, for the update check, the two downloads and the reports, for axChatLocal's requests to its server and for its download of the model; no other code makes a network request (AX-11.11).
  Code: `var client = new HttpClient(new NetworkDoor(handler)) { Timeout = timeout ?? TimeSpan.FromMinutes(10) };`
- **shared by every app**, `src/AxKit.Core/AxKitHttp.cs`, in `AxKitHttp.SendAsync`, by `HttpClient.SendAsync`: each request of the clients above, after its door, handed on to the client's own handler.
  Code: `return base.SendAsync(request, cancellationToken);`

#### Hugging Face

- **What**: Hugging Face, where Mistral AI publishes its model Ministral 3 3B: one file of one commit of its repository `mistralai/Ministral-3-3B-Instruct-2512-GGUF`, which axChatLocal downloads into the model folder of its page of llama.cpp when the user presses Download the model and says yes. One of the four places axKit's own code reaches over the network, and the one that is neither GitHub nor a server the user named (docs/axChatLocal/SPEC.md CH-10.4a).
- **Where**: `GET https://huggingface.co/mistralai/Ministral-3-3B-Instruct-2512-GGUF/resolve/eb599d408350ea2bb60452cb86be7c7b2fc28227/Ministral-3-3B-Instruct-2512-Q4_K_M.gguf`, which answers with a redirect to Hugging Face's download host (under `hf.co`, the host differs by day and place) and its signed address; that address is asked in turn. A redirect is followed by hand, five at most, only to an `https` address on the default port without user information whose host is `huggingface.co`, `hf.co` or a name under one of them; any other ends the download.
- **How**: .NET's HttpClient through `AxKitHttp.ForModelDownload` over HTTPS, its certificate Windows' own to verify: no automatic redirect, no cookie, no credentials, no proxy and no environment variable read for one; the one header `User-Agent: AxKit/<version>`, and `Range: bytes=<n>-` when it goes on from the `<n>` bytes that came before. The file is written as `<file>.partial` beside where it goes, never more than its pinned length (2,147,023,008 bytes); it takes its name only when its length and its SHA-256 over the whole file on the disk are the ones written into axKit, and never over a file; one that does not match is deleted.
- **When**: only when the user presses Download the model on the page of llama.cpp and says yes to its question, asked every time; never at a window's start, never through axKit Tools. Cancel stops it at once and keeps what came; 60 seconds without a byte end it the same way.
- **What it reaches**: Hugging Face's servers, which see the request and, as every web request does, the network address; nothing of the user's is sent. The model then runs in llama.cpp's server on this computer alone (llama-server, below).
- **Documentation**: https://huggingface.co/mistralai/Ministral-3-3B-Instruct-2512-GGUF; https://huggingface.co/docs/hub/models-downloading; Hugging Face's privacy policy, https://huggingface.co/privacy.
- **Apps**: axChatLocal, access layer for language model servers.

Calls (3):

- **axChatLocal**, `src/AxChatLocal.Core/ModelDownload.cs`, in `ModelDownload.AskAsync`, by `HttpClient.SendAsync`: the model's file from its maker's page on Hugging Face, or the Hugging Face host a redirect sends it on to, after the user's yes (CH-10.4a).
  Code: `response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);`
- **shared by every app**, `src/AxKit.Core/AxKitHttp.cs`, in `AxKitHttp.Create`, by `new HttpClient`: the HTTP clients of axKit, for the update check, the two downloads and the reports, for axChatLocal's requests to its server and for its download of the model; no other code makes a network request (AX-11.11).
  Code: `var client = new HttpClient(new NetworkDoor(handler)) { Timeout = timeout ?? TimeSpan.FromMinutes(10) };`
- **shared by every app**, `src/AxKit.Core/AxKitHttp.cs`, in `AxKitHttp.SendAsync`, by `HttpClient.SendAsync`: each request of the clients above, after its door, handed on to the client's own handler.
  Code: `return base.SendAsync(request, cancellationToken);`

### Programs

#### Claude Code

- **What**: Claude Code, Anthropic's command-line program, which the user installs: `claude.exe` of its native installer (`%USERPROFILE%\.local\bin`) or npm's `claude.cmd`, found on the PATH or in those folders, or where the user pointed axChatCloud.
- **How**: for a session, `claude -p --input-format stream-json --output-format stream-json --verbose` over pipes (StreamHost): what it prints is read and the user's messages and the window's requests are written to it. For `claude mcp add` and `claude mcp remove`, a process without a window whose output is read. For its sign-in (docs/axChatCloud/stream-mode.md SM-6.2), `claude auth status` before a start of the stream and after an error that names `/login` or an early end, and `claude auth login`, which opens the browser, when the user chooses Sign in: a process without a window whose exit code alone is used; nothing it prints (it names the account) is shown, logged or kept. For AI help (`docs/axKit/ai-help.md`), `claude -p --output-format json --allowedTools Read,Glob,Grep --strict-mcp-config --settings <a file of axKit's that turns the hooks off>` once per question, the prompt on its standard input, the folders the user allowed as `--add-dir`, a follow-up with `--resume`; read-only tools, so it changes no file and runs no command, and it loads no server and runs no hook of its working folder.
- **What it reaches**: Anthropic's service with the user's account, and whatever else Claude Code does from a terminal, its own update check included, under Anthropic's terms; axKit neither sees nor changes that traffic.
- **Documentation**: https://code.claude.com/docs/en/cli-reference and https://code.claude.com/docs/en/setup; Anthropic's privacy policy, https://www.anthropic.com/legal/privacy.
- **Apps**: axChatCloud, access layer for Claude Code; Add axKit to Claude Code (axKit menu, axKit Tools) in every window; AI help in every window (Shift+F1, the axKit menu, Claude); axHelp, access layer for Claude Code, through axChatCloud: at the user's key, and, only when the user turned on Keep the conversation ready in the background (off at first) and has agreed to Claude Code, hidden as axHelp starts in the background at sign-in (docs/axHelp/SPEC.md HE-2.7).

Calls (5):

- **axChatCloud**, `src/AxChatCloud.Core/Pty/ClaudeLauncher.cs`, in `ClaudeLauncher.AuthAsync`, by `ProcessRun.RunAsync`: runs the user's Claude Code with auth status, to know whether it is signed in, or with auth login, the sign-in the user chose, which opens the browser; only the exit code is used.
  Code: `var result = await ProcessRun.RunAsync(start, [], timeout, stop, process => job?.AddOrEnd(process)).ConfigureAwait(false);`
- **axChatCloud**, `src/AxChatCloud.Core/Streaming/StreamHost.cs`, in `StreamHost.Start`, by `Process.Start`: starts the user's Claude Code without a window as one process that takes messages on its standard input and writes what happens on its standard output, line by line (its non-interactive stream); Claude Code talks to Anthropic under the user's account. Every axChatCloud window starts it.
  Code: `var process = Process.Start(start) ?? throw new InvalidOperationException("The program was not started.");`
- **shared by every app**, `src/AxKit.Core/Ai/AiRequest.cs`, in `AiRequest.AskAsync`, by `ProcessRun.RunAsync`: claude -p in its working folder with the folders the user allowed, with read-only tools, without the folder's servers and hooks, the prompt on its standard input (docs/axKit/ai-help.md AH-2.1); Claude Code talks to Anthropic under the user's account.
  Code: `var result = await ProcessRun.RunAsync(start, [prompt], Timeout, cancellation, process => job?.AddOrEnd(process)).ConfigureAwait(false);`
- **shared by every app**, `src/AxKit.Core/ProcessRun.cs`, in `ProcessRun.RunAsync`, by `new Process`: the one place a program is started without a window and run to its end with both outputs read; which program and why is said at each call of Run and RunAsync, in its own comment.
  Code: `using var process = new Process { StartInfo = start };`
- **shared by every app**, `src/AxKit.Forms/AxKitToolsSetup.cs`, in `AxKitToolsSetup.RunClaude`, by `Process.Start`: runs the user's Claude Code without a window for "claude mcp add" and "claude mcp remove", so that Add axKit to Claude Code registers axKit Tools there (docs/axKit/mcp.md MC-6.8).
  Code: `using var process = System.Diagnostics.Process.Start(start);`

#### Git

- **What**: Git for Windows, the user's `git.exe`: looked for in `Git\cmd` under Program Files first, then in the folders of the PATH that are on a drive of this computer.
- **How**: one process per command, `git -C <repository> -c core.quotepath=false -c color.ui=never <command>`, with `GIT_TERMINAL_PROMPT=0`, `LC_ALL=C.UTF-8` and `GIT_PAGER=cat`; both outputs are read under a time limit.
- **What it reaches**: the repository's remotes on fetch, pull and push alone, after the user's consent for that server (AX-11.5); git's credential helper may ask for a sign-in in its own window. Every other command works on the repository on disk.
- **Documentation**: https://git-scm.com/docs.
- **Apps**: axGIT, access layer for Git.

Calls (2):

- **axGIT**, `src/AxGit.Core/GitRunner.cs`, in `GitRunner.RunAsync`, by `ProcessRun.RunAsync`: runs the user's installed git for one command and reads what it prints, one process per command, its terminal prompts off; in a repository only once the user has said git may run there, every repository asked once (AG-1.6): before that axGIT runs no git in it and reaches no server, and reads only whether the folder holds a .git; after it, before each command git lists its settings, and the command runs no hook, and runs at all only while every setting of the repository's own is one axGIT knows to be harmless (GitTrust.Known), as git lists them; git reads the files and places those settings and its index name, which can be on another computer; no command runs in a repository whose folders or settings files lie on another computer, nor with a git older than 2.44 (GitSession); fetch, pull and push alone reach the repository's remotes and no bundle server (fetch.bundleURI empty, Command), each only a server and never a folder or a share, and every other command reaches no remote: git fetches no missing object by itself and Git LFS neither fetches nor sends a file (FixedEnvironment; AX-11.11).
  Code: `result = await ProcessRun.RunAsync(info, [], timeout, cancellation);`
- **shared by every app**, `src/AxKit.Core/ProcessRun.cs`, in `ProcessRun.RunAsync`, by `new Process`: the one place a program is started without a window and run to its end with both outputs read; which program and why is said at each call of Run and RunAsync, in its own comment.
  Code: `using var process = new Process { StartInfo = start };`

#### Shells

- **What**: the user's shell for axTerminal: Windows PowerShell (`powershell.exe`) and Command Prompt (`cmd.exe`), Windows' own by their full paths; Git Bash (`Git\bin\bash.exe` of Git for Windows, never a bash.exe on the PATH); PowerShell 7 (`pwsh.exe` in `PowerShell\7` under Program Files first, then in the folders of the PATH that are on a drive of this computer).
- **How**: in a ConPTY pseudo console (PtyHost), as a terminal runs it, with axTerminal's prompt marks handed in on the command line for the two PowerShells (`-EncodedCommand`) and through the environment for Command Prompt and Git Bash; a custom shell and a shell of the user's own get none.
- **What it reaches**: whatever the commands the user types reach, with the user's rights.
- **Documentation**: https://learn.microsoft.com/windows/console/pseudoconsoles; docs/axTerminal/SPEC.md.
- **Apps**: axTerminal, access layer for your shell.

Calls (2):

- **shared by every app**, `src/AxKit.Core/Pty/PtyHost.cs`, in `PtyHost.Start`, by `CreateProcess (Windows)`: the one place a program is started in a ConPTY pseudo console: the user's shell for axTerminal (axChatCloud's Claude Code runs over its stream, not here); what the program prints is read from the console and the user's keys are written to it.
  Code: `created = Native.CreateProcess(null, options.CommandLine, IntPtr.Zero, IntPtr.Zero, false,`
- **shared by every app**, `src/AxKit.Forms/ConsoleForm.Process.cs`, in `ConsoleForm.StartProcess`, by `PtyHost.Start`: starts the window's program in a pseudo console: the chosen shell for axTerminal (axChatCloud runs Claude Code over its stream, not here).
  Code: `host = PtyHost.Start(options, OnData, OnExited);`

#### KeePassXC

- **What**: KeePassXC's command-line tool, `keepassxc-cli.exe`, from the user's installation of KeePassXC, found in its folder or on the PATH.
- **How**: one process per command with the database's path, the master password on its standard input, both outputs read under a time limit.
- **What it reaches**: nothing on the network: the tool has no network feature; it reads and writes the database file.
- **Documentation**: https://keepassxc.org/docs/KeePassXC_UserGuide#_command_line_tool; docs/axPass/kdbx-notes.md.
- **Apps**: axPass, access layer for KeePassXC.

Calls (2):

- **shared by every app**, `src/AxKit.Core/ProcessRun.cs`, in `ProcessRun.RunAsync`, by `new Process`: the one place a program is started without a window and run to its end with both outputs read; which program and why is said at each call of Run and RunAsync, in its own comment.
  Code: `using var process = new Process { StartInfo = start };`
- **axPass**, `src/AxPass.Core/KeePassCli.cs`, in `KeePassCli.Run`, by `ProcessRun.Run`: runs the user's installed keepassxc-cli.exe for one command on the database, the master password on its standard input, and reads what it prints; the tool has no network feature.
  Code: `return Result(ProcessRun.Run(info, input, TimeSpan.FromMilliseconds(TimeoutMs)));`

#### llama-server

- **What**: llama.cpp's server, `llama-server.exe`, from the user's own installation of a build of llama.cpp (the ggml-org project, MIT), by hand or with Install llama.cpp now (Installers, below); its path and the folder of model files are the user's choices on the page of a llama.cpp connection in axChatLocal (Session, A new connection or Change a saved connection). Tested with build b12810.
- **How**: first `llama-server.exe --help` without a window, its output read under 15 seconds to check that the build knows every option axChatLocal passes and takes its key from `LLAMA_API_KEY`; then the server as a child process without a window, its working folder the program's own, in a Windows job that ends it and its model processes with axChatLocal (no job, no start), with exactly `--host 127.0.0.1 --port <a free port> --cors-origins localhost --no-ui --offline --models-dir <the model folder> --models-preset <axChatLocal's preset> --models-max <1 to 16>`, the arguments handed over one by one, never a download, tunnel, tool, agent or MCP option and never the key on its command line, and an environment of a fixed list of Windows' names alone (`SystemRoot`, `PATH`, `TEMP` and their kin) and the key: a new random one for each start, in `LLAMA_API_KEY`, which the router hands to its model processes, kept in axChatLocal's memory alone (docs/axChatLocal/SPEC.md CH-10, docs/axChatLocal/local-system.md section 4). Its output is not read. Once its health answers, axChatLocal checks by Windows' table of listening ports that its port listens on this computer alone, and stops it if not (CH-10.1).
- **What it reaches**: nothing on the network by these options: it and its model processes listen on 127.0.0.1 alone, each with the key, and `--offline` keeps them from downloading; axKit never asks its router for `POST /models` or `DELETE /models`, which download or remove. What holds the program itself to that is Windows Firewall: axChatLocal offers an outbound block rule for it, adds it at the user's Add the rule now (Windows Firewall, below) or shows its command, and says whether one is there (Session, Block the server's traffic and Safety, CH-10.6). axChatLocal's requests to it are those of Chat servers, above.
- **Documentation**: https://github.com/ggml-org/llama.cpp/tree/master/tools/server; docs/axChatLocal/local-system.md and its sources file.
- **Apps**: axChatLocal, access layer for language model servers: Session, Start the server, and the start on the kept connection "llama.cpp server, started by axChatLocal".

Calls (3):

- **axChatLocal**, `src/AxChatLocal.Core/ServerProcess.cs`, in `ServerProcess.HelpAsync`, by `ProcessRun.RunAsync`: the user's llama-server.exe with --help alone before each start of the server, without the key, in a job of its own, its output read, so that a start with an option the build does not know is refused with the reason (CH-10, CH-10.2).
  Code: `run = ProcessRun.RunAsync(StartInfo(program, ["--help"], environment, readOutput: true), [], HelpTime, stop, process => job.AddOrEnd(process), MostHelp);`
- **axChatLocal**, `src/AxChatLocal.Core/ServerProcess.cs`, in `ServerProcess.Start`, by `Process.Start`: the user's llama-server.exe, in the job that ends it and its model processes with axChatLocal: by Session, Start the server as the router of the model folder on 127.0.0.1 alone with the options of local-system.md section 4 and nothing else, its key and the allowed names alone in its environment (CH-10); its --help is started in HelpAsync.
  Code: `process = Process.Start(start) ?? throw new InvalidOperationException("Windows started no process");`
- **shared by every app**, `src/AxKit.Core/ProcessRun.cs`, in `ProcessRun.RunAsync`, by `new Process`: the one place a program is started without a window and run to its end with both outputs read; which program and why is said at each call of Run and RunAsync, in its own comment.
  Code: `using var process = new Process { StartInfo = start };`

#### Windows Firewall

- **What**: Windows PowerShell 5.1, Windows' own `powershell.exe` by its full path under the system folder (`System32\WindowsPowerShell\v1.0`, never a powershell found on the PATH, never PowerShell 7), started with administrator rights to add one Windows Firewall rule: `New-NetFirewallRule -DisplayName "axKit: axChatLocal's server" -Direction Outbound -Action Block -Program '<the server program>' -RemoteAddress 0.0.0.0-127.0.0.0,127.0.0.2-255.255.255.255,::2-ffff:ffff:ffff:ffff:ffff:ffff:ffff:ffff`, the outbound block of llama.cpp's server program to anything but this computer's loopback (docs/axChatLocal/SPEC.md CH-10.6).
- **How**: through the Windows shell with the verb `runas`, so that Windows asks the user for administrator rights first as its own settings have it (on its secure desktop where they say so; nothing is asked where User Account Control is off or axKit already runs as administrator); in the system folder; its window hidden; `-NoProfile -NonInteractive -EncodedCommand <UTF-16LE in Base64>`, so the path passes through no command line's quoting; the encoded command sets the module path to Windows' own modules folder alone before the rule's command, so that New-NetFirewallRule is never found in a module folder a program running as the user can write to. A no to Windows' question starts nothing and is said. Its end is waited for up to 60 seconds; it is in no job (a process with more rights joins none of the window's) and runs one command and ends. What it did is read afterwards from Windows' rules in the registry, never from its exit code. Refused before any start, by the start's own code, in any window of a test run, live or not, and for a path that is not `llama-server.exe` there on a drive of this computer; never through axKit Tools.
- **When**: only when the user chooses Add the rule now: the first answer of Session, Block the server's traffic, or of the question asked once after Install llama.cpp now installed the server; never unasked, never at installation, and nothing when the rule is there already. No rule is ever removed or changed.
- **What it reaches**: nothing on the network: Windows Firewall's rules on this computer, with administrator rights, for that one command. The rule is the whole computer's, kept by Windows with the program's whole path, readable by every account.
- **Documentation**: https://learn.microsoft.com/powershell/module/netsecurity/new-netfirewallrule; https://learn.microsoft.com/windows/win32/shell/launch (the verb runas); docs/axChatLocal/SPEC.md CH-10.6.
- **Apps**: axChatLocal, access layer for language model servers.

Calls (1):

- **axChatLocal**, `src/AxChatLocal.Core/FirewallRule.cs`, in `FirewallRule.Add`, by `Process.Start`: Windows PowerShell with administrator rights, Windows asking the user first as its settings have it, running the one command of the rule for the server program, at the user's Add the rule now (CH-10.6).
  Code: `using var process = Process.Start(start);`

#### MCP servers

- **What**: the MCP server the user starts in axMCP: a program defined in Claude Code's configuration (`%USERPROFILE%\.claude.json`, a folder's `.mcp.json`, read and never written) or in axMCP's own list, by the command line that definition gives.
- **How**: a child process without a window, the Model Context Protocol's JSON-RPC one line per message on its standard input and output, its standard error kept in the window's memory for the server's details (the log holds each line's length alone), the environment variables of its definition added; stopped by closing its input, then ending its process tree after two seconds.
- **What it reaches**: whatever the server's maker built it to reach, on this computer and on any network, with the user's rights, after the user's consent for that server (AX-11.4). Remote servers (http, sse) are listed and never started by this version (docs/axMCP/SPEC.md MP-D2).
- **Documentation**: https://modelcontextprotocol.io/specification; https://code.claude.com/docs/en/mcp; docs/axMCP/SPEC.md.
- **Apps**: axMCP, access layer for MCP servers.

Calls (1):

- **axMCP**, `src/AxMCP.Core/StdioServer.cs`, in `StdioServer.Start`, by `new Process`: the MCP server the user chose to start (its command line from Claude Code's configuration or from axMCP's own list), as a child process speaking the protocol on its standard input and output; it does whatever its maker built it to do, under the user's consent (AX-11.4).
  Code: `var process = new Process { StartInfo = start, EnableRaisingEvents = true };`

#### Installers

- **What**: the installers of Install it now (AX-2.9), run only when the user chooses to install a program an app needs and Windows lacks: Windows' own winget (`%LOCALAPPDATA%\Microsoft\WindowsApps\winget.exe`, never one on the PATH) for Git (`Git.Git`), KeePassXC (`KeePassXCTeam.KeePassXC`), PowerShell 7 (`Microsoft.PowerShell`) and llama.cpp (`ggml.llamacpp`, from axChatLocal's page of llama.cpp, Install llama.cpp now); Windows PowerShell running Anthropic's installer script for Claude Code.
- **How**: `winget install --id <id> --exact --source winget --silent --accept-package-agreements --accept-source-agreements --disable-interactivity`, without a window, its output read; `powershell.exe` running `irm https://claude.ai/install.ps1 | iex`.
- **What it reaches**: winget's own source and the maker's download server for the installer (for llama.cpp, the maker's release on GitHub, and Microsoft's Visual C++ runtime when it is missing); `claude.ai` for Claude Code's installer. The installer then runs under its maker's terms; one that needs administrator rights asks Windows, and Windows asks the user.
- **Documentation**: https://learn.microsoft.com/windows/package-manager/winget/install; https://code.claude.com/docs/en/setup.
- **Apps**: the access layer whose program is missing; axTerminal for PowerShell 7 and Git Bash; axChatLocal for llama.cpp.

Calls (1):

- **shared by every app**, `src/AxKit.Forms/ProgramInstaller.cs`, in `ProgramInstaller.RunInstallerAsync`, by `Process.Start`: runs the installer of a missing program the user chose in Install it now (AX-2.9): Windows' own winget from its own source for Git, KeePassXC, PowerShell 7 and llama.cpp, or Anthropic's installer script for Claude Code in Windows PowerShell; each downloads the maker's installer.
  Code: `process = Process.Start(info);`

#### Windows

- **What**: Windows itself: the shell (File Explorer's parts) and Windows' own programs by their full paths.
- **How**: ShellExecute with a file (the shell opens it with the program Windows has for it, or shows its Open with dialog), a web address (the default browser) or the verb `properties`; the shell's context menu interface IContextMenu for the Windows menu and the shell's own commands; the Open with dialog `SHOpenWithDialog`; `explorer.exe` for File Explorer; `ms-windows-store:` for axKit's page in the Microsoft Store app and `ms-settings:` for Windows' Startup apps page in the Settings app (the Store's copy, AX-13); `powershell.exe` for the installer's `install.ps1` and for axPreview's own script that asks Windows' text reader (`Windows.Media.Ocr`) for the text in a picture (docs/axPreview/SPEC.md AP-D11); the Service Control Manager to start a service.
- **What it reaches**: nothing on the network by itself; the browser, the program Windows picks for a file, a shell extension or a service then act on their own.
- **Documentation**: https://learn.microsoft.com/windows/win32/shell/launch; https://learn.microsoft.com/windows/win32/api/shobjidl_core/nn-shobjidl_core-icontextmenu; https://learn.microsoft.com/windows/win32/services/starting-a-service.
- **Apps**: every window (links, Show in File Explorer, updates); axFile; axPreview; axProcess.

Calls (15):

- **axFile**, `src/AxFile/FileForm.Operations.cs`, in `FileForm.ShowFolderInExplorer`, by `Process.Start`: opens File Explorer on This PC when the user asks for the current folder in File Explorer while at the drives level; Windows' own program by its full path.
  Code: `Process.Start(new ProcessStartInfo(SystemPrograms.Explorer, "shell:MyComputerFolder") { UseShellExecute = false })?.Dispose();`
- **axFile**, `src/AxFile/FileForm.Operations.cs`, in `FileForm.OpenWithWindows`, by `Process.Start`: opens the selected file or folder with the program Windows has for it, as Enter in File Explorer does (AF-3.2), through the Windows shell; when Windows has none, its Open with dialog follows.
  Code: `Process.Start(new ProcessStartInfo(entry.Path) { UseShellExecute = true })?.Dispose();`
- **axFile**, `src/AxFile/Shell.cs`, in `Shell.Properties`, by `ShellExecuteEx (Windows)`: shows Windows' Properties sheet for the entry (Alt+Enter), the shell's own window, through the shell's verb "properties".
  Code: `if (ShellExecuteExW(ref info))`
- **axFile**, `src/AxFile/Shell.cs`, in `Shell.ShowMenu`, by `IContextMenu.InvokeCommand (Windows)`: runs the item the user picked in the Windows menu, the shell's own context menu for the entry (More from Windows); what it does is the shell's or an installed shell extension's.
  Code: `var hr = ((IContextMenu)parts.Handler).InvokeCommand(ref info);`
- **axFile**, `src/AxFile/Shell.cs`, in `Shell.Invoke`, by `IContextMenu.InvokeCommand (Windows)`: runs one command of the shell's own menu for an entry or a drive without showing the menu: the Windows operations axFile's items stand for (the shell's cut, copy and paste; Eject for a drive).
  Code: `var hr = contextMenu.InvokeCommand(ref info);`
- **shared by every app**, `src/AxKit.Core/ProcessRun.cs`, in `ProcessRun.RunAsync`, by `new Process`: the one place a program is started without a window and run to its end with both outputs read; which program and why is said at each call of Run and RunAsync, in its own comment.
  Code: `using var process = new Process { StartInfo = start };`
- **shared by every app**, `src/AxKit.Core/SignInStart.cs`, in `SignInStart.OpenWindowsStartupSettings`, by `Process.Start`: opens Windows' Startup apps page in the Settings app through the Windows shell (the ms-settings: address), from the Store's copy's Start with Windows item (AX-13.4).
  Code: `Process.Start(new ProcessStartInfo("ms-settings:startupapps") { UseShellExecute = true })?.Dispose();`
- **shared by every app**, `src/AxKit.Core/Updates/Updater.cs`, in `Updater.InstallInPlaceAsync`, by `Process.Start`: runs the downloaded version's install.ps1 in Windows PowerShell, by its full path, to install the update for this user while the app keeps running (AX-2.8).
  Code: `using var process = Process.Start(start) ?? throw new InvalidOperationException("PowerShell could not be started.");`
- **shared by every app**, `src/AxKit.Forms/AxKitForm.cs`, in `AxKitForm.OpenUrl`, by `Process.Start`: opens a web page in the user's default browser through the Windows shell, for the Help menu's links, the release page and links the user presses Enter on; axKit itself fetches nothing.
  Code: `Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });`
- **shared by every app**, `src/AxKit.Forms/AxKitForm.cs`, in `AxKitForm.OpenInExplorer`, by `Process.Start`: opens File Explorer on a folder, or with a file selected, for Show in File Explorer; Windows' own program by its full path.
  Code: `Process.Start(new ProcessStartInfo(SystemPrograms.Explorer, arguments) { UseShellExecute = false })?.Dispose();`
- **shared by every app**, `src/AxKit.Forms/TextEditorForm.Viewer.cs`, in `TextEditorForm.OpenInWindowsProgram`, by `Process.Start`: opens the viewed file with the program Windows has for it (axPreview's Open with Windows default, AP-7.3), through the Windows shell; never a file that would run (S-46).
  Code: `Process.Start(new ProcessStartInfo(path) { UseShellExecute = true })?.Dispose();`
- **shared by every app**, `src/AxKit.Forms/UpdateFlow.cs`, in `UpdateFlow.OpenStorePage`, by `Process.Start`: opens axKit's page in the Microsoft Store app through the Windows shell (the ms-windows-store: address), from the Store's copy's Check for updates (AX-13.3); axKit downloads nothing.
  Code: `System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(StoreListing.PageUri) { UseShellExecute = true });`
- **shared by every app**, `src/AxKit.Forms/WindowsOpenWith.cs`, in `WindowsOpenWith.Show`, by `SHOpenWithDialog (Windows)`: shows Windows' own Open with dialog for a file, and Windows runs the program the user picks in it (axFile's and axPreview's Open with, Choose another program).
  Code: `var hr = SHOpenWithDialog(owner, in info);`
- **axPreview**, `src/AxPreview.Core/PictureText.cs`, in `PictureText.RecognizeAsync`, by `ProcessRun.RunAsync`: Windows PowerShell by its full path, running axPreview's own script beside its logs, which asks Windows' text reader (Windows.Media.Ocr) for the text in one picture; on this computer, no network.
  Code: `return Read(await ProcessRun.RunAsync(Start(script, picturePath), [], Timeout, cancellation).ConfigureAwait(false));`
- **axProcess**, `src/AxProcess.Core/ServiceManager.cs`, in `ServiceManager.Start`, by `StartService (Windows)`: starts a Windows service the user chose in axProcess (Services view, Start), through the Service Control Manager; Windows runs the service's own program.
  Code: `StartService(service, 0, null) ? 0 : Marshal.GetLastWin32Error(), ErrorAlreadyRunning);`

#### User programs

- **What**: programs the user chose: one added to axFile's Open with list, by the path the user gave (a script runs through Windows PowerShell); one picked in axStart, by its name in the shell's Applications folder or its target file.
- **How**: started through the shell with the selected entries' paths as arguments (axFile), or as the Start menu starts it, as administrator when the user asks (axStart).
- **What it reaches**: whatever the program does, with the user's rights.
- **Documentation**: docs/axFile/SPEC.md (Open with); docs/axStart/SPEC.md.
- **Apps**: axFile; axStart.

Calls (2):

- **axFile**, `src/AxFile/FileForm.Programs.cs`, in `FileForm.RunProgram`, by `Process.Start`: starts a program the user added to Open with on the selected entries; the user's own program, by the path they gave, a script through Windows PowerShell.
  Code: `Process.Start(UserPrograms.StartInfo(program, paths))?.Dispose();`
- **axStart**, `src/AxStart/AppsFolder.cs`, in `AppsFolder.Start`, by `Process.Start`: starts the program the user picked in axStart, by its name in the shell's Applications folder as the Start menu does, or its target file as administrator when asked.
  Code: `Process.Start(info)?.Dispose();`

#### List actions

- **What**: a program that an action of an axTask list names: the action is written in the list's configuration, `list.json`, by the user, by another program or by an AI, and axKit checks nothing of it.
- **How**: without a window, run to its end under a time limit, in a job that ends with the axTask window. The program is fixed in the file and found on the search path or by its full path, never in the list's own folder and never off this computer; what the selected item holds reaches it only as single arguments or as its input, never as a command line. Asked about before its first run on this computer and after every change of the action, with the program and every argument written out; Cancel is the default answer.
- **What it reaches**: whatever the program does, with the user's rights; axKit does not know it, and the question says so. axTask's own code makes no network request.
- **Documentation**: docs/axTask/forms-framework.md sections 3, 4 and 7; docs/axTask/SPEC.md TK-7a.
- **Apps**: axTask.

Calls (1):

- **axTask**, `src/AxTask/TaskForm.Actions.cs`, in `TaskForm.RunNow`, by `ProcessRun.RunAsync`: the program an action of the list's configuration names, found on the search path or by its full path and never in the list's folder, with its arguments as a list; asked about before its first run and after every change of the action (forms-framework.md AF-7.2).
  Code: `result = await Task.Run(() => ProcessRun.RunAsync(start, input, TimeSpan.FromSeconds(run.Seconds), stop.Token, process => job?.AddOrEnd(process)));`

#### axKit

- **What**: axKit itself, this very program file: a new window of an app, the restart under its own name when started through an Open with hard link, the restart after an update, a window an AI assistant asked for through axKit Tools, the windows and the server of axKit Tools of a workflow's run (axAutomate, on the run's own desktop).
- **How**: a new process of this program file (or the installed `AxKit.exe` after an update) with the app's verb and path; a test run's variables go only to a window of the run (S-11).
- **What it reaches**: nothing new: the same program.
- **Documentation**: docs/axKit/SPEC.md AX-1, AX-2.3, AX-3, AX-9.
- **Apps**: every window.

Calls (7):

- **axAutomate**, `src/AxAutomate.Core/Broker.cs`, in `Broker.Start`, by `Process.Start`: AxKit.exe mcp, the server of axKit Tools, as the run's MCP client starts it, with the run's secret and folder.
  Code: `var broker = new Broker(Process.Start(start)!);`
- **axAutomate**, `src/AxAutomate.Core/Window.cs`, in `Window.Create`, by `CreateProcess (Windows)`: a window of a workflow's run (axAutomate's window or tools/AxAutomate), on the run's own desktop with the run's secret and folder, so that it never takes the user's keyboard or settings. 0x400 is CREATE_UNICODE_ENVIRONMENT.
  Code: `if (!Native.CreateProcessW(null, commandLine, 0, 0, false, 0x400, environment, null, ref startup, out var info))`
- **shared by every app**, `src/AxKit.Core/Updates/Updater.cs`, in `Updater.StartInstalled`, by `Process.Start`: starts the installed AxKit.exe again after an update, with the window's own arguments, so that the user comes back to the same app (Update and restart).
  Code: `Process.Start(start)?.Dispose();`
- **shared by every app**, `src/AxKit.Forms/McpBroker.cs`, in `McpBroker.Open`, by `Process.Start`: starts an axKit app for the tool axkit_open of axKit Tools, this very program file with a checked verb and path, through the shell so that the new window inherits none of the broker's pipes (docs/axKit/mcp.md MC-6).
  Code: `using var process = Process.Start(start);`
- **shared by every app**, `src/AxKit.Forms/WindowMenu.cs`, in `WindowMenu.StartKept`, by `Process.Start`: starts another window of axKit from the axKit menu (Apps, Access layers), the Window menu (Show current folder in, axFile's Open with axKit apps and access layers): this very program file with the app's verb and path; axHelp starts its conversation, an axChatCloud window, the same way, hidden as axHelp itself starts in the background only when the user turned on its setting Keep the conversation ready in the background, off at first (docs/axHelp/SPEC.md HE-2.7); and an open window starts the app an AI assistant opens with axkit_open (docs/axKit/mcp.md MC-6.5).
  Code: `return Process.Start(info);`
- **shared by every app**, `src/AxKit/Program.cs`, in `Program.StartedAsOpenWithLink`, by `Process.Start`: starts AxKit.exe itself with the same arguments when this process was started under an app's hard-linked name from Windows' Open with (axDown.exe), so that every window runs as AxKit.exe (AX-2.3).
  Code: `using var started = System.Diagnostics.Process.Start(start);`
- **shared by every app**, `src/AxKit/Program.cs`, in `Program.StartHidden`, by `Process.Start`: starts AxKit.exe itself as a background app (axStart, axClip, axHelp, axTemplate's launcher), hidden, at the first start of the Store's copy after its install, and the launcher also after an update and with the sign-in's startup tasks (AX-13.4a, AX-13.4b).
  Code: `using var started = System.Diagnostics.Process.Start(start);`

#### Workflow commands

- **What**: the command line of a workflow's `run` step (a test's `git init`, `findstr`, `copy`), through Windows' own `cmd.exe`, when a workflow runs: in axAutomate's window (F5) or with tools/AxAutomate.
- **How**: `cmd.exe /d /s /c "<command line>"` without a window, in the run's own folder, both outputs read, waited for up to 60 seconds and ended with its process tree after that.
- **What it reaches**: whatever the command reaches, with the user's rights; the workflows of `tests/scripts` make and read files in the run's folder.
- **Documentation**: docs/axAutomate/SPEC.md AU-3.3, AU-4.4; docs/axKit/automation.md.
- **Apps**: axAutomate; tools/AxAutomate.

Calls (1):

- **axAutomate**, `src/AxAutomate.Core/Run.cs`, in `Run.RunCommand`, by `Process.Start`: a workflow's run step, the command line it holds, through cmd.exe in the run's own folder, waited for up to 60 s.
  Code: `using var process = Process.Start(start)!;`

### Pipes

#### axKit Tools

- **What**: an AI assistant, Claude Code as an MCP client, which starts `AxKit.exe mcp` as its server; it is answered once the user has opened axKit Tools to an app (axKit menu, axKit Tools), as any program of this Windows account then is.
- **How**: MCP's JSON-RPC, one line per message, on the server process's standard input and output; the server asks the open windows over their named pipes (`AxKit-mcp-<user>-<random>`, this Windows account only, one request and one answer a connection); every call is written to `mcp-audit.log` with its arguments hashed.
- **What it reaches**: nothing on the network: pipes on this computer. What the AI assistant does with what it read is under its own terms. A window of axPass, axClip or axChatLocal is read only after the user opened that window to axKit Tools in it, and no tool opens one of these apps; an app that runs a program (every access layer) is started only after the user said yes in a window (MC-6.5a).
- **Documentation**: https://modelcontextprotocol.io/specification; docs/axKit/mcp.md.
- **Apps**: every window.

Calls (4):

- **shared by every app**, `src/AxKit.Core/UserPipe.cs`, in `UserPipe.Connect`, by `new NamedPipeClientStream`: the one place a pipe of axKit's own is connected to, on this computer and never over the network; which pipe and why is said at each call of Connect, in its own comment. Identification: the server may learn who connected, and may not act as them.
  Code: `var pipe = new NamedPipeClientStream(".", name, direction, PipeOptions.None, TokenImpersonationLevel.Identification);`
- **shared by every app**, `src/AxKit.Forms/McpBroker.cs`, in `McpBroker.Run`, by `Console.OpenStandardInput`: the standard input of the MCP server process ("AxKit.exe mcp"), on which the AI assistant that started it, Claude Code, sends its requests; the answers go back on standard output; on this computer, never over the network.
  Code: `using var input = new StreamReader(Console.OpenStandardInput(), new UTF8Encoding(false));`
- **shared by every app**, `src/AxKit.Forms/McpBroker.cs`, in `McpBroker.Exchange`, by `UserPipe.Connect`: connects to one axKit window's pipe to ask it what it shows, for the AI assistant's request (docs/axKit/mcp.md MC-6.3).
  Code: `using var pipe = UserPipe.Connect(pipeName, PipeDirection.InOut, 2000);`
- **shared by every app**, `src/AxKit.Forms/McpChannel.cs`, in `McpChannel.Serve`, by `NamedPipeServerStreamAcl.Create`: the window's own named pipe, which only this Windows account may open, where the MCP server asks the window what it shows while its app's door of axKit Tools is open.
  Code: `pipe ??= NamedPipeServerStreamAcl.Create(_name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous, 0, 0, UserPipe.Security());`

#### Claude Code questions

- **What**: the questions of a Claude Code that axChatCloud runs over its non-interactive stream: whether a tool call may run, and Claude's own questions to the user. Claude Code starts `AxKit.exe ask` as its permission tool, and that process passes each question to the axChatCloud window that started this Claude Code and the user's answer back. Every axChatCloud window starts Claude Code this way, in every copy of axKit (docs/axChatCloud/stream-mode.md).
- **How**: Claude Code is given the tool with `--permission-prompt-tool` and a configuration that names `AxKit.exe ask` as its one server; it writes each question as MCP's JSON-RPC, one line per message, to that process's standard input and reads the answer from its standard output. The process connects to the window's named pipe (`AxKit-ask-<process id>-<creation time>-<user>-<random>`, named in the variable `AXKIT_ASK_PIPE` of the environment the window gives Claude Code, never in a file), and only when this Windows account owns that pipe and Windows says that the window's process, whose id and creation time the name carries, serves it, writes the length and the question, and reads the answer the same way. A name that is no pipe of the questions, or carries no process, is never connected to. Where the window cannot be asked, or what comes back is no answer, the process answers no. The pipe is the window's own, which only this Windows account may open and the network may not; any program of this account can put a question to it, and the user answers in the window, where No is where the list starts.
- **What it reaches**: nothing on the network: a program start that Claude Code makes and a pipe on this computer.
- **Documentation**: https://code.claude.com/docs/en/cli-reference (the option that names the tool); docs/axChatCloud/stream-mode.md SM-7.
- **Apps**: axChatCloud, access layer for Claude Code.

Calls (4):

- **axChatCloud**, `src/AxChatCloud.Core/Streaming/AskChannel.cs`, in `AskChannel.Open`, by `NamedPipeServerStreamAcl.Create`: the window's own named pipe, which only this Windows account may open, where "AxKit.exe ask", started by Claude Code as its permission tool, writes a question and reads the user's answer.
  Code: `return NamedPipeServerStreamAcl.Create(_name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.None, BufferBytes, BufferBytes, UserPipe.Security());`
- **axChatCloud**, `src/AxChatCloud.Core/Streaming/AskRelay.cs`, in `AskRelay.Run`, by `Console.OpenStandardInput`: the standard input of "AxKit.exe ask", on which the Claude Code that started it as its permission tool writes each question (MCP's JSON-RPC); the answers go to its standard output.
  Code: `using var input = new StreamReader(Console.OpenStandardInput(), new UTF8Encoding(false));`
- **axChatCloud**, `src/AxChatCloud.Core/Streaming/AskRelay.cs`, in `AskRelay.Connect`, by `UserPipe.Connect`: connects to the pipe of the axChatCloud window that started this Claude Code, named in the environment it gave, and only when that window's own process serves it, writes the question and reads the user's answer; on this computer, never over the network.
  Code: `var pipe = AxKit.Core.UserPipe.Connect(name, PipeDirection.InOut, timeoutMs);`
- **shared by every app**, `src/AxKit.Core/UserPipe.cs`, in `UserPipe.Connect`, by `new NamedPipeClientStream`: the one place a pipe of axKit's own is connected to, on this computer and never over the network; which pipe and why is said at each call of Connect, in its own comment. Identification: the server may learn who connected, and may not act as them.
  Code: `var pipe = new NamedPipeClientStream(".", name, direction, PipeOptions.None, TokenImpersonationLevel.Identification);`

#### Test automation

- **What**: the automation channel of a window of a workflow's run, in a run only: axAutomate's window (F5) or tools/AxAutomate, the bundle's own test driver, starts the run's windows on a desktop of the run's own with the run's secret (`AXKIT_AUTOMATION`), and each opens the pipe `axkit-auto-<process id>` for it. Never in normal use; the user's own windows never open it.
- **How**: a named pipe this Windows account alone may open; the run's secret and folder are handed to the run's windows alone in their own environment, and go from it to the window's memory at its start (S-11).
- **What it reaches**: nothing on the network.
- **Documentation**: docs/axKit/automation.md.
- **Apps**: every window, in a test run.

Calls (3):

- **axAutomate**, `src/AxAutomate.Core/Window.cs`, in `Window.Window`, by `UserPipe.Connect`: the automation channel of a window of the run, opened with the run's secret.
  Code: `_pipe = AxKit.Core.UserPipe.Connect($"axkit-auto-{process.Id}", PipeDirection.InOut, connectMs)`
- **shared by every app**, `src/AxKit.Core/UserPipe.cs`, in `UserPipe.Connect`, by `new NamedPipeClientStream`: the one place a pipe of axKit's own is connected to, on this computer and never over the network; which pipe and why is said at each call of Connect, in its own comment. Identification: the server may learn who connected, and may not act as them.
  Code: `var pipe = new NamedPipeClientStream(".", name, direction, PipeOptions.None, TokenImpersonationLevel.Identification);`
- **shared by every app**, `src/AxKit.Forms/AutomationChannel.cs`, in `AutomationChannel.Serve`, by `NamedPipeServerStreamAcl.Create`: the window's pipe of an automated test run only (AXKIT_AUTOMATION, set by tools/AxAutomate), which only this account may open, so that the test tool can drive the window; never opened in normal use (docs/axKit/automation.md).
  Code: `pipe ??= NamedPipeServerStreamAcl.Create($"axkit-auto-{Environment.ProcessId}", PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.None, 0, 0, UserPipe.Security());`

## The functions that make these calls

The script finds every call by these functions, by name, in every `.cs` file under `src` (bin and obj left out; comment lines and the P/Invoke declarations themselves skipped). A new way of reaching outside is added to the table in the script.

### HttpClient.SendAsync, network

Defined in .NET, System.Net.Http: the framework's HTTP client.

Used in 8 places:

- `src/AxChatLocal.Core/ChatRun.cs`, in `ChatRun.ModelsAsync`, for Chat servers.
- `src/AxChatLocal.Core/ChatRun.cs`, in `ChatRun.ReplyAsync`, for Chat servers.
- `src/AxChatLocal.Core/ModelDownload.cs`, in `ModelDownload.AskAsync`, for Hugging Face.
- `src/AxChatLocal.Core/RouterRun.cs`, in `RouterRun.SendAsync`, for Chat servers.
- `src/AxKit.Core/AxKitHttp.cs`, in `AxKitHttp.SendAsync`, for GitHub and Chat servers and Hugging Face.
- `src/AxKit.Core/Reports/GitHubIssues.cs`, in `GitHubIssues.CreateAsync`, for GitHub.
- `src/AxKit.Core/Reports/GitHubIssues.cs`, in `GitHubIssues.ReadBlocklistAsync`, for GitHub.
- `src/AxKit.Core/Updates/UpdateCheck.cs`, in `UpdateCheck.FetchLatestAsync`, for GitHub.

### HttpClient.GetAsync, network

Defined in .NET, System.Net.Http: the framework's HTTP client.

Used in 1 place:

- `src/AxKit.Core/Updates/Updater.cs`, in `Updater.DownloadAsync`, for GitHub.

### HttpClient.GetStringAsync, network

Defined in .NET, System.Net.Http: the framework's HTTP client.

Used in 1 place:

- `src/AxKit.Core/Updates/Updater.cs`, in `Updater.DownloadAsync`, for GitHub.

### new HttpClient, network

Defined in .NET, System.Net.Http: the framework's HTTP client.

Used in 1 place:

- `src/AxKit.Core/AxKitHttp.cs`, in `AxKitHttp.Create`, for GitHub and Chat servers and Hugging Face.

### new Socket, network

Defined in .NET, System.Net.Sockets.

Used in 1 place:

- `src/AxKit.Core/AxKitHttp.cs`, in `AxKitHttp.ForChat`, for Chat servers.

### Dns.GetHostEntry, Dns.GetHostAddresses, network

Defined in .NET, System.Net.

Used in 1 place:

- `src/AxChatLocal.Core/AddressRule.cs`, in `AddressRule.Resolve`, for Chat servers.

### Process.Start, program

Defined in .NET, System.Diagnostics: starts a program, through the Windows shell when UseShellExecute is set.

Used in 22 places:

- `src/AxAutomate.Core/Broker.cs`, in `Broker.Start`, for axKit.
- `src/AxAutomate.Core/Run.cs`, in `Run.RunCommand`, for Workflow commands.
- `src/AxChatCloud.Core/Streaming/StreamHost.cs`, in `StreamHost.Start`, for Claude Code.
- `src/AxChatLocal.Core/FirewallRule.cs`, in `FirewallRule.Add`, for Windows Firewall.
- `src/AxChatLocal.Core/ServerProcess.cs`, in `ServerProcess.Start`, for llama-server.
- `src/AxFile/FileForm.Operations.cs`, in `FileForm.ShowFolderInExplorer`, for Windows.
- `src/AxFile/FileForm.Operations.cs`, in `FileForm.OpenWithWindows`, for Windows.
- `src/AxFile/FileForm.Programs.cs`, in `FileForm.RunProgram`, for User programs.
- `src/AxKit.Core/SignInStart.cs`, in `SignInStart.OpenWindowsStartupSettings`, for Windows.
- `src/AxKit.Core/Updates/Updater.cs`, in `Updater.InstallInPlaceAsync`, for Windows.
- `src/AxKit.Core/Updates/Updater.cs`, in `Updater.StartInstalled`, for axKit.
- `src/AxKit.Forms/AxKitForm.cs`, in `AxKitForm.OpenUrl`, for Windows.
- `src/AxKit.Forms/AxKitForm.cs`, in `AxKitForm.OpenInExplorer`, for Windows.
- `src/AxKit.Forms/AxKitToolsSetup.cs`, in `AxKitToolsSetup.RunClaude`, for Claude Code.
- `src/AxKit.Forms/McpBroker.cs`, in `McpBroker.Open`, for axKit.
- `src/AxKit.Forms/ProgramInstaller.cs`, in `ProgramInstaller.RunInstallerAsync`, for Installers.
- `src/AxKit.Forms/TextEditorForm.Viewer.cs`, in `TextEditorForm.OpenInWindowsProgram`, for Windows.
- `src/AxKit.Forms/UpdateFlow.cs`, in `UpdateFlow.OpenStorePage`, for Windows.
- `src/AxKit.Forms/WindowMenu.cs`, in `WindowMenu.StartKept`, for axKit.
- `src/AxKit/Program.cs`, in `Program.StartedAsOpenWithLink`, for axKit.
- `src/AxKit/Program.cs`, in `Program.StartHidden`, for axKit.
- `src/AxStart/AppsFolder.cs`, in `AppsFolder.Start`, for User programs.

### new Process, program

Defined in .NET, System.Diagnostics: a process object, whose Start method starts the program of its start info.

Used in 2 places:

- `src/AxKit.Core/ProcessRun.cs`, in `ProcessRun.RunAsync`, for Claude Code and Git and KeePassXC and llama-server and Windows.
- `src/AxMCP.Core/StdioServer.cs`, in `StdioServer.Start`, for MCP servers.

### ProcessRun.Run, program

Defined in this repository, `src/AxKit.Core/ProcessRun.cs` (`public static ProcessResult Run(ProcessStartInfo start, IReadOnlyList<string> input, TimeSpan timeout) =>`).

Used in 1 place:

- `src/AxPass.Core/KeePassCli.cs`, in `KeePassCli.Run`, for KeePassXC.

### ProcessRun.RunAsync, program

Defined in this repository, `src/AxKit.Core/ProcessRun.cs` (`public static async Task<ProcessResult> RunAsync(ProcessStartInfo start, IReadOnlyList<string> input, TimeSpan timeout, CancellationToken cancellation = default, Action<Process>? started = null, int? most = null)`).

Used in 6 places:

- `src/AxChatCloud.Core/Pty/ClaudeLauncher.cs`, in `ClaudeLauncher.AuthAsync`, for Claude Code.
- `src/AxChatLocal.Core/ServerProcess.cs`, in `ServerProcess.HelpAsync`, for llama-server.
- `src/AxGit.Core/GitRunner.cs`, in `GitRunner.RunAsync`, for Git.
- `src/AxKit.Core/Ai/AiRequest.cs`, in `AiRequest.AskAsync`, for Claude Code.
- `src/AxPreview.Core/PictureText.cs`, in `PictureText.RecognizeAsync`, for Windows.
- `src/AxTask/TaskForm.Actions.cs`, in `TaskForm.RunNow`, for List actions.

### PtyHost.Start, program

Defined in this repository, `src/AxKit.Core/Pty/PtyHost.cs` (`public static PtyHost Start(PtyOptions options, Action<byte[]> dataReceived, Action<int> exited)`).

Used in 1 place:

- `src/AxKit.Forms/ConsoleForm.Process.cs`, in `ConsoleForm.StartProcess`, for Shells.

### CreateProcess (Windows), program

Defined in Windows' `kernel32.dll`, declared for axKit in `src/AxAutomate.Core/Native.cs` (`public static extern bool CreateProcessW(string? application, StringBuilder commandLine, nint processAttributes, nint threadAttributes,`).

Used in 2 places:

- `src/AxAutomate.Core/Window.cs`, in `Window.Create`, for axKit.
- `src/AxKit.Core/Pty/PtyHost.cs`, in `PtyHost.Start`, for Shells.

### ShellExecuteEx (Windows), program

Defined in Windows' `shell32.dll`, declared for axKit in `src/AxFile/Shell.cs` (`private static extern bool ShellExecuteExW(ref ShellExecuteInfo info);`).

Used in 1 place:

- `src/AxFile/Shell.cs`, in `Shell.Properties`, for Windows.

### IContextMenu.InvokeCommand (Windows), program

Defined in the Windows shell's COM interface IContextMenu, as a method of it, declared for axKit in `src/AxFile/Shell.cs` (`int InvokeCommand(ref InvokeInfo info);`).

Used in 2 places:

- `src/AxFile/Shell.cs`, in `Shell.ShowMenu`, for Windows.
- `src/AxFile/Shell.cs`, in `Shell.Invoke`, for Windows.

### SHOpenWithDialog (Windows), program

Defined in Windows' `shell32.dll`, declared for axKit in `src/AxKit.Forms/WindowsOpenWith.cs` (`private static extern int SHOpenWithDialog(nint owner, in OpenAsInfo info);`).

Used in 1 place:

- `src/AxKit.Forms/WindowsOpenWith.cs`, in `WindowsOpenWith.Show`, for Windows.

### StartService (Windows), program

Defined in Windows' `advapi32.dll`, declared for axKit in `src/AxProcess.Core/ServiceManager.cs` (`private static extern bool StartService(IntPtr service, uint arguments, string[]? vectors);`).

Used in 1 place:

- `src/AxProcess.Core/ServiceManager.cs`, in `ServiceManager.Start`, for Windows.

### new NamedPipeClientStream, pipe

Defined in .NET, System.IO.Pipes: connects to a named pipe on this computer.

Used in 1 place:

- `src/AxKit.Core/UserPipe.cs`, in `UserPipe.Connect`, for axKit Tools and Claude Code questions and Test automation.

### UserPipe.Connect, pipe

Defined in this repository, `src/AxKit.Core/UserPipe.cs` (`public static NamedPipeClientStream? Connect(string name, PipeDirection direction, int timeoutMs, SecurityIdentifier owner)`).

Used in 3 places:

- `src/AxAutomate.Core/Window.cs`, in `Window.Window`, for Test automation.
- `src/AxChatCloud.Core/Streaming/AskRelay.cs`, in `AskRelay.Connect`, for Claude Code questions.
- `src/AxKit.Forms/McpBroker.cs`, in `McpBroker.Exchange`, for axKit Tools.

### NamedPipeServerStreamAcl.Create, pipe

Defined in .NET, System.IO.Pipes: opens a named pipe on this computer with an access list.

Used in 3 places:

- `src/AxChatCloud.Core/Streaming/AskChannel.cs`, in `AskChannel.Open`, for Claude Code questions.
- `src/AxKit.Forms/AutomationChannel.cs`, in `AutomationChannel.Serve`, for Test automation.
- `src/AxKit.Forms/McpChannel.cs`, in `McpChannel.Serve`, for axKit Tools.

### Console.OpenStandardInput, pipe

Defined in .NET, System: the standard input, which the process that started this one writes to.

Used in 2 places:

- `src/AxChatCloud.Core/Streaming/AskRelay.cs`, in `AskRelay.Run`, for Claude Code questions.
- `src/AxKit.Forms/McpBroker.cs`, in `McpBroker.Run`, for axKit Tools.

Watched for and not used today: HttpClient.GetStreamAsync (network); HttpClient.GetByteArrayAsync (network); HttpClient.PostAsync (network); WebRequest.Create (network); new WebClient (network); new TcpClient (network); new TcpListener (network); new UdpClient (network); new HttpListener (network).
