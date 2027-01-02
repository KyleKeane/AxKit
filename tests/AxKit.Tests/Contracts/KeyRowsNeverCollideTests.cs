using AxKit.Core.Contracts;

namespace AxKit.Tests.Contracts;

/// <summary>
/// The table of the keys of release 6: every key once, no chord with two meanings where both are heard, and none that
/// Windows, NVDA or Magnifier takes or that is kept free. Each reading is tried on planted rows as well.
/// </summary>
[Trait("Holds", "keys")]
public sealed class KeyRowsNeverCollideTests
{
    /// <summary>Every navigator's key but Refresh and the details, and axFile's of a row and of what plays.</summary>
    private static readonly KeyId[] OnARow =
    [
        .. Enum.GetValues<KeyId>().Where(id => id is >= KeyId.NavigatorOpen and <= KeyId.NavigatorUndo and not KeyId.NavigatorRefresh),
        KeyId.FileRead, KeyId.FileReadSecond, KeyId.FileProperties, KeyId.FileCopy, KeyId.FileCut, KeyId.FilePaste, KeyId.FileCopyPath, KeyId.FileDelete,
        KeyId.FileBookmark,
        .. Enum.GetValues<KeyId>().Where(id => id is >= KeyId.FilePlayPause and <= KeyId.FilePlaySlower),
        KeyId.RowsMoveTo,
    ];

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
    [InlineData(KeyId.ListReviewDue, KeyName.Delete, KeyId.NavigatorDelete)]
    [InlineData(KeyId.AiNextMode, KeyName.A, KeyId.TextSelectAll)]
    [InlineData(KeyId.EditBold, KeyName.H, KeyId.EditorNextHeading)]
    [InlineData(KeyId.ListHideDone, KeyName.D, KeyId.ListReviewDue)]
    public void A_planted_collision_is_found(KeyId planted, KeyName key, KeyId meets)
    {
        var rows = KeyTable.Rows.Select(row => row.Id == planted ? row with { Chords = [Chord.Control(key)] } : row).ToList();
        Assert.Contains(KeyCollisions.Of(rows), found => Names(found, planted) && Names(found, meets));
    }

    /// <summary>The maintainer's answer of 2027-01-01: the two keys of what arrived in every window, the two of the line, and F6 for the times of a file alone.</summary>
    [Fact]
    public void The_keys_of_notifications_are_every_windows_and_F6_has_the_times_of_a_file_alone()
    {
        Assert.Empty(ArrivedProblems(KeyTable.Rows));

        // Back on F6, in one window alone, and the old key of the line beside the list's.
        Assert.NotEmpty(ArrivedProblems(Changed(KeyId.GoWaiting, row => row with { Chords = [Chord.Plain(KeyName.F6)] })));
        Assert.NotEmpty(ArrivedProblems(Changed(KeyId.NotificationsList, row => row with { Scope = KeyScope.Of(WindowId.FileFolder) })));
        Assert.NotEmpty(ArrivedProblems(Changed(KeyId.FileGoTo, row => row with { Chords = [Chord.Shift(KeyName.F6)] })));
        Assert.Contains(
            KeyCollisions.Of(Changed(KeyId.TextSayLine, row => row with { Chords = [Chord.Shift(KeyName.F12)] })),
            found => Names(found, KeyId.TextSayLine) && Names(found, KeyId.NotificationsList));

        Assert.Equal([Chord.Control(KeyName.G)], KeyTable.Of(KeyId.TextGoToLine).Chords);
        Assert.Equal([Chord.ControlShift(KeyName.G)], KeyTable.Of(KeyId.TextSayLine).Chords);
        Assert.Equal([Chord.Alt(KeyName.D), Chord.Control(KeyName.O)], KeyTable.Of(KeyId.FileGoTo).Chords);

        // Both keys of the line are of every text.
        Assert.All(new[] { KeyId.TextGoToLine, KeyId.TextSayLine }, id =>
        {
            Assert.Equal(KeyReach.Piece, KeyTable.Of(id).Scope.Reach);
            Assert.Equal([PieceId.ReadOnlyText, PieceId.SeveralLines], KeyTable.Of(id).Scope.Pieces);
        });
    }

