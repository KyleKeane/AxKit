using AxFile.Core;
using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Forms;

namespace AxFile;

/// <summary>axFile's window, the completion in a path field, Go to folder's and Move to folder's (AF-3.3, AF-4.13, AF-D12): Alt with Down and Up, and Down and Up alone, complete the folder through AxFile.Core.PathCompletion; Alt with Right goes into a completed folder and Alt with Left back a level.</summary>
public sealed partial class FileForm
{
    // ---- completion in a path field (AF-3.3, AF-4.13, AF-D12) ----

    /// <summary>The completions of the text last completed from, in the list's order.</summary>
    private IReadOnlyList<Completion> _completions = [];

    /// <summary>The completion the field holds; -1 before the first.</summary>
    private int _completionAt = -1;

    /// <summary>The text the last completion put in the field: while the field still holds it, Down and Up move among the same completions; anything typed, and Alt+Left, starts afresh.</summary>
    private string? _completed;

    /// <summary>Counts the folder reads, so that a slow read that comes back after a newer one is dropped.</summary>
    private int _completionReads;

    /// <summary>Whether the field completes folders alone (Move to folder, AF-4.13) or every entry (Go to folder); set by the notice that opens.</summary>
    private bool _completeFoldersOnly;

    /// <summary>A notice's path field starts with no completion in hand.</summary>
    private void ResetCompletion(bool foldersOnly)
    {
        _completed = null;
        _completions = [];
        _completeFoldersOnly = foldersOnly;
    }

    /// <summary>
    /// The path field's keys (AF-3.3), taken in the field before the window's commands, which wait while a notice shows:
    /// Alt+Down and Alt+Up, and Down and Up alone, the next and the previous completion; Alt+Right into a completed
    /// folder; Alt+Left back a level. Left, Right, Home and End, with Ctrl or Shift or alone, are the field's own and
    /// never change the text.
    /// </summary>
    private bool OnPathKey(Keys key)
    {
        switch (key)
        {
            case AxFileKeys.CompleteNext:
            case AxFileKeys.PathNext:
                Do(() => CompleteAsync(1));
                return true;
            case AxFileKeys.CompletePrevious:
            case AxFileKeys.PathPrevious:
                Do(() => CompleteAsync(-1));
                return true;
            case AxFileKeys.PathInto:
                IntoCompletedFolder();
                return true;
            case AxFileKeys.PathBack:
                BackALevel();
                return true;
        }

        return false;
    }

    /// <summary>
    /// Alt+Right: a completed folder in the field, wherever the caret is, lists its own entries, the first one taken; a
    /// completed file sounds the edge and nothing changes; a text not completed yet takes its first completion, as
    /// Alt+Down, and a folder taken so is not gone into by the same press.
    /// </summary>
    private void IntoCompletedFolder()
    {
        if (_completed is { } done && Overlay.InputText == done)
        {
            if (!done.EndsWith('\\'))
            {
                EventDoor.Raise(EventKind.Edge);
                return;
            }

            // The folder's own entries next: the text is now what the completion starts from. This is a jump into
            // a folder, said by the name of the entry arrived at, never by a path or its place among the matches.
            _completed = null;
            Do(() => CompleteAsync(1, jumped: true));
            return;
        }

        Do(() => CompleteAsync(1));
    }

    /// <summary>
    /// Alt+Left: the text one level back (<see cref="PathCompletion.BackALevel"/>), cut in the text alone, so nothing
    /// is read and nothing waits; the caret at its end, the completion in hand forgotten, so that the next Alt+Down
    /// completes from the new text, and a read still on its way is dropped. The folder it now ends in is said; an empty
    /// field sounds the edge.
    /// </summary>
    private void BackALevel()
    {
        if (PathCompletion.BackALevel(Overlay.InputText) is not { } back)
        {
            EventDoor.Raise(EventKind.Edge);
            return;
        }

        _completed = null;
        _completions = [];
        _completionReads++;
        Overlay.SetInputText(back.Text);
        // The folder arrived at by its name alone (the maintainer's word of 2026-12-19); the whole path is the field's own, on demand.
        // A kind of event for a jump of a level, to tell it from filling in the current folder, is raised here and in
        // CompleteAsync's jumped branch, once his ear has chosen its sound (none is built).
        Announce(back.Said, true);
    }

