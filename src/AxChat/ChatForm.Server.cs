using System.ComponentModel;
using System.Diagnostics;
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
        if (_transcript.Working)
        {
            Refuse("A reply is still coming: " + BundleKeys.Text(AxChatKeys.Stop) + " stops it first");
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
            string? keyFile = null;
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
                    Log.Info("axChat: the server was not started");
                    ShowError("Not started", problem);
                    return;
                }

                keyFile = started.KeyFile;
                var server = started.Server!;
                _server = server;
                WatchServer(server);
                var clock = Stopwatch.StartNew();
                var ready = await WaitForServer(server, LlamaServer.Address(started.Port));
                // CH-10.1: the key's file is removed once the server has read it, and in every other case too.
                await Task.Run(() => ServerProcess.RemoveKeyFile(started.KeyFile!));
                keyFile = null;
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
                ConnectToServer(server, chatModel, started.Key, started.Port);
            }
            finally
            {
                _serverStarting = false;
                if (keyFile is not null)
                {
                    var file = keyFile;
                    await Task.Run(() => ServerProcess.RemoveKeyFile(file));
                }
            }
        });
    }

    /// <summary>What a start came to: the server with its port, key and key file, or why it was not started.</summary>
    private sealed record Launched(ServerProcess? Server, int Port, string? Key, string? KeyFile, string? Problem);

    /// <summary>
    /// The start itself, off the window's thread (root rule 3): the program and the folder checked, the build's options
    /// read from its help, the key, a free port, the preset, the key's file, then the server; every refusal in words.
    /// </summary>
    private static Launched Launch(string program, string folder, string chatModel, int modelsMax)
    {
        if ((LlamaServer.ProgramProblem(program) ?? LlamaServer.FolderProblem(folder)) is { } problem)
        {
            return new Launched(null, 0, null, null, problem);
        }

        var environment = LlamaServer.Environment(Environment.GetEnvironmentVariables().Cast<System.Collections.DictionaryEntry>()
            .Select(entry => new KeyValuePair<string, string?>((string)entry.Key, entry.Value as string)));
        var help = ServerProcess.HelpAsync(program, environment, CancellationToken.None).GetAwaiter().GetResult();
        if (help is null)
        {
            return new Launched(null, 0, null, null, $"The server program did not answer its --help within {ServerProcess.HelpTime.TotalSeconds:0} seconds, so axChat cannot check its options");
        }

        var key = ServerProcess.ReadOrMakeKey(AppPaths.ChatKeysFolder);
        if (key is null)
        {
            return new Launched(null, 0, null, null, "The server's key could not be kept in axChat's folder of keys");
        }

        var port = LlamaServer.FreePort(LlamaServer.UsedPorts(), Random.Shared);
        if (port == 0)
        {
            return new Launched(null, 0, null, null, "No free port was found for the server");
        }

        var presetFile = Path.Combine(AppPaths.SettingsFolder, ModelPreset.FileName);
        var (preset, presetProblem) = ModelPreset.Text(ModelPreset.FromChoices(ModelPreset.FilesIn(folder), chatModel));
        if (preset is null)
        {
            return new Launched(null, 0, null, null, presetProblem);
        }

        try
        {
            Directory.CreateDirectory(AppPaths.SettingsFolder);
            SafeFile.WriteAllText(presetFile, preset);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            return new Launched(null, 0, null, null, "axChat's preset of the models could not be written");
        }

        if (ServerProcess.WriteKeyFile(key, Path.GetTempPath()) is not { } keyFile)
        {
            return new Launched(null, 0, null, null, "The key's file for the start could not be written");
        }

        var plan = new LaunchPlan(program, port, keyFile, folder, presetFile, modelsMax);
        var arguments = LlamaServer.Arguments(plan);
        var missing = LlamaServer.Missing(help, arguments);
        if (missing.Count > 0 || arguments.Any(LlamaServer.IsForbidden))
        {
            ServerProcess.RemoveKeyFile(keyFile);
            return new Launched(null, 0, null, null, LlamaServer.MissingWords(missing));
        }

        try
        {
            return new Launched(ServerProcess.Launch(plan, environment), port, key, keyFile, null);
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            ServerProcess.RemoveKeyFile(keyFile);
            return new Launched(null, 0, null, null, "Windows did not start the server program");
        }
    }

    /// <summary>The server's health asked every half second until it answers, it ends, or <see cref="ServerAnswerTime"/> runs out.</summary>
    private async Task<bool> WaitForServer(ServerProcess server, Uri address)
    {
        var until = DateTime.UtcNow + ServerAnswerTime;
        while (DateTime.UtcNow < until && !server.HasExited && !_closing.IsCancellationRequested)
        {
            if (await Task.Run(() => RouterRun.HealthyAsync(AxKitHttp.ChatLocal, address, _closing.Token)))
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
            Announce(EventKind.ProgramEnded, $"{ServerName} ended by itself, code {code}. Session, Start the server starts it again", true);
        });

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
            var answer = await Task.Run(() => ChatRun.ModelsAsync(AxKitHttp.ChatLocal, address, key, _closing.Token));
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

    /// <summary>Session, Choose the server program (CH-10.1): the Windows file picker; true when one was chosen.</summary>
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

        _settings.ServerProgram = chosen;
        SaveSettings();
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
            var answer = await Task.Run(() => RouterRun.ListAsync(AxKitHttp.ForChat(connection.Local), connection.Address, connection.Key, _closing.Token));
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
        var http = AxKitHttp.ForChat(connection.Local);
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
