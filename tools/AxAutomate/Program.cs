// AxAutomate: runs scripts of user steps against axKit's windows through their automation channel
// (docs/axKit/automation.md, tier 2). The windows are started on a desktop of the runner's own ("axkit-tests"), so that
// they never take the user's keyboard or foreground; the keys go into each window's own message queue, the sounds are
// recorded and not played, and the windows keep their settings and logs in the run's own folder (AXKIT_HOME).
//
// Usage:
//   AxAutomate <script or folder of scripts> [--exe <AxKit.exe> | --build] [--report <file.md>] [--keep] [--nvda]
//              [--repository <folder>] [--inventory check|write|rewrite|off] [--record [--record-file <file>]] [--live]
//              [--no-replay]
//   AxAutomate --bring-record <file> [--into <file>] [--repository <folder>]
//   AxAutomate --reference [--check] [--repository <folder>]
//   AxAutomate --bounds [--check | --write | --page] [--repository <folder>]
//   AxAutomate --coverage [--app <app>] [--unreached] [--check] [--repository <folder>]
//   AxAutomate --api [--check] [--repository <folder>]
//   AxAutomate --taxonomy [--check | --confirm] [--repository <folder>]
//   AxAutomate --lint <script or folder> [<script or folder> ...] [--repository <folder>]
//   --build   builds src\AxKit in the Test build into the run's own folder first (the running app's bin is never
//             touched; docs/axKit/test-build.json)
//   --exe        the AxKit.exe to drive; there is no default: a run names its program or builds it
//   --report     writes every script's steps and its whole timeline, with times, to a Markdown file
//   --nvda       the NVDA tier (tier 3): the windows open on the user's own desktop and come to the front, the keys go
//                through SendInput as a keyboard's do, and NVDA's speech is read from its capture add-on
//                (tools/nvda-capture). It takes over the machine: only at the user's word, with the user away.
//                When no window of the run is in front the runner takes the foreground itself (one Alt key press);
//                when the run's first window cannot come to the front at all, the run stops with one line, exit 2.
//   --keep       keeps %TEMP%\axkit-automate\<process id>, the run's folder ({temp} in a script), with its logs;
//                without it the folder goes, but a failed script's logs are kept in %TEMP%\axkit-automate-failed
//                (the newest ten runs; AxWorkflow.Core FailedLogs), and the summary's last lines say where
//   --repository the repository whose docs/axKit/window-commands.json the run reads and writes; by default the
//                folder above this program that holds AxKit.sln, and none when no folder does (a runner built into
//                %TEMP%): without one the command inventory is off
//   --inventory  the command inventory, docs/axKit/window-commands.json (docs/axKit/user-workflows.md WF-2), from the
//                snapshots of the windows' commands that every "check commands" and "do" step takes:
//                check    (the default) every snapshot held against the file; what a window lists that the file does
//                         not hold as it is is named after the summary, under "The command inventory is stale"; an
//                         app the file holds no row for is named once and not checked
//                write    every snapshot merged into the file, written at the end when it changed; every script
//                         plays, and those with a "check commands" or "do" step give the rows
//                rewrite  as write, and an app every script of which passed, one snapshot of it without a notice,
//                         keeps only the rows this run saw: how a command that left a window leaves the file
//                off      nothing (a build that is not the repository's; tools\upstream.ps1 -Verify)
//                Under write and rewrite the run also writes the workflow graph, docs/axKit/workflow-graph.json
//                (docs/axKit/workflow-graph.md WG-2, GraphRun): after the first script of an app that passed and has a
//                "check commands" after the app's start, the window is started afresh as that script starts it and
//                crawled on the hidden desktop (every place, every command that acts there and is not marked act, the
//                bundle's keys, each landing read from the channel); the crawled apps replace theirs in the file, the
//                others are kept. tools\map.ps1 prints the map from it.
//   --reference  plays nothing (no build, no desktop, no lock): writes the workflow pages for people
//                (docs/axKit/user-workflows.md WF-7, ReferenceRun) from every script of tests\scripts and
//                tests\nvda-scripts and the command inventory: docs/axKit/workflows.md, the index;
//                docs/axKit/workflows/<group>.md, each goal's steps; docs/axKit/window-commands.md, every command. Each
//                page with CRLF, UTF-8 without a byte order mark, one line per page written; a page of
//                docs/axKit/workflows no group makes any more is deleted. tools\workflows.ps1 runs it.
//     --check    writes and deletes nothing, compares line ends aside: exit 0 when every page is current, 1 naming each
//                page that is not (missing, different, left over). A script without its label: exit 1, named.
//   --bounds     plays nothing either: the bounds (docs/axKit/workflow-graph.md WG-3, BoundsRun): every goal of
//                tests\scripts counted (WG-3.3) and the waypoint bound over docs/axKit/workflow-graph.json, the
//                counts written into the baseline docs/axKit/goal-counts.json; a count that grew, and a new goal over
//                four, keep out of the baseline. tools\graph-check.ps1 runs it.
//     --write    takes those counts into the baseline too (the maintainer's word, WG-3.4).
//     --check    writes nothing: exit 0 when the baseline is current and no goal grew, 1 naming each.
//     --page     writes nothing: prints the page of the goals over the bounds and the nodes over the waypoint bound.
//   --coverage   plays nothing and writes nothing (CoverageRun, docs/axKit/local-help.md LH-3.3): prints, by app of the
//                command inventory, its scripts, goals and checks, its commands by mark, and how many of them a step of
//                tests\scripts runs in its window and how many none does; the last lines for all apps.
//                tools\coverage.ps1 runs it.
//     --app      that app's part alone (its name or its verb); --unreached lists the commands not reached.
//     --check    prints no page: exit 0 when it can be made, 1 naming each step it cannot read and each app
//                without a script.
//   --api        plays nothing (ApiRun, docs/axKit/app-kit.md AK-2.7): writes docs/axKit/api.md, every command's contract,
//                from the command inventory and docs/axKit/api.json, once the two agree (each problem named, exit 1).
//                tools\api-page.ps1 runs it.
//     --check    writes nothing: exit 0 when the page is current, 1 when it is not.
//   --taxonomy   plays nothing (TaxonomyRun): holds docs/axKit/taxonomy.json to the goals of tests\scripts and the
//                command inventory, and writes docs/why/goals.md with every way to each goal and the
//                lowest rung of help that reaches it (AxWorkflow.Core Taxonomy). tools\taxonomy.ps1 runs it.
//     --check    writes nothing: exit 0 when the file holds and the page is current, 1 naming each fault.
//     --confirm  besides the page, writes docs/axKit/taxonomy-baseline.json: new ids taken in, the goals' count of
//                each workflow placed whole confirmed. Never passed by tools\pages.ps1: a person looks first.
//   --lint       plays nothing and writes nothing (LintRun, AxWorkflow.Core ScriptLint): reads each script named and
//                every *.txt under each folder named, and prints one line a fault, "<script>, line <n>: <kind>: <what to
//                do>": a step the runner does not know or would refuse, a number another script of the folder has, a
//                check inside a goal (or a goal with no step), a section title twice, a do step naming no command of
//                the inventory, a start of the real Claude Code in a script not marked live, and in a live or NVDA
//                script a key that answers a notice less than 1100 ms of wait after it was seen. The last line says
//                "lint: clean" or the counts; exit 0 clean, 1 a fault, 2 a path that names no script.
//                tools\lint-scripts.ps1 runs it.
//   --record    the workflow record (RecordRun, WF-6): after the last script every section the run played is entered
//                into the repository's docs/axKit/workflow-record.json for the run's tier (desktop, nvda under
//                --nvda) with its result, the version, the commit and the date; one line says how many. In a snapshot
//                of a commit (tools\window-run.ps1) the commit is the snapshot's, read from its .axkit-snapshot file.
//     --record-file  the sections go into this file instead (a run of a snapshot: its own record, brought home after)
//   --bring-record plays nothing: the file a run wrote under --record-file brought into the repository's workflow
//                record (--into: another file), goal by goal; a result recorded there at a newer commit stays, and a
//                goal no script of the repository has is left out (RecordRun.Bring, WF-6.8). When that record does not
//                read or changes meanwhile, the file is copied to %TEMP%\axkit-work instead, exit 5, said in its line.
//   --no-replay a script that failed is not played again (AxWorkflow.Core PlayedAgain). Without it, a run of more than
//                one script plays each script that failed once more, alone, after its last script, and says under the
//                verdict, one line a script, whether it failed again (the step and line; a fault of the script or the
//                program) or passed alone (the run or the computer's load: play it again by its file), then a line with
//                the two counts; every line starts "Again alone". The verdict, the exit code, the inventory, the graph and
//                the record are the first playing's. Never under --nvda.
//   A folder runs every *.txt under it, one after another, each with fresh windows and a fresh {temp}. The exit code
//   (WF-11.5) is 0 when every script passed and nothing is stale, 1 when a script failed, 2 when the run could not
//   start (the command line, the build, the program, another window run that did not end within the lock's hour), 3
//   when every script passed and the command inventory is stale, 4 when every script passed and a write or rewrite
//   dropped rows of the command inventory, each named under one heading.
//   One window run plays at a time on a computer (RunLock): the clipboard and the system hotkeys are shared, so a
//   second run waits for the first, for an hour at most, and says once that it waits. A run on the hidden desktop goes
//   on beside the test runs (test.ps1); a pass with --nvda waits for them and keeps new ones waiting until it ends.
//
// Script steps, one per line, '#' starts a comment:
//   mkdir <name>              a fresh folder {temp}\<name>
//   file <name> <text>        a file {temp}\<name> holding the text (\n for a new line); "<name>" in quotes with a space
//   silence <name> <ms>       a silent WAV file {temp}\<name> of that length, for axMedia without a sound
//   run <command line>        a command through cmd.exe in {temp}, waited for up to 60 s (git init, git commit ...)
//   start <arguments>         AxKit.exe with these arguments, on the test desktop; the window becomes the current one
//   launch <arguments>        AxKit.exe on the test desktop without waiting for a window: a start that hands over to an
//                             open window (axMedia, axRead) and ends; waits up to 30 s for the process to end. With
//                             --hidden among its arguments (launch start --hidden), a background app started hidden,
//                             as at sign-in: waits for nothing; a second start or its hotkey shows it, then adopt
//   adopt                     waits up to 15 s for an axKit window the app itself started (Ctrl+N, New window, Show
//                             in) and makes it the current one; it is closed at the end like the others
//   use <n>                   the n-th window started in the script (from 1) becomes the current one
//   away                      the current window left, as when another window comes in front of it (the channel's
//                             leave: a window of its own takes the activation), then 300 ms later activated again as a use
//                             activates it; then expect focus says whether the focus came back where it was (AX-7.15)
//   keys <key> ...            key presses: ctrl+shift+p, escape, down, enter, f1, alt+f4 ...
//   burst <key> ...           the presses all posted at once, none handled before the next arrives, no settle between
//                             them: a fast run of arrows (docs/axKit/SPEC.md AX-7.14)
//   quick <ms> <key> ...      the keys one after another at a person's pace, <ms> from one press to the next, never
//                             waiting for NVDA or the window (quick 120: taps; quick 30: a held arrow's repeat); with
//                             --nvda each a real key (SendInput), otherwise posted through the channel one by one
//   walk <ms> <presses> <key> ... [| <text>]   the keys in turn, one every <ms>, <presses> times, in the focused text
//                             control, read before and after each press and every 20 ms between: Up and Down move by
//                             one line onto the line next to it, Page Up and Page Down by their first press's lines, a
//                             letter onto the first line that starts with <text>, and the caret stays put between
//                             presses; fails on a press that did not, with the numbers and what the window said in the
//                             detail (AxWorkflow.Core CaretWalk; docs/axKit/automation.md section 2)
//   held <ms> <repeats> <key> [<press> ...]   one key with no modifier held down: its key-downs <ms> apart with no
//                             key-up between (the press, then <repeats> repeats), each <press> a tap while it is down,
//                             then one pace later the key let go, on every path out of the step and again at the run's
//                             end; with --nvda real key-downs (SendInput), otherwise the channel's down and up;
//                             held resent <ms> ... the same, held as NVDA passes it on in a text: on the run's own
//                             desktop a key-up 8 ms after each key-down, so that none is marked (with --nvda the same as
//                             held) (docs/axKit/automation.md section 2)
//   hold <after-ms> <for-ms>  for the next step that presses keys: <after-ms> after its first key (0: before it) the
//                             window's own thread is suspended, and resumed <for-ms> later (at most 2000); the key
//                             step's detail gives the real times (docs/axKit/automation.md section 3)
//   type <text>               characters into the focused control
//   menu <name>               a menu command by the command palette's name ("Force Claude to restart")
//   do <name>                 a command of the current window by its name, run as a user runs it: the window is asked
//                             for its commands, and the key that runs this one now is pressed ("-> key ctrl+f"); a
//                             command with no key runs by its menu item ("-> menu item"). The name is the command's
//                             label ("Find"), or, where two commands share a label, the label and its menus
//                             ("Heading, Navigation, Next"). Fails with nothing pressed when no key of the command
//                             acts where the focus is, when a notice shows, and when the name finds no one command
//                             (docs/axKit/user-workflows.md WF-4). Not for a command that closes the window (close,
//                             keys alt+f4), a control's or a notice's own keys (keys, type)
//   said                      prints the timeline since the last look (! interrupting, ♪ sound, → focus, · value)
//   text | list | commands | state | focus   prints the focused text's lines, the focused list's items, the menus'
//                             commands, the window's state (title, notice and its text, status bar), the focus
//   check commands            fails when the window's command list has a problem: a command that never runs because
//                             an earlier one takes its key everywhere, an entry without its mark (app-kit AK-2.4)
//   mcp start                 (after a start) the runner becomes an MCP client: AxKit.exe mcp as its child, with the
//                             run's settings and key (docs/axKit/mcp.md MC-6)
//   mcp call <tool> [<json>]  sends a tools/call without waiting; {window} is the id the last axkit_windows answer named
//   expect mcp <text>         waits up to 60 s for an answer holding the text (a refusal reads "error: ...")
//   refuse mcp <text>         fails when an answer waiting holds the text after 2 s (an axPass window listed)
//   expect said <text>        waits up to 60 s until the timeline holds the text (an announcement, "♪ Edge" for a
//                             sound, "→ Conversation" for a focus move); takes it and what came before it in its
//                             stream: the sounds are one stream, the rest another, since a sound plays at once while
//                             its text may wait to be joined to another (AX-7.3); a text later in the announcement the
//                             last expectation matched counts too ("Sent. hello. Done" answers Sent, then Done)
//   expect focus|state|list|text|commands <text>   waits up to 10 s until that answer holds the text
//   refuse said <text>        fails when the timeline holds the text within 2 s (what must not be said)
//   refuse focus|state|list|text|commands <text>   fails when that answer holds the text after 2 s; the text is one
//                             text, a command with its menus ("Due date, Options, Sort by"), and a refuse commands
//                             line that joins quoted lines ("A, Context","B, Context") is refused: one line a command
//   expect closed             waits up to 10 s for the current window's process to end (a close without a question)
//   expect last               waits up to 5 s until the window's last word (a list's resting row sent again, or its
//                             last announcement) came after its last key and names the row its list rests on (AX-7.14);
//                             with --nvda also NVDA's last word after the last key, once its log is quiet for 1.5 s:
//                             it names that row and no other row of the list, and a failure prints the timeline of
//                             the keys and of NVDA's log from the step's first key
//   allow error <text>        a log's ERROR line that holds the text does not fail the run (a refused file the spec
//                             wants reported)
//   expect quiet <ms>         fails when anything is announced within the time (sounds and values aside)
//   try said <text>           as expect said, up to 15 s, and never fails: it records whether the text came
//   expect spoken <text>      (--nvda) waits up to 15 s until NVDA has spoken the text; takes it and what came before
//   refuse spoken <text>      (--nvda) fails when NVDA speaks the text within 2 s; a text of one character is a typed
//                             character NVDA said by itself, also before the last sentence an expectation matched
//   spoken                    (--nvda) prints what NVDA spoke since the last look, "[cancel]" where it stopped speech
//   iffound <step>            the step, only when the last try found its text (a trust prompt that may not come)
//   wait <ms>                 waits
//   close                     closes the current window as Alt+F4 does
// A header line "# Chat stand-in: <port>" gives the script, while it plays, a stand-in of a chat server on
// 127.0.0.1:<port> that answers with axChatLocal's recordings (ChatStandIn.cs; docs/axKit/automation.md section 2).
// A header line "# Llama stand-in" gives the script the stand-in of llama-server in AXKIT_LLAMA_STANDIN, for axChatLocal's
// settings, and while it plays an HF_TOKEN and LLAMA_ARG_HOST of no worth in the windows' environment, which axChatLocal's
// launcher must leave out (LlamaStandInRun.cs; tools/LlamaStandIn).
// Goals and checks (docs/axKit/user-workflows.md WF-3): a comment line "# Goal: <title>" starts a goal, what a user
// gets done by the steps under it, and "# Check: <title>" a check, steps that only test; each runs to the next such
// line or to the script's end, and the lines before the first are the setup. A failing step still stops its script.
// For a script with such lines the console says "-- Setup", "-- Goal: <title>" or "-- Check: <title>" before a
// section's first step, and after the last step "Goals: <n> passed[, <n> failed][, <n> not run]" with one line per
// section; the run's last lines add "Goals:" with the counts over all scripts. A script without one is one goal and
// prints none of these section lines.
// The clipboard's text is read before the first script and put back after the last (ClipboardText): the run's desktop
// shares the clipboard with the user's. A clipboard without text has the text of the end taken off it. A private copy (a
// password manager's marks), before the run or at its end, and a clipboard that could not be opened, are never read nor
// put back: unless nothing changed the clipboard, what is on it at the end is taken off, and one line says so.
// After the last step every window is closed, and the run fails when a window's process ended on its own or a log of
// the run holds an ERROR line. Any other process of the run's AxKit.exe (by its full path) that descends from the
// runner or has a window on the run's desktop, and started after the runner, is then ended with its tree, a line in the
// report.
//
// The steps, the run on its own desktop and the report's lines are the engine of src/AxWorkflow.Core (ScriptRunner, Run,
// docs/axWorkflow/SPEC.md AU-5.1), which axWorkflow's window plays workflows through as well; this program is the
// command line over it. A .workflow.json file runs too, written as the same lines (ScriptLines, AU-5.2).

