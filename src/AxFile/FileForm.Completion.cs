using AxFile.Core;
using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Forms;

namespace AxFile;

/// <summary>
/// axFile's window, the address field and the completion in a path field (AF-3.3, AF-4.13, AF-D12): the address field
/// above the folder list goes to the folder typed on Enter and puts the path back on Escape; in it and in Move to
/// folder's field, Alt with Down and Up complete the folder through
/// AxFile.Core.PathCompletion; Alt with Right goes into a completed folder and Alt with Left back a level.
/// </summary>
public sealed partial class FileForm
{
    // ---- the address field (AF-3.3; the maintainer, 2026-12-20) ----

    /// <summary>
    /// Navigation → Go to folder (F12, and Alt+D): the focus in the address field with its whole path selected, from
    /// anywhere in the window; NVDA reads the field's name and the path as it lands. Already there, the whole path is
    /// selected again and said, so that the key is never silent.
    /// </summary>
    private void GoToFolder()
    {
        _addressForRun = ClickedForToolCaller;
        if (InAddress())
        {
            AddressField.SelectAll();
            Announce(AddressField.Text.Length > 0 ? AddressField.Text : "Empty", true);
            return;
        }

        FocusAddress();
    }

    /// <summary>
    /// Enter in the address field: the folder typed, a file's path selecting the file in its folder, environment
    /// variables and a name or relative path in the folder shown allowed (<see cref="FolderListing.Resolve"/>), shown in
    /// the list with the focus there and the folder said (AF-3.1); "Not found" and the text, the focus staying, when
    /// nothing is there. "This PC" goes to the drives.
    /// </summary>
    private void GoToAddress()
    {
        var typed = AddressField.Text;
        if (string.Equals(typed.Trim(), FolderListing.ThisPC, StringComparison.OrdinalIgnoreCase))
        {
            ShowInList(FolderListing.ThisPC, null, remember: false);
            return;
        }

        if (FolderListing.Resolve(typed, RealFolder) is not { } target)
        {
            Refuse("Not found: " + typed.Trim());
            return;
        }

        // In a run through axKit Tools the place is judged where it opens, whatever the text's spelling (a plain name,
        // a stream, a link made since the question): a place no tool reaches is refused, and the door says why.
        if (ToolDoor.PathCheck(target.File ?? target.Folder) is not null)
        {
            return;
        }

        ShowInList(target.Folder, target.File is { } file ? Path.GetFileName(file) : null, remember: true);
    }

    /// <summary>
    /// Go to folder run through axKit Tools with a path (docs/axKit/mcp.md MC-7.0, MC-7.9; asked first every time, the
    /// path judged before the question): once the run's click has put the focus in the address field, the path is typed
    /// there and gone to as Enter goes (<see cref="GoToAddress"/>, which judges the place again where it opens). The
    /// window base asks this only in the run of a command that takes a path, whose text was judged and asked about as
    /// a path, and here only after Go to folder's own click in that same run (<see cref="_addressForRun"/>, forgotten as
    /// every run starts and ends, <see cref="ClearRunField"/>): so a tool's text given to any other command, Move to
    /// folder's included, is never typed into the field.
    /// </summary>
    protected override Action? FillOwnFieldForRun(string text)
    {
        var ours = _addressForRun;
        _addressForRun = false;
        return ours && InAddress() && !NoticeOpen
            ? () =>
            {
                AddressField.Text = text;
                AddressField.Select(text.Length, 0);
                GoToAddress();
            }
            : null;
    }

    /// <summary>Go to folder's mark of its own click for a run lasts that run alone: forgotten as every run through axKit Tools starts and ends.</summary>
    protected override void ClearRunField() => _addressForRun = false;

    /// <summary>Whether Go to folder was clicked in the run through axKit Tools under way (<see cref="FillOwnFieldForRun"/>); false outside a run.</summary>
    private bool _addressForRun;

    /// <summary>
    /// Escape in the address field (2026-12-20): the folder's own path put back, the completion in hand dropped, the whole
    /// path selected and said, as F12 pressed in the field does; the focus stays, and it does the same every time, also
    /// when nothing was typed. Tab and F6 go to the list (the field's <c>Leave</c> puts the path back there).
    /// </summary>
    private void PutPathBack()
    {
        _completed = null;
        _completions = [];
        _completionReads++;
        ShowAddress();
        AddressField.SelectAll();
        Announce(AddressField.Text.Length > 0 ? AddressField.Text : "Empty", true);
    }

    /// <summary>
    /// Ctrl+Space in the address field (the window base leaves the mode key to a field's own command, AX-8.4a): the place its text names (resolved as Enter resolves it, the folder shown while
    /// nothing was typed) added to the bookmarks or taken out, said as in the list; "Not found: ..." as Enter refuses;
    /// at This PC, or with no folder, the line the list says there. The focus and the text stay.
    /// </summary>
    private void ToggleAddressBookmark()
    {
        var typed = AddressField.Text.Trim();
        if (typed.Length == 0 || string.Equals(typed, FolderListing.ThisPC, StringComparison.OrdinalIgnoreCase))
        {
            if (typed.Length == 0 && RealFolder is { } shown)
            {
                ChangeBookmarks([shown]);
                return;
            }

            Refuse(_folder is null ? "No folder" : "Choose a drive first");
            return;
        }

        if (FolderListing.Resolve(typed, RealFolder) is not { } target)
        {
            Refuse("Not found: " + typed);
            return;
        }

        ChangeBookmarks([target.File ?? target.Folder]);
    }

    // ---- completion in a path field (AF-3.3, AF-4.13, AF-D12) ----

    /// <summary>The completions of the text last completed from, in the list's order.</summary>
    private IReadOnlyList<Completion> _completions = [];

