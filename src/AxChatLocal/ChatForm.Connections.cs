using AxChatLocal.Core;
using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Forms;

namespace AxChatLocal;

/// <summary>
/// The saved connections and the choice of the model (SPEC.md CH-1.3, CH-2.1, CH-2.4, CH-2.5): the start on the
/// connection used last; Session, Saved connections, a submenu that connects to one at once; Session, A new connection,
/// the kinds (<see cref="ConnectionKinds"/>) and then the kind's page, whose button saves and connects; Session, Change a
/// saved connection, the list of them and then one's page, whose button saves alone; the page that a failure brings
/// back; Session, Choose the model. A saved connection is kept by its title, which never changes, with everything its
/// page shows, never its key (<see cref="Connections"/>).
/// </summary>
public sealed partial class ChatForm
{
    /// <summary>The name of the list of saved connections to change (CH-2.1).</summary>
    private const string ChangeQuestion = "Change a saved connection";

    /// <summary>The name of the list of kinds, the first of a new connection's two steps (CH-2.1).</summary>
    private const string KindQuestion = "Choose the kind of connection";

    /// <summary>The name of the list Fill from a saved connection shows (CH-2.1).</summary>
    private const string FillQuestion = "Fill from a saved connection";

    /// <summary>The words when a list of saved connections has none to show.</summary>
    private const string NoneSavedWords = "No connection is saved yet: Session, A new connection makes one";

    /// <summary>The key field's one name (CH-2.1, CH-7.3), the same whatever is typed elsewhere on the page.</summary>
    private const string KeyFieldName = "Type the server's key, or leave it empty for a key kept for this address or a server without one";

    /// <summary>The three ways a connection's page is shown (CH-2.1).</summary>
    private enum PageMode
    {
        /// <summary>A new connection (Session, A new connection): the title a field, Fill from a saved connection; its button saves, then connects or starts.</summary>
        New,

        /// <summary>A saved connection to change (Session, Change a saved connection): the title shown, not a field; Restore and Delete; its button Save, which does not connect.</summary>
        Change,

        /// <summary>A saved connection whose connection or start failed (CH-2.3, CH-10.1): the title shown, the reason in the text; its button saves, then connects or starts again.</summary>
        Retry,
    }

    /// <summary>
    /// Session, Saved connections (CH-2.1): the submenu, filled each time it opens, one item per saved connection by its
    /// title; choosing one connects at once (<see cref="OpenKept"/>). With none saved, one item that says so.
    /// </summary>
    private void FillSaved() =>
        RecentMenu.FillNames(_savedItem, [.. _settings.Connections.Select(connection => connection.Name)], "&No saved connections", CommandMark.Act, OpenSaved);

    /// <summary>A saved connection chosen in Session, Saved connections: opened with no page, as at the start.</summary>
    private void OpenSaved(string name)
    {
        if (Connections.Find(_settings.Connections, name) is not { } kept)
        {
            Refuse($"No connection is titled {name}");
            return;
        }

        if (Replying)
        {
            Refuse(ReplyComingWords);
            return;
        }

        OpenKept(kept);
    }

    /// <summary>
    /// The first of a new connection's two steps (CH-2.1; Session, A new connection): the kinds of
    /// <see cref="ConnectionKinds.All"/> as a list, on the first, with the buttons OK and Cancel (the maintainer's
    /// decision of 2026-12-05: the bundle's way a list carries buttons, a form, AX-8.10, as the kind's own page carries
    /// its list of servers); Enter or OK opens the kind's page with its defaults; Escape or Cancel leaves.
    /// <paramref name="why"/>, when given, goes before the list's name (a title no connection has, CH-1.3; a saved
    /// connection gone under a failure).
    /// </summary>
    private void AskKind(string? why = null)
    {
        if (Replying)
        {
            Refuse(ReplyComingWords);
            return;
        }

        var controls = new FormControls();
        var kinds = controls.AddList(why is null ? KindQuestion : $"{why}. {KindQuestion}", [.. ConnectionKinds.All.Select(kind => kind.Row)], 0);
        ShowForm(KindTitle, "Up and Down choose the kind of connection; OK opens its page, where nothing is saved until you press the page's own button.", controls, "&OK",
            () =>
            {
                _newPageFromKinds = true;
                OpenPage(Connections.Blank(_settings.Connections, ConnectionKinds.All[Math.Max(0, kinds.SelectedIndex)]), PageMode.New);
            },
            cancelled: SayLeft,
            recorded: KindTitle);
    }

