# The sounds of axKit

A sound of axKit tells you that a moment of one kind has come. This page names every sound in words, grouped by the kind of moment. Each line says what you hear, its shape, when you hear it, and the switch that turns it off, with its place in the menus.

A moment that has no sound is not on this page. Some sounds are heard in one or two apps only, and their switch names those apps.

Most of these sounds can be replaced by a sound file of your own: Options, Open the sounds folder, in any window. The folder holds a list of the names a file can have.

## How the sounds are designed

How a sound of axKit is designed. Each class of events has its design: what the class is to the ear, which way the pitch of its sounds goes, the voices it uses and how long a sound of it lasts at most. Each sound has its shape: its voice, its direction, its length and its register. A new sound starts from its class's design, and is given to a kind only by the maintainer's ear.

The rules the maintainer gave:

- What goes away from you falls in pitch, as a sound moving away does, and what comes to you rises. A message you send goes away from you. The maintainer, 2026-12-21, as he chose the sound of a message sent: one quick swoop downward.
- A refusal is the refused sound and then words that say why. Every refusal has its sentence, a setting turns the sentences off, and the sound always plays. The maintainer, 2026-12-21.
- The same kind of event sounds the same everywhere: a window or a control never plays a sound itself, it raises the kind, and the kind's sound comes from one table. Bundle rule 13, the maintainer's direction of 2026-11-17.
- An opening is a sound, not words: what opens says so by its sound, and its explanation waits until you ask for it. The maintainer's rule for every opening: a form says only its title and the word form.

A shape is said in these words. The voices:

- note: a smooth tone, one pitch at a time.
- bell: a small bell, struck and ringing away.
- swoop: a tone that glides from one pitch to another.
- strike: a tiny struck click, a tone under a burst of noise.
- knock: a wooden bonk, its pitch dropping fast.
- pop: a tiny mouth pop, its pitch dropping fast.
- tick: a very short glassy tick.
- buzz: a flat buzzer's tone.
- chord: slow soft chords that last.
- voice: a recorded voice speaking.

The direction, from the first pitch to the last:

- rising: its last pitch is higher than its first.
- falling: its last pitch is lower than its first.
- level: it ends on the pitch it began on.
- no one pitch: it has no one line of pitch: chords, or a voice.
- varies: it differs from app to app.

The register, by the main pitch, each pitch counted for as long as it sounds:

- low: its main pitch is below 500 hertz.
- middle: its main pitch is from 500 up to 1000 hertz.
- high: its main pitch is 1000 hertz or more.
- none: it has no one pitch.
- varies: it differs from app to app.

## What came of your own command

Short marks right after your key, over before NVDA speaks, so that the words after them are never late. Which way the pitch goes says what came of the key: up for what you gained, down for what went away or did not happen, level for where you now are.

Its design:

- Where you now are is level, a mark on the place you landed; a heading, which begins a part, leaps up. Direction: level or rising. From: as built.
- What you gained, or what comes back to you, rises: a bookmark added, rows selected, an answer charged, a command recalled. Direction: rising. From: the maintainer's rule of direction of 2026-12-21 and as built.
- What goes away from you falls: a message or an answer sent, a bookmark taken out, rows deselected, a charge lost. Direction: falling. From: the maintainer's rule of direction of 2026-12-21.
- When nothing came of the key, it falls: nothing there, no command, a refusal, a failure. A refusal is its sound and then the words that say why. Direction: falling. From: the maintainer's rule of refusals of 2026-12-21 and as built.
- A way of working that starts, as the focus enters a form, a list, a field or a text, is a bell's quick rising mark and then its kind going down. These four are longer, up to 0.7 seconds. Direction: falling. Up to 700 milliseconds. From: the maintainer's rule of openings and as built.
- A key whose work is not built yet says what it will do in a recorded voice. Direction: no one pitch. Up to 2603 milliseconds. From: as built.
- Voices: note, bell, swoop, strike, knock, tick, buzz and voice.
- At most 320 milliseconds, unless a line above says more.

### Its sounds

