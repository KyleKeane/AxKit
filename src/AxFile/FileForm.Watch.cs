using AxFile.Core;
using AxKit.Core;

namespace AxFile;

/// <summary>
/// The watch of the folder shown (SPEC.md AF-3.4; the maintainer's ask of 2026-12-18, "please add a watcher for changes
/// made while in a folder"): while a folder on a disk is shown, Windows tells of an entry made, removed or renamed in
/// it (.NET's <see cref="FileSystemWatcher"/>, the name filters alone, that folder and nothing beneath it). The events
/// come on the pool and only mark "this folder changed", brought to the window's thread once per burst; the folder is
/// read again once no event has come for <see cref="ChangeBatch.QuietMs"/>, never while a notice, the rename box, a
/// read or an operation of the window's own holds it (<see cref="WatchHeld"/>: the change waits and is read once that
/// has ended), and only while the window is the active one. The read keeps the place (<see cref="ItemForm.Refill"/>),
/// and when the names shown differ, one line is said after what NVDA is reading, "Folder changed, 2 new"
/// (<see cref="FolderChanges"/>). Not watched (This PC, a folder the watch cannot be started on): everything is as before.
/// </summary>
public sealed partial class FileForm
{
    /// <summary>One watch of one folder: its watcher, and whether a mark of its change is on its way to the window's thread.</summary>
    private sealed class FolderWatch(string folder, FileSystemWatcher watcher)
    {
        public string Folder { get; } = folder;

        public FileSystemWatcher Watcher { get; } = watcher;

        /// <summary>1 while a mark is posted and not yet taken, so that a burst of events posts one.</summary>
        public int Posted;
    }

    /// <summary>The watch of the folder shown; null at This PC, before a folder, and where the watch could not be started.</summary>
    private FolderWatch? _watch;

    /// <summary>The folder a watch is being started for, on a task; null when none is.</summary>
    private string? _watchStarting;

    /// <summary>The batching and the waiting, pure.</summary>
    private readonly ChangeBatch _batch = new();

    /// <summary>How many operations of the window's own run now (the runners of FileForm.Operations.cs): the watch's read waits for them.</summary>
    private int _operationsRunning;

    /// <summary>Whether this window is the active one: the watch reads and speaks only then.</summary>
    private bool _active;

    /// <summary>
    /// What holds the watch's read (AF-3.4): a notice, the rename box, a read of the folder under way, an operation of
    /// the window's own (a paste, a move, a delete with its weighing, a rename, a new entry, an undo).
    /// </summary>
    private bool WatchHeld => NoticeOpen || _list.Renaming || Working is not null || _operationsRunning > 0 || _undoing || _weighing is not null;

