using AxFile.Core;
using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Forms;

namespace AxFile;

/// <summary>
/// The Favorites list (SPEC.md AF-9.1, AF-3.9): the window's second pane, on the left of the folder list, with the folders and
/// files the user pinned (Ctrl+Space on the entry in focus or the selected entries, the settings' <c>favorites</c>), one line each, its
/// name alone, "Music", "notes.txt" (F8 says the full path), in the order added; "No favorites yet" until the first. Tab,
/// Shift+Tab, Ctrl+Tab, Ctrl+Shift+Tab and F6 move between the folder list and it (the item window's pane keys),
/// Escape in it goes back; Enter on a line shows that folder in the folder list, or a file in its folder, selected;
/// Delete takes it out of the favorites. Navigation → Favorites ▸ lists the same places as a submenu. A favorite's
/// row in the folder list says "favorite" after its name (<see cref="ReadLevel"/>).
/// </summary>
public sealed partial class FileForm
{
    /// <summary>The one line of the Favorites list before the first favorite (AF-9.1), so that the list is never empty (AX-9.5).</summary>
    private const string NoFavoritesText = "No favorites yet";

    /// <summary>The Favorites list: the item window's second pane (<see cref="ItemForm.SecondPane.Log"/>, a list the app fills itself), on the left of the folder list with three tenths of the window's width (AF-9.1).</summary>
    private AxKitList _pane => DetailPane;

    private void SetUpFavorites()
    {
        _pane.AccessibleName = "Favorites";
        _pane.DoubleClick += (_, _) => OpenFavorite();
    }

    /// <summary>
    /// The list's lines made again from the settings' favorites, after they changed: one line a favorite, "No favorites
    /// yet" while there is none. <paramref name="select"/>, a favorite just added, is selected, so that Tab lands on
    /// it; otherwise the line the user was on stays, or the one that took its place. Nothing is said: what changed
    /// the favorites says so itself.
    /// </summary>
    private void FillFavoritesPane(string? select = null)
    {
        var favorites = _settings.Favorites;
        IReadOnlyList<string> lines = favorites.Count == 0 ? [NoFavoritesText] : [.. favorites.Select(FileSettings.FavoriteLine)];
        var keep = _pane.SelectedIndex;
        _pane.SetLines(lines);
        var chosen = select is null ? -1 : favorites.FindIndex(folder => string.Equals(folder, select, StringComparison.OrdinalIgnoreCase));
        var index = chosen >= 0 ? chosen : Math.Clamp(keep, 0, lines.Count - 1);
        if (_pane.SelectedIndex != index)
        {
            _pane.SelectedIndex = index;
        }
    }

    /// <summary>Navigation → The Favorites list: the focus in it (AF-9.1).</summary>
    private void ShowFavorites() => _pane.Focus();

    /// <summary>The favorite under the selection; null on "No favorites yet".</summary>
    private string? SelectedFavorite()
    {
        var index = _pane.SelectedIndex;
        return index >= 0 && index < _settings.Favorites.Count ? _settings.Favorites[index] : null;
    }

    /// <summary>
    /// Enter in the Favorites list: a folder in the folder list, its first entry selected, or a file in its folder,
    /// selected; the focus there and the folder said (AF-3.1); the folder joins the recent folders, as a favorite chosen
    /// from the submenu does. A favorite that is gone gives the "Folder not found" notice and its nearest parent
    /// (AF-3.5). On "No favorites yet", that line again.
    /// </summary>
    private void OpenFavorite()
    {
        if (SelectedFavorite() is not { } favorite)
        {
            Announce(NoFavoritesText, true);
            return;
        }

        ShowFavorite(favorite, fromList: true);
    }

