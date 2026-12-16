using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// The one way an item's property is changed by name (<see cref="ItemChange"/>, docs/axTask/forms-framework.md
/// AF-15; the maintainer's ask of 2026-12-03): a key by a field's title, a level below it after a full stop, a value
/// checked against the field's type, several at once as one change, and the source check that no other code of
/// <c>src</c> sets a value into an item.
/// </summary>
[Trait("Holds", "user-data")]
public sealed class ItemChangeTests
{
    /// <summary>An item of a list like the priorities list: every type a field of a list may have.</summary>
    private static ItemDocument Sample() => ItemDocument.NewItem("Mend the tap",
    [
        new ItemField("Done", FieldTypes.Check, JsonValue.Create(false), []),
        new ItemField("Priority", FieldTypes.Choice, JsonValue.Create(string.Empty), ["High", "Normal", "Low"]),
        new ItemField("Due", FieldTypes.Date, JsonValue.Create(string.Empty), []),
        new ItemField("Created", FieldTypes.DateTime, JsonValue.Create(string.Empty), []),
        new ItemField("Estimate", FieldTypes.Number, JsonValue.Create(string.Empty), []),
        new ItemField("App", FieldTypes.Text, JsonValue.Create(string.Empty), []),
        new ItemField("Notes", FieldTypes.LongText, JsonValue.Create(string.Empty), []),
        new ItemField("Details", FieldTypes.Link, JsonValue.Create(string.Empty), []),
        new ItemField("Sprint", "sprint", JsonValue.Create(string.Empty), []),
        new ItemField("v1.2", FieldTypes.Text, JsonValue.Create(string.Empty), []),
    ]);

    private static JsonNode? ValueOf(ItemDocument item, string title) => item.Fields[item.IndexOf(title)].Value;

    private static string Refusal(string key, JsonNode? value) => ItemChange.Set(Sample(), key, value).Refused!;

    [Fact]
    public void A_key_is_a_title_with_its_levels_after_full_stops_and_a_titles_full_stop_is_written_twice()
    {
        Assert.Equal(["Priority"], ItemChange.Levels("Priority"));
        Assert.Equal(["Details", "Link"], ItemChange.Levels("Details.Link"));
        Assert.Equal(["Details", "Link", "Kind"], ItemChange.Levels("Details.Link.Kind"));
        Assert.Equal(["v1.2"], ItemChange.Levels("v1..2"));
        Assert.Equal(["No.", "Part"], ItemChange.Levels("No...Part"));
        Assert.Equal([string.Empty], ItemChange.Levels(string.Empty));
        Assert.Null(ItemChange.Levels("Details."));
        Assert.Null(ItemChange.Levels(".Link"));
        Assert.Null(ItemChange.Levels("Details..."));

        // Any title, made a key, reads back as that one title.
        foreach (var title in new[] { "Priority", "v1.2", "No.", "...", ".a.", "a..b", string.Empty })
        {
            Assert.Equal([title], ItemChange.Levels(ItemChange.Key(title)));
        }

        Assert.Equal($"Details.: {ItemChange.KeyRule}", Refusal("Details.", JsonValue.Create("x")));
    }

