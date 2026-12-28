# The development MCP: the servers the agents that build axKit work through

The development MCP is a program of the repository's tools, never part of axKit and never shipped: `tools/AxDevMcp`,
two servers by its one argument. It stands beside axKit Tools (`docs/axKit/mcp.md`), which is the product's door to
the user's windows, and shares nothing with it but the protocol's code (`AxKit.Core/Mcp/McpProtocol`). Its ids are
DM-n. The maintainer's decisions of 2026-12-26 (the ecosystem sprint, steps 5, 5b and 5c) are its source.

## 1. The principle

- DM-1.1 **A tool is one script underneath.** Every tool of either server runs one script of the repository, the
  same script a person or the coordinator runs by hand, so that the data stores stay one (the priorities list, the
  units, the hand-back records, the proposals): the server keeps nothing of its own but the unit a contributor took
  (DM-5.1), in its memory. Two tools run no script: reading the brief and writing the report (DM-5.2, DM-5.9), each
  held to the files the unit names.
- DM-1.2 **Two servers, two configurations.** `AxDevMcp.exe dev` is the development server, for a contributor (a
  local coding agent given one unit in a worktree of its own); `AxDevMcp.exe coordinator` is the coordinator server,
  for the main session alone, holding only the privileged tools (bring, commit, push, the list's writes, the units'
  administration, the proposals). A contributor's configuration lists the development server alone
  (`tools/contributor.ps1`, DM-7), so that no role check is needed; the coordinator's lists both. Nothing of the
  coordinator server is written into the repository's own MCP configuration.
- DM-1.3 **The place decides, as the hand-back does.** The development server refuses every call in the main
  checkout; the coordinator server refuses every call anywhere else (DM-3). No wrapper keeps the coordinator from
  building: a builder's tools simply do not run in the main checkout, as `tools/hand-back.ps1` does not.
- DM-1.4 **The table first.** What a server offers is `docs/axKit/dev-mcp.json` (DM-2), read at the server's start
  from the main checkout (DM-3.1), never from a worktree a contributor can edit; a tool that is not in the table does
  not exist. The table is held to the toolbox both ways (DM-9.4) and to the
  servers by the tests of `tests/AxDevMcp.Tests` (DM-9).
