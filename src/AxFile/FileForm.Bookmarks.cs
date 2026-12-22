using AxFile.Core;
using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Forms;

namespace AxFile;

/// <summary>
/// The bookmarks (SPEC.md AF-9.1, AF-3.9; favorites until 2026-12-20, the maintainer's "you can rename favorites to
/// bookmarks"): the folders and files the user pinned with Ctrl+Space on the entry in focus or the selected entries,
/// the settings' <c>favorites</c>. Ctrl+B opens them on demand, a notice with a field and under it every bookmark by
/// name (his answer of 2026-12-20, "By name"): typing filters the list as the command palette's field does (the
/// window's list of matches, <c>AxKitForm.Matches.cs</c>), Down and Up move in it from the field, Enter goes to the
/// bookmark and closes, Escape closes; Delete and Ctrl+Space take the one in hand out, F8 says its path. Navigation →
/// Bookmarks ▸ holds the same places by name, "Bookmarks..." first. A bookmark's row in the folder list says
/// "bookmark" after its name (<see cref="ReadLevel"/>).
/// </summary>
public sealed partial class FileForm
{
    /// <summary>What Ctrl+B says with no bookmark yet (AF-9.1): that there is none and how to make one, the key from its table.</summary>
    private static string NoBookmarksText => $"No bookmarks yet: {BundleKeys.Text(AxFileKeys.Bookmark)} on an entry makes it a bookmark";

    /// <summary>The list's one line, and what is said, when no bookmark's name holds the words typed.</summary>
    private const string NoBookmarkMatches = "No bookmark matches";

    /// <summary>
    /// The window became the active one (AF-3.9; the maintainer's round of 2026-12-21: "bookmark sound should play if
    /// possible when the window gets the focus and focus is on a bookmarked item in address bar or item list"): the
    /// bookmark's bell, the kind an arrow onto a bookmark raises, when the focus comes back to the folder list on a
    /// bookmark's row, or to the address field whose text is a bookmark's path as it stands (the folder shown, or a path
    /// typed whole; compared as the bookmarks are, never read from the disk). Nothing while a notice has the focus,
    /// and nothing before the first folder is shown: the window's first activation comes as it shows, before the read,
    /// whose landing rings by itself (<see cref="ShowFolderAsync"/>). The focus is the window's active control, which
    /// Windows gives back as the window is activated.
    /// </summary>
    private void RingOnBookmarkInHand()
    {
        if (NoticeOpen || _folder is null)
        {
            return;
        }

        var inHand = ActiveControl;
        while (inHand is ContainerControl { ActiveControl: { } inner })
        {
            inHand = inner;
        }

        var place = ReferenceEquals(inHand, _list) ? CurrentEntry()?.Path
            : ReferenceEquals(inHand, AddressField) ? AddressField.Text.Trim()
            : null;
        if (place is { Length: > 0 } && _settings.IsFavorite(place))
        {
            EventDoor.Raise(EventKind.LandedOnFavorite);
        }
    }

    /// <summary>The bookmarks the list under Ctrl+B's field shows now, by name, filtered by what is typed: an index into the list is an index into them.</summary>
    private IReadOnlyList<string> _bookmarksShown = [];

    /// <summary>
    /// Ctrl+B, and Navigation → Bookmarks ▸ → Bookmarks... (AF-9.1): the notice of the bookmarks, by the user. With no
    /// bookmark it is refused in one line that says how to make one, and nothing opens.
    /// </summary>
    private void ShowBookmarks()
    {
        if (NoticeOpen)
        {
            return;
        }

        if (_settings.Favorites.Count == 0)
        {
            Refuse(NoBookmarksText);
            return;
        }

        _bookmarksShown = [];
        var list = new MatchList(FillBookmarks, () => _bookmarksShown.Count, index => FileSettings.BookmarkLine(_bookmarksShown[index]), () => NoBookmarkMatches, OnBookmarkKey);
        ShowNotice(new Notice("Bookmarks", string.Empty,
        [
            new OverlayChoice("&Go", GoToBookmark, IsDefault: true, StaysOpen: true),
            new OverlayChoice("&Close", IsCancel: true),
        ])
        {
            Input = MatchesInput(list, "&Bookmarks:", "Type to filter the bookmarks", "Bookmarks"),
        }.ByUser());
        FillMatches();
    }

