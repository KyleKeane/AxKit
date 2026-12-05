---
name: record-fixture
description: Record a new fixture and review it for personal data: a stream fixture of Claude Code's non-interactive stream (tests/fixtures/streams) with tools/ClaudeProbe, or a shell recording of axTerminal (tests/fixtures/shell-*.vt) with tools/PtyCapture. Use when a parser bug needs a reproduction or a new Claude Code or shell version needs pinning.
---

# Record a fixture

Two kinds of fixture are recorded: Claude Code's non-interactive stream, which axClaude reads, and a shell in a pseudo console, which axTerminal reads. (Claude Code's screen in `--ax-screen-reader` mode and the timelines of hooks and the session file were recorded until 2026-12-04, when axClaude's screen went.)

## A stream fixture of Claude Code

When to record one: a model bug that needs a reproduction, and a Claude Code release that changed what the stream writes (`tools\upstream.ps1 -Verify claude` says so through `docs/axClaude/stream-shape.json`). The recordings are the cases of `Recordings` in `tools/ClaudeProbe/StreamProbe.cs`; a new one is a `Case` there. `tools/ClaudeProbe/README.md` has the rules and `tests/fixtures/streams/README.md` what a file holds.

1. Build the tool into a scratch folder, then shut the build servers down: `dotnet build tools\ClaudeProbe -c Release -o <scratch>\claude-probe` and `dotnet build-server shutdown`. One live run at a time; the model is Haiku; the user's account pays.
2. Record: `<scratch>\claude-probe\ClaudeProbe.exe stream --record tests\fixtures\streams --only <case>`. The maker (`StreamFixtureMaker.cs`) is the whitelist: a line keeps only the fields named for its kind, ids become numbers, the case's folder becomes `C:\work`, every kept string is masked, and a file that still holds an e-mail address, an account path or a name is refused and deleted. It prints counts, never a text of the run.
3. Read the file through before it is committed, for anything personal the check cannot know (a name in a reply, a file's content). `PrivacyTests` fails when a committed file holds an e-mail address or an account path.
4. Write its expected file with `AXCLAUDE_UPDATE_EXPECTED=1` and the stream's tests (`StreamModelTests`), and read the difference through the first time. Commit the recording and its expected file together.

## A shell recording of axTerminal

When to record one: a parser bug of axTerminal's that needs a reproduction, or a new version of a shell whose prompt or output changed. The fixtures are `tests/fixtures/shell-<shell><version>-<cols>x<rows>.vt` with their scripts `shell-<shell>.script` (`tests/AxTerminal.Tests/ShellFixtureTests`).

1. Write a script in the scratchpad, or start from the shell's own script beside the fixtures (one command per line): `send`, `mark`, `wait <ms> <text>`, `iffound <command>`, `quiet <ms> <max>`, `sleep <ms>`, `exit <ms>`. Send a command's text and its `\r` as separate writes. Use a neutral scratch folder as `--cwd` (`C:\axit-fixture`), so the recording does not show a real project or an account path.
2. Run: `dotnet run --project tools/PtyCapture -- --cwd <scratch folder> --out <name>.vt --cols 240 --rows 50 --script <script> --shell pwsh|powershell|cmd|bash [--env NAME=VALUE]`. The tool starts the shell as axTerminal starts it (`ShellLauncher` in `AxTerminal.Core`: its command line with the prompt snippet and its environment) through the app's own `PtyHost`, so the recording shows what the app sees.
3. Inspect with `dotnet run --project tools/PtyCapture -- --dump <name>.vt`. The dump shows e-mail addresses, account paths, pipe names, session ids and the account name as `<email>`, `<user>`, `<pipe>`, `<id>` and `<name>`: any such placeholder means the recording holds personal data, and `--raw` (never printed into a Claude session) shows it. Look also for anything else personal. If present, record again from a neutral folder; never hand-edit the bytes of a `.vt` file, because the cursor positions in it depend on the original text lengths.
4. Copy the `.vt` file and its `.vt.chunks.txt` to `tests/fixtures/`, and write its expected transcript with `AXTERMINAL_UPDATE_EXPECTED=1` and `ShellFixtureTests` (review it by hand the first time).
5. Add a line to `tests/fixtures/README.md` with the date, the shell's version, the script used and what the fixture demonstrates. Commit the fixture, its chunks, its script and its expected file together.
