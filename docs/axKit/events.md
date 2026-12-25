# axKit: one event schema, and the boundary that holds it

The direction of axKit's events, the maintainer's decision of 2026-11-17 (section 9, point 1): axKit's own event
schema, and a boundary that lets every outside program raise only events of that schema, each program behind its own
compatibility layer. Section 10 says what is built and what is left for the later steps of section 7. Requirements
are numbered EV-n.m; decisions left to him are in section 9.

Sections 11 to 17 are the event bus behind the door and the route to another program. What the maintainer decided of
them, in his sitting of 2026-12-24, is section 9, points 8 to 19. The rest of those sections is the design proposed
around his decisions, which he has not decided: each requirement says which it is, and what is proposed is settled
at the sitting of layer b (the bus) or of layer d (the route) before it is built. **Nothing of them is built, and
axKit sends no event to any program today.** Until each part is built, what is built stands as section 10 says it.
Two decisions of the route are open (section 9, points 11 and 12): until both are made, nothing of a protected app
goes on a route and no route sends at all.

## 1. Summary

Everything that reaches the user in axKit is one of a short list of kinds of event: you landed somewhere, nothing was
found, a line arrived, Claude asks, the turn is done. Without the schema each window would decide by itself what such
a moment sounds like and says, and each access layer would read its outside program in its own way. The design:

- **One schema.** A closed list of kinds of event, axKit's own, with a few plain fields. The list is
  `docs/axKit/families.json`, and in code `AxKit.Core/Events/EventKind`.
- **Adapters.** Each outside program (Claude Code, a shell, Git, KeePassXC's tool, an MCP server) is behind one
  adapter: the only code that knows that program's words, and whose only output is events of the schema. This is
  rule 12 of the root `CLAUDE.md`, with its other half added.
- **One door.** A window never plays a sound or speaks for something that happened except by raising an event. One
  function turns a kind of event into its sound and its words, so the same kind sounds the same everywhere.
- **One bus behind the door** (decided 2026-12-24, not built). What a window raises becomes one record, the event,
  and one function gives it to a closed list of five subscribers written in code: the sounds, the speech queue, the
  speech record, the log of events and the route. Sections 11 to 17.
- **A boundary held by tests**, not by memory: where an outside program's words may stand, and where a sound may be
  played.

It is not a framework. An event is a record, the door is a method call on the UI thread, the bus is one function with
its subscribers written in its body, an adapter is a plain class.

## 2. Words

- **Event**: something that happened which the user may need to know of. It has a kind.
- **Kind**: one of the closed list of section 3. A new kind is added to the list on purpose, with its sound or none,
  never invented where it is raised.
- **Source**: who or what started it: the user's hands, the program underneath, an AI, axKit itself, Windows. The
  sources are the "actions" of `families.json`.
- **Adapter**: the code between one outside program and axKit. It reads the program by whatever way that program
  offers (a screen, a stream of lines, a file, exit codes) and raises events.
- **The door**: the one function a window raises an event through (`EventDoor.Raise`).
- **Presenter**: the table behind the door: for each kind, its sound, whether its words interrupt speech, and which
  switch turns its sound off.

The words of sections 11 to 17, which are not built:

- **The bus**: the one function behind the door that gives each event to every subscriber.
- **Subscriber**: one of the closed list of five places the bus gives an event to: the sounds, the speech queue, the
  speech record, the log of events, the route.
- **Utterance**: what the speech queue gives the screen reader at one moment: the words of one event or of several
  joined.
- **Route**: a connection, on this computer alone, on which axKit sends events to a program the user named.
- **The engine**: the program at the other end of a route. The first is a sound and speech engine
  (`docs/axKit/event-record.md`).

## 3. The schema

- EV-3.1 **An event is plain data**: its kind; its source; the words to say, already in axKit's wording, or none;
  and, for the few kinds that carry something to act on, that thing: the line of text for `line`, the question with
  its options for `program-asks`, the command for `ai-asks-to-run`. No field holds a word of an outside program's
  own protocol. Decided 2026-12-24, not built: every event carries its window, its asker, its time, its id and
  whether it is private or an AI's; the record proposed for it is section 11.
- EV-3.2 **The kinds are those of `docs/axKit/families.json`**, in its six classes: what came of your own command;
  something arrived; where the program stands; something asks you; work that goes on behind; the window itself. The
  list in code (`AxKit.Core/Events/EventKind`) and the list in the file are held to each other, both ways, by
  `EventKindTests`, as the sounds are (`EventSound`); `tools/families.ps1` fails on a kind raised that the file does
  not have.
- EV-3.3 **A kind has one meaning.** Where one kind sounds two ways (`nothing-found`: the buzz, the edge, or words
  alone; `no-command`: the bonk or the edge; `program-asks`: the trill or two notes), either the kind is split in two on purpose, each with its
  meaning, or it gets one sound. Which, is settled kind by kind with the maintainer's ear (section 9).
- EV-3.4 **Small enough to hold in the head.** The list is spoken in `families.md` in one sitting. A proposal to add
  a kind says which existing kind it is not.

## 4. Adapters

- EV-4.1 **One adapter per outside program, and it alone knows the program's words.** For Claude Code that is
  so for the texts (`ClaudeCodeTexts`, `ClaudeCodeTranscript`, `ClaudeCodeStream`), held by `ClaudeCodeTextsTests` and `ClaudeCodePlacesTests`. The same shape for the shell
  (`ShellTexts`), Git, KeePassXC's tool and MCP.
- EV-4.2 **An adapter's output is a model and nothing else.** It never plays a sound, never calls the window's
  `Announce`, never touches a control. The adapter fills a model the window reads, the conversation's lines and a
  few facts (working or not, what is asked, what waits, the work in the background): for Claude Code `StreamModel`
  on the shared `LineStore` (stream-mode.md SM-3); the window reads the model alone and raises what happens as kinds of event at the door. The kinds
  are what reaches the user; the model is what a source gives a window; a program's own words stay in its adapter.
  A third program of the kind (axChatLocal's HTTP protocols, `docs/axChatLocal/SPEC.md` CH-3.4) fills the same model.
- EV-4.3 **Two adapters for one program are allowed.** Two ways of reading one program raise the same kinds, and the
  window does not know which one feeds it. Claude Code has one: its non-interactive stream
  (`docs/axChatCloud/stream-mode.md`).
- EV-4.4 **What an adapter must work out stays inside it.** When a turn is open, when Done is due and which reply
  lines stand are the adapter's own logic; over Claude Code's stream a turn's end is one line.
- EV-4.5 **An adapter is tested from recordings of its program**, with no window: a recording in, the events out,
  compared with a kept list. The stream recordings and their replay (`StreamModelTests`) are this for Claude Code.

## 5. The door

- EV-5.1 **A window raises an event; it does not play a sound.** `Sounds` is called from one place, the door, and
  the compiler and a test fail on a call anywhere else (section 10).
- EV-5.2 **The door gives the kind its sound and its words by one table**, the presenter: the sound or none; whether
  the words interrupt; the switch that turns the sound off (chimes, ticks, the sound on headings, background work).
  A sound is added or changed in that table alone, and only when the maintainer has chosen it by ear, from candidates
  that follow its class's design (EV-5.7).
- EV-5.3 **The words stay what they are.** The door does not rewrite a sentence: each event carries its words, and
  every announcement is said as its place writes it. The door decides the sound.
- EV-5.4 **The rules that hold for every announcement hold at the door**: one notification on the main control,
  several joined into one within a moment, nothing on a plain arrow key (bundle rules 1, AX-7.3).
- EV-5.5 **The automated checks see events.** The automation channel records the kind beside the sound and the
  words, so a script can expect "the event edge" and not the sound's name alone; the workflow pages can then say
  what happens in a person's words. Built in part: the channel's `events` gives the kinds raised
  (`workflow-graph.md` WG-2.1); its record of what was said and played, which the scripts' expectations read, names
  no kind yet (section 10).
- EV-5.6 **What is not an event stays out**: a redraw, a list refilled with the place kept, a theme repainted. The
  kind `upkeep` names them so that their silence is a decision, and they are never raised.
- EV-5.7 **Each class of events has its sound design, as data.** In `families.json`: `soundDesign` holds the
  maintainer's rules of sound (what goes away falls and what comes rises; a refusal is its sound and then its
  words; the same kind sounds the same everywhere; an opening is a sound, not words) and the closed lists of words
  a sound's shape is said in; each class of events has its `design` (what it is to the ear, its voices, how long at
  most, and its directions, each naming its kinds); each sound has its `shape` (voice, direction, length, register),
  which `SoundShapeTests` works out from the samples where they are made of WaveTone's makers. The class "Something
  asks you" holds the attention requests as one system: every request that asks by itself, its own sound, the
  user's word before its name, and its kind at the door. No part is shared by the requests and no request's sound is
  made of two parts: the maintainer heard seven candidates for such a part on 2026-12-21 and kept the sounds as
  they are, "it is fine as is". In code they pass one place of the window base (`AxKitForm.RequestSound`,
  `RequestWord`; SPEC.md AX-6.4): a request's sound is raised by its own kind, and the word before it is raised as
  the same kind, never as words of no kind; `EventDoorTests` fails on such a sound or word raised anywhere else.
  `tools/sounds-page.ps1` writes `sounds.md` from it, each class's design before its sounds, and at its end the
  sounds that do not follow their design and the requests that do not follow their system: the list for the
  maintainer's ear, changed by nobody else. A sound he heard again and kept as it is carries `keptByEar` on its kind
  (the date and his words; the five of 2026-12-21, "All stay as they are") and is listed apart as kept; a sound that
  strays without it is listed as waiting, and a mark on a sound that follows its class fails the page. A new kind
  gets its sound so: its place in its class's design first (`EventKindTests` fails on a sound under
  no direction), then candidates that follow the design, played with their names through `tools\sound-try.ps1`, then
  the one his ear picks, built number for number with its shape.

