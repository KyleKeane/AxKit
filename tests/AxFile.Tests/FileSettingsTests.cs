using AxFile.Core;

namespace AxFile.Tests;

/// <summary>The settings file (docs/axFile/SPEC.md AF-8.1): defaults, the recent list, and nonsense sanitized.</summary>
public sealed class FileSettingsTests
{
    [Fact]
    public void Defaults()
    {
        var settings = new FileSettings();
        Assert.Null(settings.LastFolder);
        Assert.Empty(settings.RecentFolders);
        Assert.False(settings.ShowHidden);
        Assert.False(settings.ShowDotFiles);
        Assert.Equal(SortBy.Name, settings.SortBy);
        Assert.Empty(settings.Favorites);
    }

    [Fact]
    public void A_bookmark_is_added_once_and_removed_by_the_same_toggle()
    {
        var settings = new FileSettings();
        Assert.True(settings.ToggleFavorite("C:\\Music"));
        Assert.True(settings.ToggleFavorite("C:\\Docs"));
        Assert.True(settings.IsFavorite("c:\\music"));
        Assert.False(settings.ToggleFavorite("c:\\MUSIC"));
        Assert.Equal(["C:\\Docs"], settings.Favorites);
    }

    /// <summary>Ctrl+Space on the selected entries (AF-3.9, 2026-12-19): those no bookmark yet added, in the order shown, after the bookmarks there were.</summary>
    [Fact]
    public void Ctrl_Space_on_a_selection_adds_the_entries_that_are_no_bookmark_yet_in_their_order()
    {
        var change = FileSettings.ToggleMany(["C:\\Music"], ["C:\\b", "c:\\music\\", "C:\\a"]);
        Assert.Equal(["C:\\Music", "C:\\b", "C:\\a"], change.Favorites);
        Assert.True(change.Added);
        Assert.Equal(2, change.Count);
        Assert.Equal("C:\\b", change.FirstAdded);
        Assert.Equal("Added 2 to Bookmarks", FileSettings.BookmarksSaid(change.Added, change.Count));
    }

    /// <summary>When every selected entry is a bookmark already, they are all taken out; the others stay in their order.</summary>
    [Fact]
    public void Ctrl_Space_on_a_selection_of_bookmarks_takes_them_all_out()
    {
        var change = FileSettings.ToggleMany(["C:\\a", "C:\\Music", "C:\\b"], ["c:\\B", "C:\\a\\"]);
        Assert.Equal(["C:\\Music"], change.Favorites);
        Assert.False(change.Added);
        Assert.Equal(2, change.Count);
        Assert.Null(change.FirstAdded);
        Assert.Equal("Removed 2 from Bookmarks", FileSettings.BookmarksSaid(change.Added, change.Count));
    }

    /// <summary>One entry is the one entry's toggle, and its words are those of one: "Added to Bookmarks", "Removed from Bookmarks".</summary>
    [Fact]
    public void Ctrl_Space_on_one_entry_adds_or_removes_it_and_says_so_for_one()
    {
        var added = FileSettings.ToggleMany([], ["C:\\notes.txt"]);
        Assert.Equal(["C:\\notes.txt"], added.Favorites);
        Assert.Equal("Added to Bookmarks", FileSettings.BookmarksSaid(added.Added, added.Count));
        var removed = FileSettings.ToggleMany(added.Favorites, ["c:\\NOTES.txt"]);
        Assert.Empty(removed.Favorites);
        Assert.Equal("Removed from Bookmarks", FileSettings.BookmarksSaid(removed.Added, removed.Count));
        // A selection of three of which one is new adds that one, said as one.
        var one = FileSettings.ToggleMany(["C:\\a", "C:\\b"], ["C:\\a", "C:\\c", "C:\\b"]);
        Assert.Equal(["C:\\a", "C:\\b", "C:\\c"], one.Favorites);
        Assert.Equal("Added to Bookmarks", FileSettings.BookmarksSaid(one.Added, one.Count));
    }

    [Fact]
    public void A_bookmark_is_removed_from_the_list_whatever_its_case_and_once()
    {
        // Delete in Ctrl+B's list (AF-9.1).
        var settings = new FileSettings();
        settings.ToggleFavorite("C:\\Music");
        settings.ToggleFavorite("C:\\Docs");
        settings.ToggleFavorite("D:\\");
        Assert.True(settings.RemoveFavorite("c:\\docs"));
        Assert.Equal(["C:\\Music", "D:\\"], settings.Favorites);
        Assert.False(settings.RemoveFavorite("C:\\Docs"));
        Assert.False(settings.IsFavorite("C:\\Docs"));
    }

