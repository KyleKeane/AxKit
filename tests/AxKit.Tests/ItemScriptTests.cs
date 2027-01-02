using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// The priorities list's two scripts (the root CLAUDE.md, rule 9), run by Windows PowerShell against a list in a
/// temporary folder: <c>tools/item.ps1</c> writes, notes and finishes an item, and <c>tools/item-of-commit.ps1</c>
/// marks the item a commit message names. Both name an item through <c>tools/items.ps1</c>, so words that name two
/// items are refused by both in the same way.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "items")]
public sealed class ItemScriptTests
{
    private const string Title = "axCalc: the history says its length.";

    private static ProcessResult Script(string script, string lists, params string[] arguments)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(SourceTexts.RepositoryRoot(), "tools", script) }.Concat(arguments).Concat(["-Lists", lists]))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, $"{script} did not end");
        return result;
    }

    private static ProcessResult NewItem(string lists, string title, string priority = "Low", string notes = "Small.")
    {
        PrioritiesList(lists);
        return Script("item.ps1", lists, "new", "-Title", title, "-App", "axCalc", "-Priority", priority, "-Where", "docs/axCalc/SPEC.md AC-5", "-Notes", notes);
    }

    /// <summary>The list's configuration as the priorities list has it, written when the folder has none: the scripts take an item's fields from it.</summary>
    private static void PrioritiesList(string lists)
    {
        if (!File.Exists(Path.Combine(lists, ListFile)))
        {
            WriteList(lists, "priorities");
        }
    }

    /// <summary>The name of a list's configuration in its folder.</summary>
    private const string ListFile = "list.json";

    /// <summary>
    /// A file of tests/fixtures/item-script: what axKit's own code for lists answered (AxKit.Core ListConfig, FlatItem,
    /// ItemFiles, ItemChange and ItemQuery, AxList.Core Timeline), recorded once on 2027-01-01, before that code goes.
    /// Read with the Windows line ends axList writes, whatever git checked out.
    /// </summary>
    private static string RecordedText(string name) => File.ReadAllText(Path.Combine(Fixtures.Folder(), "item-script", name)).ReplaceLineEndings("\r\n");

    private static T Recorded<T>(string name) => JsonSerializer.Deserialize<T>(RecordedText(name))!;

    /// <summary>Recorded lines with each day as it is counted from today, "{+3}", "{0}", "{-30}", written as its date.</summary>
    private static string[] OnTheDay(string[] lines, DateOnly today) =>
        [.. lines.Select(line => System.Text.RegularExpressions.Regex.Replace(line, @"\{([+-]?\d+)\}", match => DateText(today.AddDays(int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture)))))];

    private static string DateText(DateOnly day) => day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>The configuration of one of the recorded lists (item-script/lists), written into a folder, which is made.</summary>
    private static void WriteList(string folder, string list)
    {
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, ListFile), RecordedText($"lists/{list}.json"));
    }

    /// <summary>
    /// The file axList names an item's: recorded for a title with a character a file name cannot hold or a full stop at
    /// its end; a title of letters, digits, spaces and commas alone is its own file name, and no other is guessed.
    /// </summary>
    private static string FileOf(string title)
    {
        if (Recorded<Dictionary<string, string>>("file-names.json").TryGetValue(title, out var name))
        {
            return name;
        }

        Assert.True(title.Length <= 60 && title.All(c => char.IsAsciiLetterOrDigit(c) || c is ' ' or ','), $"the file name of '{title}' is not recorded");
        return title + ".json";
    }

    /// <summary>An item's file as the script wrote it: one JSON object, no name in it twice.</summary>
    private sealed class ListItem(JsonObject root)
    {
        private static readonly JsonSerializerOptions AsAxList = new() { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

        public static ListItem Parse(string text) => new(Assert.IsType<JsonObject>(JsonText.Parse(text)));

        public string Schema => Text("schema");

        /// <summary>Every name and value in the file's order, the link to the configuration left out.</summary>
        public List<KeyValuePair<string, JsonNode?>> Values => [.. root.Where(pair => pair.Key != "schema")];

        public JsonNode? Value(string name) => root[name];

        /// <summary>A text value; empty for none and for a value that is no text.</summary>
        public string Text(string name) => root[name] is JsonValue value && value.TryGetValue<string>(out var text) ? text : string.Empty;

        public bool IsTrue(string name) => root[name]?.GetValueKind() == JsonValueKind.True;

        /// <summary>The item as axList writes it: indented, one member a line, no letter escaped that need not be, with Windows line ends (new-item.json is axList's own).</summary>
        public string ToText() => root.ToJsonString(AsAxList).ReplaceLineEndings("\r\n") + "\r\n";
    }

    /// <summary>An item's value by its name, from the file as written.</summary>
    private static JsonElement Field(string file, string title)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(file));
        return document.RootElement.GetProperty(title).Clone();
    }

    /// <summary>The items of a folder: every JSON file but the list's own.</summary>
    private static string[] Items(string lists) =>
        [.. Directory.GetFiles(lists, "*.json").Where(path => !Path.GetFileName(path).Equals(ListFile, StringComparison.OrdinalIgnoreCase))];

    /// <summary>The recorded lists are lists of the format the scripts read: every member, format and type is one that <c>axkit-list 2.options.json</c> names (the tests' own copy).</summary>
    [Fact]
    public void Every_recorded_list_is_of_the_list_format()
    {
        using var options = JsonDocument.Parse(RecordedText("axkit-list 2.options.json"));
        var kinds = options.RootElement.GetProperty("kinds");
        string[] Names(string kind) => [.. kinds.GetProperty(kind).GetProperty("members").EnumerateArray().Select(member => member.GetProperty("name").GetString()!)];
        string[] Options(string kind, string name) => [.. kinds.GetProperty(kind).GetProperty("members").EnumerateArray()
            .Single(member => member.GetProperty("name").GetString() == name).GetProperty("values").EnumerateArray().Select(value => value.GetString()!)];
        List<string> Problems(string text)
        {
            using var list = JsonDocument.Parse(text);
            // "order" is the list's own order, which axList writes and the options do not name.
            var problems = list.RootElement.EnumerateObject().Select(member => member.Name).Except([.. Names("list"), "order"]).ToList();
            problems.AddRange(Options("list", "format").Contains(list.RootElement.GetProperty("format").GetString()) ? [] : ["format"]);
            foreach (var field in list.RootElement.GetProperty("item fields").EnumerateArray())
            {
                problems.AddRange(field.EnumerateObject().Select(member => member.Name).Except(Names("field")));
                var type = field.GetProperty("type").GetString()!;
                problems.AddRange(Options("field", "type").Contains(type) ? [] : [type]);
                problems.AddRange((type == "choice") == field.TryGetProperty("options", out _) ? [] : ["options of " + type]);
            }

            return problems;
        }

        var lists = Directory.GetFiles(Path.Combine(Fixtures.Folder(), "item-script", "lists"), "*.json");
        Assert.Equal(11, lists.Length);
        Assert.All(lists, list => Assert.Empty(Problems(File.ReadAllText(list))));

        Assert.Equal(["format"], Problems("""{"format":"axkit-list 1","item fields":[]}"""));
        Assert.Equal(["colour", "shade"], Problems("""{"format":"axkit-list 2","item fields":[{"title":"Done","type":"shade","colour":"red"}]}""").Order());
    }

    [Fact]
    public void A_new_item_has_the_lists_fields_and_axLists_file_name_and_a_second_of_that_name_is_refused()
    {
        using var temp = new TempFolder("axkit-item-script");
        // A note with what a writer of JSON must get right: a quote, a backslash, a line end, an apostrophe, a
        // letter beyond ASCII and the characters Windows PowerShell's own writer escapes.
        const string notes = "Small: \"quoted\", a\\b, it's <new> & café.\nSecond line.";
        var result = NewItem(temp.Path, Title, notes: notes);
        Assert.Equal(0, result.ExitCode);
        Assert.Contains("new item: " + Title, result.Output, StringComparison.Ordinal);

        // The file is named as axList names it: the colon a space, no full stop at the end.
        var file = Path.Combine(temp.Path, FileOf(Title));
        Assert.True(File.Exists(file), "the item's file is not named as axList names it");
        var bytes = File.ReadAllBytes(file);
        Assert.NotEqual(0xEF, bytes[0]);

        // The lists' one shape: the link first, the Title, then the list's fields in the list's order; and the file
        // to the letter as axList writes it, so that it reads the same whoever wrote it last.
        var text = File.ReadAllText(file);
        var item = ListItem.Parse(text);
        Assert.Equal(ListFile, item.Schema);
        Assert.Equal("Title, Done, Started, Priority, App, Tags, Due, Where it is written, Notes", string.Join(", ", item.Values.Select(pair => pair.Key)));
        Assert.Equal(item.ToText(), text);
        Assert.Equal(notes, item.Text("Notes"));
        Assert.Equal(RecordedText("new-item.json"), text);
        using var config = JsonDocument.Parse(RecordedText("lists/priorities.json"));
        Assert.Equal(config.RootElement.GetProperty("item fields").EnumerateArray().Select(field => field.GetProperty("title").GetString()), item.Values.Skip(1).Select(pair => pair.Key));

        Assert.Equal(Title, Field(file, "Title").GetString());
        Assert.False(Field(file, "Done").GetBoolean());
        Assert.Equal("Low", Field(file, "Priority").GetString());
        Assert.Equal("axCalc", Field(file, "App").GetString());
        Assert.Equal("docs/axCalc/SPEC.md AC-5", Field(file, "Where it is written").GetString());
        // A second item of that name, and a priority the list does not have: refused, the file as it was.
        var again = NewItem(temp.Path, Title, "High");
        Assert.Equal(1, again.ExitCode);
        Assert.Contains("an item of that name exists", again.Output, StringComparison.Ordinal);
        Assert.Equal(bytes, File.ReadAllBytes(file));

        var urgent = NewItem(temp.Path, "axCalc: another thing", "Urgent");
        Assert.Equal(1, urgent.ExitCode);
        Assert.Contains("High, Normal, Low", urgent.Output, StringComparison.Ordinal);
        Assert.Single(Items(temp.Path));
    }

    [Fact]
    public void A_list_of_the_earlier_format_and_one_without_a_configuration_are_refused_with_what_to_do()
    {
        using var temp = new TempFolder("axkit-item-script");
        // No list.json: the fields of a new item are not known.
        var none = Script("item.ps1", temp.Path, "new", "-Title", Title, "-App", "axCalc", "-Priority", "Low", "-Where", "x", "-Notes", "y");
        Assert.Equal(1, none.ExitCode);
        Assert.Contains("no configuration that reads", none.Output, StringComparison.Ordinal);
        Assert.Empty(Directory.GetFiles(temp.Path));

        // The earlier format: both scripts say that axList converts it, and write nothing.
        File.WriteAllText(Path.Combine(temp.Path, "list.json"), """{ "format": "axkit-list 1", "fields": [], "new item": [] }""");
        var earlier = Script("item.ps1", temp.Path, "done", "-Name", "anything");
        Assert.Equal(1, earlier.ExitCode);
        Assert.Contains("earlier format", earlier.Output, StringComparison.Ordinal);
        var commit = Script("item-of-commit.ps1", temp.Path, temp.File("message.txt", "Say the length\n\nItem: says its length\n"));
        Assert.Equal(1, commit.ExitCode);
        Assert.Contains("earlier format", commit.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void A_value_the_file_does_not_hold_yet_is_written_where_the_list_has_its_field()
    {
        // An item shows a field of its list as empty until it is given a value (hide, keep, restore): the scripts
        // write the first value where axList would, and leave a value the list does not name where it is.
        using var temp = new TempFolder("axkit-item-script");
        PrioritiesList(temp.Path);
        var file = Path.Combine(temp.Path, "Sparse.json");
        File.WriteAllText(file, """{ "schema": "list.json", "Title": "axCalc: sparse", "Priority": "Low", "Sprint": "November" }""");

        Assert.Equal(0, Script("item-of-commit.ps1", temp.Path, temp.File("message.txt", "Start it\n\nItem: sparse\n")).ExitCode);
        Assert.Equal(["Title", "Started", "Priority", "Sprint"], ListItem.Parse(File.ReadAllText(file)).Values.Select(pair => pair.Key));

        Assert.Equal(0, Script("item.ps1", temp.Path, "note", "-Name", "sparse", "-Text", "First note").ExitCode);
        Assert.Equal(0, Script("item.ps1", temp.Path, "done", "-Name", "sparse").ExitCode);
        var item = ListItem.Parse(File.ReadAllText(file));
        Assert.Equal(["Title", "Done", "Started", "Priority", "Notes", "Sprint"], item.Values.Select(pair => pair.Key));
        Assert.True(item.IsTrue("Done"));
        Assert.EndsWith(": First note.", item.Text("Notes"), StringComparison.Ordinal);
        Assert.Equal("November", item.Text("Sprint"));
        Assert.Equal(item.ToText(), File.ReadAllText(file));
    }

    [Fact]
    public void A_note_goes_in_front_with_its_date_done_checks_and_words_that_name_two_items_are_refused()
    {
        using var temp = new TempFolder("axkit-item-script");
        Assert.Equal(0, NewItem(temp.Path, Title).ExitCode);
        Assert.Equal(0, NewItem(temp.Path, "axCalc: the history is kept").ExitCode);
        var file = Path.Combine(temp.Path, FileOf(Title));
        var other = Path.Combine(temp.Path, FileOf("axCalc: the history is kept"));
        var otherBefore = File.ReadAllBytes(other);

        // "history" is in both titles: neither is written.
        var two = Script("item.ps1", temp.Path, "note", "-Name", "history", "-Text", "Never written");
        Assert.Equal(1, two.ExitCode);
        Assert.Contains("names 2 items", two.Output, StringComparison.Ordinal);
        Assert.Equal("Small.", Field(file, "Notes").GetString());
        Assert.Equal(1, Script("item.ps1", temp.Path, "done", "-Name", "history").ExitCode);
        Assert.Equal(1, Script("item.ps1", temp.Path, "done", "-Name", "no such words").ExitCode);

        var note = Script("item.ps1", temp.Path, "note", "-Name", "SAYS ITS LENGTH", "-Text", "The words are decided");
        Assert.Equal(0, note.ExitCode);
        // The stamp is the clock's day and time, "yyyy-MM-dd HH:mm", read by the script; the test holds its form and that
        // the moment is the clock's (between the minute before the run and the minute after it).
        var written = Field(file, "Notes").GetString()!;
        var match = System.Text.RegularExpressions.Regex.Match(written, @"^(\d{4}-\d{2}-\d{2} \d{2}:\d{2}): The words are decided\. Small\.$");
        Assert.True(match.Success, written);
        var stamped = DateTime.ParseExact(match.Groups[1].Value, "yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture);
        Assert.InRange(stamped, DateTime.Now.AddMinutes(-3), DateTime.Now.AddMinutes(1));

        Assert.False(Field(file, "Done").GetBoolean());
        var done = Script("item.ps1", temp.Path, "done", "-Name", "says its length");
        Assert.Equal(0, done.ExitCode);
        Assert.Contains("marked done: " + Title, done.Output, StringComparison.Ordinal);
        Assert.True(Field(file, "Done").GetBoolean());
        Assert.Equal(otherBefore, File.ReadAllBytes(other));
    }

    /// <summary>The maintainer's ask of 2026-11-23: done items move into the top folder's Archive, in a list of the same name that still reads, and leave the list.</summary>
    [Fact]
    public void Archive_moves_the_done_items_into_the_archive_with_the_lists_configuration()
    {
        using var temp = new TempFolder("axkit-item-script");
        var lists = Path.Combine(temp.Path, "priorities");
        Assert.Equal(0, NewItem(lists, Title).ExitCode);
        Assert.Equal(0, NewItem(lists, "axCalc: the history is kept").ExitCode);
        Assert.Contains("no item is done", Script("item.ps1", lists, "archive").Output, StringComparison.Ordinal);

        Assert.Equal(0, Script("item.ps1", lists, "done", "-Name", "says its length").ExitCode);
        var archived = Script("item.ps1", lists, "archive");
        Assert.Equal(0, archived.ExitCode);
        Assert.Contains("archived: 1 done item(s)", archived.Output, StringComparison.Ordinal);

        var archive = Path.Combine(temp.Path, "Archive", "priorities");
        Assert.Equal([FileOf("axCalc: the history is kept")], Items(lists).Select(Path.GetFileName));
        Assert.Equal([FileOf(Title)], Items(archive).Select(Path.GetFileName));
        Assert.True(File.Exists(Path.Combine(archive, ListFile)));
        Assert.True(Field(Items(archive)[0], "Done").GetBoolean());

        // A second done item of the same name gets axList's next free name.
        Assert.Equal(0, NewItem(lists, Title).ExitCode);
        Assert.Equal(0, Script("item.ps1", lists, "done", "-Name", "says its length").ExitCode);
        Assert.Equal(0, Script("item.ps1", lists, "archive").ExitCode);
        Assert.Contains(Path.GetFileNameWithoutExtension(FileOf(Title)) + " - 2.json", Items(archive).Select(Path.GetFileName));
    }

    /// <summary>The record of open and closed items, found by words of the title, notes or place; it changes nothing.</summary>
    [Fact]
    public void Find_reads_the_open_and_the_closed_items_by_every_word_as_plain_text_and_changes_nothing()
    {
        using var temp = new TempFolder("axkit-item-script");
        var lists = Path.Combine(temp.Path, "priorities");
        const string openTitle = "axCalc: the open one";
        const string closedTitle = "axFile: the closed one";
        Assert.Equal(0, NewItem(lists, openTitle, "High", "The cache [old] holds 3.5 files, a*b.").ExitCode);
        Assert.Equal(0, NewItem(lists, closedTitle, "Low", "A cache fault, seen with the screen reader.").ExitCode);
        Assert.Equal(0, Script("item.ps1", lists, "note", "-Name", "the closed one", "-Text", "Nothing else").ExitCode);
        Assert.Equal(0, Script("item.ps1", lists, "set", "-Name", "the closed one", "-Field", "App", "-Value", "axFile").ExitCode);
        Assert.Equal(0, Script("item.ps1", lists, "set", "-Name", "the closed one", "-Field", "Tags", "-Value", "speech").ExitCode);
        Assert.Equal(0, Script("item.ps1", lists, "done", "-Name", "the closed one").ExitCode);
        Assert.Equal(0, Script("item.ps1", lists, "archive").ExitCode);
        var archive = Path.Combine(temp.Path, "Archive", "priorities");
        var before = Directory.GetFiles(lists).Concat(Directory.GetFiles(archive)).OrderBy(path => path, StringComparer.Ordinal)
            .ToDictionary(path => path, File.ReadAllBytes);

        // With -Closed a word of the notes finds both halves: the open first, each with its two lines and the counts.
        var both = Script("item.ps1", lists, "find", "-Words", "CACHE", "-Closed");
        Assert.Equal(0, both.ExitCode);
        var lines = Lines(both);
        Assert.StartsWith("open, axCalc, Priority High: " + openTitle, lines[0], StringComparison.Ordinal);
        Assert.Contains("The cache [old] holds 3.5 files", lines[1], StringComparison.Ordinal);
        Assert.StartsWith("closed, axFile, Priority Low, Tags speech: " + closedTitle, lines[2], StringComparison.Ordinal);
        Assert.Equal("1 open and 1 closed items hold these words.", lines[^1]);

        // Without -Closed the open items alone are listed, and the closed are counted on the last line.
        var openOnly = Lines(Script("item.ps1", lists, "find", "-Words", "CACHE"));
        Assert.Equal([lines[0], lines[1], "1 open items hold these words, and 1 closed ones not listed: -Closed lists them."], openOnly);
        var closedOnly = Script("item.ps1", lists, "find", "-Words", "cache closed screen");
        Assert.Equal(1, closedOnly.ExitCode);
        Assert.Equal(["No open item holds these words; 1 closed item(s) do: -Closed lists them."], Lines(closedOnly));

        // Every word must be there, taken together over the title, notes and place.
        Assert.Equal(0, Script("item.ps1", lists, "find", "-Words", "cache closed screen", "-Closed").ExitCode);
        Assert.Equal(1, Script("item.ps1", lists, "find", "-Words", "cache closed 3.5", "-Closed").ExitCode);

        // A character a pattern would read is matched as written.
        Assert.Equal(0, Script("item.ps1", lists, "find", "-Words", "[old] 3.5 a*b").ExitCode);
        Assert.Equal(1, Script("item.ps1", lists, "find", "-Words", "3x5").ExitCode);
        Assert.Equal(1, Script("item.ps1", lists, "find", "-Words", "[a-z]").ExitCode);
        Assert.Equal(1, Script("item.ps1", lists, "find", "-Words", ".*").ExitCode);

        Assert.Equal("1 open and 0 closed items hold these words.", Lines(Script("item.ps1", lists, "find", "-Words", "cache", "-Only", "open"))[^1]);
        Assert.Equal("0 open and 1 closed items hold these words.", Lines(Script("item.ps1", lists, "find", "-Words", "cache", "-Only", "closed"))[^1]);
        Assert.Equal("0 open and 1 closed items hold these words.", Lines(Script("item.ps1", lists, "find", "-Words", "cache", "-App", "axFile", "-Closed"))[^1]);
        Assert.Equal("0 open and 1 closed items hold these words.", Lines(Script("item.ps1", lists, "find", "-Words", "cache", "-Tag", "speech", "-Closed"))[^1]);

        // Words only in the title: no second line.
        var titled = Lines(Script("item.ps1", lists, "find", "-Words", "open one"));
        Assert.Equal(2, titled.Length);

        // -Commits reads this repository's log; no commit names these items, so the lines are the same.
        Assert.Equal(lines, Lines(Script("item.ps1", lists, "find", "-Words", "CACHE", "-Commits", "-Closed")));

        // -Titles: the first line of each item alone, no stretch of the notes; the count the same.
        Assert.Equal(5, lines.Length);
        var titles = Script("item.ps1", lists, "find", "-Words", "CACHE", "-Titles", "-Closed");
        Assert.Equal(0, titles.ExitCode);
        Assert.Equal([lines[0], lines[2], lines[^1]], Lines(titles));

        // Nothing found: the sentence and exit code 1; lists not beside the repository: 2.
        var none = Script("item.ps1", lists, "find", "-Words", "nothing like this");
        Assert.Equal(1, none.ExitCode);
        Assert.Equal("No item holds these words.", Lines(none)[^1]);
        Assert.Equal(2, Script("item.ps1", Path.Combine(temp.Path, "not-there"), "find", "-Words", "cache").ExitCode);

        // Nothing was written: every file as it was, and no file more.
        var after = Directory.GetFiles(lists).Concat(Directory.GetFiles(archive)).OrderBy(path => path, StringComparer.Ordinal)
            .ToDictionary(path => path, File.ReadAllBytes);
        Assert.Equal(before.Keys, after.Keys);
        foreach (var path in before.Keys)
        {
            Assert.Equal(before[path], after[path]);
        }
    }

    [Fact]
    public void Without_the_list_the_item_script_says_so_and_ends_with_1()
    {
        using var temp = new TempFolder("axkit-item-script");
        var result = Script("item.ps1", Path.Combine(temp.Path, "not-there"), "done", "-Name", "anything");
        Assert.Equal(1, result.ExitCode);
        Assert.Contains("the priorities list is not beside this repository", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void A_commit_message_marks_the_one_item_its_words_name_and_is_refused_for_two()
    {
        using var temp = new TempFolder("axkit-item-script");
        var lists = Path.Combine(temp.Path, "lists");
        Directory.CreateDirectory(lists);
        Assert.Equal(0, NewItem(lists, Title).ExitCode);
        Assert.Equal(0, NewItem(lists, "axCalc: the history is kept").ExitCode);
        var file = Path.Combine(lists, FileOf(Title));

        var two = Script("item-of-commit.ps1", lists, temp.File("two.txt", "Say the length\n\nItem: history\n"));
        Assert.Equal(1, two.ExitCode);
        Assert.Contains("names 2 items", two.Output, StringComparison.Ordinal);
        Assert.Equal(string.Empty, Field(file, "Started").GetString());

        var started = Script("item-of-commit.ps1", lists, temp.File("one.txt", "Say the length\n\nItem done: says its length\n"));
        Assert.Equal(0, started.ExitCode);
        Assert.Equal(DateTime.Now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), Field(file, "Started").GetString());
        Assert.True(Field(file, "Done").GetBoolean());

        // The scripts share one way of naming an item, and the rule names the tool where every session reads it.
        var root = SourceTexts.RepositoryRoot();
        Assert.Contains("items.ps1", File.ReadAllText(Path.Combine(root, "tools", "item-of-commit.ps1")), StringComparison.Ordinal);
        Assert.Contains("items.ps1", File.ReadAllText(Path.Combine(root, "tools", "item.ps1")), StringComparison.Ordinal);
        Assert.Contains("tools/item.ps1", File.ReadAllText(Path.Combine(root, "CLAUDE.md")), StringComparison.Ordinal);
    }

    // ---- set: one value by its field's name (AxKit.Core ItemChange, forms-framework.md AF-15; the maintainer's ask of 2026-12-03) ----

    /// <summary>A list with every type set checks: the priorities list's fields, with Release, a number, a date and time and a link.</summary>
    private static void TypedList(string lists) => WriteList(lists, "typed");

    [Fact]
    public void Set_changes_one_value_by_its_fields_name_with_the_checks_and_words_of_the_one_way_of_changing_an_item()
    {
        using var temp = new TempFolder("axkit-item-script");
        var lists = Path.Combine(temp.Path, "priorities");
        TypedList(lists);
        Assert.Equal(0, Script("item.ps1", lists, "new", "-Title", Title, "-App", "axCalc", "-Priority", "Low", "-Where", "docs/axCalc/SPEC.md AC-5", "-Notes", "Small.").ExitCode);
        var file = Path.Combine(lists, FileOf(Title));

        // Each type takes its own form, the field found without regard to case, the option in its own spelling.
        string[][] taken =
        [
            ["priority", "high", "Priorities list, Priority High: " + Title],
            ["Due", "2027-01-31", "Priorities list, Due 2027-01-31: " + Title],
            ["estimate", "3", "Priorities list, Estimate 3: " + Title],
            ["Reviewed", "2026-12-03T14:00", "Priorities list, Reviewed 2026-12-03T14:00: " + Title],
            ["Done", "FALSE", "Priorities list, Done false: " + Title],
            ["Details.Link", "Other item.json", "Priorities list, Details.Link Other item.json: " + Title],
            ["Started", string.Empty, "Priorities list, Started empty: " + Title],
        ];
        foreach (var one in taken)
        {
            var result = Script("item.ps1", lists, "set", "-Name", "says its length", "-Field", one[0], "-Value", one[1]);
            Assert.Equal(0, result.ExitCode);
            Assert.Equal([one[2]], Lines(result));
        }

        var item = ListItem.Parse(File.ReadAllText(file));
        Assert.Equal("High", item.Text("Priority"));
        Assert.Equal("2027-01-31", item.Text("Due"));
        Assert.Equal("3", item.Value("Estimate")!.ToJsonString());
        Assert.Equal("2026-12-03T14:00", item.Text("Reviewed"));
        Assert.False(item.IsTrue("Done"));
        Assert.Equal("""{"Link":"Other item.json"}""", item.Value("Details")!.ToJsonString());
        // Written to the letter as axList writes it, a level below a field included.
        Assert.Equal(item.ToText(), File.ReadAllText(file));

        // Refused in the words of axList's one way of changing an item (AxKit.Core ItemChange, recorded), and nothing written.
        var before = File.ReadAllBytes(file);
        var refused = Recorded<Dictionary<string, string>>("set-refused.json");
        Assert.Equal(11, refused.Count);
        foreach (var (change, words) in refused)
        {
            var one = change.Split(" = ");
            var result = Script("item.ps1", lists, "set", "-Name", "says its length", "-Field", one[0], "-Value", one[1]);
            Assert.Equal(1, result.ExitCode);
            Assert.Equal(["Not written: " + words + "."], Lines(result));
        }

        Assert.Equal(["Not written: the Title is changed in axList, which renames the item's file with it."], Lines(Script("item.ps1", lists, "set", "-Name", "says its length", "-Field", "title", "-Value", "x")));
        Assert.Equal(1, Script("item.ps1", lists, "set", "-Name", "says its length", "-Field", "Due").ExitCode);
        Assert.Equal(before, File.ReadAllBytes(file));

        // release is the short way of set -Field Release.
        Assert.Equal(["Priorities list, Release 6.1: " + Title], Lines(Script("item.ps1", lists, "release", "-Name", "says its length", "-Release", "6.1")));
        Assert.Equal("6.1", ListItem.Parse(File.ReadAllText(file)).Text("Release"));
        Assert.Equal(["Not written: Release: 7.0 is not one of its options: 6.0.0, 6.1, Later."], Lines(Script("item.ps1", lists, "release", "-Name", "says its length", "-Release", "7.0")));

        // Done set to true waits for the maintainer's open asks, as done does.
        AsksList(lists);
        Assert.Equal(0, Script("item.ps1", lists, "ask", "-Text", EdgeAsk, "-Name", "says its length", "-Kind", "Decision").ExitCode);
        Assert.Equal([OpenStepsRefusal(1, EdgeAsk.TrimEnd('.'))], Lines(Script("item.ps1", lists, "set", "-Name", "says its length", "-Field", "done", "-Value", "true")));
        Assert.False(ListItem.Parse(File.ReadAllText(file)).IsTrue("Done"));
    }

    // ---- The target dates: list -Field Due (docs/axKit/road-to-6.md section 5; the maintainer, 2026-12-02) ----

    [Fact]
    public void A_date_field_lists_the_open_dated_items_earliest_first_and_the_session_line_is_not_ok_while_one_is_past()
    {
        using var temp = new TempFolder("axkit-item-script");
        var lists = Path.Combine(temp.Path, "priorities");
        TypedList(lists);
        string Day(int days) => DateTime.Now.AddDays(days).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        foreach (var (title, priority) in new[] { ("axCalc: later work, in two parts", "High"), ("axCalc: late work", "Low"), ("axCalc: work of today", "Normal"), ("axCalc: work without a date", "Low"), ("axCalc: finished work", "Low") })
        {
            Assert.Equal(0, Script("item.ps1", lists, "new", "-Title", title, "-App", "axCalc", "-Priority", priority, "-Where", "x", "-Notes", "y").ExitCode);
        }

        // Nothing dated yet: the session's line is calm.
        var none = Script("item.ps1", lists, "list", "-Field", "Due", "-Summary");
        Assert.Equal(0, none.ExitCode);
        Assert.Equal(["target dates: none set: ok"], Lines(none));

        Assert.Equal(0, Script("item.ps1", lists, "set", "-Name", "later work", "-Field", "Due", "-Value", Day(59)).ExitCode);
        Assert.Equal(0, Script("item.ps1", lists, "release", "-Name", "later work", "-Release", "6.0.0").ExitCode);
        Assert.Equal(0, Script("item.ps1", lists, "set", "-Name", "work of today", "-Field", "Due", "-Value", Day(0)).ExitCode);
        Assert.Equal(0, Script("item.ps1", lists, "set", "-Name", "finished work", "-Field", "Due", "-Value", Day(-9)).ExitCode);
        Assert.Equal(0, Script("item.ps1", lists, "done", "-Name", "finished work").ExitCode);

        // Today's date is not past: the line names each dated open item with its days, and is ok.
        var calm = Script("item.ps1", lists, "list", "-Field", "Due", "-Summary");
        Assert.Equal(0, calm.ExitCode);
        Assert.Equal([$"target dates: axCalc: work of today {Day(0)} (today); axCalc: later work, in two parts {Day(59)} (59 days): ok"], Lines(calm));

        // A date past: first, marked past, and the line asks for a decision.
        Assert.Equal(0, Script("item.ps1", lists, "set", "-Name", "late work", "-Field", "due", "-Value", Day(-3)).ExitCode);
        var past = Script("item.ps1", lists, "list", "-Field", "Due", "-Summary");
        Assert.Equal(1, past.ExitCode);
        Assert.Equal([$"target dates: axCalc: late work {Day(-3)} (3 days past); axCalc: work of today {Day(0)} (today); axCalc: later work, in two parts {Day(59)} (59 days): decide: raise its priority or move its date (tools\\item.ps1 set)"], Lines(past));

        // The list: the open dated items, the earliest first, each with its date, its days, its Release and its Priority; a done item and one without a date are left out.
        var listed = Script("item.ps1", lists, "list", "-Field", "due");
        Assert.Equal(0, listed.ExitCode);
        Assert.Equal(
        [
            $"{Day(-3)} (3 days past), no release, Priority Low: axCalc: late work",
            $"{Day(0)} (today), no release, Priority Normal: axCalc: work of today",
            $"{Day(59)} (59 days), Release 6.0.0, Priority High: axCalc: later work, in two parts",
            "Priorities list, 3 open item(s) with a Due date, 1 past",
        ], Lines(listed));

        // A field that is no date keeps the list by its text; its summary is refused with what to do.
        Assert.Equal(["High: axCalc: later work, in two parts", "Priorities list, 1 open item(s) with Release holding '6.0'"], Lines(Script("item.ps1", lists, "list", "-Field", "Release", "-Value", "6.0")));
        var notDate = Script("item.ps1", lists, "list", "-Field", "Release", "-Summary");
        Assert.Equal(1, notDate.ExitCode);
        Assert.Equal(["target dates: the list's items have no date field Release (list.json, \"item fields\"): add it there, or name the date field"], Lines(notDate));

        // tools\session-start.ps1 prints that line as the script gives it.
        var session = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "tools", "session-start.ps1"));
        Assert.Contains("Invoke-Check 'item.ps1' @('list', '-Field', 'Due', '-Summary')", session, StringComparison.Ordinal);
        Assert.Contains("'^target dates: '", session, StringComparison.Ordinal);
    }

    // ---- The timeline: item.ps1 timeline (docs/axList/SPEC.md TK-4.13; the maintainer, 2026-12-03) ----

    /// <summary>
    /// What axList's own rules gave for the list of the test below (AxList.Core Timeline, recorded for every day of a
    /// year, 2027-01-01): the script lays the list in its own words, and must give the same. With hours of work a day the
    /// answer depends on the weekday it is asked on, so there is one for each; without, one for all.
    /// </summary>
    private static string[] TimelineOfAxList(string key, DateOnly today) => OnTheDay(Recorded<Dictionary<string, string[]>>("timeline.json")[key], today);

    [Fact]
    public void The_timeline_lays_the_open_items_in_the_order_of_work_as_axList_does_and_the_session_line_names_one_late()
    {
        using var temp = new TempFolder("axkit-item-script");
        var lists = Path.Combine(temp.Path, "priorities");
        TypedList(lists);
        var today = DateOnly.FromDateTime(DateTime.Now);
        string Day(int days) => DateText(today.AddDays(days));
        void Write(string title, string priority, string estimate, string due, bool done = false) =>
            File.WriteAllText(Path.Combine(lists, title + ".json"), $$"""{"schema":"list.json","Title":"{{title}}","Done":{{(done ? "true" : "false")}},"Priority":"{{priority}}","Due":"{{due}}","Estimate":{{estimate}}}""");

        // Names in axList's order of names (Item 9 before Item 10), a priority of each kind and none, an estimate as a
        // number, as a text, of a fraction and none, dates ahead, today and past, and a done item, which is not on it.
        Write("Item 10", "Normal", "8", Day(1));
        Write("Item 9", "Normal", "2.5", string.Empty);
        Write("Big work", "High", "\"12\"", Day(60));
        Write("No estimate", string.Empty, "\"\"", Day(-400));
        Write("Small", "Low", "1", Day(0));
        Write("Finished", "High", "3", string.Empty, done: true);

        // Without the hours a day: the sums, and nothing is late.
        Assert.Equal(TimelineOfAxList("no hours a day", today), Lines(Script("item.ps1", lists, "timeline")));

        // The list's own order first among the items of one priority, and the hours of the weekdays alone.
        WriteList(lists, "typed-with-hours");
        var laid = Script("item.ps1", lists, "timeline");
        Assert.Equal(0, laid.ExitCode);
        var expected = TimelineOfAxList(today.DayOfWeek.ToString(), today);
        Assert.Equal(expected, Lines(laid));
        Assert.StartsWith("1. Big work: High, 12 hours, due ", expected[0], StringComparison.Ordinal);
        Assert.StartsWith("2. Item 10: Normal, 8 hours", expected[1], StringComparison.Ordinal);
        Assert.Contains("days late", expected[4], StringComparison.Ordinal);

        // The session's line names each item late on the timeline, and is not ok.
        var summary = Script("item.ps1", lists, "list", "-Field", "Due", "-Summary");
        Assert.Equal(1, summary.ExitCode);
        var line = Assert.Single(Lines(summary));
        Assert.Contains($"No estimate {Day(-400)} (400 days past; late on the timeline by ", line, StringComparison.Ordinal);
        Assert.EndsWith(": decide: raise its priority, move its date, or cut what stands before it (tools\\item.ps1 timeline)", line, StringComparison.Ordinal);

        // A setting that does not read is said, and gives no days.
        WriteList(lists, "typed-with-no-such-day");
        Assert.EndsWith("; the timeline's settings do not read: Days worked: Funday is not a day of the week. Write the days with commas between them, such as Monday, Tuesday, Wednesday, or empty for every day", Lines(Script("item.ps1", lists, "timeline"))[^1], StringComparison.Ordinal);

        // A list whose items have no Estimate has no timeline.
        WriteList(lists, "done-alone");
        var none = Script("item.ps1", lists, "timeline");
        Assert.Equal(1, none.ExitCode);
        Assert.Contains("no Estimate field", none.Output, StringComparison.Ordinal);
    }

    // ---- The asks of the maintainer: the list "asks" beside the priorities (the maintainer's ask of 2026-12-03) ----

    private const string LongAsk = "Run the history check with NVDA listening and say what it read aloud for the long history.";
    private const string EdgeAsk = "Decide the sound of the edge.";

    private static readonly string Today = DateTime.Now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>The asks list's configuration as proposed for the real one, beside the priorities folder; gives the asks folder.</summary>
    private static string AsksList(string priorities)
    {
        var asks = Path.Combine(Path.GetDirectoryName(priorities)!, "asks");
        WriteList(asks, "asks");
        return asks;
    }

    /// <summary>The lines a script printed, without empty ones.</summary>
    private static string[] Lines(ProcessResult result) =>
        [.. (result.Output ?? string.Empty).ReplaceLineEndings("\n").Split('\n').Select(line => line.TrimEnd()).Where(line => line.Length > 0)];

    /// <summary>The refusal of an item's Done while its asks are open, word for word.</summary>
    private static string OpenStepsRefusal(int count, string sentences) =>
        $"Not marked done: {count} step(s) of the maintainer's are open for it: {sentences}. When a step is done, write it with tools\\item.ps1 answered -Ask ... -How ...; a step that is no longer needed is answered with -How 'not needed: <why>'.";

    [Fact]
    public void An_ask_is_written_with_and_without_its_item_and_words_that_name_no_open_item_or_two_are_refused()
    {
        using var temp = new TempFolder("axkit-item-script");
        var lists = Path.Combine(temp.Path, "priorities");
        Assert.Equal(0, NewItem(lists, Title).ExitCode);
        Assert.Equal(0, NewItem(lists, "axCalc: the history is kept").ExitCode);
        Assert.Equal(0, NewItem(lists, "axCalc: the old finished thing").ExitCode);
        Assert.Equal(0, Script("item.ps1", lists, "done", "-Name", "old finished thing").ExitCode);

        // Without the asks list: said, nothing written.
        var missing = Script("item.ps1", lists, "ask", "-Text", EdgeAsk, "-Kind", "Decision");
        Assert.Equal(1, missing.ExitCode);
        Assert.Contains("Not written: the asks list is not beside the priorities list", missing.Output, StringComparison.Ordinal);
        var asks = AsksList(lists);

        // Words that name two items, none, or only a done one; a kind the list lacks; a Command without its line and a line without Command.
        var two = Script("item.ps1", lists, "ask", "-Text", EdgeAsk, "-Name", "history", "-Kind", "Hearing");
        Assert.Equal(1, two.ExitCode);
        Assert.StartsWith("Not written: 'history' names 2 items; use more of the title:", Lines(two)[0], StringComparison.Ordinal);
        var none = Script("item.ps1", lists, "ask", "-Text", EdgeAsk, "-Name", "nothing like it");
        Assert.Equal(1, none.ExitCode);
        Assert.Equal("Not written: no open item's title holds 'nothing like it'.", Lines(none)[0]);
        var finished = Script("item.ps1", lists, "ask", "-Text", EdgeAsk, "-Name", "old finished thing");
        Assert.Equal(1, finished.ExitCode);
        Assert.StartsWith("Not written: no open item's title holds 'old finished thing'.", Lines(finished)[0], StringComparison.Ordinal);
        Assert.Equal("Not written: the kind 'Wish' is not one of the asks list's: Command, Decision, Hearing, Other.", Lines(Script("item.ps1", lists, "ask", "-Text", EdgeAsk, "-Kind", "Wish"))[0]);
        Assert.Equal("Not written: an ask of the kind Command needs -Command <the exact line he runs>.", Lines(Script("item.ps1", lists, "ask", "-Text", EdgeAsk, "-Kind", "Command"))[0]);
        Assert.Equal("Not written: -Command goes with the kind Command, not Decision.", Lines(Script("item.ps1", lists, "ask", "-Text", EdgeAsk, "-Kind", "Decision", "-Command", "x"))[0]);
        Assert.Empty(Items(asks));

        // With its item: the item's full title is stored; a -Command alone makes the kind Command.
        var with = Script("item.ps1", lists, "ask", "-Text", LongAsk, "-Name", "says its length", "-Command", @".\nvda-pass.ps1 axCalc");
        Assert.Equal(0, with.ExitCode);
        Assert.Equal(["Asks list, new: " + LongAsk + " (for: " + Title + ")"], Lines(with));
        var file = Path.Combine(asks, FileOf(LongAsk));
        var item = ListItem.Parse(File.ReadAllText(file));
        Assert.Equal("Title, Item, Kind, Command, Asked, Done, Confirmed, Notes", string.Join(", ", item.Values.Select(pair => pair.Key)));
        Assert.Equal(item.ToText(), File.ReadAllText(file));
        Assert.Equal(Title, item.Text("Item"));
        Assert.Equal("Command", item.Text("Kind"));
        Assert.Equal(@".\nvda-pass.ps1 axCalc", item.Text("Command"));
        Assert.Equal(Today, item.Text("Asked"));
        Assert.False(item.IsTrue("Done"));

        // Without an item; and the same sentence twice is refused.
        var without = Script("item.ps1", lists, "ask", "-Text", EdgeAsk, "-Kind", "decision");
        Assert.Equal(["Asks list, new: " + EdgeAsk + " (for: no item)"], Lines(without));
        var edge = ListItem.Parse(File.ReadAllText(Path.Combine(asks, FileOf(EdgeAsk))));
        Assert.Equal(string.Empty, edge.Text("Item"));
        Assert.Equal("Decision", edge.Text("Kind"));
        Assert.Equal("Not written: an ask of that sentence exists: Decide the sound of the edge.json.", Lines(Script("item.ps1", lists, "ask", "-Text", EdgeAsk, "-Kind", "Decision"))[0]);
        Assert.Equal(2, Items(asks).Length);
    }

    [Fact]
    public void The_open_asks_are_listed_oldest_first_and_the_session_line_says_both_states()
    {
        using var temp = new TempFolder("axkit-item-script");
        var lists = Path.Combine(temp.Path, "priorities");
        Assert.Equal(0, NewItem(lists, Title).ExitCode);
        var asks = AsksList(lists);

        Assert.Equal(["Asks list: nothing is open."], Lines(Script("item.ps1", lists, "asks")));
        var calm = Script("item.ps1", lists, "asks", "-Summary");
        Assert.Equal(0, calm.ExitCode);
        Assert.Equal(["asks of the maintainer: none open: ok"], Lines(calm));

        Assert.Equal(0, Script("item.ps1", lists, "ask", "-Text", LongAsk, "-Name", "says its length", "-Command", @".\nvda-pass.ps1 axCalc").ExitCode);
        Assert.Equal(0, Script("item.ps1", lists, "ask", "-Text", EdgeAsk, "-Kind", "Decision").ExitCode);
        // The edge's ask was asked four days ago: it is the oldest, though written second.
        var edgeFile = Path.Combine(asks, FileOf(EdgeAsk));
        var fourDaysAgo = DateTime.Now.AddDays(-4).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        File.WriteAllText(edgeFile, File.ReadAllText(edgeFile).Replace($"\"Asked\": \"{Today}\"", $"\"Asked\": \"{fourDaysAgo}\"", StringComparison.Ordinal));

        var listed = Script("item.ps1", lists, "asks");
        Assert.Equal(0, listed.ExitCode);
        Assert.Equal(
        [
            "Asks list: 2 open, the oldest first.",
            "4 days, Decision: " + EdgeAsk + " (for: no item)",
            "today, Command: " + LongAsk + " (for: " + Title + ")",
            @"    command: .\nvda-pass.ps1 axCalc",
        ], Lines(listed));

        // The session's line: each sentence shortened to 60 characters, and not ok while an ask is open.
        var open = Script("item.ps1", lists, "asks", "-Summary");
        Assert.Equal(1, open.ExitCode);
        Assert.Equal(["asks of the maintainer: 2 open, the oldest 4 days: Decide the sound of the edge; Run the history check with NVDA listening and say what it..."], Lines(open));

        // tools\session-start.ps1 prints that line as the script gives it, and asks for nothing more of it.
        var session = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "tools", "session-start.ps1"));
        Assert.Contains("Invoke-Check 'item.ps1' @('asks', '-Summary')", session, StringComparison.Ordinal);
        Assert.Contains("'^asks of the maintainer: '", session, StringComparison.Ordinal);
    }

    [Fact]
    public void An_item_is_not_done_while_its_ask_is_open_by_the_form_or_the_commit_and_an_answer_needs_how_it_is_known()
    {
        using var temp = new TempFolder("axkit-item-script");
        var lists = Path.Combine(temp.Path, "priorities");
        Assert.Equal(0, NewItem(lists, Title).ExitCode);
        var asks = AsksList(lists);
        var file = Path.Combine(lists, FileOf(Title));
        Assert.Equal(0, Script("item.ps1", lists, "ask", "-Text", LongAsk, "-Name", "says its length", "-Command", @".\nvda-pass.ps1 axCalc").ExitCode);
        Assert.Equal(0, Script("item.ps1", lists, "ask", "-Text", "Hear the history read.", "-Name", "says its length", "-Kind", "Hearing").ExitCode);
        var refusal = OpenStepsRefusal(2, "Hear the history read; " + LongAsk.TrimEnd('.'));

        // The form refuses, in these words.
        var done = Script("item.ps1", lists, "done", "-Name", "says its length");
        Assert.Equal(1, done.ExitCode);
        Assert.Equal([refusal], Lines(done));
        Assert.False(Field(file, "Done").GetBoolean());

        // The commit hook refuses "Item done:" with the same words and writes nothing; "Item:" passes.
        var commitDone = Script("item-of-commit.ps1", lists, temp.File("done.txt", "Finish it\n\nItem done: says its length\n"));
        Assert.Equal(1, commitDone.ExitCode);
        Assert.Equal(["Commit refused. " + refusal], Lines(commitDone));
        Assert.False(Field(file, "Done").GetBoolean());
        Assert.Equal(string.Empty, Field(file, "Started").GetString());
        var commitWork = Script("item-of-commit.ps1", lists, temp.File("work.txt", "Work on it\n\nItem: says its length\n"));
        Assert.Equal(0, commitWork.ExitCode);
        Assert.Equal(Today, Field(file, "Started").GetString());

        // An answer without -How, or with an empty one, is refused, and the ask stays open.
        const string howRefusal = "Not written: an answer needs -How <how it is known to be done>: what was seen, such as a session-start line that says ok, a file that is there, or the maintainer's own word in the conversation; a step that is no longer needed is answered with -How 'not needed: <why>'.";
        Assert.Equal([howRefusal], Lines(Script("item.ps1", lists, "answered", "-Ask", "history check")));
        Assert.Equal([howRefusal], Lines(Script("item.ps1", lists, "answered", "-Ask", "history check", "-How", "   ")));
        Assert.StartsWith("Not written: no open ask's sentence holds 'no such step'.", Lines(Script("item.ps1", lists, "answered", "-Ask", "no such step", "-How", "x"))[0], StringComparison.Ordinal);
        Assert.Equal("Not written: 'history' names 2 open asks; use more of the sentence:", Lines(Script("item.ps1", lists, "answered", "-Ask", "history", "-How", "x"))[0]);
        var askFile = Path.Combine(asks, FileOf(LongAsk));
        Assert.False(ListItem.Parse(File.ReadAllText(askFile)).IsTrue("Done"));

        // Answered: Done, and Confirmed says the day and how it was known.
        var answered = Script("item.ps1", lists, "answered", "-Ask", "history check", "-How", "his own word in the conversation");
        Assert.Equal(0, answered.ExitCode);
        Assert.Equal(["Asks list, answered: " + LongAsk], Lines(answered));
        var ask = ListItem.Parse(File.ReadAllText(askFile));
        Assert.True(ask.IsTrue("Done"));
        Assert.Equal($"{Today}: his own word in the conversation", ask.Text("Confirmed"));

        // One step still open: still refused, naming that one.
        Assert.Equal([OpenStepsRefusal(1, "Hear the history read")], Lines(Script("item.ps1", lists, "done", "-Name", "says its length")));
        Assert.Equal(0, Script("item.ps1", lists, "answered", "-Ask", "Hear the history", "-How", "not needed: the history is read by the window script").ExitCode);

        // Nothing open: the commit's Item done: marks it.
        var finish = Script("item-of-commit.ps1", lists, temp.File("finish.txt", "Finish it\n\nItem done: says its length\n"));
        Assert.Equal(0, finish.ExitCode);
        Assert.True(Field(file, "Done").GetBoolean());

        // And the form marks an item done once its ask is answered.
        const string kept = "axCalc: the history is kept";
        Assert.Equal(0, NewItem(lists, kept).ExitCode);
        Assert.Equal(0, Script("item.ps1", lists, "ask", "-Text", "Choose where the history is kept.", "-Name", "is kept", "-Kind", "Decision").ExitCode);
        Assert.Equal([OpenStepsRefusal(1, "Choose where the history is kept")], Lines(Script("item.ps1", lists, "done", "-Name", "is kept")));
        Assert.Equal(0, Script("item.ps1", lists, "answered", "-Ask", "Choose where", "-How", "his own word in the conversation").ExitCode);
        Assert.Equal(["Priorities list, marked done: " + kept], Lines(Script("item.ps1", lists, "done", "-Name", "is kept")));
        Assert.Equal(["Asks list: nothing is open."], Lines(Script("item.ps1", lists, "asks")));
    }

    /// <summary>The entries of a "from" file as JSON, written beside the list and never in it.</summary>
    private static string Entries(TempFolder temp, params object[] entries) =>
        temp.File("entries/" + Guid.NewGuid().ToString("N") + ".json", JsonSerializer.Serialize(entries));

    [Fact]
    public void Several_forms_from_one_file_run_in_order_and_a_long_text_arrives_as_written()
    {
        using var temp = new TempFolder("axkit-item-script");
        var lists = Path.Combine(temp.Path, "priorities");
        PrioritiesList(lists);
        // What a command line would need a script around: quotes of both kinds, a dollar sign, a backslash, a
        // backtick and a line break.
        const string text = "It said \"12 entries\" for $14 of C:\\work\\a.txt, it's `this`.\nSecond line.";
        var file = Entries(temp,
            new { form = "new", title = Title, app = "axCalc", priority = "Low", where = "docs/axCalc/SPEC.md AC-5", notes = "Small." },
            new { form = "note", name = "says its length", text },
            new { form = "set", name = "says its length", field = "Priority", value = "High" });

        var result = Script("item.ps1", lists, "from", "-EntriesFile",file);

        Assert.True(result.ExitCode == 0, result.Output);
        Assert.Equal(3, Lines(result).Length);
        var item = Path.Combine(lists, FileOf(Title));
        Assert.Contains(text, Field(item, "Notes").GetString(), StringComparison.Ordinal);
        Assert.Equal("High", Field(item, "Priority").GetString());
    }

    [Fact]
    public void A_file_with_an_unknown_form_or_option_writes_nothing_and_a_refused_entry_stops_the_run_there()
    {
        using var temp = new TempFolder("axkit-item-script");
        var lists = Path.Combine(temp.Path, "priorities");
        PrioritiesList(lists);
        var first = new { form = "new", title = Title, app = "axCalc", priority = "Low", where = "docs", notes = "Small." };

        // Every entry is read before the first is written.
        var option = Script("item.ps1", lists, "from", "-EntriesFile",Entries(temp, first, new { form = "note", name = "says its length", words = "no option" }));
        Assert.Equal(1, option.ExitCode);
        Assert.Contains("entry 2 has 'words', which is no option", option.Output, StringComparison.Ordinal);
        var form = Script("item.ps1", lists, "from", "-EntriesFile",Entries(temp, first, new { form = "archive" }));
        Assert.Equal(1, form.ExitCode);
        Assert.Contains("entry 2 has the form 'archive'", form.Output, StringComparison.Ordinal);
        Assert.Equal(1, Script("item.ps1", lists, "from", "-EntriesFile",Path.Combine(temp.Path, "none.json")).ExitCode);
        Assert.Empty(Items(lists));

        // A refusal of the script's own, met on a copy of the lists first, stops the run before anything is written:
        // neither the first entry nor the third.
        var stopped = Script("item.ps1", lists, "from", "-EntriesFile",Entries(temp,
            first,
            new { form = "note", name = "no such item anywhere", text = "Lost." },
            new { form = "new", title = "axCalc: another thing", app = "axCalc", priority = "Low", where = "docs", notes = "Small." }));
        Assert.Equal(1, stopped.ExitCode);
        Assert.Contains("no item's title holds 'no such item anywhere'", stopped.Output, StringComparison.Ordinal);
        Assert.Contains("Stopped at entry 2 of 3, tried first on a copy of the lists: nothing of the file is written.", stopped.Output, StringComparison.Ordinal);
        Assert.Empty(Items(lists));
    }

    [Fact]
    public void A_file_with_missing_fields_names_every_one_at_once_and_notes_and_text_stand_for_each_other()
    {
        using var temp = new TempFolder("axkit-item-script");
        var lists = Path.Combine(temp.Path, "priorities");
        PrioritiesList(lists);

        // Two entries, three fields missing: one refusal names them all, by the entry's own names, and writes nothing.
        var lacking = Script("item.ps1", lists, "from", "-EntriesFile", Entries(temp,
            new { form = "new", title = Title, priority = "Low", notes = "Small." },
            new { form = "note", name = "says its length" }));
        Assert.Equal(1, lacking.ExitCode);
        Assert.Equal(["Not written: the file lacks fields, so nothing of it is: entry 1 (new) lacks \"app\", \"where\"; entry 2 (note) lacks \"text\"."], Lines(lacking));
        Assert.Empty(Items(lists));

        // A new item's text given as "text", and a note's as "notes": each is taken.
        var crossed = Script("item.ps1", lists, "from", "-EntriesFile", Entries(temp,
            new { form = "new", title = Title, app = "axCalc", priority = "Low", where = "docs", text = "Small." },
            new { form = "note", name = "says its length", notes = "Decided." }));
        Assert.True(crossed.ExitCode == 0, crossed.Output);
        var item = Path.Combine(lists, FileOf(Title));
        Assert.EndsWith(": Decided. Small.", Field(item, "Notes").GetString(), StringComparison.Ordinal);

        // Both names in one entry: refused, with the right one named.
        var both = Script("item.ps1", lists, "from", "-EntriesFile", Entries(temp,
            new { form = "note", name = "says its length", notes = "One.", text = "Two." }));
        Assert.Equal(1, both.ExitCode);
        Assert.Contains("a note's text is \"text\"", both.Output, StringComparison.Ordinal);

        // A direct new without several options names them all at once too.
        var direct = Script("item.ps1", lists, "new", "-Title", "axCalc: another thing", "-Priority", "Low");
        Assert.Equal(1, direct.ExitCode);
        Assert.Equal(["Not written: a new item needs -App, -Where, -Notes."], Lines(direct));
    }

    // ---- A list for a project's work: Order, Next step, Waits on, Outcome (docs/axList/SPEC.md section 5a; the maintainer's decision of 2026-12-20) ----

    private const string OutcomeOptions = "Built, Dropped, Not a fault, Merged";

    /// <summary>The priorities list's configuration with the four fields of a project's work, and without Due.</summary>
    private static void WorkList(string lists) => WriteList(lists, "work");

    /// <summary>The Done when of <see cref="NewWork"/>'s items: an item of a phase of 6 says when it is done.</summary>
    private const string WorkDoneWhen = "it is built";

    private static ProcessResult NewWork(string lists, string title, string priority, params string[] more) =>
        Script("item.ps1", lists, ["new", "-Title", title, "-App", "axCalc", "-Priority", priority, "-Where", "x", "-Notes", "y", "-Release", "6.1", "-DoneWhen", WorkDoneWhen, .. more]);

    private static string WorkFile(string lists, string title) => Path.Combine(lists, FileOf(title));

    [Fact]
    public void A_long_note_and_a_long_Notes_come_from_a_file_and_a_file_with_the_words_or_a_missing_file_is_a_usage_error()
    {
        using var temp = new TempFolder("axkit-item-script");
        var lists = Path.Combine(temp.Path, "priorities");
        WorkList(lists);
        var long_ = "Caf\u00e9 \"quoted\" $dollar `tick`\nSecond line, " + new string('x', 3000);
        var notesFile = Path.Combine(temp.Path, "notes.txt");
        File.WriteAllText(notesFile, long_, new System.Text.UTF8Encoding(false));

        var made = Script("item.ps1", lists, "new", "-Title", "From a file", "-App", "axCalc", "-Priority", "Low", "-Where", "x", "-NotesFile", notesFile);
        Assert.True(made.ExitCode == 0, made.Output);
        Assert.Equal(long_, Field(WorkFile(lists, "From a file"), "Notes").GetString());

        var textFile = Path.Combine(temp.Path, "text.txt");
        File.WriteAllText(textFile, "Caf\u00e9 note \"q\"", new System.Text.UTF8Encoding(false));
        var noted = Script("item.ps1", lists, "note", "-Name", "From a file", "-TextFile", textFile);
        Assert.True(noted.ExitCode == 0, noted.Output);
        Assert.Contains(": Caf\u00e9 note \"q\"", Field(WorkFile(lists, "From a file"), "Notes").GetString(), StringComparison.Ordinal);

        // The file and the words together, and a file that is not there: exit 2, nothing written.
        var both = Script("item.ps1", lists, "new", "-Title", "Both", "-App", "axCalc", "-Priority", "Low", "-Where", "x", "-Notes", "y", "-NotesFile", notesFile);
        Assert.Equal(2, both.ExitCode);
        Assert.False(File.Exists(WorkFile(lists, "Both")));
        Assert.Equal(2, Script("item.ps1", lists, "note", "-Name", "From a file", "-Text", "y", "-TextFile", textFile).ExitCode);
        var missing = Script("item.ps1", lists, "new", "-Title", "Gone", "-App", "axCalc", "-Priority", "Low", "-Where", "x", "-NotesFile", Path.Combine(temp.Path, "nothing.txt"));
        Assert.Equal(2, missing.ExitCode);
        Assert.Contains("nothing.txt", missing.Output, StringComparison.Ordinal);
        Assert.False(File.Exists(WorkFile(lists, "Gone")));
    }

    [Fact]
    public void A_new_item_with_fields_missing_or_outside_their_lists_is_refused_once_naming_every_one_with_its_allowed_values()
    {
        using var temp = new TempFolder("axkit-item-script");
        var lists = Path.Combine(temp.Path, "priorities");
        WorkList(lists);

        var many = Script("item.ps1", lists, "new", "-Title", "Wrong", "-App", "axCalc", "-Priority", "Urgent", "-Release", "7.0", "-Next", "Soon", "-Where", "x");
        Assert.Equal(1, many.ExitCode);
        var line = Assert.Single(Lines(many));
        Assert.Contains("-Notes", line, StringComparison.Ordinal);
        Assert.Contains("-Priority 'Urgent' is not one of High, Normal, Low", line, StringComparison.Ordinal);
        Assert.Contains("-Release '7.0' is not one of 6.1, 6.2, Later", line, StringComparison.Ordinal);
        Assert.Contains("-Next 'Soon' is not one of Build, Measure,", line, StringComparison.Ordinal);
        Assert.False(File.Exists(WorkFile(lists, "Wrong")));

        // The counterexample: the same item right is written.
        var right = Script("item.ps1", lists, "new", "-Title", "Wrong", "-App", "axCalc", "-Priority", "High", "-Release", "6.1", "-Next", "Build", "-Where", "x", "-Notes", "y", "-DoneWhen", WorkDoneWhen);
        Assert.True(right.ExitCode == 0, right.Output);
        Assert.True(File.Exists(WorkFile(lists, "Wrong")));
    }

    [Fact]
    public void Waits_on_takes_the_words_of_one_title_as_axLists_link_and_refuses_the_item_itself_a_circle_and_unclear_words()
    {
        using var temp = new TempFolder("axkit-item-script");
        var lists = Path.Combine(temp.Path, "priorities");
        WorkList(lists);
        foreach (var title in new[] { "Alpha work", "Beta work", "Gamma work" })
        {
            Assert.Equal(0, NewWork(lists, title, "Normal").ExitCode);
        }

        var alpha = WorkFile(lists, "Alpha work");
        var beta = WorkFile(lists, "Beta work");
        var gamma = WorkFile(lists, "Gamma work");

        // Written as axList writes a link: the path from the item's own folder to the other item's file (IA-D3).
        Assert.Equal(["Priorities list, Waits on Beta work: Alpha work"], Lines(Script("item.ps1", lists, "set", "-Name", "Alpha", "-Field", "waits on", "-Value", "beta")));
        Assert.Equal(FileOf("Beta work"), ListItem.Parse(File.ReadAllText(alpha)).Text("Waits on"));
        Assert.Equal(0, Script("item.ps1", lists, "set", "-Name", "Beta", "-Field", "Waits on", "-Value", "Gamma work").ExitCode);

        // The item itself, a circle, words that name several items or none: refused, nothing written.
        var before = File.ReadAllBytes(gamma);
        Assert.Equal(["Not written: Waits on: a circle: Gamma work would wait on Alpha work, which waits on Beta work, which waits on Gamma work."], Lines(Script("item.ps1", lists, "set", "-Name", "Gamma", "-Field", "Waits on", "-Value", "Alpha")));
        Assert.Equal(["Not written: Waits on: an item does not wait on itself."], Lines(Script("item.ps1", lists, "set", "-Name", "Gamma", "-Field", "Waits on", "-Value", "Gamma")));
        Assert.StartsWith("Not written: Waits on: 'work' names 3 items; use more of the title:", Lines(Script("item.ps1", lists, "set", "-Name", "Gamma", "-Field", "Waits on", "-Value", "work"))[0], StringComparison.Ordinal);
        Assert.Equal(["Not written: Waits on: no item's title holds 'nothing such'."], Lines(Script("item.ps1", lists, "set", "-Name", "Gamma", "-Field", "Waits on", "-Value", "nothing such")));
        Assert.Equal(before, File.ReadAllBytes(gamma));

        // Empty takes the link away.
        Assert.Equal(["Priorities list, Waits on empty: Beta work"], Lines(Script("item.ps1", lists, "set", "-Name", "Beta", "-Field", "Waits on", "-Value", string.Empty)));
        Assert.Equal(string.Empty, ListItem.Parse(File.ReadAllText(beta)).Text("Waits on"));
        Assert.Equal(0, Script("item.ps1", lists, "set", "-Name", "Beta", "-Field", "Waits on", "-Value", "Gamma").ExitCode);

        // Done names the open items that waited on it; the archive keeps every link pointing where it did, both the
        // links to the moved item and the links it holds, as axList's archive does.
        Assert.Equal(["Done when: " + WorkDoneWhen, "Priorities list, marked done, Outcome Built: Beta work", "Waited on it, now free: Alpha work"], Lines(Script("item.ps1", lists, "done", "-Name", "Beta", "-Outcome", "built")));
        Assert.Equal(0, Script("item.ps1", lists, "archive").ExitCode);
        var archived = Path.Combine(temp.Path, "Archive", "priorities", "Beta work.json");
        Assert.True(File.Exists(archived));
        Assert.Equal("../Archive/priorities/Beta work.json", ListItem.Parse(File.ReadAllText(alpha)).Text("Waits on"));
        Assert.Equal("../../priorities/Gamma work.json", ListItem.Parse(File.ReadAllText(archived)).Text("Waits on"));
        Assert.Equal(string.Empty, ListItem.Parse(File.ReadAllText(gamma)).Text("Waits on"));
    }

    /// <summary>The sweep's "Done without an Outcome" (2026-12-22): set -Field Outcome reaches a done item in the Archive, and only that field does.</summary>
    [Fact]
    public void Set_reaches_a_done_item_in_the_archive_for_its_outcome_alone()
    {
        using var temp = new TempFolder("axkit-item-script");
        var lists = Path.Combine(temp.Path, "priorities");
        WorkList(lists);
        Assert.Equal(0, NewWork(lists, "Alpha work", "Normal").ExitCode);
        // Done by hand without its Outcome, as items were before the field, then archived.
        var alpha = WorkFile(lists, "Alpha work");
        File.WriteAllText(alpha, File.ReadAllText(alpha).Replace("\"Done\": false", "\"Done\": true", StringComparison.Ordinal));
        Assert.Equal(0, Script("item.ps1", lists, "archive").ExitCode);
        var archived = Path.Combine(temp.Path, "Archive", "priorities", "Alpha work.json");
        Assert.True(File.Exists(archived));

        // Another field, or another form, is refused with where the item is; nothing is written.
        var before = File.ReadAllBytes(archived);
        Assert.Equal(["Not written: 'Alpha' names a done item in the Archive (Alpha work): set -Field Outcome alone reaches it there."], Lines(Script("item.ps1", lists, "set", "-Name", "Alpha", "-Field", "Priority", "-Value", "High")));
        Assert.Equal(1, Script("item.ps1", lists, "note", "-Name", "Alpha", "-Text", "Late.").ExitCode);
        Assert.Equal(before, File.ReadAllBytes(archived));

        // The Outcome is written in the Archive, checked against the field's options.
        Assert.Equal([$"Not written: Outcome: Finished is not one of its options: {OutcomeOptions}."], Lines(Script("item.ps1", lists, "set", "-Name", "Alpha", "-Field", "Outcome", "-Value", "Finished")));
        Assert.Equal(["Priorities list, Outcome Built: Alpha work (a done item, in the Archive)"], Lines(Script("item.ps1", lists, "set", "-Name", "Alpha", "-Field", "outcome", "-Value", "built")));
        Assert.Equal("Built", ListItem.Parse(File.ReadAllText(archived)).Text("Outcome"));
    }

    [Fact]
    public void Done_on_a_work_list_needs_its_outcome_and_a_list_without_the_field_refuses_one()
    {
        using var temp = new TempFolder("axkit-item-script");
        var lists = Path.Combine(temp.Path, "priorities");
        WorkList(lists);
        Assert.Equal(0, NewWork(lists, "Alpha work", "Normal").ExitCode);
        var alpha = WorkFile(lists, "Alpha work");
        var before = File.ReadAllBytes(alpha);

        Assert.Equal([$"Not written: say how the item ended with -Outcome <one of {OutcomeOptions}>."], Lines(Script("item.ps1", lists, "done", "-Name", "Alpha")));
        Assert.Equal([$"Not written: Outcome: Finished is not one of its options: {OutcomeOptions}."], Lines(Script("item.ps1", lists, "done", "-Name", "Alpha", "-Outcome", "Finished")));
        Assert.Equal([$"Not written: an item of this list is closed with done -Outcome <one of {OutcomeOptions}>, which says how it ended."], Lines(Script("item.ps1", lists, "set", "-Name", "Alpha", "-Field", "Done", "-Value", "true")));
        Assert.Equal(before, File.ReadAllBytes(alpha));

        var done = Script("item.ps1", lists, "from", "-EntriesFile", Entries(temp, new { form = "done", name = "Alpha", outcome = "not a fault" }));
        Assert.Equal(0, done.ExitCode);
        Assert.Equal(["Done when: " + WorkDoneWhen, "Priorities list, marked done, Outcome Not a fault: Alpha work"], Lines(done));
        var item = ListItem.Parse(File.ReadAllText(alpha));
        Assert.True(item.IsTrue("Done"));
        Assert.Equal("Not a fault", item.Text("Outcome"));

        // A commit that finishes an item built it: the hook's "Item done:" writes Outcome Built with Done.
        Assert.Equal(0, NewWork(lists, "Beta work", "Normal").ExitCode);
        Assert.Equal(0, Script("item-of-commit.ps1", lists, temp.File("finish.txt", "Finish it\n\nItem done: Beta work\n")).ExitCode);
        var finished = ListItem.Parse(File.ReadAllText(WorkFile(lists, "Beta work")));
        Assert.True(finished.IsTrue("Done"));
        Assert.Equal("Built", finished.Text("Outcome"));

        // A list without the field: done as before, and -Outcome refused.
        var plain = Path.Combine(temp.Path, "plain", "priorities");
        Assert.Equal(0, NewItem(plain, Title).ExitCode);
        Assert.Equal(["Not written: the list's items have no field 'Outcome' (list.json, \"item fields\"), so -Outcome is not taken here."], Lines(Script("item.ps1", plain, "done", "-Name", "says its length", "-Outcome", "Built")));
        Assert.Equal(["Priorities list, marked done: " + Title], Lines(Script("item.ps1", plain, "done", "-Name", "says its length")));
    }

    [Fact]
    public void An_ask_sets_its_items_next_step_by_its_kind_and_the_answers_carry_it_on()
    {
        using var temp = new TempFolder("axkit-item-script");
        var lists = Path.Combine(temp.Path, "priorities");
        WorkList(lists);
        AsksList(lists);
        Assert.Equal(0, NewWork(lists, "Alpha work", "Normal", "-Next", "build").ExitCode);
        Assert.Equal(0, NewWork(lists, "Beta work", "Normal").ExitCode);
        string Step(string title) => ListItem.Parse(File.ReadAllText(WorkFile(lists, title))).Text("Next step");
        Assert.Equal("Build", Step("Alpha work"));

        Assert.Equal(["Asks list, new: Decide the edge. (for: Alpha work; its Next step: Your decision)"], Lines(Script("item.ps1", lists, "ask", "-Text", "Decide the edge.", "-Name", "Alpha", "-Kind", "Decision")));
        Assert.Equal("Your decision", Step("Alpha work"));
        Assert.Equal(0, Script("item.ps1", lists, "ask", "-Text", "Hear the edge.", "-Name", "Alpha", "-Kind", "Hearing").ExitCode);
        Assert.Equal("Your hearing", Step("Alpha work"));

        // While another ask of the item stays open, its step follows that one, and -Next is refused.
        Assert.Equal(["Not written: 1 other ask(s) of the item stay open, and its Next step follows them: -Next goes with the answer of the last."], Lines(Script("item.ps1", lists, "answered", "-Ask", "Hear the edge", "-How", "x", "-Next", "Build")));
        Assert.Equal(["Asks list, answered: Hear the edge.", "Priorities list, Next step Your decision: Alpha work"], Lines(Script("item.ps1", lists, "answered", "-Ask", "Hear the edge", "-How", "his word")));
        Assert.Equal("Your decision", Step("Alpha work"));

        // The last one answered without -Next: the maintainer's step is emptied, said in one line.
        Assert.Equal(["Asks list, answered: Decide the edge.", "Priorities list, no next step now: Alpha work. Give it one with tools\\item.ps1 set -Field 'Next step'."], Lines(Script("item.ps1", lists, "answered", "-Ask", "Decide the edge", "-How", "his word")));
        Assert.Equal(string.Empty, Step("Alpha work"));

        // A command is the maintainer's step; answered with -Next, the new step is set, checked against the options.
        Assert.Equal(["Asks list, new: Run the check. (for: Beta work; its Next step: Your step)"], Lines(Script("item.ps1", lists, "ask", "-Text", "Run the check.", "-Name", "Beta", "-Command", @".\check.ps1")));
        Assert.Equal(["Not written: Next step: Fly is not one of its options: Build, Measure, Design together, Your decision, Your hearing, Your step, Waits."], Lines(Script("item.ps1", lists, "answered", "-Ask", "Run the check", "-How", "x", "-Next", "Fly")));
        Assert.Equal("Your step", Step("Beta work"));
        Assert.Equal(["Asks list, answered: Run the check.", "Priorities list, Next step Measure: Beta work"], Lines(Script("item.ps1", lists, "answered", "-Ask", "Run the check", "-How", "seen", "-Next", "measure")));
        Assert.Equal("Measure", Step("Beta work"));

        // A list without Next step: the ask is written as before, and -Next is refused.
        var plain = Path.Combine(temp.Path, "plain", "priorities");
        Assert.Equal(0, NewItem(plain, Title).ExitCode);
        AsksList(plain);
        Assert.Equal(["Asks list, new: " + EdgeAsk + " (for: " + Title + ")"], Lines(Script("item.ps1", plain, "ask", "-Text", EdgeAsk, "-Name", "says its length", "-Kind", "Decision")));
        Assert.Equal(["Not written: the list's items have no field 'Next step' (list.json, \"item fields\"), so -Next is not taken here."], Lines(Script("item.ps1", plain, "answered", "-Ask", "edge", "-How", "x", "-Next", "Build")));
    }

    [Fact]
    public void Plan_prints_a_release_in_the_order_of_work_with_what_is_next_for_the_assistant_and_for_the_maintainer()
    {
        using var temp = new TempFolder("axkit-item-script");
        var lists = Path.Combine(temp.Path, "priorities");
        WorkList(lists);
        Assert.Equal(0, NewWork(lists, "Gamma build", "Normal", "-Order", "2", "-Next", "Build").ExitCode);
        Assert.Equal(0, NewWork(lists, "Alpha decide", "High", "-Order", "1", "-Next", "Your decision").ExitCode);
        Assert.Equal(0, NewWork(lists, "Beta measure, waiting", "Low", "-Order", "1", "-Next", "Measure", "-WaitsOn", "Gamma build").ExitCode);
        Assert.Equal(0, NewWork(lists, "Epsilon without order", "High", "-Next", "Build").ExitCode);
        Assert.Equal(0, NewWork(lists, "Zeta without either", "Normal").ExitCode);
        Assert.Equal(0, Script("item.ps1", lists, "new", "-Title", "Other release", "-App", "axCalc", "-Priority", "High", "-Where", "x", "-Notes", "y", "-Release", "6.2", "-Order", "1", "-Next", "Build", "-DoneWhen", WorkDoneWhen).ExitCode);
        Assert.Equal(0, NewWork(lists, "Finished one", "High", "-Order", "1", "-Next", "Build").ExitCode);
        Assert.Equal(0, Script("item.ps1", lists, "done", "-Name", "Finished", "-Outcome", "Built").ExitCode);
        Assert.Equal(FileOf("Gamma build"), ListItem.Parse(File.ReadAllText(WorkFile(lists, "Beta measure, waiting"))).Text("Waits on"));

        // new checks its three options as set does, and refuses them where the list has no such field.
        Assert.Equal(["Not written: Order: Not a number: three."], Lines(NewWork(lists, "Refused", "Low", "-Order", "three")));
        Assert.Equal(["Not written: Next step: Soon is not one of its options: Build, Measure, Design together, Your decision, Your hearing, Your step, Waits."], Lines(NewWork(lists, "Refused", "Low", "-Next", "Soon")));
        Assert.False(File.Exists(WorkFile(lists, "Refused")));

        var plan = Script("item.ps1", lists, "plan", "-Release", "6.1");
        Assert.Equal(0, plan.ExitCode);
        Assert.Equal(
        [
            "1. Order 1, Your decision, High: Alpha decide",
            "2. Order 1, Measure, Low, waits on Gamma build: Beta measure, waiting",
            "3. Order 2, Build, Normal: Gamma build",
            "4. no order, Build, High: Epsilon without order",
            "5. no order, no next step, Normal: Zeta without either",
            "Next for the assistant: Build: Gamma build",
            "Next for the maintainer: Your decision: Alpha decide",
            "Priorities list, release 6.1: 5 open item(s) in the order of work, 2 without an Order, 1 without a Next step",
        ], Lines(plan));

        // The item it waits on done: it waits on nothing open, and it is next for the assistant.
        Assert.Equal(["Done when: " + WorkDoneWhen, "Priorities list, marked done, Outcome Built: Gamma build", "Waited on it, now free (Next step Measure): Beta measure, waiting"], Lines(Script("item.ps1", lists, "done", "-Name", "Gamma", "-Outcome", "Built")));
        var after = Lines(Script("item.ps1", lists, "plan", "-Release", "6.1"));
        Assert.Equal("2. Order 1, Measure, Low: Beta measure, waiting", after[1]);
        Assert.Contains("Next for the assistant: Measure: Beta measure, waiting", after);

        // The list has no Due in view: the session's line of target dates is calm.
        var dates = Script("item.ps1", lists, "list", "-Field", "Due", "-Summary");
        Assert.Equal(0, dates.ExitCode);
        Assert.Equal(["target dates: the list's items show no field Due (list.json, \"item fields\"): none set: ok"], Lines(dates));

        // A list without the fields: new refuses them, and plan lists by Priority and title alone.
        var plain = Path.Combine(temp.Path, "plain", "priorities");
        TypedList(plain);
        Assert.Equal(["Not written: the list's items have no field 'Order' (list.json, \"item fields\"), so -Order is not taken here."], Lines(NewWork(plain, "Alpha", "Low", "-Order", "1")));
        Assert.Equal(0, NewWork(plain, "Beta", "Low").ExitCode);
        Assert.Equal(0, NewWork(plain, "Gamma", "High").ExitCode);
        Assert.Equal(["1. High: Gamma", "2. Low: Beta", "Priorities list, release 6.1: 2 open item(s) in the order of work"], Lines(Script("item.ps1", plain, "plan", "-Release", "6.1")));
    }

    // ---- Stage: the order of the work, and the checks that hold it (docs/axList/SPEC.md TK-5a.4; the maintainer, 2026-12-25) ----

    private const string StageOptions = "1 burn-down; 2 locks; 3.a commands, menus and keys; 3.b notices and forms; 7 after 6";

    /// <summary>The list of a project's work with the field Stage after Release, its options in the order of the work.</summary>
    private static void StageList(string lists) => WriteList(lists, "stage");

    [Fact]
    public void A_stage_is_named_by_the_words_of_one_option_in_new_set_and_from_and_refused_where_the_list_has_none()
    {
        using var temp = new TempFolder("axkit-item-script");
        var lists = Path.Combine(temp.Path, "priorities");
        StageList(lists);
        string StageOf(string title) => ListItem.Parse(File.ReadAllText(WorkFile(lists, title))).Text("Stage");

        // new: the words of one option, the option itself, case aside.
        Assert.Equal(0, NewWork(lists, "Alpha work", "Normal", "-Stage", "3.a").ExitCode);
        Assert.Equal("3.a commands, menus and keys", StageOf("Alpha work"));
        Assert.Equal(0, NewWork(lists, "Beta work", "Normal", "-Stage", "2 LOCKS").ExitCode);
        Assert.Equal("2 locks", StageOf("Beta work"));

        // Words that name several options or none are refused with the options; nothing is written.
        Assert.Equal(["Not written: Stage: '3' names 2 of its options: 3.a commands, menus and keys; 3.b notices and forms. Say more of one."], Lines(NewWork(lists, "Refused", "Low", "-Stage", "3")));
        Assert.Equal([$"Not written: Stage: no option holds 'fly'. Its options: {StageOptions}."], Lines(NewWork(lists, "Refused", "Low", "-Stage", "fly")));
        Assert.False(File.Exists(WorkFile(lists, "Refused")));

        // set: -Stage is the short way of -Field Stage -Value, both by the words of one option; empty empties it.
        Assert.Equal(["Priorities list, Stage 3.b notices and forms: Alpha work"], Lines(Script("item.ps1", lists, "set", "-Name", "Alpha", "-Stage", "notices")));
        Assert.Equal(["Priorities list, Stage 7 after 6: Alpha work"], Lines(Script("item.ps1", lists, "set", "-Name", "Alpha", "-Field", "stage", "-Value", "after 6")));
        Assert.Equal(["Not written: say the Stage with -Stage <words> alone, or with -Field Stage -Value <words>, not both."], Lines(Script("item.ps1", lists, "set", "-Name", "Alpha", "-Stage", "locks", "-Field", "Stage")));
        Assert.Equal("7 after 6", StageOf("Alpha work"));
        Assert.Equal(["Priorities list, Stage empty: Beta work"], Lines(Script("item.ps1", lists, "set", "-Name", "Beta", "-Field", "Stage", "-Value", "")));
        Assert.Equal(string.Empty, StageOf("Beta work"));

        // from: "stage" for new.
        Assert.Equal(0, Script("item.ps1", lists, "from", "-EntriesFile", Entries(temp, new { form = "new", title = "Gamma work", app = "axCalc", priority = "Low", where = "x", notes = "y", release = "6.1", stage = "burn", doneWhen = WorkDoneWhen })).ExitCode);
        Assert.Equal("1 burn-down", StageOf("Gamma work"));

        // A list without the field refuses -Stage.
        var plain = Path.Combine(temp.Path, "plain", "priorities");
        WorkList(plain);
        Assert.Equal(["Not written: the list's items have no field 'Stage' (list.json, \"item fields\"), so -Stage is not taken here."], Lines(NewWork(plain, "Alpha", "Low", "-Stage", "locks")));
        Assert.Equal(0, NewWork(plain, "Beta", "Low").ExitCode);
        Assert.Equal(["Not written: the list's items have no field 'Stage' (list.json, \"item fields\"), so -Stage is not taken here."], Lines(Script("item.ps1", plain, "set", "-Name", "Beta", "-Stage", "locks")));
    }

    [Fact]
    public void Plan_orders_by_stage_and_its_four_checks_of_the_order_are_printed_and_fail_its_check_until_mended()
    {
        using var temp = new TempFolder("axkit-item-script");
        var lists = Path.Combine(temp.Path, "priorities");
        StageList(lists);
        Assert.Equal(0, NewWork(lists, "Alpha locks", "Normal", "-Stage", "2 locks", "-Order", "1", "-Next", "Build").ExitCode);
        Assert.Equal(0, NewWork(lists, "Gamma notices", "High", "-Stage", "3.b", "-Order", "1", "-Next", "Measure").ExitCode);
        Assert.Equal(0, NewWork(lists, "Delta notices twin", "Normal", "-Stage", "3.b", "-Order", "1", "-Next", "Your decision").ExitCode);
        Assert.Equal(0, NewWork(lists, "Beta keys", "Normal", "-Stage", "3.a", "-Order", "1", "-Next", "Build", "-WaitsOn", "Gamma notices").ExitCode);
        // An item of a phase of 6 is made with its Stage; one without is made so by emptying it.
        Assert.Equal(0, NewWork(lists, "Epsilon without a stage", "Normal", "-Stage", "burn", "-Order", "1", "-Next", "Build").ExitCode);
        Assert.Equal(0, Script("item.ps1", lists, "set", "-Name", "Epsilon", "-Field", "Stage", "-Value", string.Empty).ExitCode);
        // A release none of whose items holds a Stage has no stages: its items without one are no fault.
        Assert.Equal(0, Script("item.ps1", lists, "new", "-Title", "Zeta other release", "-App", "axCalc", "-Priority", "High", "-Where", "x", "-Notes", "y", "-Release", "6.2", "-Order", "1", "-Next", "Build", "-Stage", "burn", "-DoneWhen", WorkDoneWhen).ExitCode);
        Assert.Equal(0, Script("item.ps1", lists, "set", "-Name", "Zeta", "-Field", "Stage", "-Value", string.Empty).ExitCode);

        string[] faults =
        [
            "Out of order: No Stage, and release 6.1 has stages: Epsilon without a stage",
            "Out of order: Waits on an open item of the later stage 3.b notices and forms: Beta keys",
            "Out of order: Next step Build while the item it waits on is open: Beta keys",
            "Out of order: Order 1 held by 2 items of stage 3.b notices and forms: Gamma notices; Delta notices twin",
        ];
        var plan = Script("item.ps1", lists, "plan", "-Release", "6.1");
        Assert.Equal(0, plan.ExitCode);
        Assert.Equal(
        [
            "1. 2 locks, Order 1, Build, Normal: Alpha locks",
            "2. 3.a commands, menus and keys, Order 1, Build, Normal, waits on Gamma notices: Beta keys",
            "3. 3.b notices and forms, Order 1, Measure, High: Gamma notices",
            "4. 3.b notices and forms, Order 1, Your decision, Normal: Delta notices twin",
            "5. no stage, Order 1, Build, Normal: Epsilon without a stage",
            .. faults,
            "Next for the assistant: Build: Alpha locks",
            "Next for the maintainer: Your decision: Delta notices twin",
            "Priorities list, release 6.1: 5 open item(s) in the order of work, 1 without a Stage, 0 without an Order, 0 without a Next step, 4 out of order",
        ], Lines(plan));

        // -Stage: one stage, of the release or of every release.
        Assert.Equal(
        [
            "1. 3.b notices and forms, Order 1, Measure, High: Gamma notices",
            "2. 3.b notices and forms, Order 1, Your decision, Normal: Delta notices twin",
            faults[3],
            "Next for the assistant: Measure: Gamma notices",
            "Next for the maintainer: Your decision: Delta notices twin",
            "Priorities list, release 6.1, stage 3.b notices and forms: 2 open item(s) in the order of work, 0 without an Order, 0 without a Next step, 1 out of order",
        ], Lines(Script("item.ps1", lists, "plan", "-Release", "6.1", "-Stage", "notices")));
        Assert.Equal("Priorities list, stage 2 locks: 1 open item(s) in the order of work, 0 without an Order, 0 without a Next step", Lines(Script("item.ps1", lists, "plan", "-Stage", "locks"))[^1]);
        Assert.Equal(["Not written: say which release with -Release <release>, or which stage with -Stage <words of it>."], Lines(Script("item.ps1", lists, "plan")));

        // -Check: the faults and one last line; 1 while one is there, for a release or for every open item.
        var check = Script("item.ps1", lists, "plan", "-Check", "-Release", "6.1");
        Assert.Equal(1, check.ExitCode);
        Assert.Equal([.. faults, "order of work, release 6.1: 4 fault(s): tools\\item.ps1 plan -Check names them, and tools\\item.ps1 set mends each"], Lines(check));
        var other = Script("item.ps1", lists, "plan", "-Check", "-Release", "6.2");
        Assert.Equal(0, other.ExitCode);
        Assert.Equal(["order of work, release 6.2: ok"], Lines(other));
        var every = Script("item.ps1", lists, "plan", "-Check");
        Assert.Equal(1, every.ExitCode);
        Assert.Equal("order of work: 4 fault(s): tools\\item.ps1 plan -Check names them, and tools\\item.ps1 set mends each", Lines(every)[^1]);

        // Mended with set, the check is ok.
        Assert.Equal(0, Script("item.ps1", lists, "set", "-Name", "Epsilon", "-Stage", "burn").ExitCode);
        Assert.Equal(0, Script("item.ps1", lists, "set", "-Name", "Beta keys", "-Field", "Waits on", "-Value", "").ExitCode);
        Assert.Equal(0, Script("item.ps1", lists, "set", "-Name", "Delta", "-Field", "Order", "-Value", "2").ExitCode);
        var mended = Script("item.ps1", lists, "plan", "-Check");
        Assert.Equal(0, mended.ExitCode);
        Assert.Equal(["order of work: ok"], Lines(mended));
        Assert.Equal("1. 1 burn-down, Order 1, Build, Normal: Epsilon without a stage", Lines(Script("item.ps1", lists, "plan", "-Release", "6.1"))[0]);

        // Build while waiting needs no Stage: a list without the field holds that check alone.
        var plain = Path.Combine(temp.Path, "plain", "priorities");
        WorkList(plain);
        Assert.Equal(0, NewWork(plain, "First", "Low", "-Next", "Measure").ExitCode);
        Assert.Equal(0, NewWork(plain, "Second", "Low", "-Next", "Build", "-WaitsOn", "First").ExitCode);
        Assert.Equal(["Out of order: Next step Build while the item it waits on is open: Second", "order of work: 1 fault(s): tools\\item.ps1 plan -Check names them, and tools\\item.ps1 set mends each"], Lines(Script("item.ps1", plain, "plan", "-Check")));

        // tools\session-start.ps1 prints the last line as it is, and is not failed by it.
        var session = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "tools", "session-start.ps1"));
        Assert.Contains("[pscustomobject]@{ Run = { Invoke-Check 'item.ps1' @('plan', '-Check') }; Starts = '^order of work: '; Last = $true; Lists = $true; Named = 'tools\\item.ps1 plan -Check'; Asks = $false }", session, StringComparison.Ordinal);
    }

    // ---- query: a query over a list of items (docs/axKit/item-query.md; AxKit.Core ItemQuery) ----

    /// <summary>The key of the recorded answer to a query over the closed items' own folder.</summary>
    private const string InTheArchive = "in the Archive: ";

    [Fact]
    public void Query_prints_what_the_core_finds_over_the_list_and_its_archive_and_refuses_in_the_cores_words()
    {
        using var temp = new TempFolder("axkit-item-script");
        var lists = Path.Combine(temp.Path, "priorities");
        TypedList(lists);
        var archive = Path.Combine(temp.Path, "Archive", "priorities");
        var today = DateOnly.FromDateTime(DateTime.Now);
        string Day(int days) => DateText(today.AddDays(days));
        // The members are written as one object, whose braces are taken off.
        void Write(string folder, string title, string members)
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, FileOf(title)), $$"""{"schema":"list.json","Title":"{{title}}",{{members.Trim()[1..^1]}}}""");
        }

        // Every type, a value of another kind than its field's, a level below a field, names in axList's order of
        // names (Item 9 before Item 10), a done item in the list, closed items in its archive and a file that does not read.
        Write(lists, "Item 10", $$"""{"Done":false,"Priority":"Low","Release":"6.1","App":"axList","Due":"{{Day(3)}}","Estimate":8,"Reviewed":"{{Day(0)}}T09:30","Notes":"A query over the list.\nSecond line."}""");
        Write(lists, "Item 9", $$"""{"Done":false,"Priority":"High","Release":"6.1","App":"axDown","Due":"{{Day(-2)}}","Estimate":"2.5","Notes":"A (6.1) [pattern] a.*b"}""");
        Write(lists, "No values", "{\"Done\":false}");
        Write(lists, "Done here", """{"Done":true,"Priority":"Normal","Release":"6.0.0","App":"axList","Estimate":"soon","Details":{"Link":"https://example.org/x","Kind":"Bug"}}""");
        Write(archive, "Archived", $$"""{"Done":true,"Priority":"High","Release":"6.0.0","App":"axList","Due":"{{Day(-30)}}","Estimate":1}""");
        File.Copy(Path.Combine(lists, ListFile), Path.Combine(archive, ListFile));
        File.WriteAllText(Path.Combine(lists, "broken.json"), "{ not json");
        // IQ-2.1: the Archive's own items, as axList archived before 2026-12-22: the one that names this list's list.json
        // is read, closed; one that names a list.json beside it, and a file that does not read, are not.
        var topArchive = Path.Combine(temp.Path, "Archive");
        File.WriteAllText(Path.Combine(topArchive, "Named.json"), "{\"schema\":\"../priorities/list.json\",\"Title\":\"Named\",\"Done\":false,\"Priority\":\"Low\",\"Release\":\"6.1\",\"App\":\"axList\"}");
        File.WriteAllText(Path.Combine(topArchive, "Beside.json"), "{\"schema\":\"list.json\",\"Title\":\"Beside\",\"App\":\"axList\"}");
        File.WriteAllText(Path.Combine(topArchive, "broken.json"), "{ not json");

        var before = string.Join("\n", Directory.GetFiles(temp.Path, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal).Select(File.ReadAllText));
        var answers = Recorded<Dictionary<string, string[]>>("query.json");
        string[] asked = ["App is axList; closed", "App is axList; open; open", InTheArchive + "App is axList"];
        Assert.Equal(27, answers.Keys.Except(asked).Count());
        foreach (var (recorded, lines) in answers.Where(pair => !asked.Contains(pair.Key)))
        {
            var query = OnTheDay([recorded], today)[0];
            var expected = OnTheDay(lines, today);
            var printed = Script("item.ps1", lists, "query", "-Query", query);
            Assert.True(expected.SequenceEqual(Lines(printed)), $"{query}\nexpected:\n{string.Join("\n", expected)}\nprinted:\n{printed.Output}");
            Assert.Equal(expected[0].StartsWith("Not run: ", StringComparison.Ordinal) ? 1 : 0, printed.ExitCode);
        }

        // -Only is open or closed written in the query; -List names another folder of items, read with its own archive.
        Assert.Equal(OnTheDay(answers[asked[0]], today), Lines(Script("item.ps1", lists, "query", "-Query", "App is axList", "-Only", "closed")));
        Assert.Equal(OnTheDay(answers[asked[1]], today), Lines(Script("item.ps1", lists, "query", "-Query", "App is axList; open", "-Only", "open")));
        Assert.Equal(OnTheDay(answers[asked[2]], today), Lines(Script("item.ps1", Path.Combine(temp.Path, "none"), "query", "-Query", "App is axList", "-List", archive)));
        Assert.Equal(["Not run: The folder has no list.json, so the fields of its items are not known."], Lines(Script("item.ps1", lists, "query", "-Query", "open", "-List", temp.Path)));

        // A query writes nothing.
        Assert.Equal(before, string.Join("\n", Directory.GetFiles(temp.Path, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal).Select(File.ReadAllText)));
    }

    // ---- The field Component (docs/axKit/plan.md, phase 2, lock 7) ----

    private static string[] AllText(string folder) =>
        [.. Directory.GetFiles(folder, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal).Select(File.ReadAllText)];

    [Fact]
    public void Components_adds_the_field_once_checks_the_titles_and_a_new_item_must_state_its_component()
    {
        using var temp = new TempFolder("axkit-item-script");
        var lists = Path.Combine(temp.Path, "priorities");
        var archive = Path.Combine(temp.Path, "Archive", "priorities");
        Assert.Equal(0, NewItem(lists, "Alpha work").ExitCode);
        Assert.Equal(0, NewItem(lists, "Beta work").ExitCode);
        Assert.Equal(0, NewItem(archive, "Closed work").ExitCode);
        Assert.Equal(0, NewItem(lists, "Gamma work").ExitCode);
        var data = temp.File("data/components.json", JsonSerializer.Serialize(new
        {
            items = new object[]
            {
                new { file = "Alpha work.json", title = "Alpha work", done = false, component = "list" },
                new { file = "Beta work.json", title = "Another title", done = false, component = "text" },
                new { file = "Closed work.json", title = "Closed work", done = true, component = "item-window" },
                new { file = "Gone.json", title = "Gone", done = true, component = "form" },
                new { file = "Gamma work.json", title = "Gamma work", done = false, component = "no-such-name" },
            },
        }));

        // A dry run changes nothing and says the counts.
        var untouched = AllText(temp.Path);
        var dry = Script("item.ps1", lists, "components", "-From", data);
        Assert.Equal(0, dry.ExitCode);
        Assert.Equal(untouched, AllText(temp.Path));
        Assert.Contains("2 to write, 0 already the same, 0 not in the data, 1 in the data but not found, 1 with another title, 1 with a name not on the list", dry.Output, StringComparison.Ordinal);

        // -Write adds the field after App to both lists' configurations, as axList writes them, and the one member to the items.
        var alphaFile = Path.Combine(lists, "Alpha work.json");
        var alphaBefore = ListItem.Parse(File.ReadAllText(alphaFile));
        var written = Script("item.ps1", lists, "components", "-From", data, "-Write");
        Assert.Equal(0, written.ExitCode);
        Assert.Contains("2 written, 0 already the same", written.Output, StringComparison.Ordinal);
        Assert.Equal(RecordedText("lists/priorities-with-component.json"), File.ReadAllText(Path.Combine(lists, ListFile)));
        Assert.Equal(RecordedText("lists/priorities-with-component.json"), File.ReadAllText(Path.Combine(archive, ListFile)));
        var alpha = ListItem.Parse(File.ReadAllText(alphaFile));
        Assert.Equal("Title, Done, Started, Priority, App, Component, Tags, Due, Where it is written, Notes", string.Join(", ", alpha.Values.Select(pair => pair.Key)));
        Assert.Equal("list", alpha.Text("Component"));
        foreach (var pair in alphaBefore.Values)
        {
            Assert.Equal(pair.Value?.ToJsonString(), alpha.Values.First(other => other.Key == pair.Key).Value?.ToJsonString());
        }

        Assert.Equal("item-window", ListItem.Parse(File.ReadAllText(Path.Combine(archive, "Closed work.json"))).Text("Component"));
        // The title that differs and the name that is no option are listed and not written.
        Assert.Contains("title differs, not written: Beta work.json", written.Output, StringComparison.Ordinal);
        Assert.DoesNotContain("Component", File.ReadAllText(Path.Combine(lists, "Beta work.json")), StringComparison.Ordinal);
        Assert.Equal(string.Empty, ListItem.Parse(File.ReadAllText(Path.Combine(lists, "Gamma work.json"))).Text("Component"));

        // A second run changes nothing.
        var settled = AllText(temp.Path);
        var again = Script("item.ps1", lists, "components", "-From", data, "-Write");
        Assert.Equal(0, again.ExitCode);
        Assert.Contains("0 written, 2 already the same", again.Output, StringComparison.Ordinal);
        Assert.Equal(settled, AllText(temp.Path));

        // The check names every item without a component or with one off the list, closed ones too.
        var check = Script("item.ps1", lists, "components", "-Check");
        Assert.Equal(1, check.ExitCode);
        Assert.Equal(["no component: Beta work", "no component: Gamma work", "components: 2 missing"], Lines(check));
        Assert.Contains("0 written", Script("item.ps1", lists, "components", "-From", data, "-Write").Output, StringComparison.Ordinal);

        // A new item states its component: refused without, refused with a name that is no option, written with one.
        var without = Script("item.ps1", lists, "new", "-Title", "Delta work", "-App", "axCalc", "-Priority", "Low", "-Where", "x", "-Notes", "y");
        Assert.Equal(1, without.ExitCode);
        Assert.StartsWith("Not written: a new item needs -Component, one of list, text, field", Lines(without)[0], StringComparison.Ordinal);
        var wrong = Script("item.ps1", lists, "new", "-Title", "Delta work", "-App", "axCalc", "-Priority", "Low", "-Where", "x", "-Notes", "y", "-Component", "windows");
        Assert.Equal(1, wrong.ExitCode);
        Assert.Contains("windows is not one of its options: list, text", wrong.Output, StringComparison.Ordinal);
        Assert.False(File.Exists(Path.Combine(lists, "Delta work.json")));
        var right = Script("item.ps1", lists, "new", "-Title", "Delta work", "-App", "axCalc", "-Priority", "Low", "-Where", "x", "-Notes", "y", "-Component", "item-window");
        Assert.Equal(0, right.ExitCode);
        Assert.Equal("item-window", ListItem.Parse(File.ReadAllText(Path.Combine(lists, "Delta work.json"))).Text("Component"));
        var entry = Script("item.ps1", lists, "from", "-EntriesFile", Entries(temp, new { form = "new", title = "Echo work", app = "axCalc", priority = "Low", where = "x", notes = "y" }));
        Assert.Equal(1, entry.ExitCode);
        Assert.Contains("a new item needs -Component", entry.Output, StringComparison.Ordinal);
        Assert.Equal(0, Script("item.ps1", lists, "from", "-EntriesFile", Entries(temp, new { form = "new", title = "Echo work", app = "axCalc", priority = "Low", where = "x", notes = "y", component = "form" })).ExitCode);

        // The query reads it as any field, closed items included.
        Assert.Equal(["closed, Component item-window: Closed work", "1 item matches: 0 open and 1 closed."], Lines(Script("item.ps1", lists, "query", "-Query", "Component is item-window", "-Only", "closed")));
    }

    // ---- The list's writes (the tooling plan of 2026-12-25, unit 4): a phase of 6 says its Stage, Component and Done when; one lock ----

    /// <summary>The list of a project's work with Stage, Order and Component, as the priorities list has them.</summary>
    private static void PhaseList(string lists) => WriteList(lists, "phase");

    [Fact]
    public void An_item_of_a_phase_of_6_needs_its_stage_component_and_done_when_takes_the_stages_next_free_order_and_done_reads_its_promise()
    {
        using var temp = new TempFolder("axkit-item-script");
        var lists = Path.Combine(temp.Path, "priorities");
        PhaseList(lists);
        string[] Phase(string title, params string[] more) => ["new", "-Title", title, "-App", "axCalc", "-Priority", "Normal", "-Where", "x", "-Notes", "Small.", "-Release", "6.3", .. more];
        long OrderOf(string title) => Field(WorkFile(lists, title), "Order").GetInt64();
        string NotesOf(string title) => Field(WorkFile(lists, title), "Notes").GetString()!;

        // Every one missing in one refusal; nothing written.
        Assert.Equal(["Not written: a new item of release 6.3 needs -Stage, -Component, -DoneWhen: an item of a phase of 6 says its stage, its component and when it is done (a line \"Done when:\" in -Notes stands for -DoneWhen)."], Lines(Script("item.ps1", lists, Phase("Alpha keys"))));
        Assert.StartsWith("Not written: a new item of release 6.3 needs -DoneWhen:", Lines(Script("item.ps1", lists, Phase("Alpha keys", "-Stage", "3.a", "-Component", "list")))[0], StringComparison.Ordinal);
        Assert.Empty(Items(lists));

        // Another release needs none of the three beyond what the list asks of every item (its Component).
        Assert.Equal(0, Script("item.ps1", lists, "new", "-Title", "Later work", "-App", "axCalc", "-Priority", "Low", "-Where", "x", "-Notes", "y", "-Release", "Later", "-Component", "list").ExitCode);

        // Written: the Done when is the Notes' last line, and without -Order the stage's next free one is taken and said.
        Assert.Equal(["Priorities list, new item, Order 1 of stage 3.a commands, menus and keys (its next free one): Alpha keys"], Lines(Script("item.ps1", lists, Phase("Alpha keys", "-Stage", "3.a", "-Component", "list", "-DoneWhen", "the keys are in one table"))));
        Assert.Equal("Small.\nDone when: the keys are in one table", NotesOf("Alpha keys"));
        Assert.Equal(["Priorities list, new item: Beta keys"], Lines(Script("item.ps1", lists, Phase("Beta keys", "-Stage", "3.a", "-Component", "list", "-DoneWhen", "z", "-Order", "5"))));
        Assert.Equal(0, Script("item.ps1", lists, Phase("Gamma keys", "-Stage", "3.a", "-Component", "list", "-DoneWhen", "z")).ExitCode);
        Assert.Equal(6, OrderOf("Gamma keys"));
        Assert.Equal(0, Script("item.ps1", lists, Phase("Delta notices", "-Stage", "3.b", "-Component", "notice", "-DoneWhen", "z")).ExitCode);
        Assert.Equal(1, OrderOf("Delta notices"));
        // Done items hold no place: with Gamma done, the stage's highest open Order is Beta's.
        Assert.Equal(0, Script("item.ps1", lists, "done", "-Name", "Gamma keys", "-Outcome", "Dropped").ExitCode);
        Assert.Equal(0, Script("item.ps1", lists, Phase("Epsilon keys", "-Stage", "3.a", "-Component", "list", "-DoneWhen", "z")).ExitCode);
        Assert.Equal(6, OrderOf("Epsilon keys"));

        // A note goes in front, and the Done when stays a line of its own; done reads it above its outcome.
        Assert.Equal(0, Script("item.ps1", lists, "note", "-Name", "Alpha keys", "-Text", "Started.").ExitCode);
        Assert.EndsWith(": Started. Small.\nDone when: the keys are in one table", NotesOf("Alpha keys"), StringComparison.Ordinal);
        Assert.Equal(["Done when: the keys are in one table", "Priorities list, marked done, Outcome Built: Alpha keys"], Lines(Script("item.ps1", lists, "done", "-Name", "Alpha keys", "-Outcome", "Built")));

        // A line "Done when:" in -Notes stands for -DoneWhen; both, a -DoneWhen of two lines, and -DoneWhen on another form are refused.
        Assert.Equal(0, Script("item.ps1", lists, ["new", "-Title", "Zeta keys", "-App", "axCalc", "-Priority", "Normal", "-Where", "x", "-Notes", "Small.\nDone when: it reads", "-Release", "6.3", "-Stage", "3.a", "-Component", "list"]).ExitCode);
        Assert.Equal(["Not written: -DoneWhen and a line \"Done when:\" in -Notes: say it once."], Lines(Script("item.ps1", lists, ["new", "-Title", "Eta keys", "-App", "axCalc", "-Priority", "Normal", "-Where", "x", "-Notes", "Small.\nDone when: it reads", "-Release", "6.3", "-Stage", "3.a", "-Component", "list", "-DoneWhen", "again"])));
        Assert.Equal(["Not written: -DoneWhen is one line: when the item is done, in one sentence."], Lines(Script("item.ps1", lists, Phase("Eta keys", "-Stage", "3.a", "-Component", "list", "-DoneWhen", "one\ntwo"))));
        Assert.StartsWith("Not written: -DoneWhen goes with new alone", Lines(Script("item.ps1", lists, "note", "-Name", "Zeta", "-Text", "x", "-DoneWhen", "y"))[0], StringComparison.Ordinal);
        Assert.False(File.Exists(WorkFile(lists, "Eta keys")));

        // from: the Done when from "doneWhen" or from a line already in the notes; every one missing named at once.
        var lacking = Script("item.ps1", lists, "from", "-EntriesFile", Entries(temp, new { form = "new", title = "Theta", app = "axCalc", priority = "Low", where = "x", notes = "y", release = "6.3" }));
        Assert.Equal(["Not written: the file lacks fields, so nothing of it is: entry 1 (new) lacks \"stage\", \"component\", \"doneWhen\" (or a line \"Done when:\" in its notes)."], Lines(lacking));
        var both = Script("item.ps1", lists, "from", "-EntriesFile", Entries(temp, new { form = "new", title = "Theta", app = "axCalc", priority = "Low", where = "x", notes = "y\nDone when: a", release = "6.3", stage = "3.b", component = "form", doneWhen = "b" }));
        Assert.Equal(["Not written: entry 1 (new) has both \"doneWhen\" and a line \"Done when:\" in its notes: say it once."], Lines(both));
        Assert.StartsWith("Not written: entry 1 (note) has \"doneWhen\"", Lines(Script("item.ps1", lists, "from", "-EntriesFile", Entries(temp, new { form = "note", name = "Zeta", text = "x", doneWhen = "y" })))[0], StringComparison.Ordinal);
        Assert.False(File.Exists(WorkFile(lists, "Theta")));
        var written = Script("item.ps1", lists, "from", "-EntriesFile", Entries(temp,
            new { form = "new", title = "Theta notices", app = "axCalc", priority = "Low", where = "x", notes = "y\nDone when: the notice reads", release = "6.3", stage = "3.b", component = "notice" },
            new { form = "new", title = "Iota notices", app = "axCalc", priority = "Low", where = "x", notes = "y", release = "6.3", stage = "3.b", component = "notice", doneWhen = "it is heard" }));
        Assert.True(written.ExitCode == 0, written.Output);
        Assert.Equal("y\nDone when: the notice reads", NotesOf("Theta notices"));
        Assert.Equal("y\nDone when: it is heard", NotesOf("Iota notices"));
        Assert.Equal(2, OrderOf("Theta notices"));
        Assert.Equal(3, OrderOf("Iota notices"));
    }

    /// <summary>The limit, in seconds, of each wait of the lock test for an event (a writer holding the lock, the other saying it waits, an end): generous, for a loaded computer.</summary>
    private const int EventLimitSeconds = 60;

    [Fact]
    public async Task Two_writers_of_the_lists_take_turns_through_one_lock_and_the_second_says_it_waits()
    {
        using var temp = new TempFolder("axkit-item-script");
        var lists = Path.Combine(temp.Path, "priorities");
        Assert.Equal(0, NewItem(lists, Title).ExitCode);
        var held = Path.Combine(temp.Path, "held.txt");
        var freed = Path.Combine(temp.Path, "freed.txt");
        var release = Path.Combine(temp.Path, "release.txt");
        static string Quoted(string text) => "'" + text.Replace("'", "''", StringComparison.Ordinal) + "'";

        // Another writer takes the lock as item.ps1 does and holds it until the test says the second writer has said it waits
        // (a file, never a time: a loaded start of Windows PowerShell can take longer than any fixed hold), then writes that it
        // frees it, and frees it. Its own wait for that word is only a limit, so that it never stays for ever.
        var command = $". {Quoted(Path.Combine(SourceTexts.RepositoryRoot(), "tools", "items.ps1"))}; $lock = Enter-ListLock {Quoted(lists)}; Set-Content -LiteralPath {Quoted(held)} -Value held; $limit = [Diagnostics.Stopwatch]::StartNew(); while (-not (Test-Path -LiteralPath {Quoted(release)}) -and $limit.Elapsed.TotalSeconds -lt {EventLimitSeconds}) {{ Start-Sleep -Milliseconds 50 }}; Set-Content -LiteralPath {Quoted(freed)} -Value freed; Exit-ListLock $lock";
        var start = new ProcessStartInfo(SystemPrograms.PowerShell) { UseShellExecute = false, CreateNoWindow = true };
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-Command", command })
        {
            start.ArgumentList.Add(argument);
        }

        using var holder = Process.Start(start)!;
        var waited = Stopwatch.StartNew();
        while (!File.Exists(held) && !holder.HasExited && waited.Elapsed < TimeSpan.FromSeconds(EventLimitSeconds))
        {
            Thread.Sleep(50);
        }

        Assert.True(File.Exists(held), "the other writer did not take the lock");

        // The note waits for it and says so in one line; only when that line is read is the lock freed, and the note is written then.
        var noteStart = new ProcessStartInfo(SystemPrograms.PowerShell) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(SourceTexts.RepositoryRoot(), "tools", "item.ps1"), "note", "-Name", "says its length", "-Text", "Written after the other writer.", "-Lists", lists })
        {
            noteStart.ArgumentList.Add(argument);
        }

        using var noteProcess = Process.Start(noteStart)!;
        var noteErrors = noteProcess.StandardError.ReadToEndAsync();
        var firstLine = noteProcess.StandardOutput.ReadLineAsync();
        var said = await Task.WhenAny(firstLine, Task.Delay(TimeSpan.FromSeconds(EventLimitSeconds))) == firstLine;
        Assert.False(File.Exists(freed), "the other writer freed the lock before the note said it waits");
        File.WriteAllText(release, "release");
        Assert.True(said, "the note did not say that it waits");
        var rest = noteProcess.StandardOutput.ReadToEndAsync();
        Assert.True(noteProcess.WaitForExit(EventLimitSeconds * 1000), "the note did not end");
        var output = await firstLine + "\n" + await rest;
        Assert.True(noteProcess.ExitCode == 0, output + await noteErrors);
        var lines = output.ReplaceLineEndings("\n").Split('\n').Select(line => line.TrimEnd()).Where(line => line.Length > 0).ToArray();
        Assert.StartsWith("Waiting: another writer of the lists holds their lock", lines[0], StringComparison.Ordinal);
        Assert.StartsWith("Priorities list, note of ", lines[1], StringComparison.Ordinal);
        Assert.True(File.Exists(freed), "the note was written before the other writer freed the lock");
        Assert.Contains("Written after the other writer.", Field(Path.Combine(temp.Path, "priorities", FileOf(Title)), "Notes").GetString(), StringComparison.Ordinal);
        Assert.True(holder.WaitForExit(EventLimitSeconds * 1000), "the other writer did not end");
        Assert.Equal(0, holder.ExitCode);

        // Free again, a write takes the lock at once and says nothing of it.
        Assert.Equal(["Priorities list, Priority High: " + Title], Lines(Script("item.ps1", lists, "set", "-Name", "says its length", "-Field", "Priority", "-Value", "High")));
    }

    // ---- The order of work held at the commit, and the plan's tags a closed list (the tooling plan of 2026-12-25, unit 11) ----

    private const string Keys = "3.a commands, menus and keys";
    private const string Notices = "3.b notices and forms";

    /// <summary>The list of <see cref="StageList"/> with Started and Tags, as the priorities list has them.</summary>
    private static void TagList(string lists) => WriteList(lists, "tags");

    /// <summary>An open item of <see cref="TagList"/>, written as one JSON object; its Waits on is the link to the item of that title.</summary>
    private static void TagItem(string lists, string title, string stage, int order, string tags, string waitsOn = "", string next = "Build", string release = "6.1")
    {
        var file = WorkFile(lists, title);
        var item = new JsonObject
        {
            ["schema"] = ListFile,
            ["Title"] = title,
            ["Done"] = false,
            ["Started"] = string.Empty,
            ["Priority"] = "Normal",
            ["Release"] = release,
            ["Stage"] = stage,
            ["Order"] = order,
            ["Next step"] = next,
            ["Waits on"] = waitsOn.Length == 0 ? string.Empty : FileOf(waitsOn),
            ["Outcome"] = string.Empty,
            ["Tags"] = tags,
            ["Notes"] = "Small.\nDone when: " + WorkDoneWhen,
        };
        File.WriteAllText(file, item.ToJsonString());
    }

    private static ProcessResult Git(string repository, params string[] arguments)
    {
        var start = new ProcessStartInfo("git");
        foreach (var argument in new[] { "-C", repository }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, $"git {string.Join(' ', arguments)} did not end");
        return result;
    }

    /// <summary>A repository whose index stages the files named: what a commit made there would change.</summary>
    private static string StagedRepository(TempFolder temp, string name, params string[] files)
    {
        var repository = Path.Combine(temp.Path, name);
        Directory.CreateDirectory(repository);
        Assert.Equal(0, Git(repository, "init", "-q").ExitCode);
        foreach (var file in files)
        {
            temp.File(Path.Combine(name, file), "x\n");
            Assert.Equal(0, Git(repository, "add", "--", file).ExitCode);
        }

        return repository;
    }

    /// <summary>The line every refusal for the order of work ends with.</summary>
    private const string OrderNote = "A commit of documents and data alone (nothing under src but notes, .md) is never refused for the order of work: the principle and the table come before the code (CLAUDE.md rule 14). tools\\item.ps1 plan -Stage <words of a stage> prints a stage in its order.";

    private static string SoloRefusal(string changed) =>
        $"Commit refused: it changes files under src ({changed}), and the open item 'Epsilon moves' tagged #solo is in hand (Started {Today}): while it is, no other unit changes anything under src. Name an item of its unit, #unit-2-2, or commit this when it is done.";

    [Fact]
    public void The_commit_hook_refuses_code_under_src_out_of_order_or_beside_a_solo_unit_in_hand_and_never_documents_alone()
    {
        using var temp = new TempFolder("axkit-item-script");
        var lists = Path.Combine(temp.Path, "priorities");
        TagList(lists);
        TagItem(lists, "Gate 2 closed", "2 locks", 90, "#gate #critical-path");
        TagItem(lists, "Alpha locks", "2 locks", 10, "#build #critical-path #unit-2-1");
        TagItem(lists, "Beta keys", Keys, 10, "#build #unit-3a-1");
        TagItem(lists, "Gamma keys", Keys, 20, "#build #parallel #unit-3a-2");
        TagItem(lists, "Delta waits", "2 locks", 20, "#build #unit-2-1", waitsOn: "Alpha locks", next: "Waits");
        TagItem(lists, "Epsilon moves", "2 locks", 30, "#rename #solo #unit-2-2");
        TagItem(lists, "Zeta moves too", "2 locks", 40, "#table #unit-2-2");
        TagItem(lists, "Eta after the move", "2 locks", 50, "#build #unit-2-3", waitsOn: "Epsilon moves", next: "Waits");

        // A commit that changes code under src, and one of documents and data alone: a note under src is a document.
        var code = StagedRepository(temp, "code", "src/Code.cs", "docs/a.md");
        var documents = StagedRepository(temp, "documents", "docs/a.md", "src/CLAUDE.md");
        ProcessResult Commit(string repository, string itemLine) =>
            Script("item-of-commit.ps1", lists, temp.File("messages/" + Guid.NewGuid().ToString("N") + ".txt", "Work on it\n\n" + itemLine + "\n"), "-PinnedFrom", repository);
        string Started(string title) => ListItem.Parse(File.ReadAllText(WorkFile(lists, title))).Text("Started");

        // (1) Ahead of the earliest stage that holds an open item tagged #critical-path: refused, the blocker named,
        // nothing written; the same item's documents pass; an item tagged #parallel passes.
        var ahead = Commit(code, "Item: Beta keys");
        Assert.Equal(1, ahead.ExitCode);
        Assert.Equal(["Commit refused: it changes code under src (src/Code.cs), and its item 'Beta keys' is of stage 3.a commands, menus and keys, later than stage 2 locks, which still holds the open item tagged #critical-path 'Alpha locks' (and 1 more). Work that stage first, or tag the item #parallel where its files are disjoint from that stage's work.", OrderNote], Lines(ahead));
        Assert.Equal(string.Empty, Started("Beta keys"));
        Assert.Equal(["Priorities list, marked started: Beta keys"], Lines(Commit(documents, "Item: Beta keys")));
        Assert.Equal(["Priorities list, marked started: Gamma keys"], Lines(Commit(code, "Item: Gamma keys")));

        // Waiting on an open item: refused with it, #parallel or not.
        var waiting = Commit(code, "Item: Delta waits");
        Assert.Equal(1, waiting.ExitCode);
        Assert.Equal(["Commit refused: it changes code under src (src/Code.cs), and its item 'Delta waits' waits on the open item 'Alpha locks'. Close that one first, or take the link away (tools\\item.ps1 set -Field 'Waits on' -Value '') where it no longer holds.", OrderNote], Lines(waiting));
        Assert.Equal(string.Empty, Started("Delta waits"));

        // (2) A unit tagged #solo in hand (its Started written by its first commit): another unit's commit under src is
        // refused, a note there and "Item: none" too; a commit of its own unit passes.
        Assert.Equal(["Priorities list, marked started: Epsilon moves"], Lines(Commit(code, "Item: Epsilon moves")));
        Assert.Equal([SoloRefusal("src/Code.cs")], Lines(Commit(code, "Item: Alpha locks")));
        Assert.Equal([SoloRefusal("src/CLAUDE.md")], Lines(Commit(documents, "Item: Alpha locks")));
        Assert.Equal([SoloRefusal("src/Code.cs")], Lines(Commit(code, "Item: none, a typo")));
        Assert.Equal(string.Empty, Started("Alpha locks"));
        Assert.Equal(["Priorities list, marked started: Zeta moves too"], Lines(Commit(code, "Item: Zeta moves too")));

        // (4) Done by the commit: the item it frees is said with its kind tag; the solo unit no longer holds src.
        var moved = Commit(code, "Item done: Epsilon moves");
        Assert.Equal(0, moved.ExitCode);
        Assert.Equal(["Priorities list, marked done: Epsilon moves", "Waited on it, now free (#build, Next step Waits): Eta after the move"], Lines(moved));
        Assert.Equal(["Priorities list, marked started: Alpha locks"], Lines(Commit(code, "Item: Alpha locks")));
    }

    [Fact]
    public void Plan_check_holds_every_open_item_of_6_to_the_closed_list_of_tags_and_plan_unit_prints_one_unit_in_order()
    {
        using var temp = new TempFolder("axkit-item-script");
        var lists = Path.Combine(temp.Path, "priorities");
        TagList(lists);
        TagItem(lists, "Alpha locks", "2 locks", 10, "#build #critical-path #unit-2-1");
        TagItem(lists, "Delta waits", "2 locks", 20, "#build #unit-2-1", waitsOn: "Alpha locks", next: "Waits");
        TagItem(lists, "Carried audit", "2 locks", 50, "#measure #carried");
        TagItem(lists, "Gate 2 closed", "2 locks", 90, "#gate #critical-path");
        TagItem(lists, "Eta wrong tags", Notices, 10, "#build #table #unit-3a-9 #soon");
        TagItem(lists, "Theta no tags", Notices, 20, string.Empty);
        TagItem(lists, "Iota two places", Notices, 30, "#design #unit-3b-1 #carried");
        TagItem(lists, "Kappa no such stage", Notices, 40, "#build #unit-9q-1");
        // An item of another release than 6.1 to 6.5 needs no tags.
        TagItem(lists, "Later untagged", "7 after 6", 10, string.Empty, release: "Later");

        // (3) The fifth check: one line a fault, in the order of the plan.
        string[] faults =
        [
            "Out of order: More than one kind tag (#build, #table): Eta wrong tags",
            "Out of order: Tag outside the closed list (#soon): Eta wrong tags",
            "Out of order: Unit tag #unit-3a-9 is not of its stage 3.b notices and forms (#unit-3b-<n>): Eta wrong tags",
            "Out of order: No kind tag (one of #design, #table, #build, #rename, #measure, #decision, #hearing, #gate): Theta no tags",
            "Out of order: No unit tag, #carried or #gate: Theta no tags",
            "Out of order: More than one of a unit tag, #carried and #gate (#unit-3b-1, #carried): Iota two places",
            "Out of order: Tag outside the closed list (#unit-9q-1): Kappa no such stage",
        ];
        var check = Script("item.ps1", lists, "plan", "-Check");
        Assert.Equal(1, check.ExitCode);
        Assert.Equal([.. faults, "order of work: 7 fault(s): tools\\item.ps1 plan -Check names them, and tools\\item.ps1 set mends each"], Lines(check));

        // Mended with set, the check is ok.
        Assert.Equal(0, Script("item.ps1", lists, "set", "-Name", "Eta wrong", "-Field", "Tags", "-Value", "#build #unit-3b-2").ExitCode);
        Assert.Equal(0, Script("item.ps1", lists, "set", "-Name", "Theta", "-Field", "Tags", "-Value", "#design #trust #unit-3b-3").ExitCode);
        Assert.Equal(0, Script("item.ps1", lists, "set", "-Name", "Iota", "-Field", "Tags", "-Value", "#design #unit-3b-1").ExitCode);
        Assert.Equal(0, Script("item.ps1", lists, "set", "-Name", "Kappa", "-Field", "Tags", "-Value", "#build #unit-3b-4").ExitCode);
        Assert.Equal(["order of work, release 6.1: ok"], Lines(Script("item.ps1", lists, "plan", "-Check", "-Release", "6.1")));

        // (5) One unit's items in order, the # written or not; words that are no unit tag, another form, and a list
        // without Tags refuse it.
        string[] unit =
        [
            "1. 2 locks, Order 10, Build, Normal: Alpha locks",
            "2. 2 locks, Order 20, Waits, Normal, waits on Alpha locks: Delta waits",
            "Next for the assistant: Build: Alpha locks",
            "Next for the maintainer: none.",
            "Priorities list, unit #unit-2-1: 2 open item(s) in the order of work, 0 without a Stage, 0 without an Order, 0 without a Next step",
        ];
        Assert.Equal(unit, Lines(Script("item.ps1", lists, "plan", "-Unit", "#unit-2-1")));
        Assert.Equal(unit, Lines(Script("item.ps1", lists, "plan", "-Unit", "UNIT-2-1")));
        Assert.Equal(["Not written: -Unit: 'locks' is no unit tag; a unit tag is #unit-<stage>-<n>, for example #unit-3a-7."], Lines(Script("item.ps1", lists, "plan", "-Unit", "locks")));
        Assert.Equal(["Not written: -Unit goes with plan alone: plan -Unit <unit tag> prints one unit's items in order."], Lines(Script("item.ps1", lists, "list", "-Field", "Stage", "-Value", "locks", "-Unit", "#unit-2-1")));
        var plain = Path.Combine(temp.Path, "plain", "priorities");
        StageList(plain);
        Assert.Equal(["Not written: the list's items have no field 'Tags' (list.json, \"item fields\"), so -Unit is not taken here."], Lines(Script("item.ps1", plain, "plan", "-Unit", "#unit-2-1")));

        // (4) A closing item says each item it frees with its kind tag.
        Assert.Equal(["Done when: " + WorkDoneWhen, "Priorities list, marked done, Outcome Built: Alpha locks", "Waited on it, now free (#build, Next step Waits): Delta waits"], Lines(Script("item.ps1", lists, "done", "-Name", "Alpha locks", "-Outcome", "Built")));
    }

    [Fact]
    public void A_gate_item_is_done_only_while_trace_gate_passes_by_the_form_and_by_the_commit()
    {
        using var temp = new TempFolder("axkit-item-script");
        var lists = Path.Combine(temp.Path, "priorities");
        TagList(lists);
        TagItem(lists, "Gate 2 closed", "2 locks", 90, "#gate #critical-path");
        TagItem(lists, "Alpha locks", "2 locks", 10, "#build #critical-path #unit-2-1");
        TagItem(lists, "Gate without a stage", string.Empty, 10, "#gate #critical-path");
        var gate = WorkFile(lists, "Gate 2 closed");
        var before = File.ReadAllBytes(gate);

        // (6) done asks tools\trace.ps1 -Gate <its Stage>: the open item of the stage is named, the gate item itself is
        // not (it is open until this Done), and nothing is written.
        var refused = Script("item.ps1", lists, "done", "-Name", "Gate 2", "-Outcome", "Built");
        Assert.Equal(1, refused.ExitCode);
        var lines = Lines(refused);
        Assert.Equal("Not marked done: 'Gate 2 closed' is tagged #gate, and tools\\trace.ps1 -Gate 2 locks says its stage may not close yet:", lines[0]);
        Assert.Contains("    Open in stage 2 locks: Alpha locks", lines);
        Assert.DoesNotContain(lines, line => line.Contains("Gate 2 closed", StringComparison.Ordinal) && line != lines[0]);
        Assert.Equal(before, File.ReadAllBytes(gate));

        // The commit's "Item done:" asks the same through the same function; a gate without its Stage is refused there
        // before trace.ps1 is asked. (A repository with nothing staged: the commit changes nothing under src.)
        var empty = StagedRepository(temp, "empty");
        var commit = Script("item-of-commit.ps1", lists, temp.File("done.txt", "Close it\n\nItem done: Gate without a stage\n"), "-PinnedFrom", empty);
        Assert.Equal(1, commit.ExitCode);
        Assert.Equal(["Commit refused. Not marked done: 'Gate without a stage' is tagged #gate and holds no Stage, so tools\\trace.ps1 -Gate cannot ask whether its stage may close. Give it its Stage first."], Lines(commit));
        Assert.False(ListItem.Parse(File.ReadAllText(WorkFile(lists, "Gate without a stage"))).IsTrue("Done"));
    }
}