## 6. Holding the boundary

Each line is a test over the sources, of the kind the repository has (`LayoutTests`, `SecondWindowTests`,
`ClaudeCodePlacesTests`):

- EV-6.1 A word of an outside program's protocol stands only in that program's adapter files.
- EV-6.2 `Sounds.` is called only by the door.
- EV-6.3 An adapter's files reference no window type and call no `Announce`.
- EV-6.4 Every kind of the enumeration is in `families.json` and the other way round; every kind is raised
  somewhere or is named as never raised.
- EV-6.5 A window's event for something an outside program did comes from that program's adapter, never from the
  window reading the program's text (rule 12's last sentence, made checkable).

## 7. The path, in seven steps, each small and each leaving every app working

1. **This document read and changed by the maintainer** (section 9, point 1).
2. **Sounds through the door** (built: section 10). The enumeration of kinds, the presenter's table, `Raise`, and
   every place that plays a sound raising its kind. Left of it: the ten inconsistencies noted on the earcon item, met one
   by one and settled by ear; the kinds with no sound stay silent until one is chosen.
3. **axChatCloud's adapter** (built): Claude Code's stream, over `ClaudeCodeStream`, filling `StreamModel`
   (`docs/axChatCloud/stream-mode.md`); it is the window's only source.
4. **The other access layers**, one at a time, when each is next worked on: the shell (axTerminal), Git, MCP
   servers, KeePassXC's tool. Not built.
5. **The bus inside the process** (sections 11 to 14; the bus decided on 2026-12-24, its detail proposed; not
   built): the record, the one function, the speech queue as a class of its own, the record of what was given. It
   is the first step of layer b of the framework (`docs/axKit/plan.md`, phase 3). Nothing a user hears changes, and
   nothing is sent to any program.
6. **A route out** (sections 15 and 16; the route decided on 2026-12-24, its detail proposed; not built), in
   parallel with the screen reader. It is built at the end of layer d, and only after both open decisions (section
   9, points 11 and 12) are made. Until then nothing is sent.
7. **A route as a separate channel** (EV-15.13, a proposal), settled at a sitting of its own and built only after
   the maintainer has heard step 6.

## 8. What this is not, and what it costs

- One bus with a closed list of subscribers, and nothing more (the maintainer's decision of 2026-12-24, which takes
  back "No message bus, no subscribers" of his decision of 2026-11-17; not built): the bus is one function on the
  window's thread, one a process, and its five subscribers are written in that function (EV-12.2). No subscriber
  adds itself, and no event crosses threads by itself: an adapter that reads on a background thread posts to the UI
  thread (rule 3), and the door is called there.
- No plug-ins and no interfaces with one implementation (SPEC B-10). An adapter is chosen by a setting in one place.
- Not a rewrite: the door is one table and the calls to it; nothing a user hears changes except where a choice of
  section 9 changes it on purpose.
- The cost is discipline: a new moment in any app needs its kind first. That is the point, and the tests of section
  6 are what make it hold when nobody remembers.

## 9. For the maintainer to decide

