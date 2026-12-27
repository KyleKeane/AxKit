# The friction review's fixtures

Made-up records in the shapes `tools/frictions.ps1 -Inventory -From <this folder>` reads, for `FrictionsScriptTests`;
nothing here is a real conversation or a real record, and no path, name or address is anyone's.

| File | Shape of | What it plants |
| :-- | :-- | :-- |
| `projects/session-one.jsonl` | a coordinator's session transcript (compact JSON lines) | a guard refusal (and an older one before the moment counted), a permission refusal, two calls made again after an error, a `git reset` and a script written in the work folder, a bring that failed and a look that did not count, rescue words inside a string that do not count |
| `projects/session-one/subagents/agent-a1.jsonl` | a builder's transcript | a guard refusal, a worktree agent's refusal by Claude Code, an edit made again after its error |
| `times.jsonl` | the log of times | one wait at a slot, one before the moment counted, a line that does not read |
| `hand-back/` | the hand-back records and the hook's counts (`refusals/`) | one refused record, one ok, one count of refusals |
| `axkit-brought.json` | the record of brings | one bring settled here, one by hand, one past the gate by -NoHandBack |
| `gh-runs.json` | what `gh run list --json` prints | one failed run, one before the moment counted |
| `usage-dev-mcp.jsonl` | the development MCP's usage log | two contributors' units: u5-made-up with every server step, a failed test run and a hand-back held at its second call; u6-made-up with three of the five steps and a hand-back held at once; a call of the coordinator server; a failed call before the moment counted; a line that does not read |
| `reports/*.frictions.jsonl` | the contributors' flags | awkward by two agents (recurring), one brittle, one missing-tool, one repeated before the moment counted, a line that does not read |

The counts the tests expect, with `-Since 2026-12-01`: guard-refusal 2, permission-refusal 2, tool-retried 3,
hand-back-refused 2, bring-refused 3, red-build 1, slot-wait 1, coordinator-rescue 2, tool-failed 2, awkward 2,
repeated 0, brittle 1, missing-tool 1; without it, tool-failed 3 and repeated 1.
