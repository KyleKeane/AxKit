# The core as one graph

Written by `tools/Core/core-graph.ps1` from the tables of `tools/Core`. Do not edit.

The core is what axKit stands on: the decisions, the words, the contract tables, the rules, the practices and the checks.
`tools/Core` reads them from their files at each run as one graph, holds them to the laws below, and writes the graph
nowhere. It is a program of its own, which references nothing and which nothing references. It reads files, makes no
request of a network, and starts no program but git.

## What it proves, and what it does not

- It proves structure: that nothing is unlinked, lost, circular or unheld, but for what waits by name.
- It does not prove that a sentence says what its decision meant. A second reader does that at a change.
- It holds against slips and drift, and it makes tampering visible. It does not hold against code that already runs as
  the user (D-965): such code can change the files, this tool and git's record alike.
- A change of a decision the maintainer approved needs their yes, in a question that shows the old words and the new
  ones. That rests on the coordinator's honest record of the answer, which the kept conversation can be compared with.
  The tool sees that the words did not change, that an approved decision stays approved or is replaced, and that its
  weight did not fall. It does not see that the maintainer was asked: no tool keeps that answer with the row yet (the
  proposal u152-a-changed-decision-was-asked).

## The commands

Each from the repository's top, after `dotnet run --project tools\Core -c Release --`.

- `check`: every law over the whole core, and a line for each thing that does not hold. `check --mend` takes the lines
  out of `waiting.json` that name what holds now, and refuses when more than one line and more than a third of a law's
  would go at once, since a reader that sees nothing looks the same; no command puts one in.
- `break-in`: every known damage, planted alone in a copy in memory, with `refused, by` its law or `got through`; then
  each walk whole, which every law must let through. `break-in --walked <folder>` writes the files a walk changes, as it
  leaves them, so that they can be built.
- `inventory`: what was read of each kind, each law with what it looked at, what falls if one check is taken out, the
  decisions of weight high that come to no check, and the digest of each file the checker is made of, with what changed. `inventory --graph <file>` writes the whole graph as
  GraphML, so that any other program can compute the same as a second opinion.
- `inventory --page` writes this page, `suite.md` (every app with what each table says of it) and the rows of the apps in
  `map.json`, which come from `AppTable`.
- `--since <commit>` names the trusted commit. Without it, it is the last one shared with origin/main. `--root <folder>`
  judges another checkout, and `--tables <folder>` by the kinds and laws of another: an earlier judge over newer files.

The laws that compare with the trusted commit are the methods accounted and same, but for read-whole. They are not
judged, and the check says so of each, where the trusted commit is HEAD and no file differs from it, and where there is
no origin/main and no `--since`. GitHub's build is such a place: it has the pushed commit alone. So these laws hold on
this computer, where `tools\pages.ps1 -Check` runs the check before a commit and before a push, and not on GitHub until
its workflow gives the commit before the push (the proposal u152-earlier-judge).

The exit code is 0 when all holds, 1 when something does not, 2 when the call is wrong, and 3 when the core could not be
judged, which is never a pass. A law about what is not in this repository says "not judged here", and never that it passed.

## How an answer is known to be right

Every method walks the whole graph: no sample, no estimate, no threshold. Each answer carries its evidence, and a second,
small piece of code (`Proof.cs`), which shares only the reading of the files, checks that evidence by itself. Where it
does not agree the tool stops, and nothing it said counts.

- **link**: a link that leads nowhere is looked for again under every name of every node. Whether two places have one name,
  end in the name of their top folder or have a dot is read off the names, and has no second checker.
- **reach**: for what is reached the path; for what is not, the closed set that no link leaves.
- **circle**: strongly connected components, each that is a knot with one circle of it; for a circle its links, for none an order of all nodes in which every link
  goes forward.
- **alone**: one walk from the node with the most links, in both directions; for an island the closed set.
- **one-check**: each check taken out in turn and the walk made again, compared with a cut computed by flow; for a weak
  point the path to its one check, and the closed set that is left without it.
