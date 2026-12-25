using System.ComponentModel;
using System.Text;
using AxChatCloud.Core;
using AxChatCloud.Core.Pty;
using AxChatCloud.Core.Record;
using AxChatCloud.Core.Streaming;
using AxChatCloud.Core.Transcript;
using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Forms;

namespace AxChatCloud;

internal sealed partial class MainForm
{
    // ---- the stream source (docs/axChatCloud/stream-mode.md SM-4, SM-9) ----
    //
    // The window runs Claude Code as one process over pipes, its one source (SM-9.1). Each line Claude Code writes
    // is read down in Claude Code's one place for the stream (ClaudeCodeStream) and handed to the stream's model,
    // _model, which the rest of the window reads.

    /// <summary>Options, Developer, Say the event sources (SM-9.4): the stream's numbers and fixed words, on demand.</summary>
    private void SayEventSources() => Announce(StreamSourceSaid(), true);

    /// <summary>
    /// The projects folders a session file of the Claude Code this window starts may lie in: Claude Code's configuration
    /// folder as the child's environment names it, else under the user's profile, and in a test run the run's own folder
    /// too. What looks for the session's file (SM-8.1) and the folder's conversations (SM-8.5) asks here.
    /// </summary>
    private IReadOnlyList<string> SessionProjectsFolders() =>
        ClaudeCodeTranscript.ProjectsFolders(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ClaudeLauncher.BuildEnvironment(), AutomationEnvironment.Home);

    /// <summary>An end of the stream's process this soon after its start is a start that failed (SM-9.3): a notice says so.</summary>
    private const int StreamEarlyEndMs = 5000;

    /// <summary>How long a Claude Code whose input was closed gets to end by itself before it is ended.</summary>
    private const int StreamEndGraceMs = 2000;

    /// <summary>As many of the last lines Claude Code wrote as errors as are shown when it ends by itself.</summary>
    private const int StreamErrorLines = 5;

    /// <summary>How long the first request waits for its answer (measured: some 0.6 s) before Claude Code is taken to be up without it (SM-4.10).</summary>
    private const int StreamFirstRequestMs = 5000;

    /// <summary>The window's own list of a value for Choose the model or Choose the effort (SM-5.5); null when none is asked.</summary>
    private StreamChoice? _choosing;

    /// <summary>The recording holds the stream's lines (SM-6.5): a JSON Lines file, beside its index of times.</summary>
    protected override (string Title, string Filter, string Extension) RecordingFile =>
        ("Record Claude Code's stream", $"Stream recording (*.{ClaudeCodeStream.RecordingExtension})|*.{ClaudeCodeStream.RecordingExtension}|All files (*.*)|*.*", ClaudeCodeStream.RecordingExtension);

    /// <summary>The Claude Code that runs over its stream; null when none does.</summary>
    private StreamHost? _stream;

    /// <summary>When the stream's process was started (Environment.TickCount64).</summary>
    private long _streamStartedAt;

    /// <summary>The requests written to Claude Code in the life of the window (ClaudeCodeStream's control lines): the number names a request in its answer.</summary>
    private int _streamRequest;

    /// <summary>The lines read in this run, and those among them of no kind the reader knows: for Say the event sources and the diagnostics.</summary>
    private int _streamLines;
    private int _streamUnknown;

    /// <summary>The question of Claude Code's that the window asks the user now, with the id of Claude Code's request it answers (an id: never shown or logged); null when none waits.</summary>
    private StreamAsking? _asking;
    private string? _askedId;

    /// <summary>Questions that came on the stream while another was asked, in their order, each its line read down.</summary>
    private readonly Queue<StreamLine> _askedWaiting = new();

    /// <summary>
    /// The yeses the user gave for this session (stream-mode.md SM-7.4, SPEC.md FR-14.6): in this window's memory alone,
    /// written nowhere and never logged, cleared by <see cref="StopStream"/>, so that they end with every end of Claude
    /// Code's process, and by Claude Code, Forget this session's remembered answers.
    /// </summary>
    private readonly SessionYes _sessionYes = new();

    /// <summary>
    /// The folder in which full permission was given, as the consent file said at the last start in it or as the user
    /// switched it since (SPEC.md FR-14.7); null when it is not given. It counts only while it is the window's folder
    /// (<see cref="FullPermissionOn"/>).
    /// </summary>
    private string? _fullPermissionIn;

    /// <summary>Claude Code, Full permission in this folder: its check says <see cref="FullPermissionOn"/> (<see cref="SetFullPermission"/>).</summary>
    private ToolStripMenuItem? _fullPermissionItem;

    /// <summary>Full permission is on in the window's folder: every readable tool call's question is answered yes by the window itself, and said (FR-14.7).</summary>
    private bool FullPermissionOn => _fullPermissionIn is { } given && _folder is { } folder && string.Equals(given.TrimEnd('\\', '/'), folder.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase);

    /// <summary>How many questions Claude Code asked in this run: for Say the event sources and the diagnostics.</summary>
    private int _streamAsked;

    /// <summary>The starts of the stream in the life of the window, and its stops (the interrupt and Forget this folder's trust among them while no Claude Code is up): a start that waited for the session's file, or for the consent file to take the folder's yes, is over when this has changed meanwhile.</summary>
    private int _streamStarts;

    /// <summary>The window is closing for good (set around the console window's closing, MainForm.PutAway.cs): a stream's Claude Code is then ended at once.</summary>
    private bool _windowCloses;

    /// <summary>Claude runs over its stream (SM-3.5). Everything that asks whether Claude runs asks here.</summary>
    protected override bool ProcessRunning => _stream is not null;

