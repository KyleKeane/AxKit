# axChatCloud: Claude Code over its stream

How axChatCloud's window runs Claude Code: as one process over pipes, in Claude Code's non-interactive stream, read line
by line. It is the one way the window runs Claude Code. Requirements are numbered SM-n.m; code and tests cite them.
Section 11 names the stages that code and tests cite, section 12 what stays the maintainer's to hear, section 13 what
was measured of Claude Code and the rules the window was built to, section 14 the session file the window reads.

It rests on the measurements of `tools/ClaudeProbe stream` (its README, section 9) and the door (`events.md`,
section 10).

## 1. Summary

- **One window, one model.** The window reads Claude Code through one object, the stream's model (`StreamModel`), in
  named facts: the conversation's lines and what Claude does and waits on.
- **What the window sends** goes as lines of the stream: a message, an answer, an interrupt.
- **What the stream cannot give** is said plainly where the user meets it: Claude Code's own screens, the keys sent
  to it, the count of waiting messages while a turn runs.
- **Three things the window does itself**, because the stream does not: it asks whether a folder is trusted, it
  shows the older conversation from the session's file (section 14), and it takes a session up by its id.

## 2. Words

- **The stream**: Claude Code as one process over pipes, read line by line (`ClaudeCodeStream`).
- **The model**: the object that holds the conversation's lines and the facts the window asks (`StreamModel`).
- **A question on the stream**: what Claude Code asks the window before a tool call that needs the user's word, and
  for Claude's own questions and plans, as a control request on its stream, answered by a control response (SM-7.3).
  It replaced **the relay**, a small program Claude Code started and asked, retired on 2026-12-16.

## 3. The model and the window

- SM-3.1 **`StreamModel`**, on the bundle's `LineStore`, in `AxChatCloud.Core`: the facts and events the window reads of
  Claude Code. The window's field `_model` is of this type; a fact the window needs is added there.
- SM-3.2 Retired: `StreamModel` is the one model; no second model fills the same facts.
- SM-3.3 **The facts**:
  - whether Claude waits for an answer and on what: `PromptPending`, `PendingQuestion`, `TextPrompt`, `AwaitsText`;
  - the turn: `Working`, `QueuedMessages`, `Mode`;
  - work in the background: `Background`, `BackgroundAgents`;
  - the conversation itself: `Send` (the block of a sent message), `MarkQuestion`, `Clear`, and from the bundle's
    `LineStore` the lines, `AddSystemLine` and the end of a frame;
  - what happens: `ResponseStarted`, `Announcement`, and from `LineStore` the change of the lines and the bell;
  - `Asked` and `StillAsks`, the number of what waits now, by which a control of the window answers what it was shown
    for and nothing else (SM-7.4).
- SM-3.4 Retired: the facts only a drawn screen had.
- SM-3.5 **The console window base** (`ConsoleForm`, shared with axTerminal) keeps its pseudo console for axTerminal.
  `ProcessRunning` is virtual, and the music asks `ProcessRunning` instead of the pseudo console's host: axChatCloud
  answers it from its stream.
- SM-3.6 Retired: the machinery beside the screen.
- SM-3.7 Retired: with one model there is no seam between two to test.

## 4. The stream

- SM-4.1 **The process**: `StreamHost`, in `AxChatCloud.Core`, beside `ClaudeCodeStream`: Claude Code started with the
  stream's options over three pipes, no console window, its output read line by line on a thread of its own and
  posted to the window's thread in batches (bundle rule 3), its end reported with the exit code. It writes lines;
  it knows no word of Claude Code's.
- SM-4.2 **The line**: `ClaudeCodeStream.Options`, the option that sends each message back when it is taken
  (`ReplayOption`), the file of axKit Tools when the window names one (`--mcp-config`), `--permission-prompt-tool
  stdio` for the questions (SM-7.3), the model and the session options (SM-8), and the user's own
  arguments. Never an option that keeps the session out of the store: this is the user's conversation.
- SM-4.3 **`StreamModel`**, on `LineStore`, in `AxChatCloud.Core`: given each `StreamLine`, it keeps the
  conversation's lines and the facts. Pure and tested from lines, as `ClaudeCodeStreamTests` is.
- SM-4.4 **The conversation's lines**: `you:` for a message, `claude:` for a reply, `tool:` for a tool call, the Input
  and Output markers around an exchange, headings as headings, so that every quick key lands where SPEC.md says. A
  message's block is placed when the stream sends the message back, which is when Claude takes it up: a message sent
  while Claude works stays out of the conversation until then (SPEC.md D16). A thinking block that has text becomes
  `thinking:` and its text, made plain as a reply's (SM-4.5), the rest of its lines plain under it (`LineKind.Thinking`
  for the labelled line): no reply, no paragraph, spoken as a reply's lines are (SPEC.md FR-7.4) and found by c as a
  reply's first line is, once for the block (SPEC.md FR-5). Most thinking blocks
  have no text (an empty field with a signature): they add no line and only start the response. A subagent's
  thinking stays out, as its text does.
- SM-4.5 **A reply's text.** The stream gives a reply as Markdown source, where Claude Code's interactive mode shows
  rows it has already made plain. One function makes the source read as those rows do. Headings are
  taken from the source, where they are certain. `Streaming/ClaudeCodeMarkdown`, its rules read off
  the fixture `long-reply` (bold, italics and code spans lose their marks; a fence goes and its code stays as written;
  a table row is "Column: cell." for each cell; a link whose text is its address is the address, another is "text
  (address)"; a quote loses its mark; lists stay), tested in `ClaudeCodeMarkdownTests`. The rules
  are the bundle's `AxKit.Core/MarkdownPlain`, shared with axChatLocal, which
  `ClaudeCodeMarkdown` calls; a rule of Claude Code's own rendering would be written in the latter. Its patterns run on
  the window's thread, each with a limit of 200 ms for one match, and a line a pattern does not get through in that
  time is left as it came (a pattern such as the one for bold can take time growing with the square of a line's
  length on a long line of marks that never close).
- SM-4.6 **The turn**: working from the message taken to the turn's end line; the end is raised as the model's
  `Bell`, so that the window says Done by its existing rule, after the reply's lines, which are in the model before
  the end line arrives. An interrupted turn says no Done: it says Interrupted. A turn that failed says Done as any turn does, after its error line. With the states of SM-5.10 an end after which a message of the user's is still awaited says no Done: Claude goes on with it at once, and the end that leaves none awaited says it; a message is awaited until Claude Code tells it completed or cancelled, the turn that took it up (told it started, or names it in `user_message_uuids`) ends, or Claude Code says that it holds none (SM-5.10: the end of a model's turn whose count of queued turns is the number 0, a state line that says the session is idle, the answer to the window's interrupt). Every wait ends with the run: when Claude Code ends by itself, or the window stops it to start it again, a message never taken up goes into the conversation with the line `System: Message not taken, Claude did not read it` under its block (`StreamModel.NewRun`, called by the window's `StreamEnded` and its restart), so that a start that does not go through the restart (the one after a sign-in) inherits no wait, no id and no mode of the run before. What follows in this item is the way without the states (a Claude Code that does not tell them; the recordings whose names end in `-plain`, and `worker`). An end line whose count of turns or of waiting messages is no number (a null) is an end with a count of 0, and such a count of waiting messages says nothing (only the number 0 ends a wait, SM-5.10); a message Claude Code gives back with another text than the window wrote (it takes characters that are not seen out of a prompt) is the oldest message still awaited. A message placed when it was sent is awaited no longer than its turn: at the end of a turn that began after it was sent it is no longer awaited, also when its line never came back, so that the window does not stay working for good (not seen in a recording); should it come back after all, its block is not placed twice. A message that was queued stays awaited past an end: after an interrupt it comes back in a turn Claude Code starts itself (the fixture `interrupt-waiting`).
- SM-4.7 **What Claude waits on**: a question Claude Code asks on the stream (SM-7) is the model's `PendingQuestion`, a `Question`
  as the control area shows one: its title, its text, its options, whether several may be chosen. The area
  shows it by its existing code.
