using System.ComponentModel;
using System.IO.Pipes;
using System.Text;
using AxClaude.Core;
using AxClaude.Core.Hooks;
using AxClaude.Core.Pty;
using AxClaude.Core.Record;
using AxClaude.Core.Streaming;
using AxClaude.Core.Transcript;
using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Forms;

namespace AxClaude;

internal sealed partial class MainForm
{
    // ---- the stream source (docs/axClaude/stream-mode.md SM-4, SM-9) ----
    //
    // A window made for Claude Code's stream (SM-9.2) runs Claude Code as one process over pipes: no pseudo console,
    // no screen, no frames. Each line Claude Code writes is read down in Claude Code's one place for the stream
    // (ClaudeCodeStream) and handed to the stream's model, which the window reads as it reads the screen's: through
    // _model. This file is the stream source's own, as the machinery beside the screen is the screen's: it alone asks
    // _streamModel; the window's own code asks Streams and calls what is here. In a window the screen feeds, nothing
    // here does anything.

    /// <summary>An end of the stream's process this soon after its start is a start that failed (SM-9.3): the notice offers the screen.</summary>
    private const int StreamEarlyEndMs = 5000;

    /// <summary>How long a Claude Code whose input was closed gets to end by itself before it is ended, as the pseudo console's two seconds.</summary>
    private const int StreamEndGraceMs = 2000;

    /// <summary>As many of the last lines Claude Code wrote as errors as are shown when it ends by itself.</summary>
    private const int StreamErrorLines = 5;

    /// <summary>How long the first request waits for its answer (measured: some 0.6 s) before Claude Code is taken to be up without it (SM-4.10).</summary>
    private const int StreamFirstRequestMs = 5000;

    /// <summary>The window's own list of a value for Choose the model or Choose the effort (SM-5.5); null when none is asked.</summary>
    private StreamChoice? _choosing;

    /// <summary>The recording of a window the stream feeds holds the stream's lines (SM-6.5): a JSON Lines file, beside its index of times.</summary>
    protected override (string Title, string Filter, string Extension) RecordingFile => Streams
        ? ("Record Claude Code's stream", "Stream recording (*.jsonl)|*.jsonl|All files (*.*)|*.*", "jsonl")
        : base.RecordingFile;

    /// <summary>The way back (SM-9.3), said under what went wrong.</summary>
    private const string ScreenOfferWords = "You can open this folder with the screen instead, as axClaude has always worked: axClaude starts again on the same folder, and this window closes.";

    /// <summary>The Claude Code that runs over its stream; null when none does, and always in a window the screen feeds.</summary>
    private StreamHost? _stream;

    /// <summary>When the stream's process was started (Environment.TickCount64).</summary>
    private long _streamStartedAt;

    /// <summary>The requests written to Claude Code in the life of the window (ClaudeCodeStream's control lines): the number names a request in its answer.</summary>
    private int _streamRequest;

    /// <summary>The lines read in this run, and those among them of no kind the reader knows: for Say the event sources and the diagnostics.</summary>
    private int _streamLines;
    private int _streamUnknown;

    /// <summary>The pipe on which the relay passes Claude Code's questions to this window, for the Claude Code that runs; null when none runs.</summary>
    private AskChannel? _askChannel;

    /// <summary>The question of Claude Code's that the window asks the user now, with the request on the pipe it answers; null when none waits.</summary>
    private StreamAsking? _asking;
    private AskRequest? _askedRequest;

    /// <summary>Questions that came while another was asked, in their order.</summary>
    private readonly Queue<AskRequest> _askedWaiting = new();

    /// <summary>How many questions Claude Code asked in this run: for Say the event sources and the diagnostics.</summary>
    private int _streamAsked;

    /// <summary>The starts of the stream in the life of the window, and its stops: a start that waited for the session's file is over when this has changed meanwhile.</summary>
    private int _streamStarts;

    /// <summary>The session of the run kept for the folder in the settings (SM-8.3); null from each start until the first start line names it. An id: never shown, said or logged.</summary>
    private string? _streamSessionKept;

    /// <summary>The window is closing for good (set around the console window's closing, MainForm.PutAway.cs): a stream's Claude Code is then ended at once.</summary>
    private bool _windowCloses;

    /// <summary>Claude Code's stream feeds this window (SM-9.2): the window was made for it and keeps it.</summary>
    private bool Streams => _streamModel is not null;

    /// <summary>Claude runs: in its pseudo console, or over its stream (SM-3.5). Everything that asks whether Claude runs asks here.</summary>
    protected override bool ProcessRunning => _stream is not null || base.ProcessRunning;

    /// <summary>Called once from the constructor: what the stream's model raises beyond the base class. Nothing in a window the screen feeds.</summary>
    private void WireStream()
    {
        if (_streamModel is not { } model)
        {
            return;
        }

        // FR-7.3b: a turn the user did not send, said as the core says it for the screen: one short line by its
        // switch, never interrupting, no sound.
        model.TurnSelfStarted += () =>
        {
            Log.Info("Stream: a turn Claude Code began by itself");
            if (_settings.AnnounceSelfStarted)
            {
                Announce(SelfStartedWords, false);
            }
        };

        // SM-6.2: Claude Code's error names its sign-in: whether it is signed in is asked.
        model.SignInAsked += () => CheckSignIn(named: true, endCode: null);
    }

    // ---- signing in to Claude Code (SM-6.2) ----
    //
    // Claude Code's own subcommands, run by its launcher (ClaudeLauncher): "claude auth status", whose exit code alone
    // says whether it is signed in, and "claude auth login", which opens the browser. Nothing either prints is shown,
    // logged or kept: it names the account.

    /// <summary>How long <c>claude auth status</c> may take.</summary>
    private static readonly TimeSpan SignInStatusLimit = TimeSpan.FromSeconds(15);

    /// <summary>How long the window waits for <c>claude auth login</c>: the browser may never come back.</summary>
    private static readonly TimeSpan SignInLimit = TimeSpan.FromMinutes(5);

    /// <summary>What the question to sign in says after the reminder of bundle AX-11.6.</summary>
    private const string SignInWords = "Sign in to Claude Code runs Claude Code's own sign-in, which opens your browser. axClaude waits until it ends, at most five minutes; Escape stops waiting. If the browser shows a code to paste, sign in from a terminal instead, with the command claude auth login.";

    /// <summary>Whether Claude Code's sign-in has been checked after an error or an end in this run: once is enough.</summary>
    private bool _streamSignInOffered;

    /// <summary>The stop of the sign-in that runs; null when none does.</summary>
    private CancellationTokenSource? _signingIn;

    /// <summary>Claude Code's program as a start finds it (<see cref="StartClaude"/>); null when it is not installed.</summary>
    private string? ClaudeProgram => ClaudeCodeProgram.Find(_options.ClaudePath ?? _settings.ClaudePath);

    /// <summary>
    /// Claude Code's error named its sign-in (<paramref name="named"/>), or it ended (<paramref name="endCode"/>, its
    /// exit code; null while it runs), <paramref name="early"/> right after its start: whether it is signed in is asked,
    /// once for a run. Not signed in, or not known after words that name the sign-in, the question to sign in follows,
    /// and a sign-in after an end starts Claude Code again. Otherwise an end right after the start offers the way back
    /// (SM-9.3).
    /// </summary>
    private void CheckSignIn(bool named, int? endCode, bool early = false)
    {
        if (_streamSignInOffered || ClaudeProgram is not { } claude)
        {
            return;
        }

        _streamSignInOffered = true;
        Task.Run(async () =>
        {
            var signedIn = await ClaudeLauncher.SignedInAsync(claude, SignInStatusLimit);
            Post(() =>
            {
                if (_windowCloses)
                {
                    return;
                }

                Log.Info($"Stream: after {(named ? "an error that names the sign-in" : "an end right after the start")}, Claude Code signed in: {(signedIn is { } known ? known ? "yes" : "no" : "not known")}");
                if (signedIn == false || (signedIn is null && named))
                {
                    AskSignIn(typed: false, endCode is null ? null : StartClaudeAgain, null);
                }
                else if (early && endCode is { } code)
                {
                    OfferScreen("Claude Code ended right after its start", $"Claude Code ended right after it was started over its stream (exit code {code}). The conversation shows what it wrote.");
                }
            });
        });
    }

