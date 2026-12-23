using AxChatLocal.Core;
using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Forms;

namespace AxChatLocal;

/// <summary>
/// The kept conversations and the context's shortening (SPEC.md CH-5; local-system.md D1, D4): Options, Conversations,
/// Keep conversations (off at first) and Keep conversations for; the conversation kept after each reply, encrypted for the
/// Windows account, off the window's thread, one write after another (<see cref="KeepNow"/>, <see cref="Chain"/>),
/// never made again once removed; Session, Open a conversation (the kept ones decrypted for the list alone, off the
/// window's thread; Enter opens one where it ended, on the connection in use; Delete removes one after a question);
/// the kept files older than their retention removed at the start, said once; and the offer to send a conversation
/// the model cannot take again without its oldest exchanges (CH-5.2), never done without the user's word. Nothing of
/// a kept conversation reaches the log: numbers and fixed words only (CH-7.4).
/// </summary>
public sealed partial class ChatForm
{
    /// <summary>
    /// The file a conversation is kept in: when it started and its name once the first write chose one. Its name and
    /// marks are written on the keeping's own thread, one step after another (<see cref="Chain"/>), and read on the
    /// window's after a step ended.
    /// </summary>
    private sealed class KeptFile(DateTime started)
    {
        public DateTime Started { get; } = started;

        public string? Name { get; set; }

        /// <summary>The file was removed (by the user in Session, Open a conversation, or found gone at a write): it is not written again.</summary>
        public volatile bool Removed;

        /// <summary>The file was found gone at a write (removed outside this window): said once, never made again.</summary>
        public volatile bool Gone;
    }

    /// <summary>The file of the conversation shown, from its first keep (or its opening) to a new conversation; null while it is kept nowhere.</summary>
    private KeptFile? _keptFile;

    /// <summary>When the conversation's first message went; null while it holds none.</summary>
    private DateTime? _startedAt;

    /// <summary>The keeping's last step (a write or a removal): each runs off the window's thread after the one before, so that the last state is the one on disk; the close waits for it.</summary>
    private Task<string?> _keeping = Task.FromResult<string?>(null);

    /// <summary>A write of the conversation shown failed: it is not said to be kept until the next write succeeds.</summary>
    private bool _keepFailed;

    /// <summary>The rows of Open a conversation while its list stands in the field's place; null otherwise.</summary>
    private IReadOnlyList<KeptEntry>? _keptRows;

    /// <summary>
    /// The connection the conversation's last message went on from this window (CH-2.4a); null while none went: a new
    /// conversation, or a kept one opened and not yet gone on with, which any connection takes.
    /// </summary>
    private Connection? _heldWith;

    /// <summary>What the conversation is kept as held on: the connection's name, the dialect's and the model's, from the last message sent or, opened and not yet gone on with, from its file.</summary>
    private (string Connection, string Dialect, string Model) _keptAs = (string.Empty, string.Empty, string.Empty);

    /// <summary>Whether the conversation shown is kept: the keeping on, a write asked for and none failed, its file not removed.</summary>
    private bool IsKept => _settings.KeepConversations && _keptFile is { Removed: false } && !_keepFailed;

    /// <summary>Whether two connections are to one server (CH-2.4a): the server axChatLocal starts is one whatever its port; any other by its address.</summary>
    private static bool SameServer(Connection one, Connection other) =>
        one.Started || other.Started ? one.Started == other.Started : AddressRule.Same(one.Address, other.Address);

    /// <summary>The server of a connection in words: its host and port, or the server axChatLocal started.</summary>
    private static string HostOf(Connection connection) => connection.Started ? "the server axChatLocal started" : connection.Address.Authority;

    /// <summary>A step of the keeping, after every step before it, off the window's thread; whatever it throws becomes its words, so the chain never stays broken.</summary>
    private Task<string?> Chain(Func<string?> step) =>
        _keeping = _keeping.ContinueWith(_ =>
        {
            try
            {
                return step();
            }
            catch (Exception ex)
            {
                return ex.Message;
            }
        }, TaskScheduler.Default);

