using AxKit.Core.Contracts;

namespace AxKit.Tests.Contracts;

/// <summary>
/// The switches of a field in axVault, by the maintainer's walk of 2027-01-01: a password never goes to the clipboard,
/// into a spoken row or to an AI, and its switches for those cannot be turned on; no kind of field starts open to an AI or
/// to a picture. Each reading is tried on planted rows as well.
/// </summary>
[Trait("Holds", "secrets")]
public sealed class FieldSwitchesKeepAPasswordInTests
{
    private static readonly FieldSwitch[] NeverOfAPassword = [FieldSwitch.Copied, FieldSwitch.SaidInARow, FieldSwitch.ReadByAiAndPrograms];

    [Fact]
    public void Every_kind_of_field_has_a_start_for_every_switch()
    {
        Assert.Equal(Enum.GetValues<FieldKind>(), FieldSwitchTable.Rows.Select(row => row.Id));
        Assert.All(FieldSwitchTable.Rows, row => Assert.Equal(Enum.GetValues<FieldSwitch>().Length, row.First.Count));
    }

    [Fact]
    public void The_switches_of_a_password_for_the_clipboard_a_row_and_an_AI_are_locked_off()
    {
        Assert.Empty(OpenedOfAPassword(FieldSwitchTable.Rows));

        foreach (var one in NeverOfAPassword)
        {
            Assert.Equal([one], OpenedOfAPassword([Planted(FieldKind.Password, one, SwitchAt.Off)]));
            Assert.Equal([one], OpenedOfAPassword([Planted(FieldKind.Password, one, SwitchAt.On)]));
        }
    }

    [Fact]
    public void No_field_starts_open_to_an_AI_or_to_a_picture()
    {
        Assert.Empty(OpenAtFirst(FieldSwitchTable.Rows));

        Assert.Single(OpenAtFirst([Planted(FieldKind.Template, FieldSwitch.ReadByAiAndPrograms, SwitchAt.On)]));
        Assert.Single(OpenAtFirst([Planted(FieldKind.UserName, FieldSwitch.ShownInAPicture, SwitchAt.On)]));
    }

    private static FieldSwitchRow Planted(FieldKind kind, FieldSwitch one, SwitchAt at)
    {
        var first = FieldSwitchTable.Of(kind).First.ToList();
        first[(int)one] = at;
        return FieldSwitchTable.Of(kind) with { First = first };
    }

    /// <summary>A lock is the kind's: what was the password goes before the lock does, and no change of kind turns a switch on.</summary>
    [Fact]
    public void A_field_that_was_a_password_is_emptied_and_gets_no_switch_by_a_change_of_kind()
    {
        foreach (var from in Enum.GetValues<FieldKind>())
        {
            foreach (var to in Enum.GetValues<FieldKind>())
            {
                // Also from a field whose every switch the user turned on that can be.
                var now = FieldSwitchTable.Of(from).First.Select(at => at == SwitchAt.LockedOff ? at : SwitchAt.On).ToList();
                var change = FieldSwitchTable.Change(from, now, to);

                Assert.Equal(from == FieldKind.Password && to != FieldKind.Password, change.EmptiesTheValue);
                Assert.Empty(TurnedOn(now, change.Switches));
                Assert.Empty(OpenedOfAPassword([FieldSwitchTable.Of(to) with { First = change.Switches }]));
            }
        }

        // Nor by two changes, one after the other.
        var password = FieldSwitchTable.Of(FieldKind.Password).First;
        var userName = FieldSwitchTable.Change(FieldKind.Password, password, FieldKind.UserName).Switches;
        Assert.Equal(SwitchAt.Off, FieldSwitchTable.Change(FieldKind.UserName, userName, FieldKind.Template).Switches[(int)FieldSwitch.Copied]);

        Assert.Equal([FieldSwitch.Copied], TurnedOn(password, [SwitchAt.On, .. password.Skip(1)]));
    }

    /// <summary>The maintainer's answer of 2027-01-01: unencrypted only while it holds templates alone.</summary>
    [Fact]
    public void A_database_with_a_password_or_a_user_name_is_encrypted()
    {
        Assert.Equal([FieldKind.Template], FieldSwitchTable.Rows.Where(row => !row.Encrypts).Select(row => row.Id));
        Assert.True(DatabaseTable.MayBeUnencrypted([]));
        Assert.True(DatabaseTable.MayBeUnencrypted([FieldKind.Template, FieldKind.Template]));
        Assert.False(DatabaseTable.MayBeUnencrypted([FieldKind.Template, FieldKind.Password]));
        Assert.False(DatabaseTable.MayBeUnencrypted([FieldKind.Template, FieldKind.UserName]));
    }

    private static List<FieldSwitch> TurnedOn(IReadOnlyList<SwitchAt> before, IReadOnlyList<SwitchAt> after) =>
        [.. Enum.GetValues<FieldSwitch>().Where(one => after[(int)one] == SwitchAt.On && before[(int)one] != SwitchAt.On)];

    private static List<FieldSwitch> OpenedOfAPassword(IEnumerable<FieldSwitchRow> rows) =>
        [.. rows.Where(row => row.Id == FieldKind.Password).SelectMany(row => NeverOfAPassword.Where(one => row.At(one) != SwitchAt.LockedOff))];

    private static List<FieldKind> OpenAtFirst(IEnumerable<FieldSwitchRow> rows) =>
        [.. rows.Where(row => row.At(FieldSwitch.ReadByAiAndPrograms) == SwitchAt.On || row.At(FieldSwitch.ShownInAPicture) == SwitchAt.On).Select(row => row.Id)];
}