- A short note that leaps up an octave. Shape: note, rising, 85 milliseconds, middle. When: The move landed on a heading of a text or on a section row of a list. Switch: in every window, Options, Text, Sound on headings.
- One small, bright, high bell. Shape: bell, level, 160 milliseconds, high. When: The move landed on a row that is one of your bookmarks. Switch: none, it always plays.
- One tiny click. Shape: strike, level, 22 milliseconds, high. When: The move landed on a row that is selected. Switch: none, it always plays.
- A very short, high, glassy tick. Shape: tick, level, 6 milliseconds, high. When: In a text's navigation mode, a letter was taken as a command that has somewhere to go. Switch: none, it always plays.
- A short low buzz. Shape: buzz, level, 110 milliseconds, low. When: The command ran and there is nothing of that kind to go to: no next heading, no match, nothing found. This sound follows a letter in a text's navigation mode. Switch: none, it always plays.
- A short, loud note that drops an octave. Shape: note, falling, 135 milliseconds, low. When: The command ran and there is nothing of that kind to go to: no next heading, no match, nothing found. This sound follows a typed name that no entry starts with, a search of the command palette or a hotkey window with no match, a section or heading jump in an item window, and axTask's search of every list. Switch: none, it always plays.
- A short, loud note that drops an octave. Shape: note, falling, 135 milliseconds, low. When: Nothing further that way: the first or last entry of a list, Up on the first row or Down on the last row of a text, the top level, a row that cannot be gone into, the end of the history, a key that selects as it moves at an end of the list. Switch: none, it always plays.
- A short wooden bonk, falling a little. Shape: knock, falling, 70 milliseconds, low. When: The key has no command where you are. This sound follows a plain key that would type, in a text's navigation mode. Switch: none, it always plays.
- A short, loud note that drops an octave. Shape: note, falling, 135 milliseconds, low. When: The key has no command where you are. This sound follows Ctrl+Enter where the window has no main action, Ctrl+Space where there is no text with modes, Space on a row that cannot be checked, and an action key with no action. Switch: none, it always plays.
- A short, loud note that drops an octave. Shape: note, falling, 135 milliseconds, low. When: The change you asked for is not allowed here and nothing changed: navigation mode, a read-only text, a locked database, a form with a field still empty. Also a key that answers pressed in the first second of a question or of a notice (every notice but one your own command opened at once), in the first second after you arrived on it, while your answer is still on its way, or, in a notice your own command opened, while the key that opened it is still down: the key was held back and answered nothing. In a question's list that is Enter, Escape, Space and everything typed, and a tick of a box by a click; in a notice Enter and Escape, with Shift or without, Ctrl+Enter, Space on a button, a button's letter with Alt and a click on a button. And Enter in the field of a conversation window in the second after the window put you back into it from a question or a notice that held its keys. Switch: none, it always plays.
- A short wooden bonk, falling a little. Shape: knock, falling, 70 milliseconds, low. When: The question the program asks was read again: you typed a character in its list of answers (any but Space, which ticks an answer), or pressed the key that reads it again. This sound plays when you type a character in the list of a question Claude asks: nothing was answered, and the question is read again. Switch: none, it always plays.
- Two quick bright bells, the second higher. Shape: bell, rising, 180 milliseconds, high. When: Your command made a bookmark of the entry you are on, or of the selected entries. Switch: none, it always plays.
- Two quick bright bells, the second lower. Shape: bell, falling, 180 milliseconds, high. When: Your command took the entry you are on, the selected entries or a line of the bookmarks of Ctrl+B out of the bookmarks. Switch: none, it always plays.
- Two tiny clicks, the second higher. Shape: strike, rising, 44 milliseconds, high. When: Your command selected a row of a list, or several. Switch: none, it always plays.
- Two tiny clicks, the second lower. Shape: strike, falling, 44 milliseconds, high. When: Your command deselected a row of a list, or several, and selected none. Switch: none, it always plays.
- A quick swoop down, then a small bell. Shape: swoop and bell, rising, 230 milliseconds, high. When: The work of your own command succeeded where no window of axKit shows it: the program you are in shows the result and axKit says nothing in words. Switch: none, it always plays.
- A quick swoop downward. Shape: swoop, falling, 120 milliseconds, middle. When: Your message, command or answer went out to the program underneath. Switch: in axChatCloud, Options, Sounds, Chimes: ready, sent, replying, done, question; in axTerminal, Options, Sounds, Chimes: ready, sent, done, question; in axChatLocal, Options, Sounds, Chimes: ready, sent, replying, done.
- A quick swoop up that holds its top note. Shape: swoop and note, rising, 320 milliseconds, middle. When: You pressed Enter in the list of a question that came by itself (Claude's question, a permission, an approval, a program's question, an AI assistant's request): the first Enter answers nothing and charges the answer; the next Enter sends it, however long after, unless another key came between. Or you pressed Escape there: the first Escape leaves nothing and charges leaving; the next Escape leaves. Switch: none, it always plays.
- A quick swoop down. Shape: swoop, falling, 200 milliseconds, middle. When: The charged answer or the charged leaving of a question was lost: you pressed another key in its list (an arrow, a letter, a number, Tab, a key of the window; Escape on a charged answer, Enter on a charged leaving), the focus left the list, or the question was shown again or taken away. Switch: none, it always plays.
- A low note, then a quick swoop down and away. Shape: note and swoop, falling, 240 milliseconds, middle. When: The second Enter sent the charged answer of a question that came by itself. Switch: none, it always plays.
- Three quick struck notes going down. Shape: strike, falling, 180 milliseconds, middle. When: The second Escape left the list of a question that came by itself, as one Escape did before: the question cancelled, an AI assistant's request answered No, a list gone back from. Or Shift+Escape left it at once. Switch: none, it always plays.
- Two quick notes, the second a little higher. Shape: note, rising, 85 milliseconds, middle. When: An earlier command came back into the field from the history. Switch: none, it always plays.
- Three quick bell beeps running up, then two beeps and a held tone, and the same again lower. The longest of the four entry sounds. Shape: bell, falling, 700 milliseconds, middle. When: The focus entered a form from outside it: several things asked for one action, Tab between them. Once for the form; moving between its controls is silent. Switch: in every window, Options, Text, Entry sounds.
- Three quick bell beeps running up, then four quick beeps going down by steps. Shape: bell, falling, 400 milliseconds, middle. When: The focus entered a list from outside it: one opened, Tab or F6 came to it, a notice closed over it, the window started on it. Moving inside it is silent. Switch: in every window, Options, Text, Entry sounds.
- Three quick bell beeps running up, then one held tone. Shape: bell, falling, 440 milliseconds, middle. When: The focus entered a field to type in from outside it: a message field, a document, a name asked for, Find, the command palette, a rename in place. Switch: in every window, Options, Text, Entry sounds.
- Three quick bell beeps running up, then one held tone, an octave lower than a field's and a little softer. Shape: bell, falling, 440 milliseconds, low. When: The focus entered a text to read from outside it: a conversation, a help text, a question's words with its buttons, an answer, a file shown read-only. Switch: in every window, Options, Text, Entry sounds.
- A quick trill on two high notes. Shape: note, rising, 245 milliseconds, high. When: The command could not do it. This sound plays when the failure opens a notice, when a program that an action of an axTask list ran fails, and when a reply in axChatLocal fails. Elsewhere a failure told in one line has no sound. Switch: in axChatCloud, Options, Sounds, Chimes: ready, sent, replying, done, question; in axTerminal, Options, Sounds, Chimes: ready, sent, done, question. In the other windows it has no switch.
- A voice saying: This will soon run an automation. Shape: voice, no one pitch, 2603 milliseconds. When: Ctrl+Shift+Slash was pressed in any program: the key of running an automation from anywhere, whose work is not built yet. Switch: none, it always plays.

## Something arrived

What comes in while you are busy with something else: ticks too short to stop for, and small bells for what you will want to go and hear. What comes to you rises.

Its design:

- What comes to you rises; a tick too short to carry a pitch may be level. Direction: rising or level. From: the maintainer's rule of direction of 2026-12-21 and as built.
- Voices: strike, pop and bell.
- At most 450 milliseconds, unless a line above says more.

### Its sounds

- A tiny typewriter strike, over at once. Shape: strike, level, 10 milliseconds, high. When: A line of output arrived from the program. Switch: in axChatCloud, Options, Sounds, Ticks for new lines and tool calls; in axTerminal, Options, Sounds, Ticks for new lines.
- A tiny mouth pop, its pitch falling. Shape: pop, falling, 30 milliseconds, low. When: Claude called a tool. Switch: in axChatCloud, Options, Sounds, Ticks for new lines and tool calls.
- Two small soft bells, the second higher and ringing out. Shape: bell, rising, 450 milliseconds, high. When: A piece of Claude's reply arrived while you were typing a message: the message field shows, has the focus in the window in front and holds text. A piece is one stop of the C key, a claude: line, so a long turn with tool calls between its texts rings several times; thinking, a tool call, a question, a notice and a conversation read back in ring nothing. Switch: in axChatCloud, Options, Sounds, Chimes: ready, sent, replying, done, question.

## Where the program stands

The steps of a turn with the program underneath, in one to three smooth notes at an even pace, as built since the first versions: rising opens, falling closes, one note says where it stands. While the program works, soft music that lasts.

Its design:

- What opens rises: Claude begins its reply. Direction: rising. From: as built.
- What closes falls: the turn is over. Direction: falling. From: as built.
- One note says where the program stands: it is ready. Direction: level. From: as built.
- What lasts has no line of pitch: the working music goes round while the program works. Direction: no one pitch. Up to 14000 milliseconds. From: as built.
- Voices: note and chord.
- At most 400 milliseconds, unless a line above says more.

### Its sounds

- One high note. Shape: note, level, 120 milliseconds, high. When: The program is ready for your first message or command of this run. Switch: in axChatCloud, Options, Sounds, Chimes: ready, sent, replying, done, question; in axTerminal, Options, Sounds, Chimes: ready, sent, done, question; in axChatLocal, Options, Sounds, Chimes: ready, sent, replying, done.
- Three notes rising, the last one held. Shape: note, rising, 400 milliseconds, middle. When: Claude began its reply. Switch: in axChatCloud, Options, Sounds, Chimes: ready, sent, replying, done, question; in axChatLocal, Options, Sounds, Chimes: ready, sent, replying, done.
- Four slow, soft chords with a faint ping in each, going round without a break for as long as the work goes on. Shape: chord, no one pitch, 14000 milliseconds, low. When: The program is working: Claude on a turn, a command running in the shell. Switch: in axChatCloud, Options, Sounds, Background music while Claude works, or Ctrl+M; in axTerminal, Options, Sounds, Background music while a command runs, or Ctrl+M; in axChatLocal, Options, Sounds, Background music while a reply is on its way, or Ctrl+M. It is off until you turn it on.
- Three notes falling, the last one held. Shape: note, falling, 400 milliseconds, middle. When: The turn is over: Claude finished, a shell command finished, a program that an action of an axTask list ran ended without an error, the last file of axMedia's queue ended. Switch: in axChatCloud, Options, Sounds, Chimes: ready, sent, replying, done, question; in axTerminal, Options, Sounds, Chimes: ready, sent, done, question; in axChatLocal, Options, Sounds, Chimes: ready, sent, replying, done. In axMedia and axTask it has no switch.

## Something asks you

The attention requests: one system for everything that asks you by itself. Something comes to you and wants your answer: high notes at the even pace of the chimes, rising or on one note; what asks to act beyond the window is the loudest, and the call from a window behind the longest.

Its design:

- What comes to you and asks rises, or stays on one note. Direction: rising or level. From: the maintainer's rule of direction of 2026-12-21 and as built.
- The call from a window behind rises twice and holds, long and loud, so that it is heard from another window. Direction: rising. Up to 1400 milliseconds. From: the maintainer's rule of direction of 2026-12-21 and as built.
- Voices: note and swoop.
- At most 400 milliseconds, unless a line above says more.

### The attention requests

Everything that asks you by itself is one system. Each request has a sound of its own, chosen by the maintainer's ear. Its words are your word, Attention unless you changed it, then the request's name. Each request is raised at the event door with its kind, its sound and its words alike.

No part is shared by the requests and none is made of two parts: each keeps the sound it has, by the maintainer's ear on 2026-12-21, 'it is fine as is'. Every request that arrives by itself goes through one place of the window base: its sound is raised at the door by its own kind, and your word before it goes through the door as the same kind.

- Question: The program asks you to choose an answer. Today: The notice trill when axChatCloud shows it as a list, the same note twice where it cannot. In axChatCloud your word comes first, then the question; axTerminal's guess that a program asks has no word.
- Permission request: Claude Code asks leave to use a tool. Today: As a question in axChatCloud: the notice trill, and your word before it.
- Approval: Claude Code asks you to approve its plan. Today: As a question in axChatCloud: the notice trill, and your word before it.
- Automation request: An AI assistant asks to run a command of this window that acts outside it. Today: An alarm of its own, five falling swoops, and your word before the request's name, in every window, also where it is asked in a notice.
- Request to open an app: The notice that asks whether to open an app: Open, the app's name, and a question mark. Today: The notice trill, as a notice that arrived by itself, then your word, then the notice's name, Open axTask?. Its kind at the door is that of a notice that arrived by itself; a kind of its own waits for the maintainer.
- Notice that arrived by itself: An update found at start, settings that do not read, a hotkey taken, a program missing, an unexpected error. Today: The notice trill, then your word, then the notice's title and its own text.
- Late notice: A notice that comes some time after your command, when its work is finished. Today: No sound and no word before it: these notices are not marked as coming by themselves.
- The call from a window behind: The program is done or asks while its window is not in front. Today: A call of its own, three notes rising twice, in place of the sound of what is done or asks, and the words of the event behind it.
- A failure told in a notice: The command could not do it, and the error opens a notice marked as coming by itself. Today: The notice trill as the error notice opens, then the notice's title and its text; your word before the title only when the error does not answer your own key (after work that went on, a timer, a run through axKit Tools), by the maintainer's decision of 2026-12-21, 'No, not after my own command'. The kind is in the class of your own command.
- The unlock question after axPass locked itself: axPass locked the database by itself and asks for the master password again. Today: No sound; the word Locked, then the unlock question as a late notice. The kind is in the class of work that goes on behind.

### Its sounds

- A quick trill on two high notes. Shape: note, rising, 245 milliseconds, high. When: The program asks a question or a permission. This sound plays when axChatCloud shows the question as a list of answers in the window. Switch: in axChatCloud, Options, Sounds, Chimes: ready, sent, replying, done, question; in axTerminal, Options, Sounds, Chimes: ready, sent, done, question. In the other windows it has no switch.
- The same note twice. Shape: note, level, 220 milliseconds, middle. When: The program asks a question or a permission. This sound plays when the question cannot be shown as a list, and when axTerminal guesses that a program asks. Switch: in axChatCloud, Options, Sounds, Chimes: ready, sent, replying, done, question; in axTerminal, Options, Sounds, Chimes: ready, sent, done, question.
- An alarm: five quick high swoops, each falling. The loudest of the sounds. Shape: swoop, falling, 400 milliseconds, high. When: An AI assistant asks to run a command of this window that acts outside the window. Switch: in axChatCloud, Options, Sounds, Chimes: ready, sent, replying, done, question; in axTerminal, Options, Sounds, Chimes: ready, sent, done, question. In the other windows it has no switch. The words are said either way.
- A quick trill on two high notes. Shape: note, rising, 245 milliseconds, high. When: A notice opened that no command of yours asked for: an update was found at start, the settings could not be read or saved, a hotkey is taken, a program is missing, the folder is gone, a repository wants to be trusted, the window met an unexpected error. Switch: in axChatCloud, Options, Sounds, Chimes: ready, sent, replying, done, question; in axTerminal, Options, Sounds, Chimes: ready, sent, done, question. In the other windows it has no switch.
- Three notes rising to a long held one, and the same once more. Long and loud. Shape: note, rising, 1400 milliseconds, high. When: The program is done or asks while its window is not in front. Switch: in axChatCloud, Claude Code, When Claude is done, Louder alert when the window is in the background; in axTerminal, Options, When a command is done, Louder alert when the window is in the background; in axChatLocal, Options, When the reply is done, Louder alert when the window is in the background. It is off until you turn it on.

## Work that goes on behind

Work that runs while you do something else, soft enough to speak over: quick bells as punctuation when work starts and ends, and slow chords while it runs. What arrives rises, what leaves falls.

Its design:

- Work that starts rises. Direction: rising. From: the maintainer's rule of direction of 2026-12-21 and as built.
- Work that ends falls. Direction: falling. From: the maintainer's rule of direction of 2026-12-21 and as built.
- Work that still runs is a slow chord with a long tail, again after a pause. Direction: no one pitch. Up to 4600 milliseconds. From: as built.
- What an AI assistant did for you while the window was behind reaches you, and rises. Direction: rising. From: the maintainer's rule of direction of 2026-12-21 and as built.
- Voices: bell and chord.
- At most 750 milliseconds, unless a line above says more.

### Its sounds

- Three quick bell notes rising, with a sparkle. Shape: bell, rising, 750 milliseconds, middle. When: Claude started work in the background: an agent, a shell, a workflow. Switch: in axChatCloud, Claude Code, Background work, Play a sound when background work starts and ends.
- A slow, soft chord with a long tail, with a note more for each thing running. It comes again after a pause for as long as the work runs. Shape: chord, no one pitch, 4600 milliseconds, low. When: Work is still running in the background. Switch: in axChatCloud, Claude Code, Background work, Play a sound while background work runs; in axChatCloud, Options, Sounds, Background music while Claude works, or Ctrl+M. It is off at first, because background music is off until you turn it on.
- Three quick bell notes falling, with a sparkle. Shape: bell, falling, 750 milliseconds, middle. When: Work in the background finished. Switch: in axChatCloud, Claude Code, Background work, Play a sound when background work starts and ends.
- A quick trill on two high notes. Shape: note, rising, 245 milliseconds, high. When: An AI assistant ran a command of this window or added a task. This sound plays only while the window is not in front, once for a burst of commands. Switch: none, it always plays.

## The window itself

A window opening is a sound and not words: the same quick rising mark for every window, then, after a breath, the app's own figure in the voice of its kind of window. The kind tells you what to expect, the notes whose window it is.

Its design:

- The mark of a window coming up rises, the same for every window. Direction: rising. From: the maintainer's rule of openings, the maintainer's rule of direction of 2026-12-21 and as built.
- The figure after the mark names the window by its notes; which way it goes carries no meaning. Direction: any way. From: the maintainer's rule of openings and as built.
- A window that comes back to you with your unsent text rises. Direction: rising. From: the maintainer's rule of direction of 2026-12-21 and as built.
- Voices: note, pop, strike and knock.
- At most 210 milliseconds, unless a line above says more.

### Its sounds

- Five very quick notes running up, the same for every window. Shape: note, rising, 125 milliseconds, middle. When: A window opened, or a hotkey or a second start brought it up from out of sight. Heard as early as the opening is known: a start plays it before its window is made, a hotkey or a hand-over before anything else of the showing. A start that shows nothing (at sign-in, hidden, or handing its file to the window already open) plays nothing; a window that only gets the focus back plays nothing. This part begins the sound of every window opening, whatever its type. Switch: in every window, Options, Text, Sound on opening a window.
- After the mark, one held note: a text editor whose app has no notes of its own. axDown's own figure is this same note. Shape: note, level, 140 milliseconds, middle. When: A window opened, or a hotkey or a second start brought it up from out of sight. Heard as early as the opening is known: a start plays it before its window is made, a hotkey or a hand-over before anything else of the showing. A start that shows nothing (at sign-in, hidden, or handing its file to the window already open) plays nothing; a window that only gets the focus back plays nothing. This part follows the mark when a text editor whose app has no figure of its own opens; none today. Switch: in every window, Options, Text, Sound on opening a window.
- After the mark, two tiny pops, the second lower, as two voices taking turns: a conversation window whose app has no notes of its own. axChatCloud's own figure is these same pops. Shape: pop, falling, 120 milliseconds, low. When: A window opened, or a hotkey or a second start brought it up from out of sight. Heard as early as the opening is known: a start plays it before its window is made, a hotkey or a hand-over before anything else of the showing. A start that shows nothing (at sign-in, hidden, or handing its file to the window already open) plays nothing; a window that only gets the focus back plays nothing. This part follows the mark when a conversation window whose app has no figure of its own opens; none today. Switch: in every window, Options, Text, Sound on opening a window.
- After the mark, three struck notes going down, as rows of a list: an item window whose app has no notes of its own. axFile's own figure is these same notes. Shape: strike, falling, 150 milliseconds, middle. When: A window opened, or a hotkey or a second start brought it up from out of sight. Heard as early as the opening is known: a start plays it before its window is made, a hotkey or a hand-over before anything else of the showing. A start that shows nothing (at sign-in, hidden, or handing its file to the window already open) plays nothing; a window that only gets the focus back plays nothing. This part follows the mark when an item window whose app has no figure of its own opens; none today. Switch: in every window, Options, Text, Sound on opening a window.
- After the mark, a quick double knock: a hotkey window whose app has no notes of its own. axStart's own figure is this same knock. Shape: knock, falling, 140 milliseconds, low. When: A window opened, or a hotkey or a second start brought it up from out of sight. Heard as early as the opening is known: a start plays it before its window is made, a hotkey or a hand-over before anything else of the showing. A start that shows nothing (at sign-in, hidden, or handing its file to the window already open) plays nothing; a window that only gets the focus back plays nothing. This part follows the mark when a hotkey window whose app has no figure of its own opens; none today. Switch: in every window, Options, Text, Sound on opening a window.
- After the mark, the voice of the kind of window with the app's own notes: the same kind of sound for every app of a kind, in a different order or pitch for each app, so that you hear whose window it is. Shape: its voice, its direction and its register vary by app; at most 210 milliseconds. When: A window opened, or a hotkey or a second start brought it up from out of sight. Heard as early as the opening is known: a start plays it before its window is made, a hotkey or a hand-over before anything else of the showing. A start that shows nothing (at sign-in, hidden, or handing its file to the window already open) plays nothing; a window that only gets the focus back plays nothing. This part follows the mark when a window of an app with its own figure opens: every app's window today, axTemplate's browser and launcher each with their own. Switch: in every window, Options, Text, Sound on opening a window.
- Two quick notes, the second a little higher. Shape: note, rising, 85 milliseconds, middle. When: A hotkey brought axChatCloud's window back while the message field still held unsent text. Switch: none, it always plays.

## Sounds that do not follow their class

Each of these goes against the design of its class, in its direction, its voice or its length. The maintainer has heard some of them again and kept them as they are; the others wait for that hearing.

Waiting for the maintainer's ear:

None today.

Kept as they are by the maintainer's ear:

- The command ran and there is nothing of that kind to go to, in What came of your own command: A short low buzz. It is level, where its class says: When nothing came of the key, it falls: nothing there, no command, a refusal, a failure. A refusal is its sound and then the words that say why. Kept as it is by the maintainer's ear, 2026-12-21: 'All stay as they are'.
- The command could not do it, in What came of your own command: A quick trill on two high notes. It is rising, where its class says: When nothing came of the key, it falls: nothing there, no command, a refusal, a failure. A refusal is its sound and then the words that say why. Kept as it is by the maintainer's ear, 2026-12-21: 'All stay as they are'.
- Claude called a tool, in Something arrived: A tiny mouth pop, its pitch falling. It is falling, where its class says: What comes to you rises; a tick too short to carry a pitch may be level. Kept as it is by the maintainer's ear, 2026-12-21: 'All stay as they are'.
- An AI assistant asks to run a command of this window that acts outside the window, in Something asks you: An alarm: five quick high swoops, each falling. The loudest of the sounds. It is falling, where its class says: What comes to you and asks rises, or stays on one note. Kept as it is by the maintainer's ear, 2026-12-21: 'All stay as they are'.
- An AI assistant ran a command of this window or added a task, in Work that goes on behind: A quick trill on two high notes. Its voice is note, and the voices of its class are bell and chord. Kept as it is by the maintainer's ear, 2026-12-21: 'All stay as they are'.

### The attention requests that do not follow the system yet

Each request below is not yet what the rule of the attention requests says: a sound, the word before its name, and its own kind at the door.

- Question: The word Attention comes before it in some windows only.
- Late notice: It has no sound. The word Attention does not come before it.
- The call from a window behind: The word Attention does not come before it.
- A failure told in a notice: Its kind is in another class, What came of your own command.
- The unlock question after axPass locked itself: Its kind is in another class, Work that goes on behind. It has no sound. The word Attention does not come before it.
