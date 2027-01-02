using System.Text.Json;
using System.Text.RegularExpressions;
using AxKit.Core.Contracts;
using AxKit.TestShared;

namespace AxKit.Tests.Contracts;

/// <summary>
/// One word, one meaning, by the maintainer's sitting of 2027-01-01: each word stands once and means something, and no word
/// the table uses for nothing stands in the canon (the contract tables, the pages of the apps, pieces.md, framework.md).
/// What stood there as the table was written is counted in banned-words-waiting.json, a list that only shrinks. The places,
/// the tags and the decisions of the rows are held by tools/decisions.ps1 -Check, which knows their forms.
/// </summary>
[Trait("Holds", "contracts")]
public sealed class WordTableTests
{
    private const string WaitingFile = "tests/AxKit.Tests/Contracts/banned-words-waiting.json";
    private const string Tables = "src/AxKit.Core/Contracts";

    /// <summary>A banned word in a file of the canon, and how often it stands there.</summary>
    private sealed record Find(string Word, string File, int Count);

    private static IEnumerable<string> Banned { get; } = [.. WordTable.Rows.SelectMany(row => row.Not).Where(old => old.Held).Select(old => old.Said).Distinct()];

    [Fact]
    public void Each_word_stands_once_has_a_meaning_and_is_banned_nowhere()
    {
        Assert.Equal(Enum.GetValues<WordId>(), WordTable.Rows.Select(row => row.Id));
        Assert.Empty(Faults(WordTable.Rows));

        var row = WordTable.Of(WordId.Utility);
        Assert.Single(Faults([row, row]));
        Assert.Single(Faults([row with { Means = "" }]));
        Assert.Single(Faults([row, row with { Word = "gadget", Not = [new OldWord("utility", null)] }]));
        Assert.Single(Faults([row with { Means = "a notice" }]));

        // Its page has a line for each, and says which old word no test looks for.
        Assert.Equal(WordTable.Rows.Count + 2, WordTable.Page().Split('\n').Count(line => line.StartsWith("| ", StringComparison.Ordinal)));
        Assert.Contains("| helper, for a small tool (unheld) |", WordTable.Page(), StringComparison.Ordinal);

        // A word may be right in one sense and wrong in another, and then both rows say so.
        Assert.Empty(Faults([row, row with { Word = "gadget", Not = [new OldWord("utility", "a gadget")] }]));
    }

