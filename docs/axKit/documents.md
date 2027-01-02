# The documents

Where each thing is written. The apps and their folders are in `apps.md`; this page is the bundle's own documents, in
`docs/axKit/` unless a path is given. Read the one that covers what you are changing; none needs the others.

## Start here

- The root `CLAUDE.md`: the rules of the bundle, the constraints and the environment's gotchas.
- `apps.md` (generated): the apps, each with its command, its code, its tests, its documents and its checks.
- `commands.md`: every command and script, and which check holds which rule (its section Test).
- An app's own `docs/<app>/SPEC.md`, `user-guide.md` and `nvda-test-plan.md`, and the `CLAUDE.md` notes beside its code. The shared window code's notes are an index, `src/AxKit.Forms/CLAUDE.md`, over one file per kind of window in `src/AxKit.Forms/notes`, which that index lists: read the file of the kind you change. The pure shared code's notes are `src/AxKit.Core/CLAUDE.md`, over `src/AxKit.Core/notes`, the same way. The notes of axChatCloud's window, `src/AxChatCloud/CLAUDE.md`, likewise point to two files in `src/AxChatCloud/notes`: a window that hides on closing (`put-away.md`), and the question flow and the message path (`message-path.md`). The notes of its pure code, `src/AxChatCloud.Core/CLAUDE.md`, point to `src/AxChatCloud.Core/notes/stream.md` for the stream and `notes/asking.md` beside it for the questions.

## The canon of release 6

What release 6 is, as the maintainer decided it. Every app was walked through with them in words on 2027-01-01. Every
session, builder, writer and reader works from these, and never from memory or an older page:

1. `src/AxKit.Core/Contracts`: the tables, as rows in code. Code names a row and never repeats it. Limits, waiting
   times and sizes are rows of `NumberTable`.
2. `pieces.md`: what each piece does, each key in it and what is heard.
3. `apps-of-7.md`: the apps, and the rules every app keeps.
4. `apps-of-6/<app>.md`, one page for each app of release 6: what was decided for that app. An app that takes the place
   of several of today's has all of theirs in its one page.
5. `spec/all-apps.md`: what holds in every app and is no rule, piece or row of a table.
6. `SPEC.md` of the bundle, where it says "decided, not built", and `framework.md`.
7. `plan.md`, "The seven steps": the order of the work.
8. `spec/decisions.json`, the register: who decided what, when and why, with a link to the place that holds it. It is read by
   `tools\decisions.ps1`. A later approved decision wins over an older page, and the page is then brought to it.
9. `rules.json`, `security.json` and `process.json`: the rules, the security rules and the practices, with what holds each.
10. `map.json`: the place of everything.

How they are read:

- An app's `SPEC.md`, its user guide and its notes tell what is built today. Where they say otherwise than
  the canon, they are right about today's app and the canon is right about what is built next.
- Where two places of the canon disagree, nobody picks one: a builder takes the stricter, says so in its report, and the
  coordinator asks the maintainer. The later answer of the maintainer wins, and every place is then brought to it.
- The maintainer's own words are in the management repository (`.process`, `answers-0101.md` and the files
  `walk-<app>-0101.md`), for the coordinator. An agent reads them only where its brief names them.
- A new answer goes into its walk file in the same turn, then into the table and the page. What it drops is told to the
  maintainer.

## The folders, and how a page is written

- **Five folders**: spec, src, tests, tools and docs, and a closed list of root files with map.json. References go one
  way: from the tooling to the application to the specification. A new place needs the maintainer's yes (D-518).
- The assistant writes its text files as Markdown; a plain text file only for a compelling reason (D-554).
- A page a script writes is printed when asked for and not stored, except one whose reader cannot run the script.
- The tasks of a how-to page have titles verb first, in the user's words and in one voice; the steps are written as a
  person follows them (D-572).
- A guide says only what the list of commands cannot: what a key does in its place, the order of a task, the words to
  expect, the keys that no command carries. Its key names come from the key tables.
- **The register** (`spec/decisions.json`) is the canonical record of what was decided, and everyone refers to it. It is
  public, holds none of the maintainer's quoted words, and has no page of questions beside it. The latest explicit word
  wins, and nothing decided is asked again (D-523, D-1018). At each stable point a reader goes through the areas that
  changed for duplicates and for rows that contradict an older one. A row carries one to five tags; a test holds the tags
  of apps, windows and pieces to the contract tables (D-1020).
- Of the measure, only the hierarchy of tasks is public (D-832).
- **The public site**, docs/why, is switched on at the maintainer's word. Its page Rationale says why axKit was built in
  plain numbered facts, with no rhetoric and no names. The limit it names is one voice, never hearing (D-835). Its two
  pages on the coordinator and its agents, agents.md and humanos.md, stand as published (D-834).

## Specifications

- `SPEC.md`: the bundle. Launch, install, update, release, settings, logs and paths (AX-5), the shared pieces, the
  accessibility rules (AX-7), the keys (AX-8), the menus (AX-9), the command palette (AX-10), the access layers
  (AX-11), the reports from every window (AX-12), the Store's copy (AX-13), the modularity rules (5.3) and the Windows
  APIs depended on (5.4).
