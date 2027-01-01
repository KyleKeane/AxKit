using AxKit.Core.Contracts;

namespace AxKit.Tests.Contracts;

/// <summary>
/// The table of the keys of release 6: every key once, no chord with two meanings where both are heard, and none that
/// Windows, NVDA or Magnifier takes or that is kept free. Each reading is tried on planted rows as well.
/// </summary>
[Trait("Holds", "keys")]
public sealed class KeyRowsNeverCollideTests
{
    [Fact]
    public void Every_key_has_one_row_in_the_order_of_the_list()
    {
        Assert.Equal(Enum.GetValues<KeyId>(), KeyTable.Rows.Select(row => row.Id));
    }

    [Fact]
    public void A_row_has_its_chords_once_or_says_that_none_is_chosen()
    {
        Assert.Empty(ChordProblems(KeyTable.Rows));

        var row = KeyTable.Of(KeyId.Find);
        Assert.Single(ChordProblems([row with { Chords = [] }]));
        Assert.Single(ChordProblems([row with { Chords = [Chord.NotDecided, Chord.Control(KeyName.F)] }]));
        Assert.Single(ChordProblems([row with { Chords = [Chord.Control(KeyName.F), Chord.Control(KeyName.F)] }]));
    }

    [Fact]
    public void No_two_keys_collide_where_both_are_heard()
    {
        Assert.Empty(KeyCollisions.Of(KeyTable.Rows));
    }

    // A window's key against every window's, its type's, the text it holds, the text that fills it, and its own.
    [Theory]
    [InlineData(KeyId.FileBookmarks, KeyName.F, KeyId.Find)]
    [InlineData(KeyId.ListReviewDue, KeyName.Delete, KeyId.NavigatorFilterClear)]
    [InlineData(KeyId.AiNextMode, KeyName.A, KeyId.TextSelectAll)]
    [InlineData(KeyId.EditBold, KeyName.H, KeyId.EditorNextHeading)]
    [InlineData(KeyId.ListHideDone, KeyName.D, KeyId.ListReviewDue)]
    public void A_planted_collision_is_found(KeyId planted, KeyName key, KeyId meets)
    {
        var rows = KeyTable.Rows.Select(row => row.Id == planted ? row with { Chords = [Chord.Control(key)] } : row).ToList();
        Assert.Contains(KeyCollisions.Of(rows), found => Names(found, planted) && Names(found, meets));
    }

    /// <summary>
    /// With no row in place of another, the keys that meet are the pairs the table names and no other. axVault's lock is
    /// the one that is named and does not meet: its text is in a dialog, over its window.
    /// </summary>
    [Fact]
    public void Each_row_in_place_of_another_would_collide_with_it_and_no_other_would()
    {
        var bare = KeyTable.Rows.Select(row => row with { InPlaceOf = null }).ToList();
        var named = KeyTable.Rows.Where(row => row.InPlaceOf is not null && row.Id != KeyId.VaultLock).ToList();
        var found = KeyCollisions.Of(bare);
        Assert.All(named, row => Assert.Contains(found, line => Names(line, row.Id) && Names(line, row.InPlaceOf!.Value)));
        Assert.Equal(named.Count, found.Count);
    }

    [Fact]
    public void The_keys_of_a_piece_meet_those_of_the_windows_whose_parts_hold_it_and_no_others()
    {
        var find = KeyTable.Of(KeyId.Find);
        bool Meet(KeyScope one, KeyScope other) => KeyCollisions.Collide(find with { Scope = one }, find with { Scope = other });

        Assert.True(Meet(KeyScope.Of(PieceId.OneLineField), KeyScope.Of(WindowType.Hotkey)));
        Assert.True(Meet(KeyScope.Of(PieceId.SeveralLines), KeyScope.Of(WindowId.EditEditor)));
        Assert.False(Meet(KeyScope.Of(PieceId.SeveralLines), KeyScope.Of(WindowId.ReadViewer)));
        Assert.True(Meet(KeyScope.Of(PieceId.Queue), KeyScope.Of(PieceId.Button)));
        Assert.True(Meet(KeyScope.Of(PieceId.Dialog), KeyScope.Of(WindowId.ListQuickAdd)));

        // The cursor stays in the field, and the menu and the dialog stand in place of the parts.
        Assert.False(Meet(KeyScope.Of(PieceId.List), KeyScope.Of(WindowType.Hotkey)));
        Assert.False(Meet(KeyScope.Of(PieceId.Menu), KeyScope.Of(WindowType.Navigator)));
        Assert.False(Meet(KeyScope.Of(PieceId.Dialog), KeyScope.Of(WindowType.Navigator)));
    }

    [Fact]
    public void A_key_of_any_program_meets_every_other()
    {
        var rows = KeyTable.Rows.Select(row => row.Id == KeyId.OpenShow ? row with { Chords = [Chord.ControlShift(KeyName.C)] } : row).ToList();
        Assert.Contains(KeyCollisions.Of(rows), found => Names(found, KeyId.OpenShow) && Names(found, KeyId.FileCopyPath));
    }