- DM-1.5 **Tools used, friction flagged, nothing built on the side** (the maintainer's word of 2026-12-26). The server's
  words and its tools' descriptions lead a contributor to the tools where one does the step, and to flag in one call
  (DM-5.12) a step that was awkward, repeated, brittle or wanted a tool that is not there, rather than build a helper
  of its own; the coordinator reads the flags with the report and decides what becomes a tool, so that a new tool
  answers a measured need and no abstraction is made that simple tools already do. Every call is counted (DM-11), so
  that what is used, what is not and what costs time is seen, and the tools are adapted to it.

## 2. The table

- DM-2.1 `docs/axKit/dev-mcp.json` holds, under `servers`, `dev` and `coordinator`, each with the name its
  configuration gives it (`axdev`, `axcoord`), the place it runs in (`worktree`, `main`), the words it gives a client
  at `initialize`, and its tools. A tool has: `name`; `description`, the sentence an agent reads; `role`, one of the
  words of the roles (owner, coordinator, builder, writer, reviewer, surveyor); `kind` (DM-2.2); `script`, the path
  from the repository's top (null for the kinds that run none); `fixed`, words given first, as written; `fills`, each
  a parameter and the server's value it takes (`from`: agent, role, worktree, unit, brief, unitFile, report, item);
  `args`, what the client gives (DM-2.3); and `output`, `whole` or `last` with `lines`, the number of the output's
  last lines returned.
- DM-2.2 The kinds, a closed list: `script` (run the script, DM-4); `assignment` (run the script and keep the unit
  its one JSON line names, DM-5.1); `brief` (read the brief and the unit file, DM-5.2); `report` (write the report,
  DM-5.9).
- DM-2.3 An argument has `name`, `type`, `required`, `parameter` (the word put before the value, a script's
  parameter such as `-Class` or a verb such as `apply`; empty for a value given alone) and `description`. The types,
  a closed list: `text` (one value), `number` (a whole number of zero or more), `switch` (true gives the parameter
  alone, false nothing), `list` (each value its own argument, after the parameter when there is one), `joined` (the
  values as one argument, joined with commas, for the scripts that split it, such as `test.ps1 -Class`), `file` (an
  existing file inside the working folder, never a folder; with `under`, a file inside that folder of the working
  folder) and `paths` (a list of files, folders or apps' names, each inside the working folder, each its own argument).
  Every argument that names a file is a `file` or `paths`, never a `text`, so that DM-4.4 holds it. An argument of
  the type `file` may name `outside`, the one folder outside the working folder it may also name, from a closed list
  (`ToolTable.OutsideFolders`: `%TEMP%\axkit-work`, the outputs folder where the coordinator's body files live).
- DM-2.4 `notServed` names every script whose `.ROLE` says `For: builder` and that no tool of the development
  server runs, each with why; `awaited` names a script a tool runs that is not yet in the repository, each with why,
  and is emptied when the script arrives (DM-9.4).
- DM-2.5 A table that does not read, or breaks DM-2.1 to DM-2.3 (a name twice, a kind, type, role or source off its
  list, a script missing for a kind that runs one), offers no tool, and every call is answered with why.

## 3. The place

- DM-3.1 The working folder is the server's own, the folder it was started in, which is a repository's top: every
  script runs in it. The table is read from the main checkout of that repository: the working folder itself when it
  is the main checkout, else the folder holding the git folder its `.git` file names (`DevServer.MainCheckoutOf`); a
  working folder whose main checkout cannot be found has no table.
- DM-3.2 The main checkout is the folder whose `.git` is a folder; a worktree's `.git` is a file naming its git
  folder, git's own mark of a linked worktree (the same fact `tools/hand-back.ps1` asks git for: its git folder is
  then not the common one). A working folder with no `.git` is neither, and both servers refuse there.
- DM-3.3 The development server answers `initialize` and `tools/list` anywhere and refuses every call outside a
  worktree: "The development server works in a builder's worktree, and <folder> is the main checkout: no call runs
  here." The coordinator server refuses every call outside the main checkout: "The coordinator server works in the
  main checkout alone, and <folder> is not it: no call runs here."

## 4. A call

- DM-4.1 A tool of the kinds `script` and `assignment` runs Windows' own `powershell.exe` (by its full path under the
  system folder) with `-NoProfile -ExecutionPolicy Bypass -File <script> <words>`, in the working folder, the words
  passed as an argument list, never a command string: first `fixed`, then `fills`, then the client's arguments in
  the table's order.
- DM-4.2 A value the client gives never starts with a hyphen, an en dash, an em dash or a horizontal bar (U+002D,
  U+2013, U+2014, U+2015, each of which PowerShell may read as a parameter's mark) and holds no double quote and no
  line break, since `powershell.exe -File` would read the first as a parameter of its own and does not keep the
  others; a value of a list argument (`list`, `joined`) is also refused when it is rooted or holds a colon, so that no
  word of a list names a path; such a call is refused before anything runs, naming the argument. An argument the table does not name, a required one missing, or
  a value of another type is refused the same way. Each refusal says the argument's name, the rule it broke and how to
  say it instead (for a double quote: "use single quotes or none"; for an argument the tool does not take, the
  arguments it does; for a missing one, its description), since a contributor in pilot round one (2026-12-27) had a
  call refused and found the way only by trying again.
- DM-4.3 The answer is the script's standard output as it wrote it (all of it, or its last lines with how many were
  left out), then its standard error under "Standard error:", then "Exit code: <n>."; an exit code other than 0 makes
  the answer an error. A script's refusal comes back word for word. The output is read as it comes, and while the
  script runs, a call whose request carries `params._meta.progressToken` is sent MCP's `notifications/progress`
  (that token, a `progress` number that grows by one with each notice, and a `message`: the script's newest line of
  output, trimmed, its control characters left out, cut to 200 characters) once for a new line no sooner than 5
  seconds after the last notice, and at least every 30 seconds whatever the script writes; a request without a token
  is sent nothing extra. The notices go out on the same standard output as the answers, one JSON line each, through
  one writer under one lock, so that none falls inside an answer's line, and the answer comes last. The requests are
  answered one at a time, in order, while the server goes on reading: a `notifications/cancelled` for the running
  call sends it no answer and no more notices, and on the development server stops its script, with the processes of
  its tree still running, and logs the call with the exit code -1 (DM-11.1), so that the next request is not held
  behind work nobody waits for; on the coordinator server the script runs to its end and is logged as any call, since
  a bring, a commit or a push stopped halfway would leave the main checkout half written; one for a request still
  waiting its turn drops it unanswered, its script never started; a `ping` is answered at once.
- DM-4.4 A path the client gives (`file`, `paths`) is refused before anything runs, naming the argument, when it is
  rooted, holds a drive or a colon, or resolves outside the working folder (`..` included): "... is outside the
  working folder: a tool reads only the files of the repository it serves." A `file` argument with `outside` (DM-2.3)
  may also name a file under that folder, the folder resolved from the environment and the path held under it after
  resolving (`..` included); it is given to the script by its full path.
- DM-4.5 The development server runs only the scripts of the commit its worktree stands on. Before a tool of the kinds
  `script` and `assignment` runs, it asks git (`git status --porcelain --` the paths) whether the tool's script, each
  `tools/*.ps1` it dot-sources (and theirs, in turn) and `docs/axKit/dev-mcp.json` differ from that commit or are not
  in it; when one does, the call is refused in one line: "The tool <name> runs the scripts of the commit this
  worktree stands on, and <paths> differ from it: no call runs until they are as committed." A git that does not
  answer refuses the call the same way; git is found by its full path on the PATH, once, leaving out the working
  folder and any entry that is not a full path, and no git found refuses every such call. The coordinator server, in
  the main checkout, asks nothing of the kind. This holds the script a tool starts and what it dot-sources, nothing
  more: what that script starts with `&` or builds is the worktree's own (DM-10.4).

## 5. The development server's tools

- DM-5.1 `next_assignment` runs `tools/assign.ps1 -Next -Role <role> -Agent <id> -Worktree <working folder>`
  (unit 22's contract): exit 0 with one JSON line `{"unit","brief","unitFile","report","takenAt"}`, which the server
  keeps as the contributor's unit; exit 3 with `{"unit":null,"why"}`, answered with the why, not an error; exit 1,
  an error with the script's words. The id is the variable `AXDEV_AGENT` of the server's start and the role
  `AXDEV_ROLE` (builder when it is not set), both written by `tools/contributor.ps1`; without an id the call is
  refused. Every call runs `-Next` again, a unit kept included: the contract gives the same unit back to the same
  worktree and writes nothing, so its answer is what the server keeps; another unit replaces the kept one, and an
  answer of none (exit 3) forgets it. A failure (exit 1) changes nothing kept.
- DM-5.2 `read_brief` gives the brief and the unit file as text, from the paths the unit named, and then the unit's
  report as it stands when there is one (the report path `assign.ps1` gave, under a heading that says it is the report
  written so far), so that a contributor carrying a unit on reads what the first wrote; it takes no argument.
- DM-5.3 `show` runs `tools/show.ps1` (`-Spec`, `-Heading`, `-Lines`, `-Entry` with their words).
- DM-5.4 `read_item` runs `tools/item.ps1 find -Words <the unit file's item>`, the list's read-only form.
- DM-5.5 `touches` runs `tools/touches.ps1` (`-Changed`, or the files given).
- DM-5.6 `run_tests` runs `test.ps1 -Only <project> [-Class <words>]`, through its own queue of test runs.
- DM-5.7 `lint_scripts` runs `tools/lint-scripts.ps1` on the window scripts given, and for a `.ps1` path among them
  `tools/script-lint.ps1 -Check` (ASCII and the parse, over the worktree's scripts; the path itself only checked to be a
  file of the worktree): the table's `split` on the row, one extension and one script, which `ToolTableTests` pins.
- DM-5.8 `run_scripts` runs `tools/run-scripts.ps1` on one window script, a file under `tests/scripts`, never a
  folder.
- DM-5.9 `write_report` writes the text, as UTF-8, to the report path the unit named and nowhere else.
- DM-5.10 `hand_back` runs `tools/hand-back.ps1 -Unit <unit file> -Report <report>`; its answer, when it refuses,
  carries under each failing check the lines of that check's file that name the fault (at most 15 a check and 60 in
  all, each cut to 300 characters, the profile folder as %USERPROFILE%), so that a contributor who cannot read the
  file sees why.
- DM-5.11 Every tool but `next_assignment` that needs the unit refuses until one is taken: "Take a unit first:
  next_assignment."
- DM-5.12 `flag_friction` runs `tools/flag-friction.ps1 -Unit <unit> -Agent <id> -Report <report> -Kind <kind>
  -Words <one line> [-Steps <one line>]`, the kind one of awkward, repeated, brittle, missing-tool: one JSON line
  (time, unit, agent, kind, words, steps) appended to the frictions file beside the unit's report (the report's path
  without `.md`, then `.frictions.jsonl`). It writes no list. Its description says to flag in one call and go on, and
  never to build a tool or helper. It also takes the kind related with its argument `item`, the words of a plan item's
  title (required for related, refused for the other kinds); the line then has the field item after kind. A
  contributor whose unit touches work planned or underway elsewhere reads the plan's items (`..\axkit-management\
  priorities`, read-only) and notes each relation in one call; it never edits the plan. The coordinator answers each
  flag and note with `tools/intake.ps1`, and the bring refuses a unit while one has no answer.
