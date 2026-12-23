using AxKit.Core;
using AxStart.Core;

namespace AxStart.Tests;

/// <summary>The matching and its order (SPEC.md AS-2.2) over a fixed list of names.</summary>
public sealed class ProgramMatchTests
{
    private static readonly IReadOnlyList<ProgramEntry> Programs =
    [
        Entry("OneNote"),
        Entry("Notepad++"),
        Entry("Notepad"),
        Entry("Windows PowerShell"),
        Entry("Calculator"),
        Entry("Café Menu"),
        Entry("Sticky Notes"),
    ];

    private static readonly Dictionary<string, int> NoStarts = [];

    private static ProgramEntry Entry(string name) => new(name, name, ProgramKind.Other, null);

    private static List<string> Names(string text, IReadOnlyDictionary<string, int>? starts = null) =>
        ProgramMatch.Find(Programs, text, starts ?? NoStarts).Select(entry => entry.Name).ToList();

    [Fact]
    public void A_name_starting_with_the_text_comes_before_a_word_and_a_word_before_the_rest()
    {
        Assert.Equal(["Notepad", "Notepad++", "Sticky Notes", "OneNote"], Names("note"));
    }

    [Fact]
    public void Case_is_ignored()
    {
        Assert.Equal(["Calculator"], Names("CALC"));
    }

    [Fact]
    public void Every_word_must_be_in_the_name_in_any_order()
    {
        Assert.Equal(["Windows PowerShell"], Names("win power"));
        Assert.Equal(["Windows PowerShell"], Names("power win"));
        Assert.Empty(Names("win calc"));
    }

    [Fact]
    public void Accents_are_ignored_both_ways()
    {
        Assert.Equal(["Café Menu"], Names("cafe"));
        Assert.Equal(["Café Menu"], Names("CAFÉ"));
    }

    [Fact]
    public void The_programs_started_more_often_come_first_within_a_rank()
    {
        var starts = new Dictionary<string, int> { ["Notepad++"] = 3, ["OneNote"] = 9 };
        // OneNote stays last: a name containing the text never passes one starting with it.
        Assert.Equal(["Notepad++", "Notepad", "Sticky Notes", "OneNote"], Names("note", starts));
    }

    [Fact]
    public void An_empty_text_matches_every_program_the_most_started_first()
    {
        var starts = new Dictionary<string, int> { ["Calculator"] = 2 };
        var names = Names("  ", starts);
        Assert.Equal(Programs.Count, names.Count);
        Assert.Equal("Calculator", names[0]);
    }

    [Fact]
    public void A_text_nothing_matches_says_so()
    {
        Assert.Empty(Names("xyz"));
        // The sentence alone, a constant with no place for the words searched (the maintainer's decision of 2026-12-21);
        // that the window's list says it, StartSelectionSourceTests.
        Assert.DoesNotContain("{", ProgramMatch.NoMatch, StringComparison.Ordinal);
    }

    /// <summary>AS-3.2: before the first read has come back the list's one line is a sentence of its own, not the line of no match.</summary>
    [Fact]
    public void Before_the_first_read_the_line_says_the_programs_are_being_read()
    {
        Assert.NotEqual(ProgramMatch.NoMatch, ProgramMatch.Reading);
        Assert.StartsWith("Reading", ProgramMatch.Reading, StringComparison.Ordinal);
        Assert.DoesNotContain("{", ProgramMatch.Reading, StringComparison.Ordinal);
    }

    /// <summary>
    /// AS-4.5: the selection taken becomes the words searched, the launch sequence's one line of it (LaunchText, the same
    /// for every app that starts with the selection); nothing taken leaves the field empty.
    /// </summary>
    [Fact]
    public void A_selection_is_searched_by_its_first_line_that_holds_anything()
    {
        Assert.Equal("notepad", ProgramMatch.SearchFrom("  notepad \r\n"));
        Assert.Equal("win power", ProgramMatch.SearchFrom("\n \t \r\nwin\tpower\r\nsecond line"));
        Assert.Equal(string.Empty, ProgramMatch.SearchFrom(null));
        Assert.Equal(string.Empty, ProgramMatch.SearchFrom(" \r\n\t "));
        // A bidirectional override and the other format characters go; a joiner that joins nothing is written out.
        Assert.Equal("calc", ProgramMatch.SearchFrom("\U0000202Ecalc\U0000200B"));
        Assert.Equal("a\U00002039U+200D\U0000203Ab", ProgramMatch.SearchFrom("a\U0000200Db"));
        // The launch sequence's longest line, and the line the window's take gives is searched as it is.
        Assert.Equal(new string('x', LaunchText.Longest), ProgramMatch.SearchFrom(new string('x', 5000) + "\nmore"));
        foreach (var selection in new[] { "win\tpower\nmore", "a\U0000200Db", new string('x', 300) })
        {
            Assert.Equal(LaunchText.From(selection), ProgramMatch.SearchFrom(selection));
            Assert.Equal(LaunchText.From(selection), ProgramMatch.SearchFrom(LaunchText.From(selection)));
        }

        Assert.Equal(["Notepad", "Notepad++", "Sticky Notes", "OneNote"], Names(ProgramMatch.SearchFrom("note\nanything")));
    }

