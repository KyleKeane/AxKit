using System.Text.Json.Nodes;
using AxKit.Core;
using AxTask.Core;

namespace AxTask.Tests;

public sealed class LinksTests : IDisposable
{
    private readonly TempFolder _top = new("axtask-links");

    public LinksTests()
    {
        Directory.CreateDirectory(Path.Combine(_top.Path, "Home"));
        Directory.CreateDirectory(Path.Combine(_top.Path, "Shopping"));
        Write(Path.Combine(_top.Path, "Shopping", "Washer.json"), ItemDocument.NewItem("Washer", []));
        Write(Path.Combine(_top.Path, "Home", "Fix the tap.json"), WithLink("Fix the tap", "../Shopping/Washer.json"));
        Write(Path.Combine(_top.Path, "Shopping", "Spanner.json"), WithLink("Spanner", "../Home/Fix the tap.json"));
    }

    public void Dispose() => _top.Dispose();

    [Fact]
    public void AnItemMovedKeepsTheLinksToIt()
    {
        var from = Path.Combine(_top.Path, "Shopping", "Washer.json");
        var to = Path.Combine(_top.Path, "Archive", "Washer.json");
        var writes = Links.AfterMove(ItemFolder.AllItems(_top.Path), from, to);
        var write = Assert.Single(writes);
        Assert.Equal(Path.Combine(_top.Path, "Home", "Fix the tap.json"), write.Path);
        Assert.Contains("../Archive/Washer.json", write.After);
    }

    [Fact]
    public void AListMovedDeeperKeepsTheLinksItHolds()
    {
        var from = Path.Combine(_top.Path, "Home");
        var to = Path.Combine(_top.Path, "Archive", "Home");
        var writes = Links.AfterMove(ItemFolder.AllItems(_top.Path), from, to);
        Assert.Equal(2, writes.Count);
        var inside = writes.Single(write => write.Path == Path.Combine(to, "Fix the tap.json"));
        Assert.Contains("../../Shopping/Washer.json", inside.After);
        var outside = writes.Single(write => write.Path == Path.Combine(_top.Path, "Shopping", "Spanner.json"));
        Assert.Contains("../Archive/Home/Fix the tap.json", outside.After);
    }

    [Fact]
    public void ALinkReadsItsItemOrMissing()
    {
        var from = Path.Combine(_top.Path, "Home", "Fix the tap.json");
        Assert.Equal("Washer", Links.Spoken(from, "../Shopping/Washer.json"));
        Assert.Equal("missing: Hose", Links.Spoken(from, "../Shopping/Hose.json"));
    }

    [Fact]
    public void ACheckComesAndGoes()
    {
        Assert.Empty(TaskRules.TemplateOf(ListConfig.New([])));
        Assert.Equal(4, TaskRules.TemplateOf(null).Count);
        Assert.Equal(["Done", "Due", "Estimate"], TaskRules.TemplateWithDone(TaskRules.TemplateWithDone(TaskRules.DefaultTemplate, false).Where(f => f.Title != "Start").ToList(), true).Select(f => f.Title));

        // The switch is the configuration's alone (AF-13.3): the item's file is the same before and after, its Done
        // kept while the list is plain and shown again when the list is a checklist again.
        var butter = FlatItem.Parse("""{ "schema": "list.json", "Title": "Butter", "Done": true }""");
        var checklist = ListConfig.New(TaskRules.TemplateWithDone([], true));
        var plain = checklist.WithItemFields(TaskRules.TemplateWithDone(checklist.ItemFields, false));
        Assert.True(TaskRules.IsDone(ItemView.Document(ItemView.Of(butter, checklist))));
        Assert.False(TaskRules.IsTask(ItemView.Document(ItemView.Of(butter, plain))));
        Assert.Equal("1 more field kept: Done", ItemView.Of(butter, plain).KeptLine);
        Assert.True(TaskRules.IsDone(ItemView.Document(ItemView.Of(butter, plain.WithItemFields(TaskRules.TemplateWithDone(plain.ItemFields, true))))));
    }

