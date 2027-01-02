using AxKit.Core.Contracts;

namespace AxKit.Tests.Contracts;

/// <summary>
/// The keys as the maintainer answered them in the walks of 2027-01-01: those from any program, the search windows, the
/// delete of every list, a send while something waits, and that no key of axVault's copies a password. Each reading is
/// tried on planted rows as well.
/// </summary>
[Trait("Holds", "keys")]
public sealed class KeysOfTheWalksTests
{
    private static readonly WindowId[] VaultsWindows = [WindowId.VaultMain, WindowId.VaultPut];

    [Fact]
    public void The_keys_from_any_program_are_the_chosen_ones_and_each_opens_one_window()
    {
        (Chord Chord, WindowId Opens)[] chosen =
        [
            (Chord.ControlShift(KeyName.Space), WindowId.OpenSearch),
            (Chord.ControlShift(KeyName.Comma), WindowId.WorkflowSearch),
            (Chord.ControlShift(KeyName.Period), WindowId.ListPick),
            (Chord.ControlShift(KeyName.Slash), WindowId.VaultPut),
            (Chord.ControlShift(KeyName.Semicolon), WindowId.HelpPick),
            (Chord.ControlShift(KeyName.Apostrophe), WindowId.AiPick),
            (Chord.ControlShift(KeyName.LeftBracket), WindowId.InboxList),
            (Chord.ControlShift(KeyName.RightBracket), WindowId.ClipboardSearch),
        ];
        Assert.Equal(chosen, FromAnyProgram(KeyTable.Rows));
        Assert.NotEqual(chosen, FromAnyProgram(Changed(KeyId.InboxShow, row => row with { Chords = [Chord.ControlShift(KeyName.Minus)] })));
    }

    /// <summary>None joins the keys that wait to be chosen unseen.</summary>
    [Fact]
    public void Every_key_is_chosen()
    {
        Assert.Empty(NotChosen(KeyTable.Rows));
        Assert.Equal([KeyId.OpenShow], NotChosen(Changed(KeyId.OpenShow, row => row with { Chords = [Chord.NotDecided] })));
    }

    /// <summary>The maintainer, 2026-12-31: Shift held and Enter twice, or Enter four times; and a gesture of several presses is no single press of its key.</summary>
    [Fact]
    public void A_grave_alert_is_answered_by_several_presses_and_no_other_key_is()
    {
        Assert.Equal([KeyId.QueueGraveAnswer, KeyId.QueueGraveDeny], Several(KeyTable.Rows));
        Assert.Equal([KeyId.Find, KeyId.QueueGraveAnswer, KeyId.QueueGraveDeny], Several(Changed(KeyId.Find, row => row with { Chords = [Chord.Control(KeyName.F).Pressed(2)] })));

        Assert.Equal([2, 4], KeyTable.Of(KeyId.QueueGraveAnswer).Chords.Select(chord => chord.Times));
        Assert.DoesNotContain(Chord.Plain(KeyName.Enter), KeyTable.Of(KeyId.QueueGraveAnswer).Chords);
        Assert.Equal(Chord.Plain(KeyName.Enter), Chord.Plain(KeyName.Enter).Pressed(1));

        static List<KeyId> Several(IEnumerable<KeyRow> rows) => [.. rows.Where(row => row.Chords.Any(chord => chord.Times != 1)).Select(row => row.Id)];
    }

    /// <summary>The maintainer, 2027-01-01: Escape in the field of a conversation says which key interrupts, and does nothing else.</summary>
    [Fact]
    public void Escape_in_the_field_of_a_conversation_only_says_something()
    {
        var row = KeyTable.Of(KeyId.ConversationFieldEscape);
        Assert.Equal((KeyEffect.Reads, null), (row.Effect, row.Command));
    }

    /// <summary>A window's own axHelp, once it is built: one key, in every window.</summary>
    [Fact]
    public void Shift_F1_opens_the_windows_own_axHelp()
    {
        var row = KeyTable.Of(KeyId.OwnHelp);
        Assert.Equal([Chord.Shift(KeyName.F1)], row.Chords);
        Assert.Equal((KeyScope.EveryWindow, KeyEffect.Acts), (row.Scope, row.Effect));
    }

