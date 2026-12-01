using AxChat.Core;
using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Forms;

namespace AxChat;

/// <summary>
/// The kept conversations and the context's shortening (SPEC.md CH-5; local-system.md D1, D4): Options, Keep
/// conversations (off at first) and Keep conversations for; the conversation kept after each reply, encrypted for the
/// Windows account, off the window's thread, one write after another (<see cref="KeepNow"/>, <see cref="Chain"/>), its
/// file held by this window alone while it is shown (<see cref="KeptHold"/>) and never made again once removed;
/// Session, Open a conversation (the kept ones decrypted for the list alone, off the window's thread; Enter opens one
/// where it ended, Delete removes one after a question); the server it was held with kept as a keyed mark, and an opened
/// conversation never sent to another server before the user says so (CH-2.4a, <see cref="AskSendElsewhere"/>); the
/// kept files older than their retention removed at the start, said once; and the offer to send a conversation the
/// model cannot take again without its oldest exchanges (CH-5.2), never done without the user's word. Nothing of a
/// kept conversation reaches the log: numbers and fixed words only (CH-7.4).
/// </summary>
public sealed partial class ChatForm
{
    /// <summary>
    /// The file a conversation is kept in: when it started, its name once the first write chose one, and this window's
    /// hold on it (the second look at C4, M1). Its name, hold and marks are written on the keeping's own thread, one
    /// step after another (<see cref="Chain"/>), and read on the window's after a step ended.
    /// </summary>
    private sealed class KeptFile(DateTime started)
    {
        public DateTime Started { get; } = started;

        public string? Name { get; set; }

        /// <summary>This window's hold on the file while the conversation is shown; null before its first write and after it left the window.</summary>
        public KeptHold? Hold { get; set; }

        /// <summary>The file was removed (by the user in Session, Open a conversation, or found gone at a write): it is not written again.</summary>
        public volatile bool Removed;

        /// <summary>The file was found gone at a write (removed outside this window): said once, never made again (M1).</summary>
        public volatile bool Gone;
    }

    /// <summary>What an opening read off the window's thread: the conversation, the hold, the server it was held with when it is one axChat knows, and whether another window holds it.</summary>
    private sealed record Opening(KeptConversation? Kept, KeptHold? Hold, string? Canonical, string? ConnectionName, bool HeldElsewhere);

    /// <summary>The file of the conversation shown, from its first keep (or its opening) to a new conversation; null while it is kept nowhere.</summary>
    private KeptFile? _keptFile;

    /// <summary>When the conversation's first message went; null while it holds none.</summary>
    private DateTime? _startedAt;

    /// <summary>The keeping's steps, one after another (writes, removals, holds given back): each waits for the one before, so that the last state is the one on disk; the close waits for the last (M-c).</summary>
    private readonly KeepingSteps _keeping = new();

    /// <summary>A write of the conversation shown failed: it is not said to be kept until the next write succeeds.</summary>
    private bool _keepFailed;

    /// <summary>The rows of Open a conversation while its list stands in the field's place; null otherwise.</summary>
    private IReadOnlyList<KeptEntry>? _keptRows;

    /// <summary>
    /// The server the conversation shown was held with, in the canonical form of <see cref="HeldServer"/> (CH-2.4a;
    /// H1): the one each message went to, or, for an opened conversation, the server its file's mark names when that is
    /// the connection in use or a kept one; null when not known.
    /// </summary>
    private string? _heldWith;

    /// <summary>The mark of an opened conversation's file, while <see cref="_heldWith"/> is not known; null otherwise.</summary>
    private string? _heldMark;

    /// <summary>The dialect's and the model's names of an opened conversation's file, written back into it as they were until the conversation is held again (<see cref="HoldWith"/>; L-e); null otherwise.</summary>
    private (string Dialect, string Model)? _heldNames;

    /// <summary>Who the conversation was held with, in words for the question (a kept connection's name, or the dialect and the host).</summary>
    private string _heldWords = "another server";

    /// <summary>The key of the server marks, read off the window's thread at the first keep or opening.</summary>
    private volatile byte[]? _markKey;

    /// <summary>Whether the conversation shown is kept: the keeping on, a write asked for and none failed, its file not removed.</summary>
    private bool IsKept => _settings.KeepConversations && _keptFile is { Removed: false } && !_keepFailed;