    /// <summary>The title of the form of the kinds of connection, the first of a new connection's two steps.</summary>
    private const string KindTitle = "A new connection";

    /// <summary>
    /// Whether the new connection's page on view came from the list of kinds, where its Escape goes back; false for the
    /// one Session, Start the server opens with no llama.cpp connection saved, whose Escape leaves (the locked flow: back
    /// exactly one step the user came through). The page opened again by Fill or Continue editing keeps it.
    /// </summary>
    private bool _newPageFromKinds = true;

    /// <summary>
    /// Session, Change a saved connection (CH-2.1): the saved connections by their titles in the field's place, the one
    /// <paramref name="on"/> names selected (the page just left), else the one used last; Enter opens its page, filled,
    /// to be saved; Escape leaves. With none saved, that is said and nothing opens.
    /// </summary>
    private void AskChange(string? on = null)
    {
        if (Replying)
        {
            Refuse(ReplyComingWords);
            return;
        }

        if (_settings.Connections.Count == 0)
        {
            Refuse(NoneSavedWords);
            return;
        }

        if (OwnListRefused())
        {
            return;
        }

        var saved = _settings.Connections.ToList();
        var selected = on ?? _settings.LastConnection;
        var start = Math.Max(0, saved.FindIndex(connection => string.Equals(connection.Name, selected, StringComparison.OrdinalIgnoreCase)));
        Input.Visible = false;
        Area.ShowList(ChangeQuestion, [.. saved.Select(connection => connection.Name)], start, null, focus: true, hold: true, byItself: false,
            (index, _) =>
            {
                CloseArea();
                if (Connections.Find(_settings.Connections, saved[index].Name) is { } chosen)
                {
                    OpenPage(chosen.Duplicate(), PageMode.Change);
                }
                else
                {
                    Refuse($"No connection is titled {saved[index].Name}");
                }
            },
            () =>
            {
                CloseArea();
                SayLeft();
            });
    }

    /// <summary>
    /// A new connection's Fill from a saved connection (CH-2.1): the saved connections of the page's kind by their titles
    /// in the field's place; Enter fills every field of the page but the title from one and opens the page again with
    /// it; Escape opens the page again as it was. <paramref name="typed"/> and <paramref name="key"/> are what the page
    /// held, so that nothing typed is lost.
    /// </summary>
    private void AskFill(KeptConnection typed, string key)
    {
        var kind = ConnectionKinds.Of(typed);
        var saved = _settings.Connections.Where(connection => ConnectionKinds.Of(connection) == kind).ToList();
        if (saved.Count == 0)
        {
            OpenPage(typed, PageMode.New, key: key);
            Refuse("No connection of this kind is saved");
            return;
        }

        if (RequestShows)
        {
            // The page comes back as it was, nothing typed lost, and the request stays where it waits.
            OpenPage(typed, PageMode.New, key: key);
            OwnListRefused();
            return;
        }

        Input.Visible = false;
        Area.ShowList(FillQuestion, [.. saved.Select(connection => connection.Name)], 0, null, focus: true, hold: true, byItself: false,
            (index, _) =>
            {
                CloseArea();
                OpenPage(Connections.FilledFrom(saved[index], typed.Name), PageMode.New, key: key);
                Announce(EventKind.Done, "Filled from " + saved[index].Name, false);
            },
            () =>
            {
                CloseArea();
                OpenPage(typed, PageMode.New, key: key);
            });
    }

    /// <summary>The words when a step is left with nothing chosen: the old connection stands, or none.</summary>
    private void SayLeft() => Announce(EventKind.Cancelled, _connection is null ? NotConnectedWords : StillConnectedWords, true);

