# For your return

Written by the assistant (Fable) during the three days from 2026-11-27, at the maintainer's word to work alone and
to keep one record for the walk-through afterwards. Newest state first. This page is deleted once it has been gone
through together; what must last is in the specifications, the priorities list and the NVDA test record.

## Where things stand

Updated 2026-11-28, early morning.

- **Blocked on you: nothing.**
- **The release review** (item "the release review of 2026-11-27"): ten reviewers read everything since 5.10.0, about
  150 findings, no certain blocker. Fixed, tested, committed and pushed so far: privacy and the AI tools channel (18),
  the tools and the release path (23), the changelog rewritten to the end state, both of axClaude's sources (33),
  the apps' data paths (33), the access layers (18).
- **A second look at each fix batch**: a fresh reader checks every batch's commit for faults the fixes brought.
  It found 11 in the apps' batch (one a data-loss path in a list conversion on a full disk), 13 small ones in
  the privacy batch, and 8 in axClaude's (one grave: a doubled Enter could approve the next question unheard).
  Each set is its own fix batch. The second look at the access layers found four ways a repository's own program
  could still run in axGIT, and six ways a fetch or push could reach a server other than the one asked about;
  all fixed (the next decisions below). The second look at axClaude's corrections found that the one-second hold
  ended just as the window moved the focus onto a question; fixed. The look after that found that a notice an
  AI tool's command opened did not hold, and that a command could hide a joiner between two symbols; fixed
  as well, by turning the default around: every notice holds unless your own key opened it. A second look at
  the axGIT fixes found two more ways a repository's program could run (at opening, in a partial clone; on a
  push to a folder), so axGIT now works by rules that need no list: a repository not trusted is never
  connected, and git never fetches by itself. The look after that still found ways (a submodule's settings,
  a folder push into the wrong repository), so the line moved: before you trust a repository, axGIT runs no
  git in it at all, and it pushes only to a server. The fifth look at axClaude's question area found that a
  quick second message could be joined to the first and that a notice opened from a menu did not hold; fixed:
  one message is in flight at a time, and only a Ctrl or function key opens a notice that answers at once.
  The fifth look at axGIT pinned git to the repository read and reads paths only on this computer; fixed. The
  sixth look at axClaude's message path found a message Claude Code had not taken counted as sent; fixed: a message is in flight until Claude
  Code has taken it, and nothing sent is lost. axGIT now asks you about every repository once,
  whatever its scan finds: a reading of git's files can never be complete, so the trust is yours, said plainly. The
  seventh look at the message path found a taken message given back when Claude Code hides its row; fixed: a
  message comes back only while the row still shows it. The seventh look at axGIT found a trust kept by path alone;
  fixed: a trust covers the git folder you were shown, as it was shown.
  The eighth look at the message path found a slash command given back after its screen took it; fixed:
  once a message's Enter has gone, axClaude never gives it back, and a draft left on Claude Code's row is only said.
  The eighth look at axGIT found a linked hook run after trust when its target changed; fixed: what axGIT cannot
  hash is set aside or refuses the opening, and the trust names every git folder. The ninth look at the message
  path found a draft left unsaid on a stop or an interrupt; fixed: every way a message's flight ends goes through
  one decision, and a draft left on the row is said. The ninth look at axGIT found a set-aside hook run by a read
  of the status; fixed: no read runs a hook, and a folder axGIT cannot list is never taken as empty. The tenth
  look at the message path found words claiming more than the frames showed (/exit written out as "may not have
  taken it"); fixed: every decision and word about a message comes from the tested core. The tenth look at axGIT found an
  include axGIT cannot read setting the hooks folder, so a hook it never read ran on commit; fixed: no hook runs
  unless axGIT read where it comes from. The eleventh look at the message path found no High for the first time;
  its five Mediums are fixed: "taken" and "after" are read only from what Claude Code drew. The eleventh look at
  axGIT found three more forms git accepts that the scan misread (a short name without a tilde, HOME, shell
  syntax in a settings hook); fixed by a change of shape: axGIT accepts only plain forms on a list, and sets
  aside everything else. Each chain stops when a look finds no High and no Medium. The twelfth look at the message
  path found no High again; fixed: every word about the row says what axClaude saw and when. The twelfth look at
  axGIT found three more Highs; on 2026-11-30 you chose to cut and prune: axGIT asks git for its settings, runs none
  of a repository's hooks or programs, shows them in Repository hooks, and hands one to axTerminal only at your
  request; one short question stays before git runs at all. Done (B4l): about 9,000 lines of the scan, the marks and
  the forms removed. axGIT is now parked: no more review rounds; anything found later becomes an item. This week's
  work is axChat on your local model (its design record: `docs/axChat/local-system.md`). The message path's review
  chain ended on 2026-11-30: its fifteenth look found no High and no Medium (four wording Lows are an item). The
  one look at the prune found five Highs, regressions of its deny-list: axGIT now opens a repository only when it
  knows every setting it holds (B4m), and a last small round (B4n) closes four conditional cases.
- **The night of 2026-11-30 to 12-01**: axChat is built and pushed through batch C4 with every second look's fixes:
  a conversation with your local llama.cpp server, the server started by axChat with only the safe options and its
  libraries approved, a watchdog, kept conversations (off until you turn them on, encrypted, named by date), and the
  shortening. Both axChat review chains ended with a clean last look; their Lows are items. Your key rules are
  built for every text field (K1) and in axDown (K2, with its fixes K2b): Ctrl and Alt with the arrows and Page,
  Alt+Enter, the no-wrap scroll. Still to do before the release: the lists (K3) and axJSON (K4), then the release
  preparation. Decisions waiting for you: the entries below marked as yours to turn back.
- **Your decision of 2026-12-01 (before work)**: axClaude on the stream alone, the screen source deleted for 6.0.0;
  sign-in through Claude Code's own documented sign-in command, run by axClaude, which says only whether it succeeded.
  Stage A item 4 of `road-to-6.md`: an inventory, then the stream given sign-in, the Microsoft Store copy and AI
  help's conversation, then the screen source, its parser, tests and recordings removed. Until it is done, no work goes
  into the screen parsers, and a new Claude Code version is verified on the stream alone.
- **Claude Code in axChat, the design** (`docs/axChat/claude-code-source.md`, 2026-12-01): the inventory found sign-in
  documented as `claude auth login`, with `claude auth status` saying by its exit code whether you are signed in. My
  decisions, section 2, yours to turn back: the AI tools kept on for a Claude Code connection as
  today, the default for every connection left for your sitting with Fable; the offered command retired (over the stream it never ran); a login code pasted by hand not
  taken in 6.0.0 (the notice says to sign in from a terminal then); Claude Code's own session files said plainly, since
  axChat cannot change them; the raw recording kept as a Developer item. Open, section 3: the Microsoft Store copy needs
  a measurement, or 6.0.0 says Claude Code is not there yet; with the screen gone there is no way back if a Claude Code
  version breaks the stream; your own use of the stream and its NVDA hearing are owed before the release.
- **Your second answer of 2026-12-01**: Claude Code becomes a source inside axChat in 6.0.0, and axClaude retires in
  the same release (my recommendation was after 6.0.0, designed first; you chose now). My decisions, yours to turn
  back: each conversation is bound to one source and the window names it (title and status); nothing of one source's
  conversation reaches another; axChat stays never read by AI help and the AI tools, whatever the source (so a Claude
  Code conversation is no longer readable by them, as axClaude's is today); Claude Code's permissions, questions and
  tools keep their AI cautions; the design is written before any build. The work comes after axChat's https batch and
  is the largest of the release.
- **Your answers of 2026-12-01 morning**: the firewall rule is offered, not required (axChat shows the command and
  says what is not covered without it); https to every server, this computer included, with Windows' verification or
  a fingerprint pinned after one question; axChat makes and pins a certificate for the server it starts. That settles
  the `.local` and internal-https questions. Built as axChat batch C5, before 6.0.0.
- **Fable and Opus**: on 2026-11-28 you said Fable's credits were nearly spent. Every remaining fix batch has
  its written brief with the decisions in it, and the state, the order and the process are in
  `C:\Temp\axkit-tools\HANDOFF.md`, so that Opus can run them; the design work on branches (the graph's
  steps, axChat, the launcher) waits for Fable.
- **Then**: questions as lists; the shortenings with their keys; 6.0.0 prepared and not published; then, on branches,
  the workflow graph's remaining steps, axChat, axAutomate's macro launcher.

## What you decided before leaving (2026-11-27)

- Every question is a list like Claude's questions in axClaude: any key reads it, the arrows choose, it starts on the
  confirming option and Enter takes it, Escape declines, one option opens the full text. No exception for an AI's
  request: root rule 11 and AX-11.12 change with it.
- Escape keeps deselecting in a list.
- The gap in the AI tools' seal (an older sealed copy put back) is closed now.
- 6.0.0 is prepared and not published. NVDA passes at any time. llama.cpp's server and a small model installed
  outside the repository. All the shortenings built, their proposed keys included.
- After the release is ready: the workflow graph, then axChat, then the macro launcher.

## What I decided, for you to turn back

Each is one line to undo unless it says otherwise.

- **axTemplate's launcher does not put a private clipboard copy back.** After a template is put in, a password copied
  in axPass is not returned to the clipboard (ordinary text is). Giving it back would keep it past the 30 seconds
  axPass promises. The cost: you copy the password again. (axTemplate TP-D6.)
- **A damaged `bundle.json` gives no update check for that run**, where it gave one. A network contact you turned off
  must not come back by a damaged file.
- **Your lists move from `Documents\Tasks` whole or not at all** on an update: a file held by another program now
  keeps the whole folder where it was until the next start.
- **The AI tools' log names what happened**: "done: ran", "asked the user", "not run", "not known", with the
  command's real name.
- **axClaude over the stream no longer keeps a tool's whole output** in memory, only the three lines shown and the
  count; a key to read all of it would need it kept again (stream-mode.md SM-4.11).
- **A permission answer's label ends ", and more"** when the command is longer than the label ("1. Yes, Bash command
  git status, and more"). A lone file path never gets it; on the screen nearly every Bash question does, since
  Claude Code prints its description as a further row.
- **Every question holds its own keys for one second.** A question, list or field in the message field's place
  takes no Enter, Escape or Space for a second after it appears, also when it follows your own answer (a doubled
  Enter approved the next file unheard). The builder first made each list wait three seconds after your last
  answer; I turned that back, as `/config` would have felt dead. A key kept held down never answers, in any
  window. `AxKit.Core/KeyHold` has no way to end a hold early, and a test holds that.
- **The second counts again whenever the focus arrives on a question or notice that came by itself**: when the
  window moves it there, when a notice closes over it, when you come back from another program or a menu, and
  when you press F6 into it yourself. Escape, Shift+Enter, Shift+Escape, a button's letter and a click wait too.
  After a question closes, the message field's Enter waits its second as well.
- **Ctrl+P is refused while Claude asks anything**, so a plan is approved from its list only; the Send key
  commands likewise. Interrupt is the exception: its Escape is a no, never a yes.
- **A message or a long answer still being typed to Claude Code when a question appears is stopped**, and the
  message comes back into the field with "Not sent".
- **", and more" stands exactly when the label does not show the whole command**; a command shown whole has none,
  even with `|` or `>` in it, and a file is named whole.
- **A key the hold swallows makes the edge sound** (the kind "refused", which had that sound already). Yours to
  hear: one line in `ControlArea` and `OverlayPanel` (`AnswerKeys.HeldBack`) takes it out.
- **An answer typed into the message field before its question was said is not sent.** "Not sent: Claude asks
  something, and its question opens in a moment"; the text stays, and Enter sends it once the question was said.
- **After your own Ctrl+I, "Question closed" is not said**, and a question within three seconds of it comes
  without the chime.
- **An offered command with characters that cannot be seen is shown with their codes, not refused**: emoji use
  such characters too.
- **Every notice holds its keys for a second, unless your own key or command opened it at once.** A confirmation
  you open yourself (Clear history, Delete, End process) takes Enter at once; the same one opened by an AI
  tool's command holds. Some that follow your command still hold: those shown after a wait (axFile's Delete,
  which first asks the drive about its Recycle Bin; axMCP's call results; axProcess's details), the closing
  questions, the consent notice and axPass's unlock. To turn back: hold your own confirmations too.
- **A message's Enter goes only when Claude Code shows the message on its prompt row** and asks nothing: axClaude
  looks every tenth of a second for up to 3 seconds, then says "Not sent yet". An offered command's `!` row is
  not in any recording yet: checked live before the release.
- **A notice holds unless the key that opened it cannot answer one.** Only a Ctrl or Alt key (not Ctrl+Enter, not
  Alt with a letter) or a function key opens a notice that answers at once. Everything opened from a menu, by Enter
  on a line, by Delete, help texts and About included, waits its second. So the list an explanation closes back to
  holds again too, where B2d had it answer at once. To turn back: `AnswerKeys.CannotAnswer`.
- **"Not sent yet" gives the message back**: it leaves the conversation and returns to the field, with any message
  queued behind it, joined by a blank line, so the next Enter sends them as one. If you were typing something else,
  the message goes into the conversation line instead and the field is left alone. A second message waits until
  the first is on Claude Code's row. Every message given back is the new kind `NotSent`, with no sound yet (the
  "Claude asked" case had the refused sound before).
