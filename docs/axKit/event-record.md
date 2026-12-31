# axKit: the record of an event, as JSON

A page for whoever builds a sound and speech engine that axKit could feed: what axKit would send, one record at a
time, and the questions whose answers decide the rest. It is a proposal written from the code as it stands on
2026-12-18. **Nothing of it is built, and axKit sends nothing today.** The sending is weighed for axKit 7.0 or later,
with the settings for sounds and words (`docs/axKit/road-to-6.1.md`, section 4); this page comes first so that the
record can be agreed on before either side writes code. The design of the events inside axKit is
`docs/axKit/events.md`.

Since the maintainer's sitting of 2026-12-24, `docs/axKit/events.md`, sections 11 to 17, holds what he decided of the
record and of the sending and, marked as proposed, the design around it; nothing of it is built. Where this page
differs from it (the record's fields, the three apps of section 5, what is sent of them, how the sending travels
and when it is built), that document stands. Since his direction of 2026-12-25 it also says that an engine is given
the events themselves, as packets sanitized inside axKit, and never what axKit's own speech queue joined or said, so
the `joined` field of section 2 and its sentence "exactly what the speakers and the screen reader were given" no
longer hold; what an engine receives is that document's EV-15.15, and what is asked of its builder EV-15.18. This
page is written again from the record's data when the record is built.

## 1. What axKit is, in three sentences

axKit is a set of Windows apps for a blind user of the NVDA screen reader. Everything an app tells its user is
one of a closed list of kinds of event, `docs/axKit/families.json` (you landed somewhere, nothing was found, a line
arrived, a program asks, the turn is done), and every kind goes through one place in the code, which gives it a
short sound, words for the
screen reader, both, or neither. A record of this page is what passed through that place: exactly what the
speakers and the screen reader were given, and nothing they were not.

## 2. The record

One JSON object on one line, in UTF-8, for each thing that reaches the user: a sound played, a lasting sound
started or stopped, or words handed to the screen reader. A sound and its words are two records that share a
`turn`.

| Field | Type | Always there | What it holds |
| --- | --- | --- | --- |
| `v` | integer | yes | The format's number: 1. |
| `seq` | integer | yes | A count that rises by one with each record of one window's process. A gap means records were lost. |
| `time` | string | yes | When it happened: UTC, ISO 8601, with milliseconds. |
| `app` | string | yes | The app's name, as its title shows it: `axFile`, `axList`, `axChatCloud`. |
| `pid` | integer | yes | The process of the window. Two windows of one app differ by it. |
| `turn` | integer | yes | A count of the window's own steps. A sound and the words that belong to it carry the same number. |
| `kind` | string | yes | The kind of event, by its id: `edge`, `refused`, `line`, `program-asks`, `turn-done`. The 55 ids, each with what it means, are in `docs/axKit/families.md`. |
| `class` | string | yes | Which of the six classes the kind is in (section 3). |
| `source` | string | no | Who started it, where axKit knows: `user` for the user's own key or menu choice, `ai` for a command an AI assistant ran through axKit Tools. Left out when not known. |
| `sound` | string | no | The name of the sound played, one of 24 (section 4). Left out when the record is words. |
| `state` | string | no | `start` or `stop`, only for the two sounds that last: the music while a program works, and the chords of work in the background. |
| `chord`, `things` | integers | no | Only with the chords of background work: which chord, and how many things run. |
| `words` | string | no | The words given to the screen reader, as axKit wrote them. Left out when the record is a sound. |
| `interrupt` | boolean | with `words` | Whether these words cut off what the screen reader was saying. |
| `joined` | array of strings | no | The kinds whose words were joined into this one utterance, when there was more than one. axKit joins what is said within about a third of a second, so that the screen reader gets one utterance and not five. |
| `withheld` | boolean | no | `true` in place of `words` when the words are never sent (section 5). The kind, the class and the sound still are. |
| `dropped` | integer | no | On the first record after a loss: how many records were not sent. |

The first record of a connection says who speaks:

