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
   API, never in a wrapper: a program's permissions of the window (below, "The permissions, decided 2026-12-23 and reshaped 2026-12-24"),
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
   in the order his sitting decided, axFile first and axTask's Context menu in submenus one level deep; and in
   every window one key turns Ask (whether programs may ask that window at all) on and off and says the new state.
   A program's calls are judged in the window's gate by the eight permissions; until layer b brings the alert, a
   call past a boundary is refused or asked as it is today.
5. **Layer b**: notices and forms, the read-only Markdown element first. At its end he hears a form or a notice
   that arrives by itself land on its read-only text, which he reads with the arrows; a program's request past a
   boundary raises an alert in its window, with four answers and its text in the same element; and one command of
   his ends every answer he gave for a session at once.
6. **Layers c, d and e**: starting and global keys, the settings as one store, the windows themselves. At its end
   he hears his global keys come from one background process with one Startup entry, and finds the Permissions
   form in the axKit menu, the Options menu and the Session menu, with the seven roles and the eight permissions in
   it, Ask among them; a setting can be changed by its name. Layer e changes nothing he hears, and every app's window scripts,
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
  gains Send to; axTask's Context on an item gathers Read, Edit and Move into submenus; the console type's places
  (Alt+1 to Alt+3) and its field's Send and guard move into the conversation window (`ConversationForm`), so that
  axCalc gains the places and axChatLocal drops its own copy (his answer of 2026-12-24, D4). With it: a program's eight permissions and their boxes in the gate, Ask among them, and
  Ask's one key, Alt+F1, which says "Programs may ask this window: on" or "Programs may ask this window: off" (his
  answer of 2026-12-24; below, "The permissions, decided 2026-12-23 and reshaped 2026-12-24"; they take the place of the one key with a
  level and a duration that was planned here, which falls away). Alt+F1 to Alt+F12, never Alt+F4 (Windows' Close),
  are one family of toggles and cycles, the same in every axKit window and inside axKit's windows alone, never
  system-wide; each key of it but Alt+F1 is given out when its setting comes, at layer d's sitting. All of it after the table of capabilities and read a second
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
  given for a session (below, "The permissions, decided 2026-12-23 and reshaped 2026-12-24"); layer a closes with the gate and no alert.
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
of the sensitive apps encrypted under a key that axPass unlocks (below, "The permissions, decided 2026-12-23 and reshaped 2026-12-24").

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

### The permissions, decided 2026-12-23 and reshaped 2026-12-24

What a program may do in a window, and through which door. The maintainer decided it in statements of his own: 31
on 2026-12-23, after the first draft had been read for security, and more on 2026-12-24, in sittings that took the
five permissions of the first decision apart into eight independent permissions and seven roles. A number in
brackets below is the number of his statement (S1 to S83); where a statement of 2026-12-24 (from S32 on) differs
from an earlier one, the later one stands, and the latest (S76 to S83) set the roles. The names below are the names
he hears (S60, S77); the names in code and documents follow them when the model is written. For a reader of the
older documents: Read stays Read; Control is now Edit here; Automate is Move my focus; Agency is split into Send to
my apps and Run commands; Admin is Change switches; the switch for requests from outside is Ask. Nothing of it is
built ("What waits", at the end).

#### Who asks

1. The permissions say only what a program may do in a window. His own keys, menus, palette and forms are never
   judged by them (S3, S35).
2. There is one actor at every outside door: a program. A script and an AI program are the same thing and get the
   same questions. No outside door carries an answer given beforehand; such an answer belongs only to a workflow
   whose content he agreed to in axAutomate (S1).
3. The design says, on its consent screens too, against whom it holds: a program that reaches axKit only through
   axKit Tools or the API; not a program that runs as him with leave to write files, run a shell or
   send keys. The consent screens also say that a program running as him can read any window (S2, S44).
4. Every request to a window names that window, and that window holds its own permissions: no request is for all
   windows; the tools that name no window are judged as plan statement 81 says. A window is a session: it ends when the window closes, when its process ends, and at the Session menu's
   new session or restart; it does not end when the window hides or is minimized, and a window opened from another
   inherits nothing of the first one's session (his answers of 2026-12-23).
5. The askers are one closed list of four, the same for every permission, every confirmation, every rule of what no
   program does, and the inbox: his hands; axHelp; a workflow of axAutomate with the privileges he gave it at its
   start; and an outside program, through axKit Tools or the API. Every rule, and every row of the table of
   capabilities, records for whom it allows and for whom it blocks, by asker; the table names each action that can
   end one of axKit's own processes or the screen reader (S52, S65, S66).
6. Each asker has a list of named exceptions, kept as data: one row per exception, with the window or the action it
   concerns and its reason. An exception is added one at a time, at his word (S81).
7. His hands are never limited by a permission, a box, a confirmation or a rule of what no program does; the forms
   are his (S35). They need no exceptions.
8. axHelp is judged by each window's permissions like any other program; the threat model of an on-device AI of
   2026-12-03 stands (S81). Its exceptions: what it adds goes in directly, past the inbox, whether he asked for it
   in so many words or not (S52, S72). Two possible later exceptions, each to be designed and added at his word:
   reading a field that hides what is typed, behind his authentication, and a protected path for ending one of
   axKit's own processes (S65).
9. A workflow of axAutomate may do anything, but it is detected and he is informed before he runs it; there is no
   signing, no stored hashes, and nothing is forbidden now; cutting the most dangerous acts later, and shipping
   set-up scripts inside axKit, stay possible (S19); except what plan statements 65 to 67 say no program does,
   which holds for a workflow too (S66). Its privileges are his consent at its start: the statement of
   the workflow with its warning and checkbox, and the second consent of statement 11. Its exceptions: what it adds
   goes in directly, past the inbox (S52); and with the privileges it needs it may end one of axKit's own processes
   or a running screen reader (S65).
10. An outside program is judged by the window's permissions and their boxes; past them, the alert (S1, S4, S7). It
    has no exceptions.
11. The second consent of a workflow lists each act of it that a confirmation covers (plan statements 57 to 63), and each
    change of a switch in a window the run did not open, a lasting permission and Ask turned on there among them,
    each with a checkbox of its own, so that he hears each one; none of them is asked again during the run. A
    checkbox of the same consent, his option, remembers these approvals for later runs while the workflow's content
    is unchanged. A workflow with none of these acts gets only the first consent (S19, S26, S82; "Yes, two
    confirmations", his answer of 2026-12-23).
12. A step axKit cannot state from the file (a command line, a text sent to a shell or an agent, a start by a path,
    a target known only at the run) puts the workflow behind the first consent's warning and checkbox, once
    for that content. The agreement is remembered against a mark of the content, so that a changed file asks again;
    the mark records his agreement and is not the signing or the stored hashes he set aside (S20, S28).
13. A window he already has open asks him once, in that window, the first time a workflow touches it, and remembers
    until it closes. A window the run starts itself reads his agreement from axKit's own record and asks nothing
    (S21).
14. A step of a workflow never turns Ask on in a protected app's window; a workflow that needs the app stops and
    tells him to open it. A workflow does not run Copy password in a protected app, and no run is started by a
    trigger while he is away, for now (S28, S31).
15. The statement of a workflow takes the place of axAutomate's present rule of consent; until it is built,
    axAutomate's specification and the guide's warning stand (S22).

#### The permissions

16. A window has eight permissions and no ladder among them: each is on or off by itself and none turns another on.
    Where one is of little use without another, the dependency is written below and the form says it, without
    turning the other on (S67, S74, S75). Every permission but Ask acts only while Ask is on.
17. Some have boxes: an approval given ahead for one kind of act, which then goes without a question. Unticked, the
    program may still ask for that act, a question each time; the words under each box say that a tick is an
    approval given ahead and not the only way the program gets the act (S53, S75).
18. His hands set them in the Permissions form, one kind of form reached from three places, each inheriting from the
    one before: Permissions in the axKit menu, the defaults of axKit that every window takes; Permissions in the
    Options menu, this app across all sessions; Permissions in the Session menu, this session alone, called the
    Session form below. The form has one heading, "Programs may", and under it a checkbox for each permission with
    its boxes under it; what he hears is the heading and the phrase (S3, S25, S60). It is the same inheritance as
    the font size and the other settings to be unified, and is built with the settings store (layer d). Until then
    today's two switches stay as they are, and past them only the alert gives a program more.
19. Some permissions and boxes may not be set in every scope; each says so below (S70, S78, S79).
20. Without Change switches a program can never ask for a whole permission: an alert gives only the one command it
    names (S4, S11).
21. The table of capabilities gives every command, every tool of axKit Tools, every kind of step of a workflow and
    every setting the permission it needs (S14).

*Ask.*

22. Heard: "Programs may ask". Requests from outside reach this window at all: through the API, through axKit
    Tools, and from workflows. Ask is the door; the seven others say what a request let in may do (S25, S34, S35).
23. While Ask is off, every request from outside to the window is refused, with no alert, whatever else is on. The
    refused program is told only that the window takes no requests, so that axHelp can tell him how to open it; a
    window that refuses is not listed by the tools that name no window. The axKit menu and the Session form are
    never withheld, so his own hands can always turn Ask on (S25, S27, S28).
24. While Ask is on and nothing else is, the window still takes requests: each raises the alert (S7, S25).
25. Where he has set nothing, as on a fresh install, an ordinary window starts with Ask on: a program's request
    raises the alert and he answers it. Turning Ask off is what he does, by the key or the form. A protected app
    starts every session with Ask off (S30).
26. One key in every window, the same everywhere (a bundle key), turns Ask on and off in that window and says the
    new state: a person who is stuck can be told one key, after which axHelp can help through the alerts. The key is
    Alt+F1, and it says "Programs may ask this window: on" or "off" (S29; his answer of 2026-12-24, layer a above).
27. A program turns Ask on only through Change switches, a confirmation each time, and never in a protected app
    (S26, S31, S36, S73). Ask has no boxes; it may be set in all three scopes.

*Read.*

28. Heard: "Programs may read". Nothing changes; the program sees what the window shows and holds, its state and
    what it said, and a closed list of the app's switches and values, through that app's own window, each app's
    list in the table of capabilities. Command lines he typed, folder lists, agreements and the word said before a
    question are never read, nor is the content of a field that hides what is typed (S15, S65).
29. While Read is off, the window is not on the list of windows a program reads, and a read raises the alert (S7,
    S40).
30. Read hands the text to the program, which may send it on by its own ways; so asking about a window, or sending
    a window's text to an agent, takes no confirmation (S73). Read has no boxes; it may be set in all three scopes.

*Edit here.*

31. Heard: "Programs may edit here". What the window holds changes, in the window's memory, and he is not moved: his
    caret, row and focus stay, since a program reads and writes by a place of its own. It covers typing into the
    window's own fields (except the fields of plan statement 72), the moves, formatting, Undo, and clearing (S44,
    S51, S60).
32. Its only two ways out of the window are the window's own file and the clipboard; nothing reaches another window,
    a setting or the program under the window. Box Save without asking: the Save of the file the window itself holds
    goes without a question. Box Copy without asking: a copy or a cut to the clipboard goes without a question.
    Unticked, each such Save, copy or cut asks every time. A paste by a program asks every time; no box covers it
    (S38, S39, S44, S47, S53).
33. In an item window (axTask first, then axTemplate, axAutomate and axMCP's list), a change by an asker that is not
    a trusted source goes to the inbox (plan statement 73), and the Save box is not offered there: the inbox is its save
    (S48, S49, S69).
34. Edit here is of little use without Read, since the program changes what it cannot see; the boxes need Edit here.
    Edit here and its boxes may be set in all three scopes (S79).

*Move my focus.*

35. Heard: "Programs may move my focus". The user is moved: his focus, caret or row, a filter, an opening inside the
    window, and so what NVDA says next (root rule 1 is the reason for this boundary). It is his attention, not reach:
    no content changes and nothing goes out (S55). A path opened by such a command outside the folder the window is
    on asks (S9). It has no boxes; it may be set in all three scopes.

*Send to my apps.*

36. Heard: "Programs may send to my apps". Handing something from this window to another axKit window, or opening
    another axKit window with an argument, which takes it only through its own Ask; and writing a file other than
    the window's own: Save as, an export, a new file, a rename, a move, a delete. It reaches no program that is not
    axKit (S42, S57).
37. Box Write without asking: such a write goes without a question. Unticked, each such write asks. A delete that
    nothing brings back confirms either way (S79).
38. Starting a protected app or handing it a file confirms each time; the app's own permissions stay off until his
    hands open them (S56, S65).
39. Send to my apps may be set in all three scopes; its box for the session or one app, never as axKit's default
    (S78, S79).

*Run commands.*

40. Heard: "Programs may run commands". Free text to the program under the window (a shell, Claude Code, an MCP
    server), a start of a program, an address opened, a process ended (S47, S71).
41. It asks, with the alert's four answers: every free text sent, with the whole text shown; every start of a
    program or of a path a program names; every address taken from data. Ending a process the window did not start
    is the fourth confirmation (plan statement 61), whatever is on. A yes for the session to a send covers every later send in that window, and that alert says so with the
    same warning as the form; a yes for the session to a start, a path, or a command that acts on rows or a
    selection holds only for what the alert named (S8, S32, S71).
42. It does not ask for axKit's fixed addresses, a start from his own closed list, Interrupt and Escape to the
    window's own child, an access layer opened on his own folder, or a path under the folder the window is on (S9,
    S71).
43. Box Run without asking: the question of statement 41 ends; each call is still said as it happens and logged.
    Free text sent to a shell or an agent is the one thing axKit cannot judge, since it can write anywhere: with the
    box unticked the question shows the whole text, and with it ticked nothing is shown before it goes. The box is
    ticked behind a warning and a checkbox, and in a terminal the form says that this is every permission on this
    computer (S9, S47, S75).
44. Run commands is of little use in an access layer without Read. It and its box may be set for the session or one
    app, never as axKit's default (S70, S78, S79).

*Change switches.*

45. Heard: "Programs may change switches". A program may ask to change a permission or a box of this window or of
    another window, or to turn Ask on in a window, a confirmation each time (S26, S36, S65). This window is treated
    as another window: with Change switches on, no switch changes without his yes (S73).
46. While it is off, no question offers a change of a permission (S11). A program never turns Change switches on
    itself, here or in another window, and never changes a protected app's access (S13, S31, S73).
47. A change a program asks for at the app's scope or for all of axKit is a lasting widening, the first
    confirmation, asked as one with this one (S65, S78).
48. An app's own settings, other than the permissions, are changed by a program only under Change switches, by the
    setting's name through the settings store, asking each time; until the store is built, by his hands only (S80).
49. Change switches has no boxes, since it always confirms. It may be set for the session or one app, never as
    axKit's default (S79).

*Answer the program's questions.*

50. Heard: "Programs may answer the program's questions". What the program under the window asks him (in
    axChatCloud, Claude Code's permission requests, plans and questions) a program may answer like any other
    command, said as it happens (S65).
51. An answer that makes the program's own permission last (its permission mode, a folder's full permission) is a
    lasting widening: the first confirmation (S65).
52. It is of little use without Read, and has a meaning only in a window over an agent; a second agent beside Claude
    Code fills the same place (rule 12). It has no boxes; it may be set for the session or one app, never as axKit's
    default (S79).

#### Across every permission

*The alert.*

53. A program's request past what is on raises an alert in its window, which can give only the one command it
    names. Every alert, in any window, offers four answers: deny once, deny for this session, allow once, allow for
    this session, as the permission questions of axChatCloud have them; what is asked is explained in its read-only
    Markdown element (S4, S5).
54. "Allow for this session" covers the one command named in the alert, in that window, until the window closes, not
    when it hides; never a whole permission. "Deny for this session" ends the asking for that command in that
    window; after a deny, the minute in which the window asks nothing again stays (S6, S7).
55. An alert in a window that is not in front makes its sound once, takes no focus and waits. An alert never takes
    his first key: no key is held back for a time, an alert lands on its list, and an answer is sent by Enter
    pressed twice; a notice or a form that arrives by itself lands on its read-only Markdown element. Alerts of
    several windows queue (S7).
56. One command of his ends every answer he gave for a session at once. It ships with the alert, in layer b (S7).

*The five confirmations.*

57. Five kinds of act confirm whatever is on, in every role and with every box ticked: allow once, deny once, deny
    for this session, and no yes for the session. Each names the act and its target in one sentence and opens with
    the caution of rule 11 (S65, S68, S73, S75).
58. The first: a lasting widening of what programs may do: an app's or axKit's permission, axKit Tools' switches, a
    folder's full permission in axChatCloud, Claude Code's permission mode, the inbox's trusted sources (S65).
59. The second: a change of what will run later without him: Startup, a scheduled start (S65).
60. The third: a delete that nothing brings back: outside the Recycle Bin, emptying it, an overwrite that no undo
    holds; not a Save of the window's own file, not a clearing with its undo (S65, S73).
61. The fourth: ending a program the window did not start (S65).
62. The fifth: sending a report. A program may open and fill the report form, and its Send confirms (S73).
63. Two more acts confirm each time, under their own permission: a change of a switch (Change switches, statement
    45) and starting a protected app or handing it a file (Send to my apps, statement 38) (S65, S73).
64. His hands are never asked these; axHelp and an outside program always are; a workflow has them in its second
    consent (statement 11) (S81, S82).

*What no program does.*

65. Whatever is on and whatever the role, no asker but his hands: switches off what tells him a program acted (the
    log of axKit Tools, the spoken line of each act, the sound of a question); reaches axKit's own folders and files
    (settings, the consent record, logs), however spelt or linked, a setting changing only by its name through the
    settings store; reaches a network path, a device path, a hidden stream, a second name or a place without a true
    path; or is answered by a window that holds a file of axKit's own folders, which answers no request and says so
    in its title (S65).
66. No program reads the content of a field that hides what is typed, and none writes into one for now, since an
    overwrite or a clearing of a stored password is a loss. A tightly managed route by which a program fills such a
    field where nothing is lost is to be designed (S65).
67. No outside program ends one of axKit's own processes or a running screen reader; a workflow with the privileges
    it needs may (statement 9), and axHelp perhaps later (statement 8). Any asker may close the windows it started
    itself; closing its own window is not ending axKit's process (S65).

*Only axKit's own files are guarded.*

68. The permissions guard axKit's own program files and nothing else of that kind. Every other file, another
    program's settings and history among them, is an ordinary file under the permissions, with the third
    confirmation for a loss that nothing brings back. A guard of an outside program's own files inside its access
    layer may come far later (S65). The hooks and settings of git and of Claude Code are such ordinary files, and no
    second confirmation covers them (his answer of 2026-12-24: "writing any file is just writing a file. but direct
    influence over the window is managed by us in axkit... i do not want to have a list of protected files that we
    manage. we can use something like gitignore in the future to let users do that for themselves"); a list of files
    the user keeps for himself, in the shape of a `.gitignore`, comes later ("Far future, not to build yet", "Files
    the user guards for himself").

*No side door.*

69. Anything that changes a permission, a setting or what will run is never reached by a side door: it is judged at
    the door by the path written, whatever command writes it. axKit's own folders and files and the consent record:
    never (statement 65); a permission: only by Change switches; Startup and a scheduled start: the second
    confirmation; a workflow file: its content mark makes a changed workflow ask before its next run. Free text sent
    to a shell or an agent is the one honest limit, shown whole in the question of Run commands unless Run without
    asking is ticked (plan statement 43) (S47, S73).

*Program state, clearing, composing.*

70. Program state that a program's call causes (a recent list, axCalc's line, a speed, a place remembered, a sort)
    is not written: only his own actions are remembered, and what must be kept goes to an encrypted store later
    (S50).
71. Clearing is Edit here, like Backspace in a field (Clear transcript, Clear history, Clear queue, Remove), and each
    clearing gets an undo held in memory: everything a program does under Edit here he can take back (S51, S73).
72. No program composes in a field where his Enter has a large consequence (axTerminal's command field, a message
    field his Enter sends): it puts the line on the clipboard and he pastes it himself. A text or a selection a
    program places where his own next key sends it or acts on it is judged by what that key will do with it (S10,
    S54).

*The inbox.*

73. A program's change in an item window waits in one inbox for his approval, not in a pending state scattered in
    each app. Each entry carries the window and app it was sent to, the session of that app, the asker, the time
    received, tags, and the change itself to read; he filters, sorts, and approves or rejects one entry or a
    selection (S48, S49).
74. The trusted sources write directly: his hands, axHelp and a workflow of axAutomate with the privileges it needs,
    the last two by a named exception (statements 8 and 9). Every other asker lands in the inbox, whatever box is
    ticked; a change of the trusted sources is the first confirmation (S52, S65, S69, S72).

*The protected apps.*

75. axPass, axClip and axHelp are the protected apps; axChatLocal is a chat app under the permissions, like
    axChatCloud. Their forms say in one sentence what this protects against and what not: a program running as him
    reads an unlocked app (S59, S61).
76. A protected app inherits nothing and is opened to programs only for the session, each time through its own form,
    with a warning that says the dangers and a checkbox that acknowledges them, a button alone not being enough;
    there is no grant for all sessions, and nothing is stored. It starts every session with Ask off, and only his
    hands, in that form, turn Ask on (S16, S17, S27, S31).
77. Its form offers Ask, Read, Edit here, Move my focus and Send to my apps; not Run commands, Change switches,
    Answer the program's questions or Copy without asking, so a copy from a protected app always asks. Its free-form
    commands (sending, pasting into another program, opening an address, and their kind) are his hands only (S56,
    S72, S73).
78. His thought on such a form, to be weighed when the inventory of forms says which questions are of this kind: a
    startling sound at its arrival, and its button says what is missing ("you must check the box above to
    proceed"); he does not like the added steps and sees no other way yet.
79. Their stores are to be encrypted under a key that axPass unlocks. axKit's own handling of the KeePass format
    comes in stages, aimed at compatibility with the KeePass apps of a phone, and nothing of it is started before
    the local axHelp is done (S18, S62).

*The caution of rule 11.*

80. The caution of root rule 11 stands in full beside Run commands, Answer the program's questions and their boxes
    when he turns them on, and on the role Delegate; it comes first in every confirmation and every question of Run
    commands; and each act is said as a program's as it happens. Rule 11 and SPEC AX-11.12 gain that sentence (S65,
    S68).

*The tools that name no window.*

81. The tools of axKit Tools that name no window (opening an app, listing the apps, drafting a report) are judged by
    the permissions set for all of axKit, in the Permissions form of layer d: opening an app counts as Send to my apps, what
    is set for every app as Read; a report's Send is the fifth confirmation (S28, S64, S73).

*Spoken steps.*

82. The spoken steps of a workflow are free in windows the run started on its own desktop; the speech of a window
    of his is given to a workflow only where that window has the role Delegate; the speech of a protected app is
    never given to a workflow (S63, S83).

#### The roles

83. A role is a named set of permissions and boxes that he gives in one step. Each role holds everything of the one
    before it, while the permissions themselves stay independent and can be set one by one instead; Ask is on in
    every role (S67, S74, S76).
84. Requester: Ask. Reader: adds Read. Editor: adds Edit here, without its boxes. Assistant: adds Move my focus and
    both boxes of Edit here. Collaborator: adds Send to my apps. Operator: adds Run commands, asking. Delegate:
    everything, adding Run without asking, Write without asking, Change switches and Answer the program's questions
    (S76, S77, S79).
85. What he hears names the role: "Give programs the role: Editor" (S77).
86. Requester to Collaborator may be given in any scope; Operator and Delegate for the session or for one app, never
    as axKit's default. In every role the confirmations still ask and the rules of what no program does still hold
    (S75, S78).
87. How the form shows them, a proposal to be heard at layer d: under "Programs may", first a plain list of the
    seven roles with a last line "Set one by one"; picking a role ticks the checkboxes below it, and each checkbox keeps its name, its sentence and its
    dependency. When he changes one checkbox after picking, the list says the role with the change, and the window's
    state is exactly the checkboxes. Delegate carries the caution of rule 11 and a warning with a checkbox before it
    applies (S67, S68).
88. In a protected app's form only what it offers is set: the roles up to Collaborator, without Copy without asking;
    Operator and Delegate are not offered (S72).

#### What waits

89. Nothing of it is built. It is written into the bundle's specification, the security record and the table of
    capabilities first, and read a second time in full, since it is trust.
90. The order: the table of capabilities (step 3 of phase 3) and these writings come before anything of layer a's
    gate; the gate of layer a judges a program's calls by the eight permissions and their boxes, and until layer b
    brings the alert a call past them is refused or asked as it is today; the alert and the command that ends every
    answer for a session come in layer b; the three forms and the roles with the settings store, in layer d; the
    inbox with the item window, in layer e, designed with him first; the encryption of the protected apps' stores
    after phase 4.
91. To be built before the gate ships, each held by its tests: a check that no asker reads a protected app or a
    hidden field (a protected app only after his own opening of its form for the session, a hidden field never); the
    content mark of a workflow; the undo of every clearing, before clearing moves into Edit here; the inbox, before an
    outside program's change in an item window is taken under Edit here; the change of the protected apps, axHelp in
    and axChatLocal out, in code, specifications, security rules, the table and its tests together; and the sentence
    in rule 11 and AX-11.12, at his yes on that file.

Still open, waiting for his answer:

- The order of an alert's four answers, and the key of the command that ends every answer given for a session,
  both at layer b's sitting.
- Whether a protected app's window asks, with its warning and checkbox, before Alt+F1 turns Ask on.
- How a window's title says its permissions, in place of today's "(axKit Tools: none)", "(axKit Tools: read)" and
  "(axKit Tools: read and control)" (bundle SPEC.md AX-9.6).
- Whether a permission may also be given for a limited time, beside the three scopes of statement 18.
- The route by which a program fills a hidden field where nothing is lost, and any further exception of axHelp,
  each at his word.
- The design of the inbox, at its own sitting before layer e.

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
  with the measure as data: the goals a person has at a computer as a hierarchy of tasks (`docs/axKit/taxonomy.json`,
  its page `docs/why/goals.md`; the list of tasks with their descriptions and estimates left the public repository
  on 2026-12-24 at his word) and the benchmark over them (`docs/axKit/benchmark.json`, its page `docs/why/benchmark.md`).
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
- **Files the user guards for himself** (2026-12-24, "we can use something like gitignore in the future to let users
  do that for themselves"): a list the user keeps, in the shape of a `.gitignore`, of files no program may write
  through axKit; axKit itself guards only its own program files (the permissions, statement 68). Not designed; no
  item.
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
