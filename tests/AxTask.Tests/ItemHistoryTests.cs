using System.Text.Json.Nodes;
using AxKit.Core;
using AxTask.Core;

namespace AxTask.Tests;

public class ItemHistoryTests
{
    private static readonly DateTime Now = new(2026, 11, 24, 18, 30, 5);
    private static readonly string Home = Path.Combine("C:\\", "lists", "Home");
    private static readonly string Work = Path.Combine("C:\\", "lists", "Work");

    private static string Item(string title, bool done, string notes = "") =>
        new JsonObject { ["schema"] = "list.json", ["Title"] = title, ["Done"] = done, ["Notes"] = notes }.ToJsonString();

    [Fact]
    public void A_list_keeps_no_history_until_its_configuration_says_so()
    {
        var config = ListConfig.Parse("""{"format":"axkit-list 2","item fields":[]}""");
        Assert.False(ItemHistory.On(config));
        Assert.True(ItemHistory.On(ItemHistory.With(config, true)));
        Assert.False(ItemHistory.On(ItemHistory.With(ItemHistory.With(config, true), false)));
        Assert.Null(ItemHistory.With(ItemHistory.With(config, true), false).Extra(ItemHistory.Key));
    }

    [Fact]
    public void Clearing_a_list_s_history_removes_its_file_as_one_step_that_undo_puts_back()
    {
        // Bundle AX-5.12, TK-4.11: every history has a clear command; the step removes the file and Ctrl+Z puts it back.
        using var folder = new TempFolder("axtask-history-clear");
        var list = Path.Combine(folder.Path, "Home");
        Directory.CreateDirectory(list);
        Assert.Null(ItemHistory.ClearStep(list));

        var file = Path.Combine(list, ItemHistory.FileName);
        var kept = "{\"time\":\"2026-11-24T18:30:05\",\"item\":\"Fix the tap\",\"field\":\"Done\",\"from\":false,\"to\":true}\r\n";
        File.WriteAllText(file, kept);
        var step = ItemHistory.ClearStep(list);
        Assert.NotNull(step);
        Assert.Equal(ItemHistory.Cleared("Home"), step.Said);
        Assert.Empty(ItemHistory.Lines(step.Parts, Now, _ => true));

        Changes.Apply(step.Parts);
        Assert.False(File.Exists(file));
        Assert.Null(Changes.CheckUndo(step));
        Changes.Undo(step);
        Assert.Equal(kept, File.ReadAllText(file));

        // A line added since the clear (the list keeps its history on) is never lost to an undo.
        Changes.Apply(step.Parts);
        File.WriteAllText(file, "{}\r\n");
        Assert.NotNull(Changes.CheckUndo(step));
    }

    [Fact]
    public void A_history_file_that_does_not_read_is_refused_as_a_step_and_removed_without_one()
    {
        // TK-4.11: no step for a file whose text is not known; the window asks, then removes it with no undo.
        using var folder = new TempFolder("axtask-history-unread");
        var list = Path.Combine(folder.Path, "Home");
        Directory.CreateDirectory(list);
        var file = Path.Combine(list, ItemHistory.FileName);

        File.WriteAllText(file, "{\"time\":\"a\0b\"}\r\n");
        Assert.Throws<InvalidOperationException>(() => ItemHistory.ClearStep(list));
        ItemHistory.RemoveUnread(list);
        Assert.False(File.Exists(file));

        // A folder of the file's name is no empty history: refused as a read, and its removal fails, said by the window.
        Directory.CreateDirectory(file);
        Assert.Throws<IOException>(() => ItemHistory.ClearStep(list));
        Assert.Throws<UnauthorizedAccessException>(() => ItemHistory.RemoveUnread(list));
        Assert.True(Directory.Exists(file));
    }

    [Fact]
    public void A_write_gives_a_line_for_each_field_that_changed_and_none_for_a_list_without_history()
    {
        var path = Path.Combine(Home, "Fix the tap.json");
        var parts = new[] { FileChange.Write(path, Item("Fix the tap", false), Item("Fix the tap", true, "Bring the wrench")) };

        var lines = ItemHistory.Lines(parts, Now, _ => true);
        Assert.Equal(2, lines.Count);
        Assert.All(lines, line => Assert.Equal(Home, line.Folder));
        Assert.Equal("""{"time":"2026-11-24T18:30:05","item":"Fix the tap","field":"Done","from":false,"to":true}""", lines[0].Line);
        Assert.Equal("""{"time":"2026-11-24T18:30:05","item":"Fix the tap","field":"Notes","from":"","to":"Bring the wrench"}""", lines[1].Line);

        Assert.Empty(ItemHistory.Lines(parts, Now, _ => false));
    }

    [Fact]
    public void An_item_made_removed_or_moved_between_lists_is_a_line_and_list_json_is_none()
    {
        var path = Path.Combine(Home, "Washer.json");
        var moved = Path.Combine(Work, "Washer.json");
        var parts = new[]
        {
            FileChange.Write(path, null, Item("Washer", false)),
            FileChange.Move(path, moved),
            FileChange.Write(Path.Combine(Home, "list.json"), "{}", """{"order":["Washer"]}"""),
            new FileChange(moved, Item("Washer", false), null),
        };

        var lines = ItemHistory.Lines(parts, Now, _ => true).Select(line => line.Line).ToList();
        Assert.Equal(
        [
            """{"time":"2026-11-24T18:30:05","item":"Washer","happened":"made"}""",
            """{"time":"2026-11-24T18:30:05","item":"Washer","happened":"moved to","where":"Work"}""",
            """{"time":"2026-11-24T18:30:05","item":"Washer","happened":"moved from","where":"Home"}""",
            """{"time":"2026-11-24T18:30:05","item":"Washer","happened":"removed"}""",
        ], lines);
    }

