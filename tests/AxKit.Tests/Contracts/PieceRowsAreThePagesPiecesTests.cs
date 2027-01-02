using System.Text.RegularExpressions;
using AxKit.Core.Contracts;

namespace AxKit.Tests.Contracts;

/// <summary>
/// The table of the pieces against docs/axKit/pieces.md and the tables beside it: the closed list is the page's, both
/// ways; a piece holds only pieces of a lower layer; each type of window is one piece; each landing sound is an event;
/// and a key of the table of keys is not one the piece is said to leave to others. Each reading is tried on planted rows.
/// </summary>
[Trait("Holds", "pieces")]
public sealed partial class PieceRowsAreThePagesPiecesTests
{
    /// <summary>The one row the page has no piece for: the approved table of the windows has its type.</summary>
    private static readonly string[] NotOnThePage = ["Window: Form"];

    private static readonly Dictionary<string, PieceLayer> Sections = new()
    {
        ["Primitives"] = PieceLayer.Primitive,
        ["Components"] = PieceLayer.Component,
        ["Windows"] = PieceLayer.Window,
    };

    private static string Specification { get; } =
        File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "docs", "axKit", "pieces.md")).ReplaceLineEndings("\n");

    [Fact]
    public void Every_piece_has_one_row_in_the_order_of_the_list()
    {
        Assert.Equal(Enum.GetValues<PieceId>(), PieceTable.Rows.Select(row => row.Id));
        Assert.All(Enum.GetValues<PieceId>(), id => Assert.Equal(id, PieceTable.Of(id).Id));
        Assert.Equal(Enum.GetValues<DialogKind>(), PieceTable.Dialogs.Select(row => row.Id));
    }

    [Fact]
    public void The_list_is_the_pages_own_in_its_order()
    {
        Assert.Equal(OnThePage(Specification), Listed(PieceTable.Rows).Except(NotOnThePage));
        Assert.Equal(NotOnThePage, Listed(PieceTable.Rows).Except(OnThePage(Specification)));

        // A piece more on the page, one in another layer, and a row less.
        Assert.Contains("Component: The drawer", OnThePage(Specification.Replace("### The queue", "### The drawer", StringComparison.Ordinal)));
        var moved = PieceTable.Rows.Select(row => row.Id == PieceId.Menu ? row with { Layer = PieceLayer.Component } : row);
        Assert.NotEqual(OnThePage(Specification), Listed(moved).Except(NotOnThePage));
        Assert.NotEqual(OnThePage(Specification), Listed(PieceTable.Rows.Skip(1)).Except(NotOnThePage));
    }

    [Fact]
    public void A_piece_holds_only_pieces_of_a_lower_layer()
    {
        Assert.Empty(LayerProblems(PieceTable.Rows));

        Assert.Single(LayerProblems(Planted(PieceId.List, row => row with { Holds = [new(PieceId.Row)] })));
        Assert.Single(LayerProblems(Planted(PieceId.Queue, row => row with { Holds = [new(PieceId.Dialog)] })));
        Assert.Single(LayerProblems(Planted(PieceId.SmallBox, row => row with { Holds = [new(PieceId.SmallBox, Starts: true)] })));
        Assert.Single(LayerProblems(Planted(PieceId.Dialog, row => row with { Holds = [] })));
        Assert.Single(LayerProblems(Planted(PieceId.Queue, row => row with { Shows = PieceId.Queue })));
        Assert.Single(LayerProblems(Planted(PieceId.Queue, row => row with { Shows = PieceId.List })));
    }

    [Fact]
    public void Each_type_of_window_is_one_piece()
    {
        Assert.Empty(WindowProblems(PieceTable.Rows));
        Assert.All(WindowTable.Rows, window => Assert.Equal(PieceLayer.Window, PieceTable.Of(window.Type).Layer));

        Assert.NotEmpty(WindowProblems([.. PieceTable.Rows.Where(row => row.Id != PieceId.FormWindow)]));
        Assert.NotEmpty(WindowProblems(Planted(PieceId.EditorWindow, row => row with { Window = WindowType.Navigator })));
        Assert.NotEmpty(WindowProblems(Planted(PieceId.Menu, row => row with { Window = WindowType.Form })));
    }

    [Fact]
    public void Every_window_has_a_menu_bar_first_one_part_or_two_and_a_status_bar_last()
    {
        Assert.Empty(PartProblems(PieceTable.Rows));

        Assert.Single(PartProblems(Planted(PieceId.NavigatorWindow, row => row with { Holds = [new(PieceId.List, Starts: true), new(PieceId.StatusBar)] })));
        Assert.Single(PartProblems(Planted(PieceId.NavigatorWindow, row => row with { Holds = [new(PieceId.Menu), new(PieceId.StatusBar)] })));
    }

    /// <summary>The maintainer's word of 2027-01-01: the address field always stands above axFile's list. No other navigator was spoken of.</summary>
    [Fact]
    public void The_address_field_stands_above_the_list_in_axFile_alone()
    {
        Assert.Equal([WindowId.FileFolder], WindowTable.Rows.Where(window => window.AddressField).Select(window => window.Id));
        Assert.Equal([PieceId.OneLineField, PieceId.List], PieceTable.FocusIn(WindowTable.Of(WindowId.FileFolder)));
        Assert.All(WindowTable.Rows.Where(window => window.Type == WindowType.Navigator && !window.AddressField), window =>
            Assert.Equal([PieceId.List], PieceTable.FocusIn(window)));
        Assert.Equal([PieceId.List], PieceTable.FocusIn(WindowTable.Of(WindowId.FileFolder) with { AddressField = false }));
    }

    [Fact]
    public void The_focus_starts_on_one_piece_that_Tab_lands_on()
    {
        Assert.Empty(StartProblems(PieceTable.Rows));

        Assert.Single(StartProblems(Planted(PieceId.NavigatorWindow, row => row with { Holds = [new(PieceId.List)] })));
        Assert.Single(StartProblems(Planted(PieceId.NavigatorWindow, row => row with { Holds = [new(PieceId.Menu, Starts: true)] })));
        Assert.Single(StartProblems(Planted(PieceId.FieldWithList, row => row with { Holds = [new(PieceId.List, Starts: true, TabStop: false)] })));
        Assert.Single(StartProblems(Planted(PieceId.Dialog, row => row with { Starts = FocusStart.InAPieceItHolds })));
    }

    [Fact]
    public void Every_piece_Tab_lands_on_has_an_event_of_its_own_with_a_sound()
    {
        Assert.Empty(EventProblems(PieceTable.Rows, PieceTable.Dialogs));

        Assert.NotEmpty(EventProblems(Planted(PieceId.Button, row => row with { Landing = null }), PieceTable.Dialogs));
        Assert.NotEmpty(EventProblems(Planted(PieceId.Menu, row => row with { Landing = EventId.WindowOpened }), PieceTable.Dialogs));
        Assert.NotEmpty(EventProblems(Planted(PieceId.Button, row => row with { Landing = EventId.ListEntered }), PieceTable.Dialogs));
        Assert.NotEmpty(EventProblems(Planted(PieceId.Button, row => row with { Landing = EventId.Landed }), PieceTable.Dialogs));
        Assert.NotEmpty(EventProblems(Planted(PieceId.Button, row => row with { Landing = (EventId)999 }), PieceTable.Dialogs));
        Assert.NotEmpty(EventProblems(PieceTable.Rows, [.. PieceTable.Dialogs.Select(row => row with { Opens = EventId.FormEntered })]));
    }

    [Fact]
    public void The_pieces_with_a_sound_are_those_of_the_pages_table_of_sounds()
    {
        Assert.Equal(SoundsOnThePage(Specification), Sounding(PieceTable.Rows));

        Assert.NotEqual(SoundsOnThePage(Specification), Sounding(Planted(PieceId.Button, row => row with { Landing = null })));
        Assert.NotEqual(SoundsOnThePage(Specification.Replace("| A question |", "| A query |", StringComparison.Ordinal)), Sounding(PieceTable.Rows));
    }

    [Fact]
    public void A_kind_of_dialog_asks_only_what_the_dialog_holds()
    {
        Assert.Empty(DialogProblems(PieceTable.Dialogs));

        // The list of notifications is information with a list, and no information has a field.
        Assert.Equal([PieceId.List], PieceTable.Dialogs[(int)DialogKind.Information].Asks);
        Assert.Single(DialogProblems([PieceTable.Dialogs[0] with { Asks = [PieceId.Menu] }]));
    }

    /// <summary>The maintainer, 2027-01-01: a form says its title and first field, the others are read whole; and a form alone has check boxes and radio buttons.</summary>
    [Fact]
    public void A_form_says_its_first_field_as_it_opens_and_has_check_boxes_and_radio_buttons()
    {
        Assert.Equal(
            [
                (DialogKind.Information, ReadAtOpening.InFull, ChoiceShown.None),
                (DialogKind.Question, ReadAtOpening.InFull, ChoiceShown.Answers),
                (DialogKind.Form, ReadAtOpening.TitleAndFirstField, ChoiceShown.CheckBoxesAndRadioButtons),
            ],
            PieceTable.Dialogs.Select(row => (row.Id, row.Reads, row.Choices)));
    }

    [Fact]
    public void Every_piece_a_key_names_is_a_row_and_its_keys_are_not_left_to_others()
    {
        Assert.Empty(KeyProblems(PieceTable.Rows, KeyTable.Rows));

        Assert.NotEmpty(KeyProblems([.. PieceTable.Rows.Where(row => row.Id != PieceId.Queue)], KeyTable.Rows));
        Assert.NotEmpty(KeyProblems(Planted(PieceId.Button, row => row with { Enter = PieceKey.TheHolders }), KeyTable.Rows));
        Assert.NotEmpty(KeyProblems(Planted(PieceId.HotkeyWindow, row => row with { Escape = PieceKey.NotDecided }), KeyTable.Rows));
        Assert.NotEmpty(KeyProblems(Planted(PieceId.ConversationWindow, row => row with { ControlEnter = PieceKey.TheApps }), KeyTable.Rows));
    }

    /// <summary>The maintainer, 2026-12-02: a text of several lines is found as it was left, and never selected whole.</summary>
    [Fact]
    public void A_text_of_several_lines_is_never_selected_whole_as_the_focus_comes()
    {
        Assert.Equal(FocusStart.WhereItWasLeft, PieceTable.Of(PieceId.SeveralLines).Starts);
        Assert.Equal([PieceId.OneLineField], PieceTable.Rows.Where(row => row.Starts == FocusStart.AllSelected).Select(row => row.Id));
    }

    /// <summary>What pieces.md does not settle, each by name, so that a value decided or lost is seen.</summary>
    [Fact]
    public void What_is_not_decided_is_this_and_no_more()
    {
        Assert.Equal(
            [
                "Menu Control+Enter", "SmallBox Control+Enter", "ConversationWindow Control+Enter", "EditorWindow Escape", "NavigatorWindow Escape", "FormWindow returns",
            ],
            PieceTable.Rows.SelectMany(NotDecided));
    }

    private static List<PieceRow> Planted(PieceId id, Func<PieceRow, PieceRow> change) =>
        [.. PieceTable.Rows.Select(row => row.Id == id ? change(row) : row)];

    private static IEnumerable<string> Listed(IEnumerable<PieceRow> rows) => rows.Select(row => $"{row.Layer}: {row.Name}");

    /// <summary>
    /// The pieces of the page: the headings under Primitives and Components, the small box, which has no heading and
    /// starts a paragraph in bold, and the bold words that start the lines under Windows.
    /// </summary>
    private static List<string> OnThePage(string page)
    {
        var found = new List<string>();
        PieceLayer? layer = null;
        foreach (var line in page.Split('\n'))
        {
            if (line.StartsWith("## ", StringComparison.Ordinal))
            {
                layer = Sections.TryGetValue(line[3..], out var section) ? section : null;
            }
            else if (layer is { } here && (here == PieceLayer.Window ? WindowLine() : PieceLine()).Match(line) is { Success: true } piece)
            {
                found.Add($"{here}: {piece.Groups["name"].Value}");
            }
        }

        return found;
    }

    private static List<string> SoundsOnThePage(string page) =>
        [.. SoundLine().Matches(page).Select(line => line.Groups["name"].Value)];

    private static IEnumerable<string> Sounding(IEnumerable<PieceRow> rows) =>
        rows.Where(row => row.Landing is not null).Select(row => row.Name).Concat(PieceTable.Dialogs.Select(row => row.Name));

    private static List<string> LayerProblems(IReadOnlyList<PieceRow> rows) =>
    [
        .. rows.SelectMany(row => row.Holds.Where(held => rows.Single(one => one.Id == held.Piece).Layer >= row.Layer).Select(held => $"{row.Id} holds {held.Piece}")),
        .. rows.Where(row => row.Layer != PieceLayer.Primitive && row.Holds.Count == 0 && row.Shows is null).Select(row => $"{row.Id} holds nothing"),
        .. rows.Where(row => row.Shows is { } shown && (shown == row.Id || rows.Single(one => one.Id == shown).Layer != PieceLayer.Component)).Select(row => $"{row.Id} shows {row.Shows}"),
    ];

    private static List<string> WindowProblems(IReadOnlyList<PieceRow> rows) =>
    [
        .. Enum.GetValues<WindowType>().Where(type => rows.Count(row => row.Window == type) != 1).Select(type => $"{type} is not one piece"),
        .. rows.Where(row => row.Window is not null != (row.Layer == PieceLayer.Window)).Select(row => $"{row.Id} is a window or a type of window, and not both"),
    ];

    private static List<PieceId> PartProblems(IReadOnlyList<PieceRow> rows) =>
        [.. rows.Where(row => row.Layer == PieceLayer.Window
            && (row.Holds[0].Piece != PieceId.Menu || row.Holds[^1].Piece != PieceId.StatusBar || row.Holds.Count is < 3 or > 4)).Select(row => row.Id)];

    private static List<PieceId> StartProblems(IReadOnlyList<PieceRow> rows) =>
        [.. rows.Where(row => !StartsWell(row, StandsIn.WhatWrites) || !StartsWell(row, StandsIn.WhatOnlyReads)).Select(row => row.Id)];

    private static bool StartsWell(PieceRow row, StandsIn where)
    {
        var starts = row.Holds.Where(held => held.Starts && (held.In == StandsIn.Every || held.In == where)).ToList();
        return row.Starts == FocusStart.InAPieceItHolds
            ? starts.Count == 1 && starts[0].TabStop && PieceTable.Of(starts[0].Piece).Tab != TabLands.No
            : starts.Count == 0;
    }

    private static List<string> EventProblems(IReadOnlyList<PieceRow> rows, IReadOnlyList<DialogKindRow> dialogs)
    {
        var problems = rows.Where(row => row.Landing is not null != (row.Tab == TabLands.Yes)).Select(row => $"{row.Id} has a Tab stop or a landing sound, and not both").ToList();
        var events = rows.Where(row => row.Landing is not null).Select(row => row.Landing!.Value).Concat(dialogs.Select(row => row.Opens)).ToList();
        problems.AddRange(events.GroupBy(id => id).Where(group => group.Count() > 1).Select(group => $"{group.Key} is the event of two"));
        foreach (var id in events.Distinct())
        {
            if (EventTable.Rows.SingleOrDefault(row => row.Id == id) is not { } row)
            {
                problems.Add($"{id} is no event");
            }
            else if (!row.Moves || row.Sound is Sound.None or Sound.NotChosen)
            {
                problems.Add($"{id} has no sound or is no landing");
            }
        }

        return problems;
    }

    private static List<DialogKind> DialogProblems(IEnumerable<DialogKindRow> rows) =>
        [.. rows.Where(row => row.Asks.Except(PieceTable.Of(PieceId.Dialog).Holds.Select(held => held.Piece)).Any()).Select(row => row.Id)];

    private static List<string> KeyProblems(IReadOnlyList<PieceRow> rows, IReadOnlyList<KeyRow> keys)
    {
        var problems = keys.SelectMany(key => key.Scope.Pieces).Distinct()
            .Where(piece => rows.All(row => row.Id != piece)).Select(piece => $"{piece} is no row").ToList();
        foreach (var row in rows)
        {
            (Chord Chord, PieceKey Does)[] said = [(Chord.Plain(KeyName.Enter), row.Enter), (Chord.Control(KeyName.Enter), row.ControlEnter), (Chord.Plain(KeyName.Escape), row.Escape)];
            foreach (var (chord, does) in said)
            {
                var own = keys.Any(key => key.Chords.Contains(chord)
                    && (key.Scope.Reach == KeyReach.Piece ? key.Scope.Pieces.Contains(row.Id) : key.Scope.Type is not null && key.Scope.Type == row.Window));
                if (own && does is (PieceKey.NotDecided or PieceKey.TakesNone or PieceKey.TheHolders or PieceKey.ItsPieces or PieceKey.TheApps))
                {
                    problems.Add($"{row.Id} has a key {chord} and its row says {does}");
                }

                var byName = keys.Any(key => key.Chords.Contains(chord) && key.Scope.Reach == KeyReach.Window
                    && key.Scope.Windows.Any(window => WindowTable.Of(window).Type == row.Window));
                if (does == PieceKey.TheApps && !byName)
                {
                    problems.Add($"{row.Id} leaves {chord} to its apps, and none has it");
                }
            }
        }

        return problems;
    }

    private static IEnumerable<string> NotDecided(PieceRow row)
    {
        (string Column, bool Open)[] columns =
        [
            ("starts", row.Starts == FocusStart.NotDecided), ("returns", row.Returns == FocusReturn.NotDecided), ("Enter", row.Enter == PieceKey.NotDecided),
            ("Control+Enter", row.ControlEnter == PieceKey.NotDecided), ("Escape", row.Escape == PieceKey.NotDecided),
        ];
        return columns.Where(column => column.Open).Select(column => $"{row.Id} {column.Column}");
    }

    [GeneratedRegex(@"^(?:### (?<name>.+)|\*\*(?<name>[^*]+)\*\* .*)$")]
    private static partial Regex PieceLine();

    [GeneratedRegex(@"^- \*\*(?<name>[^*]+)\*\*")]
    private static partial Regex WindowLine();

    [GeneratedRegex(@"^\| (?<name>[^|]+) \| Notes ", RegexOptions.Multiline)]
    private static partial Regex SoundLine();
}
