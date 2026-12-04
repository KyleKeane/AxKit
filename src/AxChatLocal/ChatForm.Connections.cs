using AxChatLocal.Core;
using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Forms;

namespace AxChatLocal;

/// <summary>
/// The kept connections and the choice of the model (SPEC.md CH-1.3, CH-2.4, CH-2.5): the start on a kept connection,
/// Session, Connect to (the kept connections and the form), Session, Connections (rename, remove), Session, Choose the
/// model. A connection is kept by its name with its dialect, address and model, never its key (<see cref="Connections"/>).
/// </summary>
public sealed partial class ChatForm
{
    /// <summary>The last row of Session, Connect to: the connection form, for a server not kept yet.</summary>
    private const string NewConnectionRow = "A new connection: the form";

    /// <summary>
    /// The start (CH-1.3): the kept connection the command line names, or with none the one used last, opened with no
    /// form; with no kept connection, the form. A name no connection has brings the form with that said.
    /// </summary>
    private void OpenAtStart()
    {
        if (_openName is { } name)
        {
            if (Connections.Find(_settings.Connections, name) is { } named)
            {
                OpenKept(named);
                return;
            }

            ShowConnectForm($"No connection is kept by the name {name}");
            return;
        }

        if (Connections.Find(_settings.Connections, _settings.LastConnection) is { } last)
        {
            if (last.Started)
            {
                AskToStartServer(last);
                return;
            }

            OpenKept(last);
            return;
        }

        ShowConnectForm(null);
    }

    /// <summary>
    /// A plain start whose connection used last is the server axChatLocal starts (CH-1.3, CH-10.1): starting a program is
    /// an act, so it is asked first, on its confirming answer; No brings the connection form.
    /// </summary>
    private void AskToStartServer(KeptConnection kept) =>
        ShowNotice(Notice.Ask("Start llama.cpp's server?",
            $"The connection used last is {kept.Name}: axChatLocal starts your llama-server on this computer and connects to it. No brings the connection form instead.",
            "&Start it", () => OpenKept(kept),
            "&No", () => ShowConnectForm(null)));

    /// <summary>A kept connection opened (CH-2.4): the server axChatLocal starts is started; any other is asked for its models with its kept key, its kept model taken when the server lists it; a failure brings the form with the address filled in.</summary>
    private void OpenKept(KeptConnection kept)
    {
        Announce(EventKind.Busy, "Opening " + kept.Name, false);
        if (kept.Started)
        {
            StartServer(kept.Model);
            return;
        }

        Go(Dialects.Find(kept.Dialect), kept.Address, string.Empty, kept.Model);
    }

    /// <summary>The connection that answered, kept by its name and used last (CH-2.4); for the server axChatLocal started, its model is the preset's chat model (CH-10.4); the form's address and model follow any other.</summary>
    private void KeepConnection(Connection connection)
    {
        var address = connection.Address.AbsoluteUri.TrimEnd('/');
        // Kept on copies beside the window's own list, set whole inside the action (M3: a refused change leaves the window as it was).
        // A remembered connection, as a recent list is: in a run through axKit Tools left out without a word, never the
        // settings refusal after a connection that worked (KeepRecent; the look at 6da8155d, L4).
        var connections = KeptCopies();
        var last = Connections.Keep(connections, connection.Dialect.Name, address, connection.Model, connection.Started);
        KeepRecent<ChatSettings>(settings =>
        {
            settings.Connections = [.. connections];
            settings.LastConnection = last;
            if (connection.Started)
            {
                settings.ChatModel = connection.Model;
            }
            else
            {
                settings.Dialect = connection.Dialect.Name;
                settings.Address = address;
                settings.Model = connection.Model;
            }
        });
    }

