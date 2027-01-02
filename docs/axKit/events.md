# axKit: one event schema, and the boundary that holds it

The direction of axKit's events, the maintainer's decision of 2026-11-17 (section 9, point 1): axKit's own event
schema, and a boundary that lets every outside program raise only events of that schema, each program behind its own
compatibility layer. Section 10 says what is built and what is left for the later steps of section 7. Requirements
are numbered EV-n.m; decisions left to him are in section 9.

Sections 11 to 17 are the architecture behind the door, in four separated parts: the emitter (the bus), the router,
axKit's own client (the augmentation handler, which plays and speaks alongside the screen reader) and the route to
an outside engine. They hold four things. What the maintainer decided on 2026-12-31 (section 9, point 35), which
stands over every earlier text of the route: axSettings holds all the configuration, each window applies it to its
own events, and axNetwork alone sends; a protected app's events never leave; axKit can do without NVDA, and gets a
voice of its own. What he decided in his sitting of 2026-12-24 (section 9,
points 8 to 19). What he directed and decided on 2026-12-25 (section 9, points 20 to 30): the bus is separated from
what receives its events; the bus makes one canonical packet and applies the base sanitizing, and the router,
inside axKit, filters that packet for each client before it is given; and every event carries what produced it and
the consent it carries. Where that changes what the sitting's text said, the later word wins, and section 11 lists
each such change. And, marked as proposed, the design around both, which he has not decided: each requirement says
which it is, and what is proposed is settled at the sittings of layer b and layer d before it is built. By his
answer of 2026-12-25 (section 9, point 30) the route to an outside engine is not of 6: it is built after 6, and
the bus, the router, the handler and the sorting of every place stay in 6. **Nothing
of them is built, and axKit sends no event to any program today.** Until each part is built, what is built stands
as section 10 says it. The route's two decisions left open on 2026-12-24 (section 9, points 11 and 12) are both
made: how axKit knows the real engine (point 25), and that a protected app's events never go out (point 24). They
take a path of their own that reaches no route. No route is built before every place that raises an event has said
what produced it (point 27).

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
- **One bus behind the door, and a router behind the bus** (the bus decided 2026-12-24, its separation from what
  receives directed 2026-12-25; not built). What a window raises becomes one record, the event. The bus stamps it,
  applies the base sanitizing and makes one canonical packet. The router, still inside axKit, filters the packet
  for each client and gives it. The clients are a closed list of two, written in code: axKit's own augmentation
  handler (the sounds, the speech queue, the speech record, the log of events), and an outside engine on a route.
  A protected app's events take a path of their own, which reaches the handler and no route. Sections 11 to 17.
- **One way out, in three places with one job each** (decided 2026-12-31; built after 6). axSettings holds the rules
  of what leaves: which apps, which kinds, which fields. Each window applies them to its own events, in its own
  process. axNetwork sends what it is given and filters nothing. Section 15.
- **axKit can do without a screen reader** (decided 2026-12-31; built after 6). Everything a user hears becomes an
  event, so that all of it can go to another program or to a voice of axKit's own. Section 16, "axKit without a
  screen reader".
- **A boundary held by tests**, not by memory: where an outside program's words may stand, and where a sound may be
  played.

It is not a framework. An event is a record, the door is a method call on the UI thread, the bus is one function,
the router is one function with its clients written in its body, an adapter is a plain class.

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

- **The bus**, or the emitter: the one function behind the door that makes each event a packet. It stamps the
  event, applies the base sanitizing and hands the one canonical packet to the router. It knows no client.
- **Packet**: what the bus makes of one event: one canonical packet, the same whoever is given it later.
- **Sanitizing**: taking out and marking, in three places. The base sanitizing, in the bus: what no client at all
  may have, and the marks. A filter, in the router: one for each client, so that each is given only what it may
  have. And whatever a receiver does further by itself.
- **View**: the packet as one client is given it, after the router's filter for that client.
- **The router**: the one function, inside axKit, that filters the packet for each client and gives it.
- **Client**: one of the closed list of places the router gives a view to: the augmentation handler, and the
  routes.
- **The protected apps' path** (written "the protected path" until 2026-12-25): the path in the router of a
  protected app's events. It reaches the handler and no route. It is not the secure channel of the handshake,
  which the maintainer's answers also call the trusted path and once a protected path (`docs/axKit/trust.json`).
- **A protected app**: an app of the one list in `docs/axKit/trust.json` (SPEC AX-11.25). This page names none.
- **The augmentation handler**: axKit's own client, the component that plays and speaks alongside the screen
  reader: the sounds, the speech queue, the speech record and the log of events.
- **Subscriber**: the word of the sitting of 2026-12-24 for what are now the handler's four parts and the route.
- **Utterance**: what the speech queue gives the screen reader at one moment: the words of one event or of several
  joined.
- **Route**: the way, on this computer alone, by which axKit sends packets to a program the user named: from a
  window to axNetwork over the proved channel, and from axNetwork to that program.
- **The rules of a route**: the rows in axSettings that name the apps, the kinds and the fields that leave on it.
  What no row names stays in.
- **The proved channel**: the handshake of SPEC AX-11.17, by which two processes of axKit know each other.
- **axKit's voice**: a voice of axKit's own that speaks its windows with no screen reader (section 16).
- **The engine**: the program at the other end of a route, an outside client. The first is a sound and speech
  engine another developer builds (`docs/axKit/event-record.md`). It is a sibling of the augmentation
  handler: it is given the same events in its own view, never what the handler made of them.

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
  meaning, or it gets one sound. Decided on 2026-12-31 with the table of events, not built: each of the three has one
  sound. `nothing-found` is the edge sound, and the low buzz goes; `no-command` is the wooden bonk, and where it plays
  the edge sound today it becomes the kind `edge`; `program-asks` is the trill. The approved table has 57 kinds, five of
  them new, for the pieces' own sounds (`docs/axKit/pieces.md`, "The sounds"). A bookmarked row keeps its bell.
  Decided on 2027-01-01, not built: a reply is heard only when it is finished, `done` first and then its words, from
  every AI. Before that only the two bells of a piece that comes while a message is typed are heard, never its words.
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
- EV-5.8 **The sounds are composed as a grammar**: the type of event, then its class, then the specific thing, with
  small variants inside a class. The classes are listed first, in one file. Running code keeps an alarm of its own (the
  maintainer, 2026-12-20).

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
5. **The bus, the router and the augmentation handler inside the process** (sections 11 to 14; the bus decided on
   2026-12-24, its separation directed on 2026-12-25, the detail proposed; not built): the record, the bus with its
   base sanitizing and its one canonical packet, the router with its filters and one client, and the handler as a
   component of its own, the speech queue a plain class with a clock. Its own small steps are EV-17.16, of which
   the first four go before layer b's sitting (point 29). It is the first step of layer b of the framework
   (`docs/axKit/plan.md`, phase 3). Nothing a user hears changes, and nothing is sent to any program.
6. **A route out** (sections 15 and 16; decided on 2026-12-24 and, for its shape, on 2026-12-31; its detail
   proposed; not built): the rules in axSettings, each window applying them, axNetwork sending. It is built after 6
   (point 30), and only after every place that raises an event has said what produced it (point 27). Until then
   nothing is sent. An event of a protected app goes on no route, ever (point 24).
7. **axKit without a screen reader** (section 16; decided on 2026-12-31, point 35; not built): the outside program
   as the whole output, and axKit's own voice. The schema has a place for everything a screen reader says from layer
   b of 6 on; raising those events, and the voice, come after 6.

## 8. What this is not, and what it costs

- One bus and one router with a closed list of clients, and nothing more (the maintainer's decision of 2026-12-24,
  which takes back "No message bus, no subscribers" of his decision of 2026-11-17, as his direction of 2026-12-25
  separates it; not built): the bus is one function on the window's thread, one a process, and it gives to the
  router alone; the router is one function, and its two clients are written in that function (EV-12.13). No client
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
3. The ten sound choices on the earcon item: for each, one sound, two kinds, or as it is. The three kinds with two
   sounds were decided on 2026-12-31 (EV-3.3).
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

The event bus and the route, his sitting of 2026-12-24: ten decided, two left open (points 11 and 12; point 12 was
decided on 2026-12-25, point 11 on 2026-12-31). Where a point below is changed by point 35, its last line says so. Nothing of them is built. Sections 11 to 17 hold these points and, marked as proposed, the design around them, which is not his decision
until he has settled it.

8. Whether there is one bus. **Yes, one bus**: one function with a closed list of five subscribers written in code
   (the sounds, the speech queue, the speech record, the log of events, the route), one bus a process, on the
   window's thread; every event carries its window, its asker, its time, its id, and whether it is private or an
   AI's. It takes back "No message bus, no subscribers" of point 1's decision (section 8). Refined by his direction
   of 2026-12-25 (point 20): there is still one bus, one a process, on the window's thread, and the list of what
   receives is still closed and written in code; but the bus now gives to a router, the router's clients are two,
   and four of the five subscribers are the parts of one client, axKit's own handler.
9. Which side of a route listens. **The engine listens**: axKit connects out to 127.0.0.1 on the port he names and
   opens no port. Since 2026-12-31 (point 35) the one app that connects is axNetwork.
10. What bounds a route. **A route's own list of apps**, apart from the permissions and against the recommendation,
    which was the window's own permissions. Each app on the list is added by his hands. Since 2026-12-31 (point 35)
    the list is part of the route's rules in axSettings.
11. Protected apps on a route. **Open**, in his words: "let us come back to this since it is a very important
    question that we need to ensure is thoroughly considered. i will be using it as a screenreader, but it is true
    that i want to be very careful about data in these apps." Until it is decided, nothing of a protected app goes
    on a route: SPEC AX-11.25 stands as it is written, and a protected app (the apps of `docs/axKit/trust.json`;
    axPass, axClipboard and axHelp at that sitting) cannot be put on
    a route's list. To weigh at that sitting: with a separate channel (point 14), the engine would then say nothing
    in those apps. Taken up again on 2026-12-25 and still not decided: point 24 gives a protected event a path of
    its own, which reaches no route, and names the three futures he keeps open. **Decided on 2026-12-31**: never
    (point 24).
12. How axKit knows the real engine: the route's key. **Open** at the sitting, for later ("when we have a bit more
    detail"). **Decided on 2026-12-25**: point 25.
13. How long a route stays on. **A setting, with the secure default**: a setting of the route, whose default ends
    the route at sign-out, to be turned on again after signing in; its other value is until he turns it off, and
    then the first window in front after a sign-in says once that the route is on.
14. The separate channel, with the first route or after. **After**: the first route is in parallel only, and NVDA
    says everything as today; the separate channel is specified with its list of what never leaves NVDA and is
    built once he has heard the route. **Changed on 2026-12-31** (point 35): NVDA can be left out whole, so the
    outside program can be the whole output, speech included, and not only a copy beside the screen reader; and
    nothing gives the words back to a screen reader by itself. A copy beside the screen reader stays possible.
15. What a route sends. **Its own file says it**, in his words: "a route should have a config file that determines
    which data will be sent over it. i am almost thinking it should be something like a templated script that has
    named data for the variables that can get slotted into the string that will be sent." Each route has a file of
    its own in axKit's settings folder, a template whose named fields, the fields of the event's record, are slotted
    into the message; only the fields the template names leave. A new route's template sends kinds and sounds, no
    words. To design before the route is built: the template language, kept plain (named fields, no code) and
    checked against the record's fields, and the rule that private, protected and AI-marked fields obey their bounds
    whatever the template asks. Since 2026-12-31 (point 35) the file is gone: what is sent is said by rows in
    axSettings, by app, kind and field, and the rule stands that only what they name leaves.
16. What the engine may send back. **Only its hello**: any other message ends the route.
17. When it is built. **The bus in layer b, the route at the end of layer d** (`docs/axKit/plan.md`, phase 3):
    nothing is sent until then. Changed by point 30 of 2026-12-25: the route is built after 6.
18. Whether a window's speech record holds only what that window said. **Yes, its own words.**
19. Whether one command turns every route off. **Yes**: in every window. (Its key was to come from the Alt+F family;
    since 2026-12-31 those keys stay without a use until he asks for one, SPEC AX-11.29.) The window's title says that
    it sends while a route is on (the maintainer, 2026-12-31).

The separation, his direction of 2026-12-25. Nothing of it is built. Points 20 and 21 are his words. Points 22 to
29 were eight questions put to him the same day, and each now holds his decision of 2026-12-25; where he decided
against the recommendation, the point says so. Sections 11 to 17 are written to these decisions. Point 30 was
asked later the same day; the sentences it changes are named there and at the head of each section.

