using System.ComponentModel;
using System.Diagnostics;
using System.Security.Cryptography;
using AxChat.Core;
using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Forms;

namespace AxChat;

/// <summary>
/// The llama.cpp server axChat starts itself, and its models (SPEC.md CH-10): Session, Start the server and Stop the
/// server, the server program and the model folder chosen with the Windows pickers, Session, Models with Load, Unload
/// and Use it in this conversation. The launcher's rules are <see cref="LlamaServer"/>'s, the process
/// <see cref="ServerProcess"/>'s and the router's words <see cref="RouterModels"/>'; the window starts, says and
/// shows. What the user hears is raised at the door (root rule 13): the start and the end, a model loading and loaded.
/// </summary>
public sealed partial class ChatForm
{
    /// <summary>How long a started server has to answer before it is stopped.</summary>
    private static readonly TimeSpan ServerAnswerTime = TimeSpan.FromSeconds(120);

    /// <summary>How long a load may take before the window stops waiting for it (the load itself goes on).</summary>
    private static readonly TimeSpan LoadTime = TimeSpan.FromMinutes(10);

    private const string ServerName = "llama.cpp's server";

    /// <summary>The server axChat started, while it runs; null otherwise.</summary>
    private ServerProcess? _server;

    /// <summary>A start is on its way: a second one is refused until it is done.</summary>
    private bool _serverStarting;

    /// <summary>
    /// Session, Start the server (CH-10.1, CH-10.2): the program and the model folder from the settings, chosen with the
    /// pickers when there are none; then, off the window's thread, the build's <c>--help</c> read and the start refused
    /// when it lacks an option axChat passes, the preset written, the key handed over in a file removed once the server
    /// answers, and the connection made to it with <paramref name="keptModel"/> (a kept connection's model) taken when
    /// it lists it. A running server is connected to again.
    /// </summary>
    private void StartServer(string? keptModel)
    {
        if (Replying)
        {
            Refuse(ReplyComingWords);
            return;
        }

        if (_serverStarting)
        {
            Refuse("The server is starting already");
            return;
        }

        if (_server is { HasExited: false } running)
        {
            if (_connection is { Started: true })
            {
                Announce(EventKind.Said, "The server axChat started is running: Session, Models or Choose the model", true);
                return;
            }

            ConnectToServer(running, keptModel);
            return;
        }

        if (_settings.ServerProgram.Length == 0)
        {
            // CH-10.6: the start goes on once the program chosen is approved, its hash taken off the window's thread.
            if (!ChooseServerProgram(() => StartServer(keptModel)))
            {
                Announce(EventKind.Cancelled, "Not started: no server program is chosen", true);
            }

            return;
        }

        if (_settings.ModelsFolder.Length == 0 && !ChooseModelFolder())
        {
            Announce(EventKind.Cancelled, "Not started: no model folder is chosen", true);
            return;
        }

        var program = _settings.ServerProgram;
        var approved = _settings.ServerFiles.ToList();
        var folder = _settings.ModelsFolder;
        var chatModel = keptModel is { Length: > 0 } ? keptModel : _settings.ChatModel;
        var modelsMax = _settings.ModelsMax;
        _serverStarting = true;
        Announce(EventKind.Busy, "Starting " + ServerName, false);
        Do(async () =>
        {
            Launched? started = null;
            try
            {
                started = await Task.Run(() => Launch(program, approved, folder, chatModel, modelsMax, violation => BeginInvokeSafe(() => Violated(violation))));
                if (IsDisposed)
                {
                    started.Server?.Dispose();
                    return;
                }

                if (started.Unapproved is { } files)
                {
                    AskApproval(program, approved, files, keptModel);
                    return;
                }

                if (started.Problem is { } problem)
                {
                    // Fixed words and option names only (CH-7.4): never a path.
                    Log.Info("axChat: the server was not started");
                    ShowError("Not started", problem);
                    return;
                }

                var server = started.Server!;
                _server = server;
                WatchServer(server);
                // C5: a server that ends before it answered takes its key files with it at once, not at the health's next look.
                var keyFilesOfStart = started.KeyFiles;
                _ = server.Ended.ContinueWith(_ => keyFilesOfStart?.Dispose(), TaskScheduler.Default);
                var clock = Stopwatch.StartNew();
                var address = LlamaServer.Address(started.Port);
                // CH-7.2, CH-10.1 (C5): axChat's own certificate, and no other, is trusted for its server, while it runs
                // (C5b, L6: its pin goes when it ends, and no connection keeps it).
                var ownFingerprint = started.Fingerprint!;
                _trust.PinOwn(address, ownFingerprint);
                _ = server.Ended.ContinueWith(_ => _trust.UnpinOwn(address, ownFingerprint), TaskScheduler.Default);
                var ready = await WaitForServer(server, address);
                // The key files go as soon as the server answered, or did not (and at every other end, below), off the
                // window's thread (root rule 3).
                await Task.Run(() => started.KeyFiles?.Dispose());
                if (IsDisposed || !ReferenceEquals(_server, server))
                {
                    return;
                }

                if (!ready)
                {
                    if (!server.HasExited)
                    {
                        _server = null;
                        server.Dispose();
                        Announce(EventKind.Failed, $"{ServerName} did not answer within {ServerAnswerTime.TotalSeconds:0} seconds, and is stopped", true);
                    }

                    return;
                }

                Log.Info($"axChat: the server axChat started answered in {clock.ElapsedMilliseconds} ms");
                // CH-10.6 (the second look at C2, M3): before its key goes to it, the port is the job's, and a request
                // without the key is refused; else it is stopped and that is said (Violated).
                var serving = await Task.Run(() => server.Watchdog!.Serving());
                if (IsDisposed || !ReferenceEquals(_server, server))
                {
                    return;
                }

                if (!serving)
                {
                    // A violation was said (Violated), or the server ended by itself (WatchServer says it); else it is
                    // stopped here and that is said, never left running unchecked (the second look at C3, M4).
                    if (server.Watchdog!.Violation is null && !server.HasExited)
                    {
                        _server = null;
                        server.Stop();
                        var words = $"{ServerName} was stopped before its key was sent: its check at the start could not be made";
                        Log.Info("axChat: the server was stopped: its check at the start was not made");
                        _transcript.AddSystemLine(words);
                        UpdateStatus();
                        Announce(EventKind.Failed, words, true);
                    }

                    return;
                }

                var open = await Task.Run(() => ChatRun.ModelsAsync(Http(local: true), address, null, _closing.Token));
                if (IsDisposed || !ReferenceEquals(_server, server))
                {
                    return;
                }

                if (!ChatKeys.Refused(open.Status))
                {
                    server.Stop();
                    Violated(new WatchViolation(WatchProblem.TakesNoKey, server.Id, started.Port, LlamaServer.Host) { AtStart = true });
                    return;
                }

                ConnectToServer(server, chatModel, started.Key, started.Port);
            }
            finally
            {
                _serverStarting = false;
                // C5: the start's key files removed at every end of it, a refusal, a window closed and an exception
                // included (Dispose is once: again it does nothing), off the window's thread.
                if (started?.KeyFiles is { } keyFiles)
                {
                    await Task.Run(keyFiles.Dispose);
                }
            }
        });
    }

