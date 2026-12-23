# axKit: one event schema, and the boundary that holds it

The direction of axKit's events, the maintainer's decision of 2026-11-17 (section 9, point 1): axKit's own event
schema, and a boundary that lets every outside program raise only events of that schema, each program behind its own
compatibility layer. Section 10 says what is built and what is left for the later steps of section 7. Requirements
are numbered EV-n.m; decisions left to him are in section 9.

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
- **A boundary held by tests**, not by memory: where an outside program's words may stand, and where a sound may be
  played.

It is not a framework. An event is a record, the door is a method call on the UI thread, an adapter is a plain class.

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

## 3. The schema

- EV-3.1 **An event is plain data**: its kind; its source; the words to say, already in axKit's wording, or none;
  and, for the few kinds that carry something to act on, that thing: the line of text for `line`, the question with
  its options for `program-asks`, the command for `ai-asks-to-run`. No field holds a word of an outside program's
  own protocol.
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

## 7. The path, in four steps, each small and each leaving every app working

1. **This document read and changed by the maintainer** (section 9, point 1).
2. **Sounds through the door** (built: section 10). The enumeration of kinds, the presenter's table, `Raise`, and
   every place that plays a sound raising its kind. Left of it: the ten inconsistencies noted on the earcon item, met one
   by one and settled by ear; the kinds with no sound stay silent until one is chosen.
3. **axChatCloud's adapter** (built): Claude Code's stream, over `ClaudeCodeStream`, filling `StreamModel`
   (`docs/axChatCloud/stream-mode.md`); it is the window's only source.
4. **The other access layers**, one at a time, when each is next worked on: the shell (axTerminal), Git, MCP
   servers, KeePassXC's tool. Not built.

## 8. What this is not, and what it costs

- No message bus, no subscribers, no events crossing threads by themselves: an adapter that reads on a background
  thread posts to the UI thread (rule 3), and the door is called there.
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