    [Fact]
    public void A_value_is_taken_as_its_fields_type_holds_it_found_without_regard_to_case()
    {
        var item = ItemChange.Set(Sample(), new Dictionary<string, JsonNode?>
        {
            ["priority"] = JsonValue.Create("high"),
            ["DUE"] = JsonValue.Create("2027-01-31"),
            ["Created"] = JsonValue.Create("2026-12-03T14:00"),
            ["Done"] = JsonValue.Create("TRUE"),
            ["Estimate"] = JsonValue.Create("3.5"),
            ["App"] = JsonValue.Create("axTask"),
            ["Notes"] = JsonValue.Create("First line\nSecond line"),
            ["Details"] = JsonValue.Create("../other/Item.json"),
            ["Sprint"] = JsonValue.Create(7),
            ["v1..2"] = JsonValue.Create("yes"),
        }).Item!;

        Assert.Equal("High", FieldTypes.TextOf(ValueOf(item, "Priority")));
        Assert.Equal("2027-01-31", FieldTypes.TextOf(ValueOf(item, "Due")));
        Assert.Equal("2026-12-03T14:00", FieldTypes.TextOf(ValueOf(item, "Created")));
        Assert.True(FieldTypes.IsTrue(ValueOf(item, "Done")));
        Assert.Equal("3.5", ValueOf(item, "Estimate")!.ToJsonString());
        Assert.Equal("axTask", FieldTypes.TextOf(ValueOf(item, "App")));
        Assert.Equal("First line\nSecond line", FieldTypes.TextOf(ValueOf(item, "Notes")));
        Assert.Equal("../other/Item.json", FieldTypes.TextOf(ValueOf(item, "Details")));
        // A type this version does not know keeps the value as it is given.
        Assert.Equal("7", ValueOf(item, "Sprint")!.ToJsonString());
        Assert.Equal("yes", FieldTypes.TextOf(ValueOf(item, "v1.2")));

        // A whole number is written as one; empty empties every type, and null is the field's empty value.
        Assert.Equal("4", ItemChange.Set(Sample(), "Estimate", JsonValue.Create("4")).Item!.Fields[5].Value!.ToJsonString());
        var emptied = ItemChange.Set(item, new Dictionary<string, JsonNode?>
        {
            ["Priority"] = JsonValue.Create(string.Empty),
            ["Due"] = JsonValue.Create(string.Empty),
            ["Estimate"] = JsonValue.Create(string.Empty),
            ["Done"] = null,
        }).Item!;
        Assert.Equal(string.Empty, FieldTypes.TextOf(ValueOf(emptied, "Priority")));
        Assert.Equal(string.Empty, FieldTypes.TextOf(ValueOf(emptied, "Due")));
        Assert.Equal(string.Empty, FieldTypes.TextOf(ValueOf(emptied, "Estimate")));
        Assert.False(FieldTypes.IsTrue(ValueOf(emptied, "Done")));
    }

    [Fact]
    public void A_value_the_type_does_not_hold_is_refused_in_words_that_name_what_it_takes()
    {
        Assert.Equal("Priority: Urgent is not one of its options: High, Normal, Low", Refusal("Priority", JsonValue.Create("Urgent")));
        Assert.Equal("Due: Not a date: tomorrow. A date is written 2027-01-31, or empty for none", Refusal("Due", JsonValue.Create("tomorrow")));
        Assert.Equal("Due: Not a date: 2027-1-31. A date is written 2027-01-31, or empty for none", Refusal("due", JsonValue.Create("2027-1-31")));
        Assert.Equal("Due: Not a date: 2027-02-30. A date is written 2027-01-31, or empty for none", Refusal("Due", JsonValue.Create("2027-02-30")));
        Assert.Equal("Created: Not a date and time: 2026-12-03. A date and time is written 2027-01-31T14:00, or empty for none", Refusal("Created", JsonValue.Create("2026-12-03")));
        Assert.Equal("Done: Not true or false: yes", Refusal("Done", JsonValue.Create("yes")));
        Assert.Equal("Estimate: Not a number: three", Refusal("Estimate", JsonValue.Create("three")));
        Assert.Equal("App: A text field holds one line", Refusal("App", JsonValue.Create("one\ntwo")));
        Assert.Equal("Title: A title is never empty", Refusal("Title", JsonValue.Create("  ")));
        Assert.Equal("Title: A title is one line", Refusal("title", JsonValue.Create("one\ntwo")));
        Assert.Equal("Priority: A list or an object is no value of a choice field", Refusal("Priority", new JsonArray("High")));
        Assert.Equal("Size: This choice has no options: add them in axJSON",
            ItemChange.Set(ItemDocument.NewItem("x", [new ItemField("Size", FieldTypes.Choice, JsonValue.Create(string.Empty), [])]), "Size", JsonValue.Create("S")).Refused);
    }