    /// <summary>The bookmarks whose names hold what is typed now, by name (<see cref="FileSettings.BookmarksByName"/>), as the list's lines and its name, "Bookmarks, 3".</summary>
    private (IReadOnlyList<string> Lines, string Name) FillBookmarks()
    {
        _bookmarksShown = FileSettings.BookmarksByName(_settings.Favorites, Overlay.InputText);
        IReadOnlyList<string> lines = _bookmarksShown.Count > 0 ? [.. _bookmarksShown.Select(FileSettings.BookmarkLine)] : [NoBookmarkMatches];
        return (lines, $"Bookmarks, {_bookmarksShown.Count}");
    }

    /// <summary>The bookmark the list under the field rests on; null where nothing matches.</summary>
    private string? BookmarkInHand()
    {
        var index = Overlay.MatchIndex;
        return index >= 0 && index < _bookmarksShown.Count ? _bookmarksShown[index] : null;
    }

    /// <summary>The field's keys after the list's moves: Delete and Ctrl+Space take the bookmark in hand out, F8 says its path.</summary>
    private bool OnBookmarkKey(Keys key)
    {
        switch (key)
        {
            case AxFileKeys.Delete:
            case AxFileKeys.Bookmark:
                RemoveBookmarkInHand();
                return true;
            case AxFileKeys.Information:
                SayBookmarkInHand();
                return true;
        }

        return false;
    }

    /// <summary>
    /// Enter in the bookmarks: the notice closes, the focus goes back where it was, and the bookmark is shown in the
    /// folder list, the focus there (<see cref="ShowBookmark"/>). Where nothing matches, that is said and the notice stays.
    /// </summary>
    private void GoToBookmark()
    {
        if (BookmarkInHand() is not { } bookmark)
        {
            Refuse(NoBookmarkMatches);
            return;
        }

        CloseNotice(() => ShowBookmark(bookmark, fromList: true));
    }

    /// <summary>F8 in the bookmarks: the full path of the bookmark in hand; where nothing matches, that.</summary>
    private void SayBookmarkInHand()
    {
        if (BookmarkInHand() is not { } bookmark)
        {
            Refuse(NoBookmarkMatches);
            return;
        }

        Announce(bookmark, true);
    }

    /// <summary>
    /// Delete and Ctrl+Space in the bookmarks: the bookmark in hand taken out, "Removed from Bookmarks", the list
    /// staying open on the line that took its place; the folder or file itself is not touched, and its row in the
    /// folder list loses its word. The last one taken out leaves the list's one line, "No bookmark matches".
    /// </summary>
    private void RemoveBookmarkInHand()
    {
        if (BookmarkInHand() is not { } bookmark)
        {
            Refuse(NoBookmarkMatches);
            return;
        }

        var at = Overlay.MatchIndex;
        if (!KeepBookmarks([.. _settings.Favorites.Where(path => !string.Equals(path, bookmark, StringComparison.OrdinalIgnoreCase))]))
        {
            return;
        }

        Refill();
        FillMatches(Math.Min(at, Math.Max(0, _bookmarksShown.Count - 1)));
        EventDoor.Raise(EventKind.FavoriteRemoved);
        Announce(EventKind.FavoriteRemoved, FileSettings.BookmarksSaid(added: false, 1), true);
    }

    /// <summary>
    /// A bookmark shown (AF-9.1, AF-3.9): whether it is a file is asked on a task, never on the window's thread (a
    /// bookmark on the network may wait for it); a file is shown in its folder, selected, the focus in the folder list
    /// (<see cref="ShowInList"/>, as Recent operations goes); a folder from Ctrl+B's list through
    /// <see cref="ShowInList"/>, from the submenu as any folder chosen there. Nothing is opened or started: a bookmark is a place.
    /// </summary>
    private void ShowBookmark(string bookmark, bool fromList)
    {
        // In a run through axKit Tools the bookmark is judged before the disk is asked about it (docs/axKit/mcp.md
        // MC-7.0): a place no tool reaches, a network path among them, is never looked at; the door says why.
        if (ToolDoor.PathCheck(bookmark) is not null)
        {
            return;
        }

        Do(async () =>
        {
            var isFile = await Task.Run(() => File.Exists(bookmark));
            var (folder, select) = FileSettings.FavoritePlace(bookmark, isFile);
            if (select is not null || fromList)
            {
                ShowInList(folder, select, remember: true);
            }
            else
            {
                await ShowFolderAsync(folder, null, remember: true);
            }
        });
    }