    /// <summary>After a sign-in, Claude Code started again when nothing runs.</summary>
    private void StartClaudeAgain()
    {
        if (!ProcessRunning)
        {
            StartClaude();
        }
    }

    /// <summary>
    /// The question to sign in to Claude Code (SM-6.2, bundle AX-11.6's reminder first): Sign in, the default, runs
    /// <see cref="SignIn"/>, and <paramref name="then"/> once Claude Code is signed in; Not now runs
    /// <paramref name="notNow"/>, and so does a sign-in that ends not signed in. <paramref name="typed"/>: the user's
    /// own /login, else Claude Code is not signed in.
    /// </summary>
    private void AskSignIn(bool typed, Action? then, Action? notNow)
    {
        var notice = Notice.Ask(typed ? "Sign in to Claude Code" : "Claude Code is not signed in", SignInReminder + ".\n" + SignInWords,
            "&Sign in to Claude Code", () => SignIn(then, notNow), "&Not now", notNow);
        ShowNotice(typed ? notice : notice.ByItself());
    }

    /// <summary>
    /// Claude Code's sign-in (SM-6.2): <c>claude auth login</c> under its time limit, with a notice whose one button,
    /// Escape, stops waiting; then <c>claude auth status</c>, and "Signed in" or "Not signed in" alone. Signed in,
    /// <paramref name="then"/> runs; not signed in, <paramref name="notSignedIn"/>. One sign-in at a time.
    /// </summary>
    private void SignIn(Action? then, Action? notSignedIn)
    {
        if (_signingIn is not null)
        {
            Refuse("Claude Code's sign-in runs already");
            return;
        }

        if (ClaudeProgram is not { } claude)
        {
            Refuse("Claude Code was not found");
            return;
        }

        var stop = new CancellationTokenSource();
        _signingIn = stop;
        var waiting = new Notice("Signing in to Claude Code",
            "Finish signing in in your browser. axClaude waits until Claude Code's sign-in ends, at most five minutes. Escape stops waiting.",
            [new OverlayChoice("&Stop waiting", stop.Cancel, IsDefault: true, IsCancel: true)]);
        ShowNotice(waiting);
        Log.Info("Stream: Claude Code's sign-in started");
        Task.Run(async () =>
        {
            var ended = await ClaudeLauncher.SignInAsync(claude, SignInLimit, stop.Token);
            var signedIn = await ClaudeLauncher.SignedInAsync(claude, SignInStatusLimit) == true;
            Post(() =>
            {
                _signingIn = null;
                if (ReferenceEquals(Overlay.Shown, waiting))
                {
                    CloseNotice(null);
                }

                Log.Info($"Stream: Claude Code's sign-in {(ended ? "ended" : "was stopped or ran out of time")}; signed in: {(signedIn ? "yes" : "no")}");
                Announce(signedIn ? "Signed in" : "Not signed in", true);
                if (_windowCloses)
                {
                    return;
                }

                if (signedIn)
                {
                    then?.Invoke();
                }
                else
                {
                    notSignedIn?.Invoke();
                }
            });
        });
    }

    /// <summary>
    /// The last notice has closed (<see cref="OnNoticeClosed"/>) while a sign-in runs: its waiting notice, or one that
    /// replaced it, is gone, so the sign-in stops rather than run on unseen.
    /// </summary>
    private void StopSignInUnseen() => _signingIn?.Cancel();

    /// <summary>
    /// Starts Claude Code over its stream in the project folder (SM-4.1, SM-4.2): the file that names axKit's relay
    /// for Claude Code's questions (SM-7.3), the line from the stream's one place, the process over its pipes, and the
    /// first request, whose answer names the permission mode and so lets the window say Ready (SM-4.10). Where it
    /// cannot be started, the reason is a line of the conversation and a notice offers the screen (SM-9.3). The
    /// folder, the program and the user's consent were checked by <see cref="StartClaude"/>.
    /// </summary>
    private void StartStream(string claude)
    {
        var unsavedYes = _unsavedYes;
        _unsavedYes = false;
        // One left by a start overtaken while it read the conversations is over with it.
        _unsavedYesWhileReading = false;
        if (_streamModel is null || _folder is not { } folder)
        {
            return;
        }

        // The relay is this program file, named in a file Claude Code reads. In the Store's copy it is not known that
        // Claude Code can read a file under the package's folders (the hooks' file, EG-2.11), and without the relay
        // nothing could be asked (SM-7.2): no start.
        if (PackageIdentity.IsPackaged)
        {
            StreamNotStarted("Claude Code was not started over its stream. " + NoStreamInStoreWords + ".");
            return;
        }

        if (PackageIdentity.ProgramPath is null)
        {
            StreamNotStarted("Claude Code was not started over its stream: axKit could not tell where its own program file is.");
            return;
        }

        // SM-7.1: Claude Code's own window asks before it works in a folder it has not seen; its stream does not. So
        // the window asks, with no as the default, once for a folder: its yes is remembered for the folder as an
        // agreement in the consent file (CC-D5, 2026-12-01, in the settings until 2026-12-02, bundle AX-11.5a; until
        // then once in the life of the window), until the user forgets it. The file is read fresh off the window's
        // thread at every start, the choice of a conversation to resume included (the second look at 1efae85d, M1;
        // the closing look at b7f4b8ba, M): a folder forgotten in another window since this one started is not trusted
        // here, nor any in a file that does not read. The window keeps no copy of it. The one exception is a yes given
        // in this window for this very start that the file did not take (<see cref="_unsavedYes"/>): it was never in
        // the file, so no other window can have taken it back.
        if (unsavedYes)
        {
            StartStreamTrusted(claude, unsavedYes: true);
            return;
        }

        var reading = ++_streamStarts;
        Task.Run(() =>
        {
            var given = FolderTrust.IsTrusted(AppPaths.ConsentFile, folder);
            Post(() =>
            {
                // A stop, a restart or a close while the file was read: this start is over.
                if (reading != _streamStarts || ProcessRunning || _windowCloses)
                {
                    return;
                }

                if (given)
                {
                    StartStreamTrusted(claude, unsavedYes: false);
                }
                else
                {
                    AskStreamTrust(folder);
                }
            });
        });
    }

    /// <summary>
    /// The start in a folder trusted for it (<see cref="StartStream"/>): the choice of a conversation when one is asked
    /// for, then the session named, its older part read, and the process. <paramref name="unsavedYes"/> is the yes of
    /// this start that the consent file did not take, carried through the choice and no further.
    /// </summary>
    private void StartStreamTrusted(string claude, bool unsavedYes)
    {
        if (_streamModel is not { } model || _folder is not { } folder || PackageIdentity.ProgramPath is not { } program)
        {
            return;
        }

        // SM-8.5: a --resume with no id opens Claude Code's own list of conversations, a screen the stream does not
        // have. The window asks with a list of its own first, and the start goes on with the one chosen.
        if (SessionHandover.AsksToChoose(ClaudeArgs))
        {
            // A yes the file did not take goes along with the list (the closing look at 95773473, L1), so that it is
            // not asked again when the start goes on with the conversation chosen; any other trust is read again then.
            ChooseConversation(claude, model, folder, unsavedYes);
            return;
        }

        // SM-6.2: whether Claude Code is signed in, asked before the start. Not signed in, the question to sign in
        // comes first, and the start goes on once it is; not known (an older Claude Code, a refusal, no answer in
        // time), the start goes on, and Claude Code's own error says what is wrong.
        var asking = ++_streamStarts;
        Task.Run(async () =>
        {
            var signedIn = await ClaudeLauncher.SignedInAsync(claude, SignInStatusLimit);
            Post(() =>
            {
                // A stop, a restart or a close while Claude Code was asked: this start is over.
                if (asking != _streamStarts || ProcessRunning || _windowCloses)
                {
                    return;
                }

                if (signedIn == false)
                {
                    Log.Info("Stream: Claude Code is not signed in; the start waits for the sign-in");
                    AskSignIn(typed: false, () => GoOnSignedIn(asking, claude, model, folder, program), () =>
                    {
                        _model.AddSystemLine($"Claude Code was not started: it is not signed in. Press {BundleKeys.Text(AxClaudeKeys.RestartClaude)} to be asked again.");
                        UpdateStatus();
                    });
                    return;
                }

                StartStreamSignedIn(claude, model, folder, program);
            });
        });
    }

