using System.Text.Json.Nodes;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// The query over flat JSON item files (docs/axKit/item-query.md, IQ-n), one test or more for each rule, on lists
/// written by the test in a temporary folder: a list shaped as the priorities list is, its own folder under Archive
/// beside it, and a few fields more for the types the priorities list has not.
/// </summary>
public sealed class ItemQueryTests
{
    private static readonly DateOnly Today = new(2026, 12, 21);

    private static JsonNode Text(string text) => JsonValue.Create(text);

    /// <summary>The priorities list's fields, then a date and time, a text whose title has a full stop and a text that holds levels.</summary>
    private static ListConfig Config() => ListConfig.New(
    [
        new("Done", FieldTypes.Check, JsonValue.Create(false), []),
        new("Started", FieldTypes.Date, Text(string.Empty), []),
        new("Priority", FieldTypes.Choice, Text(string.Empty), ["High", "Normal", "Low"]),
        new("Release", FieldTypes.Choice, Text(string.Empty), ["6.1", "6.2", "7.0", "Later"]),
        new("Order", FieldTypes.Number, Text(string.Empty), []),
        new("Next step", FieldTypes.Choice, Text(string.Empty), ["Build", "Measure", "Your decision"]),
        new("Waits on", FieldTypes.Link, Text(string.Empty), []),
        new("App", FieldTypes.Text, Text(string.Empty), []),
        new("Tags", FieldTypes.Text, Text(string.Empty), []),
        new("Where it is written", FieldTypes.Text, Text(string.Empty), []),
        new("Outcome", FieldTypes.Choice, Text(string.Empty), ["Built", "Dropped", "Not a fault", "Merged"]),
        new("Notes", FieldTypes.LongText, Text(string.Empty), []),
        new("Reviewed", FieldTypes.DateTime, Text(string.Empty), []),
        new("v1.2", FieldTypes.Text, Text(string.Empty), []),
        new("Details", FieldTypes.Text, Text(string.Empty), []),
    ]);