    // ---- Navigation → Bookmarks ▸ and Ctrl+Space (AF-3.9) ----

    /// <summary>
    /// Navigation → Bookmarks ▸: "Bookmarks..." (Ctrl+B) first, then the pinned folders and files that still exist,
    /// by name as Ctrl+B lists them, "1. name (path)", or "No bookmarks yet". A bookmark on a local drive counts when it
    /// is a folder or a file there; one on a share is listed without a look, as every recent list does
    /// (<see cref="RecentMenu.Fill"/>). The command that adds and removes is in the entry's Context.
    /// </summary>
    private void FillBookmarksMenu()
    {
        RecentMenu.Fill(_bookmarksItem, FileSettings.BookmarksByName(_settings.Favorites, string.Empty), path => Directory.Exists(path) || File.Exists(path), PathName.Of, "&No bookmarks yet", CommandMark.Open, target => ShowBookmark(target, fromList: false));
        if (_bookmarksListItem is { } listItem)
        {
            _bookmarksItem.DropDownItems.Insert(0, listItem);
            _bookmarksItem.DropDownItems.Insert(1, new ToolStripSeparator());
        }
    }

    /// <summary>
    /// The entry's Context, Add to or remove from Bookmarks, and Ctrl+Space in the folder list (AF-3.9; bundle AX-8.16,
    /// the maintainer's word of 2026-12-19): the selected entries while any are selected, else the entry in focus (on a
    /// line that is no entry that line is said, as every command on an entry does). The entries that are no bookmark
    /// yet are added, in the order shown, "Added 3 to Bookmarks"; when all are bookmarks already, all are taken out,
    /// "Removed 3 from Bookmarks". The selection stays.
    /// </summary>
    private void ToggleBookmark()
    {
        if (Selection.Count > 0)
        {
            if (SelectedEntries() is { Count: > 0 } entries)
            {
                ChangeBookmarks([.. entries.Select(entry => entry.Path)]);
            }
        }
        else if (TryEntry(out var entry))
        {
            ChangeBookmarks([entry.Path]);
        }
    }

    /// <summary>
    /// The bookmarks changed by Ctrl+Space on <paramref name="paths"/> (<see cref="FileSettings.ToggleMany"/>), one change of
    /// the settings for them all: the rows' words rewritten at once and what changed said. A change the settings door
    /// refused leaves everything as it was and says nothing of its own.
    /// </summary>
    private void ChangeBookmarks(IReadOnlyList<string> paths)
    {
        var change = FileSettings.ToggleMany(_settings.Favorites, paths);
        if (!KeepBookmarks(change.Favorites))
        {
            return;
        }

        // The folder list's rows rewritten in place where their word changed, the item window's refill, as a mark's
        // flip rewrites an item: the selection stays and nothing is said by it.
        Refill();
        // The sound of what happened, then its words: two bells up for added, the same down for taken out (AF-3.9).
        if (change.Added)
        {
            EventDoor.Raise(EventKind.FavoriteAdded);
        }
        else
        {
            EventDoor.Raise(EventKind.FavoriteRemoved);
        }

        Announce(change.Added ? EventKind.FavoriteAdded : EventKind.FavoriteRemoved, FileSettings.BookmarksSaid(change.Added, change.Count), true);
    }

    /// <summary>
    /// The bookmarks set whole, in the window and the settings file alike, from a list made beside the window's own (a
    /// list both windows changed is this window's whole); false when the settings door refused it (a run through axKit
    /// Tools), and nothing changed then. Written under the member's former name, "favorites", in the order added.
    /// </summary>
    private bool KeepBookmarks(List<string> bookmarks) => SettingsChanged<FileSettings>(settings => settings.Favorites = [.. bookmarks]);
}