    /// <summary>The start that waited for the sign-in goes on, unless a stop, a restart or a close came meanwhile.</summary>
    private void GoOnSignedIn(int asking, string claude, StreamModel model, string folder, string program)
    {
        if (asking == _streamStarts && !ProcessRunning && !_windowCloses)
        {
            StartStreamSignedIn(claude, model, folder, program);
        }
    }

    /// <summary>The start of a Claude Code that is signed in, or not known not to be: the session named, its older part read, and the process.</summary>
    private void StartStreamSignedIn(string claude, StreamModel model, string folder, string program)
    {
        // SM-8.1, SM-8.2: the session is named before the start (the folder's newest in place of --continue), so that
        // the window knows which conversation Claude Code takes up; the stream writes nothing of it, so its older part
        // is read from the session's file, off this thread, and shown before the run's first line. Only into a view
        // that holds no conversation yet: a restart keeps what the window shows.
        var projectFolders = SessionHandover.ProjectFolders(SessionProjectsFolders(), folder);
        var arguments = SessionHandover.ForStream(ClaudeArgs, SessionHandover.Newest(projectFolders));
        var older = model.HoldsConversation ? null : SessionHandover.FileOf(projectFolders, SessionHandover.ResumedIn(arguments));
        if (older is null)
        {
            StartStreamProcess(claude, model, folder, program, arguments, null, false);
            return;
        }

        var start = ++_streamStarts;
        Task.Run(() =>
        {
            var entries = SessionHandover.Read(older);
            Post(() =>
            {
                // A stop, a restart or a close while the file was read: this start is over.
                if (start == _streamStarts && !ProcessRunning && !_windowCloses)
                {
                    StartStreamProcess(claude, model, folder, program, arguments, entries, true);
                }
            });
        });
    }

    /// <summary>
    /// The window's own list of the folder's earlier conversations (SM-8.5), with the program it is to start and
    /// whether the start that asked had a yes the consent file did not take (<see cref="_unsavedYes"/>, which
    /// <see cref="ResumeChosen"/> sets from it alone); null when none is asked. A stop, a restart or a close clears it.
    /// </summary>
    private (ConversationChoice Choice, string Claude, bool UnsavedYes)? _resuming;

    /// <summary>The window waits on the user's choice of a conversation before Claude Code is started (SM-8.5): an answer is taken although nothing runs.</summary>
    private bool StreamChoosesConversation => _resuming is not null;

    /// <summary>
    /// The folder's earlier conversations (SM-8.5), read off the window's thread, newest
    /// first, each named by its date and the first words of its first message, and offered as a list of the window's
    /// own in the control area, shown by the window's code for a question. A choice starts Claude Code with that
    /// conversation (<see cref="ResumeChosen"/>); Escape starts nothing. A folder with none begins a new conversation.
    /// A stop, a restart or a close while the files are read ends this start. Numbers only in the log. The start's
    /// going on reads the folder's trust again from the consent file, as every start does (the closing look at
    /// b7f4b8ba, M), unless <paramref name="unsavedYes"/>: the yes of this start that the file did not take, which is
    /// carried to the start and no further (the closing look at 95773473, L1).
    /// </summary>
    private void ChooseConversation(string claude, StreamModel model, string folder, bool unsavedYes)
    {
        var projectFolders = SessionHandover.ProjectFolders(SessionProjectsFolders(), folder);
        var start = ++_streamStarts;
        // The yes is kept in a field while the conversations are read, never in this closure alone, so that a Forget in
        // that moment takes it back (the closing look at 7ac85f6b, L1).
        _unsavedYesWhileReading = unsavedYes;
        Task.Run(() =>
        {
            var found = ConversationChoice.Find(projectFolders);
            Post(() =>
            {
                if (start != _streamStarts || ProcessRunning || _windowCloses)
                {
                    return;
                }

                var carried = _unsavedYesWhileReading;
                _unsavedYesWhileReading = false;

                Log.Info($"Stream: {found.Count} earlier conversations of the folder offered to resume");
                if (ConversationChoice.Of(found, DateTime.Now) is not { } choice)
                {
                    _model.AddSystemLine("This folder has no earlier conversation to resume, so a new one begins.");
                    _claudeArgs = [.. SessionHandover.WithChosen(ClaudeArgs, null)];
                    _unsavedYes = carried;
                    StartStream(claude);
                    return;
                }

                _resuming = (choice, claude, carried);
                model.Ask(choice.Question);
                UpdateStatus();
            });
        });
    }

    /// <summary>
    /// The user chose a conversation (SM-8.5): it becomes the window's arguments, so that a restart takes the same one up,
    /// and Claude Code is started with it; the older part is shown from its file, as for every conversation taken up
    /// (SM-8.2).
    /// </summary>
    private void ResumeChosen(string claude, string session, bool unsavedYes)
    {
        StreamConversationChoiceOver();
        // The list goes now: the start can mark the window's wait as new before the settle that would close it.
        CloseArea();
        _claudeArgs = [.. SessionHandover.WithChosen(ClaudeArgs, session)];
        Log.Info("Stream: a conversation of the folder was chosen to resume");
        // The folder's trust is read again from the consent file (the closing look at b7f4b8ba, M): one forgotten
        // while the list waited asks again. Only a yes of this start the file did not take is carried (L1 of the
        // closing look at 95773473), and StartStream clears the flag at once.
        _unsavedYes = unsavedYes;
        StartStream(claude);
    }

    /// <summary>Escape, or the interrupt, on the list of conversations: nothing is started, and the line says how to be asked again.</summary>
    private void ConversationNotChosen()
    {
        StreamConversationChoiceOver();
        _model.AddSystemLine($"No conversation was chosen, so Claude Code was not started. Press {BundleKeys.Text(AxClaudeKeys.RestartClaude)} to choose again, or {BundleKeys.Text(AxClaudeKeys.NewSession)} to start another way.");
        UpdateStatus();
    }

    /// <summary>The list of conversations is over: nothing waits, and what the control area showed is closed by the settle.</summary>
    private void StreamConversationChoiceOver()
    {
        _resuming = null;
        MarkWaitOver();
        _streamModel?.Answered();
    }

