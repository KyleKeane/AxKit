# The intake's fixtures

Made-up records in the shapes `tools/intake.ps1` reads, for `IntakeScriptTests` and `BringScriptTests`; nothing here
is a real record, and no path, name or address is anyone's. A test copies the folder to a scratch folder first and
writes the report's path into the record there.

| File | Shape of | What it plants |
| :-- | :-- | :-- |
| `hand-back/agent-x.json` | a hand-back record (`tools/hand-back.ps1`) | unit u7, refused on its checks files and test-1 |
| `hand-back/agent-x/files.txt`, `test-1.txt` | the outputs of those two checks | two files outside the unit's; one failing test |
| `hand-back/agent-y.json` | a record of another unit, u8 | nothing of u7 |
| `reports/u7.md` | a builder's report | its three parts read by the page, two parts it leaves out |
| `reports/u7.frictions.jsonl` | the frictions file (`tools/flag-friction.ps1`) | a flag (repeated), a note (related), a flag (missing-tool) |
| `reports/u7.answers.jsonl` | the answers file (`tools/intake.ps1 -Answer`) | the first flag answered by an item |
| `usage.jsonl` | the development server's usage log (DM-11) | six calls of u7 (show 3, run_tests 2, touches 1; one failed; the longest run_tests, 184.3 s), one of u8, one with no unit |
