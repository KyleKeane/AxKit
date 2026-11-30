using AxChat.Core;
using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Forms;

namespace AxChat;

/// <summary>
/// The kept conversations and the context's shortening (SPEC.md CH-5; local-system.md D1, D4): Options, Keep
/// conversations (off at first) and Keep conversations for; the conversation kept after each reply, encrypted for the
/// Windows account, off the window's thread, one write after another (<see cref="KeepNow"/>); Session, Open a
/// conversation (the kept ones decrypted for the list alone, off the window's thread; Enter opens one where it ended,
/// Delete removes one after a question); the kept files older than their retention removed at the start, said once;
/// and the offer to send a conversation the model cannot take again without its oldest exchanges (CH-5.2), never
/// done without the user's word. Nothing of a kept conversation reaches the log: numbers and fixed words only (CH-7.4).
/// </summary>
public sealed partial class ChatForm
{
    /// <summary>The file a conversation is kept in: when it started, and its name once the first write chose one. Written only on the keeping's own thread after the first write; read after it.</summary>
    private sealed class KeptFile(DateTime started)
    {
        public DateTime Started { get; } = started;

        public string? Name { get; set; }

        /// <summary>The user removed this conversation's file in Session, Open a conversation: it is not written again.</summary>
        public bool Removed { get; set; }
    }

    /// <summary>The file of the conversation shown, from its first keep (or its opening) to a new conversation; null while it is kept nowhere.</summary>
    private KeptFile? _keptFile;

    /// <summary>When the conversation's first message went; null while it holds none.</summary>
    private DateTime? _startedAt;

    /// <summary>The keeping's writes, one after another: each waits for the one before, so that the last state is the one on disk. Its result is why a write failed, null when it did not.</summary>
    private Task<string?> _keeping = Task.FromResult<string?>(null);

    /// <summary>A write of the conversation shown failed: it is not said to be kept until the next write succeeds.</summary>
    private bool _keepFailed;

    /// <summary>The rows of Open a conversation while its list stands in the field's place; null otherwise.</summary>
    private IReadOnlyList<KeptEntry>? _keptRows;

    /// <summary>Whether the conversation shown is kept: the keeping on, a write asked for and none failed, its file not removed.</summary>
    private bool IsKept => _settings.KeepConversations && _keptFile is { Removed: false } && !_keepFailed;

    /// <summary>Options, Keep conversations (CH-5.3): on, the conversation shown is kept at once and every one after it; off, nothing more is written, and what is kept stays until it is removed.</summary>
    private void KeepConversations(bool on)
    {
        _settings.KeepConversations = on;
        SaveSettings();
        var keepFor = KeptConversations.Words(_settings.KeepConversationsFor);
        if (on)
        {
            KeepNow();
            Announce(EventKind.Changed, $"Conversations kept, encrypted for your Windows account, for {keepFor}: Session, Open a conversation brings one back", true);
            return;
        }

        Announce(EventKind.Changed, _settings.KeepConversationsFor == KeepFor.UntilRemoved
            ? "Conversations not kept from now on; those kept stay until you remove them"
            : $"Conversations not kept from now on; those kept stay until you remove them or they are older than {keepFor}", true);
    }

    /// <summary>Options, Keep conversations for (D4): a week, a month, a year or until removed, in the field's place, the one in use selected.</summary>
    private void ChooseKeepFor()
    {
        KeepFor[] choices = [KeepFor.Week, KeepFor.Month, KeepFor.Year, KeepFor.UntilRemoved];
        Input.Visible = false;
        Area.ShowList("Keep conversations for", [.. choices.Select(choice => Capital(KeptConversations.Words(choice)))], Array.IndexOf(choices, _settings.KeepConversationsFor), null, focus: true, hold: true,
            (index, _) =>
            {
                CloseArea();
                _settings.KeepConversationsFor = choices[index];
                SaveSettings();
                Announce(EventKind.Changed, choices[index] == KeepFor.UntilRemoved
                    ? "Kept conversations stay until you remove them"
                    : $"Kept conversations are kept for {KeptConversations.Words(choices[index])}: older ones are removed when axChat starts", true);
            },
            () =>
            {
                CloseArea();
                Announce(EventKind.Cancelled, "Kept for " + KeptConversations.Words(_settings.KeepConversationsFor) + " as before", true);
            });
    }

    private static string Capital(string words) => words.Length == 0 ? words : char.ToUpperInvariant(words[0]) + words[1..];

    /// <summary>
    /// The conversation shown kept (CH-5.3), while Options, Keep conversations is on: a copy of its turns, the
    /// connection's and the model's names, written encrypted off the window's thread after the write before it; its
    /// file named at its first write by when it started. A failure is said once; nothing of it is logged.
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