    /// <summary>The page of the saved connection titled <paramref name="name"/> after a failed connection or start, <paramref name="failure"/> its reason (CH-2.3); a new connection's kinds when none has that title any more.</summary>
    private void ShowSavedPage(string name, string? failure)
    {
        if (Replying && failure is not null)
        {
            // No page while a reply is coming (CH-2.4a): its reason is said with the refusal, so that no failure goes unheard.
            Refuse($"{failure.TrimEnd('.')}. {ReplyComingWords}; {StaysWords}");
            return;
        }

        if (Connections.Find(_settings.Connections, name) is not { } saved)
        {
            AskKind(failure);
            return;
        }

        OpenPage(saved.Duplicate(), PageMode.Retry, failure);
    }

    /// <summary>
    /// Escape on a page (CH-2.1): nothing saved, one step back: a new connection's page to the kinds it came from (out
    /// when Session, Start the server opened it), a saved connection's to the list of them on the one left,
    /// <paramref name="name"/>; the page after a failure out.
    /// </summary>
    private void LeavePage(PageMode mode, string name)
    {
        switch (mode)
        {
            case PageMode.New when _newPageFromKinds:
                AskKind();
                break;
            case PageMode.Change when _settings.Connections.Count > 0:
                AskChange(name);
                break;
            default:
                SayLeft();
                break;
        }
    }

    /// <summary>
    /// The page of a connection's kind (CH-2.1): the page of llama.cpp for a started one, else the page of a running
    /// server. <paramref name="key"/> is a key typed before, given back when the page opens again (never saved). A later
    /// kind adds its page here.
    /// </summary>
    private void OpenPage(KeptConnection values, PageMode mode, string? failure = null, string key = "")
    {
        if (ConnectionKinds.Of(values) == ConnectionKinds.LlamaCpp)
        {
            ShowLlamaPage(values, mode, failure);
            return;
        }

        ShowRunningPage(values, mode, failure, key);
    }

    /// <summary>The title field a new connection's page starts with (CH-2.1), filled with the kind's title, selected; none on a saved connection's page, whose title is its identity and is shown in the heading.</summary>
    private static AxKitTextBox? AddTitle(FormControls controls, KeptConnection values, PageMode mode)
    {
        if (mode != PageMode.New)
        {
            return null;
        }

        var title = controls.AddText("Type a title for this connection", values.Name);
        controls.StartIn(title, selectContents: true);
        return title;
    }

    /// <summary>The system prompt field every page has (CH-5.1), several lines, encrypted in the settings once saved.</summary>
    private static AxKitTextBox AddPrompt(FormControls controls, KeptConnection values) =>
        controls.AddLines("Type the system prompt, sent first with every message on this connection; empty sends none", 4, values.SystemPrompt.ReplaceLineEndings("\r\n"));

    /// <summary>
    /// The buttons after a page's fields (CH-2.1). A new connection's page: Fill from a saved connection, enabled only
    /// when a connection of its kind is saved, decided once as the page opens (the locked flow); it closes the page with
    /// what <paramref name="typed"/> reads and opens the list of them. A saved connection's page: Restore the saved
    /// values, which puts back what it holds through <paramref name="fill"/> and says so, and Delete this connection,
    /// which removes it at once and closes the page. The page after a failure has none.
    /// </summary>
    private void AddPageButtons(FormControls controls, KeptConnection values, PageMode mode, Func<(KeptConnection Values, string Key)> typed, Action<KeptConnection> fill)
    {
        var kind = ConnectionKinds.Of(values);
        if (mode == PageMode.New)
        {
            var button = controls.AddButton("Fi&ll from a saved connection", () =>
            {
                var (now, key) = typed();
                CloseNotice(() => AskFill(now, key));
            });
            button.Enabled = _settings.Connections.Any(saved => ConnectionKinds.Of(saved) == kind);
            return;
        }

        if (mode == PageMode.Change)
        {
            controls.AddButton("&Restore the saved values", () =>
            {
                fill(Connections.Restored(_settings.Connections, values.Name, kind));
                Announce(EventKind.Done, "The saved values are back", true);
            });
            controls.AddButton("&Delete this connection", () => CloseNotice(() => RemoveConnection(values.Name)));
        }
    }