- **Enter in the empty message field says "Nothing to send"** unless Claude Code's row shows a draft of yours.
- **A notice that comes by itself over a question you have not answered answers it no** and begins "Replaces:"
  with its title, rather than waiting behind it. Progress and plain information notices are left alone.
- **A combining mark on anything but a letter is written out as its code**, in every text; a keycap emoji stays an
  emoji outside commands.
- **A message is in flight until Claude Code has taken it**: typed only onto a bare prompt row, its Enter once the
  row shows it, the Enter pressed once more after 1.5 seconds (three times over 4.5 seconds before), and the next
  message waits until the row is bare again or Claude asks. Each step waits 3 seconds at most; then the message and
  everything behind it come back. Meanwhile Choose the model and an offered command say "Not sent: Claude is busy".
  The row is emptied only while it holds exactly the text given back. To turn back: `QueuedWrite` and
  `AxKit.Core/Pty/WriteQueue`.
- **Nothing you send is lost**: a message that cannot go back into the field is written in the conversation on
  every path, a stop and a restart included. On a stop, a message put back into an empty field is not said (the
  stop says its own); an item weighs whether it should be.
- **Typing y, n or a number into a question axClaude cannot read no longer goes to Claude Code**: the field says it
  cannot read the question; the Send key menu and Interrupt remain.
