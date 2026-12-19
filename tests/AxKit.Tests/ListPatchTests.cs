using AxKit.Core;

namespace AxKit.Tests;

/// <summary>A list changed in place by removals and inserts alone (docs/axKit/SPEC.md AX-7.14): the steps from the keys before to the keys after, or none where the rows that stay would change their order.</summary>
public sealed class ListPatchTests
{
    /// <summary>The plan carried out on the keys before as the list carries it out on its items: the removals, then the inserts.</summary>
    private static List<string> Applied(IReadOnlyList<string> before, IReadOnlyList<string> after, ListPatchPlan plan)
    {
        var items = before.ToList();
        foreach (var index in plan.Removals)
        {
            items.RemoveAt(index);
        }

        for (var i = 0; i < after.Count; i++)
        {
            if (plan.Inserted[i])
            {
                items.Insert(i, after[i]);
            }
        }

        return items;
    }

    private static ListPatchPlan Planned(string[] before, string[] after)
    {
        var plan = ListPatch.Plan(before, after);
        Assert.NotNull(plan);
        Assert.Equal(after, Applied(before, after, plan), StringComparer.OrdinalIgnoreCase);
        return plan;
    }

    [Fact]
    public void A_line_inserted_before_between_or_after_is_one_insert_and_no_removal()
    {
        var first = Planned(["b", "c"], ["a", "b", "c"]);
        Assert.Empty(first.Removals);
        Assert.Equal([true, false, false], first.Inserted);

        var between = Planned(["a", "c"], ["a", "b", "c"]);
        Assert.Empty(between.Removals);
        Assert.Equal([false, true, false], between.Inserted);

        var last = Planned(["a", "b"], ["a", "b", "c"]);
        Assert.Empty(last.Removals);
        Assert.Equal([false, false, true], last.Inserted);
    }

    [Fact]
    public void A_line_removed_before_between_or_after_is_one_removal_and_no_insert()
    {
        var first = Planned(["a", "b", "c"], ["b", "c"]);
        Assert.Equal([0], first.Removals);
        Assert.Equal([false, false], first.Inserted);

        var between = Planned(["a", "b", "c"], ["a", "c"]);
        Assert.Equal([1], between.Removals);

        var last = Planned(["a", "b", "c"], ["a", "b"]);
        Assert.Equal([2], last.Removals);
    }

    [Fact]
    public void Removals_and_inserts_at_once_remove_the_highest_index_first()
    {
        var plan = Planned(["a", "b", "c", "d", "e"], ["x", "b", "d", "y", "z"]);
        Assert.Equal([4, 2, 0], plan.Removals);
        Assert.Equal([true, false, false, true, true], plan.Inserted);
    }

    [Fact]
    public void A_new_order_of_the_lines_that_stay_gives_no_plan()
    {
        Assert.Null(ListPatch.Plan(["a", "b", "c"], ["b", "a", "c"]));
        Assert.Null(ListPatch.Plan(["a", "b", "c"], ["c", "new", "a"]));
    }

    [Fact]
    public void A_key_there_twice_gives_no_plan()
    {
        Assert.Null(ListPatch.Plan(["a", "a", "b"], ["a", "b"]));
        Assert.Null(ListPatch.Plan(["a", "b"], ["a", "B", "b"]));
    }

    [Fact]
    public void An_empty_list_before_or_after_is_all_inserts_or_all_removals()
    {
        var filled = Planned([], ["a", "b"]);
        Assert.Empty(filled.Removals);
        Assert.Equal([true, true], filled.Inserted);

        var emptied = Planned(["a", "b"], []);
        Assert.Equal([1, 0], emptied.Removals);
        Assert.Empty(emptied.Inserted);

        var nothing = Planned([], []);
        Assert.Empty(nothing.Removals);
        Assert.Empty(nothing.Inserted);
    }

    [Fact]
    public void The_keys_are_compared_ignoring_case()
    {
        var plan = Planned([@"C:\Work\c.txt"], [@"c:\work\B.TXT", @"c:\work\C.TXT"]);
        Assert.Empty(plan.Removals);
        Assert.Equal([true, false], plan.Inserted);
    }

    [Fact]
    public void The_same_keys_are_no_step_at_all()
    {
        var plan = Planned(["a", "b"], ["a", "b"]);
        Assert.Empty(plan.Removals);
        Assert.Equal([false, false], plan.Inserted);
    }
}