    [Fact]
    public void Where_Delete_deletes_a_row_Control_Delete_does_the_same()
    {
        Assert.Empty(DeleteProblems(KeyTable.Rows));
        Assert.Equal(
            [KeyId.NavigatorDelete, KeyId.FileDelete, KeyId.SettingsEndProcess, KeyId.InboxDeny],
            KeyTable.Rows.Where(row => row.Chords.Contains(Chord.Plain(KeyName.Delete))).Select(row => row.Id));

        // In a field with a list under it Delete is a letter's, so the row has Control+Delete alone.
        Assert.Equal([Chord.Control(KeyName.Delete)], KeyTable.Of(KeyId.FinderDelete).Chords);
        Assert.Equal([Chord.Control(KeyName.Delete)], KeyTable.Of(KeyId.ClipboardRemove).Chords);

        Assert.Equal([KeyId.FileDelete], DeleteProblems(Changed(KeyId.FileDelete, row => row with { Chords = [Chord.Plain(KeyName.Delete)] })));
        Assert.Equal([KeyId.ClipboardRemove], DeleteProblems(Changed(KeyId.ClipboardRemove, row => row with { Chords = [Chord.Plain(KeyName.Delete), Chord.Control(KeyName.Delete)] })));
    }

    [Fact]
    public void Tab_goes_round_the_six_places_and_never_into_axVault_or_axClipboard()
    {
        WindowId[] round = [WindowId.OpenSearch, WindowId.FilePick, WindowId.ListPick, WindowId.AiPick, WindowId.WorkflowSearch, WindowId.OpenWindows];
        Assert.Equal(round, WindowTable.SearchRound);
        Assert.Equal(round, KeyTable.Of(KeyId.SearchNextPlace).Scope.Windows);
        Assert.Equal(round, KeyTable.Of(KeyId.SearchPreviousPlace).Scope.Windows);
        Assert.Equal([Chord.Plain(KeyName.Tab)], KeyTable.Of(KeyId.SearchNextPlace).Chords);
        Assert.Equal([Chord.Shift(KeyName.Tab)], KeyTable.Of(KeyId.SearchPreviousPlace).Chords);
        Assert.Empty(RoundProblems(WindowTable.SearchRound));

        Assert.Equal([WindowId.VaultPut], RoundProblems([.. round, WindowId.VaultPut]));
        Assert.Equal([WindowId.ClipboardSearch], RoundProblems([.. round, WindowId.ClipboardSearch]));
        Assert.Equal([WindowId.FileFolder], RoundProblems([.. round, WindowId.FileFolder]));
    }

    /// <summary>Reached by Tab from axOpen a search shows nothing a password guards and makes nothing new, and says so.</summary>
    [Fact]
    public void The_round_shows_what_is_known_without_a_password_and_makes_nothing_new()
    {
        Assert.Equal(
            [PlaceShows.Everything, PlaceShows.Everything, PlaceShows.Everything, PlaceShows.NothingEncrypted, PlaceShows.AxKitsOwn, PlaceShows.WindowsThatAreOpen],
            WindowTable.SearchPlaces.Select(place => place.Shows));
        Assert.Empty(ShowsTooMuch(WindowTable.SearchPlaces));
        Assert.Equal([WindowId.AiPick], ShowsTooMuch([new SearchPlace(WindowId.AiPick, PlaceShows.Everything)]));
        Assert.Equal([WindowId.WorkflowSearch], ShowsTooMuch([new SearchPlace(WindowId.WorkflowSearch, PlaceShows.NothingEncrypted)]));

        // The open windows are known by their titles, which may name what a protected app holds.
        Assert.Equal([WindowId.OpenWindows], ShowsTooMuch([new SearchPlace(WindowId.OpenWindows, PlaceShows.Everything)]));
        Assert.Contains("of a protected app's", ConnectionTable.Of(ConnectionId.OpenWindows).ComesBack, StringComparison.Ordinal);

        Assert.Empty(MakesInTheRound(KeyTable.Rows));
        Assert.Equal([WindowId.ListPick, WindowId.AiPick, WindowId.WorkflowSearch], MakesInTheRound([.. KeyTable.Rows.Where(row => row.Id != KeyId.SearchNothingNewInTheRound)]));
        Assert.Equal([WindowId.ListPick, WindowId.AiPick, WindowId.WorkflowSearch], MakesInTheRound(Changed(KeyId.SearchNothingNewInTheRound, row => row with { Effect = KeyEffect.Acts })));
    }

