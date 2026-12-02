using AxChat.Core;
using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Forms;

namespace AxChat;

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
    /// A plain start whose connection used last is the server axChat starts (CH-1.3, CH-10.1; the second look at C2,
    /// M2): starting a program is an act, so it is asked first, on its confirming answer; No brings the connection form.
    /// </summary>
    private void AskToStartServer(KeptConnection kept) =>
        ShowNotice(Notice.Ask("Start llama.cpp's server?",
            $"The connection used last is {kept.Name}: axChat starts your llama-server on this computer and connects to it. No brings the connection form instead.",
            "&Start it", () => OpenKept(kept),
            "&No", () => ShowConnectForm(null)));

    /// <summary>A kept connection opened (CH-2.4): the server axChat starts is started; any other is asked for its models with its kept key, its kept model taken when the server lists it; a failure brings the form with the address filled in.</summary>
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

    /// <summary>The connection that answered, kept by its name and used last (CH-2.4); for the server axChat started, its model is the preset's chat model (CH-10.4); the form's address and model follow any other.</summary>
    private void KeepConnection(Connection connection)
    {
        var address = connection.Address.AbsoluteUri.TrimEnd('/');
        // CH-7.2 (C5): the certificate the user trusted for its server kept with it, sealed in the settings, and with
        // every kept connection to that server's host and port (C5b, M3); axChat's own server's never (L6).
        var certificate = connection.Started ? string.Empty : _trust.UserPinOf(connection.Address) ?? string.Empty;
        _settings.LastConnection = Connections.Keep(_settings.Connections, connection.Dialect.Name, address, connection.Model, connection.Started, certificate);
        if (!connection.Started)
        {
            Connections.ShareCertificate(_settings.Connections, connection.Address, certificate);
        }

        if (connection.Started)
        {
            _settings.ChatModel = connection.Model;
        }
        else
        {
            _settings.Dialect = connection.Dialect.Name;
            _settings.Address = address;
            _settings.Model = connection.Model;
        }

        SaveSettings();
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
    /// encrypted for the Windows account (the second look at C4, H2), and goes first in every request from the next
    /// message on.
    /// </summary>
    private void EditConnection(KeptConnection connection)
    {
        var controls = new FormControls();
        var name = controls.AddText("Type the connection's name", connection.Name);
        var prompt = controls.AddLines("Type the system prompt, sent first with every message on this connection; empty sends none", 4, connection.SystemPrompt);
        // The name selected, so that what is typed replaces it; the button's letter (Alt+R) removes from anywhere in the form.
        controls.StartIn(name, selectContents: true);
        controls.AddButton("&Remove this connection", () => CloseNotice(() => RemoveConnection(connection.Name)));
        var trusted = string.Empty;
        if (connection.Certificate.Length > 0)
        {
            // CH-7.2 (C5): a certificate trusted for this connection's server is removed here alone, so that a new one
            // is asked about at the next connection.
            controls.AddButton("Forget the &trusted certificate", () => CloseNotice(() => ForgetCertificate(connection.Name)));
            trusted = $" The certificate you trusted for its server has the fingerprint {ServerTrust.Grouped(connection.Certificate)}; Forget the trusted certificate removes it, and the next connection asks again.";
        }

        var where = connection.Started ? "the llama.cpp server axChat starts itself" : connection.Address;
        ShowForm("Connection", $"The connection {connection.Name}: {where}. Change its name or its system prompt and press Save, or press Remove this connection. The system prompt is kept with the connection in axChat's settings, encrypted for your Windows account. Its key, if one is kept, stays until Session, Forget the kept key.{trusted}", controls, "&Save",
            () =>
            {
                var old = connection.Name;
                if (Connections.Rename(_settings.Connections, old, name.Text) is { } problem)
                {
                    Refuse(problem);
                    return;
                }

                var text = prompt.Text.ReplaceLineEndings("\n").Trim();
                var promptChanged = text != connection.SystemPrompt;
                connection.SystemPrompt = text;
                var current = string.Equals(_settings.LastConnection, old, StringComparison.OrdinalIgnoreCase);
                if (current)
                {
                    _settings.LastConnection = connection.Name;
                    if (_connection is not null)
                    {
                        // CH-5.1: the connection in use sends its new system prompt from the next message.
                        _conversation.SystemPrompt = text;
                    }
                }

                SaveSettings();
                var renamed = old != connection.Name;
                Announce(EventKind.Done, (renamed, promptChanged) switch
                {
                    (false, false) => "Nothing changed",
                    (true, false) => "Renamed " + connection.Name,
                    (false, true) => "System prompt saved" + (current && _connection is not null ? ", sent from the next message" : string.Empty),
                    _ => $"Renamed {connection.Name}, its system prompt saved",
                }, true);
            },
            missing: () => Connections.RenameProblem(_settings.Connections, connection.Name, name.Text) is { } why ? (name, why)
                : Connections.SystemPromptProblem(prompt.Text) is { } tooLong ? (prompt, tooLong) : null,
            cancelled: () => Announce(EventKind.Cancelled, "Cancelled", true));
    }

    /// <summary>
    /// The certificate trusted for a kept connection's server forgotten (CH-7.2, C5): its pin removed from the settings,
    /// for every kept connection to that server's host and port, since the pin is one per host and port (C5b, M3), and
    /// from this window; the next connection asks again.
    /// </summary>
    private void ForgetCertificate(string name)
    {
        if (Connections.Find(_settings.Connections, name) is not { } connection)
        {
            Refuse($"No connection is kept by the name {name}");
            return;
        }

        connection.Certificate = string.Empty;
        if (AddressRule.Check(connection.Address).Address is { } address)
        {
            Connections.ShareCertificate(_settings.Connections, address, string.Empty);
            _trust.Pin(address, null);
        }

        SaveSettings();
        Announce(EventKind.Done, $"The trusted certificate of {name} is forgotten: the next connection asks again", true);
    }

    /// <summary>Each kept connection's trusted certificate pinned in this window (CH-7.2, C5), at its start.</summary>
    private void PinKeptCertificates()
    {
        foreach (var connection in _settings.Connections)
        {
            if (connection.Certificate.Length > 0 && AddressRule.Check(connection.Address).Address is { } address)
            {
                _trust.Pin(address, connection.Certificate);
            }
        }
    }

    /// <summary>
    /// The question of a certificate Windows could not verify (CH-7.2, C5), asked once, in a notice whose answers are
    /// <see cref="ServerTrust.Answers"/> in their order, Do not trust first (the default, Enter and Escape, and the first
    /// button Tab reaches from the words; the second look at 3923521d, M1), with the fingerprint in groups, the subject
    /// and the dates: Trust pins it for the address and connects again (<paramref name="again"/>), and the connection
    /// keeps it; Do not trust connects nothing (<paramref name="refused"/>).
    /// </summary>
    private void AskTrust(SeenCertificate seen, Uri address, Action again, Action refused)
    {
        // CH-7.4: fixed words only.
        Log.Info("axChat: a server's certificate was not verified by Windows: asked");
        ShowNotice(new Notice(ServerTrust.QuestionTitle(address.Host), ServerTrust.QuestionWords(address.Host, seen),
        [
            new OverlayChoice("&" + ServerTrust.Answers[0], refused, IsDefault: true, IsCancel: true),
            new OverlayChoice("&" + ServerTrust.Answers[1], () =>
            {
                _trust.Pin(address, seen.Fingerprint);
                Announce(EventKind.Busy, $"Trusted for {address.Host}: connecting", false);
                again();
            }),
        ]));
    }

    /// <summary>The words after Do not trust (C5).</summary>
    private static string TrustRefusedWords(Uri address) =>
        $"The certificate of {address.Host} was not trusted, so axChat did not connect to it";

    /// <summary>A kept connection removed (Session, Connections): the one used last too, so that the next start opens the form or another.</summary>
    private void RemoveConnection(string name)
    {
        var address = Connections.Find(_settings.Connections, name) is { } removed ? AddressRule.Check(removed.Address).Address : null;
        if (!Connections.Remove(_settings.Connections, name))
        {
            Refuse($"No connection is kept by the name {name}");
            return;
        }

        if (address is not null)
        {
            // C5: its trusted certificate goes with it, unless another kept connection to that server's host and port
            // trusts it too: the pins are made again from the connections kept (C5b, M3).
            _trust.Pin(address, Connections.CertificateFor(_settings.Connections, address));
        }

        if (string.Equals(_settings.LastConnection, name, StringComparison.OrdinalIgnoreCase))
        {
            _settings.LastConnection = string.Empty;
        }

        SaveSettings();
        Announce(EventKind.Done, "Removed " + name, true);
    }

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
            var answer = await Task.Run(() => ChatRun.ModelsAsync(Http(connection.Local), connection.Address, connection.Key, _closing.Token));
            if (IsDisposed || !ReferenceEquals(_connection, connection))
            {
                return;
            }

            // CH-7.4: numbers and fixed words only.
            Log.Info($"axChat: the model list answered {answer.Status}, {answer.Models?.Count ?? 0} models");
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