20. How the bus and what receives its events are separated. **His direction**, in his words: "our event emission
    system is a single bus and … we should have a clean separation of that from the receiving handler, which for
    our axKit system is meant to play and augment alongside screen readers and would serve as the sibling to my
    friend's engine that might rather take the raw event stream directly after our bus sends the raw packets. So we
    would need to do any sanitizing in our event bus before broadcasting. If you think that an event bus should
    send to a distribution routing node then you could choose to split that up in whatever makes sense, and then
    the router is the place where our queue management screen reader augmentation handler is one client and my
    friend's engine would be another." He also said that the queue management is "beginning to become something
    like a screen reader augmentation tool" that might be hardened "into its own component", with "a clean
    architecture with modular separation". Sections 11 to 17 are written to it. The split into a bus and a router
    was left to the design, and is taken (EV-12.12).
21. What an event says of where it came from. **His direction** of the same day, asked whose command a sentence
    typed to local help produces: "go even more granular with the tagging and consent indication of what happened
    to produce the command and we will handle them with a router for each path". So an event carries its path, each
    step of what produced it, and the consent it carries, and both the sanitizing and the routing go by that path
    (EV-11.11, EV-12.18, EV-14.9). The exact closed lists are point 26.
22. One stream, or two cuts made in the bus. **His decision of 2026-12-25, against the recommendation** (which was
    two cuts, both made in the bus), in his words: "a sanitizer in the bus, another in the router which can have
    differentiated sanitization, and then the receiver can do its own if they want; the bus a single thing that
    preps a canonical event packet, and the router, still protected inside axKit, can apply filters to the packet
    before broadcasting." So the bus makes one canonical packet and applies the base sanitizing, what no client at
    all may have. The router, inside axKit, applies a filter for each client: axKit's own handler is given more
    than an outside engine. A receiver may filter further by itself. The guarantee stays, and is now the router's:
    no outside client is given what the handler alone may have, and a test holds each filter (EV-12.9, EV-12.10,
    section 14).
23. The form of a route's file. **A list of fields** (his decision of 2026-12-25, as recommended): a plain list of
    the packet's fields that this route sends, in place of the text with slots of point 15, whose rule stands,
    that only what the file names leaves (EV-15.7). Since 2026-12-31 (point 35) the list is rows in axSettings.
24. Protected apps on a route, point 11. **Decided on 2026-12-31: never**, to the user's own speech program neither
    ("Never, use a voice inside axKit"). axKit speaks the protected apps itself, with a voice of its own, and
    nothing of them leaves axKit; of the three futures below it is the second, inside axKit, and the other two are
    closed. What stood here before, as history: not decided (2026-12-25), in his words: "manage a differentiated path
    for that info and decide later: either ignore it or an alternative output rendering path managed within axKit
    with appropriate security; or an external program may engage in an authentication protocol to become a
    trusted handler if it proves the data is handed to it with as much protection as inside axKit, only at the
    user's discretion by adding that connection." So a protected event takes a path of its own in the router, a
    class of client of its own, and that path reached no route until he decided. Three futures stayed open: it is
    never rendered outside axKit's handler; a second rendering path managed within axKit, with its own security;
    or an outside program that becomes a trusted handler by an authentication protocol, proving that the data is
    protected there as it is inside axKit, and only where the user adds that connection himself (EV-12.13,
    EV-14.5). Until it was decided, no route was to send at all.
25. How axKit knows the real engine, point 12. **The key, the process, and sealed messages** (his decision of
    2026-12-25, as recommended): a key he carries to the engine once, proved by both sides; the program Windows
    reports at the other end, agreed to by him once; and every message after the proof sealed (EV-15.4). Point 12
    is no longer open. Since 2026-12-31 (point 35) axNetwork is the side of axKit that proves and checks.
26. The closed lists of point 21. **Ten steps, seven consents, and one router table with a row for each path**
    (his decision of 2026-12-25, as recommended): the lists of EV-11.11, and one router whose table has a row for
    each path, not a router in code for each (EV-12.18).
27. Which words an outside packet may carry. **Sort first** (his decision of 2026-12-25), in his words: "sort them
    first and ensure that only sorted words are even sent; not urgent; sequence strategically to avoid redundant
    work". So every place that raises an event says what produced it before any route is built; the route's build
    waits for that; and no `unsorted` value ever leaves a window (EV-14.6, EV-17.6). The sequence is the
    assistant's plan built on his words "sequence strategically", not his decision, and his to change: the sorting
    is not a pass of its own; each place is sorted when its layer of the framework next rewrites it, and what is
    left is sorted before the route (EV-17.16).
28. One connection for each window, or one for all of axKit. **Changed on 2026-12-31: axNetwork holds the
    connection, for all of axKit, and no other window opens one** (point 35; EV-15.3). As decided on 2026-12-25, as
    recommended, and history since: each window connects for itself.
29. Whether the first steps go before layer b's sitting. **Yes** (his decision of 2026-12-25, as recommended):
    steps 1 to 4 of EV-17.16, the tables, the speech queue as a plain class with a clock, the record made at the
    door, and the sanitizing with its cases.
30. Whether the route to an outside engine leaves 6, asked later the same day with the review of the architecture,
    since a route may send nothing until he decides what of a protected app may be heard (point 24). **After 6**
    (his decision of 2026-12-25, as recommended): the outside engine's route, steps 10 to 13 of EV-17.16, is built
    after 6; the bus, the router, the handler and the sorting stay in 6. This changes point 17 and every sentence
    of sections 15 to 17 that placed the route at the end of layer d or settled its detail at layer d's sitting:
    the route has a sitting of its own, after 6, and those sections say so.
31. An eighth consent. **A consent of its own kind for the password** (his decision of the night of 2026-12-25, on
    the design of the origin of a call, against the recommendation that the session's consent serve): a read of
    an unlocked encrypted database by axHelp or axWorkflow, after his master password typed in that program,
    (axHelp alone since 2026-12-31: no workflow reads one) carries a consent named for the password, so that the log tells it from an answer given for a session
    (EV-11.11; SPEC AX-11.25). The id `password` is the assistant's naming, his to change. Point 26's seven
    consents are eight by it.
32. A list gone out of date. **It stays still and says so with one short sound** (his decision of the same
    night, at the sitting on one editor at a time). Its sound is chosen, the double tick (the maintainer, 2026-12-30).
    It is the kind `changed-on-disk`, which is there already, and no new kind is made for it (the table of events
    approved on 2026-12-31); not built. F5 updates the list and keeps his row (`docs/axKit/plan.md`, "The
    sittings before layer a, held 2026-12-25").
33. A request's id. **Not spoken in the quick review** (his decision of the same night, on the outcomes of a
    call): the id of a request, the window's id and a count, stands in the log, in the alert's record and in the
    answer, and on the request's details page; no announcement of the quick review says it.
34. How a route reaches the engine. **Decided on 2026-12-31: through axNetwork, over a WebSocket** (point 35). The
    local apps stay local, since none of them connects. What stood here the same day, as history: the assistant's
    recommendation of a named pipe from each window in place of point 9's connection, so that a local app makes no
    network request (rule 1 of `docs/axKit/apps-of-7.md`). It is not taken.
35. Events out of axKit, and axKit without NVDA. **His decisions of 2026-12-31**, which stand over every earlier text
    of the route. His words: "i need to have the option to completely remove nvda and route everything to a different
    end place including speech and other things currently handled by nvda. i do think it is wise to have each window
    handle its own sanitization as defined by the settings ... axsettings is where all configuration would happen and
    then each window handles events using the rules set by axsettings and then axnetwork handles the actual
    transpoer. i do not think axnetwork needs to do any extra filtering since we will do that in each window."
    - *Three places, one job each.* axSettings holds all the configuration: the rules of which apps, which kinds of
      event and which fields leave, off at first, everything not named staying in, as rows of the schema's own names.
      Each window applies the rules to its own events, in its own process, before anything leaves it. axNetwork does
      the transport alone: it holds the connection to the outside program, adds no filter, and is the one app that
      opens it (points 28 and 34).
    - *NVDA can be left out whole.* Everything can go to another end place, speech included (point 14).
    - *Protected apps never go out* (point 24).
    - *A voice of axKit's own*, in time for every window: "i do think we should eventually have self voicing since we
      will have it for the most sensitive data. i think it should not try to autodetect nvda and should rather just be
      a simple command in every window menu since i think we will still need an axkit menu it sould be in there. i do
      not think we should try to do it by window." So one command in the axKit menu of every window turns the voice on
      or off for all of axKit at once. It is never set for one window, axKit never looks whether a screen reader runs,
      and nothing switches by itself, when the outside program stops neither.
    - *The voice as a standing choice.* "we should also have a self voicing mode that a user to use by default that
      would hide or at least other screenreader software. i am not sure if we could completely hide axkit from
      screenreaders as an option. i think it might be difficult?" Decided: the voice can be the user's standing
      choice, kept over restarts; and NVDA is made quiet in axKit's windows while the voice is on ("let us start with
      the silencing nvda when self voicing mode is on").
    - *The text of the protected apps.* Asked whether, while the voice is on, the protected apps should also stop
      giving their text to screen readers and to every program that uses the same hooks of Windows: "Yes, as a
      separate setting".

    What follows from these is the assistant's reading, his to change, and is marked so where it stands: section 16,
    "axKit without a screen reader". Nothing of it is built; it comes after 6, but for the schema's places, which are
    layer b's.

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
  sentence that names no app, since Windows keeps it with its time), a conversation of axHelp's or axOpen's Add a task that did not start, and AI help's working folder that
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
  landed-on-selected, SPEC AX-8.16; and automation-soon, axOpen's key of a thing to come, whose sound is a recording
  of Windows' own voice saying what the key will soon do, at the maintainer's ask of 2026-12-20: "can you just play a
  stnrhesized speech wab file on thoe keypresses?", docs/axOpen/SPEC.md AS-4.4, `AxKit.Core/Audio/SpokenSounds`; its
  pair add-task-soon went when that key started axList's form Add a task, axList's SPEC TK-10), and two for the three kinds that sound two ways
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
  axChatCloud, axTerminal, axList, axFile and axMedia, has its kind; the raises that name a sound are the places of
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
- **The three kinds with two sounds** (EV-3.3, section 9 point 3): what the maintainer decided on 2026-12-31 is in EV-3.3,
  not built. The other
  inconsistencies noted on the earcon item are places that say words and play no sound, or one sound with two
  meanings; they are met when the words go through the door.
- **EV-6.1, EV-6.3 and EV-6.5**, which are the adapters' (steps 3 and 4).
- **The bus, the router, the augmentation handler and the route** (sections 11 to 17; section 7, steps 5 to 7):
  decided in part on 2026-12-24, on 2026-12-25 and on 2026-12-31, directed in part and proposed in part, as section
  11's first paragraph says; not built. Until each part is built this section stands as it is written, and axKit sends no
  event to any program.

## 11. The event and its packet

Sections 11 to 17 are not built. They hold four kinds of statement, and each requirement says which it is.
**Decided**: what the maintainer decided, with its point of section 9: in his sitting of 2026-12-24 (points 8 to
19), on 2026-12-25 (points 22 to 30) or on 2026-12-31 (points 24 and 35). **Directed**: what he directed on
2026-12-25 (points 20 and 21).
**Proposed**: the design written around those, which he has not decided; it is settled at layer b's sitting
(sections 11 to 14) or, for the route and for axKit without a screen reader (sections 15 and 16), at the route's own
sitting after 6 (point 30) before it is built, and this page changes then. What is marked the assistant's reading
is proposed too.
**Open**: a question he has yet to decide. In a requirement that holds both a decision and a proposal, the word
"Proposed" stands where the proposal begins, and everything after it in that requirement is proposed. The names of
code are proposed throughout: the code that builds a part fixes its names, and this page follows. The maintainer
reviewed sections 11 to 14 on 2026-12-25 and they stood as the frame of layer b's first step, their proposed details
still settled at layer b's sitting; his direction of the same day then separated the bus, the router and the
handler (points 20 to 29).

The path of one event, in five parts, each with one job:

1. **The door** (section 5, built). A window raises a kind. The door makes the record.
2. **The emitter, the bus** (section 12). It stamps the record, applies the base sanitizing (section 14) and makes
   one canonical packet.
3. **The router** (section 12). Still inside axKit. It filters the packet for each client, and gives each its
   view.
4. **The augmentation handler** (section 13). axKit's own client. It plays the sound and gives the words to the
   screen reader, as today, or, once it is built and chosen, to axKit's own voice (section 16).
5. **An engine on a route** (sections 15 and 16). An outside client. It is given the outside view, narrowed in the
   window by the rules of axSettings, and nothing else. The window hands that to axNetwork, which sends it as it is.
   The engine may filter further by itself.

Section 17 holds them: the tables, the checks, and the build in small steps.

What his words of 2026-12-31 changed (points 24 and 35):

- What a route sends was a file of its own; it is rows in axSettings (EV-15.7).
- Each window connected for itself; now no window connects, and axNetwork does for all of them (EV-15.3).
- The end of a protected app's path was open; it is axKit's own handler and voice, for good (EV-14.5).
- The screen reader always received everything, and a separate channel was to give the words back to it; now the user
  can leave it out whole, and nothing switches by itself (EV-15.12, EV-15.13, EV-16.6).

