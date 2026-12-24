# The plan: what is still to come

What has been asked for or suggested and is not built. What was built is described by the specifications
(`docs/axKit/SPEC.md`, `docs/ax<Name>/SPEC.md`) and held in `CHANGELOG.md` and the commit history. Work in hand has
its items in the priorities list (root `CLAUDE.md`, rule 9); an idea on this page comes back by a new item that
points here. An app's own small ideas and unsettled points are the "Open questions" at the end of its `SPEC.md`,
and nowhere else; `tools/open-work.ps1` prints every place where open work or an idea can stand
(`working-process.md` section 9.5).

## The direction

- **The core mechanics first** (the maintainer, after 5.9.1, 2026-11-15): stable through his own use; his reports
  and the problems he meets first, faults in what exists before anything new, new features only where they remove
  friction he met. New apps and large features wait.
- **Held in code, for decades** (the maintainer, 2026-11-27): what is finished is locked in by a test, a check or a
  generated page, never by a practice. Every window is held to account by the workflow graph
  (`workflow-graph.md`) and the automated window checks (`automation.md`), so that a drift shows itself.
- **No goal over four actions, three where it can be** (bundle SPEC G7; `tools/graph-check.ps1 -Page` lists the goals that
  are over, and the list never grows).

## The order of the work in hand

