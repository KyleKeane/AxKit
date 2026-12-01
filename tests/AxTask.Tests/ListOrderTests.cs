using AxKit.Core;
using AxTask.Core;

namespace AxTask.Tests;

/// <summary>A list's own order and where its new items go (SPEC.md TK-4.9, TK-4.10).</summary>
public sealed class ListOrderTests
{
    private static ListConfig Config(string extra = "") =>
        ListConfig.Parse($$"""{"format": "axkit-list 2", "item fields": []{{extra}}}""");

    [Fact]
    public void A_list_without_an_order_keeps_the_items_as_given()
    {
        Assert.Empty(ListOrder.Of(Config()));
        Assert.Equal(["a", "b"], ListOrder.Arrange(["a", "b"], name => name, [], newAtTop: false));
    }

    [Fact]
    public void The_order_puts_named_items_first_and_the_others_where_new_items_go()
    {
        var config = Config(""", "order": ["c", "A", 3], "new items": "top" """);
        Assert.Equal(["c", "A"], ListOrder.Of(config));
        Assert.True(ListOrder.NewAtTop(config));
        Assert.Equal(["c", "a", "b", "d"], ListOrder.Arrange(["a", "b", "c", "d"], name => name, ["c", "a"], newAtTop: false));
        Assert.Equal(["b", "d", "c", "a"], ListOrder.Arrange(["a", "b", "c", "d"], name => name, ["c", "a"], newAtTop: true));
    }

    [Fact]
    public void A_move_among_the_shown_items_keeps_the_hidden_done_tasks_in_their_places()
    {
        // The item window's move (bundle AX-8.18, K3; ListMove in AxKit.Core) gives the shown items' new order; the
        // whole order keeps x and y, hidden between and after, where they were.
        Assert.Equal(["b", "a", "x", "c", "y"], ListMove.Among(["a", "x", "b", "c", "y"], ["b", "a", "c"], ["b"]));
        Assert.Equal(["a", "x", "c", "b", "y"], ListMove.Among(["a", "x", "b", "c", "y"], ["a", "c", "b"], ["b"]));
        Assert.Equal("Moved up: Fix the tap, 3 of 12", ListMove.Of([.. Enumerable.Range(0, 12).Select(i => new MoveRow($"{i}", i == 3 ? "Fix the tap" : $"Item {i}"))], 3, ListMoveKind.Up)!.Said);
    }

    [Fact]
    public void A_renamed_item_keeps_its_place_and_a_new_one_goes_to_its_end()
    {
        Assert.Equal(["a", "x", "c"], ListOrder.Renamed(["a", "B", "c"], "b", "x"));
        Assert.Null(ListOrder.Renamed(["a"], "b", "x"));
        Assert.Null(ListOrder.Added([], ["a", "b"], "n", atTop: false));
        Assert.Equal(["n", "a", "b"], ListOrder.Added([], ["a", "b"], "n", atTop: true));
        Assert.Equal(["a", "n"], ListOrder.Added(["a"], ["a"], "n", atTop: false));
        Assert.Equal(["n", "a"], ListOrder.Added(["a"], ["a"], "n", atTop: true));
    }

    [Fact]
    public void The_order_and_the_setting_are_written_into_the_configuration()
    {
        var written = ListOrder.WithNewItems(ListOrder.WithOrder(Config(), ["b", "a"]), top: true);
        Assert.Equal(["b", "a"], ListOrder.Of(ListConfig.Parse(written.ToText())));
        Assert.True(ListOrder.NewAtTop(ListConfig.Parse(written.ToText())));
        Assert.False(ListOrder.NewAtTop(ListOrder.WithNewItems(written, top: false)));
    }
}
