using AxTask.Core;

namespace AxTask.Tests;

/// <summary>axTask's settings (docs/axTask/SPEC.md TK-8): the folder and the last list kept; a last list that is rooted or climbs out of the folder is dropped, the safety rule of the file.</summary>
public sealed class TaskSettingsTests
{
    [Fact]
    public void The_last_list_is_kept_only_inside_the_folder()
    {
        using var temp = new TempFolder("axtask-settings");
        var path = Path.Combine(temp.Path, "axTask.json");
        var settings = TaskSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.Null(settings.Folder);
        Assert.Null(settings.LastList);

        Assert.True(settings.Change(path, changed =>
        {
            var task = (TaskSettings)changed;
            (task.Folder, task.LastList, task.HideDone) = (temp.Path, "Home", true);
        }));
        var back = TaskSettings.Load(path, out _);
        Assert.Equal(temp.Path, back.Folder);
        Assert.Equal("Home", back.LastList);
        Assert.True(back.HideDone);

        foreach (var bad in new[] { "..\\Other", "C:\\Else", "  " })
        {
            File.WriteAllText(path, "{ \"lastList\": \"" + bad.Replace("\\", "\\\\") + "\", \"folder\": \" \" }");
            var mended = TaskSettings.Load(path, out _);
            Assert.Null(mended.LastList);
            Assert.Null(mended.Folder);
        }
    }

    /// <summary>TK-4.5a: the top folders used lately, the newest first, each once whatever its case, kept between runs; an entry that is no whole path is dropped as the file is read.</summary>
    [Fact]
    public void The_top_folders_used_lately_are_kept_newest_first_and_once()
    {
        using var temp = new TempFolder("axtask-settings");
        var path = Path.Combine(temp.Path, "axTask.json");
        var settings = TaskSettings.Load(path, out _);
        Assert.Empty(settings.RecentFolders);

        var work = Path.Combine(temp.Path, "Work");
        var home = Path.Combine(temp.Path, "Home");
        settings.RememberFolder(work);
        settings.RememberFolder(home + "\\");
        settings.RememberFolder(work.ToUpperInvariant());
        Assert.Equal([work.ToUpperInvariant(), home], settings.RecentFolders);

        Assert.True(settings.Change(path, changed => ((TaskSettings)changed).RecentFolders = [.. settings.RecentFolders]));
        Assert.Equal([work.ToUpperInvariant(), home], TaskSettings.Load(path, out _).RecentFolders);

        File.WriteAllText(path, "{ \"recentFolders\": [\"" + home.Replace("\\", "\\\\") + "\", \"relative\", \"--help\", \" \"] }");
        Assert.Equal([home], TaskSettings.Load(path, out _).RecentFolders);
    }

    /// <summary>The bundle's Keep recent files and folders (bundle AX-5.12): off, a top folder used leaves Recent top folders as they are; on, it joins them. The file's member is one the bundle's clear empties.</summary>
    [Fact]
    public void A_top_folder_used_while_the_recent_lists_are_off_is_not_kept()
    {
        var settings = new TaskSettings();
        settings.RememberFolder("C:\\Work\\", kept: true);
        settings.RememberFolder("C:\\Home", kept: false);
        Assert.Equal(["C:\\Work"], settings.RecentFolders);
        Assert.Equal(1, AxKit.Core.RecentPaths.CountIn(System.Text.Json.JsonSerializer.Serialize(settings, AxKit.Core.SettingsFile.JsonOptions)));
    }

    /// <summary>
    /// TK-4.5c: the row each list was left on, by the list's full path and the item's file name, the list left last
    /// first, each list once whatever its case or a last separator, at most RowsKept, the oldest dropped; kept between
    /// runs.
    /// </summary>
    [Fact]
    public void The_row_a_list_was_left_on_is_kept_once_per_list_newest_first()
    {
        using var temp = new TempFolder("axtask-settings");
        var path = Path.Combine(temp.Path, "axTask.json");
        var settings = TaskSettings.Load(path, out _);
        var home = Path.Combine(temp.Path, "Home");
        var shopping = Path.Combine(temp.Path, "Shopping");
        Assert.Null(settings.RowOf(home));

        settings.RememberRow(home, "Fix the tap.json");
        settings.RememberRow(shopping, "Milk.json");
        settings.RememberRow(home.ToUpperInvariant() + "\\", "Water plants.json");
        Assert.Equal([new RowLeftOn(home.ToUpperInvariant(), "Water plants.json"), new RowLeftOn(shopping, "Milk.json")], settings.RowsLeftOn);
        Assert.Equal("Water plants.json", settings.RowOf(home));
        Assert.Equal("Milk.json", settings.RowOf(shopping + "\\"));

        Assert.True(settings.Change(path, changed => ((TaskSettings)changed).RememberRow(shopping, "Washer.json")));
        var back = TaskSettings.Load(path, out _);
        Assert.Equal("Washer.json", back.RowOf(shopping));
        Assert.Equal(shopping, back.RowsLeftOn[0].List);

        for (var i = 0; i < TaskSettings.RowsKept + 5; i++)
        {
            back.RememberRow(Path.Combine(temp.Path, "List " + i), "Item.json");
        }

        Assert.Equal(TaskSettings.RowsKept, back.RowsLeftOn.Count);
        Assert.Equal(Path.Combine(temp.Path, "List " + (TaskSettings.RowsKept + 4)), back.RowsLeftOn[0].List);
        Assert.Null(back.RowOf(Path.Combine(temp.Path, "List 0")));
    }

    /// <summary>TK-4.5c: as the file is read, a row whose list is no whole path, whose item is no plain file name, or a second one of the same list is dropped.</summary>
    [Fact]
    public void A_row_left_on_that_names_no_file_of_its_list_is_dropped_as_the_file_is_read()
    {
        using var temp = new TempFolder("axtask-settings");
        var path = Path.Combine(temp.Path, "axTask.json");
        var home = Path.Combine(temp.Path, "Home").Replace("\\", "\\\\");
        File.WriteAllText(path, "{ \"rowsLeftOn\": [" +
            "{ \"list\": \"" + home + "\", \"item\": \"Fix the tap.json\" }, " +
            "{ \"list\": \"" + home + "\", \"item\": \"Second.json\" }, " +
            "{ \"list\": \"Home\", \"item\": \"Relative.json\" }, " +
            "{ \"list\": \"" + home + "\\\\Other\", \"item\": \"..\\\\Out.json\" }, " +
            "{ \"list\": \"" + home + "\\\\Deeper\", \"item\": \"Sub\\\\In.json\" }, " +
            "{ \"list\": \"" + home + "\\\\Blank\", \"item\": \" \" }, " +
            "{ \"list\": \"" + home + "\\\\None\" }, " +
            "null ] }");

        var read = TaskSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.Equal([new RowLeftOn(Path.Combine(temp.Path, "Home"), "Fix the tap.json")], read.RowsLeftOn);
    }
}