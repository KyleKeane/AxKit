# axAI

What was decided for axAI, the app of release 6 for every talk with an AI. Decided 2026-12-31 and 2027-01-01, not built.
A line without a name is the maintainer's decision of 2027-01-01; any other says whose it is or its day. "(As today's
axChatCloud does)" marks what stays as it is, written out here. The rules are those of `docs/axKit/apps-of-7.md`. The
window was walked through in words, and is heard once more on the bench before the build.

## What it is

- **Takes the place of** axChatCloud, axChatLocal and axMCP, in one window (the maintainer, 2026-12-31). Add axKit to
  Claude Code moves here from every window. axAI is built last in release 6, and the maintainer keeps their copy of
  axChatCloud until they say axAI is enough.
- **Local or connected** (rules 1 and 3): connected, always. A conversation says which AI gets the words. None is
  promised to stay on this computer, a local model's included. With the AI switch or the network switch off, Claude Code
  does not start.
- **Protected or ordinary** (rule 11): protected, closed to every program for good. Only a request comes in, from axHelp
  or by the user's own key, and nothing goes back.
- **Keeps** (rules 7, 9 and 11): no conversation with Claude Code. Claude Code keeps those in its own files, which axKit
  cannot encrypt, and axAI says so. The conversations with other AIs that the user keeps are in an encrypted database of
  one file, never in plain files. The list of MCP servers is inside axAI's own encrypted file.
- **Leaves it**: the words of a conversation, to the AI the user chose, and through Claude Code to Anthropic; a tool's
  arguments, to the MCP server the user or a model calls. A report sent from axAI (F4) says first that nothing of the
  conversation is in it, and holds no name of a command run here, as in every protected app (the assistant's reading
  of the decision on reports, 2026-11-26).
- **The hold** (rule 6): axAI's window holds its database of conversations and its list of servers while it is open, and
  no program changes them. axAI opens no file to edit. Claude Code changes a file that an axKit window holds only
  through that window.