- **An AI tool's run fills only the notice its own click showed**, not one a command opens a moment later.
- **A question after a Windows dialog holds**: the key that opened Save as or a program picker no longer counts as
  your opening of the question after it.
- **A message comes back only on evidence that Claude Code did not take it**: at the 3 seconds, only while the
  prompt row still shows it. A row that is not drawn, or shows other text, counts as taken (B2f gave such a message
  back, and Enter then sent it twice after /clear). So a message whose Enter Claude Code dropped while its row was
  not drawn is not given back by itself; the next message then waits and comes back with "holds other text". When
  Claude asks before taking it, the last frame before the question decides, and the words come after the question,
  without cutting it off. Every reading is one whole frame's. To turn back: `MessageFlight`, `QueuedWrite.Taken`.
- **An offered command with any character written out as a code is refused**, no-break and other unusual spaces
  included, and the AI tool is told nothing ran. To turn back: `DisplayText.HidesInCommand` in `McpOffer.Refusal`.
- **After /clear, Claude Code's prompt row keeps its `$`** for axClaude (`Screen.DetachRows`), found by replaying
  the /clear recording: the first message after /clear would have come back "Not sent yet". Owed a live check.
- **"Nothing you send is lost" now says "while the window stays open"**, and closing the window with a message on
  its way, or one given back in the field, asks first.
- **Once a message's Enter has gone, axClaude never gives it back** (B2h, replacing "comes back only on evidence" above):
  the eighth look found /permissions and /tasks given back after their screen took the command, so a second Enter
  would run them twice. Evidence on the row cannot be read reliably, so the rule is now structural. A draft still
  on Claude Code's row three seconds after the Enter is said once, without cutting in, with Claude Code's own
  remark; Enter in the empty field sends it, the Send key menu clears it, and the conversation notes it was not
  taken yet. A question after the Enter is simply shown. Stops, the interrupt and failures give back only messages
  whose Enter had not gone. Two-line messages get the second Enter again (line ends and tabs are no hidden
  characters). To turn back: `QueuedWrite.Taken`, `MessageFlight`, the window's `FlightEnded` and `SayDraftLeft`.
- **Every end of a message's flight goes through one decision** (B2i, `FlightEnded`): taken, left on the row,
  asked, stopped. An interrupt with the draft still on the row says it and never clears it (the next message then
  comes back with "holds other text"; an interrupt within a tenth of a second of the Enter can count as this). A stop
  or restart writes the message out: "Claude stopped before axClaude saw Claude Code take a message whose Enter had
  gone, so it may not have taken it: ...", for every message in flight, even when the row looked bare. After a
  question, the first frame that asks nothing and draws the row decides: a bare row is taken, a draft is said. A
  line an AI offered is said caution first. The reason an AI gives for an offered command is written out
  character by character where a character is hidden (MC-9.3 no longer keeps an emoji whole there). To turn back:
  `MessageFlight.CutShort`, `StoppedLine`, `AfterAsked`, the window's `FlightEnded`.
- **The words about a message never claim more than the frames showed** (B2j). An interrupt decides only from a
  whole frame drawn after the Enter (the window ends one itself after a tenth of a second of quiet); a message on
  the row after an interrupt is "shown after the interrupt" ("Claude Code may have kept it or put it back"), never
  "not taken". A slash command whose screen is drawn after its Enter counts as taken, also one outside the table;
  /exit and /quit count as taken at their Enter. When Claude Code ends by itself, its final frame decides, and what
  is left on the row is written out. Closing with an undecided message says it "may be lost". Every word about a
  message is in `MessageFlight`. To turn back: `MessageFlight.Decide`, `ClaudeCodeTexts.EndCommands`.
- **A live window script never starts without `--live`, also when named by its file** (11f6091c): a builder agent
  named two axClaude scripts that need a signed-in Claude Code and they started it, with Haiku, on your account (no
  /status, /usage or /cost; their record entries were put back). The tool now refuses such a script.
