<#
.SYNOPSIS
Writes docs\axKit\outside-calls.md, the page of everything axKit reaches outside its own process: the network
requests, the programs started and the pipes opened, by what is reached, with every call's place and purpose; or
checks that the page is current (-Check).

.DESCRIPTION
Scans every .cs file under src (bin and obj left out) for the functions that reach outside the process, the table
$functions below: the framework's HTTP client, the process starts of .NET and of Windows, the pipes. Each call carries
a comment in the code, on the line above it or at its end, that starts

    // Outside call, <kind>, <what is reached>: <what the call does for the user and why>

with <kind> one of network, program or pipe, and <what is reached> one or more keys of the table $targets below
(several separated by ", ": a shared piece that starts Claude Code and the shells names both); more comment lines
directly under it continue the text. The page lists, for each target, what it is, where it is (the program file or
the endpoint), how axKit reaches it, what it may reach in turn, and its documentation, then every call under it with
its app and file, the function it stands in (no line number: with one, an edit above a call makes the page stale; measured 2026-11-13: CI failed so four times in three days), the function it calls and its purpose. A second section gives the
functions themselves: where each is defined (.NET, Windows and its P/Invoke declaration, or the file and line in this
repository) and every place it is used, and what is watched for and not used.

A call without that comment, with the wrong kind or with an unknown target is an error: the script says where and
exits with 1. A new way of reaching outside (a new API) is added to $functions; a new program or service to $targets,
and with the apps that reach it and when to docs\axKit\data-flows.json (DataFlowsTests, tools\data-flows.ps1).

What the script stands on and is not there is said in one line each, never passed over unsaid. Without a list of the
apps (tools\apps.ps1) a call is named by its project. When no file of src declares AxKit.Core/ToolDoor, the class every
call asks first, a call that asks no door fails as ever, with a message that the door is not there; only while the
table $doorRests has a row for the door, which says the step that brings it back, such calls are counted and said, not
refused. With no .cs file under src there is nothing to look at: the script says so, writes nothing and exits with 1.

-Check writes nothing and exits with 1 when a call has no comment or the page on disk is not what the sources give;
then run the script without -Check and commit the page. build.yml runs the check on every push; release.ps1 runs the
script without -Check before the tests and commits the page with the release (docs/axKit/SPEC.md B-17).

.ROLE
  Group: pages
  For: scripts
  Example: .\tools\outside-calls.ps1 -Check
#>
[CmdletBinding()]
param([switch]$Check)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $root 'tools\ordinal.ps1')
$sourceRoot = Join-Path $root 'src'
$documentPath = Join-Path $root 'docs\axKit\outside-calls.md'