    /// <summary>An app whose things are encrypted shows less in the round than all it has.</summary>
    private static List<WindowId> ShowsTooMuch(IEnumerable<SearchPlace> places) =>
        [.. places.Where(place => WindowTable.Of(place.Window).App switch
        {
            AppId.Ai => place.Shows != PlaceShows.NothingEncrypted,
            AppId.Workflow => place.Shows != PlaceShows.AxKitsOwn,
            _ => place.Window == WindowId.OpenWindows && place.Shows != PlaceShows.WindowsThatAreOpen,
        }).Select(place => place.Window)];

    /// <summary>The windows of the round that have something new to make by their own key, where the round does not say that nothing is.</summary>
    private static List<WindowId> MakesInTheRound(IReadOnlyList<KeyRow> rows) =>
        [.. WindowTable.SearchRound.Where(window => window is not (WindowId.OpenSearch or WindowId.FilePick or WindowId.OpenWindows)
            && !rows.Any(row => row.State == KeyState.InTheRound && row.Scope.Windows.Contains(window)
                && row.Chords.Contains(Chord.Control(KeyName.N)) && row.Effect == KeyEffect.Reads && row.Command is null))];

    /// <summary>In every search: the special thing, something new and a copy, or the window says that there is none.</summary>
    [Fact]
    public void Every_search_has_the_same_three_keys_beside_Enter()
    {
        Assert.Empty(SearchProblems(KeyTable.Rows));
        Assert.Equal([KeyId.SearchNothingToPass, KeyId.ListPickAdd, KeyId.AiPickPassOn, KeyId.VaultPutAround, KeyId.WorkflowSearchRunWith, KeyId.WorkflowSearchAsksForTheText, KeyId.WorkflowSearchTakesNoText], InSearches(Chord.Shift(KeyName.Enter)));
        Assert.Equal([KeyId.SearchNothingNew, KeyId.SearchNothingNewInTheRound, KeyId.ListPickNew, KeyId.AiPickNew, KeyId.VaultPutNew], InSearches(Chord.Control(KeyName.N)));
        Assert.Equal([KeyId.SearchCopy, KeyId.ClipboardCopy, KeyId.VaultPutCopy], InSearches(Chord.Control(KeyName.C)));

        // Said, and nothing done, where nothing fits.
        Assert.All(new[] { KeyId.SearchNothingToPass, KeyId.SearchNothingNew }, id =>
            Assert.Equal((KeyEffect.Reads, null), (KeyTable.Of(id).Effect, KeyTable.Of(id).Command)));
        Assert.Equal([WindowId.OpenSearch, WindowId.FilePick, WindowId.OpenWindows, WindowId.ClipboardSearch], KeyTable.Of(KeyId.SearchNothingToPass).Scope.Windows);

        Assert.Equal([WindowId.ListPick], SearchProblems([.. KeyTable.Rows.Where(row => row.Id != KeyId.ListPickNew)]));
        Assert.Equal([WindowId.ClipboardSearch], SearchProblems(Changed(KeyId.ClipboardCopy, row => row with { Chords = [Chord.Shift(KeyName.Enter)] })));
    }

    /// <summary>The maintainer, 2027-01-01: Control+M is Move in every window, and the looping sounds of axAI and axTerminal have Control+U.</summary>
    [Fact]
    public void Control_M_is_Move_everywhere_and_nothing_else()
    {
        Assert.Empty(OtherThanMove(KeyTable.Rows));
        Assert.Equal([Chord.Control(KeyName.M)], KeyTable.Of(KeyId.RowsMoveTo).Chords);

        var music = KeyTable.Of(KeyId.ProgramMusic);
        Assert.Equal([Chord.Control(KeyName.U)], music.Chords);
        Assert.Equal([WindowId.AiChat, WindowId.TerminalMain], music.Scope.Windows);
        Assert.Empty(music.Scope.Pieces);
        Assert.Equal("bundle.looping-sounds", music.Command);
        Assert.Equal([KeyId.ProgramMusic], OtherThanMove(Changed(KeyId.ProgramMusic, row => row with { Chords = [Chord.Control(KeyName.M)] })));
    }

