using AxKit.Core;
using AxKit.Forms;
using AxTask.Core;
using static AxKit.Forms.User32;

namespace AxTask;

/// <summary>
/// What Add a task from anywhere (SPEC.md TK-10) found before its window was made: the window the front goes back to as
/// it ends (0 for none), the top folder's lists by their full paths, or what the read of them threw
/// (<see cref="TaskForm.ReadForQuickAdd"/>).
/// </summary>
public sealed record QuickTaskRead(nint Back)
{
    /// <summary>The top folder's lists, by their full paths, in the order of the top level; empty when the read failed or there are none.</summary>
    public IReadOnlyList<string> Lists { get; init; } = [];

    /// <summary>The Title the form starts with: the selection of the program in front, made one line by <see cref="QuickTask.TitleFrom"/>; empty for none.</summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>What the read of the top folder threw; null when it was read.</summary>
    public Exception? ReadFailure { get; init; }
}

/// <summary>
/// Add a task from anywhere (SPEC.md TK-10; the maintainer, 2026-12-20: "it opens a simple window with title and list
/// selector and then if i hit one key it just saves and if i hit another it opens a second form with the fields for
/// that list ... it should save the item as soon as the first one is passed either way so esc on the second screen just
/// closes the details but the item remains from the first form"). axStart's Ctrl+Shift+Period starts axTask with
/// <see cref="Dispatch.TaskQuickAdd"/>, and this window, the one of that start, comes up in the first form alone, the
/// item window's form (<c>AxKit.Forms/ItemForm.Form.cs</c>) over <see cref="QuickTask.Document"/>: Save and close, or
/// Save and fill details, which opens in its place the saved item's own form, the one Enter on it opens. The item is
/// written as Ctrl+N writes one (<see cref="NewItemParts"/>, <see cref="Commit"/>: the same file, undo and history). The
/// end of the forms gives the front back to the program the key was pressed in and closes the window, as axTemplate's
/// New template from the text does (its SPEC TP-4.11).
/// </summary>
public sealed partial class TaskForm
{
    /// <summary>Add a task from anywhere: what was read before the window was made; null for axTask's own start, whose window never becomes one.</summary>
    private readonly QuickTaskRead? _quick;

    /// <summary>Whether the first form (or what stands in its place) has been opened: its end is the window's.</summary>
    private bool _quickOpened;

    /// <summary>What the first form's save said ("Added to Home"), said again when the second form is left with Escape; null until a task is added.</summary>
    private string? _quickSaid;

    /// <summary>The second form is open, the saved item's own.</summary>
    private bool _inDetails;

    /// <summary>The second form saved its fields, which said its own words.</summary>
    private bool _detailsSaved;

    /// <summary>
    /// TK-10.1: the top folder's lists read before the window is made, so that it comes up in the form and nothing of
    /// a level is shown or read first; what the read throws is kept, and the window shows it in the form's place.
    /// </summary>
    public static QuickTaskRead ReadForQuickAdd(string top, nint back, string? selection = null)
    {
        try
        {
            var lists = ItemFolder.ReadTop(top).Lists;
            Log.Info($"Add a task: {lists.Count} lists read");
            return new QuickTaskRead(back) { Lists = lists, Title = QuickTask.TitleFrom(selection) };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            // Everything a read of a folder throws: the kind alone in the log, since the message names the folder.
            Log.Error("Add a task: the lists could not be read, " + ex.GetType().Name);
            return new QuickTaskRead(back) { ReadFailure = ex };
        }
    }

    /// <summary>
    /// TK-10.1: a window made for Add a task opens in its form before it is first shown, the focus waiting in the Title,
    /// so that NVDA reads the window's title, the Title's box and the form's title, never a list. The lists unread, or
    /// none, show that in the form's place.
    /// </summary>
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (_quick is not { } quick || _quickOpened)
        {
            return;
        }

        _quickOpened = true;
        if (quick.ReadFailure is { } failure)
        {
            Fail(QuickTask.ReadFailed(failure.Message));
            return;
        }

        if (quick.Lists.Count == 0)
        {
            ShowNotice(Notice.Plain(QuickTask.FormTitle, QuickTask.NoLists(BundleKeys.Text(ItemKeys.NewList))));
            return;
        }