- SM-4.8 **Work in the background**: from the stream's task notes and its list of background tasks: the count, each
  task's kind and description. The window's sounds and words for it are the existing ones. When a command in the
  background ends while a turn runs, Claude Code also hands its notice to Claude in the user's place, after the next
  tool result: a user line marked as a replay whose one text begins with its tag `<task-notification>` (Claude Code
  2.1.334, the fixture `background-mid-turn`). It is a note (`ClaudeCodeStream.TaskNoticeText`), never a message:
  no block, no "Message taken", no message awaited taken off the list (as a message it would stand as `# Input 2`
  with its tags, and take a waiting message's place, which would then stand twice).
- SM-4.9 **Claude Code's own notes** become the model's `Announcement`: compacting and its end, the conversation
  emptied, the permission mode after a change. The words are chosen with the maintainer (section 12).
- SM-4.10 **Ready** is the process being up and answering (the start line comes only with the first turn): the
  window writes one request at its start that changes nothing, and the answer is the sign, some 0.65 s
  after the start. Measured 2026-11-17 (the probe's case initialize, the fixture `start`): the request is the one
  the Agent SDK sends first, `ClaudeCodeStream.InitializeLine`, and its answer names the permission mode in force
  and Claude Code's version before any message. So the model knows the mode when the answer is in, and "Ready" is
  said by the window's rule, which waits for a mode. The answer also lists the
  commands the run takes, with their descriptions, and the models with their effort levels, which the window's
  own lists for a command, the model and the effort can be made from (SM-5.5); and it names the account, which is
  never read. A Claude Code that does not answer the request is taken to be up once the request has waited five
  seconds while the process runs (`StreamModel.FirstRequestUnanswered`, `StreamModel.Up`), and Ready is said then
  by the same rule, not only after the first turn.
- SM-4.11 **What a tool printed**. Claude Code's interactive mode shows a call's preview rows under
  its tool row: measured with Claude Code 2.1.332 (section 13), the first three lines of a command's output and then
  "… +9 lines (ctrl+o to expand)", or "(No output)". The stream gives every result whole (the fixture `tool-output`). So
  under each call that went well the conversation shows the first three lines of what came back and, when there are
  more, a line "… +9 lines" (the hint goes: the window does not send Ctrl+O), as plain lines, so that a reply ends at
  a tool's line, they are never spoken, and
  p does not stop on them. What a command that printed nothing gave back is shown as Claude Code gave it ("(Bash
  completed with no output)"). Each output goes under its own call, also when calls made together are answered in
  another order. A call that failed keeps its first line under its `tool error:` line. The words
  of a refusal or an interrupt meant for the model alone are not shown, and only on a result that failed, which each
  of them is: a call that went well and printed a text beginning with the same words is shown as any other. The whole
  output is not kept: the lines shown and the count of the rest are all the conversation has of it
  (`Streaming/ToolOutput`, made for a result and let go); a key that read all of it would need the model to keep each
  call's text by its line, under the conversation's cap. A result whose call's line the cap has let go adds nothing.
  The older conversation of a session taken up shows no output (the session file's reader never reads a result's
  text, SM-14.4).

## 5. What the window sends

Each thing the window sends goes through one method, which writes a line of the stream.

- SM-5.1 **A message** (`QueueWrites`, the one door of every message): one line, `ClaudeCodeStream.UserLine`, with an
  id of its own and the origin of a person (SM-5.10); a slash command goes through the same line. "Sent"
  is said when it is written; "Queued" while Claude works (an answer keeps its own words; no message goes while the
  control area shows a question, SPEC.md FR-2.10, nor while a question waits behind the message being typed, whose
  Enter shows it and sends nothing then, SPEC.md D33, Arrival). The message that Enter owes a send goes by this same
  line only at the settle where nothing waits on the user any more, after the user's answer is written; so the window
  never writes a user line while one of Claude Code's `can_use_tool` requests is open, and what Claude Code would do
  with one is not needed. A queued message is taken up when Claude Code tells it
  started (SM-5.10; without the states, when its line comes back), inside the running turn after a tool's result (the
  fixture `mid-turn`) or at the start of the next turn (the fixture `while-writing`): its block goes in, "Message
  taken" is said (`StreamModel.MessageTaken`, the switch of "Sent"), and
  the response to it counts as not started, so its first reply, thinking or tool line says "Responding" again
  (`StreamModel.ResponseStarted`, SPEC.md FR-7.7). Messages that waited together come back one line each, one after
  the other, then are told started one line each, and Claude answers them in one response (the fixture
  `two-mid-turn`, 2.1.334): the taking is said once, at the first line of the stream after them that is no message
  come back and no state line, with the count ("2 messages taken"), and one "Responding" follows; each message keeps
  its own block. A user line marked as a replay is one of four: the
  window's own message, a slash command's print (`<local-command-stdout>`), a command that runs the model
  (`<command-name>`), or the notice of a background task (`<task-notification>`, SM-4.8); only the first is a message.
- SM-5.2 **An answer** (`SendAnswer`): the answer for the question that waits, one control response with its id
  (SM-7.3, SM-7.4).
- SM-5.3 **Escape and Interrupt** (`SendEscape`, `Interrupt`): on a waiting question, No; in a running
  turn, `ClaudeCodeStream.InterruptLine`, the window saying "Interrupting" at the key (SPEC.md FR-2.3);
  with nothing running, nothing is sent (measured: harmless either way). A
  message that waits still runs after it (the fixture `interrupt-waiting`). The interrupt that also cancels the waiting
  messages, `ClaudeCodeStream.InterruptAndCancelLine`, exists beside it and nothing of the window writes it
  (SM-5.10).
- SM-5.4 **The next permission mode** (Shift+Tab): `ClaudeCodeStream.ModeLine` with the next of Claude Code's
  modes in the interactive program's order; never the mode that asks nothing, unless the user started Claude Code
  with it (SPEC.md FR-14.4). It is sent whether a question of Claude's waits or not. Measured 2026-12-06 with Claude
  Code 2.1.334 (the probe's case `mode-while-asking`): a mode set while a permission question waits is taken at
  once and the question still waits for its answer, also when the new mode would have allowed the call; a no is
  then still a no.
- SM-5.5 **Slash commands** (`/model`, `/effort`, `/compact`, `/clear`, the user's own): a message, which the stream
  runs as the command (measured). `/model` and `/effort` need their value with them, since no picker opens: the
  window asks for it in the control area first. Choose the model and Choose the effort show a list
  of the window's own (`Streaming/StreamChoice`), the models by the names Claude Code shows with its words about each,
  the one in use marked when the start line names it by the same name, and the efforts every model takes, each once,
  low to high, none marked (the answer does not say which is in force); Enter sends `/model` or `/effort` with the
  value as the user's own typed command, Escape and the interrupt send nothing. Measured 2026-11-25 with Claude Code 2.1.332
  (the fixture `choices`): both are taken while the run goes on, each answers with one line of print and an end that
  counts no turn. Before the first request is answered there is nothing to list, and the item says so. A question
  of Claude Code's that comes meanwhile goes first, and the list closes unanswered. A skill or a custom command runs
  the model: its own line comes back as Claude Code's tags, which are read down to the command and never shown, and
  its texts are Claude's replies (the fixture `custom-command`). The turn in which that line comes back is the
  command's, also when a message was written before its start line (else such a turn's end would leave the command
  awaited, and Claude working, for good). What a command prints in a line of its own, in the user's
  place inside Claude Code's tag (`/compact`: "Compacted", the fixture `compact`), stands as plain rows under the
  command's echo, as a print that comes as a text does.
- SM-5.6 **A command Claude offers** (the `!` line of an offered command): measured with Claude Code
  2.1.332: a `!` line sent over the stream is no shell command; the model gets it as a message, and may call its own
  shell tool for it. axKit Tools offer no command for the user to run (docs/axKit/mcp.md section 10).
- SM-5.7 **Not sent at all**: a bare Enter, which says "Nothing to send". The window has no item or key that sends
  Claude Code a key: no Send queued messages now, no Send key submenu (Ctrl+C, Ctrl+D, Tab, the arrows), no guard of
  Ctrl+O. What is said to be not yet supported in axKit is a typed slash command of Claude Code's interactive mode
  alone (SM-5.8), raised at the door as the kind `not-with-source`, which has no sound until the maintainer
  has chosen one.
- SM-5.8 **A typed slash command**. The answer to the first request lists the
  commands the run takes, the same as each start line (measured: 69 with 2.1.332, the user's own among them; the
  model keeps them, `StreamModel.Commands`, and they are never logged as a list). A typed text is read against that
  list (`StreamModel.TypedTextOf`): a text whose first word is the slash and a name (a path is a message) is a command
  the run takes, or one of Claude Code's own (by name or alias, `SlashCommands`) that the run does not list, or a name
  the run does not know. Measured with the probe's cases `command-lists` and `screen-commands` (section 13): a
  command of Claude Code's screen alone is answered by Claude Code itself, "/help isn't available in this
  environment.", with no turn of the model's; a name it does not know goes to Claude as a message. So:
  - a command of Claude Code's screen alone is **never sent**. Typed bare, one the window has a command of its own for runs that
    command at once, the field emptied (`StreamWay` in `SlashCommands`; the list is SPEC.md FR-16.7), and a typed
    `/login` asks to sign in to Claude Code (SM-6.2); every other says
    "/hooks is not yet supported in axKit", by the door as `not-with-source`, and the text stays in the field;
  - a name the run does not know is **held**, as a message is held during a question (SPEC.md FR-2.10): "Not sent:
    Claude Code takes no command /name. It would go to Claude as a message. Enter again sends it so"; sent again, it
    goes as a message and gets a message's block;
  - before the run has listed its commands (a Claude Code that does not answer the first request), every command is
    sent.
- SM-5.9 **A typed `!` line** is held the same way: Claude Code's own screen runs it in its shell, the
  stream gives it to Claude as a message (SM-5.6). "Not sent: over the stream a ! line is no shell command. It would go
  to Claude as a message. Enter again sends it so."
- SM-5.10 **A message's id and its states**. Measured 2026-12-05 with Claude Code 2.1.334 (Claude Code's pages: the Agent
  SDK's TypeScript reference and headless mode): a message line
  that carries `"uuid"` (a new UUID) and `"origin":{"kind":"human"}` makes Claude Code write a line of its own type,
  `command_lifecycle`, for each change of the message's state, by that id: `queued` at once when the line is read,
  `started` when Claude takes the message up (for one written while Claude works, right after its line comes back,
  after the running tool's result), `completed` when its response ends, `cancelled` when it is cancelled; the last
  such line of a turn can carry `"idle":true`, the session idle. The start line's `capabilities` names
  `msg_lifecycle_v1` when Claude Code does this. The message's own line come back carries the same id and the origin
  `human`; Claude Code's notice of a background task, written in the user's place, carries the origin
  `task-notification` and an id of its own. The end line names the messages its turn answered, `user_message_uuids`
  (two, when one response answered two), and counts in `queued_turn_count` the messages of a person's origin that
  still wait. An interrupt with `"cancel_queued":true` cancels the waiting messages, each told `cancelled`, and its
  answer lists them under `cancelled`; a plain interrupt lists them under `still_queued`, and they run after it.
  Measured order for a message B written while a tool of A's turn runs: B queued, the tool's result, a notice of a
  background task, B's line come back, B started, the reply, B completed, the end (A and B answered), A completed.
  Both Claude Code versions on the development computer (2.1.332 and 2.1.334) know the line; the version axKit is
  checked against is 2.1.334 (`docs/axKit/upstream.json`).
  - **What the window writes**: every message and every slash command through `UserLine(text, id)`, the id made by
    the window (`ClaudeCodeStream.NewMessageId`) and given to the model's `Send` too, which keeps it with the message
    (and a command's with the ids the window wrote, which nothing waits on).
  - **What is read** (`ClaudeCodeStream.Read`): a `command_lifecycle` line is a part of the kind `Lifecycle` with the
    message's id (`MessageId`), its state (`MessageState`: Queued, Started, Completed, Cancelled, NotRun for Claude
    Code's `discarded` and `refused`, and Unknown for any other word) and `Idle`; a user line gives its id
    (`StreamLine.MessageId`) and its origin's kind (`MessageOrigin`: Human, TaskNotification, Other, None); a line
    come back whose origin is `task-notification` is the notice of SM-4.8 whatever its text, and the tag
    `<task-notification>` tells it only on a line that names no origin; an end line gives `Answered` and `Queued`,
    each read only when it is there and of its kind, and `QueuedCounted`, whether the count came as a number (a
    missing or null count reads as 0 and says nothing); the start line gives `MessageStates`, the capability named;
    the answer to an interrupt gives `StillQueued` and `Cancelled`, and `StillQueuedListed`, whether it lists the
    messages still waiting (an answer to the first request or to a mode request lists none). A user line marked as a
    replay whose content is a list of texts alone (none recorded: the window writes one text) is read as one text,
    the texts joined by a line break, as a text given back is. The words are `ClaudeCodeStream`'s alone (root rule
    12; `ClaudeCodePlacesTests` watches them).
  - **What the model does with it**: one switch, `StreamModel`'s `_states`, set when the start line names the
    capability or a state line comes (the first message's `queued` and `started` come before the first start line),
    chooses between two ways, kept apart. With the states, by id: `queued` marks the message as held by Claude Code,
    and nothing is said (the window said "Sent" or "Queued" when it wrote the message); `started` takes the message up, its block goes in if it is not in, and the
    taking is said with the others at the next line that is no state and no message come back (`two-mid-turn`: two
    lines come back, two `started`, then a note of Claude Code's says "2 messages taken"; `while-writing` and
    `interrupt-waiting`: `started` comes before the next turn's start line, which says it); `completed` and
    `cancelled` end its wait, and a message told `cancelled` before `started` was never read by Claude: its block goes
    in with the line `System: Message cancelled, Claude did not read it` and "Message cancelled" is said under the
    switch of "Sent" (`StreamModel.MessageCancelled`; the recording `cancel-waiting`, where without it the window
    would stay working for good). An end line ends the wait of the messages the turn took up (told started) and of those it names
    in `user_message_uuids`; a message not yet taken up waits on, and while one does the end rings no bell: Done is said
    at the end that leaves none awaited (SM-4.6). `Working` is true while a turn runs, a message is awaited or a
    command's end is due; `QueuedMessages`, the status bar's "N messages waiting", counts the awaited messages not yet
    taken up. A line come back is the user's only when its id is one the window wrote: it then changes nothing but that
    the turn's texts are replies; with an id the window never wrote (another host's, a prompt Claude Code was given by
    something else) it is shown with a block of its own, as a message the model was never told of is without the
    states; the notice of a task is a note by its origin. A slash command written with an id gets `queued`, `started`
    and `completed` too (the recordings compact, clear, model, choices, custom-command): the model awaits a command by
    its own end line alone, so its states change nothing. Claude Code's own description of the state line (in
    its program's text, 2.1.334) names two more ends: `discarded`, the session ended with the message
    still waiting, and `refused`, the session declined it before it waited (not preceded by `queued`), "and it will not
    run in this session". Neither could be recorded: the window writes nothing that brings them. Both are read as
    NotRun: the message is no longer awaited, and one never started gets the line `System: Message not taken, Claude
    did not read it` and the words "Message not taken", as a note of Claude Code's (held by unit tests on lines made in
    the test). **Claude Code holds nothing**: at the end of a model's turn, ended well or interrupted, whose count of
    queued turns is the number 0, at a state line that says the session is idle, and at the answer to the window's
    interrupt (for the messages it does not list under `still_queued`), every awaited message that Claude Code told
    `queued`, whose line has not come back and that was never `started` is no longer awaited: its block goes in with
    the same line, `System: Message not taken, Claude did not read it`, "Message not taken" is said once as a note of
    Claude Code's, `Working` is worked out again, and Done rings when nothing is left, by the rule above (at an end,
    the end's own rule; at an idle line or an interrupt's answer, when Claude no longer works after it, and never
    after an interrupted end, which rings none); the bell comes first, so that Done and the reply are heard before the
    words. The count is read at the ends of a model's turn alone, since only they are recorded with a message waiting
    through them (`while-writing`, a turn ended well, and `interrupt-waiting`, an interrupted one, each counting the
    message); a command's end (/compact, /model, a skill), a failed end and an end of a message a hook blocked end
    nothing by their count, since no recording shows whether their count holds a message that waits. Only a message
    told `queued` counts, so that one whose line Claude Code had not read when it wrote that line is left alone; one
    whose own line has come back is in the running turn, out of Claude Code's queue, before it is told `started` (3 ms
    later in `mid-turn` and `two-mid-turn`), so it is left alone too, and a run that ends then places its block with
    no line; a missing or null count says nothing; there is no timer. What still ends only by hand: with nothing more
    from Claude Code (no end, no idle line, no state of the message), a message is awaited for as long as that lasts,
    and one Claude Code never told `queued` is ended by none of these lines; Force Claude to restart (Ctrl+Shift+R)
    ends such a wait, its block on record with the line that says it was not taken (`NewRun`). Every recording agrees: at each end line the count is the number of
    awaited messages told `queued` and never `started` (`while-writing` and `interrupt-waiting` 1 at their first end,
    every other end 0), and at each idle line and each interrupt's answer none is left but those listed
    (`StreamModelTests`, `Every_recording_agrees_with_the_rule_of_a_Claude_Code_that_holds_nothing`); no recording
    holds a message ended this way, so the rule's own behaviour rests on lines made in the tests and in window script
    94. A message ended this way that Claude Code tells `started` after all is awaited again as any started message:
    "Message taken" is said, its block stands once, the line that said it was not taken is taken out of the
    conversation (so that it reads as any started message; "Message not taken" was said and stays said), its reply
    is a reply, and its turn's end rings.
    Without the states none of this applies: the count was 0 for a message written while a reply was being written
    (`while-writing-plain`). A state word not known here leaves the message awaited. A message that a UserPromptSubmit hook blocks gets neither word (the
    recording `prompt-blocked`, 2.1.334): it is told `queued`, `started` and `completed` like any other, with a start
    line, a note and a good end of no turns between, and the end's text alone says that a hook blocked it, with the
    hook's reason and the message written out again (`ClaudeCodeStream.BlockedReason` reads the reason); the model
    writes `System: Message blocked by a hook: <reason>`, says "Message blocked by a hook" and rings no bell. `idle` came only on a `cancelled` line (`interrupt`,
    `cancel-waiting`, `failure`), never at a good end: it is gone by only to end the wait of a message Claude Code
    holds no more (above), never as the end of a turn. Without the states, the way by the texts and the turns: the
    recordings without the ids `interrupt-waiting-plain`, `two-mid-turn-plain`,
    `while-writing-plain` and `worker` hold it, their expected files unchanged. The window sends no interrupt that
    cancels: the choice of one is to be designed with the maintainer.
  - **Recorded**: the probe writes the window's own line (`Say`), and the recording `cancel-waiting` holds an
    interrupt that cancels while a message waits; the maker keeps the new fields with each id a number (`message-N` in the order the host wrote its messages,
    `other-N` for any other), and of the start line's capabilities the names the reader reads
    (`ClaudeCodeStream.CapabilitiesRead`).

## 6. What the stream does not have

Some things of Claude Code exist only because it draws a screen. Over the stream each is simply absent, and the
window says so where the user would look for it.

- SM-6.1 **Claude Code's own screens**: `/config`, `/status`, `/tasks`, `/help`, `/permissions`, the review of
  answers, the resume picker, `/btw`'s side answer, the feedback survey, drafts and their review. Not shown. What
  the user needs of them has other ways: the settings are axChatCloud's own menu already (SPEC.md FR-14), a
  conversation is resumed by the window (SM-8), and `/context` prints as text. The run's list of commands does not
  name `/status` (measured 2026-11-26 with 2.1.332, never sent: it prints the account), so the window says it is not yet
  supported (SM-5.8). `/usage` is listed and is sent.
- SM-6.2 **Signing in.** The stream cannot take `/login`; Claude Code's own subcommands sign in without its screen
  (code.claude.com/docs/en/cli-reference; checked against the `--help` of 2.1.334): `claude auth status`, which ends
  with 0 when Claude Code is signed in and 1 when it is not, and `claude auth login`, which opens the browser. Both run
  through Claude Code's launcher (`ClaudeLauncher.SignedInAsync`, `SignInAsync`) with the stream's environment, without
  a window, in the user's home folder (a test run's own home), never the project's folder: the sign-in is the account's,
  and a folder's own settings, which Claude Code reads at its start, can name programs it runs. They run in a job that
  ends them with axKit (one Windows will not put into it is ended, `ChildJob.AddOrEnd`: `auth status` is then not
  known, and `auth login` is said below); only the exit code is read, and nothing either prints (it names the account) is shown, logged
  or kept. A test run's guard (`AXKIT_NO_REAL_CLAUDE`) holds for
  them as for every start of Claude Code: only the run's stand-in answers.
  - Before every start of the stream, once the folder is trusted (SM-7.1), `auth status` is asked. Not signed in, a
    notice "Claude Code is not signed in" says the reminder of bundle AX-11.6 first, then what the sign-in does, with
    Sign in to Claude Code (the default) and Not now; Not now starts nothing and says so in the conversation ("Claude
    Code was not started: it is not signed in. Press Ctrl+Shift+R to be asked again."). Not known (no answer within 15
    seconds, a refusal, another exit code), the start goes on and Claude Code's own error says what is wrong.
  - After an error of Claude Code's that names `/login` (`ClaudeCodeStream.AsksToSignIn`, the second sign: the error
    text of the service or a failed turn's end, or the lines it wrote as errors as it ended), and after an end within
    five seconds of the start, `auth status` is asked once for a run: not signed in, or not known after words that name
    `/login`, the same notice; signed in, an early end is said as SM-9.3 says.
  - A typed `/login` is a command of Claude Code's screen alone (SM-5.8) that runs the window's own: the field is emptied and the
    same question shows, titled "Sign in to Claude Code".
  - Sign in runs `auth login` under a limit of five minutes (the browser may never come back) with a notice "Signing in
    to Claude Code" whose one button, Stop waiting, is Enter and Escape; then `auth status` again, and the window says
    "Signed in" or "Not signed in", nothing more. Signed in before a start, or after an end, Claude Code is started;
    not signed in before a start, the conversation says what Not now says. Where Windows would not put `auth login`
    into its job, which ended it, whether Claude Code is signed in is not known and `auth status` is not asked: the
    window says "Claude Code's sign-in could not be started: Windows would not put the program into the job that ends
    it with its window, so it was ended at once", and before a start the conversation says "Claude Code was not
    started: its sign-in could not be started. Press Ctrl+Shift+R to be asked again." When the last notice closes while the
    sign-in runs (its waiting notice was replaced by another, which then closed), the sign-in stops.
  - Not built: a login code pasted into the window. The notice says to sign in from a terminal with `claude auth
    login` if the browser shows a code to paste.