    /// <summary>
    /// A saved connection's page in the window's recent actions (<see cref="Notice.Recorded"/>): fixed words, never the
    /// connection's title, which its heading holds (<see cref="PageHeading"/>); a new connection's page and the page after
    /// a failure are recorded by their heading's fixed words. The class's other files write it with the class's name,
    /// which is how SensitiveRecordTests knows a constant of another file for fixed.
    /// </summary>
    private const string SavedPageRecorded = "A saved connection's page";

    /// <summary>A page's heading (CH-2.1): the kind's for a new connection, the connection's title for a saved one, the failure's word after a failure.</summary>
    private static string PageHeading(PageMode mode, KeptConnection values, string kindHeading, string failedHeading) => mode switch
    {
        PageMode.New => kindHeading,
        PageMode.Change => $"The connection {values.Name}",
        _ => failedHeading,
    };

    /// <summary>
    /// A page's text (CH-2.1): <paramref name="about"/>, the kind's words, then what the page's buttons do, and the keys of
    /// the system prompt; after a failure, the failure and what to do.
    /// </summary>
    private static string PageText(PageMode mode, KeptConnection values, string about, string failedHeading, string button, string? failure)
    {
        var keys = $"In the system prompt Enter makes a new line; {BundleKeys.Text(BundleKeys.MainAction)} presses the page's button from any field.";
        return mode switch
        {
            PageMode.New => $"{about} Fill from a saved connection fills every field but the title from a saved connection of this kind; a title that is saved already is asked about. {keys}",
            PageMode.Change => $"The connection {values.Name}: {about} Save keeps the changes and closes the page; it does not connect: Session, Saved connections connects. Restore the saved values puts back what it holds; Delete this connection removes it. {keys}",
            _ => $"{failedHeading}. {failure}. Change what is needed and press {button} again. {keys}",
        };
    }

    /// <summary>A new connection's title or a page's system prompt that cannot be saved, with its field, for the page's check before its button acts; null when both can.</summary>
    private static (Control Field, string Said)? PageProblem(AxKitTextBox? title, AxKitTextBox prompt) =>
        title is not null && Connections.TitleProblem(title.Text) is { } why ? (title, why)
            : Connections.SystemPromptProblem(prompt.Text) is { } tooLong ? (prompt, tooLong) : null;

    /// <summary>
    /// A page's button (CH-2.1): a saved connection's page saves alone (<see cref="SaveChanged"/>); a new connection
    /// whose title a saved one has is asked about first (<see cref="AskReplace"/>); otherwise the connection is saved,
    /// then <paramref name="connect"/> connects or starts, whether or not the server then answers.
    /// </summary>
    private void PageAct(PageMode mode, KeptConnection changed, string key, Action<KeptConnection> connect)
    {
        if (mode == PageMode.Change)
        {
            SaveChanged(changed);
            return;
        }

        if (mode == PageMode.New && Connections.Find(_settings.Connections, changed.Name) is { } same)
        {
            AskReplace(changed, same.Name, key, connect);
            return;
        }

        if (SaveConnection(changed, out var keyLeft))
        {
            // The page after a failure saved at another address: the old address's key goes as at a replace (CH-7.3).
            ForgetKeyLeftBehind(keyLeft, SayOldKeyForgotten);
            connect(changed);
        }
    }

    /// <summary>After a replace, the key of the address the connection left forgotten (CH-7.3): said, after the words of the connection, never over them.</summary>
    private void SayOldKeyForgotten(bool forgotten)
    {
        if (forgotten)
        {
            Announce(EventKind.Done, "The key of the replaced connection's address is forgotten", false);
        }
    }

    /// <summary>
    /// A new connection under a title a saved one has (CH-2.1): asked, on its confirming answer; Replace it saves the page
    /// in its place and connects, the key of the replaced one's address forgotten when no connection reaches that
    /// address any more (CH-7.3); Continue editing, and Escape, open the page again with everything typed.
    /// </summary>
    private void AskReplace(KeptConnection changed, string saved, string key, Action<KeptConnection> connect) =>
        ShowNotice(Notice.Ask($"A connection named {saved} is saved already. Replace it?",
            $"Replace it saves this page in place of the saved connection {saved}, then connects. Continue editing goes back to the page with everything typed.",
            "&Replace it", () =>
            {
                if (SaveConnection(changed, out var keyLeft))
                {
                    ForgetKeyLeftBehind(keyLeft, SayOldKeyForgotten);
                    connect(changed);
                }
            },
            "&Continue editing", () => OpenPage(changed, PageMode.New, key: key)) with { Recorded = "Replace a saved connection?" });