    [Fact]
    public void A_word_without_its_decision_waits_by_name()
    {
        using var list = JsonDocument.Parse(File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "tools", "Core", "waiting.json")));
        var waiting = list.RootElement.GetProperty("rows").EnumerateArray()
            .Where(group => group.GetProperty("law").GetString() == "row-decided")
            .SelectMany(group => group.GetProperty("ids").EnumerateArray()).Select(id => id.GetString()!).ToHashSet(StringComparer.Ordinal);

        Assert.Empty(Undecided(WordTable.Rows, waiting));

        var row = WordTable.Of(WordId.Utility);
        Assert.Equal(["Utility"], Undecided([row with { Decision = "" }], []));
        Assert.Empty(Undecided([row with { Decision = "D-1" }], []));
    }

    /// <summary>The words that name no decision and do not wait for one by name.</summary>
    private static List<string> Undecided(IReadOnlyList<WordRow> rows, HashSet<string> waiting) =>
        [.. rows.Where(row => row.Decision.Length == 0 && !waiting.Contains($"word WordTable:{row.Id}")).Select(row => row.Id.ToString())];

    [Fact]
    public void A_banned_word_is_found_over_a_line_and_in_the_plural_and_in_no_longer_word()
    {
        Assert.Equal(3, Count("The command palette, Command\n    /// palettes and the command\r\npalette's list.", "command palette"));
        Assert.Equal(0, Count("The commands of a palette, noticed: Sounds.NoticeAgain.", "command palette"));
        Assert.Equal(1, Count("It noticed NoticeByItself, and a notice.", "notice"));
        Assert.Equal(1, Count("The licence and NOTICE.md, and then the notice.", "notice"));
        // A name on the screen is that name alone.
        Assert.Equal(1, Count("New list from a template, never a new list from a template.", "New list from a template"));
    }

    [Fact]
    public void The_list_of_what_waits_only_shrinks()
    {
        Find[] waiting = [new("notice", "a.md", 2)];

        Assert.Empty(Against([new("notice", "a.md", 2)], waiting));
        Assert.Contains("use the word of WordTable", Assert.Single(Against([new("notice", "a.md", 3)], waiting)), StringComparison.Ordinal);
        Assert.Contains("lower it", Assert.Single(Against([new("notice", "a.md", 1)], waiting)), StringComparison.Ordinal);
        Assert.Contains("take its line out", Assert.Single(Against([], waiting)), StringComparison.Ordinal);
        Assert.Equal(2, Against([new("notice", "b.md", 2)], waiting).Count);
    }

    [Fact]
    public void No_banned_word_stands_in_the_canon_but_those_that_wait()
    {
        var faults = Against(FindsOfTheCanon(), Waiting());
        Assert.True(faults.Count == 0, string.Join(Environment.NewLine, faults));
    }

    private static List<string> Faults(IReadOnlyList<WordRow> rows)
    {
        var faults = new List<string>();
        faults.AddRange(rows.GroupBy(row => row.Word).Where(group => group.Count() > 1).Select(group => $"{group.Key} stands twice"));
        faults.AddRange(rows.Where(row => row.Means.Length == 0).Select(row => $"{row.Word} means nothing"));
        faults.AddRange(rows.Where(row => rows.Any(other => other.Not.Any(old => old.Held && old.Said == row.Word))).Select(row => $"{row.Word} is a word and banned"));
        faults.AddRange(rows.Where(row => Banned.Any(said => Count(row.Means, said) > 0)).Select(row => $"{row.Word} is explained by a banned word"));
        return faults;
    }

    /// <summary>How often the phrase stands in a text: whole words, the last in the plural too, over the end of a line and the sign of a comment. The name of a file, NOTICE.md, is no such word.</summary>
    private static int Count(string text, string phrase)
    {
        var words = string.Join(@"(?:\s|///?)+", phrase.Split(' ').Select(Regex.Escape));
        return Regex.Count(text, $@"\b{words}s?\b(?!\.[a-z])", phrase.Any(char.IsUpper) ? RegexOptions.None : RegexOptions.IgnoreCase);
    }

    private static List<Find> FindsOfTheCanon()
    {
        var root = SourceTexts.RepositoryRoot();
        IEnumerable<string> In(string folder, string pattern) => Directory.EnumerateFiles(Path.Combine(root, folder), pattern).Select(path => $"{folder}/{Path.GetFileName(path)}");

        string[] files =
        [
            "docs/axKit/pieces.md", "docs/axKit/framework.md",
            .. In("docs/axKit/apps-of-6", "*.md"),
            .. In(Tables, "*.cs").Where(file => file != $"{Tables}/WordTable.cs"),
        ];
        return
        [
            .. from file in files
               let text = File.ReadAllText(Path.Combine(root, file))
               from said in Banned
               let count = Count(text, said)
               where count > 0
               select new Find(said, file, count),
        ];
    }

    private static List<Find> Waiting()
    {
        using var list = JsonDocument.Parse(File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), WaitingFile)));
        return
        [
            .. list.RootElement.GetProperty("waiting").EnumerateArray()
                .Select(one => new Find(one.GetProperty("word").GetString()!, one.GetProperty("file").GetString()!, one.GetProperty("count").GetInt32())),
        ];
    }

    private static List<string> Against(IReadOnlyList<Find> found, IReadOnlyList<Find> waiting)
    {
        var faults = new List<string>();
        foreach (var find in found)
        {
            var allowed = waiting.SingleOrDefault(one => one.Word == find.Word && one.File == find.File)?.Count ?? 0;
            if (find.Count > allowed)
            {
                faults.Add($"{find.File} has '{find.Word}' {find.Count} times, and {allowed} wait: use the word of WordTable.");
            }
            else if (find.Count < allowed)
            {
                faults.Add($"{find.File} has '{find.Word}' {find.Count} times, and {allowed} wait: lower it in {WaitingFile}.");
            }
        }

        faults.AddRange(waiting.Where(one => !found.Any(find => find.Word == one.Word && find.File == one.File))
            .Select(one => $"{one.File} has '{one.Word}' no more: take its line out of {WaitingFile}."));
        return faults;
    }
}