    /// <summary>What a start came to: the server with its port and its key, or why it was not started, or the files of a set not approved (<see cref="Unapproved"/>, CH-10.6); <see cref="KeyFiles"/>, the start's key files, which the window removes as soon as the server answered and at every other end (C5), and <see cref="Fingerprint"/>, the server's certificate's, which the window trusts for it alone.</summary>
    private sealed record Launched(ServerProcess? Server, int Port, string? Key, string? Problem, IReadOnlyList<ServerFile>? Unapproved = null, ServerKeyFiles? KeyFiles = null, string? Fingerprint = null);

    /// <summary>
    /// The start itself, off the window's thread (root rule 3): the program and the folder checked; the program and
    /// every library in its folder held and hashed (<see cref="HeldProgram"/>) and compared with the set approved
    /// (CH-10.6), held open for reading alone from then until the server has ended (or the start was refused), so that
    /// none can be changed nor replaced; its help, without the key; a new key for this start in the environment alone;
    /// the build's options read from its help, a free port, the preset, then the server started from the held program
    /// and checked to be it, watched from its start; every refusal in words.
    /// </summary>
    private static Launched Launch(string program, IReadOnlyList<ServerFile> approved, string folder, string chatModel, int modelsMax, Action<WatchViolation> violated)
    {
        if ((LlamaServer.ProgramProblem(program) ?? LlamaServer.FolderProblem(folder)) is { } problem)
        {
            return new Launched(null, 0, null, problem);
        }

        HeldProgram? held;
        try
        {
            held = HeldProgram.Hold(program);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new Launched(null, 0, null, HeldProgram.UnreadableWords);
        }
        catch (InvalidOperationException ex) when (HeldProgram.IsRefusal(ex.Message))
        {
            return new Launched(null, 0, null, ex.Message);
        }

        try
        {
            if (ProgramApproval.State(approved, held.Files) != ApprovalState.Approved)
            {
                return new Launched(null, 0, null, null, held.Files);
            }

            var launched = LaunchApproved(program, held, folder, chatModel, modelsMax, violated);
            if (launched.Server is not null)
            {
                // The server holds the approved files now, for its whole life (the second look at C3, H2; the third, H-d).
                held = null;
            }

            return launched;
        }
        finally
        {
            held?.Dispose();
        }
    }

