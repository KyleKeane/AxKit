# The inventory: its rules and its questions

An inventory reads what axKit holds (workflows, window scripts, tests, menus, keys, words, sounds, settings,
documents, tools, rules, open work) and asks of each thing whether it is true, needed and in its one place. The
maintainer asked for this page on 2026-12-19: "a big list of questions that should be used to guide the inventories
going forward ... and how to ensure it does not bloat things when it should just keep things clean and healthy".

It runs in full once, as release 6.2 (`plan.md`, "The releases of 6, the Phoenix"), app by app. After that it runs
lightly at the close of every release, for the apps whose windows changed since the release before
(`tools\window-passes.ps1` names them), as part of the reflection (`process.json`, the moment of a release).

## 1. The rules that keep it clean

1. **An inventory builds nothing.** It has four outputs and no others: a deletion, a merge of two things into one,
   a correction of a name or a statement, and an item on the priorities list. What it finds missing becomes an
   item, weighed like any other; it is not built inside the inventory.
2. **Counted before and after.** For the app in hand: scripts, goals, checks, tests, commands, keys, settings,
   documents (`tools\inventory.ps1 -App <app>` prints them, each with its source). A number that rose says why, one
   line for each thing that came.
3. **An addition names what it replaces, or the need of daily use it serves** (`plan.md`, the rule for what is
   essential). "It might be useful" is no reason.
4. **Answered from a page, not from memory.** Each question below names the tool or the data that answers it. A
   question that had to be answered by reading files in two inventories gets its tool (root `CLAUDE.md` rule 10),
   or is taken off this page as not worth one.
5. **One statement of each fact.** Where two places say the same thing, one goes, or one is written from the other
   by a script.
6. **Before a check is pruned, what it holds** (`tools\rules.ps1 -Holder`). A rule that one check alone holds keeps
   that check.
7. **Nothing is deleted but by a printed list of names**, and git keeps what went.
8. **The maintainer's ear is the scarce thing.** What needs him comes as one walk per app: a handful of decisions
   through the question form, the recommended answer first. Everything a tool or a reader can settle is settled
   before the walk.
9. **One app at a time, finished and committed before the next.** No app is left half read.
10. **No report is kept.** The counts and the decisions go on the app's item of the list in a few lines; the
    changes are the commits.
11. **This page obeys its own rules.** A question is added only when an inventory met a fault that none of these
    would have found. A question that found nothing in two full inventories is taken out.

## 2. The questions

"Read from" is where the answer is found. "By reading" marks a question with no tool yet (rule 4).

### Workflows and goals: what a user gets done

1. Is every workflow true to the window as it is today: its steps, its keys, its words? Read from: the recorded
   passes (`workflow-record.json`, `tools\window-passes.ps1`).
2. Does every goal say an aim of the user's, in the user's words, a verb first and no key name (WF-3.4)? Read
   from: `workflows.md`, `goal-counts.json`.
3. Which things a user does every day in this app have no workflow? Read from: `tools\coverage.ps1` beside the
   app's menus and the sections of its user guide, and the tasks `taxonomy.json` holds not yet reached (`docs/why/goals.md`).
4. Is there a workflow for the app's first minute: the first start, the empty list, the first file?
5. Is there a workflow for each failure a user will meet: the program under an access layer missing, a file gone,
   the network off, an action refused?
6. Which goals repeat another goal, the same aim by the same steps? They become one.
7. Which goals check a mechanism and no aim of a user's? They move to a test in code, or go.
8. Does any goal take more than four actions (bundle SPEC G7)? Read from: `tools\graph-check.ps1 -Page`.
9. Does the user guide describe each workflow as its script performs it? By reading.

### Window scripts and tests: what holds the behaviour

10. Which commands does no script reach, and which of those change the user's data or belong to a sensitive app?
    Read from: `tools\coverage.ps1`.
11. Which scripts or tests fail now and then? Each is mended or removed, never run again until it passes. Read
    from: the items that name them, GitHub's builds.
12. Which tests hold the same rule as another test, or what a window script already holds? Read from:
    `tools\rules.ps1 -Holder`.
13. Which tests cost much time for what they hold, and can pure code hold it instead? Read from: the times of
    `process.json` and the slow set of `test.ps1`.
14. Which tests pin how the code is written and not what it does, so that they break at a refactor and find no
    fault? By reading.
15. Does every script's expectation hold the whole announcement, not its first words? Read from: the item of the
    expectations cut short.
16. Has every fault mended since the last inventory its test or its script? A fault met twice is a missing check.
    Read from: the changelog since the last release.
17. Is every recording of an outside program true to the version in use? Read from: `tools\upstream.ps1 -Verify`.
18. Is every skipped test skipped for a reason that still holds? Read from: the test run's own list.
19. What is tested in code and never heard, and which of those entries could a script with NVDA hear in place of
    the maintainer? Read from: `tools\owed.ps1`.

### Menus and commands: what a user can ask for

20. Is every command in the menu the bundle's order gives it, the eight menus the same in every window? Read
    from: `window-commands.md`, `tools\doc-menus.ps1`.
21. Does a command that does the same thing in two apps have the same name, the same key and the same place?
22. Is any command in two places of one window, and is any there that nobody needs?
23. Is any menu too long to hear through, and is every submenu one level deep?
24. Is each command's name what a user would say, a verb and its object? The names are the vocabulary of axHelp.
25. Is each command's mark right, read or act, and run for axKit Tools or withheld, the stricter where two
    differ? Read from: `unasked-commands.json`, `command-exceptions.json`.
26. Does an unavailable command say why?
27. Does the F1 text name every key and the user guide every command? Read from: `tools\guide-menus.ps1`,
    `KeyTests`.