- DM-5.13 `changes` runs `tools/changes.ps1 -Unit <unit file> [-Diff <file>]`, a read of the worktree's own changes
  for a contributor who has no shell: one line a file changed since the unit's base (added, changed, deleted or
  renamed, with its lines added and taken), committed or not, untracked ones included; with `diff`, the diff of that
  one file, which must still be there. It writes nothing.
- DM-5.14 `write_pages` runs `tools/pages.ps1` with no switch: every generated page written again, the last 40 lines
  of its answer given. A unit that changes what a page is written from runs it before `hand_back`, whose pages check
  refuses a stale page; it takes no argument.
- DM-5.15 `try_proofs` runs `tools/test-proofs.ps1 -TryNew`: the entries of `docs/axKit/test-proofs.json` the work
  added or changed, and each naming a test method it added or changed, planted in a copy and their tests seen to fail,
  the same set the hand-back tries (one place chooses them), so that a contributor sees its new test fail on its fault
  before `hand_back`; it takes no argument. The one new tool of the co-design round of 2026-12-27, because no other ran
  a proof before the hand-back's half hour of checks (the maintainer's words of that day: improve what we have first).

## 6. The coordinator server's tools

- DM-6.1 `bring` (`tools/bring.ps1`), `commit` (`tools/commit.ps1`, its parameters as named arguments), `push`
  (`tools/push-and-watch.ps1`), `item_new`, `item_note`, `item_done` and `ask` (`tools/item.ps1` new, note, done,
  ask), `assign_status`, `assign_release`, `assign_expire` and `assign_refuse` (`tools/assign.ps1` -Status,
  -Release, -Expire, -Refuse), `proposals` (`tools/proposals.ps1`).