    /// <summary>
    /// The start itself, the session named and its older conversation read (<paramref name="older"/>, null when it was
    /// not to be read or could not be, which <paramref name="olderAsked"/> tells apart): the relay's file, the line,
    /// the questions' pipe, the process, the first request; then the older conversation, before the run's first line.
    /// </summary>
    private void StartStreamProcess(string claude, StreamModel model, string folder, string program, IReadOnlyList<string> arguments, IReadOnlyList<RecordEntry>? older, bool olderAsked)
    {
        try
        {
            if (AskRelay.WriteConfig(AppPaths.ClaudeAskFile, program))
            {
                Log.Info("Stream: wrote the file that names axKit as the program Claude Code asks its questions of");
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            StreamNotStarted("Claude Code was not started over its stream: the file that lets it ask you its questions could not be written. " + ex.Message);
            return;
        }

        // FR-9.7 (docs/axKit/mcp.md MC-6.9): axKit's AI tools, as with the screen, by their file beside the relay's,
        // in every window while the user has them on, unless the user's own Claude Code configuration names the
        // server already (AiToolsArguments decides, as for the screen). A line cmd.exe would refuse because
        // of the file's path starts without the tools rather than not at all.
        var toolsFile = AiToolsArguments().Count > 0 ? AppPaths.McpClaudeConfigFile : null;
        var line = ClaudeLauncher.BuildCommandLine(claude, ClaudeCodeStream.StartArguments(AppPaths.ClaudeAskFile, AskRelay.ToolName, _options.Model, arguments, toolsFile));
        if (toolsFile is not null && line.Refusal is { } toolsRefusal)
        {
            Log.Error("Claude Code started without axKit's AI tools: " + toolsRefusal);
            toolsFile = null;
            line = ClaudeLauncher.BuildCommandLine(claude, ClaudeCodeStream.StartArguments(AppPaths.ClaudeAskFile, AskRelay.ToolName, _options.Model, arguments));
        }

        if (line.Refusal is { } refusal)
        {
            // FR-1.2: npm's claude.cmd runs through cmd.exe, and an argument cmd.exe would act on is refused.
            StreamNotStarted("Claude Code was not started. " + refusal);
            return;
        }

        // SM-7.3: the pipe on which the relay passes Claude Code's questions to this window, new for each start; its
        // name and secret reach the relay through Claude Code's environment and are written nowhere. Without it
        // nothing could be asked, and nothing runs without the user's word (SM-7.2): no start.
        if (AskChannel.Start(this, StreamAsked, StreamQuestionsLost) is not { } questions)
        {
            StreamNotStarted("Claude Code was not started over its stream: the pipe for its questions could not be opened.");
            return;
        }

        // What the reader's thread and the end hand the window: one post for a burst, in the order they came, the
        // end last. A line is read down on the reader's thread, so that nothing of its text reaches this one.
        var inbox = new List<(StreamLine? Line, int ExitCode)>();
        var posted = false;
        StreamHost? host = null;
        try
        {
            host = StreamHost.Start(new StreamHostOptions(line, folder, ClaudeLauncher.BuildEnvironment(askPipe: questions.VariableValue)), Received, code => Hand((null, code)));
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or ArgumentException or IOException)
        {
            questions.Stop();
            Log.Error("Claude could not be started over its stream", ex);
            StreamNotStarted("Claude could not be started: " + ex.Message);
            return;
        }

        // The session's id on the line (--resume <id>) is never logged: the line goes in with it masked.
        Log.Info($"Started {Redaction.WithoutIds(line.CommandLine)} (pid {host.ProcessId}) in {folder}, over its stream");
        _launchedFolder = folder;
        KeepFilesOutOfGit();
        model.WorksIn(folder);
        _stream = host;
        _askChannel = questions;
        _streamStartedAt = Environment.TickCount64;
        _streamLines = 0;
        _streamUnknown = 0;
        _streamAsked = 0;
        _streamSignInOffered = false;
        if (toolsFile is not null)
        {
            Log.Info("Stream: axKit's AI tools are given to Claude Code");
        }

        host.Write(ClaudeCodeStream.InitializeLine(NextStreamRequest()));
        // SM-4.10: a Claude Code that does not answer the first request is up all the same once it has waited its
        // limit, and Ready is said then, not only after the first turn.
        After(StreamFirstRequestMs, () =>
        {
            if (ReferenceEquals(_stream, host) && model.Mode is null)
            {
                Log.Info($"Stream: the first request was not answered within {StreamFirstRequestMs} ms; Claude Code is taken to be up");
                model.FirstRequestUnanswered();
            }
        });
        ClaudeStarted();
        _streamSessionKept = null;
        if (olderAsked)
        {
            // In this same turn of the window's thread, before any line of the new run can be handed over, and after
            // the run's start, so that nothing of it is spoken (the window speaks from Ready on).
            ShowStreamOlder(model, older);
        }

        return;

        // On the reader's thread: the line as it came into the recording when one runs (SM-6.5), then read down. A
        // recording that cannot be written stops and says so (Record), and the line is read all the same.
        void Received(string text)
        {
            if (Recording)
            {
                Record(Encoding.UTF8.GetBytes(text + "\n"));
            }

            Hand((ReadStreamLine(text), 0));
        }

        void Hand((StreamLine? Line, int ExitCode) item)
        {
            lock (inbox)
            {
                inbox.Add(item);
                if (posted)
                {
                    return;
                }

                posted = true;
            }

            if (!Post(Deliver))
            {
                lock (inbox)
                {
                    posted = false;
                }
            }
        }

        void Deliver()
        {
            (StreamLine? Line, int ExitCode)[] batch;
            lock (inbox)
            {
                batch = [.. inbox];
                inbox.Clear();
                posted = false;
            }

            foreach (var (read, code) in batch)
            {
                // A Claude Code the window has let go of (a stop, a restart): what it still hands over is the old run's.
                if (_stream is not { } running || !ReferenceEquals(host, running))
                {
                    return;
                }

                if (read is null)
                {
                    StreamEnded(running, code);
                    return;
                }

                TakeStreamLine(model, read);
            }
        }
    }

    /// <summary>
    /// One line read down, on the reader's thread. The reader passes over what it does not understand; whatever it
    /// still threw would end the window with the conversation from that thread, so here it is one more line that is
    /// not understood, counted with the others.
    /// </summary>
    private static StreamLine ReadStreamLine(string text)
    {
        try
        {
            return ClaudeCodeStream.Read(text);
        }
        catch (Exception)
        {
            return StreamLine.Nothing;
        }
    }

    /// <summary>The name of the next request written to Claude Code, which its answer carries.</summary>
    private string NextStreamRequest() => "axclaude-" + (++_streamRequest).ToString(System.Globalization.CultureInfo.InvariantCulture);

    // ---- what the window sends over the stream (SM-5): one method for each of the window's ways to write ----

    /// <summary>
    /// What a command, key or typed command of Claude Code's screen alone says over the stream when axKit has no way of
    /// its own for it (SM-5.7, SM-5.8): one sentence, the same for all, "/hooks is not yet supported in axKit".
    /// </summary>
    private void SayNotWithStream(string item) => Announce(EventKind.NotWithSource, $"{item} is not yet supported in axKit", true);

    /// <summary>
    /// A switch of the screen's alone, flipped in a window the stream feeds (SM-3.6): "Answer from a list off, for
    /// windows the screen feeds; not used with the stream". The setting is kept; with the screen nothing is said, as
    /// for every other switch.
    /// </summary>
    private void SayScreenSwitch(string item, bool on)
    {
        if (Streams)
        {
            Announce($"{MenuText.Plain(item)} {(on ? "on" : "off")}{ScreenSettingWords}", true);
        }
    }

    /// <summary>
    /// A slash command of Claude Code's screen alone, typed over the stream (SM-5.8, SPEC.md FR-16.7): typed bare, one
    /// the window has a command of its own for runs that command, the field emptied, as from its key; a typed /login
    /// asks to sign in to Claude Code (SM-6.2); every other is not sent, says that it is not yet supported in axKit,
    /// and stays in the field.
    /// </summary>
    private void RunScreenCommand(string text)
    {
        var command = StreamModel.CommandWord(text);
        if (StreamModel.IsSignIn(command))
        {
            Input.Clear();
            AskSignIn(typed: true, null, null);
            return;
        }

        var way = command == text.Trim() ? SlashCommands.Find(command)?.Way ?? StreamWay.None : StreamWay.None;
        if (way == StreamWay.None)
        {
            SayNotWithStream(command);
            return;
        }

        Input.Clear();
        switch (way)
        {
            case StreamWay.ChooseConversation:
                ChooseConversationToResume();
                break;
            case StreamWay.Export:
                ExportConversation();
                break;
            case StreamWay.Exit when _options.HideOnClose:
                EndForGood();
                break;
            case StreamWay.Exit:
                Close();
                break;
            case StreamWay.BackgroundWork:
                // Said as F8 says it, and kept in the conversation as /tasks prints its list on the screen.
                _model.AddSystemLine(BackgroundWorkWords);
                SayBackgroundWork();
                break;
            case StreamWay.Shortcuts:
                ShowShortcuts();
                break;
            case StreamWay.Status:
                SayStatus();
                break;
            case StreamWay.PlanMode:
                StreamSetMode(ClaudeCodeStream.PlanMode);
                break;
        }
    }

    /// <summary>
    /// A typed text that would not do over the stream what it does with the screen, said before anything is sent; true
    /// when it was said, and the text stays in the field (SM-5.8, SM-5.9). A command of the screen alone is never sent.
    /// A <c>!</c> line, and a name the run takes as no command, are held as a message is held during a question
    /// (SPEC.md FR-2.10): the same text sent again goes, to Claude as a message, which is what the stream makes of both.
    /// </summary>
    private bool StreamHolds(string text)
    {
        if (_streamModel is not { } model)
        {
            return false;
        }

        switch (model.TypedTextOf(text))
        {
            case TypedText.ScreenCommand:
                RunScreenCommand(text);
                return true;

            case TypedText.ShellLine when text != _keptMessage:
                _keptMessage = text;
                Refuse("Not sent: over the stream a ! line is no shell command. It would go to Claude as a message. Enter again sends it so");
                return true;

            case TypedText.UnknownCommand when text != _keptMessage:
                _keptMessage = text;
                Refuse($"Not sent: Claude Code takes no command {StreamModel.CommandWord(text)}. It would go to Claude as a message. Enter again sends it so");
                return true;

            default:
                return false;
        }
    }

    /// <summary>A message or a slash command (SM-5.1, SM-5.5): one line, written whole; its block is the model's, made by the caller's <c>Send</c>.</summary>
    private void StreamMessage(string text) => _stream?.Write(ClaudeCodeStream.UserLine(text));

    /// <summary>
    /// The interrupt (SM-5.3): while a turn runs, the request that ends it and leaves Claude Code running; the model
    /// says Interrupted when the turn's end comes. With no turn running nothing is sent, and the window says so.
    /// </summary>
    private void StreamInterrupt()
    {
        if (_resuming is not null)
        {
            // The list of conversations before the start (SM-8.5): closed, and nothing started.
            UserActedNow();
            ConversationNotChosen();
            Announce("Cancelled", false);
            return;
        }

        if (_stream is not { } host)
        {
            Announce(ClaudeStopped, true);
            return;
        }

        if (_asking is { } asking)
        {
            // On a waiting question the interrupt is no to the whole of it; the turn goes on, and an interrupt
            // after that ends it. A no is an answer too: the user's alone (L1), the door saying why in a tool's run.
            if (ToolDoor.QuestionCheck() is not null)
            {
                return;
            }

            UserActedNow();
            StreamAnswered(asking, StreamAsking.Refusal());
            Announce("Cancelled", false);
            return;
        }

        if (_choosing is not null)
        {
            // The window's own list of a value: closed, and nothing sent.
            UserActedNow();
            StreamChoiceOver();
            Announce("Cancelled", false);
            return;
        }

        if (!_model.Working)
        {
            Refuse("Nothing to interrupt");
            return;
        }

        host.Write(ClaudeCodeStream.InterruptLine(NextStreamRequest()));
    }

    /// <summary>
    /// The next permission mode (SM-5.4): the request that sets the mode after the one in force, in Claude Code's own
    /// round (<see cref="ClaudeCodeStream.NextMode"/>). Claude Code answers with the new mode, which the model
    /// announces in the screen's words, as the screen's own row is announced.
    /// </summary>
    private void StreamNextMode() => StreamSetMode(null);

    /// <summary>The request that sets <paramref name="mode"/>, or the next mode when null (a typed /plan names plan, FR-16.7); the mode in force already is said again.</summary>
    private void StreamSetMode(string? mode)
    {
        if (_stream is not { } host || _streamModel is not { } model)
        {
            Announce(ClaudeStopped, true);
            return;
        }

        if (model.ModeName.Length == 0)
        {
            Announce("Claude Code has not named its mode yet", true);
            return;
        }

        if (mode == model.ModeName && model.Mode is { } words)
        {
            Announce(words, true);
            return;
        }

        host.Write(ClaudeCodeStream.ModeLine(NextStreamRequest(), mode ?? ClaudeCodeStream.NextMode(model.ModeName, model.ModesSeen)));
    }

    /// <summary>One line of the stream, on the window's thread: counted, and the model's. The version is noted when the model first knows it (FR-13.2).</summary>
    private void TakeStreamLine(StreamModel model, StreamLine line)
    {
        _streamLines++;
        if (line.Parts.Count == 0 || line.Has(StreamKind.Unknown))
        {
            _streamUnknown++;
        }

        model.Take(line);
        if (_claudeVersion is null && model.Version.Length > 0)
        {
            _claudeVersion = model.Version;
            Log.Info($"Claude Code version: {_claudeVersion} (named over its stream)");
        }

        if (model.Session.Length > 0 && model.Session != _streamSessionKept)
        {
            _streamSessionKept = model.Session;
            KeepStreamSession(model.Session);
        }
    }

    /// <summary>
    /// The session the run is in, kept for its folder (SM-8.3), from its first start line on and anew after /clear,
    /// which begins another (SM-8.4): a window of the screen started there takes it up by its id. Made over the list as
    /// the settings file has it at the change, since another window may have kept the session of its own folder meanwhile.
    /// </summary>
    private void KeepStreamSession(string session)
    {
        if (_launchedFolder is { } folder)
        {
            ChangeSettings<AppSettings>(settings => settings.KeepStreamSession(folder, session));
            Log.Info("Stream: the session of the run is kept for its folder");
        }
    }

    /// <summary>
    /// The older conversation of the session taken up (SM-8.2), as the model makes it from the session file's entries;
    /// a file that could not be read leaves the view as it is, with one line that says so. Numbers only in the log.
    /// </summary>
    private void ShowStreamOlder(StreamModel model, IReadOnlyList<RecordEntry>? entries)
    {
        if (entries is null)
        {
            Log.Info("Stream: the older conversation was not shown: its session file could not be read");
            _model.AddSystemLine("The earlier part of this conversation could not be read from Claude Code's session file, so it is not shown here. Claude Code still has it.");
            return;
        }

        var lines = model.ShowOlder(entries);
        Log.Info($"Stream: the older conversation shown from its session file: {entries.Count} entries read, {lines} lines");
    }

    /// <summary>
    /// Lets go of the Claude Code that runs over its stream, when one does: ended at once with what it started, or
    /// told to end by the end of its input and ended two seconds later if it has not. Never waits. What it still
    /// hands over is dropped (<see cref="StartStream"/>). Called by <see cref="StopProcess"/> alone, which every end passes.
    /// </summary>
    private void StopStream(bool terminateAtOnce)
    {
        // A start that still reads the session's file is over too, and so is one that waits on the choice of a
        // conversation (SM-8.5): its list goes, and so does a yes the consent file did not take that the reading carried
        // (the closing look at c1bb8699, L7).
        _streamStarts++;
        _unsavedYesWhileReading = false;
        if (_resuming is not null)
        {
            StreamConversationChoiceOver();
        }

        if (_stream is not { } host)
        {
            return;
        }

        _stream = null;
        // The questions' pipe ends with its Claude Code: a question that waited gets no answer, which the relay
        // turns into a no, and the window no longer shows it.
        _askChannel?.Stop();
        _askChannel = null;
        _asking = null;
        _choosing = null;
        _askedRequest = null;
        _askedWaiting.Clear();
        _streamModel?.Answered();
        // At once also when the window closes: the pool thread that would end a Claude Code that runs on dies with
        // this process, and Claude Code would go on without a window.
        if (terminateAtOnce || _windowCloses)
        {
            host.Dispose();
        }
        else
        {
            host.End(StreamEndGraceMs);
        }
    }

    // ---- the folder's trust and Claude Code's questions (SM-7) ----

    /// <summary>
    /// The folder's trust (SM-7.1): a notice before Claude Code's stream is first started in a folder not yet trusted
    /// (CC-D5: the yes is remembered for the folder). Enter and Escape are no; the yes is its own button, and starts
    /// Claude Code.
    /// </summary>
    private void AskStreamTrust(string folder) =>
        ShowNotice(Notice.Ask("Start Claude Code in this folder?",
            "Claude Code's own window asks before it works in a folder it has not seen. Over its stream it does not ask, so axClaude asks for it. "
            + "A folder's own settings can name programs that Claude Code then runs by itself. "
            + $"Start Claude Code in {PathName.Of(folder)} only if you trust what is in that folder. Your yes is remembered for this folder; Session, Forget this folder's trust, takes it back.\n{folder}",
            "&Start Claude Code", () =>
            {
                // The yes is an agreement in the consent file (bundle AX-11.5a). One the file did not take is said, and
                // counts for this start alone (the second look at 6c130610, M2): the start goes on without reading the
                // file, which would ask once more without end. Any later start reads the file afresh (StartStream
                // clears the flag; so does the finally, for a start that ended or threw before StartStream; L2 of the
                // closing look at 95773473). A start that waits on the choice of a conversation carries it in
                // _resuming instead. A yes the file took is read from it by the start, as any trust is.
                var kept = FolderTrust.Trust(AppPaths.ConsentFile, folder, BundleInfo.Version, DateTime.Now);
                if (!kept)
                {
                    SettingsNotSaved(Consent.NotKept);
                }

                _unsavedYes = !kept;
                try
                {
                    StartClaude();
                }
                finally
                {
                    _unsavedYes = false;
                }
            },
            "&Do not start", () =>
            {
                _model.AddSystemLine($"Claude Code was not started in this folder. Press {BundleKeys.Text(AxClaudeKeys.RestartClaude)} to be asked again.");
                UpdateStatus();
            },
            cancelIsDefault: true).ByItself());

    /// <summary>
    /// The user's yes to the folder for the start that runs now could not be written into the consent file (the second
    /// look at 6c130610, M2): it carries this start, through the choice of a conversation, and nothing later. True only
    /// then; a trust the file holds is read from it at each start (<see cref="StartStream"/>; the closing look at
    /// b7f4b8ba, M).
    /// </summary>
    private bool _unsavedYes;

    /// <summary>
    /// The same yes while the folder's conversations are read for the choice (<see cref="ChooseConversation"/>), until
    /// the list is shown and carries it in <see cref="_resuming"/>: kept here and not in the reading's closure, so that
    /// Forget this folder's trust in that moment takes it back (the closing look at 7ac85f6b, L1).
    /// </summary>
    private bool _unsavedYesWhileReading;

    /// <summary>
    /// Session, Forget this folder's trust (CC-D5): the window's folder asks again before Claude Code starts in it over
    /// its stream. The agreement is asked of the consent file as it is now and taken back there, off the window's
    /// thread (M1 of the second look at 1efae85d): a folder trusted in another window since is forgotten, one forgotten
    /// there is said to be not trusted. A yes of this start the file did not take is taken back as well, on the
    /// window's thread before the file is asked (L6 of the second look at 2032522e).
    /// </summary>
    private void ForgetFolderTrust()
    {
        if (_folder is not { } folder)
        {
            Refuse("No folder is open");
            return;
        }

        // A yes of this start that the consent file did not take, carried while the list of conversations waits, is
        // taken back here too, so that the choice asks again (the second look at 2032522e, L6: it was said "not
        // trusted" and the choice then started without asking).
        // So is one while the conversations are still being read (the closing look at 7ac85f6b, L1), which the
        // reading's continuation takes from its field.
        var carried = _unsavedYes || _unsavedYesWhileReading || _resuming is { UnsavedYes: true };
        _unsavedYes = false;
        _unsavedYesWhileReading = false;
        if (_resuming is { } resuming)
        {
            _resuming = (resuming.Choice, resuming.Claude, false);
        }

        Task.Run(() =>
        {
            var trusted = FolderTrust.IsTrusted(AppPaths.ConsentFile, folder);
            var forgotten = trusted && FolderTrust.Forget(AppPaths.ConsentFile, folder);
            Post(() =>
            {
                if (!trusted && carried)
                {
                    Announce($"Trust of {PathName.Of(folder)} forgotten: Claude Code asks again before it starts there over its stream", true);
                    return;
                }

                if (!trusted)
                {
                    Refuse($"{PathName.Of(folder)} is not trusted: Claude Code asks before it starts there over its stream");
                    return;
                }

                // M1 of the second look at 6c130610: a forget the file did not take is never said as done, since the
                // next start reads the file and trusts the folder all the same.
                Announce(forgotten
                    ? $"Trust of {PathName.Of(folder)} forgotten: Claude Code asks again before it starts there over its stream"
                    : $"Trust of {PathName.Of(folder)} not forgotten: the consent file could not be written", true);
            });
        });
    }

    /// <summary>
    /// A question of Claude Code's came over the relay's pipe (SM-7.3), on the window's thread: read down in Claude
    /// Code's one place, made a question as the window asks one (SM-7.4, SM-7.5), and handed to the model, from
    /// where the control area shows it by the window's own code (SM-4.7). One at a time: another waits its turn.
    /// A question that cannot be read is answered no, in words that say the user was not asked, and a line of the
    /// conversation says so; the window's own list of a value, if one shows, stays as it is. Nothing of a question is logged.
    /// </summary>
    private void StreamAsked(AskRequest request)
    {
        // A pipe the window has stopped: its thread is ending, and the relay answers no.
        if (!ReferenceEquals(request.Source, _askChannel) || _streamModel is not { } model)
        {
            return;
        }

        if (_asking is not null)
        {
            _askedWaiting.Enqueue(request);
            return;
        }

        _streamAsked++;
        if (ClaudeCodeStream.ReadAsk(request.Question) is not { } ask)
        {
            // Not the words of a refusal: the user refused nothing (until 2026-11-27 Claude was told "The user
            // refused this tool call").
            Log.Info("Stream: a question of Claude Code's could not be read and was answered no");
            request.Answer(ClaudeCodeStream.DenyAnswer(AskRelay.NotReadWords));
            _model.AddSystemLine("Claude Code asked for something axClaude could not read, so it was not allowed. You were not asked.");
            return;
        }

        // What Claude Code asks goes before the window's own list of a value, which closes unanswered: an answer to
        // the one must never be taken for the other (the list's own answers are bound to what it was shown for,
        // StillAsked). Only once the question is read: one that is not read leaves the list as it was.
        _choosing = null;
        _asking = new StreamAsking(ask, _folder);
        _askedRequest = request;
        Log.Info($"Stream: Claude Code asks {(ask.IsQuestion ? "a question of Claude's own" : _asking.IsPlan ? "for the approval of Claude's plan" : "about a tool call")}");
        model.Ask(_asking.Current);
    }

    /// <summary>
    /// The user's answer to what Claude Code asks (SM-5.2): the key of an answer, several keys, or their own words
    /// after Other; or the key of the window's own list of a value (SM-5.5).
    /// </summary>
    private void StreamAnswer(string given)
    {
        // What Claude Code asks is the user's to answer, never a run through axKit Tools, allowed or not (the second
        // look at c48220bd, L1): nothing of the question moves, and the door has said why.
        if (ToolDoor.QuestionCheck() is not null)
        {
            return;
        }

        if (_asking is { } asking)
        {
            // A yes that stops the asking for a tool leaves its line in the conversation, where it can be found again.
            var standing = asking.StandingWords(given);
            var answer = asking.Answer(given);
            if (answer is not null)
            {
                // Claude's own questions answered as a whole: their record in the conversation, as the screen prints it.
                _streamModel?.AddAnswerRecord(asking.AnswerRecord);
            }

            StreamAnswered(asking, answer);
            // A yes that stops the asking, or a no with the user's words why (SM-7.4), stays on record.
            if ((standing ?? (answer is not null ? asking.ToldWhyLine : null)) is { } line)
            {
                _model.AddSystemLine(line);
            }
        }
        else if (_choosing is { } choosing && choosing.CommandFor(given) is { } command)
        {
            // The value chosen goes as its slash command, as the user's own typed command would.
            StreamChoiceOver();
            _model.Send(command, evenWhilePrompting: false);
            _messageSent = true;
            QueueWrites(command);
        }
        else if (_resuming is { } resuming && resuming.Choice.SessionFor(given) is { } session)
        {
            // The conversation chosen (SM-8.5): Claude Code is started with it.
            ResumeChosen(resuming.Claude, session, resuming.UnsavedYes);
        }
    }

    /// <summary>Escape on what Claude Code asks (SM-5.3, SM-7.5): back to the list from the user's own words, else no to the whole. On the window's own list of a value, the list closes.</summary>
    private void StreamEscape()
    {
        if (_asking is { } asking)
        {
            StreamAnswered(asking, asking.Escape());
        }
        else if (_choosing is not null)
        {
            StreamChoiceOver();
        }
        else if (_resuming is not null)
        {
            ConversationNotChosen();
        }
    }

    /// <summary>
    /// Choose the model, Choose the effort over the stream (SM-5.5): a list of the window's own in the control area,
    /// made from what the answer to the first request listed, shown by the window's existing code for a question;
    /// the choice is sent as the slash command with its value. Claude is idle (the caller checked).
    /// </summary>
    private void StreamChoose(ClaudeCodeSetting setting)
    {
        if (_streamModel is not { } model || _asking is not null)
        {
            return;
        }

        var choice = setting.Id == "effort"
            ? StreamChoice.Effort(setting.Target, model.Models)
            : StreamChoice.Model(setting.Target, model.Models, model.ModelInUse);
        if (choice is null)
        {
            Refuse($"Claude Code has not listed them. Type {setting.Target} and a value as a message");
            return;
        }

        _choosing = choice;
        UserActedNow();
        model.Ask(choice.Question);
    }

    /// <summary>The window's own list of a value is over: nothing waits, and what the control area showed is closed by the settle.</summary>
    private void StreamChoiceOver()
    {
        _choosing = null;
        MarkWaitOver();
        _streamModel?.Answered();
    }

    /// <summary>
    /// After an answer or an Escape: with the relay's answer, it goes back to Claude Code, nothing waits any more
    /// and the next question that came meanwhile is asked; without one, the model is told what is asked now, the
    /// next of Claude's questions or the user's own words.
    /// </summary>
    private void StreamAnswered(StreamAsking asking, string? answer)
    {
        // The one caller of the request's Answer for the user's answer: the question's door again, so that no way to
        // it (an Escape too) answers in a run through axKit Tools (L1).
        if (ToolDoor.QuestionCheck() is not null)
        {
            return;
        }

        if (_streamModel is not { } model || _askedRequest is not { } request)
        {
            return;
        }

        if (answer is null)
        {
            if (asking.WordsPrompt is { } prompt)
            {
                model.AskWords(prompt);
            }
            else
            {
                model.Ask(asking.Current);
            }

            return;
        }

        request.Answer(answer);
        _asking = null;
        _askedRequest = null;
        // What Claude Code asks next is a new request, also when it reads as the one just answered (two calls of one
        // tool about one file, tens of milliseconds apart): what the control area still shows is over, so that the
        // settle shows and says the next question afresh, with its list on No. Without this the old list stayed, on
        // the answer just given, and nothing was said (found by the review of 2026-11-17).
        MarkWaitOver();
        model.Answered();
        // The next that waits is asked; one that cannot be read, or came on a pipe since stopped, asks nothing, and
        // the one after it has its turn (until 2026-11-27 it then waited for the next answer, which never came).
        while (_asking is null && _askedWaiting.Count > 0)
        {
            StreamAsked(_askedWaiting.Dequeue());
        }
    }

    /// <summary>
    /// The answer of a tool call's question that only explains (SM-7.4, SM-7.6): everything Claude asks to do, the
    /// caution first, as a text with one button; the question stays under it and nothing is answered. False for any
    /// other answer.
    /// </summary>
    private bool StreamExplained(string keys)
    {
        if (_asking is not { } asking || !asking.Explains(keys))
        {
            return false;
        }

        ShowNotice(Notice.Plain(asking.ExplainTitle, asking.ExplainText).ByUser());
        return true;
    }

    /// <summary>
    /// Claude Code ended by itself, every line it wrote before that taken: the process is stopped as any other, what
    /// it wrote as errors on its way out is shown, the window says that Claude stopped as it does for the screen, and
    /// an end right after the start offers the way back (SM-9.3).
    /// </summary>
    private void StreamEnded(StreamHost host, int code)
    {
        // For the user's eyes alone, and never logged: it can hold a path or a text of the user's.
        var errors = host.ErrorTail;
        var early = Environment.TickCount64 - _streamStartedAt < StreamEarlyEndMs;
        StopProcess();
        Log.Info($"{AppName}'s program exited with code {code}, over its stream; {host.ErrorCharacters} characters written as errors");
        var said = errors.Replace("\r", string.Empty).Split('\n').Select(text => text.Trim()).Where(text => text.Length > 0).TakeLast(StreamErrorLines).ToList();
        if (said.Count > 0)
        {
            _model.AddSystemLine("Claude Code wrote this as it ended:");
            foreach (var text in said)
            {
                _model.AddSystemLine(DisplayText.Visible(text));
            }
        }

        OnProcessExited(code);
        // What it wrote on its way out names the sign-in, or it ended right after its start: whether it is signed in
        // is asked first (SM-6.2), and the way back is offered only when it is (SM-9.3).
        var named = said.Any(ClaudeCodeStream.AsksToSignIn);
        if (named || early)
        {
            CheckSignIn(named, code, early);
        }
    }

    /// <summary>
    /// The questions' pipe gave up (SM-7.3; the 2026-11-21 audit found it silent): from then on the relay would answer
    /// every question no and the user would hear nothing of it, and the pipe's name would be free. Claude Code is
    /// stopped, at once, and the window says why and offers the way back.
    /// </summary>
    private void StreamQuestionsLost(AskChannel channel)
    {
        if (!ReferenceEquals(channel, _askChannel))
        {
            // The pipe of a Claude Code that was stopped already.
            return;
        }

        const string message = "The pipe on which Claude Code asks you its questions broke and could not be opened again, so Claude Code was stopped: nothing runs without your answer.";
        StopProcess();
        Log.Error("Stream: Claude Code stopped, since the questions' pipe was lost");
        _model.AddSystemLine(message);
        UpdateStatus();
        OfferScreen("Claude Code was stopped", message);
    }

    /// <summary>The stream was not started: the reason in the log and as a line of the conversation, and the notice that offers the way back (SM-9.3).</summary>
    private void StreamNotStarted(string message)
    {
        Log.Error(message);
        _model.AddSystemLine(message);
        UpdateStatus();
        OfferScreen("Claude Code's stream did not start", message);
    }

    /// <summary>The way back is the switch (SM-9.3): a notice that says what went wrong and offers the same folder with the screen. Enter opens it, Escape stays.</summary>
    private void OfferScreen(string title, string message) =>
        ShowNotice(Notice.Ask(title, message + "\n" + ScreenOfferWords, "&Open with the screen", ReopenWithScreen, "&Stay in this window").ByItself());

    /// <summary>
    /// axClaude started again on this folder for the screen, as the window it is (its title, its model, hiding on
    /// close: <see cref="StartupOptions.RestartArguments"/>, since 2026-11-27; until then with the folder alone, so
    /// that axHelp's conversation came back as a plain window with another model), with the user's own arguments for
    /// Claude Code, and this window closed, for good also when it hides on closing: two windows of one title would
    /// both be the conversation its keeper looks for.
    /// </summary>
    private void ReopenWithScreen()
    {
        if (_folder is not { } folder)
        {
            return;
        }

        var restart = (_options with { Source = AppSettings.SourceScreen }).RestartArguments(folder, messageSent: false);
        List<string> arguments = [.. restart.Skip(1)];
        if (_claudeArgs is { } own)
        {
            arguments.Add("--");
            arguments.AddRange(own);
        }

        WindowMenu.StartWith(restart[0], arguments);
        EndForGood();
    }

    /// <summary>The words of the switch of the source (SM-9.1, G0), the same whether it can be switched or only says why not.</summary>
    private const string ScreenSwitchText = "&Feed axClaude from the screen (the way back)";

    /// <summary>
    /// Why the stream does not start in the copy of axKit from the Microsoft Store (SM-9.6), said by the switch and
    /// by a window started there with <c>--source stream</c>: it is not known that Claude Code can read the relay's
    /// file under the package's folders, and without the relay nothing could be asked (SM-7.2).
    /// </summary>
    private const string NoStreamInStoreWords = "The copy of axKit from the Microsoft Store cannot start Claude Code over its stream yet, so every axClaude window is fed from the screen";

    /// <summary>The switch of the source in the Store's copy (SM-9.6): it says why, and changes nothing.</summary>
    private void SayNoStreamInStore() => Announce(EventKind.NotWithSource, NoStreamInStoreWords, true);

    /// <summary>
    /// Options, Feed axClaude from the screen (the way back) (SM-9.1, the gate G0): the setting, for the next axClaude
    /// window, marked as the user's own choice, so that it holds (<see cref="AppSettings.ClaudeSourceChosen"/>). This
    /// window keeps the source it was made for (SM-9.2), and the sentence says both, since the menu closes on the
    /// choice and nothing else shows it.
    /// </summary>
    private void SetScreenSource(bool screen)
    {
        ChangeSettings<AppSettings>(s =>
        {
            s.ClaudeSource = screen ? AppSettings.SourceScreen : AppSettings.SourceStream;
            s.ClaudeSourceChosen = true;
        });
        Announce($"Claude Code's {(screen ? "screen" : "stream")}, from the next axClaude window. This window keeps {(Streams ? "the stream" : "the screen")}", true);
    }

    /// <summary>Say the event sources in a window the stream feeds (SM-9.4): the source first, then its numbers.</summary>
    private string StreamSourceSaid() =>
        $"Source: the stream. Claude Code {(ProcessRunning ? "runs" : "is stopped")}. Lines read: {_streamLines}. Of a kind not known: {_streamUnknown}. Questions asked: {_streamAsked}.";

    /// <summary>The lines Copy diagnostics gains in a window the stream feeds (SM-9.4): numbers and fixed words only.</summary>
    private IReadOnlyList<string> StreamDiagnostics() =>
    [
        "Source: the stream",
        $"Stream: {_streamLines} lines read, {_streamUnknown} of a kind not known, {_streamRequest} requests written, {_streamAsked} questions asked",
    ];
}

/// <summary>One question of Claude Code's that waits on the window's pipe for the user's answer.</summary>
internal sealed class AskRequest(AskChannel source, byte[] question)
{
    private readonly ManualResetEventSlim _decided = new();
    private byte[]? _answer;