# What axKit reaches, in the order the page lists it. Each has the key the comments name, its kind, and its lines, each
# a label and a plain-language text; every address in them is where a reader checks the facts.
$targets = @(
    @{ Key = 'GitHub'; Kind = 'network'; Lines = @(
        @('What', 'GitHub, where this repository, its releases, the private reports repository `KyleKeane/AxKit-reports` and the public block list `KyleKeane/AxKit-blocklist` live. Two of the four places axKit''s own code reaches over the network: the updater and the report sender (docs/axKit/reports.md); the other two are axChatLocal''s, below: its chat server and its download of the model from Hugging Face.'),
        @('Where', 'The updater: `GET https://api.github.com/repos/KyleKeane/AxKit/releases/latest` (the latest release as JSON) and `GET https://github.com/KyleKeane/AxKit/releases/download/<tag>/<file>` (the release''s zip and its `.sig`, asked for at that one address only; GitHub sends the request on to its file host, which axKit follows). The reports, two addresses: `GET https://raw.githubusercontent.com/KyleKeane/AxKit-blocklist/main/blocklist.json` (the block list, a file of a public repository that holds only random install ids and versions; read without a token, nothing of the user''s sent but the request, at most once a day) and `POST https://api.github.com/repos/KyleKeane/AxKit-reports/issues` (a report as an issue of that private repository, with a token of the maintainer''s own GitHub account that GitHub limits to that repository''s issues).'),
        @('How', '.NET''s HttpClient over HTTPS with the headers `User-Agent: AxKit/<version>` and `Accept: application/vnd.github+json`; the request carries the version and, as every web request does, the network address, nothing else about the user. A download is installed only when the release key''s ECDSA P-256 signature of the file checks and, when GitHub gives a SHA-256 digest of the file, the file''s matches it (AX-3.4). A report is encrypted on the user''s computer before the request is made, for a key only the maintainer has (a fresh AES-256-GCM key per report, wrapped with RSA 3072 OAEP-SHA256; reports.md RP-6.1a): the issue holds what the user read and edited in the report notice as encrypted text and, in the clear, the install''s random reporter id, axKit''s version and the report''s kind, never a name or an account (reports.md RP-4, RP-6.3); the reporter token ships in the release build and can reach that repository''s issues alone, to read them as well as to post (RP-6.2).'),
        @('When', 'the update check as a window starts (Options, Check for updates at start, a setting that can be off) or on Help, Check for updates; the two downloads when the user chooses Update. A report when the user sends one (F4, then Send or Ctrl+Enter), the unsent ones with it and when Your reports opens; never at a window''s start (RP-6.7).'),
        @('Documentation', 'https://docs.github.com/en/rest/releases/releases#get-the-latest-release; https://docs.github.com/en/rest/issues/issues;GitHub''s privacy statement, https://docs.github.com/site-policy/privacy-policies/github-general-privacy-statement.'),
        @('Apps', 'every window (the updater and the report).')) }
    @{ Key = 'Chat servers'; Kind = 'network'; Lines = @(
        @('What', 'the chat server the user names on a connection''s page in axChatLocal, on this computer or the local network alone: llama.cpp''s `llama-server` on this computer (`http://127.0.0.1:9931` at first, its default port in build b12810), or any server of the OpenAI-compatible chat API at a local address the user types. One of the four places axKit''s own code reaches over the network (docs/axChatLocal/SPEC.md CH-7); axChatLocal''s other is its download of the model, Hugging Face below.'),
        @('Where', '`GET <address>/v1/models` (the server''s models, on a page''s Connect, at the opening of a saved connection and on Session, Choose the model, within ten seconds) and `POST <address>/v1/chat/completions` (the conversation of that window so far, `stream: true`, on each message the user sends); of llama.cpp''s router, on Session, Models alone, `GET <address>/models`, `POST <address>/models/load` and `POST <address>/models/unload` with the model''s name, never `POST /models` or `DELETE /models`; of the server axChatLocal started on 127.0.0.1, `GET /health` every half second until it answers, then once `GET /v1/models` without the key, which it must refuse before its key is sent to it. At the address the user typed or of the server axChatLocal started, and no other, and only when that address is this computer or the local network: 127.0.0.0/8, ::1, localhost, 10.0.0.0/8, 172.16.0.0/12, 192.168.0.0/16, 169.254.0.0/16, fc00::/7 and 100.64.0.0/10 (the carrier range, which Tailscale uses); a name is asked of Windows'' resolver as each connection is made, and is taken only while every address it resolves to is in those ranges; every other address is refused before anything is sent. Plain `http://` only when every address of the host is this computer''s loopback (127.0.0.0/8, ::1, localhost); a server on the network over `https://` alone, and plain http to it refused before anything is sent (CH-7.2).'),
        @('How', '.NET''s HttpClient through `AxKitHttp.ForChat`, one client a window, never through a proxy, following no redirect and keeping no cookie, each connection made by axKit''s own code only to the addresses the rule takes for the host and the request''s scheme at that moment; an https certificate taken only when Windows verifies it, and for that verdict Windows fetches nothing from an address the certificate names: a missing issuer''s certificate is not downloaded and revocation is not asked, and a root certificate this computer does not have yet is not fetched either; the headers `User-Agent: AxKit/<version>` and, when the user gave one, `Authorization: Bearer <key>`; the reply read as Server-Sent Events as it is written, stopped by closing the connection. The key is kept with DPAPI for the Windows account alone, never in a settings file or the log (CH-7.3).'),
        @('When', 'only when the user presses Connect on a connection''s page, opens a saved connection (at the start, the one used last, CH-1.3, or from Session, Saved connections), chooses a command of the Session menu that asks the server, or sends a message; nothing while the window is idle but the watch of a load the user asked for (CH-7.1).'),
        @('What it reaches', 'a server on this computer or the local network and nothing beyond: the words stay on the computers the user runs. What such a server does with them is its own. axChatLocal runs nothing a reply holds and no tool a model asks for (CH-6, CH-D6).'),
        @('Documentation', 'https://github.com/ggml-org/llama.cpp/tree/master/tools/server; docs/axChatLocal/SPEC.md; docs/axChatLocal/local-system.md.'),
        @('Apps', 'axChatLocal, access layer for language model servers.')) }
    @{ Key = 'Hugging Face'; Kind = 'network'; Lines = @(
        @('What', 'Hugging Face, where Mistral AI publishes its model Ministral 3 3B: one file of one commit of its repository `mistralai/Ministral-3-3B-Instruct-2512-GGUF`, which axChatLocal downloads into the model folder of its page of llama.cpp when the user presses Download the model and says yes. One of the four places axKit''s own code reaches over the network, and the one that is neither GitHub nor a server the user named (docs/axChatLocal/SPEC.md CH-10.4a).'),
        @('Where', '`GET https://huggingface.co/mistralai/Ministral-3-3B-Instruct-2512-GGUF/resolve/eb599d408350ea2bb60452cb86be7c7b2fc28227/Ministral-3-3B-Instruct-2512-Q4_K_M.gguf`, which answers with a redirect to Hugging Face''s download host (under `hf.co`, the host differs by day and place) and its signed address; that address is asked in turn. A redirect is followed by hand, five at most, only to an `https` address on the default port without user information whose host is `huggingface.co`, `hf.co` or a name under one of them; any other ends the download.'),
        @('How', '.NET''s HttpClient through `AxKitHttp.ForModelDownload` over HTTPS, its certificate Windows'' own to verify: no automatic redirect, no cookie, no credentials, no proxy and no environment variable read for one; the one header `User-Agent: AxKit/<version>`, and `Range: bytes=<n>-` when it goes on from the `<n>` bytes that came before. The file is written as `<file>.partial` beside where it goes, never more than its pinned length (2,147,023,008 bytes); it takes its name only when its length and its SHA-256 over the whole file on the disk are the ones written into axKit, and never over a file; one that does not match is deleted.'),
        @('When', 'only when the user presses Download the model on the page of llama.cpp and says yes to its question, asked every time; never at a window''s start, never through axKit Tools. Cancel stops it at once and keeps what came; 60 seconds without a byte end it the same way.'),
        @('What it reaches', 'Hugging Face''s servers, which see the request and, as every web request does, the network address; nothing of the user''s is sent. The model then runs in llama.cpp''s server on this computer alone (llama-server, below).'),
        @('Documentation', 'https://huggingface.co/mistralai/Ministral-3-3B-Instruct-2512-GGUF; https://huggingface.co/docs/hub/models-downloading; Hugging Face''s privacy policy, https://huggingface.co/privacy.'),
        @('Apps', 'axChatLocal, access layer for language model servers.')) }
    @{ Key = 'Claude Code'; Kind = 'program'; Lines = @(
        @('What', 'Claude Code, Anthropic''s command-line program, which the user installs: `claude.exe` of its native installer (`%USERPROFILE%\.local\bin`) or npm''s `claude.cmd`, found on the PATH or in those folders, or where the user pointed axChatCloud.'),
        @('How', 'for a session, `claude -p --input-format stream-json --output-format stream-json --verbose` over pipes (StreamHost): what it prints is read and the user''s messages and the window''s requests are written to it; with `--permission-prompt-tool stdio` it asks its questions (a tool call that needs the user''s word, Claude''s own questions) on that same output, and the user''s answer goes back on its input. For `claude mcp add` and `claude mcp remove`, a process without a window whose output is read. For its sign-in (docs/axChatCloud/stream-mode.md SM-6.2), `claude auth status` before a start of the stream and after an error that names `/login` or an early end, and `claude auth login`, which opens the browser, when the user chooses Sign in: a process without a window whose exit code alone is used; nothing it prints (it names the account) is shown, logged or kept. For AI help (`docs/axKit/ai-help.md`), `claude -p --output-format json --permission-mode dontAsk --setting-sources user,project --strict-mcp-config --settings <a file of axKit''s that turns the hooks off>` once per question, the prompt on its standard input, the folders the user allowed as `--add-dir`, a follow-up with `--resume`; its don''t-ask mode with no tool allowed ahead, so it reads only in Claude''s working folder and the allowed folders, changes no file and runs no command, and it loads no server and runs no hook of its working folder, nor the working folder''s local settings, where a lasting yes would widen it.'),
        @('What it reaches', 'Anthropic''s service with the user''s account, and whatever else Claude Code does from a terminal, its own update check included, under Anthropic''s terms; axKit neither sees nor changes that traffic.'),
        @('Documentation', 'https://code.claude.com/docs/en/cli-reference and https://code.claude.com/docs/en/setup; Anthropic''s privacy policy, https://www.anthropic.com/legal/privacy.'),
        @('Apps', 'axChatCloud, access layer for Claude Code; Add axKit to Claude Code (axKit menu, axKit Tools) in every window; AI help in every window (Shift+F1, the axKit menu, Claude); axHelp, access layer for Claude Code, through axChatCloud: at the user''s key, and, only when the user turned on Keep the conversation ready in the background (off at first) and has agreed to Claude Code, hidden as axHelp starts in the background at sign-in (docs/axHelp/SPEC.md HE-2.7).')) }
    @{ Key = 'Shells'; Kind = 'program'; Lines = @(
        @('What', 'the user''s shell for axTerminal: Windows PowerShell (`powershell.exe`) and Command Prompt (`cmd.exe`), Windows'' own by their full paths; Git Bash (`Git\bin\bash.exe` of Git for Windows, never a bash.exe on the PATH); PowerShell 7 (`pwsh.exe` in `PowerShell\7` under Program Files first, then in the folders of the PATH that are on a drive of this computer).'),
        @('How', 'in a ConPTY pseudo console (PtyHost), as a terminal runs it, with axTerminal''s prompt marks handed in on the command line for the two PowerShells (`-EncodedCommand`) and through the environment for Command Prompt and Git Bash; a custom shell and a shell of the user''s own get none.'),
        @('What it reaches', 'whatever the commands the user types reach, with the user''s rights.'),
        @('Documentation', 'https://learn.microsoft.com/windows/console/pseudoconsoles; docs/axTerminal/SPEC.md.'),
        @('Apps', 'axTerminal, access layer for your shell.')) }
    @{ Key = 'KeePassXC'; Kind = 'program'; Lines = @(
        @('What', 'KeePassXC''s command-line tool, `keepassxc-cli.exe`, from the user''s installation of KeePassXC, found in its folder or on the PATH.'),
        @('How', 'one process per command with the database''s path, the master password on its standard input, both outputs read under a time limit.'),
        @('What it reaches', 'nothing on the network: the tool has no network feature; it reads and writes the database file.'),
        @('Documentation', 'https://keepassxc.org/docs/KeePassXC_UserGuide#_command_line_tool; docs/axPass/kdbx-notes.md.'),
        @('Apps', 'axPass, access layer for KeePassXC.')) }
    @{ Key = 'llama-server'; Kind = 'program'; Lines = @(
        @('What', 'llama.cpp''s server, `llama-server.exe`, from the user''s own installation of a build of llama.cpp (the ggml-org project, MIT), by hand or with Install llama.cpp now (Installers, below); its path and the folder of model files are the user''s choices on the page of a llama.cpp connection in axChatLocal (Session, A new connection or Change a saved connection). Tested with build b12810.'),
        @('How', 'first `llama-server.exe --help` without a window, its output read under 15 seconds to check that the build knows every option axChatLocal passes and takes its key from `LLAMA_API_KEY`; then the server as a child process without a window, its working folder the program''s own, in a Windows job that ends it and its model processes with axChatLocal (no job, no start), with exactly `--host 127.0.0.1 --port <a free port> --cors-origins localhost --no-ui --offline --models-dir <the model folder> --models-preset <axChatLocal''s preset> --models-max <1 to 16>`, the arguments handed over one by one, never a download, tunnel, tool, agent or MCP option and never the key on its command line, and an environment of a fixed list of Windows'' names alone (`SystemRoot`, `PATH`, `TEMP` and their kin) and the key: a new random one for each start, in `LLAMA_API_KEY`, which the router hands to its model processes, kept in axChatLocal''s memory alone (docs/axChatLocal/SPEC.md CH-10, docs/axChatLocal/local-system.md section 4). Its output is not read. Once its health answers, axChatLocal checks by Windows'' table of listening ports that its port listens on this computer alone, and stops it if not (CH-10.1).'),
        @('What it reaches', 'nothing on the network by these options: it and its model processes listen on 127.0.0.1 alone, each with the key, and `--offline` keeps them from downloading; axKit never asks its router for `POST /models` or `DELETE /models`, which download or remove. What holds the program itself to that is Windows Firewall: axChatLocal offers an outbound block rule for it, adds it at the user''s Add the rule now (Windows Firewall, below) or shows its command, and says whether one is there (Session, Block the server''s traffic and Safety, CH-10.6). axChatLocal''s requests to it are those of Chat servers, above.'),
        @('Documentation', 'https://github.com/ggml-org/llama.cpp/tree/master/tools/server; docs/axChatLocal/local-system.md and its sources file.'),
        @('Apps', 'axChatLocal, access layer for language model servers: Session, Start the server, and the start on the kept connection "llama.cpp server, started by axChatLocal".')) }
    @{ Key = 'Windows Firewall'; Kind = 'program'; Lines = @(
        @('What', 'Windows PowerShell 5.1, Windows'' own `powershell.exe` by its full path under the system folder (`System32\WindowsPowerShell\v1.0`, never a powershell found on the PATH, never PowerShell 7), started with administrator rights to add one Windows Firewall rule: `New-NetFirewallRule -DisplayName "axKit: axChatLocal''s server" -Direction Outbound -Action Block -Program ''<the server program>'' -RemoteAddress 0.0.0.0-127.0.0.0,127.0.0.2-255.255.255.255,::2-ffff:ffff:ffff:ffff:ffff:ffff:ffff:ffff`, the outbound block of llama.cpp''s server program to anything but this computer''s loopback (docs/axChatLocal/SPEC.md CH-10.6).'),
        @('How', 'through the Windows shell with the verb `runas`, so that Windows asks the user for administrator rights first as its own settings have it (on its secure desktop where they say so; nothing is asked where User Account Control is off or axKit already runs as administrator); in the system folder; its window hidden; `-NoProfile -NonInteractive -EncodedCommand <UTF-16LE in Base64>`, so the path passes through no command line''s quoting; the encoded command sets the module path to Windows'' own modules folder alone before the rule''s command, so that New-NetFirewallRule is never found in a module folder a program running as the user can write to. A no to Windows'' question starts nothing and is said. Its end is waited for up to 60 seconds; it is in no job (a process with more rights joins none of the window''s) and runs one command and ends. What it did is read afterwards from Windows'' rules in the registry, never from its exit code. Refused before any start, by the start''s own code, in any window of a test run, live or not, and for a path that is not `llama-server.exe` there on a drive of this computer; never through axKit Tools.'),
        @('When', 'only when the user chooses Add the rule now: the first answer of Session, Block the server''s traffic, or of the question asked once after Install llama.cpp now installed the server; never unasked, never at installation, and nothing when the rule is there already. No rule is ever removed or changed.'),
        @('What it reaches', 'nothing on the network: Windows Firewall''s rules on this computer, with administrator rights, for that one command. The rule is the whole computer''s, kept by Windows with the program''s whole path, readable by every account.'),
        @('Documentation', 'https://learn.microsoft.com/powershell/module/netsecurity/new-netfirewallrule; https://learn.microsoft.com/windows/win32/shell/launch (the verb runas); docs/axChatLocal/SPEC.md CH-10.6.'),
        @('Apps', 'axChatLocal, access layer for language model servers.')) }
    @{ Key = 'MCP servers'; Kind = 'program'; Lines = @(
        @('What', 'the MCP server the user starts in axMCP: a program defined in Claude Code''s configuration (`%USERPROFILE%\.claude.json`, a folder''s `.mcp.json`, read and never written) or in axMCP''s own list, by the command line that definition gives.'),
        @('How', 'a child process without a window, the Model Context Protocol''s JSON-RPC one line per message on its standard input and output, its standard error kept in the window''s memory for the server''s details (the log holds each line''s length alone), the environment variables of its definition added; stopped by closing its input, then ending its process tree after two seconds.'),
        @('What it reaches', 'whatever the server''s maker built it to reach, on this computer and on any network, with the user''s rights, after the user''s consent for that server (AX-11.4). Remote servers (http, sse) are listed and never started by this version (docs/axMCP/SPEC.md MP-D2).'),
        @('Documentation', 'https://modelcontextprotocol.io/specification; https://code.claude.com/docs/en/mcp; docs/axMCP/SPEC.md.'),
        @('Apps', 'axMCP, access layer for MCP servers.')) }
    @{ Key = 'Installers'; Kind = 'program'; Lines = @(
        @('What', 'the installers of Install it now (AX-2.9), run only when the user chooses to install a program an app needs and Windows lacks: Windows'' own winget (`%LOCALAPPDATA%\Microsoft\WindowsApps\winget.exe`, never one on the PATH) for Git (`Git.Git`), KeePassXC (`KeePassXCTeam.KeePassXC`), PowerShell 7 (`Microsoft.PowerShell`) and llama.cpp (`ggml.llamacpp`, from axChatLocal''s page of llama.cpp, Install llama.cpp now); Windows PowerShell running Anthropic''s installer script for Claude Code.'),
        @('How', '`winget install --id <id> --exact --source winget --silent --accept-package-agreements --accept-source-agreements --disable-interactivity`, without a window, its output read; `powershell.exe` running `irm https://claude.ai/install.ps1 | iex`.'),
        @('What it reaches', 'winget''s own source and the maker''s download server for the installer (for llama.cpp, the maker''s release on GitHub, and Microsoft''s Visual C++ runtime when it is missing); `claude.ai` for Claude Code''s installer. The installer then runs under its maker''s terms; one that needs administrator rights asks Windows, and Windows asks the user.'),
        @('Documentation', 'https://learn.microsoft.com/windows/package-manager/winget/install; https://code.claude.com/docs/en/setup.'),
        @('Apps', 'the access layer whose program is missing; axTerminal for PowerShell 7 and Git Bash; axChatLocal for llama.cpp.')) }
    @{ Key = 'Windows'; Kind = 'program'; Lines = @(
        @('What', 'Windows itself: the shell (File Explorer''s parts) and Windows'' own programs by their full paths.'),
        @('How', 'ShellExecute with a file (the shell opens it with the program Windows has for it, or shows its Open with dialog), a web address (the default browser) or the verb `properties`; the shell''s context menu interface IContextMenu for the Windows menu and the shell''s own commands; the Open with dialog `SHOpenWithDialog`; `explorer.exe` for File Explorer; `ms-windows-store:` for axKit''s page in the Microsoft Store app and `ms-settings:` for Windows'' Startup apps page in the Settings app (the Store''s copy, AX-13); `powershell.exe` for the installer''s `install.ps1` and for axRead''s own script that asks Windows'' text reader (`Windows.Media.Ocr`) for the text in a picture (docs/axRead/SPEC.md AP-D11); the Service Control Manager to start a service.'),
        @('What it reaches', 'nothing on the network by itself; the browser, the program Windows picks for a file, a shell extension or a service then act on their own.'),
        @('Documentation', 'https://learn.microsoft.com/windows/win32/shell/launch; https://learn.microsoft.com/windows/win32/api/shobjidl_core/nn-shobjidl_core-icontextmenu; https://learn.microsoft.com/windows/win32/services/starting-a-service.'),
        @('Apps', 'every window (links, Show in File Explorer, updates); axFile; axRead; axProcess.')) }
    @{ Key = 'User programs'; Kind = 'program'; Lines = @(
        @('What', 'programs the user chose: one added to axFile''s Open with list, by the path the user gave (a script runs through Windows PowerShell); one picked in axOpen, by its name in the shell''s Applications folder or its target file.'),
        @('How', 'started through the shell with the selected entries'' paths as arguments (axFile), or as the Start menu starts it, as administrator when the user asks (axOpen).'),
        @('What it reaches', 'whatever the program does, with the user''s rights.'),
        @('Documentation', 'docs/axFile/SPEC.md (Open with); docs/axOpen/SPEC.md.'),
        @('Apps', 'axFile; axOpen.')) }
    @{ Key = 'List actions'; Kind = 'program'; Lines = @(
        @('What', 'a program that an action of an axList list names: the action is written in the list''s configuration, `list.json`, by the user, by another program or by an AI, and axKit checks nothing of it.'),
        @('How', 'without a window, run to its end under a time limit, in a job that ends with the axList window. The program is fixed in the file and found on the search path or by its full path, never in the list''s own folder and never off this computer; what the selected item holds reaches it only as single arguments or as its input, never as a command line. Asked about before its first run on this computer and after every change of the action, with the program and every argument written out; Cancel is the default answer.'),
        @('What it reaches', 'whatever the program does, with the user''s rights; axKit does not know it, and the question says so. axList''s own code makes no network request.'),
        @('Documentation', 'docs/axList/forms-framework.md sections 3, 4 and 7; docs/axList/SPEC.md TK-7a.'),
        @('Apps', 'axList.')) }
    @{ Key = 'axKit'; Kind = 'program'; Lines = @(
        @('What', 'axKit itself, this very program file: a new window of an app, the restart under its own name when started through an Open with hard link, the restart after an update, a window an AI assistant asked for through axKit Tools, the windows and the server of axKit Tools of a workflow''s run (axWorkflow, on the run''s own desktop).'),
        @('How', 'a new process of this program file (or the installed `AxKit.exe` after an update) with the app''s verb and path; a test run''s variables go only to a window of the run (security rule SR-35).'),
        @('What it reaches', 'nothing new: the same program.'),
        @('Documentation', 'docs/axKit/SPEC.md AX-1, AX-2.3, AX-3, AX-9.'),
        @('Apps', 'every window.')) }
    @{ Key = 'axKit Tools'; Kind = 'pipe'; Lines = @(
        @('What', 'an AI assistant, Claude Code as an MCP client, which starts `AxKit.exe mcp` as its server; it is answered once the user has opened axKit Tools to an app (axKit menu, axKit Tools), as any program of this Windows account then is.'),
        @('How', 'MCP''s JSON-RPC, one line per message, on the server process''s standard input and output; the server asks the open windows over their named pipes (`AxKit-mcp-<user>-<random>`, this Windows account only, one request and one answer a connection); every call is written to `mcp-audit.log` with its arguments hashed.'),
        @('What it reaches', 'nothing on the network: pipes on this computer. What the AI assistant does with what it read is under its own terms. A window of axPass, axClipboard or axChatLocal is read only after the user opened that window to axKit Tools in it, and no tool opens one of these apps; an app that runs a program (every access layer) is started only after the user said yes in a window (MC-6.5a).'),
        @('Documentation', 'https://modelcontextprotocol.io/specification; docs/axKit/mcp.md.'),
        @('Apps', 'every window.')) }
    @{ Key = 'Workflow commands'; Kind = 'program'; Lines = @(
        @('What', 'the command line of a workflow''s `run` step (a test''s `git init`, `findstr`, `copy`), through Windows'' own `cmd.exe`, when a workflow runs: in axWorkflow''s window (F5) or with tools/AxAutomate.'),
        @('How', '`cmd.exe /d /s /c "<command line>"` without a window, in the run''s own folder, both outputs read, waited for up to 60 seconds and ended with its process tree after that.'),
        @('What it reaches', 'whatever the command reaches, with the user''s rights; the workflows of `tests/scripts` make and read files in the run''s folder.'),
        @('Documentation', 'docs/axWorkflow/SPEC.md AU-3.3, AU-4.4; docs/axKit/automation.md.'),
        @('Apps', 'axWorkflow; tools/AxAutomate.')) }
    @{ Key = 'Test automation'; Kind = 'pipe'; Lines = @(
        @('What', 'the automation channel of a window of a workflow''s run, in a run only: axWorkflow''s window (F5) or tools/AxAutomate, the bundle''s own test driver, starts the run''s windows on a desktop of the run''s own with the run''s secret (`AXKIT_AUTOMATION`), and each opens the pipe `axkit-auto-<process id>` for it. Never in normal use; the user''s own windows never open it.'),
        @('How', 'a named pipe this Windows account alone may open; the run''s secret and folder are handed to the run''s windows alone in their own environment, and go from it to the window''s memory at its start (security rule SR-35).'),
        @('What it reaches', 'nothing on the network.'),
        @('Documentation', 'docs/axKit/automation.md.'),
        @('Apps', 'every window, in a test run.')) }
)