What his words of 2026-12-25 changed in these sections, against the text of the sitting of 2026-12-24:

- The bus no longer gives to five subscribers. It gives to the router alone, and the router has two clients
  (EV-12.2, EV-12.13).
- Four of the five subscribers, the sounds, the speech queue, the speech record and the log of events, are now the
  parts of one component, the augmentation handler, with a contract of its own (section 13). The fifth, the route,
  is the second client.
- What may leave a window is no longer asked by each reader as it reads. It is settled before anything is given,
  in two places inside axKit: the base sanitizing in the bus, and a filter for each client in the router (EV-12.9,
  EV-12.10, EV-14.1; point 22).
- A protected app's event has a path of its own in the router, which reaches no route (EV-14.5; point 24).
- What was given to the screen reader is no longer a record on the bus. It is the handler's own output, kept in the
  handler and never broadcast: an engine is given events, never what axKit's handler made of them (EV-11.6,
  EV-15.17).
- A route sends the raw packet, narrowed to the fields the user names, as a list; the text with slots of point 15
  gives way in its form (EV-15.7; point 23).
- `from`, which had five values, becomes a path of steps and a consent (EV-11.11; points 21 and 26).
- How axKit knows the real engine is decided (EV-15.4; point 25), and no route is built before every place is
  sorted (point 27).
- One correction that is no change of his. Rule 6 of the speech queue said that words said on a control count for
  the 300 milliseconds of rule 4. In the code as built they do not, and the rule is now written as built
  (EV-13.2).

- EV-11.1 **An event is one record.** Proposed: `AxKit.Core/Events/AxEvent`, made at the door when a window raises
  it and never changed afterwards. No client is given the record itself: the bus makes its packet (EV-11.9). A
  sound and its words raised in one turn of the window's thread are two records that share a `moment`.