    [Fact]
    public void A_bookmark_reads_as_its_name_alone()
    {
        // The lines of Ctrl+B's list (AF-9.1): the name alone; F8 says the path.
        Assert.Equal("Music", FileSettings.BookmarkLine("C:\\Media\\Music"));
        Assert.Equal("Music", FileSettings.BookmarkLine("D:\\Music\\"));
        Assert.Equal("D:\\", FileSettings.BookmarkLine("D:\\"));
        // A share's root is a root, as a drive's is: its path.
        Assert.Equal("\\\\server\\share", FileSettings.BookmarkLine("\\\\server\\share"));
        Assert.Equal("docs", FileSettings.BookmarkLine("\\\\server\\share\\docs"));
    }

    [Fact]
    public void A_bookmarked_file_reads_as_its_name_alone()
    {
        // AF-3.9, AF-9.1: a file is a bookmark too, its line the same shape, made from the path alone.
        Assert.Equal("notes.txt", FileSettings.BookmarkLine(@"C:\Docs\notes.txt"));
        Assert.Equal("report.final.pdf", FileSettings.BookmarkLine(@"C:\Work\sam\report.final.pdf"));
    }

    /// <summary>Ctrl+B's list (AF-9.1, the maintainer's answer of 2026-12-20, "By name"): every bookmark by name in natural order, whatever the order added.</summary>
    [Fact]
    public void The_bookmarks_list_is_by_name_in_natural_order()
    {
        string[] added = [@"C:\Work\Track 10", @"D:\", @"C:\Media\music", @"C:\Work\Track 9", @"C:\Docs\Notes.txt", @"E:\Music"];
        Assert.Equal(
            [@"D:\", @"C:\Media\music", @"E:\Music", @"C:\Docs\Notes.txt", @"C:\Work\Track 9", @"C:\Work\Track 10"],
            FileSettings.BookmarksByName(added, ""));
        // The list given is not changed: the order added stays in the file as it is.
        Assert.Equal(@"C:\Work\Track 10", added[0]);
    }

    /// <summary>Typing filters as the command palette's field does: every word in the name, case and accents ignored, the names starting with it first.</summary>
    [Fact]
    public void Typing_filters_the_bookmarks_by_the_words_of_their_names()
    {
        string[] added = [@"C:\Old Music", @"C:\Music", @"C:\Docs", @"C:\Café notes", @"C:\Work\music video"];
        Assert.Equal([@"C:\Music", @"C:\Work\music video", @"C:\Old Music"], FileSettings.BookmarksByName(added, "MUS"));
        Assert.Equal([@"C:\Work\music video"], FileSettings.BookmarksByName(added, "vid mus"));
        Assert.Equal([@"C:\Café notes"], FileSettings.BookmarksByName(added, "cafe"));
        Assert.Empty(FileSettings.BookmarksByName(added, "nothing like it"));
        // The path is not searched: only the name heard in the list.
        Assert.Empty(FileSettings.BookmarksByName(added, "work"));
    }

    [Fact]
    public void A_bookmark_is_the_same_path_in_any_case_with_or_without_a_separator_at_its_end()
    {
        // The word in the row (AF-3.9): a bookmark an older version kept from the folder shown, "D:\Music\", is the entry "D:\Music".
        var settings = new FileSettings { Favorites = [@"D:\Music\", @"C:\Docs\notes.txt", @"E:\"] };
        Assert.True(settings.IsFavorite(@"d:\music"));
        Assert.True(settings.IsFavorite(@"C:\DOCS\NOTES.TXT"));
        Assert.True(settings.IsFavorite(@"E:\"));
        Assert.False(settings.IsFavorite(@"C:\Docs"));
        Assert.False(settings.IsFavorite(@"C:\Docs\notes.txt.bak"));
        var keys = settings.FavoriteKeys();
        Assert.Contains(FileSettings.FavoriteKey(@"D:\Music"), keys);
        Assert.Contains(FileSettings.FavoriteKey(@"e:\"), keys);
        Assert.DoesNotContain(FileSettings.FavoriteKey(@"D:\Music\Dune"), keys);
        // The toggle takes out the one it names, whatever its spelling, and leaves the rest.
        Assert.False(settings.ToggleFavorite(@"d:\MUSIC"));
        Assert.Equal([@"C:\Docs\notes.txt", @"E:\"], settings.Favorites);
    }

    /// <summary>
    /// The stored name of the time they were favorites (AF-8.1; renamed bookmarks on 2026-12-20): a file's "favorites"
    /// member is read as the bookmarks, folders of an older version and files alike, nothing converted.
    /// </summary>
    [Fact]
    public void An_older_file_of_favorites_is_read_as_the_bookmarks()
    {
        using var temp = new TempFolder("axfile-settings");
        var path = temp.File("axFile.json", """{"favorites": ["C:\\Music", "D:\\", "C:\\Work\\sam\\notes.txt"]}""");
        var settings = FileSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.Equal([@"C:\Music", @"D:\", @"C:\Work\sam\notes.txt"], settings.Favorites);
        Assert.Equal(["Music", "D:\\", "notes.txt"], settings.Favorites.Select(FileSettings.BookmarkLine));
        Assert.Equal([@"D:\", @"C:\Music", @"C:\Work\sam\notes.txt"], FileSettings.BookmarksByName(settings.Favorites, ""));
    }

    [Fact]
    public void Enter_on_a_bookmark_shows_a_file_in_its_folder_and_a_folder_itself()
    {
        // AF-9.1: a bookmark is a place; whether it is a file the window asks on a task, this decides where it goes.
        Assert.Equal((@"C:\Docs", "notes.txt"), FileSettings.FavoritePlace(@"C:\Docs\notes.txt", isFile: true));
        Assert.Equal((@"C:\Docs\notes", (string?)null), FileSettings.FavoritePlace(@"C:\Docs\notes", isFile: false));
        // A bookmark that is gone is shown as a folder: the "Folder not found" notice and its nearest parent (AF-3.5).
        Assert.Equal((@"C:\Gone\notes.txt", (string?)null), FileSettings.FavoritePlace(@"C:\Gone\notes.txt", isFile: false));
        // A drive's root is a folder.
        Assert.Equal((@"D:\", (string?)null), FileSettings.FavoritePlace(@"D:\", isFile: false));
    }

    /// <summary>The bookmarks are written under the member's former name, "favorites", in the order added, which nothing shows.</summary>
    [Fact]
    public void The_bookmarks_are_kept_under_their_former_name_in_their_order_through_a_change()
    {
        using var temp = new TempFolder("axfile-settings");
        var path = Path.Combine(temp.Path, "axFile.json");
        var settings = new FileSettings();
        settings.ToggleFavorite("C:\\b");
        settings.ToggleFavorite("C:\\a");
        settings.ToggleFavorite("C:\\c");
        settings.RemoveFavorite("C:\\a");
        Assert.True(settings.Change(path, changed => ((FileSettings)changed).Favorites = [.. settings.Favorites]));
        var text = File.ReadAllText(path);
        Assert.Contains("\"favorites\"", text);
        Assert.DoesNotContain("bookmark", text, StringComparison.OrdinalIgnoreCase);
        var loaded = FileSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.Equal(["C:\\b", "C:\\c"], loaded.Favorites);
    }

    [Fact]
    public void Remembered_folders_go_first_once_and_stay_ten()
    {
        var settings = new FileSettings();
        for (var i = 0; i < 12; i++)
        {
            settings.RememberFolder($"C:\\f{i}");
        }

        settings.RememberFolder("c:\\F5");
        Assert.Equal(10, settings.RecentFolders.Count);
        Assert.Equal("c:\\F5", settings.RecentFolders[0]);
        Assert.Equal("c:\\F5", settings.LastFolder);
        Assert.Single(settings.RecentFolders, f => string.Equals(f, "C:\\f5", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Nonsense_in_the_file_falls_back()
    {
        using var temp = new TempFolder("axfile-settings");
        var path = Path.Combine(temp.Path, "axFile.json");
        File.WriteAllText(path, """{ "speed": 9, "seekSeconds": 0, "lastFolder": " ", "recentFolders": ["", "C:\\x"], "favorites": ["C:\\f", " ", "c:\\F"], "fontSize": 500, "programs": [{ "name": "", "path": "C:\\a.exe" }, { "name": "b", "path": "C:\\b.exe" }] }""");
        try
        {
            // An older file's player keys (speed, seekSeconds) are axMedia's now and are ignored.
            var settings = FileSettings.Load(path, out var error);
            Assert.Null(error);
            Assert.Null(settings.LastFolder);
            Assert.Equal(["C:\\x"], settings.RecentFolders);
            Assert.Equal(0, settings.FontSize);
            Assert.Equal([new UserProgram("b", "C:\\b.exe")], settings.Programs);
            Assert.Equal(["C:\\f"], settings.Favorites);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Round_trip()
    {
        using var temp = new TempFolder("axfile-settings");
        var path = Path.Combine(temp.Path, "axFile.json");
        try
        {
            var settings = new FileSettings { ShowHidden = true, SortBy = SortBy.Date };
            settings.RememberFolder("C:\\a");
            settings.Programs.Add(new UserProgram("tidy", "C:\\tools\\tidy.ps1"));
            SettingsText.Write(path, settings);
            Assert.Contains("\"sortBy\": \"date\"", File.ReadAllText(path));
            var loaded = FileSettings.Load(path, out _);
            Assert.Equal(SortBy.Date, loaded.SortBy);
            Assert.True(loaded.ShowHidden);
            Assert.Equal("C:\\a", loaded.LastFolder);
            Assert.Equal([new UserProgram("tidy", "C:\\tools\\tidy.ps1")], loaded.Programs);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void The_file_is_plain_data_a_hand_edit_is_used_and_an_old_seal_member_is_passed_over()
    {
        // Bundle AX-5.6: what the file says is used, whoever wrote it; a seal an earlier version wrote means nothing.
        using var temp = new TempFolder("axfile-settings");
        var path = temp.File("axFile.json", """{"showHidden": true, "seal": "c2VhbCBvZiBhbiBlYXJsaWVyIHZlcnNpb24=", "programs": [{"name": "tidy", "path": "C:\\elsewhere\\other.ps1"}]}""");

        var settings = FileSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.True(settings.ShowHidden);
        Assert.Equal([new UserProgram("tidy", @"C:\elsewhere\other.ps1")], settings.Programs);
        Assert.False(File.Exists(path + ".changed"));
    }

    [Fact]
    public void Start_in_is_the_list_by_default_and_in_a_file_without_it()
    {
        // AF-2.1a, Start in (the maintainer's ask of 2026-12-22): every start in the list until the user chooses otherwise.
        Assert.Equal(StartPlace.List, new FileSettings().StartIn);
        using var temp = new TempFolder("axfile-settings");
        var path = temp.File("axFile.json", """{"showHidden": true}""");

        var settings = FileSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.Equal(StartPlace.List, settings.StartIn);
    }

    [Fact]
    public void Start_in_the_address_field_is_read_from_the_file()
    {
        using var temp = new TempFolder("axfile-settings");
        var path = temp.File("axFile.json", """{"startIn": "addressField"}""");

        var settings = FileSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.Equal(StartPlace.AddressField, settings.StartIn);
    }

    [Fact]
    public void Start_in_is_written_through_the_settings_door_and_read_back()
    {
        // The window writes the choice through SettingsFile.Change (FileSettings.Change), never a view of its own.
        using var temp = new TempFolder("axfile-settings");
        var path = temp.File("axFile.json", """{"favorites": ["C:\\f"]}""");

        Assert.True(new FileSettings().Change(path, settings => ((FileSettings)settings).StartIn = StartPlace.AddressField));
        Assert.Contains("\"startIn\": \"addressField\"", File.ReadAllText(path));
        var loaded = FileSettings.Load(path, out _);
        Assert.Equal(StartPlace.AddressField, loaded.StartIn);
        Assert.Equal(["C:\\f"], loaded.Favorites);

        Assert.True(new FileSettings().Change(path, settings => ((FileSettings)settings).StartIn = StartPlace.List));
        Assert.Equal(StartPlace.List, FileSettings.Load(path, out _).StartIn);
    }

    [Theory]
    [InlineData("""{"startIn": "somewhere"}""")]
    [InlineData("""{"startIn": 7}""")]
    [InlineData("""{"startIn": null}""")]
    public void An_unknown_start_in_is_the_list(string text)
    {
        using var temp = new TempFolder("axfile-settings");
        var path = temp.File("axFile.json", text);

        var settings = FileSettings.Load(path, out _);
        Assert.Equal(StartPlace.List, settings.StartIn);
    }

    [Fact]
    public void Start_in_offers_the_list_first_and_the_address_field()
    {
        Assert.Equal([StartPlace.List, StartPlace.AddressField], FileSettings.StartChoices.Select(choice => choice.Place));
        Assert.NotEqual(FileSettings.StartInSaid(StartPlace.List), FileSettings.StartInSaid(StartPlace.AddressField));
    }
}