- **"Taken" and "after" are read only from output** (B2k): a frame counts as after the Enter or an interrupt only
  when it holds output written after it. /exit flies like any message. Only a command's own screen means it was
  taken (`ClaudeCodeTexts.CommandScreens`: /permissions "Tabs: Permissions", /tasks "Background", /model "Select
  model"; any other command ends asked and is decided by the next frame that asks nothing). Ctrl+C from Send key:
  "Claude's prompt row shows your message. Your Ctrl+C clears it." While an end is undecided, an Enter in the empty
  field waits up to 3 seconds and is then said as not sent. Owed a live check: what Claude Code draws after
  Escape and after Ctrl+C on a draft; if nothing, interrupts stay undecided. To turn back: `MessageFlight`,
  `ClaudeCodeTexts.CommandScreens`.
- **Every word about the row says what axClaude saw and when** (B2l, the twelfth look found no High): one table of
  sentences in `MessageFlight` ("Claude's prompt row last showed your message when axClaude looked after your
  Enter", "... before the interrupt", "... before your Ctrl+C, which clears the row"), and a class test that no word
  names what Claude Code did. With nothing drawn within 3 seconds of an interrupt, the last frame decides. Findings
  that rest only on the order of output and a key across the pseudo console, with the words true and no safety rule
  broken, now count as Low. To turn back: `MessageFlight`'s words table. B2m (the thirteenth look: no High, one Medium) made the given-back
  words count what came back and took "clears" out of the Ctrl+C sentence; "the Send key menu can clear it" became
  "can empty the row", since the class test now refuses "clear" as a word for what Claude Code did.
- **One caution for an offered command written out unsent** (`AiCaution.LineNotSent`), with all of rule 11's
  parts and the care for commands.
- **A command to approve writes out every hidden joiner and selector, emoji or not**; no-break spaces in
  Claude's own lines stay as they are (it writes them after its bullets).
- **A day and month typed without a year is the next such day**, today included; 29 February is the next leap year's.
- **A save that would turn a character into a question mark asks "Save as UTF-8?"**, and Enter saves as UTF-8.
  The other way would be to refuse the save; this one keeps your text whole and says in the status bar what it did.
- **An item titled "list", or with a title that starts with a full stop, gets a file name with an underscore
  before it** (`_list.json`, `_.NET upgrade.json`). The title you read is unchanged.
- **Undo in axFile refuses when what it would remove has changed** since the operation made it, by size and time.
  It also refuses a copied folder into which Windows itself wrote a file (`desktop.ini`) afterwards.
- **A network drive with a Recycle Bin of its own (a redirected folder) is treated as having none**: the question
  says "for good" although Windows would have kept it. Windows gives no sure answer for such a drive.
- **A sound file of your own over 64 MB is not read.**
- **axPass asks before the first Delete in a group after each unlock.** KeePassXC's tool does not say which group
  is its Recycle Bin, and a group can merely be named so; axPass knows the bin only by seeing a deleted entry
  arrive in it, and until then cannot promise that an entry is kept. Remembering the seen bin per database would
  cut that to once in a database's life, at the price of trusting a memory. To turn back: `PassBin.Fate`.
- **axChat's first batch (C1)**: `AxKit.exe chat`, an access layer in the Ai group, "for language model servers",
  on Ctrl+Shift+F6. Plain http is refused for any address but this computer and the local network, with or without a
  key (the spec allowed it without one). A local server is reached without a proxy and no redirect is followed. A key
  is kept (DPAPI) only after the server accepted it, and forgotten when refused. llama.cpp's model ids (file paths)
  are spoken as the file name without `.gguf`. The connection form opens at every start with the last connection;
  only the last is kept until C2. Enter in the field sends, as does Ctrl+Enter; Enter on a conversation line quotes it
  as `> `. Replies reuse axClaude's Responding and Done sounds. The Markdown rules moved to `AxKit.Core/MarkdownPlain`,
  shared with axClaude unchanged. Root CLAUDE.md rule 8 names axChat as the third place; a GitHub app moved to
  plan.md to keep the notes under their limit. To turn back: `AddressRule`, `ChatKeys`, `AxChatKeys`.
- **A decision for you: the operating system's boundary for llama.cpp's server.** The second look at C3 showed what
  a watchdog that watches from outside can never see: a process the server starts through Windows outside its job, a
  connection that opens and closes between two checks (8 of 8 short connections and 6 of 6 datagrams went unseen),
  and a name looked up through Windows' DNS service. Only the operating system covers those. C3b fixes everything code
  can fix and makes the words say exactly what is checked. **My recommendation:** axChat refuses to start the server
  until a Windows Firewall rule blocks that program from all outbound traffic; it shows you the exact command to run
  once as administrator (`New-NetFirewallRule` for the approved path, outbound, block), and checks the rule before
  every start. The alternative, a sandbox (an AppContainer without network rights), also blocks the loopback the
  server needs unless an administrator exempts it, so it is harder. Until you choose, the guide says plainly what is
  not covered.
- **The last batch before the audit (T1b), one decision to look at first**: axAutomate's window now plays a workflow of
  yours without the real Claude Code unless the workflow's `# Needs:` line says it is live (the run-time guard that keeps
  test scripts from starting Claude Code reaches axAutomate's own runs too). If you start Claude Code from your own
  workflows, say so and I will limit the guard to the test runner. Other decisions you can turn back: a window that
  cannot save its settings says so once per run; a lazy "2." in a quote takes a heading. Its second look is owed (the
  maintainer's wind-down of 2026-12-02), listed in the handoff for Fable.
- **axChat's specification for the Claude Code connection (CH-11, written, not built)**: what the connection takes
  from axClaude, changes and drops, each by number; your decisions CC-D1 to CC-D6 as requirements; the steps you take
  (a day's start in three steps, a new folder in four). Open for you, CH-11.O1 to O9, each with my proposal: O2 a key
  for Choose folder (Ctrl+O, as axFile and axGIT open a folder); O3 where axClaude's built rules and axChat's differ in
  one window (the reply's label, Speak replies, Export or Save as text, the title), each chosen by your ear at M2;
  O4 drop axClaude's screen-only check items, keep the model and the effort; O5 a hold when two windows open one
  folder's session; the rest are small. Nothing waits on them before M2.
- **Settings kept across windows, and the tools that catch snags (T1)**: decisions you can turn back: a task's line refuses a
  heading rather than taking the marks after its box; axKit's own settings, AI help's and the report sender's keep loading
  right before a change saved at once (on the check's list with that reason); the trusted folders change only through one
  step that reads the file's list inside the save; a window script's bare expectation no longer matches a line read before
  the last key, as a whole-line, case-sensitive rule; graph-check needs -Write for a goal renamed or removed on purpose;
  run-scripts checks the command inventory by default and exits 3 when it is stale.
- **The fixes after G0 and the last looks (K3h, C5c, G0b)**: your yes to a folder's trust is remembered per folder
  (your decision CC-D5), with Session, Forget this folder's trust; decisions you can turn back: the forget command sits in
  Session beside Show current folder in, with no key; the trusted-folder list has no cap; a settings file with trusted
  folders but no seal trusts none; a typed /login opens the sign-in notice every time; a heading command on a quoted line
  writes after "> " rather than refusing; Alt+Left moves the following lines back by the parent's marker width so they
  stay lined up with the words; the say-all NVDA script is marked live (it starts the real Claude Code).
- **G0: the stream is axClaude's default, for your own use now**: every new axClaude window runs Claude Code over its
  stream; Options, "Feed axClaude from the screen (the way back)" switches the next window to the screen. Please use the
  stream for your real work and tell me what is missing: that is the gate before the move into axChat. Decisions you can
  turn back: the switch is a lone check item directly in Options (the bundle's menus are otherwise submenus); an older
  settings file that says "screen" becomes the stream, since it cannot tell your choice from the old default; the Store
  copy and axHelp's conversation keep the screen until their batches.
- **The second fixes of axDown's move check and axChat's https (K3g, C5b)**: decisions you can turn back: a refused move
  across an underlined heading names the remedy as "written with number signs it would not"; a line passes an underlined
  heading with the blank line above it only where passing it alone would be refused; forgetting a trusted certificate
  forgets it for every connection to that server; kept connections to one server that trust different certificates keep
  none, and the next connection asks; a pin from a settings file that was never sealed is refused as "changed outside
  axKit"; a leftover key folder is swept after 10 minutes or when its process has ended.
- **axChat speaks https alone (C5)**: decisions you can turn back: the certificate's fingerprint is read in full, 16
  groups of four; a pinned certificate is the only one accepted, even one Windows would verify; the settings seal covers
  the pins (the approved program's files are not sealed yet); the firewall command leaves 127.0.0.1 and ::1 out of the
  block until you measure, as administrator, whether Windows applies an outbound rule to loopback traffic (my account
  here is not an administrator); the command is offered in Session and F7, not in the approval notice; two windows
  starting a server at the same moment could sweep each other's key folder (rare; an item). Script 03 was the script's
  fault, not the window's: it now passes ten times in a row.
- **axJSON's fixes (K4b)**: decisions you can turn back: Ctrl+arrow jumps from a nested container's bracket line go
  among its siblings; moves and jumps in axJSON, axDown and axPreview act at the caret, not the selection's start; a
  move that changes no characters (two identical values) still moves the caret, with no undo step.
- **axDown's moves checked after the fact (K3f)**: decisions you can turn back: a move that would change what the text
  means is refused (nothing moves, the edge sound and why), rather than made; a line moved into a code block becomes
  code (a line move's own lines are exempt, a section's or a list move's are not); the refusal names a line by its
  number ("Line 4 would read as a heading"); a level command on an underlined title rewrites it with number signs; the
  new check against regex leftovers flags any line of a Markdown file that starts with a dollar sign and a digit.
- **axJSON's moves and jumps (K4)**: decisions you can turn back: in .json and .jsonc files Ctrl+Up and Ctrl+Down go by
  value, not by line (NVDA may also read the landing line: your ear decides, it is owed); other files in axJSON keep the
  line keys; an array item is named by its value in the sentences, a member by its name; Up, Down and Page leave
  comments where they stand, Into and Out refuse beside a comment; Into drops the target's trailing comma; on a blank
  line or a brace the Alt keys move the whole object around it; Add a member moved from M to A in the Actions menu.
- **axDown's CommonMark fixes (K3e)**: decisions you can turn back: when Alt+Right renumbers "10." to "1.", a space goes
  after the 1 so the words stay with the lines under them (with five or more blanks it moves them one column less);
  Alt+Left numbers the next numbered item it takes under the moved one 1, as Alt+Right does; an empty item moved under
  a paragraph line may read as text until words are typed (not refused, so typing "- " and Alt+Right still works); the
  heading sound plays on an underlined heading's words, not its underline; only a dash, a star, a plus or "1." with
  words starts a list inside a paragraph ("1986." at a wrapped line's start stays text).
- **axDown on one reading of CommonMark (K3d)**: the list moves and the outline now share one reading of Markdown's
  columns, which ends the run of tab and fence cases the second looks kept finding. Decisions you can turn back: a tab
  after a list dash is written as spaces when the item moves; a first-level line indented a full tab or four spaces
  after a blank line is code (CommonMark), so "TAB- a" at the first level is no item; a dash four or more columns past
  an item's words inside its paragraph is text, not a nested item; a heading after a lazy continuation line counts
  inside the item when it reaches the item's words (the earlier exception reversed); a closing fence must match its
  opening character and length; the reading leaves out block quotes and setext headings.
- **The lists' second fixes (K3c)**: decisions you can turn back: from a row that cannot move, a Ctrl+Page key whose
  edge lies the other way gives the edge sound; three backticks followed by another backtick on the line are inline
  code, not a fence (CommonMark's rule); in axDown a tab that runs into the code stays a tab when the item moves by four
  columns, and becomes spaces after other moves (the code looks the same, the bytes differ).
- **The lists' fixes (K3b)**: decisions you can turn back: in axDown, on a code line under a moved item, the one tab
  that crosses the column where the code starts becomes spaces (CommonMark reads it so; every character of the code
  is kept); the words "This file could not be read; it cannot be moved" (axTask) and "This row cannot be moved"
  (others); Ctrl+Page Down stops at the last item before an unreadable row; the hotkey windows also stay silent while
  a notice shows.
- **Every list's moves (K3)**: decisions you can turn back: the freed keys, axMedia Ctrl+U and Ctrl+Shift+U for faster
  and slower, axJSON Ctrl+P (choose a value), Ctrl+D and Ctrl+Shift+D (next and previous value), Ctrl+M (add a
  member); an item never moves past a heading, and rows before the first heading stay first; axMedia's queue can be
  reordered (in the order added) and axFile's Favorites too, both without Ctrl+Z (axTask's moves have it); where a list
  has no named sort, the refusal says "keeps the order it is given"; the moves count as change commands, so the AI
  tools may run them like any other change; after every key that moves a list's selection, the row is said again at
  the first idle moment (NVDA drops the duplicate; your ear checks it), and the hotkey windows and the palette say
  their row at that moment rather than per key; axAutomate's steps cannot be moved yet. The NVDA capture add-on is
  0.2.0 (it logs each focus NVDA takes): it is reinstalled before the next NVDA pass.
- **axDown's fixes (K2b)**: a deepened numbered item that becomes the first under its new parent is numbered 1 (my
  decision, against the spec's "not renumbered", so that it renders as a nested list); the heading meaning of
  Ctrl+Shift+Up/Down and Ctrl+Page only in Markdown files (by extension: .md, .markdown; a new axDown document counts
  as Markdown; axPreview's Word and other converted documents keep the paragraph keys); an indented # line under a list
  item is the item's text, not a heading.
- **axDown's moves and jumps (K2)**: decisions you can turn back: Alt+Page keeps a line under its own heading, never
  moving it into a deeper section; every section move or jump uses the innermost section the caret is in; moving a
  list item takes the lines under it along, rewritten indentation becomes spaces, and ordered lists are not renumbered;
  Ctrl+Shift+Up and Down are second keys of the heading commands (Ctrl+H); notices keep the paragraph meaning of
  Ctrl+Shift+Up and Down. The no-wrap scroll now takes Windows' own step (it was a pixel off with Segoe UI).
- **The text-field keys (K1)**, your rules built in the shared text box: a logical line and a paragraph defined once
  (`AxKit.Core/TextUnits`: a paragraph is a run of lines with text up to a blank line; a blank line belongs to none;
  with no blank line between two lines, each is its own paragraph). Ctrl+Up goes to the start of the current line
  first, then the line before (as Word does). Alt+Enter on a blank line, or where a blank line is ready after the
  paragraph, goes there instead of adding another. Decisions you can turn back: axTask's Move up and down moved to
  Alt+Up and Alt+Down, and to the top or bottom to Alt+Page Up and Down (the section keys took Ctrl+Shift+Up and Down);
  axTerminal keeps Ctrl+Up and Down for its command history (a command is that field's unit); in forms Ctrl+Up and
  Down still move between fields; axFile keeps Alt+Enter as Properties in its lists. Owed by ear: axTerminal's screen
  view with word wrap off, whose rows change every frame.
- **axChat's kept conversations and the launcher, fixed after their looks** (C4b): a kept file holds a keyed hash of
  the server it was held with (no address, host or connection name); opening it on another server asks first, the
  list starting on "Keep it here unsent" (against the bundle's rule that a question starts on the confirming answer,
  since sending the conversation elsewhere cannot be undone); the server axChat starts counts as one server whatever
  its port. The system prompt is encrypted. One window per kept file. The server gets PATH of Windows' own folders
  only and prefers System32 for system libraries: a GPU build that relied on your PATH (a CUDA runtime) now says a
  library was not found until those libraries are copied into its folder, where they join the approval.
- **axChat keeps conversations only when you turn it on** (C4): encrypted for your account (DPAPI), named by date,
  time and a number, never by a word of the conversation (against the spec's old wording), kept a month at first
  (counted from the last write). An opened conversation goes on with the connection in use. Ctrl+N asks no question
  while the conversation is kept. A too-long conversation is offered shortened, leaving a quarter of the model's
  context for the reply. Setting a system prompt takes six actions, over the four of G7; a Session command of its own
  would shorten it.
- **axChat watches the server it starts** (C3, with the second look at C2 folded in): the watchdog reads Windows'
  socket tables every 2 seconds and stops the server and its job at any listener off 127.0.0.1 or ::1, any connection
  off the loopback, a foreign program connected to a model process or listening on its port, or tables Windows does
  not give. The key is new at each start, kept in memory, handed as `LLAMA_API_KEY` (a change to the design record's
  section 4: no key file any more), and the model processes now refuse callers without it (they took any local caller
  before, and their prompt cache could give a conversation back). The server runs in its program's own folder (a DLL
  planted in the model folder loaded before) with an allow-list environment. Choosing the program approves its
  SHA-256; a changed file is asked about. `docs/axChat/data-flow.md` is generated from `data-flow.json` and
  `DataFlowTests` hold the code to it. Decisions you can turn back: even 127.0.0.2 is a violation; no socket tables
  stops the server; a plain start asks before starting the server, a start by name does not. Not covered yet: the
  libraries beside llama-server.exe are not hashed; a connection opened and closed between two checks is not seen;
  the firewall rule waits for S1.
- **axChat starts your llama.cpp server and manages its models** (C2): exactly the options of
  `docs/axChat/local-system.md` section 4, checked against the server's own `--help` before each start, a clean
  environment, a DPAPI key file removed once the server answers; Session, Models (list, load, unload); connections
  kept by name. Decisions you can turn back: a start with no argument opens the last connection without the form (and
  starts the server if that was the one axChat starts); one model loaded at a time (`--models-max 1`); choosing a model
  makes it the one loaded at the next start; Remove removes at once; the router's sleeping state is said "idle".
  Found for the watchdog batch: the model processes the server starts listen on 127.0.0.1 without the key.
- **axChat keeps everything in its window** (C1b, after its second look found replies entering the record of recent
  actions, from where a report, AI help or an AI tool could carry them off): axChat joins axPass and axClip on the
  never-read list (`McpTools.NeverReadApps`, one table), AI help refuses in it, and F4 says the conversation is not in
  the report. **Two network questions for you (L7, not changed):** (a) a `.local` name is taken as this network by its
  name alone, so plain http with no proxy goes to it; if a network's DNS gave it an internet address, the
  conversation would cross the internet unencrypted. My recommendation: take `.local` only over https, or resolve it
  and check the address. (b) An https server on your work network named by a DNS name (`https://llm.corp.example`) is
  reached through the system proxy, which sees the host name, and a proxy that inspects TLS would see the
  conversation. My recommendation: resolve the name and treat a private address as local (no proxy).
- **axGIT pruned to the simplest form** (B4l, your decisions of 2026-11-30; this entry replaces every axGIT trust
  entry below it, which stay as history). One short question before git runs in a repository the first time, kept
  by the path and the `.git` entry's identity (asked at every opening on a share or a FAT drive). Before each
  command axGIT asks git for its settings (`config --list --show-scope`), and every git process runs with no hook
  (the user's own global hooks included) and with every program setting of the repository's scopes set to nothing
  (47 keys, a fixture), your own global values given back. A changing command says once per name what it did not
  run. Repository hooks (Ctrl+K) shows them, Save keeps them under Documents\axKit\axGIT, Open in axTerminal (Ctrl+T)
  types one there unsent (`git hook run <event>`, or `sh.exe -c <value>` for a program). git is kept out of
  submodules (a submodule's own changes are not shown; stage it in axTerminal), since `git add` and a switch ran a
  submodule's own filter. To turn back: `GitTrust.Overrides`, `GitTrust.ProgramKeys`, `RepositoryHooks`.
- **axGIT opens a repository only when it knows every setting it holds** (B4m, after the one look at the prune found
  five Highs, four of them regressions of its deny-list): `GitTrust.Known`, 63 entries each with its reason (what
  init, clone, a partial clone, branches, remotes, submodules, worktrees and `git lfs install --local` write; settings
  every run overrides, such as `core.hookspath`). Anything else keeps the repository closed, named, and shown in
  Repository hooks. Git LFS's filter is allowed with its exact values. Common settings not on the list stop a
  repository: `commit.gpgsign`, `user.signingkey`, `http.sslVerify`, `core.editor`, a local `credential.helper`;
  each addition is your decision. Your axkit and axkit-management repositories hold only listed settings (checked by
  name, 2026-11-30). The reset table of the prune is gone. To turn back: `GitTrust.Known`.
- **The last small axGIT round** (B4n): `GIT_CONFIG` is cleared from git's environment; a repository on another
  computer is not opened (a share's files could change between axGIT's check and git's command); git older than
  2.44 runs nothing; `core.symlinks` is known only as `false`; fetch and pull from a folder remote are refused (a
  folder can lead git to a share). Dropped from the list: `hook.*` and `user.name`, `user.email`, so a repository
  with its own identity is not opened (yours have none). For you to decide: whether every run carries
  `-c core.symlinks=false` (it would change how links check out in your own work trees). Fetch and pull with a
  server are now owed a hearing by ear (script 04 lost its folder remote). To turn back: `GitTrust.Known`,
  `GitReach.FetchRefused`, `GitRunner.Oldest`.
- **axGIT passes over only settings it knows to be harmless** (`GitTrust.Inert`, 44 names, each with its reason).
  A list of the settings that run a program can never be complete, as the second look showed four times. So any
  other setting of a repository's own is named in the notice until you trust the repository: likely once each in
  repositories of yours with `commit.gpgsign`, `user.signingkey`, an alias, an `http.` or `url.` setting. A trust
  you gave earlier is asked again once where such a setting exists. A harmless name is added to the table with
  its one-line reason.
- **axGIT checks again before every refresh** (four git runs at once, about 0.15 seconds here), so a hook that
  appears while the window is open is asked about; with hundreds of submodules that is seconds per command.
- **Git's automatic maintenance never runs through axGIT.**
- **Fetch, Pull and Push run only when git can name the server**: on a branch whose remote is written as an
  address (as `gh pr checkout` of a fork's pull request writes it), with a group of remotes, and for a push
  without a branch, nothing runs and the notice says "Fetch not started" with the reason. Item written for the
  address case.
- **A trust names the git folder itself** (its volume and 128-bit file ID, `FileIdInfo`, which also holds on ReFS
  and a Dev Drive): a repository made again in a trusted folder, a re-clone included, is asked about as a new one.
  Where the drive gives no lasting identity (anything but NTFS and ReFS: FAT32, exFAT, a share that names no file
  system), no trust is kept between openings; the notice says so. To turn back: `FolderIdentity.IsLasting`.
- **A trust covers the content behind every risk**: alternates and old remotes files by their hash, links by their
  target, settings by their value with its case (only the section and variable names are case-blind, as in git).
  Three kinds are not marked by content, each because axGIT did not read the thing (above all the index, which
  changes with every stage). A risk of no known kind refuses the repository. So every repository you trusted is
  asked about once more after the update.
- **What axGIT cannot hash is never trusted silently** (B4h): a hook that is a link, unreadable, in a hooks folder
  axGIT does not read, or only in the cloud is named "set aside", and while one is, every changing command runs with
  none of the repository's hooks (not only that one). Any other file the mark relies on that cannot be hashed, a
  settings file that is a link, a submodule whose settings cannot be read, a folder whose identity cannot be read,
  and a cloud-only file in the repository's own folder refuse the opening. The trust names every git folder read
  (common, modules) by identity, read again at the scan's end; a share never keeps a trust between openings. So
  every trust is asked once more. To turn back: `TrustScan.SetAside`, `Reading.Hashed`, `FolderIdentity.IsLasting`.
- **No read runs a hook, also one you trusted** (B4i): every git process of a session starts in one place
  (`GitSession.GitAsync`); reads get the empty hooks folder and status runs with `--no-optional-locks`, so a trusted
  `post-index-change` no longer fires when axGIT shows the lists. A hooks folder that cannot be listed is set aside;
  any other git subfolder that cannot be listed refuses the opening. Each of git's 28 hook names (githooks of git
  2.53, a fixture, renewed by hand; a newer git's names are warned about) is read by its exact path, `.exe` too.
  An empty `core.hooksPath` sets every hook aside. One non-lasting git folder, a submodule's too, means no trust
  kept between openings. To turn back: `GitTrust.NoHooks`, `GitTrust.HookNames`, `TrustScan.Lasting`.
- **No hook runs unless axGIT read where it comes from** (B4j): an include axGIT does not parse, for any reason,
  sets every hook aside (the repository still opens; refusing could not be got out of from axGIT), and the notice
  says the programs that file may name are not known and may run on any command. Settings hooks (git 2.54 and
  later) are off on every read by `hook.<event>.enabled=false` for all 28 events, taken from git-scm.com's git-hook
  page (2.55 to 2.56.1) and not runnable on this computer's git 2.53, so tested by their arguments. A settings hook
  whose first word is a bare name (`npx lint-staged`, `python x.py`) is set aside, since its program is not hashed.
  To turn back: `Reading.IncludeAside`, `GitTrust.EveryEventOff`, `GitTrust.FoundOnPath`.
- **axGIT accepts only plain forms** (B4k, after eleven looks each found a form the scan misread): a plain value
  holds only letters, digits, `- _ . / : + , @ % ~`, spaces, tabs and closed quotes (`GitTrust.FormOf`, the one
  judge). A path is read only under the names it really has (short names, a trailing dot or space: a place not
  read). `~` is never resolved. A settings hook is hashed only as one plain path. A program setting is set to
  nothing on changing commands when a word names a file of the work tree, or the value holds `$`, a backtick or a
  backslash: so a repository setting written with backslash paths (`C:\...\ssh.exe`) does not run through axGIT;
  write it with slashes, or run that command in a terminal. To turn back: `GitTrust.FormOf`, `FormOfWord`.
- **The trust text says exactly what is read before trust**: "axGIT runs no git in it and reaches no server: it
  reads only the repository's own files, where they lie (a repository on a share is read on the share), and the
  files on this computer its settings name".
- **Every repository is asked about once, whatever the scan finds.** In six rounds the scan missed a form git reads
  (a split index, a mark before HEAD, a submodule's core.worktree, a .git file in an untracked folder) and each miss
  let a repository be trusted without asking. A reading of git's formats in C# is never complete, so the guarantee no
  longer depends on it, as an editor's workspace trust does. A clean repository's notice is titled "This repository
  is not trusted yet" and says "axGIT found nothing of concern in it. It reads the repository's files itself and
  cannot promise that it found everything." Alt+T trusts. Repositories that opened silently before were never stored,
  so each is asked once after the update; trusts you gave stay where their mark matches. axGIT makes no repositories,
  so none is trusted at its making. To turn back: silent trust for a clean scan, which brings every miss back.
- **What trust means is one text** (`GitTrust.TrustLimit`), in the notice, the guide, the specification and the
  privacy and security pages: "Until you trust a repository, axGIT runs no git in it and reaches nothing. Once you
  trust it, git works in it as git does", running the programs the settings name (those in the work tree set aside
  on changing commands) and reading the places they and the index name, which can be on another computer.
- **The scan reads strictly and names what it cannot read**: an index entry git would refuse, a HEAD or .git file
  not in git's exact form, a path value with blanks at its ends, `C:x` or `~user`, a submodule's core.worktree. A few
  forms git itself reads are refused (a trailing space in a .git file); a `subst` drive or an 8.3 short name could
  refuse a repository wrongly. Git 2.54's hooks written as settings are set aside one by one, not with
  `hook.<event>.enabled=false`, which would also silence the hooks folder.
- **The trust step in axGIT's scripts 01 and 06 is a "# Check:" section**, not a goal step: goal counts grow only at
  your word (`tools/graph-check.ps1 -Write`).
- **Before you trust a repository, axGIT runs no git in it at all, and Keep it off closes it.** Overriding
  settings failed in four rounds in a row (a submodule's own settings cleared every override), so the check reads
  the files itself, with git only as the parser of one settings file. Since B4f no repository opens without Trust
  (the entry above). There is no read-only look at an untrusted repository: to
  turn back, a reading mode would need its own review. More repositories now get the notice: a linked worktree,
  a submodule opened by itself, a share in a remote's address.
- **Your trust covers the files as they are**: each hook's content, each file a setting names, and the program
  files outside the repository that its settings name. So after a Git update, a repository whose settings name
  one of Git's own programs is asked about once more. Every trust given before this update is asked once.
- **git is pinned to the repository axGIT read** (`--git-dir`, `--work-tree`, a ceiling, GIT_DIR and its kin removed
  from the environment). A `.git` that is a link, or a .git file or commondir on another computer, is "not opened"
  rather than a risk you could trust. Since `--git-dir` skips git's ownership check, the first trust of a git folder
  asks git once to find the repository itself, so git's own "dubious ownership" refusal still holds.
- **Trust looks again, and every change is checked before it runs**: two checks per change, about 40 ms on an
  ordinary repository, 370 ms with 50 submodules, 1.9 s on the first check of a session (a cache of parsed settings
  files, by content hash, makes the rest fast). To turn back: the check before a change.
- **The limit of trust is said, not guessed**: the notice lists every program setting with its whole command line and
  says "Trust lets the programs these settings name run, and whatever they run in turn, files of the work tree
  included". The notice is longer for it.
- **Paths a repository names are read only on this computer, with no link on the way**; the repository's own files
  are read wherever you opened it (a repository on a share still opens).
- **Only the repositories git enters are checked**: the index's submodules and embedded repositories, found by
  reading the index itself. An untracked or ignored repository inside the folder is not asked about until Stage all
  adds it. The walk of the work tree is gone.
- **Hooks kept in the repository's own files (husky and the like) never run through axGIT**, also when trusted:
  they are set aside on stage, commit, switch, fetch, pull and push. Run such a commit in a terminal.
- **No git command follows a redirect.** A GitHub repository that was renamed then fails to fetch until its
  remote's address is changed to the new name. To turn back: allow a redirect to the same host.
- **Git LFS never reaches its server through axGIT**: LFS files stay pointer files after a switch or pull (run
  `git lfs pull` in a terminal), and a push in a repository whose pre-push hook is Git LFS's is refused, since
  that hook posts to the host `.lfsconfig` names. To turn back: a reminder for the LFS host in place of the refusal.
- **axGIT pushes only to a server**: a push to a folder, a share or the repository itself is refused ("push to it in
  a terminal"), also when trusted, since the check could read another repository than the push entered. Fetch and
  pull from a folder stay. A pull of a branch that follows nothing is refused, and a fetch names its branches.
- **A branch that follows a branch of another name is not pushed**, and a push names exactly `refs/heads/<branch>`.
- **Addresses are read by a strict form**; anything else is "not read" and nothing runs. A sign-in before the host
  (an Azure DevOps address, a token) is accepted in https addresses. A share counts as another computer, `localhost`
  too; a mapped network drive counts as this computer. A repository pointing at files on another computer is not
  opened.
- **A program name in a handed PowerShell command that is one of Windows PowerShell 5.1's aliases or keywords is
  refused** ("write sc.exe"): `sc` ran Set-Content in a real run.
- **A command handed to a PowerShell window is refused when a part holds a double quote, is empty, or has a
  space and ends in a backslash**: Windows PowerShell 5.1 would split or join it, shown by a real run.
- **What a server that ended by itself had started lives until the axMCP window closes.**
- **axGIT's fetch, pull and push no longer go into submodules** (`--no-recurse-submodules`): the reminder before
  a server is contacted could not name the submodules' servers. With `submodule.recurse` set, Pull no longer
  updates them.
- **axGIT does not open a repository whose check for programs of its own fails**, where it opened it as running
  none; and a key pressed while a repository opens says "Working".
- **axMCP's servers end with the window at once** (a Windows job), where they had two seconds; and a command
  written as a relative path is the file in the folder the server starts in.
- **A hand-written mistake in the Templates `list.json` stops axKit from rewriting that file** until it is mended,
  so that nothing you wrote is lost; the window says what does not read.
- **axChat's first endpoint is Claude Code's stream**, the HTTP endpoint second; the reasons and the rest of my
  answers to the brief's questions are in `docs/axChat/spin-out.md` section 7.
- **The stream stays behind its switch in axClaude.** Making it the default waits for your own two hours with it.

## Owed your ear

Kept in `docs/axKit/nvda-test-record.md` and `docs/axKit/owed.md`; here only what is new since you left.

- The kinds without a sound yet: question-read-again, not-with-source.
- The edge sound on a key pressed within a question's first second (new; see the decision above).
- The kind not-sent (a message given back) has no sound; before, "Claude asked" gave the refused sound.
- How a held menu confirmation and a held explanation feel, and the draft notice 3 seconds after Enter (it does not cut in: is it heard?).
- Whether the long given-back sentences are heard whole, "Not sent: Claude is busy", and the longer caution on an unsent offered line; scripts 78 and 80 (a draft said after a question and after an
  interrupt), and whether a caution-first sentence for an AI's line left on the row is heard through to its advice.
- Whether axGIT's trust notice, now heard at every new repository, is too long; by hand, a FAT32 or exFAT stick
  and a repository you trusted before, asked about once more.
- (More as the passes run.)

## What to try first

- (Written when 6.0.0 is prepared.)

## Things only you can do

- The file `approval-passphrase.md` in the folder beside the repositories: if it holds the passphrase that signs
  outside-report approvals, move it somewhere no session can read.
- A stash in this repository from 2026-11-09 ("Edits made in the wrong checkout ... drop when convenient"): yours to
  drop.
- Recordings of Anthropic's own API for axChat need a key that costs money: owed.
- The four outside reports that await your signature.
