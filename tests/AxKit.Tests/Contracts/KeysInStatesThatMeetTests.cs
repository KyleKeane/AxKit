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

    /// <summary>What waits is told before anything else a send would be refused for; a grave alert has its own gesture; and an answer that cannot be used is neither charged nor given.</summary>
    [Theory]
    [InlineData(KeyState.AnAnswerWaits, KeyState.ValueMissing)]
    [InlineData(KeyState.SendWasRefused, KeyState.ValueMissing)]
    [InlineData(KeyState.GraveAlert, KeyState.OnAnswer)]
    [InlineData(KeyState.AnswerCharged, KeyState.OnAnswer)]
    [InlineData(KeyState.CannotBeUsed, KeyState.OnAnswer)]
    [InlineData(KeyState.CannotBeUsed, KeyState.AnswerCharged)]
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
        var grave = KeyTable.Of(KeyId.QueueGraveNothing);
        Assert.False(KeyCollisions.Collide(row, grave));
        Assert.True(KeyCollisions.Collide(row with { Scope = KeyScope.Of(PieceId.Dialog) }, grave));
    }

    /// <summary>
    /// The maintainer's word of 2027-01-01: in every list of answers, whether it arrived or the user opened it, the first
    /// Enter gives nothing and the second gives the answer; Shift+Enter gives it in one press; nothing is held for a time;
    /// and a typed character reads the question again.
    /// </summary>
    [Fact]
    public void An_answer_takes_two_Enters_in_every_dialog_and_Shift_Enter_gives_it_at_once()
    {
        Assert.Empty(AnswerProblems(KeyTable.Rows));

        // Back to one Enter, for what arrived alone, without the one press, and a letter that moves.
        Assert.NotEmpty(AnswerProblems(Changed(KeyId.DialogChargeAnswer, row => row with { Effect = KeyEffect.Acts })));
        Assert.NotEmpty(AnswerProblems(Changed(KeyId.DialogAnswer, row => row with { Scope = KeyScope.Of(PieceId.Queue) })));
        Assert.NotEmpty(AnswerProblems([.. KeyTable.Rows.Where(row => row.Id != KeyId.DialogAnswerAtOnce)]));
        Assert.NotEmpty(AnswerProblems(Changed(KeyId.DialogReadAgain, row => row with { Effect = KeyEffect.Moves })));
        Assert.DoesNotContain(Enum.GetNames<KeyState>(), name => name.Contains("Second", StringComparison.Ordinal));
        Assert.DoesNotContain(SettingTable.Rows, row => row.Name.Contains("enter", StringComparison.Ordinal));
    }

    /// <summary>A grave alert is answered by its gesture alone: one press gives no yes, and Control+Enter neither a yes nor a no (the maintainer, 2026-12-24).</summary>
    [Fact]
    public void One_press_gives_no_yes_in_a_grave_alert()
    {
        Assert.Empty(GraveProblems(KeyTable.Rows));
        Assert.Equal([KeyId.QueueGraveNothing], GraveProblems(Changed(KeyId.QueueGraveNothing, row => row with { Effect = KeyEffect.Acts })));
        Assert.Equal([KeyId.QueueGraveOnePress], GraveProblems(Changed(KeyId.QueueGraveOnePress, row => row with { Effect = KeyEffect.Acts })));
        Assert.Equal((KeyEffect.Nothing, null), (KeyTable.Of(KeyId.QueueGraveNothing).Effect, KeyTable.Of(KeyId.QueueGraveNothing).Command));

        // All three presses that answer another question are weighed there, and the one that leaves it.
        Assert.Equal(
            [Chord.Plain(KeyName.Enter), Chord.Shift(KeyName.Enter), Chord.Plain(KeyName.Escape), Chord.Control(KeyName.Enter)],
            KeyTable.Rows.Where(row => row.State == KeyState.GraveAlert && row.Id is not (KeyId.QueueGraveAnswer or KeyId.QueueGraveDeny)).SelectMany(row => row.Chords));
    }

    /// <summary>The maintainer, 2027-01-01: Escape twice denies a grave alert, and Shift+Escape once. axTerminal's own Shift+Escape is not heard there.</summary>
    [Fact]
    public void A_grave_alert_is_denied_by_Escape_twice_or_Shift_Escape_once()
    {
        var deny = KeyTable.Of(KeyId.QueueGraveDeny);
        Assert.Equal(["Escape twice", "Shift+Escape"], deny.Chords.Select(chord => chord.Words));
        Assert.Equal((KeyEffect.Acts, KeyState.GraveAlert, false), (deny.Effect, deny.State, deny.UserMayChange));

        var send = KeyTable.Of(KeyId.TerminalSendEscape);
        var terminal = WindowTable.Of(WindowId.TerminalMain);
        Assert.False(KeyCollisions.Collide(send, deny));
        Assert.All(new[] { PieceId.SeveralLines, PieceId.ReadOnlyText }, piece =>
        {
            Assert.True(send.Scope.IsHeardAt(terminal, piece));
            Assert.False(send.Scope.IsHeardAt(terminal, piece, PieceId.Queue));
        });
        Assert.True((send with { Scope = KeyScope.Of(WindowId.TerminalMain) }).Scope.IsHeardAt(terminal, PieceId.ReadOnlyText, PieceId.Queue));
    }

    /// <summary>The maintainer, 2026-12-19: a window is not closed while questions wait; the key says how many and the way to them.</summary>
    [Fact]
    public void A_window_with_waiting_questions_is_not_closed_by_its_key()
    {
        var closes = KeyTable.Of(KeyId.CloseWindow);
        var refuses = KeyTable.Of(KeyId.CloseWindowRefused);
        Assert.Equal(closes.Chords, refuses.Chords);
        Assert.Equal((KeyScope.EveryWindow, KeyState.QuestionsWait, KeyEffect.Reads, null), (refuses.Scope, refuses.State, refuses.Effect, refuses.Command));
        Assert.Equal(["count", "key"], PieceWords.Of(PieceWordId.QueueHoldsWindow).Holes);
    }

    private static List<KeyRow> Changed(KeyId id, Func<KeyRow, KeyRow> change) => [.. KeyTable.Rows.Select(row => row.Id == id ? change(row) : row)];

    private static List<string> AnswerProblems(IReadOnlyList<KeyRow> rows)
    {
        bool Has(Chord chord, KeyState state, KeyEffect effect) => rows.Count(row => row.State == state && row.Effect == effect
            && row.Scope.Reach == KeyReach.Piece && row.Scope.Pieces.SequenceEqual([PieceId.Dialog]) && row.Scope.NotIn is null && row.Chords.Contains(chord)) == 1;

        (string Name, bool Holds)[] rules =
        [
            ("the first Enter charges", Has(Chord.Plain(KeyName.Enter), KeyState.OnAnswer, KeyEffect.Reads)),
            ("the second gives the answer", Has(Chord.Plain(KeyName.Enter), KeyState.AnswerCharged, KeyEffect.Acts)),
            ("Shift+Enter gives it at once", Has(Chord.Shift(KeyName.Enter), KeyState.OnAnswer, KeyEffect.Acts)),
            ("Control+Enter does too", Has(Chord.Control(KeyName.Enter), KeyState.Any, KeyEffect.Acts)),
            ("a letter reads the question", Has(Chord.Plain(KeyName.AnyLetter), KeyState.OnAnswer, KeyEffect.Reads)),
            ("and so does another character", Has(Chord.Plain(KeyName.AnyCharacter), KeyState.OnAnswer, KeyEffect.Reads)),
        ];
        return [.. rules.Where(rule => !rule.Holds).Select(rule => rule.Name)];
    }

    private static List<KeyId> GraveProblems(IEnumerable<KeyRow> rows) =>
        [.. rows.Where(row => row.State == KeyState.GraveAlert && row.Id is not (KeyId.QueueGraveAnswer or KeyId.QueueGraveDeny) && row.Effect == KeyEffect.Acts).Select(row => row.Id)];

    private static List<StatePair> Unneeded(IReadOnlyList<StatePair> pairs) =>
        [.. pairs.Where(pair => KeyCollisions.Of(KeyTable.Rows, [.. pairs.Where(row => row != pair)]).Count == KeyCollisions.Of(KeyTable.Rows, pairs).Count)];

    private static List<StatePair> PairProblems(IReadOnlyList<StatePair> pairs) =>
        [.. pairs.Where(pair => pair.First == pair.Second
            || new[] { pair.First, pair.Second }.Any(state => state is KeyState.Any or KeyState.WhereNothingElse)
            || pairs.Count(row => (row.First == pair.First && row.Second == pair.Second) || (row.First == pair.Second && row.Second == pair.First)) != 1)];
}