using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using AxWorkflow.Core;

namespace AxAutomate;

internal static class Program
{
    private static int Main(string[] args)
    {
        // The stand-in of Claude Code's stream (StreamStandIn.cs, docs/axChatCloud/stream-mode.md SM-10.2): a script's
        // claude.cmd calls this program through AXKIT_STANDIN, which every window, cmd.exe and stand-in of the run inherits.
        if (args.Length > 0 && args[0] == StreamStandIn.Verb)
        {
            return StreamStandIn.Start(args[1..]);
        }

        // A real key a held step holds down on the user's desktop (the NVDA tier) is let go when the run is stopped by
        // Ctrl+C during the step, or ends normally; any other end of the process is not promised a handler (automation.md, "held").
        Console.CancelKeyPress += (_, _) => Run.LetGoHeldKey();
        AppDomain.CurrentDomain.ProcessExit += (_, _) => Run.LetGoHeldKey();

        Environment.SetEnvironmentVariable(StreamStandIn.Variable, Environment.ProcessPath);
        // The stand-in of llama-server (tools/LlamaStandIn, built beside this program): a script with "# Llama stand-in"
        // writes this path into axChatLocal's settings as the server program (LlamaStandInRun.cs).
        Environment.SetEnvironmentVariable(LlamaStandInRun.Variable, LlamaStandInRun.ProgramPath());

        // One run, one version of Claude Code: it checks for updates as it starts and while it runs, and a window
        // started after an update runs another program than the windows before it (measured 2026-11-17: two minutes
        // into a run). Every window, cmd.exe and Claude Code of the run inherits this; the user's own sessions do not.
        Environment.SetEnvironmentVariable(AxKit.Core.ClaudeCodeProgram.NoBackgroundUpdateVariable, "1");

        if (args.Length == 0)
        {
            Console.Error.WriteLine(Usage);
            return CannotStart;
        }

        Console.OutputEncoding = Encoding.UTF8;

        // The workflow pages (ReferenceRun.cs, docs/axKit/user-workflows.md WF-7.1): this form plays nothing, so it
        // comes before anything of a run: no build, no desktop, no lock.
        if (args[0] == RunOptions.ReferenceOption)
        {
            var (repository, checkPages, refused) = RunOptions.ReadReference(args);
            if (repository is null)
            {
                Console.Error.WriteLine($"{refused} {Usage}");
                return CannotStart;
            }

            return ReferenceRun.Run(repository, checkPages, Console.WriteLine);
        }

        // The bounds (BoundsRun.cs, docs/axKit/workflow-graph.md WG-3.4): the goals' counts and the waypoint bound,
        // from the scripts and the graph file; plays nothing either.
        if (args[0] == RunOptions.BoundsOption)
        {
            var (repository, check, write, page, refused) = RunOptions.ReadBounds(args);
            if (repository is null)
            {
                Console.Error.WriteLine($"{refused} {Usage}");
                return CannotStart;
            }

            return BoundsRun.Run(repository, check, write, page, Console.WriteLine);
        }

        // The coverage (CoverageRun.cs, docs/axKit/local-help.md LH-3.3): what the scripts reach of the command
        // inventory, printed; plays nothing and writes nothing.
        if (args[0] == RunOptions.CoverageOption)
        {
            var (repository, app, unreached, check, refused) = RunOptions.ReadCoverage(args);
            if (repository is null)
            {
                Console.Error.WriteLine($"{refused} {Usage}");
                return CannotStart;
            }

            return CoverageRun.Run(repository, app, unreached, check, Console.WriteLine);
        }

        // The API as a contract (ApiRun.cs, docs/axKit/app-kit.md AK-2.7): the page of every command's contract, from the
        // command inventory and docs/axKit/api.json; plays nothing.
        if (args[0] == RunOptions.ApiOption)
        {
            var (repository, check, refused) = RunOptions.ReadApi(args);
            if (repository is null)
            {
                Console.Error.WriteLine($"{refused} {Usage}");
                return CannotStart;
            }

            return ApiRun.Run(repository, check, Console.WriteLine);
        }

        // A snapshot's record brought into the checkout's (RecordRun.Bring, WF-6.8): plays nothing either.
        if (args[0] == RunOptions.BringRecordOption)
        {
            var (played, into, repository, refused) = RunOptions.ReadBring(args);
            if (played is null || into is null || repository is null)
            {
                Console.Error.WriteLine($"{refused} {Usage}");
                return CannotStart;
            }

            return RecordRun.Bring(played, into, repository, Console.WriteLine);
        }

        // The taxonomy (TaxonomyRun.cs): the hierarchy of goals held to the scripts and the tasks, and its page written
        // with every way to each goal; plays nothing.
        if (args[0] == RunOptions.TaxonomyOption)
        {
            var confirm = args.Skip(1).Contains(RunOptions.ConfirmOption);
            var (repository, check, refused) = RunOptions.ReadReference([.. args.Where((arg, index) => index == 0 || arg != RunOptions.ConfirmOption)]);
            if (repository is null || (check && confirm))
            {
                var why = repository is null
                    ? refused.Replace(RunOptions.ReferenceOption, RunOptions.TaxonomyOption, StringComparison.Ordinal).Replace("--check and", "--check, --confirm and", StringComparison.Ordinal)
                    : $"{RunOptions.TaxonomyOption} takes --check or {RunOptions.ConfirmOption}, not both.";
                Console.Error.WriteLine($"{why} {Usage}");
                return CannotStart;
            }

            return TaxonomyRun.Run(repository, check, confirm, Console.WriteLine);
        }

        // The lint (LintRun.cs, AxWorkflow.Core ScriptLint): window scripts read for faults; plays nothing.
        if (args[0] == RunOptions.LintOption)
        {
            var (targets, repository, refused) = RunOptions.ReadLint(args);
            if (targets is null || repository is null)
            {
                Console.Error.WriteLine($"{refused} {Usage}");
                return CannotStart;
            }

            return LintRun.Run(repository, targets, Console.WriteLine);
        }

        // Every option read once (Options.cs, docs/axKit/user-workflows.md section 6.4).
        var (options, refusal) = RunOptions.Read(args);
        if (options is null)
        {
            Console.Error.WriteLine($"{refusal} {Usage}");
            return CannotStart;
        }

        var (target, exe, build, reportPath, keep) = (options.Target, options.Exe, options.Build, options.Report, options.Keep);
        Run.Nvda = options.Nvda;

        // The run's repository for the stand-in of the stream, which finds a recording a script names by its case
        // there (StreamStandIn.FixturePath). A runner built outside the repository, as nvda-pass.ps1 builds it into
        // %TEMP%, has no repository above itself: were the recordings looked for there alone, every stream script that
        // names a case would end with "Claude Code ended right after it was started". Without a repository the variable
        // is taken away, so that a run inside another run's window never plays the outer run's recordings unasked.
        Environment.SetEnvironmentVariable(StreamStandIn.RepositoryVariable, options.Repository);

        // The process id and the time: a reused process id never meets an old folder (git's read-only objects in it
        // would stop a run).
        var root = Path.Combine(Path.GetTempPath(), "axkit-automate", $"{Environment.ProcessId}-{DateTime.Now:HHmmss}");
        Directory.CreateDirectory(root);
        if (build)
        {
            // The build keeps its own fallback to the current folder (6.4); the inventory has none.
            exe = Build(options.Repository ?? Environment.CurrentDirectory, Path.Combine(root, "build"));
            if (exe is null)
            {
                return CannotStart;
            }
        }

        // No default program: a default such as src\AxKit\bin\Test would be whatever build happened to lie there,
        // and a run against a stale one would read exactly like a real one (measured 2026-11-13: twice in one week).
        // The run names the program it drives, or builds it.
        if (exe is null)
        {
            Console.Error.WriteLine($"Say which AxKit.exe to drive: --build builds the sources as they are now, --exe names a built one. {Usage}");
            return CannotStart;
        }

        exe = Path.GetFullPath(exe);
        if (!File.Exists(exe))
        {
            Console.Error.WriteLine($"AxKit.exe not found: {exe}. Use --build, or --exe with a built AxKit.exe. {Usage}");
            return CannotStart;
        }

        // Every script of the folder plays unless it is named as passed over, each with its reason (FolderChoice; a
        // script passed over and said only as a count would go unseen).
        // No run starts the real Claude Code or asks a server by itself: a live script plays only under --live
        // (RunOptions.LiveOption), also one named by its own file (otherwise an agent that names a live script by its
        // file, as a check of the window, would start Claude Code on the user's account).
        var (scripts, passedOver) = FolderChoice.Choose(FolderChoice.Scripts(target), options.Live);
        if (!Directory.Exists(target) && passedOver.FirstOrDefault(passed => passed.Why == FolderChoice.LiveWhy) is not null)
        {
            Console.Error.WriteLine($"Not started: {target} is a live script (its # Needs: line names Claude Code signed in, the network or GitHub), and it plays only with {RunOptions.LiveOption}.");
            return CannotStart;
        }

        foreach (var passed in passedOver)
        {
            Console.WriteLine(FolderChoice.Line(Directory.Exists(target) ? Path.GetRelativePath(target, passed.Script) : passed.Script, passed));
        }

        // The command inventory (InventoryRun, WF-2.7 to WF-2.10): read now; every script plays under write and rewrite
        // too, and those that list a window's commands give its rows.
        if (InventoryRun.Start(options.Inventory, options.Repository, root) is { } unreadable)
        {
            Console.Error.WriteLine(unreadable);
            return CannotStart;
        }

        InventoryRun.Playing(scripts, Console.WriteLine);

        // The workflow graph (GraphRun, docs/axKit/workflow-graph.md WG-2): under write or rewrite each app's window is
        // crawled after its first script that lists its commands, and the file written at the end.
        GraphRun.Start(options.Inventory, options.Repository, root, exe);

        // The workflow record (RecordRun, WF-6): entered after the last script, under --record.
        RecordRun.Start(options.Record, options.Repository, options.Nvda, exe, options.RecordFile);

        // Which build this run drives, in the console and in the report's first lines.
        var built = $"AxKit.exe {FileVersionInfo.GetVersionInfo(exe).ProductVersion ?? "of unknown version"}, built {File.GetLastWriteTime(exe):yyyy-MM-dd HH:mm}";
        Console.WriteLine(built);
        var report = new StringBuilder($"# AxAutomate report\n\n{DateTime.Now:yyyy-MM-dd HH:mm}, {exe}\n{built}\n\n");
        var failed = new List<string>();
        var failedResults = new List<(string Script, string Name, ScriptResult Result)>();
        var playedAgain = new List<string>();
        var notHeard = new List<string>();
        var goalResults = new List<GoalResult>();
        var anySections = false;
        var logsKept = false;

        // One window run at a time on this computer (RunLock, docs/axKit/user-workflows.md WF-D-29): taken after the
        // build and before the first script, released in the finally that puts the clipboard back.
        var runLock = RunLock.Take(TimeSpan.FromMinutes(60), Console.WriteLine);
        if (runLock is null)
        {
            Console.Error.WriteLine(RunLock.GaveUp);
            return CannotStart;
        }

        // A pass with NVDA plays with no test run beside it: it takes every test run's slot (RunLock.TakeTestRuns), and a
        // run on the hidden desktop takes none, since it goes on beside the tests (measured 2026-12-20, RunLock.TestRuns).
        var testRuns = Run.Nvda ? RunLock.TakeTestRuns(TimeSpan.FromMinutes(60), Console.WriteLine) : new List<Mutex>();
        if (testRuns is null)
        {
            runLock.ReleaseMutex();
            runLock.Dispose();
            Console.Error.WriteLine(RunLock.TestsGaveUp);
            return CannotStart;
        }

        // A run that ended without its end (the runner killed, its console closed) left NVDA's capture on, and the add-on
        // then wrote everything NVDA spoke into a file: an earlier run's flag goes first, in every run. Only once this
        // run holds the lock, so that the flag is no running pass's own: taken away before the lock, a run on the hidden
        // desktop that was started while a pass with NVDA ran switched that pass's capture off, and every script after
        // it failed as not spoken (2026-12-13: 189 of 212).
        File.Delete(Speech.FlagPath);

        var clock = Stopwatch.StartNew();

        // The run's desktop shares the clipboard with the user's, and some scripts write it (axClipboard's): its text is
        // read before the first script and put back after the last, whatever ends the run. No text there (empty, a
        // picture, files), a private copy or a clipboard that could not be opened, whose text is not read: nothing is
        // put back.
        var clipboardBefore = ClipboardText.Read();

        // The NVDA tier's spoken progress (PassProgress; the user's ask of 2026-11-18): how long each script took the
        // last time it passed with NVDA listening, what this run's scripts take, and each script's name as the run
        // prints it, which the times are kept under.
        var remembered = Run.Nvda ? HandsOff.RememberedTimes() : PassProgress.Read(null);
        var tookNow = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        var finishedSeconds = 0.0;
        string NameOf(string script) => Path.GetRelativePath(Directory.Exists(target) ? target : Path.GetDirectoryName(Path.GetFullPath(target))!, script);
        try
        {
            if (Run.Nvda)
            {
                // NVDA records only while this file exists (tools/nvda-capture); the log starts empty for the run.
                File.Delete(Speech.LogPath);
                File.WriteAllText(Speech.FlagPath, string.Empty);

                // The user has stepped away at the assistant's question (automation.md, tier 3): Windows' own voice says
                // the run takes the keyboard now, before the first key, and says when it is over. Not NVDA, so the
                // capture holds only what the windows made NVDA say, and no window takes the focus.
                Console.WriteLine("NVDA tier: hands off the keyboard and mouse until it says the tests are finished.");
                Speech.WaitForQuiet(3000);
                HandsOff.StartLoop(PassProgress.Starting);
                Thread.Sleep(5000);
                File.Delete(Speech.LogPath);
            }

            foreach (var script in scripts)
            {
                var name = NameOf(script);
                Console.WriteLine($"== {name}");
                if (Run.Nvda)
                {
                    // Which test this is, how many come after it and about how long they take: the warning is recorded
                    // anew for every script and loops until the next one's. The line is the run's record of what the
                    // voice said.
                    var number = scripts.IndexOf(script) + 1;
                    var left = PassProgress.SecondsLeft(scripts.Skip(number - 1).Select(NameOf).ToList(), remembered, number - 1, finishedSeconds);
                    var words = PassProgress.Words(number, scripts.Count, left);
                    Console.WriteLine($"NVDA tier: {words}");
                    HandsOff.StartLoop(words);
                }

                var took = Stopwatch.StartNew();
                var temp = Path.Combine(root, Path.GetFileNameWithoutExtension(script) + "-" + scripts.IndexOf(script));
                Directory.CreateDirectory(temp);
                var result = RunScript(script, exe, temp);
                var (ok, log, goals) = (result.Ok, result.Log, result.Goals);
                finishedSeconds += took.Elapsed.TotalSeconds;
                if (ok)
                {
                    // Only a script that passed leaves its time for the next pass: one that failed took as long as
                    // the wait that ran out.
                    tookNow[name] = took.Elapsed.TotalSeconds;
                }

                InventoryRun.After(result);
                GraphRun.After(script, result, Console.WriteLine);
                RecordRun.After(script, result);
                goalResults.AddRange(goals);
                anySections |= goals.Any(goal => goal.Goal.Named);
                report.Append($"## {name}: {(ok ? "PASS" : "FAIL")}\n\n```\n{log}```\n\n");
                if (!ok)
                {
                    failed.Add(name);
                    failedResults.Add((script, name, result));
                    // A failed script's logs outlive a run without --keep (FailedLogs): a rare failure leaves its exception.
                    if (!keep && FailedLogs.Keep(temp, name, Path.Combine(FailedLogs.Folder, Path.GetFileName(root))) is not null)
                    {
                        logsKept = true;
                    }
                    if (log.Contains("|| NVDA did not speak", StringComparison.Ordinal) || log.Contains("|| NVDA spoke it only after", StringComparison.Ordinal))
                    {
                        notHeard.Add(name);
                    }
                }

                if (Run.Stopped is not null)
                {
                    // The NVDA tier could not bring the run's first window to the front (Front.StopsRun): every
                    // script after it would fail at its first key the same way (an hour of them, once). No more is run.
                    break;
                }
            }

            // A script that failed in a run of several is played once more, alone, after the last (PlayedAgain,
            // automation.md "A failed script played again alone"): it failed again (the script or the program) or
            // it passed alone (the run or the computer's load). Never with NVDA. The run's verdict stays as it is:
            // nothing of the second playing reaches the failed list, the exit code, the inventory, the graph or the record.
            if (PlayedAgain.Plays(scripts.Count, failedResults.Count, Run.Nvda, Run.Stopped is not null, options.NoReplay))
            {
                Console.WriteLine(PlayedAgain.Starting(failedResults.Count));
                var failedAgain = 0;
                foreach (var (script, name, first) in failedResults)
                {
                    Console.WriteLine($"== {name}, played again alone");
                    var temp = Path.Combine(root, Path.GetFileNameWithoutExtension(script) + "-again-" + scripts.IndexOf(script));
                    Directory.CreateDirectory(temp);
                    var again = RunScript(script, exe, temp);
                    report.Append($"## {name}, played again alone: {(again.Ok ? "PASS" : "FAIL")}\n\n```\n{again.Log}```\n\n");
                    if (again.Ok)
                    {
                        playedAgain.Add(PlayedAgain.PassedAlone(name, PlayedAgain.FileOf(script, options.Repository)));
                        continue;
                    }

                    failedAgain++;
                    playedAgain.Add(PlayedAgain.FailedAgain(name, PlayedAgain.Where(first), PlayedAgain.Where(again)));
                    if (!keep && FailedLogs.Keep(temp, Path.ChangeExtension(name, null) + "-again-alone", Path.Combine(FailedLogs.Folder, Path.GetFileName(root))) is not null)
                    {
                        logsKept = true;
                    }
                }

                playedAgain.Add(PlayedAgain.Counts(failedAgain, failedResults.Count - failedAgain));
            }

            if (Run.Nvda)
            {
                // The last windows have closed and NVDA reads what comes to the front: the end waits for it.
                Speech.WaitForQuiet(4000);
            }
        }
        finally
        {
            Console.WriteLine(ClipboardText.PutBack(clipboardBefore));
            if (Run.Nvda)
            {
                // Whatever ended the run, an exception included: the warning stops, the capture ends and its log goes,
                // and the user hears that the keyboard is theirs again.
                HandsOff.StopLoop();
                Thread.Sleep(500);
                File.Delete(Speech.FlagPath);
                File.Delete(Speech.LogPath);
                HandsOff.Say("NVDA tests finished. The keyboard is yours.");
                // After the word that the keyboard is free, never before it: the times of the scripts that passed, for
                // the next pass's "about N minutes left".
                HandsOff.KeepTimes(remembered, tookNow);
            }

            RunLock.Release(testRuns);
            runLock.ReleaseMutex();
            runLock.Dispose();
        }

        var summary = failed.Count == 0
            ? $"PASS: {scripts.Count} script(s), {clock.Elapsed.TotalSeconds:0} s"
            : $"FAILED: {failed.Count} of {scripts.Count} script(s): {string.Join(", ", failed)}";
        foreach (var line in playedAgain)
        {
            // Under the verdict, which they do not change: one line a failed script, then the counts.
            summary += "\n" + line;
        }

        if (notHeard.Count > 0)
        {
            // The window said it and NVDA did not speak it: the NVDA tier's own finding, told apart from the window's.
            summary += $"\nNVDA did not speak what the window said in {notHeard.Count} of them: {string.Join(", ", notHeard)}";
        }

        if (Run.Stopped is { } stopped)
        {
            // One plain line, the whole result: the scripts did not fail, they were not run.
            summary = $"{stopped}\nSTOPPED: {scripts.Count} script(s), none run to its end.";
        }

        if (logsKept)
        {
            // The failed scripts' logs, kept for reading though the run's folder goes (FailedLogs).
            FailedLogs.Prune(FailedLogs.Folder);
            summary += $"\nThe logs of the failed scripts are kept in {Path.Combine(FailedLogs.Folder, Path.GetFileName(root))}.";
        }

        if (anySections)
        {
            // WF-3.10: the sections over all scripts, when a script of the run names its own; a script without a goal
            // or check line counts as its one goal.
            summary += "\nGoals: " + GoalResults.Counts(goalResults);
        }

        // WF-2.9, WF-2.10: the command inventory's lines after the summary, its file written under write or rewrite.
        var inventory = InventoryRun.End(Run.Stopped is not null);
        foreach (var line in inventory.Lines)
        {
            summary += "\n" + line;
        }

        // WG-2: the workflow graph's lines, its file written under write or rewrite.
        foreach (var line in GraphRun.End(Run.Stopped is not null))
        {
            summary += "\n" + line;
        }

        // WF-6.2: the run's sections entered into the workflow record, and the line that says so.
        foreach (var line in RecordRun.End())
        {
            summary += "\n" + line;
        }

        report.Append(summary).Append('\n');
        if (reportPath is not null)
        {
            File.WriteAllText(reportPath, report.ToString(), new UTF8Encoding(false));
        }

        if (!keep)
        {
            try
            {
                Directory.Delete(root, recursive: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // A process still closing holds its folder; the temp folder is Windows' to clean.
            }
        }

        Console.WriteLine();
        Console.WriteLine(summary);
        return Run.Stopped is not null ? CannotStart : failed.Count > 0 ? ScriptsFailed : inventory.Stale ? InventoryStale : inventory.Dropped ? InventoryDropped : 0;
    }

    private const string Usage = "Usage: AxAutomate <script or folder> (--exe <AxKit.exe> | --build) [--report <file.md>] [--keep] [--nvda] [--repository <folder>] [--inventory check|write|rewrite|off] [--record [--record-file <file>]] [--live] [--no-replay], AxAutomate --bring-record <file> [--into <file>] [--repository <folder>], AxAutomate --reference [--check] [--repository <folder>], AxAutomate --bounds [--check | --write | --page] [--repository <folder>], AxAutomate --coverage [--app <app>] [--unreached] [--check] [--repository <folder>], AxAutomate --api [--check] [--repository <folder>], AxAutomate --taxonomy [--check | --confirm] [--repository <folder>], or AxAutomate --lint <script or folder> [...] [--repository <folder>]. See docs/axKit/automation.md.";

    /// <summary>
    /// The exit codes (docs/axKit/user-workflows.md WF-11.5): 0 every script passed and nothing is stale, 1 a script
    /// failed, 2 the run could not start (the command line, the build, the program, the lock), 3 every script passed
    /// and the command inventory is stale, 4 every script passed and a write dropped rows of the command inventory,
    /// each named (WF-2.9b). Were it the number of failed scripts, two failures would share it with a usage error.
    /// </summary>
    private const int ScriptsFailed = 1;

    private const int CannotStart = 2;

    private const int InventoryStale = 3;

    private const int InventoryDropped = 4;

    /// <summary>
    /// One script or workflow with its own windows and folder, played by the engine (ScriptRunner); the console gets
    /// each step, the report the steps and the timeline. A script's sections, its goals and checks, are read with it
    /// (ScriptReader.Goals, docs/axKit/user-workflows.md WF-3) and their results come back; a workflow file has none.
    /// The result also holds the listings of the windows' commands the run saw (WF-2.7), for the command inventory.
    /// </summary>
    private static ScriptResult RunScript(string script, string exe, string temp)
    {
        IReadOnlyList<ScriptLine> lines;
        IReadOnlyList<Goal> goals = [];
        Workflow? workflow = null;
        ChatStandIn? chat = null;
        if (script.EndsWith(WorkflowFile.Extension, StringComparison.OrdinalIgnoreCase))
        {
            var (prepared, refusal) = ScriptLines.Prepare(WorkflowFile.Read(script), Run.Nvda);
            if (refusal is not null)
            {
                var text = "FAIL: the workflow cannot run: " + refusal;
                Console.WriteLine(text);
                return new ScriptResult(false, text + "\n", null, [], false);
            }

            lines = prepared;
        }
        else
        {
            // A script's own lines, exactly as the runner always read them; its sections from the same lines, the
            // one goal of a script without a goal or check line titled by its label.
            var fileLines = File.ReadAllLines(script);
            lines = ScriptLines.FromScript(fileLines, null);
            workflow = ScriptReader.Parse(fileLines, Path.GetFileNameWithoutExtension(script), script);
            goals = workflow.Goals;
            // axChatLocal's scripts: the stand-in of a chat server, for the script's time alone (ChatStandIn.cs).
            chat = ChatStandIn.ForScript(fileLines, Console.WriteLine);
        }

        // axChatLocal's scripts of the server it starts: the variables its launcher must leave out, for the script's time alone.
        using var llama = workflow is null ? null : LlamaStandInRun.ForScript(File.ReadAllLines(script), Console.WriteLine);
        try
        {
            // Only a live script's run may start the real Claude Code (Run.RealClaude).
            var live = workflow is not null && ScriptReader.IsLive(workflow.Needs);
            return ScriptRunner.Play(lines, exe, temp, Console.WriteLine, options: new PlayOptions(goals, live));
        }
        finally
        {
            chat?.Dispose();
            // The run's own stand-in registry key (RunRegistryKey), left by a step that failed before the script's last one.
            RunRegistryKey.Delete(Path.Combine(temp, ScriptLines.HomeFolder));
        }
    }

    /// <summary>
    /// The configuration <c>--build</c> builds: the Test build the window scripts play, whose window scripts' switches
    /// the shipped Release does not take (docs/axKit/test-build.json's play, tools/build-kind.ps1's; NoTestDoorTests
    /// holds the three together).
    /// </summary>
    private const string PlayConfiguration = "Test";

    /// <summary>src\AxKit in the Test build into a folder of the run's, never into the running app's bin.</summary>
    private static string? Build(string repository, string output)
    {
        Console.WriteLine($"Building axKit into {output} ...");
        var start = new ProcessStartInfo("dotnet", ["build", Path.Combine(repository, "src", "AxKit", "AxKit.csproj"), "-c", PlayConfiguration, "-o", output, "--nologo", "-v", "q"])
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        using var process = Process.Start(start)!;
        var output1 = process.StandardOutput.ReadToEndAsync();
        var output2 = process.StandardError.ReadToEndAsync();
        process.WaitForExit();
        if (process.ExitCode != 0)
        {
            Console.Error.WriteLine(output1.Result + output2.Result);
            return null;
        }

        return Path.Combine(output, "AxKit.exe");
    }
}

/// <summary>
/// The NVDA tier's word to the user away from the keys, in Windows' own voice (SAPI's SpVoice through COM, no package),
/// spoken to the end before the run goes on; NVDA never speaks it, so its capture stays the windows' alone. A computer
/// without the voice gets a sound instead. What it says while the scripts run is <see cref="PassProgress"/>'s.
/// </summary>
internal static class HandsOff
{
    /// <summary>
    /// The two wave files the warning goes between: the one that plays is never the one being written, so the
    /// warning plays on with its earlier words until the new ones are ready, and when they cannot be made.
    /// </summary>
    private static readonly string[] WavePaths =
    [
        Path.Combine(Path.GetTempPath(), "axkit-nvda-hands-off.wav"),
        Path.Combine(Path.GetTempPath(), "axkit-nvda-hands-off-2.wav"),
    ];