1. Whether this is the direction. **Yes** (the maintainer's decision, 2026-11-17), in the order of section 7: the
   sounds through the door first, then axChatCloud's adapter over Claude Code's stream
   (`docs/axChatCloud/stream-mode.md`).
2. The kinds' names, heard: `families.md` reads them in one sitting. A name he would not say is changed before it is
   code.
3. The ten sound choices on the earcon item: for each, one sound, two kinds, or as it is.
4. Whether an event that has only words and no sound still goes through the door from the first day (so that the
   checks see every event), or only sounds first. **Through the door from the first day** (the maintainer's
   decision, 2026-11-25; section 10).
5. Whether axKit keeps a log of events on the user's computer (kinds and times, no text), off unless switched on:
   it is what a later item needs (axHelp learning from the questions asked), and what shows where an app behaves
   oddly. **Yes** (the maintainer's decision, 2026-11-25): a switch, off until the user turns it on, nothing written
   while it is off, the log on the user's computer alone. It is in the section of all of axKit at the end of Options,
   where AX-9.1 puts every bundle-wide switch (section 10).
6. Whether each app's own sound quality is a column of the presenter's table. **Left for the earcon sitting** (the
   maintainer, 2026-11-25): no column until the maintainer has heard the qualities.
7. A turn that the program begins by itself. Claude Code starts a turn when work in the background finishes; with no
   word of why, the music, the reply and Done sound like axChatCloud restarting by itself. Claude Code's record names
   such a turn. **One short line, "Claude goes on by itself"** (the maintainer's decision, 2026-11-17): never
   interrupting, no sound, with a switch under Claude Code, Announcements (axChatCloud's SPEC.md FR-7.3b; the kind is
   `turn-self-started` in `families.json`). Whether its words and their moment are still owed his ear,
   `tools\owed.ps1` says.

The event bus and the route, his sitting of 2026-12-24: ten decided, two open (points 11 and 12). Nothing of them is
built. Sections 11 to 17 hold these points and, marked as proposed, the design around them, which is not his decision
until he has settled it.

8. Whether there is one bus. **Yes, one bus**: one function with a closed list of five subscribers written in code
   (the sounds, the speech queue, the speech record, the log of events, the route), one bus a process, on the
   window's thread; every event carries its window, its asker, its time, its id, and whether it is private or an
   AI's. It takes back "No message bus, no subscribers" of point 1's decision (section 8).
9. Which side of a route listens. **The engine listens**: axKit connects out to 127.0.0.1 on the port he names and
   opens no port.
10. What bounds a route. **A route's own list of apps**, apart from the permissions and against the recommendation,
    which was the window's own permissions. Each app on the list is added by his hands.
11. Protected apps on a route. **Open**, in his words: "let us come back to this since it is a very important
    question that we need to ensure is thoroughly considered. i will be using it as a screenreader, but it is true
    that i want to be very careful about data in these apps." Until it is decided, nothing of a protected app goes
    on a route: SPEC AX-11.25 stands as it is written, and a protected app (axPass, axClip, axHelp) cannot be put on
    a route's list. To weigh at that sitting: with a separate channel (point 14), the engine would then say nothing
    in those apps.
12. How axKit knows the real engine: the route's key. **Open**, for later ("when we have a bit more detail"). It is
    decided before the route is built, and no route sends until then.
13. How long a route stays on. **A setting, with the secure default**: a setting of the route, whose default ends
    the route at sign-out, to be turned on again after signing in; its other value is until he turns it off, and
    then the first window in front after a sign-in says once that the route is on.
14. The separate channel, with the first route or after. **After**: the first route is in parallel only, and NVDA
    says everything as today; the separate channel is specified with its list of what never leaves NVDA and is
    built once he has heard the route.
15. What a route sends. **Its own file says it**, in his words: "a route should have a config file that determines
    which data will be sent over it. i am almost thinking it should be something like a templated script that has
    named data for the variables that can get slotted into the string that will be sent." Each route has a file of
    its own in axKit's settings folder, a template whose named fields, the fields of the event's record, are slotted
    into the message; only the fields the template names leave. A new route's template sends kinds and sounds, no
    words. To design before the route is built: the template language, kept plain (named fields, no code) and
    checked against the record's fields, and the rule that private, protected and AI-marked fields obey their bounds
    whatever the template asks.
16. What the engine may send back. **Only its hello**: any other message ends the route.
17. When it is built. **The bus in layer b, the route at the end of layer d** (`docs/axKit/plan.md`, phase 3):
    nothing is sent until then.
18. Whether a window's speech record holds only what that window said. **Yes, its own words.**
19. Whether one command turns every route off. **Yes**: in every window, its key from the Alt+F family, given out at
    layer d's sitting; what a window's title says of a route is settled with the open question of how a title says
    its permissions (SPEC AX-11.29).

## 10. As built

### The words through the door, and the log of events

Section 9 points 4 and 5. The door changes nothing a user hears: the same words, in the same order, at the same
moment, with the same sounds; but for one switch of the user's, which the door alone asks: while Options, Say why a
command is refused is off (`AxKit.Core/Events/RefusalWords`; on by default, the maintainer's rule of 2026-12-21,
SPEC.md AX-7.3c), the words of the refused kind are noted and not said, and the refused sound plays alone. Each window reads the
switch for itself; the words are dropped only at the speaking: what the window said (the automation channel, axKit
Tools, `axkit_window_said`) still has them, marked "Not spoken: ".

- **Every word said goes through the door.** The window's `Announce(text, interrupt)` is
  `EventDoor.Say(EventKind.Said, window, text, interrupt)`; a place that knows its kind says
  `Announce(EventKind.<kind>, text, interrupt)`. The door notes the kind and hands the words to the window's own
  speaking (`AxKitForm.Speak`: joined within 300 ms, held until the window is in front, dropped while it is put
  away). `AnnounceBefore` ("Claude ran Word wrap") is `SayAhead(EventKind.AiRan, ...)`. A control that speaks on
  itself at once calls `EventDoor.SayOn(kind, control, ...)`. No word path plays a sound: a kind's sound is raised by
  its own `Raise`, at its place, so that order and timing are kept.
- **The kinds named at the base and in the shared controls**: `Refuse` (refused), `Failed`'s one line (failed),
  "Pasted" (done), a refused field of a notice and "Check the box first" (refused), a form's "title, form" and a
  notice's title said again over its field (said: the entry kinds are raised by the components alone,
  `ComponentsTests`, and these are only their words), the check box's and the form lists' new state
  and a check item's state from the palette (changed), `TranscriptView`'s own words (nothing-found, edge, changed,
  done, failed, landed, said). Every other announcement (about 540 places in the apps and in the shared flows) names
  none and is raised as **said**, until its place is given its kind.
- **Words from behind** (SPEC.md AX-7.3e, the maintainer's decisions of 2026-12-21): a hotkey window's failure says
  its words by `EventDoor.SayOrNotify(kind, window, words)`, after the kind's sound: said as above while the window
  is shown with the focus in it, else a Windows notification (`BackgroundNotice`, the notification area's balloon),
  which NVDA reads where it drops a notification of a program not in front; the record of what was said gets them
  after "Notified: " (`Announcer.Notified`). axTemplate's Replace at once, and since his ear on it (2026-12-21)
  axHelp's screenshot that could not be taken; since his decision of the same day, axHelp's refusal of a sensitive
  window (`SayOrNotify(kind, window, words, notified)`: the window in front says the refusal, the notification a fixed
  sentence that names no app, since Windows keeps it with its time), a conversation of axHelp's or axStart's Add a task that did not start, and AI help's working folder that
  could not be made (SPEC.md AX-7.3e).
- **The boundary**: `Announcer`, the one UI Automation notification, is internal and called by the door alone
  (`EventDoorTests`: no other file names it but the two channels that listen to `Raised`); the door's internal
  `Speak`, for words raised already and said later, is called only by `AxKitForm.Notices.cs` and `OverlayPanel.cs`.
- **The log of events** (`AxKit.Core/Events/EventLogger`): a switch of the bundle, Options, **Keep a log of
  events**, in `bundle.json` (`BundleSettings.KeepEventLog`), off by default. While it is on, every event at the door,
  by its sound (`Raise`, `Working` on, `BackgroundRunning`, `TurnDoneThroughMute`, `WindowOpened`) or its words, is one line of
  `%LOCALAPPDATA%\AxKit\logs\events.log`: the local time and the kind's id, never a word. One kind is noted once in
  one turn of the window's thread, so that a refusal's sound and its words are one line and a batch of arriving lines
  one. Nothing is noted or written while it is off. Past 1 MB the file becomes `events.old.log`, replacing the one
  before. The lines are written on a thread of the pool; each window reads the switch as it is made and at each
  activation when `bundle.json` changed, and again on that thread before every write, which drops what waits when
  the switch is off (`EventLogger.Flush`), so that a window that is open and not activated, or an app running in the
  background, stops writing when the log is turned off in another window. On this computer alone: a report does not
  carry it.

### Step 2, the sounds through the door

No place plays a sound; it names what happened, and each kind sounds as its place sounded before the door, at the
same moment, by the same switch.

- **The kinds in code** (EV-3.2): `AxKit.Core/Events/EventKind`, in the order and the six classes of
  `families.json`; a kind's id in the file is its name in small letters with hyphens (`EventPresenter.Id`). The sounds
  by name are `EventSound`, those of the file. `EventKindTests` holds both lists to the file, both ways. How many
  kinds and sounds there are, and how many kinds have a sound, is counted on `families.md`, which `tools/families.ps1`
  writes from the file; this page types no count.
- **The presenter's table** (EV-5.2): `EventPresenter.SoundsOf(kind)`: no sound for some kinds, one for most
  (question-read-again among them, reply-while-typing, axChatCloud's two bells of 2026-12-21 for a piece of Claude's
  reply that arrives while a message is typed, its SPEC.md FR-7.3c, the wooden bonk of a key with no command, the maintainer's choice by ear of
  2026-12-19 beside the edge sound; the selection's three of the same day, row-selected, row-deselected and
  landed-on-selected, SPEC AX-8.16; and automation-soon, axStart's key of a thing to come, whose sound is a recording
  of Windows' own voice saying what the key will soon do, at the maintainer's ask of 2026-12-20: "can you just play a
  stnrhesized speech wab file on thoe keypresses?", docs/axStart/SPEC.md AS-4.4, `AxKit.Core/Audio/SpokenSounds`; its
  pair add-task-soon went when that key started axTask's form Add a task, axTask's SPEC TK-10), and two for the three kinds that sound two ways
  (EV-3.3): nothing-found (the buzz, the edge), no-command
  (the bonk, the edge), program-asks (the trill, the two notes). The test holds the table to the file, and pins
  exactly those three, so that none joins them unnoticed. And one kind, window-opened (SPEC AX-7.11a, chosen by ear on
  2026-12-20), has six sounds that are the parts of one: the kind carries the window's app and type (`WindowType`),
  and `EventPresenter.PartsOf(type, appFigure)` gives the mark and the app's own figure where its app has one
  (`AxKit.Core/Audio/WindowSounds.Figures`, one line per app, every app's window today), else that type's voice, the
  mark alone for a window of none (`EventPresenter.IsComposed`); it is never raised by its name.
- **The door** (EV-5.1): `AxKit.Forms/EventDoor`. `Raise(EventKind)` for a kind with one sound.
  `Raise(EventKind, EventSound)` for the three kinds with two: the place names its sound, so that every undecided
  place reads `EventSound.` in the code and can be listed; when one is decided by ear, its
  second sound leaves the table and the name leaves the calls. `Working(on)` for the working music and
  `BackgroundRunning(chord, things)` for the chords of background work, the two sounds that last;
  `TurnDoneThroughMute()` and `Muted` for a window that is put away. `WindowOpened(app, type)` for a window opening, the
  parts joined into one sound, played before anything else of the opening (at a start before the window is made,
  `AppHost`; at a hotkey or a hand-over that brings a window up), never while the sounds are muted unless a hand-over
  brings a window that was put away up again; a chime or an entry sound waits behind it instead of cutting it off.
- **Every place raises its kind**: each place that plays a sound or mutes the sounds, in the shared window pieces,
  axChatCloud, axTerminal, axTask, axFile and axMedia, has its kind; the raises that name a sound are the places of
  the three kinds with two. A notice says its own kind (`Notice.Kind`: opened by itself, a failure, an AI assistant's
  automation request), and the window base raises it, through the one place of the attention requests (EV-5.7),
  with the user's word before it.
- **The boundary** (EV-6.2): `Sounds` is internal to `AxKit.Forms`, so the compiler refuses an app that names it.
  Inside the shared pieces `EventDoorTests` reads the sources: no file but the door plays a sound (the automation
  channel alone listens to what was played); every raise is written whole on one line and names its kind in so many
  words, never a variable, so that each can be found and checked; a sound is named at a raise only for the three
  kinds; the door sends each sound to the method of its own name.
- **Held to the inventory** (EV-6.4): `tools/families.ps1` fails when a file raises a kind that `families.json`
  does not have; which files raise each kind it reads from the code itself, never from a list kept by hand in the
  file, which misses a file and breaks a build. It fails too on a kind that no file under `src` names (a raise, its
  words said with the kind, a notice's kind; the enumeration and the presenter's table not counted) unless the
  file marks it `"raised": "not-yet"`, or `"never"` for `upkeep` (EV-5.6), and on a kind so marked that a file
  names: the marks are the list of the kinds still to give their places, and `families.md` says "Raised: not yet"
  under each. A mark is written and taken out with `tools/families.ps1 set -Kind <id> -Raised <mark>`.

### Left for the later steps, on purpose

- **The kinds of the places that say said**, place by place, as each app is next worked on; the kinds no place
  names yet are those `families.json` marks `"raised": "not-yet"` (EV-6.4).
- **The switches** (EV-5.2). Whether an event is raised at all (the chimes' switch, the ticks' switch, the sound on
  headings, a window that is not in front) is still decided where it happens;
  the table has no switch column. Events whose raise a switch or a place skips (the chime of a notice with the chime
  off, an entry sound with Entry sounds off, a window opening with Sound on opening a window off, a notice opened at the user's command, which NVDA reads by the focus)
  are not at the door; the switches are the presenter's later column.
- **The record of kinds for the automated checks** (EV-5.5). The automation channel records `say` without the kind,
  and a script still expects a sound by its name.
- **The three kinds with two sounds** (EV-3.3, section 9 point 3), which wait for the maintainer's ear. The other
  inconsistencies noted on the earcon item are places that say words and play no sound, or one sound with two
  meanings; they are met when the words go through the door.
- **EV-6.1, EV-6.3 and EV-6.5**, which are the adapters' (steps 3 and 4).
- **The bus and the route** (sections 11 to 17; section 7, steps 5 to 7): decided in part on 2026-12-24 and proposed
  in part, as section 11's first paragraph says; not built. Until each part is built this section stands as it is
  written, and axKit sends no event to any program.

## 11. The event, as one record

Sections 11 to 17 are not built. They hold three kinds of statement, and each requirement says which it is.
**Decided**: what the maintainer decided in his sitting of 2026-12-24, with its point of section 9. **Proposed**: the
design written around those decisions, which he has not decided; it is settled at layer b's sitting (sections 11 to
14) or at layer d's sitting (sections 15 and 16) before it is built, and this page changes then. **Open**: a question
of the sitting that he has yet to decide. In a requirement that holds both a decision and a proposal, the word
"Proposed" stands where the proposal begins, and everything after it in that requirement is proposed. The names of
code are proposed throughout: the code that builds a part fixes its names, and this page follows. The maintainer
reviewed sections 11 to 14 on 2026-12-25 and they stand as the frame of layer b's first step, their proposed details
still settled at layer b's sitting.

- EV-11.1 **An event is one record.** Proposed: `AxKit.Core/Events/AxEvent`, made at the door when a window raises
  it, never changed afterwards, and the same record for every subscriber. A sound and its words raised in one turn
  of the window's thread are two records that share a `moment`.
- EV-11.2 **Every event carries its window, its asker, its time, its id, and whether it is private or an AI's**
  (decided, point 8). Proposed: the fields below, their names and their values, among them `from` with its five
  values, `manner` with its four, and `neverLeaves`, `withheldNow` and `protectedApp` as what "private" is (a
  question of EV-15.7's list). The fields are a closed list, each of a closed list of values or plain data. When
  the record is built the list becomes data, `docs/axKit/event-record.json`, held to the record in code both ways
  (EV-17.3), and `docs/axKit/event-record.md` is written from it by a script.

  | Field | Always | What it holds |
  | --- | --- | --- |
  | `seq` | yes | The event's id: a count of this process's bus, from 1, rising by one with each record (events and what was given, EV-11.6, share it). |
  | `time` | yes | When it was raised: UTC, with milliseconds. |
  | `moment` | yes | The turn of the window's thread in which it was raised. A sound and the words that belong to it carry the same number. |
  | `app` | yes | The app, by its name: `axFile`. |
  | `window` | no | The window that raised it, by its id. Every window has one, whether or not it is on any list of axKit Tools; a window that is on such a list is listed under the same id. Absent only for an event raised before its window exists (the sound of a window opening at a start). |
  | `kind` | yes | The kind, by its id (EV-3.2). |
  | `class` | yes | The class the kind is in, one of the six of `families.json`, in its order. |
  | `source` | no | What started it, one of the actions of `families.json`. Absent where the place that raises it does not know. |
  | `asker` | no | For an event that a request through an outside door caused: the asker, by its door and never by its word (SPEC AX-11.17). Absent for the user's hands. |
  | `sound` | no | The sound, by its name (`EventSound`). |
  | `soundState` | with a lasting sound | `start` or `stop`, for the two sounds that last; with the chords, which chord and how many things run; with a window opening, the window's type. |
  | `words` | no | The words, as the place wrote them (EV-5.3): axKit's own wording, with whatever content of the user's, of a program's or of an AI's the place says as it is (a row's name, a line of a reply). Never a word of a program's protocol (EV-3.1). |
  | `interrupt` | with words | Whether the words cut off what the screen reader is saying. |
  | `manner` | with words | How they are to be said, one of four: `window` (by the window's speech queue), `ahead` (joined in front of what comes next), `control` (at once, on a control), `behind` (said in front, or given as a Windows notification from behind, SPEC AX-7.3e). |
  | `from` | with words | Who wrote the words, one of five: `axkit` (fixed words of the code and its tables), `user` (they hold content of the user's: a row, a name, a text), `program` (a program under an access layer that is no AI wrote them: a shell's output), `ai` (an AI wrote them, or may have: the replies of an agent under an access layer are `ai`, never `program`), `unsorted` (the place has not said). |
  | `neverLeaves` | no | True where the place says these words never leave the window, whatever is on: the word said before a question, anything of a secret, a withheld notice's own words (EV-14.4). |
  | `recordedAs` | no | The shorter words the recent actions keep in their place (SPEC AX-7.3d). Never leaves the window. |
  | `lines` | no | For a reply's lines spoken: the ids of the lines of the conversation's model. |
  | `protectedApp`, `withheldNow`, `putAway` | yes | The window's facts as the event was raised: its app is a protected app (SPEC AX-11.25); a notice withheld from programs is open or the window is on a place of axKit's own folders; the window is put away. |

- EV-11.3 **Words that may be an AI's are marked as an AI's.** Proposed. An event whose words an AI wrote, or may
  have written, says `ai`: the replies of an agent under an access layer are `ai`, never `program`. For what axKit
  Tools and a report may have (section 14), `unsorted` is judged as `user`: a place that has not said who wrote its
  words is taken to hold the user's content. How words of an `unsorted` place are judged on a route, so that no
  words that may be an AI's leave without their mark, is a question of EV-15.7's list. The places are sorted as
  their kinds are, place by place (section 10, "Left for the later steps"), and every place that speaks text an AI
  wrote says `ai` before any route sends words (EV-17.6).
- EV-11.4 **Every event names its window** (decided, points 8 and 18). Proposed: a process with one window gives it
  by itself; in a process with two (axTemplate's launcher and its browser) each raise names its own. No subscriber
  takes one window's event for another's.
- EV-11.5 **An event is raised whether or not its sound is on.** Proposed. The switches that turn a sound off (chimes, ticks,
  entry sounds, the sound of a window opening) are asked by the sounds (EV-13.1), so that every other subscriber
  still learns that a list was entered. Built with the switches as a column of the sounds' table (section 10, "The
  switches"). What is not an event stays out (EV-5.6).
- EV-11.6 **What was given is a record too.** Proposed. It is on the same bus with the same count: its `seq`, `time` and `window`;
  the `seq` of each event it was made of; the words as given, joined; whether they interrupted; where they went, one
  of `screen-reader`, `notification`, `none`; and with `none`, why, one of a closed list (the user turned these
  words off, SPEC AX-7.3c; the window is put away; older than the last four before the window's first activation;
  taken back; no window; a sound while the sounds are muted; diverted to a route, EV-15.13). The marks "Not spoken: "
  and "Notified: " in what a window said are written from it and stay word for word. Whether a route is given
  these records is a question of EV-15.7's list.
- EV-11.7 **What an event never holds.** Proposed: a word of an outside program's protocol (EV-3.1); a secret, or a character
  of one; a path, a title or a name beyond what its words say; the content of a field; a picture; a key the user
  pressed. What the user types is no event: the screen reader echoes it.
- EV-11.8 **The format has a number**, 1. Proposed. A new field does not change it; a changed meaning does. A reader passes
  over a field it does not know.

## 12. The bus

- EV-12.1 **One function** (decided, point 8). Proposed: `EventBus.Publish` in `AxKit.Forms` is the one place an
  event goes from the door to anything else. The door's calls (`Raise`, `Say`, `SayOn`, `SayAhead`, `SayOrNotify`,
  `Working`, `BackgroundRunning`, `TurnDoneThroughMute`, `WindowOpened`) each make the record and call it; nothing
  else calls it, and nothing calls a subscriber but it.
- EV-12.2 **A closed list of five subscribers, written in that function's body** (decided, point 8): the sounds; the
  speech queue; the speech record; the log of events; the route. No subscriber is added at run time, by a setting,
  by an app or by a file; a sixth is a line someone wrote there, with its section here. Proposed: the speech record
  is what the window said, for axKit Tools, and with it the recent actions of a report and, in a test run alone, the
  automation channel (EV-13.10); the five are called in one order, the same for every event, fixed where the
  function is written.
- EV-12.3 **Nothing is lost inside the process.** Proposed. Every raise is exactly one record, and every subscriber is given
  every record. A subscriber's fault is caught, logged once by its name, and is never another subscriber's loss or
  the window's end.
- EV-12.4 **The same order for every subscriber.** Proposed. Publishing is synchronous on the window's thread. A record
  published from inside a subscriber (what the speech queue gave, an event a subscriber raises) waits until the
  record in hand has been given to all, and then goes in its turn; `seq` is the order.
- EV-12.5 **The window's thread never waits** (root rule 3). Proposed. The bus reads and writes nothing. A subscriber that
  writes a file or a connection takes the record into a queue of its own and returns; a thread of the pool writes.
- EV-12.6 **One bus a process, on the window's thread** (decided, point 8). Proposed: there is no bus between
  processes; one process's events are ordered by `seq`, two processes' by `time`; no event crosses from one axKit
  process to another.
- EV-12.7 **The bus never.** Proposed: it never plays a sound, speaks, decides whether an event is heard, changes a record, keeps a
  record, or carries anything back to the place that raised it.
- EV-12.8 **The move changes nothing a user hears, and sends nothing.** Nothing is sent to any program until the
  route is built, at the end of layer d (decided, point 17): the bus by itself sends nothing. Proposed: the sounds
  play where they played and the words go when they went; every app's window scripts, unchanged, and a pass with
  NVDA hold it.

## 13. The subscribers inside the window

- EV-13.1 **The sounds** (a subscriber: decided, point 8). Proposed: the kind's sound is played from the one table (EV-5.2) at the moment the event is given,
  and the switches that turn a sound off are asked there: one column of that table, the switch's name in the
  settings store. A sound that the mute holds back is a record of what was given, to no one, with why. A sound is
  given to a kind only by the maintainer's ear (EV-5.7).
- EV-13.2 **The speech queue** (a subscriber: decided, point 8). Proposed: one a window,
  `AxKit.Core/Events/SpeechQueue`, a plain class that is told the time,
  takes events with words and gives utterances; the window gives each utterance to the screen reader as one UI
  Automation notification (`Announcer`), "most recent" when it interrupts and "all" when not. Its rules, each as it
  is heard today:
  1. A window put away says nothing; the app is handed the words to keep what matters.
  2. Before the window's first activation the words wait, the last four only, and are said as one utterance once
     the window has been in front for a second and its focus has stood still for 0.7 seconds, three seconds at
     most; it interrupts when any of them would have (SPEC AX-7.3).
  3. Words that interrupt go at once, with what waited joined in front of them.
  4. Words that do not interrupt are joined to what waits, or wait, when the utterance before went less than 300
     ms ago; the wait runs from the first piece and is never begun again, so that a steady trickle is said every
     third of a second. The pieces are joined as `SaidTogether` joins them.
  5. Words said ahead wait to be joined in front of the next words, interrupting ones included, and are said alone
     when nothing follows.
  6. Words of the manner `control` go at once on their control and are not joined; the queue is told of them, so
     that rule 4 counts from every utterance of the window.
  7. Words of the manner `behind` are said as rule 3 while the window is shown with the focus in it; otherwise they
     are given as a Windows notification (SPEC AX-7.3e).
  8. While a notice shows, an utterance goes on the notice.
  9. What still waits can be taken back by the window, for speech the user's own key ends.
  10. After an Enter held in a text is let go, the last utterance its repeats cut off is said again (SPEC AX-6.4).

  The numbers are internal and order speech only; none is a setting.
- EV-13.3 **Every utterance is a record of what was given** (EV-11.6). Proposed. So is every event's words that
  were not given, with why.
- EV-13.4 **What the speech queue never does.** Proposed: speak on a plain arrow key (SPEC AX-7.3); move the focus or the
  caret; say words that no event carries; give one window's words on another window; hold words back for a length
  of time the user would have to reason about.
- EV-13.5 **What the screen reader reads by itself is no event.** Proposed, and as it stands today: the focus as it
  lands, a control's name and value,
  a list's selection, a menu, a typed character, a window's title. axKit shapes it (a name is an instruction; a
  question is the name of the control the focus lands on) and never routes it, records it as said, or silences it.
  One exception is a record: a list's resting row sent again after a burst of keys (SPEC AX-7.14) is an event of
  the kind `landed` whether it goes as a focus event or in axKit's own words.
- EV-13.6 **A question's and a notice's words are data of their event.** Proposed, decided nowhere yet, and settled
  at layer b's sitting. The event of a request that arrives
  (`program-asks`, `ai-asks-to-run`, `notice-by-itself`, `late-notice`) carries the request's name, its text and
  its answers as fields of the record, though the screen reader reads them from the focus and the speech queue says
  only the word before them. They leave the window only as section 14 allows: on a route they obey the same bounds
  as all other words, whatever a template asks (EV-14.6). Built with the notices and forms of layer b.
- EV-13.7 **The speech record holds a window's own words** (decided, point 18): what that window said, and nothing
  another window of the same process said. Proposed: what of it a program is handed through axKit Tools
  (`axkit_window_said`) or as a command's answer is bounded as it is today (SR-34) and by section 14's one rule.
- EV-13.8 **The recent actions**, for a report (`docs/axKit/reports.md` RP-4.2). Proposed: an event's `recordedAs`, or its
  words, where section 14 lets a report have them; fixed words alone for a sensitive app (SR-91).
- EV-13.9 **The log of events** (a subscriber: decided, point 8) stays as decided on 2026-11-25 (section 9, point 5;
  section 10): the local time and
  the kind's id, one kind once in a turn, off until the user turns it on, on this computer alone, never a word, a
  window, an app or a `seq`.
- EV-13.10 **The automation channel**, in a test run alone (SR-35). Proposed: one timeline of the records of this
  bus, events and what was given, each with its kind, beside the focus and the values it watches; a script can
  expect an event by its kind (EV-5.5). It is fed by the speech record's subscriber, which like every subscriber is
  given every record (EV-12.3), sounds and kinds as well as words; whether it stays there or becomes a line of its
  own in the closed list is settled at layer b's sitting.
- EV-13.11 **The conversation's text is no subscriber.** Proposed, and as it stands today. An adapter fills the model (EV-4.2), the view reads the
  model, and the window raises kinds from the model's changes. Nothing puts a line into a conversation from the
  bus.

## 14. What of an event leaves its window

- EV-14.1 **One function answers for every reader.** Proposed: `AxKit.Core/Events/EventLeave`, pure, from the event and the
  facts it carries (EV-11.2) and from what the reader is. What a window said for axKit Tools, the recent actions of
  a report and a route ask it and nothing else; no reader asks the window for itself.
- EV-14.2 **To a program through axKit Tools or the API**, as it stands, and proposed only in that the one function
  holds it: an event's words leave only while programs may read that window (SPEC AX-11.18, Read, with Ask; until
  those are built, the app's switch "axKit Tools can read", `docs/axKit/mcp.md` MC-6.1, and a sensitive window's
  door, MC-4.6), and only words raised since that became so (SR-34).
- EV-14.3 **To a route** (decided, points 10 and 15): only an event of a window whose app is on that route's own
  list (EV-15.6), and of that event only the fields the route's template names (EV-15.7). The list is apart from
  the permissions of EV-14.2. Proposed: nothing raised before the route was sending in that window (EV-15.9).
- EV-14.4 **Private, protected and AI-marked fields obey their bounds whatever a template asks** (decided, point
  15). Proposed, what the bound on words is, and until layer d's sitting settles it the least a route withholds.
  Never to a program, by any door or any route, whatever is on, listed or named in a template: words marked
  `neverLeaves` (the word said before a question, anything of a secret, a withheld notice's own words); words
  raised while a notice withheld from programs is open, or while the window is on a place of axKit's own folders
  (`withheldNow`; SR-106, MC-7.0a); a secret or anything read from one (SR-81; a secret as SPEC AX-11.21 defines
  it); the `recordedAs` words; and what Read never gives a program (SPEC AX-11.18): command lines the user typed,
  folder lists and agreements. Of such an event a route may be sent its kind and its sound, never its words.
- EV-14.5 **A protected app on a route: open** (point 11). Until it is decided, SPEC AX-11.25 stands as it is
  written: what a protected app (axPass, axClip, axHelp) holds, shows and says reaches no program, and the engine is
  a program (EV-15.5). So nothing of a protected app's window goes on any route, no kind, no sound, no word; a
  protected app cannot be put on a route's list; and its window opens no connection (EV-15.3). The refusal at the
  list is the whole of the enforcement: a template names fields and never an app (EV-15.7). The decision, when it
  is made, changes AX-11.25 in the same commit. What a protected app gives a program through axKit Tools is
  AX-11.25's, and until that is built MC-4.6's.
- EV-14.6 **Words an AI wrote leave with their mark, and a notice's words obey the same bounds.** That AI-marked
  fields obey their bound whatever the template asks is decided (point 15). Proposed, what that bound is: an event
  whose words may be an AI's is marked as an AI's (EV-11.3), and where a route sends such words the mark is sent
  with them, whether or not the template names it. The words of a question and of a notice, an answer of AI help in
  any window among them, are data of their event (EV-13.6) and obey the same bounds as all other words, the
  private, the protected and the AI-marked, whatever a template asks. Whether an answer of AI help said in the
  window of a listed app goes on a route is decided with point 11; until then it does not.
- EV-14.7 **To a report.** Proposed: as RP-4.2 and SR-91 say; this section moves their rule into the one function
  and does not change it.
- EV-14.8 **A new reader of events.** Proposed: it is a new case of that function, with its tests, before it reads
  one event.

## 15. A route

A route sends events to a program on this computer that the user named: the engine. That there is a route, and
points 9, 10 and 14 to 17 of section 9, are decided; the rest of this section is proposed, for layer d's sitting.
Nothing of it is built. It is built at the end of layer d (`docs/axKit/plan.md`, phase 3), and until then axKit
sends nothing (decided, point 17). Two of its decisions are open, EV-14.5 and EV-15.4: until both are made, nothing
of a protected app goes on a route and no route sends at all.

- EV-15.1 **Off until the user makes one.** Proposed. axKit sends no event to any program unless the user has made
  a route and turned it on (section 16). No route exists on a fresh install, and no update makes one.
- EV-15.2 **JSON over a WebSocket, on this computer alone.** This is the maintainer's choice of the morning of
  2026-12-24, about 11:50, made before the sitting; it is no point of section 9. Proposed: each event sent is one
  text message, made by the route's template (EV-15.7); a new route's template writes one JSON object; the classes
  are .NET's own (`System.Net.WebSockets`), with no package (`StackTests`).
- EV-15.3 **The engine listens; axKit connects** (decided, point 9): axKit connects out to 127.0.0.1 on the port the
  user names and opens no listening port (SPEC AX-11.16). Proposed: each window connects for itself, a question
  `docs/axKit/event-record.md` left open and layer d's sitting settles. The address is built by axKit from the
  port: the host is always the literal `127.0.0.1`, no name is looked up, no proxy is used, no redirect is
  followed, and no cookie is sent; what proves the route to the engine and the engine to axKit is point 12 (open).
  A window whose app is on no route's list opens no connection and
  sends nothing, a first message of axKit's own included, so that the engine does not learn that such a window is
  open; a protected app's window opens none (EV-14.5).
- EV-15.4 **How axKit knows the real engine: open** (point 12: the route's key). It is decided before the route is
  built, and no route sends until then.
- EV-15.5 **The engine is a program.** Proposed, from SPEC AX-11.17. Whatever it calls itself, it is an outside
  program: the name it gives is its own word and holds no exception. Where that name is shown or logged it is shown
  as data, its hidden and reordering characters written out, as an alert shows a program's text (SR-114, SR-121). A
  route is no door for a request: it runs no command, answers no question and changes no setting (EV-15.8).
- EV-15.6 **A route has its own list of apps** (decided, point 10), apart from the permissions. A window sends on a
  route only while its app is on that route's list, and an app is put on the list by the user's hands alone
  (EV-16.1). A protected app (axPass, axClip, axHelp) cannot be put on a route's list until point 11 is decided
  (EV-14.5). An app that is not on the list sends nothing on that route, whatever its permissions; an app that is on
  it sends as EV-14.3 to EV-14.6 bound it, whether or not programs may read its windows through axKit Tools.
  Proposed: a new route's list is empty, and an app is taken off the list by the user's hands alone as well.
- EV-15.7 **A route has its own file, and its template says what is sent** (decided, point 15). The file is one for
  each route, in axKit's settings folder, which is one of axKit's own folders: no program reaches it through any
  door of axKit (SPEC AX-11.21, AX-11.22, within what AX-11.13 says axKit defends against). Its template is text
  with named fields, the fields of the event's record (EV-11.2), which are slotted into the message sent for each
  event. Only the fields the template names leave. A new route's template names the kind and the sound and no
  words. The template language is still to design: it is to be kept plain, named fields and no code, and checked
  against the record's fields. Private, protected and AI-marked fields obey their bounds whatever the template names (section 14), the words of
  a question and of a notice among them (EV-14.6).

  Proposed: axKit writes the file only at the user's own command. The language is named fields and fixed text, with
  no condition, no loop and nothing read from a file or a program. A template names fields only, never an app: which
  apps send is the list's alone (EV-15.6), and the refusal of a protected app at the list is its whole enforcement
  (EV-14.5). A template is checked when the route is turned on, and a route whose template names a field the record
  does not have, or does not read as a template, is not turned on and says why. `recordedAs`, `neverLeaves` and the
  window's three facts are no fields of a template.

  To design before the route is built, each read with the maintainer at layer d's sitting:
  1. The template language in full, and when a template is read: once as the route is turned on or at each
     message, and what a file changed while the route is on does.
  2. Where the file is kept and what it is called; its place enters `docs/axKit/data-map.json` then.
  3. How each bound is applied field by field, and what "private" is as a field: whether `neverLeaves`,
     `withheldNow` and `protectedApp` are the whole of it, and whether words that hold the user's content (`from`
     is `user`: a file's name, a row) leave whenever a template names the words.
  4. The records of what was given (EV-11.6), which join the words of several events: whether a route is given
     events alone and never what was given, or given words under the strictest bound of the events they were made
     of.
  5. The mark of an AI's words: how words of an `unsorted` place are judged on a route, which places say `ai`
     (EV-11.3), and where the mark stands in a template's text, so that no words that may be an AI's leave without
     it.
  6. How a slotted value is escaped for the message's format, so that no value (a file's name, a row, a line of a
     reply) stands as a field of the message or takes one away.
  7. Where a route's on-state is kept: across windows, each a process; across a restart or an update of axKit
     within one sign-in; and for a settings folder copied from another computer or brought back from a backup.
     Whatever the design, a route that is off is turned on by the user's hands and by nothing else: not by an
     update, a restart, or a file copied or restored.
- EV-15.8 **One way: the engine may send only its hello** (decided, point 16). Any other message ends the route.
  Decided as that point is read here, and to be confirmed with EV-16.1 at layer d's sitting: it is the route itself
  that ends, in every window, and not one window's connection alone; a route so ended is off, it is not tried
  again, and only the user's hands turn it on again. A route carries no command, no answer to a
  question, no setting and no request. Proposed: the engine sends its hello as the connection opens, and what the
  hello holds is settled with EV-15.4; nothing the engine sends is shown, said or acted on as anything but its
  hello.
- EV-15.9 **No past.** Proposed. Nothing raised before a route was sending in a window is ever sent on it, and what
  waits unsent is dropped the moment the route is turned off or the window's app leaves its list.
- EV-15.10 **A slow or a dead engine never holds a window.** Proposed. The window's thread puts the message into
  the route's queue, which has a fixed length, and returns; one writer on the pool sends. A full queue drops its
  oldest message and counts, and the engine is told how many were dropped. A send that does not finish in its time,
  or a connection that drops, ends the sending for that window, and it is tried again at that window's next event,
  after a fixed wait. A route that the engine's own message ended (EV-15.8) is never tried again. The numbers are
  fixed when the route is built and are no settings.
- EV-15.11 **Text an AI wrote says so** (root rule 11). Proposed. An event whose words an AI wrote carries the mark
  on a route (EV-14.6), the caution's words come from `AxKit.Core/AiCaution` and are never written afresh, and
  `docs/axKit/event-record.md` tells the engine's builder that such words are to be presented as an AI's. How the
  route carries the caution is designed with the template.
- EV-15.12 **In parallel** (decided, point 14). The first route receives a copy, and the screen reader says
  everything as with no route. Proposed: what axKit plays and what the records keep are the same with a route on as
  with none, and no other subscriber asks whether a route exists.
- EV-15.13 **As a separate channel**, after the first route and not in its build (decided, point 14: it is
  specified with its list of what never leaves the screen reader, and built once the maintainer has heard the
  route). Proposed, all that follows, and settled at a sitting of its own before it is built. For one
  route at a time, the user names kinds whose words that route speaks in place of the screen reader. Only kinds of
  the classes "something arrived", "where the program stands" and "work that goes on behind" can be named. While
  that route is sending in the window and its queue is not full, the speech queue gives those events' words to no
  one and the route sends them. Never diverted, named or not: an event of the class "something asks you"; a
  refusal, a failure, a key with no command and nothing found; anything an AI asks or ran, and every caution; the
  state of a route, a permission or a switch; a protected app's event; an event whose words the route may not
  receive. The moment the route ends, falls behind or is turned off, the diversion ends in that window: the words
  still unsent are given to the screen reader as one utterance, and the window says that speech is back with the
  screen reader. The sounds are never diverted. What the screen reader reads by itself is never axKit's to move
  (EV-13.5). This requirement is read again with the maintainer before it is built.
- EV-15.14 **What a route never does.** This gathers the requirements above, and each clause is decided, proposed
  or open as its own requirement says. A route never: listens for a connection; reaches an address that is not
  127.0.0.1; sends before EV-15.4 is decided; opens a connection from a window whose app is on no list; sends from
  an app that is not on its list; sends a field its template does not name; sends anything of a protected app while
  EV-14.5 is open; sends what EV-14.4 withholds (a secret, a withheld notice's words, words raised on a place of
  axKit's own folders, the word before a question, the `recordedAs` words, a command line the user typed, a folder
  list, an agreement), a title, a path or a key pressed; sends the past; carries anything back; goes on, or is
  tried again, after the engine sent anything but its hello; makes a sound or speaks in axKit; silences the screen
  reader but as EV-15.13 says; starts, stops or changes by anything but the user's hands; sends from a test run to
  anything but the run's own stand-in.

## 16. The user's control

Decided in this section: points 10, 13, 14 and 19 of section 9, where a requirement names them. The rest is
proposed, for layer d's sitting.

- EV-16.1 **A route is the user's hands' alone.** Each app on a route's list is put there by the user's hands
  (decided, point 10). Proposed: making a route, removing one, taking an app off its list, turning it on or off and
  changing how long it stays on are commands of the user's hands as well, withheld from every outside door (axKit
  Tools, the API, the command line, a workflow) and never done by anything the engine sends. When the route is
  built, its form and its commands join the closed list of SPEC AX-11.21, what no asker but the user's hands
  reaches. The form that lists the routes is reached from the settings of all of axKit and is designed at layer d's
  sitting, with the settings store.
- EV-16.2 **How long a route stays on is a setting of the route** (decided, point 13). Its default: the route ends
  at sign-out, and after signing in the user turns it on again. Its other value: until the user turns it off, and
  then the first axKit window in front after a sign-in says once that the route is on.
- EV-16.3 **Every change is said and logged.** Proposed: in the window where the user made it, as an event at the
  door, and as a line with the time in that app's own log (its file under axKit's logs folder, SPEC AX-5), which is
  not the log of events: that one holds kinds and times alone (EV-13.9). The words are settled at layer d's
  sitting, by the maintainer's ear.
- EV-16.4 **A route that ends without the user's hands is said once.** Proposed. A route that the engine's message
  ended (EV-15.8), or whose connection dropped (EV-15.10), is said once, in the axKit window in front, with why in
  plain words; not again for each window, and not for each try. It is a kind of event of its own, added to the
  enumeration and to `families.json` together when the route is built (rule 13); its sound, if it is to have one,
  is the maintainer's by ear.
- EV-16.5 **One command turns every route off at once** (decided, point 19), in every window. Its key is of the
  Alt+F family (`docs/axKit/plan.md`, phase 3, layer a) and is given out from the key table at layer d's sitting.
  What a window's title says while it sends is settled with the open question of how a title says its permissions
  (SPEC AX-11.29). Proposed: the command says what it did.
- EV-16.6 **What the screen reader still receives**: everything, as with no route, while every route is in parallel
  (decided, point 14; EV-15.12). Proposed: with a separate channel, everything but the words of the named kinds
  while that route is keeping up (EV-15.13), and at once everything again when it is not.

## 17. Holding it

All of this section is proposed: it is the plan of the tests, and each is written with the part it holds. Each line
is a test over the sources or a test of a pure piece, of the kind section 6 has.

- EV-17.1 `EventBus.Publish` is called by the door alone, and a subscriber is called by `EventBus` alone
  (`EventDoorTests`, extended).
- EV-17.2 The subscribers are the closed list of EV-12.2, in its order; a fault in one does not stop the next; a
  record published inside a subscriber goes after the one in hand (`EventBusTests`).
- EV-17.3 The record's fields in code, in `event-record.json` and in what a template may name are the same list,
  both ways, and every closed list of values is the file's (`EventRecordTests`); the page is written from the file
  (the quick checks).
- EV-17.4 The speech queue's ten rules, each as cases with a clock and no window (`SpeechQueueTests`).
- EV-17.5 `EventLeave`, a case for every cell: each reader; programs reading or not; an app on a route's list or
  not; a protected app; a withheld notice; a place of axKit's own; `neverLeaves`; words an AI wrote; words raised
  before the reading or the sending began (`EventLeaveTests`).
- EV-17.6 Every raise names its window where its process has two; every place that speaks text an AI wrote says
  `ai`; no place that raises the word before a question or a secret's notice lacks `neverLeaves` (`EventDoorTests`,
  from the sources).
- EV-17.7 A route's template, its messages and its queue from kept files, with no socket: a template that names an
  unknown field or holds anything but named fields and fixed text is refused; no template sends a field section 14
  withholds; a slotted value forges no field; a protected app is refused on a route's list; a message from the
  engine that is not its hello turns the route off (tests of the pure pieces, fixtures under
  `tests/fixtures/routes`).
- EV-17.8 What a route never does, from the sources: one file makes the connection and its address is the literal
  127.0.0.1; no file of `src` listens on a socket; a window whose app is on no list makes no connection; one place
  writes a route's message, and it has no field for
  `recordedAs`, `neverLeaves` or a window's facts; the commands of EV-16.1 and EV-16.5 are withheld from every
  outside door; the route's code names no control and no secret.
- EV-17.9 With a route on, a window's script hears and records what it does with none (window scripts against the
  runner's own stand-in engine on the run's desktop), and the pass with NVDA hears the same.
- EV-17.10 The route's rules enter `docs/axKit/security.json` with the route, each with its comment in `src` and its
  holder (`SecurityRecordTests`), and the route joins the places of root rule 8 where axKit's own code opens a
  connection: rule 8 of the root `CLAUDE.md` itself, which counts those places, `PRIVACY.md`, `README.md`,
  `docs/axKit/README.md`, `SECURITY.md` and the page of outside calls change in the same commit as its first line
  of code.
