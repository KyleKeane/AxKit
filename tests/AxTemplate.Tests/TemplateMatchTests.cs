using AxKit.Core;
using AxTemplate.Core;

namespace AxTemplate.Tests;

/// <summary>
/// <see cref="TemplateMatch"/> (docs/axTemplate/SPEC.md TP-3.2, TP-3.3, TP-4.10): the finding by words in the name or
/// the text, names first; what is said of a match and of none; and the templates Replace at once could mean.
/// </summary>
public sealed class TemplateMatchTests
{
    private static Template T(string title, string text = "") => new(title, text, [], title + ".json");

    private static IEnumerable<string> FittingTitles(IReadOnlyList<Template> templates, string text) =>
        TemplateMatch.Fitting(templates, text).Select(template => template.Title);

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

    // ---- the templates Replace at once could mean (TP-4.10): it puts in one only when Fitting gives exactly one ----

    [Fact]
    public void The_template_named_by_the_text_fits_alone_whatever_its_capitals()
    {
        IReadOnlyList<Template> templates = [T("Intro letter"), T("Intro"), T("Thanks", "intro in the text")];
        Assert.Equal(["Intro"], FittingTitles(templates, "INTRO"));
    }

    [Fact]
    public void The_named_template_stands_alone_even_where_other_names_begin_with_the_text()
    {
        IReadOnlyList<Template> templates = [T("Intro letter"), T("Intro"), T("Introduction")];
        Assert.Equal(["Intro"], FittingTitles(templates, "intro"));
    }

    [Fact]
    public void Else_the_names_with_a_word_that_starts_with_each_word_of_the_text()
    {
        IReadOnlyList<Template> templates = [T("Intro for a client"), T("Weekly letter"), T("Thanks")];
        Assert.Equal(["Weekly letter"], FittingTitles(templates, "let"));
        Assert.Equal(["Intro for a client"], FittingTitles(templates, "cli intro"));
        // The words of a name are its runs of letters and digits: a hyphen parts them.
        Assert.Equal(["Sign-off"], FittingTitles([T("Sign-off"), T("Thanks")], "off"));
    }

    [Fact]
    public void Several_names_that_fit_are_all_given_in_the_order_of_the_list()
    {
        IReadOnlyList<Template> templates = [T("Intro for a client"), T("Intro letter"), T("Thanks")];
        Assert.Equal(["Intro for a client", "Intro letter"], FittingTitles(templates, "intro"));
        Assert.Equal(["Intro letter"], FittingTitles(templates, "intro let"));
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
        Assert.Equal(fitting, FittingTitles(templates, text));
    }

    [Fact]
    public void A_template_that_holds_the_words_in_its_text_alone_never_fits()
    {
        IReadOnlyList<Template> templates = [T("Thanks", "a sprint is over"), T("Weekly notes", "sprint review")];
        Assert.Empty(TemplateMatch.Fitting(templates, "sprint"));
        // And no name has a word for every word.
        Assert.Empty(TemplateMatch.Fitting(templates, "thanks weekly"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("--")]
    [InlineData("intro\r\nletter")]
    public void No_text_one_without_a_word_or_one_of_several_lines_fits_no_template(string text) =>
        Assert.Empty(TemplateMatch.Fitting([T("Intro"), T("intro letter")], text));
}
