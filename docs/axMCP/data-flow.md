# Where axMCP's data flows

Written by `tools/data-flows.ps1` from `docs/axKit/data-map.json`, `docs/axKit/data-flows.json` and the targets of
`tools/outside-calls.ps1`; never edit it by hand. `tests/AxKit.Tests/DataFlowsTests` holds the code to the files: a
write in axMCP's own folders names a place that lists axMCP or every app, and an outside call there a target that
lists axMCP by name. Every app is the shared code every window carries. The whole bundle: `docs/axKit/data-flows.md`;
every place in full: `docs/axKit/data-map.md`; every call in full: `docs/axKit/outside-calls.md`.

## What axMCP writes

### tools-last-result

- What: axMCP's last answer of a server, whole, written for axJSON at Ctrl+J.
- Where: %LOCALAPPDATA%\AxKit\axMCP\last-result.json (MCPForm.OpenLastResult)
- Kind: temporary, a file axKit makes for a moment or for a program it starts, under the temporary folder or its own local folder.
- Personal: possible: whatever the server's tool answered.
- Protection: axKit's own file at a place it chose (ToolDoor.WriteOwnFile).
- Kept: written over by the next Ctrl+J.

Besides, axMCP writes what every app writes: app-settings, bundle-settings, recently-closed, ai-help-settings, tools-settings, app-keys, theme, sounds-names, unreadable-settings-copy, consent, reports, reports-settings, log, event-log, tools-log, list-copies, ai-working-folder, claude-code-files, updates, old-program-files, store-first-start and earlier-folders.

## What axMCP reaches outside itself

### MCP servers

- Kind: program.
- What: the MCP server the user starts in axMCP: a program defined in Claude Code's configuration (`%USERPROFILE%\.claude.json`, a folder's `.mcp.json`, read and never written) or in axMCP's own list, by the command line that definition gives.
- How: a child process without a window, the Model Context Protocol's JSON-RPC one line per message on its standard input and output, its standard error kept in the window's memory for the server's details (the log holds each line's length alone), the environment variables of its definition added; stopped by closing its input, then ending its process tree after two seconds.
- What it reaches: whatever the server's maker built it to reach, on this computer and on any network, with the user's rights, after the user's consent for that server (AX-11.4). Remote servers (http, sse) are listed and never started by this version (docs/axMCP/SPEC.md MP-D2).
- When: only when the user starts a server in axMCP, after the user's consent for that server (AX-11.4).
- Guarded by: SR-20, SR-47, SR-80 and SR-113 (docs/axKit/security.md).

Besides, axMCP reaches what every app reaches: GitHub (network), Claude Code (program), Installers (program), Windows (program), axKit (program), axKit Tools (pipe) and Test automation (pipe).

## The same as a picture

For sighted readers: a Mermaid flowchart of the lists above, which GitHub draws. It says nothing the lists do not
say. A box with round ends is something reached outside axKit, a drum a place written.

```mermaid
flowchart LR
    app["axMCP"]
    app -->|writes| p1[("tools-last-result")]
    app -->|reaches| t1(["MCP servers, program"])
    app -->|writes| pe[("what every app writes: 22 places")]
    app -->|reaches| te(["what every app reaches: 7 targets"])
```