    /// <summary>
    /// The watch follows the folder shown (from <see cref="ShowFolderAsync"/>): the same folder keeps its watch; another
    /// replaces it, started on a task, since opening a folder on the network can take its time; This PC has none.
    /// </summary>
    private void WatchFolder(string folder)
    {
        if (_watch is { } watch && string.Equals(watch.Folder, folder, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        StopWatch();
        if (FolderListing.IsThisPC(folder) || string.Equals(_watchStarting, folder, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        _watchStarting = folder;
        Do(async () =>
        {
            FileSystemWatcher? watcher = null;
            try
            {
                watcher = await Task.Run(() => StartWatcher(folder));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or PlatformNotSupportedException or InvalidOperationException)
            {
                // AF-3.4: nothing is said, and the log gets the kind of the failure, never the path.
                Log.Info($"axFile: the folder shown is not watched ({ex.GetType().Name})");
            }

            if (string.Equals(_watchStarting, folder, StringComparison.OrdinalIgnoreCase))
            {
                _watchStarting = null;
            }

            if (watcher is null)
            {
                return;
            }

            if (IsDisposed || _watch is not null || !string.Equals(_folder, folder, StringComparison.OrdinalIgnoreCase))
            {
                // Another folder was shown meanwhile, or the window closed: this watch is let go at once.
                watcher.Dispose();
                return;
            }

            var started = new FolderWatch(folder, watcher);
            watcher.Created += (_, _) => MarkChanged(started);
            watcher.Deleted += (_, _) => MarkChanged(started);
            watcher.Renamed += (_, _) => MarkChanged(started);
            watcher.Error += (_, e) => WatchFailed(started, e.GetException());
            _watch = started;
        });
    }

    /// <summary>A watcher of the folder's names alone, that folder and nothing beneath it, on a task: a file that only grows or is written again raises nothing.</summary>
    private static FileSystemWatcher StartWatcher(string folder)
    {
        var watcher = new FileSystemWatcher(folder)
        {
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName,
            IncludeSubdirectories = false,
        };
        try
        {
            watcher.EnableRaisingEvents = true;
        }
        catch
        {
            watcher.Dispose();
            throw;
        }

        return watcher;
    }

    /// <summary>The watch let go: another folder, This PC, the window closing, or a watch that failed.</summary>
    private void StopWatch()
    {
        _batch.Forget();
        if (_watch is not { } watch)
        {
            return;
        }

        _watch = null;
        watch.Watcher.EnableRaisingEvents = false;
        watch.Watcher.Dispose();
    }

    /// <summary>
    /// An event of the watcher, on the pool: only the mark "this folder changed", brought to the window's thread once
    /// for a burst. Neither the event's path nor its name is read.
    /// </summary>
    private void MarkChanged(FolderWatch watch)
    {
        if (Interlocked.Exchange(ref watch.Posted, 1) == 1)
        {
            return;
        }

        PostToWindow(() =>
        {
            Interlocked.Exchange(ref watch.Posted, 0);
            WatchChanged(watch);
        });
    }

    /// <summary>
    /// The watcher's error, on the pool: an overflow of its buffer counts as "changed"; any other (the folder gone, a
    /// network place that dropped) ends the watch, with one log line of the kind of the failure.
    /// </summary>
    private void WatchFailed(FolderWatch watch, Exception error)
    {
        if (error is InternalBufferOverflowException)
        {
            MarkChanged(watch);
            return;
        }

        PostToWindow(() =>
        {
            if (ReferenceEquals(watch, _watch))
            {
                Log.Info($"axFile: the watch of the folder shown stopped ({error.GetType().Name})");
                StopWatch();
            }
        });
    }

    /// <summary>An action brought to the window's thread from the pool; nothing once the window is gone.</summary>
    private void PostToWindow(Action action)
    {
        try
        {
            if (!IsDisposed && IsHandleCreated)
            {
                BeginInvoke(action);
            }
        }
        catch (InvalidOperationException)
        {
            // The window closed between the look and the post: nothing to bring.
        }
    }

    /// <summary>The mark taken on the window's thread: an event for a folder no longer shown is dropped; otherwise the quiet time starts, or goes on.</summary>
    private void WatchChanged(FolderWatch watch)
    {
        if (!ReferenceEquals(watch, _watch) || IsDisposed)
        {
            return;
        }

        if (_batch.Changed(Environment.TickCount64))
        {
            After(ChangeBatch.QuietMs, WatchQuietEnded);
        }
    }

    /// <summary>The quiet time ran out: the timer again for the rest of it, the read now, or the change left to wait for what holds the window.</summary>
    private void WatchQuietEnded()
    {
        if (!_active || _watch is null)
        {
            // Not the active one: no read at all; coming back reads silently (AF-3.4's second sentence).
            _batch.Forget();
        }

        switch (_batch.QuietEnded(Environment.TickCount64, WatchHeld))
        {
            case BatchStep.Wait:
                After(_batch.WaitMs, WatchQuietEnded);
                break;
            case BatchStep.Read:
                Do(ReadForWatchAsync);
                break;
        }
    }

    /// <summary>What held the window has ended (a notice closed, the rename box, a read, an operation): a change that waited is read now, once. Posted, so that the focus is back where it goes first.</summary>
    private void PostWatchFreed() => PostToWindow(() =>
    {
        if (IsDisposed)
        {
            return;
        }

        if (!_active || _watch is null)
        {
            _batch.Forget();
            return;
        }

        if (_batch.Freed(WatchHeld))
        {
            Do(ReadForWatchAsync);
        }
    });

    /// <summary>
    /// The watch's read (AF-3.4): the folder read on a task as F5 reads it, then, while it is still the folder shown and
    /// nothing has come to hold the window, filled again with the place kept: the item window's <see cref="ItemForm.Refill"/>,
    /// which rewrites the rows in place while the same entries show and otherwise fills the list on the entry the user
    /// was on, the marks on the entries still there and the filter kept. The names shown before and after are compared,
    /// and one line said, without cutting off what NVDA reads, while the window is the active one. A read that fails
    /// says nothing (F5 says why); one that comes back after another read began is dropped.
    /// </summary>
    private async Task ReadForWatchAsync()
    {
        if (_folder is not { } folder || FolderListing.IsThisPC(folder) || _watch is null)
        {
            return;
        }

        List<string> before = [.. Rows.Select(row => row.Name)];
        var read = BeginRead();
        var (hidden, dot) = (_settings.ShowHidden, _settings.ShowDotFiles);
        Listing listing;
        DateTime stamp;
        try
        {
            (listing, stamp) = await Task.Run(() => (FolderListing.Read(folder, hidden, dot), Stamp(folder)));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            if (EndRead(read))
            {
                Log.Info($"axFile: the watch's read of the folder shown failed ({ex.GetType().Name})");
            }

            PostWatchFreed();
            return;
        }

        if (!EndRead(read) || !string.Equals(_folder, folder, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (NoticeOpen || _list.Renaming)
        {
            // Something came to hold the window while the folder was read: the change waits again, read once that has ended.
            _batch.Dropped();
            return;
        }

        _entries = listing.Entries;
        _hidden = listing.Hidden;
        _dot = listing.Dot;
        _folderStamp = stamp;
        PutInOrder();
        Refill();
        UpdateStatusBar();
        if (_active && FolderChanges.Said(FolderChanges.Compare(before, Rows.Select(row => row.Name))) is { } said)
        {
            Announce(said, false);
        }

        PostWatchFreed();
    }
}