    /// <summary>In the fields of axAI and axTerminal there is nothing to move: refused, so that Windows' edit control makes no line break of it.</summary>
    [Fact]
    public void Control_M_makes_no_line_break_in_the_fields_of_axAI_and_axTerminal()
    {
        var row = KeyTable.Of(KeyId.ProgramFieldMovesNothing);
        Assert.Equal([Chord.Control(KeyName.M)], row.Chords);
        Assert.Equal((KeyEffect.Nothing, null), (row.Effect, row.Command));
        Assert.Equal([WindowId.AiChat, WindowId.TerminalMain], row.Scope.Windows);
        Assert.Equal([PieceId.SeveralLines], row.Scope.Pieces);
    }

    /// <summary>A key that is refused has no other meaning, so it is none of these.</summary>
    private static List<KeyId> OtherThanMove(IEnumerable<KeyRow> rows) =>
        [.. rows.Where(row => row.Chords.Contains(Chord.Control(KeyName.M)) && row.Effect != KeyEffect.Nothing && row.Command != "nav.move-to").Select(row => row.Id)];

    /// <summary>The maintainer, 2027-01-01: Tab and Shift+Tab alone go between the parts of a window.</summary>
    [Fact]
    public void Tab_and_Shift_Tab_alone_go_between_the_parts_of_a_window()
    {
        Assert.Equal([Chord.Plain(KeyName.Tab)], KeyTable.Of(KeyId.NextPiece).Chords);
        Assert.Equal([Chord.Shift(KeyName.Tab)], KeyTable.Of(KeyId.PreviousPiece).Chords);
        Assert.All(new[] { KeyId.NextPiece, KeyId.PreviousPiece }, id => Assert.Equal(KeyScope.EveryWindow, KeyTable.Of(id).Scope));
        Assert.Empty(OtherTabs(KeyTable.Rows));
        Assert.Equal([KeyId.NextPiece], OtherTabs(Changed(KeyId.NextPiece, row => row with { Chords = [Chord.Control(KeyName.Tab)] })));
    }

    private static List<KeyId> OtherTabs(IEnumerable<KeyRow> rows) =>
        [.. rows.Where(row => row.Chords.Any(chord => chord.Key == KeyName.Tab && chord.Held is not (HeldKeys.None or HeldKeys.Shift))).Select(row => row.Id)];

    /// <summary>The maintainer, 2027-01-01: bookmarks stand in the user's own order, arranged in axFile's list of them by the keys that move a row in every list.</summary>
    [Fact]
    public void The_bookmarks_are_arranged_in_axFiles_list_of_them()
    {
        (KeyId Here, KeyId InALevel)[] pairs = [(KeyId.FileBookmarkUp, KeyId.NavigatorMoveUp), (KeyId.FileBookmarkDown, KeyId.NavigatorMoveDown)];
        Assert.All(pairs, pair =>
        {
            Assert.Equal([WindowId.FilePick], KeyTable.Of(pair.Here).Scope.Windows);
            Assert.Equal(KeyTable.Of(pair.InALevel).Chords, KeyTable.Of(pair.Here).Chords);
            Assert.Equal(KeyTable.Of(pair.InALevel).Command, KeyTable.Of(pair.Here).Command);
        });
        Assert.Contains("in the order the user arranged", FileTable.Of(FileId.FilePlaces).Holds, StringComparison.Ordinal);
    }

    [Fact]
    public void No_key_of_axVault_copies_a_password()
    {
        Assert.Empty(CopyProblems(KeyTable.Rows));

        Assert.Equal([KeyId.VaultCopy], CopyProblems(Changed(KeyId.VaultCopy, row => row with { Command = "vault.copy-password" })));
        Assert.Equal([KeyId.VaultPutPassword], CopyProblems(Changed(KeyId.VaultPutPassword, row => row with { Command = "vault.put-copy" })));
        Assert.Equal([KeyId.VaultNewEntry], CopyProblems(Changed(KeyId.VaultNewEntry, row => row with { Chords = [Chord.Control(KeyName.Enter)] })));
    }

