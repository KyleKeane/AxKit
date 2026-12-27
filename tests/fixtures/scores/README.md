# The pilot's scores' fixtures

Made-up records in the shapes `tools/scores.ps1 -All -From <this folder>` reads, for `ScoresScriptTests`; nothing
here is a real record, and no path, name or address is anyone's.

| File | Shape of | What it plants |
| :-- | :-- | :-- |
| `usage-dev-mcp.jsonl` | the development MCP's usage log | the calls of four contributors' units in order, a call with no unit, a call of the coordinator server, a unit before the moment counted, a line that does not read |
| `reports/*.frictions.jsonl` | the contributors' flags | one awkward flag of u1-alpha, an awkward and a brittle flag of u2-beta, one flag before the moment counted |
| `hand-back/` | the hand-back records | each unit's last verdict; a passed fault-1 (u1-alpha, u4-delta) or proofs-try (u3-gamma), a check faults that is no try (u5-epsilon) |
| `axkit-brought.json` | the record of brings | u1-alpha, u3-gamma and u4-delta brought, u2-beta brought and settled by hand, u5-epsilon not brought |
| `units/` | the unit files | each unit's model and type |

The units, with `-Since 2026-12-01`:

- u1-alpha (c1): every server step, its first hand-back held, a fault seen to fail, brought.
- u2-beta (c2): no run of the tests through the server, its hand-back held at the third call, brought and settled by hand.
- u3-gamma: a builder of the coordinator's, no usage line: its record alone, a proof tried, brought.
- u4-delta (c4): the outcomes of u1-alpha with more than twice its calls, and a hand-back call refused before its script ran.
- u5-epsilon (c5): every server step, its hand-back held at the second call, not brought.
- u0-old (c0): before the moment counted.
