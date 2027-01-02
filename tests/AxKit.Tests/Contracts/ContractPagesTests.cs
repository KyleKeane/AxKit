using System.Text.Json;
using System.Text.RegularExpressions;
using AxKit.Core.Contracts;
using AxKit.TestShared;

namespace AxKit.Tests.Contracts;

/// <summary>
/// The pages of the planned apps with their connections, the apps without a row, the events, the alerts, the refusals, the kinds of value, the pieces with their words, the switches of a field, the mark for deleting, the roles of a program, the utilities, the databases, the switches of one of workflows, the steps of a workflow with who may start a signed one, the cases of its text, the states of a key that meet and the searches of axOpen's round have a line for
/// every row, every line with a cell for every column. The reading is tried on a page with a cell too few and on one with a line too few.
/// And every contract table is accounted for: one contract of docs/axKit/rules.json names it among its files, it has a page, and a test of this folder reads it.
/// </summary>
[Trait("Holds", "contracts")]
public sealed partial class ContractPagesTests
{
    [Fact]
    public void Each_page_has_a_whole_line_for_every_row()
    {
        Assert.True(Whole(EventTable.Page(), EventTable.Rows.Count));
        Assert.True(Whole(AppTable.PlannedPage(), AppTable.Planned.Count));
        Assert.True(Whole(AppAnswerTable.Page(), AppAnswerTable.Rows.Count));
        Assert.True(Whole(ConnectionTable.PlannedPage(), ConnectionTable.Planned.Count));
        Assert.True(Whole(AlertTable.Page(), AlertTable.Rows.Count));
        Assert.True(Whole(RefusalTable.Page(), RefusalTable.Rows.Count));
        Assert.True(Whole(ValueTable.Page(), ValueTable.Rows.Count));
        Assert.True(Whole(PieceTable.Page(), PieceTable.Rows.Count));
        Assert.True(Whole(PieceTable.DialogsPage(), PieceTable.Dialogs.Count));
        Assert.True(Whole(PieceWords.Page(), PieceWords.Rows.Count));
        Assert.True(Whole(FieldSwitchTable.Page(), FieldSwitchTable.Rows.Count));
        Assert.True(Whole(DeleteMarkTable.Page(), DeleteMarkTable.Rows.Count));
        Assert.True(Whole(PermissionTable.RolesPage(), PermissionTable.Roles.Count));
        Assert.True(Whole(UtilityTable.Page(), UtilityTable.Rows.Count));
        Assert.True(Whole(UtilityTable.MarksPage(), UtilityTable.Marks.Count));
        Assert.True(Whole(WorkflowSwitchTable.Page(), WorkflowSwitchTable.Rows.Count));
        Assert.True(Whole(WorkflowStepTable.Page(), WorkflowStepTable.Rows.Count));
        Assert.True(Whole(WorkflowStepTable.StartsPage(), WorkflowStepTable.Starts.Count));
        Assert.True(Whole(WorkflowTextTable.Page(), WorkflowTextTable.Rows.Count));
        Assert.True(Whole(DatabaseTable.Page(), DatabaseTable.Rows.Count));
        Assert.True(Whole(KeyStateTable.Page(), KeyStateTable.Rows.Count));
        Assert.True(Whole(WindowTable.SearchPlacesPage(), WindowTable.SearchPlaces.Count));

        Assert.True(Whole(TablePage.Of("Planted", ["One", "Two"], [["a", "b"], ["c", "d"]]), 2));
        Assert.False(Whole(TablePage.Of("Planted", ["One", "Two"], [["a", "b"], ["c"]]), 2));
        Assert.False(Whole(TablePage.Of("Planted", ["One", "Two"], [["a", "b"]]), 2));
    }

    [Fact]
    public void Every_contract_table_is_named_by_one_contract_and_has_a_page_and_a_test()
    {
        var root = SourceTexts.RepositoryRoot();
        var tables = Directory.GetFiles(Path.Combine(root, "src", "AxKit.Core", "Contracts"), "*.cs")
            .Select(path => (Name: Path.GetFileNameWithoutExtension(path), Text: File.ReadAllText(path)))
            .Where(file => ListOfRows().IsMatch(file.Text))
            .ToDictionary(file => file.Name, file => file.Text, StringComparer.Ordinal);
        var tests = string.Concat(Directory.GetFiles(Path.Combine(root, "tests", "AxKit.Tests", "Contracts"), "*.cs").Select(File.ReadAllText));
        Assert.True(tables.Count > 15, "the contract tables are not read");

        var faults = Unaccounted(File.ReadAllText(Path.Combine(root, "docs", "axKit", "rules.json")), tables, tests);
        Assert.True(faults.Count == 0, string.Join(Environment.NewLine, faults));
    }

