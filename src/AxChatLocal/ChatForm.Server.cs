using System.ComponentModel;
using System.Diagnostics;
using AxChatLocal.Core;
using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Forms;

namespace AxChatLocal;

/// <summary>
/// The llama.cpp server axChatLocal starts itself, and its models (SPEC.md CH-10): Session, Start the server and Stop the
/// server, the server program and the model folder chosen with the Windows pickers, Session, Models with Load, Unload
/// and Use it in this conversation, Session, Safety and Block the server's traffic. The launcher's rules are
/// <see cref="LlamaServer"/>'s, the process <see cref="ServerProcess"/>'s and the router's words
/// <see cref="RouterModels"/>'; the window starts, says and shows. What the user hears is raised at the door (root
/// rule 13): the start and the end, a model loading and loaded.
/// </summary>
public sealed partial class ChatForm
{
    /// <summary>How long a started server has to answer before it is stopped.</summary>
    private static readonly TimeSpan ServerAnswerTime = TimeSpan.FromSeconds(120);

    /// <summary>How long a load may take before the window stops waiting for it (the load itself goes on).</summary>
    private static readonly TimeSpan LoadTime = TimeSpan.FromMinutes(10);

    private const string ServerName = "llama.cpp's server";

    /// <summary>The server axChatLocal started, while it runs; null otherwise.</summary>
    private ServerProcess? _server;

    /// <summary>A start is on its way: a second one is refused until it is done.</summary>
    private bool _serverStarting;

