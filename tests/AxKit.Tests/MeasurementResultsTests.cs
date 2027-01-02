using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using AxKit.Core.Contracts;

namespace AxKit.Tests;

/// <summary>
/// What was measured (spec/measurement-results.json): every result with its members and no other, its words from the two
/// closed lists at the file's top, a day or "not recorded", every number with its unit and what it counts, every row of
/// <see cref="NumberTable"/> it names there, and nothing private: no account, drive, server, address or e-mail. Each rule
/// is seen to fail on a planted result.
/// </summary>
[Trait("Holds", "documents")]
public sealed partial class MeasurementResultsTests
{
    private static readonly string[] Members = ["id", "of", "day", "how", "what", "numbers", "follows", "see"];
    private static readonly string[] NumberMembers = ["value", "unit", "of"];

    private const string Good =
        """{"id": "a-result", "of": "windows", "day": "2026-12-19", "how": "measured", "what": "A fact.", "numbers": [{"value": 1.5, "unit": "seconds", "of": "a wait"}], "follows": "It is kept: NumberTable, UndoRunPauseSeconds.", "see": ""}""";

    private static List<string> Problems(string text)
    {
        using var document = JsonDocument.Parse(text);
        var root = document.RootElement;
        var subjects = Words(root, "of");
        var ways = Words(root, "how");
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var problems = new List<string>();
        foreach (var result in root.GetProperty("results").EnumerateArray())
        {
            if (!result.EnumerateObject().Select(member => member.Name).SequenceEqual(Members))
            {
                problems.Add("a result has not the members " + string.Join(", ", Members));
                continue;
            }

            var id = Said(result, "id");
            if (!IdForm().IsMatch(id) || !ids.Add(id))
            {
                problems.Add($"{id}: the id is not in small letters with hyphens, or stands twice");
            }

            if (!subjects.Contains(Said(result, "of")) || !ways.Contains(Said(result, "how")))
            {
                problems.Add($"{id}: a word that is not in the lists of the file");
            }

            var day = Said(result, "day");
            if (day != "not recorded" && !DateOnly.TryParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
            {
                problems.Add($"{id}: the day is no day");
            }

            if (!Said(result, "what").EndsWith('.') || !Said(result, "follows").EndsWith('.'))
            {
                problems.Add($"{id}: what was found or what follows is not said");
            }

            foreach (var number in result.GetProperty("numbers").EnumerateArray())
            {
                if (!number.EnumerateObject().Select(member => member.Name).SequenceEqual(NumberMembers)
                    || number.GetProperty("value").ValueKind != JsonValueKind.Number || Said(number, "unit").Length == 0 || Said(number, "of").Length == 0)
                {
                    problems.Add($"{id}: a number without its value, its unit or what it counts");
                }
            }

            foreach (var name in RowsNamed(Said(result, "follows") + " " + Said(result, "see")))
            {
                if (!Enum.TryParse<NumberId>(name, out _))
                {
                    problems.Add($"{id}: NumberTable has no {name}");
                }
            }

            if (Private().IsMatch(string.Join('\n', Texts(result))))
            {
                problems.Add($"{id}: something private");
            }
        }

        if (ids.Count == 0)
        {
            problems.Add("no result is there: what was measured is never emptied");
        }

        return problems;
    }

    /// <summary>The rows named after "NumberTable, ", one or two joined by "and".</summary>
    private static IEnumerable<string> RowsNamed(string text) =>
        NumberRows().Matches(text).SelectMany(match => match.Groups[1].Value.Split(" and "));

    private static List<string> Words(JsonElement root, string member) => [.. root.GetProperty(member).EnumerateArray().Select(word => word.GetString()!)];

    private static string Said(JsonElement element, string member) => element.GetProperty(member).GetString() ?? "";

    /// <summary>Every text of a result as it is read, its escapes undone.</summary>
    private static IEnumerable<string> Texts(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Object => element.EnumerateObject().SelectMany(member => Texts(member.Value)),
        JsonValueKind.Array => element.EnumerateArray().SelectMany(Texts),
        JsonValueKind.String => [element.GetString()!],
        _ => [],
    };

    private static string Planted(params string[] results) =>
        $$"""{"about": "Planted.", "of": ["windows"], "how": ["measured"], "results": [{{string.Join(", ", results)}}]}""";

    [Fact]
    public void Every_result_is_whole_and_holds_nothing_private() =>
        Assert.Empty(Problems(File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "spec", "measurement-results.json"))));

    [Theory]
    [InlineData("\"see\": \"\"", "\"seen\": \"\"", "has not the members")]
    [InlineData("a-result", "A result", "the id is not")]
    [InlineData("\"windows\"", "\"weather\"", "not in the lists")]
    [InlineData("\"measured\"", "\"guessed\"", "not in the lists")]
    [InlineData("2026-12-19", "2026-13-19", "the day is no day")]
    [InlineData("A fact.", "", "is not said")]
    [InlineData("\"seconds\"", "\"\"", "a number without")]
    [InlineData("1.5", "\"1.5\"", "a number without")]
    [InlineData("UndoRunPauseSeconds", "NoSuchSeconds", "NumberTable has no NoSuchSeconds")]
    [InlineData("A fact.", "Found in D:\\\\work.", "something private")]
    [InlineData("A fact.", "Found in \\\\\\\\server\\\\share.", "something private")]
    [InlineData("A fact.", "Found at 192.168.1.20.", "something private")]
    public void A_planted_result_breaks_each_rule(string find, string put, string problem)
    {
        Assert.Empty(Problems(Planted(Good)));
        Assert.Contains(Problems(Planted(Good.Replace(find, put, StringComparison.Ordinal))), found => found.Contains(problem, StringComparison.Ordinal));
    }

    [Fact]
    public void A_list_without_a_result_is_refused() =>
        Assert.Contains(Problems(Planted()), found => found.Contains("no result is there", StringComparison.Ordinal));

    [Fact]
    public void An_id_stands_once() =>
        Assert.Contains(Problems(Planted(Good, Good)), found => found.Contains("stands twice", StringComparison.Ordinal));

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex IdForm();

    [GeneratedRegex("NumberTable, ([A-Z][A-Za-z]+(?: and [A-Z][A-Za-z]+)?)")]
    private static partial Regex NumberRows();

    // A path with a drive, a share, a folder of accounts, an e-mail address, an address of a network.
    [GeneratedRegex(@"(?i)\b[a-z]:[\\/]|\\\\[a-z0-9]|[\\/]users[\\/]|[a-z0-9]@[a-z0-9]|\b\d{1,3}(\.\d{1,3}){3}\b")]
    private static partial Regex Private();
}