- **What moves to axNetwork** (rule 1's table): the update and report requests, installing and updating Claude Code, the
  model's download and the installing of llama.cpp.

## The window

- **The whole of it**: one window for every talk with an AI, which is Claude Code, a server the user names, or a model on
  this computer. It starts in the message field and says which AI reads the words. Enter sends. The user hears Sent, then
  Done, then the reply. Tab and Shift+Tab go between the field and the text. The conversations, the AIs and the MCP
  servers are lists in the same window. How messages and replies look and sound is "Messages and replies", below.
- **Everything starts fresh**: the settings, the trusted folders, every lasting yes, the full permissions, the saved
  servers and their keys, and the local conversations that were kept. Claude Code's own conversations stay, since they
  are its files.
- **A question from an AI** never takes the place of the message field and never moves the user. A sound is heard, and one
  line that ends in F12. F12 goes to the question, which starts on No. Enter twice answers, or Shift+Enter once, as in every
  dialog with a list of answers (`docs/axKit/pieces.md`, "The two Enters"), and one Escape leaves it waiting.
  After an answer the next question opens. Its answers are those of every permission request (bundle AX-11.19), and "Yes,
  always", which needs a harder gesture, stands last.
- **"Yes, always" is kept twice.** Claude Code keeps its own where it offers one. axAI keeps one beside it, in that AI's
  entry in its encrypted file, and answers by it when the same is asked again, or where Claude Code offered no lasting
  answer. What follows is the assistant's, and is designed with a second reader before it is built: axAI's yes is for
  exactly what was asked, the same tool and the same command or file, and never for something like it. Each answer it gives
  leaves a line in the text. The user sees it and takes it back in the entry; that does not change Claude Code's own list,
  and axAI says so. What a rule asks every time is never answered by it. **What a lasting yes covers** is said in the
  Explain text of that answer, and the answer's label stays short (the maintainer, 2026-12-22): for a command exactly
  that command; for file edits every edit until Claude Code stops; for axAI's own yes exactly the same tool with the
  same command or file. Where axAI cannot tell how far Claude Code's own yes reaches, it says so, and that Claude may
  ask again (the assistant's).
- **Enter in the field while something waits for an answer**, the same in every app: the first Enter is refused, with the
  reason. The next Enter opens what waits. After the last answer the user is back in the field, with the text still in
  place. Nothing is sent by itself. The caret is where it was (the assistant's).
- **The letters in the text** (the maintainer, 2026-12-31), with Shift back: Y your messages, R replies, C the pieces of a
  reply, code among them, E errors, W tools, A questions, B bookmarks, and those of every read-only text
  (`docs/axKit/pieces.md`, "Read-only text").
- **Three more keys in the text**, the same in every conversation window where they mean something: S goes to the next
  system line. V puts the line or the selection into the message as a quote. U and then a kind's letter reads everything
  of that kind until the end, and the place in the text does not move. A quoted line begins with a greater-than sign
  and a space, the same for every AI; the marker lines with a line's number, which Claude Code gets today, go (the
  assistant's).
- **Lines**: Ctrl+Shift+G says the line number, and Ctrl+G goes to a line. Ctrl+C copies the line. Enter on a line no
  longer quotes it; V does.
- **F8** tells everything about the conversation: the AI, the model, what runs in the background, how much is used, and
  whether it is kept. It takes the place of What runs, Information and Safety. It also says which model answered (the
  maintainer, 2026-11-26), and that Claude Code may use servers of its own, which axAI does not list (the
  assistant's).
- **Options**: the switches for what is spoken become one list, What axAI says and plays.
- **The title** says what is open, the app, the full path, and "Permissions: closed".
- **No pictures**: no key, command or action takes a screenshot to axAI, and axAI has no screenshot command. Screenshots
  are axHelp's alone (`axHelp.md`).

## Messages and replies

- **Each message of the user and each reply** is a heading of level 1 with its number and whose it is, and a blank
  line before and after it (the maintainer, 2026-09-19). After a restart of the program the old numbers stay and say
  that they are from before the restart; none is renumbered.
- **A reply has one short label**, the same for every model and server (the maintainer, 2026-11-26); F8 says which
  model answered.
- **The caution for replies** (`AxKit.Core/AiCaution`) begins every conversation, and comes again when a model is
  connected that it does not yet stand for, so that a saved conversation always carries it (the assistant's).
- **Any key pressed in the window ends the reading of that reply**, and the next reply is read from its start (the
  maintainer, 2026-12-05, for local models; for every AI, the assistant's). The Enter that sent a message, still held,
  is one press: its repeats neither send again nor end the reading (the assistant's).
- **A line that comes a second time** in the same exchange is spoken every time: what is heard is what stands in the
  text.
- **Each kind of part that arrives** has a sound of its own, and each of these sounds can be turned off (the
  maintainer, 2026-12-21).
- **Messages that still wait** when their conversation is replaced, or when nothing can send them, go back into the
  message field, one under the other after what it holds, and that is said.
- **A message a server failed to answer**, before one word of a reply came, is taken out of the conversation and put
  back into the message field if the field is empty; otherwise it is written at the end of the conversation. Which of
  the two happened is said.
- **How much stays in the window** is the user's, starting at 20,000 lines, in axTerminal too. A second setting saves
  the lines that leave the window in a log: it is off at first, and axAI's log lies in its encrypted file, never as
  plain text (the form of the log is the assistant's).

## Conversations

- **New conversation**, on Ctrl+N, takes the place of New session, Clear conversation and Connect. The user chooses the AI
  and the folder there; Open folder and the recent folders are part of it. The AI used last stands first (the
  assistant's). A typed /clear still works.
- **The warning before a new conversation** (the maintainer, 2026-12-31): begun while something still runs in the
  background, it gives one warning, which starts on Cancel. It names what still runs, says that it may report back,
  and offers to wait or to go on anyway. There is no second screen, and every command that clears warns alike, a typed
  /clear too.
- **Folders that are never the project**: started without a folder, axAI never takes one of the program's own or of
  Windows' own, and it looks at a remembered folder only on a drive of this computer (the assistant's).
- **The list of conversations** is how the user goes back to an earlier one, by typing its name. The AIs are its rows, with
  their conversations inside, one level deep, and it is moved through as every navigator is. Claude Code's conversations
  show only from folders that were opened in axAI (the assistant's). axAI opens with the folder's last conversation (the
  assistant's).
- **A second start** of axAI opens another window. Picking a conversation that is open already goes to its window.
- **A conversation never moves** from one AI to another (the maintainer, 2026-12-31).
- **Clearing**: no program reaches in. The user presses Ctrl+N when Claude says it is time.
- **Conversations that are kept**: one with a model on this computer, or on a server the user names, is encrypted if the
  user keeps it. Those kept today are not brought over. None is deleted for its age: how long they are kept starts
  on "until I delete them", and the user may choose a time. For a kept one the user can turn on the mark "Ask for the master
  password before deleting" (`axVault.md`). When a time is chosen, what is older is removed at the database's first
  unlock, and how many went is said once (the assistant's).
- **When a kept one is written**: after each finished reply, never while one is written. Closing in the middle of a
  reply loses that message and its reply, and the question before the window closes says so. It holds the messages,
  the replies and the names of the AI and the model, never a key or an address (the assistant's).

## From any program

Ctrl+Shift+Apostrophe opens a search over the conversations of all AIs. Enter opens one. Shift+Enter opens it and passes
on the text that was selected, as in the other lists opened from another program. The text stands in the message field as
a quote, and the user sends it (the assistant's). Where the text is selected in a window of a protected app, axAI asks
first, starting on No, and reads it only after the yes. Ctrl+N starts a new conversation with it. Ctrl+C only copies. The
encrypted ones show once they are unlocked.

## The AIs, and what each may use

- **Each AI has an entry** with a name, where it runs, its model and what it may use. At first it may use nothing: no MCP
  server and none of axKit's own tools, until the user gives them in that entry. So Claude gets axKit Tools only after the
  user gives them there. Every conversation with an AI has exactly the tools of its entry, no more and no fewer (the
  maintainer, 2026-12-31). One model may have several entries, each with its own name and tools (the assistant's).
- **The list of AIs is the one list of what was given**: each entry shows what its AI got, and taking it away there
  ends it at once. No second list is made; axSettings' list of every yes has one line that leads here.
- **Delete on an AI's entry or a saved server's** asks nothing (the maintainer, 2026-12-04): the entry is gone at the
  press, "Removed" and its name are said, and Ctrl+Z brings it back.
- **Two forms of one page each** (the maintainer, 2026-12-31). One installs the MCP servers, turns them on and off and
  removes them. One, for each AI, gives it Closed, Ask, Read or Read and control over axKit's own tools, and Closed, Ask
  or Allowed over each server made by others. There is no MCP editor, and no form inside a form.
- **Closed says only what axAI itself hands over.** What the user gave Claude Code or a local model elsewhere, axKit's own
  tools among it, is the user's choice: axAI neither blocks nor changes it. Every window protects itself by its own
  permissions, whoever asks (bundle AX-11.16).
- **A text another program or AI sends into this window** is asked about, and every yes that outlasts the one text, for the
  session or for 5, 15 or 60 minutes, takes the harder gesture (bundle AX-11.20).
- **A question about a tool** starts on No and has the answers of every permission request (bundle AX-11.19), the
  conversation in the place of the session, and always last. Claude Code's own lasting yes is offered only when every
  suggestion of it can be described and no hook asks. Where it offers none, axAI's own is offered, for exactly what
  was asked.
- **A server of language models** may be at any address, where today it must be on this computer or the local network, and
  axAI says where the words go. A server is an AI's entry in the one list of AIs, no list of its own (the maintainer,
  2026-12-31). Its address is typed with http:// or https:// in front; one without is refused with words that say how
  to type it, and nothing is guessed (the maintainer, 2026-12-02). Plain http goes to this computer alone. Every other
  server needs https with a certificate that Windows itself trusts: no pins, no certificate of axKit's own, no key on
  disk (the maintainer, 2026-12-21). A link-local address (fe80) is refused in words, and passed over among a name's
  other addresses: the number of its network card, without which it is no use, is lost on the way to the connection
  (the assistant's).
- **A model on this computer**: opening a conversation with it starts its server, with no question before it, and
  closing the window ends the server that window started (the maintainer, 2026-12-15). It may use tools when the user
  allows it, and at first it may use none. The program of its server is a kept command line: only the user's own hands
  change it (the maintainer, 2026-12-25; bundle AX-11.21).
- **Its server listens on this computer alone**, on a free port chosen at each start, with a new key each time and
  downloads off. If it listens anywhere else, or that cannot be told, it is stopped (the assistant's). What that does
  not hold: a port on this computer can be reached by every program on it, and the server can itself go to the network
  unless the firewall switch below is on.
- **A conversation longer than a local model can take**: the window offers to send it without the oldest exchanges, as
  few as leave a quarter of the model's room for the reply (NumberTable, ModelRoomForReply). The message being sent
  and the system prompt are never left out, and nothing is left out without the user's word.
- **Setting up a model on this computer** is one page (the maintainer, 2026-12-31). It looks for llama.cpp at the first
  start. A small model is offered as a second one; its download is axNetwork's (`axNetwork.md`). Import copies the
  model's file. The models lie in one folder, and the model is chosen in a plain list (the maintainer, 2026-12-21).
  Enter after a download starts the conversation. The form's last row says the current values, such as "Model
  settings: context 8192, system prompt: axKit's own sentence", so that they are always heard; Enter on it opens a
  second page with those two fields alone. Nothing is hidden below a form.
- **What a fresh model starts with**: 8192 tokens of context where the user names none; 1024 to 262144 are taken (the
  assistant's). Its system prompt is one plain sentence of axKit's own that names no date and no product, shown in its
  field, where the user can change or empty it (the maintainer, 2026-12-05).
- **The firewall rule for llama.cpp** is a switch on that page. It is off until the user turns it on (the assistant's
  reading). It adds a rule to Windows' firewall that keeps the model's server off the network, and is no part of axNetwork.
  Its disclaimer is read with it, in plain words: the switch is a convenience and axKit's best attempt to stop obvious leaks
  from this one program, which axKit helps to install; it promises nothing beyond that. After the rule was asked for,
  axAI reads it again in the registry, where it can be read without administrator rights: each rule is one line of
  text, its fields between bars, its program after `App=`, as it was given or with a variable such as `%SystemRoot%`.
  The exit code proves nothing (measured 2026-12-02 and 2026-12-15).
- **Two backends** (the maintainer, 2026-12-25): Claude Code and the chat servers are two projects that never reference each
  other, and the one for the chat servers alone holds an HTTP client.
- **No AI is trusted**, and a model on this computer least of all. The password of the encrypted conversations is asked only
  after the user's own key (the maintainer, 2026-12-25).

## The MCP servers

- **The line that starts a server** is a kept command line: only the user's own hands change it, and the first start is
  theirs alone (the maintainer, 2026-12-25; bundle AX-11.21). No program can even ask to change it, since axAI is
  protected.
- **The question before a server starts** says where the server's definition came from, a folder's own file among them. An
  agreement counts for one AI alone, so that another AI given that server asks again (the maintainer, 2026-12-25 and
  2026-12-31). The values of the server's environment variables are never read out, since they may be tokens (as
  today's axMCP does).
- **The list of servers** is the shared list, with axList's keys, sections and filters. It is not a list of axList's,
  where a program the user allows may change an item: a server's entry holds the command that starts it (the maintainer,
  2026-12-31). Every MCP tool is one row of the same shape (rule 9). A server is an outside program that acts on its own
  terms.
- **What stays**: the user adds a server, and tries its tools by hand.
- **The form of a server**: a new entry is made from a pattern (the assistant's). It has no field for a token and says
  that a token belongs in an environment variable (the maintainer, 2026-12-25). The command line is split into its
  parts as Windows splits one. The folder's field is filled with the folder in hand; left empty, it means that folder,
  or the user's profile folder where there is none (the assistant's).
- **Where a server may be**: in release 6 a model on this computer uses only servers that are started as a program on
  this computer. One at an address is listed, and opening it says that it needs a network connection of axKit's own.
  Claude Code runs its own servers for Claude, and axAI does not touch those.
- **How long it runs**: until the user stops it, removes it or closes the window. To stop it its input is closed, it
  has two seconds (NumberTable, ServerStopSeconds), and then it is ended with everything it started.
- **A tool's call** has no time limit: the key that interrupts a reply stops a tool too. One call runs at a time, and
  a second is refused with the reason.
- **What a server writes as errors** goes into axAI's window alone: the last 50 lines are kept in memory, and the
  newest 10 are shown in the server's details. The log gets each line's number and length, never its text (the
  assistant's). No log line holds more of a starting line than the program's name (the maintainer, 2026-12-25).
- **A server that does not know a request** answers "method not found" (-32601), as older ones do for resource
  templates: it has none, and that is no failure (found in today's program).

## Claude Code, the program under the window

How axAI starts it, asks it and reads it. All of it stands in one place of the code, its adapter; the lines about
Claude Code's own options and habits are what the adapter must know (found in today's program).

- **Its stream alone**: axAI reads Claude Code through its non-interactive stream. The screen mode, with its parsers,
  tests and recordings, is deleted (the maintainer, 2026-12-04).
- **In every copy of axKit**, the Store's too (the maintainer, 2026-12-01). There what axKit starts runs outside the
  package, and the files Claude Code reads at its start are written in the temporary folder
  (`docs/axKit/store-distribution.md`, 3.4).
- **Its settings**: the settings file axKit writes is the one Claude Code really reads. The folder named by its own
  variable for the settings folder, CLAUDE_CONFIG_DIR, is followed when it is set (the maintainer, 2026-11-15). Which
  other variables reach it: `security-concerns.json`, SC-90.
- **Signing in**: axKit runs Claude Code's own documented sign-in command and only says whether it succeeded; a
  browser, if one is needed, is opened by Windows (the maintainer, 2026-12-01). Before anything is run one line says
  whose account it is: "You are signing in to Anthropic through Claude Code; the account and its terms are between you
  and Anthropic". The sign-in commands run in the user's home folder, never in the conversation's, and only their exit
  code is read (the assistant's).
- **After a no to its agreement** the window stays open and not connected, and one line says so and names the command
  that connects (the assistant's).
- **Where it cannot be started**: the dialog of `axTerminal.md`, "The shells".
- **Its questions** come on its own stream, by its option `--permission-prompt-tool stdio`; no pipe of axKit's carries
  them. One that axAI cannot read is answered no, and that is said (the assistant's). Its texts can hold half a
  character, which .NET reads and cannot write back: both answers of a question are written once as it is read, and
  one that fails is answered no at once, not when the user has answered.
- **How long a question waits**: about 28 hours, by a documented setting of Claude Code, in place of its thirty
  minutes (the maintainer, 2026-12-08; NumberTable, ClaudeQuestionHours). No permission changes by it.
- **Its own files of a conversation** are read in memory alone, to show earlier messages and to list a folder's
  conversations. axAI writes none of them (the assistant's).
- **What the stream does not carry**, a slash command or an operation: what axKit can do itself it does at once, and
  any other says that it is not yet supported in axKit. Read-only information goes into the conversation or a dialog
  of information, and a simple choice into a question (the maintainer, 2026-12-15).
- **Its own notifications**, its requests for feedback among them, are left as they are at first. axKit silences them
  only as an option the user turns on (the maintainer, 2026-11-15).
- **A program that is a batch file**, as npm's claude.cmd is, runs through cmd.exe, which acts on a percent sign, an
  exclamation mark, a double quote and a line break even inside quotes. An argument that holds one is refused and the
  character named; such a text is handed over in a file, settings as JSON among them.

## The server of a model, as it behaves

What the adapter for the chat servers must know (found in today's program with llama.cpp, build b12810).

- **Two requests and no other**: GET /v1/models on connecting, and POST /v1/chat/completions for each message (the
  assistant's).
- **A model's name** is its file's whole path, which can hold the account's name: only the file's name is shown and
  logged. The list of models asks for the key, so that a wrong key shows there first.
- **The key** is given in the environment, as LLAMA_API_KEY, which guards the process llama.cpp starts for each model
  too. Given as an option it would stand in the list of processes.
- **A request with a picture's address** makes the server fetch it from the network: axAI sends none.
- **The count of tokens** comes after the piece that says finished: the reply is over at the end of the stream, not at
  that piece.
- **With one model allowed at a time**, loading another lets go of the one in use: a second conversation with another
  model stops the first one's.
- **Its version** is told on standard error: both outputs are read.

## What stays as it is

That each of these stays is the maintainer's decision. What each one is, is written as today's axChatCloud does it, where
nothing above says otherwise.

- **The Claude Code menu**: a menu of its own for the commands and settings the window has only because the program
  behind it is Claude Code. It stands between Context and Options, apart from the general Options, and another program
  behind the window brings a menu with its own name. What has no command is set in the program's own settings file
  (the maintainer, 2026-12-14). Its first command restarts Claude Code by force and is named to sound serious: it asks
  first and warns that background work ends and Claude quits (the maintainer, 2026-10-18).
- **Done before the reply**: a reply is heard only when it is finished, from every AI. The word is said with its sound
  first, and then the reply, whole. Nothing of it is spoken piece by piece, however slowly it is written. Done is said
  at every turn's end, at once. A switch turns the word off, and no length of time decides whether it is said. A reply
  that was cut off at the length limit ends with the same sound for now; another is chosen by the maintainer's ear
  later (the maintainer, 2026-12-08).
- **The working music** plays while the AI works. Ctrl+U turns every looping sound on or off, the music and the chords
  of background work alike, from anywhere in the window, and says so; Ctrl+M is Move in every window.
  In the message field there is nothing to move: Ctrl+M is refused there and makes no line break.
  **The chords** are slow and soft, and sound while something runs in the background; each further thing that runs
  adds a tone, up to five things apart. The same chord never plays twice running, and the next one waits while a reply
  is read (the maintainer, 2026-11-15). Their number, loudness, length and pause are NumberTable's (ChordThings to
  ChordPauseSeconds). What is spoken of background work says in its own words that it is of the background (the
  maintainer, 2026-12-14).
- **The two bells**: two small rising bells for each piece of a reply that comes while the user types a message. They are
  all that is heard of a piece; its words wait for the finished reply.
- **Speak replies**: all lines, only the first lines, or none; all at first.
- **The words that stay silent**: a list of the user's. A line of a reply that holds one of them stays in the text and is
  not spoken.
- **The louder alert**: a longer and louder call when the AI is done or asks and the window is not in front. A
  hidden window is silent, and axInbox tells of it (`axInbox.md`).
- **Messages queued while Claude works**: Enter sends at any time. "Queued" is said as the message goes in, and the
  message goes into the conversation when Claude takes it, with "Message taken". "Sent" is never said of it.
- **"No, and tell why"**: an answer to a permission question that takes the user's own words and gives them to Claude
  with the No.
- **The word for the user's attention**: one word of the user's own, "Attention" at first, said before a question;
  emptied, nothing is said there (`docs/axKit/pieces.md`, "The queue").
- **"Claude goes on by itself"** is said when a turn starts that the user did not send. It is one short line, said
  once and without cutting off speech, that Claude goes on because background work finished; a switch turns it off
  (the maintainer, 2026-11-17).
- **Full permission in a folder**, off at first. It is given after an extra sensitive question that starts on No. Claude
  Code's permission questions there are then answered yes without asking, and a line in the text says so each time. What
  names a place in axKit's own folders is still asked, and so are plans and Claude's own questions. A hook's question
  is answered yes there too, and the line in the text says so; only a hook's refusal holds against full permission.
- **Yes for this session**: remembered in memory alone, for that tool, until Claude Code ends, the window closes, the
  user leaves the computer or has it forgotten.
  Each question it answers leaves a line in the text. What names a place in axKit's own folders is still asked.
- **Trust of a folder**: asked once before Claude Code first starts in it, and remembered. Taking it back takes full
  permission there back with it.
- **Choose model** and **Choose effort**: lists of what Claude Code offers, only while Claude is idle.
- **The next mode** on Ctrl+P: Claude Code's next permission mode, which is then said as the Claude mode, such as
  "Claude mode, plan". The title keeps the word Permissions for axKit's own.
- **Bookmarks**: M marks the line in the text, and Ctrl+K from anywhere; on a marked line the mark is taken away. B
  goes to the next one. They are kept with the conversation.
- **Interrupt**, on Ctrl+I.
- **The time at each message**, if it is turned on: hour and minute beside each message and each reply.
- **Saving the conversation as text**, on Ctrl+S: the text as it is shown, in a file the user names. Its command is
  named Export conversation, so that Save and Save as keep their standard meaning (the maintainer, 2026-10-18).
- **The question before the window closes**: with words not sent, and while a sent message still waits to be taken, it
  says that they are lost if the window closes now. It is asked too while a reply is still coming or Claude works, and
  then warns that background work ends and Claude quits. With questions waiting the window does not close at all
  (`docs/axKit/pieces.md`, "The queue", 10).

## What goes

- The settings Questions wait while I type, and Go to a question as it arrives while I read.
- Continue and resume in the start form, its ready-made starts, and arguments of the user's own for Claude Code.
- The pause between two chords, as a setting, and joining wrapped lines.
- The setting Keep exports out of Git: it is always on, by lines in the repository's own exclude file
  (.git/info/exclude), never in .gitignore (the way is the assistant's).
- The list of answers that starts on Explain: a request to run something starts on No (the maintainer, 2026-12-31).
- Record raw stream, and Say event sources.
- Claude's answers on Shift+F1, as in every app.
- axMCP's own window; a server's resources and its prompts; the raw text; and the list of the servers Claude Code already
  has.

## Built-in workflows

All ten. They are for reading, and the user does the steps, since nothing may act in axAI:

1. Talk with Claude about a folder.
2. Read a long reply at your own pace, and take a line from it.
3. Decide what Claude may do.
4. Let Claude plan first, then approve.
5. Go back to an earlier conversation.
6. Talk with a model on your own computer.
7. Keep your local conversations, locked.
8. Add an MCP server and try one of its tools.
9. Choose what each AI may use.
10. Ask an AI about something in another program.

## After release 6

A secret named in a server's starting line and filled from an encrypted database (the maintainer, 2026-12-25). Until then a
token stands in an environment variable.
