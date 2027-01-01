using AxKit.Core.Contracts;

namespace AxKit.Tests.Contracts;

/// <summary>
/// A key in two states that can hold at the same moment: which meaning it has is a row, a pair without one is a collision,
/// and no row is there without a use. Each pair is taken out once, and the table of the keys then collides.
/// </summary>
[Trait("Holds", "keys")]
public sealed class KeysInStatesThatMeetTests
{
    [Fact]
    public void Every_pair_that_meets_has_a_row_and_every_row_is_needed()
    {
        var found = KeyCollisions.Of(KeyTable.Rows);
        Assert.True(found.Count == 0, string.Join("\n", found));
        Assert.Empty(Unneeded(KeyStateTable.Rows));

        Assert.Single(Unneeded([.. KeyStateTable.Rows, new StatePair(KeyState.GraveAlert, KeyState.NoMenuOpen, AtOnce.Never)]));
    }

    [Fact]
    public void A_pair_taken_out_is_a_collision_of_two_rows_in_those_states()
    {
        foreach (var pair in KeyStateTable.Rows)
        {
            Assert.NotEmpty(KeyCollisions.Of(KeyTable.Rows, [.. KeyStateTable.Rows.Where(row => row != pair)]));
        }
    }

    [Fact]
    public void A_pair_has_one_row_and_no_state_that_gives_way_to_all()
    {
        Assert.Empty(PairProblems(KeyStateTable.Rows));

        var pair = KeyStateTable.Rows[0];
        Assert.NotEmpty(PairProblems([pair, pair with { First = pair.Second, Second = pair.First }]));
        Assert.NotEmpty(PairProblems([pair with { Second = pair.First }]));
        Assert.NotEmpty(PairProblems([pair with { Second = KeyState.Any }]));
    }

    /// <summary>What waits is told before anything else a send would be refused for, and a question of the first second takes nothing.</summary>
    [Theory]
    [InlineData(KeyState.AnAnswerWaits, KeyState.CommandRuns)]
    [InlineData(KeyState.SendWasRefused, KeyState.CommandRuns)]
    [InlineData(KeyState.AnAnswerWaits, KeyState.ValueMissing)]
    [InlineData(KeyState.SendWasRefused, KeyState.ValueMissing)]
    [InlineData(KeyState.FirstSecond, KeyState.OnAnswer)]
    public void The_first_wins(KeyState first, KeyState second)
    {
        var pair = KeyStateTable.Of(KeyStateTable.Rows, second, first);
        Assert.Equal(new StatePair(first, second, AtOnce.FirstWins), pair);
    }

    /// <summary>The dialog of the queue is what waits, so a send from it is never refused for it.</summary>
    [Theory]
    [InlineData(KeyId.DialogSendRefused)]
    [InlineData(KeyId.DialogSendOpensWaiting)]
    public void The_dialog_the_queue_brings_up_sends(KeyId id)
    {
        var row = KeyTable.Of(id);
        var window = WindowTable.Of(WindowId.ListLists);
        Assert.True(row.Scope.IsHeardAt(window, PieceId.Dialog, PieceId.Dialog));
        Assert.False(row.Scope.IsHeardAt(window, PieceId.Dialog, PieceId.Queue));

        // Said of every dialog, it would meet the queue's own key.
        var tooSoon = KeyTable.Of(KeyId.QueueTooSoon);
        Assert.False(KeyCollisions.Collide(row, tooSoon));
        Assert.True(KeyCollisions.Collide(row with { Scope = KeyScope.Of(PieceId.Dialog) }, tooSoon));
    }

    private static List<StatePair> Unneeded(IReadOnlyList<StatePair> pairs) =>
        [.. pairs.Where(pair => KeyCollisions.Of(KeyTable.Rows, [.. pairs.Where(row => row != pair)]).Count == KeyCollisions.Of(KeyTable.Rows, pairs).Count)];

    private static List<StatePair> PairProblems(IReadOnlyList<StatePair> pairs) =>
        [.. pairs.Where(pair => pair.First == pair.Second
            || new[] { pair.First, pair.Second }.Any(state => state is KeyState.Any or KeyState.WhereNothingElse)
            || pairs.Count(row => (row.First == pair.First && row.Second == pair.Second) || (row.First == pair.Second && row.Second == pair.First)) != 1)];
}
