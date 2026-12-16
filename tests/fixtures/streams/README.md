# Stream fixtures

Each `*.jsonl` file here is one recorded case of Claude Code's non-interactive stream (`claude -p --input-format stream-json --output-format stream-json --verbose`), for the tests that replay the stream's model (docs/axChatCloud/stream-mode.md SM-10.1). They are written by the probe and never by hand:

```
dotnet build tools\ClaudeProbe -c Release -o <scratch>\claude-probe
<scratch>\claude-probe\ClaudeProbe.exe stream --record tests\fixtures\streams [--only <case>]
```

Every case is played against the installed Claude Code with the smallest model, with what axChatCloud's window will start it with: the stream's own options, each message sent back when it is taken (`--replay-user-messages`), and a permission tool for every question, which a stand-in answers as the case says. No session is saved.

## What a file holds

The first line is the recording's own: Claude Code's version, the day, and how the stand-in answered. Then one object a line, in the order of the clock, with `t`, the milliseconds since the process was started, and `k`:

- `in`: what the host wrote. `what` is `message` (with its `text`, and since 2026-12-05 its `uuid`, `message-1`, `message-2` in the order written), `interrupt` (with `cancel_queued` when it also cancels the waiting messages) or `mode` (with the request's `id`), or `closed` for standard input closed.
- `out`: a line Claude Code wrote, as `line`, reduced to the fields named for its kind in `tools/ClaudeProbe/StreamFixtureMaker.cs`. A kind not named there keeps its type alone.
- `ask` and `answer`: Claude Code asked about a `tool` with this `input`, and the stand-in answered `allow`, `deny`, `always`, or `answered` for a question of Claude's (the first option of each question). In the recordings before 2026-12-16 the question went to a permission tool; in the four of that day (`suggest-mode`, `suggest-rule`, `suggest-folder`, `hook-asks`) it came on the stream itself, as a control request, and its `ask` also keeps what Claude Code sent with it: `suggestions` (each with its `type`, `behavior`, `destination`, `mode`, its `rules` of a `toolName` and a `ruleContent`, its `directories`), `reason`, `reasonType` and, for a hook's question, `hookEvent`. The stand-in of the window scripts plays every `ask` as a control request, whichever way it was recorded.
- `exit`: the process ended, with its `code`.

## The expected files

`<case>.expected.txt` beside a recording is what the stream's model makes of it (`StreamModelTests`, through `StreamReplay`): each thing the host wrote and Claude Code wrote, in order and in kinds, with what the model raised under it (the bell, the response started, a message taken or "2 messages taken", an announcement, a turn Claude Code started by itself) and its facts after every change; then the conversation as it stands, every line with its kind and, for a heading, its level. The tests fail when the two disagree. After a deliberate change of the model, or a new recording, `AXCHATCLOUD_UPDATE_EXPECTED=1` writes them again: read the difference through. What a recording's model says is its own each time it is recorded, so a new recording changes the texts in these files, never what the model does with them.

## What a file does not hold

The maker is the whitelist that makes a fixture safe to commit. A field it does not name is not kept. Ids are numbers in the order they were met (`session-1`, `call-1`, `task-1`), also an id quoted inside a kept text (a plan file named after its session; `id-1` for one no field gave, since 2026-11-26). Since 2026-12-05 (docs/axChatCloud/stream-mode.md SM-5.10) a message the host wrote is `message-N` wherever its id stands (the `in` line, its state lines, its line come back, the end line's `user_message_uuids`, an interrupt's `still_queued` and `cancelled`), and any other id in those places is `other-N`; a user line keeps its origin's kind alone, and the start line of its capabilities only those the reader reads. The folder a case ran in is `C:\work`. Of a tool's result only whether it failed is kept, and its text when it did, or when the case ran only commands whose output it chose itself (`tool-output`). Thinking is kept as a kind without its text. The start line keeps the version, the permission mode, the model and the session's number: nothing of the user's commands, servers, skills or paths. A file that still held an e-mail address, an account path, the account's or the computer's name would have been refused and deleted.

## The cases

The window scripts use the same files: the stand-in of the stream (`tools/AxAutomate/StreamStandIn.cs`, `AxAutomate standin --stream <case>`) plays a recording to an axChatCloud window, so a change to a file here changes what every stand-in script of `tests/scripts/axChatCloud` meets (each names its case after `--stream`).

| File | Shows |
| :-- | :-- |
| `start` | The request a window sends first, answered before any message with the permission mode and the version; then a turn. |
| `turn` | One message, its reply, the turn's end. |
| `two-turns` | A second message after the first turn's end: a start line for each turn. |
| `headings` | A reply written in Markdown: two headings, a word in bold, a list, a fenced line of code, as one text. |
| `tool` | A tool call the user allows: the call, the question to the permission tool, the result, the reply. |
| `denied` | A tool call the user refuses: the result is an error with the answer's words, and the end counts the refusal. |
| `always` | A yes for the rest of the session: two calls of the same tool, one question. |
| `question` | A question of Claude's: the call carries the question, and so does the request to the permission tool. |
| `two-questions` | Two questions in one call, the second with several answers allowed. |
| `interrupt` | A running tool interrupted by the host, then a message that is answered. |
| `mid-turn` | A second message written while a tool runs. |
| `while-writing` | A second message written while a reply is being written. |
| `mode` | The permission mode set by the host before the first message. |
| `compact` | A turn, `/compact`, and a message after it. |
| `clear` | A turn, `/clear`, and a message after it. |
| `model` | `/model` with a name, which answers with one line, then a message. |
| `worker` | Work handed to a subagent, and the turn Claude Code starts by itself when it hands back. |
| `worker-background` | The same with the subagent asked for in the background, and with the window's ids: the first turn ends while the agent is counted in the background, the agent's own lines and its notice come between the turns, and Claude Code starts the second turn by itself, with no message, no state line and no id on its end (2.1.334, 2026-12-05). |
| `background` | A command run in the background, and the turn Claude Code starts by itself when it ends. |
| `failure` | A model that does not exist: the error's words, a failed end, the process gone. |
| `custom-command` | A custom command of the folder's own (`.claude/commands/probe-greet.md`, written by the probe first), which runs the model, then a message (2.1.332). |
| `choices` | The first request's answer with the models and their efforts, then `/model haiku`, `/effort low` and a message (2.1.332). |
| `tool-output` | Two commands and what they printed, kept whole: `seq 1 12`, twelve lines, and `true`, nothing (2.1.332, 2026-11-26). |
| `plan` | The mode set to plan, a plan written to Claude Code's own plans folder and shown with the plan tool, approved with manual approval (the mode `default` in the answer), the mode named after it, and the plan carried out, its Write asked about (2.1.332, 2026-11-26). |
| `two-mid-turn` | Two messages written while one tool runs, both taken up after its result and answered in one response (2.1.334, 2026-12-05). |
| `interrupt-waiting` | A running tool interrupted by the host while a second message waits; Claude Code then starts a turn of its own with that message (2.1.334, 2026-12-05). |
| `cancel-waiting` | A running tool interrupted by the host with the interrupt that also cancels the waiting messages, while a second message waits: that message is told cancelled, the interrupt's answer lists it, and no turn follows (2.1.334, 2026-12-05). |
| `prompt-blocked` | Three messages in a folder whose own UserPromptSubmit hook blocks the second: it is told queued, started and completed, with a start line, a note and a good end of no turns, whose text alone names the hook, its reason and the message again; the third message runs as usual (2.1.334, 2026-12-05). |
| `background-mid-turn` | A command run in the background that ends while a second command still runs in the same turn: its notice comes back in the user's place after the next tool result (2.1.334, 2026-12-05). |
| `interrupt-waiting-plain` | `interrupt-waiting` as it was recorded before the window wrote ids (2.1.334, 2026-12-05, from commit 95cf3edf): no state lines, for the model's way without them. |
| `two-mid-turn-plain` | `two-mid-turn` before the ids, the same (2.1.334, 2026-12-05). |
| `while-writing-plain` | `while-writing` before the ids, the same (2.1.327, 2026-11-17). |
| `suggest-mode` | A Write in the folder asked on the stream itself, with Claude Code's suggestion of the mode accept edits for the session; allowed once (2.1.334, 2026-12-16). |
| `suggest-rule` | A shell command (`git init`, which the model ran with the PowerShell tool) asked on the stream itself, with the suggestion of a rule for the folder's local settings, `PowerShell` with the content `git init`; allowed once (2.1.334, 2026-12-16). |
| `suggest-folder` | A Write to a folder beside the working folder, asked on the stream itself with the reason "Path is outside allowed working directories" and two suggestions, the mode accept edits and that folder, both for the session; refused (2.1.334, 2026-12-16). |
| `hook-asks` | A Write that a PreToolUse hook of the folder asks about (the probe writes the hook first), on the stream itself: the hook's reason, the reason's kind `hook`, the hook's event, and no suggestion; allowed once (2.1.334, 2026-12-16). |

The three files whose names end in `-plain`, and `worker` (whose new recording ran the subagent in the foreground and was not kept), are recordings from before the window wrote an id on its messages: they hold no state line and their start lines name no capability, so they are what an older Claude Code gives, and the model's way without the states (docs/axChatCloud/stream-mode.md SM-5.10) is tested on them. They are never recorded anew; their expected files are the ones of commit 95cf3edf, unchanged.

## What the recordings showed (Claude Code 2.1.327, 2026-11-17)

These are what the model is built on. Each is in the files; none is taken from the documentation alone.

- **Before the first message** the stream writes nothing by itself. A request of the host's, the one the Agent SDK sends first, is answered some 650 ms after the start, and the answer names the permission mode in force and Claude Code's version (`start`). It also names the account and lists the user's commands, agents and models: the fixture keeps the mode and the version alone.
- **The start line** comes at the beginning of every turn, also of a turn Claude Code starts by itself, and names the session and the permission mode.
- **A message comes back** as a line of the user's marked as a replay, a few milliseconds before the first line of the reply it starts. It is no early sign that the message was taken.
- **A message written while a tool runs** is taken up inside the running turn, after the tool's result: its replay line comes there, and one end line ends the turn for both messages (`mid-turn`).
- **A message written while a reply is being written** is not taken into that turn. The turn ends, its end line saying that nothing waits, and a turn of its own starts some 16 ms later (`while-writing`). So the count of waiting messages on an end line cannot say whether another turn follows.
- **A slash command** brings no replay of its own text. `/model` answers with one text of the assistant's and an end line that counts no turn (`num_turns` 0). `/clear` gives a line that says the conversation was emptied, a start line with a new session, and such an end line. `/compact` gives a status line that says compacting, some seconds later a status line that says nothing, a start line, the boundary, a line written in the user's place that holds the summary, a replay line that holds the command's own output in a tag, and such an end line.
- **A permission question** reaches the permission tool some 25 to 40 ms after the line of the call. A no comes back as the call's result marked as an error, with the words the tool answered, and the turn's end names the tool refused.
- **A question of Claude's** is a call of a tool of its own: the call's line carries the questions, each with its header, its options and whether several may be chosen, and the permission tool is asked with the same. Its result is a sentence for the model.
- **An interrupt** is answered at once; the running tool's result comes back as an error, then a line of the user's that says the request was interrupted, then an end line marked as an error with Claude Code's word for it. The process answers the next message.
- **Work in the background** is listed whole each time it changes: each task with its kind (a shell's command, an agent), its description and, for an agent, its type. A task's start, change and end come as lines of their own. When a task in the background ends, Claude Code starts a turn by itself: a start line, a reply, an end, with no line of the user's before it.
- **A subagent's own lines** carry the id of the call that started it; the lines of the conversation itself carry none.
- **A failure of the service** (a model that does not exist) is a text of the assistant's marked as an error with a word for its kind, an end line marked as an error, and the process ends with code 1.
- **The permission mode** set by the host is answered, a status line names the new mode, and the next start line names it too.

## What the recordings of 2026-11-25 showed (Claude Code 2.1.332)

- **A command that runs the model** (a custom command) comes back, unlike a command Claude Code runs by itself: a line of the user's marked as a replay, whose text is Claude Code's tags, `<command-message>probe-greet</command-message>` and `<command-name>/probe-greet</command-name>`, just before the turn's thinking and texts. The turn's end counts one turn (`custom-command`).
- **The first request's answer** lists the models, each with the name Claude Code takes (`haiku`), the name it shows, its words, and the efforts it takes, low to high; one model listed none. The start line names the model in use by its full name (`choices`). The fixture keeps these and the mode and the version; since this day it also keeps the start line's model.
- **`/model` and `/effort` with a value** are taken while the run goes on, as messages: each brings no replay of its own text, one text of the assistant's that says what was set "for this session only", and an end that counts no turn (`choices`).

## What the recordings of 2026-11-26 showed (Claude Code 2.1.332)

- **A tool's result** is a line of the user's whose content is everything the tool gave back, also when the call went well: the twelve lines `seq 1 12` printed, and for a command that printed nothing the words "(Bash completed with no output)" (`tool-output`). Claude Code's screen shows three of the twelve and "… +9 lines (ctrl+o to expand)", and "(No output)" for the second (measured the same day with `tools/PtyCapture`).
- **A plan** (`plan`): after the mode request for plan mode is answered and a status note names the mode, Claude writes its plan to a file under Claude Code's own `.claude\plans` folder, unasked, then calls the plan tool with `plan` (the plan in Markdown) and `planFilePath`, and Claude Code asks its permission tool with that input. A yes whose answer gives the mode `default` (`updatedPermissions` of the kind `setMode`) is followed at once by a status note that names it, and the Write that carries the plan out is asked about, as manual mode asks.

## What the recordings of 2026-12-05 showed (Claude Code 2.1.334)

- **Two messages written while one tool runs** come back as two replay lines, one after the other, right after the tool's result, in the order they were written; Claude answers them in one response (Haiku answered the last alone), and one end line ends the turn (`two-mid-turn`). The model says the taking once, with the count, at the first line that is no message come back and no state line.
- **An interrupt while a message waits** ends the running turn as any interrupt does (the tool's result an error, the line that says the request was interrupted, an end line marked as an error with `aborted_tools`). Claude Code then starts a turn of its own: a start line, the waiting message's replay line, the reply and an end line (`interrupt-waiting`). So a message that was queued is still awaited after an end line.
- **A message's states** (all cases recorded anew the same day with the window's id on each message, but `worker`): each message, and each slash command, is told `queued` at once, `started` when Claude takes it up (before the start line of its turn, or for one written mid-turn right after its line comes back), and `completed` after its response: at a good end the message answered last is told completed, then the end line, which names every message the turn answered in `user_message_uuids`, then the turn's first message. `idle` came only on a `cancelled` line (`interrupt`, `cancel-waiting`, `failure`). A message that waited through a plain interrupt is told `started` right after the interrupted end (`interrupt-waiting`); the interrupt that cancels tells the waiting message `cancelled` before its answer, and no turn follows (`cancel-waiting`). The model goes by these states (SM-5.10).
- **The count of queued turns** on every end line is the number of the host's messages told `queued` and never `started` at that moment: 1 at the first end of `while-writing` and of `interrupt-waiting`, 0 at every other end; at each `idle` line and each interrupt's answer no such message is left but those the answer lists under `still_queued`. The model ends a message Claude Code holds no more by this (SM-5.10), at the ends of a model's turn alone (a turn ended well, `while-writing`, and an interrupted one, `interrupt-waiting`, are the only ends recorded with a message waiting; no command's, failed or blocked end is), and `StreamModelTests` reads it off every recording again, so that a new recording that disagrees fails there.
- **A command in the background that ends while the turn runs**: the system lines say it ended (`task_updated`, `task_notification`, the list of background tasks emptied); after the next tool result Claude Code writes a line of the user's marked as a replay whose one text is its notice, `<task-notification>` with the task's id, the call's id, the output file, the status and a summary, and Claude goes on in the same turn (`background-mid-turn`). The notice is no message of the user's. The maker gives the task, the call and the output file fixed words (`task-1`, `call-1`, `C:\work\task-1.output`).

## What the recordings of 2026-12-16 showed (Claude Code 2.1.334)

- **A question on the stream itself** (the permission tool's option given `stdio`): a control request of the kind `can_use_tool` comes some 40 to 500 ms after the line of the call, with the tool, the input and the call's id as the permission tool was given them, and besides them a description, a display name, and, when Claude Code has them, its suggestions for a lasting yes and its reason for asking. The host answers with a control response for the request's id, and Claude Code writes a control response with that id back before the tool's result.
- **The suggestions**: for a Write in the folder, the mode accept edits for the session (`suggest-mode`); for a shell command, a rule for the folder's local settings that names the tool and the command (`suggest-rule`); for a Write beside the folder, the mode and that folder, both for the session, with the reason's kind `workingDir` (`suggest-folder`).
- **A hook's question** carries the hook's own reason, the reason's kind `hook` and the hook's event, and no suggestion (`hook-asks`).
