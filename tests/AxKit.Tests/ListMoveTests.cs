using AxKit.Core;

namespace AxKit.Tests;

/// <summary>The moves of a list (docs/axKit/SPEC.md AX-8.18, "The unit and its parent"; <see cref="ListMove"/>).</summary>
public sealed class ListMoveTests
{
    /// <summary>a and b before any heading; Work with c, d, e; Home with f.</summary>
    private static readonly MoveRow[] Sections =
    [
        new("a", "A"), new("b", "B"),
        new("work", "Work", true), new("c", "C"), new("d", "D"), new("e", "E"),
        new("home", "Home", true), new("f", "F"),
    ];

    private static readonly MoveRow[] Plain = [new("a", "A"), new("b", "B"), new("c", "C")];

    [Fact]
    public void An_item_moves_one_place_and_says_its_new_place()
    {
        var moved = ListMove.Of(Plain, 1, ListMoveKind.Up)!;
        Assert.Equal(["b", "a", "c"], moved.Keys);
        Assert.Equal(0, moved.At);
        Assert.Equal(["b"], moved.Moved);
        Assert.Equal("Moved up: B, 1 of 3", moved.Said);
        Assert.Equal("Moved down: B, 3 of 3", ListMove.Of(Plain, 1, ListMoveKind.Down)!.Said);
    }

    [Fact]
    public void An_item_moves_to_the_top_or_the_bottom_of_its_section_and_never_past_a_heading()
    {
        var top = ListMove.Of(Sections, 5, ListMoveKind.ToTop)!;
        Assert.Equal(["a", "b", "work", "e", "c", "d", "home", "f"], top.Keys);
        Assert.Equal(3, top.At);
        Assert.Equal("Moved to the top: E, 1 of 3 in Work", top.Said);
        var bottom = ListMove.Of(Sections, 3, ListMoveKind.ToBottom)!;
        Assert.Equal(["a", "b", "work", "d", "e", "c", "home", "f"], bottom.Keys);
        Assert.Equal(5, bottom.At);
        // The first item of a section does not go up past its heading, nor the last down past the next heading.
        Assert.Null(ListMove.Of(Sections, 3, ListMoveKind.Up));
        Assert.Null(ListMove.Of(Sections, 5, ListMoveKind.Down));
        Assert.Null(ListMove.Of(Sections, 1, ListMoveKind.Down));
        Assert.Null(ListMove.Of(Sections, 7, ListMoveKind.ToTop));
    }

    [Fact]
    public void A_section_moves_with_its_heading_and_rows_and_the_selection_stays_on_its_row()
    {
        var up = ListMove.Of(Sections, 7, ListMoveKind.SectionUp)!;
        Assert.Equal(["a", "b", "home", "f", "work", "c", "d", "e"], up.Keys);
        Assert.Equal(3, up.At);
        Assert.Equal(["home", "f"], up.Moved);
        Assert.Equal("Section moved up: Home, 1 of 2", up.Said);
        var last = ListMove.Of(Sections, 4, ListMoveKind.SectionLast)!;
        Assert.Equal(["a", "b", "home", "f", "work", "c", "d", "e"], last.Keys);
        Assert.Equal(6, last.At);
        Assert.Equal("Section moved to the bottom: Work, 2 of 2", last.Said);
        Assert.Null(ListMove.Of(Sections, 2, ListMoveKind.SectionFirst));
        Assert.Null(ListMove.Of(Sections, 6, ListMoveKind.SectionDown));
    }

    [Fact]
    public void A_move_that_cannot_be_asked_says_why()
    {
        Assert.Equal("A heading: with Shift added the keys move its section", ListMove.Refused(Sections, 2, ListMoveKind.Down));
        Assert.Equal("This list has no sections", ListMove.Refused(Plain, 0, ListMoveKind.SectionDown));
        Assert.Equal("Not in a section: the rows before the first heading stay first", ListMove.Refused(Sections, 0, ListMoveKind.SectionLast));
        Assert.Equal("Nothing selected", ListMove.Refused(Plain, -1, ListMoveKind.Up));
        Assert.Null(ListMove.Refused(Sections, 2, ListMoveKind.SectionDown));
        Assert.Null(ListMove.Of(Sections, 2, ListMoveKind.Down));
    }

