using AxKit.Core;
using AxKit.Forms;
using AxTask.Core;

namespace AxTask;

/// <summary>
/// The history of a list's items (SPEC.md TK-4.11): kept only for a list whose Options switch is on, off
/// by default; every step and every undo adds its lines (<see cref="ItemHistory.Lines"/>) to the list's history file,
/// and Item, History reads one item's. The rules are <see cref="ItemHistory"/>'s; this file only writes and shows.
/// </summary>
public sealed partial class TaskForm
{
    /// <summary>
    /// The lines of a step's parts added to the history files of the lists that keep one. A file that cannot be written
    /// is logged with the kind of error alone and never stops the step, which is already on disk.
    /// </summary>
    private void RecordHistory(IReadOnlyList<FileChange> parts)
    {
        var keeps = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        bool Keeps(string folder)
        {
            if (!keeps.TryGetValue(folder, out var on))
            {
                on = ItemHistory.On(ItemFolder.ReadConfig(folder).Config);
                keeps[folder] = on;
            }

            return on;
        }

        // A moved item is named by its Title, read from the file where it is now, as every other line names it; a list's
        // own folder under the Archive is named "Archive", as the Archive itself (IA-D4).
        foreach (var group in ItemHistory.Lines(parts, DateTime.Now, Keeps, path => ItemFolder.ReadItem(path)?.Document.Title, folder => ItemHistory.ListNamed(TopOf(folder), folder)).GroupBy(line => line.Folder, StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                File.AppendAllLines(Path.Combine(group.Key, ItemHistory.FileName), group.Select(line => line.Line)); // Data written, list-history: the list's history of changes.
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Never a name or a value: the history holds the user's words.
                Log.Error("A list's history could not be written: " + ex.GetType().Name);
            }
        }
    }

    /// <summary>Options → Keep a history of changes in this list: the list's own switch, one step for Ctrl+Z.</summary>
    private void ToggleKeepHistory()
    {
        if (!InAList())
        {
            Refuse(ListSettingRefusal);
            return;
        }

        var folder = _folder;
        if (ConfigurationForChange(folder) is not { } list)
        {
            return;
        }

        var on = !ItemHistory.On(list.Config);
        var written = ItemHistory.With(list.Config, on).ToText();
        Commit(new Step([FileChange.Write(Path.Combine(folder, ItemDocument.ListFile), list.Text, written)], on ? $"A history of changes is kept for {Path.GetFileName(folder)}" : $"No history of changes is kept for {Path.GetFileName(folder)}; what was kept stays in its file"), SelectedKey());
    }

    /// <summary>
    /// Options → Clear the history of changes in this list... (TK-4.11, bundle AX-5.12), in a list or in the Archive
    /// (an archived list keeps its history file): asks first, Cancel the default, as Delete in axPass asks; Clear removes
    /// the list's history file as one step through <see cref="Commit"/>, which Ctrl+Z takes back. Offered whether the
    /// history is kept now or not, since a history turned off stays in its file. A file that could not be read is
    /// removed after a question that says there is no way back (<see cref="ItemHistory.RemoveUnread"/>), and a failure of
    /// that removal is said. The Options menu is never run through axKit Tools.
    /// </summary>
    private void ClearListHistory()
    {
        if (AtTop || _smart is not null || Gathered)
        {
            Refuse(ItemHistory.ClearOutsideList);
            return;
        }

        var folder = _folder;
        var list = Path.GetFileName(folder);
        Step? step = null;
        string? unread = null;
        try
        {
            step = ItemHistory.ClearStep(folder);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            unread = ex.Message;
        }

        if (step is null && unread is null)
        {
            Refuse(ItemHistory.NothingToClear(list));
            return;
        }

        var text = unread is null ? ItemHistory.ClearText : ItemHistory.ClearUnreadText(unread);
        ShowNotice(Notice.Ask(ItemHistory.ClearQuestion(list), text, "C&lear", () =>
        {
            if (step is not null)
            {
                // Taken again at the answer: a line another window added while the question showed is in the undo too.
                Step? fresh;
                try
                {
                    fresh = ItemHistory.ClearStep(folder);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
                {
                    Fail(ItemHistory.NotCleared + ex.Message);
                    return;
                }

                if (fresh is null)
                {
                    Refuse(ItemHistory.NothingToClear(list));
                    return;
                }

                Commit(fresh, SelectedKey());
                return;
            }

            try
            {
                ItemHistory.RemoveUnread(folder);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Fail(ItemHistory.NotCleared + ex.Message);
                return;
            }

            Announce(ItemHistory.ClearedForGood(list), true);
        }, cancelIsDefault: true).ByUser());
    }

    /// <summary>Item → History: the changes of the current item, newest first, in a notice; read off the UI thread.</summary>
    private void ShowItemHistory()
    {
        if (ItemOf(SelectedRow()) is not { } item)
        {
            Refuse("Choose an item first");
            return;
        }

        var folder = Path.GetDirectoryName(item.Path)!;
        var title = ItemFolder.NameOf(item);
        if (!ItemHistory.On(ItemFolder.ReadConfig(folder).Config))
        {
            Refuse($"No history is kept for {Path.GetFileName(folder)}: Options, Keep a history of changes in this list turns it on");
            return;
        }

        Do(async () =>
        {
            var file = Path.Combine(folder, ItemHistory.FileName);
            string text;
            try
            {
                text = await Task.Run(() => File.Exists(file) ? File.ReadAllText(file) : string.Empty);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Fail("The list's history could not be read: " + ex.Message);
                return;
            }

            var entries = ItemHistory.Of(text, title);
            var shown = entries.Count == 0
                ? $"No change of {title} is in the history yet. It holds what changed since the history was turned on for this list."
                : string.Join("\n", entries.Select(ItemHistory.Said));
            ShowNotice(new Notice($"History of {title}, {entries.Count} {(entries.Count == 1 ? "change" : "changes")}", shown, [new OverlayChoice("&Close", () => { }, IsDefault: true, IsCancel: true)]));
        });
    }
}
