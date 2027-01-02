using AxKit.Core.Contracts;

namespace AxKit.Tests.Contracts;

/// <summary>
/// The numbers of release 6 (<see cref="NumberTable"/>): every id once, none without a unit, each of an app, a piece or a
/// shared part that is there, each with one sentence that says what it bounds, and none that a setting already starts on.
/// Each rule is seen to fail on a planted row.
/// </summary>
[Trait("Holds", "contracts")]
public sealed class NumberTableTests
{
    private static List<string> Problems(IReadOnlyList<NumberRow> rows)
    {
        var problems = new List<string>();
        if (!rows.Select(row => row.Id).SequenceEqual(Enum.GetValues<NumberId>()))
        {
            problems.Add("the rows are not every number once, in the order of NumberId");
        }

        foreach (var row in rows)
        {
            if (!Enum.IsDefined(row.Unit))
            {
                problems.Add($"{row.Id} has no unit");
            }

            if (!Enum.IsDefined(row.By))
            {
                problems.Add($"{row.Id} does not say who chose it");
            }

            if (!IsThere(row.Of))
            {
                problems.Add($"{row.Id} is of no app, piece or shared part that is there");
            }

            if (row.Number <= 0 || (IsShare(row.Unit) && row.Number > 1) || (IsCount(row.Unit) && row.Number != decimal.Truncate(row.Number)))
            {
                problems.Add($"{row.Id}: {row.Number} cannot be a number of {row.Unit}");
            }

            if (!row.Bounds.EndsWith('.') || row.Bounds.Contains(". ", StringComparison.Ordinal) || row.Bounds.Contains('|'))
            {
                problems.Add($"{row.Id} does not say in one sentence what it bounds");
            }

            if (row.ChangedBy is { } setting && StartsOnANumber(SettingTable.Of(setting)))
            {
                problems.Add($"{row.Id} stands twice: the setting that changes it starts on a number");
            }
        }

        return problems;
    }

    private static bool IsThere(NumberOf of) =>
        of.App is { } app ? AppTable.Rows.Any(row => row.Id == app)
        : of.Piece is { } piece ? PieceTable.Rows.Any(row => row.Id == piece)
        : of.Part is { } part && Enum.IsDefined(part);

    private static bool IsShare(Unit unit) => unit is Unit.ShareOfFullLoudness or Unit.ShareOfTheModelsRoom or Unit.ShareOfTheRowsHeight;

    private static bool IsCount(Unit unit) =>
        unit is Unit.Things or Unit.Words or Unit.Characters or Unit.Lines or Unit.Rows or Unit.Rounds or Unit.Tones or Unit.Bits or Unit.Bytes;

    private static bool StartsOnANumber(SettingRow setting) => setting.First.Value is { Length: > 0 } value && char.IsDigit(value[0]);

    private static List<NumberRow> Planted(Func<NumberRow, NumberRow> change) =>
        [.. NumberTable.Rows.Select(row => row.Id == NumberId.UserSoundSeconds ? change(row) : row)];

    [Fact]
    public void Every_row_holds_the_rules_of_the_table()
    {
        Assert.Empty(Problems(NumberTable.Rows));
        Assert.All(Enum.GetValues<NumberId>(), id => Assert.Equal(id, NumberTable.Of(id).Id));
    }

    [Fact]
    public void A_planted_row_breaks_each_rule()
    {
        Assert.NotEmpty(Problems([.. NumberTable.Rows, NumberTable.Of(NumberId.UserSoundSeconds)]));
        Assert.Contains("UserSoundSeconds has no unit", Problems(Planted(row => row with { Unit = (Unit)99 })));
        Assert.Contains("UserSoundSeconds does not say who chose it", Problems(Planted(row => row with { By = (ChosenBy)99 })));
        Assert.Contains("UserSoundSeconds is of no app, piece or shared part that is there", Problems(Planted(row => row with { Of = new((AppId)99) })));
        Assert.Contains("UserSoundSeconds is of no app, piece or shared part that is there", Problems(Planted(row => row with { Of = new((PieceId)99) })));
        Assert.Contains("UserSoundSeconds is of no app, piece or shared part that is there", Problems(Planted(row => row with { Of = new((SharedPart)99) })));
        Assert.Contains("UserSoundSeconds: 0 cannot be a number of Seconds", Problems(Planted(row => row with { Number = 0m })));
        Assert.Contains("UserSoundSeconds: 2 cannot be a number of ShareOfFullLoudness", Problems(Planted(row => row with { Number = 2m, Unit = Unit.ShareOfFullLoudness })));
        Assert.Contains("UserSoundSeconds: 1.5 cannot be a number of Lines", Problems(Planted(row => row with { Number = 1.5m, Unit = Unit.Lines })));
        Assert.Contains("UserSoundSeconds does not say in one sentence what it bounds", Problems(Planted(row => row with { Bounds = "" })));
        Assert.Contains("UserSoundSeconds does not say in one sentence what it bounds", Problems(Planted(row => row with { Bounds = "One. Two." })));
        Assert.Contains("UserSoundSeconds stands twice: the setting that changes it starts on a number", Problems(Planted(row => row with { ChangedBy = SettingId.VaultGiveBack })));
        Assert.Empty(Problems(Planted(row => row with { ChangedBy = SettingId.KeepRecent })));
    }

    /// <summary>The connector outwaits a window, and a window the taking up, or an app is started twice.</summary>
    [Fact]
    public void Each_end_of_a_request_waits_longer_than_the_one_under_it()
    {
        static decimal Of(NumberId id) => NumberTable.Of(id).Number;
        Assert.True(Of(NumberId.TakenUpSeconds) < Of(NumberId.RequestSeconds));
        Assert.True(Of(NumberId.RequestSeconds) < Of(NumberId.ConnectorWaitSeconds));
        Assert.True(Of(NumberId.OutcomeQuietSeconds) < Of(NumberId.OutcomeListenSeconds));
    }

    [Fact]
    public void The_page_has_a_whole_line_for_every_number()
    {
        var lines = NumberTable.Page().Split('\n').Where(line => line.StartsWith("| ", StringComparison.Ordinal)).ToList();
        Assert.Equal(NumberTable.Rows.Count + 2, lines.Count);
        Assert.All(lines, line => Assert.Equal(7, line.Split(" | ").Length));
    }
}
