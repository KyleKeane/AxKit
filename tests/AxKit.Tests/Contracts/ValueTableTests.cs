using AxKit.Core.Contracts;

namespace AxKit.Tests;

/// <summary>
/// The kinds of value of release 6 (<see cref="ValueTable"/>): every kind once, each saying how it is said and how it
/// is checked; a secret is never said nor read back; what nobody types has nothing to check. Each rule is seen to fail
/// on a planted row.
/// </summary>
[Trait("Holds", "accessibility")]
public sealed class ValueTableTests
{
    private static List<string> Problems(IReadOnlyList<ValueRow> rows)
    {
        var problems = new List<string>();
        if (!rows.Select(row => row.Id).SequenceEqual(Enum.GetValues<ValueKind>()))
        {
            problems.Add("the rows are not every kind once, in the order of ValueKind");
        }

        foreach (var row in rows)
        {
            if (!Enum.IsDefined(row.Said) || !Enum.IsDefined(row.Empty) || !Enum.IsDefined(row.Check) || !Enum.IsDefined(row.Editor))
            {
                problems.Add($"{row.Id} does not say how it is said, checked or changed");
            }

            var secret = row.Id == ValueKind.Secret;
            if ((row.Said == ValueSaid.Hidden) != secret || (row.Check == ValueCheck.NeverReadBack) != secret || (row.Editor == ValueEditor.HiddenField) != secret)
            {
                problems.Add($"{row.Id}: a secret, and a secret alone, is hidden, never read back and typed in the hidden field");
            }

            if (row.Editor == ValueEditor.Field && row.Check == ValueCheck.Picked)
            {
                problems.Add($"{row.Id} is typed and not checked");
            }
        }

        return problems;
    }

    private static List<ValueRow> Planted(ValueKind id, Func<ValueRow, ValueRow> change) =>
        [.. ValueTable.Rows.Select(row => row.Id == id ? change(row) : row)];

    [Fact]
    public void Every_row_holds_the_rules_of_the_table()
    {
        Assert.Equal(15, ValueTable.Rows.Count);
        Assert.Empty(Problems(ValueTable.Rows));
        Assert.All(Enum.GetValues<ValueKind>(), id => Assert.Equal(id, ValueTable.Of(id).Id));
    }

    [Fact]
    public void A_planted_row_breaks_each_rule()
    {
        Assert.NotEmpty(Problems([.. ValueTable.Rows, ValueTable.Of(ValueKind.Text)]));
        Assert.Contains("Date does not say how it is said, checked or changed", Problems(Planted(ValueKind.Date, row => row with { Said = (ValueSaid)99 })));
        Assert.NotEmpty(Problems(Planted(ValueKind.Secret, row => row with { Said = ValueSaid.AsItIs })));
        Assert.NotEmpty(Problems(Planted(ValueKind.Link, row => row with { Editor = ValueEditor.HiddenField })));
        Assert.Contains("Number is typed and not checked", Problems(Planted(ValueKind.Number, row => row with { Check = ValueCheck.Picked })));
    }

    /// <summary>The kinds that wait for the maintainer are exactly these; one leaves the list with a yes, and none joins it unseen.</summary>
    [Fact]
    public void Six_kinds_are_not_decided()
    {
        Assert.Equal(
            [ValueKind.Choices, ValueKind.Words, ValueKind.Path, ValueKind.Duration, ValueKind.Command, ValueKind.Look],
            ValueTable.Rows.Where(row => !row.Decided).Select(row => row.Id));
    }
}
