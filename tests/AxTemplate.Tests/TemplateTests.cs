using AxKit.Core;
using AxTemplate.Core;

namespace AxTemplate.Tests;

/// <summary>
/// axTemplate's pure code (docs/axTemplate/SPEC.md): the templates' folder as a list of the item format (TP-2), the
/// finding (TP-3.2), the Left keys after a paste (TP-2.3), and the settings file (TP-7.2).
/// </summary>
public sealed class TemplateTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "axTemplate-tests-" + TempFolder.Run + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private static Template T(string title, string text = "", params string[] showsIn) => new(title, text, showsIn, title + ".json");

    /// <summary>A new template's file text, as the browser makes it: the name, an empty text and no check.</summary>
    private static string NewItemText(string title, ListConfig config) => FlatItem.New(title, config).ToText();

    // ---- the folder (TP-2) ----

    [Fact]
    public void A_new_folder_gets_its_configuration_with_a_check_for_every_app()
    {
        var text = TemplateStore.ConfigurationToWrite(null, ["axDown", "axJSON"]);
        Assert.NotNull(text);
        var config = ListConfig.Parse(text);
        Assert.Equal(["Text", "axDown", "axJSON"], config.ItemFields.Select(field => field.Title));
        Assert.Equal([FieldTypes.LongText, FieldTypes.Check, FieldTypes.Check], config.ItemFields.Select(field => field.Type));
    }

    [Fact]
    public void A_newer_version_adds_a_field_and_takes_none_away()
    {
        var first = TemplateStore.ConfigurationToWrite(null, ["axDown"])!;
        Assert.Null(TemplateStore.ConfigurationToWrite(first, ["axDown"]));

        // The user's own field, added in axJSON, stays; the new app's check comes after everything there.
        var own = ListConfig.Parse(first);
        var withOwn = own.WithItemFields([.. own.ItemFields, new ItemField("Notes", FieldTypes.Text, FieldTypes.Empty(FieldTypes.Text), [])]).ToText();
        var grown = TemplateStore.ConfigurationToWrite(withOwn, ["axDown", "axChatCloud"]);
        Assert.NotNull(grown);
        Assert.Equal(["Text", "axDown", "Notes", "axChatCloud"], ListConfig.Parse(grown).ItemFields.Select(field => field.Title));


        // The retired check for every app (Check all in the form instead) is taken out of a configuration that has it.
        var old = own.WithItemFields([own.ItemFields[0], new ItemField(TemplateStore.EveryAppField, FieldTypes.Check, FieldTypes.Empty(FieldTypes.Check), []), .. own.ItemFields.Skip(1)]).ToText();
        Assert.Equal(["Text", "axDown"], ListConfig.Parse(TemplateStore.ConfigurationToWrite(old, ["axDown"])!).ItemFields.Select(field => field.Title));
    }

    [Fact]
    public void A_configuration_that_does_not_read_is_left_alone()
    {
        Assert.Null(TemplateStore.ConfigurationToWrite("{ not json", ["axDown"]));
        Assert.Equal(["Text"], TemplateStore.Configuration("{ not json").ItemFields.Select(field => field.Title));
    }

    [Fact]
    public void A_template_is_an_item_with_its_text_and_its_checks()
    {
        var config = ListConfig.Parse(TemplateStore.ConfigurationToWrite(null, ["axDown", "axJSON"])!);
        var item = FlatItem.Parse(NewItemText("Introduction", config))
            .With(TemplateStore.TextField, System.Text.Json.Nodes.JsonValue.Create("Dear {clipboard},\n{caret}"), config)
            .With("axDown", TemplateStore.Checked(true), config);

        var template = TemplateStore.Parse(Path.Combine("templates", "Introduction.json"), item.ToText());
        Assert.NotNull(template);
        Assert.Equal("Introduction", template.Title);
        Assert.Equal("Dear {clipboard},\n{caret}", template.Text);
        Assert.Equal(["axDown"], template.ShowsIn);
        Assert.True(template.ShowsInApp("axDown"));
        Assert.False(template.ShowsInApp("axJSON"));
        Assert.True(T("x", "", TemplateStore.EveryAppField).ShowsInApp("axJSON"));
    }

    /// <summary>
    /// Bundle AX-1.1a: a template checked for a name the app had before shows in the app, since the folder's
    /// configuration keeps the old check beside the new one; it shows in no other app.
    /// </summary>
    [Fact]
    public void A_template_checked_for_a_name_the_app_had_before_shows_in_the_app()
    {
        Assert.True(T("x", "", "axDescribe").ShowsInApp("axHelp"));
        Assert.False(T("x", "", "axDescribe").ShowsInApp("axDown"));
        Assert.True(T("x", "", "axClaude").ShowsInApp(Dispatch.Of(Dispatch.AxChatCloud).Name));
        Assert.False(T("x", "", "axClaude").ShowsInApp("axTerminal"));
        Assert.False(T("x", "", "axDown").ShowsInApp(Dispatch.Of(Dispatch.AxChatCloud).Name));
        Assert.True(T("x", "", "axChatCloud").ShowsInApp("axChatCloud"));
    }

    /// <summary>
    /// The window compares its name with <see cref="TemplateStore.AppsWithField"/> (AxKitForm.Templates.cs), so the
    /// list holds the app's present name, never a former one; every name in it is an app's present name.
    /// </summary>
    [Fact]
    public void The_apps_with_a_field_are_named_as_they_are_now()
    {
        Assert.Contains(Dispatch.Of(Dispatch.AxChatCloud).Name, TemplateStore.AppsWithField);
        Assert.All(TemplateStore.AppsWithField, name => Assert.Contains(Dispatch.Apps, app => app.Name == name));
    }

    [Fact]
    public void The_folder_is_read_in_the_order_of_the_names_and_says_what_is_no_template()
    {
        Directory.CreateDirectory(_folder);
        var config = ListConfig.Parse(TemplateStore.ConfigurationToWrite(null, ["axDown"])!);
        File.WriteAllText(TemplateStore.ConfigurationPath(_folder), config.ToText());
        File.WriteAllText(Path.Combine(_folder, "b.json"), NewItemText("Thanks", config));
        File.WriteAllText(Path.Combine(_folder, "a.json"), NewItemText("introduction", config));
        File.WriteAllText(Path.Combine(_folder, "broken.json"), "[1, 2]");
        File.WriteAllText(Path.Combine(_folder, "notes.txt"), "not looked at");

        var read = TemplateStore.Read(_folder);
        Assert.Equal(["introduction", "Thanks"], read.Templates.Select(template => template.Title));
        Assert.Equal(["broken"], read.NotTemplates);
        Assert.Empty(TemplateStore.Read(Path.Combine(_folder, "missing")).Templates);
    }

    [Fact]
    public void A_name_is_refused_when_empty_or_taken()
    {
        string[] names = ["Thanks", "Introduction"];
        Assert.Equal("Type the template's name", TemplateStore.NameRefused("  ", names));
        Assert.Equal("There is a template called thanks already", TemplateStore.NameRefused("thanks", names));
        Assert.Null(TemplateStore.NameRefused("THANKS", names, own: "Thanks"));
        Assert.Equal("There is a template called Introduction already", TemplateStore.NameRefused("Introduction", names, own: "Thanks"));
        Assert.Null(TemplateStore.NameRefused("Signature", names));
    }

    [Fact]
    public void Every_app_with_a_check_is_an_app_of_the_bundle()
    {
        var apps = Dispatch.Apps.Select(app => app.Name).ToList();
        Assert.All(TemplateStore.AppsWithField, name => Assert.Contains(name, apps));
        // The checks stand in the bundle's own order of apps.
        Assert.Equal(TemplateStore.AppsWithField.OrderBy(apps.IndexOf), TemplateStore.AppsWithField);
    }

    /// <summary>
    /// TP-2.4: a <c>.json</c> file that is no text (it holds a NUL character, or is too large to read) is one file
    /// that is no template. Otherwise its reading would throw what no reader of the folder catches, and every
    /// template would be gone from the browser, the launcher and the editors' menus without a word.
    /// </summary>
    [Fact]
    public void A_file_that_is_no_text_is_no_template_and_takes_no_other_away()
    {
        var folder = Path.Combine(_folder, "templates");
        var config = TemplateStore.Open(folder).Config;
        File.WriteAllText(Path.Combine(folder, "Thanks.json"), NewItemText("Thanks", config));
        File.WriteAllBytes(Path.Combine(folder, "picture.json"), [(byte)'{', 0, (byte)'}']);

        var read = TemplateStore.Read(folder);
        Assert.Equal(["Thanks"], read.Templates.Select(template => template.Title));
        Assert.Equal(["picture"], read.NotTemplates);

        var opened = TemplateStore.Open(folder);
        Assert.Equal(["picture", "Thanks"], opened.Files.Select(file => file.Title));
        Assert.Null(opened.Files[0].Item);
    }

    /// <summary>TP-2.1: a configuration that is no text is one that does not read: opening the folder leaves it as it is and still lists the templates.</summary>
    [Fact]
    public void A_configuration_that_is_no_text_is_left_alone_and_the_templates_still_listed()
    {
        var folder = Path.Combine(_folder, "templates");
        var config = TemplateStore.Open(folder).Config;
        File.WriteAllText(Path.Combine(folder, "Thanks.json"), NewItemText("Thanks", config));
        byte[] noText = [(byte)'{', 0, (byte)'}'];
        File.WriteAllBytes(TemplateStore.ConfigurationPath(folder), noText);

        var opened = TemplateStore.Open(folder);
        Assert.Equal(["Thanks"], opened.Files.Select(file => file.Title));
        Assert.Equal(noText, File.ReadAllBytes(TemplateStore.ConfigurationPath(folder)));
    }

    /// <summary>
    /// TP-2.1: a configuration with something passed over (AF-11.7) is not written again by itself, the user's to
    /// mend; and a field written by hand without a "value" keeps what else its object holds when a
    /// newer version's field is added.
    /// </summary>
    [Fact]
    public void A_configuration_is_written_again_only_whole_and_keeps_what_a_hand_wrote()
    {
        const string withProblem = """
            { "format": "axkit-list 2", "item fields": [ { "title": "Text", "type": "longtext" }, "a note left in the list", { "title": "Text" } ] }
            """;
        Assert.NotEmpty(ListConfig.Parse(withProblem).Problems);
        Assert.Null(TemplateStore.ConfigurationToWrite(withProblem, ["axDown"]));

        const string byHand = """
            { "format": "axkit-list 2", "item fields": [ { "title": "Text", "type": "longtext", "hint": "what is pasted" } ] }
            """;
        var grown = TemplateStore.ConfigurationToWrite(byHand, ["axDown"]);
        Assert.NotNull(grown);
        Assert.Contains("\"hint\": \"what is pasted\"", grown, StringComparison.Ordinal);
        Assert.Equal(["Text", "axDown"], ListConfig.Parse(grown).ItemFields.Select(field => field.Title));
    }

    [Fact]
    public void Opening_the_folder_makes_it_and_its_configuration_once()
    {
        var folder = Path.Combine(_folder, "templates");
        var first = TemplateStore.Open(folder);
        Assert.Empty(first.Files);
        Assert.Equal(["Text", .. TemplateStore.AppsWithField], first.Config.ItemFields.Select(field => field.Title));

        var written = File.GetLastWriteTimeUtc(TemplateStore.ConfigurationPath(folder));
        File.WriteAllText(Path.Combine(folder, "Thanks.json"), NewItemText("Thanks", first.Config));
        var second = TemplateStore.Open(folder);
        Assert.Equal(["Thanks"], second.Files.Select(file => file.Title));
        Assert.Equal(written, File.GetLastWriteTimeUtc(TemplateStore.ConfigurationPath(folder)));
    }

    [Fact]
    public void The_files_after_a_change_and_after_its_undo_without_reading_the_disk()
    {
        var config = TemplateStore.Configuration(null);
        var thanks = NewItemText("Thanks", config);
        var intro = NewItemText("Introduction", config);
        IReadOnlyList<TemplateFile> none = [];

        // Made, then renamed with its file, then deleted; each undone again.
        FileChange[] made = [FileChange.Write("t\\Thanks.json", null, thanks), FileChange.Write("t\\Introduction.json", null, intro)];
        var two = TemplateStore.After(none, made);
        Assert.Equal(["Introduction", "Thanks"], two.Select(file => file.Title));

        var renamedText = FlatItem.Parse(thanks).With(ItemDocument.TitleField, System.Text.Json.Nodes.JsonValue.Create("Zebra"), config).ToText();
        FileChange[] renamed = [FileChange.Write("t\\Introduction.json", intro, renamedText), FileChange.Move("t\\Introduction.json", "t\\Zebra.json")];
        var after = TemplateStore.After(two, renamed);
        Assert.Equal(["Thanks", "Zebra"], after.Select(file => file.Title));
        Assert.Equal("t\\Zebra.json", after[1].Path);
        Assert.Equal(["Introduction", "Thanks"], TemplateStore.After(after, renamed, undone: true).Select(file => file.Title));
        Assert.Equal("t\\Introduction.json", TemplateStore.After(after, renamed, undone: true)[0].Path);

        FileChange[] deleted = [new FileChange("t\\Thanks.json", thanks, null)];
        Assert.Equal(["Zebra"], TemplateStore.After(after, deleted).Select(file => file.Title));
        Assert.Equal(["Thanks", "Zebra"], TemplateStore.After(TemplateStore.After(after, deleted), deleted, undone: true).Select(file => file.Title));
        Assert.False(TemplateStore.MovesAcrossFolders(renamed));

        // Archived (TP-D9): moved into the folder's Archive, out of the list; its undo is read from the disk again.
        FileChange[] archived = [FileChange.Move("t\\Thanks.json", Path.Combine(TemplateStore.ArchiveFolder("t"), "Thanks.json"))];
        Assert.Equal("t\\Archive\\Thanks.json", archived[0].To);
        Assert.Equal(["Zebra"], TemplateStore.After(after, archived).Select(file => file.Title));
        Assert.True(TemplateStore.MovesAcrossFolders(archived));

        // A text that is no item is a file that is no template.
        var broken = TemplateStore.After(none, [FileChange.Write("t\\x.json", null, "[1]")]);
        Assert.Null(broken[0].Item);
        Assert.Equal("x", broken[0].Title);
        Assert.Empty(TemplateStore.After(two, made, undone: true));
    }

    // ---- finding (TP-3.2) ----

    [Fact]
    public void Every_word_must_be_found_in_the_name_or_the_text_and_names_come_first()
    {
        var templates = new[]
        {
            T("Introduction", "Dear colleague, the sprint starts"),
            T("Sprint notes", "What we did"),
            T("Thanks for the report", "Thank you, we will look at the sprint board"),
        };

        Assert.Equal(["Sprint notes", "Introduction", "Thanks for the report"], TemplateMatch.Find(templates, "sprint", []).Select(t => t.Title));
        Assert.Equal(["Thanks for the report"], TemplateMatch.Find(templates, "REPORT thanks", []).Select(t => t.Title));
        Assert.Equal(["Thanks for the report"], TemplateMatch.Find(templates, "report board", []).Select(t => t.Title));
        Assert.Empty(TemplateMatch.Find(templates, "sprint missing", []));
    }

    [Fact]
    public void Names_starting_with_the_first_word_come_before_names_with_it_elsewhere()
    {
        var templates = new[]
        {
            T("Weekly report"),
            T("Reply to a report"),
            T("Report template"),
            T("Reporting guide"),
            T("Sprint", "a report of the sprint"),
        };

        Assert.Equal(["Report template", "Reporting guide", "Weekly report", "Reply to a report", "Sprint"], TemplateMatch.Find(templates, "report", []).Select(t => t.Title));
        Assert.Equal(["Café menu", "Le Café", "Decafe"], TemplateMatch.Find([T("Decafe"), T("Le Café"), T("Café menu")], "CAFE", []).Select(t => t.Title));
    }

    [Fact]
    public void An_empty_field_lists_all_with_the_ones_used_last_first()
    {
        var templates = new[] { T("Alpha"), T("Beta"), T("Gamma") };
        Assert.Equal(["Gamma", "Alpha", "Beta"], TemplateMatch.Find(templates, " ", ["gamma", "Gone"]).Select(t => t.Title));
        Assert.Equal(["Beta", "Gamma", "Alpha"], TemplateMatch.Used(["Gamma", "beta", "Alpha"], "Beta"));
        Assert.Equal(2, TemplateMatch.Used(["a", "b", "c"], "d", keep: 2).Count);
    }

    [Fact]
    public void What_is_said_of_a_match_and_of_none()
    {
        Assert.Equal("Alpha, 1 of 3", TemplateMatch.Spoken(T("Alpha"), 0, 3));
        Assert.Equal("No template matches sprint", TemplateMatch.Nothing(" sprint ", 4));
        Assert.Equal("No templates yet: Ctrl+B opens the browser, where one is made", TemplateMatch.Nothing("x", 0));
    }

    // ---- the caret after a paste (TP-2.3) ----

    [Theory]
    [InlineData("[{selection}]({caret})", 1)]
    [InlineData("no caret mark", 0)]
    [InlineData("{caret}two\r\nlines", 9)]
    // One Left passes a whole character as a person counts them: an emoji of two units, a letter with its accent after it, a family joined of several.
    [InlineData("{caret}a\U0001F600b", 3)]
    [InlineData("{caret}é!", 2)]
    [InlineData("{caret}\U0001F468‍\U0001F469‍\U0001F467", 1)]
    public void The_left_keys_are_the_characters_after_the_caret_with_a_line_ending_as_one(string template, int keys)
    {
        Assert.Equal(keys, TemplateStore.LeftKeys(TextTemplate.Expand(template, string.Empty, string.Empty)));
    }

    // ---- the settings (TP-7.2) ----

    [Fact]
    public void A_missing_settings_file_gives_the_defaults()
    {
        var settings = TemplateSettings.Load(Path.Combine(_folder, "axTemplate.json"), out var error);
        Assert.Null(error);
        Assert.Equal("Ctrl+Shift+Right bracket", settings.HotkeyText);
        Assert.Empty(settings.RecentTemplates);
        Assert.Equal(600, settings.GiveBackMs);
    }

    /// <summary>TP-4.3, TP-D6: the wait before the clipboard comes back is one of the menu's choices; another number is the default again.</summary>
    [Fact]
    public void The_clipboard_wait_is_one_of_its_choices()
    {
        Directory.CreateDirectory(_folder);
        var path = Path.Combine(_folder, "axTemplate.json");
        File.WriteAllText(path, """{ "giveBackMs": 2000 }""");
        Assert.Equal(2000, TemplateSettings.Load(path, out _).GiveBackMs);
        File.WriteAllText(path, """{ "giveBackMs": 5 }""");
        Assert.Equal(600, TemplateSettings.Load(path, out _).GiveBackMs);
        Assert.Equal(["0.3 seconds", "0.6 seconds", "1 second", "2 seconds", "4 seconds"], TemplateSettings.GiveBackChoices.Select(TemplateSettings.SaidWait));
    }

    /// <summary>
    /// TP-1.3, TP-D11: the launcher's former defaults, Apostrophe and Semicolon (axHelp's two keys since 2026-12-20), are
    /// taken over to Right bracket, so that axTemplate never asks for axHelp's keys whichever starts first; a chosen key
    /// is kept.
    /// </summary>
    [Theory]
    [InlineData("Ctrl+Shift+Apostrophe")]
    [InlineData("Ctrl+Shift+Semicolon")]
    public void The_former_defaults_now_axHelps_are_taken_over_and_a_chosen_key_is_kept(string former)
    {
        Directory.CreateDirectory(_folder);
        var path = Path.Combine(_folder, "axTemplate.json");
        File.WriteAllText(path, "{ \"hotkey\": \"" + former + "\" }");
        Assert.Equal("Ctrl+Shift+Right bracket", TemplateSettings.Load(path, out _).HotkeyText);
        File.WriteAllText(path, """{ "hotkey": "Ctrl+Alt+Shift+T" }""");
        Assert.Equal("Ctrl+Alt+Shift+T", TemplateSettings.Load(path, out _).HotkeyText);
    }

    /// <summary>TP-2.3, TP-D10: the text pasted with the caret's mark in its place, found and deleted after the paste.</summary>
    [Fact]
    public void The_caret_mark_stays_in_the_pasted_text_where_the_caret_goes()
    {
        Assert.Equal("Dear {caret}, thank you", TemplateStore.WithCaretMark(TextTemplate.Expand("Dear {caret}, thank you", "", "")));
        // The caret at the end: nothing to place.
        Assert.Null(TemplateStore.WithCaretMark(TextTemplate.Expand("Dear Ann", "", "")));
        // A mark in the clipboard's text after the caret would be found first: the Left keys then.
        Assert.Null(TemplateStore.WithCaretMark(TextTemplate.Expand("{caret} and {clipboard}", "", "a {caret} b")));
        Assert.Equal("{caret}x", TemplateStore.WithCaretMark(TextTemplate.Expand("{caret}x", "", "")));
    }
}