        var names = quick.Lists.Select(list => Path.GetFileName(list)).ToList();
        var document = QuickTask.Document(names, _settings.QuickAddList, quick.Title);
        var details = Keys.Alt | Keys.D;
        OpenItemForm(new ItemFormSource("the new task", document, (form, _) => SaveQuickTask(quick, form, details: false))
        {
            Title = QuickTask.FormTitle,
            Button = "&Save and close",
            Also = ("Save and fill &details", (form, _) => SaveQuickTask(quick, form, details: true)),
            Refuse = form => QuickTaskRefused(quick, form),
            // TK-10.2: a title taken from the selection is the task as it stands, and Enter at once adds it; an empty
            // title is refused before (QuickTaskRefused).
            SavesUnchanged = true,
            Text = $"Type the task's title, then Tab to its list and its dates. Enter or {BundleKeys.Text(BundleKeys.MainAction)} saves it in the list and goes back to where you were; Save and fill details, {BundleKeys.Text(details)}, saves it and opens its form with every field of its list. Escape goes back and adds nothing.",
        }, ItemDocument.TitleField, selectContents: quick.Title.Length > 0);
        Log.Info("Add a task: the form opened");
    }

    /// <summary>The folder of the list the form names, by its name among the lists read.</summary>
    private static string? ListFolder(QuickTaskRead quick, ItemDocument form)
    {
        var name = QuickTask.ListOf(form);
        return quick.Lists.FirstOrDefault(list => Path.GetFileName(list).Equals(name, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// TK-10.2: why the form cannot be passed, with the field to go back to, asked before either button acts: no title;
    /// a list gone, of the earlier format, or whose configuration does not read (the words the window says of it); a
    /// date for a field the list does not have, or one its field does not take. Null when the task can be added.
    /// </summary>
    private (string Field, string Said)? QuickTaskRefused(QuickTaskRead quick, ItemDocument form)
    {
        if (form.Title.Trim().Length == 0)
        {
            return (ItemDocument.TitleField, QuickTask.NoTitle);
        }

        var name = QuickTask.ListOf(form);
        if (ListFolder(quick, form) is not { } folder || !Directory.Exists(folder))
        {
            return (QuickTask.ListField, $"{name} is not there any more: choose another list");
        }

        if (ItemFolder.IsEarlier(folder))
        {
            return (QuickTask.ListField, $"{name} is in axTask's earlier format: open it in axTask, which converts it, or choose another list");
        }

        if (ConfigurationProblem(folder) is { } problem)
        {
            return (QuickTask.ListField, problem);
        }

        var config = ItemFolder.ReadConfig(folder).Config ?? ItemFolder.StarterConfig(folder);
        return QuickTask.Item(form, name, config, DateTime.Now) is { Refused: { } refused } made ? (made.Field, refused) : null;
    }

    /// <summary>
    /// TK-10.3: the task written into the list chosen as Ctrl+N writes one, one step, "Added to Home" said; the list kept
    /// for the next time (<see cref="TaskSettings.QuickAddList"/>). With <paramref name="details"/>, the saved item's
    /// own form opens in the first's place.
    /// </summary>
    private void SaveQuickTask(QuickTaskRead quick, ItemDocument form, bool details)
    {
        if (ListFolder(quick, form) is not { } folder || ConfigurationForChange(folder) is not { } list)
        {
            return;
        }

        var name = Path.GetFileName(folder);
        var (item, _, refused) = QuickTask.Item(form, name, list.Config, DateTime.Now);
        if (item is null)
        {
            Refuse(refused ?? QuickTask.NoTitle);
            return;
        }

        KeepRecent<TaskSettings>(settings => settings.QuickAddList = name);
        var path = ItemFiles.FreePath(folder, ItemFiles.FileStem(item.Title), ".json");
        var said = QuickTask.Said(name);
        if (!Commit(new Step(NewItemParts(folder, list, path, item), said), path))
        {
            return;
        }

        // Only a task that was written counts as added (the reader's finding of 2026-12-20).
        _quickSaid = said;
        if (!details)
        {
            return;
        }

        // TK-10.3: the item as its list reads it, and the form Enter on it opens in axTask.
        if (ItemFolder.ReadItem(path) is { } saved && FormOf(new ItemRow(false, saved.Path, ItemFolder.NameOf(saved), ItemFolder.NameOf(saved), saved)) is { } source)
        {
            _inDetails = true;
            OpenItemForm(source with
            {
                Save = (changed, said) =>
                {
                    _detailsSaved = true;
                    source.Save(changed, said);
                },
            }, null);
        }
    }

    /// <summary>
    /// TK-10.3: the end of the forms, by either button, Escape or an error: what the second form left with Escape says
    /// again ("Added to Home"), then the front given back at once, while this window still has it, which allows it, and
    /// before the window base gives the focus to the list under the form, and the window closes. False for axTask's own
    /// window, and before the form has opened.
    /// </summary>
    private bool QuickAddEnded()
    {
        if (_quick is not { } quick || !_quickOpened)
        {
            return false;
        }

        if (_inDetails && !_detailsSaved && _quickSaid is { } said)
        {
            Announce(said, true);
        }

        Log.Info("Add a task: ended");
        if (_quickSaid is not null)
        {
            // A task was added, and its words ("Added to Home", or the second form's "Saved") were raised as the form
            // closed. NVDA drops them when the front goes to another program at once (measured 2026-12-24: the two
            // NVDA scripts of Add a task failed four plays of four with the front given back at once, and passed with
            // it given back after the said time). So the window keeps the front for the said time, then gives it back
            // and closes; it still has the front then, which is what lets it give it.
            After(QuickTask.SaidMs, () =>
            {
                if (quick.Back != 0)
                {
                    SetForegroundWindow(quick.Back);
                }

                Close();
            });
        }
        else
        {
            if (quick.Back != 0)
            {
                SetForegroundWindow(quick.Back);
            }

            BeginInvoke(Close);
        }

        return true;
    }
}