    /// <summary>Called once from the constructor: what the stream's model raises for the stream's own code.</summary>
    private void WireStream()
    {
        // FR-7.3b: a turn the user did not send: one short line by its switch, never interrupting, no sound.
        _model.TurnSelfStarted += () =>
        {
            // The Done and the reply of the turn that just ended come first (SayWhatIsOwed, FR-7.2b).
            SayWhatIsOwed();
            Log.Info("Stream: a turn Claude Code began by itself");
            if (_settings.AnnounceSelfStarted)
            {
                Announce(StreamModel.SelfStartedWords, false);
            }
        };

        // SM-6.2: Claude Code's error names its sign-in: whether it is signed in is asked.
        _model.SignInAsked += () => CheckSignIn(named: true, endCode: null);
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
    private const string SignInWords = "Sign in to Claude Code runs Claude Code's own sign-in, which opens your browser. axChatCloud waits until it ends, at most five minutes; Escape stops waiting. If the browser shows a code to paste, sign in from a terminal instead, with the command claude auth login.";

    /// <summary>
    /// What the window says when Windows would not put Claude Code's sign-in into its job, which ended it (SM-6.2):
    /// only that, since whether Claude Code is signed in is then not known.
    /// </summary>
    private const string SignInNotInJobWords = "Claude Code's sign-in could not be started: " + ChildJob.RefusedWords;

    /// <summary>Why a start that waited for the sign-in did not go on, after "Claude Code was not started: " (SM-6.2).</summary>
    private const string NotSignedInReason = "it is not signed in";

    /// <summary>The same, where the sign-in could not be started (<see cref="SignInNotInJobWords"/>).</summary>
    private const string SignInNotStartedReason = "its sign-in could not be started";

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
    /// and a sign-in after an end starts Claude Code again. Otherwise an end right after the start is said in a notice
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
                    SayStreamFailed("Claude Code ended right after its start", $"Claude Code ended right after it was started (exit code {code}). The conversation shows what it wrote.");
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
    /// <paramref name="notNow"/> with <see cref="NotSignedInReason"/>, and so does a sign-in that ends not signed in or
    /// could not be started, with its own reason. <paramref name="typed"/>: the user's own /login, else Claude Code is
    /// not signed in.
    /// </summary>
    private void AskSignIn(bool typed, Action? then, Action<string>? notNow)
    {
        var notice = Notice.Ask(typed ? "Sign in to Claude Code" : "Claude Code is not signed in", SignInReminder + ".\n" + SignInWords,
            "&Sign in to Claude Code", () => SignIn(then, notNow), "&Not now", notNow is null ? null : () => notNow(NotSignedInReason));
        ShowNotice(typed ? notice : notice.ByItself());
    }

    /// <summary>
    /// Claude Code's sign-in (SM-6.2): <c>claude auth login</c> under its time limit, with a notice whose one button,
    /// Escape, stops waiting; then <c>claude auth status</c>, and "Signed in" or "Not signed in" alone. Signed in,
    /// <paramref name="then"/> runs; not signed in, <paramref name="notSignedIn"/> with <see cref="NotSignedInReason"/>.
    /// Where Windows would not put the sign-in into its job, which ended it, the status is not asked:
    /// <see cref="SignInNotInJobWords"/> is said, and <paramref name="notSignedIn"/> runs with
    /// <see cref="SignInNotStartedReason"/>. One sign-in at a time.
    /// </summary>
    private void SignIn(Action? then, Action<string>? notSignedIn)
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
            "Finish signing in in your browser. axChatCloud waits until Claude Code's sign-in ends, at most five minutes. Escape stops waiting.",
            [new OverlayChoice("&Stop waiting", stop.Cancel, IsDefault: true, IsCancel: true)]);
        ShowNotice(waiting);
        Log.Info("Stream: Claude Code's sign-in started");
        Task.Run(async () =>
        {
            var ended = false;
            var notInJob = false;
            try
            {
                ended = await ClaudeLauncher.SignInAsync(claude, SignInLimit, stop.Token);
            }
            catch (InvalidOperationException)
            {
                // Windows would not put it into its job, and it was ended (ClaudeLauncher.SignInAsync).
                notInJob = true;
            }

            // A sign-in that could not be started leaves whether Claude Code is signed in unknown: not asked.
            var signedIn = !notInJob && await ClaudeLauncher.SignedInAsync(claude, SignInStatusLimit) == true;
            Post(() =>
            {
                _signingIn = null;
                if (ReferenceEquals(Overlay.Shown, waiting))
                {
                    CloseNotice(null);
                }

                if (notInJob)
                {
                    Log.Info("Stream: Claude Code's sign-in was ended: Windows would not put it into its job");
                    Announce(SignInNotInJobWords, true);
                    if (!_windowCloses)
                    {
                        notSignedIn?.Invoke(SignInNotStartedReason);
                    }

                    return;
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
                    notSignedIn?.Invoke(NotSignedInReason);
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
    /// Starts Claude Code over its stream in the project folder (SM-4.1, SM-4.2): the line from the stream's one place,
    /// with Claude Code's questions on the stream itself (SM-7.3), the process over its pipes, and the first request,
    /// whose answer names the permission mode and so lets the window say Ready (SM-4.10). Where it cannot be started,
    /// the reason is a line of the conversation and a plain notice (SM-9.3). The folder, the program and the user's
    /// consent were checked by <see cref="StartClaude"/>.
    /// </summary>
    private void StartStream(string claude)
    {
        var unsavedYes = _unsavedYes;
        _unsavedYes = false;
        // One left by a start overtaken while it read the conversations is over with it, and so is a yes still being
        // written: this start is the one that goes on.
        _unsavedYesWhileReading = false;
        _yesWaiting = null;
        if (_folder is not { } folder)
        {
            return;
        }

        // SM-7.1: Claude Code's own window asks before it works in a folder it has not seen; its stream does not. So
        // the window asks, with no as the default, once for a folder: its yes is remembered for the folder as an
        // agreement in the consent file (CC-D5, bundle AX-11.5a), until the user forgets it. The file is read fresh
        // off the window's thread at every start, the choice of a conversation to resume included: a folder forgotten
        // in another window since this one started is not trusted here, nor any in a file that does not read. The
        // window keeps no copy of it. The one exception is a yes given in this window for this very start that the
        // file did not take (<see cref="_unsavedYes"/>): it was never in the file, so no other window can have taken
        // it back.
        if (unsavedYes)
        {
            StartStreamTrusted(claude, unsavedYes: true);
            return;
        }

        var reading = ++_streamStarts;
        // The read is a link of the chain of consent writes: it comes after every yes, forget and full permission this
        // window asked for before the start, so that a forget followed at once by a restart is never read as trusted.
        // A read that fails trusts nothing, as a file that does not read. The start waits on the file meanwhile, and the
        // working music says so (FR-7.9).
        OnConsentChain(() =>
        {
            // Security rule SR-54: axChatCloud asks whether a folder is trusted before Claude Code first works there.
            var given = FolderTrust.IsTrusted(AppPaths.ConsentFile, folder);
            // FR-14.7: full permission in the folder, read from the same file at the same moment (a start with a yes the
            // file did not take came through this very reading, before its question).
            var full = FullPermission.IsGiven(AppPaths.ConsentFile, folder);
            return (Given: given, Full: full);
        }, (Given: false, Full: false), read =>
        {
            // A stop, a restart or a close while the file was read: this start is over.
            if (reading != _streamStarts || ProcessRunning || _windowCloses)
            {
                return;
            }

            SetFullPermission(read.Full ? folder : null);
            if (read.Given)
            {
                StartStreamTrusted(claude, unsavedYes: false);
            }
            else
            {
                AskStreamTrust(folder);
            }
        }, wait: _consentWait.Begin());
    }

    /// <summary>
    /// The start in a folder trusted for it (<see cref="StartStream"/>): the choice of a conversation when one is asked
    /// for, then the session named, its older part read, and the process. <paramref name="unsavedYes"/> is the yes of
    /// this start that the consent file did not take, carried through the choice and no further.
    /// </summary>
    private void StartStreamTrusted(string claude, bool unsavedYes)
    {
        var model = _model;
        if (_folder is not { } folder)
        {
            return;
        }

        // SM-8.5: a --resume with no id opens Claude Code's own list of conversations, a screen the stream does not
        // have. The window asks with a list of its own first, and the start goes on with the one chosen.
        if (SessionHandover.AsksToChoose(ClaudeArgs))
        {
            // A yes the file did not take goes along with the list, so that it is not asked again when the start goes
            // on with the conversation chosen; any other trust is read again then.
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
                    AskSignIn(typed: false, () => GoOnSignedIn(asking, claude, model, folder), reason =>
                    {
                        _model.AddSystemLine($"Claude Code was not started: {reason}. Press {BundleKeys.Text(AxChatCloudKeys.RestartClaude)} to be asked again.");
                        UpdateStatus();
                    });
                    return;
                }

                StartStreamSignedIn(claude, model, folder);
            });
        });
    }

    /// <summary>The start that waited for the sign-in goes on, unless a stop, a restart or a close came meanwhile.</summary>
    private void GoOnSignedIn(int asking, string claude, StreamModel model, string folder)
    {
        if (asking == _streamStarts && !ProcessRunning && !_windowCloses)
        {
            StartStreamSignedIn(claude, model, folder);
        }
    }

    /// <summary>The start of a Claude Code that is signed in, or not known not to be: the session named, its older part read, and the process.</summary>
    private void StartStreamSignedIn(string claude, StreamModel model, string folder)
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
            StartStreamProcess(claude, model, folder, arguments, null, false);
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
                    StartStreamProcess(claude, model, folder, arguments, entries, true);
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
    /// going on reads the folder's trust again from the consent file, as every start does, unless
    /// <paramref name="unsavedYes"/>: the yes of this start that the file did not take, which is carried to the start
    /// and no further.
    /// </summary>
    private void ChooseConversation(string claude, StreamModel model, string folder, bool unsavedYes)
    {
        var projectFolders = SessionHandover.ProjectFolders(SessionProjectsFolders(), folder);
        var start = ++_streamStarts;
        // The yes is kept in a field while the conversations are read, never in this closure alone, so that a Forget in
        // that moment takes it back.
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
        // The folder's trust is read again from the consent file: one forgotten while the list waited asks again. Only
        // a yes of this start the file did not take is carried, and StartStream clears the flag at once.
        _unsavedYes = unsavedYes;
        StartStream(claude);
    }

    /// <summary>Escape, or the interrupt, on the list of conversations: nothing is started, and the line says how to be asked again.</summary>
    private void ConversationNotChosen()
    {
        StreamConversationChoiceOver();
        _model.AddSystemLine($"No conversation was chosen, so Claude Code was not started. Press {BundleKeys.Text(AxChatCloudKeys.RestartClaude)} to choose again, or {BundleKeys.Text(AxChatCloudKeys.NewSession)} to start another way.");
        UpdateStatus();
    }

    /// <summary>The list of conversations is over: nothing waits, and what the control area showed is closed by the settle.</summary>
    private void StreamConversationChoiceOver()
    {
        _resuming = null;
        MarkWaitOver();
        _model.Answered();
    }

    /// <summary>
    /// The start itself, the session named and its older conversation read (<paramref name="older"/>, null when it was
    /// not to be read or could not be, which <paramref name="olderAsked"/> tells apart): the line, the process, the
    /// first request; then the older conversation, before the run's first line. Claude Code asks its questions on the
    /// stream itself (SM-7.3), so nothing else is opened or written for them.
    /// </summary>
    private void StartStreamProcess(string claude, StreamModel model, string folder, IReadOnlyList<string> arguments, IReadOnlyList<RecordEntry>? older, bool olderAsked)
    {
        // FR-9.7 (docs/axKit/mcp.md MC-6.9): axKit Tools, by their file,
        // in every window while the user has them on, unless the user's own Claude Code configuration names the
        // server already (AxKitToolsArguments decides). A line cmd.exe would refuse because
        // of the file's path starts without the tools rather than not at all.
        var toolsFile = AxKitToolsArguments().Count > 0 ? AppPaths.McpClaudeConfigFile : null;
        var line = ClaudeLauncher.BuildCommandLine(claude, ClaudeCodeStream.StartArguments(_options.Model, arguments, toolsFile));
        if (toolsFile is not null && line.Refusal is { } toolsRefusal)
        {
            Log.Error("Claude Code started without axKit Tools: " + toolsRefusal);
            toolsFile = null;
            line = ClaudeLauncher.BuildCommandLine(claude, ClaudeCodeStream.StartArguments(_options.Model, arguments));
        }

        if (line.Refusal is { } refusal)
        {
            // FR-1.2: npm's claude.cmd runs through cmd.exe, and an argument cmd.exe would act on is refused.
            StreamNotStarted("Claude Code was not started. " + refusal);
            return;
        }

        // What the reader's thread and the end hand the window: one post for a burst, in the order they came, the
        // end last. A line is read down on the reader's thread, so that nothing of its text reaches this one.
        var inbox = new List<(StreamLine? Line, int ExitCode)>();
        var posted = false;
        StreamHost? host = null;
        try
        {
            host = StreamHost.Start(new StreamHostOptions(line, folder, ClaudeLauncher.BuildEnvironment()), Received, code => Hand((null, code)));
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or ArgumentException or IOException)
        {
            Log.Error("Claude could not be started over its stream", ex);
            StreamNotStarted("Claude could not be started: " + ex.Message);
            return;
        }

        // Nothing of the line but its program is logged (bundle AX-5.1a): neither the session's id (--resume <id>) nor
        // anything else it carries.
        Log.Info($"Started {LogNames.StartLine(line.CommandLine)} (pid {host.ProcessId}) in {LogNames.Folder(folder)}, over its stream");
        KeepFilesOutOfGit();
        model.WorksIn(folder);
        _stream = host;
        _streamStartedAt = Environment.TickCount64;
        _streamLines = 0;
        _streamUnknown = 0;
        _streamAsked = 0;
        _streamSignInOffered = false;
        if (toolsFile is not null)
        {
            Log.Info("Stream: axKit Tools are given to Claude Code");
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
        if (olderAsked)
        {
            // In this same turn of the window's thread, before any line of the new run can be handed over, and after
            // the run's start, so that nothing of it is spoken (the window speaks from Ready on).
            ShowStreamOlder(model, older);
        }

        // FR-14.7: said once at each start in a folder with full permission, and kept in the conversation after its
        // older part, so that no start in such a folder goes unheard.
        if (FullPermissionOn)
        {
            Log.Info("Stream: full permission is on in the folder");
            _model.AddSystemLine(FullPermissionOnWords);
            Announce(FullPermissionOnWords, false);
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
                // A question of Claude Code's, or one it takes back, in its place among the lines (SM-7.3): after
                // every line before it has been taken.
                if (read.Has(StreamKind.Asked))
                {
                    StreamAsked(read);
                }
                else if (read.Parts.FirstOrDefault(part => part.Kind == StreamKind.AskWithdrawn) is { } withdrawn)
                {
                    StreamAskWithdrawn(withdrawn.Text);
                }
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
    private string NextStreamRequest() => "axchatcloud-" + (++_streamRequest).ToString(System.Globalization.CultureInfo.InvariantCulture);

    // ---- what the window sends over the stream (SM-5): one method for each of the window's ways to write ----

    /// <summary>
    /// What a slash command Claude Code has only in its interactive mode says over the stream when axKit has no way of
    /// its own for it (SM-5.7, SM-5.8): one sentence, the same for all, "/hooks is not yet supported in axKit".
    /// </summary>
    private void SayNotWithStream(string item) => Announce(EventKind.NotWithSource, $"{item} is not yet supported in axKit", true);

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
    /// A <c>!</c> line, and a name the run takes as no command, are held once (<see cref="_keptMessage"/>): the same text
    /// sent again goes, to Claude as a message, which is what the stream makes of both.
    /// </summary>
    private bool StreamHolds(string text)
    {
        var model = _model;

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

    /// <summary>A message or a slash command (SM-5.1, SM-5.5): one line, written whole, with the id the caller gave the model's <c>Send</c> too (SM-5.10); its block is the model's, made by that <c>Send</c>.</summary>
    private void StreamMessage(string text, string id) => _stream?.Write(ClaudeCodeStream.UserLine(text, id));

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
            // No Claude Code is up: a start under way (the consent file's read or write, the sign-in's check, the
            // older conversation's read) ends here as a stop ends it, its ticket moved and a folder's yes still being
            // written taken back (SM-7.1), so that nothing starts after the words of a stopped Claude, which are then
            // true.
            _yesWaiting = null;
            _unsavedYesWhileReading = false;
            _streamStarts++;
            Refuse(ClaudeStopped);
            return;
        }

        if (_asking is { } asking)
        {
            // On a waiting question the interrupt is no to the whole of it; the turn goes on, and an interrupt
            // after that ends it. A no is an answer too: the user's alone, the door saying why in a tool's run.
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

        // The key is acknowledged at once, before Claude Code's end line brings "Interrupted": the words only, never
        // interrupting, held by the switch that holds "Interrupted" (FR-7.3a).
        if (_settings.AnnounceClaudeNotices)
        {
            Announce(StreamModel.InterruptingWords, false);
        }

        host.Write(ClaudeCodeStream.InterruptLine(NextStreamRequest()));
    }

    /// <summary>
    /// The next permission mode (SM-5.4): the request that sets the mode after the one in force, in Claude Code's own
    /// round (<see cref="ClaudeCodeStream.NextMode"/>). Claude Code answers with the new mode, which the model
    /// announces in Claude Code's words for it (<see cref="ClaudeCodeStream.ModeWords"/>).
    /// </summary>
    private void StreamNextMode() => StreamSetMode(null);

    /// <summary>
    /// What Next permission mode sends, as the question for a run through axKit Tools says it (docs/axKit/mcp.md MC-7.3a): the
    /// request that sets the mode after the one in force, named in Claude Code's words; nothing while Claude Code is
    /// stopped or has named no mode, as <see cref="StreamSetMode"/> then sends nothing.
    /// </summary>
    private AxKit.Core.Mcp.RunPayload NextModePayload() =>
        AxKit.Core.Mcp.RunPayload.Of(_stream is null || _model.ModeName.Length == 0
            ? "nothing: Claude Code is stopped or has not named its permission mode yet"
            : "a request that moves Claude Code to its next permission mode, " + ClaudeCodeStream.ModeWords(ClaudeCodeStream.NextMode(_model.ModeName, _model.ModesSeen)));

    /// <summary>The request that sets <paramref name="mode"/>, or the next mode when null (a typed /plan names plan, FR-16.7); the mode in force already is said again.</summary>
    private void StreamSetMode(string? mode)
    {
        var model = _model;
        if (_stream is not { } host)
        {
            Refuse(ClaudeStopped);
            return;
        }

        if (model.ModeName.Length == 0)
        {
            Refuse("Claude Code has not named its mode yet");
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
        // conversation (SM-8.5): its list goes, and so does a yes the consent file did not take that the reading
        // carried, and a folder's yes still being written (SM-7.1).
        _streamStarts++;
        _unsavedYesWhileReading = false;
        _yesWaiting = null;
        // Nothing waits on the consent file any more: the working music of such a wait ends here (the caller's
        // StopProcess updates the music), and a link's answer that comes later changes nothing of it.
        _consentWait.Forget();
        if (_resuming is not null)
        {
            StreamConversationChoiceOver();
        }

        if (_stream is not { } host)
        {
            return;
        }

        _stream = null;
        // A question that waited ends with its Claude Code, unanswered, and the window no longer shows it.
        _asking = null;
        _choosing = null;
        _askedId = null;
        _askedWaiting.Clear();
        // The yeses given for this session end with its Claude Code (FR-14.6): a restart, New session, a sign-in's
        // restart, a folder changed, Claude Code ended, the window closed.
        _sessionYes.Clear();
        // A question whose full permission was still being read went with the process that asked it.
        _fullPermissionReads.Clear();
        _model.Answered();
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
        // Security rule SR-54: axChatCloud asks whether a folder is trusted before Claude Code first works there.
        ShowNotice(Notice.Ask("Start Claude Code in this folder?",
            "Claude Code's own window asks before it works in a folder it has not seen. Over its stream it does not ask, so axChatCloud asks for it. "
            + "A folder's own settings can name programs that Claude Code then runs by itself. "
            + $"Start Claude Code in {PathName.Of(folder)} only if you trust what is in that folder. Your yes is remembered for this folder; Claude Code, Forget this folder's trust, takes it back.\n{folder}",
            "&Start Claude Code", () =>
            {
                // The yes is an agreement in the consent file (bundle AX-11.5a), written off the window's thread on the
                // one chain of the window's consent work (OnConsentChain), after a forget or a full permission asked
                // before it, and the start begins only once the file took it or refused it: the start reads the file
                // afresh. The notice closed as its button was chosen, so a second Enter gives no second yes. While it
                // is written the yes waits in a field (_yesWaiting), never in the write's continuation alone: Forget
                // this folder's trust, a stop and the interrupt take it back there, and the ticket ends this start
                // when a restart or another start comes meanwhile (each moves _streamStarts), and so do a folder
                // changed and a window closing. One the file did not take is said, only when its start goes on, and
                // counts for this start alone: the start goes on without reading the file, which would ask once more
                // without end. Any later start reads the file afresh (StartStream clears the flag; so does the finally,
                // for a start that ended or threw before StartStream). A start that waits on the choice of a
                // conversation carries it in _resuming instead. A yes the file took is read from it by the start, as
                // any trust is. The start waits on the write meanwhile, and the working music says so (FR-7.9) through
                // the start's own read after it, as one sound.
                var yes = ++_streamStarts;
                _yesWaiting = yes;
                OnConsentChain(() => FolderTrust.Trust(AppPaths.ConsentFile, folder, BundleInfo.Version, DateTime.Now), false, kept =>
                {
                    var live = _yesWaiting == yes && yes == _streamStarts && !ProcessRunning && !_windowCloses && string.Equals(_folder, folder, StringComparison.Ordinal);
                    if (_yesWaiting == yes)
                    {
                        _yesWaiting = null;
                    }

                    if (!live)
                    {
                        return;
                    }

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
                }, wait: _consentWait.Begin());
            },
            "&Do not start", () =>
            {
                _model.AddSystemLine($"Claude Code was not started in this folder. Press {BundleKeys.Text(AxChatCloudKeys.RestartClaude)} to be asked again.");
                UpdateStatus();
            },
            cancelIsDefault: true).ByItself());

    /// <summary>
    /// The user's yes to the folder for the start that runs now could not be written into the consent file: it
    /// carries this start, through the choice of a conversation, and nothing later. True only then; a trust the file
    /// holds is read from it at each start (<see cref="StartStream"/>).
    /// </summary>
    private bool _unsavedYes;

    /// <summary>
    /// The same yes while the folder's conversations are read for the choice (<see cref="ChooseConversation"/>), until
    /// the list is shown and carries it in <see cref="_resuming"/>: kept here and not in the reading's closure, so that
    /// Forget this folder's trust in that moment takes it back.
    /// </summary>
    private bool _unsavedYesWhileReading;

    /// <summary>
    /// The folder's yes while the consent file is being written (<see cref="AskStreamTrust"/>), by the ticket of its
    /// start; null when none waits. Kept here and not in the write's continuation alone, so that Forget this folder's
    /// trust, a stop (<see cref="StopStream"/>), another start (<see cref="StartStream"/>) and the interrupt
    /// (<see cref="StreamInterrupt"/>) take it back: the write's return then starts nothing.
    /// </summary>
    private int? _yesWaiting;

    /// <summary>
    /// Claude Code, Forget this folder's trust (CC-D5): the window's folder asks again before Claude Code starts in it over
    /// its stream. The agreement is asked of the consent file as it is now and taken back there, off the window's
    /// thread: a folder trusted in another window since is forgotten, one forgotten there is said to be not trusted. A
    /// yes of this start the file did not take is taken back as well, on the window's thread before the file is asked,
    /// and a start under way while no Claude Code is up ends here. Full permission in the folder is taken back with the trust it rests on (FR-14.7), and the words say so.
    /// </summary>
    private void ForgetFolderTrust()
    {
        if (_folder is not { } folder)
        {
            Refuse("No folder is open");
            return;
        }

        // A yes of this start that the consent file did not take, carried while the list of conversations waits, is
        // taken back here too, so that the choice asks again (otherwise it would be said "not trusted" and the choice
        // would then start without asking).
        // So is one while the conversations are still being read, which the reading's continuation takes from its
        // field, and a yes still being written (SM-7.1), whose return then starts nothing.
        var carried = _unsavedYes || _unsavedYesWhileReading || _resuming is { UnsavedYes: true } || _yesWaiting is not null;
        _unsavedYes = false;
        _unsavedYesWhileReading = false;
        _yesWaiting = null;
        // A start under way with no Claude Code up yet (the consent file's read, the sign-in's check, the older
        // conversation's read) ends here as a stop ends it, so that Claude Code never starts in a folder whose trust
        // was just taken back; the next start asks. A Claude Code that runs goes on, and its ticket is left alone.
        if (!ProcessRunning)
        {
            _streamStarts++;
        }

        if (_resuming is { } resuming)
        {
            _resuming = (resuming.Choice, resuming.Claude, false);
        }

        // Full permission rests on the folder's trust and goes with it (FR-14.7): off in this window at once, and taken
        // back in the file after the writes of it already asked for, so that the stronger yes never outlives the weaker.
        var hadFull = FullPermissionOn;
        if (hadFull)
        {
            SetFullPermission(null);
        }

        // On the chain of consent work, after the writes already asked for. A link that fails is said as a forget the
        // file did not take, the truth of it.
        OnConsentChain(() =>
        {
            var trusted = FolderTrust.IsTrusted(AppPaths.ConsentFile, folder);
            var forgotten = trusted && FolderTrust.Forget(AppPaths.ConsentFile, folder);
            var full = hadFull || FullPermission.IsGiven(AppPaths.ConsentFile, folder);
            var fullKept = full && !FullPermission.Withdraw(AppPaths.ConsentFile, folder);
            return (Trusted: trusted, Forgotten: forgotten, Full: full, FullKept: fullKept);
        }, (Trusted: true, Forgotten: false, Full: hadFull, FullKept: hadFull), done =>
        {
            // A full permission whose write was asked before this forget came back on just before it (the chain answers
            // in order): the forget is the later word, so it is off in this window now too, not only at the next
            // question's read of the file.
            if (FullPermissionOn && string.Equals(_folder, folder, StringComparison.Ordinal))
            {
                SetFullPermission(null);
            }

            var (trusted, forgotten, full, fullKept) = done;
            var fullWords = !full ? string.Empty
                : fullKept ? ". Full permission there could not be taken back: the consent file could not be written"
                : ". Full permission there is off too";
            if (!trusted && carried)
            {
                Announce($"Trust of {PathName.Of(folder)} forgotten: Claude Code asks again before it starts there over its stream" + fullWords, true);
                return;
            }

            if (!trusted && full)
            {
                Announce($"{PathName.Of(folder)} is not trusted" + fullWords, true);
                return;
            }

            if (!trusted)
            {
                Refuse($"{PathName.Of(folder)} is not trusted: Claude Code asks before it starts there over its stream");
                return;
            }

            // A forget the file did not take is never said as done, since the next start reads the file and trusts
            // the folder all the same.
            Announce((forgotten
                ? $"Trust of {PathName.Of(folder)} forgotten: Claude Code asks again before it starts there over its stream"
                : $"Trust of {PathName.Of(folder)} not forgotten: the consent file could not be written") + fullWords, true);
        });
    }

    /// <summary>
    /// A question of Claude Code's came on the stream (SM-7.3), on the window's thread, after every line before it: read
    /// down in Claude Code's one place, made a question as the window asks one (SM-7.4, SM-7.5), and handed to the
    /// model, from where the control area shows it by the window's own code (SM-4.7). One at a time: another waits
    /// its turn. A question that cannot be read is answered no, in words that say the user was not asked, and a line
    /// of the conversation says so; the window's own list of a value, if one shows, stays as it is. Nothing of a
    /// question, a reason or a rule is logged.
    /// </summary>
    private void StreamAsked(StreamLine line)
    {
        var model = _model;
        if (line.Parts.FirstOrDefault(part => part.Kind == StreamKind.Asked) is not { } asked)
        {
            return;
        }

        if (_asking is not null)
        {
            _askedWaiting.Enqueue(line);
            return;
        }

        _streamAsked++;
        if (line.Ask is not { } ask)
        {
            // Not the words of a refusal: the user refused nothing (otherwise Claude would be told "The user
            // refused this tool call").
            Log.Info("Stream: a question of Claude Code's could not be read and was answered no");
            WriteAnswer(asked.Text, ClaudeCodeStream.DenyAnswer(ClaudeCodeStream.NotReadWords));
            _model.AddSystemLine("Claude Code asked for something axChatCloud could not read, so it was not allowed. You were not asked.");
            return;
        }

        var asking = new StreamAsking(ask, _folder);
        if (AllowedUnasked(line, asked.Text, asking))
        {
            return;
        }

        // What Claude Code asks goes before the window's own list of a value, which closes unanswered: an answer to
        // the one must never be taken for the other (the list's own answers are bound to what it was shown for,
        // StillAsked). Only once the question is read: one that is not read leaves the list as it was.
        _choosing = null;
        _asking = asking;
        _askedId = asked.Text;
        Log.Info($"Stream: Claude Code asks {(ask.IsQuestion ? "a question of Claude's own" : _asking.IsPlan ? "for the approval of Claude's plan" : ask.HookAsks ? "about a tool call, as a hook makes it" : "about a tool call")}"
            + (_asking.OffersLasting ? ", with a lasting yes of its own suggested" : string.Empty)
            + (_asking.LastingWithheld is { } withheld ? $"; Claude Code's own lasting yes not offered: {withheld}" : string.Empty));
        model.Ask(_asking.Current);
    }

    /// <summary>What the line of a tool call the window allowed by the user's yes for this session starts with, the call's core words after it (FR-14.6).</summary>
    private const string AllowedForSessionWords = "Allowed without asking, as you said for this session: ";

    /// <summary>The same for a tool call allowed by full permission in the folder (FR-14.7).</summary>
    private const string AllowedByFullPermissionWords = "Allowed without asking, full permission is on: ";

    /// <summary>What the window says once as it starts Claude Code in a folder with full permission (FR-14.7).</summary>
    private const string FullPermissionOnWords = "Full permission is on in this folder.";

    /// <summary>What the window says when the consent file no longer holds the full permission it started with (FR-14.7): taken back in another window or in the file.</summary>
    private const string FullPermissionGoneWords = "Full permission is off in this folder: it was taken back outside this window. Claude Code's permission questions are asked again.";

    /// <summary>
    /// The ids of the questions whose full permission is being read from the consent file (<see cref="AllowedUnasked"/>).
    /// One that Claude Code takes back meanwhile leaves the set, and a stop of the stream empties it, so that the
    /// reading's return answers nothing that is no longer asked.
    /// </summary>
    private readonly HashSet<string> _fullPermissionReads = [];

    /// <summary>
    /// The window's own yes (SPEC.md FR-14.6, FR-14.7; the maintainer's decision of 2026-12-18), before anything of the
    /// question is shown: a tool call's question that the user's yes for this session or full permission in the folder
    /// covers is answered with what Yes, once gives, and its line is written into the conversation and said, by its
    /// switch (<see cref="AllowUnasked"/>). True when the question is taken here and not to be shown. Never a question
    /// of Claude's own or a plan, never a call the window always asks about (<see cref="StreamAsking.AlwaysAsked"/>: a
    /// place in axKit's own folders, where the agreement itself is kept), and never one that could not be read, which
    /// the caller has answered no already. Full permission is the consent file's word at this very use, read off the
    /// window's thread (bundle AX-11.5a, security record SR-53): the window's copy only says whether to read, so that
    /// a yes taken back in another window or in the file stops here at the next question, which is then asked as ever
    /// (<see cref="FullPermissionRead"/>). Nothing of the question is logged.
    /// </summary>
    private bool AllowedUnasked(StreamLine line, string requestId, StreamAsking asking)
    {
        // Security rule SR-103: The window answers a permission question of Claude Code's yes by itself only for what the user said yes to.
        if (!asking.IsToolCall || asking.AlwaysAsked)
        {
            return false;
        }

        if (_sessionYes.Covers(asking.Ask))
        {
            AllowUnasked(requestId, asking, full: false);
            return true;
        }

        if (!FullPermissionOn || _folder is not { } folder)
        {
            return false;
        }

        // Read on the chain of consent work, after every write of it this window asked for before the question: a
        // withdrawal still on its way to the file is never overtaken. A read that fails gives nothing. Its answer is
        // for this run alone (run, the host the answer is written on): a later run's question with the same id is
        // never answered by it. The question waits on the file meanwhile, and the working music says so (FR-7.9).
        var run = _stream;
        _fullPermissionReads.Add(requestId);
        OnConsentChain(() => FullPermission.IsGiven(AppPaths.ConsentFile, folder), false, given => FullPermissionRead(line, requestId, asking, run, given), wait: _consentWait.Begin());
        return true;
    }

    /// <summary>
    /// The consent file's word on full permission came back for one question (<see cref="AllowedUnasked"/>), on the
    /// window's thread: still given and still on in this window, the call is allowed; otherwise the question is asked
    /// as ever, and a yes the file no longer holds is off in this window from now on, said once. Nothing happens for
    /// a question Claude Code took back meanwhile or whose Claude Code stopped: <paramref name="run"/>, the host it was
    /// asked on, is no longer the one that runs, whatever the ids of the questions are.
    /// </summary>
    private void FullPermissionRead(StreamLine line, string requestId, StreamAsking asking, StreamHost? run, bool given)
    {
        if (run is null || !ReferenceEquals(run, _stream) || !_fullPermissionReads.Remove(requestId))
        {
            return;
        }

        if (given && FullPermissionOn)
        {
            AllowUnasked(requestId, asking, full: true);
            return;
        }

        if (FullPermissionOn)
        {
            Log.Info("Stream: the consent file no longer holds full permission for the folder; it is off in this window");
            SetFullPermission(null);
            _model.AddSystemLine(FullPermissionGoneWords);
            Announce(FullPermissionGoneWords, false);
        }

        // Asked as every question is, behind one that is shown meanwhile; it was counted when it came.
        _streamAsked--;
        StreamAsked(line);
    }

    /// <summary>The one place the window answers a tool call's question yes by itself: what Yes, once gives, then the line, written into the conversation always and said by its switch.</summary>
    private void AllowUnasked(string requestId, StreamAsking asking, bool full)
    {
        WriteAnswer(requestId, ClaudeCodeStream.AllowAnswer(asking.Ask.Input));
        Log.Info(full ? "Stream: a tool call was allowed without asking, as full permission is on" : "Stream: a tool call was allowed without asking, by the user's yes for this session");
        var line = (full ? AllowedByFullPermissionWords : AllowedForSessionWords) + (asking.Current.Core ?? asking.Ask.Tool);
        _model.AddSystemLine(line);
        if (_settings.AnnounceAllowedUnasked)
        {
            Announce(line, false);
        }
    }

    /// <summary>
    /// The window's knowledge of full permission changed (FR-14.7): the folder it is given in, or null; the menu's check
    /// and the status bar follow it.
    /// </summary>
    private void SetFullPermission(string? folder)
    {
        _fullPermissionIn = folder;
        if (_fullPermissionItem is { } item)
        {
            item.Checked = FullPermissionOn;
        }

        UpdateStatus();
    }

    /// <summary>
    /// Claude Code, Full permission in this folder (FR-14.7): on, after its question, where No is the first answer, Enter
    /// and Escape; off at once, without a question. The window stops answering by itself the moment it is switched off,
    /// before the consent file is written; on, it answers by itself only once the file took the yes. Never through axKit
    /// Tools (the item is withheld).
    /// </summary>
    private void ToggleFullPermission()
    {
        if (_folder is not { } folder)
        {
            Refuse("No folder is open");
            return;
        }

        if (FullPermissionOn)
        {
            SetFullPermission(null);
            OnConsentChain(() => FullPermission.Withdraw(AppPaths.ConsentFile, folder), false, withdrawn => Announce(withdrawn
                ? "Full permission off: Claude Code's permission questions are asked again"
                : "Full permission off in this window, but the consent file could not be written: it is on again at the next start", true));
            return;
        }

        // Security rule SR-103: The window answers a permission question of Claude Code's yes by itself only for what the user said yes to.
        // No first, Enter and Escape no, and no answer with a letter, so that a word typed in a hurry gives nothing
        // (as SR-39 holds for a run asked through axKit Tools). Held by time as a notice that arrived by itself is: an
        // extra sensitive question is never answered by the keys that opened it.
        ShowNotice(new Notice(
            AiCaution.ExtraSensitive + "Give full permission in this folder?",
            AiCaution.ExtraCare + "\n" + AiCaution.FullPermission(StreamAsking.Who) + "\n" + folder,
            [
                new OverlayChoice(FullPermissionNo, () => Announce("Full permission not given", false), IsDefault: true, IsCancel: true),
                new OverlayChoice(FullPermissionYes, () => GiveFullPermission(folder)),
            ]));
    }

    /// <summary>The answers of the question of full permission, in their order, without a letter (FR-14.7).</summary>
    private const string FullPermissionNo = "No";
    private const string FullPermissionYes = "Give full permission";

    /// <summary>
    /// The window's work on the consent file: its writes (the folder's yes, its forgetting, full permission on and off),
    /// one after another in the order the user gave them, and the reads that must come after them (a start's trust and
    /// full permission, full permission before each question), all off the window's thread, so that a forget never
    /// overtakes a yes asked before it, a start never reads a trust a forget is still taking back, and the stronger yes
    /// never outlives the weaker.
    /// </summary>
    private Task _consentWrites = Task.CompletedTask;

    /// <summary>
    /// One link of <see cref="_consentWrites"/>: <paramref name="work"/> after every link asked before it, on the pool,
    /// then <paramref name="done"/> on the window's thread with its answer (<see cref="ConsoleForm.Post"/>, which drops it
    /// once the window is gone). A link whose work throws answers <paramref name="failed"/>, which each caller chooses so
    /// that its existing words say what is true (not kept, not forgotten, not trusted, not given), and the log says the
    /// kind of the failure alone; the chain goes on with the next link.
    /// </summary>
    private void OnConsentChain<T>(Func<T> work, T failed, Action<T> done) =>
        _consentWrites = _consentWrites.ContinueWith(_ =>
        {
            T answer;
            try
            {
                answer = work();
            }
            catch (Exception ex)
            {
                Log.Error($"Stream: a read or a write of the consent file failed: {ex.GetType().Name}");
                answer = failed;
            }

            Post(() => done(answer));
        }, TaskScheduler.Default);

    /// <summary>
    /// The links of the chain a start of Claude Code or one of its questions waits on, while they are out (SPEC.md
    /// FR-7.9, the maintainer's answer of 2026-12-22: the working sound while it waits): the working music plays from
    /// the moment such a link is asked until its answer has been handled, however it ends (the file written, the
    /// write failed), and stops when Claude Code is let go of (<see cref="StopStream"/>: a stop, a restart, the window
    /// closing). No timer: a wait too short to notice is too short to hear.
    /// </summary>
    private readonly ConsentWait _consentWait = new();

    /// <summary>The music plays while a start or a question waits on the consent file (<see cref="_consentWait"/>), whether Claude Code runs or not.</summary>
    protected override bool WaitsOnItsOwnWork => _consentWait.Waiting;

    /// <summary>
    /// A link a start or a question waits on: one link of the chain, as the link above, counted as the wait
    /// <paramref name="wait"/> (the caller's <c>_consentWait.Begin()</c>, as it asks for the link), with the working
    /// music from now until <paramref name="done"/> has run. The wait ends after the answer is handled, so that a yes's
    /// write followed by its start's read is one sound, never stopped and started again between them.
    /// </summary>
    private void OnConsentChain<T>(Func<T> work, T failed, Action<T> done, int wait)
    {
        UpdateMusic();
        OnConsentChain(work, failed, answer =>
        {
            try
            {
                done(answer);
            }
            finally
            {
                if (_consentWait.End(wait))
                {
                    UpdateMusic();
                }
            }
        });
    }

    /// <summary>The yes of Full permission in this folder: kept in the consent file off the window's thread, and on only once the file took it (FR-14.7).</summary>
    private void GiveFullPermission(string folder) =>
        OnConsentChain(() => FullPermission.Give(AppPaths.ConsentFile, folder, BundleInfo.Version, DateTime.Now), false, kept =>
        {
            if (!kept)
            {
                Announce("Full permission not given: the consent file could not be written", true);
                return;
            }

            SetFullPermission(folder);
            Announce($"Full permission on in {PathName.Of(folder)}: Claude Code's permission questions are answered yes without asking you", true);
        });

    /// <summary>
    /// Claude Code, Forget this session's remembered answers (FR-14.6): every yes for this session forgotten, so that
    /// Claude Code's questions are asked again; how many is said.
    /// </summary>
    private void ForgetSessionAnswers()
    {
        var count = _sessionYes.Clear();
        Announce(count switch
        {
            0 => "No answers are remembered for this session",
            1 => "1 remembered answer forgotten: its questions are asked again",
            _ => $"{count} remembered answers forgotten: their questions are asked again",
        }, true);
    }

    /// <summary>
    /// The one way an answer reaches Claude Code: the line that answers its request, by the request's id (SM-7.3), on
    /// the stream of the Claude Code that runs. The answer is <see cref="ClaudeCodeStream"/>'s or
    /// <see cref="StreamAsking"/>'s; nothing of it is logged.
    /// </summary>
    private void WriteAnswer(string requestId, string answer) => _stream?.Write(ClaudeCodeStream.AnswerLine(requestId, answer));

    /// <summary>
    /// Claude Code took a question back (SM-7.3; measured: on an interrupt while it waits): the one shown is closed
    /// unanswered, with a line of the conversation, and the next that waits is asked; one that still waited its turn
    /// is dropped. An id that is no question's changes nothing.
    /// </summary>
    private void StreamAskWithdrawn(string requestId)
    {
        if (_asking is not null && _askedId == requestId)
        {
            Log.Info("Stream: Claude Code took back the question it asked");
            _asking = null;
            _askedId = null;
            // The place the user was on in its list is forgotten, so that the next question, even one with the same
            // answers and core, starts on No and never on the yes the user rested on (AnswerTheUserIsOn).
            _questionList = null;
            MarkWaitOver();
            // A question that waited behind the message unseen (D33, Arrival) ends with the words a question the area
            // showed ends with when Claude closes it: "Question closed", by its switch, and the line below. A message
            // owed a send behind the question shown is kept in the field.
            var waited = _questionWait.Waiting;
            EndWait(QuestionWaitEnd.TakenBack);
            OwedKept();
            _model.Answered();
            _model.AddSystemLine("Claude Code took its question back, so nothing was answered.");
            if (waited && _settings.AnnounceQuestionClosed)
            {
                Announce("Question closed", false);
            }

            AskNextWaiting();
            return;
        }

        // One whose full permission is still being read: the reading's return finds it gone and answers nothing.
        if (_fullPermissionReads.Remove(requestId))
        {
            Log.Info("Stream: Claude Code took back a question before the window answered it by itself");
            return;
        }

        var waiting = _askedWaiting.ToList();
        if (waiting.RemoveAll(line => line.Parts.Any(part => part.Kind == StreamKind.Asked && part.Text == requestId)) > 0)
        {
            Log.Info("Stream: Claude Code took back a question that waited its turn");
            _askedWaiting.Clear();
            waiting.ForEach(_askedWaiting.Enqueue);
        }
    }

    /// <summary>The next question that waits is asked; one that cannot be read asks nothing, and the one after it has its turn (otherwise it would wait for the next answer, which never comes).</summary>
    private void AskNextWaiting()
    {
        while (_asking is null && _askedWaiting.Count > 0)
        {
            StreamAsked(_askedWaiting.Dequeue());
        }
    }

    /// <summary>
    /// The user's answer to what Claude Code asks (SM-5.2): the key of an answer, several keys, or their own words
    /// after Other; or the key of the window's own list of a value (SM-5.5).
    /// </summary>
    private void StreamAnswer(string given)
    {
        // What Claude Code asks is the user's to answer, never a run through axKit Tools, allowed or not: nothing of
        // the question moves, and the door has said why.
        if (ToolDoor.QuestionCheck() is not null)
        {
            return;
        }

        if (_asking is { } asking)
        {
            // A yes that stops the asking for a tool leaves its line in the conversation, where it can be found again.
            var standing = asking.StandingWords(given);
            // The window's yes for the session (FR-14.6), asked before the answer moves the question on.
            var forSession = asking.GivesSessionYes(given);
            var answer = asking.Answer(given);
            if (answer is not null)
            {
                // Claude's own questions answered as a whole: their record in the conversation, as Claude Code's screen prints it.
                _model.AddAnswerRecord(asking.AnswerRecord);
            }

            if (answer is not null && forSession && _askedId is not null)
            {
                // Remembered in this window's memory alone, before the answer goes, so that the next question it
                // covers, which can follow at once (AskNextWaiting), is allowed without asking.
                _sessionYes.Add(asking.Ask);
            }

            if (StreamAnswered(asking, answer))
            {
                // The user's own answer is written: a message owed a send follows once nothing waits (D33, Arrival).
                _questionWait.AnswerWritten();
            }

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
            var id = ClaudeCodeStream.NewMessageId();
            _model.Send(command, id);
            _messageSent = true;
            StreamMessage(command, id);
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
            var answer = asking.Escape();
            if (answer is not null)
            {
                // A no to the whole question, "Cancelled": an end, not an answer, so a message owed a send is kept
                // in the field, as at the interrupt's no (D33, Arrival).
                OwedKept();
            }

            StreamAnswered(asking, answer);
            return;
        }

        // Escape with no question of Claude's asked (the moment after the user's answer and before the settle, the
        // window's own list): an end of his, so a message owed a send is kept in the field (D33, Arrival).
        OwedKept();
        if (_choosing is not null)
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
        var model = _model;
        // A list of the window's own never takes the place of a request that waits unanswered (ConversationForm's one guard).
        if (OwnListRefused() || _asking is not null)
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

        // A list of the window's own opened by the user ends a message's owing (the moment after his answer and before
        // the settle): whatever it ends in, nothing is sent after it; the text stays in the field (D33, Arrival).
        OwedKept();
        _choosing = choice;
        UserActedNow();
        model.Ask(choice.Question);
    }

    /// <summary>The window's own list of a value is over: nothing waits, and what the control area showed is closed by the settle.</summary>
    private void StreamChoiceOver()
    {
        _choosing = null;
        MarkWaitOver();
        _model.Answered();
    }

    /// <summary>
    /// After an answer or an Escape: with an answer, it goes back to Claude Code, nothing waits any more and the next
    /// question that came meanwhile is asked; without one, the model is told what is asked now, the next of Claude's
    /// questions or the user's own words. True only when an answer's line was written.
    /// </summary>
    private bool StreamAnswered(StreamAsking asking, string? answer)
    {
        // The one caller of WriteAnswer for the user's answer: the question's door again, so that no way to it (an
        // Escape too) answers in a run through axKit Tools.
        if (ToolDoor.QuestionCheck() is not null)
        {
            return false;
        }

        var model = _model;
        if (_askedId is not { } requestId)
        {
            return false;
        }

        if (answer is null)
        {
            // The model is asked anew, under a new number: what the control area shows is over, so that the settle
            // shows and binds what is asked now even when it reads the same (two questions of one call with the same
            // text and answers; otherwise the first one's list would stay, and Enter there would answer nothing).
            MarkWaitOver();
            if (asking.WordsPrompt is { } prompt)
            {
                model.AskWords(prompt);
            }
            else
            {
                model.Ask(asking.Current);
            }

            return false;
        }

        WriteAnswer(requestId, answer);
        _asking = null;
        _askedId = null;
        // What Claude Code asks next is a new request, also when it reads as the one just answered (two calls of one
        // tool about one file, tens of milliseconds apart): what the control area still shows is over, so that the
        // settle shows and says the next question afresh, with its list on No. Without this the old list would stay,
        // on the answer just given, and nothing would be said.
        MarkWaitOver();
        model.Answered();
        AskNextWaiting();
        return true;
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
    /// Claude Code ended by itself, every line it wrote before that taken: the process is stopped as any other, the
    /// model's run is over (a message it never took up goes on record with its line, and nothing of the run carries
    /// into a start that does not go through <see cref="Relaunch"/>, such as the one after a sign-in), what it wrote as
    /// errors on its way out is shown, the window says that Claude stopped, and an end right after the start is said in
    /// a notice (SM-9.3).
    /// </summary>
    private void StreamEnded(StreamHost host, int code)
    {
        // For the user's eyes alone, and never logged: it can hold a path or a text of the user's.
        var errors = host.ErrorTail;
        var early = Environment.TickCount64 - _streamStartedAt < StreamEarlyEndMs;
        StopProcess();
        _model.NewRun();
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
        // is asked first (SM-6.2), and the early end is said only when it is (SM-9.3).
        var named = said.Any(ClaudeCodeStream.AsksToSignIn);
        if (named || early)
        {
            CheckSignIn(named, code, early);
        }
    }

    /// <summary>The stream was not started: the reason in the log, as a line of the conversation and in a notice (SM-9.3).</summary>
    private void StreamNotStarted(string message)
    {
        Log.Error(message);
        _model.AddSystemLine(message);
        UpdateStatus();
        SayStreamFailed("Claude Code did not start", message);
    }

    /// <summary>What went wrong with Claude Code's start or its questions (SM-9.3): a plain notice that came by itself, Enter or Escape closes it.</summary>
    private void SayStreamFailed(string title, string message) =>
        ShowNotice(Notice.Plain(title, message).ByItself());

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