    /// <summary>Session, Connect to (CH-2.4): the kept connections in the field's place, the one used last selected, and the form last; with none kept, the form.</summary>
    private void ConnectTo()
    {
        if (Replying)
        {
            Refuse(ReplyComingWords);
            return;
        }

        var kept = _settings.Connections.ToList();
        if (kept.Count == 0)
        {
            ShowConnectForm(null);
            return;
        }

        var start = Math.Max(0, kept.FindIndex(connection => string.Equals(connection.Name, _settings.LastConnection, StringComparison.OrdinalIgnoreCase)));
        Input.Visible = false;
        Area.ShowList("Connect to", [.. kept.Select(connection => connection.Name), NewConnectionRow], start, null, focus: true, hold: true,
            (index, _) =>
            {
                CloseArea();
                if (index >= kept.Count)
                {
                    ShowConnectForm(null);
                    return;
                }

                OpenKept(kept[index]);
            },
            () =>
            {
                CloseArea();
                Announce(EventKind.Cancelled, _connection is null ? NotConnectedWords : StillConnectedWords, true);
            });
    }

    /// <summary>Session, Connections (CH-2.4): the kept connections in the field's place; Enter on one opens its form, its name to change or the connection to remove.</summary>
    private void EditConnections()
    {
        var kept = _settings.Connections.ToList();
        if (kept.Count == 0)
        {
            Announce(EventKind.NothingFound, "No connection is kept: a connection is kept once it answers", true);
            return;
        }

        Input.Visible = false;
        Area.ShowList("Connections", [.. kept.Select(Described)], 0, null, focus: true, hold: true,
            (index, _) =>
            {
                CloseArea();
                EditConnection(kept[index]);
            },
            () =>
            {
                CloseArea();
                Announce(EventKind.Cancelled, "Cancelled", true);
            });
    }

    /// <summary>A kept connection as a row: its name, and the model where there is one.</summary>
    private static string Described(KeptConnection connection) =>
        connection.Model.Length > 0 ? $"{connection.Name}, model {ModelChoice.Shown(connection.Model)}" : connection.Name;

    /// <summary>
    /// The form of one kept connection: its name and its system prompt (CH-5.1, empty at first), which Save takes, and
    /// the button Remove this connection, which removes it at once and closes the form (nothing of it is lost that a
    /// connection does not make again: its key stays). The system prompt is kept with the connection in the settings,
    /// encrypted for the Windows account, and goes first in every request from the next message on.
    /// </summary>
    private void EditConnection(KeptConnection connection)
    {
        var controls = new FormControls();
        var name = controls.AddText("Type the connection's name", connection.Name);
        var prompt = controls.AddLines("Type the system prompt, sent first with every message on this connection; empty sends none", 4, connection.SystemPrompt);
        // The name selected, so that what is typed replaces it; the button's letter (Alt+R) removes from anywhere in the form.
        controls.StartIn(name, selectContents: true);
        controls.AddButton("&Remove this connection", () => CloseNotice(() => RemoveConnection(connection.Name)));
        var where = connection.Started ? "the llama.cpp server axChatLocal starts itself" : connection.Address;
        ShowForm("Connection", $"The connection {connection.Name}: {where}. Change its name or its system prompt and press Save, or press Remove this connection. The system prompt is kept with the connection in axChatLocal's settings, encrypted for your Windows account. Its key, if one is kept, stays until Session, Forget the kept key.", controls, "&Save",
            () =>
            {
                var old = connection.Name;
                // The change made on copies beside the window's own list (M3): nothing of the window changes before the settings take it.
                var connections = KeptCopies();
                if (Connections.Rename(connections, old, name.Text) is { } problem)
                {
                    Refuse(problem);
                    return;
                }

                var changed = Connections.Find(connections, name.Text)!;
                var text = prompt.Text.ReplaceLineEndings("\n").Trim();
                var promptChanged = text != connection.SystemPrompt;
                changed.SystemPrompt = text;
                var current = string.Equals(_settings.LastConnection, old, StringComparison.OrdinalIgnoreCase);

                // The last connection as each side holds it, the window's and the file's (the second look at 6c130610,
                // L3): another window may have connected elsewhere since.
                if (!SettingsChanged<ChatSettings>(settings =>
                    {
                        settings.Connections = [.. connections];
                        if (string.Equals(settings.LastConnection, old, StringComparison.OrdinalIgnoreCase))
                        {
                            settings.LastConnection = changed.Name;
                        }
                    }))
                {
                    return;
                }

                if (current && _connection is not null)
                {
                    // CH-5.1: the connection in use sends its new system prompt from the next message.
                    _conversation.SystemPrompt = text;
                }

                var renamed = old != changed.Name;
                Announce(EventKind.Done, (renamed, promptChanged) switch
                {
                    (false, false) => "Nothing changed",
                    (true, false) => "Renamed " + changed.Name,
                    (false, true) => "System prompt saved" + (current && _connection is not null ? ", sent from the next message" : string.Empty),
                    _ => $"Renamed {changed.Name}, its system prompt saved",
                }, true);
            },
            missing: () => Connections.RenameProblem(_settings.Connections, connection.Name, name.Text) is { } why ? (name, why)
                : Connections.SystemPromptProblem(prompt.Text) is { } tooLong ? (prompt, tooLong) : null,
            cancelled: () => Announce(EventKind.Cancelled, "Cancelled", true));
    }