- `app-kit.md` (AK-n): the shape of an app's window and commands; one source for the menus, the palette and axKit
  Tools (AK-2.5, AK-2.6).
- `command-language.md` (CL-n): the commands as one language, stated from the code: what a command is, where an
  action can come from (the key, the menu, the palette, a script's `do`, a program through axKit Tools), the table of who may run a
  command of which mark and what the user hears (section 3), the path each origin takes, how a name finds a command,
  the boundary of what axKit promises, and what is not built yet.
- `item-apps.md` (IA-n): the shape axList, axPass, axMCP and axWorkflow share, the navigator and the detail pane.
- `item-query.md` (IQ-n): the query over a list of items in flat JSON files, one line of text for every list of the
  bundle (axList's, the priorities list, a list's archive): its parts, the comparisons of each field type, how a text
  is matched, open and closed, the order, the count and what is refused; what is built (`AxKit.Core/ItemQuery`,
  `tools\item.ps1 query`) and what waits on the maintainer's reading.
- `mcp.md` (MC-n): axKit Tools, what an AI assistant may read and run in axKit's windows and how the user stays in
  control.
- `threat-model.md`: what axKit defends, what it leaves to Windows and what it does not defend, for the bundle and
  for the eight pieces that hold a secret, run outside code or hand something to another program; the rules in full
  stay in `SECURITY.md`, `PRIVACY.md` and each piece's specification.
- `ai-help.md` (AH-n): AI help, Claude Code in print mode with read-only tools, Shift+F1 in every window, and axHelp.
- `access-layers.md`: the programs under the access layers (Claude Code, Git, KeePassXC's tool, the shells, MCP
  servers), where each one's texts, options and protocol are written, what is read from it and how, what guards it,
  and what is still outside that one place (root `CLAUDE.md`, rule 12).
- `docs/axChatCloud/stream-mode.md` (SM-n.m): how axChatCloud's window runs Claude Code, over its non-interactive stream,
  the one source: the model (`StreamModel`), the stream's host, what the window sends, what the stream does
  not have and what its documentation does not promise (SM-6.7), the folder's trust and the questions, sessions, the
  checks with what the maintainer's use should try (SM-10.5), the stages that code and tests cite (section 11), what
  stays the maintainer's to hear (section 12), what was measured of Claude Code and the rules the window was built to
  (section 13), and the session file's reader, "the record" (section 14; code:
  `src/AxChatCloud.Core/Record`; its fixtures `tests/fixtures/records`). The measurements are `tools/ClaudeProbe stream` (its README, section 9);
  `stream-shape.json` beside the spec (written by the probe, never by hand) holds the keys of every kind of line seen,
  without a value. The code that knows the stream's words is `src/AxChatCloud.Core/Streaming/ClaudeCodeStream.cs`.
