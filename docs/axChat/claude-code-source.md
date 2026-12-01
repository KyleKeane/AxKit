# Claude Code as a source of axChat, and the end of the screen source

The design of road-to-6 stage A item 4 (`docs/axKit/road-to-6.md`), written on 2026-12-01 from a read-only inventory of
the code at 56ee865d, before any build. It is checked against `spin-out.md` section 8, the contract already written for
this move. Each step below is built as a batch with its second look (`docs/axKit/working-process.md`).

## 1. The maintainer's decisions (2026-12-01)

- CC-D1 "Abandon the screen mode in favor of fully investing in the stream mode": the screen source of axClaude, its
  parser, tests, recordings and verification are deleted for 6.0.0.
- CC-D2 Sign-in goes through Claude Code's own documented command, run by axKit, which says only whether it succeeded.
- CC-D3 In 6.0.0 Claude Code becomes a source inside axChat, over its stream, and axClaude retires in the same release.

## 2. Decisions taken with them (the assistant's, on the return page for the maintainer to turn back)

- CC-2.1 One source per conversation: a conversation is held with one connection, and the window names the source in
  its title and status. Nothing of one source's conversation reaches another (no context, no summary, no file).
- CC-2.2 axChat stays never read by AI help and the AI tools, whatever the source (`McpTools.NeverReadApps`). The
  relay's pipe (the secret-gated pipe Claude Code's permission questions come back through, served for the child alone)
  is not the AI tools' pipe; the rule and its tests tell the two apart.