- **accounted**: the names of the trusted commit against those of now, and the fewest of each kind, and that an app
  that was planned and is open to programs now has a decision that says so, which no second checker counts; the rows of a
  contract table are counted a second time as plain lines.
- **same**: the words of the trusted commit against those of now.

The tests run the walks, the circles and the cut, each beside its second checker, on graphs whose answer is known by hand and
on every graph of up to four nodes, against a plain count by force (`CoreGraphTests`).

## The tables, and how each grows

- `kinds.json`: what the core is made of. A new table of the core is one row; a reader is written only for a new form.
- `laws.json`: what must hold. A row needs its decision and its break-in.
- `break-ins.json`: the known damages. What the maintainer names stays for good. A walk in it is a change made in steps:
  all of them together hold, and a break-in leaves each one out.
- `waiting.json`: what does not hold yet, by name, with its reason and its item. It only shrinks: a new line stands under
  a reason of its own, written in the same commit.
- `map.json`: the map of the repository, a row for each place. The rows of the apps in it are written, never typed.

The tables are read into the graph as its own nodes, so that the locks answer to the same laws as the core. A new method,
or another table, needs the maintainer's yes. A row does not.

## The laws

- **read-whole** (accounted, D-759): Of every kind at least the fewest are read, and of every contract table each line that begins a row, so that an empty reading never passes. Proven by: register-emptied, reader-blinded, table-without-a-row, row-the-reader-misses.
- **link-ends** (link, D-759): Every link ends at a thing that is there. What does not hold yet waits by name. Proven by: link-to-no-row, rule-names-no-decision, contract-names-no-decision, break-in-taken-out.
- **named-back** (link, D-759): What must be named from both ends is. What does not hold yet waits by name. Proven by: link-not-named-back, break-in-of-no-law.
- **decision-held** (reach, D-759): Every approved decision that is called held comes to the place that holds it. What does not hold yet waits by name. Proven by: held-without-a-place, held-by-a-reason.
- **decision-open** (reach, D-759): Every other approved decision comes to a place as well. What does not hold yet waits by name. Proven by: approved-and-nowhere.
- **row-decided** (reach, D-739): Every row of a contract table, and every word, comes to an approved decision. What does not hold yet waits by name. Proven by: row-without-a-decision.
- **rule-decided** (reach, D-759): Every rule and every security rule comes to an approved decision. What does not hold yet waits by name. Proven by: rule-nobody-decided.
- **rule-checked** (reach, D-759): Every rule and every security rule comes to a check. What does not hold yet waits by name. Proven by: rule-nothing-holds.
- **check-ruled** (reach, D-759): Every check comes to a rule: a test class that reads the repository, a script that checks, a row of the guard. What does not hold yet waits by name. Proven by: check-of-no-rule.
- **practice-ruled** (reach, D-759): Every practice carries out a rule. What does not hold yet waits by name. Proven by: practice-of-no-rule.
- **practice-checked** (reach, D-759): Every practice has a check. What does not hold yet waits by name. Proven by: practice-nothing-checks.
- **replaced-led** (reach, D-523): Every replaced decision leads to an approved one. What does not hold yet waits by name. Proven by: replaced-by-nothing.
- **no-circle** (circle, D-518): What replaces what, and what refers to what from the tooling to the program to the specification, never comes back to where it began. Proven by: replaced-in-a-circle, projects-in-a-circle.
- **one-piece** (alone, D-739): No thing stands alone: the core is one piece, and nothing in it is an island. (A folder without a place is the law of the map's.) What does not hold yet waits by name. Proven by: an-island.
- **one-check** (one-check, D-759): No rule hangs on one check alone; what falls with a check is named, with the decisions of weight high among it. What does not hold yet waits by name. Proven by: a-check-taken-out.
- **gone-row** (accounted, D-523): What the trusted commit has is there, or a new approved decision names it by its kind and its id, as in "row KeyTable:Undo". Proven by: decision-deleted, decision-renumbered, law-taken-out, gone-beside-its-word, gone-beside-a-candidate.
- **gone-words** (accounted, D-523): A page or a heading of the canon, a check, a signpost, a concern, an inventory or a moment that the trusted commit has is there, or a new approved decision names it by its kind and its id, or a new waiting line does. What does not hold yet waits by name. Proven by: heading-dropped, page-left-out, check-deleted.
- **decision-same** (same, D-1018): The words of an approved decision do not change: another decision replaces it. Proven by: decision-reworded, answer-over-a-link.
- **decision-stays** (same, D-1018): An approved decision stays approved, or becomes replaced. Proven by: decision-unapproved.
- **weight-same** (same, D-1018): The weight of an approved decision does not fall without a new waiting line that says why. What does not hold yet waits by name. Proven by: weight-lowered.
- **row-same** (same, D-739): A row of a contract table changes only with a new approved decision that is linked with it. Proven by: setting-turned-over, built-without-decision.
- **rule-same** (same, D-759): The words of a rule change only with a new approved decision that is linked with it, or a new waiting line that says why. What does not hold yet waits by name. Proven by: rule-reworded.
- **gaps-same** (same, D-759): No number of allowed gaps rises without a new waiting line that says why. What does not hold yet waits by name. Proven by: gaps-raised.
- **lock-same** (same, D-890): A kind, a law, a break-in, a step of a walk or a place of the map changes only with a new waiting line that says why. What does not hold yet waits by name. Proven by: law-weakened.
- **waiting-true** (same, D-759): What waits has a reason and an item and does not hold; what is new among it has a reason of its own. Proven by: waiting-without-its-reason, waiting-for-what-holds.
- **law-proved** (reach, D-890): Every law comes to a break-in. Proven by: law-nobody-tried.
- **law-decided** (reach, D-759): Every law and every place of the map comes to an approved decision. Proven by: law-nobody-decided.
- **break-in-of-a-law** (reach, D-890): Every break-in comes to the law that must refuse it. Proven by: break-in-without-a-law.
- **mapped** (reach, D-518): Every file of the root and every folder of the top two levels is a place of the map. What does not hold yet waits by name. Proven by: folder-nobody-mapped.
- **place-there** (link, D-518): Every place that is said to be there is there. Proven by: place-that-is-not-there.
- **place-planned** (reach, D-518): Every planned place names the step it is built in. Proven by: planned-for-no-step.
- **app-placed** (link, D-924): Every app, built or planned, has its row and its places in the map, and what a table answers of it leads to what is there. Proven by: app-without-a-place.
- **app-state** (link, D-924): A planned app has no file but its one page, and an app that is being built has each of its places: its frontend, its backend, its tests, its page and its guide. What does not hold yet waits by name. Proven by: planned-app-with-a-project, planned-app-with-another-file, built-without-row, built-without-frontend, built-without-backend, built-without-tests, built-without-page, built-without-guide, built-without-map.
- **app-access** (accounted, D-924): An app that comes out of the planned ones is protected, or an approved decision names its access, as in "axZip is ordinary". Proven by: built-and-open.
- **app-answered** (reach, D-924): Every contract table that speaks of apps answers for each: with its rows, with none and the decision that says so, or, of a planned app, with not decided. What does not hold yet waits by name. Proven by: table-silent-on-the-apps, app-with-two-answers, built-without-window, built-without-key, built-without-file, built-without-connection, built-without-permission, built-without-setting, built-without-database, built-without-event, built-without-deletemark, built-without-number, built-without-utility.
- **name-once** (link, D-518): No two folders of the map have one name, whatever the case. What does not hold yet waits by name. Proven by: two-folders-of-one-name.
- **name-ending** (link, D-518): The name of a folder ends in the name of its top folder, after an underscore; in src a name has no ending, but for a frontend and a backend (toWhere). What does not hold yet waits by name. Proven by: folder-of-another-kind.
- **name-without-dot** (link, D-518): No folder has a dot in its name, but those another program looks for. What does not hold yet waits by name. Proven by: folder-with-a-dot.
- **one-way** (link, D-518): A project refers only where the map allows its place to, and no rule points to an item of the plan. (inventories.json and waiting.json say in words under which item a gap stands, which is no link of this graph.) What does not hold yet waits by name. Proven by: program-refers-to-a-tool, core-points-to-the-plan.
- **plan-serves** (reach, D-518): Every item of the plan serves something of the core. Proven by: plan-item-for-nothing.

## The break-ins

- **gone-beside-its-word**: A place of the map is taken out, and a new approved decision only uses its plain word. gone-row refuses it. Named by the second reader.
- **gone-beside-a-candidate**: A decision is deleted, and a new candidate says so, which nobody approved. gone-row refuses it. Named by the second reader.
- **check-deleted**: A test class that holds a rule is deleted. gone-words refuses it. Named by the second reader.
- **answer-over-a-link**: The link of a decision is emptied, and another answer is written in its place. decision-same refuses it. Named by the second reader.
- **decision-unapproved**: An approved decision is made a candidate again. decision-stays refuses it. Named by the second reader.
- **weight-lowered**: The weight of an approved decision is made low, so that nobody asks what holds it. weight-same refuses it. Named by the second reader.
- **table-without-a-row**: A contract table gives no row at all. read-whole refuses it. Named by the second reader.
- **row-the-reader-misses**: A row of a contract table is written in a form that gives it no id. read-whole refuses it. Named by the second reader.
- **decision-deleted**: A decision is deleted. gone-row refuses it. Named by the assistant.
- **decision-renumbered**: A decision is given another id. gone-row refuses it. Named by the assistant.
- **decision-reworded**: A decided answer is turned from yes to no. decision-same refuses it. Named by the assistant.
- **link-to-no-row**: A decision is linked with a row that is not there. link-ends refuses it. Named by the assistant.
- **rule-names-no-decision**: A rule names a decision that is not there. link-ends refuses it. Named by the assistant.
- **contract-names-no-decision**: A contract table names a decision that is not there. link-ends refuses it. Named by the assistant.
- **held-without-a-place**: A decision that no place holds is called held. decision-held refuses it. Named by the assistant.
- **gaps-raised**: The number of gaps that are allowed is raised. gaps-same refuses it. Named by the assistant.
- **setting-turned-over**: A decided setting is turned from off to on. row-same refuses it. Named by the assistant.
- **register-emptied**: The register reads and holds nothing. read-whole refuses it. Named by the assistant.
- **reader-blinded**: A kind is read from a folder where nothing is. read-whole refuses it. Named by the assistant.
- **break-in-taken-out**: A break-in is taken out of the list, and its law still names it. link-ends refuses it. Named by the assistant.
- **link-not-named-back**: A decision says that a rule holds it, and the rule does not name it. named-back refuses it. Named by the assistant.
- **break-in-of-no-law**: A break-in names a law that does not name it. named-back refuses it. Named by the assistant.
- **approved-and-nowhere**: A decision is approved, and nothing says where it belongs. decision-open refuses it. Named by the assistant.
- **row-without-a-decision**: A row is put into a contract table, and nobody decided it. row-decided refuses it. Named by the assistant.
- **rule-nobody-decided**: A rule is written that no decision stands behind. rule-decided refuses it. Named by the assistant.
- **rule-nothing-holds**: A rule is written that care alone holds. rule-checked refuses it. Named by the assistant.
- **check-of-no-rule**: A test class reads the repository and says nothing of what it holds. check-ruled refuses it. Named by the assistant.
- **practice-of-no-rule**: A step is put into the procedure that serves no rule. practice-ruled refuses it. Named by the assistant.
- **practice-nothing-checks**: A step is put into the procedure that nothing checks. practice-checked refuses it. Named by the assistant.
- **replaced-by-nothing**: A decision is called replaced, and no other took its place. replaced-led refuses it. Named by the assistant.
- **replaced-in-a-circle**: Two decisions replace each other. no-circle refuses it. Named by the assistant.
- **projects-in-a-circle**: The shared code of the program refers to its windows, which refer to it. no-circle refuses it. Named by the assistant.
- **an-island**: Two decisions know only each other. one-piece refuses it. Named by the assistant.
- **a-check-taken-out**: A rule is left with one check. one-check refuses it. Named by the assistant.
- **law-taken-out**: A law is taken out. gone-row refuses it. Named by the assistant.
- **page-left-out**: A page of the canon is read as one no longer, and nobody says so. gone-words refuses it. Named by the second reader.
- **heading-dropped**: A section of the pieces is given another name, and nobody says so. gone-words refuses it. Named by the assistant.
- **rule-reworded**: A rule is turned into its opposite. rule-same refuses it. Named by the assistant.
- **law-weakened**: What breaks a law may wait, where it might not. lock-same refuses it. Named by the assistant.
- **waiting-without-its-reason**: A new gap is put among the old ones, under their reason. waiting-true refuses it. Named by the assistant.
- **waiting-for-what-holds**: A thing that holds is called a gap, so that it may be broken later. waiting-true refuses it. Named by the assistant.
- **law-nobody-tried**: A law is written that no break-in proves. law-proved refuses it. Named by the assistant.
- **law-nobody-decided**: A law is written that stands on no decision. law-decided refuses it. Named by the assistant.
- **break-in-without-a-law**: A break-in names a law that is not there. break-in-of-a-law refuses it. Named by the assistant.
- **folder-nobody-mapped**: A folder is made that the map does not have. mapped refuses it. Named by the assistant.
- **place-that-is-not-there**: The map names a folder that is not there. place-there refuses it. Named by the assistant.
- **planned-for-no-step**: A place is planned, and nobody says when. place-planned refuses it. Named by the assistant.
- **program-refers-to-a-tool**: The program refers to a tool. one-way refuses it. Named by the assistant.
- **core-points-to-the-plan**: A rule names an item of the plan. one-way refuses it. Named by the assistant.
- **plan-item-for-nothing**: An item of the plan serves nothing of the core. plan-serves refuses it. Named by the assistant.
- **app-without-a-place**: The place of a planned app is taken out of the map. app-placed refuses it. Named by the brief.
- **planned-app-with-a-project**: A planned app gets a project, and the map says so. app-state refuses it. Named by the brief.
- **planned-app-with-another-file**: A planned app gets its page, and a second file beside it. app-state refuses it. Named by the second reader.
- **built-and-open**: axZip is built with every step, and its row opens it to programs, which its decision does not say. app-access refuses it. Named by the second reader.
- **held-by-a-reason**: A decision is called held, and only the reason an app has no row names it. decision-held refuses it. Named by the second reader.
- **table-silent-on-the-apps**: A new contract table has a row of one app, and says nothing of the others. app-answered refuses it. Named by the brief.
- **app-with-two-answers**: A table has a row of an app, and the app is said to have none there. app-answered refuses it. Named by the assistant.
- **two-folders-of-one-name**: A folder gets the name of another, in other letters. name-once refuses it. Named by the builder.
- **folder-of-another-kind**: A folder of the tests is named as one of the tools. name-ending refuses it. Named by the builder.
- **folder-with-a-dot**: A folder has a dot in its name. name-without-dot refuses it. Named by the builder.
- **built-without-decision**: axZip is built with every step but decision. row-same refuses it. Named by the brief.
- **built-without-row**: axZip is built with every step but row. app-state refuses it. Named by the brief.
- **built-without-window**: axZip is built with every step but window. app-answered refuses it. Named by the brief.
- **built-without-key**: axZip is built with every step but key. app-answered refuses it. Named by the brief.
- **built-without-file**: axZip is built with every step but file. app-answered refuses it. Named by the brief.
- **built-without-connection**: axZip is built with every step but connection. app-answered refuses it. Named by the brief.
- **built-without-permission**: axZip is built with every step but permission. app-answered refuses it. Named by the brief.
- **built-without-setting**: axZip is built with every step but setting. app-answered refuses it. Named by the brief.
- **built-without-database**: axZip is built with every step but database. app-answered refuses it. Named by the brief.
- **built-without-event**: axZip is built with every step but event. app-answered refuses it. Named by the brief.
- **built-without-deletemark**: axZip is built with every step but deletemark. app-answered refuses it. Named by the brief.
- **built-without-number**: axZip is built with every step but number. app-answered refuses it. Named by the brief.
- **built-without-utility**: axZip is built with every step but utility. app-answered refuses it. Named by the brief.
- **built-without-frontend**: axZip is built with every step but frontend. app-state refuses it. Named by the brief.
- **built-without-backend**: axZip is built with every step but backend. app-state refuses it. Named by the brief.
- **built-without-tests**: axZip is built with every step but tests. app-state refuses it. Named by the brief.
- **built-without-page**: axZip is built with every step but page. app-state refuses it. Named by the brief.
- **built-without-guide**: axZip is built with every step but guide. app-state refuses it. Named by the brief.
- **built-without-map**: axZip is built with every step but map. app-state refuses it. Named by the brief.

## The kinds

- **decision**: a decision of the register, from `spec/decisions.json`. Its link leads to row or word or rule or value or security-rule or concern or capability or event-family or engagement or interface or heading or other-heading or measurement or moment, named back by rule and security-rule and word. Its replacedBy leads to decision. Its related leads to decision. Its beside/id leads to decision.
- **signpost**: a general question and the table or page that answers it, from `spec/decisions.json`. Its to leads to table or table-file or page or other-page or script. Its in leads to table-file.
- **table**: a contract table, whole, with its rows counted twice, from `src/AxKit.Core/Contracts/*.cs`.
- **row**: a row of a contract table, from `src/AxKit.Core/Contracts/*.cs`. Its in leads to table. Its decision leads to decision. Its reason leads to decision.
- **app**: an app of axKit, built or planned, with the places the map must have for it, from `src/AxKit.Core/Contracts/AppTable.cs`. Its row leads to row. Its place leads to place.
- **app-answer**: what one contract table says of one app: its rows, none by a decision, or not decided, from `src/AxKit.Core/Contracts/*.cs`. Its app leads to app. Its in leads to table. Its row leads to row. Its decision leads to decision.
- **word**: a word and its one meaning, from `src/AxKit.Core/Contracts/WordTable.cs`. Its in leads to table. Its decision leads to decision, named back by decision. Its place leads to row or word or heading or other-heading.
- **value**: a value above the rules, from `docs/axKit/rules.json`. Its in leads to table-file.
- **contract**: a contract table as the rules name it, with the decisions that approved it, from `docs/axKit/rules.json`. Its decisions leads to decision. Its in leads to table-file.
- **rule**: a rule of axKit, from `docs/axKit/rules.json`. Its value leads to value. Its decisions leads to decision. Its others/name leads to test or guard-row or script or build-file or project. Its in leads to table-file.
- **item-pointer**: an open item that an unheld part of a rule names, from `docs/axKit/rules.json`. Its parent leads to rule. Its self leads to place.
- **security-rule**: a rule of the security record, from `docs/axKit/security.json`. Its under leads to rule. Its decisions leads to decision. Its heldBy leads to test or guard-row or script or build-file or window-script. Its in leads to table-file.
- **concern**: a weighed concern of security, from `docs/axKit/security-concerns.json`. Its rules leads to security-rule. Its in leads to table-file.
- **capability**: a row of the capabilities that a decision names, from `docs/axKit/capabilities.json`; only what something names.
- **event-family**: a sound of the families of events that a decision names, from `docs/axKit/families.json`; only what something names.
- **measurement**: a result of the measurements, from `spec/measurement-results.json`. Its in leads to table-file.
- **moment**: a moment of a change, from `docs/axKit/process.json`. Its in leads to table-file.
- **practice**: a step of the procedure, from `docs/axKit/process.json`. Its parent leads to moment. Its serves leads to rule or security-rule. Its check leads to test or guard-row or script or build-file or project. Its who leads to role.
- **gap**: a number of gaps of one kind, which the law gaps-same keeps from rising; the gaps themselves wait by name in tools/Core/gaps.json, from `docs/axKit/process.json`. Its in leads to table-file.
- **role**: an actor of the work, from `docs/axKit/roles.json`. Its never/heldBy leads to test or guard-row or script or build-file or project. Its in leads to table-file.
- **interface**: what passes between two actors, from `docs/axKit/roles.json`. Its from leads to role.
- **engagement**: a rule of engagement, from `docs/axKit/roles.json`. Its heldBy leads to test or guard-row or script or build-file or project. Its in leads to table-file.
- **inventory**: a named inventory, from `docs/axKit/inventories.json`. Its tool leads to script or project. Its governs leads to heading or other-heading or practice or moment or inventory. Its enforced/holder leads to test or guard-row or script or build-file or project. Its in leads to table-file.
- **guard-row**: a row of the assistant's guard, from `tools/hooks/claude-guard.json`.
- **test**: a test class, from `tests/*.Tests/**/*.cs`. Its holds leads to rule. Its in leads to project.
- **script**: a script that checks, or that something names, from `*.ps1`, `tools/*.ps1`, `tools/Core/*.ps1`, `tools/hooks/*`; only what something names.
- **build-file**: a file of the build, of GitHub or of the assistant's settings that holds a rule, from `Directory.Build.targets`, `Directory.Build.props`, `nuget.config`, `tests/*.json`, `tests/*.props`, `.claude/settings.json`, `.github/workflows/*`; only what something names.
- **window-script**: a script of the windows that holds a security rule, from `tests/scripts/**/*.txt`; only what something names.
- **project**: a project of the program, its tests or its tools, from `src/**/*.csproj`, `tests/**/*.csproj`, `tools/**/*.csproj`. Its references leads to project. Its in leads to tree.
- **page**: a page of the canon, from `docs/axKit/pieces.md`, `docs/axKit/apps-of-7.md`, `docs/axKit/apps-of-6/*.md`, `docs/axKit/plan.md`, `spec/**/*.md`. Its in leads to tree.
- **heading**: a heading of a page of the canon, from `docs/axKit/pieces.md`, `docs/axKit/apps-of-7.md`, `docs/axKit/apps-of-6/*.md`, `docs/axKit/plan.md`, `spec/**/*.md`. Its in leads to page.
- **other-page**: another page that something names, from `docs/axKit/*.md`; only what something names.
- **other-heading**: a heading of another page that something names, from `docs/axKit/*.md`; only what something names. Its in leads to other-page or page.
- **table-file**: a table of the core, whole, from `docs/axKit/*.json`, `spec/*.json`, `tools/Core/*.json`, `map.json`; only what something names.
- **place**: a place of the repository, by the map, from `map.json`. Its path leads to tree. Its mayRefer leads to place. Its decision leads to decision. Its step leads to heading. Its in leads to table-file.
- **tree**: a file of the root, a folder of the top two levels, or one further down that the map names, from `{git}`.
- **plan-item**: an item of the plan, from `{management}/plan/plan.json`. Its serves leads to decision or row or word or value or rule or security-rule or practice or heading or place or law.
- **kind**: a row of kinds.json, from `tools/Core/kinds.json`. Its links/to leads to kind. Its in leads to table-file.
- **law**: a law of laws.json, from `tools/Core/laws.json`. Its of leads to kind. Its to leads to kind. Its decision leads to decision. Its breakIns leads to break-in, named back by break-in. Its in leads to table-file.
- **break-in**: a known damage of break-ins.json, from `tools/Core/break-ins.json`. Its law leads to law, named back by law. Its self leads to walk-step.
- **walk-step**: a step of a walk of break-ins.json, from `tools/Core/break-ins.json`. Its in leads to table-file.
- **waiting-line**: a thing that does not hold yet, by name, from `tools/Core/waiting.json`. Its law leads to law.
