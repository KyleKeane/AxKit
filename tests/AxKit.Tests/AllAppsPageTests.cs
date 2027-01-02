using System.Text.RegularExpressions;

namespace AxKit.Tests;

/// <summary>
/// The form of <c>spec/all-apps.md</c>, what holds in every app of release 6: under each numbered heading its rows, each
/// named by the heading's number and its own, so that a decision or a test can name one. No number stands twice, no
/// heading has more than <see cref="MostRows"/> rows, and a row is a whole sentence. Each fault is planted once below.
/// </summary>
[Trait("Holds", "documents")]
public sealed class AllAppsPageTests
{
    /// <summary>More rows than this under one heading are not taken in by ear: the heading is parted.</summary>
    private const int MostRows = 15;

    private static readonly Regex Heading = new(@"^## (\d+)\. \S");

    private static readonly Regex Row = new(@"^- (\d+)\.(\d+) \S");

    /// <summary>What is wrong with the form of a page, a line each; none where nothing is.</summary>
    private static List<string> Faults(string page)
    {
        var faults = new List<string>();
        var headings = new HashSet<string>();
        var numbers = new HashSet<string>();
        var rows = new Dictionary<string, int>();
        string? heading = null;
        string? row = null;
        var last = "";

        void EndRow()
        {
            if (row is not null && !Regex.IsMatch(last, @"\.[)""]?$"))
            {
                faults.Add($"{row} does not end as a sentence");
            }

            row = null;
        }

        foreach (var line in page.ReplaceLineEndings("\n").Split('\n'))
        {
            if (line.StartsWith('#') && !line.StartsWith("# ", StringComparison.Ordinal))
            {
                EndRow();
                var found = Heading.Match(line);
                heading = found.Success ? found.Groups[1].Value : null;
                if (heading is null)
                {
                    faults.Add($"no numbered heading: {line}");
                }
                else if (!headings.Add(heading))
                {
                    faults.Add($"heading {heading} stands twice");
                }
                else
                {
                    rows[heading] = 0;
                }
            }
            else if (Row.Match(line) is { Success: true } found)
            {
                EndRow();
                row = $"{found.Groups[1].Value}.{found.Groups[2].Value}";
                if (!numbers.Add(row))
                {
                    faults.Add($"{row} stands twice");
                }

                if (found.Groups[1].Value != heading)
                {
                    faults.Add($"{row} stands under heading {heading ?? "none"}");
                }
                else
                {
                    rows[heading]++;
                }
            }
            else if (Regex.IsMatch(line, @"^\s*([-*]|\d+\.) "))
            {
                EndRow();
                faults.Add($"a row without its number: {line}");
            }
            else if (line.Length == 0)
            {
                EndRow();
            }

            last = line;
        }

        EndRow();
        faults.AddRange(rows.Where(one => one.Value == 0).Select(one => $"heading {one.Key} has no row"));
        faults.AddRange(rows.Where(one => one.Value > MostRows).Select(one => $"heading {one.Key} has {one.Value} rows"));
        return faults;
    }

    [Fact]
    public void The_page_has_numbered_rows_and_no_heading_too_long()
    {
        var page = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "spec", "all-apps.md"));
        Assert.Empty(Faults(page));
        Assert.Contains("\n- 1.1 ", page.ReplaceLineEndings("\n"));
    }

    [Fact]
    public void A_page_of_the_right_form_has_no_fault() =>
        Assert.Empty(Faults("# Page\n\nWords.\n\n## 1. One\n\nWords.\n\n- 1.1 A fact\n  on two lines.\n- 1.3 Said \"so.\"\n\n## 2. Two\n\n- 2.1 A fact (the assistant's).\n"));

    [Theory]
    [InlineData("## 1. One\n\n- 1.1 A fact.\n- 1.1 Another.\n", "1.1 stands twice")]
    [InlineData("## 1. One\n\n- 1.1 A fact.\n\n## 1. Again\n\n- 1.2 A fact.\n", "heading 1 stands twice")]
    [InlineData("## 1. One\n\n- 1.1 A fact.\n- 2.1 A fact.\n", "2.1 stands under heading 1")]
    [InlineData("## 1. One\n\n- 1.1 A fact.\n- No number.\n", "a row without its number: - No number.")]
    [InlineData("## 1. One\n\n- 1.1 A fact.\n3. Another form.\n", "a row without its number: 3. Another form.")]
    [InlineData("## One\n", "no numbered heading: ## One")]
    [InlineData("## 1. One\n\n- 1.1 A fact.\n\n### Under it\n", "no numbered heading: ### Under it")]
    [InlineData("## 1. One\n\nWords.\n", "heading 1 has no row")]
    [InlineData("## 1. One\n\n- 1.1 Half a\n- 1.2 A fact.\n", "1.1 does not end as a sentence")]
    public void Each_fault_of_the_form_is_named(string page, string fault) => Assert.Equal(fault, Assert.Single(Faults(page)));

    [Fact]
    public void Fifteen_rows_pass_under_one_heading_and_sixteen_do_not()
    {
        static string Page(int count) => "## 1. One\n\n" + string.Concat(Enumerable.Range(1, count).Select(number => $"- 1.{number} A fact.\n"));
        Assert.Empty(Faults(Page(MostRows)));
        Assert.Equal("heading 1 has 16 rows", Assert.Single(Faults(Page(MostRows + 1))));
    }
}