    /// <summary>The canonical form of a connection's server (<see cref="HeldServer"/>): the server axChat starts is one server whatever its port.</summary>
    private static string CanonicalOf(Connection connection) => connection.Started ? HeldServer.StartedServer : HeldServer.Canonical(connection.Address);

    /// <summary>The server of a connection in words: its host and port, or the server axChat started.</summary>
    private static string HostOf(Connection connection) => connection.Started ? "the server axChat started" : connection.Address.Authority;

    /// <summary>Whether the conversation shown was held with the connection's server (CH-2.4a): by its canonical form, or, opened, by its file's mark.</summary>
    private bool HeldWith(Connection connection) =>
        _heldWith is { } canonical
            ? canonical == CanonicalOf(connection)
            : _heldMark is { Length: > 0 } mark && _markKey is { } key && HeldServer.IsMarkOf(mark, key, CanonicalOf(connection));

    /// <summary>The conversation is now held with the connection's server: its messages go there.</summary>
    private void HoldWith(Connection connection)
    {
        _heldWith = CanonicalOf(connection);
        _heldMark = null;
        _heldNames = null;
        _heldWords = $"{connection.Dialect.Name} at {HostOf(connection)}";
    }

    /// <summary>The key of the marks, off the window's thread alone (it may read or make its file).</summary>
    private byte[]? MarkKey() => _markKey ??= HeldServer.Key(AppPaths.ChatServerMarkKeyFile);

    /// <summary>A step of the keeping, after every step before it, off the window's thread; whatever it throws becomes its words (L4), so the chain never stays broken.</summary>
    private Task<string?> Chain(Func<string?> step) => _keeping.Then(step);

    /// <summary>
    /// The window closed (M-c): the last keep and the hold given back are waited for, at most
    /// <see cref="KeepingSteps.CloseWait"/>, so that the process does not end in the middle of a write; one still
    /// unfinished after that is said in the log in fixed words.
    /// </summary>
    private void SettleKeeping()
    {
        if (!_keeping.Settle(KeepingSteps.CloseWait))
        {
            Log.Info(KeepingSteps.UnfinishedWords);
        }
    }

    /// <summary>The conversation's file leaves the window (a new conversation, another opened, the window closing): this window's hold given back after the writes before it.</summary>
    private void LetGoOfKept()
    {
        if (_keptFile is not { } file)
        {
            return;
        }

        Chain(() =>
        {
            file.Hold?.Dispose();
            file.Hold = null;
            return null;
        });
    }