    /// <summary>The start of an approved program, from its held files (<see cref="Launch"/>), which the server keeps once started.</summary>
    private static Launched LaunchApproved(string program, HeldProgram held, string folder, string chatModel, int modelsMax, Action<WatchViolation> violated)
    {
        var parent = Environment.GetEnvironmentVariables().Cast<System.Collections.DictionaryEntry>()
            .Select(entry => new KeyValuePair<string, string?>((string)entry.Key, entry.Value as string)).ToList();
        // The help gets the environment without the key (the second look at C3, L1).
        var (help, helpProblem) = ServerProcess.HelpAsync(held, LlamaServer.CleanEnvironment(parent), CancellationToken.None).GetAwaiter().GetResult();
        if (help is null)
        {
            return new Launched(null, 0, null, helpProblem);
        }

        // CH-10.1 (the second look at C2, H2, H3): a new key for each start, in the server's environment and in this
        // window's memory alone.
        var key = LlamaServer.NewKey();
        var environment = LlamaServer.Environment(parent, key);

        if (!LlamaServer.TakesKeyFromEnvironment(help))
        {
            return new Launched(null, 0, null, LlamaServer.NoKeyVariableWords);
        }

        var port = LlamaServer.FreePort(LlamaServer.UsedPorts(), Random.Shared);
        if (port == 0)
        {
            return new Launched(null, 0, null, "No free port was found for the server");
        }

        var presetFile = Path.Combine(AppPaths.SettingsFolder, ModelPreset.FileName);
        var (preset, presetProblem) = ModelPreset.Text(ModelPreset.FromChoices(ModelPreset.FilesIn(folder), chatModel));
        if (preset is null)
        {
            return new Launched(null, 0, null, presetProblem);
        }

        try
        {
            // Data written, the models' preset: the folder of axKit's settings, made if it is not there yet.
            Directory.CreateDirectory(AppPaths.SettingsFolder);
            // Data written, the models' preset: which model file is the chat model, written again at each start (CH-10.4).
            SafeFile.WriteAllText(presetFile, preset);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            return new Launched(null, 0, null, "axChat's preset of the models could not be written");
        }

        // C5: https on this computer too: axChat's own certificate for its server, its key written for this start alone
        // into a folder only this account may open, removed as soon as the server answered and at every other end.
        string fingerprint;
        ServerKeyFiles? keyFiles;
        using (var certificate = ServerCertificate.LoadOrMake(AppPaths.ChatServerCertificateFile, DateTimeOffset.Now))
        {
            if (certificate is null)
            {
                return new Launched(null, 0, null, ServerCertificate.NotKeptWords);
            }

            fingerprint = ServerTrust.Fingerprint(certificate);
            try
            {
                ServerKeyFiles.Sweep(AppPaths.ChatServerStartFolder);
                keyFiles = ServerKeyFiles.Write(certificate, AppPaths.ChatServerStartFolder);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or CryptographicException or InvalidOperationException)
            {
                return new Launched(null, 0, null, ServerCertificate.NotKeptWords);
            }
        }

        try
        {
            var plan = new LaunchPlan(program, port, folder, presetFile, modelsMax, keyFiles.KeyFile, keyFiles.CertificateFile);
            var arguments = LlamaServer.Arguments(plan);
            var missing = LlamaServer.Missing(help, arguments);
            if (missing.Count > 0 || arguments.Any(LlamaServer.IsForbidden))
            {
                return new Launched(null, 0, null, LlamaServer.MissingWords(missing));
            }

            var launched = new Launched(ServerProcess.Launch(plan, held, environment, violated), port, key, null, KeyFiles: keyFiles, Fingerprint: fingerprint);
            // The window removes them now, once the server answered.
            keyFiles = null;
            return launched;
        }
        catch (InvalidOperationException ex) when (ServerProcess.RefusalWords.Contains(ex.Message))
        {
            return new Launched(null, 0, null, ex.Message);
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            return new Launched(null, 0, null, "Windows did not start the server program");
        }
        finally
        {
            keyFiles?.Dispose();
        }
    }