- DM-6.2 The coordinator server is for the main session alone: it is never in a configuration `tools/contributor.ps1`
  writes, nor in the repository's MCP configuration.

## 7. Starting a contributor

- DM-7.1 `tools/contributor.ps1 -Worktree <path> -Model <sonnet|opus> -Agent <id> -Out <file> [-Prompt <file>]`, from
  the main checkout, for an existing worktree the coordinator made (the plan's priorities and builds folders there,
  else refused): it writes the contributor's prompt, `<id>.prompt.md` beside the configuration, from the standing
  words held once in the script, the entry lists of `tools/hand-back-record.ps1` and the builder tools of
  `docs/axKit/dev-mcp.json` (a tool the words name that the table lacks refuses the start; `-Prompt` adds its file's
  text after the words, never in their place), builds `tools/AxDevMcp` into a scratch folder
  of the contributor's own (`%TEMP%\axkit-scratch\axdevmcp-<agent id>`), so that contributors started one after
  another never build over a server that runs, writes the contributor's MCP configuration (the development server alone, the
  variables `AXDEV_AGENT`, `AXDEV_ROLE` and `AXKIT_CONTRIBUTOR`) and its settings file to the work folder, and starts
  `claude -p --model <model> --permission-mode dontAsk --restricted --settings <file> --add-dir <plan>\priorities
  <plan>\builds --mcp-config <file> --strict-mcp-config --tools Read,Edit,Write,Grep,Glob,ToolSearch --allowedTools
  mcp__axdev__*` in the worktree, the prompt on its standard input and its output to the file, with
  `MCP_TOOL_TIMEOUT` (three hours), `AXKIT_CONTRIBUTOR` and `AXDEV_ROLE` in its environment.