    /// <summary>
    /// AF-11.7: a checklist made plain, as the window makes it, writes back the item field that was passed over when
    /// the list was read, as it was and after the field it followed.
    /// </summary>
    [Fact]
    public void AChecklistMadePlainKeepsTheItemFieldPassedOver()
    {
        var folder = Path.Combine(_top.Path, "Home");
        var path = Path.Combine(folder, ItemDocument.ListFile);
        File.WriteAllText(path, """
            {
              "format": "axkit-list 2",
              "item fields": [
                { "title": "Done", "type": "check", "value": false },
                { "title": "Due", "type": "date", "value": "" },
                { "note": "written by hand", "weight": 1.50 },
                { "title": "Estimate", "type": "number", "value": "" }
              ]
            }
            """);
        var list = ItemFolder.ReadConfig(folder);
        Assert.Equal(["item field 3 has no title, and is passed over"], list.Config!.Problems);

        var changed = list.Config.WithItemFields(TaskRules.TemplateWithDone(list.Config.ItemFields, false));
        Changes.Apply(new Step([FileChange.Write(path, list.Text, changed.ToText())], "Home is a plain list").Parts);

        var again = ItemFolder.ReadConfig(folder).Config!;
        Assert.Equal(["Due", "Estimate"], again.ItemFields.Select(field => field.Title));
        Assert.Equal(["item field 2 has no title, and is passed over"], again.Problems);
        Assert.Contains("},\r\n    {\r\n      \"note\": \"written by hand\",\r\n      \"weight\": 1.50\r\n    },", File.ReadAllText(path), StringComparison.Ordinal);
    }

    /// <summary>
    /// AF-11.7: while the configuration's "item fields" is no list, a change of the fields (a checklist made plain, a
    /// template applied) is refused, since it would write the new fields over what the user wrote there.
    /// </summary>
    [Fact]
    public void AChangeOfTheFieldsIsRefusedWhileTheItemFieldsAreNoList()
    {
        var folder = Path.Combine(_top.Path, "Home");
        File.WriteAllText(Path.Combine(folder, ItemDocument.ListFile), """
            {
              "format": "axkit-list 2",
              "item fields": "Done, Due"
            }
            """);
        var config = ItemFolder.ReadConfig(folder).Config!;

        var refused = TaskRules.FieldsChangeRefused(config, "Ctrl+J");
        Assert.NotNull(refused);
        Assert.StartsWith(ListConfig.ItemFieldsNotAListWords + ": Ctrl+J ", refused, StringComparison.Ordinal);
        Assert.Null(TaskRules.FieldsChangeRefused(ListConfig.New(TaskRules.DefaultTemplate), "Ctrl+J"));
        Assert.Null(TaskRules.FieldsChangeRefused(ListConfig.Parse("""{ "format": "axkit-list 2" }"""), "Ctrl+J"));
    }

    [Fact]
    public void ANewListsFolderGoesWithItsUndo()
    {
        var path = Path.Combine(_top.Path, "Garden", ItemDocument.ListFile);
        var step = new Step([FileChange.WriteInNewFolder(path, ListConfig.New(TaskRules.DefaultTemplate).ToText())], "Made Garden");
        Changes.Apply(step.Parts);
        Assert.True(Directory.Exists(Path.Combine(_top.Path, "Garden")));
        Changes.Undo(step);
        Assert.False(Directory.Exists(Path.Combine(_top.Path, "Garden")));
    }

    private static ItemDocument WithLink(string title, string link) =>
        ItemDocument.NewItem(title, [new ItemField("Waits on", FieldTypes.Link, JsonValue.Create(link), [])]);

    private static void Write(string path, ItemDocument document)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        TestLists.Write(path, document);
    }

    /// <summary>SR-65: a link that is not relative, or leads off this computer, is never opened; it reads as missing.</summary>
    [Fact]
    public void A_rooted_or_network_link_is_never_followed()
    {
        var from = Path.Combine(Path.GetTempPath(), "tasks", "Home", "Fix.json");
        Assert.Null(ItemFolder.Resolve(from, "//server/share/x.json"));
        Assert.Null(ItemFolder.Resolve(from, @"\\server\share\x.json"));
        Assert.Null(ItemFolder.Resolve(from, "C:/Windows/win.ini"));
        Assert.Equal("missing: x", Links.Spoken(from, "//server/share/x.json"));
    }
}