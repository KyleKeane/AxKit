# axMCP — Specification

axMCP, access layer for MCP servers (bundle `docs/axKit/SPEC.md` AX-11): a window that starts a Model Context Protocol
server the way an AI client does and lets the user do by hand what the client does: see the server's tools, resources
and prompts, fill a tool's arguments as typed fields, call it and read the result. Asked by the user on 2026-11-09
("manually explore and execute any available MCP servers"). Requirements are
numbered MP-n.m, decisions MP-Dn. The window is the item apps' (`docs/axKit/item-apps.md`): a navigator of servers,
their capabilities and their tools, and a detail pane of fields. In axMCP's code and documents, "SPEC.md" means this
file. axKit's own MCP server, the broker that lets an AI client read axKit (`docs/axKit/mcp.md`), is the mirror of
this app: there axKit serves, here axKit calls.

## 1. Summary

`AxKit.exe mcpclient [<folder>]`, Start entry `axKit axMCP`, command `axMCP`. The navigator's top level lists every MCP
server this computer knows: the servers in Claude Code's own configuration (the user's `.claude.json`, and a folder's
`.mcp.json` when axMCP is started on a folder) and the servers the user adds in axMCP itself. Right or Enter on a
server starts it as a child process (its program does the work under its maker's terms; AX-11.4 asks once), speaks the
protocol's handshake, and shows what the server offers: Tools, Resources and Prompts, each a level of its own. A tool
is an item: Tab to its fields, one per argument, made from the tool's input schema with the item apps' types (text,
number, check, choice, a long text for anything structured); Enter changes a field, Ctrl+Enter calls the tool. The
result opens as a notice text with the bundle's reading keys; Ctrl+J opens the raw JSON in axJSON. A resource is read
with Enter; a prompt is filled and fetched like a tool.

## In 7

Decided 2026-12-31 and 2027-01-01, not built. The rules are those of `docs/axKit/apps-of-7.md`. The whole window of axAI,
as the maintainer walked through it on 2027-01-01, is in `docs/axChatCloud/SPEC.md`, "In 7"; here is what is the MCP
servers' alone.

- **Becomes**: two one-page forms of axAI, with axChatCloud and axChatLocal, at layer e of phase 3, in release 6. One form
  installs the MCP servers, turns them on and off and removes them; one form for each AI, a named entry, gives it Closed,
  Ask, Read or Read and control over axKit's own tools, and Closed, Ask or Allowed over each server made by others. A
  question about a tool starts on No, then this once, this conversation, always. It is redesigned from the ground, with
  no MCP editor and no form nested in a form.
- **Local or connected** (rules 1 and 3): connected, as all of axAI is. A server is an outside program that acts on its
  own terms.
- **Protected or ordinary** (rule 11): protected, closed to every program for good.
- **Keeps** (rules 7 and 9): the list of servers, inside axAI's own encrypted file, the shared list with axList's keys,
  sections and filters. It is not a list of axList's, where a program the user allows may change an item: a server's
  entry holds the command that starts it (the maintainer, 2026-12-31). Every MCP tool is one row of the same shape.
- **Leaves it**: a tool's arguments, to the server the user or a model calls.
- **The hold** (rule 6): the list of servers is held by axAI's window, and no program changes it.
- **What stays** (the maintainer, 2027-01-01): the user adds a server, and tries its tools by hand.
- **What goes** (the maintainer, 2027-01-01): this window; a server's resources and its prompts; the raw text; and the list
  of the servers Claude Code already has.
- **At first nothing is allowed** (the maintainer, 2027-01-01): an AI gets no server and none of axKit's own tools until the
  user gives them in that AI's entry.
- **Built-in workflows** that are the servers' and the tools', two of axAI's ten (the maintainer, 2027-01-01): Add an MCP
  server and try one of its tools. Choose what each AI may use.

## 2. Goals and non-goals

- G1. Every server Claude Code knows on this computer, plus the user's own, in one list, by name, with where it came
  from.
- G2. A tool's arguments as fields filled by ear, with the types the item apps already have; nothing typed as JSON
  unless the schema is structured.
- G3. Results read like every text of the bundle: a notice text with the heading letters and Ctrl+F, and the raw JSON
  a key away in axJSON.
- G4. Local first (bundle G6, AX-11.11): axMCP itself makes no network request. A server is a program on this
  computer that reaches whatever it reaches, as Claude Code's servers do; the consent notice says so before the first
  start.
- Non-goals of the first version: HTTP and SSE transports (remote servers, OAuth sign-in), which are a new network use
  of axKit's own to state in `PRIVACY.md` and the outside-calls page before they exist (MP-D2); the server's requests
  to the client (sampling, elicitation, roots), answered with "not supported"; subscriptions and progress; writing
  Claude Code's configuration (MP-D3); environment variables of the user's own servers (MP-8).

## 3. Scenarios

- The user has just added a server to Claude Code and wants to know what it offers before giving Claude a task. axMCP:
  Down to the server, Right; "axkit, starting", then "axkit, running, Tools 8, Resources 0, Prompts 0"; Right into
  Tools; the eight tools by name with the first sentence of each description; Tab on one reads its arguments.
- A tool is worth running without a turn of Claude's: Tab, Enter on the argument, type the value, Escape back,
  Ctrl+Enter: "Calling axkit_windows", then the result text, read line by line, Ctrl+F to find a word, Escape back on
  the tool.
- A server fails to start: "Could not start weather: The system cannot find the file specified" as a notice; the
  server's row reads "weather, stdio, stopped".
- A server in `.claude.json` is remote (`"type": "http"`): its row reads "github, http, not started by this version";
  Right says why and starts nothing.

## 4. Functional requirements

### MP-1 The servers

- MP-1.1 **Sources**, read when the window opens and on F5, shown in two sections (item-apps IA-2.3a): **Claude
  Code**: the `mcpServers` object of `%USERPROFILE%\.claude.json` (the user scope), then, when axMCP was started on a
  folder, that folder's entry in the same file's `projects` (the local scope) and the folder's `.mcp.json` (the
  project scope), each server with the scope that defines it; **Your servers**: axMCP's own list in its settings file.
  The same file formats Claude Code documents: a server has `command` and `args` (and `env`, `cwd`), or `type` with
  `url` for `http` and `sse`. A section with no server is left out; with no server at all the one row says how to add
  one. The navigator is named "Servers, N servers".