    /// <summary>A list folder named priorities with its list.json; the items are written by <see cref="Item"/>.</summary>
    private static string List(TempFolder temp)
    {
        var folder = Path.Combine(temp.Path, "priorities");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, ListConfig.FileName), Config().ToText());
        return folder;
    }

    /// <summary>An item's file: the link, the Title, then the members given as JSON text.</summary>
    private static string Item(string folder, string title, string members = "")
    {
        Directory.CreateDirectory(folder);
        var file = Path.Combine(folder, ItemFiles.FileStem(title) + ".json");
        File.WriteAllText(file, $$"""{"schema":"list.json","Title":{{JsonValue.Create(title).ToJsonString()}}{{(members.Length > 0 ? "," + members : string.Empty)}}}""");
        return file;
    }

    private static string ArchiveOf(string folder) => Path.Combine(Path.GetDirectoryName(folder)!, "Archive", Path.GetFileName(folder));

    private static Query Parsed(string text)
    {
        var parsed = ItemQuery.Parse(text, Config(), Today);
        Assert.True(parsed.Query is not null, parsed.Refused);
        return parsed.Query!;
    }

    private static string Refused(string text)
    {
        var parsed = ItemQuery.Parse(text, Config(), Today);
        Assert.Null(parsed.Query);
        return parsed.Refused!;
    }

    private static IReadOnlyList<string> Lines(string folder, string text)
    {
        var answer = ItemQuery.Answer(text, folder, Today);
        Assert.True(answer.Result is not null, answer.Refused);
        return ItemQuery.Lines(answer.Result!);
    }

    /// <summary>The titles a query finds, in its order.</summary>
    private static IReadOnlyList<string> Titles(string folder, string text)
    {
        var answer = ItemQuery.Answer(text, folder, Today);
        Assert.True(answer.Result is not null, answer.Refused);
        return [.. answer.Result!.Matched.Select(ItemQuery.TitleOf)];
    }

    // ---- IQ-1, IQ-3: one line of text, in parts between semicolons ----

    [Fact]
    public void IQ_3_a_query_is_its_conditions_open_or_closed_its_order_and_count_each_once_in_any_order()
    {
        var query = Parsed("Release is 6.1; open; by Order, Priority descending; count");
        Assert.Single(query.Conditions);
        Assert.Equal(QueryScope.Open, query.Only);
        Assert.Equal(["Order", "Priority"], query.Order.Select(key => key.Field.Title));
        Assert.Equal([false, true], query.Order.Select(key => key.Descending));
        Assert.True(query.CountOnly);

        var turned = Parsed("COUNT; by order; Closed; release is 6.1");
        Assert.Equal(QueryScope.Closed, turned.Only);
        Assert.True(turned.CountOnly);
        Assert.Equal("6.1", turned.Conditions[0].Value);

        // No conditions: every item of the half.
        Assert.Empty(Parsed("open").Conditions);
        Assert.Equal(QueryScope.Both, Parsed("Release is 6.1").Only);
    }

    [Fact]
    public void IQ_3_a_part_said_twice_an_empty_part_an_empty_query_and_an_open_quote_are_refused_each_in_one_sentence()
    {
        Assert.Equal("The query is empty: write a condition, such as Release is 6.1, or open for every open item.", Refused("  "));
        Assert.Equal("A part between semicolons is empty: write a part there, or take the semicolon away.", Refused("Release is 6.1;"));
        Assert.Equal("The query says open or closed once.", Refused("open; closed"));
        Assert.Equal("The query says count once.", Refused("count; count"));
        Assert.Equal("The query says by once: name every field to order by in it, with commas between them.", Refused("by Order; by Title"));
        Assert.Equal("The query has one part of conditions: join them with and, or with or, in that one part.", Refused("Release is 6.1; App is axTask"));
        Assert.Equal("A double quote is not closed: a value in double quotes stands alone, with a double quote inside it written twice.", Refused("Title has \"half"));
    }

    // ---- IQ-2: one list, its own folder under Archive, each file once, nothing written ----

    [Fact]
    public void IQ_2_a_query_reads_the_list_and_its_own_folder_under_Archive_and_nothing_else()
    {
        using var temp = new TempFolder("axkit-item-query");
        var list = List(temp);
        Item(list, "Open one", "\"Done\":false,\"App\":\"axTask\"");
        Item(list, "Done in the list", "\"Done\":true,\"App\":\"axTask\"");
        var archive = ArchiveOf(list);
        Item(archive, "Archived one", "\"Done\":true,\"App\":\"axTask\"");
        Item(Path.Combine(list, "inside"), "In a folder inside", "\"App\":\"axTask\"");
        Item(Path.Combine(temp.Path, "Archive", "other"), "Another list's archive", "\"App\":\"axTask\"");
        Item(Path.Combine(temp.Path, "other"), "Another list", "\"App\":\"axTask\"");
        File.WriteAllText(Path.Combine(list, ".hidden.json"), "{\"schema\":\"list.json\",\"Title\":\"Dot\",\"App\":\"axTask\"}");
        File.WriteAllText(Path.Combine(list, "notes.txt"), "{\"schema\":\"list.json\",\"Title\":\"Text file\",\"App\":\"axTask\"}");
        File.WriteAllText(Path.Combine(list, "broken.json"), "{ not json");
        File.WriteAllText(Path.Combine(list, "no link.json"), "{\"Title\":\"No link\",\"App\":\"axTask\"}");

        Assert.Equal(["Open one", "Archived one", "Done in the list"], Titles(list, "App is axTask"));
        Assert.Equal("3 items match: 1 open and 2 closed; 2 files do not read as items and are passed over.", Lines(list, "App is axTask")[^1]);

        // The list's own folder under Archive, named, with the copy of list.json the archiving leaves there: every item
        // there is closed, and nothing beside it is read.
        File.Copy(Path.Combine(list, ListConfig.FileName), Path.Combine(archive, ListConfig.FileName));
        Assert.Equal(["closed, App axTask: Archived one", "1 item matches: 0 open and 1 closed."], Lines(archive, "App is axTask"));
        Assert.True(ItemQuery.IsArchive(archive));
        Assert.Null(ItemQuery.ArchiveOf(archive));
        Assert.Equal(archive, ItemQuery.ArchiveOf(list + Path.DirectorySeparatorChar));
    }

    /// <summary>
    /// IQ-2.1, the maintainer's answer of 2026-12-22: the items axTask put into the Archive itself before Delete went into
    /// the list's own folder there stay where they are, and a query of the list finds those that say they are its own:
    /// an item's "schema" naming the list's list.json. One that names "list.json" beside it says nothing of its list and
    /// is not read; a file there that does not read is no item of the list and is not counted.
    /// </summary>
    [Fact]
    public void IQ_2_the_Archives_own_items_that_name_the_lists_configuration_are_read_closed()
    {
        using var temp = new TempFolder("axkit-item-query");
        var list = List(temp);
        Item(list, "Open one", "\"Done\":false,\"App\":\"axTask\"");
        Item(ArchiveOf(list), "In its own folder", "\"Done\":true,\"App\":\"axTask\"");
        var top = Path.Combine(temp.Path, "Archive");
        File.WriteAllText(Path.Combine(top, "Named.json"), "{\"schema\":\"../priorities/list.json\",\"Title\":\"Named\",\"Done\":false,\"App\":\"axTask\"}");
        File.WriteAllText(Path.Combine(top, "Beside.json"), "{\"schema\":\"list.json\",\"Title\":\"Beside\",\"App\":\"axTask\"}");
        File.WriteAllText(Path.Combine(top, "Other.json"), "{\"schema\":\"../other/list.json\",\"Title\":\"Other\",\"App\":\"axTask\"}");
        File.WriteAllText(Path.Combine(top, "broken.json"), "{ not json");

        Assert.Equal(["open, App axTask: Open one", "closed, App axTask: In its own folder", "closed, App axTask: Named", "3 items match: 1 open and 2 closed."], Lines(list, "App is axTask"));
        Assert.True(ItemQuery.NamesConfiguration(Path.Combine(top, "Named.json"), "../priorities/list.json", Path.Combine(list, ListConfig.FileName)));
        Assert.True(ItemQuery.NamesConfiguration(Path.Combine(top, "Named.json"), "..\\PRIORITIES\\list.json", Path.Combine(list, ListConfig.FileName)));
        Assert.False(ItemQuery.NamesConfiguration(Path.Combine(top, "Beside.json"), "list.json", Path.Combine(list, ListConfig.FileName)));
        Assert.False(ItemQuery.NamesConfiguration(Path.Combine(top, "Named.json"), Path.Combine(list, ListConfig.FileName), Path.Combine(list, ListConfig.FileName)));

        // The Archive is not a list's archive of its own: a query of a folder in it reads that folder alone.
        Assert.Null(ItemQuery.TopArchiveOf(ArchiveOf(list)));
        Assert.Equal(top, ItemQuery.TopArchiveOf(list));
    }

    [Fact]
    public void IQ_2_a_query_writes_nothing()
    {
        using var temp = new TempFolder("axkit-item-query");
        var list = List(temp);
        Item(list, "Alpha", "\"Release\":\"6.1\",\"Order\":2");
        Item(ArchiveOf(list), "Beta", "\"Done\":true,\"Release\":\"6.1\"");
        string Picture() => string.Join("\n", Directory.GetFiles(temp.Path, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal)
            .Select(file => $"{file} {File.GetLastWriteTimeUtc(file).Ticks} {File.ReadAllText(file)}"));
        var before = Picture();
        Assert.Equal(2, Titles(list, "Release is 6.1; by Order").Count);
        Assert.Equal(before, Picture());
    }

    [Fact]
    public void IQ_2_a_folder_without_a_list_json_or_with_one_that_does_not_read_is_refused()
    {
        using var temp = new TempFolder("axkit-item-query");
        var bare = Path.Combine(temp.Path, "bare");
        Item(bare, "Alpha");
        Assert.Equal("The folder has no list.json, so the fields of its items are not known.", ItemQuery.Answer("open", bare, Today).Refused);
        File.WriteAllText(Path.Combine(bare, ListConfig.FileName), "{ \"format\": \"axkit-list 1\" }");
        Assert.Equal(ItemQuery.NoConfiguration, ItemQuery.Answer("open", bare, Today).Refused);
        Assert.Equal("The list's folder is not there.", ItemQuery.Answer("open", Path.Combine(temp.Path, "gone"), Today).Refused);
    }

    // ---- IQ-4: all of these, or any of these ----

    [Fact]
    public void IQ_4_and_asks_every_condition_or_asks_one_and_the_two_are_never_mixed()
    {
        using var temp = new TempFolder("axkit-item-query");
        var list = List(temp);
        Item(list, "Alpha", "\"Release\":\"6.1\",\"App\":\"axTask\"");
        Item(list, "Beta", "\"Release\":\"6.2\",\"App\":\"axTask\"");
        Item(list, "Gamma", "\"Release\":\"6.1\",\"App\":\"axDown\"");
        Assert.Equal(["Alpha"], Titles(list, "Release is 6.1 and App is axTask"));
        Assert.Equal(["Alpha", "Beta", "Gamma"], Titles(list, "Release is 6.1 OR App is axTask"));
        Assert.Equal(["Alpha", "Beta", "Gamma"], Titles(list, "open"));

        Assert.Equal("A query joins its conditions all with and or all with or, never both.", Refused("Release is 6.1 and App is axTask or App is axDown"));
        Assert.Equal("The query ends with and: a condition is missing after it.", Refused("Release is 6.1 and"));
        Assert.Equal("A condition is missing before or.", Refused("or Release is 6.1"));
        Assert.Equal("A condition is missing before and.", Refused("Release is 6.1 and and App is axTask"));
    }

    // ---- IQ-5: a field by its title, a level below it ----

    [Fact]
    public void IQ_5_a_field_is_named_by_its_title_case_aside_even_where_the_title_holds_a_comparison_word()
    {
        var query = Parsed("where IT is written has AxKit.Core and next step is build and waits on is empty");
        Assert.Equal(["Where it is written", "Next step", "Waits on"], query.Conditions.Select(condition => condition.Field.Title));
        Assert.Equal(["AxKit.Core", "Build", string.Empty], query.Conditions.Select(condition => condition.Value));
        Assert.Equal("Title", Parsed("Title has query").Conditions[0].Field.Title);
    }

    [Fact]
    public void IQ_5_a_level_below_a_field_is_written_after_a_full_stop_and_a_full_stop_of_a_title_twice()
    {
        using var temp = new TempFolder("axkit-item-query");
        var list = List(temp);
        Item(list, "Nested", "\"Details\":{\"Link\":\"https://example.org/a\",\"Kind\":{\"Name\":\"Bug\"}}");
        Item(list, "Flat", "\"Details\":\"plain\",\"v1.2\":\"yes\"");
        Assert.Equal(["Nested"], Titles(list, "Details.Link has example.org"));
        Assert.Equal(["Nested"], Titles(list, "details.kind.name is bug"));
        Assert.Equal(["Flat"], Titles(list, "Details.Link is empty"));
        Assert.Equal(["Flat"], Titles(list, "v1..2 is yes"));
        var nested = Parsed("Details.Link has x").Conditions[0];
        Assert.Equal(("Details", "Details.Link"), (nested.Field.Title, nested.Key));
        Assert.Equal(["Link"], nested.Levels);
        Assert.Equal("Details.Link is a level below a field: it takes is, is not, has, has no, is empty and is not empty.", Refused("Details.Link before 2027-01-31"));
    }

    [Fact]
    public void IQ_5_a_field_the_list_does_not_have_and_a_condition_without_a_comparison_are_refused()
    {
        Assert.Equal("Urgency is not a field of this list; its fields: Title, Done, Started, Priority, Release, Order, Next step, Waits on, App, Tags, Where it is written, Outcome, Notes, Reviewed, v1.2, Details.", Refused("Urgency is High"));
        Assert.Equal("Release 6.1: no comparison in it; a condition is a field, a comparison and a value, such as Release is 6.1.", Refused("Release 6.1"));
        Assert.Equal("Details.: " + ItemChange.KeyRule + ".", Refused("Details. is x"));
    }

    [Fact]
    public void IQ_5_a_field_the_items_file_does_not_hold_reads_as_its_types_empty_value()
    {
        using var temp = new TempFolder("axkit-item-query");
        var list = List(temp);
        Item(list, "Bare");
        Item(list, "Full", "\"Done\":true,\"Release\":\"6.1\"");
        Assert.Equal(["Bare"], Titles(list, "Release is empty and Done is false"));
        Assert.Equal(["Bare"], Titles(list, "Release is not 6.1"));
    }

    // ---- IQ-6: the comparisons of each type, and no more ----

    [Fact]
    public void IQ_6_each_type_takes_its_own_comparisons_and_the_refusal_names_them()
    {
        Assert.Equal("Done is a check: it takes is true and is false.", Refused("Done is not true"));
        Assert.Equal("Done is a check: it takes is true and is false.", Refused("Done is empty"));
        Assert.Equal("Priority is a choice: it takes is, is not, is empty and is not empty.", Refused("Priority has Hi"));
        Assert.Equal("Order is a number: it takes is, below, above, is empty and is not empty.", Refused("Order before 3"));
        Assert.Equal("Started is a date: it takes is, before, after, is empty and is not empty.", Refused("Started below 3"));
        Assert.Equal("Reviewed is a date and time: it takes is, before, after, is empty and is not empty.", Refused("Reviewed has 2027"));
        Assert.Equal("Notes is a long text: it takes has, has no, is empty and is not empty.", Refused("Notes is regex"));
        Assert.Equal("Waits on is a link: it takes has, has no, is empty and is not empty.", Refused("Waits on is x"));
        Assert.Equal("App is a text: it takes is, is not, has, has no, is empty and is not empty.", Refused("App after axDown"));
        Assert.Equal("Order below: the value is missing.", Refused("Order below"));
    }

    [Fact]
    public void IQ_6_a_number_compares_by_its_value_and_a_date_by_its_day()
    {
        using var temp = new TempFolder("axkit-item-query");
        var list = List(temp);
        Item(list, "Two", "\"Order\":2,\"Started\":\"2026-12-20\",\"Reviewed\":\"2026-12-21T09:30\"");
        Item(list, "Ten as text", "\"Order\":\"10\",\"Started\":\"2026-12-21\",\"Reviewed\":\"2026-12-21T14:00\"");
        Item(list, "Not a number", "\"Order\":\"soon\",\"Started\":\"next week\"");
        Item(list, "None");
        Assert.Equal(["Ten as text"], Titles(list, "Order above 2"));
        Assert.Equal(["Two"], Titles(list, "Order below 10"));
        Assert.Equal(["Two"], Titles(list, "Order is 2.0"));
        Assert.Equal(["None"], Titles(list, "Order is empty"));
        Assert.Equal(["Not a number", "Ten as text", "Two"], Titles(list, "Order is not empty"));
        Assert.Equal(["Ten as text", "Two"], Titles(list, "Started before today"));
        Assert.Equal(["Ten as text"], Titles(list, "Started is today"));
        Assert.Equal(["Ten as text", "Two"], Titles(list, "Started after -1"));
        Assert.Equal(["Ten as text", "Two"], Titles(list, "Reviewed is 2026-12-21"));
        Assert.Equal(["Ten as text", "Two"], Titles(list, "Reviewed before 2026-12-21T14:00"));
        Assert.Equal(["Two"], Titles(list, "Reviewed before 2026-12-21T13:59"));
        Assert.Equal(["Ten as text"], Titles(list, "Reviewed is 2026-12-21T14:00"));
    }

    [Fact]
    public void IQ_6_before_and_after_a_date_include_the_day_itself_as_the_smart_lists_do()
    {
        using var temp = new TempFolder("axkit-item-query");
        var list = List(temp);
        Item(list, "Day before", "\"Started\":\"2027-01-30\",\"Reviewed\":\"2027-01-30T23:59\"");
        Item(list, "The day", "\"Started\":\"2027-01-31\",\"Reviewed\":\"2027-01-31T00:00\"");
        Item(list, "Day after", "\"Started\":\"2027-02-01\",\"Reviewed\":\"2027-02-01T00:00\"");
        Assert.Equal(["Day before", "The day"], Titles(list, "Started before 2027-01-31"));
        Assert.Equal(["Day after", "The day"], Titles(list, "Started after 2027-01-31"));
        Assert.Equal(["Day before", "The day"], Titles(list, "Reviewed before 2027-01-31"));
        Assert.Equal(["Day after", "The day"], Titles(list, "Reviewed after 2027-01-31"));
        Assert.Equal(["Day before", "The day"], Titles(list, "Reviewed before 2027-01-31T00:00"));
        Assert.Equal(["Day after", "The day"], Titles(list, "Reviewed after 2027-01-31T00:00"));
    }

    // ---- IQ-7: the values, as each type writes them ----

    [Fact]
    public void IQ_7_a_value_not_of_the_fields_type_is_refused_in_the_words_of_a_change()
    {
        Assert.Equal("Priority: Urgent is not one of its options: High, Normal, Low.", Refused("Priority is Urgent"));
        Assert.Equal("Done: Not true or false: yes.", Refused("Done is yes"));
        Assert.Equal("Order: Not a number: three.", Refused("Order below three"));
        Assert.Equal("Started: Not a date: tomorrow. A date in a query is 2027-01-31, today, or +3 or -3 for days from today.", Refused("Started before tomorrow"));
        Assert.Equal("Reviewed: Not a date and time: 14:00. A date and time in a query is 2027-01-31T14:00, or a date. A date in a query is 2027-01-31, today, or +3 or -3 for days from today.", Refused("Reviewed is 14:00"));
    }

    [Fact]
    public void IQ_7_a_choice_takes_its_options_spelling_and_an_option_that_starts_with_not_is_read_whole()
    {
        Assert.Equal("High", Parsed("Priority is high").Conditions[0].Value);
        var notAFault = Parsed("Outcome is Not a fault").Conditions[0];
        Assert.Equal((QueryComparison.Is, "Not a fault"), (notAFault.Comparison, notAFault.Value));
        var other = Parsed("Outcome is not Not a fault").Conditions[0];
        Assert.Equal((QueryComparison.IsNot, "Not a fault"), (other.Comparison, other.Value));
        Assert.Equal(QueryComparison.IsNot, Parsed("Outcome is not Built").Conditions[0].Comparison);
    }

    [Fact]
    public void IQ_7_a_date_is_written_as_a_day_today_or_days_from_today()
    {
        Assert.Equal(new DateTime(2026, 12, 21), Parsed("Started is today").Conditions[0].Moment);
        Assert.Equal(new DateTime(2026, 12, 24), Parsed("Started after +3").Conditions[0].Moment);
        Assert.Equal(new DateTime(2026, 12, 18), Parsed("Started before -3").Conditions[0].Moment);
        Assert.Equal(new DateTime(2027, 1, 31), Parsed("Started is 2027-01-31").Conditions[0].Moment);
        Assert.True(Parsed("Reviewed is 2027-01-31").Conditions[0].DayOnly);
        Assert.False(Parsed("Reviewed is 2027-01-31T14:00").Conditions[0].DayOnly);
    }

    [Fact]
    public void IQ_7_a_value_with_and_or_or_in_it_is_written_in_double_quotes_and_stands_alone()
    {
        using var temp = new TempFolder("axkit-item-query");
        var list = List(temp);
        Item(list, "Salt and pepper; a \"note\"");
        Item(list, "Salt alone");
        Assert.Equal(["Salt and pepper; a \"note\""], Titles(list, "Title has \"salt and pepper\""));
        Assert.Equal(["Salt and pepper; a \"note\""], Titles(list, "Title has \"a \"\"note\"\"\""));
        Assert.Equal(["Salt and pepper; a \"note\""], Titles(list, "Title has \"; a\""));
        Assert.Equal("Title: a value in double quotes stands alone, with a double quote inside it written twice.", Refused("Title has \"salt\" pepper"));
        Assert.Equal("Title: the value is empty; for a field with no value write Title is empty.", Refused("Title is \"\""));
    }

    // ---- IQ-8: a text is matched plainly, case aside, never as a pattern ----

    [Fact]
    public void IQ_8_has_finds_the_text_anywhere_is_the_whole_value_case_aside_and_no_character_is_a_pattern()
    {
        using var temp = new TempFolder("axkit-item-query");
        var list = List(temp);
        Item(list, "Regex", "\"Notes\":\"Line one.\\nHe said a.*b (6.1) [x]\",\"App\":\" axTask \"");
        Item(list, "Plain", "\"Notes\":\"aXb\",\"App\":\"axTaskbar\"");
        Assert.Equal(["Regex"], Titles(list, "Notes has a.*b (6.1) [x]"));
        Assert.Equal(["Regex"], Titles(list, "Notes has HE SAID"));
        Assert.Equal(["Plain"], Titles(list, "Notes has no ."));
        Assert.Equal(["Regex"], Titles(list, "App is AXTASK"));
        Assert.Equal(["Plain"], Titles(list, "App is not axTask"));
        Assert.Equal(["Plain", "Regex"], Titles(list, "App has task"));
    }

    // ---- IQ-9: open, closed or both ----

    [Fact]
    public void IQ_9_an_item_is_closed_when_its_Done_is_true_or_it_is_in_the_archive()
    {
        using var temp = new TempFolder("axkit-item-query");
        var list = List(temp);
        Item(list, "Open", "\"App\":\"axTask\"");
        Item(list, "Done here", "\"Done\":true,\"App\":\"axTask\"");
        Item(ArchiveOf(list), "Archived, not done", "\"Done\":false,\"App\":\"axTask\"");
        Assert.Equal(["Open"], Titles(list, "App is axTask; open"));
        Assert.Equal(["Archived, not done", "Done here"], Titles(list, "App is axTask; closed"));
        Assert.Equal(["Open", "Archived, not done", "Done here"], Titles(list, "App is axTask"));
    }

    // ---- IQ-10: the order ----

    [Fact]
    public void IQ_10_the_order_is_by_the_fields_in_turn_empty_values_last_then_title_and_open_first_without_by()
    {
        using var temp = new TempFolder("axkit-item-query");
        var list = List(temp);
        Item(list, "Item 10", "\"Priority\":\"Low\",\"Order\":1,\"Release\":\"6.1\"");
        Item(list, "Item 9", "\"Priority\":\"Low\",\"Order\":1,\"Release\":\"6.1\"");
        Item(list, "High late", "\"Priority\":\"High\",\"Order\":5,\"Release\":\"6.1\"");
        Item(list, "No order", "\"Priority\":\"High\",\"Release\":\"6.1\"");
        Item(list, "No priority", "\"Order\":3,\"Release\":\"6.1\"");
        Item(ArchiveOf(list), "Archived", "\"Done\":true,\"Order\":0,\"Release\":\"6.1\"");

        Assert.Equal(["High late", "Item 9", "Item 10", "No order", "No priority", "Archived"], Titles(list, "Release is 6.1"));
        Assert.Equal(["Archived", "Item 9", "Item 10", "No priority", "High late", "No order"], Titles(list, "Release is 6.1; by Order"));
        Assert.Equal(["High late", "No priority", "Item 9", "Item 10", "Archived", "No order"], Titles(list, "Release is 6.1; by Order descending"));
        Assert.Equal(["High late", "No order", "Item 9", "Item 10", "Archived", "No priority"], Titles(list, "Release is 6.1; by Priority, Order"));
        Assert.Equal(["Item 9", "Item 10", "High late", "No order", "Archived", "No priority"], Titles(list, "Release is 6.1; by Priority descending, Order"));
        Assert.Equal("by: name the fields to order by, with commas between them, such as by Order, Title.", Refused("by Order,"));
        Assert.StartsWith("Urgency is not a field of this list; its fields: Title, Done,", Refused("by Urgency"), StringComparison.Ordinal);
    }

    // ---- IQ-11: one line an item, and the count ----

    [Fact]
    public void IQ_11_each_item_is_one_line_with_the_fields_the_query_names_and_the_last_line_is_the_count()
    {
        using var temp = new TempFolder("axkit-item-query");
        var list = List(temp);
        Item(list, "Alpha", "\"Release\":\"6.1\",\"Order\":15,\"App\":\"axTask\",\"Notes\":\"Long\\nnotes\"");
        Item(list, "Beta", "\"Release\":\"6.1\",\"App\":\"axTask\"");
        Item(ArchiveOf(list), "Gamma", "\"Done\":true,\"Release\":\"6.1\",\"App\":\"axTask\"");
        Assert.Equal(
        [
            "open, Release 6.1, App axTask, Order 15: Alpha",
            "open, Release 6.1, App axTask, Order empty: Beta",
            "closed, Release 6.1, App axTask, Order empty: Gamma",
            "3 items match: 2 open and 1 closed.",
        ], Lines(list, "Release is 6.1 and app is axTask and Notes has no zzz and Title has a; by order, App"));
        Assert.Equal(["2 items match: 2 open and 0 closed."], Lines(list, "Release is 6.1; open; count"));
        Assert.Equal(["closed, Done true: Gamma", "1 item matches: 0 open and 1 closed."], Lines(list, "Done is true"));
        Assert.Equal(["No item matches."], Lines(list, "Release is 7.0"));
    }

    // ---- IQ-13: every file read once, no limit: a list of the priorities list's size ----

    [Fact]
    public void IQ_13_a_list_of_a_thousand_items_is_read_whole_with_no_limit()
    {
        using var temp = new TempFolder("axkit-item-query");
        var list = List(temp);
        var notes = string.Join(' ', Enumerable.Repeat("The notes of an item run long.", 60));
        for (var i = 0; i < 800; i++)
        {
            Item(list, $"Open item {i}", $"\"Release\":\"{(i % 2 == 0 ? "6.1" : "Later")}\",\"Order\":{i},\"Notes\":\"{notes}\"");
        }

        for (var i = 0; i < 200; i++)
        {
            Item(ArchiveOf(list), $"Closed item {i}", $"\"Done\":true,\"Release\":\"6.1\",\"Notes\":\"{notes}\"");
        }

        Assert.Equal(["600 items match: 400 open and 200 closed."], Lines(list, "Release is 6.1; count"));
        Assert.Equal(1001, Lines(list, "Notes has run long").Count);
    }
}