    [Fact]
    public void A_match_is_said_with_its_place()
    {
        Assert.Equal("Calculator, 1 of 2", ProgramMatch.Spoken(Entry("Calculator"), 0, 2));
    }

    [Fact]
    public void The_same_name_twice_is_one_entry()
    {
        var both = new[] { Entry("Notepad"), Entry("notepad"), Entry(" "), Entry("Calculator") };
        Assert.Equal(["Notepad", "Calculator"], ProgramMatch.Distinct(both).Select(entry => entry.Name));
    }

    [Fact]
    public void The_apps_of_axKit_are_entries_of_their_own_kind_with_their_verb()
    {
        var all = ProgramMatch.WithBundleApps(Programs, [("axCalc", "calc", "axKit axCalc"), ("axFile", "file", "axKit axFile")]);
        Assert.Equal(Programs.Count + 2, all.Count);
        var calc = Assert.Single(all, entry => entry.Kind == ProgramKind.AxKit && entry.Name == "axCalc");
        Assert.Equal("calc", calc.AppVerb);
        Assert.Null(calc.Target);
        Assert.Equal("axCalc, an app of axKit", calc.Information);
    }

    [Fact]
    public void A_shell_entry_of_an_app_by_its_name_or_its_Start_menu_name_is_left_out_and_a_longer_name_stays()
    {
        // The installer's shortcut and the Store's entry are "axKit" and the app's title; an access layer's title is longer than its name.
        var shell = new[] { Entry("axfile"), Entry("axFile Tools"), Entry("axKit axFile"), Entry("AXKIT axTerminal, access layer for your shell"), Entry("axKit axFile Tools"), Entry("Notepad") };
        var apps = new[] { ("axFile", "file", "axKit axFile"), ("axTerminal", "terminal", "axKit axTerminal, access layer for your shell") };
        var names = ProgramMatch.WithBundleApps(shell, apps).Select(entry => entry.Name).ToList();
        Assert.Equal(["axFile Tools", "axKit axFile Tools", "Notepad", "axFile", "axTerminal"], names);
    }

    [Fact]
    public void An_app_of_axKit_ranks_as_any_program_does()
    {
        var all = ProgramMatch.WithBundleApps(Programs, [("axCalc", "calc", "axKit axCalc")]);
        // "Calculator" starts with the text; "axCalc" only holds it.
        Assert.Equal(["Calculator", "axCalc"], ProgramMatch.Find(all, "calc", NoStarts).Select(entry => entry.Name));
        // Started more often, it comes first within its rank.
        var starts = new Dictionary<string, int> { ["axCalc"] = 5 };
        Assert.Equal("axCalc", ProgramMatch.Find(all, "", starts)[0].Name);
    }

    [Fact]
    public void A_parsing_name_tells_the_kind_and_the_path()
    {
        var programFiles = Guid.Parse("6D809377-6AF0-444B-8957-A3773F02200E");
        string? Folder(Guid id) => id == programFiles ? @"C:\Program Files" : null;

        var desktop = ProgramEntry.From("Notepad++", "{6D809377-6AF0-444B-8957-A3773F02200E}\\Notepad++\\notepad++.exe", Folder);
        Assert.Equal(ProgramKind.Desktop, desktop.Kind);
        Assert.Equal(@"C:\Program Files\Notepad++\notepad++.exe", desktop.Target);
        Assert.Equal(@"Notepad++, desktop program, C:\Program Files\Notepad++\notepad++.exe", desktop.Information);

        var store = ProgramEntry.From("Calculator", "Microsoft.WindowsCalculator_8wekyb3d8bbwe!App", Folder);
        Assert.Equal(ProgramKind.Store, store.Kind);
        Assert.Equal("Calculator, Store app", store.Information);

        Assert.Equal(@"C:\Tools\tool.exe", ProgramEntry.From("Tool", @"C:\Tools\tool.exe", Folder).Target);
        Assert.Equal(ProgramKind.Other, ProgramEntry.From("Chrome", "Chrome", Folder).Kind);
        Assert.Equal(ProgramKind.Other, ProgramEntry.From("Odd", "{00000000-0000-0000-0000-000000000001}\\x.exe", Folder).Kind);
    }
}