- CC-2.3 The AI tools (axKit's MCP server, that lets Claude read other windows) stay as today until the design sitting
  with Fable (CC-3.4): on for a Claude Code connection, as every axClaude window has them since 2026-11-26 (axClaude
  FR-9.7), and none for a local model, whose tool calls are shown and never carried out (CH-6.3).
- CC-2.4 The offered command (`axkit_offer_command`, a command Claude asks the user to run, sent as a `!` line on the
  screen) retires: over the stream it never ran, and inside axChat no AI may reach the window. Its event kind and
  scripts go with it.
- CC-2.5 Claude Code keeps every session in its own plain files under the user's profile (`.claude/projects`), whatever
  axChat's own keeping switch says. axChat cannot change that and does not copy them; the connection's form and the
  guide say it plainly, and axChat's "Keep conversations" names only axChat's own files.
- CC-2.6 The raw recording of the stream's lines stays a Developer item, written outside the repository and the synced
  folders, said as holding the whole conversation; axChat's data rule D1 names it as the one exception, chosen by the
  user each time.
- CC-2.7 Sign-in: `claude auth status` (documented: exit code 0 signed in, 1 not) before a Claude Code connection starts
  and after an error or an early end; when it says not signed in, a notice offers "Sign in to Claude Code", which runs
  `claude auth login` (it opens the browser), then says "Signed in" or "Not signed in" from a second `auth status`.
  Neither command's output is shown or logged (it holds an address and may hold the account). A pasted login code
  (the documented fallback when the browser shows a code) is not taken in 6.0.0: the notice says to sign in from a
  terminal in that case. Source: code.claude.com/docs/en/cli-reference ("CLI commands"), read 2026-12-01.
- CC-2.8 The keys: axChat's table gains Next permission mode (Ctrl+P), Restart (Ctrl+Shift+R), the question key `q`
  and the music key, for a Claude Code connection; F7 stays Read in full (the question when one is asked, else Safety),
  F8 stays Details and also says the background work; `d` stays the reply's end. Send now, the Ctrl+O guard and `b`
  are dropped.

## 3. Open points for the maintainer

- CC-3.1 The Microsoft Store copy: Claude Code runs outside the package and cannot see the files axKit writes under its
  AppData (virtualised), so the stream's relay, the AI tools' file and AI help's settings file are not found. The way
  out that needs no file is inline JSON (`--mcp-config` and `--settings` take a JSON string), which works with the
  native `claude.exe` and not npm's `claude.cmd` (axKit refuses a double quote through cmd.exe). It needs a measurement
  on a sideloaded package. If it cannot be done for 6.0.0, the Store copy says plainly that Claude Code connections are
  not available there yet.
- CC-3.2 No way back: once the screen is deleted, a Claude Code version that breaks the stream has no fallback in
  axKit; `tools/upstream.ps1 -Verify claude` with the stream probe is the guard, and a new version is checked before it
  is used.
- CC-3.3 Owed before the release: the stream's NVDA section of axClaude's test plan (unheard), and the maintainer's own
  use of the stream for real work.
- CC-3.4 For the design sitting with Fable (the maintainer, 2026-12-01: "very tempted to just have them enabled by
  default for all connections, but that is a big decision with important implications"): the AI tools on by default for
  every connection, or switched per connection, or one switch for all; what a local model may do with them; how the
  user hears which connection has them.

## 4. The order of the batches

Every commit leaves `main` releasable: no dead switch, no feature without its checks.

- S-A1 Sign-in (CC-2.7): Claude Code's `auth` commands in Claude Code's one place (rule 12), the notice, tests with a
  stand-in `claude` that answers both, a window script.
- S-A2 The Store copy (CC-3.1): the measurement, then inline JSON or the real path for the relay, the AI tools and AI
  help's settings; or the plain sentence.
- S-A3 axHelp's conversation on the stream, with its working folder's trust remembered (stream-mode.md section 12,
  point 2), since the stream asks the trust question in every new window and a hidden window cannot answer it.
- S-A4 The checks that would go silent, moved first: about 25 window scripts of axClaude test features of the window
  itself (startup, conversation, reading, headings, folder, lifecycle, options, missing program, updates, the axKit
  menu, consent, report, what is spoken, hide-on-close, put-away, background work, key test, edit modes, settings, AI
  tools at start, AI request waits) and run on the screen: each is played on the stream stand-in. The unit tests of
  pieces that stay (Arrivals, TranscriptMirror, reading breaks, Done after the reply, background counts) are fed from
  the stream's model, not the screen's.
- M1 The shared pieces leave axClaude (spin-out.md section 8): `ConversationModel` in AxKit.Core; Claude Code's places
  (the stream, the relay, `AskChannel` with its tests first, the launcher's environment, the session files' reading)
  in a pure `AxKit.ClaudeCode` project that axChat and axClaude both reference; the question flow, reply speech, Done
  and the status into one shared class under `ConversationForm`.
- M2 axChat takes a Claude Code connection: the connection kind (program, model, effort, folder, AI tools switch), a
  working folder, the questions and permissions in the control area with their cautions, the modes, the restart, the
  hidden window and put-away for axHelp, the data-flow file's new components (Claude Code, the relay, its session
  files) and `DataFlowTests`, the never-read rule told from the relay (CC-2.2), CH-6.3's wording per source.
- M3 axHelp opens an axChat window with its Claude Code connection; the hotkeys and app keys of axClaude go to axChat's
  Claude Code connection; the old command `AxKit.exe claude <folder>` opens it.
- S-B The screen source and axClaude removed: the screen's source code (`SessionModel`, the parser, `Flow`, `Hooks`,
  `Record`, the screen's message path, about 8,000 lines), its tests (about 11,000 lines), the screen's fixtures and
  timelines (move `timelines/long-reply/entries.jsonl` first: a stream test reads it), the screen's window and NVDA
  scripts, `QaRun`, ClaudeProbe's screen modes, the screen stand-in, the record-fixture skill's screen part,
  `claude-screens.md`, `events-and-grounding.md` (its section on where session files are moves into the stream's spec
  first), the settings that only the screen used, then axClaude's window project and its documents. Shared pieces stay:
  the console and terminal screen code, `PtyHost`, `PtyCapture` and `ConsoleForm`, which axTerminal uses.
- S-C The documents: axChat's SPEC, guide and test plan; axHelp's; the bundle's SPEC (AX-11.6, AX-13.5), `mcp.md`,
  `automation.md`, `commands.md`, `longevity.md`, `access-layers.md`, `events.md`, `upstream.json`, the outside-calls
  table, PRIVACY.md, SECURITY.md, the READMEs, the root notes; every generated page.

## 5. What the user loses, said plainly in the guide

Claude Code's own screens (`/permissions`, `/rewind`, `/mcp`, `/tasks`, `/status`, `/btw`, `/goal`, `/config` beyond
the model and the effort); the keys sent to Claude Code; live progress rows, the spinner's word and the session's name;
thinking and turn-summary rows; reply speech as it is drawn (a reply arrives whole); the offered command.