    /// <summary>
    /// A favorite shown (AF-9.1, AF-3.9): whether it is a file is asked on a task, never on the window's thread (a
    /// favorite on the network may wait for it); a file is shown in its folder, selected, the focus in the folder list
    /// (<see cref="ShowInList"/>, as Recent operations goes); a folder as before: from the Favorites list through
    /// <see cref="ShowInList"/>, from the submenu as any folder chosen there. Nothing is opened or started: a favorite is a place.
    /// </summary>
    private void ShowFavorite(string favorite, bool fromList)
    {
        // In a run through axKit Tools the favorite is judged before the disk is asked about it (docs/axKit/mcp.md
        // MC-7.0): a place no tool reaches, a network path among them, is never looked at; the door says why.
        if (ToolDoor.PathCheck(favorite) is not null)
        {
            return;
        }

        Do(async () =>
        {
            var isFile = await Task.Run(() => File.Exists(favorite));
            var (folder, select) = FileSettings.FavoritePlace(favorite, isFile);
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

    /// <summary>F8 in the Favorites list: the favorite's full path and its place, "C:\Music, 2 of 3"; on "No favorites yet", that line again.</summary>
    private void SayFavorite()
    {
        if (SelectedFavorite() is not { } folder)
        {
            Announce(NoFavoritesText, true);
            return;
        }

        Announce($"{folder}, {_pane.SelectedIndex + 1} of {_settings.Favorites.Count}", true);
    }

    /// <summary>Delete in the Favorites list, and Ctrl+Space there: the favorite taken out, "Removed from Favorites"; the folder or file itself is not touched, and its row in the folder list loses its word. On "No favorites yet", that line again.</summary>
    private void RemoveSelectedFavorite()
    {
        if (SelectedFavorite() is not { } folder)
        {
            Announce(NoFavoritesText, true);
            return;
        }

        if (!KeepFavorites([.. _settings.Favorites.Where(favorite => !string.Equals(favorite, folder, StringComparison.OrdinalIgnoreCase))]))
        {
            return;
        }

        FavoritesChanged(select: null);
        EventDoor.Raise(EventKind.FavoriteRemoved);
        Announce(EventKind.FavoriteRemoved, "Removed from Favorites", true);
    }

    /// <summary>
    /// After the favorites changed (AF-3.9): the Favorites list made again (<paramref name="select"/>, a favorite just
    /// added, selected there), and the folder list's rows rewritten in place where their word changed, the item
    /// window's refill, as a mark's flip rewrites an item: the selection stays and nothing is said.
    /// </summary>
    private void FavoritesChanged(string? select)
    {
        FillFavoritesPane(select);
        Refill();
    }

    // ---- the moves of every list (bundle AX-8.18; AF-9.1): the Favorites list's order is the user's own ----

    /// <summary>The favorites' order is the user's; the folder list keeps the order it is sorted by (the item window's words).</summary>
    protected override string? OrderRefused(AxKitList list) =>
        list != _pane ? base.OrderRefused(list) : _settings.Favorites.Count == 0 ? NoFavoritesText : null;

    /// <summary>The favorites in the new order, saved at once, the moved one selected and the words said; Navigation, Favorites follows the same order.</summary>
    protected override void WriteOrder(AxKitList list, ListMoved moved)
    {
        if (list != _pane)
        {
            base.WriteOrder(list, moved);
            return;
        }

        var before = _settings.Favorites.ToList();
        var lineOf = (string key) => int.Parse(key, System.Globalization.CultureInfo.InvariantCulture);
        if (!KeepFavorites([.. moved.Keys.Select(key => before[lineOf(key)])]))
        {
            return;
        }

        FillFavoritesPane(before[lineOf(moved.Moved[0])]);
        Announce(moved.Said, true);
    }

    // ---- Navigation → Favorites ▸ and Ctrl+Space (AF-3.9) ----

    /// <summary>
    /// Navigation → Favorites ▸: the pinned folders and files that still exist as "1. name (path)", or "No favorites
    /// yet". A favorite on a local drive counts when it is a folder or a file there; one on a share is listed without a
    /// look, as every recent list does (<see cref="RecentMenu.Fill"/>). The command that adds and removes is in the
    /// entry's Context (the maintainer's ask of 2026-12-19).
    /// </summary>
    private void FillFavorites() =>
        RecentMenu.Fill(_favoritesItem, _settings.Favorites, path => Directory.Exists(path) || File.Exists(path), PathName.Of, "&No favorites yet", CommandMark.Open, target => ShowFavorite(target, fromList: false));

    /// <summary>
    /// Ctrl+Space (AF-3.9, the maintainer's asks of 2026-12-18 and 2026-12-19): in the Favorites list, its line taken out as
    /// Delete takes it; in the folder list, <see cref="ToggleFavoriteOfTargets"/>.
    /// </summary>
    private void ToggleFavorite()
    {
        if (_pane.Focused)
        {
            RemoveSelectedFavorite();
        }
        else
        {
            ToggleFavoriteOfTargets();
        }
    }

    /// <summary>
    /// The entry's Context, Add to or remove from Favorites, and Ctrl+Space in the folder list (AF-3.9; bundle AX-8.16, the
    /// maintainer's word of 2026-12-19): the selected entries while any are selected
    /// (<see cref="ToggleSelectedFavorites"/>), else the entry in focus (<see cref="ToggleFavoriteOfEntry"/>).
    /// </summary>
    private void ToggleFavoriteOfTargets()
    {
        if (Selection.Count > 0)
        {
            ToggleSelectedFavorites();
        }
        else
        {
            ToggleFavoriteOfEntry();
        }
    }

    /// <summary>
    /// Ctrl+Space and the entry's Context with nothing selected (AF-3.9, the maintainer's ask of
    /// 2026-12-18): the entry the selection is on (a folder, a file, a drive at This PC) added, "Added to Favorites", and
    /// selected in the Favorites list, or taken out when it is one, "Removed from Favorites"; its row says the word, or
    /// loses it, at once. The marks play no part. On a line that is no entry that line is said, as every command on an
    /// entry does.
    /// </summary>
    private void ToggleFavoriteOfEntry()
    {
        if (TryEntry(out var entry))
        {
            ChangeFavorites([entry.Path]);
        }
    }

    /// <summary>
    /// Ctrl+Space and the entry's Context with entries selected (AF-3.9, the maintainer's ask of
    /// 2026-12-19): the selected entries that are no favorite yet added, in the order shown, "Added 3 to Favorites"; when
    /// all are favorites already, all taken out, "Removed 3 from Favorites". The selection stays.
    /// </summary>
    private void ToggleSelectedFavorites()
    {
        if (SelectedEntries() is { Count: > 0 } entries)
        {
            ChangeFavorites([.. entries.Select(entry => entry.Path)]);
        }
    }

    /// <summary>
    /// The favorites changed by Ctrl+Space on <paramref name="paths"/> (<see cref="FileSettings.ToggleMany"/>), one change of
    /// the settings for them all: the rows' words rewritten at once, the first one added selected in the Favorites list,
    /// and what changed said. A change the settings door refused leaves everything as it was and says nothing of its own.
    /// </summary>
    private void ChangeFavorites(IReadOnlyList<string> paths)
    {
        var change = FileSettings.ToggleMany(_settings.Favorites, paths);
        if (!KeepFavorites(change.Favorites))
        {
            return;
        }

        FavoritesChanged(change.FirstAdded);
        // The sound of what happened, then its words: two bells up for added, the same down for taken out (AF-3.9).
        if (change.Added)
        {
            EventDoor.Raise(EventKind.FavoriteAdded);
        }
        else
        {
            EventDoor.Raise(EventKind.FavoriteRemoved);
        }

        Announce(change.Added ? EventKind.FavoriteAdded : EventKind.FavoriteRemoved, FileSettings.FavoritesSaid(change.Added, change.Count), true);
    }

    /// <summary>
    /// The favorites set whole, in the window and the settings file alike, from a list made beside the window's own (a
    /// list both windows changed is this window's whole); false when the settings door refused it (a run through axKit
    /// Tools), and nothing changed then.
    /// </summary>
    private bool KeepFavorites(List<string> favorites) => SettingsChanged<FileSettings>(settings => settings.Favorites = [.. favorites]);
}