    /// <summary>The pipe the question came on: a question of a pipe the window has stopped is no longer the window's to ask.</summary>
    public AskChannel Source { get; } = source;

    /// <summary>The question as Claude Code wrote it for its permission tool.</summary>
    public byte[] Question { get; } = question;

    /// <summary>The answer the relay passes on to Claude Code; given once, on the window's thread.</summary>
    public void Answer(string json)
    {
        _answer = Encoding.UTF8.GetBytes(json);
        _decided.Set();
    }

    /// <summary>The pipe's thread waits here for the answer, however long the user takes; the wait is cancelled when the pipe is stopped.</summary>
    public byte[] Wait(CancellationToken stopped)
    {
        _decided.Wait(stopped);
        return _answer ?? [];
    }
}

/// <summary>
/// The window's end of the questions' pipe (docs/axClaude/stream-mode.md SM-7.3): one named pipe for one start of
/// Claude Code over its stream, <c>AxKit-ask-&lt;user SID&gt;-&lt;random&gt;</c>, for the current user alone and
/// never over the network. A connection is one question of <c>AxKit.exe ask</c>, which Claude Code started as its
/// permission tool: the question's frame in (<see cref="HookFrame"/>; what is no frame is dropped), and the answer's
/// frame out once the user has answered, however long that takes. Who connects is not asked beyond the pipe's access
/// list (the maintainer's decision of 2026-12-02, bundle AX-11.13): a question is put to the user, who answers it.
/// The thread never touches the window: it reads, posts the question, and waits for the answer to write.
/// <see cref="Stop"/> ends every wait and the pipe at once and never waits for the thread; a question that waited
/// then gets no answer, which the relay turns into a no. No exception leaves the thread.
/// </summary>
internal sealed class AskChannel
{
    /// <summary>How long one connection may take to send its question's frame.</summary>
    private const int ReadLimitMs = 2000;