    /// <summary>
    /// A page's button saves its connection first (CH-2.1), whether or not the server then answers; one of the same
    /// title is replaced. Checked first, then applied by its title to each side's own list, the window's and the file's
    /// as it is now, so that a connection another window saved meanwhile stays; the settings door is asked before
    /// either is changed, so that a change refused in a run through axKit Tools leaves the window as it was.
    /// <paramref name="keyLeft"/>: the address whose kept key no connection reaches any more
    /// (<see cref="Connections.KeyLeftBehind"/>). False when it could not be saved, which is said.
    /// </summary>
    private bool SaveConnection(KeptConnection values, out Uri? keyLeft)
    {
        keyLeft = null;
        if (Connections.SaveProblem(values) is { } problem)
        {
            Refuse(problem);
            return false;
        }

        var before = Connections.Find(_settings.Connections, values.Name)?.Duplicate();
        if (!SettingsChanged<ChatSettings>(settings => Connections.SaveTo(settings, values)))
        {
            return false;
        }

        keyLeft = Connections.KeyLeftBehind(before, _settings.Connections);
        return true;
    }

    /// <summary>
    /// The kept key of <paramref name="address"/>, an address no saved connection reaches any more, forgotten off the
    /// window's thread (CH-7.3, root rule 3); <paramref name="said"/> then hears whether one was kept. With no address,
    /// at once and false.
    /// </summary>
    private void ForgetKeyLeftBehind(Uri? address, Action<bool> said)
    {
        if (address is null)
        {
            said(false);
            return;
        }

        Do(async () =>
        {
            var forgotten = await Task.Run(() => ChatKeys.Forget(AppPaths.ChatKeysFolder, address));
            if (!IsDisposed)
            {
                said(forgotten);
            }
        });
    }

    /// <summary>
    /// Save on a saved connection's page (CH-2.1): the connection saved, "Saved" and its title, the page closed, nothing
    /// connected. For the connection in use its system prompt goes from the next message (CH-5.1); what a connection or
    /// a running server was made with stays until the next one, and that is said when such a value changed. A key kept
    /// for an address it no longer has, and no other connection has, is forgotten, and that is said (CH-7.3).
    /// </summary>
    private void SaveChanged(KeptConnection changed)
    {
        if (Connections.Find(_settings.Connections, changed.Name) is not { } saved)
        {
            Refuse($"No connection is titled {changed.Name}");
            return;
        }

        var before = saved.Duplicate();
        if (!SaveConnection(changed, out var keyLeft))
        {
            return;
        }

        var after = Connections.Find(_settings.Connections, before.Name) ?? changed;
        var inUse = _connection is { } connection && string.Equals(connection.Saved, before.Name, StringComparison.OrdinalIgnoreCase);
        if (inUse)
        {
            _conversation.SystemPrompt = after.SystemPrompt;
        }

        var differs = Connections.ReachesDifferently(before, after);
        var serverRuns = _server is { HasExited: false } && string.Equals(_serverConnection, before.Name, StringComparison.OrdinalIgnoreCase);
        var note = differs && serverRuns ? "; the server runs as it was started until its next start"
            : differs && inUse ? "; the connection in use stays as it was until you connect again"
            : inUse && !string.Equals(before.SystemPrompt, after.SystemPrompt, StringComparison.Ordinal) ? "; its system prompt goes from the next message"
            : string.Empty;
        ForgetKeyLeftBehind(keyLeft, forgotten =>
            Announce(EventKind.Done, $"Saved {before.Name}{note}{(forgotten ? "; the key of its old address is forgotten" : string.Empty)}", true));
    }

    /// <summary>
    /// The start (CH-1.3): the saved connection the command line names, or with none the one used last, opened with no
    /// page; with none used last, a new connection's kinds. A title no connection has brings the kinds with that said.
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

            AskKind($"No connection is titled {name}");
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