    /// <summary>The server's health asked every half second until it answers, it ends, or <see cref="ServerAnswerTime"/> runs out.</summary>
    private async Task<bool> WaitForServer(ServerProcess server, Uri address)
    {
        var until = DateTime.UtcNow + ServerAnswerTime;
        while (DateTime.UtcNow < until && !server.HasExited && !_closing.IsCancellationRequested)
        {
            if (await Task.Run(() => RouterRun.HealthyAsync(Http(local: true), address, _closing.Token)))
            {
                return true;
            }

            try
            {
                await Task.Delay(500, _closing.Token);
            }
            catch (OperationCanceledException)
            {
                return false;
            }
        }

        return false;
    }

    /// <summary>The end of the server watched: when it ends by itself, it is said (CH-10.1), and a connection to it is gone.</summary>
    private void WatchServer(ServerProcess server) =>
        Do(async () =>
        {
            var code = await server.Ended;
            // Asked before the dispose, which stops what is left and so counts as a stop asked.
            var stopAsked = server.StopAsked;
            server.Dispose();
            if (IsDisposed || !ReferenceEquals(_server, server))
            {
                return;
            }

            _server = null;
            if (_connection is { Started: true })
            {
                _connection = null;
                SetTitle(null);
                UpdateStatus();
            }

            if (stopAsked)
            {
                return;
            }

            // CH-7.4: numbers and fixed words only.
            Log.Info($"axChat: the server axChat started ended by itself, code {code}");
            Announce(EventKind.ProgramEnded, $"{ServerName} ended by itself, {ServerProcess.EndWords(code)}. Session, Start the server starts it again", true);
        });

    /// <summary>
    /// A set of the server's files not approved, or changed since its approval (CH-10.6): asked before anything of it
    /// runs, its help included, with what changed, the fingerprint in full and the files listed after the question;
    /// Approve keeps the new set and starts again, which reads the files once more.
    /// </summary>
    private void AskApproval(string program, IReadOnlyList<ServerFile> approved, IReadOnlyList<ServerFile> files, string? keptModel)
    {
        var state = ProgramApproval.State(approved, files);
        // CH-7.4: fixed words only.
        Log.Info($"axChat: the server program was not started: {(state == ApprovalState.Changed ? "changed since its approval" : "not approved yet")}");
        ShowNotice(Notice.Ask(state == ApprovalState.Changed ? "The server program has changed" : "Approve the server program?",
            ProgramApproval.QuestionWords(state, approved, files),
            "&Approve and start", () =>
            {
                if (_settings.ServerProgram != program)
                {
                    Refuse("Another server program was chosen meanwhile: Session, Start the server");
                    return;
                }

                _settings.ServerFiles = files.ToList();
                SaveSettings();
                _transcript.AddSystemLine(ProgramApproval.ApprovedWords(files));
                StartServer(keptModel);
            },
            "&No", () => Announce(EventKind.Cancelled, "Not started: the server program is not approved", true)));
    }

    /// <summary>
    /// The watchdog found a violation and has stopped the server and its job (CH-10.6): the reason written into the
    /// conversation as a line of axChat's own, said, and logged in fixed words with numbers; a connection to the
    /// server is gone. On the window's thread.
    /// </summary>
    private void Violated(WatchViolation violation)
    {
        if (IsDisposed)
        {
            return;
        }

        var words = violation.Said;
        _lastViolation = (violation, DateTime.Now);
        // CH-7.4: fixed words and numbers; the start's check and the watchdog told apart (the second look at C3, L6).
        Log.Info($"axChat: {violation.StoppedBy} stopped the server: {violation.LogWords}");
        var replying = _transcript.Working && _run is not null;
        if (replying)
        {
            // The reply's end says these words in place of its own, so that its "Stopped" never cuts them short.
            _stoppedBecause = words;
            _run!.Cancel();
        }

        if (_server?.Watchdog?.Violation == violation)
        {
            _server = null;
        }

        if (_connection is { Started: true })
        {
            _connection = null;
            SetTitle(null);
        }

        _transcript.AddSystemLine(words);
        UpdateStatus();
        if (!replying)
        {
            Announce(EventKind.ProgramEnded, words, true);
        }
    }

