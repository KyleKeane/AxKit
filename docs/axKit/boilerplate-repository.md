# The boilerplate repository out of axKit

For a Claude that is asked, at some later time, to make a public boilerplate repository out of this one: the development
tooling, the procedures, the checks, the data tables and the principles, for any .NET project, with nothing of axKit's
own. Nothing of this is done yet, and it is no part of release 6: do it only when the maintainer asks, in a repository
of its own, and change nothing in this one. The facts were surveyed on 2027-01-01 by reading alone; the counts are of
that day and will have changed.

**What the maintainer asked for** (2027-01-01): "a clean point that can serve as a template for letting someone else
start a project using all of our infrasrecutre to create a different project [...] everything in eactly a boilerplate
level of cleanliness for someone to tweak files and release agents to build", and a repository of it "as a gift to the
world to use for other projects in dotnet that has all our development tooling and procedures and data tables and
principles".

## Find the right commit

The boilerplate starts from **the clean point**: the commit that closes step 3 of `docs/axKit/plan.md`. At that commit
everything old is deleted, every file left was read against the canon, and no app of release 6 is written yet.

1. Look for the tag `clean-point`. If it is there, that is the commit.
2. If not, `docs/axKit/files-of-6.json` says it: step 3 has `"done": true` and `closedOn`, the commit the closing change
   stands on. The clean point is the next commit, the one that changed `done`:
   `git log -S'"closedOn"' --oneline -- docs/axKit/files-of-6.json`.
3. If step 3 is not done, there is no clean point yet. Say so and stop.

Work in a worktree of that commit. Later commits have axKit's own code in them again; take a later mend of a tool only
by reading it, one at a time.

## Ask the maintainer first

One short question at a time:

1. **The licence of the boilerplate.** axKit is AGPL-3.0-only with the added terms of `NOTICE.md`. Left so, every project
   built from the boilerplate would be bound by it. In January 2027 the maintainer was the only human contributor, so they
   could choose another for the boilerplate's copy: a permissive one (MIT, Apache-2.0), one with no conditions (0BSD), or
   AGPL with an exception for projects made from it. Check `git shortlog -s` again. This is a reading of the files and
   no legal advice; how far copyright covers what an AI wrote is a question for a lawyer.
2. **The name**, which is none of axKit's, and whose account holds the repository.
3. **Which optional parts come along**: window checks on a desktop of their own, checks heard through NVDA, signed
   releases to GitHub, the Microsoft Store, sealed outside reports. The advice is the core alone first.
4. When it is published. Publishing is their act.

## What goes in

Sort every file of the clean point into one of four, and write the sorting down as a table before copying anything:

- **General as it stands**: taken.
- **General once a name or a value is a setting**: taken, the value moved into the one settings file. This is most of
  the tools.
- **A good example**: taken with made-up content, two or three rows in place of hundreds.
- **axKit's alone**: left out. In January this was about 320 of 808 files: recordings, the console library, the app
  documents, `docs/why`.

The core is: the procedure and its table, the rules and their holders, the roles, the guard and the hooks, the skills and
agent files, briefs and hand-backs, bringing and committing, the lists of open work, the quick checks, the planted
faults, the map of homes and the register of decisions, the pattern of a contract table in C# with its test, and the
build and test scripts.

The examples, with made-up content:

| Example | What it shows |
|---|---|
| `rules.json` | the structure, and the rules on git, items, procedure, tests, roles, documents, plain code, modularity, contracts, privacy and secrets; one made-up value with its rule shows the five layers |
| Contract tables | two or three: settings, outside connections, files the program writes, each with its test |
| `planted-faults.json` | one fault for each check that is kept, planted into the sample project |
| Security rules and concerns | three of each, one tied to a test |
| Cases, data map, outside programs, owed work, measurements | one or two rows each |
| Specification, plan, documents, commands, threat model | headings, each with one filled paragraph |
| One app | a tiny console program, a Core project and a test project, in the layout the layout test expects |

## What is bound to axKit

One settings file comes first, since none exists: the project's name, its prefix, the owner and repository, the
sibling folders, the folder names in AppData and Temp, the prefix of the environment variables, the licence holder and
the table of roles to models. Then a script renames namespaces and files from it.

- **The name** stood about 17,600 times in 591 files, and repository addresses in about 20 scripts and workflows
  (`install.ps1`, `release.ps1`, `tools/new-computer.ps1`, `tools/approvals.ps1`, `tools/session-start.ps1`, the guard's
  table, `.github/`). Search again; do not trust this list to be whole.