    /// <summary>Refused and told, then what waits opens: in every field a message or a form is sent from.</summary>
    [Fact]
    public void A_send_while_something_waits_is_refused_and_the_next_opens_what_waits()
    {
        Assert.Empty(SendProblems(KeyTable.Rows));

        Assert.Equal([KeyId.DialogSend], SendProblems([.. KeyTable.Rows.Where(row => row.Id != KeyId.DialogSendRefused)]));
        Assert.Equal([KeyId.ConversationSend], SendProblems(Changed(KeyId.ConversationSendRefused, row => row with { Effect = KeyEffect.Acts })));
        Assert.Equal([KeyId.ConversationSend], SendProblems(Changed(KeyId.ConversationSendOpensWaiting, row => row with { Command = "conv.send" })));

        // While a command runs a line goes to its program (the maintainer, 2027-01-01): axTerminal has no Enter of its own.
        Assert.Empty(OfAxTerminal(KeyTable.Rows));
        Assert.Single(OfAxTerminal([KeyTable.Of(KeyId.TerminalRecent) with { Chords = [Chord.Plain(KeyName.Enter)] }]));

        static IEnumerable<KeyRow> OfAxTerminal(IEnumerable<KeyRow> rows) =>
            rows.Where(row => row.Scope.Windows.Contains(WindowId.TerminalMain) && row.Chords.Contains(Chord.Plain(KeyName.Enter)));
    }

    [Fact]
    public void Control_with_an_arrow_goes_between_the_fields_of_a_form_and_nowhere_else_in_a_dialog()
    {
        var row = KeyTable.Of(KeyId.DialogByField);
        Assert.Equal([Chord.Control(KeyName.Up), Chord.Control(KeyName.Down)], row.Chords);
        Assert.Equal(KeyState.InAForm, row.State);
        Assert.Equal([PieceId.Dialog], row.Scope.Pieces);
    }

    [Theory]
    [InlineData(KeyId.ConversationNextSystemLine, KeyName.S, KeyEffect.Moves)]
    [InlineData(KeyId.ConversationQuote, KeyName.V, KeyEffect.Acts)]
    [InlineData(KeyId.ConversationReadKind, KeyName.U, KeyEffect.Reads)]
    public void The_text_of_every_conversation_has_the_letters_S_V_and_U(KeyId id, KeyName letter, KeyEffect effect)
    {
        var row = KeyTable.Of(id);
        Assert.Equal([Chord.Plain(letter)], row.Chords);
        Assert.Equal(effect, row.Effect);
        Assert.Equal(WindowType.Conversation, row.Scope.Type);
        Assert.Equal([PieceId.ReadOnlyText], row.Scope.Pieces);
    }

    [Theory]
    [InlineData(WindowId.ListLists, KeyId.ContainerNew)]
    [InlineData(WindowId.VaultMain, KeyId.ContainerNew)]
    [InlineData(WindowId.FileFolder, KeyId.FileNewFolder)]
    public void Control_Shift_N_makes_a_container_where_the_user_is(WindowId window, KeyId makes)
    {
        var heard = KeyTable.Rows.Where(row => row.Scope.Windows.Contains(window) && row.Chords.Contains(Chord.ControlShift(KeyName.N)));
        Assert.Equal([makes], heard.Select(row => row.Id));
    }

    /// <summary>The maintainer, 2027-01-01: nine actions, and with Shift each number is the reverse of its own, never another action.</summary>
    [Fact]
    public void A_list_has_nine_actions_and_Shift_with_the_number_reverses_it()
    {
        Assert.Empty(ActionProblems(KeyTable.Rows));

        Assert.Single(ActionProblems(Changed(KeyId.ListActionsReversed, row => row with { Command = KeyTable.Of(KeyId.ListActions).Command })));
        Assert.Single(ActionProblems(Changed(KeyId.ListActions, row => row with { Chords = [.. row.Chords, Chord.ControlShift(KeyName.Digit1)] })));
    }

    private static List<string> ActionProblems(IReadOnlyList<KeyRow> rows)
    {
        var acts = rows.Single(row => row.Id == KeyId.ListActions);
        var back = rows.Single(row => row.Id == KeyId.ListActionsReversed);
        KeyName[] numbers = [.. Enumerable.Range(0, 9).Select(number => KeyName.Digit1 + number)];
        return acts.Chords.SequenceEqual(numbers.Select(Chord.Control)) && back.Chords.SequenceEqual(numbers.Select(Chord.ControlShift)) && acts.Command != back.Command
            ? []
            : ["the nine actions and their reverses are not the numbers 1 to 9"];
    }

