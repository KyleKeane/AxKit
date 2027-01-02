using AxKit.Core.Contracts;

namespace AxKit.Tests.Contracts;

/// <summary>
/// The pages of the planned apps with their connections, the apps without a row, the events, the alerts, the refusals, the kinds of value, the pieces with their words, the switches of a field, the mark for deleting, the roles of a program, the utilities, the databases, the switches of one of workflows, the steps of a workflow with who may start a signed one, the cases of its text, the states of a key that meet and the searches of axOpen's round have a line for
/// every row, every line with a cell for every column. The reading is tried on a page with a cell too few and on one with a line too few.
/// </summary>
[Trait("Holds", "contracts")]
public sealed class ContractPagesTests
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

    /// <summary>Whether the page has the two lines of the columns and one for each row, all of as many cells.</summary>
    private static bool Whole(string page, int rows)
    {
        var lines = page.Split('\n').Where(line => line.StartsWith("| ", StringComparison.Ordinal)).ToList();
        return lines.Count == rows + 2 && lines.Select(line => line.Split(" | ").Length).Distinct().Count() == 1;
    }
}