- **The private management repository** beside this one holds the lists of open work, the briefs and the records.
  Brief, item, trace, health, the commit hook and the push check stand on it, and **without it the hooks pass in
  silence**: a new user would lose the rule that every commit names its item and never be told. The boilerplate needs a
  script that creates it empty, with one made-up item and brief, and hooks that refuse when it is missing. The path to
  it is built anew in some twenty scripts; `tools/siblings.ps1` is its natural one place.
- **Keys**: every public half is taken out (`ReleaseSigning.cs`, `ReportSeal.cs`, `approval-key.pub`, `install.cmd`, and
  the same in prose). One left behind is dangerous: a stranger's program would trust axKit's releases, and its reports
  would be sealed for axKit's maintainer. The scripts refuse while no key of the user's own is there.
- **The Store identity**: no default stays.
- **Folders in Temp and AppData** come from the project's name, or two projects on one computer share locks.
- **Ids of axKit's specification** (AX-n, SR-n and others) in comments: taken out, or they send a stranger to pages
  that are not there.
- **The maintainer's role stays**, explained on one page: one person decides releases, settings, keys and protected
  files. Their quoted words do not stay.
- **Claude Code and Windows PowerShell 5.1** stay, and the first page says that the boilerplate is made for them.

Parts of a tool that come out, and not only a name: the component list in `item.ps1`, the tags and release numbers in
`items.ps1` and `trace.ps1`, the table of programs in `outside-calls.ps1`, the list of pages in `pages.ps1`, the layout in
`touches.ps1`, the model names in `brief.ps1`, the axKit rows of the guard.

## The traps

1. **The kept files may not build alone.** In January kept tools still stood on code that leaves in later steps of the
   plan (`AxAutomate` on the workflow engine, `ProcessRun.cs` and `SafeFile.cs` on `ToolDoor.cs`, eleven scripts on
   `Dispatch.cs`). See first whether the clean point cured this; what is left is cut in the boilerplate's copy.
2. **Tables and checks name each other both ways.** Take out a test, tool or guard row without its row in `rules.json`,
   `roles.json` or `planted-faults.json`, and the quick checks fail. Take out both in one commit.
3. **Checks that refuse to pass over nothing** want a least number of commands, rules, programs or pages. The sample
   project satisfies them, or the number becomes a setting. Never remove the refusal: it is what makes an empty check
   fail.
4. **Tests that read a fixed name or sentence**: the hook, layout, stack, privacy, changelog and touches tests.
5. **The history never comes along**, and the boilerplate is no fork and no clone: old names, an older licence, recordings
   and many commit messages about the maintainer are in it. Export with `git archive` and begin with one commit.

## The order of work

Each step ends with every check passing, and is one commit or a few.

1. Export the clean point. The sorting of every file, as a table.
2. What is axKit's alone goes out, with its rows in the tables.
3. The settings file and the rename script. A test searches every file for axKit's names and finds none outside the
   notice of where the boilerplate comes from.
4. The examples in place of axKit's rows. The sample project builds, and its tests pass.
5. The scripts that are missing: make the management repository, set up GitHub's protection, split the setup of a
   computer (hooks and folders for everybody; the rest by choice).
6. The pages a stranger needs, each short: what this is and for whom; the first hour, from clone to first green check;
   one change from item to push; how a table, its check and its enforcement belong together; how an agent is briefed and
   its work brought in; what to change first; the optional parts.
7. Personal data: search for names, addresses, paths, quoted words, statements about health, employer, computer and
   where keys are kept. Show the maintainer the result.
8. **The proof**: a fresh Claude with no knowledge of axKit gets the boilerplate alone and the first page, names a made-up
   project, and adds one small feature by the procedure. Every place where it stops or guesses is a fault of the boilerplate.

**Done when** that proof passes on a clean computer, nothing names axKit but the one notice, no check passes over
nothing, and the maintainer has read the first page.

## The first hour of a new user, as it must work

1. Install Git, the .NET SDK of `global.json`, GitHub's `gh` and Claude Code; sign in.
2. Make the repository from the boilerplate; fill the settings file; run the rename script.
3. Make the management repository beside it (the script of step 5).
4. Install the hooks; protect `main` on GitHub.
5. Trust the folder in Claude Code, after reading `.claude/settings.json` and the guard.
6. Write the pages, run the quick checks, run the tests: the first green check.
7. The first item, the first commit, the first push.
8. The first brief, agent, hand-back and bring.
