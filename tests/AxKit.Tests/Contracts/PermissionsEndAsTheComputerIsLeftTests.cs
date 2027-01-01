using AxKit.Core.Contracts;

namespace AxKit.Tests.Contracts;

/// <summary>
/// What was given for a session or a time ends as Windows locks, the computer sleeps, the user is switched or signs
/// out, or a remote session ends, and is never written down; what was given for good stays (docs/axKit/SPEC.md
/// AX-11.16). The reading is tried on planted rows as well.
/// </summary>
[Trait("Holds", "closed")]
public sealed class PermissionsEndAsTheComputerIsLeftTests
{
    private static readonly YesLasts[] ForGood = [YesLasts.App, YesLasts.AllOfAxKit, YesLasts.UntilTakenBack];

    [Fact]
    public void Every_length_has_one_row()
    {
        Assert.Equal(Enum.GetValues<YesLasts>(), PermissionTable.Lengths.Select(row => row.Id));
    }

    [Fact]
    public void What_was_given_for_a_session_or_a_time_ends_and_what_was_given_for_good_stays()
    {
        Assert.Empty(Problems(PermissionTable.Lengths));

        var session = PermissionTable.Of(YesLasts.Session);
        foreach (var moment in Enum.GetValues<Leaving>())
        {
            Assert.Single(Problems([session with { EndsAt = [.. session.EndsAt.Where(one => one != moment)] }]));
            Assert.Single(Problems([PermissionTable.Of(YesLasts.App) with { EndsAt = [moment] }]));
        }

        Assert.Single(Problems([PermissionTable.Of(YesLasts.Time) with { Kept = true }]));
        Assert.Single(Problems([PermissionTable.Of(YesLasts.UntilTakenBack) with { Kept = false }]));
    }

    private static List<YesLasts> Problems(IEnumerable<YesRow> rows) =>
        [.. rows.Where(row => ForGood.Contains(row.Id)
            ? !row.Kept || row.EndsAt.Count > 0
            : row.Kept || Enum.GetValues<Leaving>().Except(row.EndsAt).Any()).Select(row => row.Id)];
}