    /// <summary>The completion the field holds; -1 before the first.</summary>
    private int _completionAt = -1;

    /// <summary>The text the last completion put in the field: while the field still holds it, Down and Up move among the same completions; anything typed, and Alt+Left, starts afresh.</summary>
    private string? _completed;

    /// <summary>Counts the folder reads, so that a slow read that comes back after a newer one is dropped.</summary>
    private int _completionReads;

    /// <summary>A notice's path field starts with no completion in hand.</summary>
    private void ResetCompletion()
    {
        _completed = null;
        _completions = [];
    }

    /// <summary>The text of the path field in use: Move to folder's while its notice shows, the address field's otherwise.</summary>
    private string PathText => NoticeOpen ? Overlay.InputText : AddressField.Text;

    /// <summary>The path field in use given <paramref name="text"/>, the caret at its end.</summary>
    private void SetPathText(string text)
    {
        if (NoticeOpen)
        {
            Overlay.SetInputText(text);
            return;
        }

        AddressField.Text = text;
        AddressField.Select(text.Length, 0);
    }

    /// <summary>Whether a path field is in use now: Move to folder's notice, or the address field with the focus.</summary>
    private bool PathFieldInUse(bool inNotice) => inNotice ? NoticeOpen : !NoticeOpen && InAddress();

    /// <summary>
    /// Move to folder's field's keys (AF-4.13), taken in the field before the window's commands, which wait while a
    /// notice shows: Alt+Down and Alt+Up, the next and the previous completion; Alt+Right into a
    /// completed folder; Alt+Left back a level. Down and Up alone, Left, Right, Home and End, with Ctrl or Shift or alone, are the field's
    /// own and never change the text. The address field has the same keys as the window's commands (FileForm.cs).
    /// </summary>
    private bool OnPathKey(Keys key)
    {
        switch (key)
        {
            case AxFileKeys.PathNext:
                Do(() => CompleteAsync(1));
                return true;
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
        if (_completed is { } done && PathText == done)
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
    /// completes from the new text, and a read still on its way is dropped. The folder it now ends in is said by its
    /// name alone; an empty field sounds the edge.
    /// </summary>
    private void BackALevel()
    {
        if (PathCompletion.BackALevel(PathText) is not { } back)
        {
            EventDoor.Raise(EventKind.Edge);
            return;
        }

        _completed = null;
        _completions = [];
        _completionReads++;
        SetPathText(back.Text);
        // The folder arrived at by its name alone (the maintainer's word of 2026-12-19); the whole path is the field's own, on demand.
        // A kind of event for a jump of a level, to tell it from filling in the current folder, is raised here and in
        // CompleteAsync's jumped branch, once his ear has chosen its sound (none is built: the brief of 2026-12-20).
        Announce(back.Said, true);
    }

    /// <summary>
    /// The next or the previous completion in the field, "Documents, folder, 2 of 5"; the folder the text names is read
    /// on a task when the text is new; past either end the edge earcon and then the completion again, as the palette
    /// and axStart do at an end (AX-10.4); the earcon alone when no name starts with the text. A read that comes back
    /// after a newer read began (the newer one answers), or after the focus left the field, is dropped. A read that
    /// comes back after the text changed (a letter typed before the key and handled after it, measured 2026-12-21) is
    /// made again on the text as it is now, until the text read is the field's: the key completes what the field holds,
    /// and is never lost without a word.
    /// </summary>
    private async Task CompleteAsync(int step, bool jumped = false)
    {
        var inNotice = NoticeOpen;
        var typed = PathText;
        if (typed != _completed)
        {
            List<Completion> found;
            while (true)
            {
                var (folder, start) = PathCompletion.Split(typed, _folder);
                var read = ++_completionReads;
                var (hidden, dot) = (_settings.ShowHidden, _settings.ShowDotFiles);
                // Both path fields complete folders alone (2026-12-20).
                found = await Task.Run(() => PathCompletion.Candidates(folder, start, hidden, dot)
                    .Where(candidate => candidate.Text.EndsWith('\\')).ToList());
                if (read != _completionReads || !PathFieldInUse(inNotice))
                {
                    // Nothing is said for a dropped read, so the log says which it was (a word alone, never the path):
                    // a newer read answers the key itself, and a field the user left has nothing to say it in.
                    Log.Info("axFile: a completion's read was dropped (" + (read != _completionReads ? "a newer read began" : "the field was left") + ")");
                    return;
                }

                if (PathText == typed)
                {
                    break;
                }

                // The text changed while its folder was read: read again for the text as it is now (the measure of
                // 2026-12-21: a letter still on its way as the key was handled; the key had completed nothing and said nothing).
                Log.Info("axFile: a completion's read is made again (the text changed)");
                typed = PathText;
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
        SetPathText(completion.Text);
        // AF-3.9: a match that is a bookmark plays the folder list's bell as the completion comes onto it, before its words.
        var bookmark = _settings.IsFavorite(completion.Text);
        if (bookmark)
        {
            EventDoor.Raise(EventKind.LandedOnFavorite);
        }

        // Alt+Right says the entry gone into by its name and kind alone; the rest say it with its place among the matches.
        Announce(jumped ? PathCompletion.SpokenInto(completion, bookmark) : PathCompletion.Spoken(completion, next, _completions.Count, bookmark), true);
    }

    /// <summary>Move to folder's field's first text: the folder shown with a backslash at its end, so that the first Down completes among its own entries and Alt+Left is its parent; empty at This PC.</summary>
    private string PathToComplete() =>
        RealFolder is not { } folder ? string.Empty : folder.EndsWith('\\') ? folder : folder + "\\";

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
