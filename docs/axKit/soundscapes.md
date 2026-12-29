# Soundscapes: the design and implementation notes

The maintainer's idea of 2026-12-29: parameters of the axKit interface generate a naturalistic soundscape that the
user stands inside, and the choices of the command palette become choices made in that place. This file holds his
idea in plain words, what the repository already decides about it, and the implementation notes for the day the sound
design begins. Nothing here is built. The public page is [docs/why/soundscapes.md](../why/soundscapes.md); the plan
entry is in `docs/axKit/plan.md`, "Still to come", "Parameter-generated soundscapes"; the item is "axKit:
parameter-generated soundscapes, the interface as a natural place to stand in".

## 1. His idea, in his words made plain

1. Tie parameters of the axKit interface to a naturalistic soundscape, using naturalistic and mindful practices that
   place a person in a natural environment, fully immersed, mindfully aware of it and able to react to it.
2. His example: every new axKit window is a tree in a forest. All of its sub-processes and updates are counted and
   used as a generative parameter for how many birds sing in that tree. Closing the window, you hear the flock fly
   away.
3. It needs systematic design work to align the important parameters of a computer workflow with the soundscape,
   like data visualisation but with naturalistic sonification, so that using the interface becomes standing inside a
   natural soundscape that brings information into the mind and allows interaction.
4. The discrete interactions of the command palette are mapped to naturalistic choices a person can make at a moment
   inside the soundscape, so that issuing commands gives a sense of game, play and agency in the world, with real
   results on axKit and the desktop.
5. It can come before or after the connection to his friend's spatial audio engine (plan.md, "Sound that says
   something waits, and a soundscape").
6. It must adapt to different people's sensory needs and environmental preferences.
7. The page goes on the website now; the building waits for the sound design (his clarification of the same day).

## 2. What the repository already decides

1. Every sound is a kind of event of one closed list (root rule 13, `docs/axKit/events.md`): a window raises the kind
   at the door (`EventDoor.Raise`) and the kind's sound comes from one table (`EventPresenter`). A soundscape is
   therefore a presenter of events and of state, never a second place that plays sounds; a new moment needs its kind
   first, in the enumeration and in `docs/axKit/families.json` together.
2. A sound is given to a kind only by the maintainer's ear (rule 13; memory "choose sounds by ear": candidates
   played, he picks, only his pick is built).
3. No sound of today changes before the sound design release of 7 but by his own ask (plan.md, "A sound design
   release"). The soundscape belongs to that work.
4. An event sent off the computer (to a spatial audio engine) is a network contact of root rule 8, off until he turns
   it on; an event sent out says what happened, never which sound to play.
5. Information is said on a key, never on arrows; a short message, never silence (his rules of what the apps say).
   The soundscape adds to speech and keys and replaces neither.
6. Privacy costing conveniences are opt in; a soundscape is off at first and one switch turns it on (AX-5, his rule
   of private defaults, no interruptions).
7. Every value in five layers (rule 14): this file is the principle; the mapping table, its checks, the tooling and
   then the code follow, in that order.

## 3. Implementation notes, for the day the sound design begins

### 3.1 The inventory first: what the workflow has to say

An inventory before a contract (rule 14). The parameters a soundscape could carry, each with where axKit already
holds it:

| Parameter | Where axKit holds it now | Candidate in the forest |
|---|---|---|
| An open window of axKit | `AxKitWindows`, the Window menu | a tree, placed in space by the window's order |
| Work in a window (a process, a job, an update) | the background work's events (`notes/sounds.md`, work in the background) | birds in that tree, their number from the count |
| A window closed | `WindowMenu`, Recently closed | the flock flying off |
| The window in front | the focus | the tree the listener stands under |
| A question or alert waiting | the hold and the attention alert (AX-6.4, AX-11.20) | a change in the wind or a call that repeats until answered |
| A refusal, an error | `EventKind` of a refusal; a failure's sound | a branch cracking, kept short |
| A reply coming in (axChatCloud) | the stream's events | a stream or water nearing |
| Builders or tests at work | the background tasks | distant activity, insects |
| Time since the last input | `UserKeyMoment` | the day's light changing (dawn, dusk) |

The inventory is written as data (a JSON table beside `families.json`), each row naming its event kind or state and
its source in the code, before any sound is made.

### 3.2 The mapping is a table, held by checks

1. One table maps each event kind and each state parameter to a layer of the soundscape: its sound source, its count
   rule (one bird per job, up to a ceiling), its place in space, its loudness range.
2. A check holds the table to the closed list of events: every kind is mapped, or marked silent in the soundscape with
   its reason; a kind with no row fails, as `EventKindTests` does for the sound table today.
3. The same state always sounds the same: the generator is deterministic from the state and a seed, tested from
   recorded state, so that a test can say what a moment should sound like.

### 3.3 The generator

1. A pure piece in `AxKit.Core` (no window): from the state (the windows, their work, what waits) it computes the
   scene, a list of sources with their place, loudness and rhythm. Unit tested like every Core piece.
2. A presenter behind `EventDoor` (in `AxKit.Forms`) renders the scene: by axKit's own mixing of recorded samples, or
   by sending the scene out to a spatial audio engine (OSC or JSON, rule 8, off until he turns it on).
3. Samples are recorded natural sounds with a licence that allows their use, each kept with its source and licence,
   as the sounds of today are.
4. No third-party runtime dependency (root rules): the mixing is axKit's own code over the Windows audio APIs, as the
   sounds of today are.

### 3.4 The screen reader's voice comes first

1. The soundscape ducks or pauses while NVDA speaks, or stays out of the speech band; a measurement of masking with
   his ear decides which.
2. Density has a ceiling (a tree holds at most a few birds; more work makes the song busier, not louder).
3. Nothing in the soundscape is the only carrier of a fact: every state it shows is also said on a key.

### 3.5 Adaptation to the person

1. Settings, each a plain switch or choice (no hidden thresholds, his rule): the soundscape on or off, its loudness,
   its density, its environment (forest, shore, city, none, more later), which parameters it shows, mono in place of
   space, and a quiet hour.
2. Each environment is a pack of the same table: the same rows, other sounds, so that a person who cannot bear birds
   chooses a shore and keeps the same information.
3. Sensory needs differ widely (the page's section 5); every default is quiet and sparse, and the first start never
   turns it on by itself.

### 3.6 The command palette as choices in the place

1. The palette's commands of a moment (`CommandPalette`, the command inventory `window-commands.json`) are offered as
   choices in the place: walking to another tree is switching windows; listening closer to one bird is reading that
   job's line; sending the flock off is closing the window.
2. Each choice runs the same command as its key and its menu item, through the same gate (`CommandGate`), with the
   same question first where a command asks one. The place is a way of choosing, never a way around a question.
3. A choice is heard at once, with a fitting sound (the sense of agency, the page's section 4).

### 3.7 How it is measured

1. A workflow done with the soundscape and without: the steps, the time, and what he noticed without asking (the
   measure of `docs/why/measure.md`).
2. His ear for each sound and for the whole, at each stage (a hearing checkpoint per stage).
3. How long a session can run before it tires; a soundscape that tires is turned down by design, not by a threshold.

## 4. Open questions for him, when the sound design begins

1. Which comes first: axKit's own mixing, or the spatial audio engine of his friend?
2. Which parameters matter most to him in a working day (the inventory's rows to start with)?
3. Is the forest the first environment, and what is the second?
4. Does the command palette become a place in the first stage, or only after the soundscape is heard?
5. Are other people's sensory needs to be met by settings alone, or by a first-start form that asks?