    /// <summary>The maintainer's walk of axEdit, 2027-01-01: when the file was saved and when it was opened, where a file is open, and the edge sound elsewhere.</summary>
    [Fact]
    public void F6_says_when_a_file_was_saved_and_Shift_F6_when_it_was_opened()
    {
        WindowId[] withAFile = [WindowId.EditEditor, WindowId.ReadViewer];
        Assert.Equal([Chord.Plain(KeyName.F6)], KeyTable.Of(KeyId.DocumentSaved).Chords);
        Assert.Equal([Chord.Shift(KeyName.F6)], KeyTable.Of(KeyId.DocumentOpened).Chords);
        Assert.All(new[] { KeyId.DocumentSaved, KeyId.DocumentOpened }, id =>
        {
            Assert.Equal(withAFile, KeyTable.Of(id).Scope.Windows);
            Assert.Equal(KeyEffect.Reads, KeyTable.Of(id).Effect);
            Assert.Equal(KeyId.NoDocument, KeyTable.Of(id).InPlaceOf);
        });

        var elsewhere = KeyTable.Of(KeyId.NoDocument);
        Assert.Equal((KeyScope.EveryWindow, KeyEffect.Nothing), (elsewhere.Scope, elsewhere.Effect));
    }

    /// <summary>The maintainer's walk of axOpen, 2027-01-01: one command, one row, one key in every window that has it.</summary>
    [Fact]
    public void Show_in_axFile_has_one_key()
    {
        var row = Assert.Single(KeyTable.Rows, row => row.Command == "all.show-in-axfile");
        Assert.Equal([Chord.Control(KeyName.E)], row.Chords);
        Assert.Equal([WindowId.ListLists, WindowId.OpenSearch, WindowId.SettingsMain, WindowId.VaultMain], row.Scope.Windows);
    }

    /// <summary>The maintainer's walk of axFile, 2027-01-01: what acts on a row or on what plays is not heard in the address field, which keeps its own keys.</summary>
    [Fact]
    public void The_keys_of_a_row_are_never_heard_in_axFiles_address_field()
    {
        Assert.Empty(HeardOutsideTheList(KeyTable.Rows));

        Assert.Equal([KeyId.FilePlayForward], HeardOutsideTheList(Changed(KeyId.FilePlayForward, row => row with { Scope = KeyScope.Of(WindowId.FileFolder) })));
        Assert.Equal([KeyId.NavigatorOpen], HeardOutsideTheList(Changed(KeyId.NavigatorOpen, row => row with { Scope = KeyScope.Of(WindowType.Navigator) })));
        Assert.Contains(
            KeyCollisions.Of(Changed(KeyId.FileCut, row => row with { Scope = KeyScope.Of(WindowId.FileFolder) })),
            found => Names(found, KeyId.FileCut) && Names(found, KeyId.FieldEditing));
    }

    /// <summary>
    /// The address field is a field of one line, and so is a small box over the window (Find, a new name): each has its own
    /// Enter, and Ctrl+Space acts on the place the field names only in the field itself (the maintainer, 2026-12-20).
    /// </summary>
    [Fact]
    public void A_small_box_over_axFile_has_its_own_keys_and_not_the_address_fields()
    {
        var enter = Chord.Plain(KeyName.Enter);
        var bookmark = Chord.Control(KeyName.Space);
        Assert.Equal([KeyId.NavigatorOpen], HeardInAxFile(KeyTable.Rows, enter, PieceId.List));
        Assert.Equal([KeyId.FileAddressOpen], HeardInAxFile(KeyTable.Rows, enter, PieceId.OneLineField));
        Assert.Equal([KeyId.SmallBoxDo], HeardInAxFile(KeyTable.Rows, enter, PieceId.OneLineField, PieceId.SmallBox));
        Assert.Equal([KeyId.FileBookmark], HeardInAxFile(KeyTable.Rows, bookmark, PieceId.List));
        Assert.Equal([KeyId.FileAddressBookmark], HeardInAxFile(KeyTable.Rows, bookmark, PieceId.OneLineField));
        Assert.Empty(HeardInAxFile(KeyTable.Rows, bookmark, PieceId.OneLineField, PieceId.SmallBox));

        // Not narrowed to the field, its Enter would be heard in the box as well.
        var wide = Changed(KeyId.FileAddressOpen, row => row with { Scope = KeyScope.Of(WindowId.FileFolder) });
        Assert.Contains(KeyId.FileAddressOpen, HeardInAxFile(wide, enter, PieceId.OneLineField, PieceId.SmallBox));
    }