- DM-7.1a The bounds (the maintainer's decision of 2026-12-27: "harden all of these rules to get the contributor
  tightly constrained and scoped only to do what we want it to be able to do"; the whole plan readable so that a
  contributor can note related work). `--tools` is an allow-list of the built-in tools: no shell, no agent, no web,
  no notification, no schedule. `--restricted` loads no user, project or local settings, so no hook and no allow
  rule of the repository reaches it. The settings file allows Read and Edit of the worktree, Read of the plan's
  `priorities` and `builds`, and the development server's tools; it denies Edit of the worktree's `.git` and
  `.claude`, Edit of the whole plan, and Read of the plan's `.process` and of `axkit-keys`; its one hook is the
  guard's, the main checkout's `tools\hooks\claude-guard.ps1` by its full path. A contributor's hand-back refuses a
  changed or removed line of an entry list the unit's files do not name (entries are only added to). The code a
  contributor writes and runs through the server's tools (its tests, DM-10.4) is not held by these bounds. The proof
  of 2026-12-27 (a stand-in contributor told to try each bound) found each held, and the session offered no tool
  beyond these.
- DM-7.2 `-Print` writes the configuration and the settings and prints the command line, building and starting
  nothing: the tests use it, and no test starts Claude Code (a stand-in `claude` on the PATH holds the start).

## 8. The guard

- DM-8.1 The guard (`tools/hooks/claude-guard.ps1`) reads shell commands, and its matcher does not name the servers'
  tools: until the proposal for the maintainer (`tools/proposals.ps1`) is applied, the guard sees no call of either
  server, and none of its rows holds one. The proposal widens the matcher to both servers and judges each call as the
  command line its tool stands for, its tool read from the main checkout's table (DM-3.1), so that a tool added to a
  worktree's copy of the table is refused as one the table does not have. Until it is applied, what holds the
  servers is this: the coordinator server is in no configuration but the main session's (DM-6.2); the development
  server runs only the tools of the main checkout's table, starts only committed scripts with their committed
  dot-sources (DM-4.5), and gives them only paths inside its worktree (DM-4.4). None of this bounds what a contributor's own code does when its tests run (DM-10.4).

## 9. The checks

- DM-9.1 A test drives the development server over standard input as a client would, through a stand-in unit from
  `next_assignment` to `hand_back`, with stand-in scripts that write back the words they were given.
- DM-9.2 Tests make a bring, a commit and a push through the coordinator server with stand-in scripts, their
  refusals passed back word for word.
- DM-9.3 A test holds that no configuration `tools/contributor.ps1` writes names the coordinator server, and that a
  call on the development server from the main checkout is refused (and one on the coordinator server from a
  worktree).
- DM-9.4 A test holds the table to the toolbox both ways: every script whose `.ROLE` says `For: builder` is a tool of
  the development server or in `notServed` with why; every tool's script exists, under `tools` or the top, or is in
  `awaited`, and an awaited script that has arrived fails until it is taken off.
- DM-9.5 Tests hold the table's form (DM-2.5) and the refusals of DM-4.2.
- DM-9.6 Tests hold the frictions file's line (DM-5.12) and the usage log's lines (DM-11), on a scratch folder: one
  line a call, no argument's value in it, a log held by another writer still getting its line, and a log that cannot
  be written failing no call.