    /// <summary>Options, Conversations, Keep conversations (CH-5.3): on, the conversation shown is kept at once and every one after it; off, nothing more is written, and what is kept stays until it is removed.</summary>
    private void KeepConversations(bool on)
    {
        ChangeSettings<ChatSettings>(settings => settings.KeepConversations = on);
        var keepFor = KeptConversations.Words(_settings.KeepConversationsFor);
        if (on)
        {
            if (_keptFile is { Removed: true } && _conversation.Turns.Count > 0)
            {
                // The conversation shown was removed; it is not kept again, and that is what is said.
                Announce(EventKind.Changed, $"Conversations kept, encrypted for your Windows account, for {keepFor}, from the next conversation: the one shown was removed and is not kept again", true);
                return;
            }

            KeepNow();
            Announce(EventKind.Changed, $"Conversations kept, encrypted for your Windows account, for {keepFor}: Session, Open a conversation brings one back", true);
            return;
        }

        Announce(EventKind.Changed, _settings.KeepConversationsFor == KeepFor.UntilRemoved
            ? "Conversations not kept from now on; those kept stay until you remove them"
            : $"Conversations not kept from now on; those kept stay until you remove them or they are older than {keepFor}", true);
    }

    /// <summary>Options, Conversations, Keep conversations for (D4): a week, a month, a year or until removed, in the field's place, the one in use selected.</summary>
    private void ChooseKeepFor()
    {
        if (OwnListRefused())
        {
            return;
        }

        KeepFor[] choices = [KeepFor.Week, KeepFor.Month, KeepFor.Year, KeepFor.UntilRemoved];
        Input.Visible = false;
        Area.ShowList("Keep conversations for", [.. choices.Select(choice => Capital(KeptConversations.Words(choice)))], Array.IndexOf(choices, _settings.KeepConversationsFor), null, focus: true, hold: true, byItself: false,
            (index, _) =>
            {
                CloseArea();
                ChangeSettings<ChatSettings>(settings => settings.KeepConversationsFor = choices[index]);
                Announce(EventKind.Changed, choices[index] == KeepFor.UntilRemoved
                    ? "Kept conversations stay until you remove them"
                    : $"Kept conversations are kept for {KeptConversations.Words(choices[index])}: older ones are removed when axChatLocal starts", true);
            },
            () =>
            {
                CloseArea();
                Announce(EventKind.Cancelled, "Kept for " + KeptConversations.Words(_settings.KeepConversationsFor) + " as before", true);
            });
    }

    private static string Capital(string words) => words.Length == 0 ? words : char.ToUpperInvariant(words[0]) + words[1..];

    /// <summary>
    /// The conversation shown kept (CH-5.3), while Options, Conversations, Keep conversations is on: a copy of its turns with the
    /// connection's, the dialect's and the model's names, written encrypted off the window's thread after the step
    /// before it; its file named at its first write, never made again once gone. A failure is said once; nothing of
    /// it is logged.
    /// </summary>
    private void KeepNow()
    {
        if (!_settings.KeepConversations || _conversation.Turns.Count == 0)
        {
            return;
        }

        var file = _keptFile ??= new KeptFile(_startedAt ?? DateTime.Now);
        if (file.Removed)
        {
            return;
        }

        var kept = new KeptConversation(file.Started, _keptAs.Connection, _keptAs.Dialect, _keptAs.Model, [.. _conversation.Turns]);
        var folder = AppPaths.ChatConversationsFolder;
        var writing = Chain(() => WriteKept(folder, file, kept));
        Do(async () => KeptWritten(file, await writing));
    }

