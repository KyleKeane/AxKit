---
name: alignment-pass
description: Walk the lines of tools\trace.ps1 -Check over axKit's real priorities list and bring items, spec ids and decided sentences into agreement, one line at a time: every open item of 6.1 to 6.5 with Release, Stage, Order, Next step, Component and a "Done when" line, each Where-it-is-written naming a spec id that exists, each decided-not-built sentence tied to an item. Use after wave 1 of the tooling plan, before a stage closes, or when the trace check names faults. Readers alone; the coordinator writes.
---

# Alignment pass

The plan of 2026-12-25 ties each open item of the work in 6 to the spec it comes from and the line that says it is finished, so that "the right text file" is never searched for by hand. `tools\trace.ps1` prints the faults; this pass mends them. This skill advises and grants nothing, and it changes no spec by guesswork: a decision is the maintainer's, and a sentence of his is quoted, not paraphrased.

## The worklist

1. Run it to a file (never `*>`) and read the last line and the faults, not the file whole:
   `.\tools\to-file.ps1 $env:TEMP\axkit-work\trace-<day>.txt .\tools\trace.ps1 -Check`.
   `.\tools\trace.ps1` alone prints, by stage, each open item with its spec ids and its "Done when".
   `.\tools\trace.ps1 -Gate <stage>` asks whether a stage may close.
   With no list beside the clone (GitHub) it says so and passes; the pass runs on the maintainer's computer.
2. Each line is one fault, with an item or a file. The kinds:
   - an open item of 6.1 to 6.5 lacks Release, Stage, Order, Next step or Component;
   - an Order is held twice in a stage;
   - "Where it is written" names no spec id that `show.ps1 -Spec` finds (for the component development-tools, a path that exists);
   - the Notes hold no line "Done when:";
   - a "decided and not built" or "decided, not built" sentence in `docs` stands under a spec id or heading that no open item names;
   - an item waits on an open item of a later stage.

## Readers

3. Split the worklist by stage or by app into pieces that touch different items; one reader agent per piece, read-only (no Edit, no `item.ps1` write forms): each reads the item, the spec section it names (`docs\ax<Name>\SPEC.md` or `docs\axKit\SPEC.md`) and the decided sentence, and writes proposals to a file under `%TEMP%\axkit-work\alignment-<piece>.json`:
   - for a missing field: the value and the reason, from the item's own notes or the plan (`docs/axKit/plan.md`, `road-to-6.1.md`);
   - for a missing "Done when": one sentence a hearing, a test or a check can settle, never "is better";
   - for a spec id: the id the item really belongs to, with the line quoted from the spec;
   - for a decided sentence with no item: the item to write (title, component, stage, done when), or "the sentence is built" with the commit or test that shows it.
   A reader decides nothing about order that is the maintainer's (Stage, Release): it marks "his decision" and the options.

## The coordinator writes

4. Read each proposal file whole. For each mend, write it with `tools\item.ps1` (the `write-items` skill): `set -Field`, `-Stage`, `note` (a "Done when: ..." line; `new` and `from` take `-DoneWhen`), `new` for a decided sentence's item, `from -EntriesFile` for many at once. Order: the stage's next free number, said when taken; never two items with one Order. A decided sentence that is built has its wording corrected in the document in a commit of its own (`bring-and-commit` skill).
5. A mend that needs his word is an ask, not a guess: `item.ps1 ask -Text ... -Kind Decision`. The Release and Stage fields are decisions of his by default; an item is set where his words already say it.
6. After each batch run the trace again; the number of faults must fall. Two tries on one fault without new information, then write what is ruled out on its item and go on.

## Close

7. The pass ends when `trace.ps1 -Check` prints no fault on the real list, or each remaining fault is an open ask. Only then does `trace` join the quick checks (the plan's unit 17), so do not wire it earlier.
8. Say it in a few short lines: faults at the start, mended, left as asks, and the commit if documents changed. Never print an item's private notes into a public file.

## Never

- Never invent a spec id, an Order or a Done when to quiet the check.
- Never delete an item or a sentence to remove its fault; an obsolete one is closed with an Outcome and its reason.
- Never edit the list's files by hand, and never write a second script for this.