    [Fact]
    public void A_field_the_item_lacks_is_refused_by_name_unless_the_caller_may_add_it()
    {
        Assert.Equal("Urgency is not a field of this item. Its fields: Title, Done, Priority, Due, Created, Estimate, App, Notes, Details, Sprint, v1.2",
            Refusal("Urgency", JsonValue.Create("High")));
        Assert.Equal("Ver is not a field of this item. Its fields: Title, Done, Priority, Due, Created, Estimate, App, Notes, Details, Sprint, v1.2. A full stop in a field's title is written twice",
            Refusal("Ver.2", JsonValue.Create("x")));

        // Added at the end, typed by the value's own kind; a Title first.
        var added = ItemChange.Set(Sample(), new Dictionary<string, JsonNode?>
        {
            ["Kind"] = JsonValue.Create("Bug"),
            ["Size"] = JsonValue.Create(3),
            ["Flagged"] = JsonValue.Create(true),
            ["Story"] = JsonValue.Create("one\ntwo"),
        }, mayAdd: true).Item!;
        Assert.Equal(["Kind", "Size", "Flagged", "Story"], added.Fields.TakeLast(4).Select(field => field.Title));
        Assert.Equal([FieldTypes.Text, FieldTypes.Number, FieldTypes.Check, FieldTypes.LongText], added.Fields.TakeLast(4).Select(field => field.Type));

        var untitled = ItemDocument.Of([new ItemField("Done", FieldTypes.Check, JsonValue.Create(false), [])]);
        var titled = ItemChange.Set(untitled, "Title", JsonValue.Create("Mend the tap"), mayAdd: true).Item!;
        Assert.Equal(["Title", "Done"], titled.Fields.Select(field => field.Title));
        Assert.Equal("Mend the tap", titled.Title);
    }

    [Fact]
    public void Several_values_are_one_change_that_says_what_changed_or_one_refusal_that_changes_nothing()
    {
        var item = Sample();
        var changed = ItemChange.Set(item, new Dictionary<string, JsonNode?>
        {
            ["Priority"] = JsonValue.Create("Low"),
            ["Done"] = JsonValue.Create(false),
            ["due"] = JsonValue.Create("2027-01-31"),
        });

        Assert.Null(changed.Refused);
        // Done was not checked already: it is not among what changed. Each key with its field's own spelling.
        Assert.Equal(["Priority", "Due"], changed.Changes.Select(change => change.Key));
        Assert.Equal(string.Empty, FieldTypes.TextOf(changed.Changes[0].Old));
        Assert.Equal("Low", FieldTypes.TextOf(changed.Changes[0].New));
        Assert.Equal("2027-01-31", FieldTypes.TextOf(changed.Changes[1].New));
        // The item handed in stays as it was.
        Assert.Equal(string.Empty, FieldTypes.TextOf(ValueOf(item, "Priority")));

        var refused = ItemChange.Set(item, new Dictionary<string, JsonNode?> { ["Priority"] = JsonValue.Create("Low"), ["Due"] = JsonValue.Create("soon") });
        Assert.Null(refused.Item);
        Assert.Empty(refused.Changes);
        Assert.StartsWith("Due: Not a date: soon", refused.Refused, StringComparison.Ordinal);
    }

    [Fact]
    public void A_level_below_a_field_is_set_as_given_and_a_field_that_holds_a_value_has_no_levels()
    {
        var once = ItemChange.Set(Sample(), "Details.Link", JsonValue.Create("Item.json"));
        Assert.Equal("""{"Link":"Item.json"}""", ValueOf(once.Item!, "Details")!.ToJsonString());
        Assert.Equal("Details.Link", once.Changes.Single().Key);
        Assert.Null(once.Changes.Single().Old);

        // A member found without regard to case keeps its spelling; a missing level between is made.
        var twice = ItemChange.Set(once.Item!, new Dictionary<string, JsonNode?> { ["details.LINK"] = JsonValue.Create("Other.json"), ["Details.Shape.Kind"] = JsonValue.Create(2) }).Item!;
        Assert.Equal("""{"Link":"Other.json","Shape":{"Kind":2}}""", ValueOf(twice, "Details")!.ToJsonString());

        Assert.Equal("App.Kind: App holds a value, not fields of its own", ItemChange.Set(ItemChange.Set(Sample(), "App", JsonValue.Create("axTask")).Item!, "App.Kind", JsonValue.Create("x")).Refused);
        Assert.Equal("Details.Link.Kind: Link holds a value, not fields of its own", ItemChange.Set(twice, "Details.Link.Kind", JsonValue.Create("x")).Refused);
    }