    /// <summary>One write of the keeping, on its own thread: the file made new at the first write, else written over while it is there.</summary>
    private static string? WriteKept(string folder, KeptFile file, KeptConversation kept)
    {
        if (file.Removed)
        {
            return null;
        }

        if (file.Name is null)
        {
            var (name, problem) = KeptConversations.WriteNew(folder, file.Started, kept);
            file.Name = name;
            return problem;
        }

        var rewrite = KeptConversations.Rewrite(folder, file.Name, kept);
        if (rewrite == KeptConversations.GoneWords)
        {
            file.Gone = true;
            file.Removed = true;
        }

        return rewrite;
    }

    /// <summary>
    /// A write's end, on the window's thread: a file found gone is said once and the conversation no longer kept; a
    /// failure of the conversation shown is said once until a write succeeds again; a failure of a conversation that
    /// left the window meanwhile (after Ctrl+N) is said with its date. Fixed words alone reach the log.
    /// </summary>
    private void KeptWritten(KeptFile file, string? problem)
    {
        if (IsDisposed)
        {
            return;
        }

        var shown = ReferenceEquals(file, _keptFile);
        var which = shown ? "The conversation" : $"The conversation of {KeptConversations.When(file.Started)}";
        if (file.Gone)
        {
            Log.Info("axChatLocal: a kept conversation's file was gone at its write; it is not made again");
            var gone = $"{which} is no longer kept, since {KeptConversations.GoneWords}";
            if (shown)
            {
                _transcript.AddSystemLine(gone);
            }

            EventDoor.Raise(EventKind.Failed);
            Announce(EventKind.Failed, gone, false);
            return;
        }

        if (!shown)
        {
            if (problem is not null)
            {
                Log.Info("axChatLocal: a conversation that left the window could not be kept");
                EventDoor.Raise(EventKind.Failed);
                Announce(EventKind.Failed, $"{which} could not be kept: {problem}", false);
            }

            return;
        }

        var failedBefore = _keepFailed;
        _keepFailed = problem is not null;
        if (problem is not null && !failedBefore)
        {
            // CH-7.4: the log gets fixed words alone; the reason is said, once until a write succeeds again.
            Log.Info("axChatLocal: a conversation could not be kept");
            var words = "The conversation could not be kept: " + problem;
            _transcript.AddSystemLine(words);
            // A failure that comes some time after the user's key, as a failed reply (CH-4.6): the kind's sound, once.
            EventDoor.Raise(EventKind.Failed);
            Announce(EventKind.Failed, words, false);
        }
    }

    /// <summary>
    /// D4: the kept conversations last written longer ago than Keep conversations for removed at the start, off the
    /// window's thread; said once, and written as a line of axChatLocal's own. Nothing after a load of the settings that
    /// did not read the retention itself (<see cref="KeptConversations.RetentionRead"/>): the default would delete
    /// what the user's own retention keeps.
    /// </summary>
    private void RemoveOldKept()
    {
        var keep = _settings.KeepConversationsFor;
        var loadError = SettingsLoadError;
        if (keep == KeepFor.UntilRemoved || !KeptConversations.RetentionRead(loadError))
        {
            return;
        }

        Do(async () =>
        {
            var removed = await Task.Run(() => KeptConversations.RemoveExpired(AppPaths.ChatConversationsFolder, keep, loadError, DateTime.UtcNow));
            if (removed == 0 || IsDisposed)
            {
                return;
            }

            Log.Info($"axChatLocal: {removed} kept conversations removed for their age");
            var words = KeptConversations.RemovedWords(removed, keep);
            _transcript.AddSystemLine(words);
            Announce(EventKind.Done, words, false);
        });
    }