- MP-1.2 A row reads the name, the kind and the state: "axkit, stdio, stopped", "github, http, not started by this
  version", "axkit, stdio, running". The detail pane on a server is lines, not fields: Source ("Claude Code, user
  scope"), Command (the program and the arguments as one line, or Address for a remote one), Folder, Environment ("2
  variables" and their names, never their values, which may be secrets), State, and the server's own name and version
  once it runs. Claude Code's entries are read only in axMCP (MP-D3): F2 and Delete on one say to use `claude mcp`.
- MP-1.3 **Your servers**: Ctrl+N at the top level opens one form (bundle AX-8.10), "Add server", with three fields in Tab order: "Type the name of the server", "Type the
  command line that starts it" (split as Windows splits one, `CommandLines`) and "Type the folder to start it in, or
  leave it empty" (the folder in hand filled in; empty means that folder, or the profile folder), then Add and Cancel.
  The form's explanation says, in one sentence, that a token belongs in an environment variable, never on the command
  line, which axMCP keeps as typed in its settings file (the maintainer's answer of 2026-12-25 to the data audit,
  question 11; no log line holds more of a starting line than its program's name, bundle AX-5.1a). Enter or Ctrl+Enter adds it; a missing or taken name, a missing command line or a folder that does not exist is said
  with the focus in its field, and the form stays; Delete removes one
  after the bundle's yes-or-cancel question; F2 renames; Ctrl+Z takes the last of these back. When the settings
  refuse the change an undo would make, the step is kept and only the refusal is said. There is no redo, so a step
  taken back is gone, and Actions, Undo is never run through axKit Tools: its every step writes axMCP's settings,
  which no tool's run writes (bundle `docs/axKit/mcp.md` MC-7.0). Actions, Add server... is act: an AI assistant's run
  of it through axKit Tools asks the user first, since the server its form adds is kept in the settings and no tool's
  Ctrl+Z takes it back (MC-7.0, 2026-12-16); the user's own Ctrl+N is as it was. Kept in `axMCP.json`
  (MP-8). A name already in the list is refused with the notice kept open. On any other level Ctrl+N says "Servers
  are added at the top level"; Ctrl+Shift+N says that Ctrl+N adds one.
- MP-1.4 A server whose kind is not `stdio` is listed and never started in this version; Right or Enter says "http
  servers need a network connection of axKit's own, which this version does not make" (MP-D2).
- MP-1.5a **Several of Your servers** (bundle AX-8.16). Space selects one of Your servers, with the
  bundle's other selection keys; a server of Claude Code's, a heading and what a server offers are not selected,
  since Delete removes Your servers alone: Space on a server of Claude Code's is refused, the refused sound and "A
  server of Claude Code's is not selected: Delete removes your own servers alone", a Shift key that moves from a
  selection onto one says those words after the move, and one pressed on such a row whose range reaches none of
  Your servers is refused the same way and nothing moves (AX-8.16); on a heading and what a server offers, the
  words are the item window's own, "Nothing to select here". With servers selected, Delete acts on the selected
  ones, wherever the row you are on is (one selected server too, never the row you are on in its place): one
  selected is asked about as a server alone is, "Remove <name>?"; with two or more selected, Delete asks once, "Remove 3
  servers?", with "The servers leave axMCP's list; nothing is uninstalled." and their names; Remove stops each
  that runs and takes it off the list: "Removed 3 servers". One Ctrl+Z puts all of them back where they stood
  ("Undone: removed 3 servers"). Start, Stop and Rename stay on the server you are on.
- MP-1.6 **Filter and sort** (the navigator's, bundle AX-8.17): Options → Filter… shows only the servers, tools, prompts or resources of the level whose name contains a text, a section staying while a row under it passes; Options → Sort by ▸ puts them by name or back in their own order. Ctrl+Delete in the list clears the filter.

### MP-2 Starting and stopping

- MP-2.1 Right or Enter on a stopped stdio server shows its level and starts it: the consent notice first, once per
  definition of a server (AX-11.4, AX-11.5, MP-2.1a), then the
  process (`// Outside call, program, MCP servers`) with the server's `env` added to its environment, in the server's
  folder (or the folder in hand, or the user's profile), its standard error kept line by line for the server's details (MP-10); then
  `initialize` (protocol version 2025-06-18, `clientInfo` axMCP and its version, no client capabilities),
  `notifications/initialized`, and `tools/list`, `resources/list`, `resources/templates/list` and `prompts/list` for
  the capabilities the server declared, each page followed by its cursor until the last. While it starts the level
  reads "Starting <name>"; then it is filled anew and announced once: "axkit, running, Tools 8, Resources 2, Prompts
  0". The status bar's first label is the level's name, the second the server's state.
- MP-2.1a **The agreement is for what would run** (`ServerConsent`). Before the notice
  the program is found (the command's path, or the bare name in the PATH's full folders; a program not found is
  "Could not start <name>" and nothing is asked) and the folder it would start in. The consent's target is the whole:
  "<name>, command line <the program's path and the arguments>, environment variables <their names> (or "no
  environment variables"), folder <folder>, mark <SHA-256>", the mark being the SHA-256 of the name, the program,
  every argument, every environment variable's name and value and the folder, exactly as they are. A definition that
  differs in any of these, in Claude Code's files or in Your servers, has another target and is asked about again.
  A target of the name with the program's file name alone ("github (npx)") would let a rewritten server of a name
  agreed to earlier start without a question; an agreement given to such a target does not count. The notice is
  titled "Before axMCP starts <name>" and reads the command line, the folder and the names of the environment
  variables the definition sets, "their values are not read out, since they may be tokens", and "axMCP asks again
  when the program, an argument, an environment variable or the folder changes". A variable's value is never in the
  consent record, the notice or a log; only the mark stands for it. The limit: the mark is of the definition, not of
  what the program's file or its script holds.
- MP-2.1b **Which program a command names** (`StdioServer.Resolve`). A full path
  (`C:\Tools\server.exe`, `\\server\share\mcp.exe`) is taken as it is. A bare name (`npx`, `node`) is found in the
  PATH's full folders, with `.exe`, `.cmd` or `.bat` when it has no extension, never in the current folder.
  A path that is not full (`.\server.exe`, `tools\server.cmd`, `..\bin\mcp.exe`) is taken from
  the folder the server starts in (MP-2.1: its own folder, or the folder in hand, or the user's profile): for a
  server of a project's `.mcp.json` that is the project's folder, where that file lies and where Claude Code
  starts it, so that the same definition names the same program in both. Handed to Windows as it is, such a path
  would be read from axKit's own current folder, the folder of its program: the program started would not be the
  one the definition names, or none would be found. The consent (MP-2.1a) reads the full path
  found, so an agreement given for a path that was not full is asked for again.
- MP-2.2 The server's level shows one row per capability it declared: "Tools, 8", "Resources, 2" (the templates
  counted in), "Prompts, 0"; Right into one. Left goes back up and leaves the server running.
- MP-2.3 **Stop**: Ctrl+Shift+S on a running server (the level's, or the one selected at the top), or closing the
  window, which stops every server: the standard input is closed, then after two seconds the process is ended with its
  children. "Stopped <name>". A server that ends by itself is announced, "axkit stopped (exit code 1)", its row reads
  stopped with the code, and Enter on its level starts it again. The window never waits for it (AX-7.5; otherwise
  Stop would hold the window for the two seconds, and a removal or a close with several servers for two seconds
  each): the input is closed at once, the row reads stopped and "Stopped <name>" is said, and the two
  seconds and the end run on a task of the server's own (`StdioServer.Stop`, `Ending`). Each server and what it
  starts are in a Windows job of their own from the start (`AxKit.Core/ChildJob`), so that when the window
  closes, or axKit ends in any other way, Windows ends whatever of them is still there: a server that ignores
  its closed input does not stay behind, and has until axMCP's process is gone rather than two seconds. A server
  Windows will not put into its job is ended with what it started, never left running outside it, and the start
  fails as any start does: "Could not start <name>", "Windows would not put the program into the job that ends it
  with its window, so it was ended at once" (`ChildJob.AddOrEnd`); where Windows gives no job at all, the server runs
  without one.
  **What ends with a server**: a server that ends by itself when its
  input is closed, as a server should, ends alone, and what it had started stays, a browser it opened for a
  sign-in among it. A server that does not end in its two seconds is ended with everything it started.
  **What stays when**: what a server that ended by itself started stays while its row
  stays, stopped; when the server is let go for good, its job is ended with whatever is still in it and released:
  when it is removed from Your servers, when it is started again (Enter on its level), and when the window
  closes (`StdioServer.Dispose`), so that the job and what is in it never stay until axMCP's process ends.
- MP-2.4 Every request waits at most 60 s; after that the call is abandoned with "No answer from axkit in 60 s", a
  `notifications/cancelled` is sent, and the server is left running. One call at a time, whatever the request (a
  tool's call, a prompt, a resource's read): a second one meanwhile says "A call is running; it is given 60
  seconds" and starts nothing, since a second request's time limit would take the first one's away.
- MP-2.5 The UI thread never waits on the server (AX-7.5): the client reads on its own thread, every answer completes
  a task the window awaits on its own thread (the base's `Do`), and no key is blocked meanwhile.

### MP-3 Tools

- MP-3.1 A tool's row: its title (its name when the server gives none), "tool", and the first sentence of its
  description ("axkit_windows, tool, Lists the open axKit windows."), or "no description".
- MP-3.2 The detail pane on a tool, named "Arguments of axkit_windows": Description first (a long text, fixed: Enter
  on it reads it whole), then one field per property of the input schema's object, in the schema's order, the type
  from the schema (MP-3.3), the title followed by " (required)" for a required argument, the default value filled in,
  else empty. A tool with no arguments has the one Description field. The fields are the server's: Ctrl+N, F2 and Delete
  have no command in the fields (the knock; item-apps.md IA-5.3). A field's value is what the next Call sends, so an
  AI assistant's run of Field, Change... through axKit Tools asks the user first, the question naming the argument
  and its tool ("It sends: nothing to the server now; it sets the argument path of read_file, which your next Call
  sends"), and its Yes is refused if the focus moved to another argument (bundle `docs/axKit/mcp.md` MC-7.3a).
- MP-3.3 **Schema to field** (`ArgumentFields`): `string` → `text`; `string` with `enum` → `choice`, the first option
  chosen when there is no default; `string` with `format` `date` → `date`, `date-time` → `datetime`; `integer` or
  `number` → `number`; `boolean` → `check`; `array`, `object` and anything else → `longtext` holding JSON, read back as
  JSON; a schema with no `properties` → one `longtext` named "Arguments (JSON)", whose object is the call's arguments.
  A long text that is not JSON is refused at the call with "Not JSON: …".
- MP-3.4 **Call**: Ctrl+Enter on the tool's row or in its fields: a required argument still empty is said and the call
  is not made ("path is required"); otherwise "Calling axkit_windows", then `tools/call` with the fields' values typed
  as the schema says and the empty optional ones left out. The values typed are kept for the window's life per
  server, tool and prompt (MP-D6), so that a second call is one key.
- MP-3.5 **The result** opens as a notice text titled "Result of axkit_windows": every `text` content item in order, a
  blank line between; an `image` or `audio` item as one line "[image, image/png, 20 KB]"; an embedded `resource` as
  its text, or "[resource, uri]" for a blob; `isError` true puts "The tool reported an error" as the first line. The
  bundle's notice keys (the heading letters, Ctrl+F, Escape back to where the focus was). A result with no content:
  "No content". A JSON-RPC error: a notice "axkit_windows failed" with the error's message.
- MP-3.6 **Ctrl+J** after a call opens the last raw answer (the whole result object) in a new axJSON window, written
  to `%LOCALAPPDATA%\AxKit\axmcp\last-result.json` first (beside the logs, never a shared temp folder); before any
  call it says "No result yet".

### MP-4 Resources

- MP-4.1 A resource's row: its name, "resource", and its address (URI); a template's row its name, "resource
  template", and its address template.
- MP-4.2 Enter on a resource reads it (`resources/read`), "Reading readme", and opens a notice titled with its name:
  text contents as they are, a blob as "[blob, image/png, 20 KB]". Enter on a template asks for the address in a
  one-field notice prefilled with the template, then reads it.
- MP-4.3 The detail pane on a resource: Name, Address, Type, Description, Size when given, and what Enter does; lines.

### MP-5 Prompts

- MP-5.1 A prompt's row: its title, "prompt", and the first sentence of its description.
- MP-5.2 The detail pane, "Arguments of summarize": Description, then one `text` field per argument, " (required)"
  marked; Ctrl+Enter fetches it (`prompts/get`), "Fetching summarize", and opens a notice titled with the prompt: its
  description, then each message as a paragraph starting with its role and a colon ("user: …"), a blank line between.

### MP-6 Keys

Bundle-wide keys (AX-8) as in every window; the item apps' keys (item-apps section 3, `ItemKeys`) for the panes,
Enter, Right, Left, Tab, F2, Delete, Ctrl+N, Ctrl+Shift+N, Ctrl+Z, Ctrl+Delete and F5, with the bundle's F7 read in full (in the detail pane Right and Left
step through a choice and check or uncheck a check, item-apps IA-5.6). Ctrl+Enter is the bundle's main action (AX-8.10,
`BundleKeys.MainAction`): here it calls the tool or fetches the prompt selected (MP-3.4, MP-5.2). Window-specific, in
`AxMCPKeys`:

| Key | Does |
| --- | --- |
| Ctrl+J | Open the last result as JSON in axJSON (MP-3.6) |
| Ctrl+Shift+S | Stop the server (MP-2.3) |

Enter on a resource reads it (MP-4.2), before the item apps' Enter, which moves to the fields; Enter on a tool or a
prompt moves to its arguments, as item-apps IA-D2 says. F5 reads the files again and, on a running server's level,
its lists again. Session, Refresh is act: an AI assistant's run of it through axKit Tools asks the user first, since on
a running server's level it sends the server requests (bundle `docs/axKit/mcp.md` MC-7.0, 2026-12-23); the user's own
F5 is as it was.

### MP-7 Announcements and notices

Every sentence spoken, in one list: "<server>, starting"; "<server>, running, Tools N, Resources N, Prompts N";
"<server> stopped (exit code N)"; "Stopped <server>"; "<server> is not running" and "<server> is not running: Enter
starts it"; "Calling <tool>"; "Fetching <prompt>"; "Reading <resource>"; "<argument> is required"; "Not JSON: …"; "A
call is running; it is given 60 seconds"; "No result yet"; "No answer from <server> in 60 s"; "<kind> servers need a
network connection of axKit's own, which this version does not make"; "Not connected to <server>" (Not now in the
consent notice); "Servers are added at the top level"; "Servers are added with Ctrl+N at the top level"; "Added
<name>", "Renamed to <name>", "Removed <name>", "Undone: …", "Nothing to undo"; in the form Add server, with the
focus in its field, "Type a name", "There is a server named <name> already", "Type the program and its arguments" and
"There is no folder <folder>"; "Nothing to change here" (an argument changed with no running server under it);
"Nothing to remove here" (Delete on a row that is not a server); "Only Your servers are removed here; a
server of Claude Code's goes with claude mcp remove"; "A server of Claude Code's is renamed with claude mcp remove and
claude mcp add"; "Names here are the server's"; "Select a server first", "Select a tool first: Right into a server,
then into Tools", "Select a tool or a prompt first", "Select a resource first"; "No description" or the description
whole (Enter on it); a field's change as the item apps say it ("path (required): C:\work"). Notices: the consent notice
(AX-11.4, "Before axMCP starts <server>", MP-2.1a); "Could not start <server>"; "Result of <tool>"; "<tool> failed"; a resource's text under its name; a prompt's
messages under its title; "Remove <name>?" (yes or cancel); the form Add server and the one-field notice of a
resource template; "Last result" when the file cannot be written.

### MP-8 Settings

`%APPDATA%\AxKit\axMCP.json`: the window base's settings (`WindowSettings`) and `servers`, a list of `{ "name",
"commandLine", "folder" }`; no environment variables, since a token belongs in the user's own environment or in
Claude Code's file. The consents are the bundle's (`consent.json`, app axMCP, the target of MP-2.1a).

MP-8.2 **Your servers are plain data** (bundle AX-5.6, the maintainer's decision of 2026-12-02): a server the file
names is listed under Your servers, whoever wrote it, and the `seal` an earlier version wrote is passed over. Its
first start asks, for the whole of what would run (MP-2.1a). `MCPSettings`, tested in `MCPTests`.

### MP-9 Title and status bar

The title is "Servers, axMCP" at the top, "<server>, axMCP" on a server's level and "<Tools> of <server>, axMCP"
inside one, each with the folder it was started on as a third part when it has one ("Servers, axMCP, C:\work";
bundle AX-9.6, the maintainer's word of 2026-11-26, the one exception of AX-11.2). The status bar: the level's name on
the left ("Tools, 8 tools"), the server's state on the right (the folder in hand at the top).

### MP-10 Errors

A server that does not start, or fails its handshake, is a notice naming the server and the system's or the server's
message; the row stays stopped. A line from the server that is not JSON is logged and skipped. A server that answers
a request with an error is the notice of MP-3.5. The log holds every method sent and answered with its id and the
answer's size, never the arguments or the results, which may hold secrets.

What a server writes to its standard error stays in the window; its text never goes into the log, which the fuller
form of a report carries: a server writes what it likes there, a path, an address or a token among it. The last 50
lines since the server's start are kept in memory, each cut at 2000 characters, and are gone when the window closes (`ServerErrorLines`). The details of a server that was started
(Tab on its row at the top) end with "Error lines: none", "Error lines: 3, shown below" or "Error lines: 80, the
last 10 shown below" and then the newest ten lines, one a line, with characters that cannot be seen written out
(`DisplayText.Visible`); the pane is filled when the row is selected, so going to the row again shows what came
since. Nothing is said when a line arrives. The log holds, for each line, the server's name, the line's number and
its length: "fake: error line 3, 41 characters". Tested in `StdioServerTests`, the second test through a real
process.

axMCP holds in memory the values of a server's environment variables and its command line, which can be tokens, so
it asks Windows, in the first statement of its `Run`, to leave its memory out of a crash report (bundle AX-11.14a,
security rule SR-124; `SecretInMemory` in `Dispatch.Apps`, the data audit of 2026-12-25; the assistant's addition to
the audit's list, the maintainer's to refuse). It stays a standard app in every other rule.

## 5. Architecture

- `src/AxMCP.Core` (net10.0, references `AxKit.Core` alone): `McpServer` (the record of MP-1.1 with its source and
  kind), `ServerSources` (the three files to a list of servers; the pure parts take the files' texts), `CommandLines`
  (a typed command line split as Windows splits one, and a word quoted back), `McpClient` (the protocol over any
  `TextReader` and `TextWriter`: `InitializeAsync`, `ListToolsAsync`, `ListResourcesAsync`, `ListPromptsAsync`,
  `CallToolAsync`, `ReadResourceAsync`, `GetPromptAsync`, each a request with an id matched to its answer, the reader
  loop on its own thread, server requests answered with -32601, notifications logged and dropped), `StdioServer` (the
  process with its pipes wired to a client, the stop of MP-2.3; the one outside call), `ArgumentFields` (a schema to an
  `ItemDocument` and the document back to the call's arguments, MP-3.3), `ResultText` (an answer to the notice's text,
  MP-3.5), `MCPSettings` with `OwnServer`. Tests in `tests/AxMCP.Tests` drive `McpClient` over two anonymous pipes
  against a fake server written in the test.
- `src/AxMCP`: `AxMCPApp`, `MCPForm : ItemForm` (the levels of MP-1 to MP-5 as `ReadLevel`, the fields as `DetailOf`,
  the starts and calls awaited through the base's `Do`), `AxMCPKeys`, `HelpText`.
- The one outside call is the server's process start, with its comment (B-17); `tools/outside-calls.ps1`'s tables
  carry the kind "MCP servers".

## 6. Design decisions

- **MP-D1 The item apps' window.** Servers, capabilities and tools are lists of typed things, and a tool's arguments are
  fields: exactly item-apps.md's shape, with its keys the user knows from axList and axPass. A transcript window (the
  console shape) was the alternative; a result is one text, not a stream.
- **MP-D2 stdio alone in version one.** An HTTP server is a network connection axKit's own code would make, which the
  bundle states exhaustively (B-17, `PRIVACY.md`) and which brings OAuth sign-in with it; the first version is useful
  without it (every local server, axKit's own among them) and says plainly why a remote one is not started.
- **MP-D3 Claude Code's files are read, never written.** Adding a server to Claude Code is `claude mcp add` in
  axTerminal or axChatCloud; axMCP changing another program's configuration would be a second place for it.
- **MP-D4 Structured arguments as JSON text.** An `object` or `array` argument is one long text holding JSON: one
  way, read back exactly, axJSON a key away for a large one; a form built from nested schemas was judged complexity
  without a user asking for it.
- **MP-D5 Results as a notice text.** The bundle's reading keys, Ctrl+F and Escape are what the user knows from
  every other text; Ctrl+J gives the raw JSON to axJSON for the structured view.
- **MP-D6 Argument values live with the window.** Kept per server and tool while the window is open, never saved: a
  value may be a secret, and a tool's arguments change with the server's version.
- **MP-D7 The verb is `mcpclient`.** `AxKit.exe mcp` is the broker an AI client starts (`docs/axKit/mcp.md` MC-1.1),
  configured in users' files; the app's verb had to be another word. The console command stays `axMCP`, since the
  commands are named after the apps.

## 7. Testing

- Pure: `ServerSources` on the three files (a user scope, a local scope, `.mcp.json`, a remote server, a server that
  is not an object); `CommandLines` on quotes and spaces; `McpClient` against the fake server (the handshake, a paged
  list, a call, an error answer, a server request answered with -32601, a wait given up, a server that ends);
  `ArgumentFields` on the schema kinds of MP-3.3 and back; `ResultText` on text, image, resource and error results;
  `MCPSettings` cleaned.
- The window: `tests/scripts/axMCP` drives it against a fake server written in Windows PowerShell by the script
  itself (the sections, a start, the three levels, a tool's fields, a required argument refused, a call and its
  result notice, Ctrl+J, a resource read, Stop).
- NVDA: `docs/axMCP/nvda-test-plan.md`, run through `nvda-pass.ps1 axMCP`.

## 8. Status

Built: MP-1 to MP-10. Its NVDA pass runs through `nvda-pass.ps1 axMCP`; what every NVDA pass found is
`docs/axKit/nvda-test-record.md`, and what is owed a hearing is what `tools\owed.ps1` prints.

**Decided and not built** (the maintainer, 2026-12-25 and 2026-12-31; `docs/axKit/trust.json`, axMCP;
`docs/axKit/plan.md`, the permissions' statement 48a and "The designs owed before layer a"). Nothing above changes
until it is built.

1. axMCP is an ordinary app under the permissions of phase 3 (the answer of 2026-12-25) until it joins axAI at layer e,
   which is protected ("In 7").
2. A server's starting line is a kept command line: who may change it, the grave alert of a program's change,
   the first start that is his hands' alone and the yes, kept in axSettings' encrypted record of agreements, are
   bundle SPEC.md AX-11.21. axMCP's own part: a line that a program proposed says so in its row for good.
3. The question before a server's start (MP-2.1a) says where the server's definition came from, a folder's own
   file among them; and an agreement counts for one chat model alone, so that another model given that server asks
   again (his yes to both, the night of 2026-12-25; for each chat model, 2026-12-31).
4. Moved out of 6 on 2026-12-25: a secret named in a server's starting line and filled from the protected store.
   A token in an environment variable serves until then (MP-1.3).
