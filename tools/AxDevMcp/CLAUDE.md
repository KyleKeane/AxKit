# AxDevMcp, the development MCP

The two servers the agents that build axKit work through (`docs/axKit/dev-mcp.md`, ids DM-n): a development tool,
never part of axKit and never shipped, beside axKit Tools (the product's server under `src`, which it neither touches
nor calls). `AxDevMcp.exe dev` is the development server, for a contributor in its worktree; `AxDevMcp.exe
coordinator` the coordinator server, for the main session in the main checkout. Tests: `tests/AxDevMcp.Tests`.

## Pieces

- `Program.cs`: the one argument, then the server over standard input and output in UTF-8 until the input ends.
- `ToolTable.cs`: `docs/axKit/dev-mcp.json` read for one server, every field held to its closed list (`ToolTable.Kinds`,
  `Types`, `Sources`, `Roles`, `Places`); a table that breaks its form gives no server and says why (DM-2.5). A
  tool's `split` (`ToolSplit`, on a script tool whose one argument is of the type paths) names an extension and a
  second script: lint_scripts gives a `.ps1` path to `tools/script-lint.ps1 -Check` (which reads every script of the
  worktree, the given ones among them, since it takes no paths) and the rest to `tools/lint-scripts.ps1`.
- `DevServer.cs`: a server's calls. `Handle` answers `initialize` itself (this server's name and words, not axKit
  Tools') and hands every other line to AxKit.Core's `McpProtocol`, referenced, never copied. `Call` holds the place
  first (`PlaceOf`: a `.git` folder is the main checkout, a `.git` file a worktree, DM-3), then the table's tool and its
  arguments (`Unsafe`: no value that starts with a hyphen or a dash, U+2013 to U+2015, or holds a double quote or a
  line break; no word of a list that is rooted or holds a colon, DM-4.2), then runs
  the kind: a script, the unit's assignment, the brief, the report. `Answer` is a script's output, all or its last
  lines, its errors and its exit code (DM-4.3). `read_brief` adds the unit's report as it stands under
  `ReportSoFar`'s heading, read from the path `tools/assign.ps1` named, never one a caller gives. `try_proofs` runs
  `tools/test-proofs.ps1 -TryNew` and nothing else: the proofs the hand-back would try, before it.
- `Serve` (DM-4.3): one reader thread and one worker. The reader acts on `notifications/cancelled` (the running call's
  `RunningCall.Stop`, or a waiting id dropped) and answers `ping` at once; every other line goes to the worker, which
  answers in order. Answers and notices go out through one writer under one lock. `Handle` alone, as the tests call
  it, has no notices and no cancel.
- `ProgressNotices` (in `DevServer.cs`): a call's `notifications/progress` when its request carried a token; `Line`
  from the output's reader, `Tick` at each step of the wait; `NoticeEvery` and `LineNoticeAfter` (30 s, 5 s) are the
  server's, shorter in `ProgressTests`.
- `ScriptRun.cs`: Windows' own `powershell.exe -NoProfile -ExecutionPolicy Bypass -File <script> <words>` by an
  argument list, in the working folder, its standard input closed, its output read as it comes, waited for in steps
  of 200 ms so that a build server the script left running does not hold the answer (DM-4.1); a cancel on the
  development server kills the script's process tree, tried again at each step until it has ended (`StoppedExit`,
  -1), and one before the start starts nothing; on the coordinator server a cancel drops the answer alone (DM-4.3).
- `UsageLog.cs`: one JSON line for every tool call (time, server, tool, agent, unit, milliseconds, exit code, error,
  `cancelled` for a script the client's cancel stopped, `dropped` for a call cancelled before its turn, which
  `Work` logs with no exit code; never an argument's value) in `%TEMP%\axkit-work\usage-dev-mcp.jsonl`, never the management repository;
  `AXDEV_USAGE_LOG` names another file (the tests' scratch one). A file another server holds is tried again for up to
  two seconds; any other failure drops the line and fails no call (DM-11).
- The table is read from the main checkout (`DevServer.MainCheckoutOf`, DM-3.1), never the worktree's copy. Before a
  development server's script runs, `Uncommitted` asks git whether the script, the `tools/*.ps1` it dot-sources and
  the table differ from the worktree's commit, and refuses the call when they do (DM-4.5); git is
  `ScriptRun.GitPath`, found on the PATH once, never in the working folder. Every path the client gives (`file`,
  `paths`) stays inside the working folder, or under the argument's `outside` folder of `ToolTable.OutsideFolders`
  (`Outside`, DM-4.4). These hold the tools, not the worktree's own code that several tools build and run (DM-10.4).
- The tool `flag_friction` runs `tools/flag-friction.ps1`, which appends one line to the frictions file beside the
  unit's report and writes nothing else (DM-5.12): the way an agent asks for a tool, in place of building a helper.
  Its kind related, with `item` (a plan item's title), notes work of the plan the unit touches; the coordinator
  answers every flag and note with `tools/intake.ps1`, and the bring refuses while one has none.

## Gotchas

- `powershell.exe -File` passes each word as a string and reads a word that starts with a hyphen as a parameter's
  name: a list for a script that splits commas itself (`test.ps1 -Class`, `commit.ps1 -Test`) is one joined word
  (`joined`), and one for a parameter that takes the remaining words is given word by word (`list`, an empty
  parameter). `commit.ps1 -Paths` splits nothing, so the server gives it one path (DM-10.1).
- The unit taken is kept in the server's memory alone: a server started again takes it again through
  `next_assignment`, and `tools/assign.ps1` decides what it gives: every call runs `-Next` again, which gives the
  same unit back to the same worktree and writes nothing; none forgets the kept unit (DM-5.1).
- The tests' stand-in repositories are real git repositories (a main checkout and a worktree of it), since DM-4.5
  asks git; a file a test changes after the stand-in's commit refuses the tools that read it.
- `tools/outside-calls.ps1` reads `src` alone: the `Outside call, program, ...` comment on the start in `ScriptRun.cs`
  follows the form of rule 8 and is not on its page.
- A call waits for its script's end: a run of tests or a hand-back takes minutes. Progress notices keep it alive only
  when the client sent a token; the outer limit is the client's `MCP_TOOL_TIMEOUT` (DM-10.2).
- A refusal of an argument says its name, the rule and how to say it instead (DM-4.2): a new refusal does the same.