    /// <summary>How many times the warning was recorded in this run: which of the two files is next.</summary>
    private static int _recorded;

    /// <summary>A warning plays.</summary>
    private static bool _playing;

    [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
    private static extern bool PlaySoundW(string? sound, nint module, uint flags);

    /// <summary>
    /// The warning recorded into a wave file in Windows' voice, with a pause after it, and played in a loop (the user's
    /// ask, 2026-10-31) until the next call or <see cref="StopLoop"/>. Called once before the first script and then
    /// for every script, with its number and what is left (the user's ask, 2026-11-18): the loop that plays is
    /// replaced when the new words are ready.
    /// </summary>
    public static void StartLoop(string text)
    {
        var path = WavePaths[_recorded++ % WavePaths.Length];
        try
        {
            var voiceType = Type.GetTypeFromProgID("SAPI.SpVoice") ?? throw new InvalidOperationException("No SAPI voice.");
            var streamType = Type.GetTypeFromProgID("SAPI.SpFileStream") ?? throw new InvalidOperationException("No SAPI file stream.");
            var voice = Activator.CreateInstance(voiceType)!;
            var stream = Activator.CreateInstance(streamType)!;
            // 3 is SSFMCreateForWrite; 8 is SVSFIsXML, for the pause after the words.
            streamType.InvokeMember("Open", System.Reflection.BindingFlags.InvokeMethod, null, stream, [path, 3, false]);
            voiceType.InvokeMember("AudioOutputStream", System.Reflection.BindingFlags.SetProperty, null, voice, [stream]);
            voiceType.InvokeMember("Speak", System.Reflection.BindingFlags.InvokeMethod, null, voice, [System.Security.SecurityElement.Escape(text) + "<silence msec=\"2500\"/>", 8]);
            streamType.InvokeMember("Close", System.Reflection.BindingFlags.InvokeMethod, null, stream, null);
            Marshal.FinalReleaseComObject(stream);
            Marshal.FinalReleaseComObject(voice);
            // SND_ASYNC | SND_LOOP | SND_FILENAME | SND_NODEFAULT. It takes the place of the loop that plays.
            PlaySoundW(path, 0, 0x0001 | 0x0008 | 0x00020000 | 0x0002);
            _playing = true;
        }
        catch (Exception error)
        {
            // A warning that plays goes on with its earlier words: the user is still told to keep off the keys.
            Console.WriteLine($"(Windows' voice is not available: {error.Message})");
            if (!_playing)
            {
                Console.Beep();
            }
        }
    }

    /// <summary>The warning stops and its files go. Never thrown on: the run's end, with its word that the keyboard is free, comes after this.</summary>
    public static void StopLoop()
    {
        PlaySoundW(null, 0, 0);
        _playing = false;
        foreach (var path in WavePaths)
        {
            try
            {
                File.Delete(path);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Still held by the player for a moment: the next run writes it anew.
            }
        }
    }

    /// <summary>How long each script took the last time it passed with NVDA listening (<see cref="PassProgress.TimesPath"/>); none when the file is not there or cannot be read.</summary>
    public static Dictionary<string, double> RememberedTimes()
    {
        try
        {
            return PassProgress.Read(File.Exists(PassProgress.TimesPath) ? File.ReadAllText(PassProgress.TimesPath) : null);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return PassProgress.Read(null);
        }
    }

    /// <summary>
    /// The times of the scripts that passed in this run put into what was remembered, and the file written. A file
    /// that cannot be written costs the next pass its estimate and nothing else; the line names no folder.
    /// </summary>
    public static void KeepTimes(Dictionary<string, double> remembered, IReadOnlyDictionary<string, double> tookNow)
    {
        if (tookNow.Count == 0)
        {
            return;
        }

        try
        {
            foreach (var (script, seconds) in tookNow)
            {
                remembered[script] = seconds;
            }

            File.WriteAllText(PassProgress.TimesPath, PassProgress.Write(remembered));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.WriteLine("(The scripts' times were not kept for the next pass's estimate.)");
        }
    }

    public static void Say(string text)
    {
        try
        {
            var type = Type.GetTypeFromProgID("SAPI.SpVoice") ?? throw new InvalidOperationException("No SAPI voice.");
            var voice = Activator.CreateInstance(type)!;
            type.InvokeMember("Speak", System.Reflection.BindingFlags.InvokeMethod, null, voice, [text, 0]);
            Marshal.FinalReleaseComObject(voice);
        }
        catch (Exception error)
        {
            Console.WriteLine($"(Windows' voice is not available: {error.Message})");
            Console.Beep();
        }
    }
}