    /// <summary>The pipe's buffers: a question of the usual size is written and read whole.</summary>
    private const int BufferBytes = 65_536;

    /// <summary>After this many failures in a row the thread gives up; Claude Code's questions are then answered no by the relay.</summary>
    private const int MostFailures = 20;

    private readonly Control _owner;
    private readonly Action<AskRequest> _asked;
    private readonly Action<AskChannel> _lost;
    private readonly string _name;
    private readonly CancellationTokenSource _cancel = new();

    private AskChannel(Control owner, Action<AskRequest> asked, Action<AskChannel> lost, string name)
    {
        _owner = owner;
        _asked = asked;
        _lost = lost;
        _name = name;
        VariableValue = name;
    }

    /// <summary>The value of <see cref="AskRelay.Variable"/> for the environment of the Claude Code this pipe is for.</summary>
    public string VariableValue { get; }

    /// <summary>
    /// Opens a new pipe with a new name and serves it on a thread of its own. The pipe exists when
    /// this returns, so that the first question finds it. Null, with one line in the log, when it could not be
    /// opened. <paramref name="asked"/> gets each question on the thread of <paramref name="owner"/>, and
    /// <paramref name="lost"/> is called there once when the pipe gives up for good.
    /// </summary>
    public static AskChannel? Start(Control owner, Action<AskRequest> asked, Action<AskChannel> lost)
    {
        try
        {
            var channel = new AskChannel(owner, asked, lost, AskRelay.NewPipeName(UserPipe.User().Value));
            var pipe = channel.Open();
            // Unsafe: the pipe serves the session for its life, never as a run through axKit Tools (AxKit.Core/ToolScope).
            new Thread(() => channel.Serve(pipe)) { IsBackground = true, Name = "AxKit questions" }.UnsafeStart();
            return channel;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            // The exception's type alone: its message would name the pipe.
            Log.Info("Stream: the questions' pipe was not opened (" + ex.GetType().Name + ")");
            return null;
        }
    }