    [Fact]
    public void The_same_key_in_two_windows_is_no_collision()
    {
        Assert.False(KeyCollisions.Collide(KeyTable.Of(KeyId.ListNewItem), KeyTable.Of(KeyId.VaultNewEntry)));
    }

    [Fact]
    public void A_row_in_place_of_another_shares_a_key_with_it()
    {
        Assert.Empty(NeedlessPlaces(KeyTable.Rows));

        var rows = KeyTable.Rows.Select(row => row.Id == KeyId.FileDelete ? row with { Chords = [Chord.Control(KeyName.D)] } : row).ToList();
        Assert.Single(NeedlessPlaces(rows));
    }

    [Fact]
    public void No_key_is_one_that_Windows_NVDA_or_Magnifier_takes_or_that_is_kept_free()
    {
        Assert.Empty(TakenProblems(KeyTable.Rows));

        var row = KeyTable.Of(KeyId.Find);
        Chord[] refused = [Chord.ControlAlt(KeyName.H), Chord.Alt(KeyName.Tab), Chord.Control(KeyName.Escape), Chord.Alt(KeyName.F2), Chord.Alt(KeyName.F12)];
        Assert.All(refused, chord => Assert.Single(TakenProblems([row with { Chords = [chord] }])));

        // Alt+F2 to Alt+F12 but for Alt+F4, which closes the window.
        Assert.Equal(10, TakenKeys.KeptFree.Count);
        Assert.DoesNotContain(Chord.Alt(KeyName.F4), TakenKeys.KeptFree);
    }

    /// <summary>The Windows key cannot be written as a chord at all (<see cref="HeldKeys"/>).</summary>
    [Fact]
    public void A_key_of_any_program_has_Control_and_Shift_and_opens_one_window()
    {
        Assert.Empty(GlobalProblems(KeyTable.Rows));
        Assert.Equal(["None", "Control", "Alt", "Shift"], Enum.GetNames<HeldKeys>());

        var row = KeyTable.Of(KeyId.OpenShow);
        Assert.Single(GlobalProblems([row with { Chords = [Chord.ControlAlt(KeyName.Space)] }]));
        Assert.Single(GlobalProblems([row with { Chords = [Chord.Plain(KeyName.F12)] }]));
    }

    [Fact]
    public void A_chord_is_said_one_way()
    {
        Assert.Equal("Control+Shift+Enter", Chord.ControlShift(KeyName.Enter).Words);
        Assert.Equal("Alt+Shift+Page Up", Chord.AltShift(KeyName.PageUp).Words);
        Assert.Equal("Control+1", Chord.Control(KeyName.Digit1).Words);
        Assert.Equal("not decided", Chord.NotDecided.Words);
        var names = Enum.GetValues<KeyName>();
        Assert.Equal(names.Length, names.Select(key => Chord.Plain(key).Words).Distinct().Count());
    }

    [Fact]
    public void The_page_has_a_line_for_every_key()
    {
        // Two lines more: the columns' names and the rule under them.
        var lines = KeyTable.Page().Split('\n').Count(line => line.StartsWith("| ", StringComparison.Ordinal));
        Assert.Equal(KeyTable.Rows.Count + 2, lines);
    }

    private static bool Names(string found, KeyId id) => found.Contains($" {id} (", StringComparison.Ordinal);

    private static List<KeyId> ChordProblems(IEnumerable<KeyRow> rows) =>
        [.. rows.Where(row => row.Chords.Count == 0
            || row.Chords.Distinct().Count() != row.Chords.Count
            || (row.Chords.Contains(Chord.NotDecided) && row.Chords.Count > 1)).Select(row => row.Id)];

    private static List<string> TakenProblems(IEnumerable<KeyRow> rows) =>
        [.. rows.SelectMany(row => row.Chords
            .Where(chord => TakenKeys.By(chord) is not null || TakenKeys.KeptFree.Contains(chord))
            .Select(chord => $"{row.Id}: {chord}"))];

    private static List<KeyId> GlobalProblems(IEnumerable<KeyRow> rows) =>
        [.. rows.Where(row => row.Scope.Reach == KeyReach.AnyProgram
            && (row.Scope.Windows.Count != 1
                || row.Chords.Any(chord => chord != Chord.NotDecided && chord.Held != (HeldKeys.Control | HeldKeys.Shift)))).Select(row => row.Id)];

    /// <summary>The rows that name another as the one they stand in place of, and share no key with it.</summary>
    private static List<KeyId> NeedlessPlaces(IReadOnlyList<KeyRow> rows) =>
        [.. rows.Where(row => row.InPlaceOf is { } other && !row.Chords.Any(rows.Single(one => one.Id == other).Chords.Contains)).Select(row => row.Id)];
}