    /// <summary>
    /// The next or the previous completion in the field, "Documents, folder, 2 of 5"; the folder the text names is read
    /// on a task when the text is new; past either end the edge earcon and then the completion again, as the palette
    /// and axStart do at an end (AX-10.4); the earcon alone when no name starts with the text.
    /// </summary>
    private async Task CompleteAsync(int step, bool jumped = false)
    {
        var typed = Overlay.InputText;
        if (typed != _completed)
        {
            var (folder, start) = PathCompletion.Split(typed, _folder);
            var read = ++_completionReads;
            var (hidden, dot) = (_settings.ShowHidden, _settings.ShowDotFiles);
            var foldersOnly = _completeFoldersOnly;
            var found = await Task.Run(() => PathCompletion.Candidates(folder, start, hidden, dot)
                .Where(candidate => !foldersOnly || candidate.Text.EndsWith('\\')).ToList());
            if (read != _completionReads || !NoticeOpen || Overlay.InputText != typed)
            {
                return;
            }

            _completions = found;
            _completionAt = step > 0 ? -1 : found.Count;
        }

        var next = _completionAt + step;
        if (next < 0 || next >= _completions.Count)
        {
            EventDoor.Raise(EventKind.Edge);
            if (_completionAt >= 0 && _completionAt < _completions.Count)
            {
                var here = _completions[_completionAt];
                Announce(PathCompletion.Spoken(here, _completionAt, _completions.Count, _settings.IsFavorite(here.Text)), true);
            }

            return;
        }

        _completionAt = next;
        var completion = _completions[next];
        _completed = completion.Text;
        Overlay.SetInputText(completion.Text);
        // AF-3.9: a match that is a favorite plays the folder list's bell as the completion comes onto it, before its words.
        var favorite = _settings.IsFavorite(completion.Text);
        if (favorite)
        {
            EventDoor.Raise(EventKind.LandedOnFavorite);
        }

        // Alt+Right says the entry gone into by its name and kind alone; the rest say it with its place among the matches.
        Announce(jumped ? PathCompletion.SpokenInto(completion, favorite) : PathCompletion.Spoken(completion, next, _completions.Count, favorite), true);
    }

    /// <summary>A path field's first text, Go to folder's and Move to folder's: the folder shown with a backslash at its end, so that the first Down completes among its own entries and Alt+Left is its parent; empty at This PC.</summary>
    private string PathToComplete() =>
        RealFolder is not { } folder ? string.Empty : folder.EndsWith('\\') ? folder : folder + "\\";

    /// <summary>Folder → Go to folder… (F12): a typed path, environment variables allowed, a file's path selecting the file, with completion on Alt and the arrows (AF-3.3).</summary>
    private void GoToFolder()
    {
        ResetCompletion(foldersOnly: false);
        ShowNotice(new Notice("Go to folder", "A folder's path, or a file's to select it in its folder. %USERPROFILE%\\Downloads and the other variables work. Alt with Down and Up completes the path from what is typed, Alt with Right goes into a completed folder and Alt with Left goes back a level; Down and Up alone complete too.",
        [
            new OverlayChoice("&Go", () =>
            {
                var typed = Overlay.InputText;
                if (FolderListing.Resolve(typed, RealFolder) is not { } target)
                {
                    Announce("Not found: " + typed.Trim(), true);
                    return;
                }

                // In a run through axKit Tools the place is judged where it opens, whatever the text's spelling (a
                // plain name, a stream, a link made since the question): a place no tool reaches is refused, and the
                // door says why.
                if (ToolDoor.PathCheck(target.File ?? target.Folder) is not null)
                {
                    return;
                }

                Do(() => ShowFolderAsync(target.Folder, target.File is { } file ? Path.GetFileName(file) : null, remember: true, landed: true));
            }, IsDefault: true),
            new OverlayChoice("&Cancel", IsCancel: true),
        ])
        {
            Input = new OverlayInput("Path:", "Path", PathToComplete(), "Type a path", KeyHook: OnPathKey),
        }.ByUser());
    }

    /// <summary>Folder → Refresh (F5): the folder read again, the selection kept by name (AF-3.4).</summary>
    private async Task RefreshAsync(bool announce)
    {
        if (_folder is null)
        {
            Refuse("No folder");
            return;
        }

        if (await ShowFolderAsync(_folder, CurrentEntry()?.Name, remember: false) && announce)
        {
            Announce("Refreshed", true);
        }
    }

    /// <summary>Coming back to the window (AF-3.4): the folder read again, silently, when its write time moved; nothing otherwise.</summary>
    private async Task RefreshIfChangedAsync()
    {
        if (_folder is { } folder && !NoticeOpen && Stamp(folder) != _folderStamp)
        {
            await ShowFolderAsync(folder, CurrentEntry()?.Name, remember: false);
        }
    }
}
