using System.Text.RegularExpressions;
using AxAutomate.Core;
using AxKit.TestShared;

namespace AxAutomate.Tests;

/// <summary>
/// One utterance, one expectation (docs/axKit/automation.md section 3, "One utterance, one expectation"): NVDA says a
/// control's name, its role and its first line in ONE utterance, and <c>expect spoken</c> takes the first utterance
/// that holds its text with everything before it (<c>Speech.Take</c>), so a second <c>expect spoken</c> for other words
/// of the same utterance waits 15 s for what already passed (six of the nine NVDA scripts that failed at their first
/// hearing, 2026-12-21). The reading check, over <c>tests/nvda-scripts</c>: two <c>expect spoken</c> lines with no input
/// step between them (<see cref="ScriptReader.IsInput"/>: a key, a <c>use</c>, a <c>start</c> ...) fail when the twin,
/// a script of <c>tests/scripts</c> the NVDA script names in its comments, read both texts at one moment of the window:
/// in one <c>expect said</c> value, or in the <c>expect focus</c> lines of one stretch without an input step (they read
/// one focus, which NVDA says as one utterance). A pair that is two utterances all the same says why on the line above
/// its second line: <c># Two utterances: &lt;why&gt;</c>.
/// </summary>
[Trait("Holds", "workflows")]
public sealed partial class OneUtteranceTests
{
    /// <summary>The comment that says a pair is two utterances, on the line right above the pair's second line, a reason after it.</summary>
    public const string TwoUtterances = "# Two utterances:";

    private const string Spoken = "expect spoken ";

    /// <summary>Two <c>expect spoken</c> lines with no input step between them: their numbers (from 1) and texts.</summary>
    private sealed record SpokenPair(int First, string FirstText, int Second, string SecondText);

    /// <summary>A line without its <c>iffound</c> words, trimmed.</summary>
    private static string Bare(string line)
    {
        var text = line.Trim();
        while (text.StartsWith("iffound ", StringComparison.Ordinal))
        {
            text = text[8..].TrimStart();
        }

        return text;
    }

    /// <summary>Every pair of <c>expect spoken</c> lines one after the other with no input step between them; other lines between do not part them.</summary>
    private static List<SpokenPair> Pairs(IReadOnlyList<string> lines)
    {
        var pairs = new List<SpokenPair>();
        (int Line, string Text)? last = null;
        for (var i = 0; i < lines.Count; i++)
        {
            var text = Bare(lines[i]);
            if (ScriptReader.IsInput(text))
            {
                last = null;
            }
            else if (text.StartsWith(Spoken, StringComparison.Ordinal))
            {
                var words = text[Spoken.Length..];
                if (last is { } before)
                {
                    pairs.Add(new SpokenPair(before.Line, before.Text, i + 1, words));
                }

                last = (i + 1, words);
            }
        }

        return pairs;
    }

    /// <summary>Whether the line right above a pair's second line says why it is two utterances.</summary>
    private static bool SaysWhy(IReadOnlyList<string> lines, SpokenPair pair)
    {
        var above = pair.Second >= 2 ? lines[pair.Second - 2].Trim() : string.Empty;
        return above.StartsWith(TwoUtterances, StringComparison.Ordinal) && above[TwoUtterances.Length..].Trim().Length > 0;
    }