    /// <summary>Session, Open a conversation (CH-5.3): the kept conversations, newest first, each by its date and its first words, decrypted off the window's thread, in the field's place.</summary>
    private void OpenConversation()
    {
        if (Replying)
        {
            Refuse(ReplyComingWords);
            return;
        }

        if (OwnListRefused())
        {
            return;
        }

        Do(async () =>
        {
            var entries = await Task.Run(() => KeptConversations.List(AppPaths.ChatConversationsFolder));
            if (IsDisposed)
            {
                return;
            }

            if (entries.Count == 0)
            {
                Announce(EventKind.NothingFound, _settings.KeepConversations ? "No conversation is kept yet: one is kept after its first reply" : "No conversation is kept: Options, Conversations, Keep conversations turns the keeping on", true);
                return;
            }

            ShowKeptList(entries, 0);
        });
    }

    /// <summary>The list of Open a conversation, <paramref name="start"/> selected: Enter opens, Delete removes after a question, Escape goes back.</summary>
    private void ShowKeptList(IReadOnlyList<KeptEntry> entries, int start)
    {
        // Asked again here: a request can have arrived while the conversations were read off the window's thread.
        if (OwnListRefused())
        {
            return;
        }

        _keptRows = entries;
        Input.Visible = false;
        Area.ShowList($"Open a conversation, {BundleKeys.Text(AxChatLocalKeys.RemoveKept)} removes one", [.. entries.Select(KeptConversations.Row)], start, null, focus: true, hold: true, byItself: false,
            (index, _) =>
            {
                CloseKeptList();
                OpenKeptConversation(entries[index]);
            },
            () =>
            {
                CloseKeptList();
                Announce(EventKind.Cancelled, CancelledWords, true);
            });
    }

    private void CloseKeptList()
    {
        _keptRows = null;
        CloseArea();
    }

    /// <summary>Whether the focus is in Open a conversation's list, where Delete removes a kept conversation.</summary>
    private bool InKeptList() => _keptRows is not null && Area.Current is { ContainsFocus: true } && !NoticeOpen;

    /// <summary>Whether a kept entry is the file of the conversation shown.</summary>
    private bool IsShown(KeptEntry entry) => _keptFile is { Name: { } name } && string.Equals(name, entry.FileName, StringComparison.OrdinalIgnoreCase);

    /// <summary>Delete in Open a conversation's list (CH-5.3): the question, on Keep it, since a removal cannot be undone; Remove it deletes the file.</summary>
    private void RemoveKept()
    {
        if (_keptRows is not { } rows || Area.Current is not ListBox { SelectedIndex: >= 0 and var index } || index >= rows.Count)
        {
            return;
        }

        var entry = rows[index];
        var what = entry.Readable && entry.FirstWords.Length > 0 ? $"The conversation of {KeptConversations.When(entry.Started)}, \"{entry.FirstWords}\"," : $"The conversation of {KeptConversations.When(entry.Started)}";
        ShowNotice(Notice.Ask(RemoveKeptQuestion,
            $"{what} is removed from this computer: its file is deleted, and a removal cannot be undone. Keep it leaves it.",
            "&Remove it", () => RemoveKeptEntry(rows, index),
            "&Keep it", () => Announce(EventKind.Cancelled, "Kept; nothing removed", true), cancelIsDefault: true).ByUser() with { Recorded = RemoveKeptQuestion });
    }

    /// <summary>The title of the question before a kept conversation is removed, and its words in the recent actions.</summary>
    private const string RemoveKeptQuestion = "Remove this kept conversation?";

