using System.Text;

namespace AxKit.Core.Contracts;

/// <summary>A contract table as a page of Markdown, for reading: the one form of every table's <c>Page</c>.</summary>
public static class TablePage
{
    /// <summary>The page: a heading, then one line for each row under the columns' names.</summary>
    public static string Of(string title, IReadOnlyList<string> columns, IEnumerable<IReadOnlyList<string>> rows)
    {
        var page = new StringBuilder();
        page.Append("# ").Append(title).Append("\n\n");
        page.Append(Line(columns));
        page.Append(Line([.. columns.Select(_ => "---")]));
        foreach (var row in rows)
        {
            page.Append(Line(row));
        }

        return page.ToString();
    }

    /// <summary>A value of a closed list in words: "not decided" for <c>NotDecided</c>.</summary>
    public static string Words(Enum value)
    {
        var words = new StringBuilder();
        foreach (var letter in value.ToString())
        {
            if (char.IsUpper(letter) && words.Length > 0)
            {
                words.Append(' ');
            }

            words.Append(char.ToLowerInvariant(letter));
        }

        return words.ToString();
    }

    private static string Line(IReadOnlyList<string> cells) => "| " + string.Join(" | ", cells) + " |\n";
}
