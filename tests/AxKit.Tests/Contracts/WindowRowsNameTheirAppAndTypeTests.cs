using AxKit.Core.Contracts;

namespace AxKit.Tests.Contracts;

/// <summary>
/// The table of the windows holds every window of release 6 once, each of an app and a type that exist, and every app
/// has a window. The reading is tried on planted rows as well.
/// </summary>
[Trait("Holds", "contracts")]
public sealed class WindowRowsNameTheirAppAndTypeTests
{
    [Fact]
    public void Every_window_has_one_row_and_every_app_a_window()
    {
        Assert.Equal(Enum.GetValues<WindowId>(), WindowTable.Rows.Select(row => row.Id));
        Assert.Equal(WindowTable.Rows.Count, WindowTable.Rows.Select(row => row.Name).Distinct().Count());
        Assert.Equal(Enum.GetValues<AppId>(), WindowTable.Rows.Select(row => row.App).Distinct());
    }

    [Fact]
    public void Every_window_names_an_app_and_a_type_that_exist()
    {
        Assert.Empty(Problems(WindowTable.Rows));

        var row = WindowTable.Of(WindowId.FileFolder);
        Assert.Single(Problems([row with { App = (AppId)99 }]));
        Assert.Single(Problems([row with { Type = (WindowType)99 }]));
        Assert.Single(Problems([row with { App = AppId.Edit }]));
    }

    [Fact]
    public void The_page_has_a_line_for_every_window()
    {
        var page = WindowTable.Page();
        Assert.All(WindowTable.Rows, row => Assert.Contains($"\n| {row.Name} |", page, StringComparison.Ordinal));
    }

    private static List<string> Problems(IEnumerable<WindowRow> rows)
    {
        var problems = new List<string>();
        foreach (var row in rows)
        {
            if (AppTable.Rows.All(app => app.Id != row.App))
            {
                problems.Add($"{row.Name}: no app {row.App}");
            }
            else if (!row.Name.StartsWith(AppTable.Of(row.App).Word + ".", StringComparison.Ordinal))
            {
                problems.Add($"{row.Name}: its name does not start with its app's word");
            }

            if (!Enum.IsDefined(row.Type))
            {
                problems.Add($"{row.Name}: no type {row.Type}");
            }
        }

        return problems;
    }
}