    /// <summary>
    /// A kept conversation removed, its file deleted off the window's thread after the keeping's writes before it; the
    /// conversation shown, when it is the one removed, is not written again. The list is shown again without it, or
    /// closed when none is left.
    /// </summary>
    private void RemoveKeptEntry(IReadOnlyList<KeptEntry> rows, int index)
    {
        var entry = rows[index];
        var file = IsShown(entry) ? _keptFile : null;
        var folder = AppPaths.ChatConversationsFolder;
        var removal = Chain(() =>
        {
            var problem = KeptConversations.Remove(folder, entry.FileName);
            if (problem is null && file is not null)
            {
                file.Removed = true;
            }

            return problem;
        });
        Do(async () =>
        {
            var problem = await removal;
            if (IsDisposed)
            {
                return;
            }

            if (problem is not null)
            {
                Refuse("The kept conversation could not be removed: " + problem);
                return;
            }

            var said = file is not null ? "Removed; the conversation shown is no longer kept" : "Removed";
            var left = rows.Where((_, i) => i != index).ToList();
            if (left.Count == 0)
            {
                CloseKeptList();
                Announce(EventKind.Done, said + "; no kept conversation is left", true);
                return;
            }

            Announce(EventKind.Done, said, true);
            ShowKeptList(left, Math.Min(index, left.Count - 1));
        });
    }

    /// <summary>Enter on a kept conversation: opened in place of the one shown; after a question when the one shown is kept nowhere; refused while a reply is coming or another opening runs.</summary>
    private void OpenKeptConversation(KeptEntry entry)
    {
        if (Replying)
        {
            Refuse(ReplyComingWords);
            return;
        }

        if (_opening)
        {
            Refuse("A kept conversation is being opened already");
            return;
        }

        if (!entry.Readable)
        {
            Refuse("This conversation cannot be read: it was kept for another Windows account, or is damaged");
            return;
        }

        if (IsShown(entry))
        {
            Announce(EventKind.Said, "This is the conversation shown", true);
            return;
        }

        if (_conversation.Turns.Count > 0 && !IsKept)
        {
            // Held by time all the same (Notice.ByUser, AX-6.4): its default loses the conversation shown.
            ShowNotice(Notice.Ask(OpenInPlaceQuestion,
                "The conversation shown is kept nowhere: once it is gone it cannot be brought back. Save it as text first (Session) to keep it.",
                "&Open it", () => ReadKept(entry),
                "&No", () => Announce(EventKind.Cancelled, "The conversation stays", true)).ByUser() with { Recorded = OpenInPlaceQuestion });
            return;
        }

        ReadKept(entry);
    }

    /// <summary>The title of the question before a kept conversation takes the place of one kept nowhere, and its words in the recent actions.</summary>
    private const string OpenInPlaceQuestion = "Open it in place of this conversation?";

    /// <summary>The kept conversation read and decrypted off the window's thread, after the keeping's writes before it, then shown where it ended.</summary>
    private void ReadKept(KeptEntry entry)
    {
        if (Replying)
        {
            Refuse(ReplyComingWords);
            return;
        }

        // Until the opening is shown or refused, a message waits (SendMessage refuses it with words).
        _opening = true;
        var folder = AppPaths.ChatConversationsFolder;
        var before = _keeping;
        Do(async () =>
        {
            KeptConversation? kept;
            try
            {
                await before;
                kept = await Task.Run(() => KeptConversations.Read(folder, entry.FileName));
            }
            finally
            {
                _opening = false;
            }

            if (IsDisposed)
            {
                return;
            }

            if (kept is null)
            {
                Refuse("This conversation cannot be read now: it was removed, or is damaged");
                return;
            }

            ShowKeptConversation(entry, kept);
        });
    }