The order of the work is the five phases below (the maintainer's yes of 2026-12-21: "i really like the updated
plan"). `road-to-6.1.md` keeps the scope of each piece of phase 1 and the dated record of where the work stands;
`road-to-6.md` keeps the decisions of 6.0.0 that are still cited.

### The phases of 6, the Phoenix

On 2026-12-19 the work of 6 was split into six releases. On 2026-12-21 the maintainer made them phases, with no
release between them ("we can just call them phases"), said that the framework is "foundational work we should do
sooner", and that the split is for priority and no fence: an item of a later phase that needs no decision of his may
be taken up at once. The Phoenix stays the creature of 6 ("we should arise as the core axkit at the end of this",
2026-12-19); the names of the releases within it are dropped. A release is made at his word alone, and the next
one is expected where phase 5 ends. Every step is his to change when it is reached.

**The reasoning, in four rules.** Each phase below says which of them puts it where it is.

1. **Each thing is touched once.** A window, a flow or a layer that is put in order for him becomes a component
   of the framework in the same pass: decided with him, written as a contract, proved on the bench, and the apps
   moved onto it. Nothing is polished in one phase and rebuilt in the next. So the menus are not gone through
   before the framework and again inside it, and the forms are no release of their own.
2. **Locked before it is changed.** Before the code under a behaviour is moved, a window script or a test holds
   that behaviour as he approved it, and that check has been seen to fail on a planted fault. The proof of a move
   is then the app's own scripts, unchanged and passing. So phase 2 comes before phase 3.
3. **What every workflow begins with is settled first.** Starting an app, taking the selection, the forms of a
   first start: every goal of every app passes through them. They are settled and locked before the larger work,
   so that it never has to move the first step of every script (his word of 2026-12-21: pull the taking of the
   selection and the consent forms earlier where that helps to "get those foundational workflows and tests
   stable").
4. **His ear once for each thing.** A component is heard once, on the bench, and what he approves there is
   approved in every app. A decision is asked once, in the sitting of its layer, the recommendation first. What a
   script can hear, a script hears (the pass with NVDA); his ear is asked only for what no script can judge: how a
   thing feels, and sound.

**An item's Release field says its phase**: 6.1 is phase 1, 6.2 phase 2, 6.3 phase 3, 6.4 phase 4 and 6.5 phase
5, so that `tools\item.ps1 plan -Release 6.3` prints phase 3 in the order of work and axTask shows one list for
each phase. The numbers name no release. Where another page still names a release of the split of 2026-12-19: the
inventory of 6.2 is phase 2 and its menus are layer a of phase 3; the forms of 6.3 are layer b of phase 3; 6.4 is
phase 4; 6.5 is phase 3; 6.6 is phase 5, its consent forms in phase 2.

#### Phase 1, the burn-down (in hand since 6.0.0)

*What it is.* The faults of daily use and his decisions of each day, one item after another, with `road-to-6.1.md`
as the scope of each piece.

*Why first.* Phase 2 locks what exists, and a fault that is locked is a fault that is kept. So the faults he meets
go first, and the phases after start from a build that is green.

*In it, as it stood on 2026-12-21.*

- axChatCloud: a permission asked again after "Yes, and do not ask again" (it waits for a recording of the
  moment); Down in the conversation reading the same line again while output arrives; Clear the conversation as a
  command of the window (built; it waits for one run at a clear point).
- axFile: his round of testing of 2026-12-21 (the start in the list, the address field's keys, the bookmark's
  words and sound); Alt+D and the address field; the key that now and then does nothing in a path field or a
  notice, measured at the next pass with NVDA.
- The hotkey windows: four failures behind his own program said by a Windows notification, and the sound of
  success when a template picked in the launcher was put in.
- axProcess: the Startup list shows the startup entries of Store apps, axKit's own among them.
- axTask: a query over a list's items by a field's value, the command and its pure code. The tool of axKit Tools
  for it follows the command; the question axHelp can parse is phase 4's.
- The small ones: the name of Record raw stream, the settings' copy kept for mending, the settings Lows left, what
  the question's two Enters left, NVDA+End saying blank, the sound design written down as a system in the sounds
  page.
- The development procedure, each only where the lack of it has cost twice (his word of 2026-12-20, pace over
  machinery): a builder's work brought with its generated files settled, the log of every batch with its times, a
  line of health for every push, the repeated mistakes each given a check, the checklist of a release enforced, the
  practices still held by care.

*From him.* The recording when a permission is asked again, the one run of Clear the conversation, and the
hearings on the list of what is owed his ear (`tools\owed.ps1`).

*It ends* when its High and Normal items are closed or wait on him alone. The Low ones are worked last and may
ride into phase 2.

#### Phase 2, lock what exists and settle what every workflow begins with

*What it is.* Two halves. The first changes nothing he hears: it turns what exists into checks and data. The
second he does hear: the start of an app and the forms of a first start are settled once, and then locked like the
rest.

*Why here.* Rules 2 and 3. Phase 3 moves code under every window, and its only honest proof is that the scripts
written before the move still pass after it. A script that says half a sentence, a check that cannot fail, or a
first step that is still changing would each make that proof worth less.

*The locks.*

1. **Every command is in the catalogue and can be run by its name**, held by tests for every app: the four findings
   of the catalogue's reading are mended (the item "everything the user can do in a window is a command").
   With it, **the API as a contract** (his decision of 2026-12-22: "the api would be the actual interface and the mcp
   would be the llm style wrapper with context around the api ... the menu just runs the api call and the mcp just
   runs the api call and hotkeys just run the api ... i would want parity across all of these"; "do the full api
   layer and lock at the window for the api"): the catalogue is the API. Phase 2 writes it down as data, for every
   command its name, what it takes (a path, a text, a choice, nothing) and what it gives back as data beside what it
   says, where it may run and why it is withheld from a door when it is. The lock stays in the window, under the
   API, never in a wrapper: a program's permissions of the window (below, "The permissions, decided 2026-12-23"),
   the withheld commands, each run heard and logged, the same whatever door the call came through. The doors themselves, each a thin caller, the command line and the
   check of parity are phase 3's first layer.
   1a. **The security record's rules as data** (his decision of 2026-12-22: the record is split): every rule of
   axKit Tools and the flows of the data written down with their reasons, as the guide the API, the framework and
   the local axHelp are built against. The proof, each rule tied to code and tests both ways with a violation
   flagged, stays in phase 5.
2. **The scripts say whole sentences.** An expectation that holds only the start of an announcement is written
   whole, unless what follows changes with the computer, the day or the run (a path, a date, a count). The reading
   of 2026-12-21: in ten folders every cut one ends before such a part and is no fault; three whole texts the page
   writer read as cut now read whole; about thirty in the other folders are read next.
3. **Every check has been seen to fail**: a planted fault for every check, and no refusal in a window script that
   can pass by never matching. This was last in the split of 2026-12-19 and is pulled here by rule 2: a lock nobody
   has seen fail is no lock, and phase 3 leans on every one of them. The whole run of the planted faults stays a
   step recorded once before each release (his decision of 2026-12-22).
   3a. **The window checks played from a snapshot of the commit** (his decision of 2026-12-22), so that the
   checkout stays free while they run; read a second time in full, since the record of the passes is what a
   release depends on.
4. **The checks heard with NVDA in two named classes**, workflows and refinements of the keys and the speech, each
   script saying its class, `nvda-pass.ps1` running one class when asked, and nothing a script can hear left on
   the list for his ear.
5. **The host checks and the window script repairs** left after the prune of the window scripts.
6. **The measurements phase 3 is planned from**: the shape of the code as a page (which window replaces which
   member of its type), what a new app of each window type must write itself, and where the time of a start goes
   for every app, cold and warm. Each is measured again after the layer that changes it.
7. **Every item names its component**, the closed ones too, so that the work of phase 3 can be listed by component
   and the past shows what each component has cost. The query of phase 1 comes first, since it is how the list is
   then read. His six answers of 2026-12-22 took the proposal as it stood: 24 names, one for each item, "app-logic"
   and "outside-adapters" each one name, a closed item of a retired app named by the code that holds its work
   today, an umbrella item named window-base, the four kinds of development work apart, "item-window" kept.
8. **The inventory**: every app's workflows and goals read and counted, and the tasks a person does on a computer
   as a hierarchy of goals, each with every way to reach it, held as data. Its rules and its questions are
   `inventory.md`. It counts every control of every window against the candidates for components (question 47a),
   and its result is the list of decisions for phase 3. It is the last of the locks. His word of 2026-12-22: the IT
   report is in hand, and the merged collection is to become a taxonomy of activities, goals and tasks, "extremely
   detailed and comprehensive so that we can know the full benchmark of what the software can achieve"; only the
   hierarchy is public, in axKit's own words, never the report's.

*The beginnings.*

9. **One launch sequence for every app**: start it by name, take the selection of the program in front, put it in
   the app's field, selected, so that typing replaces it, then the opening sound. axStart is the first (built
   2026-12-21: what is taken is announced exactly as typed text is, and nothing found says "No matching programs"
   for both). The sequence becomes one piece of shared code, and each app whose first field can take a selection
   joins it, axHelp among them (his answer of 2026-12-22: "all apps in and out of axkit should just act on the
   selection, people need to be aware of their actions ... let us now make all decisions under the assumption that
   axhelp is secure and local; and we will design for where it will be when 6 is fully complete"). Each such app
   gets two window scripts, started with a selection and started with none, and one script with NVDA.
10. **The global hotkey that was gone after an update from the Microsoft Store**: the cause found and the
    registration mended here, since it is a fault of the same beginning. Its lasting answer is the one background
    process of phase 3, layer c.
11. **The forms of a first start.** A fresh install asks many consent forms on its first starts. In order: a
    script on a fresh profile starts every app and writes down each form it meets, with its words and what a yes
    allows (a count, nothing changed); a proposal to him of which forms may be asked once for the bundle, which
    stay with their app and which with their folder; his sitting, one question for each form that would merge; the
    build, read a second time in full, since it is trust; then a window script on a fresh profile for every app,
    and the pass with NVDA. The assistant's limits for the proposal: no two forms merge where a yes allows
    different things, no form starts on yes, and no agreement already given is asked again or taken as given for
    more. It was the polish of the last release in the split of 2026-12-19 and is pulled here by rule 3: on a
    fresh profile these forms come before everything else, and the form component of phase 3 is then written from
    the flow as settled, its first proved use. Decided ahead of the sitting, 2026-12-22: the update notice starts
    on its other answer, so that one Enter never installs.

*From him.* The sitting on the consent forms; one hearing of the launch sequence and one of a first start. (The IT
report, the apps that take a selection, the components' questions, the snapshot, the planted faults' step and the
security record's split he answered on 2026-12-22.)

*It ends* with the window scripts of every app recorded once on the code as locked, which is the baseline phase 3
is measured against, the pass with NVDA of every app once, and the counts written down: goals, commands, scripts,
and checks with a planted fault.

#### Phase 3, the framework, one layer at a time

*The seven steps from here* (his question of 2026-12-23: how large is all this, and what is the simple plan).
They run from today through phase 4 and the encryption after it, in this order.

1. **Today's audit brought to main.** The audit of the whole repository of 2026-12-23 is brought to `main` batch by
   batch, with its small mends. At its end nothing he hears changes but those small mends, each said in the
   changelog (one of them: axProcess's question of End process says first when the process is the screen reader);
   what holds instead is the checks the batches add, run on GitHub at every push.
2. **Phase 2 closed**, as its text above says: what is left of its locks and beginnings finished, every app's window scripts recorded on the code as locked,
   the pass with NVDA of every app, and the counts written down. At its end he hears a fresh install ask the forms
   of a first start as his sitting settled them, and every app whose first field takes a selection start with that
   selection in its field, selected; the rest is held by the recorded baseline phase 3 is measured against.
3. **The table of capabilities.** Every command of every window, every tool of axKit Tools, every kind of step of a
   workflow and every setting, each with the permission it needs, on one page, held by a test that fails on a
   command with no row. At its end nothing he hears changes; the page holds it, and it is what the gate of layer a
   reads.
4. **Layer a built**: commands, menus and keys, as its text below says. At its end he hears every window's menus
   in the order his sitting decided, axFile first and axTask's Context menu in submenus one level deep; and in every window one key turns requests from outside on and
   off and says the new state. A program's calls are judged in the window's gate by the five permissions; until
   layer b brings the alert, a call past a boundary is refused or asked as it is today.
5. **Layer b**: notices and forms, the read-only Markdown element first. At its end he hears a form or a notice
   that arrives by itself land on its read-only text, which he reads with the arrows; a program's request past a
   boundary raises an alert in its window, with four answers and its text in the same element; and one command of
   his ends every answer he gave for a session at once.
6. **Layers c, d and e**: starting and global keys, the settings as one store, the windows themselves. At its end
   he hears his global keys come from one background process with one Startup entry, and finds the Permissions
   form in the axKit menu, the Options menu and the Session menu, with the switch for requests from outside in
   it; a setting can be changed by its name. Layer e changes nothing he hears, and every app's window scripts,
   unchanged and passing, hold that.
7. **Phase 4, local AI**, and after it the encryption of the sensitive apps' stores. At its end he hears
   axChatLocal's one page set up a local model and axHelp answer locally and self-contained; after it, the stores
   of the protected apps (axPass, axClip and axHelp since 2026-12-24) are encrypted under a key that axPass unlocks.

*What it is.* The component library (below), built as five layers in turn, and with each layer the part of the
apps he uses put in order: rule 1.

*Every layer takes the same six steps.*

1. **The audit**, read-only: the code of the layer and the inventory's counts, each difference between two apps of
   one window type listed, each place where code is stacked on code that is not right and then turned back.
2. **His sitting**: the decisions of the layer, one question each, the recommendation first.
3. **The contract, as data**: the states, the keys in each, the kinds of events, the words, and what the component
   never does. Written from the specifications as they are; a difference between a specification and the code is
   an item, never a silent choice.
4. **The bench**: the component alone on stand-in data, its window scripts, its pass with NVDA, then his ear on
   it, once.
5. **The apps moved**, one at a time, each app's own window scripts unchanged as the proof that nothing changed
   for him.
6. **The prune**: a test that repeats what the bench proves goes (`tools\rules.ps1 -Holder` says what else holds
   the same rule).

A layer is closed in the code before the next is opened; the audit of the next may run beside it, since it only
reads.

*The layers, and why in this order.*

- **a. Commands, menus and keys.** First, because it is what he touches most and because its data, the catalogue,
  is locked in phase 2. **The API's doors** (his decision of 2026-12-22, phase 2's lock 1): a menu item, a key, the
  palette, a tool of axKit Tools and a command line of `AxKit.exe` each become a thin caller of the same call, with
  no code of their own beside it; axKit Tools is the wrapper for a language model, with the context a model needs,
  and the command line the plain door for a person or a script; the lock is the window's, under the API, the same
  for every door; and a check of parity fails when a command can be reached through one door and not another
  without a reason from the closed list. Read a second time in full, since it is trust. The sitting on the menus and the framework's work on menus are one job: every window's
  menus gone through with him, axFile first as the model, and axTask's long context menu gathered into submenus
  one level deep. **His sitting of 2026-12-24 settled it**: no fixed length, each long menu decided by ear; every
  command has a menu item, the keys that only move or select gathered in a submenu "Move and select" at the end of
  Navigation (so the selection pair leaves Context), with Find and Up one level added to the navigators; the order
  within a menu is Enter's command, the main action, Windows' order where Windows has one, then the groups open,
  read, change in place, clipboard, move and order, remove, hand to another app or to Windows, select; names are a
  verb and its object in everyday words, Windows' words where it has them, without articles; a setting lives only
  in Options or in a program's own menu; the settings of all of axKit in one submenu "All of axKit" at the end of
  Options; F7 and F8 in Context when they read the row and in Actions when they read the window; the hotkey type
  builds the bar, the status pair and Context for its four apps; axTerminal gains a Shell menu; the navigator
  type names and makes the menu items of its shared commands; axFile's Context keeps its two axKit submenus and
  gains Send to; axTask's Context on an item gathers Read, Edit and Move into submenus. With it: a program's five permissions and the switch for requests from outside in the gate, and
  that switch's one key (below, "The permissions, decided 2026-12-23"; they take the place of the one key with a
  level and a duration that was planned here, which falls away), after the table of capabilities and read a second
  time in full since it is trust; the source files that still type key names by hand, until the list of `HandKeyTests` is empty; the keys
  of the conversation window in one shared table. The component is the furniture: the menu bar, the Context menu,
  the palette, the status bar, F1.
- **b. Notices and forms.** Second, because every later layer asks him through them. Notices stay standard forms
  whose text he arrows through (his decision of 2026-12-21; "every question a list of answers", planned on
  2026-11-27, is dropped), and for what an AI asks, No stays where the answers start (root rule 11). With it: the
  notice shown while something long runs as one component (Escape cancels, Tab reads on, any other key says so,
  Enter never closes it); the choice list in a field's place, which is to play the edge sound and say its ends;
  what the question's two Enters left. The components are the notice with its progress, the form of fixed steps
  (AX-7), the field (one line, several, a path with its levels, a secret) and the choice in the field's place.
  **First in this layer, before the inventory of forms and the consent flow** (his design of 2026-12-23, after an
  offer came up while he typed and he did not notice it): the read-only Markdown element, one component for the
  text of every form, notice and attention alert. It is a control in the Tab order; a key that would type makes
  the refusal sound and the whole text is read; the arrows read by line at once and the heading jumps are
  axDown's; a control of a form says the element it is tied to when it takes the focus, as a control of an HTML
  form is tied to its label, and with no tie the form's main element. The attention alert of axChatCloud is built
  from it, and a form's elements are data the API reads. Its keys are settled from the key table at the layer's
  sitting. Item: "one read-only Markdown element for the text of every form, notice and attention alert".
  The rule the inventory of forms holds every question to (his words of the same day): a question whose whole
  answer is one choice out of a fixed set is an attention alert, and a form is only for what holds more (a text
  to type, several values); each question that is one choice and is no alert today is named and moved. And no
  key that takes a selection refuses silently: where the window in front is a password field, a console or a
  sensitive window, the receiving app shows a notice that warns, explains the danger and lets him decide, the
  same for every such key (it changes security rule SR-104, so it is specified first and read a second time).
  With layer a, to be weighed there and built no earlier (his thought of the same day): the keys of Markdown
  editing as the keys of structure in every window that has a hierarchy (a heading or group and indenting to a
  sub-item in axTask, blocks in axAutomate); and the reach of the API he asked for: every action a key performs
  as a named command, reading and writing at the caret by units of text, direct queries of the data an app holds,
  events a program can listen for, with parity between a script, an AI and the user's own doors as the goal (the
  measurement of 2026-12-23 counts what is missing). **The attention alert** for a program's request past a
  boundary is built in this layer, after the element, and ships with the command of his that ends every answer
  given for a session (below, "The permissions, decided 2026-12-23"); layer a closes with the gate and no alert.
- **c. Starting and global keys.** One small background process holds every key that works in any program and is
  the one Startup entry; axStart, axClip, axHelp and axTemplate's launcher come up from it. The launch sequence of
  phase 2 is its contract and that sequence's scripts, unchanged, its proof. The time of every start is measured
  before and after. It is read a second time in full, since it runs at sign-in.
- **d. Settings as one store.** A small API by which any setting is changed by its name, a sound among them, so
  that axHelp and axKit Tools can do it. It begins with a design sitting with him. It comes before phase 4, whose
  axHelp changes a setting through it, and it is read a second time in full. What must hold: every file stays
  where it is, an older file is still read, and no setting of his is lost or changed by the move. With it: the
  Permissions form in its three places and a sensitive app's own form (below, "The permissions, decided
  2026-12-23"), the form being the store's first use of a value that inherits. **Placeholder for the sitting**
  (his words of 2026-12-24: "a big high level structural decision that has interface implications"): every
  setting sorted into three scopes, this session, this app and all of axKit, and one Settings page shaped like the
  Permissions form, in the same three places, the bundle's value the default, the app's a tweak over it and the
  session's for one window until it closes. The menus sitting of the same day put the settings of all of axKit
  into one submenu, "All of axKit", at the end of Options: the first step, which the page later takes over.
- **e. The windows themselves.** The code consolidation and audit first, then the rest of the component library:
  the list, the text to read, the Markdown view, the details pane; every app a composition; the steps of the
  scripts typed and the workflows checked by composition; the words into tables; the tests pruned; a new
  `adding-an-app.md`. It is the largest layer and it is last, because layers a to d first take out of the windows
  what would otherwise be moved with them and then moved again.

*From him.* One sitting for each layer, the menus first, and his ear once for each component on the bench. The
decisions already known are kept under the component library below.

*What bounds it.* This is the largest phase and the least bounded. Measured in December 2026, the lines that reuse
saves are few: the gain is that a change is checked in minutes and that two apps of one type no longer differ, and
each layer is judged by those two numbers, written into `process.json` and `components.json`. A layer gets one
audit, one sitting, one build and one pass; what it finds beyond itself becomes an item of a later layer, never a
longer layer.

#### Phase 4, local AI

*What it is.* axChatLocal's one page to set it up (llama.cpp installed from it, the models of one folder listed,
Download a model and Import a model, then one button to start), and then axHelp local and self-contained
(`local-help.md`; nothing of it is built before his word on its decisions D1 and D3 to D7). After it, the stores
of the sensitive apps encrypted under a key that axPass unlocks (below, "The permissions, decided 2026-12-23").

*Why here.* Everything the local axHelp stands on is finished first: the list of goals (phase 2), commands run by
name (layer a), the form its page is made of (layer b), a setting changed by its name (layer d), and the query of
phase 1 for the question it parses. Built earlier, it would be built on each of them as it was and then again.

*What may run beside phase 3.* The two design sittings, since they only decide: axChatLocal's page, and axHelp's
engine, which is pure code without a window.

*From him.* The decisions of `local-help.md`, the sitting on the page, and his ear on both.

#### Phase 5, proofs and the release

*What it is.* The security record finished: every rule of axKit Tools and the flows of the data as data, tied to
the code and the tests both ways, a violation flagged; the decisions the code holds that are not yet rules. The
rules that layers a, c and d touch are written into the record in their own layer; this is the rest. Then the
Store's text and every document read once.

*Why last.* A proof of the whole is worth making once the whole has stopped moving.

*It ends* with the close of a release as `process.json` has it, below, and, at his word, the release in which the
core axKit is said to stand.

**7** gets a creature of its own, named when it is planned; it starts with new apps, the app for axKit's own
settings among them, and localization follows when a language is asked for.

**How a phase closes.** No release is made. The tests of what the phase changed have passed on GitHub; the window
scripts of every app it changed are recorded and those apps have had their pass with NVDA; every place open work
can stand is swept into the list (`tools\open-work.ps1`); a phase that changed settings, secrets, trust or the
network has had one reading for security and privacy of all it changed; and the maintainer is told in a few lines
what the phase cost, what the procedure should change and where each item truly stands, with one question: whether
anything important should be done before the next phase. Work of the next phase that needs no decision of his does
not wait for the answer.

**How a release closes**, whenever he asks for one (`docs/axKit/process.json`, the moment of a release): one
reading for security and privacy of everything changed since the last release; the window scripts of every app and
the pass with NVDA; every place open work can stand swept into the list; and the same reflection with its one
question. Each step done by hand is recorded when it is done with `tools\release-steps.ps1 -Done`, and
`release.ps1` refuses while one owed before it is not recorded.

### The component library, the heart of phase 3

*What he asked for* (the maintainer, 2026-12-19): "lock things into a fixed set of components that can each be
tested for stability and usability for modular workflow verification and testing"; "keep our full workflow library,
but that will be more for user assistance and automation of accomplishing goals so that testing can be faster and
any workflow will be known to work since the modular components are all working"; "a strong foundation before
adding new apps". Nothing of it is built before its layer of phase 3; this is the plan to be thorough by. Its item
is on the list under the same name.

*Where it stands (measured 2026-12-19, `tools\components.ps1 -Shape`).* Six components and the furniture
(`framework.md` section 3, `components.json`), four window types, every app on one (`ComponentsTests`). Of about
132,000 lines of `src`, the two shared projects hold about 57,500 and the eighteen apps' windows about 31,500. Six
places of the apps still build or lay out a control themselves (the four hotkey windows put their pieces into the
window, axTerminal its screen, axMedia a bare panel for the video); `ComponentsTests` names them and fails on a
seventh, and each goes with the library. A list whose
rows can be moved and one view of Markdown are not components of their own yet.

*What it is to be.*

1. **A closed list of components**, in `components.json`, each decided with him. The candidates, from the
   paradigms he names and from what the windows hold: the list (selecting many, moving a row, sorting and
   filtering, marks seen on a row, levels: switches of one component, never kinds of list); the text to read; the
   Markdown view (headings, lists, links and code read as what they are; one component, read-only in a help text
   and a preview, editable in the editor); the field (one line, several, a path with its levels, a secret); the
   choice in the field's place; the form (fixed steps, AX-7); the notice (with progress; a standard form whose
   text is read with the arrows, his decision of 2026-12-21); the furniture (the menu bar, the Context menu, the palette, the status bar, the details pane, F1).
   What an app needs and no component gives is built into a component, never beside one.