28. Do the doors hold the same list: what the palette, axKit Tools, the automation channel, a template and an
    automation can start, less what is withheld on purpose? By reading, until the parity check of `local-help.md`
    is built.

### Keys

29. Does every key follow the rule of its family, and can any exception go? Read from: `key-map.md`,
    `key-groups.md`, `key-families.json`.
30. Does a modifier mean the same in every app (AX-8.18)?
31. Which source files still type a key's name by hand? Read from: the list of `HandKeyTests`.

### Words, announcements and sounds: what a user hears

32. Is every message short, and does the same event have the same words in every app?
33. Is any moment silent, and is anything said twice, or said by axKit after NVDA has said it?
34. Is every sound a kind of the closed list, is any kind never raised, and are two kinds one moment? Read from:
    `families.json`, `sounds.md`, `EventKindTests`.
35. Which words are still first drafts the maintainer has not heard? Read from: `owed.json`.
36. Are the words in their tables, or typed where they are said? Read from: by reading, until the tables of 6.5.

### Settings and the files axKit writes

37. Is every setting read by something, named as its menu item names it, and private by default?
38. Which switch has nobody a reason to change? It goes, and its behaviour stays as the default.
39. Is every file axKit writes on the map, with where it lies, what it holds and when it is deleted? Read from:
    `data-map.json`, `tools\data-map.ps1`.
40. Is any old format still read that no file on a user's computer can have?

### Security, privacy and the network

41. Is every outside call still needed, and is any there that the four places of root rule 8 do not cover? Read
    from: `outside-calls.md`, `tools\outside-check.ps1`.
42. Is every rule of the security record tied to its code and its test, both ways, and does the code hold a
    decision that is not yet a rule? Read from: `security.json`, `tools\security.ps1`.
43. Is every flow of data as its diagram says? Read from: `data-flows.json`, `tools\data-flows.ps1`.
44. Is the list of what a tool runs unasked still closed, and each entry judged? Read from:
    `unasked-commands.json`.
45. What does each log line hold, and can any hold a name, a path or a text of the user's? Read from:
    `tools\privacy-scan.ps1`, `PrivacyTests`.
46. Which rows of the guard refused honest work since the last inventory, and which never met a case? The table
    is the maintainer's; the answer is a list for him.

### The shape of the code

47. What does an app write itself that its window type should give, and what is used a second time and not yet
    shared (root rule 4)? Read from: `tools\components.ps1 -Shape` and `-Overrides`.
47a. For every control of the app's window: which component of the framework is it (`components.json`), what does
    the app add to it that the component should give, and which way of working does the app need that no
    component gives (a row moved, a Markdown view)? Read from: `tools\inventory.ps1 -App <app>` (`-All`), which prints the table. The answer is a table for the app, and together the tables
    are the list of decisions for the component library of 6.5 (`plan.md`, "The component library").
48. Which code has no caller: a type, a method, a setting, a menu item never shown?
49. Where are there two ways of doing one thing (SPEC B-10)?
50. Are the notes beside the code true to it? Read from: `NotesTests`, and by reading one folder of the app.
51. Is any file of the app too large for a smaller model to hold with the app's spec and notes?
52. Does everything read from an outside program still go through that program's one place (root rule 12)?
    Read from: `upstream.json`.

### Documents

53. Who reads this document: a script, a test, a `CLAUDE.md`, `documents.md`, a person at a named moment? One
    nobody reads goes.
54. Is it the plan of a finished release or a review already acted on? It goes; git keeps it.
55. Does it state what another place states, and can it be written from data by a script instead?
56. Has every line that says "not built" or "still to settle" its item or its line in the plan? Read from:
    `tools\open-work.ps1`.
57. Is the app's specification true to its window? Five statements of it, chosen across its sections, are read
    against the window scripts.

### Tools and the procedure

58. Was every tool used since the last inventory, and do two tools do one thing? Read from: `tools\toolbox.ps1`.
59. What was done by hand more than once since the last inventory? It gets its tool or its check, or the reason
    it stays by hand is written.
60. What does each step of the procedure cost today, which costs most for what it holds, and is anything run
    twice? Read from: `tools\process.ps1`.
61. Has every rule a holder, every holder a rule, and is any rule held by care alone? Read from:
    `tools\rules.ps1`.
62. Which mistake was made twice? It gets a hook or a check. Read from: `tools\health.ps1`, the item of the
    repeated mistakes.

### The list and the plan

63. Where does each open item truly stand: open, built and waiting to be heard, or overtaken? A small model sorts
    the list; the result is read before any work is planned. Read from: `tools\item.ps1 list`.
64. Is any item in a release it is not essential for (`plan.md`'s rule)?
65. Which line of the plan has become real, and which will never be built? Read from: `plan.md`.
66. Which worktrees, branches and scratch folders are finished? A named list, deleted at the maintainer's word.
    Read from: `tools\open-work.ps1`, `tools\work-folders.ps1`.

## 3. How an inventory of one app runs

1. The counts of the app are printed and written on its item.
2. A reader, read-only and on a small model, answers the questions from the pages named above: one line an
   answer, with the file and the line for every claim, sorted into fine, delete, merge, correct, and item.
3. The assistant reads the answers and does what needs no word of the maintainer's: a redundant test whose rule
   has another holder, a goal's title brought to WF-3.4, a stale sentence of a document. One commit for the app.
4. The maintainer's walk: the app's menus and its essential workflows, his decisions one at a time through the
   question form. What he decides is done in a second commit, or written as items.
5. The counts again, and on the item one line each: what went, what came and why.

The order of the apps in the full inventory: axFile first (his word for the menus), then the apps he uses every
day, then the rest by how few of their commands a script reaches (`tools\coverage.ps1`).
