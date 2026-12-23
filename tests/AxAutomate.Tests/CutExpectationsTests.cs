using AxAutomate.Core;
using AxKit.TestShared;

namespace AxAutomate.Tests;

/// <summary>
/// An expectation cut short ends where the words change (<see cref="CutExpectations"/>; docs/axKit/plan.md, phase 2,
/// lock 2; docs/axKit/automation.md, "An expectation cut short ends where the words change"): every expectation of
/// speech of <c>tests/scripts</c> and <c>tests/nvda-scripts</c> that the reference reads as cut ends, in a string of the
/// code it matches, where a hole, a value or the string's end comes, or names the run's folder; what matches no string
/// is listed here apart, never counted as passed.
/// </summary>
[Trait("Holds", "workflows")]
public sealed class CutExpectationsTests
{
    private static readonly string[] Strings =
    [
        "line ", " of ", "paused at ", "before ", " connects to ", "copied to the clipboard", "copied to the", "\ntaken to the list\n", "&quit to the start", "of: next",
        ", ", "type \"calculator, 1 of 2\".", "this pc", "alt+down at this pc, ejects the drive",
    ];

    [Fact]
    public void A_cut_expectation_ending_where_a_hole_begins_passes()
    {
        Assert.Equal(CutVerdict.EndsAtValue, Judged("! Line 1 of"));
        Assert.Equal(CutVerdict.EndsAtValue, Judged("Before axTerminal connects to"));

        // Whole in a string whose end, or a value joined to it, comes next.
        Assert.Equal(CutVerdict.EndsAtValue, Judged("! Paused at"));

        // One string that ends there is enough, though another goes on.
        Assert.Equal(CutVerdict.EndsAtValue, Judged("Copied to the"));

        // A string that holds the words inside a sentence of its own (a help text quoting an example) counts only
        // when no string begins with an end of them: here ", " and " of " do.
        Assert.Equal(CutVerdict.EndsAtValue, Judged("Calculator, 1 of"));
        Assert.Equal(CutVerdict.EndsAtValue, Judged("! This PC,"));
    }

    [Fact]
    public void A_cut_expectation_followed_by_fixed_words_in_every_string_fails_with_them()
    {
        var judged = CutExpectations.Judge(new CutExpectation(1, "said", "Copied to"), Strings);
        Assert.Equal(CutVerdict.Continues, judged.Verdict);
        Assert.Equal([" the", " the clipboard"], judged.Continuations);

        // A line break ends what follows; a menu's & before a word is the edge of a word.
        var taken = CutExpectations.Judge(new CutExpectation(1, "said", "Taken to"), Strings);
        Assert.Equal([" the list"], taken.Continuations);
        Assert.Equal(CutVerdict.Continues, Judged("Quit to"));
    }

    [Fact]
    public void A_cut_expectation_naming_the_run_folder_passes_and_one_no_string_matches_is_apart()
    {
        Assert.Equal(CutVerdict.RunFolder, Judged("Opened {temp}\\notes of"));
        Assert.Equal(CutVerdict.RunFolder, Judged("! \\p"));
        Assert.Equal(CutVerdict.Unmatched, Judged("Zebra quux:"));

        // The end matched never starts inside a word: the "of:" of "Hereof:" does not begin "of: next".
        Assert.Equal(CutVerdict.Unmatched, Judged("Hereof:"));
    }

    [Fact]
    public void The_cut_expectations_of_a_script_are_read_as_the_reference_reads_them()
    {
        string[] lines =
        [
            "# Workflow: A test",
            "start down",
            "expect said ! Line 1 of",
            "expect said Saved",
            "expect said ♪ Edge",
            "try said Paused at",
            "expect spoken Calculator, 1 of",
            "expect text Copied to",
        ];
        Assert.Equal(
            [new CutExpectation(3, "said", "! Line 1 of"), new CutExpectation(6, "said", "Paused at"), new CutExpectation(7, "spoken", "Calculator, 1 of")],
            CutExpectations.Of(lines, "tests/scripts/axDown/x.txt"));
    }