- `docs/axChatLocal/data-flow.json` (by hand, with each build of axChatLocal's chain; `local-system.md` section 3) and
  `docs/axChatLocal/data-flow.md` (generated by `tools/data-flow.ps1`): every component of axChatLocal's chain with what it
  reads, the places it writes, what it may reach and what it never does; each place written; each piece of data with
  its path in words. `DataFlowTests` holds the code of `src/AxChatLocal` and `src/AxChatLocal.Core` to the file.
- `data-map.json` (by hand, with every new place a change writes) and `data-map.md` (generated by `tools/data-map.ps1`):
  every place axKit writes on the computer, with what it holds, where, its kind, the apps that write it, whether it can
  hold personal content, what guards the write and how long it stays; a table for each kind, then one for each app.
  `DataMapTests` holds every write in `src` to the file by its `Data written, <place>:` comment; axChatLocal's places
  are named there by their keys of `data-flow.json`.
- `data-flows.json` (by hand, with every new target of `tools/outside-calls.ps1` and every new app that reaches one):
  for each target of the script's table, the apps that reach it and when. `data-flows.md` and each app's
  `docs/<app>/data-flow.md` (generated by `tools/data-flows.ps1` from it, `data-map.json` and the script's targets;
  axChatLocal's is its own, above): what each app writes and reaches outside itself, its own first and then what every
  app does. `DataFlowsTests` holds a write or an outside call in an app's own folders to a place or a target that lists
  that app, and an app listed to a write or a call in its folders or the shared ones. A fault of privacy or security is
  looked for in these pages first.
- `security.json` (by hand, with every security rule built or taken back, at the maintainer's word) and `security.md`
  (generated by `tools/security.ps1` from it and the comments in `src`): every security rule of axKit, SR-1 on, with
  its reason, its cost, whether it may be turned back, what holds it and the places that hold it; a short index first,
  grouped under the rules of `rules.json`, then each rule in full. Each place in `src` that holds a rule carries a
  `// Security rule SR-n:` comment on the line above; `SecurityRecordTests` holds the file and the comments to each other.
- `security-concerns.json` (by hand, with every decision that allows, asks about or refuses something with
  implications, and with every new rule of `security.json`, which stands under a concern) and `security-concerns.md`
  (generated by `tools/security-concerns.ps1` from it and the rules of `security.json`): the level above the security
  record, by concern, SC-1 on: what could happen to the user through axKit, who could bring it about, what was decided
  (allowed knowingly, said as it happens, a confirmation whose yes lasts, a confirmation every time, refused, outside
  the threat model, open), why, whose decision, what it costs, what remains and how a lasting yes is taken back; every
  concern in one line first, then the concerns in full grouped by decision, the ids by who, and every rule named, once. Only what a specification, the threat model or the record states stands there; an unmended
  weakness stays on the private list. `SecurityConcernsTests` holds the file to the record (every rule under a
  concern) and to the code (a confirmation's type and member are in `src`).
- `trust.json` (by hand, with every decision of the maintainer's on a protected app, a proved asker, the secure
  channel, an act kept for a proved asker or the secure requests, each entry naming where it was decided) and `trust.md`
  (generated by `tools/trust.ps1` from it): the table of trust, the one list of which app is of which of the two
  kinds: the protected apps, each built or
  decided and not built, with the apps whose decision is pending and the apps that are ordinary by a decision
  (every other document points to it and keeps no list of its own); stored data, whose one unit is the
  database, encrypted or not, locked or unlocked (his answers of the evening of 2026-12-25); the proved
  askers; the secure channel; the acts kept for proved askers; the secure requests, called the proposals until
  2026-12-25 and still so in the file's member and the page's heading, with the rule of the kept command lines
  and the ordinary apps with the standard inbox; and,
  apart from all of these, what is proposed and under analysis, what he was asked and has not answered and what is
  only the assistant's reading, none of which is decided, each of which may be taken back and is never
  written as decided. The page says each list in one line first, then every entry under its own heading. `TrustTests` holds SPEC AX-11.25,
  plan statement 75, the flags of `capabilities.json` and the code's sensitive apps to the file, and each decision
  it names to the document that holds it. A weakness is never written there: it stays on the private list.
- `reports.md` (RP-n): the reports from every window (F4), encrypted on the user's computer and sent to GitHub as
  issues of the private reports repository; the envelope; how the maintainer reads them, and why axList holds no
  GitHub list (section 7); axList's action keys, Ctrl+number (section 8).
- `outside-reports.md` (OR-n): what is done with a report that comes from outside: its entry in the outside reports
  list with the harm review and a proposed scope, the maintainer's signed approval in axList, and the checks that hold
  it (rule 9). The approval key's public half is `approval-key.pub` beside it, written by `tools/pin-approval-key.ps1`.
- `axkit-list 2.options.json`: the options of the list format, for other programs that write axList's lists; held to
  `ListOptions` by `ListOptionsTests`.
- `theme.md` (TH-n): the theme file, every colour from one JSON file, and the display settings.
- `adding-an-app.md`: how a new app is made and every place it is registered.
- `docs/axList/forms-framework.md` (AF-n.m): axList's actions and forms: what a list's configuration holds, how an
  action and its form run, and the one way an item is changed.
- `docs/axPass/kdbx-notes.md`: the KeePass file format and keepassxc-cli as their own pages state them, what axPass's
  specification and code cite, with what the pages leave open.
- `docs/axDown/tutorial.md`: axDown's guided tour and practice file, a section for each kind of Markdown structure;
  `run.ps1 -App down` opens it when given no other file.

## Checks and quality

- `automation.md`: the automated checks: Claude Code's stream measured without windows, the windows driven through
  the automation channel and the runner, the NVDA pass, and what is done when an outside program changes
  (`tools/upstream.ps1`).
- `workflows.md` and `workflows/` (generated by `tools/workflows.ps1` from the scripts and the command inventory):
  the workflow pages (`user-workflows.md` WF-7). `workflows.md` is the index, by app every workflow the automated
  checks keep working and under it its goals; `workflows/<app>.md` gives each goal's steps, with the keys as they are
  now, and what is heard.
- `user-workflows.md` (WF-n): workflows as one source for the checks, the how-to, axHelp and axKit Tools: goals, the
  step `do`, the command inventory, the workflow record.
- `window-commands.json` (written by the runner, never by hand): the command inventory, every window's commands by
  app as the windows list them; `tools/AxAutomate --inventory write` writes it, every window run checks it
  (`automation.md`, "The command inventory").
- `window-commands.md` (generated by `tools/workflows.ps1` from `window-commands.json`): every window's commands, one
  line a command, with its menu, its key and its mark.
- `key-map.md` (generated by `tools/key-map.ps1` from `window-commands.json`, `src/AxKit.Forms/BundleKeys.cs` and
  `key-families.json`): every key, whether it is a bundle key or a window's, and what it does in each app; first the
  keys with one meaning everywhere, then the keys whose meaning differs, most spread first; last the key families.
- `key-groups.md` (generated by the same script): the same keys the other way round, for learning them: by context
  (from anywhere in Windows, the same in every axKit window, inside one app's window) and under each by group, with
  the sentence a user is told, the keys that fit, Windows' own keys and the exceptions. `key-families.json` is the
  one place the groups, their contexts and their exceptions are written.
- `families.md` (generated by `tools/families.ps1` from `families.json`): the four families side by side, for the
  maintainer and the assistant to name the same things by the same short names: what starts something (your hands,
  the program underneath, an AI, axKit itself, Windows), the functions (the commands by menu, with their marks), the
  events (every kind of thing that can happen, with its sound or none and its words) and the sounds; then each family
  of keys with the sounds that can follow one, and the events with no sound. `families.json` is written by hand and
  held to the code by the script: every sound of `Sounds.cs`, every file that plays one, every menu of the inventory
  and every family of keys must be named there; by rule 13 `EventKindTests` holds `EventKind` to it, so a new kind of
  event is written there first. The key families stay in `key-families.json`.
- `sounds.md` (generated by `tools/sounds-page.ps1` from `families.json` and `window-commands.json`): the sounds for
  the person who hears them, grouped by the kind of moment, one line for each sound of each kind of event: what is
  heard in words, when, and the switch that turns it off with its menu path, or none. The words are the sounds'
  `plain`, `switches`, `elsewhere` and `atFirst` and the kinds' `heardWhen` in `families.json`; the script holds
  every switch to the command inventory and `EventKindTests` holds every sound's words there. Carried into AI help's
  working folder (`ai-help.md` AH-7.1); no Help menu item shows it.
- `events.md` (EV-n.m; the maintainer's decision of 2026-11-17; built in part, section 10: `EventKind`, the door
  `AxKit.Forms/EventDoor` for the sounds and the words, `EventPresenter`, and axChatCloud's adapter; rule 13): one
  event schema of axKit's own, the kinds of `families.json`; each outside program behind an adapter that may only
  raise events of it; one door through which a window raises an event and by which each kind gets its sound and its
  words; the tests of the boundary (EV-6.2 and EV-6.4 are held; the adapters' three, EV-6.1, EV-6.3 and EV-6.5,
  are not yet); the path in seven steps (section 7); what is his to decide and what he decided (section 9); and,
  not built (sections 11 to 17; SPEC.md AX-7.16, AX-7.17), the event as one record and its one canonical packet,
  the bus with its base sanitizing, the router with its filter for each of a closed list of two clients, axKit's
  own augmentation handler (the sounds, the speech queue, the speech record, the log of events), the route to an
  engine on this computer, and the tables, checks and build steps that hold them: each requirement marked as
  decided in his sitting of 2026-12-24 or on 2026-12-25 (section 9, points 22 to 30), as directed by him on
  2026-12-25, as proposed and still to settle at the sitting of layer b or, for the route, which is built after
  6, at its own sitting, or as not decided (a protected
  app's events beyond axKit's own handler).
- `event-record.md` (a proposal of 2026-12-18, nothing built; for whoever builds a sound and speech engine that
  axKit could feed): the JSON record of one event, field by field, with an example for each class, what is never
  sent, how it would travel (off by default, to a port of this computer the user names) and the questions whose
  answers decide the rest. What was decided of the record and of the sending on 2026-12-24 is `events.md`, sections
  11 to 17, which stands where the two differ.
- `framework.md` (FW-n.m; the maintainer's direction of 2026-11-22; every app is on one of the types, and
  `components.json` and `ComponentsTests` hold it): the smallest set of window types (the conversation window, the
  editor, the navigator, the hotkey window; a graph much later), the canonical components each is made of with their
  entry events, every app mapped onto a type, what an app may hold, the tests that hold it, and the decisions
  (section 9).
- `components.json` (framework FW-7.3): the canonical pieces a window is made of, each with what is built into it,
  its sound and its keys by family; the window types with their panes; every app with its type today and the type it
  is to be. `ComponentsTests` holds the sources to the file.
  - `tools/components.ps1` prints it as a page, and `-Check` holds the file to itself. With `-Members <type>` it
    prints what a window type gives an app, from the summaries in the code, which `-Check` holds to be there.
- `owed.json` (by hand): what is owed that no case of `cases.json` and no section of `nvda-test-record.md` holds, each
  entry a sentence starting with its kind (hearing, live or window), and under `left` what was done or changed since the
  last push; `tools/owed.ps1` describes the form.
  - `tools/owed.ps1` prints the owed page from `cases.json`, `owed.json` and the Owed sections of
    `nvda-test-record.md`: everything tested in code and not yet heard or tried for real, by the kind of check it
    waits for. What is owed is written in those three places and read there.
- `key-families.json` (by hand; `"status": "settled"`, every family settled by the maintainer's decision of
  2026-11-26, AX-8.18): what each kind of key is for (Ctrl with a letter, Ctrl with a digit, the F-keys and so on)
  and the exceptions kept on purpose, each with its reason. No test enforces the families.
- `quiet-keys.json` (by hand): the keys of `workflow-graph.json` that stay at their place with no sound and no words, each with
  its reason from a closed list and a sentence; `QuietKeysTests` holds it to the graph both ways (a key is given its
  sound or its line, or listed here).
- `workflow-graph.md` (WG-n.m; by hand; built: the places, the graph and the bounds; not built: the scripts as
  walks, the gate and the teaching, its section 6): the workflow graph, every place a node and every action an edge,
  the two bounds of G7 checked over it, the scripts as walks and the map held against each change. Whether anyone uses
  the graph is decided after 6.0.0 (`road-to-6.md` section 4, decision 7 of the third part).
- `workflow-graph.json` (written by the runner, never by hand; `workflow-graph.md` WG-2): the graph, by app every
  place of the windows with what is over it and every action from it with where it lands, the words said and the
  kind of event; `tools/AxAutomate --inventory write` writes it from a crawl of each window on the hidden desktop, and
  it says which apps it covers. `PlacesTests` reads its controls of no place, `WorkflowGraphTests` its form.
  - `tools/map.ps1` prints the map for people from it (WG-2.5): by app each waypoint and each other place, how it is
    reached in one action, and every key that does something there.
  - `tools/graph-check.ps1 -Page` prints, from it, the scripts of `tests/scripts` and the command inventory (WG-3.4):
    by app the goals over four actions with their count and steps, those at four, and the nodes more than two actions
    from a waypoint; the list the shortenings are decided from.
- `for-your-return.md` (by hand, a working page): the decisions waiting for the maintainer, a short list of ten
  entries at most, the ones he meets in daily use first, each stage's entries folded into one paragraph when the stage
  ends (`working-process.md` section 11).
- `goal-counts.json` (written by `tools/graph-check.ps1`, never by hand; WG-3.3, WG-3.4): the baseline, each goal's
  workflow, title, script and count of actions. The check holds the scripts to it: a goal may get shorter, never
  longer; `tools/graph-check.ps1 -Write` takes a longer one in, at the maintainer's word. `GoalCountsTests` holds the
  counting rule.
- `command-exceptions.json` (by hand; `command-language.md` CL-7.3): the command names several apps share
  that do not mean one thing among them, each with what differs and its reason. `CommandMeaningsTests` holds the
  inventory to it: a new difference is made one or added here on purpose, and one made one is taken off.
- `unasked-commands.json` (by hand; `mcp.md` MC-7.0, *The list*): the closed list of the commands a tool of axKit
  Tools runs without a question, by app, each with its mark, its kind (view, undo or harmless) and its reason.
  `UnaskedCommandsTests` holds the inventory to it: a command that newly runs unasked is judged here or marked open
  or act, and one that no longer runs unasked is taken off.
- `api.json` (by hand; `app-kit.md` AK-2.7): the API as a contract, its closed lists (what a command takes, what it
  gives back beside its words, the doors and the reasons of each), the result each mark gives by default and the
  exceptions to it, each with its app, its command and its reason. `ApiContractTests` holds the inventory to it.
- `api.md` (generated by `tools/api-page.ps1` from `window-commands.json` and `api.json`): every command's contract,
  one heading an app and one line a command, with the doors it is reached through and the reason for each it is not.
- `capabilities.json` (by hand; `plan.md`, the framework's layer a): a proposal, built into no window, of how every
  capability is sorted under the seven permissions of a window (SPEC AX-11.16 to AX-11.29): what stands before every
  row (Ask, the door; the closed list of askers with the exceptions of the proved ones; the class never; the rules of
  the security record under the tools' door, each kept, replaced in part or replaced; and the rule for a command with
  no row), the decisions with who made each, the permissions with their boxes and scopes, the roles, the four
  confirmations, the grave class, the named exclusions of the boxes, what a capability reaches, the rules that sort a
  command (first match wins) with the exceptions and the kept lists, app by app, of every rule and exception that
  gives Read, Edit here or Move my focus, what is undecided with its question, and by hand the tools of axKit Tools,
  the kinds of step of a workflow and the settings.
  `CapabilitiesTests` holds it to the inventory, the security record, the settings classes, the engine's kinds of step
  and the tools, and the pages to its own sorting.
- `capabilities.md` with `capabilities/` (generated by `tools/capabilities.ps1` from `capabilities.json` and
  `window-commands.json`): the table for a reader, the commands on one page an app (`capabilities/every-app.md` holds
  those every app has alike), each line with what the command reaches, whether it asks each time, an open question
  that covers it, and the rule that sorted it.
- `core-set.json`: each app's core set, the few goals that must work every day, each with the script and the goal
  that hold it; written by hand, held by `CoreSetTests`, run by `tools/upstream.ps1 -Verify` (`automation.md`, "The
  core set").
- `upstream.json`: one entry per outside program (`tools\upstream.ps1` prints one line each), each with the version the
  checks last passed with; read and written by `tools/upstream.ps1` (`automation.md`, "When an outside program
  changes").
- `workflow-record.json` (written by runs of the automated checks with `--record`, never by hand): when each goal
  and check last ran and last passed, on the checks' own desktop, under NVDA and through axKit Tools.
  `tools/window-passes.ps1` holds it against the commits of each app's window code, and `release.ps1` refuses while
  a window changed after its last recorded pass.
- `nvda-test-record.md`: what the last full NVDA pass and the passes after it found, newest first, and the Owed
  sections, what is still to be heard; the earlier passes are in its git history, and when each goal last passed is
  in `workflow-record.json`.
- `cases.json` (C-n; by hand, one row per case): how each unexpected situation is handled, a file that is missing,
  cannot be opened, was changed outside axKit and so on: what axKit does, the exact words it says, and the test or
  window script that proves it. `CasesTests` holds every proof and every sentence to the code (SPEC AX-5.10).
  `cases.md` (generated by `tools/cases.ps1`) is the same table to read, by thing, then by situation.
- `outside-calls.md` (generated): everything axKit reaches outside its process (SPEC B-17).
- `longevity.md`: the practices that keep the code maintainable for decades, what breaks when, and the calendar
  with the yearly check.
- `inventory.md`: the rules and the questions of an inventory (workflows, scripts and tests, menus, keys, words,
  settings, security, code, documents, tools, the list), each question with the tool that answers it; how the
  inventory of one app runs. In full once, in release 6.2; lightly at the close of every release.

## Release and distribution

- `README.md`: the bundle's guide, shipped in the zip.
- `store-distribution.md`: how axKit ships through the Microsoft Store and winget, what the Store's copy does
  differently, the steps and their state, what was measured and what is still open; the rules are `SPEC.md` AX-13.
- `store-listing.md`: the Store listing's texts.
- `store-setup.md`: the Store account's setup and runbook: what exists on Partner Center, what the maintainer does
  there by hand, and how a release reaches the Store through its website.
- `reports-setup.md`: the reports repository, the reporter token and the release secret; the
  maintainer's key for the sealed reports, its backup in the private `KyleKeane/AxKit-keys`, and how reports are read
  (`tools/ReportKey`).
- `boilerplate-repository.md` and `standalone-axchatcloud.md`: two pages for a Claude that is asked for it at some
  later time, and for nobody before: how to go back to the clean point (the commit that closes step 3) and make a public
  boilerplate repository for any .NET project out of it; and how to make a small program of its own out of the
  axChatCloud of commit 70c3665c. Nothing of either is done here.
- `development-environment.md`: every tool of the development computer and how to set a new one up; the four
  folders side by side; where the keys and their backups are (section 2: the release key and the reports key, both
  backed up in `..\axkit-keys`); the three steps of a new or a second computer (section 4), whose check is `tools/new-computer.ps1 -Check`. The release key's commands:
  `commands.md` and the header of `tools/release-key.ps1`.

## Plans and the process

- `plan.md`: the direction, and what has been asked for and is not built yet; the order of the work is `road-to-6.1.md`.
- `pieces.md`: the specification of every primitive and component for the rebuild of release 6, what each key does in
  it and what is heard; decided with the maintainer on 2026-12-31 and not built.
- `src/AxKit.Core/Contracts` (code, not a page): the contract tables of release 6, its apps, windows, keys,
  commands with the tools of the connector, events with what one carries, sounds, alerts, refusals, kinds of value, connections, permissions, settings, files, numbers, pieces with their fixed
  words and the words with one meaning (`WordTable`: what a thing is called, and what it is not) as rows, printed as pages
  by their own `Page`; the notes are `src/AxKit.Core/notes/contracts.md`. The commands, the sounds and what an event
  carries are copies of today's judgements, and a row says whether the maintainer confirmed it.
- `pieces-measured.md`: what Windows, WinForms and NVDA were found to do under each piece, how it was found, what the
  new piece must do, how the bench proves it, and the source at commit 4dc32b25.
- `apps-of-7.md`: the apps of release 7 by letter, the architectural canon the maintainer confirmed on 2026-12-30,
  each with its core features and the code it comes from; axNetwork the one door to the network, axAI the one to AI.
- `spec/decisions.json`, the first file of the folder `spec` at the repository's top, where the specification is to
  stand: the register of decisions, one row a line, who decided what, when and why, and where it is held. The tables and
  pages of the canon say what is in force; the register says who fixed it. Each row has tags from the closed list at the
  top of the file: the apps, windows, pieces, tables and workflows whose change must read it. Where a table or
  page carries the decision, the row links to it and holds no answer, so that no row overrides it. `tools\decisions.ps1`
  searches it, adds to it and checks it; no row is written by hand, and none is deleted or reworded. An approved row is
  replaced only with the day of the maintainer's yes, and a contract row it leads to changes only with it.
  At its head stands the list of signposts, general questions that each lead to a whole table or page: a new contract
  table or file of `spec` gets one with it. `-Begin` puts its first copy in place, and `-Confirm` approves a candidate the maintainer confirmed as it stands.
- `spec/all-apps.md`: what holds in every app of release 6 and stands in no rule, piece or table: the names, starting
  and closing, files, what a program changes, the rules of the keys, colours, secrets, agreements, logs, installing,
  updating and uninstalling. One numbered row a fact; `AllAppsPageTests` holds the form.
- `spec/when-no-answer.md`: where to look, and with which command, when the register has no answer, before the maintainer
  is asked: the register in other words, the last point of the old program (the tag `before-clean-point`) with its
  changelog, the history of the commits, the items and kept answers, the conversation records; and what a find is worth.
- `spec/measurement-results.json` (by hand, one result a line): what was measured or found out about Windows, NVDA, the
  Store, GitHub and axKit and still means something for release 6: the day, what, how, the numbers with their units and
  what follows. What lies under one piece of a window is in `pieces-measured.md`; a limit axKit chose is a row of
  `NumberTable`. `MeasurementResultsTests` holds its members and that it names nothing private.
- `files-of-6.json`: every tracked file claimed for release 6 as new, kept with its reason, going with the step it is
  deleted in (3, or a later one with the kept tool that runs on it) and what takes its place, or open with its
  question; `tools\files-of-6.ps1` prints it and holds it. A new file under `src/AxKit.Core` needs its line there, in
  the change that adds it. Kept makes a file a candidate alone: `files-read.json` holds the reading of each kept file
  against the canon, written by the same script, and step 3 closes only when every one is read.
- `benchmark.json` (by hand: the three numbers of the time estimate, the six levels, the rules of a run, axKit's path
  of goals for a task of `taxonomy.json` it reaches in whole or in part, the runs of a person; `parametersConfirmed`
  and `levelsConfirmed` say whether the maintainer has confirmed them) and `docs/why/benchmark.json` with
  `docs/why/benchmark.md` (generated by `tools/benchmark.ps1` from it, the tasks of `taxonomy.json`,
  `goal-counts.json` and `workflow-record.json`): for each task a level and, where a path is written, its keys pressed,
  announcements and words heard (a lower bound) and an estimated time. The counts of a goal are never written by hand:
  `tools/AxAutomate` counts them into `goal-counts.json`. `BenchmarkTests` holds the file.
- `taxonomy.json` (by hand, in axKit's own words: the activities, the goals in a person's words, the tasks with their
  reach, where each goal of the window scripts is placed, and the closed lists of the ways, the rungs of help and the
  moments of asking for help) and `docs/why/goals.md` (generated by `tools/taxonomy.ps1`, for a reader by speech or
  on the web): every way to each goal and its lowest rung are computed from the scripts and the command inventory,
  never written. `taxonomy-baseline.json` (written by `tools/taxonomy.ps1 -Confirm` alone, the retired ids by hand)
  holds every id stable and the goals' count of each workflow placed whole. `TaxonomyTests` holds the file, the
  baseline and the page. The hierarchy was made from a private report that never enters the repository; only the
  hierarchy is public, and `PrivateSourceTests` holds it, the benchmark's data and every page of the site to none of
  the words that never leave that source.
- `road-to-6.md`: the decisions of release 6.0.0 that the code and the security record still cite: the maintainer's
  decisions of the audit of 2026-12-02 and the threat model (section 4) and the target dates (section 5); its plan
  sections were removed on 2026-12-21 and are in git's history.
- `road-to-6.1.md`: the plan of release 6.1, which takes over as the order of the work on the day 6.0.0 is released:
  the maintainer's frame of 2026-12-15, the four stages (speed, security and privacy as data, the faults of daily
  use, every question a list of answers), what is his to decide, and what left 6.1 and for which release.
- `local-help.md`: the plan of axHelp as a local assistant (the maintainer's decision of 2026-12-19): axHelp and
  every AI help on this computer, in place of Claude, and by his second word of that day perhaps with no neural
  network at all: what he said, the recommendation (a self-contained engine of rules and tables, a model only by a
  hand-over to axChatLocal), what exists to build on, the design (the kinds of request, a word index over axKit's own
  documents, a closed set of tools), the stages, the exam that measures it, and the decisions that are his. Deleted when the work is built and specified.
- `soundscapes.md`: the design and implementation notes of parameter-generated soundscapes (the maintainer's idea of
  2026-12-29): his idea in plain words, what the repository already decides about sound, the inventory of parameters,
  the mapping table and its checks, the generator, the screen reader's voice first, adaptation to the person, the
  command palette as choices in the place, the measurement, and his open questions; its public page is
  `docs/why/soundscapes.md`. Taken up by the sound design of 7; deleted when the work is built and specified.
- `removed.md`: what left the repository since the prune of 2026-12-28 (the maintainer's condition of 2026-12-29),
  each piece with its size, why it left, the commit of `main` that last held it, the one command that brings its files
  back and what would justify its return. A row is added in the commit that removes a piece.
- `working-process.md`: how a session and a batch of work run, from the brief to the pushed commit and its second look; what an agent may do; where each thing is the one source.
- `process.json`: the practices as data, the one statement of each, when tests, window checks and passes run among
  them: the moments of a change, and the steps of each, by an id of its own, with what sets it off, its exact steps,
  the rules it serves, what checks it (or "unheld"), who does it, its script and its measured time; the most gaps of
  each kind, which the judge of the core reads; and what was removed from the procedure with its cost and its reason.
  `tools\process.ps1` prints it as a page and its `-Check`, in the quick checks, holds it to the scripts and
  the hooks; `tools\chain.ps1` walks from a decision to its rule, its practice and its check, and each gap waits by name in `tools/Core/gaps.json`. A change to the procedure is made there first. Its moment "release" is the checklist of a release: each
  step says in `record` whether it is recorded by hand before the release, after the tag, or held by a script.
- `release-record.json` (written by `tools\release-steps.ps1 -Done`, never by hand; kept for good): for each release,
  its version and name, and one line per step of the checklist done by hand, with the day, the commit it was done at
  and what was seen or decided. `release.ps1` refuses while a step owed before the release is not recorded or a file
  under `src` changed after its record; `tools\session-start.ps1` names a step owed after the tag. A public file: no
  personal data, no report text, no secret.
- `core-graph.md` (written by `tools/Core/core-graph.ps1`): the decisions, the contract rows, the rules, the practices
  and the checks as one graph: what it proves and what it does not, its laws, its break-ins and its kinds. Its tables stand
  beside its code in `tools/Core`: `kinds.json`, `laws.json`, `break-ins.json` and `waiting.json`, what does not hold yet; `gaps.json` beside them is the list of `tools\chain.ps1`.
- `suite.md` (written by `tools/Core/core-graph.ps1`): all twenty-five apps, built or planned, each with its letter, its
  places and what each contract table says of it, and the steps that turn a planned app into one that is built. The steps
  are the walk of `tools/Core/break-ins.json`, which the checker makes on a copy and breaks at each step.
- `map.json`: the map of the repository: each place, what it holds, what it may refer to, who writes it, whether it
  is there or planned, and its decision. The rows of the apps in it are written by `tools/Core/core-graph.ps1` from `AppTable`. What goes at the removal is `files-of-6.json`'s alone.
- `rules.json`: the tree of axKit's guiding contracts. At its top the closed list of values (each with its statement
  and the documents of its principle); under them the closed list of rules (the bundle's rules of the root
  `CLAUDE.md`, the stack, the security and privacy rules, the procedure's), each under one value, with its kind,
  where it is stated, its layers (its tables, the data files that encode it, and the code it governs, as paths, or
  `none: <why>`), and everything other than a test class that holds it; a test class says what it holds on itself,
  `[Trait("Holds", "<id>")]`. Each contract names its tables under `files` (`ContractPagesTests`). Each rule is so held in five layers: principle, tables, checks, tooling, code.
  `tools\rules.ps1` prints the tree (`-Value`, `-Gaps`) and answers, before a check is pruned or merged, what it
  holds and what else holds the same (`-Holder`); its `-Check`, in the quick checks, holds the map both ways and the
  tree whole, and `RulesTreeTests` holds the tree among the tests.
- `planted-faults.json`: the planted faults, one entry for every holder `tools\rules.ps1 -List` names (care aside):
  the smallest change that breaks the rule, as data planted in a copy of the repository, the failure the holder must
  then show, and its proof (run, by hand, or not yet with the reason). `tools\planted-faults.ps1` plants and runs them
  at each round's end for the entries the round touched (`-Since`) and all of them at a release; its `-Check`, in the quick checks, holds the record to the map both ways.
- `measurements.json`: the measurements phase 3 of the framework is judged by (`framework.md` FW-7.6), one dated
  measurement a line, only ever appended, each with its commit and the processors' load: the shape of the code, what a
  new app of each window type writes itself, the counts of scripts, goals, checks and commands, and the starts of
  every app. Written by `tools\measure.ps1 -Write` (`-StartTimes` for the starts), never by hand; `tools\measure.ps1`
  prints the newest against the one before, and its `-Check`, in the quick checks, holds the file's form.
  `MeasureScriptTests` holds the script.
- The priorities list of the private management repository (`..\axkit-management\priorities`) is the one place for
  open work (root `CLAUDE.md`, rule 9); the asks list beside it (`..\axkit-management\asks`) for the steps only the
  maintainer takes, each tied to its item (`working-process.md` section 4).
- Dated records. A finished review, inventory, audit, plan or report is deleted once its results are in the code, a
  specification or the priorities list; the git history is the archive (the maintainer's word, 2026-11-17). A dated
  record says in its first lines what ends it, and goes when that has happened. The code names the findings of the
  security audit of 2026-10-24 by number (S-n); the audit is
  `git show ab8cf1b1:docs/axKit/security-audit-2026-10-24.md`.

## The repository's pages

- `README.md`, `CONTRIBUTING.md`, `SECURITY.md`, `GOVERNANCE.md`, `CODE_OF_CONDUCT.md`, `THIRD-PARTY-NOTICES.md`,
  `CHANGELOG.md` at the root; `NOTICE.md`, what axKit does, what each program under an access layer does and what is the
  user's, embedded in the app.
- The Menus section of each app's `user-guide.md` is written from the command inventory by `tools/guide-menus.ps1`, never
  by hand; `tools/pages.ps1` writes it with every other generated page.
- `PRIVACY.md`: everything axKit contacts. It changes in the same commit as any new network contact or program axKit
  starts (rule 8).
- `.github/`: the workflows and the pull request checklist.
- `.claude/skills/accessibility-review` (run on any change to a window, before it is pushed) and
  `.claude/skills/record-fixture` (axChatCloud's recordings).