    /// <summary>A kept connection removed (Session, Connections): the one used last too, so that the next start opens the form or another.</summary>
    private void RemoveConnection(string name)
    {
        var connections = KeptCopies();
        if (!Connections.Remove(connections, name))
        {
            Refuse($"No connection is kept by the name {name}");
            return;
        }

        // The last connection as each side holds it, the window's and the file's (the second look at 6c130610, L3).
        if (!SettingsChanged<ChatSettings>(settings =>
            {
                settings.Connections = [.. connections];
                if (string.Equals(settings.LastConnection, name, StringComparison.OrdinalIgnoreCase))
                {
                    settings.LastConnection = string.Empty;
                }
            }))
        {
            return;
        }

        Announce(EventKind.Done, "Removed " + name, true);
    }

    /// <summary>The window's kept connections as copies, for a change made beside them and set whole once the settings take it (M3).</summary>
    private List<KeptConnection> KeptCopies() => [.. _settings.Connections.Select(connection => connection.Copy())];

    /// <summary>
    /// Session, Choose the model (CH-2.5): the server's model list asked again, off the window's thread, and offered in
    /// the field's place with the model in use selected; the choice holds from the next message.
    /// </summary>
    private void ChooseModel()
    {
        if (_connection is not { } connection)
        {
            Refuse(NotConnectedWords);
            return;
        }

        if (Replying)
        {
            Refuse(ReplyComingWords);
            return;
        }

        Announce(EventKind.Busy, "Asking the server for its models", false);
        Do(async () =>
        {
            var answer = await Task.Run(() => ChatRun.ModelsAsync(Http, connection.Address, connection.Key, _closing.Token));
            if (IsDisposed || !ReferenceEquals(_connection, connection))
            {
                return;
            }

            // CH-7.4: numbers and fixed words only.
            Log.Info($"axChatLocal: the model list answered {answer.Status}, {answer.Models?.Count ?? 0} models");
            if (answer.Failure is { } failure)
            {
                Announce(EventKind.Failed, "Failed: " + failure, true);
                return;
            }

            var models = answer.Models ?? [];
            if (models.Count == 0)
            {
                Announce(EventKind.NothingFound, "The server lists no model to choose: it answers with its own", true);
                return;
            }

            var start = Math.Max(0, models.ToList().IndexOf(connection.Model));
            Input.Visible = false;
            Area.ShowList("Choose the model", [.. models.Select(ModelChoice.Shown)], start, null, focus: true, hold: true,
                (index, _) =>
                {
                    CloseArea();
                    UseModel(models[index]);
                },
                () =>
                {
                    CloseArea();
                    Announce(EventKind.Cancelled, "The model stays " + ModelChoice.Shown(connection.Model), true);
                });
        });
    }

    /// <summary>The model of the conversation changed (CH-2.5): from the next message, kept with the connection, its caution written when the conversation has none for it (CH-6.1).</summary>
    private void UseModel(string model)
    {
        if (_connection is not { } connection)
        {
            Refuse(NotConnectedWords);
            return;
        }

        var shown = ModelChoice.Shown(model);
        if (connection.Model == model)
        {
            Announce(EventKind.Said, "The model is " + shown + " already", true);
            return;
        }

        _connection = connection with { Model = model };
        _conversation.Model = model;
        KeepConnection(_connection);
        _transcript.AddSystemLine($"The model is now {shown}, from the next message");
        _transcript.AddCaution(CautionWho(_connection));
        SetTitle(new Opened(shown));
        UpdateStatus();
        Announce(EventKind.Done, $"The model is now {shown}, from the next message", true);
    }
}