# Name: as the page names the function. Kind: network, program or pipe. Pattern: a case-sensitive regular expression
# that finds a use on one line of code (comment lines and extern declarations are skipped). Defined: a sentence for a
# function of .NET, or a hashtable with Find, a regular expression for its declaration line in src (a function of this
# repository, or a Windows function declared for P/Invoke, whose DllImport attribute above names the DLL), and an
# optional Note that opens the sentence.
$http = '.NET, System.Net.Http: the framework''s HTTP client'
$sockets = '.NET, System.Net.Sockets'
$functions = @(
    @{ Name = 'HttpClient.SendAsync';                   Kind = 'network'; Pattern = '\.SendAsync\(';                 Defined = $http }
    @{ Name = 'HttpClient.GetAsync';                    Kind = 'network'; Pattern = '\.GetAsync\(';                  Defined = $http }
    @{ Name = 'HttpClient.GetStringAsync';              Kind = 'network'; Pattern = '\.GetStringAsync\(';            Defined = $http }
    @{ Name = 'HttpClient.GetStreamAsync';              Kind = 'network'; Pattern = '\.GetStreamAsync\(';            Defined = $http }
    @{ Name = 'HttpClient.GetByteArrayAsync';           Kind = 'network'; Pattern = '\.GetByteArrayAsync\(';         Defined = $http }
    @{ Name = 'HttpClient.PostAsync';                   Kind = 'network'; Pattern = '\.PostAsync\(';                 Defined = $http }
    @{ Name = 'new HttpClient';                         Kind = 'network'; Pattern = 'new HttpClient\b';              Defined = $http }
    @{ Name = 'WebRequest.Create';                      Kind = 'network'; Pattern = 'WebRequest\.Create\w*\(';       Defined = '.NET, System.Net: the older request classes' }
    @{ Name = 'new WebClient';                          Kind = 'network'; Pattern = 'new WebClient\b';               Defined = '.NET, System.Net: the older request classes' }
    @{ Name = 'new Socket';                             Kind = 'network'; Pattern = 'new Socket\(';                  Defined = $sockets }
    @{ Name = 'new TcpClient';                          Kind = 'network'; Pattern = 'new TcpClient\b';               Defined = $sockets }
    @{ Name = 'new TcpListener';                        Kind = 'network'; Pattern = 'new TcpListener\b';             Defined = $sockets }
    @{ Name = 'new UdpClient';                          Kind = 'network'; Pattern = 'new UdpClient\b';               Defined = $sockets }
    @{ Name = 'new HttpListener';                       Kind = 'network'; Pattern = 'new HttpListener\b';            Defined = '.NET, System.Net' }
    @{ Name = 'Dns.GetHostEntry, Dns.GetHostAddresses'; Kind = 'network'; Pattern = '\bDns\.GetHost\w*\(';           Defined = '.NET, System.Net' }
    @{ Name = 'Process.Start';                          Kind = 'program'; Pattern = '\bProcess\.Start\(';            Defined = '.NET, System.Diagnostics: starts a program, through the Windows shell when UseShellExecute is set' }
    # A process object made and then started through its own Start method, which the pattern above does not see: such a
    # start would otherwise be missing from the page. Found where the object is made, whatever its variable is called;
    # "new ProcessStartInfo" is another word and does not match.
    @{ Name = 'new Process';                            Kind = 'program'; Pattern = '\bnew Process\b';               Defined = '.NET, System.Diagnostics: a process object, whose Start method starts the program of its start info' }
    @{ Name = 'ProcessRun.Run';                         Kind = 'program'; Pattern = '\bProcessRun\.Run\(';           Defined = @{ Find = 'public static .*\bRun\(ProcessStartInfo' } }
    @{ Name = 'ProcessRun.RunAsync';                    Kind = 'program'; Pattern = '\bProcessRun\.RunAsync\(';      Defined = @{ Find = 'public static .*\bRunAsync\(ProcessStartInfo' } }
    @{ Name = 'PtyHost.Start';                          Kind = 'program'; Pattern = '\bPtyHost\.Start\(';            Defined = @{ Find = 'public static PtyHost Start\(' } }
    @{ Name = 'CreateProcess (Windows)';                Kind = 'program'; Pattern = '\bCreateProcess\w*\(';          Defined = @{ Find = 'extern .*\bCreateProcess\w*\(' } }
    @{ Name = 'ShellExecuteEx (Windows)';               Kind = 'program'; Pattern = '\bShellExecuteEx\w*\(';         Defined = @{ Find = 'extern .*\bShellExecuteEx\w*\(' } }
    @{ Name = 'IContextMenu.InvokeCommand (Windows)';   Kind = 'program'; Pattern = '\.InvokeCommand\(';             Defined = @{ Find = '^\s*int InvokeCommand\('; Note = 'the Windows shell''s COM interface IContextMenu, as a method of it, declared for axKit in' } }
    @{ Name = 'SHOpenWithDialog (Windows)';             Kind = 'program'; Pattern = '\bSHOpenWithDialog\(';          Defined = @{ Find = 'extern .*\bSHOpenWithDialog\(' } }
    @{ Name = 'StartService (Windows)';                 Kind = 'program'; Pattern = '\bStartService\w*\(';           Defined = @{ Find = 'extern .*\bStartService\w*\(' } }
    @{ Name = 'new NamedPipeClientStream';              Kind = 'pipe';    Pattern = 'new NamedPipeClientStream\(';   Defined = '.NET, System.IO.Pipes: connects to a named pipe on this computer' }
    # The one place a pipe of axKit's own is connected to, which gives the pipe only when this user owns it.
    @{ Name = 'UserPipe.Connect';                       Kind = 'pipe';    Pattern = '\bUserPipe\.Connect\(';         Defined = @{ Find = 'public static NamedPipeClientStream\? Connect\(string name, PipeDirection direction, int timeoutMs, SecurityIdentifier' } }
    @{ Name = 'NamedPipeServerStreamAcl.Create';        Kind = 'pipe';    Pattern = 'NamedPipeServerStreamAcl\.Create\('; Defined = '.NET, System.IO.Pipes: opens a named pipe on this computer with an access list' }
    @{ Name = 'Console.OpenStandardInput';              Kind = 'pipe';    Pattern = 'Console\.OpenStandardInput\(';  Defined = '.NET, System: the standard input, which the process that started this one writes to' }
)