    /// <summary>
    /// IA-D4 since 2026-12-22: Delete puts an item into its list's own folder under the Archive (Archive\Home), and its
    /// list's history says "moved to Archive", as before, not the name of that folder, which is the list's own; its undo
    /// says "moved from Archive".
    /// </summary>
    [Fact]
    public void An_item_archived_into_its_lists_folder_under_the_Archive_is_moved_to_Archive_in_its_lists_history()
    {
        var top = Path.GetDirectoryName(Home)!;
        var archive = Path.Combine(top, "Archive", "Home");
        Assert.Equal("Archive", ItemHistory.ListNamed(top, archive));
        Assert.Equal("Archive", ItemHistory.ListNamed(top, Path.Combine(top, "Archive")));
        Assert.Equal("Home", ItemHistory.ListNamed(top, Home));

        var parts = new[] { FileChange.Move(Path.Combine(Home, "Washer.json"), Path.Combine(archive, "Washer.json")) };
        string? Named(string folder) => ItemHistory.ListNamed(top, folder);
        var lines = ItemHistory.Lines(parts, Now, folder => folder.Equals(Home, StringComparison.OrdinalIgnoreCase), _ => "Washer", Named);
        var line = Assert.Single(lines);
        Assert.Equal(Home, line.Folder);
        Assert.Equal("""{"time":"2026-11-24T18:30:05","item":"Washer","happened":"moved to","where":"Archive"}""", line.Line);
        var undone = Assert.Single(ItemHistory.Lines(ItemHistory.Undone(parts), Now, folder => folder.Equals(Home, StringComparison.OrdinalIgnoreCase), _ => "Washer", Named));
        Assert.Equal("""{"time":"2026-11-24T18:30:05","item":"Washer","happened":"moved from","where":"Archive"}""", undone.Line);
    }

    /// <summary>A move's lines name the item by its Title, as every other line does and as <see cref="ItemHistory.Of"/> finds them: never by the file's name, which differs for a Title with a character a file name cannot hold or one kept under a numbered name.</summary>
    [Fact]
    public void A_moved_item_is_named_by_its_title_not_by_its_file()
    {
        var parts = new[] { FileChange.Move(Path.Combine(Home, "a b c.json"), Path.Combine(Work, "a b c - 2.json")) };

        var lines = ItemHistory.Lines(parts, Now, _ => true, path => path.EndsWith("a b c - 2.json", StringComparison.Ordinal) ? "a/b: c?" : null);
        Assert.All(lines, line => Assert.Contains("\"item\":\"a/b: c?\"", line.Line.Replace("\\u003F", "?", StringComparison.Ordinal)));
        var text = string.Join("\n", lines.Select(line => line.Line));
        Assert.Equal(2, ItemHistory.Of(text, "a/b: c?").Count);

        // A write of the same step knows the Title too, and nothing read from the disk is needed then.
        var written = new[]
        {
            FileChange.Write(Path.Combine(Home, "a b c.json"), Item("a/b: c?", false), Item("a/b: c?", true)),
            FileChange.Move(Path.Combine(Home, "a b c.json"), Path.Combine(Work, "a b c.json")),
        };
        Assert.Equal(3, ItemHistory.Of(string.Join("\n", ItemHistory.Lines(written, Now, _ => true).Select(line => line.Line)), "a/b: c?").Count);

        // With no one to ask, the file's name.
        Assert.Contains("\"item\":\"a b c - 2\"", ItemHistory.Lines(parts, Now, _ => true)[0].Line);
    }

    [Fact]
    public void An_undo_is_recorded_as_the_change_it_makes()
    {
        var path = Path.Combine(Home, "Fix the tap.json");
        var parts = new[] { FileChange.Write(path, Item("Fix the tap", false), Item("Fix the tap", true)) };
        var line = Assert.Single(ItemHistory.Lines(ItemHistory.Undone(parts), Now, _ => true));
        Assert.Contains("\"from\":true,\"to\":false", line.Line);
    }

    [Fact]
    public void An_items_history_is_followed_back_through_its_renames_newest_first()
    {
        var text = string.Join("\n",
            """{"time":"2026-11-20T09:00:00","item":"Tap","happened":"made"}""",
            """{"time":"2026-11-21T09:00:00","item":"Other","field":"Done","from":false,"to":true}""",
            """{"time":"2026-11-22T09:00:00","item":"Tap","field":"Title","from":"Tap","to":"Fix the tap"}""",
            "not a line of the history",
            """{"time":"2026-11-23T09:00:00","item":"Fix the tap","field":"Done","from":false,"to":true}""");

        var said = ItemHistory.Of(text, "Fix the tap").Select(ItemHistory.Said).ToList();
        Assert.Equal(
        [
            "2026-11-23 09:00, Done: from not checked to checked",
            "2026-11-22 09:00, Title: from Tap to Fix the tap",
            "2026-11-20 09:00, made",
        ], said);
    }
}