    /// <summary>
    /// Session, Start the server (CH-10.1, CH-10.2): the program and the model folder from the settings, chosen with the
    /// pickers when there are none; then, off the window's thread, the build's <c>--help</c> read and the start refused
    /// when it lacks an option axChatLocal passes, the preset written, the server started with a new key in its
    /// environment; once its health answers, its port checked to listen on this computer alone and a request without
    /// the key checked to be refused, else it is stopped with words; then the connection made to it with
    /// <paramref name="keptModel"/> (a kept connection's model) taken when it lists it. A running server is connected
    /// to again.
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
                Announce(EventKind.Said, "The server axChatLocal started is running: Session, Models or Choose the model", true);
                return;
            }

            ConnectToServer(running, keptModel);
            return;
        }

        if (_settings.ServerProgram.Length == 0 && !ChooseServerProgram())
        {
            Announce(EventKind.Cancelled, "Not started: no server program is chosen", true);
            return;
        }

        if (_settings.ModelsFolder.Length == 0 && !ChooseModelFolder())
        {
            Announce(EventKind.Cancelled, "Not started: no model folder is chosen", true);
            return;
        }

        var program = _settings.ServerProgram;
        var folder = _settings.ModelsFolder;
        var chatModel = keptModel is { Length: > 0 } ? keptModel : _settings.ChatModel;
        var modelsMax = _settings.ModelsMax;
        _serverStarting = true;
        Announce(EventKind.Busy, "Starting " + ServerName, false);
        Do(async () =>
        {
            try
            {
                var started = await Task.Run(() => Launch(program, folder, chatModel, modelsMax));
                if (IsDisposed)
                {
                    started.Server?.Dispose();
                    return;
                }

                if (started.Problem is { } problem)
                {
                    // Fixed words and option names only (CH-7.4): never a path.
                    Log.Info("axChatLocal: the server was not started");
                    ShowError("Not started", problem);
                    return;
                }

                var server = started.Server!;
                _server = server;
                WatchServer(server);
                var clock = Stopwatch.StartNew();
                var address = LlamaServer.Address(server.Port);
                var ready = await WaitForServer(server, address);
                if (IsDisposed || !ReferenceEquals(_server, server))
                {
                    return;
                }

                if (!ready)
                {
                    if (!server.HasExited)
                    {
                        StopAtStart(server, $"{ServerName} did not answer within {ServerAnswerTime.TotalSeconds:0} seconds, and is stopped", "it did not answer in time");
                    }

                    return;
                }

                Log.Info($"axChatLocal: the server axChatLocal started answered in {clock.ElapsedMilliseconds} ms");
                // CH-10.1: its port listens on this computer alone, by Windows' own table, before its key goes to it.
                var hereAlone = await Task.Run(() => ServerProcess.HereAlone(ServerProcess.ListenersNow(), server.Port));
                if (IsDisposed || !ReferenceEquals(_server, server))
                {
                    return;
                }

                if (hereAlone is null)
                {
                    StopAtStart(server, ServerProcess.HereAloneNotKnownWords, "Windows' table of listeners was not read");
                    return;
                }

                if (hereAlone is false)
                {
                    StopAtStart(server, ServerProcess.NotHereAloneWords, "its port does not listen on this computer alone");
                    return;
                }

                // A request without the key is refused, so that no other account of this computer reaches the server.
                var open = await Task.Run(() => ChatRun.ModelsAsync(Http, address, null, _closing.Token));
                if (IsDisposed || !ReferenceEquals(_server, server))
                {
                    return;
                }

                if (!ChatKeys.Refused(open.Status))
                {
                    StopAtStart(server, $"{ServerName} was stopped before its key was sent: it did not refuse a request without the key", "it did not refuse a request without the key");
                    return;
                }

                ConnectToServer(server, chatModel, started.Key);
            }
            finally
            {
                _serverStarting = false;
            }
        });
    }

    /// <summary>A server that failed a check of its start stopped, and that said, written into the conversation and logged in fixed words (CH-7.4).</summary>
    private void StopAtStart(ServerProcess server, string words, string logWords)
    {
        _server = null;
        server.Stop();
        Log.Info("axChatLocal: the server was stopped at its start: " + logWords);
        _transcript.AddSystemLine(words);
        UpdateStatus();
        Announce(EventKind.Failed, words, true);
    }

    /// <summary>What a start came to: the server with its key, or why it was not started.</summary>
    private sealed record Launched(ServerProcess? Server, string? Key, string? Problem);

    /// <summary>
    /// The start itself, off the window's thread (root rule 3): the program and the folder checked; the build's help
    /// read, without the key; a new key for this start, in the server's environment and in this window's memory alone;
    /// a free port, the preset, the options checked against the help, then the server started; every refusal in words.
    /// </summary>
    private static Launched Launch(string program, string folder, string chatModel, int modelsMax)
    {
        if ((LlamaServer.ProgramProblem(program) ?? LlamaServer.FolderProblem(folder)) is { } problem)
        {
            return new Launched(null, null, problem);
        }

        var parent = Environment.GetEnvironmentVariables().Cast<System.Collections.DictionaryEntry>()
            .Select(entry => new KeyValuePair<string, string?>((string)entry.Key, entry.Value as string)).ToList();
        var (help, helpProblem) = ServerProcess.HelpAsync(program, LlamaServer.CleanEnvironment(parent), CancellationToken.None).GetAwaiter().GetResult();
        if (help is null)
        {
            return new Launched(null, null, helpProblem);
        }

        if (!LlamaServer.TakesKeyFromEnvironment(help))
        {
            return new Launched(null, null, LlamaServer.NoKeyVariableWords);
        }

        var key = LlamaServer.NewKey();
        IReadOnlySet<int> used;
        try
        {
            used = LlamaServer.UsedPorts();
        }
        catch (System.Net.NetworkInformation.NetworkInformationException)
        {
            return new Launched(null, null, "Windows did not let axChatLocal read which ports are in use, so the server was not started");
        }

        var port = LlamaServer.FreePort(used, Random.Shared);
        if (port == 0)
        {
            return new Launched(null, null, "No free port was found for the server");
        }

        var presetFile = Path.Combine(AppPaths.SettingsFolder, ModelPreset.FileName);
        var (preset, presetProblem) = ModelPreset.Text(ModelPreset.FromChoices(ModelPreset.FilesIn(folder), chatModel));
        if (preset is null)
        {
            return new Launched(null, null, presetProblem);
        }

        try
        {
            // axKit's own file at a place it chose, from the user's own choices: a start the user allowed writes it, as
            // the settings door would not (the second look at c48220bd, M2; ToolDoor.WriteOwnFile).
            ToolDoor.WriteOwnFile(presetFile);
            // Data written, the models' preset: the folder of axKit's settings, made if it is not there yet.
            Directory.CreateDirectory(Path.GetDirectoryName(presetFile)!);
            // Data written, the models' preset: which model file is the chat model, written again at each start (CH-10.4).
            SafeFile.WriteOwnText(presetFile, preset);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            return new Launched(null, null, "axChatLocal's preset of the models could not be written");
        }

        var plan = new LaunchPlan(program, port, folder, presetFile, modelsMax);
        var arguments = LlamaServer.Arguments(plan);
        var missing = LlamaServer.Missing(help, arguments);
        if (missing.Count > 0)
        {
            return new Launched(null, null, LlamaServer.MissingWords(missing));
        }

        try
        {
            return new Launched(ServerProcess.Launch(plan, LlamaServer.Environment(parent, key)), key, null);
        }
        catch (InvalidOperationException ex) when (ex.Message == ServerProcess.NoJobWords)
        {
            return new Launched(null, null, ex.Message);
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            return new Launched(null, null, "Windows did not start the server program");
        }
    }

    /// <summary>The server's health asked every half second until it answers, it ends, or <see cref="ServerAnswerTime"/> runs out.</summary>
    private async Task<bool> WaitForServer(ServerProcess server, Uri address)
    {
        var until = DateTime.UtcNow + ServerAnswerTime;
        while (DateTime.UtcNow < until && !server.HasExited && !_closing.IsCancellationRequested)
        {
            if (await Task.Run(() => RouterRun.HealthyAsync(Http, address, _closing.Token)))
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
            Log.Info($"axChatLocal: the server axChatLocal started ended by itself, code {code}");
            Announce(EventKind.ProgramEnded, $"{ServerName} ended by itself, {ServerProcess.EndWords(code)}. Session, Start the server starts it again", true);
        });

    /// <summary>
    /// Session, Safety (F7; CH-10.6), said on demand, each fact read as it is asked, off the window's thread: whether
    /// the server axChatLocal started is running and listens on this computer alone (Windows' table of listeners; "not
    /// known" when Windows does not give it); whether
    /// Windows Firewall has an active rule that blocks the server program's outgoing traffic (the registry, read
    /// only; "not known" when it cannot be read); and where the rule is shown.
    /// </summary>
    private void SaySafety()
    {
        var server = _server is { HasExited: false } running ? running : null;
        var program = _settings.ServerProgram;
        Do(async () =>
        {
            var (hereAlone, blocked) = await Task.Run(() =>
                (server is null ? null : ServerProcess.HereAlone(ServerProcess.ListenersNow(), server.Port),
                 program.Length == 0 ? null : FirewallRule.RulesNow() is { } rules ? FirewallRule.Blocks(rules, program) : (bool?)null));
            if (IsDisposed)
            {
                return;
            }

            var serverWords = server is null ? "No server started by axChatLocal is running" : ServerProcess.SafetyWords(hereAlone);
            var ruleWords = program.Length == 0 ? "No server program is chosen yet, so there is no Windows Firewall rule to look for"
                : FirewallRule.SafetyWords(blocked, Path.GetFileName(program));
            Announce(EventKind.Said, serverWords + ". " + ruleWords, true);
        });
    }

    /// <summary>
    /// Session, Block the server's traffic (CH-10.6): the Windows Firewall rule offered for the server program chosen,
    /// in a notice with the exact command and Copy the command; axChatLocal runs nothing of it.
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
    /// The connection to the server axChatLocal started (CH-10.1): its models asked with its key, the kept or the preset's
    /// chat model taken when it lists it, else offered as Go offers them; the connection is kept as "llama.cpp server,
    /// started by axChatLocal". Without <paramref name="key"/>, a server started before is connected to again with the key
    /// of its start.
    /// </summary>
    private void ConnectToServer(ServerProcess server, string? preferred, string? key = null)
    {
        key ??= _lastServerKey;
        if (key is null)
        {
            Announce(EventKind.Failed, "The server's key is not known: Session, Stop the server, then Start the server", true);
            return;
        }

        var address = LlamaServer.Address(server.Port);
        _lastServerKey = key;
        Do(async () =>
        {
            var answer = await Task.Run(() => ChatRun.ModelsAsync(Http, address, key, _closing.Token));
            if (IsDisposed || !ReferenceEquals(_server, server))
            {
                return;
            }

            Log.Info($"axChatLocal: the model list of the server axChatLocal started answered {answer.Status}, {answer.Models?.Count ?? 0} models");
            if (answer.Failure is { } failure)
            {
                Announce(EventKind.Failed, "Failed: " + failure, true);
                return;
            }

            var model = preferred is { Length: > 0 } ? preferred : string.Empty;
            Offer(new Connection(Dialects.LlamaCpp, address, key, string.Empty, Started: true), answer.Models ?? [], model, takeKept: model.Length > 0);
        });
    }

    /// <summary>The key of the server axChatLocal started last, in memory alone, for a connection to it again.</summary>
    private string? _lastServerKey;

    /// <summary>Session, Stop the server (CH-10.1): the server and its model processes ended at once; a connection to it is gone.</summary>
    private void StopServer()
    {
        if (_server is not { HasExited: false } server)
        {
            Refuse("No server started by axChatLocal is running");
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

        Log.Info("axChatLocal: the server axChatLocal started was stopped");
        Announce(EventKind.Done, ServerName + " is stopped", true);
    }

    /// <summary>Session, Choose the server program (CH-10.1): the Windows file picker; the file chosen is kept in the settings and said. True when one was chosen.</summary>
    private bool ChooseServerProgram()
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

        // The user's own pick, Outside, is kept; in a run through axKit Tools (Start the server asked for one) the settings
        // door refuses and has said why, and nothing is said as kept (the second look at c48220bd, L6).
        if (!SettingsChanged<ChatSettings>(settings => settings.ServerProgram = chosen))
        {
            return false;
        }

        Announce(EventKind.Done, "The server program is " + Path.GetFileName(chosen), true);
        return true;
    }

    /// <summary>Session, Choose the model folder (CH-10.1): the Windows folder picker; true when one was chosen.</summary>
    private bool ChooseModelFolder()
    {
        if (ChooseFolder("Choose the folder of your model files (.gguf)", _settings.ModelsFolder.Length > 0 ? _settings.ModelsFolder : null) is not { } chosen)
        {
            return false;
        }

        if (!SettingsChanged<ChatSettings>(settings => settings.ModelsFolder = chosen))
        {
            return false;
        }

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
            var answer = await Task.Run(() => RouterRun.ListAsync(Http, connection.Address, connection.Key, _closing.Token));
            if (IsDisposed || !ReferenceEquals(_connection, connection))
            {
                return;
            }

            Log.Info($"axChatLocal: the router's model list answered {answer.Status}, {answer.Models?.Count ?? 0} models");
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
        var http = Http;
        Do(async () =>
        {
            var (failure, status) = await Task.Run(() => RouterRun.ActAsync(http, connection.Address, connection.Key, model, load, _closing.Token));
            Log.Info($"axChatLocal: the router's {(load ? "load" : "unload")} answered {status}");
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