- SM-6.3 **The mode line's own words, the spinner's words, the session's name**: the status bar says working,
  ready or waiting, the mode, and the count of background work; no spinner text, no session name.
- SM-6.4 **The count of waiting messages while a turn runs**: the window counts the messages it wrote and that have
  not come back.
- SM-6.5 **The raw recording**: Developer, Record raw stream records the stream's lines, to a file that holds the
  conversation and is never committed: every line Claude Code wrote, as it came, one a line, in a `.jsonl` file the
  save dialog proposes in `%LOCALAPPDATA%\AxKit\recordings` (outside the project and the synced Documents folder),
  with an index of each line's time beside it; `--record` does the same from the start. It holds the user's words,
  Claude's, the folder's paths and the account the first request's answer names. No tool of axKit's reads such a
  file with redaction yet (PtyCapture's redacting `--dump` reads a shell's `.vt` recording only), so a user's raw
  recording is not read in a development session until there is one; the fixtures are made through ClaudeProbe's
  whitelist instead and read through before they are committed (SM-10.1). Under the name the save dialog proposes,
  `axchatcloud-<date>.jsonl`, it and its index are kept out of git by the exclude patterns of SPEC.md D34 wherever in a
  repository they are saved; under another name, they are not. What the window wrote is not in it. A recording that cannot be written (a full disk, a locked file)
  stops and says so, "Recording stopped, the file could not be written", and the stream goes on being read
  (`ConsoleForm.Record`; `StreamHost` never takes a failure of what handles a line for the pipe's).
- SM-6.6 **The console's size, Claude Code's screen reader mode, the detailed view**: no meaning without a screen.
- SM-6.7 **What is not promised** (Claude Code's documentation, read 2026-11-17 and 2026-11-26). No page promises the
  lines' shape; the start line's `capabilities` are there "to feature-detect instead of comparing version strings",
  and unknown values are to be ignored, so additions are expected. The requests the window writes (the first request,
  the interrupt, the mode) and the lasting yes (`updatedPermissions`) are documented as the Agent SDK's methods alone,
  not as lines. The documentation calls `-p` the "alternative for scripting": new features reach the interactive
  screen first, and the terminal's own commands are not available in print mode. What was measured is narrow (the
  smallest model, new folders, short runs). A replayed user line whose content is a list of texts is read as a
  message (SM-5.10) though no recording holds one: should Claude Code give back something of its own in that shape,
  with no origin of a task and no command's tag, the way without the states would take it for the oldest awaited
  message, and with the states it would get a block of its own. The guard is `tools\upstream.ps1 -Verify claude`, which plays the probe's
  cases and writes `stream-shape.json` again, so that a new version's change shows as a diff.

## 7. Safety: the folder's trust and the questions

- SM-7.1 **The folder's trust.** The interactive program asks before it works in a folder it has not seen; the
  stream does not ask (measured: twenty cases in new folders, no question). A project's own settings can name
  programs for Claude Code to run. So before the first start of Claude Code in a folder, the window asks,
  in a notice, with No as the default, and remembers a yes for that folder (the maintainer's decision CC-D5). The yes is an agreement of axChatCloud in the
  bundle's consent file, "Claude Code in the folder <full path>" (bundle AX-11.5a; the rule `AxKit.Core/FolderTrust`),
  and an older settings file's `trustedFolders` trusts nothing and is never written again. axHelp trusts its own
  working folder before it starts its conversation there (docs/axHelp/SPEC.md HE-2.1), where its own check of the files
  Claude Code would obey asks first (HE-2.9). The question is asked only for a folder not yet trusted; Claude Code, Forget
  this folder's trust, takes a yes back for the window's folder (`Consent.Withdraw`). Each change is one change of the
  consent file, under its lock, so another window never writes a forgotten folder back; every start reads the file
  fresh off the window's thread, the start after the choice of a conversation to resume (SM-8.5) as much as the first,
  so a folder another window forgot, or one forgotten while the list waited, is not trusted here, and a file that
  cannot be read trusts nothing. A yes the file did not take is said in the
  window ("Your yes could not be remembered: the consent file could not be written. It counts this once, and you are
  asked again next time.", `Consent.NotKept`) and counts for the start it was given for and for no other: that start
  goes on without reading the file again, which would ask once more without end, through the choice of a
  conversation and the case of none to resume, and every later start, in this folder or another, reads the file.
  Forget this folder's trust takes back such a
  yes too, while the list of conversations waits on it: it is said as forgotten, "Trust of <folder> forgotten:
  Claude Code asks again before it starts there over its stream", and the choice asks again (it is never said as
  not trusted while the choice goes on unasked), and so while the
  conversations are still being read for the list (the yes is kept in a field that Forget clears, and so does
  every stop, beside the count that ends the reading; never in the reading's continuation alone). A forget the file did not take is said as not
  done, "Trust of <folder> not forgotten: the consent file could not be written", and the folder stays trusted.
  The window reads and writes the consent file off its thread, one change or read after another in the order asked:
  a start reads the file after every write asked before it, so a forget followed at once by a restart is never read
  as trusted. Each of these can wait up to about two seconds behind a write (the file's lock): while the yes is
  written and the start reads the file after it, the working music plays, as one sound, until the file's answer has
  been handled (SPEC.md FR-7.9, the maintainer's answer of 2026-12-22). While a yes is being written it waits in a field that Forget this folder's trust, a stop and the
  interrupt clear, and so does another start; its write then comes back to nothing, and no start follows it. A yes
  the file did not take is said only when its start goes on. Forget this folder's trust and the interrupt, while a
  start is under way and no Claude Code is up yet (the file's read, the sign-in's check, the reading of the older
  conversation or of the conversations for the list), end that start as a stop does, with their words unchanged:
  nothing starts after them, the status says stopped, and Restart Claude starts as after any stop; a Claude Code
  that runs goes on, and its next start asks.
  Folders are compared without regard to case: a case-sensitive folder (one of WSL, or one git made so) is rare,
  and two folders of it that differ in case alone count as one. The words are section 12's.
- SM-7.2 **Nothing runs without the user's word that Claude Code's own screen would have asked for.** Claude Code
  is started with the permission mode the user's own Claude Code settings and arguments give, and axChatCloud adds no
  option that asks less. Every question Claude Code then asks comes to the window on its stream itself (SM-7.3). A
  question the window cannot show is answered No.
- SM-7.3 **Claude Code asks on its stream itself.** The window starts Claude Code with `--permission-prompt-tool stdio`
  (`ClaudeCodeStream.PermissionToolStdio`, put on the line by `ClaudeCodeStream.StartArguments`), the channel the Agent
  SDK uses: no configuration file, no server, no pipe and no variable of the window's. A question comes down the stream
  as a control request of the subtype `can_use_tool`: the request's id, the tool, its input, the call's id, and what
  Claude Code adds, who asks and why (`decision_reason_type`, `decision_reason`, and for a hook
  `decision_reason_hook_event`) and what it suggests a yes could also allow (`permission_suggestions`, SM-7.4).
  `ClaudeCodeStream.ReadDown` reads it as `StreamKind.Asked`, in the order of the stream's lines, and the answer goes
  back on Claude Code's input as one control response with that id (`ClaudeCodeStream.AnswerLine`), whose answer is the
  object a permission tool gives: allow with the call's input handed back, or deny with a message. One question is
  shown at a time; one that comes while another is shown waits in the window, in order, and is asked next. A question
  the window cannot read (no tool named, a value of another kind than it should be) is answered no at once in words of
  its own, "axKit could not read this request, so the user was not asked and it was not allowed"
  (`ClaudeCodeStream.NotReadWords`), with a line in the conversation; Claude is not told then that the user refused. A
  question and its answer are read and written to one depth (`ClaudeCodeStream.AskDepth`, 1024 levels, to which the
  stream's line is read), and the answer that hands a call's input back is written without the escapes a page would
  need, so that it is no longer than the question. **A question's size:** the stream's host reads a line of any length
  whole (`StreamHost`, one `ReadLine`), so a question has a bound of its own: a line over 1 MB, counted in characters
  (`ClaudeCodeStream.AskLimit`), is not read and so answered no with the words above. **A
  question that cannot be decoded** (a text holding half of a character's pair, `\ud83d` alone) is found when it is
  read, not later: the answers that hand the call back are written once, and every name and text of the input is read
  once, on the reader's thread (`ClaudeCodeStream.Proved`); a throw there makes the question unreadable, answered no
  with the same words, and nothing throws later on the window's thread at Explain or at a yes. **A line that is not
  read at all** (no JSON, or nested deeper than the 1024 levels) is no question to the window, since its id cannot be
  read: it is not answered, nothing is allowed, and the turn waits until the user interrupts it; the relay answered
  no there, and Claude Code has not been seen to write such a line. **The former verb:** `AxKit.exe ask`, the relay's
  program until 2026-12-16, ends at once without a word and with exit code 1 (`Program.Main`), for a window of 6.0.0
  that outlived an update in place and still names it; Claude Code then has no permission tool there and nothing is
  allowed. **Who can ask:** Claude Code alone, on the pipes of the process the
  window started; no name, file or pipe of the window's is there for another program of this account to put a question
  through. Not kept out: code running as the user that acts inside the window's own process or Claude Code's
  (AX-11.13).
  **A question taken back.** When a turn is interrupted while a question waits unanswered, Claude Code takes the
  question back with a line of its own, `control_cancel_request` with the question's id (`StreamKind.AskWithdrawn`).
  The window's own Ctrl+I on a question it shows answers it No first and says "Cancelled" (SM-5.3), so a take-back
  meets a question already answered, or one that still waited its turn, or comes when Claude Code takes a question
  back for a reason of its own: the window closes the question it shows, with the line "Claude Code took its question
  back, so nothing was answered.", or drops one that waited; an answer to it afterwards would be ignored. The place the
  user was on in the closed list is forgotten, so the next question starts on No even when its answers and its core
  are the same (`MainForm.StreamAskWithdrawn`, `AnswerTheUserIsOn`). Measured 2026-12-16 with Claude Code 2.1.334 (the probe's case
  `control-interrupt`): 17 ms after the interrupt came the take-back with the question's id, then the interrupt's
  answer, the refused call's error result, the turn's end (`error_during_execution`, Claude Code's word
  `aborted_tools`, one denial) and the message's state cancelled; a yes to the old id 3 seconds later brought no line
  and made nothing, and the process answered the next message.
  **A question waits for the user, without a limit.** Measured 2026-12-16 with Claude Code 2.1.334 (the probe's case
  `control-wait-long`): a question on the stream itself that nobody answered was held by Claude Code for the whole 32
  minutes, no line came on the stream while it waited, and a yes given 1,920 seconds after the question was taken: the
  tool ran, the file was made, no denial was counted and the turn ended as completed. This channel has no idle limit of
  thirty minutes, as an MCP permission tool's call has, and needs no server timeout. Stopping Claude Code drops the
  question shown and those waiting, with the process that asked them.
  **The former road**, the relay `AxKit.exe ask` as Claude Code's MCP permission tool over a named pipe the window's
  own process served, was retired on 2026-12-16 with its code, its tests, the verb and its file, and with it the
  one exception to AX-11.13 (its check of the pipe's serving process); git holds it. Its measurements are in
  section 13.
- SM-7.4 **A permission question** is shown as a question with five answers, No first where a list starts:
  1, No; 2, No, and tell Claude why; 3, Yes, once; 4, a lasting yes, Claude Code's own when it suggested one (below)
  and else the window's yes for the session (below, SPEC.md FR-14.6); and 5, Explain what Claude asks to do, which
  answers nothing (SM-7.6).
  **The lasting yes is Claude Code's own suggestion, given back unchanged** (the maintainer's decision, 2026-12-16):
  axKit makes no rule of its own. The fourth answer is there exactly when the question brings suggestions
  (`permission_suggestions`) and every one of them is of a kind axKit can say whole (`StreamAsking.Described`): a mode
  for the session (`setMode`, only `acceptEdits`, `default` or `plan`), rules that allow (`addRules`, each a tool and
  its content), or folders to work in (`addDirectories`), each in a place Claude Code names, the session, this folder's
  local settings, the project's settings or the user's. Each kind has a closed set of members (`addRules`: `type`,
  `behavior`, `destination`, `rules`; `setMode`: `type`, `mode`, `destination`; `addDirectories`: `type`,
  `directories`, `destination`; a rule: `toolName`, `ruleContent`), and an entry with any other member, a behaviour
  other than `allow`, rules that are no list or a rule's content that is no text is of no known kind. Its label says
  the true reach first, then what is allowed, so that nothing of a rule can stand in front of the reach or read as one:
  "Yes, and from now on in this folder, written by Claude Code into .claude\settings.local.json, allow: Bash(git
  init:*)" or "Yes, and for this session, turn accept edits on" (the mode in Claude Code's words,
  `ClaudeCodeStream.ModeWords`); a rule without content is "every use of Bash"; a rule of Edit, Read or a whole MCP
  server, whose reach is wider than its name, ends with ", and more, which the explanation shows" (below); each rule or folder in the label is its
  first line cut at 60 characters (`StreamAsking.LabelPartLimit`), with ", and more, which the explanation shows" when
  anything was left out, and the explanation and the conversation's line give it whole; the answer gives the
  suggestions back as they came (`ClaudeCodeStream.AllowWithSuggested`, `updatedPermissions`), and Claude Code itself
  applies them, writing a settings file where the place is one. A suggestion of a kind, a place or a mode axKit does
  not know gives none of Claude Code's lasting yes at all (fail closed), and neither does a hook's question (SM-7.6).
  **Where Claude Code offers no lasting yes, answer 4 is the window's yes for the session** (the maintainer's decision,
  2026-12-18; SPEC.md FR-14.6, security record SR-42, SR-103): "4. Yes, and do not ask again in this session for any
  use of <tool>", or "4. Yes, and do not ask again in this session whenever a hook asks with this same reason about any
  use of <tool>" for a hook's question ("without a reason" where the hook gave none: the yes covers every question a
  hook forces so about the tool, whichever call it is). Such a question is extra sensitive: its title starts with "Extra sensitive: " and its text has "This is an
  extra sensitive operation: take extra care before you allow it." after the caution (`AiCaution.ExtraSensitive`,
  `ExtraCare`). The answer that goes back is the one of Yes, once; the window remembers the yes in its memory alone
  (`SessionYes`, keyed by the tool's name and, for a hook's question, the hook's exact reason), forgets it when
  Claude Code stops or starts again and at Claude Code → Forget this session's remembered answers, and answers a
  question it covers yes by itself, before anything of it is shown, with the line "Allowed without asking, as you said
  for this session: <core>". The explanation says why Claude Code's own lasting yes is not there ("Claude Code offers
  no lasting yes of its own for this call.", "Claude Code offers no lasting yes for a hook's question: the hook asks at
  every call." or "Claude Code suggested a lasting yes that axKit cannot describe, so it is not offered.") and what the
  window's yes does and where it is forgotten. Full permission in the folder (SPEC.md FR-14.7) answers every readable
  tool call's question yes the same way, with the line "Allowed without asking, full permission is on: <core>", by the
  consent file's word read again at that question. Neither answers what is always asked (`StreamAsking.AlwaysAsked`,
  SPEC.md FR-14.6): Claude's question tool, and a call that names, as written, a place in axKit's own folders
  (`StreamAsk.PathAsWritten`, the path whole as it came); such a question offers no yes for the session, and without
  a lasting yes of Claude Code's its list has four answers, the explanation the fourth (`ExplainKeyHere`). Where answer 4 is
  Claude Code's own, the explanation says what it does, line by line ("Answer 4 gives Claude Code back what Claude Code itself suggested,
  unchanged, and axKit keeps none of it. Claude Code will then:"), right after the caution and the tool and in front
  of the call's input ("What the call holds:"), so that nothing of the input can imitate these lines in front of the
  true ones; after those lines one plain sentence says how far the yes reaches (the maintainer's answer of
  2026-12-22: a lasting yes is often one exact command, the edits alone or one folder, so the next question is
  another one and the yes did hold), made from the kind of each suggestion and, for a rule, the reach Claude Code's
  own syntax gives it (`ClaudeCodeStream.ReachOf`: a rule without content is every use of its tool, a command rule
  without a wildcard that exact command alone, one ending in `:*` every command that starts with what stands before
  it, the web fetch's `domain:` a site): "What answer 4 covers: only the exact PowerShell command git init, in this
  folder from now on; axKit cannot tell exactly how far that reaches, so it may cover more than these words say, and
  Claude may still ask again for a call you expect it to cover." A rule of a tool whose rule reaches further than its
  name names that family, by Claude Code's own permissions documentation, which axKit has not measured
  (`ClaudeCodeStream.FamilyOf`, the phase's reading of 2026-12-22): an Edit rule holds for every built-in tool that
  changes files, Write and NotebookEdit too ("every use of Edit, which by Claude Code's own documentation holds for
  every tool of Claude Code that changes files, Write and NotebookEdit too"), a Read rule for Grep and Glob as well
  ("reading files, and searching them with Grep and Glob"), a name `mcp__server` or `mcp__server__*` for every tool of
  that server ("every tool of the server github"), with content or without; `mcp__server__tool` is that tool's name
  alone. A rule's sentence ends "anything else is asked as before" only for a tool measured to reach that tool alone
  (`ClaudeCodeStream.StandsAlone`), and none is: the recordings show the shapes Claude Code suggests and that a new
  session obeyed a rule, never what else a rule allowed, so every rule's sentence ends hedged; where axKit cannot
  tell, the words may say too much reach, never too little. Accept edits is said with what Claude Code's own
  documentation says that mode also allows, which nothing of axKit's measured, and the sentence then ends hedged:
  "What answer 4 covers: the edits and new files in the folders Claude works in and, by Claude Code's own description
  of that mode, common file commands there such as making, moving, copying and deleting files, for this session; and
  Claude's work in C:\other, as in its own folder, for this session; axKit cannot tell exactly how far that reaches,
  so it may cover more than these words say, and Claude may still ask again for a call you expect it to cover."; a
  rule of another shape or a kind not known here is named and the sentence ends the same way, never with "anything
  else is asked as before". So do folders to work in and manual or plan mode ("nothing beyond this call: it only turns
  plan mode on"), since no recording holds what they allow; any other mode (auto, bypass permissions, one not known)
  is said as something axKit cannot describe, never as nothing beyond this call (`ClaudeCodeStream.AllowsNothingByItself`).
  "Anything else is asked as before" ends a sentence only once a tool is measured to stand alone. The words are one
  table, `LastingReach`, and the family's tools come from `ClaudeCodeStream.FamilyOf`. A rule of a family says so in
  the answer's label too: it ends ", and more, which the explanation shows", once ("Yes, and for this session, allow:
  every use of Edit, and more, which the explanation shows"), and the explanation's line and the conversation's line
  give the family whole. And the conversation keeps "You allowed Claude's use of <tool>, and gave Claude Code back its suggestion:
  …" (`StreamAsking.StandingWords`), the reach first there too. Measured 2026-12-16 with Claude Code
  2.1.334 (section 12, point 3): a Write or Edit in the folder suggests accept edits for the session; a shell
  command a rule of the folder's local settings, which Claude Code wrote and a new session obeyed; a Write outside the
  folder and a PowerShell command the mode and the folder for the session; a web fetch a rule of the folder's local
  settings for its domain. **An answer belongs to the question it
  was given to** (bundle rule 11): the next request is the model's at
  once, while the control area shows the list before it until the settle, 400 ms later, and a list's Enter that
  handed its key to whatever was asked then would make Enter on the third model of Choose the model "Yes, once"
  for a tool call that had just come. Each thing asked has a number of the model's (`StreamModel.Asked`: a request,
  each step of it, the user's own words, each list of the window's own), each list and field of the area is bound to
  the number it was shown for, and its Enter and Escape do nothing but say "Not sent: Claude asks something, and its
  question opens in a moment" once that number no longer waits (`StreamModel.StillAsks`, `MainForm.StillAsked`); a
  typed answer is held the same way. Where this is tested: the moment is the
  400 ms between a question's arrival and its list, which no script can see or hit, so the rule is tested where it
  is decided, without a clock: the model's numbers in `StreamModelTests`, and in `QuestionGuardTests` that no list
  or field reaches the control area but through the one method that asks first (`MainForm.AreaList`, `AreaField`).
  `tests/scripts/axChatCloud/62-stream-answer-bound.txt` plays what is certain whenever it is played: the call that
  comes while a list of models shows takes the list's place, is asked with its caution, takes no Enter in its first
  moment (bundle AX-6.4: every control of the area holds its answering keys for a moment after it is shown, whatever
  came before), and is never allowed by anything but the user. "No, and tell Claude why" answers nothing yet: the control area's field asks for the user's words as after
  Other ("You chose No, and tell Claude why. Your answer"; Escape goes back to the list), and they go back with the
  refusal, `ClaudeCodeStream.RefusedWithWords`, as the refused call's result; measured with the probe's former
  case `relay-refused-why` (section 13): Claude reads them and follows them. The conversation keeps "You refused Claude's
  use of Write and told Claude: …" (`StreamAsking.ToldWhyLine`); the words are not shown again under the call, and
  words that happen to be the key of an answer are words (words such as "4" are sent as the user's words,
  never taken as the fourth answer). Before 2026-12-16 the lasting yes was a rule of axKit's own for the whole tool
  in the session (removed from the code on 2026-12-16; its measurements of 2026-12-06 are in section 13).
  The question
  names the tool and shows what it would do (the command, the file), read from the request. Every answer carries
  the tool and its target in a few words, "1. No, Write axchatcloud-permission-test.txt", "3. Yes, once, Bash cat
  settings.json" (`PermissionCore`, `Question.Core`; the tool alone when the subject is Claude's own
  description of the call; ", and more" after a target of which words were left out, "1. No, Bash ping -n 2, and
  more"), so that moving through the answers says which question they belong to; the answer that
  goes back is the key's. The question is said once, by the list the focus moves to, and a character
  typed there that starts no answer reads it again (SPEC.md D33, FR-7.4b).
- SM-7.5 **Claude's own questions** (several questions, each with options, some with several answers, each with
  Other for the user's own words) are asked one after another in the control area, and go back in one
  answer when the last is answered. Escape answers No to the whole. The answer is written into the conversation as
  Claude Code's interactive mode records it: "User answered Claude's questions:" and a row for each question with
  its answer, `LineKind.AnswerRecord`, the words `ClaudeCodeTexts`'s (`StreamAsking.AnswerRecord`).
- SM-7.6 **What an AI asks for says so** (bundle rule 11): a permission question is Claude's request to run
  something; its name in the control area starts with its kind, "Permission request: " (SPEC.md D33; "Question: " for Claude's own questions, "Approval: " for a plan), as every question Claude asks starts with its kind, and the word said just before it takes the focus is the user's own alone, "Attention", since the name says the kind right after it (SPEC.md D33, Arrival; bundle AX-9.1; the maintainer by ear, 2026-12-15: "it is very weird to hear action question question"); its first words after the kind say who asks, and running is never where the list starts. The window's own lists (Choose the model, Choose the effort, a conversation to resume) do not start so.
  **A hook's question says that a hook asks** (the maintainer's decision, 2026-12-16): a question a hook of the user's
  or the project's settings forces (`StreamAsk.HookAsks`: Claude Code names its reason's kind `hook`, or the hook's
  event) is titled "A hook asks before Claude uses <tool>: <what>", its text the caution and then the hook's reason
  labelled as the hook's, "The hook's reason: …" (a reason of several lines joined into that one line, so that every
  word of it follows the label and none stands on a line of its own as axKit's), or "The hook gave no reason."; it has
  none of Claude Code's lasting yes, since the
  hook asks again at every call (measured 2026-12-16: the reason's kind `hook`, the event `PreToolUse`, the source
  `settings`, the hook's own text as the reason, no suggestion, and the question again at the second call), and its
  explanation says so; its fourth answer is the window's yes for the session for this hook's same reason about the
  same tool (SM-7.4), and its title starts "Extra sensitive: " as every question whose fourth answer is the window's
  own (2026-12-18). A question no hook forced shows Claude Code's own reason, when it gives one, in the explanation
  alone ("Claude Code's reason for asking: …"). Nothing of a question, a reason or a suggestion is logged: the log has
  the kind of question and, for Claude Code's own lasting yes not offered, closed words for why; a question the
  window answers yes by itself is logged in closed words alone.
- SM-7.7 **Plan approval**. In plan mode (Ctrl+P reaches it, SM-5.4) Claude
  leaves it by calling its plan tool (`ClaudeCodeStream.PlanTool`), and Claude Code asks first, on its stream (SM-7.3), with
  the plan in the call's input (measured, section 13; on the stream itself 2026-12-16, the probe's case `control-plan`:
  the answer with the mode `default` was taken, the mode moved from plan to default and the work was done). Claude Code's own screen asks "Ready to code?". The window asks it as a
  question of its own kind, an approval (`StreamAsking.IsPlan`, `AskType.Approval`: its name starts "Approval: " and the
  word before it is the user's own alone, "Attention", SPEC.md D33): its title "Claude has a plan and asks to carry it out", its text the
  caution, heard every time (`AiCaution.PlanAsked`), and then the plan, its Markdown made plain (SM-4.5); four answers,
  Claude Code's three with running never where the list starts: "1. No, keep planning, and tell Claude what to change",
  which asks for the user's words in the control area's field as "No, and tell Claude why" does and sends the plan back
  with them (`ClaudeCodeStream.KeepPlanning`; Claude stays in plan mode, plans again and asks anew, measured); "2. Yes,
  and manually approve edits"; "3. Yes, and use auto mode"; and "4. Read the whole plan", which answers nothing and
  opens the plan as a text, its caution first (`AiCaution.Plan`). A yes lets the call run and sets the mode the work
  goes on in, in the answer itself (`ClaudeCodeStream.AllowWithMode`, the mode `default` or `auto`): Claude Code's next
  status names it, and the window says the mode as for any change of it. Escape on the list is no, as for any tool call.
  The conversation keeps, after a yes, "You approved Claude's plan, and approve each edit yourself:" (or "with auto
  mode:") and the plan, as rows of the answer's record (`LineKind.AnswerRecord`, never spoken), and after the no that
  keeps planning "You sent Claude's plan back to keep planning and told Claude:" with the words. No answer carries a
  core (SPEC.md D33: the title names no target).

## 8. Sessions

- SM-8.1 **Continue**: the default start takes up the folder's last conversation. With the stream, `--continue` in
  a folder without one starts a new conversation and says nothing (measured). The window names the session itself:
  every `--continue` of its arguments becomes `--resume` with the folder's newest session file, which is what the
  stream's own `--continue` takes up (measured), so that the window knows before the start which conversation it is.
  Its short form `-c` is read as `--continue`, and a session named as one argument, `--resume=<id>`, as a session
  named (`SessionHandover.Continues`, `ResumedIn`).
- SM-8.2 **The older conversation**: a session taken up again writes nothing of what was said before (measured).
  The window fills its view from the session's file, read by the reader it has (`ClaudeCodeTranscript`), as markers
  and lines of the same kinds, before the first new line. A file it cannot read leaves the view empty with one
  system line that says so. The lines are:
  `# Input n from previous session`, the `you:` line, `# Output n from previous session Reply from Claude` before the
  first reply line, the replies and the tool lines (the tool's name alone: the reader never reads a call's input),
  numbered apart from the live exchanges, and nothing of them spoken. No `thinking:` line: the reader reads nothing of
  a thinking block (SM-14.4), so a thinking line the live window showed is not shown again after a restart. Only into a view that holds no conversation
  yet, so that a restart in the window never shows it twice.
- SM-8.3 Retired: the hand-over of a conversation between two sources, and the session kept for a folder in the
  settings. A conversation is taken up as SM-8.1 and SM-8.5 say, by the folder's newest session or the one chosen.
- SM-8.4 **`/clear`** begins a new session and says so with a line of its own (measured): the window empties the
  conversation and keeps the new id. Actions, Clear the conversation sends the same line by the same way, and holds
  it while a turn runs until the turn's end (SPEC.md FR-2.13).
- SM-8.5 **Choosing an earlier conversation**. A `--resume` with no id (New
  session's preset "Choose a conversation to resume", or the user's own) opens Claude Code's own list of conversations,
  a screen the stream does not have. So before the start the window asks with a list of its own
  (`Streaming/ConversationChoice`), shown by its code for a question, as Choose the model is (SM-5.5): the folder's
  session files, newest first, each named by when it was last written and the first words of its first message
  ("26 November, 14:05: Remember this word for later: kiwi."; eight words and 60 characters at most, an ellipsis when
  cut). The files are read off the window's thread, each only to its first message within its first 256 KB; a file
  without a message of the user's there is left out. The session file is Claude Code's internal and private record:
  nothing of it is logged, the log has the count alone, and no more than those first words is shown. Enter starts
  Claude Code with `--resume` and the conversation's id (only an id in the usual UUID form goes on a command line,
  into the settings or into a file's name, `SessionHandover.IsSessionId`), which become the window's arguments (a restart takes the same
  conversation up), and the older part is shown as for every conversation taken up (SM-8.2). Escape, or the interrupt,
  starts nothing: the conversation says so and names Ctrl+Shift+R, which asks again. A folder with no earlier
  conversation begins a new one and says so. While the list waits, the status bar says "starting". A `--resume`
  followed by a word that is neither a session's id nor an option is Claude Code's search for its own list: the
  window asks with its list all the same, and the word goes with the option when a conversation is chosen.

## 9. The one source

- SM-9.1 **One source**: every axChatCloud window runs Claude Code over its stream. The option `--source` of the command
  line is accepted with its word and changes nothing (`StartupOptionsTests`), so that an older restart line or
  shortcut still starts the window; an older settings file's words of a source are dropped as it is read (`AppSettings`).
- SM-9.2 **One window, one model.** The model is made once, with the window, and nothing of an open window is rebuilt
  under the user (the window base is handed its model as it is made). The conversation is found again in the next
  window by the session's id (SM-8.1, SM-8.2).
- SM-9.3 **A failed start is said plainly.** A start that fails, or a process that ends in the first seconds, says
  so in a plain notice that came by itself, Enter or Escape closes it: "Claude Code did not start" or "Claude Code
  ended right after its start" (the code, and that the conversation shows what it wrote), each with the line the
  conversation keeps (`SayStreamFailed`; script 39).
- SM-9.4 **Say the event sources** (Options, Developer) says "Source: the stream. Claude Code runs. Lines read: 12. Of a
  kind not known: 1. Questions asked: 2." (or "is stopped"). Copy diagnostics names the source on a line of its own,
  "Source: the stream", with the stream's numbers under it.
- SM-9.5 **axHelp's conversation** names no source: it is fed by the stream as every axChatCloud window is, the Store's
  copy included (SM-9.6). axHelp trusts its own working folder
  before it starts the conversation (SM-7.1, docs/axHelp/SPEC.md HE-2.1), so that a hidden window never waits on the
  folder's question.
- SM-9.6 **The copy from the Microsoft Store** runs Claude Code over its stream as every other copy does: Claude Code's questions come on the stream itself and
  need no file (SM-7.3); the file of axKit Tools is written in the temporary folder
  (`AppPaths.ClaudeCodeFilesFolder`), which the package and Claude Code, a program outside it, see alike, and it names
  the package's console command (`PackageIdentity.ProgramPath`), which starts the server of axKit Tools inside
  the package, where it reaches the window's pipes. What was measured is `docs/axKit/store-distribution.md` 3.4.

## 10. Checks

- SM-10.1 **The stream's model from recordings** (root `CLAUDE.md`, rule 12): the probe records each of its cases
  as a stream fixture: every line Claude Code wrote, reduced to the fields the reader takes, and what the host
  wrote between them, on one clock. The recorder is the whitelist that makes a fixture safe to commit: a field not
  named is not kept, every kept string is masked, the session's id and
  the other ids become numbers, and a file that still holds a name, an account path or an address is refused and
  deleted. The model is replayed over each fixture in the tests, and what it shows, its facts after each line and
  what it raised stand in a file beside the fixture, read through when it changes. The cases: a turn, a tool
  call, a question, a permission each way, an interrupt, a message sent mid-turn, a message that waits behind a
  turn, compaction, `/clear`, a slash command's print, a subagent with its hand-back, a failure; with Claude Code
  2.1.334, two messages sent while one tool runs (`two-mid-turn`), an interrupt while a message waits
  (`interrupt-waiting`), and a command in the background that ends while the turn runs (`background-mid-turn`),
  each also played by a window script (axChatCloud's 93, 94 and 95). What the model
  does with a kind of line is settled from these, never from the documentation alone.
- SM-10.2 **A stand-in of the stream** for the window scripts (`AxAutomate standin --stream`): it plays a scenario of
  lines and answers what the window writes. axChatCloud's window scripts run with it, without Claude Code.
- SM-10.3 Retired: with one model there is no seam to prove (SM-3.7).
- SM-10.4 **Live**: the probe's cases hold Claude Code's side. Live window scripts join
  `tools\upstream.ps1 -Verify claude`: a turn, a permission answered each way, a question of Claude's, an
  interrupt, a resume.
- SM-10.5 **By ear**: the NVDA plan's sections, and the maintainer's own daily use, where what is missing is found.
  What that use should try:
  - A long reply: is the wait before speech heard? The window does not ask for a reply's pieces, so each reply line
    comes whole; a reply of about 300 words is whole some 3.5 seconds after its first piece (measured), where
    Claude Code's own screen shows its rows as they settle. The pieces (`--include-partial-messages`) are built only if the wait is heard.
  - A task with many tool calls: is the output under each call enough (SM-4.11)?
  - Plan mode with Ctrl+P, until Claude asks to start: what is heard (SM-7.7)?
  - Refuse a tool call with No, and tell Claude why: does Claude do as told (SM-7.4)?
  - The slash commands he uses with Claude Code's own screen, such as `/config`, `/status`, `/resume`, `/rewind`, `/tasks`: what is
    heard for each (SM-5.8)?
  - A `!` line, to hear the difference (SM-5.9).
  - A message sent while Claude works: Queued, then its block.
  - Two messages sent while one tool runs: "2 messages taken" once, one Responding (the fixture `two-mid-turn`).
  - An interrupt during a tool call, then a new message.
  - An interrupt while a message waits: Interrupted, then "Message taken" and its reply (the fixture
    `interrupt-waiting`).
  - A command in the background that ends while Claude works: its sounds, and no `# Input` for its notice (the
    fixture `background-mid-turn`).
  - An agent and a shell in the background: the sounds and F8.
  - Close the window and open the folder again: the older part shown (SM-8.2).
  - The trust question: asked once for a folder, its yes remembered (SM-7.1; section 12, point 2).
  - Is the turn's summary line ("for 5s, done 2:48 PM", the d key) missed? The stream does not show it: the end line
    holds the turn's duration. A thinking block with text is shown and spoken as a `thinking:` line (SM-4.4).
  - "Done" right after the reply, never early.
  - The window in the background at a turn's end: the louder alert.

  Worth building (proposed): the turn's summary line, made from the end
  line's duration and the clock under FR-14's switch, so that the d key works; a list of the commands the first
  answer names with their descriptions, Enter putting one into the message field, as Choose the model is made.
  Not built, Claude Code's screen alone has them: `/config` beyond FR-14's rows (a row added when one is missed), `/usage` and `/cost`,
  `/permissions`, stopping one background task, `/rewind`, the other screens of section 6; let go: `/btw` and `/goal`,
  the feedback surveys, Send queued messages now, the Send key submenu, the console's own settings, a tool call's
  input in the older conversation (SM-14.4), the spinner's word. Dynamic workflows over the stream wait on a recording
  of how Claude Code's list of background tasks gives them.

## 11. The path in stages

The stream was built in eight stages, which code, tests and scripts name by number. Each is a part of the sections
above:

1. **The one model** (section 3).
2. **The stream's model and host**, in `AxChatCloud.Core`, with their tests (section 4, SM-10.1).
3. **The questions' road**: first the relay (the verb, the pipe, the configuration file); since 2026-12-16 the
   questions on the stream itself in its place (SM-7.3), the relay retired the same day.
4. **The window's ways to send** (section 5) and the start of the stream, with the stand-in scripts (SM-4.2, SM-10.2).
5. **The folder's trust, the questions in the control area** (SM-7.1 to SM-7.7).
6. **Sessions**: the older conversation from the file, the session named by its id (section 8).
7. **What the stream does not have, said plainly** (section 6), and the reply's text made plain (SM-4.5).
8. **Live scripts, the NVDA plan's section, the user guide** (SM-10.4, SM-10.5). The NVDA plan's section 26 is
   written; its pass by ear is owed.

## 12. For the maintainer to decide

Points 3 to 6 are the assistant's defaults (2026-11-17), not yet heard by the maintainer; point 2 is his decision
CC-D5. Each is changed in one place, and each is his to change by ear, asked one at a time.

1. Retired: there is one source, so no seam between two.
2. The trust question's words. A yes is remembered for each folder, with a command to forget it (the maintainer's
   decision CC-D5, SM-7.1); the words stay the maintainer's to hear.
3. The permission question's answers and their words (five, with "No, and tell Claude why", SM-7.4); whether "do
   not ask again in this session" is offered at all. **Decided 2026-12-16, built the same day** (the priorities item
   "a permission question that the guard forces"; SM-7.3, SM-7.4, SM-7.6): a question that a hook forces, as axKit's guard does for its own
   files, says that the hook asks and why, and offers no "do not ask again", which cannot hold for it; and an
   ordinary question offers Claude Code's own lasting yes, the rule Claude Code itself suggests, given back to it
   as it came, which Claude Code keeps and axKit never saves. Measured the same day with Claude Code 2.1.334 (the
   probe's cases `control-ask`, `control-session`, `control-suggested`, `control-suggested-shell`, `hook-ask-tool`
   and `hook-ask-control`):
   - The question that reaches an MCP permission tool, the relay's road then, has three members, `tool_name`, `input`
     and `tool_use_id`: no suggested rule and no word of who asks. A hook's question came again after a yes for the
     session (twice for two files), and its reason came with neither.
   - Claude Code's own channel, the one its Agent SDK uses, works for the program alone: with the permission tool's
     option given the value `stdio`, a question is a control request on the stream, `can_use_tool`, answered by a
     control response. It brings `description`, `display_name` and `permission_suggestions`. For Write the
     suggestion is the mode `acceptEdits` for the session; for a shell command it is one rule for that command, to
     be kept in the folder's local settings. Given back, the rule was written by Claude Code to the folder's
     `.claude/settings.local.json`, the same command was not asked about again, and a new session in that folder
     did not ask either.
   - On that channel a hook's question says so: `decision_reason` holds the hook's own reason, with
     `decision_reason_type`, `decision_reason_hook_event` and `decision_reason_hook_source`, and it brings no
     suggestion. It came again after a yes for the session there too: nothing remembers a hook's question.
   So both decisions needed the permission question to move from the relay to that channel, which also retired the
   relay, its pipe and its one exception to AX-11.13 (done 2026-12-16). No page documents the channel for the program alone; the
   probe's cases hold it at every new version (root `CLAUDE.md` rule 12).

   Measured before the window was built on the channel, 2026-12-16 with Claude Code 2.1.334, the smallest model
   (the probe's cases `control-wait-long`, `control-interrupt`, `control-edit`, `control-powershell`,
   `control-outside`, `control-webfetch`, `control-question` and `control-plan`; the probe prints names and closed
   words only):
   - A question nobody answers waits (`control-wait-long`): held for the whole 32 minutes, no line on the stream
     while it waited; a yes given 1,920 seconds after it was taken, the tool ran, the file was made, no denial was
     counted and the turn ended as completed. No idle limit, no server timeout needed (SM-7.3).
   - A question taken back (`control-interrupt`, a Write's question left unanswered and the turn interrupted at once):
     the lines after the question were, at +17 ms, `control_cancel_request` with the question's id; at +18 ms the
     interrupt's answer, `control_response` success; the refused call's result, an error; the turn's end,
     `error_during_execution` with Claude Code's word `aborted_tools` and one denial; the message's state cancelled,
     idle. A yes to the old id 3 seconds later brought no line and the file was not made: it is ignored. The process
     answered the next message.
   - Who asks, by `decision_reason_type`: absent, with no `decision_reason`, for a Write or an Edit inside the folder;
     `other` with a reason of 30 characters for a shell command (`git init`); `workingDir` with a reason of 43
     characters for a Write outside the folder; `subcommandResults` for a PowerShell command (`New-Item`), with a
     member `blocked_path` and no reason; `hook` for a hook's question, with `decision_reason_hook_event`
     `PreToolUse`, `decision_reason_hook_source` `settings`, the hook's own text as the reason, no suggestion, and the
     question again at the second call.
   - What is suggested: for a Write or an Edit of a file the folder holds, `setMode` `acceptEdits` for the session;
     for a shell command, `addRules` allow in `localSettings`, one rule of the tool with a content of 10 characters
     (given back, Claude Code wrote it into the folder's `.claude/settings.local.json`, and a new session did not
     ask); for a PowerShell command that changes something, `addDirectories` for the session (one folder) and
     `setMode` `acceptEdits` for the session; for a Write outside the folder, `setMode` `acceptEdits` and
     `addDirectories` (one folder), both for the session; for WebFetch, asked through a subagent (the question
     carried an `agent_id`), `addRules` allow in `localSettings`, one rule of the tool with a content of 18 characters.
   - The other kinds of question come on the same channel: Claude's own question tool as `can_use_tool` (with
     `requires_user_interaction`), its answer with the answers taken (`control-question`); the plan tool as
     `can_use_tool`, the answer with the mode `default` taken, the mode moved from plan to default and the work done
     (`control-plan`); a Write in plan mode suggested `setMode` `acceptEdits`. So the plan's answers stay as they were
     (SM-7.7).
4. What a menu item says that the stream cannot do: one short sentence, the same everywhere. (Choose the model and
   Choose the effort do not say it: the stream takes their values, and they ask with a list of
   the window's own, SM-5.5. Whether that list should say that a model chosen holds for this session only, as
   Claude Code's own line after it says, is the maintainer's to hear.)
5. The words for Claude Code's own notes: compacting, the conversation emptied, the mode after a change.
6. A reply's text: made plain as Claude Code's own screen shows it (as built, SM-4.5), or shown as the Markdown it was
   written in.
7. Retired: the window offers no command of Claude's to run (SM-5.6).

## 13. As built

What was measured of Claude Code over its stream, on which the rules above rest, and the rules the window was built
to that the sections above do not say. The probe records each of its cases as a stream fixture
(`tools/ClaudeProbe stream --record`, `StreamFixtureMaker`; `tests/fixtures/streams`, with a page that says what a
file holds and what the recordings showed).

**What the recordings showed.** What the model must follow, beyond section 4:

- A message's line comes back just before its reply, never earlier. Written while a tool runs, it is taken inside
  the running turn and one end line ends both. Written while a reply is being written, it starts a turn of its own
  right after, and the first turn's end line says that nothing waits (2.1.327, with no origin on the message; with a
  person's origin, which the window writes, the count holds it, SM-5.10). So whether Claude works is not read off
  the end line's count alone: it works from a message written while idle, or a start line, until an end line that leaves
  no message of the user's still to come back.
- A slash command's text does not come back. What it prints comes as a text of the assistant's in a turn that counts
  no turn; so a text is a command's print, and no reply of Claude's, when the turn was started by a slash command
  the window sent and no message has come back in it.
- A turn Claude Code starts by itself (work in the background ended) is a start line with no message before it,
  then a reply and an end, with no line of the user's.
- A tool call that failed or was refused has its result marked as an error with the words; a refusal is also
  counted on the turn's end line. A question of Claude's is a call of its own tool, so its line is no tool line.
- A failure of the service ends the process.

**The reader and the model.** `ClaudeCodeStream.Read` gives what a model needs (`src/AxChatCloud.Core/notes/stream.md`).
`StreamModelTests` replays every recording against a file beside each fixture, which holds what was read, what the
model raised, how its facts changed and the conversation as it stands; and it says each rule in a test of its own.
Each of these is open to the maintainer's ear:

- A call that failed, or that the user refused or interrupted, has its line turned into `tool error:`, with the first
  line of what came back under it; the words Claude Code and the window write for the model alone are left out.
- A reply is kept as it was written, line by line; a line written as a heading is a heading, one level under the
  exchange markers' (the rest made plain by SM-4.5, point 6 of section 12).
- A turn Claude Code began by itself gets no line of its own in the conversation: it is told (`TurnSelfStarted`),
  for the window's "Claude goes on by itself".
- The words said for a compaction are "Compacting the conversation" and "Conversation compacted", with a line of
  the app's at the boundary; for `/clear`, the line "System: Conversation cleared by /clear; the previous one stays
  on disk, and /resume brings it back" and the words "Conversation cleared" (point 5 of section 12).

A line of the stream with a value of another kind than the reader takes it for is passed over and never thrown on:
the window reads on a thread where an exception would end it with the conversation.

**The host and the end.** `StreamHost` (SM-4.1) drains the program's error output and keeps it in part for the
user's eyes, never for a log; it is tested against Windows' own programs (`StreamHostTests`). Stopping Claude closes
its input, and the process is ended two seconds later when it has not ended (`StreamHost.End`); a restart or a
confirmed close ends it at once. When Claude Code ends by itself, the last lines it wrote as errors are shown as
lines of the conversation, and never logged. A Claude Code over its stream is ended at once when the window closes
for good, and the tree's failures to end are caught: the wait that would end it later dies with the window's
process. A turn that failed says Responding and Done as any turn does (SM-4.6).

**The relay, measured** (the former road, retired on 2026-12-16 with the probe's cases of it; the questions now come
on the stream itself, SM-7.3, and nothing below is how the window works today). Three cases of the probe (2026-11-17), which plays the window's end, against the Claude
Code then installed: a yes (the file made), a no (not made, one refusal counted), and no window at all (a no after the two
seconds the relay waits for the pipe). They showed what the design rests on and no documentation says: the relay
Claude Code starts inherits Claude Code's environment, so the pipe's name needs no file. Claude Code waits for a
permission tool that holds its answer and then takes the late answer (twenty minutes, measured 2026-11-25 with 2.1.332);
past thirty minutes it ends the call by itself unless the server's configuration names a `timeout`, which the
relay's does (measured 2026-12-06). The relay connected so that the
server could not act as it, and a window that lost its pipe stopped Claude Code at once; with no pipe today, nothing
of this applies, and a question on the stream waits without a limit (SM-7.3).

**The window.**

- What the window sends (section 5): Interrupt, while a turn runs, is the request that ends it; the window says
  "Interrupting" at the key, and the model then adds the line "System: Interrupted" and says "Interrupted", since no
  Done follows; with no turn running it says "Nothing to interrupt". The mode key asks for the next mode of a round:
  the three modes every run has, in the interactive program's order, then each other mode this run was itself in, so
  that the key comes back to a mode the user's own settings put the run in and never reaches one the run was not in
  (SM-5.4).
- The stand-in of the stream (SM-10.2): `AxAutomate standin --stream <case>` plays a recorded fixture of
  `tests/fixtures/streams` line by line and is moved on by what the window writes: it waits where the recording
  has a message or a request of the host's, puts the window's own text and request names where the recording has
  the probe's, and answers a request the recording does not have as Claude Code does. Where the recording's Claude
  Code asked, the stand-in asks the window as Claude Code does on its stream (a control request `can_use_tool`, with
  the recording's suggestions, reason and who asks when it has them), waits for the answer with that id, and takes the
  question back at an interrupt. It answers `auth status` signed in, and with `--signed-out` not signed in until its `auth login`
  has run in the folder it runs in, the run's home (script 56). The stream's window scripts use it. It puts the
  window's own message ids in place of the recordings' `message-N` (`tools/AxAutomate/StreamStandIn.cs`), so that
  scripts 92 to 95 play the way with the states (SM-5.10).

**The folder's trust and the questions.**

- The folder's trust (SM-7.1): a notice before Claude Code's stream is first started in a folder in a window:
  "Start Claude Code in this folder?", with why the window asks and the folder. Enter and Escape are no ("Do not
  start"); the yes is its own button. A no leaves a line that says so, and the next start asks again. A yes is
  remembered for the folder in the consent file (CC-D5, point 2 of section 12, AX-11.5a), and Claude Code, Forget this
  folder's trust, takes it back.
- The questions on the stream itself (SM-7.3, 2026-12-16): read in the order of the stream's lines, one shown at a
  time and the others waiting in order, each answered by one line with its id; one Claude Code takes back is closed
  ("Claude Code took its question back, so nothing was answered."). A question waits as long as the user takes.
  Stopping Claude drops the question and those waiting. Nothing of a question or an answer is logged. (Until that
  day the questions came through the relay's pipe, retired the same day.)
- A tool call that needs the user's word (SM-7.4, SM-7.6) is asked in the control area by the window's code for a
  question, as a question of Claude's is. Its title says who asks and for what, "Claude asks to use Bash: ping -n 2
  127.0.0.1", and its text is the caution, heard every time the question is read: "Asked by Claude, an AI: read the
  explanation before you allow it". Five answers, the list starting on the first: "No"; "No, and tell Claude
  why"; "Yes, once"; when Claude Code suggested one, the lasting yes, "4. Yes, and …" with what Claude Code suggested
  and its reach, and otherwise the window's yes for the session, "4. Yes, and do not ask again in this session for any
  use of Bash", the question then titled "Extra sensitive: Claude asks to use …" with the extra sensitive sentence
  after the caution (SM-7.4, SPEC.md FR-14.6); and "5. Explain what Claude asks to do", which answers nothing: it opens a text, the caution first (`AiCaution.ToolCall`), then the
  tool and every member of the call's input, and the question stays under it. A file in the project folder is named
  from there. Each answer ends in the call's core, "1. No, Bash ping -n 2, and more" (SM-7.4).
- Claude's own questions (SM-7.5) are asked one after another, "Question 1 of 2: …", each with its choices by number
  and Other last; a choice's description follows its name after a dash when it says more than the name. Other asks
  for the user's own words in the window's own field ("You chose Other. Your answer"), and Escape there goes back
  to the question's list. The answers go back together after the last. Escape on a list is no to the whole.
- The interrupt on a waiting question is no to it and says "Cancelled"; the turn goes on, and an interrupt after
  that ends the turn (SM-5.3).
- Every request for the user's word is asked anew (SM-7.2, SM-7.4). Two calls of one tool about one file read as
  one question, and the second can come some milliseconds after the first answer: taken for the question just
  answered, it would be said by nothing, with the first list left on the answer just given, where Enter would allow
  a call that was never said. So an answer that goes back marks what the control area shows as over, and the next
  question is shown and said afresh, on No (`44-stream-same-question.txt`).
- A question is always answered from the control area: over the stream a question has no rows in the conversation,
  and without the list it would have no answers and no caution anywhere.
- A tool call's question says when its title holds only the start of the command: ", and more, which the
  explanation shows". A yes runs all of it.
- The lasting yes gives Claude Code back what it suggested, unchanged (SM-7.4), and leaves a line in the
  conversation: "System: You allowed Claude's use of Bash, and gave Claude Code back its suggestion: from now on in this
  folder, written by Claude Code into .claude\settings.local.json, allow: Bash(git init:*)." (`StreamAsking.StandingWords`), so
  that what was given can be found again with the conversation's keys. Until 2026-12-16 it was "Yes, and do not ask
  again for <tool> in this session", a rule of axKit's own for the whole tool. Since 2026-12-18 the window's yes for
  the session is answer 4 again where Claude Code offers no lasting yes of its own, kept in the window's memory alone,
  its question extra sensitive (SM-7.4); its line is "System: You allowed Claude's use of Bash, and axChatCloud allows
  every use of Bash without asking you for the rest of this session, unless a hook asks.", and each question it then
  answers leaves "System: Allowed without asking, as you said for this session: <core>".

**Rules of safety.** Each with its test:

- *A title that names something.* A command that begins with a line break is asked about by the first line that
  holds something, never with no command in the title and no word of more. A tool whose input names nothing known
  as the thing acted on (a server's tool with `sql`) is titled with Claude's own description said as Claude's ("and
  describes it as"), never as if it were the action, with the words of more; and the words of more are also said
  when the input holds another member to read. Claude Code's own file tools are named by their file and their name,
  and say nothing of more, so that those words keep their weight.
- *Control characters.* A character of code 0 ends a text box's text: the explanation of a call would stop there,
  while a yes ran all of it, and a failed command that printed binary output would cut the conversation's view. In
  what Claude asks, every hidden character is written out as its code (`DisplayText.Visible`, a tab kept); in the
  conversation's lines they are dropped where a line is made.
- *A digit typed too early.* Text from the message field answers nothing until the question is shown; it stays in
  the field and the window says so (a "2" sent in the moment before a tool call's question settled into its list
  would allow the call with nothing of it heard).
- *The program never outlives its window.* Claude Code runs in a Windows job (`AxKit.Core/ChildJob`) that ends with
  this process, `Kill` ends the job, and what is left two seconds after Claude Code itself has ended is ended with
  it, as a console's programs end with their console; else, when axKit crashed or was ended, calls already allowed
  would go on with no window, commands left running in the background would never end, and one that held the
  output's pipe would keep the end from being reported at all. So a Claude Code that Windows will not put into the
  job is ended with what it started and the start fails, "Claude could not be started: Windows would not put the
  program into the job that ends it with its window, so it was ended at once" (`ChildJob.AddOrEnd`); one that ended
  by itself before it could be put in is reported as any end (SM-9.3). Left as they are: a start where Windows gave
  no job at all, which runs without one, and a node that npm's `claude.cmd` started in the moment before cmd.exe was
  put into the job (`StreamHost.Start`'s comment), each ended by the process tree when the window stops Claude Code,
  and left running only by an axKit that ends without a word.
- *A request with an answer.* A line of the stream that carries a question is read to 1,024 levels
  (`ClaudeCodeStream.AskDepth`, SM-7.3); a question on a line over 1 MB (`ClaudeCodeStream.AskLimit`), one with a text
  that cannot be decoded, or one of a shape the reader does not take is not read and is answered no in words that say
  axKit could not read it (`ClaudeCodeStream.NotReadWords`), never the words of a refusal.
- *Words from outside never pass as axKit's own.* A hook's reason of several lines is one line after "The hook's
  reason: "; in the explanation who asks and what answer 4 does stand right after the caution and the tool, before the
  call's input ("What the call holds:"); the fourth answer's label says its reach before any rule, and a rule is cut in
  the label with the words of more (SM-7.4). The explanation is a notice's text, read by heading: a line of the call's
  input that would start a heading, a heading's underline, a code block or a comment has its first character written
  as its code, "‹U+0023› Notes" for "# Notes", as axKit Tools' explanation writes it (`McpRun.OnItsOwnLine`,
  bundle mcp.md MC-7.9), so that no heading there is one the input made; every other line is as it came.
- *Only Claude Code can ask.* A question comes on the stream of the process the window started, and nowhere else: no
  pipe, file or tool of the window's is there through which a program or the model could put a question of its own
  (the former relay's tool could be called by the model itself; it was retired on 2026-12-16).
- *Claude's own questions carry no word that an AI asks.* Left as it is: a question in a conversation with Claude is
  Claude's by its place, and answering it runs nothing. The caution is for what an answer lets happen (root rule 11),
  and a tool call's question has it every time.

**Measured with Claude Code 2.1.330 itself, 2026-11-17** (`tests/scripts/axChatCloud/48-stream-live.txt`, a script that runs the
stream with Claude Code and not the stand-in). Claude Code works unchanged inside the job: it
starts, starts the relay (the questions' road then), runs a command and ends. Its question for a command reaches the window through the relay,
is answered, and is obeyed. A folder whose own `.mcp.json` names a server
`axask` does not get that server started in the relay's place: the question still came to the window, and the
folder's program was never run (a folder whose servers the user approved in Claude Code before was not measured). And
one thing that is no fault and is worth knowing: Claude Code over its stream follows the user's own settings as the
interactive program does, so a user whose Claude Code runs in auto mode is not asked about a command that mode allows by itself;
the script names the default mode for its run.

**A skill or a custom command** (SM-5.5; the fixtures `custom-command` and `choices`, Claude Code 2.1.332; the
probe's stream cases can write files into their folder first, a custom command among them): its own line comes back
as a replay of Claude Code's tags (`<command-message>`, `<command-name>`, and `<command-args>` when it has any), just
before its turn. Read as it came, it would be a message never sent, with a block of raw tags in the conversation.
The reader makes it a `StreamKind.Command` with the command as typed; the model shows the echo (`you: /name`, as for
the window's own command) and takes the turn's texts as Claude's replies, labelled, spoken and found with c, where
they would be a command's print. axKit Tools over the stream (SPEC.md FR-9.7) are not measured live with the
tools on. A Claude Code that does not answer the first request (SM-4.10): no version that does not answer it was at
hand, so the rule is held by a test of the model alone.

**Sessions, measured** (SM-8). Live, 2026-11-25, with Claude Code 2.1.332 and Haiku, in one folder under the temporary folder,
one session at a time, by a scratch program that printed kinds, counts and yes or no only (the probe's case `resume`
shows that the stream takes up a session of its own by its id and writes none of it again):

1. A new session over the stream: its first request's answer names no session; the start line of the first turn
   does. One session file, with an `enqueue`, a `dequeue`, a prompt without `promptSource` and the reply: no entry
   for the turn's end (the hand-written `tests/fixtures/records/stream-session.jsonl` has this shape).
2. The interactive program's `--continue` in that folder finds no conversation to continue. Its `--resume` with the
   stream's id draws the old conversation and writes on in the same file, with a typed prompt and a turn's end
   entry; its `--continue` after that still finds nothing. So the stream's session stays out of the interactive
   `--continue` for good.
3. A new session of the interactive program is a second file. The stream with `--resume` and its id: the first
   request's answer names no session, nothing of the old conversation comes as a line before the message, the start
   line names that session, Claude knows what was said there, and that file grows.
4. The stream's `--continue` takes the folder's newest session, its own or the interactive program's; the
   interactive `--continue` takes the newest it began itself, though the stream has written to it since. The
   interactive program's own list of sessions leaves the stream's out (documented).

A tool call of the older conversation is shown by its tool's name alone: the session file's reader never reads a
call's input (SM-14.4). The window does not guess past the newest. The log has numbers and fixed words only. Tests:
`SessionHandoverTests`, from the hand-written session files of `tests/fixtures/records`; the stand-in script
`51-stream-older.txt`, for which the stand-in of the stream writes a session file of `tests/fixtures/records` where
Claude Code keeps it (`standin --stream <case> --session <record>`, only into a configuration folder inside the
run's folder, which the script's `claude.cmd` names), and a second window in the same folder shows it; the live
script `52-stream-live-handover.txt`.

**Typed commands, the sign-in and a refusal with words, measured** (SM-5.8, SM-5.9, SM-6.2, SM-7.4, SM-9.6). Live, 2026-11-26,
with Claude Code 2.1.332 and Haiku, by three cases of `tools/ClaudeProbe stream`, each in a fresh folder under
`C:\Temp`, one session at a time, printing kinds, counts and Claude Code's own short words through the redaction only:

1. `command-lists`: the answer to the first request lists 69 commands, each an object with its name, and the start
   line's `slash_commands` the same 69. Of the commands of Claude Code's own screens and of the terminal alone (SM-6.1, SM-6.2), the lists hold
   `config`, `usage`, `goal`, `mcp`, `agents` and `advisor`; not `status`, `cost`, `help`, `resume`, `permissions`,
   `tasks`, `rewind`, `btw`, `diff`, `memory`, `hooks`, `ide`, `chrome`, `theme`, `export`, `mobile`, `login` or
   `logout`. The start line's `terminal_slash_commands` names four, every one also among its commands: it is not the
   list of the commands of Claude Code's screen alone, and nothing reads it.
2. `screen-commands`: ten of those not listed, written over the stream one after another (never `/status`, `/cost`,
   `/login`, `/logout`, and not `/memory`, `/ide`, `/chrome` or `/export`, which might reach an editor, a browser or the
   clipboard if run): each is answered by Claude Code itself with one text, "/help isn't available in this
   environment." (the command's name in each), and an end line that counts no turn; nothing comes back as a message
   and the model does not run. A name that is no command (`/probe-no-such-command`) comes back as a message and the
   model answers it, one turn.
3. `relay-refused-why`: a Write call refused through axKit's relay with the words "Do not write any file. Reply with
   the single word heron and nothing else." The file was not made, one denial was counted, and the reply was the
   word: Claude reads the words that come with a refusal.

On that rest SM-5.8 (a typed command, `StreamModel.TypedTextOf` and `Commands`, the first answer's commands read by
`ClaudeCodeStream`), SM-5.9 (a `!` line), SM-6.2 (the sign-in, `StreamModel.SignInAsked`), SM-7.4 ("No, and tell
Claude why", `StreamAsking.RefuseWhyKey`; Yes once, Yes always and Explain are 3, 4 and 5), SM-9.6 (the Store's copy),
and the kind `not-with-source` of `docs/axKit/families.json`, each with its tests. The stand-in of the stream answers
the first request with some of the commands 2.1.332 listed, `/help` not among them; the stand-in scripts
`55-stream-refused-why` and `56-stream-typed-commands` play the answer and the typed texts. What is owed: the NVDA
pass of steps 9 to 13 of the plan's section 26, the error of a lapsed sign-in over the stream (not recorded), and
the Store's copy (no script can run it).

**What a tool printed, the choice of a conversation and plan approval, measured** (SM-4.11, SM-8.5, SM-7.7). Live, 2026-11-26,
with Claude Code 2.1.332 and Haiku, one session at a time, in fresh folders under `C:\Temp`, printing kinds, counts,
keys and yes or no only:

1. The interactive screen's preview of a tool's output, recorded with `tools/PtyCapture` (screen reader mode, 240 by 50, not
   committed) and read through its redacting dump: `seq 1 12` drew `tool: Bash (seq 1 12)`, the rows `1`, `2`, `3`,
   `… +9 lines (ctrl+o to expand)` and `Allowed by auto mode`; `true` drew `(No output)`.
2. The same two commands over the stream (`tools/ClaudeProbe stream`, the case `tool-output`, and the recording of the
   same name): each result is a line of the user's with the whole output as its content, 12 lines for the first; the
   second gives "(Bash completed with no output)". The permission tool was not asked (the user's own rules allowed
   both). The fixture keeps the results' text, the one case that does (`KeepsOutput`: commands whose output the case
   chose).
3. Plan approval, by four reported cases and the recording `plan`; each sets the mode to plan with the mode request,
   then asks for a plan of two steps for one file, shown with the plan tool, then carried out:
   - In plan mode Claude first writes its plan to a file under Claude Code's own folder (`.claude\plans`), unasked, then
     calls the plan tool. Its input holds `plan` (the plan in Markdown) and `planFilePath`; the permission tool is asked
     with the tool's name, that input and the call's id, as for any call.
   - `plan-manual`: the yes with the mode `default` given in the answer (`updatedPermissions` of the kind `setMode`):
     a status note names `default` at once, and the Write that follows is asked about. The file is made.
   - `plan-edits`: the same with `acceptEdits`: the status note names it, and the Write is not asked about. So the
     answer's mode is the mode the work goes on in.
   - `plan-auto`: the same with `auto`: the status note names `auto`, and nothing more is asked.
   - `plan-keep`: the plan sent back, refused with the user's words ("Name the file plan-kept.txt instead, and present
     the plan again"): the mode stayed plan, Claude called the plan tool again with a plan that named `plan-kept.txt`,
     which was approved with `default`; `plan-kept.txt` was made and `plan-probe.txt` not, and the turn's end counted
     one denial.

The plan file's name holds the session's id: the fixtures' maker turns an id quoted inside a kept text into a number,
as it does with the fields' ids (`session-1`), and its check is not loosened: it refuses a file as for any other. On that rest SM-4.11
(`ToolOutput`, `StreamPart.Output`), SM-8.5 (`ConversationChoice`, `SessionHandover.AsksToChoose`, `WithChosen` and
`All`) and SM-7.7 (`StreamAsking.IsPlan` and its four answers, `ClaudeCodeStream.PlanTool`, `AllowWithMode`,
`KeepPlanning`, `AiCaution.PlanAsked` and `Plan`), each with its tests. Nothing is heard of them but through the
kinds that exist: the plan and the list of conversations are questions of the control area, and the output is never
spoken. The stand-in of the stream writes several session files with `--session a,b` (the last the newest); the
stand-in scripts `57-stream-tool-output`, `58-stream-resume-choice` and `59-stream-plan` play the three. What is
owed: the NVDA pass of steps 14 to 16 of the plan's section 26, a plan approved with auto mode in a real
conversation (the stand-in plays the manual approval only), and the choice of an earlier conversation in a folder
with many long sessions. The hearing of the plan's section 26 as a whole is owed (the gate G1).

**A message's states, on the recordings** (SM-5.10). With the states, no Done is said at the end of a turn after
which a message waits (`while-writing`: the reply is spoken without Done, then "Message taken" at the next turn's
start line, the reply, Done); after an interrupt "Message taken" comes at the next turn's start line, before the
message's line comes back (`interrupt-waiting`); after the interrupt that cancels, "Message cancelled" and the window
idle (`cancel-waiting`, reached by no command of the window). At every end line of every recording with the states the
count of queued turns is the number of messages the window awaits that were told `queued` and never `started`, and no
recording holds a message Claude Code holds no more (SM-5.10): window script 94 plays such an end, and an end of
Claude Code's own with a message waiting, from recordings written by hand.

## 14. The session file

Claude Code writes each session to a file of its own, one JSON object a line, under its `projects` folder; it calls
it the transcript, this document says the session file ("the transcript" is the conversation in axChatCloud's code). The
window reads it for the older conversation of a session taken up (SM-8.2) and for the list of earlier conversations
(SM-8.5), never while Claude Code writes to it.

What was measured with the version of `ClaudeCodeTranscript.CheckedWith`: one entry for each content block of a
message (a text, a tool call and a thinking block of one message are three lines with one `message.id`); UTF-8
without a byte-order mark, LF line ends; about half the lines are no conversation; lines up to 533 KB; timestamps
that go backwards, so order is file order. The hand-back of a background task or an agent opens a turn Claude Code
started itself (`promptSource` `system`), and after that turn has ended Claude Code may write a note of the same
hand-back for the record alone, with no turn behind it (`queueTranscriptOnly`).

- SM-14.1 **Where session files are.** A projects folder is `<configuration folder>\projects`, the configuration
  folder being `CLAUDE_CONFIG_DIR` of the child's environment when it is a full path, else `%USERPROFILE%\.claude`
  (`ClaudeCodeSettings.UserSettingsFile` resolves the same folder). In a test run `<the run's folder>\.claude\projects`
  counts as one too, so that a stand-in's files never land in the user's. A session's file is
  `<projects folder>\<project>\<session id>.jsonl`, `<project>` being the working folder's full path with every
  character that is not an ASCII letter or digit replaced by `-` (`ClaudeCodeTranscript.ProjectFolderName`). Only files
  directly in the project folder are sessions; `subagents`, `tool-results` and `memory` under it are never opened.
- SM-14.2 **Which file.** The session the window takes up, by its id: the folder's newest (SM-8.1) or the one chosen
  (SM-8.5).
- SM-14.3 **Reading.** The file is opened shared for reading, writing and deleting, read in bytes from its start,
  split at LF, each line decoded as UTF-8; bytes after the last LF are not a line. A line longer than 4 MB is passed
  over to its LF and counted. Entries come in file order, an entry whose `uuid` was already read dropped. The reading
  runs off the window's thread (`SessionHandover.Read`, `RecordTail`).
- SM-14.4 **What is read.** Each line's top-level `type` is found first, skipping every other value untouched. Only
  these types are read further; every other type is skipped unread and counted, never copied, logged or shown. Of
  the types read, an entry becomes one of the six kinds the window shows (SM-8.2, SM-8.5) or Other, of which only
  the id is kept (and, for an agent's entry, that it is one):

  | `type` | Read as | From these fields only |
  | :-- | :-- | :-- |
  | `user`, content a string, not `isMeta`, not `isCompactSummary`, not `queueTranscriptOnly`, not starting with `<` | Prompt | `uuid`, `message.content`, `promptSource` (`typed`, `queued`, `system`), `isSidechain` |
  | `user` with `isCompactSummary`, `isMeta` or `queueTranscriptOnly`, or content starting with `<` (a command, a shell line, a notification, a tag of Claude Code's) | Other (what Claude Code wrote in the user's place, a turn it started itself among them) | `uuid` |
  | `user`, content an array with a `tool_result` block | ToolResult | `uuid`, the block's `tool_use_id`, `is_error` |
  | `user`, content an array with a `text` block starting `[Request interrupted` | Interrupt | `uuid` |
  | `assistant`, content block `text` | ReplyText | `uuid`, the block's `text` |
  | `assistant`, content block `tool_use` | ToolCall | `uuid`, the block's `id` and `name` |
  | `assistant`, any other content block (`thinking` among them) | Other | `uuid` |
  | `system`, `subtype` `compact_boundary` | CompactBoundary | `uuid` |
  | `system`, any other subtype (`turn_duration` among them) | Other | `uuid` |
  | `queue-operation` | Other | whether `operation` is there (SM-14.6) |

  A tool's input, a tool's result text, the queue's texts, `promptId`, `message.id`, `timestamp`,
  `isAbortedMidStream`, `durationMs`, `cwd`, `gitBranch`, usage and every field not named here are never read.
  Entries with `isSidechain` true are counted and passed on as Other. What the file holds that is never read out or
  copied: `session-owner` entries and the `credential_org` attachment (account and organisation identifiers), the
  `session_context` attachment (the user's e-mail address), `api-request-blob`, `api-request-shape`, `api-request` and
  the `prompt_snapshot` attachment (the system prompt, every tool's definition and copies of what was sent to the
  model), tool results and `cwd` fields (paths that name the Windows account).
- SM-14.5 **Tolerance.** A missing field is its default (false, null, empty); a missing `uuid` gives the entry a local
  id from its offset; an unknown block type or subtype is Other; a line that is no JSON object is counted and skipped;
  property order does not matter; a `type` named in the table with an unknown shape is Other. Order is file order,
  never the timestamps.
- SM-14.6 **Stopping.** The file is read whole in one look (`SessionHandover.Read`). The reader stops when three lines
  in a row are no JSON, or when, of the last 50 entries of the types it reads, more than 10 lacked what the table
  needs (no `message`, no content, no `uuid`); it returns what it read up to there, and the older conversation is
  shown up to there, with nothing said of the rest. A file that is not there, cannot be opened, or holds bytes of
  which no line was read leaves the view as SM-8.2 says, with one line in the conversation. The log has the number of
  entries read and of lines shown, or that the file could not be read; never its text.
- SM-14.7 **Claude Code's own place, and privacy.** The parsing is Claude Code's own place (`ClaudeCodeTranscript`,
  root `CLAUDE.md` rule 12); what it returns is a neutral record (SM-14.8). The session file holds the user's
  conversation: it is read into memory only, and nothing of its text enters a log, a report (F4), the diagnostics, the
  answers of axKit Tools beyond what the conversation already shows, or a file, but for Export conversation, which the
  user asks for (FR-3.8): the older conversation read from the file is part of the conversation it writes. No file
  of a session of the user's is ever copied, quoted or opened by a tool of the repository: the fixtures of
  `tests/fixtures/records` are written by hand, and the one recorded there comes from a session `tools/ClaudeProbe`
  made itself, through its whitelist.
- SM-14.8 **The entry record.**

  ```csharp
  public enum RecordKind { Prompt, ToolResult, Interrupt, ReplyText, ToolCall, CompactBoundary, Other }

  public enum PromptOrigin { None, Typed, Queued, SelfStarted }

  /// One entry of the session file, reduced to what axChatCloud uses (SM-14.4). Text is held in memory only.
  public sealed record RecordEntry(
      RecordKind Kind, string Id,
      string? Text = null,             // a Prompt's text, a ReplyText's source
      string? ToolName = null, string? ToolUseId = null, bool IsError = false,
      PromptOrigin Origin = PromptOrigin.None,
      bool Sidechain = false);
  ```

  The readers are `StreamModel.ShowOlder` and `ConversationChoice.FirstWordsOf`; a kind or a field is added here only
  with the code that reads it. A line `{"message":{"id":"msg_01Czpdnv","role":"assistant","content":[{"type":"text","text":"# Result\n\nok"}],"stop_reason":"end_turn"},"type":"assistant","uuid":"b8142ecf-...","timestamp":"2026-11-16T00:13:04.933Z"}`
  (shortened) is read as `new RecordEntry(RecordKind.ReplyText, "b8142ecf-...", Text: "# Result\n\nok")`.
  `{"type":"session-owner","accountUuid":"...","organizationUuid":"...","sessionId":"..."}` is skipped at its `type`:
  `Parse` returns null and counts one skipped line.
- SM-14.9 **The places test.** `ClaudeCodePlacesTests` fails when a word of Claude Code's session file or stream
  stands in a string of a file of axChatCloud's other than `ClaudeCodeTranscript.cs` and `ClaudeCodeStream.cs`. The
  reader's tests are `ClaudeCodeTranscriptTests` over the lines written by hand in `tests/fixtures/records`, and
  `RecordTailTests`.