    /// <summary>The same walk: the keys as chosen, one command for Enter, playing among what it does, and no command for a text file.</summary>
    [Fact]
    public void AxFile_has_the_keys_of_its_walk()
    {
        (KeyId Id, Chord Chord)[] chosen =
        [
            (KeyId.FileNewMarkdown, Chord.Control(KeyName.T)), (KeyId.RowsMoveTo, Chord.Control(KeyName.M)), (KeyId.FilePlayPause, Chord.Control(KeyName.P)),
            (KeyId.FilePlayForward, Chord.Control(KeyName.Right)), (KeyId.FilePlayBack, Chord.Control(KeyName.Left)),
            (KeyId.FilePlayNext, Chord.ControlShift(KeyName.Right)), (KeyId.FilePlayPrevious, Chord.ControlShift(KeyName.Left)),
            (KeyId.FilePlayFaster, Chord.Control(KeyName.U)), (KeyId.FilePlaySlower, Chord.ControlShift(KeyName.U)),
        ];
        Assert.All(chosen, one =>
        {
            Assert.Equal([one.Chord], KeyTable.Of(one.Id).Chords);
            Assert.Contains(WindowId.FileFolder, KeyTable.Of(one.Id).Scope.Windows);
        });

        // Enter in the list is the navigators' own row alone, and in the address field it is the same command.
        var folder = WindowTable.Of(WindowId.FileFolder);
        Assert.Equal(
            [KeyId.NavigatorOpen, KeyId.FileAddressOpen],
            KeyTable.Rows.Where(row => row.State == KeyState.Any && row.Scope.IsHeardIn(folder) && row.Chords.Contains(Chord.Plain(KeyName.Enter))).Select(row => row.Id));
        Assert.Equal(KeyTable.Of(KeyId.NavigatorOpen).Command, KeyTable.Of(KeyId.FileAddressOpen).Command);

        // Of the commands that make something in axFile, these have a key.
        Assert.Equal(
            ["file.new-folder", "file.new-markdown", "file.new-window"],
            KeyTable.Rows.Select(row => row.Command).Where(command => command?.StartsWith("file.new-", StringComparison.Ordinal) == true));
    }