- EV-11.2 **Every event carries its window, its asker, its time, its id, and whether it is private or an AI's**
  (decided, point 8), **and what produced it and the consent it carries** (directed, point 21, with their closed
  lists decided, point 26; EV-11.11). Proposed: the fields below, their names and their other values, among them
  `manner` with its four values, and `neverLeaves`, `withheldNow` and `protectedApp` as what "private" is. The
  fields are a closed list, each of a closed list of values or plain data. When the record is built the list
  becomes data, `docs/axKit/event-record.json`, held to the record in code both ways (EV-17.3), and
  `docs/axKit/event-record.md` is written from it by a script.

  | Field | Always | What it holds |
  | --- | --- | --- |
  | `seq` | yes | The event's id: a count of this process's bus, from 1, rising by one with each record. |
  | `time` | yes | When it was raised: UTC, with milliseconds. |
  | `moment` | yes | The turn of the window's thread in which it was raised. A sound and the words that belong to it carry the same number. |
  | `app` | yes | The app, by its name: `axFile`. |
  | `window` | no | The window that raised it, by its id. Every window has one, whether or not it is on any list of axKit Tools; a window that is on such a list is listed under the same id. Absent only for an event raised before its window exists (the sound of a window opening at a start). |
  | `kind` | yes | The kind, by its id (EV-3.2). |
  | `class` | yes | The class the kind is in, one of the six of `families.json`, in its order. |
  | `path` | yes | What produced it: the steps from what started it to this event, in order, each of the closed list of EV-11.11. `unsorted` alone where the place has not said. |
  | `consent` | yes | The consent it carries, one of the closed list of EV-11.11. |
  | `source` | no | What started it, one of the actions of `families.json`. It is read off the first step of `path` by the table of steps and is never raised apart. Absent while the path is `unsorted`. |
  | `asker` | no | For an event that a request through an outside door caused: the asker, by its door and never by its word (SPEC AX-11.17). Absent for the user's hands. |
  | `sound` | no | The sound, by its name (`EventSound`). |
  | `soundState` | with a lasting sound | `start` or `stop`, for the two sounds that last; with the chords, which chord and how many things run; with a window opening, the window's type. |
  | `words` | no | The words, as the place wrote them (EV-5.3): axKit's own wording, with whatever content of the user's, of a program's or of an AI's the place says as it is (a row's name, a line of a reply). Never a word of a program's protocol (EV-3.1). |
  | `interrupt` | with words | Whether the words cut off what the screen reader is saying. |
  | `manner` | with words | How they are to be said, one of four: `window` (by the window's speech queue), `ahead` (joined in front of what comes next), `control` (at once, on a control), `behind` (said in front, or given as a Windows notification from behind, SPEC AX-7.3e). |
  | `from` | with words | Who wrote the words: one step of the same closed list (EV-11.11). `fixed` for fixed words of axKit's code and its tables; `hands` where they hold content of the user's (a row, a name, a text); `program` where a program under an access layer that is no AI wrote them (a shell's output); `model-local` or `model-cloud` where a language model wrote them, or may have (the replies of an agent under an access layer are a model's, never `program`); `retrieval` for text found in a document; `door` for text a program at an outside door gave; `unsorted` where the place has not said. |
  | `neverLeaves` | no | True where the place says these words never leave the window, whatever is on: the word said before a question, anything of a secret, a withheld notice's own words (EV-14.4). |
  | `recordedAs` | no | The shorter words the recent actions keep in their place (SPEC AX-7.3d). Never leaves the window. |
  | `lines` | no | For a reply's lines spoken: the ids of the lines of the conversation's model. |
  | `protectedApp`, `withheldNow`, `putAway`, `readableNow`, `recordsWords` | yes | The window's facts as the event was raised: its app is a protected app (SPEC AX-11.25); a notice withheld from programs is open or the window is on a place of axKit's own folders; the window is put away; programs may read this window now (SPEC AX-11.18, Read, with Ask; until those are built, the app's switch "axKit Tools can read" and a sensitive window's door); the window records its announcements for a report (`docs/axKit/reports.md` RP-4.2). |

- EV-11.3 **Words that may be an AI's are marked as an AI's.** Proposed. An event is an AI's where a step of its
  `path`, or its `from`, is one of the steps judged as an AI's (EV-11.11): a language model, local or cloud, and a
  program at an outside door, since axKit cannot know what stands behind one (SPEC AX-11.16). The replies of an
  agent under an access layer are a model's, never `program`. The mark `ai` is set from them in the bus (EV-14.6),
  never by a client. For what axKit Tools and a report may have (section 14), `unsorted` is judged as `hands`: a
  place that has not said who wrote its words is taken to hold the user's content. No `unsorted` value ever leaves
  a window (decided, point 27): every place is sorted before any route is built, and a packet that still holds
  the value is given to no route (EV-14.9), so that no words that may be an AI's leave without their mark. The
  places are sorted as their kinds are, place by place (section 10, "Left for the later steps"). Proposed, the
  assistant's plan built on point 27: each when its layer of the framework next rewrites it, and the rest before
  the route (EV-17.6, EV-17.16).
- EV-11.4 **Every event names its window** (decided, points 8 and 18). Proposed: a process with one window gives it
  by itself; in a process with two (axTemplate's launcher and its browser) each raise names its own. No client and
  no part of the handler takes one window's event for another's.
- EV-11.5 **An event is raised whether or not its sound is on.** Proposed. The switches that turn a sound off
  (chimes, ticks, entry sounds, the sound of a window opening) are asked by the sounds (EV-13.1), so that every
  other part, and every client, still learns that a list was entered. Built with the switches as a column of the
  sounds' table (section 10, "The switches"). What is not an event stays out (EV-5.6).
- EV-11.6 **What was given is a record too.** Proposed, and changed by the direction of 2026-12-25: it is the
  handler's own output, kept in the handler with a count of its own (EV-13.14). It is not on the bus and is never
  broadcast, so no engine is given it (EV-15.17). It holds: its count, its `time` and `window`; the `seq` of each
  event it was made of; the words as given, joined; whether they interrupted; where they went, one of
  `screen-reader`, `notification`, `none`; with `none`, why, one of a closed list (the user turned these words
  off, SPEC AX-7.3c; the window is put away; older than the last four before the window's first activation; taken
  back; no window; a sound while the sounds are muted; axKit speaks through the user's speech program, EV-15.13);
  and the strictest marks of the events it was made of (EV-11.10). Once axKit's voice is built, where words went has
  a fourth value, `voice`. The marks "Not spoken: " and "Notified: " in what a window said are
  written from it and stay word for word.
- EV-11.7 **What an event never holds.** Proposed: a word of an outside program's protocol (EV-3.1); a secret, or a
  character of one; a path, a title or a name beyond what its words say; the content of a field; a picture; a key
  the user pressed. What the user types is no event in 6: the screen reader echoes it. For the day it is raised, the
  schema has a place for the typed character as something heard (EV-16.12), never for the key, and in a field that
  hides what is typed it never says which character.
- EV-11.8 **The format has a number**, 1. Proposed. It is the packet's `v`. A new field does not change it; a
  changed meaning does. A reader passes over a field it does not know.
- EV-11.9 **One canonical packet for each event** (decided, point 22: "a single thing that preps a canonical event
  packet"; directed, point 20: "raw packets"). The bus makes it, and it is the same whoever is given it later.
  Proposed: `AxKit.Core/Events/EventPacket` holds the event's fields as the base sanitizing left them (EV-14.9),
  the format's number `v`, and the marks of EV-11.10. It is never changed after the bus made it: the router's
  filter for a client makes that client's view from it and leaves the packet as it is. The view of an outside
  client is a type of its own, `AxKit.Core/Events/OutsidePacket`, with only the fields that may be in it, so that
  the compiler refuses the canonical packet where a route's code wants its view.
- EV-11.10 **The marks are set in the bus, and the router's filters read them.** Proposed. The bus sets, on the
  canonical packet: `ai` (EV-11.3); `privacy`, one of `plain`, `private`, `protected`, where `private` is an event
  with `neverLeaves` or `withheldNow` and `protected` is an event of a protected app
  (EV-14.5); `programsMayRead`, yes or no, whether a program reading what this window said may be handed these
  words (EV-14.2); and `reportKeeps`, one of `words`, `recorded`, `nothing`, what the recent actions of a report
  may keep (EV-14.7). The router's filter for an outside client sets one more, on that view alone: `withheld`,
  true where the filter took the words out, so that an engine learns that words were said and not which. No
  filter, no part of the handler, no reader behind it and no route works out an event's facts for itself: each
  reads the marks.
- EV-11.11 **The path and the consent** (directed, point 21: what happened to produce it, and the consent it
  carries; the two closed lists decided, point 26). Each list becomes data in `event-record.json`.

  The steps of a path, ten. A path is one or more of them in order, from what started it to the event. A sentence
  he typed to local help that a rule read into a command is `hands`, then `rule`.
  1. `hands`: the user's own key, menu pick, or text typed by him.
  2. `fixed`: axKit's own code and tables: a fixed sentence, a fixed rule of the code, a timer, a watch.
  3. `rule`: a rule read a sentence into a command or an answer (local help's rules of intent). No model.
  4. `retrieval`: text found by a search of documents (local help's retrieval over the guides). The text is the
     document's.
  5. `model-local`: a language model on this computer, or on the local network the user named (axChatLocal's
     server).
  6. `model-cloud`: a language model reached over the network through a program (Claude Code).
  7. `program`: a program under an access layer that is no AI (a shell, KeePassXC's tool).
  8. `door`: a program at an outside door of axKit (axKit Tools, the API, its command line), whatever it calls
     itself.
  9. `workflow`: a workflow's run (axWorkflow).
  10. `windows`: Windows, or another program's act that axKit watches (a copy in any program, a file another
      program changed, a sign-out).

  And `unsorted`, where the place has not said. Judged as an AI's: `model-local`, `model-cloud` and `door`.

  The consents, eight (seven by point 26; the eighth by point 31):
  1. `own`: his own act. No consent is needed.
  2. `asked`: he answered a question or an alert for this very act.
  3. `session`: an answer he gave for the session covers it.
  4. `stored`: a stored permission, box or role covers it (SPEC AX-11.18).
  5. `lock`: the consents of a locked workflow cover it (SPEC AX-11.27).
  6. `password`: his master password, typed in axHelp, covers it: a read of an unlocked
     encrypted database by axHelp, the one program that reads one (SPEC AX-11.25). It is never the consent of a session.
  7. `none`: nothing of his was asked or covers it: what a program does by itself, its output, its question
     arriving.
  8. `unsorted`: the place has not said.

  The door takes the path and the consent from the command that runs, where one does (layer a's one record of a
  command carries its origin), and from the model's line, where an adapter filled it (EV-4.2); a place names its
  own only where neither holds. A step or a consent is never taken from anything a program says of itself (SPEC
  AX-11.17).

## 12. The emitter and the router

### The emitter: the bus

- EV-12.1 **One function** (decided, point 8). Proposed: `EventBus.Publish` in `AxKit.Core/Events` is the one
  place an event goes from the door to anything else. The door's calls (`Raise`, `Say`, `SayOn`, `SayAhead`, `SayOrNotify`,
  `Working`, `BackgroundRunning`, `TurnDoneThroughMute`, `WindowOpened`) each make the record and call it; nothing
  else calls it.
- EV-12.2 **The bus gives to the router and to nothing else** (directed, point 20; it changes point 8's "five
  subscribers written in that function's body"). The bus knows no client: it names no sound, no speech, no screen
  reader and no route. What the sitting called the five subscribers stand behind the router: four are the parts of
  the augmentation handler (section 13), and the fifth is the route (section 15). The list of what receives stays
  closed and written in code (EV-12.13).
- EV-12.3 **Nothing is lost inside the process.** Proposed. Every raise is exactly one record and exactly one
  packet, and the handler is given every one. A client's fault is caught by the router, logged once by the
  client's name, and is never another client's loss or the window's end.
- EV-12.4 **The same order for every client.** Proposed. Publishing is synchronous on the window's thread. A record
  published while a packet is being delivered (an event the window raises from inside a client's call) waits until
  the packet in hand has been given to every client, and then goes in its turn; `seq` is the order.
- EV-12.5 **The window's thread never waits** (root rule 3). Proposed. The bus reads and writes nothing. A client
  that writes a file or a connection takes the packet into a queue of its own and returns; a thread of the pool
  writes.
- EV-12.6 **One bus a process, on the window's thread** (decided, point 8). Proposed: there is no bus between
  processes; one process's events are ordered by `seq`, two processes' by `time`. One thing alone crosses from one
  axKit process to another: what a window has already filtered for a route, handed to axNetwork (EV-12.19).
- EV-12.7 **The bus never.** Proposed: it never plays a sound, speaks, decides whether an event is heard, knows or
  counts its clients, changes a record, keeps a record or a packet, or carries anything back to the place that
  raised it.
- EV-12.8 **The move changes nothing a user hears, and sends nothing.** Nothing is sent to any program until the
  route is built, after 6 (decided, points 17 and 30): the bus and the router by themselves send nothing.
  Proposed: the sounds play where they played and the words go when they went; every app's window scripts,
  unchanged, and a pass with NVDA hold it.
- EV-12.9 **Sanitizing in three places, each with its own job** (decided, point 22, which takes the place of "any
  sanitizing in our event bus" of point 20: "a sanitizer in the bus, another in the router which can have
  differentiated sanitization, and then the receiver can do its own if they want").
  1. In the bus, the base sanitizing: what no client at all may have is never in the packet, and the packet is
     marked. It is the same for every client, because the bus knows none.
  2. In the router, a filter for each client: what that client may have of the packet. It differs by client.
     axKit's own handler is given more than an outside engine.
  3. In a receiver, whatever it does further by itself: an engine may drop what it does not want. This third place
     can only take out. It is no part of axKit's guarantee.

  The user's rules (EV-15.7) belong to the second place: the window applies them, after the filter's own bounds and
  before anything leaves its process (decided, point 35). axNetwork is no place of sanitizing: it filters nothing.

  Proposed: the first two are pure functions of `AxKit.Core/Events/EventSanitizer` (section 14), `Canonical`,
  called by `Publish` alone, and `ViewFor`, called by `Deliver` alone. Both run inside axKit, in the window's own
  process, before anything is given to a client.
- EV-12.10 **No outside client is given what the handler alone may have** (decided, point 22, that this guarantee
  stays and is the router's). Proposed, how it holds:
  1. The handler is still given everything. The word before a question, a sentence that names a password's
     entry, and every word of a protected app reach it in full, and through it the user, by the screen reader or by
     axKit's voice: SPEC AX-11.25 keeps them from programs, not from the user.
  2. A route is never handed the canonical packet. It is handed its view, which is a type of its own with no place
     for a field the handler alone may have (EV-11.9), and the router makes that view by the filter before it
     calls the route (EV-12.14).
  3. The filter of each client is tested cell by cell, each field against each mark (EV-17.5), and a check over
     every app's run fails on an outside view that holds what a bound withholds (EV-17.14).
  4. Root rule 11 holds in the bus: the mark of an AI's words is set there, on the canonical packet, so that the
     handler can say what is an AI's, and the outside filter lets an AI's words through only with it (EV-14.6).
  5. SPEC AX-11.25 holds in the router: a protected app's event takes the protected apps' path, which reaches no route,
     so that not even the moment of the event reaches a program (EV-14.5).
- EV-12.11 **What the bus does with one event, in order.** Proposed. One: it stamps it, `seq` from its count,
  `time` from the clock, `moment` from the door's count of turns. Two: it applies the base sanitizing and makes
  the canonical packet. Three: it hands the packet to the router, once. It asks nothing of the router and is told
  nothing back.

### The router

- EV-12.12 **One function** (directed, point 20: a distribution node, left to the design, and taken). Proposed:
  `EventRouter.Deliver` in `AxKit.Core/Events`, beside the bus, since no file of `AxKit.Core` can call one of
  `AxKit.Forms` (root rule 4). The bus calls it and nothing else does; nothing calls a client but it.
  Why it is split from the bus: they are two jobs with two kinds of fault. The bus answers for what the one
  packet holds, and its test is a pure function with no client. The router answers for who is given what of it,
  and that none can hold another back; its tests are the filters, cell by cell, and stand-in clients.
- EV-12.13 **A closed list of clients, two, written in that function's body, and two paths** (decided, point 8,
  that the list is closed and in code; directed, point 20, that axKit's handler is one client and the engine
  another; decided, point 24, that a protected event takes a path of its own). One: the augmentation handler. Two:
  the routes. The plain path gives a packet to the handler, and then to the routes. The protected apps' path, for a
  packet whose `privacy` is `protected`, gives it to the handler and to no route, for good (decided, point 24).
  axKit's voice is no third client: it is a place the handler gives its words to, as the screen reader is (EV-16.13).
  No client is added at run
  time, by a setting, by an app or by a file; a third is a line someone wrote there, with its row in
  `docs/axKit/event-clients.json` and its section here. The rules of a route (EV-15.7) add no client: they say what
  a route that the user made by his hands sends.
- EV-12.14 **Each client is given its own view, made by its own filter, and never the packet of another**
  (decided, point 22: the router "can apply filters to the packet before broadcasting"). Proposed. The handler's
  filter takes nothing out: the handler stands where the window's own speaking stands today. The outside filter
  makes an `OutsidePacket` by the rules of EV-14.9. A route's code takes `OutsidePacket` and cannot name the
  canonical packet or the event: the compiler refuses it, and a test over the sources holds it (EV-17.12). The
  outside view is made only while a route is sending in that window, or in a test run (EV-17.14); with neither,
  no outside view exists anywhere.
- EV-12.15 **The order is fixed: the handler first.** Proposed. The handler is called at once, on the window's
  thread, so that the sound plays and the words go at the very moment they do today. Then the routes.
- EV-12.16 **No client holds the window's thread, or another client** (root rule 3). Proposed. The handler reads
  and writes nothing on that thread: its log is written on the pool (EV-13.9). A route takes its view into a
  queue of its own, of a fixed length, and returns (EV-15.10). A slow, a dead or an absent engine costs the
  window's thread that one step, and costs the handler nothing. A client's fault is caught at its call (EV-12.3).
- EV-12.17 **No queue in the router, and no pressure back.** Proposed. The router holds no packet. It never waits
  for a client, never keeps a packet for a client that is not ready, never gives one a second time, and never
  slows the bus. A client that cannot keep up drops by its own rule and counts what it dropped (EV-15.10); the
  handler's speech queue keeps and joins by its own rules (EV-13.2).
- EV-12.18 **Routing is by the packet's marks and its path, never by its words** (directed, point 21: "a router
  for each path"; decided, point 26: one router whose table has a row for each path, not a router in code for
  each). Proposed: `event-clients.json` holds that table. For each step of a path and each value of `privacy` it
  says which clients are given the packet, and by which filter: the handler every one; a route those that the user's
  rules name and no other (EV-15.7), and never a protected one. The router reads of a
  packet its window, its app, its marks and its path. It never reads words: a filter takes words out by a mark,
  never by what they say.
- EV-12.19 **What crosses the process boundary.** Only an outside view, already narrowed by the user's rules in the
  window's own process, and only to axNetwork (decided, point 35). Proposed: it goes over the proved channel, sealed,
  and axNetwork sends it on to 127.0.0.1 alone, after the proof of EV-15.4 and sealed again (section 15). The
  canonical packet never leaves the process: not on a pipe, in a window message, on the hand-over, on a socket or in
  a file. What the handler keeps of it leaves
  only by the handler's own bounded doors: the log of events, a kind and a time (EV-13.9); what a window said,
  read through axKit Tools under its mark (EV-14.2); the recent actions of a report, under theirs (EV-14.7).
- EV-12.20 **The router never.** Proposed: it never changes or keeps the canonical packet; sets or changes a mark
  of the bus; reads words; decides whether something is heard; gives a client a view made by another client's
  filter; gives a route a protected packet; adds, removes or reorders a client; or carries anything back to the
  bus or to the place that raised the event.

## 13. The augmentation handler

axKit's own client, the first of the router's two. What this section says is what is built in 6, where the screen
reader is always there; what changes in it when the screen reader is left out is section 16, "axKit without a screen
reader". It is the component that plays and speaks alongside the screen
reader: what the direction of 2026-12-25 calls the queue management and screen reader augmentation handler, to be
hardened into a component of its own (point 20). It has four parts, which the sitting of 2026-12-24 decided as
subscribers (point 8): the sounds, the speech queue, the speech record and the log of events. This section is its
contract first, then its parts.

### Its contract

- EV-13.12 **Its name and its home.** Proposed. The component is the augmentation handler. Its deciding is pure
  code with no window, in `AxKit.Core/Events` with the record and the bus: `AxKit.Core/Events/AugmentationHandler`,
  and beside it `AxKit.Core/Events/SpeechQueue`, `AxKit.Core/Events/SpeechRecord` and the choice of a sound from
  the one table. Only what touches the devices and the screen reader is in `AxKit.Forms`: `AugmentationOutput`,
  which carries each output out through `Sounds`, `Announcer` and `BackgroundNotice`, holds the timers, and tells
  the handler the window's facts. Since `AxKit.Core` names nothing of `AxKit.Forms`, a window hands its handler,
  when the window is made, the one function of `AugmentationOutput` that takes an output. One handler a window.
- EV-13.13 **Its inputs, a closed list of four.** Proposed.
  1. A packet, from the router: the handler's view, which is the whole canonical packet.
  2. The time. The handler reads no clock: it is told the time with every input, and at each wake it asked for.
  3. The window's facts that change with no event: it was activated; where its focus is, looked at every tenth of
     a second while words wait for the first activation; it was put away or brought up; a notice opened or closed;
     a switch of the user's changed (the switches of the sounds; Say why a command is refused; Keep a log of
     events).
  4. Two commands of the window: take back words that still wait (rule 9), and give the last utterance with its
     moment (rule 10).
- EV-13.14 **Its outputs, a closed list of six, each plain data.** Proposed.
  1. `play`: a sound by its name, or a lasting sound's start or stop with its numbers.
  2. `speak`: an utterance, whether it interrupts, and where it goes: the window, the notice, or a control.
  3. `notify`: words for a Windows notification.
  4. `kept`: words not said because the window is put away, handed to the app (rule 1).
  5. `log`: a kind and a time, for the log of events.
  6. `given`: the record of what was given, or was not and why (EV-11.6), which the speech record keeps.

  With them it says when it wants to be woken next. It does nothing else: an output is data until
  `AugmentationOutput` carries it out.
- EV-13.15 **Its states.** Proposed. Of the speech queue, a window is in exactly one of four: `put away` (it says
  nothing); `before activation` (it keeps the last four); `settling` (activated, and waiting for its second in
  front and for the focus to stand still, three seconds at most); `open`. While `open` it is `idle`, or `joining`
  with a wait that runs from the first piece. Of the sounds: muted or not; the working music on or off; which
  chord of background work. A notice that shows is a fact that says where an utterance goes, and is no state of
  the queue. The states and the moves between them are data (`augmentation.json`, EV-17.11).
- EV-13.16 **What it never does.** Proposed; it gathers EV-13.4 with the rest. It never: reads a clock, a file, a
  setting or a control itself; opens a connection or a pipe; names a route, or asks whether one exists (how axKit
  speaks, EV-16.11, comes to it as a fact of its third input); works out what may leave, since the marks are the bus's (EV-11.10); changes a packet; calls
  the bus, the router or the door; says words that no event carries; plays a sound that no kind has in the table;
  speaks on a plain arrow key; moves the focus or the caret; gives one window's words on another window; holds
  words back for a length of time the user would have to reason about.
- EV-13.17 **It is tested alone, with a clock and no window.** Proposed. A test gives it packets, times and facts,
  and compares its outputs with a kept list (EV-17.4, EV-17.13). The two tests that today read a window's waiting
  words through reflection read the handler's state in their place.
- EV-13.18 **A second handler of the same kind could stand beside it** (root rule 12's spirit). Proposed. The
  contract is the whole of what a handler is: it is given packets, times and facts, and it gives outputs of the
  closed list. One that rendered the same packets another way, a display for the eye, would be a third client: a
  line in the router with a filter of its own, a row in `event-clients.json`, a contract of its own in a section
  here, and tests of its own against the same kept packets. None is planned: axKit's voice is an output of this
  handler and no second one (EV-16.13). The engine is its sibling
  outside the process (section 15): it is given the same events in the outside view, and makes of them what it
  will.

### Its four parts

- EV-13.1 **The sounds** (a subscriber: decided, point 8; a part of the handler: directed, point 20). Proposed: the
  kind's sound is played from the one table (EV-5.2) at the moment the packet is given, and the switches that turn
  a sound off are asked there: one column of that table, the switch's name in the settings store. A sound that the
  mute holds back is a record of what was given, to no one, with why. A sound is given to a kind only by the
  maintainer's ear (EV-5.7).
- EV-13.2 **The speech queue** (a subscriber: decided, point 8; a part of the handler: directed, point 20).
  Proposed: one a window, `AxKit.Core/Events/SpeechQueue`, a plain class that is told the time, takes
  packets with words and gives utterances; `AugmentationOutput` gives each utterance to the screen reader as one
  UI Automation notification (`Announcer`), "most recent" when it interrupts and "all" when not. Its rules, each
  as it is heard today, and none changed by any of this:
  1. A window put away says nothing; the app is handed the words to keep what matters (words said ahead are not
     handed on).
  2. Before the window's first activation the words wait, the last four only, and are said as one utterance once
     the window has been in front for a second and its focus has stood still for 0.7 seconds, three seconds at
     most; it interrupts when any of them would have (SPEC AX-7.3).
  3. Words that interrupt go at once, with what waited joined in front of them.
  4. Words that do not interrupt are joined to what waits, or wait, when the utterance before went less than 300
     ms ago; the wait runs from the first piece and is never begun again, so that a steady trickle is said every
     third of a second. The pieces are joined as `SaidTogether` joins them.
  5. Words said ahead wait to be joined in front of the next words, interrupting ones included, and are said alone
     when nothing follows.
  6. Words of the manner `control` go at once on their control and are not joined. They do not count for rule 4:
     its 300 milliseconds run from the window's own utterances alone. They are kept as the last utterance, for
     rule 10. This is the code as built; the text of 2026-12-24 said that they count, and was wrong.
  7. Words of the manner `behind` are said as rule 3 while the window is shown with the focus in it; otherwise they
     are given as a Windows notification (SPEC AX-7.3e). In release 6 a hidden window gives none: axInbox tells of its
     questions, its failures and that it is done (the maintainer, 2027-01-01; `EventTable.PassedOnWhenHidden`).
  8. While a notice shows, an utterance goes on the notice.
  9. What still waits can be taken back by the window, for speech the user's own key ends.
  10. The handler keeps the window's last utterance, on any of its controls, with its moment. After an Enter held
      in a text is let go, the window raises that utterance again as an event, interrupting, its words alone (SPEC
      AX-6.4).

  The numbers are internal and order speech only; none is a setting. They are 300 milliseconds, one second, 0.7
  seconds, three seconds, the last four, and the look every tenth of a second, each found in a pass with NVDA and
  each pinned by a test (EV-17.4).
- EV-13.3 **Every utterance is a record of what was given** (EV-11.6). Proposed. So is every event's words that
  were not given, with why.
- EV-13.4 **What the speech queue never does.** Proposed: speak on a plain arrow key (SPEC AX-7.3); move the focus
  or the caret; say words that no event carries; give one window's words on another window; hold words back for a
  length of time the user would have to reason about.
- EV-13.5 **What the screen reader reads by itself is no event in 6.** Proposed, and as it stands today; the schema
  has a place for each of these from the start, and they are raised after 6, so that axKit can be heard with no
  screen reader (EV-16.12): the focus as it
  lands, a control's name and value, a list's selection, a menu, a typed character, a window's title. axKit shapes
  it (a name is an instruction; a question is the name of the control the focus lands on) and never routes it,
  records it as said, or silences it. So no packet holds it and no engine is given it. One exception is a record:
  a list's resting row sent again after a burst of keys (SPEC AX-7.14) is an event of the kind `landed` whether it
  goes as a focus event or in axKit's own words.
- EV-13.6 **A question's and a notice's words are data of their event.** Proposed, decided nowhere yet, and settled
  at layer b's sitting. The event of a request that arrives (`program-asks`, `ai-asks-to-run`, `notice-by-itself`,
  `late-notice`) carries the request's name, its text and its answers as fields of the record, though the screen
  reader reads them from the focus and the speech queue says only the word before them. They are in the canonical
  packet, and so in the handler's view. They are in an outside view only as section 14 allows: there they obey the
  same bounds as all other words, whatever a rule of a route names (EV-14.6). Built with the notices and forms of
  layer b.
- EV-13.7 **The speech record holds a window's own words** (decided, point 18): what that window said, and nothing
  another window of the same process said. Proposed: it keeps the records of what was given (EV-11.6), each with
  its marks. What of it a program is handed through axKit Tools (`axkit_window_said`) or as a command's answer is
  bounded as it is today (SR-34): by the mark `programsMayRead` that the bus set (EV-14.2), and by the window's
  gate at the moment of the reading. No reader works the bound out for itself.
- EV-13.8 **The recent actions**, for a report (`docs/axKit/reports.md` RP-4.2). Proposed: they are kept by the
  speech record, by the mark `reportKeeps` that the bus set (EV-14.7): an event's `recordedAs`, or its words, or
  nothing; fixed words alone for a sensitive app (SR-91).
- EV-13.9 **The log of events** (a subscriber: decided, point 8; a part of the handler: directed, point 20) stays
  as decided on 2026-11-25 (section 9, point 5; section 10): the local time and the kind's id, one kind once in a
  turn, off until the user turns it on, on this computer alone, never a word, a window, an app or a `seq`.
  Proposed: the handler gives a `log` output, and `EventLogger` writes it on the pool, as today.
- EV-13.10 **The automation channel**, in a run alone, a test's or one of axWorkflow's, for which the channel
  ships (SR-35; decided on 2026-12-25 and not built: a test run that is counted as the user's hands exists only in
  a Test build, SPEC AX-11.17). Proposed: it is no client of the router. It
  reads the handler's outputs, every one, as one timeline, each with its kind, beside the focus and the values it
  watches; a script can expect an event by its kind (EV-5.5). In a test run it is also given each outside view,
  so that a script can expect what would leave a window (EV-17.14).
- EV-13.11 **The conversation's text is no client.** Proposed, and as it stands today. An adapter fills the model
  (EV-4.2), the view reads the model, and the window raises kinds from the model's changes. Nothing puts a line
  into a conversation from the bus or the router.

## 14. Sanitizing: what of an event leaves, and for whom

It is done in two places inside axKit, before anything is given to a client (EV-12.9; decided, point 22): the base
sanitizing in the bus, the same for every client, and a filter in the router for each client. The text of
2026-12-24 had each reader ask one function as it read. The rules are the same ones; they now run before the
giving, and each rule says in which of the two places it runs.

- EV-14.1 **One table answers for every client, and one class holds its two functions.** Proposed:
  `AxKit.Core/Events/EventSanitizer`, pure. `Canonical` is the base sanitizing: from the event and the facts it
  carries (EV-11.2) it makes the canonical packet and sets its marks (EV-11.10). `ViewFor` is the router's filter:
  from the packet, its marks and the client, it makes that client's view, or none. For the readers that stand
  behind the handler, a program that reads what a window said and the recent actions of a report, the bus sets a
  mark and the reader obeys it. No client, no reader and no route asks the window for itself, and none reads an
  event's facts to decide again.
- EV-14.2 **To a program through axKit Tools or the API**, as it stands, and proposed only in that the one function
  holds it. The mark `programsMayRead` is yes only for an event raised while programs may read that window
  (`readableNow`: SPEC AX-11.18, Read, with Ask; until those are built, the app's switch "axKit Tools can read",
  `docs/axKit/mcp.md` MC-6.1, and a sensitive window's door, MC-4.6), and that no bound of EV-14.4 holds back.
  Since the mark is set as the event is raised, words raised before the reading was allowed are not handed on
  when it is allowed later (SR-34). The window's gate still judges each reading at its own moment.
- EV-14.3 **To a route** (decided, points 10, 15 and 35): only an event whose app and whose kind the user's rules
  name, and of that event only the fields they name (EV-15.6, EV-15.7). The rules are apart from the
  permissions of EV-14.2, and the window itself applies them. Proposed: they only narrow. The bounds of EV-14.4 to
  EV-14.6 are the router's outside filter and run first:
  the outside view never holds what they withhold, so no rule can ask for it. Nothing raised before
  the route was sending in that window is sent (EV-15.9).
- EV-14.4 **Private, protected and AI-marked fields obey their bounds whatever a route's rules ask** (decided,
  point 15). Proposed, what the bound on words is, and until the route's sitting settles it the least the outside
  filter withholds; how these words are heard when the engine is the whole output is EV-16.15. Never to a program, by
  any door or any route, whatever is on or named in a rule: words
  marked `neverLeaves` (the word said before a question, anything of a secret, a withheld notice's own words);
  words raised while a notice withheld from programs is open, or while the window is on a place of axKit's own
  folders (`withheldNow`; SR-106, MC-7.0a); a secret or anything read from one (SR-81; a secret as SPEC AX-11.21
  defines it); the `recordedAs` words; and what Read never gives a program (SPEC AX-11.18): command lines the user
  typed, folder lists and agreements. Of such an event the outside view holds its kind and its sound, never its
  words, and says `withheld`.
- EV-14.5 **A protected app's events take a path of their own, which reaches no route, ever** (decided, points 11,
  24 and 35: "Never, use a voice inside axKit"). What a protected app (the one list of them is
  `docs/axKit/trust.json`)
  holds, shows and says reaches no program (SPEC AX-11.25), and the engine is a program (EV-15.5), the user's own
  speech program among them. So nothing of a protected app's
  window goes on any route: no kind, no sound, no word and no moment. axKit's own handler alone renders it: through
  the screen reader, as today, or by axKit's own voice where axKit does without one (EV-16.11). Proposed, how it is
  held, three times: the
  bus marks such a packet `protected`, and the router's protected apps' path gives it to the handler and to no route
  (EV-12.13); no rule of a route can name a protected app; and its window hands nothing to axNetwork (EV-15.3).
  axChatLocal, closed today as a sensitive app, is judged in the same way until it joins axAI
  (the assistant's reading, his to change). What a protected app gives a program through
  axKit Tools is AX-11.25's, and until that is built MC-4.6's.
- EV-14.6 **Words an AI wrote leave with their mark, only sorted words leave, and a notice's words obey the same
  bounds.** That AI-marked fields obey their bound whatever the rules ask is decided (point 15), and that only
  sorted words are sent (point 27). Proposed, what the bounds are. The bus sets `ai` on every event whose path or
  whose words may be an AI's (EV-11.3). In an outside view such words stand only with the mark, whether or not the
  route's rules name it. A packet that holds the value `unsorted`, in its path, its consent or its `from`, is
  given to no route at all: the value never leaves, and since every place is sorted before any route is built,
  this rule is the last hold and not the working one. The words of a question and of a notice are data of their
  event (EV-13.6) and obey the same bounds as all other words, the private and the AI-marked.
- EV-14.7 **To a report.** Proposed: the mark `reportKeeps`, as RP-4.2 and SR-91 say; this section moves their rule
  into the one function and does not change it.
- EV-14.8 **A new client, or a new reader.** Proposed: it is a new filter and new rows of the table, with their
  tests, before it is given one event.
- EV-14.9 **The rules, in their order, as data.** Proposed. `docs/axKit/event-sanitizing.json` holds them: each
  with its id, its place (the bus, or the router with its client), when it holds (a fact, a field, a mark, a step
  of the path or a consent), what it does (a mark set; a field taken out; no view), its reason and its
  requirement. The two functions are held to the table both ways (EV-17.5).

  The base sanitizing, in the bus, the same for every client:
  1. SZ-1. The packet has no place for what no event may hold (EV-11.7): a secret, a field's content, a key
     pressed, a word of a program's protocol.
  2. SZ-2. A value that is not of its closed list, a step, a consent or a manner, becomes `unsorted`, and is logged
     once as a fault of the place. The handler still speaks it; nothing with `unsorted` leaves (SZ-8).
  3. SZ-3. `ai` is set, from the path and from `from` (EV-11.3).
  4. SZ-4. `privacy` is set: `protected` for a protected app's event; `private` for
     `neverLeaves` or `withheldNow`; else `plain`.
  5. SZ-5. `programsMayRead` is set (EV-14.2), and `reportKeeps` (EV-14.7).

  The router's filter for the handler:
  6. SZ-6. Nothing is taken out.

  The router's filter for a route, the strictest first:
  7. SZ-7. `protected`: no view. The packet is on the protected apps' path (EV-14.5).
  8. SZ-8. `unsorted` anywhere in it: no view (decided, point 27).
  9. SZ-9. `private`: the words, and a question's or a notice's data, are taken out; `withheld` is set.
  10. SZ-10. `ai`: the words stay only with the mark.
  11. SZ-11. Never a field of an outside view, for any event: `recordedAs`, `neverLeaves`, `lines`, the marks
      `programsMayRead` and `reportKeeps`, and the window's facts but one. `putAway` stays, so that an engine can
      keep silent for a window put away, as axKit's handler does.
  12. SZ-12. The user's rules, last (EV-15.7): no view where no rule of the route names the app and the kind; a field
      no rule names is taken out, but for the four that every message has and the mark `ai`.
- EV-14.10 **By the path** (directed, point 21; decided, point 26). Proposed. A rule may name a step of the path,
  or a consent, as its condition; SZ-3 and SZ-8 do. A later rule for one path (what a workflow's run produced;
  what came with no consent of his) is a new row with its cases, and no code but the two functions changes.
- EV-14.11 **What the functions cannot see, said plainly.** Proposed. They read marks and facts, not meanings:
  they cannot find a secret inside a sentence. So two things hold beside them. An event never holds a secret
  (EV-11.7). And a place that says something private says so: every place that raises the word before a question,
  a secret's notice, a command line the user typed, a folder list or an agreement carries `neverLeaves`, held from
  the sources (EV-17.6).
- EV-14.12 **What a receiver does further is its own** (decided, point 22: "the receiver can do its own if they
  want"). Proposed. An engine may drop or reshape what it is
  given. axNetwork is no such receiver: it sends what it is given (decided, point 35). axKit counts on none of it: every bound of this section holds before the view is given.

## 15. A route: the engine as an outside client

A route sends packets to a program on this computer that the user named: the engine. It is the router's second
client, and the only one outside axKit. The first engine is a sound and speech engine another developer
builds; by the direction of 2026-12-25 it is the sibling of axKit's own handler and takes the raw
packets (point 20). That there is a route, and points 9, 10, 13 to 16, 19, 23 to 25, 27, 28, 34 and 35 of section 9,
are decided; the rest of this section is proposed, for the route's own sitting. Nothing of it is built. It is built
after 6 (decided, point 30), and until then axKit sends nothing (decided, point 17). It is not
built before every place that raises an event has said what produced it (decided, point 27).

**The way of one event out of axKit, in three places with one job each** (decided, point 35):

1. *axSettings holds the rules.* Which apps, which kinds of event and which fields leave, on which route. All of the
   configuration is there and nowhere else. Everything is off at first, and what no rule names stays in.
2. *The window applies them, to its own events, in its own process.* Its router makes the outside view, with the
   bounds of section 14 first and the user's rules last. Nothing leaves the window before that.
3. *axNetwork sends.* It holds the one connection to the engine and sends what a window hands it, as it is. It adds
   no filter. It is the one app that opens such a connection; every other window stays local.

- EV-15.1 **Off until the user makes one.** Proposed. axKit sends no event to any program unless the user has made
  a route in axSettings and turned it on (section 16). No route exists on a fresh install, and no update makes one.
  While no route is sending in a window, no outside view is made there at all (EV-12.14).
- EV-15.2 **JSON over a WebSocket, on this computer alone.** The WebSocket is the maintainer's choice of the morning
  of 2026-12-24, kept on 2026-12-31 with axNetwork as the one that opens it (points 34 and 35). Proposed: each packet
  sent is one message: the outside view as one JSON object (EV-15.15), narrowed by the user's rules
  (EV-15.7), and sealed (EV-15.4). The classes are .NET's own (`System.Net.WebSockets`), with no package
  (`StackTests`).
- EV-15.3 **The engine listens; axNetwork connects, for all of axKit** (decided, points 9, 28 and 35): it connects out
  to 127.0.0.1 on the port the user names, and axKit opens no listening port (SPEC AX-11.16). No other window opens
  a connection, so a local app stays local (canon rule 1). The connection is an entry of axNetwork's list like any
  other. Proposed: the address is built by axNetwork from
  the port: the host is always the literal `127.0.0.1`, no name is looked up, no proxy is used, no redirect is
  followed, and no cookie is sent; what proves the route to the engine and the engine to axKit is EV-15.4. A
  window hands its views to axNetwork over the proved channel (the handshake of SPEC AX-11.17), so that no other
  program reads them, and none adds to them. A
  window whose app no rule names hands over nothing, not even that it is open; a protected app's window hands over
  nothing, ever (EV-14.5).
- EV-15.4 **How axKit knows the real engine: the key, the process, and sealed messages** (decided, point 25, which
  closes point 12). Three things must all hold; their detail is proposed, for the route's sitting. axNetwork is the
  side of axKit in each of them.
  One: the route has a key that the user carries to the engine once; each side proves to the other that it holds
  the key, the key itself is never sent, and the engine says nothing before axKit has proved itself. Two: axNetwork
  asks Windows which program holds the other end of its connection, and goes on only if it is the program file
  the user agreed to, once, running under his account. Three: from the proof on, every message is sealed under a
  key of that one connection, made from the route's key and a fresh number of each side, so that a message can be
  read and made only by the two ends that made the proof; a message that does not open ends the connection. The
  classes are .NET's own, with no package. It does not hold against a program running as the user (SPEC
  AX-11.13), and the form of the routes says so.
- EV-15.5 **The engine is a program.** Proposed, from SPEC AX-11.17. Whatever it calls itself, it is an outside
  program: the name it gives is its own word and holds no exception. Where that name is shown or logged it is shown
  as data, its hidden and reordering characters written out, as an alert shows a program's text (SR-114, SR-121). A
  route is no door for a request: it runs no command, answers no question and changes no setting (EV-15.8).
- EV-15.6 **A route has its own list of apps** (decided, point 10), apart from the permissions; it is part of the
  route's rules (EV-15.7). A window hands over an event only while its app is named there, and an app is named by the
  user's hands alone (EV-16.1). A protected app (`docs/axKit/trust.json` is the one list of them) can never be named
  (EV-14.5). An app that is not named sends nothing on that route, whatever its permissions; an app that is named
  sends as EV-14.3 to EV-14.6 bound it, whether or not programs may read its windows through axKit Tools.
  Proposed: a new route names no app, and an app is taken out by the user's hands alone as well.
- EV-15.7 **The rules are rows in axSettings, and only what they name leaves** (decided, point 35, which takes the
  place of the file of points 15 and 23 and keeps their rule). They say which apps, which kinds and which fields
  leave, in the schema's own names: the apps of the bundle, the kinds of `families.json`, the fields of the outside
  view. So the user can say, for one app and one kind, that the kind and the sound leave and the words do not. Off at
  first; what no row names stays in. axSettings is a protected app, so no program reads or changes the rules.
  Private, protected and AI-marked fields obey their bounds whatever a rule names (section
  14), the words of a question and of a notice among them (EV-14.6).

  Proposed, the rest. A rule may also name the steps of a path it sends (EV-12.18), every step where it
  names none. A rule holds no text of a message, no condition, no loop and nothing read from a file or a program.
  It can only narrow: a
  name the schema does not have is refused, and no rule brings back what the filter's bounds took out. The
  rules are checked when the route is turned on; a
  route whose rules do not read is not turned on and says why, and a window that cannot read them hands over
  nothing. The form offers a start for the two uses, a copy beside a screen reader (kinds and sounds, no words) and
  the whole output (EV-16.11), and shows what each names. Four fields are in every message, whatever the rules
  name: `v`, `seq`, `time` and `kind`; and with words that are an AI's, the mark `ai`. The message is JSON written by
  .NET's own writer from the packet's fields, so a value can never stand as a field of the message or take one away.

  Still to design before the route is built, each read with the maintainer at the route's sitting:
  1. How a window reads the rules. axSettings answers an axKit window one question today, whether a kept command line
     is approved (SPEC AX-11.21); to ask for the rules is a second one, a row of the table of trust at his word. A
     window must have them while axSettings' encrypted record is locked, or axKit would be silent until a password is
     typed.
  2. When a changed rule holds. Proposed: at once, in every open window; an event already handed over is not called
     back.
  3. Where a route's on-state is kept: across a restart or an update of axKit
     within one sign-in; and for settings copied from another computer or brought back from a backup.
     Whatever the design, a route that is off is turned on by the user's hands and by nothing else: not by an
     update, a restart, or a file copied or restored.
- EV-15.8 **One way: the engine may send only its hello** (decided, point 16). Any other message ends the route, for
  all of axKit at once, since the connection is one. Decided as that point is read here, and to be confirmed with
  EV-16.1 at the route's sitting: a route so ended is off, it is not tried
  again, and only the user's hands turn it on again. A route carries no command, no answer to a
  question, no setting and no request. Proposed: the engine sends its hello as the connection opens, and what the
  hello holds is settled with EV-15.4; nothing the engine sends is shown, said or acted on as anything but its
  hello.
- EV-15.9 **No past.** Proposed. Nothing raised before a route was sending in a window is ever sent on it, and what
  waits unsent, in a window or in axNetwork, is dropped the moment the route is turned off or the rules stop naming
  the window's app.
- EV-15.10 **A slow or a dead engine never holds a window, and speech is never held behind anything else.** Proposed;
  the second half is the assistant's reading of point 35, his to change. The window's thread puts the message into
  a queue of the window's own, of a fixed length, and returns; a writer on the pool hands it to axNetwork, which has
  one queue for the connection. In both, words and the message that stops them go before everything else, and words
  that interrupt drop the older words that still wait, so that the user hears where they are and not where they
  were. No key press ever waits for a queue, for axNetwork or for the engine. A full queue drops its
  oldest message that carries no words first, and counts, and the engine is told how many were dropped. A send that
  does not finish in its time, or a connection that drops, ends the sending, and it is tried again at the next
  event, after a fixed wait. A route that the engine's own message ended (EV-15.8) is never tried again. The numbers
  are fixed when the route is built and are no settings.
- EV-15.11 **Text an AI wrote says so** (root rule 11). Proposed. An event whose words an AI wrote carries the mark
  `ai` in the outside view (EV-14.6), set in the bus and sent whatever the rules name. The caution's words come
  from `AxKit.Core/AiCaution` and are never written afresh: axKit's first message on a connection carries them
  once (EV-15.15), and `docs/axKit/event-record.md` tells the engine's builder that words with the mark are to be
  presented as an AI's.
- EV-15.12 **A copy beside the screen reader** (decided, point 14; one of the two uses of a route since point 35).
  The engine receives a copy, and the screen reader says
  everything as with no route. Proposed: what axKit plays and what the records keep are the same with such a route on
  as with none.
- EV-15.13 **The whole output** (decided, point 35: "completely remove nvda and route everything to a different end
  place including speech"). The other use of a route: the user has chosen their speech program as how axKit speaks
  (EV-16.11), and no screen reader is needed for axKit's windows. The route is then the one way the words of an
  ordinary app reach the user, and axKit's voice speaks the protected apps. Nothing gives the words back to a screen
  reader or to the voice by itself when the route ends or falls behind (EV-16.14). The separate channel for single
  kinds that stood here, with its own way back to the screen reader, was a proposal and is gone.
- EV-15.14 **What a route never does.** This gathers the requirements above, and each clause is decided or proposed
  as its own requirement says. A route never: listens for a connection; reaches an address that is not
  127.0.0.1; exists before every place is sorted (point 27); sends
  before the proof of EV-15.4 is complete; is opened by any app but axNetwork; takes anything from a window
  whose app no rule names; sends a field no
  rule names, but the four every message has and the mark of an AI's words; holds, reads or sends the
  canonical packet, or anything the router's outside filter did not make; brings back what a filter took out;
  sends anything of a protected app's event, or anything that holds the value `unsorted`; sends what EV-14.4
  withholds (a
  secret, a withheld notice's words, words raised on a place of axKit's own folders, the word before a question,
  the `recordedAs` words, a command line the user typed, a folder list, an agreement), a title, a path or a key
  pressed; sends the past; sends a message in the clear after the proof; carries anything back; goes on, or is
  tried again, after the engine sent anything but its hello; makes a sound or speaks in axKit; silences a screen
  reader; keeps, shows or logs a word in axNetwork (EV-15.19); starts, stops or changes by anything but the user's
  hands; sends from a test run to anything but the run's own stand-in.
- EV-15.15 **What the engine receives: the raw packet** (directed, point 20). Proposed.
  1. The first message of a connection is axKit's hello, from axNetwork: `v`, that it is axKit and its version, the
     names of the fields this route sends, and the caution's sentences (EV-15.11). It names no window: each message
     says its own app and window where the rules name them.
  2. Every message after it is one outside view, one JSON object in UTF-8. Always: `v`, `seq`, `time`, `kind`,
     and the route's own count `n`, from 1 for each connection, which axNetwork sets. Where the rules name them and
     the filter left them:
     `moment`, `app`, `window`, `class`, `path`, `consent`, `source`, `asker`, `sound`, `soundState`, `words`,
     `interrupt`, `manner`, `from`, `putAway`, and a question's or a notice's data. The marks: `ai`, `withheld`.
     And `dropped`, set by the route on the first message after a loss.
  3. `seq` is the event's id in its window and may skip: an engine is not given every event. `n` skips only at a
     loss, and `dropped` says how many.
  4. The format's number is `v`, 1 (EV-11.8). The hello says it, and an engine that does not know the number
     closes the connection.
  5. A packet says what happened, never what to do: it holds no instruction to play or to speak. `sound` is the
     name of the sound that axKit's table gives the kind, as a fact, and each receiver makes of it what it will.
- EV-15.16 **What the engine can never receive.** It gathers the requirements above and of section 14, and each
  clause is decided or proposed as its own requirement says. Never: the canonical packet, or a field that
  the handler alone may have; anything of a protected app, the moment of an event included (EV-14.5); words under
  a bound of EV-14.4; anything that holds the value `unsorted`; an AI's words without their
  mark; what was given
  to the screen reader, or whether, or why not (EV-11.6); a key the user pressed; a character typed into a field that
  hides what is typed; the user's switches and settings;
  anything of an app the route's rules do not name; anything raised before the route was sending; anything of
  another route. What a screen reader reads by itself, the focus, a name, a value, a typed character, a title, is no
  event until it is raised as one, after 6 (EV-16.12); then it leaves by the rules and the bounds of every other.
- EV-15.17 **A sibling of the handler, not behind it** (directed, point 20: "the sibling", "the raw event stream
  directly"). Proposed. The engine is given events, not utterances. It is not told what axKit's speech queue
  joined, held, dropped or said, and it queues and renders by its own rules. The handler is not told what the
  engine did. Neither waits for the other.
- EV-15.18 **What is asked of the engine's builder**, in `docs/axKit/event-record.md`, which is written again from
  the tables when the route is built. Proposed. The engine listens on 127.0.0.1 alone and shares its port with no
  program. It says and plays nothing before the proof of EV-15.4 is complete. It refuses a connection that carries
  a browser's `Origin`. It keeps the route's key under Windows' protection for the user's account, never in a
  plain file. It presents words marked `ai` as an AI's. It passes over a field it does not know. Where it is the
  user's speech, it stops speaking at once when words that interrupt arrive.
- EV-15.19 **axNetwork hands words on and keeps none.** That it filters nothing is decided (point 35); the rest is the
  assistant's reading, his to change. It holds a message only until it is sent. It never keeps, shows or logs a word
  of one: its window and its log say that the route is open, and the kinds and their counts. Its own window's events
  go by the rules like any ordinary app's. It takes a view only from a window of axKit that proved itself over the
  proved channel, and it does not start a route by itself.

## 16. The user's control

Decided in this section: points 10, 13, 14, 19, 24 and 35 of section 9, where a requirement names them. The rest is
proposed, for the route's sitting.

- EV-16.1 **A route is the user's hands' alone.** Each app a route's rules name is put there by the user's hands
  (decided, point 10), in axSettings (decided, point 35). Proposed: making a route, removing one, every change of its
  rules, turning it on or off and
  changing how long it stays on are commands of the user's hands as well, withheld from every outside door (axKit
  Tools, the API, the command line, a workflow) and never done by anything the engine sends. When the route is
  built, its form and its commands join the closed list of SPEC AX-11.21, what no asker but the user's hands
  reaches. The form of the routes and their rules is axSettings', designed at the route's sitting on the settings
  store and the forms that layer d built.
- EV-16.2 **How long a route stays on is a setting of the route** (decided, point 13). Its default: the route ends
  at sign-out, and after signing in the user turns it on again. Its other value: until the user turns it off, and
  then the first axKit window in front after a sign-in says once that the route is on. To settle at the route's
  sitting: a route that is the user's whole speech (EV-16.11) would leave them in silence after each sign-in by that
  default.
- EV-16.3 **Every change is said and logged.** Proposed: in the window where the user made it, as an event at the
  door, and as a line with the time in that app's own log (its file under axKit's logs folder, SPEC AX-5), which is
  not the log of events: that one holds kinds and times alone (EV-13.9). The words are settled at the route's
  sitting, by the maintainer's ear.
- EV-16.4 **A route that ends without the user's hands is heard once.** Proposed. A route that the engine's message
  ended (EV-15.8), or whose connection dropped (EV-15.10), is a kind of event of its own, added to the
  enumeration and to `families.json` together when the route is built (rule 13). Its sound is the maintainer's by
  ear, and plays once, not again for each window or each try. Where something still speaks, the axKit window in front
  says why in plain words as well; where the route was the whole output, the sound is all there is (EV-16.14).
- EV-16.5 **One command turns every route off at once** (decided, point 19), in every window. It has no key until the
  maintainer asks for one (SPEC AX-11.29). The network switch ends every route too (EV-16.16). While a route is on, the
  window's title says that it sends (the maintainer, 2026-12-31). Proposed: the command says what it did.
- EV-16.6 **What the screen reader still receives**: everything, as with no route, while the user's choice of how
  axKit speaks is a screen reader (EV-15.12). With one of the other two choices axKit gives it no words of its own
  (EV-16.11), and nothing gives them back but the user's command (decided, point 35).
- EV-16.7 **Turning an engine on, step by step.** Proposed; it gathers the requirements above in the order the user
  meets them, each step his hands' alone. One: in axSettings he makes a route and names its port. Two: he carries the
  route's key to the engine, once (EV-15.4). Three: he names the apps, the kinds and the fields that leave, from one
  of the two starts the form offers (EV-15.7); a protected app is refused. Four: he turns it on,
  and the window says so. At the first true proof axNetwork names the program at the other end and asks him once,
  starting on No. Five, only if that program is to be his speech: he chooses it as how axKit speaks (EV-16.11). Nothing of this is done by an update, a restart, a file or a program.
- EV-16.8 **Turning an engine off.** Decided: the one command, in every window (point 19); and by the default,
  sign-out (point 13). Proposed: also the route's own switch in axSettings, its entry in axNetwork's list of
  connections, and taking an app out of its
  rules for that app alone. Off is at once: what waits unsent is dropped (EV-15.9), the connection closes, and no
  outside view is made any more (EV-12.14).
- EV-16.9 **axKit's own handler is no route and has no such switch.** Proposed. It is the window's own speaking and
  sounding, and its parts keep the switches they have today: the switches of the sounds, Say why a command is
  refused, Keep a log of events. Turning a route on or off as a copy changes nothing he hears from axKit or from the
  screen reader (EV-15.12).

### axKit without a screen reader

The maintainer's decisions of 2026-12-31 (point 35), and what follows from them. Not built. The schema's places for
what a screen reader says are made in 6, with layer b's tables; raising those events, the route and the voice are
built after 6. In this part a requirement is **decided** where it says so, and everything else is **the assistant's
reading**, his to change, settled at the route's sitting.

- EV-16.10 **What is decided.**
  1. NVDA can be left out whole: everything can go to another end place, speech included.
  2. A protected app's words never go to an outside program, the user's own speech program neither. axKit speaks
     them itself, with a voice of its own.
  3. That voice comes in time for every window, and it can be the user's standing choice, kept over restarts.
  4. One command in the axKit menu of every window turns the voice on or off, for all of axKit at once. It is never
     set for one window.
  5. axKit never looks whether a screen reader runs, and nothing switches by itself, when the outside program stops
     neither.
  6. NVDA is quiet in axKit's windows while axKit's voice is on (EV-16.18).
  7. A setting, off at first, lets the protected apps give their text to no other program while the voice is on
     (EV-16.20).
- EV-16.11 **One choice, how axKit speaks.** It has three values: a screen reader, as today and at first; the user's
  speech program, with axKit's voice for the protected apps; or axKit's voice for all. It stands in axSettings, for
  all of axKit, and the command of the axKit menu turns the voice on and off. The protected apps speak by the voice
  while the choice is one of the last two, and not while it is a screen reader, so that they are never read twice.
  The command's name, and what turning the voice off goes back to, are settled at the sitting. Proposed: the choice
  that stood before.
- EV-16.12 **Everything heard must be an event.** Today NVDA reads much by itself from the native controls: the
  focus; a control's name, kind and state; the row, the line, the word or the character the caret comes to; the
  selection; typed characters; menus; a window's title. With NVDA out, each of these is an event of the door or it is
  silent. So the schema of 6 has a place for each of them (layer b, with the tables of EV-17.11), found by an
  inventory of what a screen reader says that axKit does not raise. In 6 each is marked as not raised, so nothing a
  user hears changes. A typed character in a field that hides what is typed says that one was typed, never which. The
  native controls stay as they are, so that NVDA reads them as before; the one exception is the protected apps' under
  the setting of EV-16.20.
- EV-16.13 **The voice is an output of the augmentation handler.** The handler gives an utterance to the screen
  reader or to the voice, by the choice of EV-16.11; its queue, its record and its rules are the same. The voice runs
  in axKit's own processes and comes from Windows, with no package, no network and no language model. Two windows
  never speak at once. Which of Windows' voices, and how its speed is set, are chosen by the maintainer's ear.
- EV-16.14 **When the outside program stops, a sound of its own says so**, chosen by the maintainer's ear (EV-16.4).
  Nothing else happens until the user's command: they turn the voice on from the axKit menu, or start their program
  again. (That nothing switches by itself is decided; the sound is the reading.)
- EV-16.15 **Nothing may be silent because a bound kept it in.** The bounds of EV-14.4 withhold words in ordinary apps
  too: the word before a question, a withheld notice, a folder list, a command line the user typed, a place of axKit's
  own folders. Beside a screen reader nobody misses them. When the engine is the whole output they would be unheard.
  Open, for the route's sitting. The assistant's recommendation: axKit's voice speaks what a bound or a rule keeps in,
  in every app, while the choice is the user's speech program, as it does for the protected apps.
- EV-16.16 **The network switch ends every route** (canon rule 8), and axKit's voice keeps working, since it needs no
  network.
- EV-16.17 **Speech on this path must be quick.** The hop from a window through axNetwork to the engine is measured
  before anything is built upon it, from the key press to the message sent, beside what NVDA takes today. Speech and
  its stop go before everything else, and key presses never wait for it (EV-15.10).
- EV-16.18 **NVDA is quiet in axKit's windows while the voice is on** (decided). It is the first step of the voice's
  work, and it begins with a measurement: NVDA's sleep mode set for axKit's windows alone, with a braille display, and
  speech and braille both back at once when the voice goes off. Other screen readers are measured after it. The
  ordinary apps keep the information of their controls always, so that braille, magnifiers and a screen reader still
  work when the voice is off or fails.
- EV-16.19 **axKit speaks for its own windows alone.** Windows and every other program still need a screen reader. The
  shell's own dialogs and the font picker that an axKit window opens are Windows' too, and the voice does not read
  them.
- EV-16.20 **The protected apps can keep their text to themselves** (decided: "Yes, as a separate setting"). A setting
  in axSettings, off at first. While it is on and axKit's voice is on, the protected apps give their text to no screen
  reader and to no other program that reads windows. With the voice off they work with NVDA as today, whatever the
  setting says. Ordinary apps are not touched by it. Its limit is said in plain words wherever it is offered: it stops
  AI assistants, automation tools and simple snooping programs that read windows; it does not stop a program running
  as the user that records keys or reads memory; and a braille display gets nothing from those apps while it holds.

## 17. Holding it: the tables, the checks, the build

All of this section is proposed. It follows root rule 14. The principle is sections 11 to 16. The tables come next,
then the checks that hold the code to the tables, then the tooling that runs the checks, and only then the code,
in small steps.

### The tables

- EV-17.11 **Four tables, written before the code they hold.** Decided 2026-12-31, not built: each is written as rows
  in C#, and its JSON file is written from the rows (rule 10 of `docs/axKit/apps-of-7.md`); `families.json` stays the
  place of the words for people and of the choices made by ear. Each begins as an inventory of what the code does
  today (step 0 of EV-17.16), and then says what it must do.
  1. `docs/axKit/event-record.json`: the fields of the event, of the canonical packet and of the outside view. For
     each: its name; when it is there; its closed list of values (the ten steps of a path, the eight consents, the
     manners, the marks, where words went, why they did not); whether the outside view may hold it; whether a
     route's rule may name it. The places for what a screen reader reads by itself today (EV-16.12) are among them,
     each marked as not raised. Held to `AxEvent`, `EventPacket` and `OutsidePacket`, both ways (EV-17.3).
  2. `docs/axKit/event-clients.json`: the router's clients and its table of paths. For each client: its id; what
     it is; its filter; whether it is inside the process; how it is given its view (at once on the window's
     thread, or into a queue of its own); its place in the order; its files; its section here; built or not. For
     each step of a path and each value of `privacy`, a row: which clients are given it (EV-12.18). The protected
     path reaches the handler alone, and no row of it may name a route. Held to the router's body, both ways (EV-17.2).
  3. `docs/axKit/event-sanitizing.json`: the rules SZ-1 to SZ-12 of EV-14.9, each with its place, the bus or the
     router with its client, and their cases under `tests/fixtures/events`: an event in, the canonical packet and
     each client's view out. Held to the two functions, both ways (EV-17.5).
  4. `docs/axKit/augmentation.json`: the handler's contract. Its inputs, its outputs, its states and the moves
     between them, the speech queue's ten rules by their numbers, and its numbers. Held to the code's lists and
     constants, both ways (EV-17.4, EV-17.13).

  Beside them the two that exist: `families.json`, the kinds, held by `EventKindTests`; and the presenter's table.
  One script writes the page for the engine's builder, `docs/axKit/event-record.md`, from the four, and the quick
  checks say when it is stale. The rules join `docs/axKit/rules.json` under its rule `events`, and each new test
  class says which rule it holds (`tools\rules.ps1`).

### The checks

Each line is a test over the sources or a test of a pure piece, of the kind section 6 has, and each is written
with the part it holds.

- EV-17.1 `EventBus.Publish` is called by the door alone; `EventSanitizer.Canonical` and `EventRouter.Deliver` by
  the bus alone; `EventSanitizer.ViewFor` and a client by the router alone (`EventDoorTests`, extended).
- EV-17.2 The clients are the closed list of `event-clients.json`, in its order; each is given the view its own
  filter made and never another's; a protected packet reaches the handler and no route; every step of a path has
  its row; a fault in one client does not stop the next; a record published during a delivery goes after the one
  in hand (`EventRouterTests`, with stand-in clients).
- EV-17.3 The fields in code, of the event, of the canonical packet and of the outside view, in
  `event-record.json` and in what a route's rules may name are the same lists, both ways, and every closed list of
  values is the file's (`EventRecordTests`); the page is written from the file (the quick checks).
- EV-17.4 The speech queue's ten rules, each as cases with a clock and no window, and its numbers pinned
  (`SpeechQueueTests`).
- EV-17.5 `EventSanitizer`, a case for every cell, for the base sanitizing and for each client's filter: each rule
  alone, and with each stricter rule; each field of the packet against each mark; programs reading or not; a
  protected app; a withheld notice; a place of axKit's own; `neverLeaves`; each step of a
  path and each consent; a value it does not know; `unsorted`; words raised before the reading began. One case
  holds the guarantee by itself: for every kept packet, the outside view holds no field and no word that the
  handler alone may have. Every rule of the table has a case, and every case names its rule
  (`EventSanitizerTests`).
- EV-17.6 Every raise names its window where its process has two; every place that speaks text an AI wrote names a
  model's step; no place that raises the word before a question, a secret's notice, a typed command line, a folder
  list or an agreement lacks `neverLeaves` (`EventDoorTests`, from the sources). The count of places still
  `unsorted` is kept and may only fall; it is zero before the first step of the route (decided, point 27), and
  from then on a place that does not say what produced it fails the test.
- EV-17.7 A route's rules, its messages, its queues and its sealing from kept files, with no socket: a rule that
  names an unknown app, kind, field or step, or holds anything but names, is refused; what no rule names stays in; no
  rule brings back a field the filter's bounds took out; speech and its stop leave before what waited longer; a message is the view's fields, and no value forges one; a sealed message opens only under its own
  connection's key, and a changed one does not open; a protected app is refused in a rule; a message from
  the engine that is not its hello turns the route off (tests of the pure pieces, fixtures under
  `tests/fixtures/routes`).
- EV-17.8 What a route never does, from the sources: one file makes the connection, it is axNetwork's, and its address
  is the literal 127.0.0.1; no file of `src` listens on a socket; no window but axNetwork's makes a connection; a
  window whose app no rule names hands nothing over; axNetwork writes no word it was handed into its window, its log
  or a file; one place writes a route's message, and it takes `OutsidePacket` alone; the commands of EV-16.1 and EV-16.5 are withheld
  from every outside door; the route's code names no control and no secret.
- EV-17.9 With a route on as a copy, a window's script hears and records what it does with none (window scripts against the
  runner's own stand-in engine on the run's desktop), and the pass with NVDA hears the same.
- EV-17.10 The route's rules enter `docs/axKit/security.json` with the route, each with its comment in `src` and its
  holder (`SecurityRecordTests`), and the route joins the places of root rule 8 where axKit's own code opens a
  connection: rule 8 of the root `CLAUDE.md` itself, which counts those places, `PRIVACY.md`, `README.md`,
  `docs/axKit/README.md`, `SECURITY.md` and the page of outside calls change in the same commit as its first line
  of code.
- EV-17.12 The separation, from the sources (`EventLayersTests`). The bus's file names no client, no filter, no
  sound, no `Announcer` and no socket. The router's file names no field of words: it calls the filter and reads
  marks. The filter reads the user's rules last. The handler's files, `AugmentationHandler`, `SpeechQueue` and `SpeechRecord` in `AxKit.Core/Events`, name
  no bus, no router, no door and no route, and nothing of WinForms, which their project does not have.
  `AugmentationOutput` is the one file that names `Sounds`, `Announcer` and
  `BackgroundNotice`. The route's files name no `EventPacket`, no `AxEvent`, no control, no `Announcer` and no
  `Sounds`.
- EV-17.13 The handler alone (`AugmentationHandlerTests`): packets, times and facts in, outputs out, compared with
  kept lists. Every state, every move, every input and every output of `augmentation.json` has a case.
- EV-17.14 Nothing he hears changes, and nothing leaves. Before the first step, the timeline of every app's window
  scripts is kept as it is today: what was said, played and noted, in its order. After each step the same scripts,
  unchanged, give the same timeline. With no route and no test run the router makes no outside view
  (`EventRouterTests`). In a test run each outside view is recorded, and a check over every app's run fails on an
  outside view that holds a word a bound withholds, that holds `unsorted`, or that is a protected app's.

### The tooling

- EV-17.15 The checks run where the repository's checks run, and nothing new is invented for them. The quick
  checks (`tools\pages.ps1 -Check`) hold each table to its page and its script. `tools\touches.ps1` names the
  classes a change to any of these files owes. The window scripts run on the hidden desktop. The hearing with NVDA
  is one pass of every app at the end of step 9, and one at the end of the route.

### The build, in small steps

- EV-17.16 Each step leaves every app working and changes nothing he hears. Each is a commit or a few, its tests
  written first, and after it the window scripts of the apps it reaches pass unchanged.

  The bus, the first step of layer b. Steps 1 to 4 go before layer b's sitting (decided, point 29), and step 0
  with them (proposed: it prints an inventory and changes nothing):
  0. The inventory, printed from the sources and not typed. Every call of the door, by its kind. The places still
     raising `said`, and every place that has not said what produced it, counted by app. Who listens today to what
     was said and played: the automation channel and axKit Tools, on `Announcer.Raised`, `Sounds.Played` and
     `EventDoor.Noted`. Who reads the door's own state: `Refusals`, `SoundedIn`, `Turn`, `Muted`. The two places
     that use what `Say` answers. The two tests that read by reflection. Nothing changes.
  1. The four tables, with their tests against what exists. Data and documents alone.
  2. The speech queue as a plain class with a clock. `SpeechQueueTests` first, from the ten rules; then the class
     moved out of `AxKitForm.Notices.cs`, its behaviour unchanged. The timers stay the window's.
  3. The record made at the door. Each of the door's calls makes its `AxEvent`, with the window's facts, its path
     and its consent, `unsorted` where the place has not said. It is given to nothing but a test run's record.
  4. The sanitizing, pure, with its cases: the base sanitizing and each client's filter. Nothing calls it but its
     tests.
  5. The handler's pure part put together around the speech queue: the choice of a sound, the log's rule of once
     in a turn, the speech record. `AugmentationHandlerTests`. It still stands beside the live path.
  6. The switch, one of the door's calls to a commit: the bus and the router with their one client. First `Say`;
     then `SayAhead`, `SayOn` and `SayOrNotify`; then `Raise`; then the lasting sounds and a window's opening.
     `Sounds` and `Announcer` are then called by the handler's output alone, and the tests of EV-5.1 and EV-6.2
     follow them there. A window still only raises a kind at the door.
  7. The readers move behind the handler. axKit Tools' record of what a window said, and the automation channel,
     read the handler's record. The marks "Not spoken: " and "Notified: " are written from it, word for word. The
     record is one a window (point 18).
  8. The switches of the sounds become a column of the table, and an event is raised whether or not its sound is
     on (EV-11.5). The log of events then notes such events too; section 10 says so when it is built.
  9. His ear: one pass with NVDA of every app. The bus's step of layer b closes.

  The sorting, between the two. Decided, point 27: every place is sorted before any route is built, "not urgent;
  sequence strategically to avoid redundant work". The sequence that follows is the assistant's plan built on
  those words, not his decision, and his to change. It is no pass of its own through the code. Each place says what produced its event, and with what consent, in
  the commit in which its layer of the framework rewrites it: a command with layer a's one record of a command, a
  notice or a form with layer b, a setting with layer d, the rest of a window with layer e. No place is edited
  once to be sorted and again to be rewritten. What is still `unsorted` when layer d's store is done is sorted
  then, and the count of EV-17.6 is zero before step 10 begins.

  The inventory of what a screen reader says by itself and axKit does not raise (EV-16.12) belongs to layer b's
  tables, before step 1 is closed: the tables have the places, and nothing is raised in 6.

  The route, axKit's voice and axKit without a screen reader: after 6 and after the sorting (decided, points 30 and
  35). Steps 10 to 16 are not of 6. The order is the assistant's, his to change.
  10. The route's pure pieces from kept files, with no socket: the rules, the message, the queues, the sealing.
  11. The hop from a window through axNetwork to a stand-in engine, measured before anything is built upon it
      (EV-16.17). The stand-in is the test runner's; every app's run is recorded with its outside views (EV-17.14).
  12. The connection and the proof in axNetwork; the rules and the form of the routes in axSettings; the command that
      turns every route off; the new
      kind of event for a route that ended (EV-16.4). The documents of root rule 8 and the security record change
      in the same commit as the first line that connects (EV-17.10).
  13. His hearing with the engine as a copy beside the screen reader (EV-15.12).
  14. axKit's voice. First the measurement of NVDA's quiet (EV-16.18); then the voice as an output of the handler, with
      the choice of EV-16.11 and the command in the axKit menu; then the setting of the protected apps' text
      (EV-16.20).
  15. The events a screen reader reads by itself today, raised one group at a time and heard by the voice first.
  16. The whole output (EV-15.13): his hearing with NVDA out, the protected apps spoken by the voice.

### Where the requirements of 2026-12-24 went

No id was removed. An id whose meaning stayed kept its number; what is new has a new number.

- EV-11.6 stays: what was given is a record. It is now the handler's, and no longer on the bus.
- EV-12.2 stays in its place and changes: the bus gives to the router alone. The closed list is EV-12.13.
- EV-13.1 to EV-13.11 stay: the subscribers are the handler's parts. Rule 6 of EV-13.2 is written as built.
  EV-13.10 is settled: the automation channel is no client.
- EV-14.1 to EV-14.8 stay: the one function, `EventLeave` in the earlier text, is `EventSanitizer`, with its two
  parts, the base sanitizing in the bus and a filter for each client in the router. EV-14.5 is decided
  (2026-12-31): a protected event never leaves, and axKit's own voice speaks it.
- EV-15.4 stays and is decided: the key, the process, and sealed messages.
- EV-15.7 stays: only what is named leaves. The text with slots became a list of names in a file, and since
  2026-12-31 it is rows of rules in axSettings.
- EV-15.3 changed on 2026-12-31: axNetwork connects for all of axKit, and no longer each window. EV-15.13 changed
  with it: the separate channel gives way to the whole output.
- EV-17.1, EV-17.2, EV-17.5, EV-17.7 and EV-17.8 stay, each widened to the new parts. `EventBusTests` of the
  earlier text is now two, `EventBusTests` for the bus and `EventRouterTests` for the clients and their filters,
  and `EventLeaveTests` is `EventSanitizerTests`.
- New: EV-11.9 to EV-11.11, EV-12.9 to EV-12.20, EV-13.12 to EV-13.18, EV-14.9 to EV-14.12, EV-15.15 to EV-15.18,
  EV-16.7 to EV-16.9, EV-17.11 to EV-17.16; and of 2026-12-31, EV-15.19 and EV-16.10 to EV-16.20.