    /// <summary>Options, Keep conversations (CH-5.3): on, the conversation shown is kept at once and every one after it; off, nothing more is written, and what is kept stays until it is removed.</summary>
    private void KeepConversations(bool on)
    {
        _settings.KeepConversations = on;
        SaveSettings();
        var keepFor = KeptConversations.Words(_settings.KeepConversationsFor);
        if (on)
        {
            if (_keptFile is { Removed: true } && _conversation.Turns.Count > 0)
            {
                // L3: the conversation shown was removed; it is not kept again, and that is what is said.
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
    /// The conversation shown kept (CH-5.3), while Options, Keep conversations is on: a copy of its turns, the server's
    /// mark, the dialect's and the model's names, written encrypted off the window's thread after the step before it;
    /// its file named and held at its first write, never made again once gone. A failure is said once; nothing of it
    /// is logged.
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

        // L-e: an opened conversation not held again keeps its file's own names, not the connection's in use.
        var (dialect, model) = _heldNames ?? (_connection?.Dialect.Name ?? string.Empty, _conversation.Model);
        var kept = new KeptConversation(file.Started, string.Empty, dialect, model, [.. _conversation.Turns]);
        var canonical = _heldWith;
        var mark = _heldMark ?? string.Empty;
        var folder = AppPaths.ChatConversationsFolder;
        var writing = Chain(() => WriteKept(folder, file, kept, canonical, mark));
        Do(async () => KeptWritten(file, await writing));
    }

    /// <summary>One write of the keeping, on its own thread: the server's mark made, the file made new and held at the first write, else written over while it is there (M1).</summary>
    private string? WriteKept(string folder, KeptFile file, KeptConversation kept, string? canonical, string mark)
    {
        if (file.Removed)
        {
            return null;
        }

        if (canonical is not null)
        {
            // H1: the server as a keyed mark alone; without a key the file names none, and an opening asks.
            mark = MarkKey() is { } key ? HeldServer.Mark(key, canonical) : string.Empty;
        }

        kept = kept with { Server = mark };
        if (file.Name is null)
        {
            var (name, hold, problem) = KeptConversations.WriteNew(folder, file.Started, kept);
            file.Name = name;
            file.Hold = hold;
            return problem;
        }

        var rewrite = KeptConversations.Rewrite(folder, file.Name, kept);
        if (rewrite == KeptConversations.GoneWords)
        {
            file.Gone = true;
            file.Removed = true;
            file.Hold?.Dispose();
            file.Hold = null;
        }

        return rewrite;
    }

    /// <summary>
    /// A write's end, on the window's thread: a file found gone is said once and the conversation no longer kept (M1);
    /// a failure of the conversation shown is said once until a write succeeds again; a failure of a conversation that
    /// left the window meanwhile (after Ctrl+N) is said with its date (L1). Fixed words alone reach the log.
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
            Log.Info("axChat: a kept conversation's file was gone at its write; it is not made again");
            var gone = $"{which} is no longer kept, since {KeptConversations.GoneWords}";
            if (shown)
            {
                _transcript.AddSystemLine(gone);
            }

            Announce(EventKind.Failed, gone, false);
            return;
        }

        if (!shown)
        {
            if (problem is not null)
            {
                Log.Info("axChat: a conversation that left the window could not be kept");
                Announce(EventKind.Failed, $"{which} could not be kept: {problem}", false);
            }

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
    }

    /// <summary>D4: the kept conversations last written longer ago than Keep conversations for removed at the start, off the window's thread, those another window holds passed over; said once, and written as a line of axChat's own.</summary>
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
        if (Replying)
        {
            Refuse(ReplyComingWords);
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
        ShowNotice(Notice.Ask("Remove this kept conversation?",
            $"{what} is removed from this computer: its file is deleted, and a removal cannot be undone. Keep it leaves it.",
            "&Remove it", () => RemoveKeptEntry(rows, index),
            "&Keep it", () => Announce(EventKind.Cancelled, "Kept; nothing removed", true), cancelIsDefault: true));
    }

    /// <summary>
    /// A kept conversation removed, its file deleted off the window's thread after the keeping's writes before it (M1,
    /// e), with this window's own hold when it is the conversation shown; one another window holds is refused. The list
    /// is shown again without it, or closed when none is left.
    /// </summary>
    private void RemoveKeptEntry(IReadOnlyList<KeptEntry> rows, int index)
    {
        var entry = rows[index];
        var file = IsShown(entry) ? _keptFile : null;
        var folder = AppPaths.ChatConversationsFolder;
        var removal = Chain(() =>
        {
            var problem = KeptConversations.Remove(folder, entry.FileName, file?.Hold);
            if (problem is null && file is not null)
            {
                // The user removed the conversation shown: it is not written again.
                file.Removed = true;
                file.Hold?.Dispose();
                file.Hold = null;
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

    /// <summary>What an opening says while a reply is coming (M-a): it is refused, and the stop key stops the reply first.</summary>
    private static string ReplyComingWords => "A reply is still coming: " + BundleKeys.Text(AxChatKeys.Stop) + " stops it first";

    /// <summary>Enter on a kept conversation: opened in place of the one shown; after a question when the one shown is kept nowhere; refused while a reply is coming or another opening runs (M-a).</summary>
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
            ShowNotice(Notice.Ask("Open it in place of this conversation?",
                "The conversation shown is kept nowhere: once it is gone it cannot be brought back. Save it as text first (Session) to keep it.",
                "&Open it", () => ReadKept(entry),
                "&No", () => Announce(EventKind.Cancelled, "The conversation stays", true)));
            return;
        }

        ReadKept(entry);
    }

    /// <summary>
    /// The kept conversation held, read and decrypted off the window's thread (M1: one window at a time), its server's
    /// mark compared with the connection in use and the kept connections (H1), then shown where it ended.
    /// </summary>
    private void ReadKept(KeptEntry entry)
    {
        var folder = AppPaths.ChatConversationsFolder;
        var current = _connection is { } connection ? CanonicalOf(connection) : null;
        var known = new List<(string Name, string Canonical)>();
        foreach (var kept in _settings.Connections)
        {
            if (kept.Started)
            {
                known.Add((kept.Name, HeldServer.StartedServer));
            }
            else if (AddressRule.Check(kept.Address).Address is { } address)
            {
                known.Add((kept.Name, HeldServer.Canonical(address)));
            }
        }

        if (Replying)
        {
            Refuse(ReplyComingWords);
            return;
        }

        // M-a: until the opening is shown or refused, a message waits (SendMessage refuses it with words).
        _opening = true;
        // After the keeping's steps before it: a hold this window gave back (Ctrl+N) is given back before it is taken again.
        var before = _keeping.Last;
        Do(async () =>
        {
            Opening opening;
            try
            {
                await before;
                opening = await Task.Run(() => Open(folder, entry.FileName, current, known));
            }
            finally
            {
                _opening = false;
            }

            if (IsDisposed)
            {
                opening.Hold?.Dispose();
                return;
            }

            if (opening.HeldElsewhere)
            {
                Refuse("This conversation is open in another axChat window: a kept conversation is open in one window at a time");
                return;
            }

            if (opening.Kept is null)
            {
                Refuse("This conversation cannot be read now: it was removed, or is damaged");
                return;
            }

            ShowKeptConversation(entry, opening);
        });
    }

    /// <summary>The opening's work off the window's thread: the hold, the file read, and the server its mark names among the connection in use and the kept ones.</summary>
    private Opening Open(string folder, string fileName, string? current, IReadOnlyList<(string Name, string Canonical)> known)
    {
        if (KeptHold.Take(folder, fileName) is not { } hold)
        {
            return new Opening(null, null, null, null, HeldElsewhere: true);
        }

        // L-c: held by this window, a file kept without its purpose is written again with it as it is read.
        if (KeptConversations.ReadHeld(folder, fileName) is not { } kept)
        {
            hold.Dispose();
            return new Opening(null, null, null, null, HeldElsewhere: false);
        }

        string? canonical = null;
        string? name = null;
        if (kept.Server.Length > 0 && MarkKey() is { } key)
        {
            if (current is not null && HeldServer.IsMarkOf(kept.Server, key, current))
            {
                canonical = current;
            }

            foreach (var one in known.Where(one => HeldServer.IsMarkOf(kept.Server, key, one.Canonical)))
            {
                canonical ??= one.Canonical;
                name ??= one.Name;
            }
        }

        return new Opening(kept, hold, canonical, name, HeldElsewhere: false);
    }

    /// <summary>
    /// A kept conversation in the window, where it ended (CH-5.3): the line that says which and who it was held with,
    /// the caution for the model that wrote its replies (CH-6.1), its exchanges with those left out marked; then, with
    /// the connection it was held with, that it goes on there; with another, CH-2.4a's question before anything is sent
    /// (H1); not connected, that the first connection asks. The kept connection is never opened by itself.
    /// </summary>
    private void ShowKeptConversation(KeptEntry entry, Opening opening)
    {
        var kept = opening.Kept!;
        if (Replying)
        {
            // M-a: a reply began meanwhile; the conversation shown stays, and the file is held no longer.
            opening.Hold?.Dispose();
            Refuse(ReplyComingWords);
            return;
        }

        ClearConversation();
        _conversation.Load(kept.Turns);
        _conversation.Number();
        _keptFile = new KeptFile(entry.Started) { Name = entry.FileName, Hold = opening.Hold };
        _startedAt = entry.Started;
        _keepFailed = false;
        _heldWith = opening.Canonical;
        _heldMark = kept.Server;
        _heldNames = (kept.Dialect, kept.Model);
        _heldWords = opening.ConnectionName
            ?? (kept.Server.Length == 0 ? "a server its file does not name" : "a server that is not among your kept connections");
        var when = KeptConversations.When(entry.Started);
        var model = ModelChoice.Shown(kept.Model);
        _transcript.AddSystemLine($"The conversation of {when}, held with {_heldWords}, model {model}");
        _transcript.AddCaution(model == "none" ? "the server's model" : model);
        _transcript.Restore(_conversation.Turns, "the model");
        var exchanges = _conversation.Turns.Count / 2;
        var opened = $"Opened the conversation of {when}, {exchanges} {(exchanges == 1 ? "exchange" : "exchanges")}";
        var keeping = _settings.KeepConversations ? string.Empty : ". Keeping is off: what follows is not kept";
        UpdateStatus();
        Input.Focus();
        if (_connection is not { } connection)
        {
            Announce(EventKind.Done, $"{opened}; Session, Connect to connects, and asks before it is sent to another server{keeping}", true);
            return;
        }

        if (HeldWith(connection))
        {
            HoldWith(connection);
            _transcript.AddSystemLine($"It goes on with {connection.Dialect.Name} at {HostOf(connection)}, model {ModelChoice.Shown(connection.Model)}");
            _transcript.AddCaution(CautionWho(connection));
            Announce(EventKind.Done, $"{opened}; it goes on with {HostOf(connection)}, model {ModelChoice.Shown(connection.Model)}{keeping}", true);
            return;
        }

        _transcript.AddSystemLine($"It was held with another server: nothing of it is sent to {HostOf(connection)} unless you say so");
        AskSendElsewhere(connection, sendAfter: null, $"{opened}{keeping}. ");
    }

    /// <summary>
    /// CH-2.4a's question for a conversation held with another server (H1): asked at an opening, at the first connection
    /// after one, and at each message while it is not answered Send it. The list starts on the safe answer, Keep it
    /// here unsent, which sends nothing. Send it to the host takes the connection's server as the conversation's, and,
    /// with <paramref name="sendAfter"/>, sends the message waiting (from Enter, or the shortening's, L-a); Keep it here
    /// runs <paramref name="keptHere"/> first, whose words say where the message went, as does a Send it refused because
    /// the connection changed meanwhile (the second look at C4c, L3). <paramref name="what"/> names what Send it sends:
    /// the whole conversation, or the shortening's conversation without its oldest exchanges.
    /// </summary>
    private void AskSendElsewhere(Connection connection, Action? sendAfter, string before = "", Func<string>? keptHere = null, string what = "the whole conversation")
    {
        var host = HostOf(connection);
        var send = sendAfter is not null ? "now, with your message" : "with your next message";
        ShowNotice(Notice.Ask($"This conversation was held with another server: send it to {host}?",
            $"{before}The conversation shown was held with {_heldWords}. Nothing of it is sent to {host} unless you say so. Keep it here unsent sends nothing: the conversation stays shown, and your next message asks again. Send it to {host} sends {what} there {send}.",
            $"&Send it to {host}", () => SendElsewhere(connection, sendAfter, keptHere),
            "&Keep it here unsent", () =>
            {
                var where = keptHere?.Invoke() ?? string.Empty;
                Announce(EventKind.Cancelled, $"Kept here and not sent to {host}{where}", true);
            },
            cancelIsDefault: true));
    }

    /// <summary>Send it (H1): the conversation is now held with the connection's server; its caution written, and the message waiting sent when the question came from a sending.</summary>
    private void SendElsewhere(Connection connection, Action? sendAfter, Func<string>? keptHere)
    {
        if (!ReferenceEquals(_connection, connection))
        {
            // L3: as Keep it here, the message waiting goes back (the shortening's), and the words say where.
            var where = keptHere?.Invoke() ?? string.Empty;
            Refuse("The connection changed meanwhile: the conversation stays here, not sent" + where);
            return;
        }

        HoldWith(connection);
        _transcript.AddSystemLine($"It goes on with {connection.Dialect.Name} at {HostOf(connection)}, model {ModelChoice.Shown(connection.Model)}, at your word");
        _transcript.AddCaution(CautionWho(connection));
        if (sendAfter is not null)
        {
            sendAfter();
            return;
        }

        Announce(EventKind.Done, $"It goes on with {HostOf(connection)}: your next message sends the conversation there", true);
    }

    /// <summary>
    /// CH-5.2: the server said the conversation is longer than the model takes. One notice says so and offers to send it
    /// again without the <paramref name="leaveOut"/> oldest exchanges, saying how many would be left out and how many
    /// sent, and that the system prompt is always sent (M3); No puts the message back as any reply without words does.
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
                Announce(EventKind.Cancelled, "Not sent" + where, true);
            }).ByItself());
    }

    /// <summary>
    /// The user's word (CH-5.2): the oldest exchanges left out of what is sent, marked in the conversation shown and
    /// kept, and the message sent again; to a server the conversation was not held with only after CH-2.4a's question
    /// (L-a), whose Keep it here puts the message back.
    /// </summary>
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

        if (!HeldWith(connection))
        {
            // L-a: as at Enter, the conversation goes to another server only at the user's word.
            AskSendElsewhere(connection, () => SendShortened(leaveOut), keptHere: TakeBack, what: "the conversation without " + ContextShortening.Oldest(leaveOut));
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
