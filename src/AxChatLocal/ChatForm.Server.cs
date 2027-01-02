using System.ComponentModel;
using System.Diagnostics;
using AxChatLocal.Core;
using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Forms;

namespace AxChatLocal;

/// <summary>
/// The llama.cpp server axChatLocal starts itself, and its models (SPEC.md CH-10): Session, Start the server and Stop the
/// server, the page of a llama.cpp connection with its two Windows pickers, Session, Models with Load, Unload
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

    /// <summary>
    /// The server axChatLocal started, while it runs (CH-10.1): its process; <paramref name="Connection"/>, the title of
    /// the saved connection it was started for; the program, the model folder and the context size it was started with,
    /// what Session, Safety and Block the server's traffic name, whatever has become of its connection since (changed,
    /// replaced or deleted); and <paramref name="Key"/>, the key of its start, in this window's memory alone, for a
    /// connection to it again. Set once, at its start; let go, the key with it, by <see cref="ServerGone"/> while the
    /// window lives and by the window's close (OnFormClosing). The connection made to it holds the key too
    /// (<c>Connection.Key</c>), until <see cref="ServerGone"/> drops it or the window is gone.
    /// </summary>
    private sealed record RunningServer(ServerProcess Process, string Connection, string Program, string Folder, int ContextSize, string Key)
    {
        /// <summary>Never the key nor the title in a text of the record (a record's own ToString names every member).</summary>
        public override string ToString() => nameof(RunningServer);
    }

    /// <summary>The server axChatLocal started, while it runs; null otherwise.</summary>
    private RunningServer? _running;

    /// <summary>A start is on its way: a second one is refused until it is done.</summary>
    private bool _serverStarting;

    /// <summary>
    /// Session, Start the server (CH-10.1): the saved connection used last when it is llama.cpp's, else the first
    /// llama.cpp one, started; with none, the page of a new llama.cpp connection, which Escape leaves, since no list of
    /// kinds came before it (the locked flow).
    /// </summary>
    private void StartTheServer()
    {
        var kept = _settings.Connections;
        if ((Connections.Find(kept, _settings.LastConnection) is { Started: true } last ? last : kept.FirstOrDefault(connection => connection.Started)) is { } llama)
        {
            StartServer(llama.Name);
            return;
        }

        _newPageFromKinds = false;
        OpenPage(Connections.Blank(kept, ConnectionKinds.LlamaCpp), PageMode.New);
    }

    /// <summary>
    /// The start of the server of the saved connection titled <paramref name="saved"/> (CH-10.1, CH-10.2): its program
    /// and its model folder; off the window's thread, the build's <c>--help</c> read and the start refused when it lacks
    /// an option axChatLocal passes, the preset written, the server started with a new key in its environment; once its
    /// health answers, its port checked to listen on this computer alone and a request without the key checked to be
    /// refused, else it is stopped with words; then the connection made to it with the saved model taken when it lists
    /// it. The server running for that connection is connected to again; one running for another is said.
    /// <paramref name="fromPage"/>: started by the page of llama.cpp (<see cref="ShowLlamaPage"/>), which a start that
    /// comes to nothing brings back with the reason, as a failed Go brings its page back.
    /// </summary>
    private void StartServer(string saved, bool fromPage = false)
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

        if (Connections.Find(_settings.Connections, saved) is not { Started: true } kept)
        {
            Refuse($"No llama.cpp connection is titled {saved}");
            return;
        }

        if (_running is { Process.HasExited: false } running)
        {
            if (!string.Equals(running.Connection, kept.Name, StringComparison.OrdinalIgnoreCase))
            {
                // One server at a time; the page that asked comes back with the reason, as a start that failed brings it.
                var why = $"{ServerName} runs for the connection {running.Connection}: Session, Stop the server first";
                if (fromPage)
                {
                    ShowSavedPage(kept.Name, why);
                }
                else
                {
                    Refuse(why);
                }

                return;
            }

            if (fromPage && Connections.StartedDifferently(kept, running.Program, running.Folder, running.ContextSize))
            {
                // A page saved another program, model folder or context size under the running server's title: the server is not the one
                // the page asked for, and connecting to it would say nothing of that.
                ShowSavedPage(kept.Name, $"{ServerName} runs as it was started: Session, Stop the server first");
                return;
            }

            if (!fromPage && _connection is { Started: true })
            {
                Announce(EventKind.Said, "The server axChatLocal started is running: Session, Models or Choose the model", true);
                return;
            }

            ConnectToServer(running, kept.Model);
            return;
        }

        var program = kept.ServerProgram;
        var folder = kept.ModelsFolder;
        var chatModel = kept.Model;
        var contextSize = kept.ContextSize;
        var modelsMax = _settings.ModelsMax;
        var title = kept.Name;
        _serverStarting = true;
        Announce(EventKind.Busy, $"Starting {ServerName} for {title}", false);
        Do(async () =>
        {
            // The server's record from its start, and whether both checks of the start passed (CH-10.1), so that a start
            // that throws before they did lets its server go: its key never goes to a server that was not checked.
            RunningServer? record = null;
            var checksPassed = false;
            try
            {
                var started = await Task.Run(() => Launch(program, folder, chatModel, contextSize, modelsMax));
                if (IsDisposed)
                {
                    started.Server?.Dispose();
                    return;
                }

                if (started.Problem is { } problem)
                {
                    // Fixed words and option names only (CH-7.4): never a path.
                    Log.Info("axChatLocal: the server was not started");
                    ShowSavedPage(title, problem);
                    return;
                }

                var server = started.Server!;
                record = new RunningServer(server, title, program, folder, contextSize, started.Key!);
                _running = record;
                WatchServer(server);
                var clock = Stopwatch.StartNew();
                var address = LlamaServer.Address(server.Port);
                var ready = await WaitForServer(server, address);
                if (IsDisposed || !ReferenceEquals(_running?.Process, server))
                {
                    return;
                }

                if (!ready)
                {
                    if (!server.HasExited)
                    {
                        StopAtStart(server, $"{ServerName} did not answer within {ServerAnswerTime.TotalSeconds:0} seconds, and is stopped", "it did not answer in time", title);
                    }

                    return;
                }

                Log.Info($"axChatLocal: the server axChatLocal started answered in {clock.ElapsedMilliseconds} ms");
                // CH-10.1: its port listens on this computer alone, by Windows' own table, before its key goes to it.
                var hereAlone = await Task.Run(() => ServerProcess.HereAlone(ServerProcess.ListenersNow(), server.Port));
                if (IsDisposed || !ReferenceEquals(_running?.Process, server))
                {
                    return;
                }

                if (hereAlone is null)
                {
                    StopAtStart(server, ServerProcess.HereAloneNotKnownWords, "Windows' table of listeners was not read", title);
                    return;
                }

                if (hereAlone is false)
                {
                    StopAtStart(server, ServerProcess.NotHereAloneWords, "its port does not listen on this computer alone", title);
                    return;
                }

                // A request without the key is refused, so that no other account of this computer reaches the server.
                var open = await Task.Run(() => ChatRun.ModelsAsync(Http, address, null, _closing.Token));
                if (IsDisposed || !ReferenceEquals(_running?.Process, server))
                {
                    return;
                }

                // Security rule SR-132: The model's server is started with a closed list of options.
                if (!ChatKeys.Refused(open.Status))
                {
                    StopAtStart(server, $"{ServerName} was stopped before its key was sent: it did not refuse a request without the key", "it did not refuse a request without the key", title);
                    return;
                }

                checksPassed = true;
                // CH-10.6: while no rule holds the program (known absent, not "not known"), one sentence after the start's words.
                ConnectToServer(record, chatModel, started.NoRule ? ". " + FirewallRule.NoRuleAtStartWords(Path.GetFileName(program)) : string.Empty);
            }
            catch (Exception)
            {
                // A start that threw before both checks passed: its server stopped first, then let go, the key with it, never
                // sent; the log in fixed words (CH-7.4). Its end, a stop asked, is said by no one (WatchServer). The first
                // exception is the one that goes on, even when letting go throws too.
                if (record is not null && !checksPassed && ReferenceEquals(_running, record))
                {
                    record.Process.Stop();
                    Log.Info("axChatLocal: the server was stopped at its start: the start failed before its checks passed");
                    try
                    {
                        ServerGone();
                    }
                    catch (Exception gone)
                    {
                        Log.Error("axChatLocal: letting the server go after a failed start threw " + gone.GetType().Name);
                    }
                }

                throw;
            }
            finally
            {
                _serverStarting = false;
            }
        });
    }

    /// <summary>A server that failed a check of its start stopped, and that said, written into the conversation and logged in fixed words (CH-7.4).</summary>
    private void StopAtStart(ServerProcess server, string words, string logWords, string saved)
    {
        // Stopped first, then let go, as Stop the server does: a let-go that threw never leaves a server running unrecorded.
        server.Stop();
        ServerGone();
        Log.Info("axChatLocal: the server was stopped at its start: " + logWords);
        _transcript.AddSystemLine(words);
        UpdateStatus();
        ShowSavedPage(saved, words);
    }

    /// <summary>Words of a server that ended by itself, with the way on when no connection is left (CH-10.1).</summary>
    private string WayOn(string words) => _connection is null ? $"{words}. {NotConnectedWords}" : words;

    /// <summary>
    /// The page of llama.cpp (CH-2.1, CH-10.1), a connection of the kind <see cref="ConnectionKinds.LlamaCpp"/>, in its
    /// three modes (<see cref="PageMode"/>): the title (a new connection's alone), the server program with a button
    /// after it that opens the Windows picker and puts the choice into the field (the user's own press, said) and Install
    /// llama.cpp now (<see cref="InstallLlama"/>, always enabled, never the page's own button), the model folder with
    /// its picker's button, the context size, the system prompt, then the mode's buttons. The button Start the server
    /// and connect saves the connection (<see cref="PageAct"/>) and runs <see cref="StartServer"/>, the one start of
    /// Session, Start the server; a saved connection's Save saves alone. What can be judged without the disk is said at
    /// its field (<see cref="LlamaServer.ProgramTypedProblem"/>, <see cref="LlamaServer.FolderTypedProblem"/>,
    /// <see cref="ModelPreset.ContextSizeProblem"/>); the rest comes from the start, which brings the page back with
    /// <paramref name="failure"/>, the connection as saved. The chat model is chosen after the start, from the models
    /// the server lists (reading them needs the disk, never on the window's thread), and kept with the saved connection.
    /// <paramref name="backFromInstall"/>: the page brought back after Install llama.cpp now (the install done, or left
    /// with nothing installed), as it was typed, on that button, where a picker's button leaves the focus; its failure, if
    /// any, is in its text but not said again or sounded. <paramref name="backFromDownload"/>: the same after Download the
    /// model (<see cref="DownloadModel"/>), on that button.
    /// </summary>
    private void ShowLlamaPage(KeptConnection values, PageMode mode, string? failure, bool backFromInstall = false, bool backFromDownload = false)
    {
        if (Replying)
        {
            Refuse(ReplyComingWords);
            return;
        }

        var controls = new FormControls();
        var title = AddTitle(controls, values, mode);
        var program = controls.AddText("Type the path of llama-server.exe, or press Choose the server program", values.ServerProgram);
        controls.AddButton("Choose the server &program", () =>
        {
            if (PickServerProgram(LlamaServer.TypedPath(program.Text)) is { } chosen)
            {
                program.Text = chosen;
                Announce(EventKind.Done, "Chosen: " + Path.GetFileName(chosen), true);
            }
        });
        // Its action is set once the page's fields are made, which it reads (Typed).
        Action? installPressed = null;
        var install = controls.AddButton("&Install llama.cpp now", () => installPressed?.Invoke());
        var folder = controls.AddText("Type the path of your model folder, or press Choose the model folder", values.ModelsFolder);
        controls.AddButton("Choose the model &folder", () =>
        {
            if (PickModelFolder(LlamaServer.TypedPath(folder.Text)) is { } chosen)
            {
                folder.Text = chosen;
                Announce(EventKind.Done, "Chosen: " + Path.GetFileName(chosen.TrimEnd('\\')), true);
            }
        });
        // CH-10.4a: always enabled, never the page's own button; its action, as Install's, once the fields are made.
        Action? downloadPressed = null;
        var download = controls.AddButton("Download the &model " + ModelDownload.Ministral.Title, () => downloadPressed?.Invoke());
        var context = controls.AddText("Type the context size in tokens, the most text the model keeps in mind at once; 8192 when empty",
            values.ContextSize.ToString(System.Globalization.CultureInfo.InvariantCulture));
        var prompt = AddPrompt(controls, values);
        KeptConnection Typed()
        {
            var changed = values.Duplicate();
            changed.Name = title?.Text.Trim() ?? values.Name;
            changed.ServerProgram = LlamaServer.SavedPath(program.Text);
            changed.ModelsFolder = LlamaServer.SavedPath(folder.Text);
            changed.ContextSize = ModelPreset.ContextSizeOf(context.Text);
            changed.SystemPrompt = prompt.Text.ReplaceLineEndings("\n").Trim();
            return changed;
        }

        installPressed = () => InstallLlama(controls, program, Typed, mode, failure);
        downloadPressed = () => DownloadModel(controls, folder, Typed, mode, failure);
        AddPageButtons(controls, values, mode, () => (Typed(), string.Empty), restored =>
        {
            program.Text = restored.ServerProgram;
            folder.Text = restored.ModelsFolder;
            context.Text = restored.ContextSize.ToString(System.Globalization.CultureInfo.InvariantCulture);
            prompt.Text = restored.SystemPrompt.ReplaceLineEndings("\r\n");
        });
        if (backFromInstall)
        {
            controls.StartIn(install);
        }

        if (backFromDownload)
        {
            controls.StartIn(download);
        }

        var back = backFromInstall || backFromDownload;
        const string about = "A connection to llama.cpp's server, which axChatLocal starts on this computer alone with the models of your model folder.";
        var text = PageText(mode, values,
            mode == PageMode.New
                ? $"{about} Type or choose the program, llama-server.exe, and the folder. Start the server and connect saves the connection, then starts the server; the model is chosen once it answers."
                : about,
            "Not started", "Start the server and connect", failure);
        if (failure is not null && !back)
        {
            EventDoor.Raise(EventKind.Failed);
        }

        ShowForm(PageHeading(mode, values, StartServerPageHeading, NotStartedHeading), text, controls, mode == PageMode.Change ? "&Save" : "&Start the server and connect",
            () => PageAct(mode, Typed(), string.Empty, changed => StartServer(changed.Name, fromPage: true)),
            missing: () => PageProblem(title, prompt)
                ?? (LlamaServer.ProgramTypedProblem(program.Text) is { } noProgram ? (program, noProgram)
                : LlamaServer.FolderTypedProblem(folder.Text) is { } noFolder ? (folder, noFolder)
                : ModelPreset.ContextSizeProblem(context.Text) is { } badSize ? (context, badSize) : null),
            cancelled: () => LeavePage(mode, values.Name),
            sayText: failure is not null && !back,
            // Fixed words in the recent actions (Notice.Recorded): a saved connection's page is titled by its name.
            recorded: mode switch { PageMode.New => StartServerPageHeading, PageMode.Change => ChatForm.SavedPageRecorded, _ => NotStartedHeading });
    }

    /// <summary>The heading of the page of llama.cpp's server for a new connection, and its words in the recent actions.</summary>
    private const string StartServerPageHeading = "Start llama.cpp's server";

    /// <summary>The heading of that page after a failure, and its words in the recent actions.</summary>
    private const string NotStartedHeading = "Not started";

    /// <summary>
    /// The page's Install llama.cpp now (CH-10.1; bundle AX-2.9), pressed by the user alone, never at the window's start
    /// or the page's opening. First winget's folder is looked in, off the window's thread (<see cref="LlamaInstall"/>):
    /// found, nothing is installed, the server program's field takes the path and that is said. Otherwise the page closes
    /// for the bundle's install (its consent, its progress notice, its failure notice), with what was typed kept; when the
    /// install ends well the page comes back with the path in the field, or, when winget's folder holds no server
    /// axChatLocal can take, with the field as it was and the words that say so; when it ends with nothing installed the
    /// page comes back as it was. Each time on this button (<see cref="ShowLlamaPage"/>'s backFromInstall).
    /// </summary>
    private void InstallLlama(FormControls controls, AxKitTextBox program, Func<KeptConnection> typed, PageMode mode, string? failure)
    {
        var local = AppPaths.LocalAppData;
        Do(async () =>
        {
            var found = await Task.Run(() => LlamaInstall.ServerIn(local));
            // The page left meanwhile: nothing is filled under another view.
            if (IsDisposed || !NoticeOpen || !ReferenceEquals(Overlay.Shown?.Custom, controls))
            {
                return;
            }

            if (found is not null)
            {
                program.Text = found;
                Log.Info("axChatLocal: llama.cpp was found in winget's folder; nothing installed");
                Announce(EventKind.Done, LlamaInstall.FoundWords, true);
                return;
            }

            var values = typed();
            string? installed = null;
            CloseNotice(() => InstallProgram(ProgramInstall.LlamaCpp,
                () =>
                {
                    installed = LlamaInstall.ServerIn(local);
                    return installed is not null || LlamaInstall.PackageIn(local);
                },
                () => BackFromLlamaInstall(values, mode, failure, installed),
                left: () => ShowLlamaPage(values, mode, failure, backFromInstall: true)));
        });
    }

    /// <summary>
    /// The page again after an install that ended well (CH-10.1, CH-10.6): the server program's field filled with the
    /// path found, said after the page's opening; or, when winget's folder holds no server axChatLocal can take, the field
    /// as it was and the words that send the user to Choose the server program, logged in fixed words. While another
    /// notice shows (the user went on while the install ran), or a reply is coming, the page is not shown: the words
    /// are said alone, never the page's own.
    /// With the server found, the rules are read first, off the window's thread: unless the rule for it is there, the
    /// question whether to add it comes before the page (<see cref="FirewallRule.InstalledTitle"/>), Add the rule now
    /// first, Not now the way out; either answer ends on the page, the outcome of Add said before the page's own words.
    /// </summary>
    private void BackFromLlamaInstall(KeptConnection values, PageMode mode, string? failure, string? found)
    {
        if (found is null)
        {
            Log.Info("axChatLocal: llama.cpp's install ended well, but its server was not found in winget's folder");
        }

        var words = found is null ? LlamaInstall.NotFoundWords : LlamaInstall.InstalledWords;
        var shown = values.Duplicate();
        if (found is not null)
        {
            shown.ServerProgram = found;
        }

        // The page back, on the button, with its words after the page's opening and the rule's outcome before them; or,
        // while another notice shows or a reply is coming (the page is not shown then), the words alone, never the page's.
        void Back(EventKind kind, string? outcome)
        {
            if (NoticeOpen || Replying)
            {
                SayOutcomeAndPage(kind, outcome, found is null ? words : "Install llama.cpp now, on the page of llama.cpp, fills the server program's field", true);
                return;
            }

            ShowLlamaPage(shown, mode, failure, backFromInstall: true);
            // After the form's own words ("Start llama.cpp's server, form"), never over them.
            BeginInvoke(() => SayOutcomeAndPage(kind, outcome, words, false));
        }

        if (found is null || NoticeOpen)
        {
            Back(EventKind.Said, null);
            return;
        }

        Do(async () =>
        {
            var blocked = await Task.Run(() => FirewallRule.BlocksNow(found));
            if (IsDisposed)
            {
                return;
            }

            if (NoticeOpen)
            {
                Back(EventKind.Said, null);
                return;
            }

            if (blocked == true)
            {
                Back(EventKind.Done, null);
                return;
            }

            // CH-10.6: asked once, there and then; the rule absent or not known. It arrives by itself, after a program, with
            // the chime of such a notice, and holds its keys for a moment (bundle AX-6.4); its confirming answer first.
            ShowNotice(new Notice(FirewallRule.InstalledTitle, FirewallRule.InstalledText(Path.GetFileName(found)),
            [
                new OverlayChoice("&Add the rule now", () => AddFirewallRule(found, Back), IsDefault: true),
                new OverlayChoice("&Not now", () => Back(EventKind.Done, null), IsCancel: true),
            ]).ByItself() with
            {
                Recorded = FirewallRule.InstalledTitle,
            });
        });
    }

    /// <summary>
    /// What a start came to: the server with its key, or why it was not started; <paramref name="NoRule"/>, that Windows
    /// Firewall's rules were read and hold no rule for the program (CH-10.6), false when they hold one or were not read.
    /// </summary>
    private sealed record Launched(ServerProcess? Server, string? Key, string? Problem, bool NoRule = false);

    /// <summary>
    /// The start itself, off the window's thread (root rule 3): the program and the folder checked; Windows Firewall's
    /// rules read for the program (CH-10.6); the build's help read, without the key; a new key for this start, in the
    /// server's environment and in this window's memory alone; a free port, the preset, the options checked against the
    /// help, then the server started; every refusal in words.
    /// </summary>
    private static Launched Launch(string program, string folder, string chatModel, int contextSize, int modelsMax)
    {
        if ((LlamaServer.ProgramProblem(program) ?? LlamaServer.FolderProblem(folder)) is { } problem)
        {
            return new Launched(null, null, problem);
        }

        var noRule = FirewallRule.BlocksNow(program) == false;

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
        var (preset, presetProblem) = ModelPreset.Text(ModelPreset.FromChoices(ModelPreset.FilesIn(folder), chatModel), contextSize);
        if (preset is null)
        {
            return new Launched(null, null, presetProblem);
        }

        try
        {
            // axKit's own file at a place it chose, from the user's own choices: a start the user allowed writes it, as
            // the settings door would not (ToolDoor.WriteOwnFile).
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
            return new Launched(ServerProcess.Launch(plan, LlamaServer.Environment(parent, key)), key, null, noRule);
        }
        catch (InvalidOperationException ex) when (ex.Message is ServerProcess.NoJobWords or ChildJob.RefusedWords)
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
    private void WatchServer(ServerProcess server)
    {
        Do(async () =>
        {
            var code = await server.Ended;
            // Asked before the dispose, which stops what is left and so counts as a stop asked.
            var stopAsked = server.StopAsked;
            server.Dispose();
            if (IsDisposed || !ReferenceEquals(_running?.Process, server))
            {
                return;
            }

            ServerGone();
            if (stopAsked)
            {
                return;
            }

            // CH-7.4: numbers and fixed words only.
            Log.Info($"axChatLocal: the server axChatLocal started ended by itself, code {code}");
            Announce(EventKind.ProgramEnded, WayOn($"{ServerName} ended by itself, {ServerProcess.EndWords(code)}. Session, Start the server starts it again"), true);
        });
    }

    /// <summary>
    /// Session, Safety (F7; CH-10.6), said on demand, each fact read as it is asked, off the window's thread: whether
    /// the server axChatLocal started is running and listens on this computer alone (Windows' table of listeners; "not
    /// known" when Windows does not give it); whether
    /// Windows Firewall has an active rule that blocks the server program's outgoing traffic (the registry, read
    /// only; "not known" when it cannot be read); and where the rule is shown.
    /// </summary>
    private void SaySafety()
    {
        var server = _running is { Process.HasExited: false } running ? running.Process : null;
        var program = ServerProgramNow;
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
    /// The server program Session, Safety and Block the server's traffic name (CH-10.6): the program the running server
    /// was started with, whatever has become of its connection since; with none running, the program of the one used
    /// last when it is llama.cpp's, else of the first llama.cpp one; empty for none (<see cref="Connections.ProgramNamed"/>).
    /// </summary>
    private string ServerProgramNow =>
        Connections.ProgramNamed(_running is { Process.HasExited: false } running ? running.Program : null, _settings.Connections, _settings.LastConnection);

    /// <summary>
    /// Session, Block the server's traffic (CH-10.6): the Windows Firewall rule offered for the server program of
    /// <see cref="ServerProgramNow"/>, in a notice with the exact command: Add the rule now first (<see cref="AddFirewallRule"/>),
    /// then Copy the command, which stays, and Close. Its first answer starts a program, so the notice holds its keys
    /// for a moment whoever opened it (bundle AX-6.4).
    /// </summary>
    private void ShowFirewallRule()
    {
        var program = ServerProgramNow;
        if (program.Length == 0)
        {
            Refuse(FirewallRule.NoProgramWords);
            return;
        }

        var command = FirewallRule.Command(program);
        ShowNotice(new Notice(FirewallRule.Title, FirewallRule.Words(program),
        [
            new OverlayChoice("&Add the rule now", () => AddFirewallRule(program, (kind, words) => SayRuleOutcome(kind, words, true)), IsDefault: true),
            new OverlayChoice("&Copy the command", () => CopyText(command, "Copied: run it in PowerShell opened as administrator"), StaysOpen: true),
            new OverlayChoice("C&lose", () => Announce(EventKind.Cancelled, "Closed", false), IsCancel: true),
        ])
        {
            Recorded = FirewallRule.Title,
        }.ByUser());
    }

    /// <summary>Add the rule now is on its way: a second one is refused until it is done.</summary>
    private bool _addingRule;

    /// <summary>
    /// Add the rule now (CH-10.6), from the notice of Block the server's traffic and from the question after Install
    /// llama.cpp now, the user's own answer each time and never unasked: off the window's thread, the rules read first
    /// (the rule there already: nothing started); in a window of a test run, live or not, or for a path that is not
    /// llama.cpp's server there, nothing started (<see cref="FirewallRule.AddProblem(string)"/>, which Add asks again);
    /// then Windows PowerShell started with administrator rights for the rule's one command (<see cref="FirewallRule.Add"/>,
    /// which asks the door of axKit Tools), Windows asking the user as its settings have it; then the rules read again and
    /// what is true said through
    /// <paramref name="said"/>, with its kind. One at a time; nothing is said once the window has closed. The log gets
    /// fixed words alone, never the program's path (CH-7.4).
    /// </summary>
    private void AddFirewallRule(string program, Action<EventKind, string> said)
    {
        if (_addingRule)
        {
            EventDoor.Raise(EventKind.Refused);
            said(EventKind.Refused, FirewallRule.AddingAlreadyWords);
            return;
        }

        var name = Path.GetFileName(program);
        _addingRule = true;
        Do(async () =>
        {
            try
            {
                var before = await Task.Run(() => FirewallRule.BlocksNow(program));
                if (IsDisposed)
                {
                    return;
                }

                if (before == true)
                {
                    said(EventKind.Done, FirewallRule.AlreadyWords(name));
                    return;
                }

                // A window of a test run, live or not, or a path that is not llama.cpp's server there: nothing is started,
                // and Windows' question is never said to come (FirewallRule.Add asks the same again before its start).
                var problem = await Task.Run(() => FirewallRule.AddProblem(program));
                if (IsDisposed)
                {
                    return;
                }

                if (problem is not null)
                {
                    Log.Info("axChatLocal: the firewall rule was not added: refused before any start (a test run, or not llama.cpp's server)");
                    EventDoor.Raise(EventKind.Refused);
                    said(EventKind.Refused, problem);
                    return;
                }

                Announce(EventKind.Busy, FirewallRule.AskingWords, true);
                var end = await Task.Run(() => FirewallRule.Add(program));
                Log.Info("axChatLocal: Add the rule now ended: " + end);
                if (IsDisposed)
                {
                    return;
                }

                bool? after = null;
                if (end is FirewallAddEnd.Ended or FirewallAddEnd.StillRunning)
                {
                    after = await Task.Run(() => FirewallRule.BlocksNow(program));
                    if (IsDisposed)
                    {
                        return;
                    }

                    Log.Info("axChatLocal: after Add the rule now the rule is " + (after switch { true => "there", false => "not there", null => "not known" }));
                }

                var words = FirewallRule.AddedWords(end, after, name);
                said(end == FirewallAddEnd.Declined ? EventKind.Cancelled : after == true ? EventKind.Done : EventKind.Failed, words);
            }
            finally
            {
                _addingRule = false;
            }
        });
    }

    /// <summary>
    /// The words of Add the rule now, or of the page after an install, said with a failure's sound where they are one; a
    /// refusal's sound is raised where the refusal is made, on the line before its words.
    /// </summary>
    private void SayRuleOutcome(EventKind kind, string words, bool interrupt)
    {
        if (kind == EventKind.Failed)
        {
            EventDoor.Raise(EventKind.Failed);
        }

        Announce(kind, words, interrupt);
    }

    /// <summary>
    /// The outcome of Add the rule now, if any, and then the words of the page after an install, as one sentence of the
    /// outcome's kind; but a refusal's reason goes alone with the refused kind and the page's words after it as said
    /// (bundle AX-7.3c), so that Options, Say why a command is refused turns off the reason and never what the install
    /// did. The window joins the two as they come close together.
    /// </summary>
    private void SayOutcomeAndPage(EventKind kind, string? outcome, string page, bool interrupt)
    {
        if (outcome is not null && kind == EventKind.Refused)
        {
            SayRuleOutcome(kind, outcome, interrupt);
            Announce(EventKind.Said, page, false);
            return;
        }

        SayRuleOutcome(kind, (outcome is null ? string.Empty : outcome + ". ") + page, interrupt);
    }

    /// <summary>
    /// The connection to the server axChatLocal started (CH-10.1): its models asked with its key, the kept or the preset's
    /// chat model taken when it lists it, else offered as Go offers them; the connection is its saved connection's,
    /// with the key of the server's start, which a server started before is connected to again with. A failure brings
    /// the saved connection's page back with it. <paramref name="after"/> follows the connection's words in the same
    /// announcement (the start's sentence about the firewall rule, CH-10.6).
    /// </summary>
    private void ConnectToServer(RunningServer running, string? preferred, string after = "")
    {
        var server = running.Process;
        var key = running.Key;
        var saved = running.Connection;
        var address = LlamaServer.Address(server.Port);
        // Each start of the server is an origin of its own: a waiting offer of an older Go or start goes.
        var origin = BeginOffers(server);
        Do(async () =>
        {
            var answer = await Task.Run(() => ChatRun.ModelsAsync(Http, address, key, _closing.Token));
            if (IsDisposed || !ReferenceEquals(_running?.Process, server))
            {
                return;
            }

            Log.Info($"axChatLocal: the model list of the server axChatLocal started answered {answer.Status}, {answer.Models?.Count ?? 0} models");
            if (answer.Failure is { } failure)
            {
                ShowSavedPage(saved, failure);
                return;
            }

            var model = preferred is { Length: > 0 } ? preferred : string.Empty;
            Offer(new Connection(Dialects.LlamaCpp, address, key, string.Empty, saved, Started: true), answer.Models ?? [], model, takeKept: model.Length > 0, origin, after);
        });
    }

    /// <summary>
    /// The running server let go (CH-10.1), its key with it, and a connection to it gone: the one way while the window
    /// lives, from Session, Stop the server (<see cref="StopServer"/>), a failed check of its start
    /// (<see cref="StopAtStart"/>), a start that threw before its checks passed (<see cref="StartServer"/>) and its end by
    /// itself (<see cref="WatchServer"/>). The process itself is stopped or disposed by the caller; the window's close lets
    /// the record go with the window (OnFormClosing), without this method.
    /// </summary>
    private void ServerGone()
    {
        _running = null;
        if (_connection is { Started: true })
        {
            _connection = null;
            SetTitle(null);
            UpdateStatus();
        }
    }

    /// <summary>Session, Stop the server (CH-10.1): the server and its model processes ended at once; a connection to it is gone.</summary>
    private void StopServer()
    {
        if (_running is not { Process.HasExited: false } running)
        {
            Refuse("No server started by axChatLocal is running");
            return;
        }

        _run?.Cancel();
        // Stopped at once; its watch disposes it once it has ended (WatchServer).
        running.Process.Stop();
        ServerGone();
        Log.Info("axChatLocal: the server axChatLocal started was stopped");
        Announce(EventKind.Done, ServerName + " is stopped", true);
    }

    /// <summary>
    /// The Windows file picker of the server program (the page of llama.cpp's button Choose the server program),
    /// opened beside <paramref name="current"/>: the program chosen, or null when none was or it is no program (said).
    /// </summary>
    private string? PickServerProgram(string current)
    {
        var start = current.Length > 0 && Path.IsPathFullyQualified(current) ? Path.GetDirectoryName(current) : null;
        if (ChooseFile("Choose llama.cpp's server, llama-server.exe", "llama.cpp's server (llama-server.exe)|llama-server.exe|Programs (*.exe)|*.exe", start) is not { } chosen)
        {
            return null;
        }

        // The picker found the file; only its kind is checked here, with no read of the disk on the window's thread
        // (root rule 3). Start the server checks it is still there, off the thread.
        if (!LlamaServer.IsProgramFile(chosen))
        {
            Refuse(LlamaServer.NotAProgram);
            return null;
        }

        return chosen;
    }

    /// <summary>The Windows folder picker of the model folder (the page of llama.cpp's button Choose the model folder), opened on <paramref name="current"/>: the folder chosen, or null.</summary>
    private string? PickModelFolder(string current) =>
        ChooseFolder("Choose the folder of your model files (.gguf)", current.Length > 0 && Path.IsPathFullyQualified(current) ? current : null);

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

        if (OwnListRefused())
        {
            return;
        }

        Announce(EventKind.Busy, ModelChoice.AskingWords, false);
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

            // Asked again: a request can have arrived while the list was on its way.
            if (OwnListRefused())
            {
                return;
            }

            var start = Math.Max(0, models.ToList().FindIndex(model => model.Id == connection.Model));
            Input.Visible = false;
            Area.ShowList("Models on the server", [.. models.Select(RouterModels.Row)], start, null, focus: true, hold: true, byItself: false,
                (index, _) =>
                {
                    CloseArea();
                    ShowModelActions(connection, models[index]);
                },
                () =>
                {
                    CloseArea();
                    Announce(EventKind.Cancelled, CancelledWords, true);
                });
        });
    }

    /// <summary>What can be done with one model (CH-10.3): Load it or Unload it by its state, and Use it in this conversation (CH-2.5).</summary>
    private void ShowModelActions(Connection connection, RouterModel model)
    {
        if (OwnListRefused())
        {
            return;
        }

        var unloads = RouterModels.Unloads(model.State);
        var shown = ModelChoice.Shown(model.Id);
        Input.Visible = false;
        Area.ShowList("What to do with " + shown, [unloads ? "Unload it" : "Load it", "Use it in this conversation"], 0, null, focus: true, hold: true, byItself: false,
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
                Announce(EventKind.Cancelled, CancelledWords, true);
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