    /// <summary>
    /// A kept conversation in the window, where it ended (CH-5.3): the line that says which and on which connection it
    /// was held, the caution for the model that wrote its replies (CH-6.1), its exchanges with those left out marked;
    /// then that it goes on with the connection in use, or, not connected, that Session, Saved connections connects. A
    /// connection is never opened by itself.
    /// </summary>
    private void ShowKeptConversation(KeptEntry entry, KeptConversation kept)
    {
        if (Replying)
        {
            // A reply began meanwhile; the conversation shown stays.
            Refuse(ReplyComingWords);
            return;
        }

        // CH-4.1a: messages that waited in the conversation replaced are back in the field, said after the opening's words.
        var back = ClearConversation();
        _conversation.Load(kept.Turns);
        _conversation.Number();
        _keptFile = new KeptFile(entry.Started) { Name = entry.FileName };
        _startedAt = entry.Started;
        _keepFailed = false;
        _keptAs = (kept.Connection, kept.Dialect, kept.Model);
        var when = KeptConversations.When(entry.Started);
        var model = ModelChoice.Shown(kept.Model);
        var heldOn = kept.Connection.Length > 0 ? kept.Connection : "a connection its file does not name";
        _transcript.AddSystemLine($"The conversation of {when}, held on {heldOn}, model {model}");
        _transcript.AddCaution(ModelChoice.CautionWho(kept.Model));
        _transcript.Restore(_conversation.Turns, "the model");
        var exchanges = _conversation.Turns.Count / 2;
        var opened = $"Opened the conversation of {when}, {exchanges} {(exchanges == 1 ? "exchange" : "exchanges")}";
        var keeping = _settings.KeepConversations ? string.Empty : ". Keeping is off: what follows is not kept";
        UpdateStatus();
        Input.Focus();
        if (_connection is not { } connection)
        {
            Announce(EventKind.Done, $"{opened}; Session, Saved connections connects{keeping}{back}", true);
            return;
        }

        _transcript.AddSystemLine($"It goes on with {connection.Dialect.Name} at {HostOf(connection)}, model {ModelChoice.Shown(connection.Model)}");
        _transcript.AddCaution(ModelChoice.CautionWho(connection.Model));
        Announce(EventKind.Done, $"{opened}; it goes on with {HostOf(connection)}, model {ModelChoice.Shown(connection.Model)}{keeping}{back}", true);
    }

    /// <summary>
    /// CH-5.2: the server said the conversation is longer than the model takes. One notice says so and offers to send it
    /// again without the <paramref name="leaveOut"/> oldest exchanges, saying how many would be left out and how many
    /// sent, and that the system prompt is always sent; No puts the message back as any reply without words does. The
    /// messages that wait (CH-4.1a) wait for the answer: they go after the reply of the message sent again, and on No,
    /// which sends nothing, they come back into the field under it.
    /// </summary>
    private void OfferShortening(int leaveOut, ContextOverflow overflow)
    {
        var sent = Conversation.SentExchanges(_conversation.Turns).Count;
        var left = ContextShortening.Oldest(leaveOut);
        var littleRoom = ContextShortening.LittleRoom(_conversation.Turns, _conversation.SystemPrompt, overflow, leaveOut);
        ShowNotice(Notice.Ask($"Too long for the model: send it without {left}?", ContextShortening.Offer(leaveOut, sent, overflow, _conversation.SystemPrompt.Trim().Length > 0, littleRoom), ContextShortening.Verb(leaveOut),
            () => SendShortened(leaveOut),
            "&No", () =>
            {
                var where = TakeBack();
                Announce(EventKind.Cancelled, "Not sent" + where + ReturnWaiting(), true);
            }).ByItself() with { Recorded = "Too long for the model: send it shorter?" });
    }

    /// <summary>The user's word (CH-5.2): the oldest exchanges left out of what is sent, marked in the conversation shown and kept, and the message sent again.</summary>
    private void SendShortened(int leaveOut)
    {
        if (_connection is not { } connection)
        {
            var where = TakeBack();
            Refuse(NotConnectedWords + where + ReturnWaiting());
            return;
        }

        if (_conversation.Turns.Count == 0 || _conversation.Turns[^1].Role != Role.User)
        {
            Refuse("No message waits to be sent" + ReturnWaiting());
            return;
        }

        var marked = _conversation.LeaveOutOldest(leaveOut);
        _transcript.MarkNotSent(marked);
        _transcript.AddSystemLine(ContextShortening.LeftOutLine(marked));
        // The marks are kept at once, also if the message's new request fails.
        KeepNow();
        StartRequest(connection, _conversation.Turns[^1].Text, again: true);
    }
}