    [Fact]
    public void A_change_to_an_items_file_writes_only_what_changed_and_never_a_kept_value()
    {
        var config = ListConfig.New(
        [
            new ItemField("Done", FieldTypes.Check, JsonValue.Create(false), []),
            new ItemField("Priority", FieldTypes.Choice, JsonValue.Create(string.Empty), ["High", "Normal", "Low"]),
            new ItemField("Due", FieldTypes.Date, JsonValue.Create(string.Empty), []),
        ]);
        var file = FlatItem.Parse("""{ "schema": "list.json", "Title": "Mend the tap", "Sprint": "November" }""");

        var (changed, change) = ItemChange.SetFile(file, config, ItemChange.Titled([new("Due", JsonValue.Create("2027-01-31"))]));
        Assert.Equal(["Title", "Due", "Sprint"], changed!.Values.Select(pair => pair.Key));
        Assert.Equal("2027-01-31", changed.Text("Due"));
        Assert.Equal("Due", change.Changes.Single().Key);

        var (refused, why) = ItemChange.SetFile(file, config, ItemChange.Titled([new("Sprint", JsonValue.Create("December"))]));
        Assert.Null(refused);
        Assert.StartsWith("Sprint is not a field of this item", why.Refused, StringComparison.Ordinal);

        // Without a configuration every value is a text, and a value is set where it is.
        var (plain, _) = ItemChange.SetFile(file, null, ItemChange.Titled([new("Sprint", JsonValue.Create("December"))]));
        Assert.Equal(["Title", "Sprint"], plain!.Values.Select(pair => pair.Key));
        Assert.Equal("December", plain.Text("Sprint"));
    }

    /// <summary>
    /// The class closed (the maintainer's ask of 2026-12-03, "a clean api for changing an item and its properties by
    /// name"): no file of <c>src</c> sets a value into an item's document but <see cref="ItemChange"/>, and an item's
    /// file is given a value directly only by the places named here, each for the reason written beside it.
    /// </summary>
    [Fact]
    public void Every_value_set_into_an_item_goes_through_ItemChange()
    {
        var root = SourceTexts.RepositoryRoot();
        // The document's own changes: ItemDocument has them, ItemChange alone calls them.
        string[] document = ["src/AxKit.Core/ItemDocument.cs", "src/AxKit.Core/ItemChange.cs"];
        // FlatItem.With, a value written into an item's file, outside a change by name.
        var file = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["src/AxKit.Core/FlatItem.cs"] = "the one writer: ItemView.Changed writes a change ItemChange made",
            ["src/AxTask.Core/ItemFolder.cs"] = "NewItemFile writes a new item's file from its document, whose values ItemChange set",
            ["src/AxKit.Core/Conversion/EarlierFormat.cs"] = "the converter makes an item of the current shape from one of the earlier format; no property is changed",
            ["src/AxKit.Core/Reports/ReportFiles.cs"] = "the report sender makes its report and sets its Status, Issue and Number without the list's configuration, so that a report is sent when the user's list.json does not read (RP-6)",
            ["src/AxTask.Core/OutsideReports.cs"] = "an approval writes the entry's own values, never through a configuration's view: what is signed never depends on which fields a configuration names (OR-5)",
        };

        var offenders = new List<string>();
        foreach (var path in Directory.EnumerateFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, path).Replace('\\', '/');
            if (relative.Contains("/obj/", StringComparison.Ordinal) || relative.Contains("/bin/", StringComparison.Ordinal))
            {
                continue;
            }

            var text = File.ReadAllText(path);
            if (!document.Contains(relative) && Regex.IsMatch(text, @"\.(WithValue|WithField|WithTitle)\s*\("))
            {
                offenders.Add(relative + " (a document's value)");
            }

            // ItemHistory.With is a list's configuration, not an item.
            if (!file.ContainsKey(relative) && Regex.IsMatch(text, @"(?<!ItemHistory)\.With\s*\("))
            {
                offenders.Add(relative + " (a file's value)");
            }
        }

        Assert.True(offenders.Count == 0, "A value is set into an item around ItemChange, the one way an item's property is changed (forms-framework.md AF-15): " + string.Join("; ", offenders));
        foreach (var allowed in document.Concat(file.Keys))
        {
            Assert.True(File.Exists(Path.Combine(root, allowed)), $"{allowed} is named as allowed and is not there: take it off the list");
        }
    }
}