    /// <summary>The pipe closes with its Claude Code: every wait of the thread is cancelled, it closes the pipe and ends. Called on the window's thread, which never waits for it.</summary>
    public void Stop() => _cancel.Cancel();

    private NamedPipeServerStream Open()
    {
        // Outside call, pipe, Claude Code questions: the window's own named pipe, which only this Windows account may
        // open, where "AxKit.exe ask", started by Claude Code as its permission tool, writes a question and reads the
        // user's answer.
        return NamedPipeServerStreamAcl.Create(_name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous, BufferBytes, BufferBytes, UserPipe.Security());
    }

    /// <summary>
    /// The pipe's thread. One instance of the pipe serves every connection in turn, as the hooks' pipe does, so that
    /// the name is never free for another program to take while Claude Code runs; a connection that fails gives the
    /// instance up, and the pipe is opened again after a pause. Every wait and read is under the token
    /// <see cref="Stop"/> cancels.
    /// </summary>
    private void Serve(NamedPipeServerStream first)
    {
        NamedPipeServerStream? pipe = first;
        var failures = 0;
        try
        {
            while (!_cancel.IsCancellationRequested)
            {
                try
                {
                    pipe ??= Open();
                    pipe.WaitForConnectionAsync(_cancel.Token).GetAwaiter().GetResult();
                    Take(pipe);
                    pipe.Disconnect();
                    failures = 0;
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or ObjectDisposedException)
                {
                    // A relay that left before its answer, a pipe that broke: this instance is given up.
                    pipe?.Dispose();
                    pipe = null;
                    if (++failures > MostFailures)
                    {
                        Log.Error($"Stream: the questions' pipe gave up after {failures} failures in a row ({ex.GetType().Name})");
                        TellLost();
                        return;
                    }

                    _cancel.Token.WaitHandle.WaitOne(Math.Min(2000, 50 * failures));
                }
            }
        }
        catch (Exception ex)
        {
            // The type and the place, never the message: it could quote what a question carried.
            Log.Error($"Stream: the questions' pipe ended on {ex.GetType().Name}\n{ex.StackTrace}");
            TellLost();
        }
        finally
        {
            pipe?.Dispose();
        }
    }