    private static List<(Chord Chord, WindowId Opens)> FromAnyProgram(IEnumerable<KeyRow> rows) =>
        [.. rows.Where(row => row.Scope.Reach == KeyReach.AnyProgram && !row.Chords.Contains(Chord.NotDecided)).Select(row => (row.Chords.Single(), row.Scope.Windows.Single()))];

    private static List<KeyRow> Changed(KeyId id, Func<KeyRow, KeyRow> change) => [.. KeyTable.Rows.Select(row => row.Id == id ? change(row) : row)];

    /// <summary>The searches: every hotkey window but axHelp's, whose field takes a question.</summary>
    private static IEnumerable<WindowRow> Searches => WindowTable.Rows.Where(row => row.Type == WindowType.Hotkey && row.Id != WindowId.HelpPick);

    private static List<KeyId> InSearches(Chord chord) =>
        [.. KeyTable.Rows.Where(row => row.Chords.Contains(chord) && Searches.Any(window => row.Scope.Windows.Contains(window.Id))).Select(row => row.Id)];

    /// <summary>The searches in which one of the three keys has not exactly one meaning.</summary>
    private static List<WindowId> SearchProblems(IReadOnlyList<KeyRow> rows) =>
        [.. Searches.Where(window => new[] { Chord.Shift(KeyName.Enter), Chord.Control(KeyName.N), Chord.Control(KeyName.C) }
            .Any(chord => rows.Count(row => row.State == KeyState.Any && row.Scope.Windows.Contains(window.Id) && row.Chords.Contains(chord)) != 1)).Select(window => window.Id)];

    private static List<KeyId> NotChosen(IEnumerable<KeyRow> rows) =>
        [.. rows.Where(row => row.Chords.Contains(Chord.NotDecided)).Select(row => row.Id)];

    private static List<KeyId> DeleteProblems(IEnumerable<KeyRow> rows) =>
        [.. rows.Where(row => row.Chords.Contains(Chord.Plain(KeyName.Delete))
            && (!row.Chords.Contains(Chord.Control(KeyName.Delete)) || row.Scope.Windows.Any(id => WindowTable.Of(id).Type == WindowType.Hotkey))).Select(row => row.Id)];

    private static List<WindowId> RoundProblems(IEnumerable<WindowId> round) =>
        [.. round.Where(id => WindowTable.Of(id).Type != WindowType.Hotkey || WindowTable.Of(id).App is AppId.Vault or AppId.Clipboard)];

    /// <summary>
    /// In axVault's windows a command of the clipboard is one of three, by name, and the password's own only sets it into
    /// a field. Control+Enter, which copied it, is not theirs.
    /// </summary>
    private static List<KeyId> CopyProblems(IEnumerable<KeyRow> rows) =>
        [.. rows.Where(row => row.Scope.Windows.Any(VaultsWindows.Contains)
            && (row.Chords.Contains(Chord.Control(KeyName.Enter))
                || (row.Id == KeyId.VaultPutPassword && row.Command != "vault.put-password")
                || (row.Command!.Contains("copy", StringComparison.Ordinal) && row.Id != KeyId.VaultPutPassword
                    && row.Command is not ("vault.copy" or "vault.copy-user-name" or "vault.put-copy")))).Select(row => row.Id)];

    /// <summary>The two keys that send, without the rows that refuse and then open what waits.</summary>
    private static List<KeyId> SendProblems(IReadOnlyList<KeyRow> rows) =>
        [.. rows.Where(row => row.Id is KeyId.ConversationSend or KeyId.DialogSend)
            .Where(send => !rows.Any(row => Same(row, send) && row.State == KeyState.AnAnswerWaits && row.Effect == KeyEffect.Reads && row.Command is null)
                || !rows.Any(row => Same(row, send) && row.State == KeyState.SendWasRefused && row.Command == KeyTable.Of(KeyId.GoWaiting).Command))
            .Select(row => row.Id)];

    private static bool Same(KeyRow one, KeyRow other) =>
        one.Chords.SequenceEqual(other.Chords) && one.Scope.Reach == other.Scope.Reach && one.Scope.Type == other.Scope.Type && one.Scope.Pieces.SequenceEqual(other.Scope.Pieces);
}
