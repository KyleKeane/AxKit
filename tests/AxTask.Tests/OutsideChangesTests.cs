using AxKit.Core;
using AxTask.Core;

namespace AxTask.Tests;

/// <summary>
/// The level read again as the window comes to the front (docs/axTask/SPEC.md TK-4.5d): the picture of what a level is
/// read from, the comparison by name and write time, and the one line said, over a temporary folder.
/// </summary>
public sealed class OutsideChangesTests : IDisposable
{
    private static readonly DateTime Then = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);

    private readonly TempFolder _top = new("axtask-outside");

    private string Home => Path.Combine(_top.Path, "Home");

    public OutsideChangesTests()
    {
        TestLists.List(Home);
        Write(Path.Combine(Home, "Fix the tap.json"), """{ "schema": "list.json", "Title": "Fix the tap" }""");
        Write(Path.Combine(Home, "Water plants.json"), """{ "schema": "list.json", "Title": "Water plants" }""");
        File.SetLastWriteTimeUtc(Path.Combine(Home, ItemDocument.ListFile), Then);
    }

    public void Dispose() => _top.Dispose();

    private static void Write(string path, string text, DateTime? time = null)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
        File.SetLastWriteTimeUtc(path, time ?? Then);
    }

    private static LookPicture Take(LookScope scope) => Assert.IsType<LookPicture>(OutsideChanges.Take(scope));

    private LookScope ListScope => new(LookKind.List, Home, []);

    private LookScope TopScope => new(LookKind.Top, _top.Path, []);

    [Fact]
    public void The_words_name_what_came_changed_and_went_in_that_order_and_leave_out_a_count_of_zero()
    {
        Assert.Equal("List changed, 2 new", OutsideChanges.Said(new LookDifference(2, 0, 0)));
        Assert.Equal("List changed, 1 changed", OutsideChanges.Said(new LookDifference(0, 1, 0)));
        Assert.Equal("List changed, 1 removed", OutsideChanges.Said(new LookDifference(0, 0, 1)));
        Assert.Equal("List changed, 2 new, 1 changed, 1 removed", OutsideChanges.Said(new LookDifference(2, 1, 1)));
        Assert.Equal("List changed, 3 new, 2 removed", OutsideChanges.Said(new LookDifference(3, 0, 2)));
        Assert.Null(OutsideChanges.Said(new LookDifference(0, 0, 0)));
    }

    [Fact]
    public void Nothing_changed_is_no_difference_and_says_nothing()
    {
        var before = Take(ListScope);
        var now = Take(ListScope);
        Assert.False(OutsideChanges.Compare(before, now).Any);
        Assert.Null(OutsideChanges.Said(OutsideChanges.Compare(before, now)));
    }

    [Fact]
    public void A_name_not_there_before_is_new_another_write_time_is_changed_and_a_name_gone_is_removed()
    {
        var before = Take(ListScope);
        Write(Path.Combine(Home, "Oil the hinge.json"), """{ "schema": "list.json", "Title": "Oil the hinge" }""");
        Write(Path.Combine(Home, "Paint.json"), """{ "schema": "list.json", "Title": "Paint" }""");
        Write(Path.Combine(Home, "Fix the tap.json"), """{ "schema": "list.json", "Title": "Fix the tap", "Done": true }""", Then.AddMinutes(1));
        File.Delete(Path.Combine(Home, "Water plants.json"));
        var difference = OutsideChanges.Compare(before, Take(ListScope));
        Assert.Equal(new LookDifference(2, 1, 1), difference);
        Assert.Equal(OutsideChanges.Said(new LookDifference(2, 1, 1)), OutsideChanges.Said(difference));
    }

    [Fact]
    public void A_rename_by_another_program_is_one_removed_and_one_new()
    {
        var before = Take(ListScope);
        File.Move(Path.Combine(Home, "Fix the tap.json"), Path.Combine(Home, "Mend the tap.json"));
        Assert.Equal(new LookDifference(1, 0, 1), OutsideChanges.Compare(before, Take(ListScope)));
    }

    [Fact]
    public void A_list_is_its_files_and_its_folders_by_name_its_history_and_hidden_entries_left_out()
    {
        var before = Take(ListScope);
        // TK-4.11: the history axTask itself adds to after a change is no part of what the list shows.
        Write(Path.Combine(Home, ItemHistory.FileName), "{}");
        Write(Path.Combine(Home, ".sync-state"), "x");
        var hidden = Path.Combine(Home, "hidden.json");
        Write(hidden, "{}");
        File.SetAttributes(hidden, FileAttributes.Hidden);
        Assert.False(OutsideChanges.Compare(before, Take(ListScope)).Any);

        // The configuration is read with the list, a folder inside it is counted as a file not shown, and what is in
        // that folder is not read.
        Write(Path.Combine(Home, ItemDocument.ListFile), ListConfig.New(TaskRules.DefaultTemplate).ToText(), Then.AddMinutes(1));
        Directory.CreateDirectory(Path.Combine(Home, "Inner"));
        Assert.Equal(new LookDifference(1, 1, 0), OutsideChanges.Compare(before, Take(ListScope)));
        var withInner = Take(ListScope);
        Write(Path.Combine(Home, "Inner", "Deep.json"), "{}");
        Assert.False(OutsideChanges.Compare(withInner, Take(ListScope)).Any);
    }

    [Fact]
    public void A_top_level_is_its_lists_their_items_and_its_smart_lists_and_the_archived_lists()
    {
        Write(Path.Combine(_top.Path, "Soon.filter.json"), "{}");
        Write(Path.Combine(_top.Path, "Archive", "Old list", "Old task.json"), "{}");
        var before = Take(TopScope);

        // An item written into a list by another program, a smart list changed, an archived list's item gone.
        Write(Path.Combine(Home, "Oil the hinge.json"), "{}");
        Write(Path.Combine(_top.Path, "Soon.filter.json"), "{ }", Then.AddMinutes(1));
        File.Delete(Path.Combine(_top.Path, "Archive", "Old list", "Old task.json"));
        Assert.Equal(new LookDifference(1, 1, 1), OutsideChanges.Compare(before, Take(TopScope)));

        // A new list, empty as yet, is a new row of the top level.
        var withThem = Take(TopScope);
        Directory.CreateDirectory(Path.Combine(_top.Path, "Shopping"));
        Assert.Equal(new LookDifference(1, 0, 0), OutsideChanges.Compare(withThem, Take(TopScope)));
    }

    [Fact]
    public void A_top_level_leaves_out_what_it_does_not_read()
    {
        var before = Take(TopScope);
        Write(Path.Combine(_top.Path, ItemDocument.ListFile), "{}");
        Write(Path.Combine(Home, ItemHistory.FileName), "{}");
        Write(Path.Combine(Home, "Inner", "Deep.json"), "{}");
        Directory.CreateDirectory(Path.Combine(_top.Path, ".git", "objects"));
        // The folder Inner is counted in Home's row as a file not shown; what is in it is not read.
        Assert.Equal(new LookDifference(1, 0, 0), OutsideChanges.Compare(before, Take(TopScope)));
    }

    [Fact]
    public void The_search_is_the_files_it_found_each_changed_or_gone()
    {
        var tap = Path.Combine(Home, "Fix the tap.json");
        var plants = Path.Combine(Home, "Water plants.json");
        var scope = new LookScope(LookKind.Files, _top.Path, [tap, plants]);
        var before = Take(scope);
        Write(Path.Combine(Home, "Not found.json"), "{}");
        Assert.False(OutsideChanges.Compare(before, Take(scope)).Any);
        Write(tap, "{}", Then.AddMinutes(1));
        File.Delete(plants);
        Assert.Equal(new LookDifference(0, 1, 1), OutsideChanges.Compare(before, Take(scope)));
    }

    [Fact]
    public void A_folder_that_is_not_there_is_an_empty_picture_and_its_files_new_once_it_is()
    {
        var shopping = new LookScope(LookKind.List, Path.Combine(_top.Path, "Shopping"), []);
        var before = Take(shopping);
        Assert.Empty(before.Entries);
        Write(Path.Combine(_top.Path, "Shopping", "Milk.json"), "{}");
        Write(Path.Combine(_top.Path, "Shopping", "Bread.json"), "{}");
        Assert.Equal(OutsideChanges.Said(new LookDifference(2, 0, 0)), OutsideChanges.Said(OutsideChanges.Compare(before, Take(shopping))));
        Assert.Equal(new LookDifference(0, 0, 2), OutsideChanges.Compare(Take(shopping), before));
    }
}