$kindNames = [ordered]@{ network = 'Network'; program = 'Programs'; pipe = 'Pipes' }

# The app a source folder belongs to, for the calls' lines: every app of Dispatch.Apps by its project (tools\apps.ps1),
# and the shared projects.
. (Join-Path $root 'tools\apps.ps1')
$apps = @{}
if (Get-AxKitAppsFile $root) { foreach ($app in @(Get-AxKitApps $root)) { $apps[$app.Project] = $app.Name } }
else { Write-Host 'No list of the apps is there: each call is named by its project.' }
$apps['AxKit'] = 'shared by every app'

$marker = [regex]'//\s*Outside call, (\w+), ([^:]+):\s*(.*)$'
$plainComment = [regex]'^\s*//(?!/)'
$commentStart = [regex]'^\s*//\s?'
# $declaration and $typeDeclaration, and Get-OuterType: one file with tools\security.ps1, so that both pages name a
# place alike.
. (Join-Path $root 'tools\place-patterns.ps1')
$import = [regex]'(?:DllImport|LibraryImport)\("([^"]+)"'

$files = @(if (Test-Path -LiteralPath $sourceRoot) { Sort-Ordinal @(Get-ChildItem -Path $sourceRoot -Recurse -Filter *.cs -File |
    Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' }) { $_.FullName } })
if ($files.Count -eq 0) {
    Write-Host 'No .cs file is under src: nothing was looked at, so no outside call is held.'
    exit 1
}

function Relative([string]$path) {
    return $path.Substring($root.Length + 1).Replace('\', '/')
}

function AppOf([string]$relative) {
    $project = ($relative -split '/')[1] -replace '\.(Core|Forms)$', ''
    if ($apps.ContainsKey($project)) { return $apps[$project] }
    return $project
}

# The nearest line above that declares something, the member the call stands in, and its type: the least indented
# type declaration above it, so that a nested record declared earlier in the class does not pass for the class.
function EnclosingMember([string[]]$lines, [int]$index) {
    $member = $null
    for ($j = $index - 1; $j -ge 0 -and $null -eq $member; $j--) {
        $m = $declaration.Match($lines[$j])
        if ($m.Success) { $member = $m.Groups[1].Value }
    }
    $type = Get-OuterType $lines ($index - 1)
    if ($null -eq $member) { return $type }
    if ($null -eq $type) { return $member }
    return "$type.$member"
}

# The explanation of the call on line $index: the marker at the line's end, or the last marker in the comment block
# right above it with the block's lines after it. Null when there is none.
function Explanation([string[]]$lines, [int]$index) {
    $m = $marker.Match($lines[$index])
    if ($m.Success) {
        return @{ Kind = $m.Groups[1].Value; Targets = @($m.Groups[2].Value -split ',\s*'); Text = $m.Groups[3].Value.Trim() }
    }
    $block = New-Object System.Collections.Generic.List[string]
    for ($j = $index - 1; $j -ge 0 -and $plainComment.IsMatch($lines[$j]); $j--) {
        $block.Insert(0, $lines[$j])
    }
    for ($k = $block.Count - 1; $k -ge 0; $k--) {
        $m = $marker.Match($block[$k])
        if ($m.Success) {
            $parts = New-Object System.Collections.Generic.List[string]
            $parts.Add($m.Groups[3].Value.Trim())
            for ($l = $k + 1; $l -lt $block.Count; $l++) {
                $parts.Add($commentStart.Replace($block[$l], '', 1).Trim())
            }
            return @{ Kind = $m.Groups[1].Value; Targets = @($m.Groups[2].Value -split ',\s*'); Text = (($parts | Where-Object { $_ }) -join ' ') }
        }
    }
    return $null
}

$sources = @{}
foreach ($file in $files) {
    $sources[$file.FullName] = [IO.File]::ReadAllLines($file.FullName)
}

# Each file's text whole, so that a file in which a pattern matches nowhere is passed over at once instead of line by
# line (measured 2026-12-20: the search of every line for every function was most of the script's time). A pattern that
# matches a line matches the text too: the tables' patterns never reach across a line's end, and Find is searched with
# ^ at each line's start.
$wholeTexts = @{}
foreach ($file in $files) {
    $wholeTexts[$file.FullName] = [string]::Join("`n", $sources[$file.FullName])
}

# Where a function of this repository or of Windows is declared: the first line in src that matches Find.
function Declaration([hashtable]$defined) {
    $find = [regex]$defined.Find
    $inText = New-Object System.Text.RegularExpressions.Regex($defined.Find, [System.Text.RegularExpressions.RegexOptions]::Multiline)
    foreach ($file in $files) {
        if (-not $inText.IsMatch($wholeTexts[$file.FullName])) { continue }
        $lines = $sources[$file.FullName]
        for ($i = 0; $i -lt $lines.Count; $i++) {
            if (-not $find.IsMatch($lines[$i])) { continue }
            # The file alone, as for the calls: a line number would go stale with every edit above it.
            $place = "``$(Relative $file.FullName)``"
            $text = $lines[$i].Trim()
            if ($defined.ContainsKey('Note')) {
                return "$($defined.Note) $place (``$text``)."
            }
            if ($text -match '\bextern\b') {
                $dll = $null
                for ($j = [Math]::Max(0, $i - 4); $j -lt $i; $j++) {
                    $d = $import.Match($lines[$j])
                    if ($d.Success) { $dll = $d.Groups[1].Value }
                }
                $library = if ($dll) { "Windows' ``$dll``" } else { 'Windows' }
                return "$library, declared for axKit in $place (``$text``)."
            }
            return "this repository, $place (``$text``)."
        }
    }
    return 'not found in src: the Find pattern of tools/outside-calls.ps1 is out of date.'
}

$targetKeys = @($targets | ForEach-Object { $_.Key })
$hits = New-Object System.Collections.Generic.List[object]
$errors = New-Object System.Collections.Generic.List[string]
# Every function's pattern in one: a line or a file it does not match holds no call.
$anyFunction = New-Object System.Text.RegularExpressions.Regex((@($functions | ForEach-Object { '(?:' + $_.Pattern + ')' }) -join '|'))
foreach ($file in $files) {
    if (-not $anyFunction.IsMatch($wholeTexts[$file.FullName])) { continue }
    $lines = $sources[$file.FullName]
    $relative = Relative $file.FullName
    for ($i = 0; $i -lt $lines.Count; $i++) {
        $line = $lines[$i]
        if (-not $anyFunction.IsMatch($line)) { continue }
        if ($plainComment.IsMatch($line) -or $line -match '^\s*///' -or $line -match '\bextern\b') { continue }
        foreach ($function in $functions) {
            if (-not [regex]::IsMatch($line, $function.Pattern)) { continue }
            $explanation = Explanation $lines $i
            $code = $line.Trim()
            $where = "$relative`:$($i + 1)"
            if ($null -eq $explanation) {
                $errors.Add("$where`: $($function.Name) has no 'Outside call, $($function.Kind), <what is reached>:' comment above it or at its end: $code")
                continue
            }
            if ($explanation.Kind -cne $function.Kind) {
                $errors.Add("$where`: $($function.Name) is a $($function.Kind) call; its comment says '$($explanation.Kind)'.")
                continue
            }
            $unknown = @($explanation.Targets | Where-Object { $targetKeys -cnotcontains $_ })
            if ($unknown.Count -gt 0) {
                $errors.Add("$where`: the comment names '$($unknown -join ''', ''')', not a key of the targets table in tools/outside-calls.ps1 ($($targetKeys -join ', ')).")
                continue
            }
            $hits.Add([pscustomobject]@{
                File = $relative
                Line = $i + 1
                App = (AppOf $relative)
                Member = (EnclosingMember $lines $i)
                Function = $function
                Targets = $explanation.Targets
                Code = $code
                Text = $explanation.Text
            })
        }
    }
}

# The doors (docs/axKit/mcp.md MC-7): every program start and every network request stands in a member that asks
# AxKit.Core/ToolDoor before it, between the member's declaration and the call, so that a run through axKit Tools the
# user was not asked about starts no program and reaches no network. A pipe is no such call. The members that never
# run in such a run are judged here, each with its reason; a new call fails until it asks the door or is judged.
$doorJudged = @{
    'src/AxKit/Program.cs' = 'the process''s own start, before any window or tool'
    'src/AxWorkflow.Core/Run.cs' = 'a workflow run, started by an act command, which asks'
    'src/AxWorkflow.Core/Broker.cs' = 'a workflow run, started by an act command, which asks'
    'src/AxWorkflow.Core/Window.cs' = 'a workflow run, started by an act command, which asks'
    'src/AxKit.Forms/McpBroker.cs' = 'the broker, a process of its own outside every window''s run: it starts an app itself only past McpAccess and McpTools.AsksFirst, which send every other start to a window that asks the user (MC-6.5a)'
}
# The door at rest: a row 'ToolDoor' = '<the step that brings it back>' lets the calls that ask no door pass, counted
# and said, while no file of src declares the door; once one does, the row changes nothing. Without it they fail. A
# security rule is never let go by itself: the row is written at the maintainer's yes alone.
$doorRests = @{}
# A call through a shared piece that asks the door itself passes too: ProcessRun's runs (its RunAsync asks it).
$doorPieces = 'ToolDoor\.|ProcessRun\.Run'
function MemberStart([string[]]$lines, [int]$index) {
    for ($j = $index; $j -ge 0; $j--) {
        if ($declaration.IsMatch($lines[$j])) { return $j }
    }
    return 0
}
$doorThere = @($wholeTexts.Values | Where-Object { $_ -cmatch '(?m)^\s*(?:\w+\s+)*class\s+ToolDoor\b' }).Count -gt 0
$withoutDoor = 0
foreach ($hit in $hits) {
    if ($hit.Function.Kind -eq 'pipe' -or $doorJudged.ContainsKey($hit.File)) { continue }
    $lines = $sources[(Join-Path $root ($hit.File -replace '/', '\'))]
    $start = MemberStart $lines ($hit.Line - 1)
    # The comment stands above its call or at its end: the few lines after it are the call's.
    $end = [Math]::Min($lines.Count - 1, $hit.Line + 3)
    $body = ($lines[$start..$end] -join "`n")
    if ($body -notmatch $doorPieces) {
        if (-not $doorThere) {
            $withoutDoor++
            if (-not $doorRests['ToolDoor']) { $errors.Add("$($hit.File):$($hit.Line): a $($hit.Function.Kind) call in $($hit.Member) asks no door, and the door is not there: no file of src declares AxKit.Core/ToolDoor (docs/axKit/mcp.md MC-7). Bring it back; only at the maintainer's yes does a row of `$doorRests of tools/outside-calls.ps1 say that it rests.") }
            continue
        }
        $errors.Add("$($hit.File):$($hit.Line): a $($hit.Function.Kind) call in $($hit.Member) asks no door: call AxKit.Core/ToolDoor before it in the member (docs/axKit/mcp.md MC-7), or judge the file in `$doorJudged of tools/outside-calls.ps1 with its reason.")
    }
}

if (-not $doorThere -and $doorRests['ToolDoor']) { Write-Host "No file of src declares AxKit.Core/ToolDoor, so no call was held to it: $withoutDoor call(s) ask no door. The door rests until $($doorRests['ToolDoor'])." }

if ($errors.Count -gt 0) {
    Write-Host "Outside calls without a usable explanation (docs/axKit/outside-calls.md, tools/outside-calls.ps1):"
    $errors | ForEach-Object { Write-Host "  $_" }
    exit 1
}

$out = New-Object System.Collections.Generic.List[string]
$out.Add('# Outside calls')
$out.Add('')
$out.Add('Everything axKit reaches outside its own process: the network requests its own code makes, the programs it starts and the pipes it opens, by what is reached. For each, what it is, where it is (the program file or the endpoint), how axKit reaches it, what it may reach in turn, its documentation, and every call under it with its app and file, the function it stands in (no line number since 2026-11-13: an edit above a call made the page stale, which failed CI four times in three days), the function it calls and what the call does for the user. The second section is the functions themselves, where each is defined and where it is used, and what is watched for.')
$out.Add('')
$out.Add('`tools/outside-calls.ps1` writes this page from the sources, so it is a list, not a promise: each call in the code carries a comment that starts `Outside call, <kind>, <what is reached>:` on the line above it or at its end, and this page is their list, found by the functions of the second section. A call without that comment fails the script, which `build.yml` runs on every push (with the check that this page is current) and `release.ps1` before every release; `release.ps1` writes the page again and commits it with the release, so it is exact at every tag (bundle SPEC B-17). Do not edit this page by hand: change the comment in the code, or the tables in the script, and run it.')
$out.Add('')
$out.Add('The three kinds: **network**, a request over the network from axKit''s own code; **program**, another program started on this computer, Windows'' own, one the user installed, or axKit itself; **pipe**, a channel on this computer that another process connects to or that axKit connects to. The access layers (axChatCloud, axTerminal, axPass) meet the network only through the programs listed here, which use it as they would without axKit (bundle SPEC AX-11.11). `PRIVACY.md` says the same for the user in plain words; `SECURITY.md` says what matters for security. The set of apps grows as the author finds another thing worth doing by ear, and every new call enters this page the same way.')
$out.Add('')
$counts = @{}
foreach ($kind in $kindNames.Keys) { $counts[$kind] = @($hits | Where-Object { $_.Function.Kind -eq $kind }).Count }
$fileCount = @($hits | ForEach-Object { $_.File } | Select-Object -Unique).Count
$reached = @($targets | Where-Object { $key = $_.Key; @($hits | Where-Object { $_.Targets -ccontains $key }).Count -gt 0 }).Count
$out.Add("Today: $($counts['network']) network requests, $($counts['program']) program starts and $($counts['pipe']) pipes, in $fileCount files, under the $reached headings below.")
$out.Add('')
$out.Add('## What axKit reaches')
$out.Add('')
foreach ($kind in $kindNames.Keys) {
    $out.Add("### $($kindNames[$kind])")
    $out.Add('')
    foreach ($target in @($targets | Where-Object { $_.Kind -eq $kind })) {
        $key = $target.Key
        $calls = @(Sort-Ordinal @($hits | Where-Object { $_.Targets -ccontains $key }) { "{0}`t{1:D6}" -f $_.File, [int]$_.Line })
        if ($calls.Count -eq 0) { continue }
        $out.Add("#### $key")
        $out.Add('')
        foreach ($pair in $target.Lines) {
            $out.Add("- **$($pair[0])**: $($pair[1])")
        }
        $out.Add('')
        $out.Add("Calls ($($calls.Count)):")
        $out.Add('')
        foreach ($call in $calls) {
            $out.Add("- **$($call.App)**, ``$($call.File)``, in ``$($call.Member)``, by ``$($call.Function.Name)``: $($call.Text)")
            $out.Add("  Code: ``$($call.Code)``")
        }
        $out.Add('')
    }
}
$out.Add('## The functions that make these calls')
$out.Add('')
$out.Add('The script finds every call by these functions, by name, in every `.cs` file under `src` (bin and obj left out; comment lines and the P/Invoke declarations themselves skipped). A new way of reaching outside is added to the table in the script.')
$out.Add('')
$unused = New-Object System.Collections.Generic.List[string]
foreach ($function in $functions) {
    $uses = @($hits | Where-Object { $_.Function.Name -eq $function.Name })
    if ($uses.Count -eq 0) { $unused.Add("$($function.Name) ($($function.Kind))"); continue }
    $out.Add("### $($function.Name), $($function.Kind)")
    $out.Add('')
    $defined = if ($function.Defined -is [hashtable]) { Declaration $function.Defined } else { "$($function.Defined)." }
    $out.Add("Defined in $defined")
    $out.Add('')
    $out.Add("Used in $($uses.Count) place$(if ($uses.Count -ne 1) { 's' }):")
    $out.Add('')
    foreach ($use in $uses) {
        $out.Add("- ``$($use.File)``, in ``$($use.Member)``, for $($use.Targets -join ' and ').")
    }
    $out.Add('')
}
$out.Add("Watched for and not used today: $($unused -join '; ').")

$text = ($out -join "`r`n") + "`r`n"
$utf8 = New-Object System.Text.UTF8Encoding($false)

if ($Check) {
    $existing = if (Test-Path -LiteralPath $documentPath) { [IO.File]::ReadAllText($documentPath) } else { '' }
    $pageLines = ($existing -replace "`r`n", "`n") -split "`n"
    $sourceLines = ($text -replace "`r`n", "`n") -split "`n"
    if (($existing -replace "`r`n", "`n") -cne ($text -replace "`r`n", "`n")) {
        Write-Host "docs/axKit/outside-calls.md is not what the sources give. Run tools/outside-calls.ps1 and commit the page."
        # The first line that differs, so that a run elsewhere (CI's PowerShell 7 against a Windows PowerShell page) says what it saw.
        $count = [Math]::Max($pageLines.Count, $sourceLines.Count)
        for ($i = 0; $i -lt $count; $i++) {
            $page = if ($i -lt $pageLines.Count) { $pageLines[$i] } else { '(no line)' }
            $source = if ($i -lt $sourceLines.Count) { $sourceLines[$i] } else { '(no line)' }
            if ($page -cne $source) {
                Write-Host "First difference at line $($i + 1):"
                Write-Host "  page:    $page"
                Write-Host "  sources: $source"
                break
            }
        }
        exit 1
    }
    Write-Host "docs/axKit/outside-calls.md is current: $($hits.Count) outside calls, each with its explanation."
    exit 0
}

[IO.File]::WriteAllText($documentPath, $text, $utf8)
Write-Host "Wrote docs/axKit/outside-calls.md: $($hits.Count) outside calls in $fileCount files."
exit 0