    /// <summary>The violation that stopped the server last, and when; null while none did.</summary>
    private (WatchViolation Violation, DateTime At)? _lastViolation;

    /// <summary>The words of a stop by the watchdog while a reply came, which the reply's end says in place of its own; null otherwise.</summary>
    private string? _stoppedBecause;

    /// <summary>An action on the window's thread from another; nothing once the window has closed.</summary>
    private void BeginInvokeSafe(Action action)
    {
        try
        {
            if (!IsDisposed)
            {
                BeginInvoke(action);
            }
        }
        catch (InvalidOperationException)
        {
            // The window closed meanwhile.
        }
    }

    /// <summary>
    /// Session, Safety (F7; CH-10.6): the watchdog's state said on demand, never on a quiet check: watching, how many
    /// checks and how long ago the last, how many processes; or what stopped the server last; and the approved
    /// program with how many libraries and their fingerprint in short.
    /// </summary>
    private void SaySafety()
    {
        var watch = _server is { HasExited: false, Watchdog: { } watchdog } ? watchdog.StateWords(DateTime.Now)
            : _lastViolation is { } last ? $"The watchdog is off. At {last.At:HH:mm} {last.Violation.StoppedBy} stopped llama.cpp's server: {last.Violation.Words}"
            : "The watchdog is off: no server started by axChat is running";
        var files = _settings.ServerFiles;
        var program = _settings.ServerProgram.Length == 0 ? "No server program is chosen"
            : ProgramApproval.IsSound(files) ? $"The approved server program is {Path.GetFileName(_settings.ServerProgram)} with {ProgramApproval.Libraries(files.Count - 1)}, their fingerprint begins {ProgramApproval.Short(ProgramApproval.Fingerprint(files))}"
            : $"The server program {Path.GetFileName(_settings.ServerProgram)} is not approved yet: Start the server asks";
        Announce(EventKind.Said, watch + ". " + program + ". " + ServerCertificate.SafetyWords + ". " + FirewallRule.SafetyWords, true);
    }

    /// <summary>
    /// Session, Block the server's traffic (CH-10.6, batch C5): the Windows Firewall rule offered for the server program
    /// chosen, in a notice with the exact command and Copy the command; axChat runs nothing and checks nothing of it.
    /// </summary>
    private void ShowFirewallRule()
    {
        if (_settings.ServerProgram.Length == 0)
        {
            Refuse(FirewallRule.NoProgramWords);
            return;
        }

        var command = FirewallRule.Command(_settings.ServerProgram);
        ShowNotice(new Notice(FirewallRule.Title, FirewallRule.Words(_settings.ServerProgram),
        [
            new OverlayChoice("&Copy the command", () => CopyText(command, "Copied: run it in PowerShell opened as administrator"), IsDefault: true, StaysOpen: true),
            new OverlayChoice("C&lose", () => Announce(EventKind.Cancelled, "Closed", false), IsCancel: true),
        ]));
    }

    /// <summary>
    /// The connection to the server axChat started (CH-10.1): its models asked with its key, the kept or the preset's
    /// chat model taken when it lists it, else offered as Go offers them; the connection is kept as "llama.cpp server,
    /// started by axChat".
    /// </summary>
    private void ConnectToServer(ServerProcess server, string? preferred, string? key = null, int port = 0)
    {
        if (port == 0)
        {
            // A server started before: its port and key are the connection's, or were the last one's.
            if (_lastServerAddress is null || _lastServerKey is null)
            {
                Announce(EventKind.Failed, "The server's address is not known: Session, Stop the server, then Start the server", true);
                return;
            }

            port = _lastServerAddress.Port;
            key = _lastServerKey;
        }

        var address = LlamaServer.Address(port);
        _lastServerAddress = address;
        _lastServerKey = key;
        Do(async () =>
        {
            var answer = await Task.Run(() => ChatRun.ModelsAsync(Http(local: true), address, key, _closing.Token));
            if (IsDisposed || !ReferenceEquals(_server, server))
            {
                return;
            }

            Log.Info($"axChat: the model list of the server axChat started answered {answer.Status}, {answer.Models?.Count ?? 0} models");
            if (answer.Failure is { } failure)
            {
                Announce(EventKind.Failed, "Failed: " + failure, true);
                return;
            }

            var model = preferred is { Length: > 0 } ? preferred : string.Empty;
            Offer(new Connection(Dialects.LlamaCpp, address, key, true, string.Empty, Started: true), answer.Models ?? [], model, takeKept: model.Length > 0);
        });
    }