    /// <summary>
    /// The cut expectations no string of the code matches, by script and text (never by line), each with why: they
    /// are looked at by a person, never counted as passed. The list follows the scripts both ways.
    /// </summary>
    private static readonly Dictionary<string, string> Apart = new(StringComparer.Ordinal)
    {
        ["tests/scripts/axTask/01-navigate-and-fields.txt: said , Friday"] = "the weekday of the date the run reaches (the next Friday from the day of the run), a day's name of the calendar, after the date that changes with the day",
        ["tests/scripts/axTask/26-the-day-an-item-was-made.txt: said , priority High"] = "a field's name and choice from the list file the script wrote, after the due date that changes with the day: data, no string of the code",
    };

    /// <summary>
    /// Cut expectations every string they match continues with fixed words, and that stay cut all the same, by script
    /// and text, each with its reason: the last resort, a list that may only shrink.
    /// </summary>
    private static readonly Dictionary<string, string> Excepted = new(StringComparer.Ordinal)
    {
    };

    [Fact]
    public void Every_cut_expectation_of_the_scripts_ends_where_the_words_change()
    {
        var root = SourceTexts.RepositoryRoot();
        var strings = CutExpectations.Strings(root);
        var continuing = new List<string>();
        var apart = new HashSet<string>(StringComparer.Ordinal);
        var excepted = new HashSet<string>(StringComparer.Ordinal);
        foreach (var file in Scripts(root))
        {
            var name = Path.GetRelativePath(root, file).Replace('\\', '/');
            foreach (var cut in CutExpectations.Of(File.ReadAllLines(file), name))
            {
                var judged = CutExpectations.Judge(cut, strings);                var key = $"{name}: {cut.Verb} {cut.Text}";
                if (judged.Verdict == CutVerdict.Unmatched)
                {
                    apart.Add(key);
                }
                else if (judged.Verdict == CutVerdict.Continues)
                {
                    if (Excepted.ContainsKey(key))
                    {
                        excepted.Add(key);
                    }
                    else
                    {
                        continuing.Add($"{name}:{cut.Line}: {cut.Text} (the code goes on: {string.Join(" | ", judged.Continuations.Take(5))})");
                    }
                }
            }
        }

        Assert.True(continuing.Count == 0, "An expectation cut short before fixed words, which the script should hold: write the whole sentence as the code's string has it, up to the part that changes with the computer, the day or the run (docs/axKit/automation.md, \"An expectation cut short ends where the words change\"):\n" + string.Join("\n", continuing));
        var unlisted = apart.Where(key => !Apart.ContainsKey(key)).Order(StringComparer.Ordinal).ToList();
        Assert.True(unlisted.Count == 0, "A cut expectation no string of the code matches, not listed apart: list it in CutExpectationsTests.Apart with why, or write it whole:\n" + string.Join("\n", unlisted));
        var goneApart = Apart.Keys.Where(key => !apart.Contains(key)).ToList();
        Assert.True(goneApart.Count == 0, "Listed apart and no longer a cut expectation no string matches: take it off the list:\n" + string.Join("\n", goneApart));
        var goneExcepted = Excepted.Keys.Where(key => !excepted.Contains(key)).ToList();
        Assert.True(goneExcepted.Count == 0, "Excepted and no longer a cut expectation before fixed words: take it off the list, which only shrinks:\n" + string.Join("\n", goneExcepted));
    }

    [Fact]
    public void Each_entry_of_the_lists_says_why()
    {
        Assert.All(Apart.Concat(Excepted), entry => Assert.False(string.IsNullOrWhiteSpace(entry.Value), entry.Key));
    }

    private static CutVerdict Judged(string text) => CutExpectations.Judge(new CutExpectation(1, "said", text), Strings).Verdict;

    /// <summary>Every window script and NVDA script of the repository.</summary>
    private static IEnumerable<string> Scripts(string root) =>
        new[] { "scripts", "nvda-scripts" }
            .Select(folder => Path.Combine(root, "tests", folder))
            .SelectMany(folder => Directory.GetFiles(folder, "*.txt", SearchOption.AllDirectories))
            .Order(StringComparer.Ordinal);
}