    /// <summary>
    /// Where the twin read both texts at one moment, in its words, or null: one <c>expect said</c> value (its mark taken
    /// away, <see cref="Window.Wanted"/>), or the <c>expect focus</c> lines of one stretch without an input step, each
    /// text in one of them; case ignored, as <c>Speech.Take</c> ignores it.
    /// </summary>
    private static string? TwinHoldsBoth(IReadOnlyList<string> twin, string first, string second)
    {
        var focus = new List<string>();
        foreach (var line in twin)
        {
            var text = Bare(line);
            if (ScriptReader.IsInput(text))
            {
                if (BothInFocus())
                {
                    return "the focus of one moment: " + string.Join(" || ", focus);
                }

                focus.Clear();
            }
            else if (text.StartsWith("expect focus ", StringComparison.Ordinal))
            {
                focus.Add(text["expect focus ".Length..]);
            }
            else if (text.StartsWith("expect said ", StringComparison.Ordinal) && Window.Wanted(text["expect said ".Length..]).Words is var said && Has(said, first) && Has(said, second))
            {
                return "one announcement: " + said;
            }
        }

        // The twin's last stretch.
        return BothInFocus() ? "the focus of one moment: " + string.Join(" || ", focus) : null;

        bool BothInFocus() => focus.Any(value => Has(value, first)) && focus.Any(value => Has(value, second));

        static bool Has(string value, string text) => value.Contains(text, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>The twins an NVDA script names in its comments, as paths from the repository's root.</summary>
    private static List<string> Twins(IReadOnlyList<string> lines) =>
        lines.Where(line => line.TrimStart().StartsWith('#'))
            .SelectMany(line => TwinPath().Matches(line).Select(match => match.Value))
            .Distinct(StringComparer.Ordinal)
            .ToList();

    [GeneratedRegex(@"tests/scripts/[^\s,;()`""']+?\.txt")]
    private static partial Regex TwinPath();

    [Fact]
    public void Two_expectations_of_one_utterance_never_stand_in_an_nvda_script()
    {
        var root = SourceTexts.RepositoryRoot();
        var wrong = new List<string>();
        var scripts = Directory.GetFiles(Path.Combine(root, "tests", "nvda-scripts"), "*.txt").Order(StringComparer.Ordinal).ToList();
        Assert.NotEmpty(scripts);
        foreach (var path in scripts)
        {
            var name = Path.GetFileName(path);
            var lines = File.ReadAllLines(path);
            var twins = new List<string[]>();
            foreach (var twin in Twins(lines))
            {
                var twinPath = Path.Combine(root, twin.Replace('/', Path.DirectorySeparatorChar));
                if (File.Exists(twinPath))
                {
                    twins.Add(File.ReadAllLines(twinPath));
                }
                else
                {
                    wrong.Add($"{name}: names {twin}, which is not there: name the window script that found its words as it is called now");
                }
            }

            foreach (var pair in Pairs(lines).Where(pair => !SaysWhy(lines, pair)))
            {
                if (twins.Select(twin => TwinHoldsBoth(twin, pair.FirstText, pair.SecondText)).FirstOrDefault(found => found is not null) is { } where)
                {
                    wrong.Add($"{name}:{pair.Second}: \"{pair.SecondText}\" after line {pair.First}'s \"{pair.FirstText}\", with no input step between, and the twin read both in {where}");
                }
            }
        }

        Assert.True(wrong.Count == 0, "Two expect spoken lines for words of one utterance: NVDA says a control's name, role and first line as one, and the first expectation takes that whole utterance, so the second waits 15 s in vain. Hold the words in one line, or, where NVDA truly says them apart, write \"" + TwoUtterances + " <why>\" on the line above the second (docs/axKit/automation.md section 3, \"One utterance, one expectation\"):\n" + string.Join("\n", wrong));
    }

    [Fact]
    public void A_pair_is_two_expectations_with_no_input_step_between()
    {
        string[] lines =
        [
            "keys right",
            "expect spoken Settings",
            "expect focus Settings",
            "expect spoken The settings file was read",
            "keys down",
            "expect spoken Second line",
            "wait 500",
            "expect spoken Third line",
            "use 1",
            "expect spoken Lists",
        ];
        Assert.Equal([new SpokenPair(2, "Settings", 4, "The settings file was read"), new SpokenPair(6, "Second line", 8, "Third line")], Pairs(lines));
    }

    [Fact]
    public void The_twin_holds_both_in_one_announcement_or_in_one_focus()
    {
        string[] twin =
        [
            "keys right",
            "expect said ! Before axMCP starts fake. A reminder",
            "expect focus \"name\":\"Before axMCP starts fake\"",
            "expect focus Its command line is",
            "expect focus powershell.exe -NoProfile",
            "keys down",
            "expect focus Explain this command",
        ];
        Assert.NotNull(TwinHoldsBoth(twin, "before axmcp starts fake", "A reminder"));
        Assert.NotNull(TwinHoldsBoth(twin, "Its command line is", "powershell.exe"));

        // A key between them: two moments, two utterances.
        Assert.Null(TwinHoldsBoth(twin, "powershell.exe", "Explain this command"));
        Assert.Null(TwinHoldsBoth(twin, "Attention", "Its command line is"));
    }

    [Fact]
    public void A_pair_says_why_on_the_line_above_its_second()
    {
        string[] lines =
        [
            "expect spoken Automation request",
            TwoUtterances + " NVDA says the list's name, then its row on its own.",
            "expect spoken Explain this command",
            "expect spoken Attention",
            TwoUtterances,
            "expect spoken Open axDown?",
        ];
        var pairs = Pairs(lines);
        Assert.True(SaysWhy(lines, pairs[0]));
        Assert.False(SaysWhy(lines, pairs[1]));

        // The reason is wanted: the comment alone says nothing.
        Assert.False(SaysWhy(lines, pairs[2]));
    }

    [Fact]
    public void A_twin_is_found_by_its_path_in_the_comments()
    {
        string[] lines =
        [
            "# The words were found on the run's own desktop by",
            "# tests/scripts/axMCP/06-agreement-reads-the-command-line.txt. The server's program is never started.",
            "# and (tests/scripts/mcp/16-title-says-the-door.txt), with `tests/scripts/axStart/06-first.txt`",
            "type tests/scripts/not-a-comment.txt",
        ];
        Assert.Equal(["tests/scripts/axMCP/06-agreement-reads-the-command-line.txt", "tests/scripts/mcp/16-title-says-the-door.txt", "tests/scripts/axStart/06-first.txt"], Twins(lines));
    }
}