    [Fact]
    public void Ctrl_Page_finds_the_first_and_the_last_item_of_the_section()
    {
        Assert.Equal(3, ListMove.SectionEdge(Sections, 5, end: false));
        Assert.Equal(5, ListMove.SectionEdge(Sections, 2, end: true));
        Assert.Equal(1, ListMove.SectionEdge(Sections, 0, end: true));
        Assert.Equal(2, ListMove.SectionEdge(Plain, 0, end: true));
        Assert.Equal(-1, ListMove.SectionEdge([new MoveRow("h", "H", true)], 0, end: false));
    }

    [Fact]
    public void A_move_among_the_rows_shown_keeps_the_hidden_ones_in_their_places()
    {
        // a, b (hidden), c, d: c moved up among the shown a, c, d goes before a; the hidden b stays after a.
        Assert.Equal(["c", "a", "b", "d"], ListMove.Among(["a", "b", "c", "d"], ["c", "a", "d"], ["c"]));
        // a moved down past c: right after c, b still before c.
        Assert.Equal(["b", "c", "a", "d"], ListMove.Among(["a", "b", "c", "d"], ["c", "a", "d"], ["a"]));
        // A section of two moved up past x, b hidden: right after a, the shown row now before them.
        Assert.Equal(["a", "c", "d", "b", "x"], ListMove.Among(["a", "b", "x", "c", "d"], ["a", "c", "d", "x"], ["c", "d"]));
    }

    [Fact]
    public void A_section_move_among_the_rows_shown_carries_its_hidden_rows()
    {
        // The third look at K3, L1, the reviewer's probe: H1 with a and the hidden x moved below H2; x goes with its
        // section instead of staying before H2, where it would have fallen out of every section.
        Assert.Equal(["H2", "b", "H1", "a", "x"], ListMove.Among(["H1", "a", "x", "H2", "b"], ["H2", "b", "H1", "a"], ["H1", "a"], headings: ["H1", "H2"]));
        // The last section moved up: its hidden row y goes along too.
        Assert.Equal(["H2", "b", "y", "H1", "a"], ListMove.Among(["H1", "a", "H2", "b", "y"], ["H2", "b", "H1", "a"], ["H2", "b"], headings: ["H1", "H2"]));
        // An item move is unchanged by headings: the hidden x keeps its place.
        Assert.Equal(["H1", "x", "c", "a", "H2"], ListMove.Among(["H1", "a", "x", "c", "H2"], ["H1", "c", "a", "H2"], ["a"], headings: ["H1", "H2"]));
        // The second look at 327a7a3c, L1: H1 moved below H2 goes after H2's hidden b2, not between H2's rows.
        Assert.Equal(["H2", "b1", "b2", "H1", "a1"], ListMove.Among(["H1", "a1", "H2", "b1", "b2"], ["H2", "b1", "H1", "a1"], ["H1", "a1"], headings: ["H1", "H2"]));
        // Moved past H2 to before H3: in front of H3, after H2's hidden row.
        Assert.Equal(["H2", "b", "y", "H1", "a", "H3"], ListMove.Among(["H1", "a", "H2", "b", "y", "H3"], ["H2", "b", "H1", "a", "H3"], ["H1", "a"], headings: ["H1", "H2", "H3"]));
        // Moved first: a hidden row before the first heading stays with those rows.
        Assert.Equal(["x", "w", "H2", "b", "H1", "a"], ListMove.Among(["x", "w", "H1", "a", "H2", "b"], ["x", "H2", "b", "H1", "a"], ["H2", "b"], headings: ["H1", "H2"]));
    }

