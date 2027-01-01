using AxKit.Core.Contracts;

namespace AxKit.Tests.Contracts;

/// <summary>
/// The mark that asks for the master password before something is deleted for good, by the maintainer's walks of
/// 2027-01-01: off until the user sets it, always on for the former master passwords, never for what can be undone. Each
/// reading is tried on planted rows as well.
/// </summary>
[Trait("Holds", "secrets")]
public sealed class DeletingForGoodAsksWhereMarkedTests
{
    [Fact]
    public void Every_thing_that_can_be_marked_has_one_row_and_one_alone_is_always_marked()
    {
        Assert.Equal(Enum.GetValues<Marked>(), DeleteMarkTable.Rows.Select(row => row.Id));
        Assert.Equal([Marked.OldMasterPasswords], DeleteMarkTable.Rows.Where(row => row.First == MarkAt.AlwaysOn).Select(row => row.Id));
    }

    [Fact]
    public void The_former_master_passwords_always_ask_and_the_rest_ask_where_the_user_marked_them()
    {
        foreach (var row in DeleteMarkTable.Rows)
        {
            Assert.True(DeleteMarkTable.AsksForTheMasterPassword([(row, true)], forGood: true));
            Assert.Equal(row.Id == Marked.OldMasterPasswords, DeleteMarkTable.AsksForTheMasterPassword([(row, false)], forGood: true));
            Assert.False(DeleteMarkTable.AsksForTheMasterPassword([(row, true)], forGood: false));
        }

        var planted = DeleteMarkTable.Of(Marked.OldMasterPasswords) with { First = MarkAt.Off };
        Assert.False(DeleteMarkTable.AsksForTheMasterPassword([(planted, false)], forGood: true));
    }

    [Theory]
    [InlineData(Marked.Database, Marked.Entry)]
    [InlineData(Marked.WorkflowDatabase, Marked.Workflow)]
    public void What_goes_with_it_asks_where_something_inside_is_marked(Marked outside, Marked inside)
    {
        var database = DeleteMarkTable.Of(outside);
        var one = DeleteMarkTable.Of(inside);
        Assert.Equal(database.App, one.App);

        Assert.True(DeleteMarkTable.AsksForTheMasterPassword([(database, false), (one, false), (one, true)], forGood: true));
        Assert.False(DeleteMarkTable.AsksForTheMasterPassword([(database, false), (one, false)], forGood: true));
        Assert.False(DeleteMarkTable.AsksForTheMasterPassword([(database, false), (one, true)], forGood: false));

        // A group or a section has no mark: what is in it goes.
        Assert.True(DeleteMarkTable.AsksForTheMasterPassword([(one, false), (one, true)], forGood: true));
    }
}
