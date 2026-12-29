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
They run from today through phase 4 and the fold of axTemplate into axPass after it, in this order. Where a step
below says "decided 2026-12-25", it is decided and not built; the statements under "The permissions" and "The
decisions of 2026-12-25" below say each in full.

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
   3a. **The shared code in its folders** (his answers of 2026-12-25 on the refactor plan of the shared code).
   Before layer a, only the moves that change no behaviour: the tree of the shared window code as a table with its
   check; the files of `AxKit.Core` into its folders, twelve new ones beside the ten that exist (his decision of
   2026-12-25: "Core's folders: move now, the twelve names"), Core first, the foundation before the framing; then
   the files of `AxKit.Forms` into its twelve folders; and the notice's records into a file of their own. In both
   projects a folder is a namespace. Then, alone and as a rename that changes nothing else, axPreview becomes
   axReader (his decision of 2026-12-25; below, "The decisions of 2026-12-25"), so that layer a, the table of
   capabilities and the events' tables meet one name. Every other move waits for the layer that rewrites its code
   (below, "The shared code is moved with the layers"). At its end nothing he hears changes but that one name,
   and every app's window scripts, recorded once after the last move, are the baseline layer a is measured
   against.
   3b. **Six designs before layer a's first build line** (the assistant's plan, from the review of the
   architecture of 2026-12-25; his to change). Each is a page or a table and none is code; each shapes what layer
   a builds first, and a later layer would otherwise rebuild it. They are listed below, "The designs owed before
   layer a", with the five sittings that stood before layer a; by his answer of 2026-12-25 the sittings may be
   held while the folders of 3a move, and layer a's build waits for both. On the night of 2026-12-25 he held the
   sittings and answered the six designs question by question: each is decided and not built, the test run
   as an asker among them, after the analysis he asked for (below, "The designs owed before layer a" and "The
   sittings before layer a, held 2026-12-25").
4. **Layer a built**: commands, menus and keys, as its text below says. At its end he hears every window's menus
   in the order his sitting decided, axFile first and axTask's Context menu in submenus one level deep; and in
   every window one key turns Ask (whether programs may ask that window at all) on and off and says the new state.
   A program's calls are judged in the window's gate by the seven permissions, and the handshake by which a window
   knows axHelp and a workflow's run from every other program is built and tested with the gate; until layer b
   brings the alert, a call past a boundary is refused or asked as it is today, and no build between two layers
   lets a program do what the build before it refused or asked (the permissions, statement 90).
5. **Layer b**: notices and forms, after the event bus, its router and axKit's own handler behind it as the
   layer's first step, which changes nothing he hears;
   of its components the read-only Markdown element first. At its end he hears a form or a notice
   that arrives by itself land on its read-only text, which he reads with the arrows; a program's request past a
   boundary raises an alert in its window, with four answers and its text in the same element, starting on a deny;
   the most dangerous acts raise a grave alert, which starts on allow and is answered, allow or deny, only by a
   gesture of its own, with a charging sound of its own;
   and one command of his ends every answer he gave for a session at once. The gate's side of the inbox is built
   and tested here, with no window (decided 2026-12-25): the alert's record, and the inbox's role with what it may
   ask a gate.
6. **Layers c, d and e**: starting and global keys, the settings as one store, the windows themselves. At its end
   he hears his global keys come from one background process with one Startup entry, and finds the Permissions
   form in the axKit menu, the Options menu and the Session menu, with the seven roles and the seven permissions in
   it, Ask among them; a setting can be changed by its name, and each app has its setting for what ends a session,
   the most secure value its default. Decided 2026-12-25: in layer c, after the run key, one global key opens the
   main app, named axHome since the night of that day, where every request that waits in any window is listed
   in its priority inbox and can be answered, and a bare `AxKit.exe` opens it from then on; in
   layer d, beside the settings store, the protected store with its unlock is built, so that his workflows and
   the kept yeses rest in encrypted databases opened by one master password; his agreements and permission
   grants rest there too, so the Permissions form is built after it; and the password is asked only after his
   own key, in the app he is in, never at an app's start (his answers of the evening of 2026-12-25; the
   permissions, statements 76a and 79). Layer e changes nothing he hears, and every
   app's window scripts, unchanged and passing, hold that; in it the two chat windows become one axChat.
7. **Phase 4, local AI**, and after it the work that waits for it. At its end he hears axChat's one page set up a
   local model and axHelp answer locally and self-contained. After it, inside 6 (his answer of the evening of
   2026-12-25): the fold of axTemplate into axPass. Moved out of 6 on that day, to 7: axKit's own handling of
   the KeePass format in place of KeePassXC's program, and the rest of the list below ("Moved out of 6 on
   2026-12-25"). The one list of the protected apps is the table of trust (`docs/axKit/trust.json`).

*What it is.* The component library (below), built as five layers in turn, and with each layer the part of the
apps he uses put in order: rule 1.

*Every layer starts from the values that govern it* (his command of 2026-12-25). Before its audit, a layer names
the values and the contracts (the rules of `docs/axKit/rules.json`) that govern it, read from `tools\rules.ps1`
(`-Value <id>` for each value it touches), and fills its rules' gaps (`tools\rules.ps1 -Gaps`) before its code: each
rule is held in five layers in order, its principle, its table, its checks, its tooling and the code built inside
them, and a table, a check or a tool written as none is made first, so that the code of the layer is built inside
what holds it.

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

