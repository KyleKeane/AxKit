# ClaudeProbe: Claude Code's non-interactive stream, measured

A measuring tool for axChatCloud (`docs/axChatCloud/stream-mode.md`). It plays a fixed set of cases against the installed Claude Code over its non-interactive stream, the way axChatCloud starts it, and says in kinds, names and times what came back; with `--record` it writes a set of recordings as the stream fixtures of `tests/fixtures/streams`, through a whitelist.

It was the scratch probe of 2026-11-15; its usage text still calls it `probe`. The program is `ClaudeProbe.exe`. Its first measurement, Claude Code's screen in a pseudo console with hooks and the session file on one clock, and the timeline fixtures made from it, went with the screen on 2026-12-04; git keeps them.

## What it is, and what it is not

It is a measuring tool of the repository: never shipped, never part of `AxKit.exe`, never started by axKit. It opens no window and listens on no network port; the cases of the relay open a named pipe of their own, as a window does.

## 1. Rules for whoever runs it

1. Build it into a scratch folder, never into a folder of the repository: `dotnet build tools\ClaudeProbe -c Release -o <scratch folder>`, then `dotnet build-server shutdown`. The build compiles `AxKit.Core` and `AxChatCloud.Core` too; it never touches `src\AxKit\bin`, which a running axKit holds.
2. One run at a time, the model `haiku` (the default), short prompts: the user's account pays.
3. It works in a folder of its own under the temporary folder and deletes it; never in a folder of the user's.
4. What you read from a run is what it prints, which goes through its redaction: the profile folder becomes `%USERPROFILE%`, e-mail addresses `<email>` and the account name `<name>`. `--keep <folder>` copies the raw lines for the developer's eyes; they hold what Claude wrote and the session's ids, and are never committed.
5. Never run `nvda-pass.ps1`, the window scripts, or anything that takes the keyboard.

## 2. Running it

PowerShell, through the PowerShell tool:

```powershell
dotnet build tools\ClaudeProbe -c Release -o "$env:TEMP\claude-probe"
dotnet build-server shutdown
$p = "$env:TEMP\claude-probe\ClaudeProbe.exe"
& $p stream
& $p stream --only relay
& $p stream --record tests\fixtures\streams --only turn
```

The commands:

- `stream [--only <case>] [--shape <file>] [--keep <folder>] [--model <name>]`: the cases (section 3).
- `stream --record <fixtures folder> [--only <case>] [--model <name>]`: the recordings, written as stream fixtures (section 3).
- `permission-tool`: the stand-in permission tool, which Claude Code starts for a case. Not for you.
- `ask`: axKit's own relay of Claude Code's questions, the verb `AxKit.exe ask` has too, which Claude Code starts in the cases of the relay. Not for you.

## 3. The stream probe

`probe stream` is a measurement of Claude Code's non-interactive stream, with no pseudo console
(`StreamProbe.cs`; what the window rests on of its findings is `docs/axChatCloud/stream-mode.md`, each "measured"). It plays a fixed set of cases, each a process started
with `ClaudeCodeStream.Options` and the environment axChatCloud's launcher gives (`ClaudeLauncher.BuildEnvironment`,
`docs/axChatCloud/SPEC.md` FR-1.3: none of the probe's own `CLAUDE*` variables but `CLAUDE_CONFIG_DIR`, so that a
probe run from inside a Claude Code session measures what a window starts): messages are written on standard
input, every line of standard output is read through `ClaudeCodeStream.Read`, and what a case expects is held to
the lines.

- It prints kinds, names and times only. `--keep <folder>` copies the raw lines there for the developer's eyes; they
  hold what Claude wrote and the session's ids, and are never committed.
- It saves no session, loads no MCP server but its own stand-in permission tool (`probe permission-tool`, started by
  Claude Code, answering as the case says), works in a folder of its own under the temporary folder and deletes it.
- It uses the smallest model, so its cost is a few short turns.
- `--shape <file>` writes the keys of every kind of line seen. The repository's copy is
  `docs/axChatCloud/stream-shape.json`, written by `tools\upstream.ps1 -Verify claude`.