    [Fact]
    public void Ctrl_Page_stops_at_the_rows_that_can_move_in_any_order()
    {
        // The second look at 327a7a3c, M1: sorted by name, the file that does not read (banana.json) is between the
        // items; Ctrl+Page Down goes from apple to cherry, and from cherry it is the edge, never a step up to apple.
        MoveRow[] sorted = [new("apple", "apple"), new("banana", "banana.json", CanMove: false), new("cherry", "cherry")];
        Assert.Equal(2, ListMove.SectionEdge(sorted, 0, end: true));
        Assert.Equal(2, ListMove.SectionEdge(sorted, 2, end: true));
        Assert.Equal(0, ListMove.SectionEdge(sorted, 2, end: false));
        Assert.Equal(2, ListMove.SectionEdge(sorted, 1, end: true));
        Assert.Equal(0, ListMove.SectionEdge(sorted, 1, end: false));

        // In the list's own order such rows come last: Ctrl+Page Down stops before them, and from one of them it is
        // the edge; Ctrl+Page Up still goes to the first item.
        MoveRow[] own = [new("a", "a"), new("b", "b"), new("x", "x.json", CanMove: false), new("y", "y.json", CanMove: false)];
        Assert.Equal(1, ListMove.SectionEdge(own, 0, end: true));
        Assert.Equal(-1, ListMove.SectionEdge(own, 3, end: true));
        Assert.Equal(0, ListMove.SectionEdge(own, 3, end: false));

        // Sorted with the unreadable row first: Ctrl+Page Up from it is the edge, not a step down.
        MoveRow[] first = [new("a", "a.json", CanMove: false), new("b", "b"), new("c", "c")];
        Assert.Equal(-1, ListMove.SectionEdge(first, 0, end: false));
        Assert.Equal(1, ListMove.SectionEdge(first, 2, end: false));
        Assert.Equal(-1, ListMove.SectionEdge([new MoveRow("x", "x.json", CanMove: false)], 0, end: true));
    }

    [Fact]
    public void Ctrl_Page_mixes_headings_and_rows_that_cannot_move_and_goes_up_from_past_the_rows()
    {
        // L3 of the look at 277fd6ba: x before the first heading, rows u1 to u4 that cannot move among the items.
        MoveRow[] rows =
        [
            new("x", "x"), new("H1", "H1", true), new("u1", "u1", CanMove: false), new("a", "a"), new("u2", "u2", CanMove: false),
            new("b", "b"), new("u3", "u3", CanMove: false), new("H2", "H2", true), new("u4", "u4", CanMove: false),
            new("H3", "H3", true), new("c", "c"),
        ];
        Assert.Equal(0, ListMove.SectionEdge(rows, 0, end: true));
        Assert.Equal(5, ListMove.SectionEdge(rows, 1, end: true));    // from H1, into its section
        Assert.Equal(3, ListMove.SectionEdge(rows, 1, end: false));
        Assert.Equal(5, ListMove.SectionEdge(rows, 3, end: true));
        Assert.Equal(3, ListMove.SectionEdge(rows, 5, end: false));
        Assert.Equal(5, ListMove.SectionEdge(rows, 4, end: true));    // from u2, between a and b
        Assert.Equal(3, ListMove.SectionEdge(rows, 4, end: false));
        Assert.Equal(-1, ListMove.SectionEdge(rows, 2, end: false));  // from u1, never a step down
        Assert.Equal(-1, ListMove.SectionEdge(rows, 6, end: true));   // from u3, never a step up
        Assert.Equal(-1, ListMove.SectionEdge(rows, 7, end: true));   // H2 holds only u4
        Assert.Equal(-1, ListMove.SectionEdge(rows, 8, end: false));
        Assert.Equal(10, ListMove.SectionEdge(rows, 9, end: true));
        // From the list's own line after the rows (axFile's "Not shown"), Ctrl+Page Up goes as from the last row, and
        // Ctrl+Page Down is the edge.
        Assert.Equal(10, ListMove.SectionEdge(rows, rows.Length, end: false));
        Assert.Equal(-1, ListMove.SectionEdge(rows, rows.Length, end: true));
        Assert.Equal(0, ListMove.SectionEdge(Plain, Plain.Length, end: false));
    }
}
