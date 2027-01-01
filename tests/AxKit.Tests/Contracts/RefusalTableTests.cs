using AxKit.Core.Contracts;

namespace AxKit.Tests;

/// <summary>
/// The reasons of a refusal in release 6 (<see cref="RefusalTable"/>; docs/axKit/SPEC.md AX-11.18, AX-11.19, AX-11.25):
/// every reason once and with both its sides; a protected app tells a program nothing, and no other reason tells that
/// something is protected, locked or unlocked. Each rule is seen to fail on a planted row.
/// </summary>
[Trait("Holds", "tools-door")]
public sealed class RefusalTableTests
{
    /// <summary>Words that would tell a program what a window holds, or that an encrypted database is open in it.</summary>
    private static readonly string[] Telling = ["protected", "lock", "password", "vault", "database", "encrypt", "in use"];

    /// <summary>A reason longer than this is no short reason.</summary>
    private const int Longest = 60;

    private static List<string> Problems(IReadOnlyList<RefusalRow> rows)
    {
        var problems = new List<string>();
        if (!rows.Select(row => row.Id).SequenceEqual(Enum.GetValues<Refusal>()))
        {
            problems.Add("the rows are not every reason once, in the order of Refusal");
        }

        foreach (var row in rows)
        {
            if (row.Id == Refusal.ProtectedApp && (row.Told.Length > 0 || row.Heard != UserHears.Nothing || row.TryAgain != TryAgain.No))
            {
                problems.Add("a protected app's refusal says something");
            }

            if (row.Id != Refusal.ProtectedApp && string.IsNullOrWhiteSpace(row.Told))
            {
                problems.Add($"{row.Id} tells the program nothing");
            }

            if (row.Id != Refusal.HeldByEdit && row.Heard == UserHears.NotDecided)
            {
                problems.Add($"{row.Id} does not say what the user hears");
            }

            if (row.Told.Length > Longest || Telling.Any(word => row.Told.Contains(word, StringComparison.OrdinalIgnoreCase)))
            {
                problems.Add($"{row.Id} tells the program too much");
            }

            if ((row.Outcome == Outcome.Waits) != (row.Id == Refusal.SecureRequest))
            {
                problems.Add($"{row.Id}: a secure request alone waits");
            }
        }

        return problems;
    }

    private static List<RefusalRow> Planted(Refusal id, Func<RefusalRow, RefusalRow> change) =>
        [.. RefusalTable.Rows.Select(row => row.Id == id ? change(row) : row)];

    [Fact]
    public void Every_row_holds_the_rules_of_the_table()
    {
        Assert.Equal(17, RefusalTable.Rows.Count);
        Assert.Empty(Problems(RefusalTable.Rows));
        Assert.All(Enum.GetValues<Refusal>(), id => Assert.Equal(id, RefusalTable.Of(id).Id));
    }

    [Fact]
    public void A_planted_row_breaks_each_rule()
    {
        Assert.NotEmpty(Problems([.. RefusalTable.Rows, RefusalTable.Of(Refusal.Full)]));
        Assert.Contains("a protected app's refusal says something", Problems(Planted(Refusal.ProtectedApp, row => row with { Told = "No." })));
        Assert.Contains("Off tells the program nothing", Problems(Planted(Refusal.Off, row => row with { Told = "" })));
        Assert.Contains("Off tells the program too much", Problems(Planted(Refusal.Off, row => row with { Told = "A database is open here." })));
        Assert.Contains("Full does not say what the user hears", Problems(Planted(Refusal.Full, row => row with { Heard = UserHears.NotDecided })));
        Assert.NotEmpty(Problems(Planted(Refusal.Denied, row => row with { Outcome = Outcome.Waits })));
    }
}