```json
{"v":1,"hello":"axKit","version":"7.0.0","app":"axFile","pid":10432}
```

A reader ignores a field it does not know. A new field never changes `v`; a changed meaning does.

## 3. The six classes, with one example each

The classes are the ones of `docs/axKit/families.json`. The examples are made up; their shapes are the proposal.

**`result`, what came of the user's own command.** A sound alone: an arrow key at the last row of a list.

```json
{"v":1,"seq":412,"time":"2026-12-18T14:40:02.315Z","app":"axFile","pid":10432,"turn":8812,"kind":"edge","class":"result","source":"user","sound":"Edge"}
```

Words alone: a command that says its result.

```json
{"v":1,"seq":413,"time":"2026-12-18T14:40:03.020Z","app":"axList","pid":9876,"turn":5101,"kind":"said","class":"result","source":"user","words":"3 of 12 done","interrupt":false}
```

Both, as two records of one turn: a command that is refused.

```json
{"v":1,"seq":88,"time":"2026-12-18T14:41:10.004Z","app":"axList","pid":9876,"turn":5520,"kind":"refused","class":"result","source":"user","sound":"Edge"}
{"v":1,"seq":89,"time":"2026-12-18T14:41:10.006Z","app":"axList","pid":9876,"turn":5520,"kind":"refused","class":"result","source":"user","words":"Select an item first","interrupt":true}
```

**`arrival`, something arrived.** A line of output from the program underneath, with its tick.

```json
{"v":1,"seq":2040,"time":"2026-12-18T14:42:50.100Z","app":"axChatCloud","pid":7340,"turn":90180,"kind":"line","class":"arrival","sound":"Click"}
```

**`turn`, where the program stands.** The program finished its turn: a sound, then the word.

```json
{"v":1,"seq":2049,"time":"2026-12-18T14:42:55.500Z","app":"axChatCloud","pid":7340,"turn":90209,"kind":"turn-done","class":"turn","sound":"Done"}
{"v":1,"seq":2050,"time":"2026-12-18T14:42:55.502Z","app":"axChatCloud","pid":7340,"turn":90209,"kind":"turn-done","class":"turn","words":"Done","interrupt":false}
```

The music while a program works is a sound that lasts:

```json
{"v":1,"seq":2001,"time":"2026-12-18T14:42:10.000Z","app":"axChatCloud","pid":7340,"turn":90001,"kind":"working","class":"turn","sound":"Music","state":"start"}
```

**`ask`, something asks the user.** Words that interrupt, joined from two kinds.

```json
{"v":1,"seq":2051,"time":"2026-12-18T14:42:55.870Z","app":"axChatCloud","pid":7340,"turn":90211,"kind":"program-asks","class":"ask","words":"Action. Permission request","interrupt":true,"joined":["turn-done","program-asks"]}
```

**`background`, work that goes on behind.** A chord while two things run.

```json
{"v":1,"seq":2101,"time":"2026-12-18T14:44:00.000Z","app":"axChatCloud","pid":7340,"turn":90400,"kind":"background-running","class":"background","sound":"BackgroundChord","state":"start","chord":3,"things":2}
```

**`window-life`, the window itself.** A window that opened says its name.

```json
{"v":1,"seq":1,"time":"2026-12-18T14:39:58.000Z","app":"axCalc","pid":6120,"turn":1,"kind":"window-opened","class":"window-life","words":"axCalc","interrupt":false}
```

Words that are never sent (section 5):

```json
{"v":1,"seq":17,"time":"2026-12-18T14:43:01.100Z","app":"axPass","pid":5120,"turn":311,"kind":"said","class":"result","withheld":true,"interrupt":true}
```

## 4. The sounds

