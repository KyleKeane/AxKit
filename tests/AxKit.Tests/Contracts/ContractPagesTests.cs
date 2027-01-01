using AxKit.Core.Contracts;

namespace AxKit.Tests.Contracts;

/// <summary>
/// The pages of the events, the alerts, the refusals, the kinds of value and the pieces with their words have a line for
/// every row, every line with a cell for every column. The reading is tried on a page with a cell too few and on one with a line too few.
/// </summary>
[Trait("Holds", "contracts")]
public sealed class ContractPagesTests
{
    [Fact]
    public void Each_page_has_a_whole_line_for_every_row()
    {
        Assert.True(Whole(EventTable.Page(), EventTable.Rows.Count));
        Assert.True(Whole(AlertTable.Page(), AlertTable.Rows.Count));
        Assert.True(Whole(RefusalTable.Page(), RefusalTable.Rows.Count));
        Assert.True(Whole(ValueTable.Page(), ValueTable.Rows.Count));
        Assert.True(Whole(PieceTable.Page(), PieceTable.Rows.Count));
        Assert.True(Whole(PieceTable.DialogsPage(), PieceTable.Dialogs.Count));
        Assert.True(Whole(PieceWords.Page(), PieceWords.Rows.Count));

        Assert.True(Whole(TablePage.Of("Planted", ["One", "Two"], [["a", "b"], ["c", "d"]]), 2));
        Assert.False(Whole(TablePage.Of("Planted", ["One", "Two"], [["a", "b"], ["c"]]), 2));
        Assert.False(Whole(TablePage.Of("Planted", ["One", "Two"], [["a", "b"]]), 2));
    }

    /// <summary>Whether the page has the two lines of the columns and one for each row, all of as many cells.</summary>
    private static bool Whole(string page, int rows)
    {
        var lines = page.Split('\n').Where(line => line.StartsWith("| ", StringComparison.Ordinal)).ToList();
        return lines.Count == rows + 2 && lines.Select(line => line.Split(" | ").Length).Distinct().Count() == 1;
    }
}
