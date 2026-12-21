using AxKit.Core;
using AxTemplate.Core;

namespace AxTemplate.Tests;

/// <summary>
/// The launcher's keys beside its own (docs/axTemplate/SPEC.md TP-1.3, TP-4.9 to TP-4.11): the text in hand and what
/// it makes of the search field, the word at the caret, the best match of Replace at once, and the settings' three keys.
/// </summary>
public sealed class TextInHandTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "axTemplate-tests-" + TempFolder.Run + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private static Template T(string title, string text = "") => new(title, text, [], title + ".json");

    // ---- the text in hand and the search field (TP-4.9) ----

    [Fact]
    public void A_text_of_one_line_goes_into_the_field_without_its_blanks()
    {
        var inHand = TextInHand.From("  intro ")!;
        Assert.Equal("intro", inHand.Text);
        Assert.Equal("intro", inHand.FieldText);
        Assert.False(inHand.HasLines);
        // The blanks stand around what is put in its place.
        Assert.Equal("  Introduction ", inHand.Around("Introduction"));
        // What its place must read back as before it is pasted over (TP-4.10): the text as it was taken.
        Assert.Equal("  intro ", inHand.Whole);
    }

    [Fact]
    public void A_text_of_several_lines_leaves_the_field_empty_and_is_kept_whole()
    {
        var inHand = TextInHand.From("first line\r\nsecond line\r\n")!;
        Assert.True(inHand.HasLines);
        Assert.Equal(string.Empty, inHand.FieldText);
        Assert.Equal("first line\r\nsecond line", inHand.Text);
        Assert.Equal("\r\n", inHand.Trail);
        Assert.Equal("first line\r\nsecond line\r\n", inHand.Whole);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\r\n\t")]
    public void Blanks_alone_or_nothing_are_no_text_in_hand(string? taken) => Assert.Null(TextInHand.From(taken));

    // ---- the word at the caret (TP-4.9) ----

    [Theory]
    // The caret inside a word: back to its start, on to its end.
    [InlineData("Dear fri", "end, thanks", 3, 3)]
    // Right after a word, the next character a blank: that word.
    [InlineData("say intro", " now", 5, 0)]
    // At the end of the text.
    [InlineData("intro", "", 5, 0)]
    // Right before a word, after a blank: that word.
    [InlineData("say ", "intro now", 0, 5)]
    // Between two blanks: none.
    [InlineData("say ", " now", 0, 0)]
    // A comma right before the caret: no word touches it.
    [InlineData("hello,", " you", 0, 0)]
    // A hyphen and an apostrophe between letters are part of the word; at its end they are not.
    [InlineData("an e-ma", "il here", 4, 2)]
    [InlineData("don'", "t", 4, 1)]
    [InlineData("well-", " said", 0, 0)]
    [InlineData("snake_ca", "se", 8, 2)]
    public void The_word_at_the_caret_is_the_one_it_is_in_or_just_after(string before, string after, int back, int forward) =>
        Assert.Equal((back, forward), TextInHand.WordAt(before, after));

    // ---- the best match of Replace at once (TP-4.10) ----

    [Fact]
    public void The_template_named_by_the_text_is_the_best_match_whatever_its_capitals()
    {
        IReadOnlyList<Template> templates = [T("Intro letter"), T("Intro"), T("Thanks", "intro in the text")];
        Assert.Equal("Intro", TemplateMatch.Best(templates, "INTRO")!.Title);
    }

    [Fact]
    public void The_named_template_stands_alone_even_where_other_names_begin_with_the_text()
    {
        IReadOnlyList<Template> templates = [T("Intro letter"), T("Intro"), T("Introduction")];
        Assert.Equal(["Intro"], TemplateMatch.Fitting(templates, "intro").Select(template => template.Title));
    }

    [Fact]
    public void Else_the_one_name_with_a_word_that_starts_with_each_word_of_the_text()
    {
        IReadOnlyList<Template> templates = [T("Intro for a client"), T("Weekly letter"), T("Thanks")];
        Assert.Equal("Weekly letter", TemplateMatch.Best(templates, "let")!.Title);
        Assert.Equal("Intro for a client", TemplateMatch.Best(templates, "cli intro")!.Title);
        // The words of a name are its runs of letters and digits: a hyphen parts them.
        Assert.Equal("Sign-off", TemplateMatch.Best([T("Sign-off"), T("Thanks")], "off")!.Title);
    }

    [Fact]
    public void Several_names_that_fit_are_no_best_match_and_are_listed_for_the_user()
    {
        IReadOnlyList<Template> templates = [T("Intro for a client"), T("Intro letter"), T("Thanks")];
        Assert.Null(TemplateMatch.Best(templates, "intro"));
        Assert.Equal(["Intro for a client", "Intro letter"], TemplateMatch.Fitting(templates, "intro").Select(template => template.Title));
        Assert.Equal("Intro letter", TemplateMatch.Best(templates, "intro let")!.Title);
    }

    [Theory]
    // A short word inside a word of a name fits nothing: "in" in "Link", "a" in "Thanks", "to" in "Photo".
    [InlineData("in", new string[0])]
    [InlineData("a", new string[0])]
    [InlineData("to", new string[0])]
    [InlineData("e", new string[0])]
    // A short word that begins a word of one name fits that one; of several, all of them.
    [InlineData("li", new[] { "Link" })]
    [InlineData("th", new[] { "Thanks", "Thank you" })]
    [InlineData("pho", new[] { "Photo credits" })]
    public void Short_words_fit_only_where_they_begin_a_word_of_a_name(string text, string[] fitting)
    {
        IReadOnlyList<Template> templates = [T("Link"), T("Thanks"), T("Photo credits"), T("Thank you"), T("Greeting", "a to in e li")];
        Assert.Equal(fitting, TemplateMatch.Fitting(templates, text).Select(template => template.Title));
        Assert.Equal(fitting.Length == 1 ? fitting[0] : null, TemplateMatch.Best(templates, text)?.Title);
    }

    [Fact]
    public void A_template_that_holds_the_words_in_its_text_alone_is_never_taken()
    {
        IReadOnlyList<Template> templates = [T("Thanks", "a sprint is over"), T("Weekly notes", "sprint review")];
        Assert.Empty(TemplateMatch.Fitting(templates, "sprint"));
        Assert.Null(TemplateMatch.Best(templates, "sprint"));
        // And no name has a word for every word.
        Assert.Null(TemplateMatch.Best(templates, "thanks weekly"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("--")]
    [InlineData("intro\r\nletter")]
    public void No_text_one_without_a_word_or_one_of_several_lines_has_no_best_match(string text)
    {
        Assert.Empty(TemplateMatch.Fitting([T("Intro"), T("intro letter")], text));
        Assert.Null(TemplateMatch.Best([T("Intro"), T("intro letter")], text));
    }

    // ---- what the search takes and what it says (TP-4.9, TP-D11) ----

    [Fact]
    public void The_search_takes_the_selection_alone_and_the_other_keys_the_word_where_nothing_is_selected()
    {
        Assert.False(TextInHand.LooksForWord(TextInHand.Taking.SelectionAlone, string.Empty));
        Assert.False(TextInHand.LooksForWord(TextInHand.Taking.SelectionAlone, "intro"));
        Assert.True(TextInHand.LooksForWord(TextInHand.Taking.SelectionOrWord, string.Empty));
        Assert.False(TextInHand.LooksForWord(TextInHand.Taking.SelectionOrWord, "intro"));
    }

    [Fact]
    public void Several_lines_say_how_many_were_taken_and_one_line_says_nothing()
    {
        Assert.Equal("3 lines taken: the template you choose goes in in their place", TextInHand.From("one\r\ntwo\r\nthree\r\n")!.SaidAsShown);
        Assert.Null(TextInHand.From(" intro ")!.SaidAsShown);
    }

    [Fact]
    public void The_log_line_of_a_take_says_whether_and_how_long_never_the_text()
    {
        Assert.Equal("A text in hand taken through UI Automation in 42 ms", TextInHand.TakeLine(taken: true, 42));
        Assert.Equal("No text taken in 7 ms", TextInHand.TakeLine(taken: false, 7));
    }

    // ---- the settings' three keys (TP-1.3, TP-7.2) ----

    [Fact]
    public void The_three_keys_are_next_to_each_other_at_first()
    {
        var settings = new TemplateSettings();
        Assert.Equal("Ctrl+Shift+Right bracket", settings.Key.ToString());
        Assert.Equal("Ctrl+Shift+Left bracket", settings.ReplaceKey!.ToString());
        Assert.Equal("Ctrl+Shift+Backslash", settings.NewTemplateKey!.ToString());
    }

    [Fact]
    public void A_key_given_to_nothing_stays_off_and_a_key_that_cannot_be_one_is_the_default()
    {
        Directory.CreateDirectory(_folder);
        var path = Path.Combine(_folder, "axTemplate.json");
        File.WriteAllText(path, """{ "replaceAtOnceHotkey": "shift+a", "newTemplateHotkey": "" }""");
        var settings = TemplateSettings.Load(path, out _);
        Assert.Equal("Ctrl+Shift+Left bracket", settings.ReplaceHotkeyText);
        Assert.Null(settings.NewTemplateKey);
        Assert.Equal(string.Empty, settings.NewTemplateHotkeyText);
        // A file without them has the defaults.
        File.WriteAllText(path, """{ "hotkey": "Ctrl+Alt+Shift+F7" }""");
        settings = TemplateSettings.Load(path, out _);
        Assert.Equal("Ctrl+Shift+Left bracket", settings.ReplaceHotkeyText);
        Assert.Equal("Ctrl+Shift+Backslash", settings.NewTemplateHotkeyText);
    }

    /// <summary>
    /// TP-1.3, TP-D11 (the maintainer's keys of 2026-12-20): a file of before that day, every key at its default then,
    /// reads as the keys of now: the launcher on Right bracket, New template moved from Right bracket to Backslash so that
    /// the two never ask for one key, and Search with the text's member dropped and never written back.
    /// </summary>
    [Fact]
    public void A_file_of_the_keys_until_2026_12_20_reads_as_the_keys_of_now()
    {
        Directory.CreateDirectory(_folder);
        var path = Path.Combine(_folder, "axTemplate.json");
        File.WriteAllText(path, """{ "hotkey": "Ctrl+Shift+Semicolon", "searchWithTextHotkey": "Ctrl+Shift+Apostrophe", "replaceAtOnceHotkey": "Ctrl+Shift+Left bracket", "newTemplateHotkey": "Ctrl+Shift+Right bracket", "giveBackMs": 1000 }""");
        var settings = TemplateSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.Equal("Ctrl+Shift+Right bracket", settings.HotkeyText);
        Assert.Equal("Ctrl+Shift+Left bracket", settings.ReplaceHotkeyText);
        Assert.Equal("Ctrl+Shift+Backslash", settings.NewTemplateHotkeyText);
        Assert.Equal(1000, settings.GiveBackMs);

        Assert.True(settings.Change(path, _ => { }));
        var written = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path))!.AsObject();
        Assert.False(written.ContainsKey(TemplateSettings.RetiredSearchWithTextMember));
        Assert.Equal("Ctrl+Shift+Right bracket", (string?)written["hotkey"]);
        Assert.Equal("Ctrl+Shift+Backslash", (string?)written["newTemplateHotkey"]);
    }

    /// <summary>TP-1.3: a key the user chose stays where it is, New template's included, and one turned off stays off.</summary>
    [Fact]
    public void Chosen_keys_stay_where_they_are()
    {
        Directory.CreateDirectory(_folder);
        var path = Path.Combine(_folder, "axTemplate.json");
        File.WriteAllText(path, """{ "hotkey": "Ctrl+Alt+Shift+F7", "searchWithTextHotkey": "", "replaceAtOnceHotkey": "", "newTemplateHotkey": "Ctrl+Alt+Shift+F3" }""");
        var settings = TemplateSettings.Load(path, out _);
        Assert.Equal("Ctrl+Alt+Shift+F7", settings.HotkeyText);
        Assert.Null(settings.ReplaceKey);
        Assert.Equal("Ctrl+Alt+Shift+F3", settings.NewTemplateHotkeyText);
    }

    [Fact]
    public void A_change_of_one_key_changes_that_key_alone()
    {
        Directory.CreateDirectory(_folder);
        var path = Path.Combine(_folder, "axTemplate.json");
        File.WriteAllText(path, """{ "hotkey": "Ctrl+Alt+Shift+F7", "newTemplateHotkey": "Ctrl+Alt+Shift+F5" }""");
        var settings = TemplateSettings.Load(path, out _);
        Assert.True(settings.Change(path, changed => ((TemplateSettings)changed).ReplaceHotkeyText = string.Empty));
        var written = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path))!.AsObject();
        Assert.Equal(string.Empty, (string?)written["replaceAtOnceHotkey"]);
        Assert.Equal("Ctrl+Alt+Shift+F7", (string?)written["hotkey"]);
        Assert.Equal("Ctrl+Alt+Shift+F5", (string?)written["newTemplateHotkey"]);
        var read = TemplateSettings.Load(path, out _);
        Assert.Null(read.ReplaceKey);
        Assert.Equal("Ctrl+Alt+Shift+F5", read.NewTemplateHotkeyText);
    }

    [Theory]
    [InlineData("Ctrl+Shift+Left bracket")]
    [InlineData("Ctrl+Shift+Right bracket")]
    [InlineData("Ctrl+Shift+Backslash")]
    [InlineData("ctrl+shift+left bracket")]
    public void The_bracket_keys_read_as_hotkeys(string text)
    {
        var key = Hotkey.Parse(text);
        Assert.NotNull(key);
        Assert.Null(key!.Refusal());
        Assert.Equal(text, key.ToString(), ignoreCase: true);
    }
}