2. **A contract for each component, as data**: its states, the keys it takes in each (from the key tables), the
   kinds of events it raises, the words it says and when (from the tables of words), and what it never does (move
   the caret, take the focus, speak on an arrow). The contract is the one source of the component's page for
   people, of its tests and of the check of workflows in point 5.
3. **A bench**: one window of the runner's own that shows one component alone on stand-in data, played by window
   scripts on the hidden desktop and heard with NVDA (`tests/scripts/components`, `tests/nvda-scripts`). There a
   component's stability is proved once: every key of the contract in every state, both ends, the empty one, a
   long one, a quick run of keys, a key held down. His ear walks each component once on the bench; what he
   approves there is approved in every app.
4. **Every app a composition**: `components.json` says which components stand where in each app's window, and
   tests hold the code to it: no app builds, derives or lays out a control; an app replaces only the members of
   its window type that its line names, so that a new difference between two apps of one type is a line someone
   wrote; what differs between apps of one type is data, keys and what is sent, nothing else.
5. **Workflows checked by composition.** Every step of a window script is typed by the component it acts on, and
   a check without a window holds each step to that component's contract: the key is one the component takes in
   that state, and what the step expects to hear is a sentence of the contract or of the app's table of words. A
   change to a component then runs its bench and that check of every workflow through it, in minutes; the windows
   themselves are played whole once, at the close of a phase and at a release (`process.json`), and for an app
   whose own code changed.
6. **The workflow library stays whole** (`workflows.md`, the graph, 818 goals today) and gains its two other uses:
   help (the local axHelp of phase 4 finds a goal and reads its steps) and automation (a goal played for the user at
   his word through the closed tools, with the caution of rule 11 where an AI asks for it). It remains the proof
   of a release.

*The order.* Every step is counted before and after (`inventory.md`, rule 2).

- In phase 2, the inventory counts every control of every window against the candidates: which component it is,
  what the app adds to it, which paradigm is missing (question 47a). Its result is the list of decisions for him.
- In phase 3, each layer takes the six steps written there, and the components become final layer by layer: the
  furniture in layer a; the notice, the form, the field and the choice in the field's place in layer b; the
  hotkey window's start in layer c; the list, the text to read and the Markdown view in layer e.
- The bench is built with layer a, for its first component, and every later layer adds its own to it.
- Layer e closes the library: the steps of the scripts typed and the check without a window, its time measured
  into `process.json`; the last tests pruned by `tools\rules.ps1 -Holder`, an app's test that repeats what a
  component's bench proves; and `adding-an-app.md` rewritten: a new app chooses a window type, declares its
  composition and writes its data, its keys and its words.