    /// <summary>The address and the key of the server axChat started last, for a connection to it again.</summary>
    private Uri? _lastServerAddress;

    private string? _lastServerKey;

    /// <summary>Session, Stop the server (CH-10.1): the server and its model processes ended at once; a connection to it is gone.</summary>
    private void StopServer()
    {
        if (_server is not { HasExited: false } server)
        {
            Refuse("No server started by axChat is running");
            return;
        }

        _run?.Cancel();
        // Stopped at once; its watch disposes it once it has ended (WatchServer).
        server.Stop();
        _server = null;
        if (_connection is { Started: true })
        {
            _connection = null;
            SetTitle(null);
            UpdateStatus();
        }

        Log.Info("axChat: the server axChat started was stopped");
        Announce(EventKind.Done, ServerName + " is stopped", true);
    }

    /// <summary>
    /// Session, Choose the server program (CH-10.1, CH-10.6): the Windows file picker; the file chosen is approved: its
    /// SHA-256 taken off the window's thread, kept in the settings, written into the conversation in full and said in
    /// short; then <paramref name="then"/> (a start that waited for it). True when one was chosen.
    /// </summary>
    private bool ChooseServerProgram(Action? then = null)
    {
        var start = _settings.ServerProgram.Length > 0 ? Path.GetDirectoryName(_settings.ServerProgram) : null;
        if (ChooseFile("Choose llama.cpp's server, llama-server.exe", "llama.cpp's server (llama-server.exe)|llama-server.exe|Programs (*.exe)|*.exe", start) is not { } chosen)
        {
            return false;
        }

        // The picker found the file; only its kind is checked here, with no read of the disk on the window's thread
        // (root rule 3). Start the server checks it is still there, off the thread.
        if (!LlamaServer.IsProgramFile(chosen))
        {
            Refuse(LlamaServer.NotAProgram);
            return false;
        }

        _settings.ServerProgram = chosen;
        _settings.ServerFiles = [];
        SaveSettings();
        Do(async () =>
        {
            var (files, problem) = await Task.Run(() => FilesOf(chosen));
            if (IsDisposed || _settings.ServerProgram != chosen)
            {
                return;
            }

            if (files is null)
            {
                Refuse(problem + ". The server program is not approved");
                return;
            }

            _settings.ServerFiles = files.ToList();
            SaveSettings();
            _transcript.AddSystemLine(ProgramApproval.ApprovedWords(files));
            Announce(EventKind.Done, $"The server program is {Path.GetFileName(chosen)}, approved with {ProgramApproval.Libraries(files.Count - 1)}; their fingerprint begins {ProgramApproval.Short(ProgramApproval.Fingerprint(files))}", true);
            then?.Invoke();
        });
        return true;
    }

    /// <summary>The program and the libraries of its folder, each by name and SHA-256 (<see cref="HeldProgram"/>), held only while they are read; or why they could not be read.</summary>
    private static (IReadOnlyList<ServerFile>? Files, string? Problem) FilesOf(string program)
    {
        try
        {
            using var held = HeldProgram.Hold(program);
            return (held.Files, null);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return (null, HeldProgram.UnreadableWords);
        }
        catch (InvalidOperationException ex) when (HeldProgram.IsRefusal(ex.Message))
        {
            return (null, ex.Message);
        }
    }

    /// <summary>Session, Choose the model folder (CH-10.1): the Windows folder picker; true when one was chosen.</summary>
    private bool ChooseModelFolder()
    {
        if (ChooseFolder("Choose the folder of your model files (.gguf)", _settings.ModelsFolder.Length > 0 ? _settings.ModelsFolder : null) is not { } chosen)
        {
            return false;
        }

        _settings.ModelsFolder = chosen;
        SaveSettings();
        Announce(EventKind.Done, "The model folder is " + Path.GetFileName(chosen.TrimEnd('\\')), true);
        return true;
    }