    [Fact]
    public void A_table_without_its_contract_its_page_or_its_test_is_refused()
    {
        const string Whole = "public static string Page() => x;";
        var tables = new Dictionary<string, string>(StringComparer.Ordinal) { ["Lamps"] = Whole, ["Chairs"] = Whole, ["Doors"] = "no page" };
        static string Contracts(string more) => $$"""{ "contracts": [{ "id": "rooms", "files": ["Lamps", "Doors"], "since": ["Doors"] }{{more}}] }""";

        Assert.Equal(
            ["Chairs: no contract names it among its files", "Chairs: no test reads it", "Doors: no Page"],
            Unaccounted(Contracts(""), tables, "Lamps.Rows Doors.Rows // Chairs.Rows\n/* Chairs.\nRows */ /// Chairs.Rows"));
        Assert.Equal(
            ["a: says neither its files nor none: and why", "b: names Gone, which is no contract table", "b: says that Lamps came since, and does not name it", "c: says neither its files nor none: and why", "Chairs: 2 contracts name it", "Doors: no Page"],
            Unaccounted(Contracts(""", { "id": "a" }, { "id": "b", "files": ["Chairs", "Gone"], "since": ["Lamps"] }, { "id": "c", "files": "none" }, { "id": "d", "files": "none: not yet" }, { "id": "e", "files": ["Chairs"] }"""), tables, "Lamps. Doors. Chairs."));
    }

    /// <summary>The tables without a page, each with why: one that got its page leaves.</summary>
    private static readonly Dictionary<string, string> WithoutPage = new(StringComparer.Ordinal)
    {
        ["TakenKeys"] = "a list of chords axKit never uses, and no row of a contract: the tests of the keys refuse them",
    };

    /// <summary>What no contract accounts for: the contracts of rules.json, the tables by name with their text, and the text of the tests.</summary>
    private static List<string> Unaccounted(string rules, IReadOnlyDictionary<string, string> tables, string tests)
    {
        // A mention in a comment reads nothing.
        tests = Comment().Replace(tests, " ");
        var faults = new List<string>();
        var named = new List<string>();
        using var document = JsonDocument.Parse(rules);
        foreach (var contract in document.RootElement.GetProperty("contracts").EnumerateArray())
        {
            var id = contract.GetProperty("id").GetString();
            if (!contract.TryGetProperty("files", out var files)
                || (files.ValueKind == JsonValueKind.String ? !Regex.IsMatch(files.GetString()!, @"^none: \S") : files.GetArrayLength() == 0))
            {
                faults.Add($"{id}: says neither its files nor none: and why");
                continue;
            }

            string[] own = files.ValueKind == JsonValueKind.String ? [] : [.. files.EnumerateArray().Select(file => file.GetString()!)];
            named.AddRange(own);
            faults.AddRange(own.Where(file => !tables.ContainsKey(file)).Select(file => $"{id}: names {file}, which is no contract table"));
            if (contract.TryGetProperty("since", out var since))
            {
                faults.AddRange(since.EnumerateArray().Select(file => file.GetString()!).Where(file => !own.Contains(file)).Select(file => $"{id}: says that {file} came since, and does not name it"));
            }
        }

        foreach (var (name, text) in tables)
        {
            var count = named.Count(file => file == name);
            if (count != 1)
            {
                faults.Add(count == 0 ? $"{name}: no contract names it among its files" : $"{name}: {count} contracts name it");
            }

            var page = text.Contains("static string Page(", StringComparison.Ordinal);
            if (page == WithoutPage.ContainsKey(name))
            {
                faults.Add(page ? $"{name}: has its Page now, take it out of WithoutPage" : $"{name}: no Page");
            }

            if (!Regex.IsMatch(tests, $@"\b{name}\."))
            {
                faults.Add($"{name}: no test reads it");
            }
        }

        return faults;
    }

    [GeneratedRegex(@"/\*.*?\*/|//[^\n]*", RegexOptions.Singleline)]
    private static partial Regex Comment();

    [GeneratedRegex(@"public static (readonly )?IReadOnlyList<\w+> \w+( \{ get; \})? =[^>]")]
    private static partial Regex ListOfRows();

    /// <summary>Whether the page has the two lines of the columns and one for each row, all of as many cells.</summary>
    private static bool Whole(string page, int rows)
    {
        var lines = page.Split('\n').Where(line => line.StartsWith("| ", StringComparison.Ordinal)).ToList();
        return lines.Count == rows + 2 && lines.Select(line => line.Split(" | ").Length).Distinct().Count() == 1;
    }
}