The counts of this section are of 2026-12-18; the sounds and kinds of today are in `docs/axKit/families.json`. On
that day axKit made its 24 sounds itself, as short waves, and named them: `Click`, `Tool`, `Edge`, `Heading`, `NavKey`,
`Nothing`, `Unassigned`, `Recall`, `FormOpen`, `ListOpen`, `FieldOpen`, `TextOpen`, `Ready`, `Sent`,
`Responding`, `Done`, `Question`, `Notice`, `Offer`, `Alert`, `Music`, `BackgroundStart`, `BackgroundFinish`,
`BackgroundChord`. What each sounds like, in words, and which kinds play it, is in `docs/axKit/families.md`. Of
the 55 kinds, 27 have no sound today, 25 have one, and three have two that the maintainer has yet to settle by ear
(`nothing-found`, `no-command`, `program-asks`); a record always names the sound that was played. A record carries
the name, never the wave. An engine can play its own sound for a kind or for a sound's name; whether it wants
axKit's waves as files is question 3.

## 5. What is never sent

- The words of the three apps that hold what is private: axPass (passwords), axClipboard (the clipboard's history)
  and axChatLocal (a conversation with a model on the user's own computer). Their kinds and sounds are sent, with
  `withheld`.
- The words of any window while it shows something axKit also keeps from AI assistants: a question that names a
  file in axKit's own folders, a field typed unseen.
- What the user types. The screen reader echoes typing; axKit has no event for it.
- A window's title, and any path beyond what the words themselves say.
- Nothing is sent at all unless the user turns the sending on and names where it goes (section 6).

## 6. How it would travel

- **Off by default.** The user turns it on and names a port. axKit builds the address itself, `127.0.0.1` and that
  port: this computer alone, no name looked up, nothing on a network.
- **axKit connects, the engine listens** (the recommendation; question 1). Every axKit window is a process of its
  own, so an axKit that listened would need a port for each window or a further program between them. As the one
  that connects, axKit opens no port that another program could come to.
- **One connection for each window**, each starting with its `hello` (question 4).
- **One way.** axKit sends. The engine may send only its hello, and any other message ends the route
  (`docs/axKit/events.md` EV-15.8; question 5).
- **The window never waits.** A record goes into a queue of 1,000; when the queue is full or the connection is
  gone, records are dropped and counted, and the next record that gets through says how many in `dropped`. axKit
  tries the connection again at the next record, no sooner than five seconds after it failed. Whether and how the
  user is told that a route ended is `docs/axKit/events.md` EV-16.4, a proposal.
- **Nothing is sent until axKit knows the engine.** How axKit knows the real engine is decided before the route is
  built (`docs/axKit/events.md` EV-15.4), and no route sends before then. What of the protected apps may be sent is
  decided before any route sends (EV-14.5; that the route may be built before it is the assistant's reading of
  point 24, his to refuse); until then no route sends at all. The sending is off until
  the user turns it on.
- **When.** The route is not of 6: by the maintainer's answer of 2026-12-25 it is built after 6, while the bus,
  the router, axKit's own handler and the sorting of every place that raises an event stay in 6
  (`docs/axKit/events.md` section 9, point 30).

## 7. The questions

1. Does your engine listen for axKit to connect, or does it connect to axKit? On which port, and does it need a
   path? Is a WebSocket right, or do you want plain lines over a TCP connection, or a named pipe?
2. Which fields do you need? Are `kind`, `sound`, `words` and `interrupt` enough, or do you want `class`,
   `source`, `turn` and `joined` too? Is anything missing that you would need to place or to shape a sound?
3. Sound names or sound files? Will your engine play its own sounds by kind or by sound name, or do you want
   axKit's waves as files?
4. One connection for each window, as above, or one for all of axKit?
5. Is one way enough, or does your engine need to answer: "stop speaking", "this was said", a setting?
6. Should axKit go on playing its own sounds and speaking through the screen reader while it sends, or should the
   engine be able to take over one or both for a kind?
7. The longest record you take? A whole reply of an AI model can be several kilobytes of words in one record.
8. How soon must a record arrive after the event for your engine to be of use: within 10 milliseconds, 50, 200?

## 8. What this page leaves to axKit's own design

The file in which a user gives each kind its sound and its words, and the settings around it, are axKit's and are
designed with those settings. Answers to the questions above change sections 2 and 6 of this page first,
and code after.