    /// <summary>
    /// With no row in place of another, the keys that meet are the pairs the table names and no other. The lock is the one
    /// that is named and does not meet: the full editor stands over its window.
    /// </summary>
    [Fact]
    public void Each_row_in_place_of_another_would_collide_with_it_and_no_other_would()
    {
        var bare = KeyTable.Rows.Select(row => row with { InPlaceOf = null }).ToList();
        var named = KeyTable.Rows.Where(row => row.InPlaceOf is not null && row.Id != KeyId.DatabaseLock).ToList();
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
        Assert.True(Meet(KeyScope.Of(PieceId.OneLineField), KeyScope.Of(WindowId.FileFolder)));
        Assert.False(Meet(KeyScope.Of(PieceId.OneLineField), KeyScope.Of(WindowId.ListLists)));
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

    /// <summary>The maintainer, 2027-01-01: Alt with a number or a symbol has no use anywhere, and is kept for a later word of theirs.</summary>
    [Fact]
    public void Alt_with_a_number_or_a_symbol_is_kept_free()
    {
        var row = KeyTable.Of(KeyId.Find);
        KeyName[] kept =
        [
            .. Enum.GetValues<KeyName>().Where(key => key is >= KeyName.Digit0 and <= KeyName.Digit9), KeyName.Plus, KeyName.Minus, KeyName.Comma, KeyName.Period,
            KeyName.Slash, KeyName.Semicolon, KeyName.Apostrophe, KeyName.LeftBracket, KeyName.RightBracket, KeyName.Backslash,
        ];
        Assert.Equal(20, kept.Length);
        Assert.All(kept, key =>
        {
            Assert.Single(TakenProblems([row with { Chords = [Chord.Alt(key)] }]));
            Assert.Single(TakenProblems([row with { Chords = [Chord.AltShift(key)] }]));
            Assert.False(TakenKeys.IsKeptFree(Chord.Control(key)));
        });
        Assert.False(TakenKeys.IsKeptFree(Chord.Alt(KeyName.Up)));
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
        Assert.Equal("Control+Enter three times", Chord.Control(KeyName.Enter).Pressed(3).Words);
        Assert.All(new[] { -1, 0, 5 }, times => Assert.Throws<ArgumentOutOfRangeException>(() => Chord.Plain(KeyName.Enter).Pressed(times)));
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

    private static List<KeyRow> Changed(KeyId id, Func<KeyRow, KeyRow> change) => [.. KeyTable.Rows.Select(row => row.Id == id ? change(row) : row)];

    private static List<KeyId> ArrivedProblems(IReadOnlyList<KeyRow> rows) =>
        [.. rows.Where(row => row.Chords.Any(chord => chord.Key == KeyName.F6) != row.Id is (KeyId.DocumentSaved or KeyId.DocumentOpened or KeyId.NoDocument)
            || (row.Id == KeyId.GoWaiting && !(row.Scope == KeyScope.EveryWindow && row.Chords.SequenceEqual([Chord.Plain(KeyName.F12)])))
            || (row.Id == KeyId.NotificationsList && !(row.Scope == KeyScope.EveryWindow && row.Chords.SequenceEqual([Chord.Shift(KeyName.F12)])))).Select(row => row.Id)];

    private static List<KeyId> HeardInAxFile(IReadOnlyList<KeyRow> rows, Chord chord, PieceId focus, PieceId? over = null) =>
        [.. rows.Where(row => row.State == KeyState.Any && row.Chords.Contains(chord) && row.Scope.IsHeardAt(WindowTable.Of(WindowId.FileFolder), focus, over)).Select(row => row.Id)];

    private static List<KeyId> HeardOutsideTheList(IReadOnlyList<KeyRow> rows) =>
        [.. rows.Where(row => OnARow.Contains(row.Id) && !row.Scope.Pieces.SequenceEqual([PieceId.List])).Select(row => row.Id)];

    private static List<KeyId> ChordProblems(IEnumerable<KeyRow> rows) =>
        [.. rows.Where(row => row.Chords.Count == 0
            || row.Chords.Distinct().Count() != row.Chords.Count
            || (row.Chords.Contains(Chord.NotDecided) && row.Chords.Count > 1)).Select(row => row.Id)];

    private static List<string> TakenProblems(IEnumerable<KeyRow> rows) =>
        [.. rows.SelectMany(row => row.Chords
            .Where(chord => TakenKeys.By(chord) is not null || TakenKeys.IsKeptFree(chord))
            .Select(chord => $"{row.Id}: {chord}"))];

    private static List<KeyId> GlobalProblems(IEnumerable<KeyRow> rows) =>
        [.. rows.Where(row => row.Scope.Reach == KeyReach.AnyProgram
            && (row.Scope.Windows.Count != 1
                || row.Chords.Any(chord => chord != Chord.NotDecided && chord.Held != (HeldKeys.Control | HeldKeys.Shift)))).Select(row => row.Id)];

    /// <summary>The rows that name another as the one they stand in place of, and share no key with it.</summary>
    private static List<KeyId> NeedlessPlaces(IReadOnlyList<KeyRow> rows) =>
        [.. rows.Where(row => row.InPlaceOf is { } other && !row.Chords.Any(rows.Single(one => one.Id == other).Chords.Contains)).Select(row => row.Id)];
}