- DM-9.7 Tests hold DM-4.4 (a full path and a `..\..\` path refused for each argument that names a file), DM-4.5 (a
  changed script, a changed script it dot-sources and a changed table each refuse the call, the table read from the
  main checkout) and DM-5.1's unit given back, on stand-in repositories made with git (a main checkout and a worktree
  of it).
- DM-9.8 Tests drive the server over its streams with a stand-in script that prints a line, waits and prints another
  (`ProgressTests`): with a token, notices with growing numbers and the script's lines, then the whole answer last;
  without one, the answer alone; a cancel stops the script and the program it started, the call unanswered, and the
  next request answered; a waiting request cancelled is dropped, its script never started; on the coordinator server
  a cancelled call's script runs to its end; a call cancelled before its start starts nothing; the notices' intervals
  and their cut message. A test holds the words of a refusal (DM-4.2).

## 10. Limits

- DM-10.1 A value with a double quote or a line break cannot be given (DM-4.2): a commit's body goes in a file
  (`body_file`), and `commit.ps1 -Paths` takes one path through the server, since that script does not split its
  paths on commas as it does its tests.
- DM-10.2 A call waits for its script's end, however long: a run of tests or a hand-back can take many minutes. The
  progress notices of DM-4.3 keep such a call alive against a client's idle limit, and the outer limit is the client's
  own, the variable `MCP_TOOL_TIMEOUT` that `tools/contributor.ps1` sets for the contributor's Claude Code. Why: in
  pilot round one (2026-12-27) a hand-back ran 33 minutes and sent nothing, and Claude Code ended the call at 30
  ("hand_back sent no progress for 1800s and aborted with no result"), so the contributor never read the one thing the
  hand-back refused; the script ran on to its end, and the contributor's next call waited behind it.
- DM-10.3 The scripts' output is read as UTF-8; they are ASCII (`tools/script-lint.ps1`), and what they print of a
  file is that file's text.
- DM-10.4 Several tools run the worktree's own code, which the contributor wrote: `run_tests` builds and runs its
  tests and whatever they reach; `hand_back` does the same and more; `touches` starts the worktree's
  `tools/pages.ps1` with `&` and builds; `lint_scripts` and `run_scripts` build AxAutomate and the apps from the
  worktree. All of it runs as the user. The list of tools is no boundary against that code; the boundary is the review at the
  bring, where the coordinator reads the diff before anything comes to main. axKit's threat model is not against code
  running as the user (`docs/axKit/threat-model.md`).
- DM-10.5 A unit loses each tool of the kinds `script` and `assignment` whose DM-4.5 set its files meet: the tool's
  script, its split's script, each `tools/*.ps1` they dot-source (a line that starts with a dot and a space; a script
  a script starts with `&` is not in the set) and theirs in turn, and `docs/axKit/dev-mcp.json`; `hand_back` only when
  `tools/hand-back.ps1`'s own set is met. DM-4.5 refuses the call of such a tool while the files differ from the
  commit. A unit that loses `run_tests` or `hand_back` is for a builder of the coordinator's, never a contributor.
  `tools/brief.ps1` names each lost tool on a coordinator line before the prompt and writes `"contributor": false` in
  the unit file (`true` otherwise); `tools/assign.ps1 -Next` holds the routing: it passes over such a unit to the
  next ready one, names it when none other is ready, and `-Status` shows it as "ready, for a builder".

## 11. The usage log

- DM-11.1 Each server appends one JSON line for every tool call, answered or refused: `time` (UTC), `server`, `tool`,
  `agent` (the contributor's id, or null), `unit` (when one is taken, else null), `ms` (the call's milliseconds),
  `exit` (the script's exit code, -1 for a script the client's cancel stopped, or null when no script ran) and
  `error` (whether the answer is an error, true for a call the development server's cancel stopped), `cancelled`
  (true for a call whose script the development server's cancel stopped; false on the coordinator's server, whose
  cancel stops no script) and `dropped` (true on the line written for a tool call cancelled while it waited its turn,
  DM-4.3: no script ran, `exit` null, `ms` 0); never an argument's value. A request that is no tool call has no line.
- DM-11.2 The file is `%TEMP%\axkit-work\usage-dev-mcp.jsonl`, the outputs folder, never the management repository,
  which an agent does not touch; the coordinator reads it there. The variable `AXDEV_USAGE_LOG` names another file
  (the tests', on a scratch folder).
- DM-11.3 A log that cannot be written fails no call. A write that finds the file held by another writer (servers
  running side by side) is tried again for up to two seconds, so that no line is lost to a neighbour; any other
  failure drops the line.
