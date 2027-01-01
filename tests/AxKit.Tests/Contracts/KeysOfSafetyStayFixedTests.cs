using AxKit.Core.Contracts;

namespace AxKit.Tests.Contracts;

/// <summary>
/// The user's own file of keys changes the key of a command, but never a key that safety or the way out rests on
/// (docs/axKit/pieces.md, "The keys can be changed by the user"). A key that runs no command has no name in that file.
/// </summary>
[Trait("Holds", "keys")]
public sealed class KeysOfSafetyStayFixedTests
{
    [Fact]
    public void The_keys_of_safety_are_the_approved_ones()
    {
        Assert.Equal(
            ["Enter", "Control+Enter", "Escape", "Tab", "F1", "F12", "Alt+F1", "Alt+Shift+F1", "Alt+F4"],
            KeyTable.NeverTheUsers.Select(chord => chord.Words));
        Assert.All(KeyTable.NeverTheUsers, chord => Assert.Contains(KeyTable.Rows, row => row.Chords.Contains(chord)));
    }

    [Fact]
    public void No_key_of_safety_is_the_users_to_change_and_every_other_key_of_a_command_is()
    {
        Assert.Empty(Problems(KeyTable.Rows));

        Assert.Single(Problems([KeyTable.Of(KeyId.GoWaiting) with { UserMayChange = true }]));
        Assert.Single(Problems([KeyTable.Of(KeyId.ListMove) with { UserMayChange = true }]));
        Assert.Single(Problems([KeyTable.Of(KeyId.Find) with { UserMayChange = false }]));
        Assert.Single(Problems([KeyTable.Of(KeyId.NotificationsList) with { UserMayChange = false }]));
    }

    [Fact]
    public void The_gesture_of_a_grave_alert_is_never_the_users()
    {
        Assert.False(KeyTable.Of(KeyId.QueueGraveAnswer).UserMayChange);
    }

    private static List<KeyId> Problems(IEnumerable<KeyRow> rows) =>
        [.. rows.Where(row => row.UserMayChange != (row.Command is not null && !row.Chords.Any(KeyTable.NeverTheUsers.Contains))).Select(row => row.Id)];
}