*The shared code is moved with the layers* (his answers of 2026-12-25). The two shared projects, `AxKit.Core` and
`AxKit.Forms`, are put in order by the refactor plan of the shared code, fifteen steps written for his review that
day: a private working paper, the source of the steps, which is not copied here. Its order as he decided it:
before layer a go only the steps that change no behaviour, in which nothing he hears changes. The tree of the
shared window code is written first as a table in `components.json`, with its page and its check, before any file
of `AxKit.Forms` moves (root rule 14). Core's folders move now, and not at the close of phase 3 (his decision of
2026-12-25: "Core's folders: move now, the twelve names"): the files of `AxKit.Core` that lie beside its ten
folders of today go into twelve new folders, Apps, Files, Settings, Commands, KeyPresses, Lists, Items, Markdown,
Text, Programs, Trust, Starting, and Core moves before the folders of `AxKit.Forms`, the foundation before the
framing. Then the files of `AxKit.Forms` go into
twelve folders, under the names he chose: Window, Services, Commands, Notices, Events, Controls, Conversation,
Editor, Navigator, HotkeyWindows, Doors, Win32. In both shared projects a folder is a namespace (his answer of
2026-12-25, his choice against the recommendation that the namespace of `AxKit.Forms` stay as it is): every window
file of every app gains its `using` lines. The folder of the hotkey window was first named Hotkey, which clashed
with Core's type `Hotkey`; his decision of 2026-12-25, in its last form: the folder is HotkeyWindows, its
namespace `AxKit.Forms.HotkeyWindows`, the type `HotkeyForm` keeps its name and Core's type `Hotkey` keeps its
name. (He first chose Launcher, then asked for the type's own name, HotkeyForm; a namespace named as the type
inside it brings the clash back, and he chose HotkeyWindows, over Launcher and Hotkeys. The name Launcher is
taken back everywhere.) The word launcher then keeps its two uses of today: a program's launcher of root rule 12
(`ClaudeLauncher`, `ShellLauncher`), and the launcher window of axTemplate, which a person hears. Then the
notice's records go into a file of their own, and axPreview is renamed axReader, alone. Every other
move goes with the layer that rewrites its code, so that nothing a check pins is moved once and rewritten after: a
program's requests out of the window base, the command rows, the one builder of menus and the gate as one function
with layer a; the speech queue, the hold on the answering keys and the request area with layer b; the global keys
and the command line with layer c; the table of settings and one row a sound with layer d; what exists for one app
alone with layer e; and the rest of the clarity refactor at the close of phase 3. The order follows his principle
of sequencing: phase 3 is built like a house, with no shortcut on the foundation or the framing and no rush, in
whichever order avoids redundant work and gives the most solid foundations, by parallel builders in a planned
sequence ("do whichever avoids redundant work and gives us the most solid foundations ... building a house ... no
shortcuts on the foundation or framing ... no rush ... parallel agents and strategic sequenced planning to avoid
redundant changes").

*The layers, and why in this order.*

- **a. Commands, menus and keys.** First, because it is what he touches most and because its data, the catalogue,
  is locked in phase 2. **Its governing principle: commands first, and the menus inherit** (his words of
  2026-12-25: "refactor to have commands sorted and designed first and then menu inherit rather than the menu first
  way"). The commands are sorted and designed first. A command's row is pure data in a `.Core` project, there before
  any window exists, and the window binds each row to what runs; the menus, the keys, the palette, axKit Tools and
  the command line are made from the rows, and nothing reads a command back from a built menu. **The API's doors** (his decision of 2026-12-22, phase 2's lock 1): a menu item, a key, the
  palette, a tool of axKit Tools and a command line of `AxKit.exe` each become a thin caller of the same call, with
  no code of their own beside it; axKit Tools is the wrapper for a language model, with the context a model needs,
  and the command line the plain door for a person or a script; the lock is the window's, under the API, the same
  for every door; and a check of parity fails when a command can be reached through one door and not another
  without a reason from the closed list. **A program reaches a window only through the API** (his answer of
  2026-12-25, D32, which extended the palette's rule to the menus): a command by name, through the gate; no door
  opens a menu, types into the palette or sends a key for a program, so that the menus and the palette stay away from
  every program, and a check holds it; a program running as him that sends keys at the operating system level is
  the threat model's line (AX-11.13). Read a second time in full, since it is trust. The sitting on the menus and the framework's work on menus are one job: every window's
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
  axCalc gains the places and axChatLocal drops its own copy (his answer of 2026-12-24, D4). **Insert template
  leaves the other apps' menus in this layer** (his yes of 2026-12-25, decided and not built): the editors' and
  the conversation windows' Insert template go as an edit of the command rows, which are then never seeded for
  those apps; a template is put in through axTemplate's own launcher and its keys, which stay as they are; the
  marks' code (`TextTemplate`) and the store of templates then serve axTemplate alone, and where that code
  rests afterwards is settled with the rows (the assistant's note). **Session is the window and its access, and
  there is no new menu** (his answers of the night of 2026-12-25, decided and not built; below, "The sittings
  before layer a, held 2026-12-25"): every window's Session gains Say the status (F9, from the Window menu),
  Programs may ask this window (Alt+F1, a checked item) and, with layer d, Permissions for this session; the
  commands about what a window holds (new, open, save, export, refresh, the database commands, the clears) go
  into Actions, in a few submenus for each app where needed; and no File or Data menu joins the bar. The rows
  of the database commands are written in this layer, marked not built, and the command inventory changes only
  when the menus are built. **The six designs' tables are this layer's first data** (his answers of the same
  night, below, "The designs owed before layer a"): the origin of a call, the outcomes of a call with "held by
  his edit" among them, the command row's fields, the protected door with its four roles, and the table of
  trust's columns. With it: a program's seven permissions and their boxes in the gate, Ask among them, and
  Ask's one key, Alt+F1, which says "Programs may ask this window: on" or "Programs may ask this window: off" (his
  answer of 2026-12-24; below, "The permissions, decided 2026-12-23 and reshaped 2026-12-24"; they take the place of the one key with a
  level and a duration that was planned here, which falls away). With the gate, and tested with it: the handshake
  by which a window knows axHelp and a workflow's run from every other program (statement 10a there), its protocol
  decided by his answers of 2026-12-25: at this layer it is built and tested with the tests' own console programs
  and the window scripts of the refusal, the list of exceptions empty, and the background process's run key joins
  it at layer c; until it is built and tested every asker but his hands is a program. From
  this layer until layer d's forms a window's permissions come from today's two switches and from nothing else, so
  that no build between the layers is weaker than today's (statement 90 there). Alt+F1 to Alt+F12, never Alt+F4 (Windows' Close),
  are one family of toggles and cycles, the same in every axKit window and inside axKit's windows alone, never
  system-wide; each key of it but Alt+F1 is given out when its setting comes, at layer d's sitting. All of it after the table of capabilities and read a second
  time in full since it is trust; the source files that still type key names by hand, until the list of `HandKeyTests` is empty; the keys
  of the conversation window in one shared table. The component is the furniture: the menu bar, the Context menu,
  the palette, the status bar, F1.
- **b. Notices and forms.** Second, because every later layer asks him through them. **The layer's first step is
  the event bus inside the process** (his sitting of 2026-12-24 and his direction of 2026-12-25;
  `docs/axKit/events.md`, sections 11 to 14 and 17), before the element below, since every notice and alert
  arrives through it. Every event is one record with its window, its asker, its time, its id, whether it is
  private or an AI's, and, by his direction, what produced it, one or more of ten steps, and one of seven consents (eight since the night
  of 2026-12-25: a consent of its own kind for his password, `events.md` section 9, point 31).
  By the same direction and his decisions of that day (`events.md` section 9, points 20 to 29) the bus is
  separated from what receives its events, in three parts. The bus stamps each record, applies the base
  sanitizing, what no client at all may have, and makes one canonical packet. A router, still inside axKit,
  filters the packet for each client of a closed list written in code and gives it; its one table has a row for
  each path, and a protected app's events take a path of their own. The first client, the only one in this layer,
  is axKit's own augmentation handler, the component that plays and speaks alongside the screen reader: the
  sounds, the speech queue, the speech record and the log of events, with a contract of its own, its deciding
  pure code that is tested alone with a clock. The second client, an outside engine on a route, is not of 6: its
  route is built after 6 (his decision of 2026-12-25; the bus, the router, the handler and the sorting stay in
  6), and it is never given what the handler alone may have. The contract is data first (four tables and
  their checks, root rule 14), and the build is in small steps (`events.md` EV-17.16), of which the first four go
  before this layer's sitting (his decision of 2026-12-25): the tables, the speech queue as a plain class with a
  clock, the record made at the door, and the sanitizing with its cases. Each layer of this phase also sorts the
  places it rewrites, so that each says what produced its event, and no place is edited once to be sorted and
  again to be rewritten (the assistant's plan, built on his words of the same day, "sort them first", "not
  urgent; sequence strategically to avoid redundant work"; the sequence is his to change). Nothing he hears changes by it, which every app's window
  scripts, unchanged, hold, and nothing is sent to any program by it. Notices stay standard forms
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
  sub-item in axTask, blocks in axAutomate), which moved out of 6 on the evening of 2026-12-25, layer a's key
  inventory leaving those keys unassigned ("Moved out of 6 on 2026-12-25", below); and the reach of the API he asked for: every action a key performs
  as a named command, reading and writing at the caret by units of text, direct queries of the data an app holds,
  events a program can listen for, with parity between a script, an AI and the user's own doors as the goal (the
  measurement of 2026-12-23 counts what is missing; his answers on it are below, "The API's reach, his answers of
  2026-12-25"). **The attention alert** for a program's request past a
  boundary is built in this layer, after the element, and ships with the command of his that ends every answer
  given for a session (below, "The permissions, decided 2026-12-23 and reshaped 2026-12-24"); layer a closes with the gate and no alert.
  **The grave alert** is built with it (statement 56a there; his answers of 2026-12-24): the alert of the most
  dangerous class of acts, a closed list. It starts on allow, where every other alert starts on a deny, and every
  answer in it, allow or deny, is given only by a gesture of its own (Shift held and two Enters, or four Enters; a
  plain Enter, Ctrl+Enter, one Shift+Enter and a number answer nothing there); Shift+Escape closes it with nothing
  allowed. It has a charging sound of its own, a new kind of event whose sound is
  chosen by his ear on the bench; the confirmations come with it, and until then each act they cover keeps
  today's rule. **The gate's side of the inbox** is built and tested in this layer, with the alert's contract and
  with no window (his answer of 2026-12-25 to the review of the architecture: "the window in layer c after the
  run key, its gate side in layer b"): the alert's record with its id, and the inbox's role, the third proved
  role of the handshake, with the closed list of what it may ask a gate; they are tested with the tests' own
  console programs, as the handshake is. **One design sitting for both inboxes** stood at this layer's sitting
  (the permissions, statements 73 and 74a): the standard inbox and the secure request
  inbox drawn together, as one list component with its sources. Both moved out of 6 on 2026-12-25, and their
  design moved with them: the sitting in this layer was the assistant's plan, and no word of his keeps it here
  (below, "Moved out of 6 on 2026-12-25"). Neither is the inbox of alerts above, which stays in 6: its gate's
  side in this layer, its window in layer c. The assistant's plan for this layer's sitting,
  from the review of the architecture, his to change: the read-only Markdown element is decided there as the
  read-only state of layer e's Markdown view, under one contract, so that layer e adds the editing and builds no
  second element; the record of a program's own question is a row of the alert's contract, filled by that
  program's adapter (root rule 12), and an app without an adapter lists the question and offers only to go to its
  window; and the alert's classes are a table (the answer it starts on, its gesture, its kind of sound, where it
  may be answered), so that a class stronger than grave, which is only proposed (`trust.json`, PR-1), would be a
  row and no rewrite. **Decided on the night of 2026-12-25 for this layer, and not built** (below, "The designs
  owed before layer a" and "The sittings before layer a, held 2026-12-25"): a request that waits has no timer;
  in 6 a program's change of a kept command line raises a grave alert that he answers on the spot, where it was
  to be refused; every request has a details page, a full-page form with all its details in a Markdown pane
  and a button for every action, reporting included, and its id is not spoken in the quick review; every New of
  a thing with properties opens a form; and **the place picker**, one shared component of `AxKit.Forms` made of
  axFile's address field and folder list, stands in every New form and in every Open and Save as, in place of
  Windows' folder and file pickers.
- **c. Starting and global keys.** One small background process holds every key that works in any program and is
  the one Startup entry; axStart, axClip, axHelp and axTemplate's launcher come up from it. With it comes the run
  key of the handshake (the permissions, statement 10a; SPEC AX-11.17; `local-help.md` LH-6.5), which means that
  from this layer every start of axKit goes through the background process. The launch sequence of
  phase 2 is its contract and that sequence's scripts, unchanged, its proof. The time of every start is measured
  before and after. It is read a second time in full, since it runs at sign-in. **The inbox's window is built in
  this layer, after the run key** (his answers of 2026-12-25): the main app, a protected app, named axHome on
  the night of that day (verb `home`; below, "The sittings before layer a, held 2026-12-25"), opened by one
  global key that the background process holds and that this layer's sitting decides. The inbox is its first
  region of five, the priority inbox; from this layer a bare `AxKit.exe` and the Store's first entry open
  axHome, and axChatCloud keeps its own verb and entry (SPEC B-8). Every answer the inbox may
  carry ships at once, under both keys of the handshake, the grave ones included (his answer on the inbox's
  design, "all at once", kept in full by this order). The view of the answers that stand for a session, which
  was to follow it, moved out of 6 on 2026-12-25 (below); layer b's one command still ends them all. The background process itself stays small: axHome is a window it starts, never a part of it.
  For this layer's sitting, from the analysis of the fold of axTemplate into axPass: the launcher's put-in is
  named once as a contract, shaped to take rows from more than one source, and after the fold the launcher asks
  for an unlock in a process that runs all day, which that design must hold.
- **d. Settings as one store.** A small API by which any setting is changed by its name, a sound among them, so
  that axHelp and axKit Tools can do it. It begins with a design sitting with him. It comes before phase 4, whose
  axHelp changes a setting through it, and it is read a second time in full. What must hold: every file stays
  where it is, an older file is still read, and no setting of his is lost or changed by the move. With it: the
  Permissions form in its three places (below, "The permissions, decided 2026-12-23 and reshaped 2026-12-24"), the
  form being the first use of a value that inherits, and built after the protected store of this layer, since
  what it writes rests there (his answer of 2026-12-25, below in this entry); the form of the first start that asks once whether
  Ask is on for all of axKit, never starting on yes; and each app's setting for what ends what he gave for a
  session, its default the most secure value (statements 25 and 4 there). A protected app has no form: it answers
  no program (statement 76 there). A program's change of a setting comes no earlier than this store. **Placeholder for the sitting**
  (his words of 2026-12-24: "a big high level structural decision that has interface implications"): every
  setting sorted into three scopes, this session, this app and all of axKit, and one Settings page shaped like the
  Permissions form, in the same three places, the bundle's value the default, the app's a tweak over it and the
  session's for one window until it closes. The menus sitting of the same day put the settings of all of axKit
  into one submenu, "All of axKit", at the end of Options: the first step, which the page later takes over. His
  answer of the night of 2026-12-25 (decided, not built): once axHome has its settings forms, that submenu
  becomes one item that opens axHome on them; and axHome's forms (Settings, Permissions, Background apps, Data,
  grouped as makes sense) are each one page on the standard form mechanism.
  **With this layer, the protected store and its unlock** (his decision of 2026-12-25, on the analysis of the two
  kinds of app; it takes the store out of "after phase 4"; the permissions, statement 79): axKit's own sealed
  format, one sealed file for each database, the items inside in today's JSON item format, export to plain JSON by
  his hands alone, and one master password for all of axKit, axPass's own, which the store itself checks, so that
  the unlock needs neither KeePassXC nor a KeePass database. It is built beside the settings store, so that a
  workflow and a kept yes each meet the store once. **The database is the store's one unit** (his answers of
  the evening of 2026-12-25, decided and not built; the permissions, statements 76a and 79): a database is
  encrypted or not, and an encrypted one is locked or unlocked; no folder and no item has a state, and nothing is
  signed. The password is asked only after his own key, in the app he is in. Its shape on the drive (his
  answer of the night of 2026-12-25, after he had Cryptomator weighed; decided, not built): a plain database is
  a folder of JSON files, and an encrypted one is one sealed file, the folder zipped and sealed with AES-GCM
  from .NET, which opens anywhere with the master password alone; Cryptomator's vault is sized after 6, beside
  KeePass. axHelp and axAutomate open the sealed file themselves, read-only, with the password typed in that
  program, and need no other window for it. **Agreements and permission grants
  rest in the protected store** (his answer of 2026-12-25, decided and not built; asked: do all
  agreements and permission grants, not only a kept command line's yes, rest there): a plain setting goes in the
  settings store, and anything that grants rests where no program can write. His answer named the store's
  signed record; since nothing is signed, they rest with the
  kept command lines' yeses in the encrypted database of axHome, which an ordinary window asks over
  the proved connection (statement 48a; his yes of the night of 2026-12-25, where the assistant's reading
  stood). So the order inside this layer is
  the settings store, the protected store, what moves into it, then the Permissions form, then axHome's
  one-page forms (the order is the assistant's plan, from his answer): the form is built once, over that
  database, and never first over a plain file of agreements; and the settings sitting draws the line between
  a plain setting and a grant. Its design comes first, for his review, and it is read a second time in full,
  since it is secrets. While that database is locked, a kept command line asks him for that one start, and a
  lasting grant counts as not given: the window asks or refuses (his answer of the same night). **Every unlock
  has a type** (his words of that night, decided and not built; statement 76a): for this operation, for the
  session, or one of a few timed choices, which are a setting of axKit and of each app; he picks the type and
  then types the password. The fold of axTemplate into axPass comes after phase 4, inside 6, and
  axKit's own handling of the KeePass format after 6.
  **The route of events is not of this layer, and not of 6** (his decision of 2026-12-25, on the review of the
  architecture: "after 6"; it was planned here, at the layer's end; `docs/axKit/events.md`, sections 15 and 16).
  The bus, the router, axKit's own handler and the sorting stay in 6: every place that raises an event still says
  what produced it, each when its layer rewrites it, and what the layers before left unsorted is sorted with this
  layer, so that the count of unsorted places is zero when 6 closes. What was decided of the route stands for
  the day it is built: a route to a program on this computer that he names, the engine, with the one command that
  turns every route off; the engine as the sibling of axKit's own handler, given the view that the router's
  filter for an outside client makes of the canonical packet, never what the handler alone may have; the route's
  file a plain list of fields; axKit connecting out to 127.0.0.1 on the port he names and opening no port, each
  window for itself; the real engine known by a key he carries to it once, proved by both sides, by the program
  Windows reports at the other end, and by sealing every message after the proof; and only sorted words ever
  sent. One decision is still not made, what of a protected app may be rendered beyond axKit's own handler: its
  events take a path of their own that reaches no route (SPEC AX-11.25 stands as it is written), with three
  futures he keeps open: it stays so, a second rendering path within axKit, or an outside program that proves
  itself a trusted handler and that he adds himself. Until that decision is made no route sends at all, and until
  a route is built nothing is sent. What he decided, what he directed and what is still proposed is marked
  requirement by requirement in `events.md`.
- **e. The windows themselves.** The code consolidation and audit first, then the rest of the component library:
  the list, the text to read, the Markdown view, the details pane; every app a composition; the steps of the
  scripts typed and the workflows checked by composition; the words into tables; the tests pruned; a new
  `adding-an-app.md`. It is the largest layer and it is last, because layers a to d first take out of the windows
  what would otherwise be moved with them and then moved again. Decided 2026-12-25, and built in this layer: the
  windows of axChatLocal and axChatCloud become one axChat, each earlier layer having written its table once for
  axChat (below, "The decisions of 2026-12-25"); and an ordinary app's encrypted databases, axTask's sealed lists
  and axChat's local conversations, with the window that closes to programs whole while one is unlocked in it
  (his answer of the evening of that day; the permissions, statement 75). Decided on the night of that day for
  this layer, and not built (below, "The sittings before layer a, held 2026-12-25"): a window with an unlocked
  encrypted database is said to be in use; an app's databases are a list, each by its place, a missing one
  said as missing and never removed by itself; a New database opens a form that asks its place; and of two
  axKit windows on the same thing the second is read-only and offers to go to the first. The standard inbox of the item
  windows stood here: it moved out of 6 on 2026-12-25, with the undo for every clearing (below, "Moved out of 6
  on 2026-12-25"). The assistant's plan for this layer, his to change: the item
  windows of the protected apps are composed over layer d's store, and axAutomate's database of stored workflows
  is built here on layer d's unlock, once, in place of an unlock built first on KeePassXC's tool. axReader's extraction is drawn on this layer's
  Markdown view and is not of 6: it is the first work of 7, its specification written during 6 (his answer of
  2026-12-25).

*From him.* One sitting for each layer, the menus first, and his ear once for each component on the bench. The
decisions already known are kept under the component library below.

*What bounds it.* This is the largest phase and the least bounded. Measured in December 2026, the lines that reuse
saves are few: the gain is that a change is checked in minutes and that two apps of one type no longer differ, and
each layer is judged by those two numbers, written into `process.json` and `components.json`. A layer gets one
audit, one sitting, one build and one pass; what it finds beyond itself becomes an item of a later layer, never a
longer layer.

#### Phase 4, local AI

*What it is.* The one page that sets up a local connection of axChat, today's axChatLocal (llama.cpp installed
from it, the models of one folder listed, Download a model and Import a model, then one button to start), and
then axHelp local and self-contained (`local-help.md`; nothing of it is built before his word on its decisions D1
and D3 to D7). In 6, axHelp is the stages 0 to 5 of `local-help.md` and no more (his answer of the evening of
2026-12-25 on the scope of 6): what he asked for beyond them moved out of 6, below.

*Why here.* Everything the local axHelp stands on is finished first: the list of goals (phase 2), commands run by
name (layer a), the form its page is made of (layer b) and a setting changed by its name (layer d). Built
earlier, it would be built on each of them as it was and then again. (Parsing a plain question about a list
stood here as a use of phase 1's query: it moved out of 6, below.)

*What may run beside phase 3.* The two design sittings, since they only decide: axChatLocal's page, and axHelp's
engine, which is pure code without a window.

*From him.* The decisions of `local-help.md`, the sitting on the page, and his ear on both.

#### After phase 4: the fold. Moved out of 6 on 2026-12-25

His answers of 2026-12-25, on the pass he asked for over the scope of 6 ("do a pass at the planned activities to
figure out what things are not essential for 6 and push anything we can out of the 6 plan"). They settle what
stood here as not decided, whether the work after phase 4 is inside 6 or opens 7.

*Inside 6, after phase 4.* The fold of axTemplate into axPass (below, "The decisions of 2026-12-25"). It does not
need the KeePass format.

*Moved out of 6 on 2026-12-25.* Each is of 7 now (Release 7.0 in the priorities list), and nothing of 6 waits on
any.

1. axKit's own handling of the KeePass format in place of KeePassXC's program, with its sizing (his words: "push
   keepass into the after 6 category of things to consider then").
2. The query language by which axTemplate, axAutomate and axHelp would ask axPass for a password's value. The
   fold does not need it, and the clipboard serves until then.
3. A secret named in an axMCP server's starting line, filled from the store: the same mechanism. A token in an
   environment variable serves until then.
4. The keys of Markdown editing as the keys of structure in every app. Layer a's key inventory leaves those keys
   unassigned.
5. axHelp parsing a plain question about a list. The window command is built.
6. axReader's extraction (already the first work of 7 by his answer of that day; its rename stays before layer
   a).
7. The inbox of the changes programs asked for, which is the standard inbox of the item windows (the
   permissions, statements 73 and 74), and the protected apps' one proposal component, the secure requests
   (statement 74a). Their design moves with them: the one sitting planned in layer b was the assistant's plan,
   and no word of his keeps it in 6. Until either is built, a program's change in an item window stays as
   `mcp.md` MC-7.0 and MC-8 say, and a protected app answers no program (statement 91). A kept command line
   was to be changed by his hands alone until then; by his answer of the night of 2026-12-25 a program's change
   of one raises, in 6, a grave alert that he answers on the spot, and the seat of the secure request fills in
   7.0 (statement 48a). The priority inbox of axHome, which lists the requests that wait in
   every window, is not this: it stays in layer c, its gate side in layer b. The standard inbox is the second
   of axHome's five regions, added with it in 7.0; and the refusals "held by his edit" of the one-editor rule,
   which 6 only logs, become its rows then, allowed or denied one by one, with the real conflicts flagged
   (below, "The sittings before layer a, held 2026-12-25").
8. axHelp's extras beyond the stages 0 to 5 of `local-help.md`: the escalation to a network service by its name
   as the first word, the request templates filled in a discussion, a rule tree he edits himself, and the recent
   activity of the apps as context.
9. Private workflows that run at sign-in: an administrator mode that trusts a script while it is unchanged (his
   words: "add axautomate on start for private workflows to the add or drop list later to revisit"). Without it,
   no stored workflow runs before the session's first unlock (statement 12).
10. An undo held in memory for every clearing inside a window (statement 71). Until it is built, each clearing
    keeps the permission it has today (statement 91).
11. The view of the answers that stand for a session, in axHome, sorted for a screen reader. Layer
    b's one command still ends every such answer, and layer d's Permissions form shows the grants that last.
12. Every app's setting of where its window starts, with axFile's Start in as the model. axFile keeps its own.
13. axAutomate's analysis of a workflow under each role, its parts 2 to 4: the analysis for each role, the
    report of the consent dialogs and manual steps it would meet, and the live play. Part 1, every step kind
    mapped to its rows of the table of capabilities, stays in 6.
14. The timeline of how the guiding principles were sequenced and put into practice.
15. Cryptomator's vault as a shape of an encrypted database, sized beside the KeePass format (his answer of the
    night of 2026-12-25, after he asked for it to be weighed). In 6 an encrypted database is one sealed file of
    axKit's own (layer d).

#### Phase 5, proofs and the release

*What it is.* The security record finished: every rule of axKit Tools and the flows of the data as data, tied to
the code and the tests both ways, a violation flagged; the decisions the code holds that are not yet rules. The
rules that layers a, c and d touch are written into the record in their own layer; this is the rest. Then the
Store's text and every document read once.

*Why last.* A proof of the whole is worth making once the whole has stopped moving.

*It ends* with the close of a release as `process.json` has it, below, and, at his word, the release in which the
core axKit is said to stand.

**7** gets a creature of its own, named when it is planned; it starts with new apps, and localization follows
when a language is asked for. The app for axKit's own settings is no longer among them: it is axHome, the main
app, built in phase 3 part by part, the window with its priority inbox in layer c and its one-page forms with
layer d (his answers of 2026-12-25 on the inbox's design and of that night on the main app). The names
of the apps by the keyboard's ergonomics, one app a letter, are a matter of 7 as well ("Still to come").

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
on 2026-12-23, after the first draft had been read for security; more on 2026-12-24, in sittings that took the
five permissions of the first decision apart into independent permissions and seven roles; nineteen answers in
the security sitting of the same afternoon, after the whole design had been reviewed for security a second time;
and eight answers later that day, in the readings sitting, on the readings the editor of those nineteen had made
beyond his words. A number in brackets below is the number of his statement (S1 to S83), of his answer in the
security sitting (Q1 to Q19) or of his answer in the readings sitting (R1 to R8). Where a later one differs from an
earlier one, the later one stands: the answers Q1 to Q19 over the statements, and the answers R1 to R8 over both.
His decisions of 2026-12-25 stand over all of them. Each is written into the statement it changes, with its date,
and four statements are of that day whole: 48a (the kept command lines), 74a (the two inboxes and the inbox's
window), 75 (the two kinds of app) and 79 (the protected store). His answers of that evening, on the analysis of
axPass's model, stand over the day's earlier ones: the database is the one unit of stored data, encrypted or
not, locked or unlocked, and nothing is signed. They are written into statements 12, 48a, 75, 76a and 79; 76a,
which was the consent between the protected apps, is now who reads an unlocked database. Since that evening
"a locked workflow" in every statement below means a workflow that rests in axAutomate's encrypted database
(statement 12), and "locked" of a database means that nobody gets in.
Five of the nineteen he gave against the reviewer's recommendation, each with its implication heard; each says so
where it stands (statements 13, 17, 41, 68 and 75). The names below are the names he hears (S60, S77); the names in
code and documents follow them when the model is written. The table of capabilities is not yet sorted again and
still uses the working names of the first decision; for its reader: its Read is Read, its Control is Edit here, its
Automate is Move my focus, its fourth permission is split into Send to my apps and Run commands, its Admin is Change
settings, which no longer reaches a permission, and its switch for requests from outside is Ask. Nothing of it is
built ("What waits", at the end).

#### Who asks

1. The permissions say only what a program may do in a window. His own keys, menus, palette and forms are never
   judged by them (S3, S35).
2. There is one actor at every outside door: a program. A script and an AI program are the same thing and get the
   same questions. No outside door carries an answer given beforehand; such an answer belongs only to a workflow
   whose content he agreed to in axAutomate, by its consent and its lock (statements 11 and 12) (S1, Q4), and,
   for the question a command itself raises, to a proved axHelp as well, each over the trusted path alone (his
   answer of 2026-12-25; below, "The API's reach, his answers of 2026-12-25").
3. The design says, on its consent screens too, against whom it holds: a program that reaches axKit only through
   axKit Tools or the API; not a program that runs as him with leave to write files, run a shell or
   send keys. The consent screens also say that a program running as him can read any window (S2, S44). axKit Tools,
   the API and the API's command line reach a window only through its pipe (`AxKit.Core/UserPipe`), and axKit opens
   no listening port.
4. Every request to a window names that window, and that window holds its own permissions: no request is for all
   windows; the tools that name no window are judged as plan statement 81 says. A window is a session: it ends when
   the window closes, when its process ends, and at the Session menu's new session or restart. What he gave for a
   session, its permissions and every answer of an alert, is held in the window's memory and never written, and no
   restore of a window brings it back. When it ends is a setting of each app, kept in the settings store of layer d
   and changed by his hands alone, and its default is the most secure value: what he gave for a session ends as
   well when Windows locks, when the computer sleeps, when he signs out or switches user, when a remote session
   ends, and when a hotkey window is put away (the list of SR-4, for every window). What is stored for an app
   stays. Until the store exists the default holds everywhere; which other values the setting offers is settled at
   layer d's sitting. A minimized window keeps its session and answers nothing while it is not shown (SR-110), and
   a window opened from another inherits nothing of the first one's session (his answers of 2026-12-23; Q3: "make
   this a user setting for each app. have the default be the most secure option", which turns back S6; R7: "Yes,
   in the default", for a remote session's end, its cost heard: for a user who works over a remote session, each
   disconnect ends what was given for the session).
5. There are two askers until the handshake of statement 10a is built and tested: his hands, and a program. A
   program is every other asker: axHelp, and an outside program through axKit Tools, the API or the API's command
   line. All are judged alike, by the window's permissions and past them by the alert. The handshake adds two
   proved askers, axHelp and a workflow's run, each known by its proof alone and never by a name; a caller without
   the proof is a program. A workflow's run asks a window it did not start only where the workflow is locked
   (statement 12): a workflow that is not locked acts only in the windows its own run started and in none of his
   (statement 13; R4: "Unlocked acts in none"), so until the lock is built no workflow acts there. The list is
   closed, and the same for every permission, every confirmation, every rule of what no program does, and the
   inbox. Every rule, and every row of the table of capabilities, records for whom it allows and for whom it
   blocks, by asker; the table names each action that can end one of axKit's own processes or the screen reader
   (S52, S65, S66, Q1).
6. An exception is named data: one row, with the proved asker, the window or the action it concerns and its reason,
   added one at a time, at his word (S81). Only a proved asker has exceptions ("proof earns them", Q1), and a row
   works only once the handshake is built and tested: until then the list is empty in the code, whatever is
   decided here.
7. His hands are never limited by a permission, a box, a confirmation or a rule of what no program does; the forms
   are his (S35). They need no exceptions.
8. axHelp is a program, judged by each window's permissions like any other; the threat model of an on-device AI of
   2026-12-03 stands (S81), and Ask off refuses it as it refuses every program, the one request of statement 23
   apart. Until axHelp is local (phase 4), what its conversation's Claude Code asks through axKit Tools is an
   outside program's request; the exceptions are the local, proved axHelp's. Its rows, decided, each working only
   with the proof: what it adds goes in directly, past the inbox, whether he asked for it in so many words or not
   (S52, S72, Q19); it may ask for a change of a permission, as statement 45a says (Q4), and where Ask is off it
   may request that he turn Ask on (statement 23, R1); and it reads an encrypted database only as statement
   76a says, after his password typed in axHelp itself (Q14, and his answer of 2026-12-25). A possible later row, to be designed and added at his word: a protected path
   for ending one of axKit's own processes (S65). Two limits, his decisions of 2026-12-25: it writes no kept
   command line past his answer (statement 48a), and it adds no MCP server and no other outside thing for now
   ("i think axhelp should not allow mcps or any other things to be added for now"); one path by which parsers
   and outside things are added comes later, and since axHelp is to run things in axTerminal, that is his thought
   for the later route by which a command reaches an outside handler, a language model.
9. A workflow of axAutomate may do anything but what plan statements 65 to 67 say no program does (S66) and what
   statements 13, 14 and 82 keep from it; it is detected and he is informed before he runs it. Its privileges are
   his consent at its start, the statement of the workflow with its warning and checkbox and the second consent of
   statement 11, and the lock of statement 12. A window of his knows a run by the handshake, never by a name, and
   knows what he approved of it by the proved axAutomate's word that the workflow rests in its encrypted
   database; the window verifies no signature (statement 12, as reshaped on 2026-12-25). A workflow that is not locked acts in none of his windows, only in the
   windows its own run started, and nothing of its consent is remembered from one run to the next; only a locked
   workflow acts in his windows, under its consents, and the three rows below are a locked workflow's alone (R4:
   "Unlocked acts in none", which turns back the editor's reading that a run he consented to, not locked, still
   acts there). Until the handshake and the lock are built and tested, no workflow acts in a window its run did
   not start, and none requests a permission. Its rows, decided, each working only with the proof and the lock:
   what it adds goes in directly, past the inbox (S52, Q19), a kept command line apart (statement 48a); it may
   request of him a change of a permission its second consent listed, the request that he turn Ask on among them (statement 23, R1), each raised at the run as
   a grave alert that he answers, and it changes no permission itself (statement 45a: that it only requests, for
   every permission, is his decision of 2026-12-25); and with the privileges it needs it may
   end one of axKit's own processes, or a running screen reader, each asked as a grave alert at every run (S65,
   Q18; R5: "Keep as written"). Cutting the most dangerous acts later, and shipping set-up scripts inside axKit,
   stay possible (S19).
10. A program is judged by the window's permissions and their boxes; past them, the alert (S1, S4, S7). It has no
    exceptions.

    An asker is known by the door a request came through and by the proof of statement 10a, never by anything the
    request carries: a name, a field, an argument, a file or the program's own word. Every request on a pipe of
    axKit Tools, on the API or on its command line is a program's, whatever it calls itself. The name a client
    gives is its own word (`mcp.md` MC-6.4): it is shown and logged after the kind axKit states ("a program, which
    calls itself ..."), and a name that is an asker's or an app of axKit's is never shown as that asker. The
    hand-over between axKit's own processes (`AppMessage`) is no door of the permissions and carries no asker
    (SPEC AX-11.13): nothing an exception allows is ever done on a hand-over's word. A test fails when a request
    from one of these doors is judged as another asker.

    10a. *The handshake* (Q1, decided and not built; his words: "we should handle this through some secure
    handshake ... the project is opensource so cannot rely on secrets ... a salted and hashed key derived by some
    mechanism that knowing the protocol would not allow someone to fake"). Its protocol he decided on 2026-12-25,
    in his answers on the design written for his review (a private working paper; what he decided is here). The
    window makes a fresh random key for each connection, and a connection carries one request. It asks Windows
    which process is at the other end of the pipe: that process must run the same program file as the window's
    own, and a copy of axKit anywhere else is a program. The window puts the key into that process and nowhere
    else: never on the pipe, in a file, a command line, an environment variable or a window message. The asker
    proves that it holds the key by challenge and answer, the key itself never sent, and the window proves the
    same key back, so that each end knows the other; the request and its answer then travel sealed under the key,
    and the key ends with the connection. Both must hold, Windows' word about the process and the proof of the
    key, and an asker is axHelp or a workflow's run only by that proof. The handshake has a third proved role as
    well, the inbox of the main app, axHome (his answer of 2026-12-25 on the inbox's design: "a third proved role
    of the handshake, all at once"). It is no asker: it asks no window to do anything of a program's, and it
    carries only an answer his own key gave in the inbox's window, in that turn, to the window that asked
    (statement 65). And a fourth, an axKit window (his answer of the night of 2026-12-25 on the design of the
    protected door, decided and not built): any axKit window, proved, may ask axHome one thing, whether this
    exact kept command line is approved, and gets yes or no (statement 48a). So the roles are four, axHelp, a
    run, the inbox and an axKit window, each with a closed list of what it may
    ask; the inbox's list is built and tested at the gate in layer b, and its window in layer c, after the run
    key, so that every answer it carries ships at once under both keys. From layer c a second key stands beside
    the first: the run key of the one background process, made at its start, held in memory only and handed only
    to the processes that process starts itself, by an inherited handle, so that a proof needs both keys. (His
    answer: "Per connection plus a run key", his choice against the recommendation that the key of one connection
    stand alone. Its implication, heard: from layer c every start goes through the background process, and a
    window or an axHelp that the background process did not start knows no one.) A proof that fails is an
    ordinary program's request: the window says nothing of it, ever, and judges the request as any program's;
    axHelp tells him in one sentence. It is built with the gate, in layer a, and read a second time in full, since
    it is trust: at layer a it is built and tested with the tests' own console programs and with the window
    scripts of the refusal, and the list of exceptions stays empty. What it does not hold against, accepted: code
    already running as him that reads axKit's memory (the threat model; SPEC AX-11.13 gains the handshake as its
    one exception).
11. The second consent of a workflow lists each act of it that a confirmation covers (plan statements 57 to 61),
    and each change of a permission it will request of him in a window the run did not start, a lasting
    permission and Ask turned on there among them (statement 23), each with a checkbox of its own, so that he
    hears each one. A workflow with none of these acts gets only the first consent (S19, S26, S82; "Yes, two
    confirmations", his answer of 2026-12-23). No workflow turns Ask on itself (R1), and none changes a permission
    itself: a locked one requests of him each change its consent listed, raised at the run as a grave alert, and
    he answers (his decision of 2026-12-25: statement 45a). What the consent lists for a window the
    run did not start works only once he has locked the workflow (statement 12), and nothing of a consent is
    remembered between runs without the lock (R4). Until the handshake and the lock are built, and for a workflow
    that is not locked after that, a workflow changes no permission and requests none: one with a step that needs
    a permission in a window its run did not start is caught when axKit reads the workflow before the run and
    does not run, and axKit says which permission, in which window (statement 13; Q4, R4).
12. *The lock* (Q4 and Q18; reshaped by his answer of the evening of 2026-12-25 to the analysis of axPass's
    model, question 3; decided and not built). A locked workflow is a workflow that rests in axAutomate's
    encrypted database (his words: "treat these as workflows locked in protected private workflow store"). He
    puts it there after his consent, in axAutomate's window, by his hands; no program and no door of the API
    does ("the api will not allow a program to lock a workflow"). Nothing is signed: the signed lock, its signing
    key and the public half that any window was to read are dropped, and with them the design that was owed for
    them. The database's seal proves the content, since a program that writes files cannot alter a sealed file
    without the key. axAutomate reads that database only after his master password is typed in axAutomate
    itself (statement 76a). After that one unlock his stored workflows run unasked for as long as the unlock's
    type says (for this operation, for the session, or a timed choice: his words of the night of 2026-12-25,
    statement 76a); before it none runs. A window that a locked workflow's run asks believes a proved axAutomate,
    by the handshake of statement 10a, and verifies nothing itself. Given up with the signature, as the analysis
    said: a run before the session's first unlock, such as one at sign-in (private workflows that run at
    sign-in, under an administrator mode that trusts an unchanged script, moved out of 6: "Moved out of 6 on
    2026-12-25", above), and a window checking a lock by itself. Only his hands change a stored
    workflow, in axAutomate's window, while the database is unlocked. The analysis read the lock as a field
    inside the sealed database, set by his hands, where his words named the store itself. His answer of the
    night of 2026-12-25 ("Field, and ask after a change"): a stored workflow is trusted by a field inside
    axAutomate's encrypted database that his hands set, and any change to the workflow clears the field until
    he sets it again. Everything a trusted workflow runs or reads as instructions rests inside the database; a
    step that points at a file outside it asks him at each run. And, his addition: a trusted workflow or
    script that tries to use one that is not trusted asks him, even when that one rests in the encrypted
    store. So a locked workflow, in every statement here, is a stored workflow whose field is set. Nothing is
    remembered without the lock: an unlocked workflow's consents are asked at each run, and it acts only in the
    windows its own run started (statement 13; R4, which answers the editor's reading of Q18). Three things still
    ask at every run of a locked workflow, as grave alerts (statement 56a): a lasting widening of a permission,
    ending the screen reader, and an act whose target is known only at the run. Two more are asked as grave
    alerts at every run beside Q18's three: each change of a permission the workflow requests of him, lasting or
    not (his decision of 2026-12-25: statement 45a), the request that he turn Ask on among them
    (statement 23, R1); and ending one of axKit's own processes (statement 9, R5). A workflow that ends the screen
    reader starts it again before its next step and at its end, failed or stopped included. A step axKit cannot
    state from the file (a command line, a text sent to a shell or an agent, a start by a path, a target known only
    at the run) puts the workflow behind the first consent's warning and checkbox. The signature of Q4 and Q18
    had taken back "no signing, no stored hashes" of S19; since the evening of 2026-12-25 nothing is signed
    again, and the seal stands where the signature stood (S20, S28; Q4, Q18). His decisions of 2026-12-25 on it: the master password is axPass's
    own, one for all of axKit, checked by the protected store itself (statement 79), so a person with no KeePass
    database has it too; and only a workflow that rests in the protected store is locked. A plain JSON file
    still runs as a workflow, unlocked, acting only in the windows its own run started (his yes of that day), so
    the window scripts of the repository keep running as they do. Still to design with the store, for his review:
    what of a stored workflow's scripts, data files and lists rests in the database with it, since the seal
    proves only what is inside, and what stands for a step that names a folder or a list read at the run (the
    assistant's note; the content mark of Q4 answered this for the signature).
13. Only a locked workflow acts in a window he already has open, under its consents. A workflow that is not locked
    acts only in the windows its own run started, never in his open windows (R4: "Unlocked acts in none"): one
    with any step aimed at a window its run did not start is caught when axKit reads the workflow before the run
    and does not run, and axKit says why; a step whose target is known only at the run, and proves to be one of
    his windows, is refused at the step and the run stops. A window he already has open asks him once, in that
    window, the first time a
    locked workflow touches it, and remembers, for that workflow as it then stood, until the window's session
    ends. A window the run starts itself reads his agreement from axKit's own record and asks nothing (S21). In a
    window the run did not start, a locked workflow acts only by named commands through that window's gate, each
    judged by the table of capabilities as a call is. A workflow's keys, typed characters and clicks, locked or
    not, reach only the windows the run started on its own desktop: the automation channel is never opened on his
    own windows (SR-35, `docs/axAutomate/SPEC.md` AU-5.3), and a workflow with such a step aimed at a window the
    run did not start is caught in the same way before the run and does not run. This is what lets a consent name each
    act, so that he hears each. (Q17: "As decided, corrected", his choice against the recommendation that a
    workflow be a program like any other in his windows. Its implication, heard: a consent given at the start is
    spent later in a window he may be using for something else, with no question at that moment but the three of
    statement 12, which are five as that statement now counts them. R4 keeps the choice for a locked workflow
    alone, whose consent is the one he locked.)
14. A run is started by his hands in axAutomate's window and by nothing else, for now: no trigger while he is away,
    no program through axKit Tools, the API or a command line, no other asker and no workflow; what a consent
    gives holds only for such a run. No step of a workflow reaches a protected app's window, and a workflow that
    names one cannot run (`docs/axAutomate/SPEC.md` AU-6b.10 stands) (S28, S31, Q14).
15. The statement of a workflow takes the place of axAutomate's present rule of consent; until it is built,
    axAutomate's specification and the guide's warning stand (S22).

#### The permissions

16. A window has seven permissions and no ladder among them: each is on or off by itself and none turns another on.
    Where one is of little use without another, the dependency is written below and the form says it, without
    turning the other on (S67, S74, S75). Every permission but Ask acts only while Ask is on.
17. Some have boxes: a consent given ahead for one kind of act, which then goes without a question. Unticked, the
    program may still ask for that act, a question each time. The words under each box say that a tick is consent
    given ahead and not the only way the program gets the act, and they say its implications at the moment he
    ticks it. Each box is placed at the role its full reach belongs to (statement 84) and may be ticked only in
    the scopes that role may be given in: Save without asking and Copy without asking for the session or one app,
    Write without asking and Run without asking for the session alone (R3: "Yes, as read", on the editor's reading
    of Q6 and Q7 together). Where a box would open, in one app, a path to an act past its role's
    reach (a loss nothing brings back above all), that app's operation is a named exclusion, kept as data with its
    reason: the box never covers it, and it asks as a grave alert (statement 56a) (S53, S75). (Q6: the boxes are
    kept, his choice against the recommendation that nothing be approved ahead, in his words: "having to go find a
    window to approve a request is going to be confusing and not very secure because i will be disorientated
    possibly so i am thinking we should allow pre-consent with information about implications. but if there is
    the ability for one path to do destructive things that are not meant to be allowed at that tier then we need
    to bump that up to the next tier or add an exclusion for that particular operation in a particular app". Its
    implication, heard: an act a box covers happens before he has heard a single request for it.)
18. His hands set them in the Permissions form, one kind of form reached from three places, each inheriting from the
    one before: Permissions in the axKit menu, the defaults of axKit that every window takes; Permissions in the
    Options menu, this app across all sessions; Permissions in the Session menu, this session alone, called the
    Session form below. The form has one heading, "Programs may", and under it a checkbox for each permission with
    its boxes under it; what he hears is the heading and the phrase (S3, S25, S60). It is the same inheritance as
    the font size and the other settings to be unified, and is built with the settings store (layer d). Until then
    today's two switches stay as they are, and past them only the alert gives a program more. The store fails
    closed (SR-1): a file that is missing is a fresh install; a permission or a role whose value is there and does
    not read is off at that scope and takes no wider value; a file that does not read leaves every permission off,
    Ask among them, and the window says so; a value at a scope the form does not offer, and any value for a
    protected app, is passed over and taken out at the next write.
19. Where a permission may be set follows its reach (Q7: "By reach"). What stays inside the window and does not
    move him (Ask, Read, Edit here): all three scopes. What moves him or leaves the window for another axKit window
    or a file (Move my focus, Send to my apps), and a change of settings: the session or one app, never as axKit's
    default. What reaches a program that is not axKit (Run commands): the session alone, held in the window's
    memory and never stored (S70, S78 and S79 turned back where they differ). A box follows the role it is placed
    at (statement 17, R3).
20. A program never asks for a whole permission: an alert gives only the one command it names (S4, S11), and a
    change of a permission is his hands' alone; the two proved askers of statement 45a may only request one (for
    a locked workflow his decision of 2026-12-25: statement 45a).
21. The table of capabilities gives every command, every tool of axKit Tools, every kind of step of a workflow and
    every setting the permission it needs (S14). At run time a command, a tool, a kind of step or a setting with
    no row, or with a row that does not read, is his hands' alone, refused with no alert and logged, and so is a
    request whose asker or permission is on none of the closed lists.

*Ask.*

22. Heard: "Programs may ask". Requests from every asker but his hands reach this window at all: axHelp, a locked
    workflow, and an outside program through the API and axKit Tools. Ask is the door; the six others say what a
    request let in may do (S25, S34, S35, R4).
23. While Ask is off, every request to the window from an asker that is not his hands is refused, with no alert,
    whatever else is on, but one: a proved axHelp's or a locked workflow's request that he turn Ask on there.
    Neither turns Ask on by itself. Each, after the handshake proved who it is (statement 10a), may ask him to turn
    Ask on in that window; the request is a grave alert there (statement 56a) which names who asks, and he
    answers it (R1, in his words: "a locked workflow and axhelp can both request access with verification of
    identity"; it takes the place of the exception the editor had written here, a locked workflow's turning Ask on
    by its second consent, which is struck). Ask allowed at such a request is turned on for that window's session,
    never for the app or as axKit's default, until he says otherwise (the list under "What waits"). A locked
    workflow's request is listed in its second consent (statement 11); neither request reaches a protected app
    (statement 76); how each asks is designed with statement 45a's. The refused program is told only that the
    window takes no requests, so that axHelp can tell him how to open it; a window that refuses is not listed by
    the tools that name no window. The axKit menu and the Session form are never hidden from his hands or blocked
    to them: no notice, alert or program's request stands in their way, so his hands can always turn Ask on (S25,
    S27, S28).
24. While Ask is on and nothing else is, the window still takes requests: each raises the alert (S7, S25).
25. Where he has set nothing, as on a fresh install, every window starts with Ask off: an ordinary window and a
    protected app begin the same way. Turning Ask on is what he does, by the key or the form; a form of the first
    start asks once whether Ask is on for all of axKit, and never starts on yes (Q2: "Off at first", which turns
    back S30).
26. One key in every window, the same everywhere (a bundle key), turns Ask on and off in that window and says the
    new state: a person who is stuck can be told one key, after which axHelp can help through the alerts. The key is
    Alt+F1, and it says "Programs may ask this window: on" or "off" (S29; his answer of 2026-12-24, layer a above).
    In a protected app it turns nothing on and says "This app is protected: programs cannot ask it" (statement 76).
27. No program turns Ask on or off, in any window (statement 45a), and no proved asker does either: a proved axHelp
    and a locked workflow may only request that he turn it on (statement 23, R1). No asker at all turns it on in a
    protected app (S31, Q4, Q14). Ask has no boxes; it may be set in all three scopes.

*Read.*

28. Heard: "Programs may read". Nothing changes; the program sees what the window shows and holds, its state and
    what it said, and a closed list of the app's switches and values, through that app's own window, each app's
    list in the table of capabilities. A setting's value is read by the setting's name, and the settings of
    consent and of access are never read (his answer of 2026-12-25: yes, with that one exception; below, "The
    API's reach, his answers of 2026-12-25"). Command lines he typed, folder lists, agreements, the
    word said before a question and a secret (statement 66) are never read (S15, S65).
29. While Read is off, the window is not on the list of windows a program reads, and a read raises the alert (S7,
    S40).
30. Read hands the text to the program, which may send it on by its own ways; so asking about a window, or sending
    a window's text to an agent, takes no confirmation (S73). That holds because what a protected app holds reaches
    no program (statement 76) and a secret is never read. Read has no boxes; it may be set in all three scopes.

*Edit here.*

31. Heard: "Programs may edit here". What the window holds changes, in the window's memory, and he is not moved: his
    caret, row and focus stay, since a program reads and writes by a place of its own. It covers typing into the
    window's own fields (except the fields of plan statement 72), the moves, formatting, Undo, and clearing (S44,
    S51, S60).
32. Its only two ways out of the window are the window's own file and the clipboard; nothing reaches another window,
    a setting or the program under the window. Box Save without asking: the Save of the file the window itself holds
    goes without a question. Box Copy without asking: a copy or a cut to the clipboard goes without a question, and
    the words under it say that a program can then put a text on the clipboard for his next paste. Unticked, each
    such Save, copy or cut asks every time. A paste by a program asks every time; no box covers it. A program's
    copy or cut is said as it happens, with its first words and that it took the place of what the clipboard held;
    a paste's alert shows the whole text that would go in (SR-8); a clip marked private (SR-83) is never pasted by
    a program (S38, S39, S44, S47, S53).
33. In an item window of an ordinary app (axTask first; axTemplate as well until it folds into axPass), a
    program's change goes to the standard inbox (plan statement 73), and the Save box is not offered there: the
    inbox is its save (S48, S49, S69). Two item windows left that list on 2026-12-25: axAutomate, a protected app,
    where what a program proposes is a secure request (statement 74a); and axMCP's list of servers, whose rows are
    kept command lines (statement 48a).
34. Edit here is of little use without Read, since the program changes what it cannot see; the boxes need Edit here.
    Edit here may be set in all three scopes; its boxes, placed at the role Assistant, for the session or one app
    (Q6, Q7, R3).

*Move my focus.*

35. Heard: "Programs may move my focus". The user is moved: his focus, caret or row, a filter, an opening inside the
    window, and so what NVDA says next (root rule 1 is the reason for this boundary). It is his attention, not reach:
    no content changes and nothing goes out (S55). A path opened by such a command outside the folder the window is
    on asks (S9). It has no boxes; it may be set for the session or one app, never as axKit's default (Q7).

*Send to my apps.*

36. Heard: "Programs may send to my apps". Handing something from this window to another axKit window, or opening
    another axKit window with an argument; the receiving window judges what arrives as a program's request by its
    own permissions: its Ask, and the permission the act needs there (Edit here for what it adds, Move my focus for
    what moves him, Run commands for what starts a program), the mark of the run carried as SR-29 has it, so that a
    hand-over can raise an alert there too. And writing a file other than the window's own: Save as, an export, a
    new file, a rename, a move, a delete. It reaches no program that is not axKit (S42; Q13: "Receiver's
    permissions", which turns back S57).
37. Box Write without asking, placed at the role Operator: such a write goes without a question. Unticked, each such
    write asks, with its full path. A delete that nothing brings back confirms either way (S79, Q6).
38. No program starts a protected app or hands it a file (SR-5 stands; Q15: "Never, as today", which turns back
    S65's confirmation).
39. Send to my apps may be set for the session or one app, never as axKit's default; its box for the session alone,
    never stored (Q6, Q7, R3).

*Run commands.*

40. Heard: "Programs may run commands". Free text to the program under the window (a shell, Claude Code, an MCP
    server), a start of a program, an address opened, a process ended (S47, S71).
41. It asks, with the alert's four answers: every free text sent, with the whole text shown; every start; every
    address. Ending a process the window did not start is the fourth confirmation (plan statement 61), whatever is
    on. A yes for the session to a start, a path, or a command that acts on rows or a selection holds only for what
    the alert named (S32). A yes for the session to a send covers every later send in that window, and that alert
    says so in plain words, with the same warning as the form: its answer for the session stands last and reads
    "Allow every text a program sends here until this session ends" (S8, S71; Q9: "Every later send", his choice
    against the recommendation that a yes hold only for the same text. Its implication, heard: one such yes is the
    whole shell, or the whole agent, for the rest of the session.) His decision of 2026-12-25, with the kept
    command line rule (statement 48a): that one answer, "Allow every text a program sends here until this
    session ends", becomes a grave answer, given only by the grave alert's gesture (statement 56a). The other
    three answers of that alert stay ordinary; how one grave answer stands in an alert that is otherwise
    ordinary is settled at layer b's sitting.
42. Every start asks, an access layer opened on his own folder and a start from his own closed list among them, and
    so does every address, axKit's fixed ones among them. Two things do not ask: Interrupt and Escape to the
    window's own program; and a path under the folder the window is on, named to be listed, read or shown inside an
    axKit window. That folder is the one his own hands last put the window on; a program's move of it widens
    nothing (`docs/axKit/capabilities.json` D25), and a tool that names no window has none. A start of a program,
    of a script or of any file that Windows runs or hands to another program is a start, under that folder or not,
    judged at the program door whatever command led there (axFile's Enter on such a file among them) (S9; Q8:
    "Every start asks", which turns back S71 for three of its unasked kinds).
43. Box Run without asking, placed at the role Delegate: the questions of statements 41 and 42 end; each call is
    still said as it happens and logged. Free text sent to a shell or an agent is the one thing axKit cannot
    judge, since it can write anywhere: with the box unticked the question shows the whole text, and with it ticked
    nothing is shown before it goes. The box is full trust, and the form says so plainly, behind a warning and a
    checkbox: a shell reaches axKit's own settings and files directly, so no "never" of statements 65 to 67 holds
    against a text sent under it, and in a terminal it is every permission on this computer (S9, S47, S75, Q6).
44. Run commands is of little use in an access layer without Read. It and its box are given for the session alone,
    held in the window's memory and never stored (Q7, which turns back S70 and S78; R3 for the box).

*Change settings.*

45. Heard: "Programs may change settings", in short Change settings (R8: the name heard by him and kept). A program
    may ask to change an app's own setting, by the setting's name
    through the settings store, a question each time, with no yes for the session; until the store is built,
    settings are his hands' alone (S80). It never reaches a permission (statement 45a).

    45a. No program changes what programs may do: a permission, Ask, a box or a role, in any window or scope;
    axKit Tools' switches; a folder's full permission in axChatCloud; the permission mode of the program under a
    window; which askers write past the inbox. Who may ask a window, and what a program may do there, is set by
    his hands alone. Two exceptions, each a row of statement 6 and working only with its proof (Q4, in his words:
    "the only exceptions that axautomate can do so if it proves that it has been approved in the app and has not
    changed ... the other exception i can think of is axhelp with proof and verification"; it turns back S36 and
    S65's confirmation): a workflow he locked as approved (statement 12), for the changes its second consent
    listed; and a proved axHelp (statement 8). Neither changes a permission itself. Each may only request a
    change of him, and every such request is raised as a grave alert (statement 56a) in the window whose
    permission changes, which names who asks, and he answers it: a locked workflow's at every run, whether the
    change is lasting or not, and the request that he turn Ask on among them (statement 23). His words for it:
    R1, "a locked workflow and axhelp can both request access with verification of identity", and R6, "Yes,
    closed list", to the editor's reading that a proved axHelp's change of a permission is a grave alert. That a
    locked workflow too only requests, for every permission and at every run, is his decision of 2026-12-25 on those
    answers: it narrows Q4 and Q18 as first written, by which a
    change the second consent listed was made under the lock and only a lasting one asked at every run. Neither
    reaches a protected app.
    How a proved axHelp asks, and how either of them requests Ask, is still to design, for his review; until then
    its row is not written.
46. No question offers a program a change of a permission (S11).
47. Not used: it said when a program's change of a permission was a lasting widening, which fell away with Q4
    (statement 45a).
48. Each setting's row in the table says what a change of it is. A change that would switch off or silence what
    tells him a program acted is never a program's (statement 65). A setting the table marks as trust is never a
    program's. Start with Windows is never an ordinary program's and keeps the mark trust (his answer of 2026-12-25, which
    refused the assistant's reading that it be the second confirmation); only a locked workflow's run (his word
    then: locked and signed; nothing is signed since that evening, statement 12) and a
    proved axHelp over the trusted path, under password protection, may ask for its change, each by a secure
    request that he answers himself with the master password, neither changing it alone (his yes of 2026-12-25;
    statement 48a; table of capabilities N-20, AE-7, AE-8). A setting that names a server, a network address, a
    program's path or a command line is never changed by a program itself (root rule 8): where it is a kept
    command line, a program may only hand in a secure request, as statement 48a says. The question shows the
    setting's name, its value now and the value asked, the program's text as data (SR-114, SR-121) (S65, S80).

    48a. *The kept command lines* (his decision of 2026-12-25, decided and not built; asked: is every kept command
    line changed only by his hands or a secure request, nobody writing past, with axTerminal and axMCP both
    ordinary and a standing answer to every text a grave answer; answered: yes, one rule). A kept command line is
    anything stored that axKit will start again: a shell of axTerminal, a server of axMCP, an Open with program of
    axFile, an action of a list of axTask, the server program of a chat connection, a workflow's run step, and
    Start with Windows. It is one rule about an act, the same in a protected app and an ordinary one, and no
    third kind of app: axTerminal and axMCP stay ordinary apps (his question of that day, whether either should
    be protected for its blast radius, answered by the analysis he asked for: protected answers secrecy, and
    their danger is what runs). The rule has four parts. First, a kept command line is changed only by his hands
    or by a secure request that he answers (statement 74a), never through the standard inbox, and nobody writes
    past his answer: not a proved axHelp and not a locked workflow, which narrows the rows of statements 8, 9 and
    74 by this one class. Second, its first start is his hands' alone, agreed for that exact line by its mark, as
    axTerminal's shells and axMCP's servers are agreed today (`docs/axTerminal/SPEC.md` AT-1.6b, SR-80). Third,
    that yes is kept in the protected store (statement 79) and no longer in a plain file, so that a program that
    writes a plain settings file gains a line that asks him, never one that runs. Where it rests and how a
    window learns of it, his answer of the evening of 2026-12-25 (the analysis of axPass's model, question 3):
    the yeses rest in an encrypted database of the main app, axHome. An ordinary window (axTerminal, axMCP,
    axFile, axTask, axChat) never takes the master password: it asks axHome, over the proved connection,
    whether this exact line is approved, and gets yes or no; that question is the one thing on the list of the
    handshake's fourth role, an axKit window (his answer of the night of 2026-12-25; statement 10a). While that
    database is unlocked, an approved line
    starts with no question. While it is locked, the window asks him for that one start, and never starts the
    line silently. Given up: silent starts of his own shells and servers before the session's first unlock.
    *In 6, a program's change of a kept command line raises a grave alert* (his answer of the night of
    2026-12-25 on the outcomes of a call, "Ask me each time", against the recommendation that it be refused as
    his hands' alone; decided, not built): he answers it on the spot, in the window, by the grave alert's
    gesture (statement 56a), and nothing is changed without that answer; the secure request inbox, where such a
    change was to wait, takes that seat in 7.0. Until layer b brings the grave alert, the change stays his
    hands' alone (the assistant's reading of statement 90, his to change).
    Fourth, a line that a program proposed says so in its row for good (the analysis's proposal; his yes of
    the night of 2026-12-25). How a program's change of a kept command line is answered, by his yes of the same
    night to all four parts: it is read whole, with the asking program's full path; one at a time, never as a
    selection; by the grave alert's gesture; and the line says for good that a program proposed it. In 6 that
    is the grave alert above, and in 7.0 the secure request. What runs
    once (a text sent to a shell or an agent, a start, a tool's call) stays the alert of Run commands, the whole
    text shown, and its standing answer is a grave answer (statement 41). For axMCP this answers his words "it
    should be in an inbox": a program's add, change or removal of a server is a secure request, in the secure
    request inbox, and the table of capabilities' question U-13 is closed by it. Start with Windows is in the class
    as the analysis lists it, and here two answers of one day met: by statement 48 (his corrected answer on the
    reading D40, of the same morning) a locked workflow's run and a proved axHelp may change it under password
    protection, and by this rule nobody writes a kept command line past his answer. His yes of 2026-12-25
    settles it (his word, and no longer the assistant's reading): a change of Start with Windows by a locked
    workflow of axAutomate or by a proved axHelp is a secure request that he answers himself, with the master
    password, and neither changes it alone. Two additions of the same analysis, decided by his yes of the night of 2026-12-25 and not built: the question before a
    server's start says where its definition came from, a folder's own file among them; and an agreement to
    start a server counts for one client alone, so that a model given that server asks again. A chat connection to a local model
    is not trusted (his words: "we are not treating that with any level of trust since it is running a model
    that cannot be trusted"): it runs no tools today (`docs/axChatLocal/SPEC.md` CH-6.3), and a server given to a
    model would be given by his hands, with its own agreement.
49. Change settings has no boxes, since it always asks. It may be set for the session or one app, never as axKit's
    default (S79, Q7).

*A program's question is his.*

50. No program answers what the program under a window asks him (in axChatCloud, Claude Code's permission requests,
    plans and questions): `mcp.md` MC-7.0's *A program's question is the user's* stands (SR-22, SR-103). What lets
    an agent work while he is away is his own yes for the session and a folder's full permission, given beforehand,
    which are his answers. (Q5: "Never", which turns back S65: the permission Answer the program's questions is
    gone, and the permissions are seven.)
51. Not used: it belonged to the permission Q5 took away.
52. Not used: it belonged to the permission Q5 took away.

#### Across every permission

*The alert.*

53. A program's request past what is on raises an alert in its window, which can give only the one command it
    names. Every alert, in any window, offers four answers: deny once, deny for this session, allow once, allow for
    this session, as the permission questions of axChatCloud have them; what is asked is explained in its read-only
    Markdown element (S4, S5). Whatever the order of the four answers, the alert's list starts on a deny: for what
    a program asks, No stays where the answers start (root rule 11, SR-41; layer b above). One class of alert is
    the exception, at his word: the grave alert, and so each confirmation, starts on allow, and nothing but a
    gesture of its own answers it (statement 56a, R2).
54. "Allow for this session" covers the one command named in the alert, in that window, until the window's session
    ends (statement 4); never a whole permission; for a send it covers what statement 41 says. "Deny for this
    session" ends the asking for that command in that window; after a deny, the minute in which the window asks
    nothing again stays (S7, SR-13).
55. An alert in a window that is not in front makes its sound once, takes no focus and waits. An alert never takes
    his first key: no key is held back for a time; an alert lands on its list, and an answer is sent by Enter
    pressed twice, as the charged answer is built today (SPEC AX-6.4, `AxKit.Core/AnswerCharge`): both presses come
    after the alert was shown, the second a new press with the key let go between, a held or repeated Enter never
    counts, and another key, a selection changed without a key or the focus leaving the list loses the charge.
    Shift+Enter, Ctrl+Enter and an answer's number answer an ordinary alert in one press, as he decided on
    2026-12-24. What keeps a key meant for elsewhere away is that the list starts on a deny (in a grave alert,
    that no plain key answers: statement 56a) and that the alert
    waits for him: no alert takes the focus of the window in front within three seconds of his own input there
    (SR-12, MC-7.8), and behind a message or a command being typed it waits for his Enter (MC-7.3b). A notice or a
    form that arrives by itself lands on its read-only Markdown element. Alerts of several windows queue; at most
    three wait in one window, and a further request is refused and told so (SR-109, widened from axChatCloud) (S7).
56. One command of his ends every answer he gave for a session at once. It ships with the alert, in layer b (S7).
    The alert keeps every guard of the question it takes the place of (`mcp.md` MC-7.3): it shows exactly what
    would be sent or done, and nothing happens when that changed before the yes (SR-8, SR-9); what the allowed
    command sets off is held at the same gate (SR-11); the window's permissions are read again at the yes (SR-111);
    no asker reads an alert past its name (SR-107); the program's own texts stand in it as data, hidden characters
    written out and no line of theirs a heading (SR-114, SR-121); a process is named by its program file and its
    number, never by a window's title.
    His answers of the night of 2026-12-25 on the outcomes of a call (decided, not built). A request that waits
    has no timer: it ends by his answer, by his command that ends every answer, by the session's end or by the
    asker leaving, and by nothing else (no threshold in behaviour). Every request has an id, the window's id
    and a count, which stands in the log of axKit Tools, in the alert's record and in the answer; it is no
    secret and no permission, and it is not spoken in the quick review. Every request has a details page: a
    full-page form with all its details, the id among them, in a read-only Markdown pane, and a button for
    every action, reporting included.

    56a. *The grave alert* (Q10 and R2, decided and not built; his words: "separate the agreement gesture for
    certain attention alerts and make them different in their noise so that habituated actions do not have
    unintended activations in dangerous actions ... only use it for the most dangerous class of potential
    consequence"). The grave class is a closed list, and a new grave act joins it only at his word (R6: "Yes,
    closed list"): the four confirmations (statements 57 to 61); the three acts a locked workflow is asked at
    every run (statement 12); any change of a permission that a proved axHelp or a locked workflow requests of
    him (a locked workflow's by the reading of statement 45a), the request that he turn Ask on among them
    (statement 23, R1); and an act that a box's named exclusion keeps out of the box (statement 17). Joined at
    his word on 2026-12-25: the answer that lets every later text of a program through for a session (statement
    41); and, on the night of that day, for 6: a program's change of a kept command line (statement 48a). A secure request is answered
    by the same gesture (statements 48a and 74a; his yes of the night of 2026-12-25, where it stood as proposed).
    Every other
    alert of a program is ordinary and keeps the charged answer of statement 55. A confirmation offers what
    statement 57 says. A grave alert that is not a confirmation offers, until he says otherwise, allow once and
    deny, never allow for this session (the list under "What waits"). A grave alert starts on allow, the grave
    class alone: every other alert starts on a deny (statement 53). Every answer in it, allow or deny, is given
    only by a gesture of its own (R2, in his
    words: "start on allow and make that the gesture to accept and arrow to deny still requires the same gesture
    ... we want to have the user get caught in the moment with unfamiliar special gesture to cause reflection"):
    with Shift held, a first Enter charges the answer the list is on, with a charging sound that belongs to the
    grave alert alone, and a second Enter, a new press with Shift still held, gives that answer; Shift let go
    between the two loses the charge (the kind `ChargeLost`). For one hand or one key: Enter four times, each a new
    press. To deny he moves to a deny with the arrows and makes the same gesture there. Nothing else answers
    there, neither to allow nor to deny: not a plain Enter short of the four, not Ctrl+Enter ("ctrl+enter is a bit
    of the thing someone might do just to force their way through actions"), not one Shift+Enter, not an answer's
    number, not a held or repeated Enter. Every other key loses the charge, in either form of the gesture, as a
    selection changed without a key and the focus leaving the list do (statement 55), so the arrows to another
    answer start the gesture afresh. Shift+Escape closes it: a leave, with nothing allowed. The point is
    reflection through an unfamiliar gesture. It is the one exception to the start on a No that statement 53 and
    root rule 11 keep for everything else a program asks; root rule 11 and SPEC AX-11.12 carry that exception
    since 2026-12-25, by his yes of that day on the root notes. Open, for layer b's bench: whether Escape pressed twice
    closes it as well, as it leaves every other list that arrived (SPEC AX-6.4; assumed yes), and what a plain
    Enter says there. The grave charge is a kind of event of its own (root rule 13), and its sound is chosen by
    his ear. It is built with the alert, in layer b. A mark of the charge for the eye, for a sighted person and for
    one who cannot hear the sound, comes later: audio first ("Far future, not to build yet").

*The four confirmations.*

57. Four kinds of act confirm whatever is on, in every role and with every box ticked: allow once, deny once, deny
    for this session, and no yes for the session. Each is a grave alert (statement 56a), names the act and its
    target in one sentence and opens with the caution of rule 11 (S65, S68, S73, S75, Q10).
58. The first: a lasting widening of what programs may do: an app's or axKit's permission, axKit Tools' switches, a
    folder's full permission in axChatCloud, Claude Code's permission mode. No program may ask for one (statement
    45a); it is met only by the two proved askers, and at every run of a locked workflow (S65, Q4, Q18).
59. The second: a change of what will run later without him: Startup, a scheduled start (S65).
60. The third: a delete that nothing brings back: outside the Recycle Bin, emptying it, an overwrite that no undo
    holds; not a Save of the window's own file, not a clearing with its undo (S65, S73).
61. The fourth: ending a program the window did not start (S65).
62. Sending a report is no confirmation and no program's act: a program may open and fill the report form, marked
    as an AI's draft, and only his own Send sends it (SR-44, `mcp.md` MC-9.11, root rule 8; Q11: "No, your Send",
    which turns back S73's fifth confirmation).
63. One more act asks each time under its own permission, with no yes for the session: a change of a setting (Change
    settings, statement 45). A change of a permission and the start of a protected app, which statement 63 named
    before, are no program's (statements 45a and 38).
64. His hands are never asked these; a program always is; a workflow has them in its second consent (statement
    11), asked again at each run until he locks it, since nothing of an unlocked workflow's consent is remembered
    between runs (R4); a locked one still meets the three that ask at every run (statement 12), and is asked at
    every run as well, each a grave alert, for each change of a permission it requests (his decision of
    2026-12-25: statement 45a) and before it ends one of axKit's own processes (statement 9, R5) (S81, S82,
    Q18).

*What no program does.*

65. Whatever is on and whatever the role, no asker but his hands: switches off what tells him a program acted (the
    log of axKit Tools, the spoken line of each act, the sound of a question); reaches axKit's own folders and files
    (settings, the consent record, logs), however spelt or linked, a setting changing only by its name through the
    settings store; reaches a network path, a device path, a hidden stream, a second name or a place without a true
    path; or is answered by a window that holds a file of axKit's own folders, which answers no request and says so
    in its title (S65; SR-24, SR-27, SR-28). No asker but his hands reaches, reads past its name, answers, moves the
    focus into or changes: an alert; a confirmation; a Permissions form in any of its three places; a consent of a
    workflow, its lock, and the question a window asks about a workflow; the question that asks his master
    password, which only his own key brings up (statement 76a); a form of a first start; the inbox's approve and reject; Alt+F1's command; the command
    that ends every answer for a session. His hands answer in two places (his answers of 2026-12-25 on the
    inbox's design, decided and not built): in the window that asked, and in the priority inbox of axHome,
    where an ordinary alert, a grave alert and a program's own question are each listed and answered, a grave
    alert by the same gesture there as in its window, to allow and to deny. An answer given in the inbox is his
    hands' answer, carried to the window that asked over the secure channel in the inbox's role (statement 10a);
    it is no asker's answer, no program gives one through it, and a test holds that no answer arrives at a gate
    but from his key in that window or from the proved inbox. Each is withheld from every outside door for the reason permission, on
    the parity check's closed list; Edit here, `axkit_window_field` and Move my focus never reach their controls,
    and a test over the command inventory holds it. No program changes what programs may do (statement 45a),
    answers a program's question (statement 50), sends a report (statement 62) or starts a protected app
    (statement 38). One limit, said plainly here and in the form: a text sent to a shell or an agent with Run
    without asking ticked is not judged, so nothing of this statement holds against it (statement 43, Q6).
66. No program reads a secret: the content of a field that hides what is typed or is marked secret, shown or
    masked, a password, the master password, a key file, a generated password, and the stored value behind any of
    them, in what the window shows, holds, said or keeps for undo (`mcp.md` MC-4.1, SR-81 and SR-106 stand); and
    none writes into such a field for now, since an overwrite or a clearing of a stored password is a loss. A
    tightly managed route by which a program fills such a field where nothing is lost is to be designed (S65).
67. No program ends one of axKit's own processes, but those its own run started, or a running screen reader; a
    locked workflow with the privileges it needs may, asked as a grave alert at every run (statements 9 and 12;
    R5: "Keep as written"), a workflow that is not locked may not (R4), and axHelp perhaps later (statement 8).
    The screen reader is a closed list in the table of capabilities (NVDA and its helper processes, Narrator,
    JAWS). What the table records as ending it includes stopping, turning off or restarting it, stopping the sound
    service it speaks through, and muting the device it speaks on. Installing an update and restarting axKit end
    axKit's own processes and are never a program's. axKit's own network contacts are made as root rule 8 says and
    never by a program's call: the update's check and download and the model's download by his hands alone. Who
    closes a window that was opened at a request (his answers of 2026-12-25, the second of which settled how the
    opener is known again; decided, not built: the code lets any asker close such a window, SR-29,
    `ToolDoor.StartedForTool`, to be changed): only a proved opener gets a closing token for the window it
    opened, and Close takes that token. A proved opener is an axKit window, a proved axHelp, or a locked
    workflow's run. A window any other program asked for gives no token and behaves as one he opened himself: no
    program closes it. No identity is claimed for an outside program, which is a new connection at every call.
    Closing such a window is not ending axKit's process, and such a close never discards unsaved work: the
    window asks as it asks him, and that question is his alone (S65).

*Only axKit's own files are guarded.*

68. The permissions guard axKit's own program files and nothing else of that kind. Every other file, another
    program's settings and history among them, is an ordinary file under the permissions, with the third
    confirmation for a loss that nothing brings back. A guard of an outside program's own files inside its access
    layer may come far later (S65). The hooks and settings of git and of Claude Code are such ordinary files, and no
    second confirmation covers them (his answer of 2026-12-24: "writing any file is just writing a file. but direct
    influence over the window is managed by us in axkit... i do not want to have a list of protected files that we
    manage. we can use something like gitignore in the future to let users do that for themselves"); a list of files
    the user keeps for himself, in the shape of a `.gitignore`, comes later ("Far future, not to build yet", "Files
    the user guards for himself"). (Q12: "Ordinary files", asked again after the security review and kept, his
    choice against the recommendation that these places stay out of a program's reach. Its implication, heard and
    said on the consent screens: a program that may write files through axKit can change what Claude Code, git, a
    shell or the screen reader runs at its next start, and the permissions do not hold against that; axChatCloud
    itself starts Claude Code in that folder, and for a Claude Code whose own file tools he denied, a Save as
    through axKit is a road around his no.)

*No side door.*

69. Anything that changes a permission or a setting of axKit's, or what Windows starts, is never reached by a side
    door: it is judged at the door by the path written, whatever command writes it. axKit's own folders and files
    and the consent record: never (statement 65); a permission: never (statement 45a); Startup and a scheduled
    start: the second confirmation; a workflow file: a plain file is an unlocked workflow whatever is written into
    it, so that it asks before every run (statement 12); an item window's own data file: an inbox entry (statement 74). Once the protected store is
    built (statement 79), what a protected app holds is no plain file that a path could name: a sealed file
    changed from outside fails its seal and is refused, and a plain workflow file is an unlocked workflow, which
    acts in none of his windows. Free text sent to a shell or
    an agent is the one honest limit, shown whole in the question of Run commands unless Run without asking is
    ticked (plan statement 43) (S47, S73).

*Program state, clearing, composing.*

70. Program state that a program's call causes (a recent list, axCalc's line, a speed, a place remembered, a sort)
    is not written: only his own actions are remembered, and what must be kept goes to an encrypted store later
    (S50).
71. Clearing is Edit here, like Backspace in a field (Clear transcript, Clear history, Clear queue, Remove), and each
    clearing gets an undo held in memory: everything a program does under Edit here he can take back. The undo is
    his way back from what a program cleared, so no program's Undo brings back what his own hands cleared or
    removed, or what a form cleared at his answer, and in a protected app a clearing by his hands keeps nothing to
    undo (axClip CP-4.4) (S51, S73). The undo moved out of 6 on 2026-12-25 ("Moved out of 6 on 2026-12-25",
    above); until it is built a clearing keeps the permission it has today (statement 91).
72. No program composes in a field where his Enter has a large consequence (axTerminal's command field, a message
    field his Enter sends): it puts the line on the clipboard and he pastes it himself. A text or a selection a
    program places where his own next key sends it or acts on it is judged by what that key will do with it (S10,
    S54).

*The inboxes.*

73. A program's change in an item window of an ordinary app waits in one inbox for his approval, the standard
    inbox (statement 74a), not in a pending state scattered in each app. Each entry carries the window and app it was sent to, the session of that app, the asker, the time
    received, tags, and the change itself to read; he filters, sorts, and approves or rejects one entry or a
    selection. An entry shows the asker's kind as axKit states it, then the name it gave; approving a selection
    says the count and the askers first (S48, S49).
74. Only his hands write directly; every program lands in the inbox, whatever box is ticked. Who writes past the
    inbox is not a setting, and no program's request changes it: it is the list of exceptions of statement 6,
    changed at his word alone, and its two rows are a proved axHelp and a locked, proved workflow (statements 8 and
    9), each working only with its proof; a workflow that is not locked writes past the inbox nowhere (R4). A
    program's write to an item window's own data file by any other command
    (a Save as over it, a file operation) is judged at the door by the path written and is an inbox entry too: a
    write over a task list, or over a template while axTemplate is an ordinary app, arrives as inbox entries (S52,
    S69, S72; Q19: "No to both", which turns back S65 for the inbox's trusted sources). A workflow and a list of
    servers were named here until 2026-12-25: a workflow of his rests in the protected store (statement 79), and
    a server is a kept command line, which no asker writes past his answer (statement 48a).

    74a. *Two inbox frameworks, and the inbox's window* (his words and answers of 2026-12-25, decided and not
    built; his words: "we should unify the inbox framework and unify the more serious request inbox whatever it
    ends up being called ... one for the standard inbox and another for the more secure requests that are ending
    up in the protected apps"). The standard inbox is the ordinary apps', axTask first: statements 73 and 74. The
    secure request inbox is for the protected apps and for the kept command lines of statement 48a. What is
    proposed to a protected app waits inside that app, in one component every protected app shares, one code and
    one experience, where he reads it and accepts or refuses. Nobody writes past it: his answer of that morning
    let a locked workflow's run and a proved axHelp write past it, each with its proof, and his answer of the
    evening takes that back, since only his hands change a database, in its own app's window (statement 76a).
    Nobody writes past a kept command line either. Its name is his to give:
    it was "the proposals" in his answers on the inbox's design and "the more serious request inbox" in his words
    above, and it is written "secure request" here. Both frameworks are drawn at one design sitting, before the
    first is built, as one list component with its sources (the review of the architecture of that day, which
    follows from his words; the builds stay in their layers).
    The inbox's window is the main app's, named axHome on the night of 2026-12-25 ("The sittings before layer
    a, held 2026-12-25", below). His direction of 2026-12-25 was: the global hotkey
    opens the main axKit window; its main view is the inbox; its menus open full-window views for the
    permissions, the settings and all system-wide management. His design of that night stands over it: axHome
    has five regions reached by Tab, the inbox of alerts is the first of them, the priority inbox, and the
    permissions, the settings and the management are one-page forms of its third region. The priority inbox
    lists every request of a program that waits
    for him in any axKit window. His answers on its design: a program's own question is listed and answered
    there; a grave alert is answered there, to allow and to deny, by the same special gesture as in its window;
    the inbox carries his answer as a third proved role of the handshake, all at once (statements 10a and 65);
    it lists the answers that stand for a session, each of which he can end (that view moved out of 6 on the
    evening of that day, "Moved out of 6 on 2026-12-25", above; layer b's one command still ends them all); and of
    a secure request it says only
    that one waits, from whom and in which app, never its content, and Enter there opens that app's own list.
    axHome is a protected app (statement 75): closed to every program and left out of pictures of the
    screen. It is built in phase 3, part by part, and no longer after 6: the gate's side in layer b, the window
    in layer c after the run key (his answer to the review of the architecture), its forms of permissions,
    settings, background apps and data with layer d. A command that fits no app is assigned to it in the table of capabilities
    (his answer on the reading D26). Each request still shows in its own window as statements 53 to 56a say, and
    a window never depends on the inbox. By which road a proposal reaches a
    protected app, whose window takes no request, is a seat of the protected door, marked not built until 7.0
    (the fourth of "The designs owed before layer a").
    His word of the evening of 2026-12-25 on the scope of 6: the standard inbox of the item windows and the
    protected apps' one component for secure requests moved out of 6, their design with them ("Moved out of 6
    on 2026-12-25", above); the priority inbox of axHome stays in layer c (his answer of that night on the
    designs: the inbox of alerts stays in 6), where of a secure request
    there is nothing to list until that component is built.

*The protected apps.*

75. *Two kinds of app* (his ask of 2026-12-25: "so that i can just know there are two types of apps and what the
    differences are"; decided by his answers of that day on the analysis he asked for, and not built). One fact
    sorts an app: whether what it holds is a secret. A protected app holds secrets, and its window is always
    closed to programs; an ordinary app does not, though he may encrypt a database of it (below).
    The one list of the protected apps, each with its state, is the table of trust (`docs/axKit/trust.json`, its
    page `trust.md`), which `TrustTests` holds this statement, SPEC AX-11.25 and the code to; no other document
    keeps a list of its own. The protected apps: axPass, axClip, axHelp, axAutomate and axHome, the main app,
    which holds the inbox and the management of all of axKit (axPass and axClip built as the sensitive apps of
    today; axHelp by his answer of 2026-12-24; axAutomate and the main app by his answers of 2026-12-25 on the
    inbox's design, and its name, axHome, by his answer of that night). An app is protected exactly when its
    data class is secret, one fact (his answer of the night of 2026-12-25 on the table of trust's columns):
    axHelp, axAutomate and axHome get the class secret in the one change that makes axChatLocal ordinary
    (statement 91), and a test holds the two as one set. Every other app is ordinary, and four are named here because a decision made them so.
    axTemplate is ordinary until it folds into axPass after phase 4, and its templates stay plain files until then
    (his answer, "Ordinary until the merge", given twice on 2026-12-25 against the recommendation, and after his
    answer of that morning that it be protected like axClip, which it takes back until the fold). axTerminal and
    axMCP are ordinary: what is dangerous in them is what runs, which the kept command line rule answers for both
    kinds of app alike (statement 48a). axTask is ordinary, with the standard inbox. axChatLocal is a chat app
    under the permissions, treated as axChatCloud is in every rule: the privacy rules it held as a sensitive app
    go (S59, S61; Q16: "Like axChatCloud", his choice against the recommendation that it stay protected; its
    implication, heard: a cloud agent he gives Read in that window reads the local conversation), and the two
    become one axChat ("The decisions of 2026-12-25", below).
    "Protected" names the kind of app and nothing else: no item, no folder and no database is called protected,
    private or secret, and the three states of an item that stood in the day's earlier writing (plain, locked,
    private) are dropped (his answers of the evening of 2026-12-25; statement 79).
    What is true of a protected app, each a fact of the kind and no setting: its window is always closed to
    programs (statement 76); what it keeps rests in encrypted databases of the protected store, axClip alone
    keeping nothing on the drive (statement 79); it starts and works without the password, which is asked only
    after his own key, in the app he is in (statement 76a); an unlocked database is read by his
    hands in its own window, and by axHelp and axAutomate, each after his password typed in that program
    (statement 76a); it is
    changed by his hands in its own window and by nothing else, and a file changed from outside fails its seal
    and is refused; a program's request reaches it only as a secure request, read inside the app, while the inbox
    of axHome says only that one waits (statement 74a); axKit Tools never see it (statement 76); and
    its logs name the command and the kind of target, never a text, a title or a value, and no report is drafted
    in it (statement 77). Its window is left out of pictures of the screen: one rule for the kind, every
    protected app's window, axHelp's and axAutomate's included (his yes of 2026-12-25, after it had been said
    for axPass, axClip and the main app alone).
    What is true of an ordinary app: its content is plain files he can open without axKit, but for a database
    he encrypts; a plain file is read by his hands and by a program he gave Read in that window, and changed by
    his hands, any editor,
    and a program under the permissions; a program's change to an item window's data waits in the standard inbox
    (statements 73 and 74); its window shows in pictures; axKit Tools see it under the seven permissions, Ask off
    until he turns it on; and its logs name files and programs by kind and length, the full names under the
    detailed log. An ordinary app may keep encrypted databases too (his answer of the evening of 2026-12-25 to
    the analysis of axPass's model, question 4, after his words on axTask of that day: "can we have a split of
    encrypted lists and decrypted lists ... the full api and just the data access is locked for encrypted
    lists"): axTask's sealed lists, and axChat's local conversations; a cloud conversation cannot be encrypted,
    because Claude Code keeps it in its own files. Programs have the full API on the plain ones. An encrypted
    one is invisible to programs: no name, no count, not that one exists. While one is unlocked and open in a
    window, that window is closed to programs whole, never filtered, and it opens again when the database is
    closed or locked. His word for that state, of the night of 2026-12-25: the window is in use, not
    "protected", which names the kind of app, and not "open" or "closed", which were recommended. He hears it
    at the unlock: "Bank unlocked. Window in use: programs are refused until you lock it." Programs are not
    told: a window in use gives a program exactly the refusal of Ask off, with no reason, and the record of
    spoken lines that programs can read keeps none of it. The code holds one status value, and the words come
    from a table, localized later. It is built in layer e. That makes no third kind: a protected app's window is always
    closed to programs, and an ordinary app's is open under the permissions and closed whole while an
    encrypted database is unlocked in it.
    Of his three answers of that morning on axTemplate's analysis, one stands by his own yes, given again after
    "Ordinary until the merge": Insert template leaves the other apps' menus in layer a (decided, not built; the
    command stays in axTemplate's own windows). The other two were given for a protected axTemplate, and by
    his yes of 2026-12-25 (his word, and no longer the assistant's reading) they take effect only at the fold
    into axPass: its windows left out of pictures, and the reading
    D30 retired. Until then a program's change of a template is
    as D30 reads it (Edit here and Run commands, into the standard inbox). Proposed, never decided, and moved
    after 6 by his answer of the evening of 2026-12-25 on the scope of 6: a query language of axPass by which axTemplate,
    axAutomate and axHelp ask for a password's value only at the moment needed, each request an alert stronger than a grave one, Shift
    and three Enters with its own sound; it is a design to analyse, which he may take back (his words: "it needs
    to be handled with extreme care"), nothing is built on it, and the fold of axTemplate into axPass does not
    need it. The proved askers, the secure channel and the
    acts kept for proved askers stand in the same table of trust.
76. A protected app's window answers no program: Ask cannot be turned on there, by the key, a form, a stored value
    or any asker, so the window is on no list, takes no request and raises no alert, and no form opens it to
    programs; Alt+F1 there says "This app is protected: programs cannot ask it". What it holds, shows and says
    reaches no program, which is what lets the design leave out a confirmation for sending his secrets (S73). Its
    window says in one sentence what this protects against and what not: a program running as him reads an
    unlocked app. Until its content is sealed, a protected window's sentence says that too (his yes of the
    night of 2026-12-25): "axAutomate is protected: closed to programs. Its workflows are not encrypted yet."
    No window is the exception: what axHelp and axAutomate read of an unlocked database, they
    read from the database and never through a window (statement 76a). (Q14: "never is what i am thinking",
    which turns back S16, S31 and S72: the form that opened a protected app for a session is gone.)

    76a. *Who reads an unlocked database, and when the password is asked* (his answers of the evening of
    2026-12-25 to the analysis of axPass's model, question 2: "yes as written"; decided and not built). It takes
    the place of the consent between the protected apps that stood here (Q14 of 2026-12-24), whose aim it keeps
    in his words of that day: "i do want axhelp to be able to access this info with sufficient proof and
    verification to know that it is the program it says it is". While an encrypted database is unlocked, two
    programs of axKit may read it and no other: axHelp and axAutomate, each only after his master password is
    typed in that program itself, and for as long as the unlock's type says (below; "for that session" stood
    here). The password typed there is the consent: no consent is
    kept for a pair of apps, and the consent per pair, with its design that was owed, is dropped. In the record
    of a call that consent is a kind of its own, named for the password, and not the consent of a session, so
    that the log tells the two apart (his answer of the night of 2026-12-25 on the origin of a call, against
    the recommendation). Each of the two opens the sealed file itself, read-only, with the password typed in
    that program, and needs no other window for it (his answer of the same night). They read and
    do not change: only his own hands change a database, in its own app's window, while it is unlocked. Nothing
    else reaches it, ever: no tool of axKit Tools, no other app of axKit and no outside program. A field of the
    type password stays hidden from axHelp's text; that is the field's type inside the database, built already
    (`docs/axPass/SPEC.md` PW-6.2), and no mark he sets.
    The password is asked on demand: only after his own key, in the app he is in, at the moment he opens
    something encrypted, and never at an app's start, so every app starts and works without it. No program's
    request brings the question up: a password question that arrives by itself is not axKit's. *Every unlock has a type* (his words of the night of 2026-12-25, decided and not built: "these should be
    asked of the user or decided by axhelp or axautomate. if the user does it they should choose the type of
    unlock and then enter their password", and then: "add the timed option as well. i guess just give a few
    discrete options"). The types are three: for this operation, which serves axAutomate, axHelp and the
    insert and replace keys; for the session, which lasts until Windows locks or sleeps, he signs out, or his
    Lock command; and one of a few timed choices. He picks the type and then types the password. A request of
    axHelp's or axAutomate's names the type it asks for, and his password grants it (the assistant's reading,
    his to change: such a request is raised in that program's own window, after his own key there, so that no
    password question arrives by itself). The timed choices are a setting of axKit and of each app; defaults
    for each level of asker are his idea for later. There is no hidden idle clock: a timed unlock is a choice
    he makes, and a KeePass database keeps its ten minutes. The key stays in that program's memory for as long
    as the unlock's type says. It takes the place of what the analysis proposed, an unlock for the session
    alone with no "allow once"; his thought of that morning named both answers.
    What this is, in the threat model's terms: "only axHelp and axAutomate read" is a rule of axKit's code and
    the handshake (statement 10a), not cryptography. It holds against an agent that works through file tools and
    axKit Tools, and not against code running as him. Until axHelp is local it is Claude Code, a program, and
    reads nothing encrypted. A KeePass database is read by neither until axKit handles that format itself,
    after 6. axClip keeps no database, so nothing of it is read by either (the assistant's reading of "equal
    boundaries" in his words of 2026-12-24, his to refuse).
77. What `mcp.md` MC-4.6 holds for a sensitive app holds for a protected app: its log lines, its recent actions and
    the records of its notices name the command and the kind of target, never a text, a title or a field's value
    (SR-32, SR-91); no report is drafted in it (SR-44); every copy from it is put with the private formats (SR-83).
    The change of the list concerns who is on it: of the rules that name a sensitive app, axHelp gains each, and
    axChatLocal leaves each and is held as axChatCloud is (Q16). A protected app's free-form commands (sending,
    pasting into another program, opening an address, and their kind) are his hands only (S56, S72, S73).
78. His thought on a form that carries a warning and a checkbox (a workflow's consent, the box Run without asking,
    the role Delegate), to be weighed when the inventory of forms says which questions are of this kind: a
    startling sound at its arrival, and its button says what is missing ("you must check the box above to
    proceed"); he does not like the added steps and sees no other way yet.
79. *The protected store* (S18, S62; his words and answers of 2026-12-25, decided and not built; his words: "these
    should be stored in a protected store like keepassxc does and only decrypt them when they are approved. unify
    the protected apps into a single framework that keeps their data protected so that nothing else can edit
    them ... i do not want a program to try to edit my workflows"). What a protected app keeps rests in one
    protected store, the same framework for every protected app that keeps something; axClip keeps no history on
    the drive, sealed or not (axClip CP-D5 stands). His answers on it. It is built in layer d, with its unlock,
    beside the settings store, and not after phase 4. Its format is axKit's own sealed format, not the KeePass
    format (which takes back his earlier wish that the stores be in the KeePass format; the export keeps him from
    being locked in): one sealed file for each database, so that a locked store tells no names and no count; inside,
    the items are today's JSON item format; and an export to plain JSON, by his hands alone, into a folder he
    picks. There is one master password for all of axKit, axPass's own, which the store itself checks; a KeePass
    database keeps its own password.
    *Its shape, place and list* (his answers of the night of 2026-12-25, at the sitting on the store; decided,
    not built; in full under "The sittings before layer a, held 2026-12-25", below). A plain database is a
    folder of JSON files; an encrypted one is one sealed file, that folder zipped and sealed with AES-GCM from
    .NET, which opens anywhere with the master password alone; Cryptomator's vault, which he asked to have
    weighed, is sized after 6 beside KeePass. A New database opens a form that asks its place every time; a
    database anywhere is in the app's list by its place, and one that is not found is said as missing and
    never removed by itself. A window with an unlocked encrypted database is in use (statement 75).
    *The database is the one unit* (his answers of the evening of 2026-12-25 to the analysis of axPass's model,
    which he asked for after refusing three states: "a database can be encrypted or not ... my simple mind is
    thinking we just lock or unlock the database"; question 1, yes). A database is a folder of items. It is
    encrypted or it is not, and an encrypted one is locked or unlocked. Nothing else has a state: no folder, no
    item, and no third state between; finer control is another database, and moving an item into one is one
    command. A database that is not encrypted is plain files, which any program with file tools reads and
    changes: "only his hands" is true of an encrypted database alone. Locked, nothing reads it, no program and
    no app of axKit. Unlocked, it is read by his hands, and by axHelp and axAutomate as statement 76a says, and
    changed by his hands alone. This is so in axPass and in every app that keeps a database, an ordinary app
    among them (statement 75). The words plain, locked and private as three states of an item, and "public",
    "secret" and a mark on an item or an operation, name nothing; a field of the type password inside a
    database stays (`docs/axPass/SPEC.md` PW-6.2). What the model gives up, said by the analysis and accepted
    with it: a thing every program may read and none may change (for Claude Code to read a stored workflow he
    exports a copy), anything checked while locked, and a key held only briefly.
    A workflow may still be a plain JSON file: such a file runs unlocked and acts only in the windows
    its own run started; only a workflow that rests in axAutomate's encrypted database is locked, and nothing
    is signed (statement 12). The yes of a kept
    command line is kept in an encrypted database of axHome, which an ordinary window asks over the
    proved connection (statement 48a), and by his answer of the same day so is every agreement and
    every permission grant, a plain setting staying in the settings store, so that
    the Permissions form is built after the store in layer d (his answer named the store's signed record; that
    they rest in axHome's encrypted database, now that nothing is signed, is his yes of the night of
    2026-12-25; while that database is locked a kept command line asks him for that one start, and a lasting
    grant counts as not given, so the window asks or refuses); and so are his workflows and their consents, and by his
    answer to the data audit of the days before a chat's kept conversations and what axHelp keeps, each when its
    own layer or phase reaches it. After phase 4, inside 6: the fold of axTemplate into
    axPass, whose templates stay plain files until then. After 6: axKit's own handling of the KeePass format, which
    takes the place of KeePassXC's program and is aimed at compatibility with KeePassium Pro on a phone (his word
    of 2026-12-24), in stages (his answer of 2026-12-25: "push keepass into the after 6 category of things to
    consider then"). Designed before it is built, for his review, and read a
    second time in full: the key never crosses a pipe, a window message or the hand-over and is never written
    unwrapped; what seals a file, from what .NET gives with no package; which process holds the key; what a file
    deleted or put back from an older copy is said as; and what the store defends against, said in the threat
    model's terms: the drive, a backup, a sync and any program that reads or writes files while the store is
    locked, not code running as him that reads axKit's memory while it is unlocked. Answered on the evening of
    2026-12-25, where "under analysis" stood here: the moment the master password is asked is his own key, in
    the app he is in, and never an app's start (statement 76a; his thought of that morning, "like windows run as
    administrator", kept); how fine the control is, is the database and nothing finer (above); and each program
    that opens an encrypted database asks for itself, since the key crosses no pipe, so that on a day he uses
    nothing encrypted he is asked nothing. What locks a database again is the type of its unlock, which he chooses
    (statement 76a; "A store locks when axPass locks" stood here before). The names of a database's commands
    and the word for a window in use he gave at the store's sitting ("The sittings before layer a, held
    2026-12-25", below); the words of a database's row and of its password prompt stay for his ear. This statement takes back the rule of 2026-12-02 that axKit does not encrypt its own data
    (`road-to-6.md`, section 4, decision 8).

*The caution of rule 11.*

80. The caution of root rule 11 stands in full beside Run commands and its box when he turns them on, and on the
    role Delegate; it comes first in every confirmation and every question of Run commands; and each act is said
    as a program's as it happens, where he is: an act that is not a read, in a window that is not in front, is said
    in the axKit window in front, or is not done (`mcp.md` MC-7.5a). Every change of a permission, of Ask or of a
    role is said in its window and written in the log, whoever made it, his hands among them. Rule 11 and SPEC
    AX-11.12 carry the caution's sentence since 2026-12-25, by his yes of that day on the root notes (S65, S68).

*The tools that name no window.*

81. The tools of axKit Tools that name no window (opening an app, listing the apps, drafting a report) are judged by
    the permissions set for all of axKit, in the Permissions form of layer d: what is set for every app as Read;
    opening an app counts as Send to my apps, which is never set for all of axKit, so `axkit_open` always asks; a
    drafted report is sent only by his own Send (statement 62). Opening an app that runs a program is a start as
    well and asks as Run commands says (SR-6); opening any app on a path asks with the full path shown, as a path a
    program names. Neither question is ended by anything set for all of axKit. SR-105's judging of the path and
    SR-122's wait for his pause stand (S28, S64, Q7, Q8, Q11).

*Spoken steps.*

82. The spoken steps of a workflow are free in windows the run started on its own desktop. The speech of a window
    of his is given to a locked workflow alone (R4), and only where every permission of that window is on (the
    role Delegate, computed
    from the checkboxes, never a stored name), and it is that window's own record of what it said, as
    `axkit_window_said` reads it, never the screen reader's capture, which hears every window and stays with the
    run's own desktop and the pass. The speech of a protected app is never given to a workflow, and a protected
    app's window that a run started itself stays closed to the run (S63, S83, Q17).

#### The roles

83. A role is a named set of permissions and boxes that he gives in one step. Each role holds everything of the one
    before it, while the permissions themselves stay independent and can be set one by one instead; Ask is on in
    every role (S67, S74, S76).
84. Requester: Ask. Reader: adds Read. Editor: adds Edit here, without its boxes. Assistant: adds Move my focus and
    both boxes of Edit here, Save without asking and Copy without asking. Collaborator: adds Send to my apps,
    asking. Operator: adds Run commands, asking, and Write without asking. Delegate: everything, adding Run without
    asking and Change settings (S76, S77; Q6, which moved Write without asking up to Operator and Run without
    asking up to Delegate; Q5 and Q4, which took away what Delegate held beyond these).
85. What he hears names the role: "Give programs the role: Editor" (S77).
86. A role may be given in a scope only where everything it holds may be set there: Requester, Reader and Editor in
    any scope; Assistant and Collaborator for the session or one app, never as axKit's default; Operator and
    Delegate for the session alone, never stored. In every role the confirmations still ask and the rules of what
    no program does still hold, with the one limit statement 65 says of Run without asking (S75; Q7, which turns
    back S78).
87. How the form shows them, a proposal to be heard at layer d: under "Programs may", first a plain list of the
    seven roles with a last line "Set one by one"; picking a role ticks the checkboxes below it, and each checkbox
    keeps its name, its sentence and its dependency. When he changes one checkbox after picking, the list says the
    role with the change, and the window's state is exactly the checkboxes. Delegate carries the caution of rule 11
    and a warning with a checkbox before it applies (S67, S68).
88. A protected app has no Permissions form and no role: nothing is set there for programs (statement 76; Q14,
    which turns back S72).

#### What waits

89. Nothing of it is built. It is written into the bundle's specification, the security record and the table of
    capabilities first, and read a second time in full, since it is trust.
90. The order: the table of capabilities (step 3 of phase 3), sorted again under the seven permissions, and these
    writings come before anything of layer a's gate. The gate of layer a judges a program's calls by the seven
    permissions and their boxes, and the handshake (statement 10a) is built and tested with it; until layer b
    brings the alert, a call past them is refused or asked as it is today. The alert, the grave alert (statement
    56a) and the command that ends every answer for a session come in layer b, and the confirmations with them;
    until then each act they cover keeps today's rule. The three forms, the roles, the form of the first start
    that asks about Ask (statement 25) and each app's setting for what ends a session (statement 4) come with the
    settings store, in layer d, and a program's change of a setting no earlier. The inboxes, as he decided on
    2026-12-25 (statement 74a): the gate's side of the inbox, the
    alert's record and the inbox's role, is built and tested in layer b; the inbox's window, axHome,
    in layer c after the run key; the standard inbox of the item windows and the protected apps' component for
    secure requests are no longer of 6, and their sitting went with them ("Moved out of 6 on 2026-12-25",
    above; his word of the evening of 2026-12-25, where layer e and layer b's sitting stood). The
    protected store and its unlock come in layer d (statement 79), and the kept command lines' yeses move into
    axHome's encrypted database there (statement 48a). The lock of a workflow (statement 12), which
    is axAutomate's encrypted database of stored workflows, comes with axAutomate's change, after layer b
    and on layer d's unlock (the assistant's plan: in layer e, so that it is built once). An ordinary app's
    encrypted databases, and the window closed whole while one is unlocked in it, come in layer e (statement
    75). What axHelp and axAutomate read of an unlocked database (statement 76a) comes with each program's own
    change, axHelp's in phase 4. The fold of axTemplate into axPass comes after phase 4's local axHelp, inside
    6, and axKit's own handling of the KeePass format after 6.

    Between the layers nothing is weaker than today. From layer a until layer d's forms, a standard window's
    permissions come from today's two switches and from nothing else: Ask is on in a window of an app whose read
    is on today, unless Alt+F1 turned it off in that window, and off in every other until Alt+F1 turns it on, so
    that no setting of his is lost by the move; Read is the app's read; what the app's control allows is asked
    exactly where today's gate asks (SR-7); nothing is approved ahead; and no program changes a switch or a
    setting or answers a program's question. `axkit_apps`, `axkit_open` and `axkit_draft_report` are judged as
    today (SR-6, SR-44, SR-105, SR-122). Until the handshake is built and tested, every asker but his hands is a
    program and the list of exceptions is empty; until the lock of a workflow is built as well, no workflow acts
    in a window its run did not start, as today (R4). No build between two layers lets a program do what the build
    before it refused or asked, but where a decision of his says so by name. Every rule of the record keeps its
    text and its tests until the layer that builds what replaces it, and the window scripts of `tests/scripts/mcp`
    pass unchanged at the close of layer a. No build sets a permission the window's title cannot say: the title's
    answer is settled before layer d's forms ship, and from layer a the Session menu shows Ask's state as a checked
    item, Programs may ask this window, so that it is heard without being changed (the axKit menu was planned
    for it; his answer of the night of 2026-12-25: Session is the window and its access). A protected app keeps the door of `mcp.md` MC-4.6 in its
    Session menu until the gate of layer a; with the gate that door closes for good, and axHelp's entry in
    `mcp.json` is passed over and taken out as a sensitive app's is (SR-1).
91. To be built before the gate ships, each held by its tests: a check that no asker reads a protected app or a
    secret (statements 66 and 76); the handshake, and a test that a request without its proof is judged as a
    program's; the change of the protected apps, made once and from the table of trust (axHelp and axAutomate in,
    axChatLocal out, axTemplate staying ordinary), in code, specifications, security rules, the table and its
    tests together. (The sentence in rule 11 and AX-11.12 stood here as owed: both carry it since 2026-12-25,
    by his yes on that file.)
    Conditions on rows, whatever the layer: a clearing stays as `mcp.md` MC-7.0's gate marks it until its undo is
    built; an outside program's change in an item window stays as MC-7.0 and MC-8 say until the inbox is built; a
    program's edit of a workflow and its Save of a `.workflow.json` stay refused or asked as today until the lock
    of statement 12 is built (S73).

    Each rule of these statements enters the security record in the layer that builds it, its heldBy named before
    its code. With layer a: Ask off refuses with no alert and the window is on no list; Alt+F1 turns Ask on and
    off, says the state and is withheld from every outside door; an asker comes from its door and its proof and
    from nothing a request carries; the rules of what no program does hold in every role; a secret is never read
    or written; no program composes in a field whose Enter sends; program state a call causes is not written; a
    protected app answers no program. With layer b: the alert as statements 53 to 56 say it; the grave alert's
    start on allow and its gesture, and that nothing else answers in it, to allow or to deny; the confirmations
    ask in every role (one test over the roles
    times the acts); "allow for this session" holds only for what the alert named, a send apart; the command that
    ends every answer. With layer d: the store refuses a scope the form does not offer and every stored value for
    a protected app; what statement 45 says of a program's change of a setting; what ends a session; the
    protected store and the kept command lines' rule. With layer b and layer c: the inbox's role and its window.
    With layer e: an encrypted database of an ordinary app is invisible to programs, and its window is closed
    whole while one is unlocked in it. With the standard inbox, in 7: its rules. With axAutomate's change: the statement of a workflow, its lock and its speech, and that a
    workflow not locked acts in no window its run did not start. One test class a
    group: AskTests, AskerDoorTests, HandshakeTests, NeverTests, AlertTests, GraveAlertTests, ConfirmationTests,
    PermissionStoreTests, ProtectedAppTests, ExceptionsTests.

Still open, and what each waits for from him:

- His answer, at layer b's sitting: the order of an ordinary alert's four answers after the deny it starts on, and
  the key of the command that ends every answer given for a session. For the grave alert, which starts on allow:
  which answers a grave alert that is not a confirmation offers (written meanwhile: allow once and deny, never
  allow for this session); which allow it starts on, should it ever offer two; at what scope Ask is turned on when
  he allows a request for it (written meanwhile: that window's session); whether Shift+Escape there counts as a deny
  once, with SR-13's minute in which the window asks nothing again; and whether a locked workflow's run stops
  where he denies or leaves a grave alert it raised.
- His ear, at layer b's bench: the charging sound of the grave alert, and whether its gesture (Shift held and two
  Enters, or four Enters) is right in the hand. Two details of R2 wait for the same bench: whether Escape pressed
  twice closes a grave alert as well as Shift+Escape (assumed yes, by SPEC AX-6.4's rule for leaving a list that
  arrived), and what a plain Enter says there, where it answers nothing. The mark of the charge for the eye waits
  for later.
- His answer, before layer d's forms ship: how a window's title says its permissions, in place of today's "(axKit
  Tools: none)", "(axKit Tools: read)" and "(axKit Tools: read and control)" (bundle SPEC.md AX-9.6).
- His answer, at layer d's sitting: which values, beside the most secure default, an app's setting for what ends a
  session offers (statement 4); whether a permission may also be given for a limited time, beside the three scopes
  of statement 18; how today's read and control are read into the permissions, with nothing given that control
  does not give today; and the words of the first start's form that asks about Ask (statement 25).
- His ear, at layer d's bench: the words under each box that say its implications.
- His review of two designs that are the assistant's to write first, none built before it (the handshake's
  protocol he reviewed and decided on 2026-12-25: statement 10a): how a proved axHelp asks for a change of a
  permission, and how it and a locked workflow request that he turn Ask on (statements 23 and 45a); and the
  protected store and its unlock (statements 76a and 79), before layer d builds it. Two designs left what is
  owed on the evening of 2026-12-25: the signed lock of a workflow, since nothing is signed (statement 12), and
  the consent between axPass, axClip and axHelp, since the password typed in axHelp is that consent (statement
  76a). Points for the two that stay: the store's says whether he can put a workflow into axAutomate's database
  before its first run, since a workflow that is not locked does not run with a
  step in his windows (statement 13); what of a stored workflow's scripts and data rests in the database with
  it (statement 12) and what a window does about a grant while axHome's database is locked (statement
  79) stood here, and he answered both on the night of 2026-12-25; and the request's says whether a lasting widening a locked workflow
  requests is one grave alert, the first confirmation (the proposal), or that confirmation and a request's alert
  beside it. Two more points, from his answers of 2026-12-25, both answered later that day: the password that
  guards a locked workflow's or a proved axHelp's change of Start with Windows (N-20, AE-7, AE-8) is the one
  master password of all of axKit, axPass's own (statement 79), and the change is a secure request he answers
  himself with it (statement 48a), so what is left to design is the secure request;
  and a window opened at a request is closed by the closing token its proved opener was given, no identity
  claimed for any other program (statement 67, D31).
- His ear, with layer d's design of the store: the words of a database's row and of its password prompt, and
  which timed choices an unlock offers (statement 76a). What ends an unlock's session and whether "allow once"
  stands beside "for the session" stood here: he answered both on the night of 2026-12-25, every unlock has a
  type, and at the store's sitting of that night he gave the word for a window with an unlocked database, in
  use, and the names of the database commands ("The sittings before layer a, held 2026-12-25").
- His ear, when layer a's tables are written: the sound of a list gone out of date, a new kind of event (root
  rule 13).
- His answer, at layer c's sitting: axHome's global key.
- His word on each named exclusion of a box (statement 17), as the table of capabilities is sorted again and names
  them.
- The route by which a program fills a secret field where nothing is lost, and any further row of exceptions for
  axHelp or a workflow, each at his word.
- The design of the two inboxes, the standard one and the secure request one, at one sitting (statement 74a):
  moved out of 6 with them on 2026-12-25, so it waits for 7; the design of the inbox's window of the main app,
  axHome, he answered on 2026-12-25.

### The API's reach, his answers of 2026-12-25

The proposal of one API of commands under every door (phase 2's lock 1 and "The API's doors" of layer a, above;
the item "one API of commands under every door") put eight decisions to him on 2026-12-23. The first, whether a
program may move his caret, his row or his focus, he answered that day, and it became the permission Move my focus
(the permissions, statements 31 and 35). The others he answered on 2026-12-25, with a word on the Options menu.
None is built; each is built with the layer that holds its part, and the API's contract keeps them in
`app-kit.md` AK-2.7.

- **Question 2, an answer given beforehand to a command's own question** (the confirmation a Delete asks, a name
  a command asks for). Only a proved axHelp and a workflow he signed, a locked workflow of axAutomate, may give
  one, and only over the trusted path: the handshake of statement 10a, and for a workflow its lock as well
  (statement 12). No plain script does, and no AI (his words: "axhelp and axautomate with signed workflow only.
  and this is that same trusted path policy that needs to get hardened and then we start enforcing this path for
  anything like this"). The trusted path is the one policy for every exception of this kind: it is hardened
  first, and then every such exception goes by it and by no second way. It turns back the proposal, by which a
  script of his own would have answered beforehand. Since his answers of that evening nothing is signed: the
  workflow he meant is a locked one, which rests in axAutomate's encrypted database (statement 12). The assistant's reading, his to refuse: this concerns the
  question a command itself raises, and what arrives by itself (an alert, a grave alert and so each
  confirmation, a consent, a program's question) stays as statements 50, 57 to 65 say. His answer of the night
  of 2026-12-25, on the command row's fields: a question of the kind secret may be answered beforehand too, by
  a stored workflow, from the encrypted store it reads ("The designs owed before layer a", the third design,
  with the assistant's note on what that reaches in 6).
- **Question 3, a workflow acting in the windows he has open.** Settled by his answers of the security and the
  readings sittings of 2026-12-24 (statement 13; R4: "Unlocked acts in none"): a locked workflow acts in his
  windows, a workflow that is not locked in none.
- **Question 4, reading a setting.** A program may read a setting's value by the setting's name, the settings of
  consent and of access excepted, which no program reads; changing a setting stays withheld from every program
  (statement 28; until the settings store, statement 45). Which settings are of consent and of access is to be
  named row by row in the table of capabilities, when it is sorted again.
- **Question 5, three commands closed only by the menu they stand in.** Say the status, Filter and Clear the
  filter open to programs under Read. Statement 35 counts a filter with what moves him; for these two commands
  this later answer stands, and the table of capabilities, where Say the status still stands under its undecided
  question U-2, takes it when it is sorted again. With the same answer he gave layer a its governing principle,
  commands first and the menus inherit (above).
- **Question 6, a count and a sum.** No functions now ("functions eventually, not until things are mature enough
  ... not a priority"): the count and the sum he had asked for are not built either, and the query language
  stays without functions. What he asked for in their place is a line under "Far future, not to build yet",
  "Functions bundled from what is built".
- **Question 7, whose command a sentence typed to local help is.** Finer than the two kinds proposed (his own
  when fixed rules resolved it, an AI's when a model chose it): every command local help produces is tagged with
  what produced it, the path, and with the consent it carries (his words: "go even more granular with the tagging
  and consent indication of what happened to produce the command and we will handle them with a router for each
  path"); his event answers of the same day made each path a row of the one router's table (`events.md` EV-12.18),
  with the steps and consents of EV-11.11 (`local-help.md` LH-6.3).
- **Question 8, an app's stored data read with no window of that app open.** Settled by his answer to the data
  audit's eighth question, of the same day: only through a window, which is the unit at which a boundary is
  enforced.
- **The Options menu** stays closed to programs, whole, until the settings store of layer d.

### The decisions of 2026-12-25

What the maintainer decided that day beside the permissions' statements above, each decided and not built. Where
an older line of this page or of a specification says otherwise, these stand. What is marked as the assistant's
plan or reading is his to change.

- **Two kinds of app, one protected store, one rule for the kept command lines, two inboxes.** The permissions,
  statements 75, 79, 48a and 74a; the one list of the protected apps is the table of trust
  (`docs/axKit/trust.json`). One thing of the store from his later answers of the day: agreements and
  permission grants rest in it, so the Permissions form is built after it in layer d (decided,
  not built; layer d, above).
- **The database is the one unit of stored data** (his answers of the evening, on the analysis of axPass's model
  that he asked for; they stand over the day's earlier writing; statements 12, 48a, 75, 76a and 79; the table
  of trust, "Stored data"). In short:
  1. A database is encrypted or not; an encrypted one is locked or unlocked. No folder, no item and no third
     state: finer control is another database. The three states of an item (plain, locked, private) are
     dropped, and "protected" names the kind of app only. A password field type inside a database stays.
  2. While an encrypted database is unlocked, axHelp and axAutomate may read it, each only after his password
     typed in that program, for that session (since that night: for as long as the unlock's type says, the
     bullet below). Only his hands change it, in its own app's window. Nothing else
     reaches it, ever. A password field stays hidden from axHelp's text. The password is asked only after his
     own key in the app he is in, never at an app's start.
  3. Stored workflows rest in axAutomate's encrypted database and run unasked after one unlock a session (since
     that night: for as long as the unlock's type says, statement 12). The
     signed lock and its public key are dropped. A plain JSON workflow runs as decided before. The yes of each
     kept command line rests in an encrypted database of axHome, the main app, which an ordinary window asks
     over the proved connection: unlocked, the line starts with no question; locked, the window asks him for
     that one start.
  4. An ordinary app may keep encrypted databases too: axTask's sealed lists and axChat's local conversations.
     Programs have the full API on the plain ones; an encrypted one is invisible to them; a window with one
     unlocked in it is closed to programs whole. Built in layer e. Two kinds of app stay.
  5. Dropped: the consent per pair of protected apps, per-item marks, the middle state. Moved after 6: the query
     language of axPass.
  Kept by the analysis and not asked as questions, so the assistant's reading until his ear settles them: axPass
  stays an app of its own on the item window, and no part of axFile, where an encrypted database is one file
  and Enter on it opens axPass; and the words he hears.
- **The scope of 6** (his answers of the evening on the pass he asked for): the fold of axTemplate into axPass
  stays inside 6, after phase 4, and one list of what left 6 for 7, "Moved out of 6 on 2026-12-25", above.
- **Four questions that stood under "Still open", each answered yes**: every protected app's window is left out
  of pictures of the screen, axHelp's and axAutomate's included (statement 75); axTemplate's windows out of
  pictures and the retiring of the reading D30 take effect only at the fold into axPass (statement 75); a
  change of Start with Windows by a locked workflow or a proved axHelp is a secure request he answers himself
  with the master password (statement 48a); and the root notes: rule 11 and SPEC AX-11.12 carry the caution's
  sentence and the grave alert's start on allow since that day (statements 80 and 56a).
- **Insert template leaves the other apps' menus in layer a** (his yes, though axTemplate stays ordinary until
  the merge; layer a, above).
- **One axChat** (his words: "having a unified chat framework would be much better than trying to manage two
  similar apps"; his answer on the analysis he asked for: "One axChat, merge at layer e"). axChatLocal and
  axChatCloud become one app, axChat. Claude Code is one kind of connection beside a local server. A conversation
  never moves between a local and a cloud connection: going to a connection of the other kind starts an empty
  conversation, and a kept local conversation opens on a local connection alone. The two backends are two pure
  projects that never reference each other, held by the layout's test, so that the compiler keeps what the two
  apps keep apart today; the local backend alone holds an HTTP client, and root rule 8 keeps its count and its
  terms. Each layer of phase 3 writes its table once for axChat (one menu table and one key table in layer a, the
  model's base and one reply speech in layer b, the verb and the former verbs in layer c, one settings table in
  layer d), and the two windows merge in layer e, the folders and scripts renamed once. Design now; no merge by
  patch before the framework. It takes back "Two apps, two pathways" (`road-to-6.md`, section 4, decision 2 of
  the afternoon) for the apps and keeps it for the pathways. Neither kind of connection is trusted (statement
  48a). The code of today is two apps, and their specifications say so.
- **axPreview becomes axReader** (his decision; asked again in the review of the architecture, and answered as
  recorded: rename now, alone, with the folder moves before layer a; PDF included; the extraction after layer
  e's Markdown view; and his later answer of the same day, which moves the extraction: it is the first work of
  7, its specification written during 6, the rename staying before layer a). It
  is renamed now, as a rename and nothing else, after the folder moves of step 3a and before the baseline is
  recorded: its code folders, its row of `Dispatch.Apps`, its documents, scripts and test files, with its settings
  file still read under the old name. What it becomes is a text extraction tool: what a file holds, given as
  structured Markdown. Pulling text from a PDF is part of it, which changes "Not planned: a PDF reader" under
  "Later apps". The extraction is not of 6: it is the first work of 7, drawn once on layer e's finished Markdown
  view, and its specification is written during 6; how text is pulled from a PDF with no package (the stack's rule) is its design's first
  question. Until the rename is made, every document and the code say axPreview.
- **axTemplate folds into axPass, which keeps its name** (his words: "it is about passing data"). One app of
  databases: a database for each schema, as axTask has lists; a KeePass database one kind among them; each
  database opted in to the insert and replace keys by his hands, off at first; the template keys shared. It is
  built once, after phase 4 and inside 6, before the KeePass format and without it (his answer of
  2026-12-25 on the sequencing: the fold before KeePass, and KeePass handling with its sizing after 6, "push
  keepass into the after 6 category of things to consider then"), and its design comes first. Until
  then axTemplate is an ordinary app of its own and its templates are plain files (statement 75). After the
  fold, by the model of the same evening (statement 79): a database of templates that is not encrypted works
  from sign-in with no password, his everyday texts, and an encrypted one he opted in gives no rows until it
  is unlocked. One correction
  to the analysis the design starts from: that paper took KeePassXC's tool as the lasting engine of a KeePass
  database, and by statement 79 axKit's own handling of the format takes that program's place, after 6; until
  then a KeePass database stays on KeePassXC's tool inside the one app (the assistant's reading), and
  its rule that nothing of axKit's goes into a `.kdbx` file stays, as a rule of the format. Its other questions he
  answered on the night of 2026-12-25, yes to all three: Replace at once never pastes a field of the type
  password; a password goes in only by a key of its own, and only into a field that says it is a password
  field; and each database has two opt-ins, one for the search key and one for Replace at once, both off at
  first. Where his earlier answer said that a secret named in a template is filled in at his own Enter: the
  password goes in by its own key only, and Enter pastes the rest.
- **The route to an outside engine moves after 6** (his answer to the review of the architecture). The bus, the
  router, axKit's own handler and the sorting of every place stay in 6: layer b's first step and layer d's close,
  above.
- **Who closes a window opened at a request**: the permissions, statement 67.
- **The log of axKit Tools**: `mcp-audit.log` takes the same rule as the other logs and stays a plain file (his
  answer as it was noted that day: "the same log rule, plain"): it names a caller, a file, a folder or a program
  by kind and length, the full names under the detailed log (AX-5). Not built.
- **The shared code**: the folder of the hotkey window is HotkeyWindows (his last answer of the day, which takes
  back Launcher; the type `HotkeyForm` keeps its name), and both shared projects take their folders
  as namespaces ("The shared code is moved with the layers", above).
- **The night's sittings and the six designs** (his answers of the night of 2026-12-25): the main app is
  axHome, with five regions; one editor at a time, a change under his unsaved edit refused as "held by his
  edit"; a window with an unlocked database is in use; a New database opens a form that asks its place, and an
  encrypted database is one sealed file; Session is the window and its access, the contents commands go into
  Actions, and no menu is added; the place picker takes the place of Windows' pickers; the six designs
  are answered; every unlock has a type; and what stood as proposed in the table of trust (the unlock, the
  fold's three rules, how a secure request is answered, axMCP's two additions, where the grants rest, how a
  workflow is trusted) is decided. In full below, "The designs owed before layer a" and "The sittings
  before layer a, held 2026-12-25".

### The designs owed before layer a

Six designs, from the review of the architecture of 2026-12-25 (which found the order of the layers right, and
six designs that sit in a later layer or in none and shape what layer a builds first). The assistant wrote a
draft of each for his review, a private working paper, and on the night of 2026-12-25 he went through its
questions one by one. Each design is decided below with his answers, and not built: each becomes a table of
layer a before that layer's first build line, and none is code. The one question he left open that night, the
test run as an asker, he answered on the analysis he asked for. What a draft proposed and he was not asked stays the assistant's plan, his to change. A seat, below,
is a row and a member of a closed list that exist from layer a, marked not built, which no code serves; a test
reads the sources and fails if one does.

1. **The origin of a call.** One record in Core with one table, made once where a call enters and never
   changed: the door the call came through, the role its proof gave, the path that produced it and the consent
   it carries. The asker is no field of it: it is worked out from the door and the role, so that nothing a
   request carries can state it. Who asks is written today in five places (the gate's askers, the handshake's
   roles, the events' path and consent, the askers of the table of capabilities, the proved askers of the
   table of trust); each takes its list from this record, and the doors of the API's contract with them.
   - *His answer: a consent of its own kind for the password.* A read by axHelp or axAutomate after his
     password typed in that program carries a consent named for the password, and not the consent of a
     session, so that the log tells the two apart (against the recommendation, which added no value to the
     list; statement 76a).
   - *His answer: the test door.* The draft asked whether a test run is an asker of its own, which exists
     only in a window the runner started; today the gate treats a script's step as his hands. He asked for an
     analysis first (his words: "is this only during the development workflow? ... we can keep tests working
     exactly as we want them to work during development which is to be able to be completely like the real
     thing, but we do not want this mechanism to be exploited after deployment. can we do something to only
     allow these workflows to run on the development machine without somehow allowing the same thing in
     deployed versions?") and answered it the same night, yes to all three of its points. The test run that
     is counted as his hands exists only in a Test build, decided when the program is compiled. The tests and
     the window scripts move to that build, and three checks prove that the shipped Release has none of it.
     And the shipped window itself refuses the automation channel in a protected window, and in a run whose
     settings folder is not a run's own. The channel itself ships, for axAutomate's runs. It is an item of its
     own, before layer a's build.
2. **The outcomes of a call.** A closed list, with the request's id: it ran; it was refused, with one of a
   closed list of reasons; it asks him and waits; it is held by his edit; it ended, with why; and two seats
   that 7.0 fills, it waits in the standard inbox and it waits as a secure request. Every door's answer is
   written from it once, so that the alert, the inboxes and the one-editor rule each add no new answer later.
   The request's id is the window's id and a count; it stands in the log of axKit Tools, in the alert's record
   and in the answer, and is no secret and no permission.
   - *His answer: no timer.* A request that waits ends by his answer, by his command that ends every answer,
     by the session's end or by the asker leaving (statement 56).
   - *His answer: in 6, a grave alert for a kept command line.* A program's change of a kept command line
     raises a grave alert that he answers on the spot ("Ask me each time"), against the recommendation that it
     be refused as his hands' alone; the seat of the secure request fills in 7.0 (statement 48a).
   - *His answer: the id is not spoken, and every request has a details page.* The id is not said in the
     quick review. The details page is a full-page form with all of a request's details, the id among them,
     in a Markdown pane, and a button for every action, reporting included (layer b).
   - "Queued behind his own edit", as this entry read before, is "held by his edit" since the sitting on one
     editor: refused at once and tried again after his save, never queued (below).
3. **The command row's fields**, beside those the refactor plan names: an id, `<table>.<name>`, whose first
   part names the row's table from a closed list and is never promised to be the app's name, and which is
   never used again once released; for a row that is a choice, the setting's name as the settings store will
   know it; the question a command itself raises, by its kind (confirm, name, path, choice, secret); and a
   seat for the origin, the window binding each id to one function that takes the call's context.
   - *His answer: the tables are named for what the apps become*: reader, chat, template (until the fold into
     axPass) and home, where the commands of no app go.
   - *His answer: a setting's name is plain words* in the form of a command's id (bundle.font-size), what he
     says and types to axHelp, and not the code's name.
   - *His answer: a secret question may be answered beforehand by a stored workflow*, from the encrypted
     store it reads (against the recommendation that nobody answer one beforehand). The assistant's note,
     his to change: in 6 only from what axAutomate may read under his answer of that evening, an unlocked
     database after his password typed in axAutomate (statement 76a); the query language by which it would
     ask axPass for a value moved out of 6 (above); how the two meet is a point of layer d's design.
4. **The protected door, with the four roles.** A protected app's window keeps its pipe and serves it for a
   proved role alone, each role with a closed list of what it may ask. Every other connection is answered
   nothing: the window reads at most one line, sends no byte, closes, and writes one log line by kind, the
   same in every state, so that nothing tells locked from unlocked or empty from full. Decided as rows of the
   table of trust and of the handshake's table, so that the door is not built as "no pipe at all" in layer a
   and built again in layers b and e. At layer a every list is empty in code, the door is tested with the
   tests' own console programs, and its tests are born with the seat for the second key. The way a program
   hands in a secure request is a seat, not built until 7.0.
   - *His answer: a fourth proved role, an axKit window*, with one question on its list: is this exact kept
     command line approved, yes or no, asked of axHome, whose encrypted database holds the approvals
     (statements 10a and 48a; the table of trust, RA-11).
   - *His answer: the readers open the sealed file themselves.* axHelp and axAutomate each open a sealed
     database read-only, with the password typed in that program; no other window is needed, and the door
     carries no content (statement 76a).
   - *The inbox of alerts stays in 6*: settled earlier by the list of what moved out of 6, and confirmed by
     his regions of axHome (below).
5. **The table of trust's columns**: for each app its kind in one field, where its content rests, from which
   layer it is sealed, from which layer its window is closed to programs, whether it takes secure requests,
   and whether its window is left out of pictures. The columns are written into `trust.json` with layer a's
   tables (the assistant's plan); his two answers are there now.
   - *His answer: protected exactly when the data class is secret*, one fact: axHelp, axAutomate and axHome
     get the class secret in the change that makes axChatLocal ordinary, and a test holds the two as one set
     (statements 75 and 91).
   - *His answer: the sentence says what is not sealed yet.* Until its content is sealed a protected
     window's sentence says so: "axAutomate is protected: closed to programs. Its workflows are not encrypted
     yet." (statement 76).
6. **The main app's id.** Answered by the sitting on the main app: it is axHome, verb `home`; a bare
   `AxKit.exe` opens it from layer c; it has five regions and opens where he left it (below). Its id enters
   the table of capabilities once, when it is an app of the bundle.

Measured beside them, not designed (the same review): the three paths by which an app starts, timed and with
their foreground checked, in the Store's copy too, and one small table of the kinds of axKit's processes with
whether each holds the run key. The sizing of what .NET gives for the KeePass format stood here, to place the
work after phase 4: that work is placed (his answers of 2026-12-25: the fold inside 6, KeePass after 6), and the
sizing moved after 6 with it.

### The sittings before layer a, held 2026-12-25

Beside the six designs, five sittings with him stood before layer a: the main app, data that changes under his
fingers (one editor at a time), the protected store and its unlock, axChat, and Insert template. His answer of
2026-12-25: the sittings may be held while the folders of step 3a move, and layer a's build waits for both, the
sittings and the moves. All five are held. Two were settled during the day: Insert template leaves the other
apps' menus in layer a (his yes; layer a, above), and the two chats become one axChat, merged at layer e ("The
decisions of 2026-12-25", above). The other three he held on the night of 2026-12-25, each question a form with
the recommendation first; what he decided is below, each decided and not built. Where an older line of this
page or of a specification says otherwise, these stand. What is marked as the assistant's reading is his to
change.

**axHome, the main app.**

1. *Its name is axHome*, heard and typed, like every other app (his words: "axHome which should launch by the
   full name including axHome so it is consistent with other apps"). It takes back the name axKit in speech,
   which the draft proposed. Its verb is `home`; its code is `src\AxHome` and its documents `docs\axHome`, when
   it is built. `src\AxKit` stays the program file, and "axKit:" in the changelog stays the bundle.
2. *A bare `AxKit.exe` opens it*, and so do the Store's first Start entry and the bare word axkit in a console,
   from layer c, where its window is built. axChatCloud keeps its own verb and its own entry. Until then SPEC
   B-8 stands as built.
3. *Five regions, reached by Tab* (his word): the priority inbox, which is the inbox of the alerts that wait
   for him in any window; the standard inbox; the one-page forms; the apps; the access layers. 6 builds four:
   the standard inbox's region is added with that inbox, in 7.0. It is his design, in place of the sibling
   views that were asked: "a simple home screen that has a list of things and choosing one opens a one page
   app for the view ... each subapp is a single form that uses the standard form mechanism ... all
   functionality should be merged into one page forms using whatever grouping makes sense. if this does not
   work then we can revisit." The forms are Settings, Permissions, Background apps and Data, grouped as makes
   sense, each one page on the standard form mechanism. He first named three panes (the apps, the access
   layers, the forms, the inbox of alerts one of the forms); the five regions are his later word and stand.
   The apps as rows that Enter starts, which waited for 7, are the apps region: his newest word.
4. *It opens where he left it*, the region and the row.
5. *Its global key is decided at layer c's sitting*, from the table of SPEC AX-8.11.
6. *Options, All of axKit becomes one item* that opens axHome on its settings forms, once those exist (layer
   d).
7. It stays what was decided before: a protected app, closed to every program and left out of pictures of the
   screen, which the background process starts and never holds (statements 74a and 75). The assistant's
   reading, his to change: the apps and the access layers regions are built with the window in layer c, and
   the forms with layer d, as the views were to be.

**One editor at a time**, for data that changes under his fingers. His direction stood: one actor changes a
thing at a time, through the window that holds it.

1. *The unit is what one Save writes*: one item of a list, one open file, one setting.
2. *A thing is held while it has unsaved changes*: from his first change until he saves or discards, with no
   timer.
3. *A proved axHelp and a stored workflow wait too.* They write plain data past any inbox (statement 74), and
   still never write under an unsaved edit of his.
4. *"Wait" means refused, with a retry* (his plan: "we simply refuse and keep a record of failed attempts for
   the user to review after ... only things that can no longer be done get flagged for resolution like
   conflict merging in git ... later we could consider something more sophisticated"). In 6 a change to a
   thing he holds with unsaved edits is refused at once with the outcome "held by his edit", so that the
   program may try again after his save, and the refusal is logged. Nothing is queued, and no merge in git's
   manner is planned. In 7.0 the refusals become rows of the standard inbox, allowed or denied one by one, the
   real conflicts flagged.
5. *A list gone out of date stays still and says so* with one short sound; F5 updates it and keeps his row.
   The sound is a new kind of event, owed: its kind enters `EventKind` and `families.json` together with
   layer a's tables (root rule 13), its sound is chosen by his ear, and until then the enumeration does not
   hold it.
6. *Two axKit windows on the same thing: the second is read-only.* It says that the thing is open in another
   window and offers to go there (against the recommendation that Save ask, as today; layer e).

**The databases: their words, commands, place and shape.** The sitting on the protected store, which started
from his answers of the evening (statements 76a and 79).

1. *The word is "in use".* A window with an unlocked encrypted database is in use, until he locks it: not
   "protected", which names a kind of app, and not "open" or "closed to programs", which were recommended. He
   hears: "Bank unlocked. Window in use: programs are refused until you lock it." Programs are not told: a
   window in use gives exactly the refusal of Ask off, with no reason, and the record of spoken lines that
   programs can read keeps none of it. The code holds one status value; the words come from a table,
   localized later (statement 75).
2. *The database commands* have the same names in every app, each app saying its own noun: New, Add from
   elsewhere, Remove from the list, Encrypt, Remove encryption, Lock, Export a copy. They stand in Actions,
   in a submenu where an app needs one (the menus, below). Their rows are written in layer a, marked not
   built.
3. *A New database asks its place every time*, in a form like a new chat's (his words: "ask every time and we
   can use a form like we do for new chats. so every app that creates a new thing that has any properties
   that can be set should open a form"). The general rule is his: every New of a thing with properties opens
   a form. A database anywhere is in the app's list by its place; one that is not found is said as missing
   and is never removed by itself. The assistant's reading, his to change: the form offers the app's own
   folder under Documents\axKit first.
4. *The shape.* A plain database is a folder of JSON files. An encrypted one is one sealed file: the folder
   zipped and sealed with AES-GCM from .NET, which opens anywhere with the master password alone. He asked to
   have Cryptomator weighed first; its vault is sized after 6, beside KeePass ("Moved out of 6 on 2026-12-25",
   above).

5. *Every unlock has a type*, his words later that night: for this operation, for the session, or one of a few
   timed choices; he picks the type and then types the password (statement 76a).
6. *A new list of axTask starts plain or encrypted by a setting of axTask*, and the New list form shows the
   choice. The assistant's reading of the default, his to change: plain.

What stays for his ear: the words of a database's row and of its password prompt, with layer d's design.

**The menus**, which the sitting on the databases opened (his words: "every app window needs a session that
controls the window and access. then things that are about the contents of the app in that session should have
their own menu added to all apps"). A proposal was drafted for a menu of its own, named Data and then File. His
final word: no new menu.

1. *Session is the window and its access.* It keeps what it has for the window, the session and the access,
   and gains three items in every window: Say the status (F9, from the Window menu), Programs may ask this
   window (Alt+F1, a checked item), and Permissions for this session, with layer d.
2. *The contents commands go into Actions* (his words: "actions is not the same across apps so you can add a
   few submenus in there to keep it from getting too deep"): new, open, save, export, refresh, the database
   commands and the clears, in a few submenus for each app where needed.
3. *No File menu and no Data menu.* axFile's Alt+D stays as it is.

It is written as layer a's command rows; until that layer builds the menus, the command inventory and every
window's menus stay as they are.

**The place picker** (his idea and his yes, at the same sitting). axFile's address field and folder list become
one shared component of `AxKit.Forms`. In every New form it is a field with axFile's address keys and a button
that expands it, in the same window, into the address and the item list, filtered by kind; and it stands in
every Open and Save as. It takes the place of Windows' folder and file pickers in every window, so the
exception of root rule 2 narrows to the font picker and the shell's own dialogs, at his word when it is built.
Layer b.

**axCalc, his thought of the same night**, not decided: "axcalc history would be like the list of conversations
inside a chat client ... maybe calculator is something worth investigating as potentially having a history and
a concept of types of calculators or some other grouping similar to the chat clients in axchat". An
investigation after 6 (the assistant's placing, his to move).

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
  to a spatial sound engine another developer builds. It waits for the one framework by which events leave the
  program; a sending off the computer is a network contact of root rule 8, off until he turns it on. Farther
  still, and only once the sound is mature: the same events drive what is seen (the screen flashed in a colour for
  very low vision, a visual world made in a game engine). So an event sent out says what happened, never which
  sound to play, and each receiver makes of it what it will. Nothing is designed yet. Item: "axKit: background music that changes while something waits for him".
- **Parameter-generated soundscapes** (the maintainer's idea of 2026-12-29, for the sound design of 7): parameters of
  the interface generate a naturalistic soundscape the user stands inside (his example: each window a tree, its
  processes and updates the birds singing in it, a closed window the flock flying off), and the command palette's
  choices become choices made in that place, with real results on axKit and the desktop; adapted to each person's
  sensory needs and preferred environment; before or after the spatial audio engine above. The public page,
  [Framing computational workflows as mindful, participatory, interactive, immersive storytelling](../why/soundscapes.md),
  was published at once at his word; the design and implementation notes are `docs/axKit/soundscapes.md`, taken up
  when the sound design begins. Nothing is built before then; every sound is a kind of the closed event list and is
  chosen by his ear. Item: "axKit: parameter-generated soundscapes, the interface as a natural place to stand in".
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
  windows that are open (the audit of the settings model, `road-to-6.md` section 4). **Decided on 2026-12-25, not
  built** (the permissions, statement 74a): it is built in phase 3, view by view, and no longer after 6. One
  global key opens it; its main view is the inbox of every request that waits; its menus open full-window views
  for the permissions, the settings and all system-wide management; a command that fits no app is its command;
  and it is a protected app, closed to every program and left out of pictures of the screen. The inbox's window
  comes in layer c, after the run key, and the views of permissions, settings and data with layer d; its id,
  its verb and what `AxKit.exe` with no argument starts were a design owed before layer a ("The designs owed
  before layer a"). The apps as rows where Enter starts one waited for 7. **Decided on the night of
  2026-12-25, not built** ("The sittings before layer a, held 2026-12-25"): the app is named axHome, heard and
  typed, with the verb `home`; a bare `AxKit.exe` opens it from layer c; it has five regions reached by Tab,
  the priority inbox, the standard inbox (from 7.0), the one-page forms, the apps and the access layers, in
  place of a main view with full-window views behind its menus; the apps as rows are its apps region, in 6;
  and it opens where he left it. **Asked on
  2026-12-03**: "the main axkit app should have a simple way for users to choose which apps start automatically so a
  user can change our default decisions": one list of the background apps (axStart, axClip, axHelp, axTemplate, any
  later), each with Start with Windows on or off, in place of the switch in each app's own Options; it goes with
  the one background process of phase 3's layer c.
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
  window is the conversation window axChatCloud has, on one shared class. **Decided on 2026-12-25, not built**:
  axChatLocal and axChatCloud become one app, axChat, in which Claude Code is one kind of connection beside a
  local server and a conversation never moves between the two; the local pathway's promise becomes the promise
  of a kind of connection ("The decisions of 2026-12-25").
- **App names by the keyboard's ergonomics, one app a letter** (2026-12-25): a matter of 7, not of 6. The names
  decided on 2026-12-25 (axPass kept for the app axTemplate folds into, axReader, axChat) do not wait for it.
  Nothing is designed: the item "axKit: app names by the keyboard's ergonomics" holds his words.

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
- **The method as templates for others, after 6** (2026-12-25, "when we finish and get to the stable mature point"):
  a reflection on how the project could have reached its contracts sooner, by filling in every contract and table
  first (the key table, the sound table, the workflow contracts), and each of those components made a template
  someone else fills in for a project of their own, with the narrative of how they were found pointing to each. The
  timeline it starts from is an item: "a timeline of how the guiding principles were sequenced".
- **An audit trail, after 6** (2026-12-25, "at some point after 6 we should do a big push on adding logging that
  will serve as an audit trail"): a log of the decisions made and the actions taken, kept so they can be studied
  later, balancing the person's privacy and security against a record that shows who did what. An option; turning it
  off tells the user that, with no audit trail, they might be held responsible for actions taken by a malicious actor.
  Not designed; no item.
- **Functions bundled from what is built** (2026-12-25, "functions eventually, not until things are mature enough
  ... add a reflection to the far future to occasionally look through what we have built and decide if anything
  should be bundled into a function ... not a priority"): from time to time, a look through what is built, to
  decide whether anything should be bundled into a function for other things to use. Until then the query language
  has no functions, and the count and the sum of a read are not built ("The API's reach, his answers of
  2026-12-25", question 6). Not designed; no item of its own.
- **A mark of an answer's charge for the eye** (2026-12-24, "we will also want to add a pie next to each item or
  something visual down the road to help sighted people or others who are not able to hear the sound; but this
  will be figured out later since we are going with audio first"): beside an answer of an alert, a mark that shows
  the charge filling, the grave alert's above all (the permissions, statement 56a). Not designed; no item.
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
  the apps read it as the plain folder it is while the vault is unlocked. This was the way a password on a file could come
  without breaking the rule of `road-to-6.md` decision 8 (axKit does not encrypt its own data; a program built for it
  does, and axKit is the access layer); that rule was taken back on 2026-12-25 by the protected store (the
  permissions, statement 79), which seals what the protected apps keep, so this entry is now only about
  Cryptomator's vaults and the plain files of ordinary apps. It is a sensitive app as axPass is. To settle in its specification: whether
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
- **Not planned**: a full browser (a web view, B-10; AxWeb is a reader). A PDF reader stood here until
  2026-12-25 (Windows has no built-in way to pull text from a PDF; axPreview's picture renderer reads scanned
  pages through Windows' own OCR): by his decision of that day, pulling the text of a PDF into structured
  Markdown is part of axReader, the app axPreview becomes ("The decisions of 2026-12-25"), decided and not
  built, its extraction the first work of 7, on layer e's Markdown view.