    /// <summary>
    /// One connection: the question's frame read within its time, the question posted to the window, and the answer
    /// written when it comes. The pipe's name is in the environment of everything Claude Code starts, so a command it
    /// runs can connect and put a question of its own to the user, as it could always start the relay itself with
    /// that environment (docs/axClaude/stream-mode.md SM-7.3): the question is the user's to answer, and until
    /// 2026-12-02 the other end had to be this same program file, which proved nothing more.
    /// </summary>
    private void Take(NamedPipeServerStream pipe)
    {
        byte[]? question;
        using (var limit = CancellationTokenSource.CreateLinkedTokenSource(_cancel.Token))
        {
            limit.CancelAfter(ReadLimitMs);
            question = HookFrame.Read(new TimedPipeRead(pipe, limit.Token, BufferBytes), out var fault);
            if (question is null)
            {
                // No frame, a question over the limit, or a connection that broke or took too long: no answer.
                Log.Info($"Stream: the questions' pipe dropped a connection ({fault})");
                return;
            }
        }

        var request = new AskRequest(this, question);
        if (!Post(request))
        {
            // The window is gone: no answer, and the relay says no.
            return;
        }

        var answer = request.Wait(_cancel.Token);
        HookFrame.Write(pipe, answer);
        pipe.WaitForPipeDrain();
    }

    /// <summary>The window is told, on its thread, that this pipe serves no more; nothing when the window is gone or the pipe was stopped.</summary>
    private void TellLost()
    {
        if (_cancel.IsCancellationRequested || _owner.IsDisposed || !_owner.IsHandleCreated)
        {
            return;
        }

        try
        {
            _owner.BeginInvoke(() => _lost(this));
        }
        catch (InvalidOperationException)
        {
            // The window is closing.
        }
    }

    private bool Post(AskRequest request)
    {
        if (_owner.IsDisposed || !_owner.IsHandleCreated)
        {
            return false;
        }

        try
        {
            _owner.BeginInvoke(() => _asked(request));
            return true;
        }
        catch (InvalidOperationException)
        {
            // The window is closing.
            return false;
        }
    }
}