*What must not happen.* A second framework beside the window types (the components are the same classes, closed
and proved); a behaviour changed inside a move; a component with so many switches that every app differs again (a
switch is plain, named in the file, and there is no threshold); a bench that grows into a product.

*His decisions it will need, kept here so that none is lost:* which lists let a row be moved, and by which keys;
whether the Markdown view takes the editor's place in axDown or stands beside it; whether the details pane and
progress are components or parts of others; the name of each component as he wants to hear it.

### The permissions, decided 2026-12-23

**Reshaped on 2026-12-24, to be written here again.** In a sitting of that morning he took the five tiers apart:
the permissions become independent, each switched on by itself, some with their own boxes for what goes ahead
without asking (Ask; Read; Edit here, with Save without asking and Copy without asking; Move my focus; Send to my
apps; Run commands, with Run without asking; Change switches; Answer the program's questions), heard under the
heading "Programs may"; a few confirmations and a few things no program does cut across all of them; and
profiles, named sets of permissions, are the increasing ladder, the top one called "Act as me". Edit here is held
to the window's memory, its own Save and the clipboard; only axKit's own program files are guarded beyond the
permissions; the protected apps are axPass, axClip and axHelp (axChatLocal leaves the list); a program's change to
an item window waits in one inbox for his approval, except from his hands, axHelp and a workflow with its
privileges. The text below is the decision of 2026-12-23 and stands only where the reshape leaves it; it is
rewritten from the reshaped model before anything of layer a's gate is built.

What a program may do in a window, and through which door. The maintainer gave his answers of the day in a
sitting, and then, after the first draft had been read for security, decided it in 31 statements of his own; a
number in brackets below is the number of his statement. Nothing of it is built. It is written into the bundle's
specification and the security record first, and read a second time in full, since it is trust. Read, Control,
Automate, Agency, Admin and "the switch for requests from outside" are working names: the names he hears wait for
his choice.

#### Who asks, and against whom it holds

1. There is one actor at every outside door: a program. A script and an AI program are the same thing and get the
   same alerts. No outside door carries an answer given beforehand; such an answer belongs only to a workflow whose
   content he agreed to in axAutomate (statement 1).
2. The design says, on its consent screens too, against whom it holds: a program that reaches axKit only through
   axKit Tools or the API; not a program that runs as him with leave to write files, run a shell or send keys
   (statement 2).
3. The permissions are for a program. His own keys, menus and palette are never judged by them (following from
   statements 1 and 3).
4. Every request names the one window it is for, and that window holds its own boundaries (his words: "each window
   will need to honor its permission boundaries"): no request is for all windows. A window is a session: it ends
   when the window closes, when its process ends, and at the Session menu's new session or restart; it does not end
   when the window hides or is minimized, and a window opened from another inherits nothing of the first one's
   session (his answers of the day).

#### The five permissions

5. Five permissions of a window and no ladder: each is on or off by itself and none holds another, so a window can
   have Control without Read or Agency without Read. Each is named by what of the user's it reaches (his answers of
   the day; Admin is the fifth, statements 12 and 13).
6. Read: nothing changes; the program sees what the window shows. With Read on, a program also reads a closed list
   of an app's switches and values, through that app's own window; each app's list is in the table of capabilities.
   Command lines he typed, folder lists, agreements and the word said before a question are never read (statement
   15).
7. Control: what the window holds changes, and the user is not moved: his caret, row and focus stay, since a
   program reads and writes by a place of its own.
8. Automate: the user is moved, his caret, row or focus, and so what NVDA says next (root rule 1 is the reason for
   this boundary).
9. Agency, a principle he asked to be held as canon: "agency is when a program can take an action that has
   consequences that cannot be undone or action that has direct consequences on another program". So a command
   needs Agency when what it does cannot be undone (a delete, a send, and a clearing inside the window that no undo
   brings back, such as Clear transcript and Clear queue), or when it reaches another program or another window:
   starting a program, and opening a window of any kind, since a new window is a new session. What a window does by
   its design inside itself is never Agency: opening a folder in axFile's own list is that window's work. To give
   Agency is to give what a person at the keyboard can do (his words: "full human level agency"); today's question
   before each such act is the state with Agency off.
10. Admin reaches the four other permissions and the refusal of one window's session, and the settings the table
    of capabilities sorts under it; it is never stored (statements 12 to 14).
11. The table of capabilities gives every command, every tool of axKit Tools, every kind of step of a workflow
    and every setting the permission it needs (statement 14).

#### Two roads past a boundary

12. His own hands in the Permissions form turn a whole permission on: for the session, for the app, or as a default
    of axKit. That is where he opts into fewer questions (statement 3).
13. The form is one kind, reached from three places, each inheriting from the one before: Permissions in the axKit
    menu, the defaults of axKit that every window takes; Permissions in the Options menu, this app across all
    sessions; Permissions in the Session menu, this session alone, called the Session form below. It is the same inheritance as the font size and
    the other settings to be unified, and is built with the settings store (layer d). Until then today's two
    switches stay as they are, and nothing but the alert gives Automate or Agency.
14. A program's request past a boundary raises an alert, and the alert can give only the one command it names. A
    program can never ask for a whole permission (statement 4).
15. A window where no permission is on still raises the alert when a program asks, as long as it allows requests
    from outside (statements 7 and 25).

#### What asks each time

16. Whatever permission is on, three kinds of call ask each time, with their whole text or full path: a text sent
    to the program under a window (a shell, Claude Code, an MCP server), a program start, and a path the program
    names. To ask is to raise the alert with its four answers, so an answer for the session to a send covers every
    later send in that window, and that alert says so with the same warning as the form (statement 8).
17. That asking is lifted also where he turned Agency on by his own hands in that window's Session form, behind a
    warning and a checkbox; the form says that in a terminal this is every permission on this computer (statement
    9).
18. A path under the folder the window is on is not asked (statement 9).
19. A text or a selection a program places where his own next key sends it or acts on it is judged by what that
    key will do with it (statement 10).

#### The alert

20. Every alert, in any window, offers four answers: deny once, deny for this session, allow once, allow for this
    session, as the permission questions of axChatCloud have them (statement 5). What is asked is explained in its
    read-only Markdown element.
21. "Allow for this session" covers the one command named in the alert, in that window, until the window closes,
    not when it hides. Never a whole permission (statement 6).
22. "Deny for this session" ends the asking for that command in that window. After a deny, the minute in which the
    window asks nothing again stays (statement 7).
23. An alert in a window that is not in front makes its sound once, takes no focus and waits. An alert never takes
    his first key: no key is held back for a time, an alert lands on its list, and an answer is sent by Enter
    pressed twice; a notice or a form that arrives by itself lands on its read-only Markdown element. Alerts of
    several windows queue (statement 7).
24. One command of his ends every answer he gave for a session at once (statement 7). It ships with the alert,
    in layer b.

#### Admin

25. No alert exists for a command that changes a permission: a program cannot ask to change a permission
    (statement 11).
26. Admin is turned on only by his hands, only in a window's Session form. It is never stored, and it ends when the
    window closes (statement 12).
27. A program that uses Admin has a closed list of five commands, one a call, each said as it happens: four set one
    of the other four permissions in that window's session, and the fifth lifts that window's refusal of requests
    from outside. It never changes Admin itself, another window, or what is stored (statements 13 and 26).
28. Which other capabilities need Admin is the assistant's to work out in the table of capabilities. The security
    reading advised: every change of a setting under Admin at first, then each setting moved down to Control, one
    at a time, with its reason (statement 14).

#### The switch for requests from outside

29. A window has a sixth switch, independent of the five permissions and not one of them, in charge of allowing
    requests from outside: through the API, through axKit Tools, and from workflows. While it refuses, every request
    from outside to that window is refused whatever its five permissions say, with no alert. While it allows and
    all five permissions are off, the window still takes requests: the alert. It is set by his hands in the same
    forms as the permissions (statement 25). The one thing that gets past a refusal is Admin's fifth command, in a
    window where he turned Admin on (statement 26).
30. Where he has set nothing, as on a fresh install, an ordinary window starts allowing requests from outside: a
    program's request raises the alert and he answers it. Refusing is what he turns on, by the key or the form. A
    sensitive app starts refusing either way (statement 30).
31. One key in every window, the same everywhere (a bundle key), turns the allowing of requests from outside on and
    off in that window and says the new state: a person who is stuck can be told one key, after which axHelp can
    help through the alerts. The key is chosen from the bundle's key table with the menus and keys of layer a
    (statement 29).
32. A refused program is told only that the window takes no requests, so that axHelp can tell him how to open it
    there; the axKit menu and the Session form are never withheld, so his own hands can always turn the refusal off
    (statement 27, the assistant's reading, his to refuse).

#### Workflows

33. A workflow may do anything, but it must be detected and he must be informed before he runs it. No signing, no
    stored hashes, nothing forbidden now; cutting the extremely dangerous operations later, and shipping set-up
    scripts inside axKit, stay possible (statement 19).
34. The extremely dangerous operations are a lasting permission, Admin on a window the run did not open, and the
    lifting of a window's refusal of requests, the one way a window he closed is opened by something he ran. They
    are allowed behind a double consent: the statement of the workflow with its warning and checkbox, then a second
    confirmation that names each such operation by itself. A workflow with none of them gets only the first
    (statements 19 and 26; "Yes, two confirmations", his answer of the day).
35. A step axKit cannot state from the file (a command line, a text sent to a shell or an agent, a start by a path,
    a target known only at the run) puts the workflow at the top level, behind the warning and the checkbox, once
    for that content (statement 20). Following from that, and his to change: the agreement is remembered against a
    mark of the content, so that a changed file asks again; the mark records his agreement and is not the signing
    or the stored hashes he set aside (statement 28).
36. A window he already has open asks him once, in that window, the first time a workflow touches it, and remembers
    until it closes. A window the run starts itself reads his agreement from axKit's own record and asks nothing
    (statement 21).
37. A step of a workflow never lifts the refusal of a sensitive app's window. A workflow that needs the app stops
    and tells him to open it (statement 31).
38. The statement of a workflow takes the place of axAutomate's rule for which workflows play without a question;
    until it is built, that specification stands as it is (statement 22).
39. Defaults for three smaller points, his to change: each window answers for itself the tools that name no window,
    and a window that refuses requests is not listed; no run is started by a trigger while he is away, for now; a
    workflow does not run Copy password in a sensitive app (statements 24 and 28).

#### The sensitive apps

40. axPass, axClip and axChatLocal are the sensitive apps; axTask leans that way, perhaps per list. A sensitive app
    inherits nothing and is opened to a program only for the session, each time through its own form with a warning
    that says the dangers and a checkbox that acknowledges them, a button alone not being enough. There is no grant
    for all sessions, and nothing is stored (statement 16).
41. It starts every session refusing requests from outside (statement 17); that refusal is its one lock against
    programs and workflows alike, the assistant's reading, his to refuse (statement 27). Its form has no Admin row, so no program
    lifts the refusal either: his hands only, in that app's own form (statement 31).
42. His thought on such a form, to be weighed when the inventory of forms says which questions are of this kind: a
    startling sound at its arrival, and its button says what is missing ("you must check the box above to
    proceed"); he does not like the added steps and sees no other way yet.
43. Their stores are to be encrypted under a key that axPass unlocks. axKit's own handling of the KeePass
    format comes in stages, and nothing of it is started before the local axHelp is done (statement 18).

#### Still open, waiting for his answer

- The names he hears for the five permissions (statement 23), and for the switch for requests from outside.
- Whether the sensitive apps are called "protected apps" (statements 18 and 23).
- Whether axTask is a sensitive app, the whole app or list by list (statement 16).
- The sentence the switch's key says, and whether a sensitive app's window asks, with its warning and checkbox,
  before that key turns requests on.
- The order of an alert's four answers, and the key of the command that ends every answer given for a session,
  both at layer b's sitting.

### The procedure held by code

The maintainer, 2026-12-19: "tightened the enforcement through actual code rather than just hoping that you
continue to remember the practices". `tools\rules.ps1` names each rule and what holds it, and `tools\process.ps1`
each step still done by hand; a practice found resting on care gets its check or its tool in the phase in hand,
and the ones found so far are the item "the practices still held by care get their checks". At the close of every
phase the reflection names what was done by hand more than once (`inventory.md`, questions 59
and 62).

## Still to come

**Which release a thing belongs to** (the maintainer's decision of 2026-12-02): every item of the priorities list has
a Release (6.0.0, 6.1 to 6.6, 7.0 or Later; the releases of 6 are named above), set with `tools\item.ps1 release` or in axTask, where a smart list per
release shows them; `tools\item.ps1 list -Field Release -Value 6.1` prints one. A thing is essential for a release
only when without it something the maintainer uses daily is broken or unsafe, or it deletes code or infrastructure
(deletions go first), or he named it for that release; everything else moves to the next one.

- **The site that says why axKit was built** (the maintainer's ask of 2026-12-21): its pages are written,
  `docs/index.md` and `docs/why` (the rationale as numbered plain statements, the reasoning under it, the sources),
  with the measure as data: the tasks a person does on a computer (`docs/axKit/computer-tasks.json`, its page
  `docs/why/tasks.md`) and the benchmark over them (`docs/axKit/benchmark.json`, its page `docs/why/benchmark.md`).
  GitHub Pages is on since 2026-12-22 at his word (https://kylekeane.github.io/AxKit/), its first page says how to
  install, the Store first, and he confirmed the three numbers of the benchmark's estimate. Still to come: his own
  reading of the site; each "what axKit does about it" links to the component of the code that holds it, after the
  plan is done and axHelp works (phase 5). Item: "axKit: a site on GitHub Pages that says why axKit was built".
- **One table of the facts that documents repeat, and templates** (the maintainer's idea of 2026-12-22, "a big
  templating push", after README was found naming an old version of the Store's copy): the version, the Store's
  ID, the keys, the counts and the names each read from one source and never typed, documents written as templates
  that name a fact where they say one, and one script that writes every document from them, held by a check as the
  generated pages are today. Not before phase 3 has settled the names of commands, menus and keys. Until then no
  document says a fact that changes by itself unless a check holds it. Item: "axKit: one table of the facts that
  documents repeat".
- **The developer tools as one documented set with an API and MCP tools** (the maintainer's idea of 2026-12-22, "a
  big developer experience push"): each standing tool of `tools` declares its inputs and its result as data, a
  result can be had as one JSON object, and one MCP server for developers, apart from axKit Tools, offers them to
  the assistant, its builders and other agents, with a builder's limits as the server's own and never a way
  around the guard. After layer a of phase 3, so that it follows the shape axKit Tools settles on. Item: "For
  developers: the developer tools as one documented set with an API and MCP tools".
- **A sound design release** (the maintainer's word of 2026-12-21, a minor release of 7): the sounds developed as
  one design, and a second sound pack to choose in place of the first. Until then the rules already decided are kept
  where they are written, in `docs/axKit/families.json` and its page `docs/axKit/sounds.md` (what comes to the user
  rises and what goes away falls; a refusal is its sound and then words; the same kind sounds the same everywhere; an
  opening is a sound, not words; each class of events with its design), and the sounds of today stay as his ear chose
  them: no sound is changed before that release but by his own ask. A rule of his for that release: where it fits,
  a sound is shaped like a short syllable of the word spoken after it, so that it primes the ear for the word, and
  still says its meaning when no word follows. The items "axKit: a sound design release in 7" and
  "axKit: a grammar of sound" hold it.
- **Sound that says something waits, and a soundscape** (the maintainer's wish of 2026-12-23). Nearer: while a
  question or an alert waits for him, the background sound changes, as it does for a reply coming in and for
  builders at work, so that he hears that something waits with no word spoken; it goes with the mend of the
  attention alert, and the sound is chosen by his ear. Far: a sound pack as a place (his example: a forest, with
  alerts as wolves), and every event of the closed list (`docs/axKit/events.md`) sent out of axKit as OSC or JSON
  to a spatial sound engine a friend of his builds. It waits for the one framework by which events leave the
  program; a sending off the computer is a network contact of root rule 8, off until he turns it on. Farther
  still, and only once the sound is mature: the same events drive what is seen (the screen flashed in a colour for
  very low vision, a visual world made in a game engine). So an event sent out says what happened, never which
  sound to play, and each receiver makes of it what it will. Nothing is designed yet. Item: "axKit: background music that changes while something waits for him".
- **An access layer over a workflow discovery program** (asked 2026-12-20, aiming at 7.0): a program in which an
  agent finds out how a task is done on the computer and writes it down as a workflow; the first such program is
  being built by the maintainer's student. axKit runs it as it runs every outside program (root rule 12: its launcher,
  its parser and its protocol in one place, a second program of the kind filling the same places), started with a key
  that works in any program, beside the keys that record a workflow and stop the recording. Nothing is designed yet:
  the item "axKit: an access layer over a program that discovers workflows" holds his words.
- **An app for timed interval practice** (asked 2026-12-20, for 7.0, when new apps come; no name yet): practice of
  any content the user adds, each item asked again after an interval that grows when it was answered right and
  shrinks when it was not. On the item window, as axTask: collections of items with their details, each collection a
  practice category with settings of its own in its detail pane (on or off, how often); each item keeps the record of
  its answers, which sets its next time. Local only, the content and the record in the user's own files. Nothing is
  designed yet: the item "an app for timed interval practice" holds his words.
- **An app for the rules by which axHelp reads a request** (pondered 2026-12-20, for the scoping of 6.4; working
  names axParse or axDispatch): the decision tree as data the user can change, shown as a nested list with details per
  item on the item window, as axTask shows lists; the user's own entries, each a phrase and what it runs: a window
  command, a template, a workflow, an action of an axTask list, or a script of his own, run the one way a script is
  run (asked first, as an action is). Nothing is decided: the item "axHelp: a fully local assistant" holds his words.
- **A key curriculum** (asked 2026-12-02, for after 6.0.0, aiming at 7.0): the key rules taught in tiers, arrows, Tab
  and Enter first, then Alt and Shift, then the rest; every goal sorted by the smallest set of keys that reaches it,
  so that it is known what a user can do at each tier and what the next tier unlocks, and the basic goals need the
  fewest rules. The tiers are computed, not kept by hand: every window script names its goal and the keys it presses,
  and the key rules are families (`key-families.json`); a goal that needs a higher tier than it should is then a
  finding. With it: guided learning and the how-to pages read aloud (below). Item: "A key curriculum".

- **axSettings, the settings of Windows** (asked 2026-12-02, high priority; in release 7.0, after release 6 and before
  any messaging app, and reachable through axHelp as well as in its own window, by his word of 2026-12-20, where his
  answer of 2026-12-08 had said 6.1; it takes in system information, the Wi-Fi and
  Bluetooth app asked the same day, "doing that on windows is difficult with a screenreader"; the name axNet is kept
  free for something else): the categories as a nested list in one pane and the chosen category's settings in the
  other, on the shared item window as axTask is. It grows one category at a time: a category is built only where
  Windows has a stable interface for it, and every other category is a row that opens the right page of Windows' own
  Settings (an `ms-settings:` address), so that the app is a whole map from its first day. The first two categories,
  Wi-Fi and Bluetooth: the networks in reach and the devices paired or near, each a list; connect, disconnect, forget
  and pair by the bundle's keys; the radios switched on and off; what is connected said on demand. It reaches them
  through Windows' own interfaces by P/Invoke (the WLAN API of wlanapi.dll; the Bluetooth API of bthprops.cpl, or the
  WinRT device classes), no outside program. To settle in its specification: a Wi-Fi password field that is never
  logged, kept or shown to axKit Tools (never read under any permission, as axPass's secret fields are); pairing with a PIN to compare or type; what
  Windows allows without an administrator. Item: "axSettings, the Windows settings app".
- **axKit, the bundle's main app** (the maintainer's decisions of 2026-12-02: axKit's own settings get an app apart
  from axSettings, and then: "a main app called axKit that has all the options for axKit and its apps, then that app
  could also be used to launch any other app"): on the two panes of the shared item window, the sections in one (the
  apps, the bundle's options, each app's options) and the chosen section in the other; Enter on an app starts it. It
  takes what sits at the end of each window's Options menu today (the theme, the sounds, updates, the keys file, AI help,
  axKit Tools). To settle in its specification: whether `AxKit.exe` with no argument opens it (today that starts the
  Claude Code window); its border with axStart, which stays the quick finder from any program; how a change reaches the
  windows that are open (the audit of the settings model, `road-to-6.md` section 4). After 6.0.0. **Asked on
  2026-12-03**: "the main axkit app should have a simple way for users to choose which apps start automatically so a
  user can change our default decisions": one list of the background apps (axStart, axClip, axHelp, axTemplate, any
  later), each with Start with Windows on or off, in place of the switch in each app's own Options; it goes with the
  item "Background apps started on demand".
- **A GitHub app over the gh tool** (the user's decision of 2026-11-14, when axTask's GitHub lists were removed and
  axTask became local only): a later project, an access layer over GitHub's own command-line tool.
- **axGIT, access layer for Git, back** (the maintainer's word of 2026-12-17): an access layer over the user's own
  Git on the item window, the navigator (`framework.md`), with a repository's Changes, Log and Branches as three
  levels and a text as its second pane. It shipped in 6.0.0 and left the bundle in 6.1 at the maintainer's word of
  2026-12-17; it returns with the new apps once the core is stable. Its code, tests, specification, guide, test plan
  and window scripts are whole at commit 89dd6d88 (`src/AxGit`, `src/AxGit.Core`, `tests/AxGit.Tests`,
  `docs/axGIT`, `tests/scripts/axGIT`, `manual_tests/axGIT`, `tests/fixtures/git`). What must come back with it:
  one question before a repository's hooks could run (axGIT runs none of them, and runs no git at all in a
  repository until the user has said it may, every repository asked about once); the allow-list of git settings, so
  that no git command runs while the repository's own settings hold one axGIT does not know to be harmless; and
  every git call through its one launcher and parser (root rule 12), never a window reading git's text. Its key,
  Ctrl+Shift+F2, is kept free meanwhile (`AppLaunchKeys.KeptFree`, bundle SPEC AX-8.18 rule 6), so that the access
  layers after it keep theirs; on its return the key is taken out of that list, and its row out of `install.ps1`'s
  `$leftApps`, which removes an older install's Start menu entry and console command of it meanwhile.
- **axChatLocal, a chat app over REST chat APIs** (asked 2026-11-25, high priority; its window over llama.cpp's
  server is built; specified in `docs/axChatLocal/SPEC.md`, what is left in its section 8): a conversation like
  axChatCloud's over an HTTP chat API (llama.cpp's server, any OpenAI-compatible server, and as asked Anthropic's
  and Ollama's protocols), the user picking a named API dialect, giving its address and key, and pressing Go,
  one step; dialects as data files mapping each API's requests and streamed events onto axKit's own events, with
  presets and the user's own. It reaches this computer and the local network alone (its CH-7; `road-to-6.md`
  section 4, decision 2 of the afternoon): a cloud API is axChatCloud's, and so is Claude Code. Not built: the
  Anthropic and Ollama protocols, Ollama's preset, and the user's own dialects (its section 8); no preset names a
  cloud address (its CH-3.2). The
  window is the conversation window axChatCloud has, on one shared class.

- **axRecent, the recently opened files and workspaces** (the maintainer's idea of 2026-12-18, for 7.0): a window
  that comes by a hotkey from any program and works just like axStart, with one list: what was opened lately in
  axKit's windows, files and workspaces, found by typing and opened again with Enter. It is the other half of his
  decision of the same day that axStart is a simple list of apps: the recently closed files leave axStart's search
  (`docs/axStart/SPEC.md` AS-D7, built that day), a recent file is found in the app that opens it, and this window is the
  one place that has them all. It goes on the hotkey window as axStart is. To settle in its specification: its
  hotkey; what a workspace is (a folder of axChatCloud, axTerminal or axFile); whether the list is what was opened
  or what was closed, and how long; that nothing of a sensitive app is in it; whether axStart's process holds its
  key. Item: "axRecent: a hotkey window of the recently opened files and workspaces".

- **Guided learning, step by step** (the user's direction, 2026-11-16; recorded as a direction, not to be built
  yet): new users are coming, and on some days a person wants a thing done for them, on others they have the
  capacity to learn it. Three ways to one goal, all from the same source, the goals of `docs/axKit/workflows.md`
  (`user-workflows.md`): read the steps (built: the how-to pages, axHelp); have Claude do it (built: axHelp offers
  once after the steps and runs nothing before a yes, ai-help.md AH-7.3b, rule 11); and be talked
  through it, one step at a time, each step marked done as the user does it, the next one said only then. The
  third is this entry. What it would rest on, all of which exists or is being built: a goal's steps as data (the
  scripts' goal lines and `do` steps), the windows' own events to tell that a step happened (the automation
  channel's timeline shows what a window said and where the focus went), and the workflow record's shape
  for "done" per step. What it needs first: the foundations stable (axChatCloud and axHelp in the command inventory), the goal titles heard and settled by the user, and a specification
  of its own with its cautions. Its heuristics for learners are the bundle's rules already: a key has one meaning in
  every window (rule 5, AX-8), every action says a short message, nothing happens that the user did not ask for.
- **The tasks a person does on a computer, each with every way to do it, as data** (the user's direction,
  2026-12-20; to start once the foundations are stable, with the inventory of 6.2): disability is a limit on
  performing an activity, and an accessibility conformance report (a VPAT) answers it by naming another way to
  reach the same goal. So axKit holds the how of every goal in the open: a hierarchy of the tasks a person does on a
  computer, each leaf a goal of `docs/axKit/workflows.md`, and for each goal the five ways to it written down and
  checked: asking axHelp in plain words, the command palette, the menus, a keyboard shortcut, and keyboard
  navigation alone; axKit Tools show any of them being done. The measure from outside is the maintainer's own list
  of the tasks that take him time on a computer, a document of his that is not in this repository: it is gone
  through with him, each task placed in the hierarchy as a goal axKit reaches, a goal it reaches in part, or one
  it does not reach yet, and the last two become the plan's next work. What it rests on is built or planned: the
  goals and their scripts (the workflow graph), the command catalogue held to parity with axKit Tools (6.2), the
  key tiers (above), the local axHelp (6.4). What it adds: the hierarchy above the goals, the five ways as fields of
  a goal with a check that says which way a goal lacks, and a page a person outside can read as the evidence. Item:
  "axKit: the tasks a person does on a computer as a hierarchy of goals, each with every way to reach it, held as
  data".
- **What is left of things that are built.** axChatCloud's open items are in the priorities list and on the owed
  page, as every app's are. axJSON: structured mode, a form of real input fields from templates (AJ-3), and the caret's
  path in the status bar (AJ-2.4); by the user's direction (2026-10-24) structured mode follows the item apps'
  field editing (`item-apps.md`) and gets a focused pass of its own, not started before it. AI help
  (`ai-help.md`, section 8): axDown's and axJSON's AI items with Offer a change (AH-3.2), and a path in an answer
  opened with Enter (AH-3.3). The editors: a watcher for live reload while the window stays active, only if the
  check at activation (AD-3.6) turns out not enough. Path completion (2026-10-23): asked as a shared resource for
  every path field of the bundle; it moves from `AxFile.Core.PathCompletion` to the shared projects with the first
  other app that has a path field, untangled from `FolderListing` then. The screen's picture in axHelp
  (`docs/axHelp/SPEC.md` HE-3): on that foundation, a parser that segments the screen into objects and actions on
  them (move the mouse to an object, click it), an agent the user steers by speech and keys; his thought is that
  these may be add-ons run from the launcher, each a script with a clear interface, rather than apps.
- **A gutter for the transcript views** (the user's idea, 2026-10-19, agreed as a later bundle feature): two narrow
  columns to the left of a transcript, the line number and the jump letter of the line's kind (`i`, `o`, `h2`), for
  sighted helpers, drawn next to the view and never spoken, since in an edit control what is in the text is what NVDA
  reads; and, as two options off by default, the same two as text in front of each line, which NVDA then reads on
  every arrow. What is spoken stays on demand: `l` for the line number, the jump keys with their announcements, and
  Options → Text → Markers in the text (axChatCloud FR-4.6a) for the `#` markers. The spoken-but-
  invisible variant would need a rich edit control and is not planned.
- **Custom keys to scripts** (the user's thought, 2026-10-21, kept for later rather than built): a key the user binds
  to one of their own programs or scripts, so that one shortcut runs it on the entry or the folder in hand, with the
  key table and the collision test knowing the binding. The custom programs list (axFile AF-4.11) is what such
  keys would point at; what is open is where a user's bindings live (the settings file, a submenu) and how they show in F1.

- **The years ahead.** `longevity.md` is the plan for keeping the repository a stable resource for decades: what
  keeps axKit stable, what is done and how it is held, the proposals with their cost, what breaks when, and the
  calendar (every release, every month, every October, every LTS of .NET). Open there for the maintainer:
  `longevity.md` 3.2 the organization and 3.14 the yearly pass.

- **axKit's own folder and file picker** (asked 2026-10-23; kept for later with the later apps, its priority to be chosen; spec first): in place of the Windows Open, Save as and folder pickers, an owned modal window in front of the window it serves (as the Windows picker stays), with a menu bar for the extras (favourites, sort, hidden files, "Use the Windows picker instead"). The view is axFile's folder list with its keys (arrows, Enter, Backspace, Left and Right, type-ahead; Home and End stay the first and last entry); Ctrl+Left goes to This PC, in axFile too; Ctrl+G opens the Go to field with the path completion, which also completes favourites and the known folders by name (places by name without crowding the list). The Save version adds a name field; every version has buttons for its action and Cancel. It takes axFile's list, `FolderListing` and the path completion into the shared pieces. The user weighed the Windows dialogs' familiarity against axKit's consistency; the choice was axKit's own picker with a way back to Windows'. **Asked again on 2026-11-22**, as a longer-term goal he thinks is small enough to do fairly quickly inside axKit, in two stages: first axKit's own Open and Save as in place of the Windows ones inside axKit's windows; later, as something the user turns on, the same for the Open and Save as dialogs of other programs, which have no hook he knows of, "so we mught need to do something like monitor for those system dialogs and swap them for ours by capturing user input and passing it onto the system dialog". To settle in its spec: the picker as a place inside the window, since a window has no second window of its own (AX-7.2), or as the one exception the Windows pickers are today; and for the second stage, what watching other programs' dialogs and typing into them needs (no global keyboard hook is installed today, and such a watcher reads what other programs show), which is a setting off at first and a line in `PRIVACY.md` and `SECURITY.md` if it is ever built. **To consider when the new apps are taken up** (his word of 2026-12-19, "i am really not sure how to handle this"), two roads for the second stage: a passive tracker of windows that finds a system dialog such as Save as or the folder selector, over which axKit's own picker comes up, fills the dialog's field and submits it; or one system-wide hotkey that opens axKit's own path selector anywhere and puts the chosen path in place of the selected text of the field in focus, "so they can just fill any text field with a path", as axTemplate's keys put a template in. The hard part he names: to respect the limits of the built-in dialog, a filter by file type or folders only, which the second road cannot see and the first must read from the dialog. To weigh then: the tracker listens to window events alone, never the keyboard, and reads of another program's dialog its kind and its filter and nothing else; nothing over a dialog of a sensitive app or of a program running as administrator; the second road needs nothing of the dialog and is the smaller first step.

## Asked for, not built

Ideas that are not work in hand, kept out of the priorities list at the user's word. Each idea is kept here in a
line, with the day it was asked; its full notes (the scope, the open questions, the proposal made) stay in its closed
item of the priorities list, found there by its title. An idea comes back by a new item that points here. None of
these is started, and each needs its spec first.

Features of the apps that exist:

- **axAutomate: workflows as JSON** (asked 2026-11-10): one file per workflow, each step a small fixed record with its
  operation, what to do when it fails and the message to report. **Values from the system in a workflow**, such as
  the clipboard's contents (asked the same day), waits on that format.
- **One shared shape for axList, axTask and axAutomate's workflows** (asked 2026-11-10): templates with actions,
  conditions and links, separate windows over as much shared code as possible; the automated tests as workflows the
  user can open and change.
- **axKit's lists: a filter field, symbol jumps and nesting** (asked 2026-11-12): any list filtered by typed text or a
  pattern, "filtered" said before the list's name, a symbol jumping to the next item that holds it, nested lists.
- **axGitHub: an access layer over the `gh` CLI for issues** (asked 2026-11-14, not built), on the shared item window:
  a repository's issues as items, read and changed through `gh`, which signs in and reaches GitHub in its one place
  (rule 12). It takes the place of axTask's GitHub lists, removed the same day when axTask became local only
  (`docs/axKit/reports.md` RP-7), and may reuse their components; spec first.
- **axTask: @ as assignment to people** (asked 2026-11-11), with notification of their items and a sort by assignee;
  the smart tags already gather one list per @name.
- **axTask: lists across projects gathered, notified and searched** (asked 2026-11-10): the axTask folders found under
  folders the user names, one gathered view, notifications.
- **Every operation of axKit through axKit Tools** (asked 2026-11-10). Much of it exists: the tools run a
  window's commands by name and add an axTask item (`mcp.md` MC-7, MC-8); what is left is the typed data tools of the
  other apps.
- **A remind-me skill** (asked 2026-11-10, not to build yet): "remind me next week ..." in a conversation makes an
  axTask item with its Due date, through axKit Tools.
- **axClaude: a backlog of questions** (asked 2026-11-12) that Claude keeps and asks when the time is right, proposed
  as an axTask list Claude adds to instead of asking at once.
- **axClaude: say when text was not spoken** before a question took the focus (asked 2026-11-12); knowing what NVDA
  spoke needs an add-on installed for the user.
- **axChatCloud: Claude Code's own screens**, which are not shown over the stream (`docs/axChatCloud/stream-mode.md`
  section 6); what is missed is found in the maintainer's use (SM-10.5).
- **axJSON: structured mode and the caret path**, after the item apps' field editing (the user's direction,
  2026-10-24).
- **axKit's own folder and file picker** (asked 2026-10-23), in place of the Windows pickers, with axFile's list and
  keys. Asked again on 2026-11-22 and back in the priorities list: its entry under "Still to come" says how.
- **A gutter for the transcript views** and **custom keys to scripts**: described under "Still to come".

New apps: **axList** (lists to remember as Markdown files; a draft is on the tag `archive/axlist-draft`), **axSQL**
(a SQLite browser), **axHTTP** (a REST client), **axMail** (mail over IMAP and SMTP, the largest build), **AxVault**
(Cryptomator vaults; AxCryptomator below), and, on record only, **AxWeb** and **AxCalendar** (axSettings is under
"Still to come"). Each is
described under "Later apps". Of axTemplate, the placeholders and a form behind a template are left, paused at his
word (below, under "Far future, not to build yet").

## Far future, not to build yet

Each of these the user called far future or not to be built yet; at his word (2026-11-25: "Move them to plan.md")
each was moved here from the priorities list, so that the list holds only work to be finished. Each is a line here, and its
full notes (his words, the scope, the first thoughts) stay in its closed item of the priorities list, found by the
title in the line. An idea comes back by a new item that points here.

- **A window for things and their links** (2026-11-22, "much later"; `framework.md` FW-4.13): a viewer and editor
  of a graph of items, a window type of its own. Not designed and not started; no item.
- **axChatLocal: questions over the user's own records** (asked 2026-11-30): collections of documents in a folder
  that the local model answers from, an intake check of what comes in, a record of where each document came from,
  and a family of converters to plain text; designed in `docs/axChatLocal/local-system.md` and not built. No item.
- **Installing the programs under an access layer** (2026-11-22): whether axKit installs KeePassXC or Claude Code
  itself or separate helper scripts do, with the boundary of what axKit vouches for. Item: "Access layers: whether
  axKit installs the program underneath".
- **axClaude: a self-voicing option for replies** (2026-11-14, a reflection): replies spoken by axKit's own voice so
  that their order is axKit's. Item: "axClaude: a self-voicing option for replies".
- **axDown: a comment on a line, and Claude rewriting a line in place** (2026-11-14). Item: "axDown: a comment on a
  line".
- **Comments on a selection of a document, for an AI or a human editor to take up** (2026-12-19): how a blind
  writer works on a document with other people who are not there at the same time; a spec first. Item: "axDown:
  comments on a selection of a document".
- **One list of notifications, Windows' and axKit's, to go through** (2026-12-19, to weigh when the new apps are
  taken up). With it his aim for axHelp: any action by a simple typed or spoken command, matched loosely, with every
  door (axKit Tools, the automation channel, the command inventory, templates, automations) holding the same list of
  what can be done; that part is in `local-help.md`'s item.
- **Settings that cascade** (2026-12-19): one value for the whole bundle as the default, the font size first, and an
  app's own value as a tweak over it. Item: "axKit: settings that cascade".
- **A star beside a favorite and a check box beside a selected row, seen in the list** (2026-12-19, a
  consideration). Item: "axKit: a star beside a favorite and a check box beside a selected row".
- **The consent forms of a fresh install made fewer without weakening the consent** (2026-12-19, for the last
  release of 6). Item: "axKit: a fresh install asks many consent forms on the first starts".
- **axGitHub over gh** (asked again 2026-11-14, above under "Asked for, not built"): issues synchronized and acted
  on from axTask. Item: "axGitHub: an app of its own for GitHub issues".
- **axGithubCopilot** (2026-11-13): an access layer over the GitHub Copilot CLI sharing axChatCloud's code and window.
  Item: "axGithubCopilot: an access layer".
- **axHelp as a local assistant, in release 6.4** (the maintainer's decisions of 2026-12-19; he said 6.3, and it
  became 6.4 the same day when the inventory and the menus got a release of their own before it):
  axHelp and every AI help leave Claude and run on this computer, with answers from axKit's own documents, requests
  sorted by rules, and a closed set of tools; no neural network has a part in axHelp, and a model is reached
  through axChatLocal alone. The plan is `local-help.md`; the four entries
  on axHelp and Shift+F1 below are parts of it or follow it. Item: "axHelp: a fully local assistant on llama.cpp with
  one fixed model, in place of Claude".
- **axHelp on the item in focus** (2026-11-15): "move this to my documents" said to axHelp about the focused item,
  done for the user, with how to do it oneself as a follow-up. Item: "axHelp: a request about the item I am on".
- **axHelp: a search index or grammar rules, and a log of questions and whether the answer served** (2026-11-17).
  Item: "axHelp: a stronger way to find answers".
- **axHelp and AI help for another AI service** (2026-11-22). Item: "axHelp and AI help: easy to configure". With it
  (2026-12-14): axHelp set to answer through either axChatLocal or axChatCloud with one of its services, one plain
  choice for the user, "a complex thing that we need to make really easy for the user to adjust"; not before the
  next line is settled.
- **axChatCloud: a second program behind it, and how openly its menus show that programs differ** (2026-12-14): the
  user's thought is an interface options menu and a backend options menu; how transparent to be about different
  backends having different options is planned when a second backend is hooked in. What is done before that, for
  6.1: every Claude Code thing gathered into one home apart from the interface options. Item: "axChatCloud: a home
  in the menus for what belongs to the program behind it".
- **Natural-language operations through Shift+F1**, and what Shift+F1 is for beside axHelp (2026-11-24). Item:
  "axHelp and Shift+F1: natural-language operations".
- **A class and an id for every element, recent items and actions, analytics** (2026-11-24): the scaffolding for
  localization, Shift+F1's context and unambiguous automation. Item: "axKit: a unique id for every item".
- **An action history with undo across the open apps** (2026-11-23). Item: "axKit: an action history with undo".
- **axKit's own Open and Save as**: its entry under "Still to come" says how. Item: "axKit: axKit's own Open and Save
  as".
- **Guided learning**: its entry under "Still to come". Item: "axKit: guided learning".
- **Localization into other languages**, tied to the ids above. Item: "axKit: localization into other languages".
- **Sound as events over OSC to a separate audio engine** (2026-11-14). Item: "axKit: sound as events sent over OSC".
- **The keyboard actions of the focused item as a list on one key** (2026-11-21), beside the context menu and F1.
  Item: "axKit: the keyboard actions of the item in focus".
- **axTask: AI operations over a list**, such as grouping by theme (2026-11-22, from the old feature list). Item:
  "axTask: AI operations over a list".
- **axTask: a portable copy of a list or of all lists, and bringing one in** (2026-11-22). Item: "axTask: save a
  copy of a list".
- **axTask: the approval of outside reports made simpler** (2026-11-24), to discuss what felt slow first. Item:
  "axTask: the approval of outside reports made simpler".
- **axTask's lists on a phone**, synced by any service, with an open format anyone could write a viewer for
  (2026-11-22). Item: "axTask: the lists on a phone".
- **Placeholders in a template and a form behind it** (paused 2026-11-23). Item: "Editors: placeholders to fill in a
  template".
- **The item window's file field** (proposed 2026-11-14 for earcon lists that axKit does not have; parked at
  his word): a field holding a file beside the item, opened in the axKit app for its kind or
  played in place with Enter. Item: "Item window: a file field".

## Later apps

Each would be one more app of the bundle, a window per thing worked on, added the way `adding-an-app.md` says, with
no library dependency (B-10), local first (B-15), on plain files in clear formats that an AI system or a script can
read and change as easily as the app does. The order the user set for any of them: the specification, then the
infrastructure, then the build.

- **axMessage, one window for messaging services** (asked 2026-12-20, far future, after axSettings): "i am being
  locked out of my phone through complex interfaces and i would love a unified messaging app interface here"; he
  asked whether WhatsApp can run from a client of axKit's own. To verify when it is scoped: WhatsApp gives a personal
  account no interface of its own (the unofficial clients pose as a linked device, against its terms, and are a large
  cryptographic build), while mail (axMail, below), Signal through its command-line program, Telegram and Matrix
  allow a client of one's own. Each service is a network contact of his decision (rule 8), behind its one place (rule
  12). Item: "axMessage: one window for messaging services".

- **AxCryptomator** (asked 2026-10-18; no spec yet; Cryptomator is a product name too, AxVault the alternative): a
  window to unlock and lock Cryptomator vaults, since the desktop app's JavaFX window reads poorly with NVDA: a list
  of known vaults, unlock with the password asked in a notice, the unlocked vault as a drive or folder with "Open in
  axFile" on it, lock. The engine: the project's own `cryptomator-cli` as a process per vault, kept running while the
  vault is unlocked and ended to lock it; it takes the password on standard input or from a file and mounts the vault
  (WinFsp, which the desktop installer brings) or serves it on a local address. The vault format (scrypt, AES-SIV, the
  rest) is never reimplemented. To verify before the spec: the current release's Windows support and mount options,
  and how it lives beside a running desktop app. Local first (B-15): the vault's cloud copy is the user's sync client's
  business. **Asked again on 2026-12-02, as axEncrypt** ("adding axCryptomator would be a nice addition to axPass.
  maybe we call it axEncrypt"; the name is his first thought, not settled), for 7.0 or later, and with a second use:
  "an optional encryption layer for nested directory flat file data bases", so that a folder of axKit's own plain
  files (axTask's lists, notes, any folder of `Documents\axKit`) can lie inside a vault, encrypted file by file, and
  the apps read it as the plain folder it is while the vault is unlocked. This is the way a password on a file can come
  without breaking the rule of `road-to-6.md` decision 8 (axKit does not encrypt its own data; a program built for it
  does, and axKit is the access layer). It is a sensitive app as axPass is. To settle in its specification: whether
  the vault's password may be an entry of the KeePass database, fetched through axPass at the user's word; what an app
  says when its folder is in a locked vault; and what axKit keeps outside the vault of a file inside it (recent lists,
  logs: nothing of its content). Item: "Files: a password on a single file, to consider".
- **axList** (asked 2026-10-23 as AxList, with AxTask, placeholder names; the user keeps the two in view as separate
  apps, 2026-11-06): a list manager for things to remember and to arrange, with bullet, numbered and checkbox lists
  nested in plain Markdown files, one file per list; later, links between items for mind maps, curriculum planning,
  recall in plain language and structured storage. Its specification, guide and test plan are in the git history
  (`git show fc3109e6:docs/axList/SPEC.md`); its section 10 holds what to settle with the user before the build (what
  a checkbox item means beside axTask, whether the Tasks view across lists stays, the first step of links). Nothing is
  built on `main`; the draft code is the tag `archive/axlist-draft`. Other names considered: AxNotes, AxTodo. The rule
  the user set for both axList and axTask: plain text files on disk with a clear, documented format, so that an AI
  system or a script can read and change them as easily as the app does; no database the user cannot open in axDown
  (axTask's JSON files meet it one way, axList's Markdown another).
- **axBudget** (asked 2026-12-22; the name is a placeholder; no spec yet, he helps to write it when new apps
  start): budgets of several accounts. His words: "i have multiple accounts and i need to track the grant and start
  amount and current amount and committed for things and then i need to know which are recurring and which are in
  which status", and "i would also want a personal budget system, but that would likely be the same in some
  configurable way just like axtask so that different budgets can have different types of metadata". A first
  reading, to settle in its specification: on the shared item window, as axTask and axPass are; a budget is a folder
  of plain JSON files, one a line of the budget, with the budget's own list of fields in its `list.json` (a grant's
  budget and a personal one differ only there); an account has its start amount, and the current amount and what is
  free are reckoned from the lines, never typed (spent, committed, recurring, each line with its status). To settle
  with him: what an account and a line are called in his work; which sums he wants said and on which key; how a
  recurring line is entered once and counted each period; whether amounts come in from a bank's or a grant office's
  file, and in which format; one currency or several. Local only, no network. Item: "axBudget: budgets of several
  accounts".
- **axHTTP**, a REST client: requests with a history, the reply as a transcript, a JSON body opened in axJSON.
  Postman and the like are web views. .NET's own HTTP client; network use only on the user's command. axChatLocal
  (above) is the specialized app for chat APIs and comes first.
- **axSQL**, a SQLite browser: the tables, a query field, the result as a list read row by row with a key for the
  whole row. Windows ships SQLite (`winsqlite3.dll`), so no library.
- **axMail**, a mail reader and writer: the largest daily need and the largest build (IMAP, SMTP, OAuth sign-in for
  Gmail and Outlook), so it waits until the small apps have proved their patterns.
- **On record only** (2026-10-23): **AxWeb**, a simple browser for reading the web as a transcript of headings,
  links and text (the hard part is the engine: WebView2 is a web view, which B-10 rules out, so a reader over
  fetched HTML is the likely shape); **AxCalendar**, dates and reminders (shared with axTask's due dates).
- **axCalendar's first job, asked on 2026-12-03**: the time there is, beside axTask's work there is. The user asks
  how many hours he can put into a project before a date and how it fits the plan, and hears the free time in
  whole blocks: seven windows of four minutes across a busy day count for nothing, a continuous morning does. The
  shape (the assistant's, not yet his decision): axTask keeps the work (items, dates, estimates, the order) and the
  timeline; axCalendar keeps the busy times and gives the free blocks of each day; the same timeline function then
  takes its hours from those blocks in place of the list's plain "hours a day". The smallest block that counts is
  a setting the user states and every answer repeats, never a hidden number. Open: where the busy times come from
  (typed in axCalendar, a calendar file kept on the computer, or a calendar fetched from a service, which would be
  a new network contact and his decision, rule 8).
- **A plan of the day that keeps itself true, asked on 2026-12-20**: from axTask's work, the practice app's items
  and whatever else has a time, a schedule and an agenda he is led through with estimated times; when something
  slips, grows or is put off, the plan is worked out again and he is asked how to order what no longer fits. All of
  it plain, deterministic code: the long-term goals he set, the time there is (axCalendar's free blocks), the
  estimates, and a flag whenever the work does not fit the time, with the goals that are squeezed named, down to the
  question of which goal to drop so that the others succeed. It is what the development plan of this project does by
  hand (Order, Next step, Waits on, the releases), made a tool for any part of a life. An outside AI may be asked to
  weigh what an ordering or a removal would cost, as an option and by his own choice each time (rule 8, rule 11):
  nothing of the planning depends on it. Nothing is designed yet: the axCalendar item holds his words.
- **Not planned**: a full browser (a web view, B-10; AxWeb is a reader) and a PDF reader (Windows has no built-in
  way to pull text from a PDF; axPreview's picture renderer reads scanned pages through Windows' own OCR).