- A new case is a `Case` in `StreamProbe.cs`: its options, its steps, what must hold, and what is only reported. What
  the model may or may not do (follow an instruction, hand work to a subagent) is reported, not required. A case's
  `Files` (2026-11-25) are written into its own folder before its process starts, each by its path under the folder
  and its text: a custom command (`.claude/commands/<name>.md`, the recording `custom-command`) or a folder's
  settings; the folder is deleted with the run.
- Two cases measure the commands of Claude Code's screen alone (2026-11-26, docs/axChatCloud/stream-mode.md SM-5.8):
  `command-lists` says, for each command of Claude Code's own screens and of the terminal alone (SM-6.1, SM-6.2), whether the first request's answer and the
  start line list it (only names the probe gives are asked about: the lists hold the user's own commands);
  `screen-commands` writes those the lists did not name, one after another, and says how each came back, Claude Code's
  own words through the redaction when no turn of the model's ran. Never `/status`, `/usage`, `/cost`, `/login` or
  `/logout`, and not a command that could reach an editor, a browser or the clipboard if the stream ran it.
  `command-lists` also names which commands of Claude Code's own table (`SlashCommands.All`) the start line lists and
  which it does not. `listed-commands` writes some the run lists, bare, one after another (`/config`, `/mcp`,
  `/agents`, `/goal`, `/context`; never `/usage`, not `/advisor`), and says how each came back, as `screen-commands`
  does (SPEC.md FR-16.7).
- `start-hook` starts Claude Code in a folder whose own settings run a SessionStart hook that waits 15 seconds, writes
  a message a second after the first request, and says in milliseconds when the first request was answered, when the
  start line came, when the message came back and when its turn ended.
- Four cases measure `/clear` in a folder whose own settings run a SessionStart hook that prints twenty lines after two
  seconds (2026-12-04, the maintainer's report that after `/clear` the message field took no typing): `clear-hook`,
  `clear-hook-model` (a bare `/model` written while the hook runs), `clear-hook-during` (a bare `/model` and a message
  written while it runs) and `model-bare` (a bare `/model` on its own). Each prints the end lines' turns. `clear-hook`
  is a recording too, for a fixture of the version measured.
- Four cases are of axKit's own relay (`relay`, `relay-refused`, `relay-refused-why`, `relay-gone`; `AskRelay`, the verb
  `AxKit.exe ask`); `relay-refused-why` refuses with the user's words (`ClaudeCodeStream.RefusedWithWords`) and checks
  that Claude follows them. A fifth, `relay-wait-long`, is played only when named with `--only`: the window's
  stand-in gives its yes after thirty-two minutes, and the file is made only when Claude Code held the question
  that long, which the `timeout` of the relay's configuration is for (docs/axChatCloud/stream-mode.md SM-7.3).
  Claude Code is given the relay's own configuration and the pipe's name in its environment, as a window
  will give them, and starts this program with the verb `ask`, which runs the same code as `AxKit.exe ask`; the probe
  plays the window's end of the pipe on a thread of its own and answers as the case says, or nobody does.
- Five cases of 2026-11-26 (docs/axChatCloud/stream-mode.md SM-4.11, SM-7.7): `tool-output` says in numbers what two
  commands' results hold; `plan-manual`, `plan-edits`, `plan-auto` and `plan-keep` set the mode to plan, ask for a plan
  shown with the plan tool, and say which tools the permission tool was asked about, the keys of the plan's input, the
  modes the stream named after it and which files were made. The stand-in permission tool answers a plan as the case
  says (`ClaudeCodeStream.AllowWithMode` with `default`, `acceptEdits` or `auto`; `plan-keep` sends the first plan back
  with `KeepPlanning` and approves the next), and every other tool of such a case yes.
- `mode-while-asking` (docs/axChatCloud/stream-mode.md SM-5.4): a Write that needs the user's word; the stand-in
  permission tool holds its answer, a no, for twenty seconds, and four seconds after the call the host sets the mode
  `acceptEdits`, which allows that Write. It says when the tool was asked, when the mode request was answered, when
  the first tool result came and whether the file was made: whether a change of mode settles a question that waits.
- `wait-long` and `wait-long-floor` (docs/axChatCloud/stream-mode.md SM-7.3), played only when named with `--only`,
  since each takes over half an hour: a Write whose permission question the stand-in tool leaves unanswered for
  thirty-two minutes, past the thirty of Claude Code's idle limit for a tool call of a server over standard input and
  output; the second gives the stand-in's server a `timeout` of its own in its configuration, which Claude Code's
  page on MCP says is also the least the idle limit can be. Each says how long after the question the first tool
  result came, and whether that was before the tool answered: whether a question nobody answers is held.
- `permission-always-clear`, `permission-always-worker`, `permission-always-resume` and `permission-always-shell`
  (docs/axChatCloud/stream-mode.md SM-7.4): after a yes for the rest of the session (`ClaudeCodeStream.AlwaysAnswer`),
  the same tool once more after `/clear`, once more called by a subagent, once more in a second process that takes
  the session up, and, for a shell tool, with other command lines. Each says how often the permission tool was
  asked: what a yes for the session covers and what ends it.
- `--record <folder>` (2026-11-17) plays another set of cases, the recordings (`Recordings` in `StreamProbe.cs`), and
  writes each as a stream fixture, `<case>.jsonl`: every line Claude Code wrote and what the host wrote between them,
  on one clock (docs/axChatCloud/stream-mode.md SM-10.1; `tests/fixtures/streams/README.md` says what a file holds and
  what the recordings showed). They are played with what axChatCloud's window will start Claude Code with: the stream's
  own options, each message sent back when it is taken, and the permission tool for every question. The maker,
  `StreamFixtureMaker.cs`, is the whitelist: a line is reduced to the fields
  named for its kind, ids become numbers, the case's folder becomes `C:\work`, a tool's result is kept only when it
  failed, every kept string is masked, and a file that still holds an address, an account path or a name is refused
  and deleted. The raw lines are never written to a file. It prints counts and, once at the end, the names of the
  keys the fixtures do not keep, so that a field the model turns out to need is added by name. The repository's
  fixtures are recorded with `--record tests\fixtures\streams`; read each through before it is committed. Since
  2026-11-25 the maker also keeps the start line's model and, of the first request's answer, the models with their
  names, words and efforts (`Models`), and counts the dropped keys of the start line, a user line and that answer too.
  Since 2026-11-26 a recording whose `KeepsOutput` is set (`tool-output`: commands whose output the case chose) keeps
  a result's text also when the call went well, and an id quoted inside a kept text becomes a number as the fields'
  ids do (a plan file is named after its session; the recording `plan`). Since 2026-12-05 three recordings measure
  messages and notices inside a running turn: `two-mid-turn` (two messages written while one tool runs),
  `interrupt-waiting` (an interrupt while a message waits) and `background-mid-turn` (a command in the background that
  ends while the turn runs); the maker gives a background task's notice, written in the user's place, fixed words for
  its task, its call and its output file (`TaskNotice`). Since the same day (docs/axChatCloud/stream-mode.md SM-5.10) a
  message is written as the window writes it, `ClaudeCodeStream.UserLine` with an id of its own and the origin of a
  person (`Say`), so Claude Code tells each message's state; the recording `cancel-waiting` interrupts with
  `ClaudeCodeStream.InterruptAndCancelLine` while a message waits, and `prompt-blocked` writes a UserPromptSubmit
  hook into the case's own folder that blocks the message with the probe's word. The maker keeps Claude Code's `command_lifecycle`
  lines (the message's id, the state, idle), a user line's id and its origin's kind, an end line's
  `user_message_uuids` and `queued_turn_count`, an interrupt's answer's `still_queued` and `cancelled`, and of the
  start line's capabilities the names the reader reads (`ClaudeCodeStream.CapabilitiesRead`); a message's id is
  `message-N` in the order the host wrote its messages (also on the host's own `in` line, as `uuid`), any other id of
  those `other-N`. The printout of a run names a state line with Claude Code's word for the state (`Lifecycle,
  started`, `, idle`), a message come back with its origin, an end line with the count of messages it answered, a
  start line with whether it names the capability, and an interrupt's answer with the counts it lists.
- **Masking** (`FixtureMaker.cs`): each whole-word occurrence of the account's, the computer's and the domain's name
  (`Redaction.DefaultNames`, the distinctive ones) becomes as many `x` as it has bytes, and a `Users` with one separator
  right in front of a masked name becomes `xxxxx`; the check counts what `Redaction.Find` finds and any masked name left.