    /// <summary>
    /// Session, Models (CH-10.3): the router's models with their states in the field's place, asked off the window's
    /// thread; Enter on one offers what can be done with it: load or unload it, or use it in this conversation.
    /// </summary>
    private void ShowModels()
    {
        if (_connection is not { } connection)
        {
            Refuse(NotConnectedWords);
            return;
        }

        Announce(EventKind.Busy, "Asking the server for its models", false);
        Do(async () =>
        {
            var answer = await Task.Run(() => RouterRun.ListAsync(Http(connection.Local), connection.Address, connection.Key, _closing.Token));
            if (IsDisposed || !ReferenceEquals(_connection, connection))
            {
                return;
            }

            Log.Info($"axChat: the router's model list answered {answer.Status}, {answer.Models?.Count ?? 0} models");
            if (answer.Failure is { } failure)
            {
                Announce(EventKind.Failed, "Failed: " + failure, true);
                return;
            }

            var models = answer.Models ?? [];
            if (models.Count == 0)
            {
                Announce(EventKind.NothingFound, "The server has no model: put model files into the model folder", true);
                return;
            }

            var start = Math.Max(0, models.ToList().FindIndex(model => model.Id == connection.Model));
            Input.Visible = false;
            Area.ShowList("Models on the server", [.. models.Select(RouterModels.Row)], start, null, focus: true, hold: true,
                (index, _) =>
                {
                    CloseArea();
                    ShowModelActions(connection, models[index]);
                },
                () =>
                {
                    CloseArea();
                    Announce(EventKind.Cancelled, "Cancelled", true);
                });
        });
    }

    /// <summary>What can be done with one model (CH-10.3): Load it or Unload it by its state, and Use it in this conversation (CH-2.5).</summary>
    private void ShowModelActions(Connection connection, RouterModel model)
    {
        var unloads = RouterModels.Unloads(model.State);
        var shown = ModelChoice.Shown(model.Id);
        Input.Visible = false;
        Area.ShowList("What to do with " + shown, [unloads ? "Unload it" : "Load it", "Use it in this conversation"], 0, null, focus: true, hold: true,
            (index, _) =>
            {
                CloseArea();
                if (index == 0)
                {
                    LoadModel(connection, model.Id, load: !unloads);
                }
                else
                {
                    UseModel(model.Id);
                }
            },
            () =>
            {
                CloseArea();
                Announce(EventKind.Cancelled, "Cancelled", true);
            });
    }

    /// <summary>
    /// A load or an unload (CH-10.3): asked off the window's thread, then the router's list watched every second until
    /// the model is loaded or failed (a load) or unloaded; each said as it comes: "Loading", then "loaded" or why not.
    /// </summary>
    private void LoadModel(Connection connection, string model, bool load)
    {
        var shown = ModelChoice.Shown(model);
        Announce(EventKind.Busy, (load ? "Loading " : "Unloading ") + shown, true);
        var http = Http(connection.Local);
        Do(async () =>
        {
            var (failure, status) = await Task.Run(() => RouterRun.ActAsync(http, connection.Address, connection.Key, model, load, _closing.Token));
            Log.Info($"axChat: the router's {(load ? "load" : "unload")} answered {status}");
            if (IsDisposed)
            {
                return;
            }

            if (failure is not null)
            {
                Announce(EventKind.Failed, $"{shown} was not {(load ? "loaded" : "unloaded")}: {failure}", true);
                return;
            }

            var state = await Task.Run(() => RouterRun.WaitAsync(http, connection.Address, connection.Key, model, load, TimeSpan.FromSeconds(1), load ? LoadTime : TimeSpan.FromSeconds(60), _closing.Token));
            if (IsDisposed)
            {
                return;
            }

            switch (state)
            {
                case ModelState.Loaded when load:
                    Announce(EventKind.Done, shown + " is loaded", true);
                    break;
                case ModelState.Failed when load:
                    Announce(EventKind.Failed, shown + " could not be loaded: the server's process for it ended with an error", true);
                    break;
                case not null when !load:
                    Announce(EventKind.Done, shown + " is unloaded", true);
                    break;
                default:
                    Announce(EventKind.Failed, $"The server did not say that {shown} was {(load ? "loaded" : "unloaded")}", true);
                    break;
            }
        });
    }
}