        AskKind();
    }

    /// <summary>
    /// A plain start whose connection used last is the server axChatLocal starts (CH-1.3, CH-10.1): starting a program
    /// is an act, so it is asked first, on its confirming answer; No brings a new connection's kinds.
    /// </summary>
    private void AskToStartServer(KeptConnection kept) =>
        ShowNotice(Notice.Ask(StartServerQuestion,
            $"The connection used last is {kept.Name}: axChatLocal starts your llama-server on this computer and connects to it. No chooses a new connection instead; Session, Saved connections connects to another.",
            "&Start it", () => OpenKept(kept),
            "&No", () => AskKind()) with { Recorded = StartServerQuestion });

    /// <summary>The title of the question before a plain start starts the server, and its words in the recent actions.</summary>
    private const string StartServerQuestion = "Start llama.cpp's server?";

    /// <summary>A saved connection opened with no page (CH-2.4): the server axChatLocal starts is started; any other is asked for its models with its kept key, its kept model taken when the server lists it; a failure brings its page.</summary>
    private void OpenKept(KeptConnection kept)
    {
        Announce(EventKind.Busy, "Opening " + kept.Name, false);
        if (kept.Started)
        {
            StartServer(kept.Name);
            return;
        }

        Go(Dialects.Find(kept.Dialect), kept.Address, string.Empty, kept.Name, opening: true);
    }

    /// <summary>The connection that answered (CH-2.4): its saved connection keeps the model and is the one used last. In a run through axKit Tools left out without a word, as a recent list is.</summary>
    private void KeepConnection(Connection connection)
    {
        // A remembered connection, as a recent list is: in a run through axKit Tools left out without a word, never the
        // settings refusal after a connection that worked (KeepRecent). Applied by its title to each side's own list,
        // the window's and the file's, never a list set whole.
        if (Connections.Find(_settings.Connections, connection.Saved) is null)
        {
            return;
        }

        KeepRecent<ChatSettings>(settings => Connections.UsedIn(settings, connection.Saved, connection.Model));
    }

    /// <summary>
    /// A saved connection removed (its page's Delete this connection): the one used last too, so that the next start
    /// opens a new connection's kinds or another; by its title on each side, the window's and the file's. The key
    /// kept for its address is forgotten when no other connection has that address (CH-7.3): "Removed X, its key forgotten".
    /// </summary>
    private void RemoveConnection(string name)
    {
        if (Connections.Find(_settings.Connections, name) is not { } gone)
        {
            Refuse($"No connection is titled {name}");
            return;
        }

        var before = gone.Duplicate();
        if (!SettingsChanged<ChatSettings>(settings => Connections.RemoveFrom(settings, name)))
        {
            return;
        }

        ForgetKeyLeftBehind(Connections.KeyLeftBehind(before, _settings.Connections), forgotten =>
            Announce(EventKind.Done, forgotten ? $"Removed {before.Name}, its key forgotten" : "Removed " + before.Name, true));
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

        if (OwnListRefused())
        {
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

            if (Replying)
            {
                // A reply began while the list was on its way: no list in the field's place, only to be refused at the choice (UseModel).
                Refuse(ModelStaysWords(connection));
                return;
            }

            // Asked again: a request can have arrived while the list was on its way.
            if (OwnListRefused())
            {
                return;
            }

            var start = Math.Max(0, models.ToList().IndexOf(connection.Model));
            Input.Visible = false;
            Area.ShowList("Choose the model", [.. models.Select(ModelChoice.Shown)], start, null, focus: true, hold: true, byItself: false,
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

    /// <summary>The words of a change of the model refused while a reply is coming (CH-2.5): the stop key first, the model as it stays.</summary>
    private static string ModelStaysWords(Connection connection) => $"{ReplyComingWords}; the model stays {ModelChoice.Shown(connection.Model)}";

    /// <summary>The model of the conversation changed (CH-2.5): from the next message, kept with the saved connection, its caution written when the conversation has none for it (CH-6.1); refused while a reply is coming.</summary>
    private void UseModel(string model)
    {
        if (_connection is not { } connection)
        {
            Refuse(NotConnectedWords);
            return;
        }

        if (Replying)
        {
            // The reply coming was asked of the model in use: the model changes only between replies.
            Refuse(ModelStaysWords(connection));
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