        var kept = new KeptConversation(file.Started, _connection is null ? string.Empty : _settings.LastConnection, _connection?.Dialect.Name ?? string.Empty,
            _conversation.Model, [.. _conversation.Turns]);
        var folder = AppPaths.ChatConversationsFolder;
        var before = _keeping;
        _keeping = Task.Run(async () =>
        {
            await before.ConfigureAwait(false);
            file.Name ??= KeptConversations.NameFor(file.Started, KeptConversations.NamesIn(folder));
            return KeptConversations.Write(folder, file.Name, kept);
        });
        var writing = _keeping;
        Do(async () =>
        {
            var problem = await writing;
            if (IsDisposed || !ReferenceEquals(file, _keptFile))
            {
                return;
            }

            var failedBefore = _keepFailed;
            _keepFailed = problem is not null;
            if (problem is not null && !failedBefore)
            {
                // CH-7.4: the log gets fixed words alone; the reason is said, once until a write succeeds again.
                Log.Info("axChat: a conversation could not be kept");
                var words = "The conversation could not be kept: " + problem;
                _transcript.AddSystemLine(words);
                Announce(EventKind.Failed, words, false);
            }
        });
    }

    /// <summary>D4: the kept conversations last written longer ago than Keep conversations for removed at the start, off the window's thread; said once, and written as a line of axChat's own.</summary>
    private void RemoveOldKept()
    {
        var keep = _settings.KeepConversationsFor;
        if (keep == KeepFor.UntilRemoved)
        {
            return;
        }

        Do(async () =>
        {
            var removed = await Task.Run(() => KeptConversations.RemoveExpired(AppPaths.ChatConversationsFolder, keep, DateTime.UtcNow));
            if (removed == 0 || IsDisposed)
            {
                return;
            }

            Log.Info($"axChat: {removed} kept conversations removed for their age");
            var words = KeptConversations.RemovedWords(removed, keep);
            _transcript.AddSystemLine(words);
            Announce(EventKind.Done, words, false);
        });
    }

    /// <summary>Session, Open a conversation (CH-5.3): the kept conversations, newest first, each by its date and its first words, decrypted off the window's thread, in the field's place.</summary>
    private void OpenConversation()
    {
        if (_transcript.Working)
        {
            Refuse("A reply is still coming: " + BundleKeys.Text(AxChatKeys.Stop) + " stops it first");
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
                Announce(EventKind.NothingFound, _settings.KeepConversations ? "No conversation is kept yet: one is kept after its first reply" : "No conversation is kept: Options, Keep conversations turns the keeping on", true);
                return;
            }

            ShowKeptList(entries, 0);
        });
    }

    /// <summary>The list of Open a conversation, <paramref name="start"/> selected: Enter opens, Delete removes after a question, Escape goes back.</summary>
    private void ShowKeptList(IReadOnlyList<KeptEntry> entries, int start)
    {
        _keptRows = entries;
        Input.Visible = false;
        Area.ShowList($"Open a conversation, {BundleKeys.Text(AxChatKeys.RemoveKept)} removes one", [.. entries.Select(KeptConversations.Row)], start, null, focus: true, hold: true,
            (index, _) =>
            {
                CloseKeptList();
                OpenKeptConversation(entries[index]);
            },
            () =>
            {
                CloseKeptList();
                Announce(EventKind.Cancelled, "Cancelled", true);
            });
    }

    private void CloseKeptList()
    {
        _keptRows = null;
        CloseArea();
    }

    /// <summary>Whether the focus is in Open a conversation's list, where Delete removes a kept conversation.</summary>
    private bool InKeptList() => _keptRows is not null && Area.Current is { ContainsFocus: true } && !NoticeOpen;

    /// <summary>Delete in Open a conversation's list (CH-5.3): the question, on Keep it, since a removal cannot be undone; Remove it deletes the file.</summary>
    private void RemoveKept()
    {
        if (_keptRows is not { } rows || Area.Current is not ListBox { SelectedIndex: >= 0 and var index } || index >= rows.Count)
        {
            return;
        }

        var entry = rows[index];
        var what = entry.Readable && entry.FirstWords.Length > 0 ? $"The conversation of {KeptConversations.When(entry.Started)}, \"{entry.FirstWords}\"," : $"The conversation of {KeptConversations.When(entry.Started)}";
        ShowNotice(Notice.Ask("Remove this kept conversation?",
            $"{what} is removed from this computer: its file is deleted, and a removal cannot be undone. Keep it leaves it.",
            "&Remove it", () => RemoveKeptEntry(rows, index),
            "&Keep it", () => Announce(EventKind.Cancelled, "Kept; nothing removed", true), cancelIsDefault: true));
    }

    /// <summary>A kept conversation removed, its file deleted off the window's thread; the list shown again without it, or closed when none is left.</summary>
    private void RemoveKeptEntry(IReadOnlyList<KeptEntry> rows, int index)
    {
        var entry = rows[index];
        Do(async () =>
        {
            var removed = await Task.Run(() => KeptConversations.Remove(AppPaths.ChatConversationsFolder, entry.FileName));
            if (IsDisposed)
            {
                return;
            }

            if (!removed)
            {
                Refuse("The kept conversation could not be removed: it is gone already, or Windows refused");
                return;
            }

            var shown = _keptFile is { } file && string.Equals(file.Name, entry.FileName, StringComparison.OrdinalIgnoreCase);
            if (shown)
            {
                // The user removed the conversation shown: it is not written again.
                _keptFile!.Removed = true;
            }

            var said = shown ? "Removed; the conversation shown is no longer kept" : "Removed";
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

    /// <summary>Enter on a kept conversation: opened in place of the one shown; after a question when the one shown is kept nowhere.</summary>
    private void OpenKeptConversation(KeptEntry entry)
    {
        if (!entry.Readable)
        {
            Refuse("This conversation cannot be read: it was kept for another Windows account, or is damaged");
            return;
        }

        if (_conversation.Turns.Count > 0 && !IsKept)
        {
            ShowNotice(Notice.Ask("Open it in place of this conversation?",
                "The conversation shown is kept nowhere: once it is gone it cannot be brought back. Save it as text first (Session) to keep it.",
                "&Open it", () => ReadKept(entry),
                "&No", () => Announce(EventKind.Cancelled, "The conversation stays", true)));
            return;
        }

        ReadKept(entry);
    }

    /// <summary>The kept conversation read and decrypted off the window's thread, then shown where it ended.</summary>
    private void ReadKept(KeptEntry entry)
    {
        Do(async () =>
        {
            var kept = await Task.Run(() => KeptConversations.Read(AppPaths.ChatConversationsFolder, entry.FileName));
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
    /// A kept conversation in the window, where it ended (CH-5.3): the line that says which, the caution for the model
    /// that wrote its replies (CH-6.1), its exchanges with those left out marked, then the connection it goes on with
    /// and its caution. The current connection takes the next message; the kept one is named, never reconnected.
    /// </summary>
    private void ShowKeptConversation(KeptEntry entry, KeptConversation kept)
    {
        ClearConversation();
        _conversation.Load(kept.Turns);
        _conversation.Number();
        _keptFile = new KeptFile(entry.Started) { Name = entry.FileName };
        _startedAt = entry.Started;
        _keepFailed = false;
        var when = KeptConversations.When(entry.Started);
        var model = ModelChoice.Shown(kept.Model);
        var heldWith = kept.Connection.Length > 0 ? kept.Connection : kept.Dialect.Length > 0 ? kept.Dialect : "a connection";
        _transcript.AddSystemLine($"The conversation of {when}, held with {heldWith}, model {model}");
        _transcript.AddCaution(model == "none" ? "the server's model" : model);
        _transcript.Restore(_conversation.Turns, "the model");
        string goesOn;
        if (_connection is { } connection)
        {
            _transcript.AddSystemLine($"It goes on with {connection.Dialect.Name} at {connection.Address.Authority}, model {ModelChoice.Shown(connection.Model)}");
            _transcript.AddCaution(CautionWho(connection));
            goesOn = $"; it goes on with model {ModelChoice.Shown(connection.Model)}";
        }
        else
        {
            goesOn = "; Session, Connect to connects to go on";
        }

        if (!_settings.KeepConversations)
        {
            goesOn += ". Keeping is off: what follows is not kept";
        }

        var exchanges = _conversation.Turns.Count / 2;
        UpdateStatus();
        Input.Focus();
        Announce(EventKind.Done, $"Opened the conversation of {when}, {exchanges} {(exchanges == 1 ? "exchange" : "exchanges")}{goesOn}", true);
    }

    /// <summary>
    /// CH-5.2: the server said the conversation is longer than the model takes. One notice says so and offers to send it
    /// again without the <paramref name="leaveOut"/> oldest exchanges, saying how many would be left out and how many
    /// sent; No puts the message back as any reply without words does.
    /// </summary>
    private void OfferShortening(int leaveOut, ContextOverflow overflow)
    {
        var sent = Conversation.SentExchanges(_conversation.Turns).Count;
        var left = leaveOut == 1 ? "the oldest exchange" : $"the {leaveOut} oldest exchanges";
        ShowNotice(Notice.Ask($"Too long for the model: send it without {left}?", ContextShortening.Offer(leaveOut, sent, overflow), ContextShortening.Verb(leaveOut),
            () => SendShortened(leaveOut),
            "&No", () =>
            {
                var where = TakeBack();
                Announce(EventKind.Cancelled, "Not sent" + where, true);
            }).ByItself());
    }

    /// <summary>The user's word (CH-5.2): the oldest exchanges left out of what is sent, marked in the conversation shown and kept, and the message sent again.</summary>
    private void SendShortened(int leaveOut)
    {
        if (_connection is not { } connection)
        {
            var where = TakeBack();
            Refuse(NotConnectedWords + where);
            return;
        }

        if (_conversation.Turns.Count == 0 || _conversation.Turns[^1].Role != Role.User)
        {
            Refuse("No message waits to be sent");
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
